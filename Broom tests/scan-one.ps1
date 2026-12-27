# Safety, "Scan one file" and the weekly safety reminder, with a pretend Defender and a pretend ClamAV. Run prepare.ps1 first.
# No real virus is in here. The pretend scanners only look at the name of the file. At the end the real Defender looks at one harmless text file, if it's on.
$t0 = Get-Date; . "$PSScriptRoot\common.ps1"
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
function Wait-Until($what, [int]$seconds = 30) { for ($i = 0; $i -lt $seconds * 4; $i++) { if (& $what) { return $true }; Start-Sleep -Milliseconds 250 }; $false }
function Test-Asked { $n = Find-Id 'SheetNo'; [bool]($n -and -not $n.Current.IsOffscreen) }

"--- what the scanners say, without a window"
$b = [Reflection.Assembly]::LoadFrom("$PSScriptRoot\dark\Broom.exe"); $read = $b.GetType('OneFile').GetMethod('Read', [type[]]@([int], [string]))
function Read-Said([int]$code, [string]$said) { $v = $read.Invoke($null, @($code, $said)); if ($v.Threat) { "threat: $($v.Threat)" } elseif ($v.Trouble) { "trouble: $($v.Trouble)" } else { 'nothing' } }
$found = "Scanning C:\a b.exe found 1 threats.`r`n`r`n<=====LIST OF DETECTED THREATS=====>`r`n----- Threat information -----`r`nThreat                  : Made:Up/Thing.A`r`nResources               : 1 total`r`n"
Test-That "a virus: $(Read-Said 2 $found)" ((Read-Said 2 $found) -eq 'threat: Made:Up/Thing.A')
Test-That 'nothing found' ((Read-Said 0 "Scan starting...`r`nScan finished.`r`nScanning C:\a.txt found no threats.`r`n") -eq 'nothing')
foreach ($x in @(2, "CmdTool: Failed with hr = 0x800106ba.`r`n"), @(2, ''), @(-1, ''), @(0, "Scanning C:\a.txt was skipped.`r`n")) { Test-That "not called clean: $($x[0]) $($x[1].Trim())" ((Read-Said $x[0] $x[1]) -like 'trouble*') }

$make = "$PSScriptRoot\build\one"; Remove-Item $make -Recurse -Force -ErrorAction Ignore; New-Item -ItemType Directory -Force "$make\defender", "$make\clam" | Out-Null
$code = 'using System; using System.IO; using System.Linq; using System.Text; using System.Threading; class P { static int Main(string[] a) { Console.OutputEncoding = new UTF8Encoding(false); BODY } }'
Add-Type -TypeDefinition $code.Replace('BODY', 'string f = a[Array.IndexOf(a, "-File") + 1]; if (!a.Contains("-DisableRemediation") || !File.Exists(f)) return 7; if (f.Contains("slow")) Thread.Sleep(20000); if (f.Contains("broken")) { Console.WriteLine("CmdTool: Failed with hr = 0x80508023."); return 2; } bool b = f.Contains("looks bad"); Console.WriteLine("Scanning " + f + (b ? " found 1 threats.\nThreat                  : Made:Up/Thing.A" : " found no threats.")); return b ? 2 : 0;') -OutputAssembly "$make\defender\MpCmdRun.exe" -OutputType ConsoleApplication
Add-Type -TypeDefinition $code.Replace('class P', 'class Q').Replace('BODY', 'File.WriteAllText("main.cvd", ""); return 0;') -OutputAssembly "$make\clam\freshclam.exe" -OutputType ConsoleApplication
Add-Type -TypeDefinition $code.Replace('class P', 'class R').Replace('BODY', 'if (!a.Contains("--alert-encrypted=yes") || !a.Contains("--alert-exceeds-max=yes")) return 7; string f = File.ReadAllLines(a.First(x => x.StartsWith("--file-list=")).Substring(12))[0]; string s = f.Contains("locked") ? "Heuristics.Encrypted.Zip FOUND" : f.Contains("huge") ? "Heuristics.Limits.Exceeded.MaxFiles FOUND" : f.Contains("looks bad") ? "Made.Up-1 FOUND" : "OK"; Console.WriteLine(f + ": " + s); return s == "OK" ? 0 : 1;') -OutputAssembly "$make\clam\clamscan.exe" -OutputType ConsoleApplication

foreach ($look in 'dark', 'light') {
    "--- $look"; $dir = "$PSScriptRoot\$look"; $made = "$dir\test-files\Downloads\one"; $clean = { Remove-Item "$dir\clam", "$dir\defender", "$dir\data\Virus list", "$dir\data\one.txt", "$dir\data\scan.txt", $made -Recurse -Force -ErrorAction Ignore }; & $clean
    New-Item -ItemType Directory -Force "$made\folder" | Out-Null; $cafe = "caf$([char]0xE9) (1).zip"; foreach ($f in 'fine.exe', 'looks bad.exe', 'broken.exe', 'broken locked.zip', 'broken huge.zip', 'broken looks bad.zip', 'slow.exe', $cafe) { [IO.File]::WriteAllText("$made\$f", 'made for a test') }; [IO.File]::WriteAllText("$made\empty.exe", '')
    [IO.File]::WriteAllText("$dir\data\prefs.txt", "agreed=yes`nadmin=each")
    # The test copy reads the name from "one.txt", because a script can't use the window of Windows for choosing.
    function Select-One([string[]]$names) { [IO.File]::WriteAllLines("$dir\data\one.txt", [string[]]@($names | ForEach-Object { "$made\$_" })); Push-Button (Find-Name 'Choose a file to scan'); Start-Sleep -Milliseconds 400 }
    function Scan-One([string]$name) { Select-One $name; if (-not (Test-Asked)) { return "not asked: $(Read-Id 'Status')" }; Push-Button (Find-Id 'SheetYes'); [void](Wait-Until { (Read-Id 'Status') -match 'found nothing|dangerous|couldn' }); Read-Id 'Status' }
    try {
        Open-Copy; Start-Sleep -Milliseconds 2000; Test-That 'Home has the tile' (Find-Name 'Scan one file'); Use-Tab 'TabSafety'
        Test-That 'App companies is on Safety' (Find-Name 'Check the companies of your apps')
        Select-One 'fine.exe'; Test-That "no scanner: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'No virus scanner is ready'); Save-View 'o-none'; Push-Button (Find-Id 'SheetNo')
        Select-One 'folder'; Test-That "a folder: $(Read-Id 'Status')" ((Read-Id 'Status') -match 'folder' -and -not (Test-Asked)); Select-One 'fine.exe', 'broken.exe'; Test-That "two files: $(Read-Id 'Status')" ((Read-Id 'Status') -match 'one file at a time')
        Select-One 'empty.exe'; Test-That "an empty one: $(Read-Id 'Status')" ((Read-Id 'Status') -match 'empty'); Select-One 'nowhere.exe'; Test-That "one that's gone: $(Read-Id 'Status')" ((Read-Id 'Status') -match "can't find")

        "with Defender"
        Copy-Item "$make\defender" "$dir\defender" -Recurse; Select-One 'fine.exe'; Test-That "it asks first: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'Scan fine.exe?'); Test-That "the old line is gone: '$(Read-Id 'Status')'" ((Read-Id 'Status') -notmatch "can't find"); Save-View 'o-ask'; Push-Button (Find-Id 'SheetNo')
        $s = Scan-One 'fine.exe'; Test-That "nothing: $s" ($s -eq 'Microsoft Defender found nothing in fine.exe.'); Test-That 'the word safe is not used' ("$s$(Read-Id 'Status')" -notmatch '\bsafe\b'); Test-That 'a line says so' (Find-Name 'Nothing found in fine.exe'); Save-View 'o-nothing'
        $s = Scan-One $cafe; Test-That "letters with accents: $s" ($s -match 'found nothing')
        $s = Scan-One 'looks bad.exe'; Test-That "a virus: $s" ($s -match "^looks bad.exe looks dangerous"); Test-That 'it can go to the bin' (Find-Name 'Move looks bad.exe to the Recycle Bin'); Test-That 'the older line is gone' (-not (Find-Name 'Nothing found in fine.exe')); Test-That 'the file is still there' (Test-Path "$made\looks bad.exe"); Save-View 'o-bad'
        $s = Scan-One 'broken.exe'; Test-That "Defender can't: $s" ($s -match "couldn't check")
        Select-One 'slow.exe'; Push-Button (Find-Id 'SheetYes'); [void](Wait-Until { Find-Name "Stop: Scanning slow.exe$([char]0x2026)" }); Push-Button (Find-Name "Stop: Scanning slow.exe$([char]0x2026)"); Test-That "stop: $(if (Wait-Until { (Read-Id 'Status') -match '^Stopped' } 10) { Read-Id 'Status' })" ((Read-Id 'Status') -match '^Stopped')

        "Defender can't, so ClamAV looks"
        Copy-Item "$make\clam" "$dir\clam" -Recurse
        $s = Scan-One 'broken.exe'; Test-That "nothing: $s" ($s -eq 'ClamAV found nothing in broken.exe.'); $s = Scan-One 'broken looks bad.zip'; Test-That "a virus: $s" ($s -match 'dangerous')
        $s = Scan-One 'broken locked.zip'; Test-That "with a password: $s" ($s -match "couldn't check.*password"); $s = Scan-One 'broken huge.zip'; Test-That "too much in it: $s" ($s -match "couldn't check.*too much")

        "dropped on the icon while Broom is open"
        $q = Start-Process "$dir\Broom.exe" "`"$made\fine.exe`"" -PassThru; Test-That 'the second start ends' ($q.WaitForExit(15000)); Test-That "it asks: $(if (Wait-Until { Test-Asked } 10) { Read-Id 'SheetTitle' })" ((Read-Id 'SheetTitle') -eq 'Scan fine.exe?'); Test-That 'the name is forgotten' (-not (Test-Path "$dir\data\scan.txt")); if (Test-Asked) { Push-Button (Find-Id 'SheetNo') }
        Select-One 'fine.exe'; $q = Start-Process "$dir\Broom.exe" "`"$made\looks bad.exe`"" -PassThru; [void]$q.WaitForExit(15000); Start-Sleep 1; Test-That 'an open question stays' ((Read-Id 'SheetTitle') -eq 'Scan fine.exe?'); Push-Button (Find-Id 'SheetNo')
        Test-That "the file comes after it: $(if (Wait-Until { (Test-Asked) -and (Read-Id 'SheetTitle') -eq 'Scan looks bad.exe?' } 10) { Read-Id 'SheetTitle' })" ((Read-Id 'SheetTitle') -eq 'Scan looks bad.exe?'); Test-That 'and is forgotten too' (-not (Test-Path "$dir\data\scan.txt")); if (Test-Asked) { Push-Button (Find-Id 'SheetNo') }

        "the weekly reminder"
        Test-That 'it is off at first' (-not (Select-String "$dir\data\prefs.txt" -Pattern 'safetyweekly=on' -Quiet)); $sw = Find-Id 'SafetyWeeklySwitch'; $sw.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Start-Sleep -Milliseconds 400; Test-That "on: $(Read-Id 'Status')" (Select-String "$dir\data\prefs.txt" -Pattern 'safetyweekly=on' -Quiet)
        [void]$p.CloseMainWindow(); [void]$p.WaitForExit(8000)
        foreach ($x in @(8, $true), @(6, $false)) { [IO.File]::WriteAllText("$dir\data\prefs.txt", "agreed=yes`nadmin=each`nsafetyweekly=on`nsafetychecked=$((Get-Date).AddDays(-$x[0]).ToString('s'))"); [IO.File]::WriteAllText("$dir\data\clean.txt", 'off '); Remove-Item "$dir\data\scan.txt" -ErrorAction Ignore; Open-Copy; $asked = Wait-Until { Test-Asked } 6; Test-That "after $($x[0]) days: $(if ($asked) { Read-Id 'SheetTitle' } else { 'no question' })" ([bool]$asked -eq $x[1] -and (-not $x[1] -or (Read-Id 'SheetTitle') -eq 'Time for the weekly safety check')); [void]$p.CloseMainWindow(); [void]$p.WaitForExit(4000); if (-not $p.HasExited) { $p.Kill(); [void]$p.WaitForExit(4000) } }
    } finally { if ($p -and -not $p.HasExited) { $p.Kill() }; Start-Sleep -Milliseconds 300; & $clean; Remove-Item "$dir\data\clean.txt" -ErrorAction Ignore }
}

"--- the real Defender, with a harmless text file"
$at = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows Defender' -ErrorAction Ignore).InstallLocation; $run = "$at", "$env:ProgramFiles\Windows Defender" | Where-Object { $_ } | ForEach-Object { Join-Path $_ 'MpCmdRun.exe' } | Where-Object { Test-Path $_ } | Select-Object -First 1
$on = try { (Get-CimInstance -Namespace root\Microsoft\Windows\Defender -ClassName MSFT_MpComputerStatus -ErrorAction Stop).AntivirusEnabled } catch { $false }
if ($on -and $run) { $f = "$env:TEMP\Broom harmless test.txt"; [IO.File]::WriteAllText($f, 'made for a test'); $said = (& $run -Scan -ScanType 3 -File $f -DisableRemediation | Out-String); "      ended with $LASTEXITCODE"; $said.Trim() -split "`r?`n" | ForEach-Object { "      $_" }; Test-That "Broom reads it: $(Read-Said $LASTEXITCODE $said)" ((Read-Said $LASTEXITCODE $said) -eq 'nothing'); Remove-Item $f } else { '      it is off here, so nothing was tried' }
"$([int]((Get-Date) - $t0).TotalSeconds) seconds"
