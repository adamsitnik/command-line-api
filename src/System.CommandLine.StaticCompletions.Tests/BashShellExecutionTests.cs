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
    public async Task Preserves_dynamic_candidates_with_open_quoted_prefixes()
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
            }
            for quote in "'" '"'; do
                COMP_WORDS=(completion-test-command "${quote}dyn")
                COMP_CWORD=1
                COMP_LINE="completion-test-command ${quote}dyn"
                COMP_POINT=${#COMP_LINE}
                _completion_test_command
                for reply in "${COMPREPLY[@]}"; do
                    eval "inserted=($quote$reply$quote)"
                    (( ${#inserted[@]} == 1 )) || exit 3
                    printf '%s\x1e' "${inserted[0]}"
                done
            done
            """.Replace("\r\n", "\n");

        var result = await RunShell(bash.Path, ["--noprofile", "--norc", "-c", script], fixture.DirectoryPath);

        result.ExitCode.Should().Be(0, result.StandardError);
        result.StandardError.Should().BeEmpty();
        var expected = ExpectedDynamicCandidates(fixture.SideEffectPath)
            .Where(value => value.StartsWith("dynamic", StringComparison.Ordinal));
        ParseRecords(result.StandardOutput).Should().BeEquivalentTo(expected.Concat(expected));
        File.Exists(fixture.SideEffectPath).Should().BeFalse();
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
                # bash inserts each reply after the open quote, so the quoted reply must parse as exactly one shell word
                for reply in "${COMPREPLY[@]}"; do
                    eval "inserted=($quote$reply$quote)"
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