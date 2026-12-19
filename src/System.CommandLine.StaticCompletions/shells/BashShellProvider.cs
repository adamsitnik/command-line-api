// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.CodeDom.Compiler;
using System.CommandLine.Completions;
using System.CommandLine.StaticCompletions.Resources;
using static System.CommandLine.StaticCompletions.ShellText;

namespace System.CommandLine.StaticCompletions.Shells;

public class BashShellProvider : IShellProvider
{
    public string ArgumentName => ShellNames.Bash;

    public string Extension => "sh";

    public string HelpDescription => Strings.BashShellProvider_HelpDescription;

    // override the ToString method to return the argument name so that CLI help is cleaner for 'default' values
    public override string ToString() => ArgumentName;

    public string GenerateCompletions(Command command)
    {
        var initialFunctionName = command.FunctionName().MakeSafeFunctionName();
        using var textWriter = new StringWriter { NewLine = "\n" };
        using var writer = new IndentedTextWriter(textWriter);
        writer.WriteLine("#!/usr/bin/env bash");
        writer.WriteLine();
        GenerateCommandsCompletions([], command, isNestedCommand: false, writer);
        writer.WriteLine();
        writer.WriteLine();
        // register the root function as the completion function (-F) for the binary name
        writer.Write($"complete -F {initialFunctionName} {command.Name}");
        writer.Flush();
        return textWriter.ToScript();
    }

    private void GenerateCommandsCompletions(
        string[] parentCommandNames,
        Command command,
        bool isNestedCommand,
        IndentedTextWriter writer)
    {
        var functionName = command.FunctionName(parentCommandNames).MakeSafeFunctionName();

        // Each nested function receives the index in COMP_WORDS of its own command word as $1.
        // dollarOne is that index, and subcommandArgument is the index passed to a subcommand's function.
        var dollarOne = !isNestedCommand ? "1" : "$1";
        var subcommandArgument = !isNestedCommand ? "2" : "$(($1+1))";

        // generate the words for options and subcommands
        var visibleSubcommands = command.Subcommands.Where(c => !c.Hidden).ToArray();
        var completionWords = new List<CompletionItem>();
        foreach (var subcommand in visibleSubcommands)
        {
            completionWords.Add(new(subcommand.Name));
        }
        // notably, do not generate completions for all option aliases - since a user is tab-completing we can use the longest forms
        foreach (var option in command.HierarchicalOptions())
        {
            completionWords.Add(new(option.Name));
        }
        var hasDynamicArguments = false;
        foreach (var argument in command.Arguments)
        {
            if (argument.Hidden)
            {
                continue;
            }

            if (argument.IsDynamic)
            {
                hasDynamicArguments = true;
                continue;
            }

            foreach (var completion in argument.GetCompletions(CompletionContext.Empty))
            {
                completionWords.Add(completion);
            }
        }

        // write the overall completion function shell
        writer.WriteLine($"{functionName}() {{");
        writer.WriteLine();
        writer.Indent++;

        WriteState(writer);
        writer.WriteLine();

        // fill in a set of completions for all of the subcommands and flag options for the top-level command
        WriteCompletionValues(completionWords, writer);
        writer.WriteLine();

        // emit a short-circuit for when the first argument index (COMP_CWORD) is 1 (the top-level command word)
        // in this short-circuit we'll just use the choices we set up above in $opts
        writer.WriteLine($"""if [[ $COMP_CWORD == "{dollarOne}" ]]; then""");
        writer.Indent++;
        writer.WriteLine(CompletionValuesPrompt);
        if (hasDynamicArguments)
        {
            writer.WriteLine(DynamicChoicesPrompt);
        }
        writer.WriteLine(DeduplicatePrompt);
        writer.WriteLine("return");
        writer.Indent--;
        writer.WriteLine("fi");
        writer.WriteLine();

        // generate how to handle completions for options or flags
        WriteOptionHandlers(command, writer);

        // finally subcommand completions - these are going to emit calls to subcommand completion functions that we'll emit at the end of this method
        if (visibleSubcommands.Length > 0)
        {
            writer.WriteLine($"case ${{COMP_WORDS[{dollarOne}]}} in");
            writer.Indent++;
            foreach (var subcommand in visibleSubcommands)
            {
                writer.WriteLine($"({subcommand.Name})");
                writer.Indent++;
                writer.WriteLine($"{functionName}_{subcommand.Name} {subcommandArgument}");
                writer.WriteLine("return");
                writer.WriteLine(";;");
                writer.WriteLine();
                writer.Indent--;
            }
            writer.Indent--;
            writer.WriteLine("esac");
            writer.WriteLine();
        }

        // write the final trailer for the overall completion script
        writer.WriteLine(CompletionValuesPrompt);
        if (hasDynamicArguments)
        {
            writer.WriteLine(DynamicChoicesPrompt);
        }
        writer.WriteLine(DeduplicatePrompt);
        writer.Indent--;
        writer.WriteLine("}");
        writer.WriteLine();

        // annnnd flush!
        string[] parentCommandNamesForSubcommands = [.. parentCommandNames, command.Name];
        foreach (var subcommand in visibleSubcommands)
        {
            GenerateCommandsCompletions(parentCommandNamesForSubcommands, subcommand, isNestedCommand: true, writer);
        }
    }

    /// <summary>
    /// Initializes the completion state at the start of each completion function:
    /// <c>prev</c> is the word before the one being completed (used to find the option whose
    /// value is being completed), and <c>COMPREPLY</c>, the array bash reads the candidates from, starts empty.
    /// </summary>
    /// <remarks>
    /// Readline replaces only the text after the last unquoted <c>COMP_WORDBREAKS</c> character, such as <c>:</c> or
    /// <c>=</c>, or after an open quote. Bash keeps a <c>@</c> or <c>$</c> break in the replaced text. The loop decodes
    /// the shell word into <c>word</c> and the part that readline keeps into <c>prefix</c>, so candidates insert only
    /// the text after <c>prefix</c>. It also finds an open quote, so a candidate can be encoded for insertion inside it.
    /// </remarks>
    private static void WriteState(IndentedTextWriter writer)
    {
        // each line is written separately so that IndentedTextWriter indents every line
        writer.WriteLine("COMPREPLY=()");
        writer.WriteLine("local line quote='' word='' prefix='' open='' char index label_index word_present=false");
        writer.WriteLine("local prev=''");
        writer.WriteLine("local -a completion_labels=() completion_values=()");
        writer.WriteLine("line=${COMP_LINE:0:COMP_POINT}");
        writer.WriteLine("for ((index = 0; index < ${#line}; index++)); do");
        writer.Indent++;
        writer.WriteLine("char=${line:index:1}");
        writer.WriteLine("""if [[ $quote == "'" ]]; then""");
        writer.Indent++;
        writer.WriteLine("""if [[ $char == "'" ]]; then quote=''; else word+=$char; fi""");
        writer.WriteLine("word_present=true");
        writer.Indent--;
        writer.WriteLine("""elif [[ $char == '\' && $((index + 1)) -lt ${#line} && ( -z $quote || ${line:index+1:1} == [\"\\\$\`] ) ]]; then""");
        writer.Indent++;
        writer.WriteLine("index=$((index + 1))");
        writer.WriteLine("word+=${line:index:1}");
        writer.WriteLine("word_present=true");
        writer.Indent--;
        writer.WriteLine("""elif [[ $char == "$quote" ]]; then""");
        writer.Indent++;
        writer.WriteLine("quote=''");
        writer.Indent--;
        writer.WriteLine("elif [[ -n $quote ]]; then");
        writer.Indent++;
        writer.WriteLine("word+=$char");
        writer.WriteLine("word_present=true");
        writer.Indent--;
        writer.WriteLine("""elif [[ $char == "'" || $char == '"' ]]; then""");
        writer.Indent++;
        writer.WriteLine("quote=$char");
        writer.WriteLine("open=$word");
        writer.WriteLine("word_present=true");
        writer.Indent--;
        writer.WriteLine("elif [[ $char == [[:space:]] ]]; then");
        writer.Indent++;
        writer.WriteLine("[[ $word_present == true ]] && prev=$word");
        writer.WriteLine("word=''");
        writer.WriteLine("prefix=''");
        writer.WriteLine("word_present=false");
        writer.Indent--;
        writer.WriteLine("else");
        writer.Indent++;
        writer.WriteLine("""[[ $char == [\$@] && $COMP_WORDBREAKS == *"$char"* ]] && prefix=$word""");
        writer.WriteLine("word+=$char");
        writer.WriteLine("word_present=true");
        writer.WriteLine("""[[ $char != [\$@] && $COMP_WORDBREAKS == *"$char"* ]] && prefix=$word""");
        writer.Indent--;
        writer.WriteLine("fi");
        writer.Indent--;
        writer.WriteLine("done");
        writer.WriteLine("[[ -n $quote ]] && prefix=$open");
    }

    /// <summary>
    /// Quotes <c>$completion</c> for insertion as typed text after the word being completed.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Outside quotes, safe bare words stay unchanged for the next <c>[suggest]</c> request.
    /// Other candidates are single-quoted as one shell word, so the Bash parser can read them back literally.</item>
    /// <item>After an open single quote, only a single quote is special, so it is written as <c>'\''</c>.</item>
    /// <item>After an open double quote, <c>\</c>, <c>$</c>, <c>`</c>, and <c>"</c> are special, so each is escaped with a backslash.
    /// A backslash does not stop history expansion of <c>!</c> there, so <c>!</c> is written as <c>"'!'"</c>.
    /// The character-by-character encoder works on Bash 3.2, where the equivalent parameter expansion does not.</item>
    /// <item>Readline closes the open quote after a single match only when the inserted text does not end with the
    /// quote character. An encoded candidate that ends with it gets the closing quote explicitly. Readline also
    /// elides a leading quote from an insertion that starts with the open quote, so the encoder duplicates it.</item>
    /// </list>
    /// The replacement strings are double-quoted, so bash treats them literally whether or not
    /// <c>patsub_replacement</c> is enabled.
    /// </remarks>
    private const string QuoteCompletionPrompt =
        """if [[ $quote == "'" ]]; then completion=${completion//\'/"'\\''"}; elif [[ $quote == '"' ]]; then local escaped='' character bang; printf -v bang '%b' '\042\047!\047\042'; for ((index = 0; index < ${#completion}; index++)); do character=${completion:index:1}; case $character in '\'|'"'|'$'|'`') escaped+="\\$character";; '!' ) escaped+=$bang;; *) escaped+=$character;; esac; done; completion=$escaped; elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then completion=${completion//\'/"'\\''"}; completion="'$completion'"; fi; if [[ -n $quote && $completion == "$quote"* ]]; then completion=$quote$completion; fi; if [[ -n $quote && $completion == *"$quote" ]]; then completion+=$quote; fi""";

    /// <summary>
    /// Adds the candidates that the application's <c>[suggest]</c> directive returns for dynamic completions.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><c>${COMP_WORDS[0]}</c> runs the binary as the user typed it, so the call works for any install location.</item>
    /// <item><c>[suggest:${COMP_POINT}]</c> passes the cursor position, and <c>${COMP_LINE}</c> passes the whole command line as one argument.</item>
    /// <item>Each output line is one candidate. <c>IFS= read -r</c> keeps spaces and backslashes, and the
    /// <c>while</c> loop adds candidates to <c>COMPREPLY</c> as data, never through word splitting or <c>eval</c>.</item>
    /// <item>The application already matches the typed word against completion labels. Do not filter the
    /// returned insertion text by the typed word again; it can differ from the matching label.</item>
    /// <item>A candidate must start with <c>prefix</c>, the decoded text that readline keeps (see
    /// <see cref="WriteState"/>), and only the text after <c>prefix</c> is inserted.</item>
    /// <item>Bash inserts <c>COMPREPLY</c> entries as typed text, so each candidate is quoted as one shell word
    /// (see <see cref="QuoteCompletionPrompt"/>).</item>
    /// <item><c>2&gt;/dev/null</c> keeps application errors out of the terminal while the user types.</item>
    /// </list>
    /// </remarks>
    private const string DynamicChoicesPrompt =
        $$"""while IFS= read -r completion; do [[ $completion == "$prefix"?* ]] && { completion=${completion#"$prefix"}; {{QuoteCompletionPrompt}}; COMPREPLY+=("$completion"); }; done < <(DOTNET_SUGGEST_SHELL=bash "${COMP_WORDS[0]}" "[suggest:${COMP_POINT}]" "${COMP_LINE}" 2>/dev/null)""";

    /// <summary>
    /// Adds static completions whose labels start with the decoded <c>word</c>, inserting only the text after
    /// <c>prefix</c> (see <see cref="WriteState"/>).
    /// </summary>
    /// <remarks>
    /// Labels and insertion values are stored in parallel Bash arrays. Iterating the labels directly avoids
    /// reparsing decoded shell text and keeps matching independent from any transformed insertion value.
    /// </remarks>
    private const string CompletionValuesPrompt =
        $$"""for label_index in "${!completion_labels[@]}"; do completion=${completion_labels[label_index]}; [[ $completion == "$word"* ]] || continue; completion=${completion_values[label_index]}; [[ $completion == "$prefix"?* ]] || continue; completion=${completion#"$prefix"}; {{QuoteCompletionPrompt}}; COMPREPLY+=("$completion"); done""";

    private static void WriteCompletionValues(IReadOnlyList<CompletionItem> completions, IndentedTextWriter writer)
    {
        var labels = completions.Select(completion => completion.Label).ToArray();
        var values = completions.Select(completion => completion.InsertText ?? completion.Label).ToArray();
        writer.WriteTemplateLine<BashSingleQuotedEscaper>($"completion_labels=({Separated(labels, Trusted(" "))})");
        writer.WriteTemplateLine<BashSingleQuotedEscaper>($"completion_values=({Separated(values, Trusted(" "))})");
    }

    private readonly struct BashSingleQuotedEscaper : IShellEscaper
    {
        public static string Quote => "'";
        public static string SpecialCharacters => "'";

        public static void WriteEscaped(TextWriter writer, char character) => writer.Write("'\\''");
    }

    /// <summary>
    /// Removes duplicate candidates from <c>COMPREPLY</c> and keeps the first occurrence of each.
    /// Static and dynamic sources can return the same value, and bash would otherwise show it twice.
    /// The comparison is a quoted string comparison, so candidates are never treated as patterns.
    /// </summary>
    private const string DeduplicatePrompt =
        """
        local -a unique_completions=()
        for completion in "${COMPREPLY[@]}"; do
            local duplicate=false
            for existing in "${unique_completions[@]}"; do
                if [[ "$existing" == "$completion" ]]; then
                    duplicate=true
                    break
                fi
            done
            if [[ "$duplicate" == false ]]; then
                unique_completions+=("$completion")
            fi
        done
        COMPREPLY=("${unique_completions[@]}")
        """;

    /// <summary>
    /// Writes a <c>case $prev in</c> block with completion handlers for the command's options.
    /// Nothing is written when no option has completions.
    /// </summary>
    private static void WriteOptionHandlers(Command command, IndentedTextWriter writer)
    {
        var wroteHeader = false;
        List<CompletionItem>? staticCompletions = null;

        foreach (var option in command.Options)
        {
            if (option.Hidden)
            {
                continue;
            }

            var isDynamic = option.IsDynamic;
            if (!isDynamic)
            {
                // do not generate completions for flags-style options - the only completion is the option's _name_
                if (option.Arity.MaximumNumberOfValues == 0)
                {
                    continue;
                }

                (staticCompletions ??= new()).Clear();
                foreach (var completion in option.GetCompletions(CompletionContext.Empty))
                {
                    staticCompletions.Add(completion);
                }

                // if no static completions are available, then don't emit anything
                if (staticCompletions.Count == 0)
                {
                    continue;
                }
            }

            if (!wroteHeader)
            {
                writer.WriteLine("case $prev in");
                writer.Indent++;
                wroteHeader = true;
            }

            // unlike the completion-options generation, for actually implementing suggestions we should be able to handle all of the options' aliases.
            // this ensures if the user manually enters an alias we can support that usage.
            writer.Write(option.Name);
            if (option.Aliases.Count > 0)
            {
                foreach (var alias in option.Names().AsSpan(1))
                {
                    writer.Write('|');
                    writer.Write(alias);
                }
            }
            writer.WriteLine(')');
            writer.Indent++;
            if (isDynamic)
            {
                // dynamic options require a call into the app for completions
                writer.WriteLine(DynamicChoicesPrompt);
            }
            else
            {
                WriteCompletionValues(staticCompletions!, writer);
                writer.WriteLine(CompletionValuesPrompt);
            }
            writer.WriteLine("return");
            writer.Indent--;
            writer.WriteLine(";;");
        }

        if (wroteHeader)
        {
            writer.Indent--;
            writer.WriteLine("esac");
            writer.WriteLine();
        }
    }
}