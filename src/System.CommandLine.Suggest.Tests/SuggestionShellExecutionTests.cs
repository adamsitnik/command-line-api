// Copyright (c) .NET Foundation and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

#nullable enable

using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace System.CommandLine.Suggest.Tests
{
    /// <summary>
    /// Verifies that the installed shell shims pass completion records to their shells as literal values.
    /// </summary>
    public class SuggestionShellExecutionTests
    {
        [ShellToolFact("bash")]
        public async Task Bash_preserves_records_without_evaluating_them()
        {
            var shim = await GetShim("bash");
            var script = $$"""
                dotnet-suggest() {
                    if [[ $1 == get ]]; then
                        case "${@: -1}" in
                            'echo bl') [[ $DOTNET_SUGGEST_SHELL == bash ]] && printf '%s\n' 'azure';;
                            'echo plain['|"echo 'plain[") printf '%s\n' 'plain[bracket]';;
                            'echo http://ex'|'echo http:') printf '%s\n' 'http://example.com' 'other:value';;
                            "echo 'qu") printf '%s\n' "quoted'";;
                            'echo "ba') printf '%s\n' 'bang!x';;
                            "echo '") printf '%s\n' "'leading";;
                            'echo "') printf '%s\n' '!bang';;
                            *) printf '%s\n' 'plain space' "plain'quote" 'plain\backslash' 'plain[bracket]' '$(printf EXECUTED >&2)' '-leading' 'a,b';;
                        esac
                    else
                        printf '%s\n' echo
                    fi
                }
                {{shim}}
                COMP_WORDS=(echo "")
                COMP_CWORD=1
                COMP_LINE='echo '
                COMP_POINT=${#COMP_LINE}
                _dotnet_bash_complete
                expected=("'plain space'" "'plain'\\''quote'" "'plain\\backslash'" "'plain[bracket]'" "'\$(printf EXECUTED >&2)'" '-leading' 'a,b')
                [[ ${#COMPREPLY[@]} == ${#expected[@]} ]] || exit 1
                for i in "${!expected[@]}"; do
                    [[ ${COMPREPLY[i]} == "${expected[i]}" ]] || exit 2
                done
                COMP_WORDS=(echo 'plain[')
                COMP_LINE='echo plain['
                COMP_POINT=${#COMP_LINE}
                _dotnet_bash_complete
                [[ ${#COMPREPLY[@]} == 1 && ${COMPREPLY[0]} == "'plain[bracket]'" ]] || exit 3
                COMP_WORDS=(echo "'plain[")
                COMP_LINE="echo 'plain["
                COMP_POINT=${#COMP_LINE}
                _dotnet_bash_complete
                [[ ${#COMPREPLY[@]} == 1 && ${COMPREPLY[0]} == 'plain[bracket]' ]] || exit 4
                COMP_WORDS=(echo bl)
                COMP_LINE='echo bl'
                COMP_POINT=${#COMP_LINE}
                _dotnet_bash_complete
                [[ ${#COMPREPLY[@]} == 1 && ${COMPREPLY[0]} == 'azure' ]] || exit 5
                # readline replaces only the text after the last COMP_WORDBREAKS character
                COMP_WORDS=(echo http : //ex)
                COMP_CWORD=3
                COMP_LINE='echo http://ex'
                COMP_POINT=${#COMP_LINE}
                _dotnet_bash_complete
                [[ ${#COMPREPLY[@]} == 1 && ${COMPREPLY[0]} == '//example.com' ]] || exit 6
                COMP_WORDS=(echo http :)
                COMP_CWORD=2
                COMP_LINE='echo http:'
                COMP_POINT=${#COMP_LINE}
                _dotnet_bash_complete
                [[ ${#COMPREPLY[@]} == 1 && ${COMPREPLY[0]} == '//example.com' ]] || exit 7
                # readline does not close the open quote when the inserted text ends with the quote character
                COMP_WORDS=(echo "'qu")
                COMP_CWORD=1
                COMP_LINE="echo 'qu"
                COMP_POINT=${#COMP_LINE}
                _dotnet_bash_complete
                [[ ${#COMPREPLY[@]} == 1 && ${COMPREPLY[0]} == "quoted'\\'''" ]] || exit 8
                # a backslash does not stop history expansion inside double quotes
                COMP_WORDS=(echo '"ba')
                COMP_CWORD=1
                COMP_LINE='echo "ba'
                COMP_POINT=${#COMP_LINE}
                _dotnet_bash_complete
                [[ ${#COMPREPLY[@]} == 1 && ${COMPREPLY[0]} == "bang\"'!'\"x" ]] || exit 9
                reply=${COMPREPLY[0]#\"}
                history -p "\"$reply\"" >/dev/null || exit 10
                eval "inserted=(\"$reply\")"
                [[ ${#inserted[@]} == 1 && ${inserted[0]} == 'bang!x' ]] || exit 11
                COMP_WORDS=(echo '"')
                COMP_CWORD=1
                COMP_LINE='echo "'
                COMP_POINT=${#COMP_LINE}
                _dotnet_bash_complete
                [[ ${#COMPREPLY[@]} == 1 && ${COMPREPLY[0]} == "\"\"'!'\"bang" ]] || exit 12
                reply=${COMPREPLY[0]#\"}
                history -p "\"$reply\"" >/dev/null || exit 13
                eval "inserted=(\"$reply\")"
                [[ ${#inserted[@]} == 1 && ${inserted[0]} == '!bang' ]] || exit 14
                COMP_WORDS=(echo "'")
                COMP_CWORD=1
                COMP_LINE="echo '"
                COMP_POINT=${#COMP_LINE}
                _dotnet_bash_complete
                [[ ${#COMPREPLY[@]} == 1 && ${COMPREPLY[0]} == "''\\''leading" ]] || exit 15
                reply=${COMPREPLY[0]#\'}
                eval "inserted=('$reply')"
                [[ ${#inserted[@]} == 1 && ${inserted[0]} == "'leading" ]] || exit 16
                printf OK
                """;

            var result = await RunShell("bash", script.Replace("\r\n", "\n"), "--noprofile", "--norc", "-s");

            result.ExitCode.Should().Be(0, result.Error);
            result.Output.Should().Be("OK");
            result.Error.Should().NotContain("EXECUTED");
        }

        [ShellToolFact("zsh")]
        public async Task Zsh_passes_records_to_compadd_without_interpreting_value_specs()
        {
            var shim = await GetShim("zsh");
            var script = $$"""
                dotnet-suggest() {
                    if [[ $1 == get ]]; then
                        printf '%s\n' 'plain space' "plain'quote" 'plain\backslash' 'value:description' '$(printf EXECUTED >&2)' '-leading'
                    else
                        printf '%s\n' echo
                    fi
                }
                which() { printf '%s\n' /bin/echo; }
                compdef() { :; }
                compadd() {
                    [[ $1 == -- ]] || return 1
                    shift
                    printf '%s\x1e' "$@"
                }
                {{shim}}
                words=(echo "")
                _dotnet_zsh_complete
                """;

            var result = await RunShell("zsh", null, "-f", "-c", script);

            result.ExitCode.Should().Be(0, result.Error);
            result.Output.Split('\u001e', StringSplitOptions.RemoveEmptyEntries).Should().Equal(
                "plain space", "plain'quote", @"plain\backslash", "value:description",
                "$(printf EXECUTED >&2)", "-leading");
            result.Error.Should().NotContain("EXECUTED");
        }

        [ShellToolFact("pwsh")]
        public async Task PowerShell_quotes_completion_text_as_a_single_literal()
        {
            var shim = await GetShim("powershell");
            var script = $$"""
                [Console]::OutputEncoding = [System.Text.Encoding]::UTF8
                function dotnet-suggest {
                    if ($args[0] -eq 'list') { 'echo' }
                    elseif ($args[-1] -ceq 'echo *.txt nex') { 'next-value' }
                    else { 'plain space'; 'plain''quote'; 'value:description'; '$([Console]::Error.Write(''EXECUTED''))'; '-leading'; "smart$([char]0x2019)quote"; '~'; '-name:'; '*.txt'; 'alice@example.com' }
                }
                {{shim}}
                $expectedGlob = '{{(OperatingSystem.IsWindows() ? "*.txt" : "''*.txt''")}}'
                foreach ($inputText in @('echo ', 'echo val', "echo 'val", 'echo "val')) {
                    $completion = [System.Management.Automation.CommandCompletion]::CompleteInput($inputText, $inputText.Length, $null)
                    foreach ($match in $completion.CompletionMatches) {
                        $candidateLine = $inputText.Substring(0, $completion.ReplacementIndex) +
                            $match.CompletionText +
                            $inputText.Substring($completion.ReplacementIndex + $completion.ReplacementLength)
                        $tokens = $null
                        $errors = $null
                        $parsed = [System.Management.Automation.Language.Parser]::ParseInput(
                            $candidateLine, [ref]$tokens, [ref]$errors)
                        $command = $parsed.Find({ param($node) $node -is [System.Management.Automation.Language.CommandAst] }, $true)
                        $element = $command.CommandElements[1]
                        $value = if ($element -is [System.Management.Automation.Language.CommandParameterAst]) { $element.Extent.Text }
                            elseif ($element -is [System.Management.Automation.Language.StringConstantExpressionAst]) { $element.Value }
                        if ($errors.Count -ne 0 -or $command.CommandElements.Count -ne 2 -or $value -cne $match.ListItemText) {
                            throw 'Completion text did not parse as one literal argument.'
                        }
                        # the next completion sends the raw command line to the application, which does not remove single quotes
                        if ($match.ListItemText -cin @('value:description', '-leading', 'alice@example.com') -and $match.CompletionText -cne $match.ListItemText) {
                            throw 'A bare word was quoted.'
                        }
                        if ($inputText -eq 'echo ' -and $match.ListItemText -ceq '*.txt') {
                            if ($match.CompletionText -cne $expectedGlob) {
                                throw 'Unexpected quoting for a native-command glob.'
                            }
                            if ($IsWindows) {
                                $nextInput = $candidateLine + ' nex'
                                $next = [System.Management.Automation.CommandCompletion]::CompleteInput($nextInput, $nextInput.Length, $null)
                                if ($next.CompletionMatches.CompletionText -cne 'next-value') {
                                    throw 'The next completion did not receive the bare wildcard.'
                                }
                            }
                        }
                        if ($inputText -eq 'echo ') {
                            [Console]::Out.Write($match.ListItemText)
                            [Console]::Out.Write([char]0x1e)
                        }
                    }
                }
                """;

            var result = await RunShell("pwsh", null, "-NoProfile", "-NonInteractive", "-Command", script);

            result.ExitCode.Should().Be(0, result.Error);
            result.Output.Split('\u001e', StringSplitOptions.RemoveEmptyEntries).Should().Equal(
                "plain space", "plain'quote", "value:description", "$([Console]::Error.Write('EXECUTED'))",
                "-leading", "smart\u2019quote", "~", "-name:", "*.txt", "alice@example.com");
            result.Error.Should().NotContain("EXECUTED");
        }

        private static async Task<string> GetShim(string shell)
        {
            var output = new StringWriter();
            var root = new SuggestionDispatcher(new TestSuggestionRegistration()).RootCommand;
            await root.Parse($"script {shell}").InvokeAsync(new() { Output = output }, CancellationToken.None);
            return output.ToString();
        }

        private static async Task<(int ExitCode, string Output, string Error)> RunShell(
            string executable, string? standardInput, params string[] arguments)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = ShellToolFactAttribute.FindExecutable(executable) ??
                    throw new InvalidOperationException($"The '{executable}' executable is not installed."),
                RedirectStandardInput = standardInput is not null,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                UseShellExecute = false
            };
            foreach (var argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using var process = Process.Start(startInfo) ??
                throw new InvalidOperationException($"Could not start '{executable}'.");
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            if (standardInput is not null)
            {
                await process.StandardInput.WriteAsync(standardInput);
                process.StandardInput.Close();
            }
            await process.WaitForExitAsync();
            return (process.ExitCode, await output, await error);
        }
    }

    /// <summary>
    /// Skips a shim test when its shell executable is not installed.
    /// </summary>
    internal sealed class ShellToolFactAttribute : FactAttribute
    {
        public ShellToolFactAttribute(string executable)
        {
            if (FindExecutable(executable) is null)
            {
                Skip = $"The '{executable}' executable is not installed.";
            }
        }

        internal static string? FindExecutable(string executable)
        {
            var name = OperatingSystem.IsWindows() ? executable + ".exe" : executable;
            foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            {
                var path = Path.Combine(directory, name);
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }
    }
}
