# When Windows' own permission is needed: a startup app for everyone, a closed folder, notifications that are off, and a folder Broom can't save in. Run prepare.ps1 first.
# The test copy never asks Windows. Its answer is no, or yes when "permission.txt" is there.
. "$PSScriptRoot\common.ps1"
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
function Get-Helper { Get-CimInstance Win32_Process -Filter "Name = 'Broom.exe'" | Where-Object { $_.CommandLine -match '--helper' } }
function Get-Toggle($id) { (Find-Id $id).GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern) }
$me = "$env:USERDOMAIN\$env:USERNAME"
foreach ($look in 'dark', 'light') {
    $dir = "$PSScriptRoot\$look"; "--- $look"; $shut = "$dir\test-files\Documents\closed one"; New-Item -ItemType Directory -Force $shut | Out-Null; icacls $shut /deny "${me}:(RD)" | Out-Null; Remove-Item "$dir\permission.txt" -ErrorAction Ignore
    try {
        Open-Copy; Start-Sleep -Milliseconds 3500; Use-Tab 'TabStart'; Start-Sleep -Milliseconds 2500; Push-Button (Find-Name 'Open: Other helpers')
        Push-Button (Find-Name 'Turn off Broom test for everyone at startup'); Test-That 'the notice says Windows will ask' ((Read-Id 'SheetText') -match 'Windows asks for your permission'); Save-View 'ask-everyone'
        Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 1800; Test-That "no: $(Read-Id 'Status')" ((Read-Id 'Status') -match 'Permission was not given'); Test-That 'no: still on' ([bool](Find-Name 'Turn off Broom test for everyone at startup')); Save-View 'ask-no'
        [IO.File]::WriteAllText("$dir\permission.txt", ''); Push-Button (Find-Name 'Turn off Broom test for everyone at startup'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 1800; Test-That "yes: $(Read-Id 'Status')" ([bool](Find-Name 'Turn on Broom test for everyone at startup'))
        Remove-Item "$dir\permission.txt"; Push-Button (Find-Id 'Act'); Start-Sleep -Milliseconds 1800; Test-That "Undo asks too: $(Read-Id 'Status')" ((Read-Id 'Status') -match 'Permission was not given' -and (Find-Name 'Turn on Broom test for everyone at startup'))
        # One yes for all: the helper gets the step.
        Use-Tab 'TabSettings'; (Get-Toggle 'OnceSwitch').Toggle(); Start-Sleep -Milliseconds 500; Test-That 'the switch is kept' ([IO.File]::ReadAllText("$dir\data\prefs.txt") -match 'admin=once'); Test-That 'turning it on asks nothing yet' (-not (Get-Helper))
        Use-Tab 'TabStart'; Start-Sleep -Milliseconds 1500; Push-Button (Find-Name 'Turn on Broom test for everyone at startup'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 1800; Test-That "no, once for all: $(Read-Id 'Status')" ((Read-Id 'Status') -match 'Permission was not given')
        [IO.File]::WriteAllText("$dir\permission.txt", ''); Push-Button (Find-Name 'Turn on Broom test for everyone at startup'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 3000; Test-That "yes, once for all: $(Read-Id 'Status')" ((Find-Name 'Turn off Broom test for everyone at startup') -and @(Get-Helper).Count -eq 1); $first = (Get-Helper).ProcessId
        Remove-Item "$dir\permission.txt"; Use-Tab 'TabHome'; Use-Tab 'TabStart'; Start-Sleep -Milliseconds 1500; Push-Button (Find-Name 'Turn off Broom test for everyone at startup'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 2500; Test-That "a second step doesn't ask again: $(Read-Id 'Status')" ((Find-Name 'Turn on Broom test for everyone at startup') -and (Get-Helper).ProcessId -eq $first)
        Use-Tab 'TabSettings'; (Get-Toggle 'OnceSwitch').Toggle(); Start-Sleep -Milliseconds 1200; Test-That 'turning it off ends the helper' (-not (Get-Helper) -and [IO.File]::ReadAllText("$dir\data\prefs.txt") -match 'admin=each')
        foreach ($tool in 'Big files', 'Empty folders') { Use-Tab 'TabStorage'; Push-Button (Find-Name "Look: $tool"); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 2500; Test-That "${tool}: $(Read-Id 'PageNote')" ((Read-Id 'PageNote') -match "doesn't let Broom open 1 folder"); if ($tool -eq 'Big files') { Save-View 'ask-closed' }; Push-Button (Find-Id 'PageBack') }
        [IO.File]::WriteAllText("$dir\silent.txt", ''); Use-Tab 'TabSettings'; Start-Sleep -Milliseconds 400; (Get-Toggle 'TellSwitch').Toggle(); Start-Sleep -Milliseconds 300; if ((Get-Toggle 'TellSwitch').Current.ToggleState -ne 'On') { (Get-Toggle 'TellSwitch').Toggle(); Start-Sleep -Milliseconds 300 }
        Test-That "notifications are off: $(Read-Id 'Status')" ((Read-Id 'Status') -match 'off in Windows' -and (Read-Id 'Act') -eq 'Allow in Windows'); Save-View 'ask-silent'
        $p.Kill(); [void]$p.WaitForExit(5000)
        [IO.File]::WriteAllText("$dir\data\prefs.txt", "bigger=on"); attrib +r "$dir\data\prefs.txt"
        Open-Copy; Start-Sleep -Milliseconds 1200; Save-View 'ask-bigger'; Push-Button (Find-Id 'SheetYes'); Test-That "can't save: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq "Broom can't save here"); Save-View 'ask-unsaved'
        Push-Button (Find-Id 'SheetNo'); Test-That 'Close Broom closes it' $p.WaitForExit(5000)
    } finally { if ($p -and -not $p.HasExited) { $p.Kill(); [void]$p.WaitForExit(5000) }; attrib -r "$dir\data\prefs.txt"; [IO.File]::WriteAllText("$dir\data\prefs.txt", "agreed=yes`nadmin=each"); icacls $shut /remove:d $me | Out-Null; Remove-Item $shut -Recurse -Force -ErrorAction Ignore; Remove-Item "$dir\permission.txt", "$dir\silent.txt" -ErrorAction Ignore }
}
