// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.CommandLine.Completions;
using System.CommandLine.StaticCompletions.Shells;

namespace System.CommandLine.StaticCompletions.Tests;

public class BashShellExecutionTests(BashTool bash) : ShellExecutionTestBase, IClassFixture<BashTool>
{
    [BashFact]
    public async Task Preserves_static_and_dynamic_candidates_without_evaluation()
    {
        using var fixture = new CompletionExecutable();
        var command = CreateCommand(fixture.SideEffectPath);
        var generatedScript = new BashShellProvider().GenerateCompletions(command);
        var script = $$"""
            {{generatedScript}}
            COMP_WORDS=(completion-test-command "")
            COMP_CWORD=1
            COMP_LINE='completion-test-command '
            COMP_POINT=${#COMP_LINE}
            _completion_test_command
            # bash inserts each reply as typed text, so it must parse as exactly one shell word
            for reply in "${COMPREPLY[@]}"; do
                eval "inserted=($reply)"
                (( ${#inserted[@]} == 1 )) || exit 3
                printf '%s\x1e' "${inserted[0]}"
            done
            """.Replace("\r\n", "\n");

        var result = await RunShell(bash.Path, ["--noprofile", "--norc", "-c", script], fixture.DirectoryPath);

        result.ExitCode.Should().Be(0, result.StandardError);
        result.StandardError.Should().BeEmpty();
        ParseRecords(result.StandardOutput).Should().BeEquivalentTo(
            ExpectedStaticCandidates(fixture.SideEffectPath)
                .Concat(ExpectedDynamicCandidates(fixture.SideEffectPath))
                .Distinct());
        File.Exists(fixture.SideEffectPath).Should().BeFalse();
    }

    [BashFact]
    public async Task Preserves_dynamic_insertions_even_when_they_do_not_start_with_the_quoted_prefix()
    {
        using var fixture = new CompletionExecutable();
        var command = new Command("completion-test-command")
        {
            new Argument<string>("dynamic") { IsDynamic = true }
        };
        var generatedScript = new BashShellProvider().GenerateCompletions(command);
        var script = $$"""
            {{generatedScript}}
            completion-test-command() {
                [[ $DOTNET_SUGGEST_SHELL == bash ]] || return 1
                command completion-test-command "$@"
                printf '%s\n' 'say "hi"' 'bang!missing_event' "'leading" '!bang' '\$(touch {{fixture.SideEffectPath}})' 'trailing\' '\"hello' 'back\\slash'
            }
            set -o history -H
            for quote in "'" '"'; do
                COMP_WORDS=(completion-test-command "${quote}dyn")
                COMP_CWORD=1
                COMP_LINE="completion-test-command ${quote}dyn"
                COMP_POINT=${#COMP_LINE}
                _completion_test_command
                for reply in "${COMPREPLY[@]}"; do
                    # Readline elides an inserted leading quote that matches the open quote
                    inserted_reply=$reply
                    [[ $inserted_reply == "$quote"* ]] && inserted_reply=${inserted_reply#"$quote"}
                    # readline closes the quote only when the inserted text does not end with it
                    closing=$quote
                    [[ $inserted_reply == *"$quote" ]] && closing=''
                    # an interactive shell history-expands the inserted text before parsing it
                    history -p "$quote$inserted_reply$closing" >/dev/null || exit 4
                    eval "inserted=($quote$inserted_reply$closing)"
                    (( ${#inserted[@]} == 1 )) || exit 3
                    printf '%s\x1e' "${inserted[0]}"
                done
            done
            """.Replace("\r\n", "\n");

        var result = await RunShell(bash.Path, ["--noprofile", "--norc", "-c", script], fixture.DirectoryPath);

        result.ExitCode.Should().Be(0, result.StandardError);
        result.StandardError.Should().BeEmpty();
        var expected = ExpectedDynamicCandidates(fixture.SideEffectPath)
            .Concat(["say \"hi\"", "bang!missing_event", "'leading", "!bang", $"\\$(touch {fixture.SideEffectPath})", "trailing\\", "\\\"hello", "back\\\\slash"]);
        ParseRecords(result.StandardOutput).Should().BeEquivalentTo(expected.Concat(expected));
        File.Exists(fixture.SideEffectPath).Should().BeFalse();
    }

    [BashFact]
    public async Task Inserts_only_the_text_that_readline_replaces()
    {
        using var fixture = new CompletionExecutable();
        var command = new Command("completion-test-command")
        {
            new Argument<string>("dynamic") { IsDynamic = true }
        };
        var generatedScript = new BashShellProvider().GenerateCompletions(command);
        var script = $$"""
            {{generatedScript}}
            completion-test-command() {
                printf '%s\n' 'http://example.com' 'key=value' 'foobar' 'user@host' 'other'
            }
            # readline replaces only the text after the last COMP_WORDBREAKS character or open quote, but keeps a '@' break
            complete_line() {
                COMP_LINE=$1
                COMP_POINT=${#COMP_LINE}
                shift
                COMP_WORDS=(completion-test-command "$@")
                COMP_CWORD=$((${#COMP_WORDS[@]} - 1))
                _completion_test_command
                printf '%s\x1e' "${COMPREPLY[@]}" '|'
            }
            complete_line 'completion-test-command http://ex' http : //ex
            complete_line 'completion-test-command http:' http :
            complete_line 'completion-test-command key=va' key = va
            complete_line 'completion-test-command foo"ba' 'foo"ba'
            complete_line 'completion-test-command user@ho' user @ ho
            """.Replace("\r\n", "\n");

        var result = await RunShell(bash.Path, ["--noprofile", "--norc", "-c", script], fixture.DirectoryPath);

        result.ExitCode.Should().Be(0, result.StandardError);
        result.StandardError.Should().BeEmpty();
        ParseRecords(result.StandardOutput).Should().Equal(
            "//example.com", "|", "//example.com", "|", "value", "|", "bar", "|", "@host", "|");
    }

    [BashFact]
    public async Task Completes_option_values_after_word_break_characters()
    {
        using var fixture = new CompletionExecutable();
        var option = new Option<string>("--url");
        option.CompletionSources.Add(["http://alpha", "http://beta"]);
        var generatedScript = new BashShellProvider().GenerateCompletions(
            new Command("completion-test-command") { option });
        var script = $$"""
            {{generatedScript}}
            COMP_WORDS=(completion-test-command --url http : //al)
            COMP_CWORD=4
            COMP_LINE='completion-test-command --url http://al'
            COMP_POINT=${#COMP_LINE}
            _completion_test_command
            printf '%s\x1e' "${COMPREPLY[@]}"
            COMP_LINE='completion-test-command --url   http://al'
            COMP_POINT=${#COMP_LINE}
            _completion_test_command
            printf '%s\x1e' "${COMPREPLY[@]}"
            """.Replace("\r\n", "\n");

        var result = await RunShell(bash.Path, ["--noprofile", "--norc", "-c", script], fixture.DirectoryPath);

        result.ExitCode.Should().Be(0, result.StandardError);
        result.StandardError.Should().BeEmpty();
        ParseRecords(result.StandardOutput).Should().Equal("//alpha", "//alpha");
    }

    [BashFact]
    public async Task Matches_static_labels_and_inserts_completion_text()
    {
        using var fixture = new CompletionExecutable();
        var argument = new Argument<string>("value");
        argument.CompletionSources.Add(_ =>
        [
            new CompletionItem(label: "blue", insertText: "azure"),
            new CompletionItem(label: "a", insertText: "b"),
            new CompletionItem(label: "b", insertText: "WRONG"),
            new CompletionItem(label: "same", insertText: "first"),
            new CompletionItem(label: "same", insertText: "second"),
            new CompletionItem(label: "back\\slash"),
            new CompletionItem(label: "single'quote")
        ]);
        var option = new Option<string>("--color");
        option.CompletionSources.Add(_ =>
        [
            new CompletionItem(label: "red", insertText: "crimson"),
            new CompletionItem(label: "a", insertText: "b"),
            new CompletionItem(label: "b", insertText: "WRONG"),
            new CompletionItem(label: "same", insertText: "first"),
            new CompletionItem(label: "same", insertText: "second")
        ]);
        var generatedScript = new BashShellProvider().GenerateCompletions(
            new Command("completion-test-command") { argument, option });
        var script = $$"""
            {{generatedScript}}
            COMP_WORDS=(completion-test-command bl)
            COMP_CWORD=1
            COMP_LINE='completion-test-command bl'
            COMP_POINT=${#COMP_LINE}
            _completion_test_command
            printf '%s\x1e' "${COMPREPLY[@]}"
            COMP_WORDS=(completion-test-command a)
            COMP_LINE='completion-test-command a'
            COMP_POINT=${#COMP_LINE}
            _completion_test_command
            printf '%s\x1e' "${COMPREPLY[@]}"
            COMP_WORDS=(completion-test-command sa)
            COMP_LINE='completion-test-command sa'
            COMP_POINT=${#COMP_LINE}
            _completion_test_command
            printf '%s\x1e' "${COMPREPLY[@]}"
            COMP_WORDS=(completion-test-command "'back\\s")
            COMP_LINE="completion-test-command 'back\\s"
            COMP_POINT=${#COMP_LINE}
            _completion_test_command
            printf '%s\x1e' "${COMPREPLY[@]}"
            COMP_WORDS=(completion-test-command "'single")
            COMP_LINE="completion-test-command 'single"
            COMP_POINT=${#COMP_LINE}
            _completion_test_command
            printf '%s\x1e' "${COMPREPLY[@]}"
            COMP_WORDS=(completion-test-command --color re)
            COMP_CWORD=2
            COMP_LINE='completion-test-command --color re'
            COMP_POINT=${#COMP_LINE}
            _completion_test_command
            printf '%s\x1e' "${COMPREPLY[@]}"
            COMP_WORDS=(completion-test-command --color a)
            COMP_LINE='completion-test-command --color a'
            COMP_POINT=${#COMP_LINE}
            _completion_test_command
            printf '%s\x1e' "${COMPREPLY[@]}"
            COMP_WORDS=(completion-test-command --color sa)
            COMP_LINE='completion-test-command --color sa'
            COMP_POINT=${#COMP_LINE}
            _completion_test_command
            printf '%s\x1e' "${COMPREPLY[@]}"
            """.Replace("\r\n", "\n");

        var result = await RunShell(bash.Path, ["--noprofile", "--norc", "-c", script], fixture.DirectoryPath);

        result.ExitCode.Should().Be(0, result.StandardError);
        result.StandardError.Should().BeEmpty();
        ParseRecords(result.StandardOutput).Should().Equal(
            "azure",
            "b",
            "first",
            "second",
            "back\\slash",
            "single'\\''quote",
            "crimson",
            "b",
            "first",
            "second");
    }

    [BashFact]
    public async Task Preserves_static_option_candidates_without_evaluation()
    {
        using var fixture = new CompletionExecutable();
        var candidates = ExpectedStaticCandidates(fixture.SideEffectPath)
            .Concat(["line\r\nbreak", "tab\tvalue", "a,b"])
            .ToArray();
        var option = new Option<string>("--option");
        option.CompletionSources.Add(_ => candidates.Select(value => new CompletionItem(value)));
        var generatedScript = new BashShellProvider().GenerateCompletions(
            new Command("completion-test-command") { option });
        var script = $$"""
            {{generatedScript}}
            COMP_WORDS=(completion-test-command --option "")
            COMP_CWORD=2
            COMP_LINE='completion-test-command --option '
            COMP_POINT=${#COMP_LINE}
            _completion_test_command
            [[ " ${COMPREPLY[*]} " == *' a,b '* ]] || exit 4
            # bash inserts each reply as typed text, so it must parse as exactly one shell word
            for reply in "${COMPREPLY[@]}"; do
                eval "inserted=($reply)"
                (( ${#inserted[@]} == 1 )) || exit 3
                printf '%s\x1e' "${inserted[0]}"
            done
            """.Replace("\r\n", "\n");

        var result = await RunShell(bash.Path, ["--noprofile", "--norc", "-c", script], fixture.DirectoryPath);

        result.ExitCode.Should().Be(0, result.StandardError);
        result.StandardError.Should().BeEmpty();
        ParseRecords(result.StandardOutput).Should().BeEquivalentTo(
            ExpectedStaticCandidates(fixture.SideEffectPath).Concat(["line break", "tab value", "a,b"]));
        File.Exists(fixture.SideEffectPath).Should().BeFalse();
    }

    [BashFact]
    public async Task Quotes_static_candidates_for_open_and_closed_quotes()
    {
        using var fixture = new CompletionExecutable();
        var option = new Option<string>("--option");
        option.CompletionSources.Add(_ => ExpectedStaticCandidates(fixture.SideEffectPath).Select(value => new CompletionItem(value)));
        var generatedScript = new BashShellProvider().GenerateCompletions(
            new Command("completion-test-command") { option });
        var script = $$"""
            {{generatedScript}}
            for quote in "'" '"'; do
                COMP_WORDS=(completion-test-command --option "$quote")
                COMP_CWORD=2
                COMP_LINE="completion-test-command --option $quote"
                COMP_POINT=${#COMP_LINE}
                _completion_test_command
                # bash inserts each reply after the open quote, so the quoted reply must parse as exactly one shell word;
                # readline closes the quote only when the inserted text does not end with it
                for reply in "${COMPREPLY[@]}"; do
                    closing=$quote
                    [[ $reply == *"$quote" ]] && closing=''
                    eval "inserted=($quote$reply$closing)"
                    (( ${#inserted[@]} == 1 )) || exit 3
                    printf '%s\x1e' "${inserted[0]}"
                done
            done
            COMP_WORDS=(completion-test-command --option '"static"')
            COMP_LINE='completion-test-command --option "static"'
            COMP_POINT=${#COMP_LINE}
            _completion_test_command
            for reply in "${COMPREPLY[@]}"; do
                eval "inserted=($reply)"
                (( ${#inserted[@]} == 1 )) || exit 3
                printf '%s\x1e' "${inserted[0]}"
            done
            """.Replace("\r\n", "\n");

        var result = await RunShell(bash.Path, ["--noprofile", "--norc", "-c", script], fixture.DirectoryPath);

        result.ExitCode.Should().Be(0, result.StandardError);
        result.StandardError.Should().BeEmpty();
        var expected = ExpectedStaticCandidates(fixture.SideEffectPath);
        ParseRecords(result.StandardOutput).Should().BeEquivalentTo(
            expected.Concat(expected).Concat(expected.Where(value => value.StartsWith("static", StringComparison.Ordinal))));
        File.Exists(fixture.SideEffectPath).Should().BeFalse();
    }
}