# dotnet suggest shell start
if (Get-Command "dotnet-suggest" -errorAction SilentlyContinue)
{
    $availableToComplete = (dotnet-suggest list) | Out-String
    $availableToCompleteArray = $availableToComplete.Split([Environment]::NewLine, [System.StringSplitOptions]::RemoveEmptyEntries)

    Register-ArgumentCompleter -Native -CommandName $availableToCompleteArray -ScriptBlock {
        param($wordToComplete, $commandAst, $cursorPosition)
        $fullpath = (Get-Command $commandAst.CommandElements[0]).Source

        $arguments = $commandAst.Extent.ToString()
        if ($PSVersionTable.PSVersion -lt [version]'7.3' -or $PSNativeCommandArgumentPassing -eq 'Legacy') {
            $arguments = $arguments -replace '(\\*)"', '$1$1\"'
            if ($PSVersionTable.PSVersion.Major -ge 6) {
                $arguments = '"' + ($arguments -replace '\\+\z', '$&$&') + '"'
            }
            elseif ($arguments -match '\s') {
                # Windows PowerShell supplies the surrounding quotes itself.
                $arguments = $arguments -replace '\\+\z', '$&$&'
            }
        }
        # Quote values that are not safe as bare words, including typographic quotes PowerShell treats as delimiters.
        dotnet-suggest get -e $fullpath --position $cursorPosition -- "$arguments" | ForEach-Object {
            $completionText = $_
            if ($completionText -match '[\s`$;,(){}|&<>#''"\u2018-\u201E]|^[@~\]]|^--%$|^-.*:$' -or
                ([Environment]::OSVersion.Platform -eq [PlatformID]::Unix -and $completionText -match '[*?\[]')) {
                $completionText = "'" + ($completionText -replace '[''\u2018-\u201B]', '$&$&') + "'"
            }
            [System.Management.Automation.CompletionResult]::new($completionText, $_, 'ParameterValue', $_)
        }
    }    
}
else
{
    "Unable to provide System.CommandLine tab completion support unless the [dotnet-suggest] tool is first installed."
    "See the following for tool installation: https://www.nuget.org/packages/dotnet-suggest"
}

$env:DOTNET_SUGGEST_SCRIPT_VERSION = "1.0.3"
# dotnet suggest script end
