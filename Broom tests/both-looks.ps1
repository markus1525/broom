# Home, the health check, Power or Battery, Health and the pages that find files, as a PC without a battery and as a laptop, in both looks. The laptop is only pretended, with "laptop.txt". Run prepare.ps1 first.
. "$PSScriptRoot\common.ps1"
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
foreach ($look in 'dark', 'light') { foreach ($kind in 'desktop', 'laptop') {
    $dir = "$PSScriptRoot\$look"; "--- $look, $kind"; if ($kind -eq 'laptop') { [IO.File]::WriteAllText("$dir\laptop.txt", '') }
    try {
        Open-Copy; Start-Sleep -Milliseconds 4500; Save-View "$kind-home"; $power = $kind -eq 'desktop'
        Test-That 'the tile fits' ([bool](Find-Name $(if ($power) { 'Power' } else { 'Battery' }))); if ($power) { Test-That 'Battery is not on Home' (-not (Find-Name 'Battery')) }
        Push-Button (Find-Id 'ScanAgain'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 1500; Save-View "$kind-looking"; Start-Sleep -Milliseconds 9000; Save-View "$kind-check"
        Push-Button (Find-Name 'Done'); Push-Button (Find-Name $(if ($power) { 'Power' } else { 'Battery' })); Start-Sleep -Milliseconds 700; Save-View "$kind-power"; "$(Read-Id 'TipTitle') / $(Read-Id 'TipNote')"
        if ($power) { Test-That 'Power says there is no battery' ([bool](Find-Name 'This device has no battery')) }
        if ($power) { foreach ($tool in 'Downloads', 'Duplicate files', 'Big files', 'Empty folders', 'Storage use') { Use-Tab 'TabStorage'; Push-Button (Find-Name "Look: $tool"); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 2500; Save-View "files-$($tool.Split(' ')[0])"; "$tool`: $(Read-Id 'PageTitle') / $(Read-Id 'PageNote')"; $q = Find-Id 'PageBack'; if ($q) { Push-Button $q } } }
        Use-Tab 'TabHealth'; Start-Sleep -Milliseconds 3000; Save-View "$kind-health"; if ($power) { Test-That 'no battery card on Health' (-not (Find-Id 'BatText')) } else { Test-That 'a battery card on Health' ([bool](Find-Id 'BatText')) }
    } finally { if ($p -and -not $p.HasExited) { $p.Kill(); [void]$p.WaitForExit(5000) }; Remove-Item "$dir\laptop.txt" -ErrorAction Ignore }
} }
