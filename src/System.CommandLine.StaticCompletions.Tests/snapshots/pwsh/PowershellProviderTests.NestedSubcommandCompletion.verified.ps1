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
                [CompletionResult]::new('subcommand', 'subcommand', [CompletionResultType]::ParameterValue, 'subcommand')
            )
            $completions += $staticCompletions
            break
        }
        'mycommand;subcommand' {
            $staticCompletions = @(
                [CompletionResult]::new('nested', 'nested', [CompletionResultType]::ParameterValue, 'nested')
            )
            $completions += $staticCompletions
            break
        }
        'mycommand;subcommand;nested' {
            $staticCompletions = @(
            )
            $completions += $staticCompletions
            break
        }
    }
    $escapedWordToComplete = [WildcardPattern]::Escape($wordToComplete)
    $completions | Where-Object -FilterScript { $_.CompletionText -like "$escapedWordToComplete*" } | Sort-Object -Property ListItemText | ForEach-Object {
        $completionText = $_.CompletionText
        if ($_.ResultType -eq [CompletionResultType]::ParameterValue -and ($completionText -match '[\s`$;,(){}|&<>#''"\u2018-\u201E]|^[@~\]]|^--%$|^-.*:$' -or ([Environment]::OSVersion.Platform -eq [PlatformID]::Unix -and $completionText -match '[*?\[]'))) {
            $completionText = "'" + ($completionText -replace '[''\u2018-\u201B]', '$&$&') + "'"
        }
        [CompletionResult]::new($completionText, $_.ListItemText, $_.ResultType, $_.ToolTip)
    }
}
