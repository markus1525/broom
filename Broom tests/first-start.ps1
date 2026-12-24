# The question on the first start: nothing is read before the answer, "Not now" explains what won't work, and a yes is remembered. Run prepare.ps1 first.
. "$PSScriptRoot\common.ps1"
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
function Get-Data { @(Get-ChildItem "$dir\data" -File -ErrorAction Ignore | ForEach-Object { $_.Name + $_.Length }) -join ', ' }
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
        Open-Copy; Start-Sleep -Milliseconds 800; Test-That 'it asks again' ((Read-Id 'SheetTitle') -eq 'May Broom look at this device?'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 3500; Find-Window
        Test-That 'yes: Broom opens' ([bool](Find-Id 'TabHome')); Test-That 'the yes is kept' ((& $prefs) -match 'agreed=yes'); $p.Kill(); [void]$p.WaitForExit(5000)
        Open-Copy; Start-Sleep -Milliseconds 3500; Find-Window; Test-That 'no question the second time' ([bool](Find-Id 'TabHome')); Save-View 'first-home'
        Use-Tab 'TabPc'; Start-Sleep -Milliseconds 5000; Test-That 'This Device shows its name' ([bool](Find-Name 'Test device')); Test-That 'This Device: no placeholder' (-not (Find-Name 'System Product Name')); Save-View 'first-device'
        Use-Tab 'TabAccount'; Start-Sleep -Milliseconds 2500; Test-That 'Account shows the device' ((Find-Name 'Your device') -and (Find-Name 'Processor') -and (Find-Name 'Graphics')); Save-View 'first-account'
        Use-Tab 'TabSettings'; Save-View 'first-settings'; Push-Button (Find-Name 'See or take back your permission'); Save-View 'first-allowed'; Push-Button (Find-Id 'SheetYes'); Test-That 'taking it back closes Broom' $p.WaitForExit(5000); Test-That 'the no is kept' ((& $prefs) -match 'agreed=no')
    } finally { if ($p -and -not $p.HasExited) { $p.Kill() }; [IO.File]::WriteAllText("$dir\data\prefs.txt", 'agreed=yes') }
}
