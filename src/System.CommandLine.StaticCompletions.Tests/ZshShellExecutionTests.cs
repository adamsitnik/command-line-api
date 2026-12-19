// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.CommandLine.StaticCompletions.Shells;
using System.CommandLine.Completions;

namespace System.CommandLine.StaticCompletions.Tests;

public class ZshShellExecutionTests(ZshTool zsh, ExpectTool expect)
    : ShellExecutionTestBase, IClassFixture<ZshTool>, IClassFixture<ExpectTool>
{
    [ZshExpectFact]
    public async Task Preserves_dynamic_candidates_without_evaluation()
    {
        using var fixture = new CompletionExecutable();
        var command = new Command("completion-test-command")
        {
            new Argument<string>("dynamic") { IsDynamic = true }
        };

        var (candidates, originalArgs) = await Complete(fixture, new ZshShellProvider().GenerateCompletions(command));

        candidates.Should().BeEquivalentTo(
            ExpectedDynamicCandidates(fixture.SideEffectPath),
            options => options.WithStrictOrdering());
        originalArgs.Should().StartWith("completion-test-command");
        File.Exists(fixture.SideEffectPath).Should().BeFalse();
    }

    [ZshExpectFact]
    public async Task Preserves_static_candidates_without_evaluation()
    {
        using var fixture = new CompletionExecutable();
        string[] values = [$"$(touch {fixture.SideEffectPath})", "key:value", @"back\slash", @"trailing\"];
        var argument = new Argument<string>("static");
        argument.CompletionSources.Add(_ => values.Select(value =>
            new CompletionItem(label: value, documentation: "description ' \" $ ` \\ \n second line")));
        var command = new Command("completion-test-command") { argument };

        var (candidates, _) = await Complete(fixture, new ZshShellProvider().GenerateCompletions(command));

        candidates.Should().BeEquivalentTo(values);
        File.Exists(fixture.SideEffectPath).Should().BeFalse();
    }

    [ZshExpectFact]
    public Task Preserves_undescribed_static_option_candidates() =>
        PreservesStaticOptionCandidates(value => new CompletionItem(value));

    [ZshExpectFact]
    public Task Preserves_described_static_option_candidates() =>
        PreservesStaticOptionCandidates(value => new CompletionItem(value, documentation: "description: with colon"));

    private async Task PreservesStaticOptionCandidates(Func<string, CompletionItem> createItem)
    {
        using var fixture = new CompletionExecutable();
        string[] values = [$"$(touch {fixture.SideEffectPath})", "key:value", @"back\:slash", @"back\slash", @"trailing\", "it's", @"x'\:y"];
        var option = new Option<string>("--option");
        option.CompletionSources.Add(_ => values.Select(createItem));
        var command = new Command("completion-test-command") { option };

        var (candidates, _) = await Complete(
            fixture, new ZshShellProvider().GenerateCompletions(command), "completion-test-command --option ");

        candidates.Should().BeEquivalentTo(values);
        File.Exists(fixture.SideEffectPath).Should().BeFalse();
    }

    [ZshExpectFact]
    public async Task Passes_options_to_dynamic_completions()
    {
        using var fixture = new CompletionExecutable();
        var command = new Command("completion-test-command")
        {
            new Option<bool>("--flag"),
            new Option<string>("--dynamic") { IsDynamic = true }
        };

        var (candidates, originalArgs) = await Complete(
            fixture, new ZshShellProvider().GenerateCompletions(command), "completion-test-command --flag --dynamic ");

        candidates.Should().BeEquivalentTo(ExpectedDynamicCandidates(fixture.SideEffectPath));
        originalArgs.Should().Be("completion-test-command --flag --dynamic ");
    }

    /// <summary>
    /// Sources <paramref name="generatedScript"/> in an interactive zsh, types <paramref name="input"/>, presses Tab, and returns
    /// the values that the completion system passes to <c>compadd</c> after its <c>-</c> or <c>--</c> separator
    /// (expanding array names when <c>-a</c> is given),
    /// together with <c>$original_args</c> at that point.
    /// </summary>
    private async Task<(string[] Candidates, string OriginalArgs)> Complete(
        CompletionExecutable fixture, string generatedScript, string input = "completion-test-command ")
    {
        var generatedScriptPath = fixture.WriteFile("completion.zsh", generatedScript);
        var capturedCompletionsPath = Path.Combine(fixture.DirectoryPath, "zsh-completions");
        var capturedArgsPath = Path.Combine(fixture.DirectoryPath, "zsh-original-args");
        var script = $$$"""
            set timeout 10
            spawn -noecho {{{zsh.Path}}} -f
            expect "% "
            send -- {PS1=$(printf '\035')}
            send "\r"
            expect "\035"
            send -- {autoload -Uz compinit; compinit -D}
            send "\r"
            expect "\035"
            send -- {source {{{generatedScriptPath}}}}
            send "\r"
            expect "\035"
            send -- {compadd() { local i n arrays=0; for (( i = 1; i <= $#; i++ )); do [[ ${argv[i]} == -a ]] && arrays=1; if [[ ${argv[i]} == (-|--) ]]; then print -rn -- "$original_args" > {{{capturedArgsPath}}}; if (( arrays )); then for n in "${(@)argv[i+1,-1]}"; do printf '%s\x1e' "${(@P)n}"; done > {{{capturedCompletionsPath}}}; else printf '%s\x1e' "${(@)argv[i+1,-1]}" > {{{capturedCompletionsPath}}}; fi; return 0; fi; done; return 1; }}
            send "\r"
            expect "\035"
            send -- {{{{input}}}}
            send "\t"
            for {set attempt 0} {$attempt < 100} {incr attempt} {
                if {[file exists {{{capturedCompletionsPath}}}]} {
                    break
                }
                after 10
            }
            send "\003"
            send -- {exit}
            send "\r"
            expect eof
            """;

        var result = await RunShell(expect.Path, ["-c", script], fixture.DirectoryPath);

        result.ExitCode.Should().Be(0, result.StandardError);
        File.Exists(capturedCompletionsPath).Should().BeTrue(result.StandardOutput);
        return (ParseRecords(File.ReadAllText(capturedCompletionsPath)), File.ReadAllText(capturedArgsPath));
    }
}