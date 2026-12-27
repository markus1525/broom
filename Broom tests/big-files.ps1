# Big files: over 100 MB, 1 GB and 10 GB, with files just under and just over each size. They are sparse, so they take almost no space. Run prepare.ps1 first.
. "$PSScriptRoot\common.ps1"
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
function New-Sparse([string]$path, [long]$bytes) { [IO.File]::WriteAllBytes($path, (New-Object byte[] 0)); fsutil sparse setflag $path | Out-Null; $s = [IO.File]::Open($path, 'Open', 'Write'); $s.SetLength($bytes); $s.Close() }
function Test-Shown([string]$size, $names) { foreach ($n in 'under 100 MB', 'over 100 MB', 'under 1 GB', 'over 1 GB', 'under 10 GB', 'over 10 GB') { $is = [bool](Get-Row $n); Test-That "over ${size}: '$n' is $(if ($names -contains $n) { 'shown' } else { 'not shown' })" ($is -eq ($names -contains $n)) } }
function Get-Size([string]$n) { (Find-Name $n).GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern) }
function Set-Size([string]$n) { (Get-Size $n).Select(); Start-Sleep -Milliseconds 700 }
function Test-Size([string]$n) { (Get-Size $n).Current.IsSelected }
function Get-Row([string]$n) { Find-Name "Show $n.bin in its folder" }
foreach ($look in 'dark', 'light') {
    $dir = "$PSScriptRoot\$look"; "--- $look"; $made = "$dir\test-files\Documents\sizes"; New-Item -ItemType Directory -Force $made | Out-Null
    foreach ($x in @('100 MB', 100MB), @('1 GB', 1GB), @('10 GB', 10GB)) { New-Sparse "$made\under $($x[0]).bin" ($x[1] - 1); New-Sparse "$made\over $($x[0]).bin" ($x[1] + 1) }
    try {
        Open-Copy; Start-Sleep -Milliseconds 3500; Use-Tab 'TabStorage'; Push-Button (Find-Name 'Look: Big files'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 3000
        Test-That 'starts at 100 MB' (Test-Size 'Over 100 MB'); Test-Shown '100 MB' @('over 100 MB', 'under 1 GB', 'over 1 GB', 'under 10 GB', 'over 10 GB'); Save-View 'big-100MB'
        New-Sparse "$made\added later.bin" 11GB
        Set-Size 'Over 1 GB'; Test-Shown '1 GB' @('over 1 GB', 'under 10 GB', 'over 10 GB'); Test-That 'the keyboard stays on the choice' ($A::FocusedElement.Current.Name -eq 'Over 1 GB'); Save-View 'big-1GB'
        Set-Size 'Over 10 GB'; Test-Shown '10 GB' @('over 10 GB'); Test-That 'it did not look again' (-not (Get-Row 'added later')); Save-View 'big-10GB'
        Set-Size 'Over 100 MB'; Test-Shown '100 MB again' @('over 100 MB', 'under 1 GB', 'over 1 GB', 'under 10 GB', 'over 10 GB')
        Remove-Item "$made\over 10 GB.bin", "$made\added later.bin"; Push-Button (Find-Id 'PageBack'); Push-Button (Find-Name 'Look: Big files'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 3000
        Set-Size 'Over 10 GB'; Test-That "nothing that big: $(Read-Id 'PageNote')" ((Read-Id 'PageNote') -match 'no files over 10 GB'); Test-That 'the sizes stay' ([bool](Find-Name 'Over 1 GB')); Test-That 'no move button without files' (-not (Find-Id 'PickMove')); Save-View 'big-none'
        # Duplicate files: no button ticks what is in a project
        New-Item -ItemType Directory -Force "$made\project", "$made\photos" | Out-Null; [IO.File]::WriteAllText("$made\project\start.ps1", 'x'); $bytes = New-Object byte[] 30000; (New-Object Random 5).NextBytes($bytes); foreach ($f in 'project\logo.png', 'photos\logo.png', 'photos\logo two.png', 'photos\only.png') { [IO.File]::WriteAllBytes("$made\$f", $bytes) }
        (New-Object Random 6).NextBytes($bytes); foreach ($f in 'project\one.png', 'project\two.png') { [IO.File]::WriteAllBytes("$made\$f", $bytes) }
        $ticks = { $root.FindAll($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty, [Windows.Automation.ControlType]::CheckBox))) | Where-Object { $_.Current.Name -match 'sizes\\' } | ForEach-Object { "$($_.Current.Name)=$($_.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Current.ToggleState)" } }
        Push-Button (Find-Id 'PageBack'); Push-Button (Find-Name 'Look: Duplicate files'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 3000; Push-Button (Find-Id 'PickExtra'); $l = @(& $ticks)
        Test-That "the extra copies are ticked, but not in the project: $($l -join ' | ')" ($l.Count -eq 6 -and @($l -match 'project=Off').Count -eq 3 -and @($l -match 'photos=On').Count -eq 2); Save-View 'big-copies'
        # A long list: 65 sets, 60 at first. The rest comes with "Show more", and what was ticked stays ticked
        Remove-Item "$made\project", "$made\photos" -Recurse -Force; foreach ($i in 1..65) { $bytes = New-Object byte[] 12000; (New-Object Random $i).NextBytes($bytes); foreach ($c in 'a', 'b') { [IO.File]::WriteAllBytes("$made\set $i $c.png", $bytes) } }
        Push-Button (Find-Id 'PageBack'); Push-Button (Find-Name 'Look: Duplicate files'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 4000; Push-Button (Find-Id 'PickExtra'); $ticks = { $root.FindAll($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty, [Windows.Automation.ControlType]::CheckBox))) | Where-Object { $_.Current.Name -match '^set \d+ [ab]' } | ForEach-Object { "$($_.Current.Name)=$($_.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Current.ToggleState)" } }; $l = @(& $ticks); $on = @($l -match '=On').Count
        $b = $root.FindAll($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button))) | Where-Object { $_.Current.Name -like 'Show more*' } | Select-Object -First 1; Test-That "a long list has a button for the rest: $($b.Current.Name), $($l.Count) rows, $on ticked" ([bool]$b -and $l.Count -lt 130 -and $on -gt 50)
        if ($b) { Push-Button $b; Start-Sleep -Milliseconds 1500; $l = @(& $ticks); Test-That "then all are there: $($l.Count) rows, $(@($l -match '=On').Count) ticked" ($l.Count -eq 130 -and @($l -match '=On').Count -eq $on); Save-View 'big-more' }
        # Health shows every app, also a small one, and Notepad can be closed there. Leaves a Notepad alone that was open before
        if ($env:GITHUB_ACTIONS) { Get-Process notepad -ErrorAction Ignore | Stop-Process -Force } # another test left one there
        $was = @(Get-Process notepad -ErrorAction Ignore).Count; if (-not $was) { $note = Start-Process notepad -PassThru; Start-Sleep -Milliseconds 1500 }
        Use-Tab 'TabHealth'; Start-Sleep -Milliseconds 3500; $sp = (Find-Id 'Health').GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern); for ($k = 0; $k -lt 20; $k++) { $ends = @($root.FindAll($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty, [Windows.Automation.ControlType]::Text))) | Where-Object { $_.Current.Name -match '^All (\d+), the biggest first' }); if ($ends.Count) { break }; Start-Sleep -Milliseconds 250 } # the list is drawn again every 10 seconds
        Test-That "Health counts all apps: $($ends[0].Current.Name)" ($ends.Count -eq 1); Test-That 'and its page scrolls' $sp.Current.VerticallyScrollable; Save-View 'big-health'
        [void][T]::SetForegroundWindow($hw); Start-Sleep -Milliseconds 300; Add-Type -AssemblyName System.Windows.Forms; [Windows.Forms.SendKeys]::SendWait('{PGDN}'); Start-Sleep -Milliseconds 900; $at = $sp.Current.VerticalScrollPercent; Test-That "the page key scrolls: $at %" ($at -gt 0)
        $q = (Find-Id 'Health').Current.BoundingRectangle; [void][T]::SetCursorPos([int]$q.Left + 120, [int]$q.Top + 200); foreach ($i in 1..40) { [T]::mouse_event(0x800, 0, 0, -120, [IntPtr]::Zero); Start-Sleep -Milliseconds 15 }; Start-Sleep -Milliseconds 1200; Test-That "the wheel goes to the end: $($sp.Current.VerticalScrollPercent) %" ($sp.Current.VerticalScrollPercent -gt 99); Save-View 'big-health-end'
        if ($was) { 'skip  a Notepad was open already' } else { $b = $null; for ($k = 0; $k -lt 40 -and -not $b; $k++) { $b = Find-Name 'Close Notepad'; Start-Sleep -Milliseconds 250 }; Test-That 'Notepad is in the list' ([bool]$b); if ($b) { Push-Button $b; Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 3500; Test-That "and Broom closes it: $(Read-Id 'Status')" (-not (Get-Process notepad -ErrorAction Ignore)) }; Get-Process notepad -ErrorAction Ignore | Stop-Process -Force }
    } finally { if ($p -and -not $p.HasExited) { $p.Kill(); [void]$p.WaitForExit(5000) }; Remove-Item $made -Recurse -Force -ErrorAction Ignore }
}
