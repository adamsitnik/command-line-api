// Copyright (c) .NET Foundation and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace System.CommandLine.Parsing
{
    /// <summary>
    /// Parses command line input.
    /// </summary>
    public static class CommandLineParser
    {
        /// <summary>
        /// Parses a list of arguments.
        /// </summary>
        /// <param name="command">The command to use to parse the command line input.</param>
        /// <param name="args">The string array typically passed to a program's <c>Main</c> method.</param>
        /// <param name="configuration">The configuration on which the parser's grammar and behaviors are based.</param>
        /// <returns>A <see cref="ParseResult"/> providing details about the parse operation.</returns>
        public static ParseResult Parse(Command command, IReadOnlyList<string> args, ParserConfiguration? configuration = null)
            => Parse(command, args, null, configuration);

        /// <summary>
        /// Parses a command line string.
        /// </summary>
        /// <param name="command">The command to use to parse the command line input.</param>
        /// <param name="commandLine">The complete command line input prior to splitting and tokenization. This input is not typically available when the parser is called from <c>Program.Main</c>. It is primarily used when calculating completions via the <c>dotnet-suggest</c> tool.</param>
        /// <param name="configuration">The configuration on which the parser's grammar and behaviors are based.</param>
        /// <remarks>The command line string input will be split into tokens as if it had been passed on the command line.</remarks>
        /// <returns>A <see cref="ParseResult"/> providing details about the parse operation.</returns>
        public static ParseResult Parse(Command command, string commandLine, ParserConfiguration? configuration = null)
            => Parse(command, SplitCommandLine(commandLine).ToArray(), commandLine, configuration);

        /// <summary>
        /// Splits a string into a sequence of strings based on whitespace and quotation marks.
        /// </summary>
        /// <param name="commandLine">A command line input string.</param>
        /// <returns>A sequence of strings.</returns>
        public static IEnumerable<string> SplitCommandLine(string commandLine) =>
            SplitCommandLineWithSpans(commandLine).Select(word => word.Value);

        internal static IEnumerable<CommandLineWord> SplitCommandLineWithSpans(string commandLine)
        {
            var memory = commandLine.AsMemory();

            var startTokenIndex = 0;

            var pos = 0;

            var seeking = Boundary.TokenStart;
            var seekingQuote = Boundary.QuoteStart;

            while (pos < memory.Length)
            {
                var c = memory.Span[pos];

                if (char.IsWhiteSpace(c))
                {
                    if (seekingQuote == Boundary.QuoteStart)
                    {
                        switch (seeking)
                        {
                            case Boundary.WordEnd:
                                yield return CurrentWord();
                                startTokenIndex = pos;
                                seeking = Boundary.TokenStart;
                                break;

                            case Boundary.TokenStart:
                                startTokenIndex = pos;
                                break;
                        }
                    }
                }
                else if (c == '\"')
                {
                    if (seeking == Boundary.TokenStart)
                    {
                        switch (seekingQuote)
                        {
                            case Boundary.QuoteEnd:
                                yield return CurrentWord(startTokenIndex - 1, pos + 1);
                                startTokenIndex = pos;
                                seekingQuote = Boundary.QuoteStart;
                                break;

                            case Boundary.QuoteStart:
                                startTokenIndex = pos + 1;
                                seekingQuote = Boundary.QuoteEnd;
                                break;
                        }
                    }
                    else
                    {
                        switch (seekingQuote)
                        {
                            case Boundary.QuoteEnd:
                                seekingQuote = Boundary.QuoteStart;
                                break;

                            case Boundary.QuoteStart:
                                seekingQuote = Boundary.QuoteEnd;
                                break;
                        }
                    }
                }
                else if (seeking == Boundary.TokenStart && seekingQuote == Boundary.QuoteStart)
                {
                    seeking = Boundary.WordEnd;
                    startTokenIndex = pos;
                }

                Advance();

                if (IsAtEndOfInput())
                {
                    switch (seeking)
                    {
                        case Boundary.TokenStart:
                            break;
                        default:
                            yield return CurrentWord();
                            break;
                    }
                }
            }

            void Advance() => pos++;

            CommandLineWord CurrentWord(int? start = null, int? end = null) =>
                new(memory.Slice(startTokenIndex, pos - startTokenIndex).ToString().Replace("\"", ""),
                    start ?? startTokenIndex, end ?? pos);

            bool IsAtEndOfInput() => pos == memory.Length;
        }

        internal static ParseResult ParseForCompletion(
            Command command, string commandLine, ParserConfiguration configuration, bool bashEscapes)
        {
            var words = SplitCompletionLine(commandLine, bashEscapes).ToArray();
            var result = Parse(command, words.Select(word => word.Value).ToArray(), commandLine, configuration);
            result.CompletionWords = words;
            return result;
        }

        // Shells can pass unfinished words and use single quotes. Backslash is an escape
        // in Bash but a path separator in PowerShell, even just before a closing quote.
        private static IEnumerable<CommandLineWord> SplitCompletionLine(string input, bool bashEscapes)
        {
            var word = new StringBuilder();
            int start = -1;
            char quote = '\0';

            for (int i = 0; i < input.Length; i++)
            {
                char character = input[i];
                if (quote == '\0' && char.IsWhiteSpace(character))
                {
                    if (start >= 0)
                    {
                        yield return new(word.ToString(), start, i);
                        word.Clear();
                        start = -1;
                    }
                    continue;
                }

                if (start < 0)
                {
                    start = i;
                }

                if (bashEscapes && character == '\\' && i + 1 < input.Length && IsEscaped(input[i + 1], quote))
                {
                    word.Append(input[++i]);
                }
                else if (quote == '\0' && character is '\'' or '"')
                {
                    quote = character;
                }
                else if (character == quote)
                {
                    quote = '\0';
                }
                else
                {
                    word.Append(character);
                }
            }

            if (start >= 0)
            {
                yield return new(word.ToString(), start, input.Length);
            }

            static bool IsEscaped(char character, char quote) => quote switch
            {
                '"' => character is '"' or '\\' or '$' or '`',
                '\0' => true,
                _ => false
            };
        }

        internal readonly struct CommandLineWord(string value, int start, int end)
        {
            internal string Value { get; } = value;
            internal int Start { get; } = start;
            internal int End { get; } = end;
        }

        private static ParseResult Parse(
            Command command,
            IReadOnlyList<string> arguments,
            string? rawInput,
            ParserConfiguration? configuration)
        {
            if (arguments is null)
            {
                throw new ArgumentNullException(nameof(arguments));
            }

            configuration ??= new ParserConfiguration();

            arguments.Tokenize(
                command,
                configuration,
                inferRootCommand: rawInput is not null,
                out List<Token> tokens,
                out List<string>? tokenizationErrors);

            var operation = new ParseOperation(
                tokens,
                command,
                configuration,
                tokenizationErrors,
                rawInput);

            return operation.Parse();
        }

        private enum Boundary
        {
            TokenStart,
            WordEnd,
            QuoteStart,
            QuoteEnd
        }
    }
}
