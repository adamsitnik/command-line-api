// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.CommandLine.Completions;
using System.CommandLine.StaticCompletions.Shells;

namespace System.CommandLine.StaticCompletions.Tests;

public class PowerShellShellExecutionTests(PowerShellTool powershell)
    : ShellExecutionTestBase, IClassFixture<PowerShellTool>
{
    [PowerShellFact]
    public async Task Preserves_candidates_and_treats_wildcard_prefixes_literally()
    {
        using var fixture = new CompletionExecutable();
        var cursorPosition = "completion-test-command ".Length;
        var candidates = await Complete(fixture, CreateCommand(fixture.SideEffectPath), $$"""
            $literalPrefixMatches = [System.Management.Automation.CommandCompletion]::CompleteInput(
                'completion-test-command [',
                {{cursorPosition + 1}},
                $null).CompletionMatches
            if ($literalPrefixMatches.Count -ne 1 -or
                $literalPrefixMatches[0].CompletionText -cne "'[literal'") {
                throw 'PowerShell did not treat the completion prefix as literal text.'
            }
            """);

        candidates.Should().BeEquivalentTo(
            ExpectedStaticCandidates(fixture.SideEffectPath).Concat(ExpectedDynamicCandidates(fixture.SideEffectPath)));
        File.Exists(fixture.SideEffectPath).Should().BeFalse();
    }

    [PowerShellFact]
    public async Task Quotes_candidates_that_PowerShell_parses_as_syntax()
    {
        using var fixture = new CompletionExecutable();
        string[] values = ["~", "~/path", "]value", "--%", "-name:", "value:description", "*.txt", "file?.txt", "alice@example.com"];
        var argument = new Argument<string>("static");
        argument.CompletionSources.Add(_ => values.Select(value => new CompletionItem(value)));

        var candidates = await Complete(fixture, new Command("completion-test-command") { argument }, """
            foreach ($match in $completion.CompletionMatches) {
                if ($match.ListItemText -cin @('*.txt', 'file?.txt') -and
                    $match.CompletionText -cne ("'" + $match.ListItemText + "'")) {
                    throw 'A native-command glob was not quoted.'
                }
                if ($match.ListItemText -ceq 'alice@example.com' -and $match.CompletionText -cne $match.ListItemText) {
                    throw 'A bare word was quoted.'
                }
            }
            """);

        candidates.Should().BeEquivalentTo(values);
    }

    /// <summary>
    /// Completes <c>completion-test-command </c> with the generated script, checks that each completion text parses as
    /// one literal argument, and returns the argument values. <paramref name="additionalScript"/> runs afterwards.
    /// </summary>
    private async Task<string[]> Complete(CompletionExecutable fixture, Command command, string additionalScript = "")
    {
        var generatedScript = new PowerShellShellProvider().GenerateCompletions(command);
        var cursorPosition = "completion-test-command ".Length;
        var script = $$"""
            {{generatedScript}}
            $completion = [System.Management.Automation.CommandCompletion]::CompleteInput(
                'completion-test-command ',
                {{cursorPosition}},
                $null)
            foreach ($match in $completion.CompletionMatches) {
                $tokens = $null
                $errors = $null
                $parsed = [System.Management.Automation.Language.Parser]::ParseInput(
                    'completion-test-command ' + $match.CompletionText, [ref]$tokens, [ref]$errors)
                $command = $parsed.Find({ param($node) $node -is [System.Management.Automation.Language.CommandAst] }, $true)
                if ($errors.Count -ne 0 -or $command.CommandElements.Count -ne 2 -or
                    $command.CommandElements[1] -isnot [System.Management.Automation.Language.StringConstantExpressionAst]) {
                    throw "Completion text $($match.CompletionText) did not parse as one literal argument."
                }
                [Console]::Out.Write($command.CommandElements[1].Value)
                [Console]::Out.Write([char]0x1e)
            }
            {{additionalScript}}
            """;

        var result = await RunShell(
            powershell.Path,
            ["-NoProfile", "-NonInteractive", "-Command", script],
            fixture.DirectoryPath);

        result.ExitCode.Should().Be(0, result.StandardError);
        return ParseRecords(result.StandardOutput);
    }
}