using namespace System.Management.Automation
using namespace System.Management.Automation.Language

Register-ArgumentCompleter -Native -CommandName 'mycommand' -ScriptBlock {
    param($wordToComplete, $commandAst, $cursorPosition)

    $commandElements = $commandAst.CommandElements
    $command = @(
        'mycommand'
        for ($i = 1; $i -lt $commandElements.Count; $i++) {
            $element = $commandElements[$i]
            if ($element -isnot [StringConstantExpressionAst] -or
                $element.StringConstantType -ne [StringConstantType]::BareWord -or
                $element.Value.StartsWith('-') -or
                $element.Value -eq $wordToComplete) {
                break
            }
            $element.Value
        }) -join ';'

    $completions = @()
    switch ($command) {
        'mycommand' {
            $staticCompletions = @(
                [CompletionResult]::new('--name', '--name', [CompletionResultType]::ParameterName, '--name')
                [CompletionResult]::new('subcommand', 'subcommand', [CompletionResultType]::ParameterValue, 'subcommand')
            )
            $completions += $staticCompletions
            break
        }
        'mycommand;subcommand' {
            $staticCompletions = @(
            )
            $completions += $staticCompletions
            break
        }
    }
    $wordToCompleteForMatching = $wordToComplete
    if ($wordToCompleteForMatching.StartsWith("'")) {
        $wordToCompleteForMatching = $wordToCompleteForMatching.Substring(1)
        if ($wordToCompleteForMatching.EndsWith("'")) { $wordToCompleteForMatching = $wordToCompleteForMatching.Substring(0, $wordToCompleteForMatching.Length - 1) }
        $wordToCompleteForMatching = $wordToCompleteForMatching.Replace("''", "'")
    } elseif ($wordToCompleteForMatching.StartsWith('"')) {
        $wordToCompleteForMatching = $wordToCompleteForMatching.Substring(1)
        if ($wordToCompleteForMatching.EndsWith('"')) { $wordToCompleteForMatching = $wordToCompleteForMatching.Substring(0, $wordToCompleteForMatching.Length - 1) }
    }
    $escapedWordToComplete = [WildcardPattern]::Escape($wordToCompleteForMatching)
    $completions | Where-Object -FilterScript { $_.ListItemText -like "$escapedWordToComplete*" } | Sort-Object -Property ListItemText | ForEach-Object {
        $completionText = $_.CompletionText
        if ($_.ResultType -eq [CompletionResultType]::ParameterValue -and ($completionText -match '[\s`$;,(){}|&<>#''"\u2018-\u201E]|^[@~\]]|^--%$|^-.*:$' -or ([Environment]::OSVersion.Platform -eq [PlatformID]::Unix -and $completionText -match '[*?\[]'))) {
            $completionText = "'" + ($completionText -replace '[''\u2018-\u201B]', '$&$&') + "'"
        }
        [CompletionResult]::new($completionText, $_.ListItemText, $_.ResultType, $_.ToolTip)
    }
}
