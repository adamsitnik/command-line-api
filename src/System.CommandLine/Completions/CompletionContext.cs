// Copyright (c) .NET Foundation and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.CommandLine.Parsing;
using System.Linq;

namespace System.CommandLine.Completions
{
    /// <summary>
    /// Supports command line completion operations.
    /// </summary>
    public class CompletionContext
    {
        private static CompletionContext? _empty;

        internal CompletionContext(ParseResult parseResult) : this(parseResult, GetWordToComplete(parseResult))
        {
        }

        internal CompletionContext(ParseResult parseResult, string wordToComplete)
        {
            ParseResult = parseResult;
            WordToComplete = wordToComplete;
        }

        /// <summary>
        /// The text of the word to be completed, if any.
        /// </summary>
        public string WordToComplete { get; }

        /// <summary>
        /// The parse result for which completions are being requested.
        /// </summary>
        public ParseResult ParseResult { get; }

        /// <summary>
        /// Gets an empty CompletionContext.
        /// </summary>
        /// <remarks>Can be used for testing purposes.</remarks>
        public static CompletionContext Empty => _empty ??= new CompletionContext(ParseResult.Empty());

        internal bool IsEmpty => ReferenceEquals(this, _empty);

        /// <summary>
        /// Gets the last token that is not a directive, which holds the command line text to complete.
        /// </summary>
        internal static Token? LastNonDirectiveToken(ParseResult parseResult) =>
            parseResult.Tokens.LastOrDefault(t => t.Type != TokenType.Directive);

        /// <summary>
        /// Gets the text to be matched for completion, which can be used to filter a list of completions.
        /// </summary>
        /// <param name="parseResult">A parse result.</param>
        /// <param name="position">The position within the raw input, if available, at which to provide completions.</param>
        /// <returns>A string containing the user-entered text to be matched for completions.</returns>
        protected static string GetWordToComplete(
            ParseResult parseResult,
            int? position = null)
        {
            if (parseResult.CommandLineText is { } rawInput)
            {
                return GetWordAtPosition(parseResult, rawInput, position ?? rawInput.Length).Word;
            }

            Token? lastToken = LastNonDirectiveToken(parseResult);
            return parseResult.UnmatchedTokens.Count > 0 || lastToken?.Type == TokenType.Argument
                ? lastToken?.Value ?? ""
                : "";
        }

        internal static (string Word, int WordIndex) GetWordAtPosition(ParseResult parseResult, string input, int position)
        {
            int wordIndex = 0;
            foreach (var word in parseResult.CompletionWords ?? CommandLineParser.SplitCommandLineWithSpans(input))
            {
                if (position < word.Start)
                {
                    break;
                }
                if (position <= word.End)
                {
                    return (word.Value, wordIndex);
                }
                wordIndex++;
            }

            return ("", -1);
        }
    }
}