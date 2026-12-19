// Copyright (c) .NET Foundation and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.CommandLine.Parsing;
using System.Linq;
using System.Text;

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
            Token? lastToken = LastNonDirectiveToken(parseResult);

            string? textToMatch = null;
            string? rawInput = parseResult.CommandLineText;

            if (rawInput is not null)
            {
                if (position is not null)
                {
                    if (position > rawInput.Length)
                    {
                        rawInput += ' ';
                        position = Math.Min(rawInput.Length, position.Value);
                    }
                }
                else
                {
                    position = rawInput.Length;
                }
            }
            else if (lastToken is not null)
            {
                position = null;
                textToMatch = lastToken.Value;
            }

            if (string.IsNullOrWhiteSpace(rawInput))
            {
                if (parseResult.UnmatchedTokens.Count > 0 ||
                    lastToken?.Type == TokenType.Argument)
                {
                    return textToMatch ?? "";
                }
            }
            else
            {
                int positionValue = position!.Value;
                return GetWordAtPosition(rawInput!, positionValue).Word;
            }

            return "";
        }

        internal static (string Word, int WordIndex, bool WasQuoted) GetWordAtPosition(string input, int position)
        {
            if (position > input.Length)
            {
                input += ' ';
                position = Math.Min(input.Length, position);
            }

            var word = new StringBuilder();
            char quote = '\0';
            int wordIndex = 0;
            bool inWord = false;
            bool wasQuoted = false;

            for (int i = 0; i < input.Length; i++)
            {
                char character = input[i];

                if (char.IsWhiteSpace(character) && quote == '\0')
                {
                    if (i >= position)
                    {
                        break;
                    }

                    if (inWord)
                    {
                        wordIndex++;
                        inWord = false;
                    }

                    word.Clear();
                    wasQuoted = false;
                    continue;
                }

                inWord = true;

                if (quote == '\0' && character is '\'' or '"')
                {
                    quote = character;
                    wasQuoted = true;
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

            return (word.ToString(), inWord ? wordIndex : -1, wasQuoted);
        }
    }
}