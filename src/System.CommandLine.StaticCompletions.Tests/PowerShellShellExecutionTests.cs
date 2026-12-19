// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.CommandLine.StaticCompletions.Shells;

namespace System.CommandLine.StaticCompletions.Tests;

public class PowerShellShellExecutionTests(PowerShellTool powershell)
    : ShellExecutionTestBase, IClassFixture<PowerShellTool>
{
    [PowerShellFact]
    public async Task Preserves_candidates_and_treats_wildcard_prefixes_literally()
    {
        using var fixture = new CompletionExecutable();
        var generatedScript = new PowerShellShellProvider().GenerateCompletions(CreateCommand(fixture.SideEffectPath));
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
            $literalPrefixMatches = [System.Management.Automation.CommandCompletion]::CompleteInput(
                'completion-test-command [',
                {{cursorPosition + 1}},
                $null).CompletionMatches
            if ($literalPrefixMatches.Count -ne 1 -or
                $literalPrefixMatches[0].CompletionText -ne '[literal') {
                throw 'PowerShell did not treat the completion prefix as literal text.'
            }
            """;

        var result = await RunShell(
            powershell.Path,
            ["-NoProfile", "-NonInteractive", "-Command", script],
            fixture.DirectoryPath);

        result.ExitCode.Should().Be(0, result.StandardError);
        ParseRecords(result.StandardOutput).Should().BeEquivalentTo(
            ExpectedStaticCandidates(fixture.SideEffectPath).Concat(ExpectedDynamicCandidates(fixture.SideEffectPath)));
        File.Exists(fixture.SideEffectPath).Should().BeFalse();
    }
}
