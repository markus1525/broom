# The question on the first start: nothing is read before the answer, "Not now" explains what won't work, and a yes is remembered. Run prepare.ps1 first.
. "$PSScriptRoot\common.ps1"
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
function Close-Copy { $root.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).Close() }
function Get-Data { @(Get-ChildItem "$dir\data" -File -ErrorAction Ignore | ForEach-Object { $_.Name + $_.Length }) -join ', ' }
function Get-Helper { Get-CimInstance Win32_Process -Filter "Name = 'Broom.exe'" | Where-Object { $_.CommandLine -match '--helper' } }
function Skip-Style([string]$style = 'Classic') { Start-Sleep -Milliseconds 3500; Find-Window; Test-That "the style: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'How should Broom look?' -and (Find-Id 'StyleHouse')); $c = Find-Id 'StyleClassic'; Test-That 'Classic is chosen already' $c.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected; Save-View 'first-style'; Push-Button (Find-Id 'SheetYes') }
$prefs = { [IO.File]::ReadAllText("$dir\data\prefs.txt") }
foreach ($look in 'dark', 'light') {
    $dir = "$PSScriptRoot\$look"; "--- $look"
    try {
        [IO.File]::WriteAllText("$dir\data\prefs.txt", ''); $was = Get-Data
        Open-Copy; Start-Sleep -Milliseconds 1200; Test-That "it asks first ($(Read-Id 'SheetTitle'))" ((Read-Id 'SheetTitle') -eq 'May Broom look at this device?'); Test-That 'it lists the Windows permissions' ((Read-Id 'SheetText') -match 'administrator' -and (Read-Id 'SheetText') -match 'notifications'); Test-That 'no page behind the question' (-not (Find-Id 'TabHome')); Save-View 'first-ask'
        Push-Button (Find-Id 'SheetNo'); Test-That 'no: says what will not work' ((Read-Id 'SheetText') -match "Broom can't"); Save-View 'first-no'
        Push-Button (Find-Id 'SheetYes'); Test-That 'back to the question' ((Read-Id 'SheetTitle') -eq 'May Broom look at this device?')
        Push-Button (Find-Id 'SheetNo'); Push-Button (Find-Id 'SheetNo'); Test-That 'closes after no' $p.WaitForExit(5000); Test-That "nothing was written ($(Get-Data))" ((Get-Data) -eq $was)
        $q = Start-Process "$dir\Broom.exe" '--check' -PassThru; Test-That 'the daily look ends by itself' $q.WaitForExit(8000); Test-That 'the daily look wrote nothing' ((Get-Data) -eq $was)
        $out = "$dir\report.txt"; $q = Start-Process "$dir\Broom.exe" "--report `"$out`"" -PassThru -Wait; $said = [IO.File]::ReadAllText($out); Test-That "the report refuses ($($q.ExitCode)): $said" ($q.ExitCode -eq 5 -and $said -match 'has read nothing' -and $said -notmatch 'REMOVABLE|LOCKED|STARTUP|BATTERY')
        $q = Start-Process "$dir\Broom.exe" '--remove-keys "HKCU\SOFTWARE\Broom test key"' -PassThru -Wait; Test-That 'removing entries refuses' ($q.ExitCode -eq 5); $q = Start-Process "$dir\Broom.exe" '--note' -PassThru -Wait; Test-That 'the RAM note refuses' ($q.ExitCode -eq 5); Test-That 'still nothing written' ((Get-Data) -eq $was)
        Start-Process "$dir\Broom.exe" "--report `"$out`" --agreed" -Wait; Test-That 'the report works with --agreed' ([IO.File]::ReadAllText($out) -match 'REMOVABLE'); Test-That '--agreed counts once, it is not kept' ((Get-Data) -eq $was); Remove-Item $out
        Open-Copy; Start-Sleep -Milliseconds 800; Test-That 'it asks again' ((Read-Id 'SheetTitle') -eq 'May Broom look at this device?'); Push-Button (Find-Id 'SheetYes')
        Test-That "right after the yes: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'Allow everything with one yes?' -and (Read-Id 'SheetText') -match 'Administrator' -and (Read-Id 'SheetText') -match 'Notifications'); Save-View 'first-all'; Push-Button (Find-Id 'SheetNo')
        Test-That "ask me each time: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'May Broom send you notifications?' -and (& $prefs) -match 'admin=each'); Save-View 'first-notify'; Push-Button (Find-Id 'SheetNo'); Skip-Style; Test-That 'and is kept' ((& $prefs) -match 'style=classic'); Start-Sleep -Milliseconds 3500; Find-Window; Test-That 'the no is kept too' ((& $prefs) -match 'tell=off')
        Test-That 'yes: Broom opens' ([bool](Find-Id 'TabHome')); Test-That 'the yes is kept' ((& $prefs) -match 'agreed=yes'); $p.Kill(); [void]$p.WaitForExit(5000)
        Open-Copy; Start-Sleep -Milliseconds 3500; Find-Window; Test-That 'no question the second time' ([bool](Find-Id 'TabHome')); Save-View 'first-home'
        Use-Tab 'TabPc'; Start-Sleep -Milliseconds 5000; Test-That 'This Device shows its name' ([bool](Find-Name 'Test device')); Test-That 'This Device: no placeholder' (-not (Find-Name 'System Product Name')); Save-View 'first-device'
        Use-Tab 'TabAccount'; Start-Sleep -Milliseconds 2500; Test-That 'Account shows the device' ((Find-Name 'Your device') -and (Find-Name 'Processor') -and (Find-Name 'Graphics')); Save-View 'first-account'
        Use-Tab 'TabSettings'; Save-View 'first-settings'; Push-Button (Find-Name 'See or take back your permission'); Save-View 'first-allowed'; Push-Button (Find-Id 'SheetYes'); Test-That 'taking it back closes Broom' $p.WaitForExit(5000); Test-That 'the no is kept' ((& $prefs) -match 'agreed=no')
        [IO.File]::WriteAllText("$dir\data\prefs.txt", ''); [IO.File]::WriteAllText("$dir\silent.txt", ''); [IO.File]::WriteAllText("$dir\guarded.txt", ''); Open-Copy; Start-Sleep -Milliseconds 800; Push-Button (Find-Id 'SheetYes'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 700
        Test-That "no in Windows: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq "Windows didn't get a yes" -and -not (Get-Helper)); Save-View 'first-refused'; Push-Button (Find-Id 'SheetYes')
        Test-That "off in Windows: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'Notifications are off in Windows' -and (& $prefs) -match 'tell=on'); Save-View 'first-silent'; Remove-Item "$dir\silent.txt"; Push-Button (Find-Id 'SheetNo')
        Test-That "guarded folders: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'Windows protects your folders' -and (Read-Id 'SheetText') -match 'Broom\.exe'); Save-View 'first-guarded'
        Close-Copy; Start-Sleep -Milliseconds 3500; Find-Window; Test-That 'closing the questions only skips them' ([bool](Find-Id 'TabHome')); Use-Tab 'TabSettings'; Test-That 'Settings has the protected folders' ([bool](Find-Name 'Windows protects your folders')); $p.Kill(); [void]$p.WaitForExit(5000)
        [IO.File]::WriteAllText("$dir\data\prefs.txt", ''); Remove-Item "$dir\guarded.txt"; Open-Copy; Start-Sleep -Milliseconds 800; Push-Button (Find-Id 'SheetYes'); [IO.File]::WriteAllText("$dir\permission.txt", ''); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Seconds 11; Skip-Style; Start-Sleep -Seconds 4; Find-Window; Test-That 'Allow all opens Broom, and it stays open after the notification' ([bool](Find-Id 'TabHome')); Test-That 'the yes is kept' ((& $prefs) -match 'tell=on' -and (& $prefs) -match 'admin=once')
        Test-That 'the helper waits, without a window' (@(Get-Helper).Count -eq 1); Use-Tab 'TabSettings'; Save-View 'first-once'; Close-Copy; [void]$p.WaitForExit(8000); Start-Sleep -Milliseconds 700; Test-That 'closing Broom ends the helper' (-not (Get-Helper))
        [IO.File]::WriteAllText("$dir\data\prefs.txt", 'agreed=yes'); Open-Copy; Start-Sleep -Milliseconds 800; Test-That "agreed in an older version: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'Allow everything with one yes?'); Close-Copy; Start-Sleep -Milliseconds 3500; Find-Window; Test-That 'closing it opens Broom, and Windows asks each time' ((Find-Id 'TabHome') -and (& $prefs) -match 'admin=each'); $p.Kill(); [void]$p.WaitForExit(5000)
        # A later start only asks for what is missing
        function Open-Again([string]$with) { [IO.File]::WriteAllText("$dir\data\prefs.txt", $with); Open-Copy; Start-Sleep -Milliseconds 1200 }
        function Test-Home([string]$n) { Start-Sleep -Milliseconds 3500; Find-Window; Test-That $n ([bool](Find-Id 'TabHome')) }
        function Stop-Copy { $p.Kill(); [void]$p.WaitForExit(5000); Start-Sleep -Milliseconds 500 }
        Remove-Item "$dir\permission.txt" -ErrorAction Ignore
        Open-Again "agreed=yes`nadmin=once"; Test-Home 'later, all is allowed: no question'; Test-That 'and no helper' (-not (Get-Helper)); Stop-Copy
        Open-Again "agreed=yes`nadmin=once`nrefused=yes"; Test-That "later, no yes in Windows: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq "Windows hasn't given its yes yet"); Save-View 'again-admin'; Push-Button (Find-Id 'SheetNo'); Test-Home 'Not now opens Broom'; Stop-Copy
        Open-Copy; Start-Sleep -Milliseconds 1200; Test-That 'the next start asks again' ((Read-Id 'SheetTitle') -eq "Windows hasn't given its yes yet"); [IO.File]::WriteAllText("$dir\permission.txt", ''); Push-Button (Find-Id 'SheetYes'); Test-Home 'a yes opens Broom'; Test-That 'and is kept' ((& $prefs) -match 'refused=no'); Stop-Copy; Remove-Item "$dir\permission.txt"
        Open-Copy; Test-Home 'after the yes: no question'; Stop-Copy
        Open-Again "agreed=yes`nadmin=each`nrefused=yes"; Test-Home 'ask me each time: no question'; Stop-Copy
        [IO.File]::WriteAllText("$dir\silent.txt", ''); Open-Again "agreed=yes`nadmin=each"; Test-That "later, notifications off: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'Notifications are off in Windows'); Save-View 'again-silent'; Push-Button (Find-Id 'SheetNo'); Test-Home 'Continue opens Broom'; Stop-Copy
        Open-Again "agreed=yes`nadmin=each`ntell=off"; Test-Home 'notifications not wanted: no question'; Stop-Copy; Remove-Item "$dir\silent.txt"
        [IO.File]::WriteAllText("$dir\guarded.txt", ''); Open-Again "agreed=yes`nadmin=once"; Test-That "later, folders guarded: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'Windows protects your folders'); Save-View 'again-guarded'; Push-Button (Find-Id 'SheetNo'); Test-Home 'Start Broom opens it'; Stop-Copy; Remove-Item "$dir\guarded.txt"
        $q = Start-Process "$dir\Broom.exe" "--helper `"Broom none`" $PID" -PassThru; Test-That 'a helper without its Broom ends by itself' $q.WaitForExit(15000)
    } finally { Remove-Item "$dir\silent.txt", "$dir\guarded.txt", "$dir\permission.txt" -ErrorAction Ignore; if ($p -and -not $p.HasExited) { $p.Kill() }; [IO.File]::WriteAllText("$dir\data\prefs.txt", "agreed=yes`nadmin=each") }
}
