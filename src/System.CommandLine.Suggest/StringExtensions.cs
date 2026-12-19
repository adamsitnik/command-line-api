// Copyright (c) .NET Foundation and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;

namespace System.CommandLine.Suggest
{
    internal static class StringExtensions
    {
        public static string QuoteArgument(this string value)
        {
            var argument = new StringBuilder().Append('"');
            int backslashes = 0;
            foreach (char character in value)
            {
                if (character == '\\')
                {
                    backslashes++;
                    continue;
                }

                if (character == '"')
                {
                    argument.Append('\\', backslashes).Append('\\');
                }

                argument.Append('\\', backslashes).Append(character);
                backslashes = 0;
            }

            // Double backslashes before the closing quote, just as before an embedded quote.
            return argument.Append('\\', backslashes).Append('\\', backslashes).Append('"').ToString();
        }
    }
}
