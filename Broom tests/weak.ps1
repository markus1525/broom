# Safety: weak spots, the Wi-Fi check and tracker help, with a made-up Wi-Fi, made-up browsers and the made-up list of winget. Run prepare.ps1 first.
# It only looks. It reads this device's own settings and waiting updates, changes nothing, and opens no browser.
$t0 = Get-Date; . "$PSScriptRoot\common.ps1"
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
function Wait-Until($what, [int]$seconds = 60) { for ($i = 0; $i -lt $seconds * 4; $i++) { if (& $what) { return $true }; Start-Sleep -Milliseconds 250 }; $false }
function Read-Texts { @($root.FindAll($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty, [Windows.Automation.ControlType]::Text))) | ForEach-Object { $_.Current.Name }) }
function Scroll-More([double]$to) { $s = (Find-Id 'More').GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern); if ($s.Current.VerticallyScrollable) { $s.SetScrollPercent(-1, $to); Start-Sleep -Milliseconds 400 } }

"--- the rules, without a window"
$b = [Reflection.Assembly]::LoadFrom("$PSScriptRoot\dark\Broom.exe"); $weak = $b.GetType('Weak'); $wifi = $b.GetType('Wifi')
foreach ($x in @('Java 7 Update 80', $true), @('Java 8 Update 481', $false), @('Java(TM) 6 Update 45', $true), @('Adobe Reader XI (11.0.23)', $true), @('Adobe Acrobat (64-bit)', $false), @('Microsoft Office Professional Plus 2016', $true), @('Microsoft Office LTSC Professional Plus 2024 - en-us', $false), @('Python 3.14.2 (64-bit)', $false), @('Python 2.7.18', $true), @('Microsoft Silverlight', $true)) { $why = $weak.GetMethod('Over').Invoke($null, @($x[0])); Test-That "$($x[0]): $why" ([bool]$why -eq $x[1]) }
foreach ($x in @($false, 1, 0, 'open'), @($true, 1, 1, 'wep'), @($true, 2, 0x101, 'wep'), @($true, 4, 2, 'wpa'), @($true, 7, 4, 'wpa2'), @($true, 7, 2, 'wpa'), @($true, 9, 4, 'wpa3'), @($true, 10, 4, 'owe'), @($true, 99, 4, '')) { $k = $wifi.GetMethod('Kind').Invoke($null, @($x[0], $x[1], $x[2])); Test-That "sign-in $($x[1]), lock $($x[2]): '$k'" ($k -eq $x[3]) }
foreach ($x in @('open', 1), @('wep', 2), @('wpa', 1), @('mixed', -1), @('wpa2', 0), @('wpa3', 0), @('owe', 0), @('none', -1), @('shut', -1), @('', -1)) { $s = $wifi.GetMethod('Say').Invoke($null, @($x[0])); Test-That "'$($x[0])': $($s.Title)" ($s.Level -eq $x[1] -and "$($s.Title) $($s.Note)" -notmatch '\bsafe\b') }

foreach ($look in 'dark', 'light') {
    "--- $look"; $dir = "$PSScriptRoot\$look"; $browser = "$dir\test-files\Local\Google\Chrome\User Data"; $had = Test-Path $browser
    New-Item -ItemType Directory -Force $browser | Out-Null; [IO.File]::WriteAllText("$dir\wifi.txt", 'open'); [IO.File]::WriteAllText("$dir\data\prefs.txt", "agreed=yes`nadmin=each")
    try {
        Open-Copy; Start-Sleep -Milliseconds 2000; Test-That 'Home has the tiles' ((Find-Name 'Weak spots') -and (Find-Name 'Wi-Fi check') -and (Find-Name 'Tracker help')); Use-Tab 'TabSafety'; Save-View 'w-empty'

        "Wi-Fi"
        Push-Button (Find-Name 'Check the Wi-Fi'); Test-That "it asks first: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'Check your Wi-Fi?'); Save-View 'w-ask'; Push-Button (Find-Id 'SheetYes'); [void](Wait-Until { (Read-Id 'Status') -match 'Wi-Fi' })
        Test-That "open: $(Read-Id 'Status')" ((Read-Id 'Status') -eq 'This Wi-Fi has no password.'); Test-That 'the page went down to the result' (-not (Find-Name 'This Wi-Fi has no password').Current.IsOffscreen); Show-All; $t = Read-Texts; Test-That 'it says what it cannot see' ($t -contains "What Broom can't see"); Test-That 'the status on top counts it' ($t -contains '1 thing needs a look'); Scroll-More 100; Save-View 'w-wifi'; Scroll-More 0
        foreach ($x in @('wpa3', 'This Wi-Fi is well protected.'), @('shut', "Windows doesn't let Broom read this."), @('none', "You're not on Wi-Fi now.")) { [IO.File]::WriteAllText("$dir\wifi.txt", $x[0]); Push-Button (Find-Name 'Check the Wi-Fi'); Push-Button (Find-Id 'SheetYes'); [void](Wait-Until { (Read-Id 'Status') -eq $x[1] } 15); Test-That "$($x[0]): $(Read-Id 'Status')" ((Read-Id 'Status') -eq $x[1]) }

        "tracker help"
        Push-Button (Find-Name 'Show the privacy setting of each browser'); Test-That "status: $(Read-Id 'Status')" ((Read-Id 'Status') -match '^Broom opens the right setting'); Test-That 'Chrome and its button' ((Find-Name 'Open the privacy setting of Chrome') -and (Read-Texts) -match 'press Ctrl\+V and Enter there\. Choose Block third-party cookies$'); Scroll-More 100; Save-View 'w-trackers'; Scroll-More 0

        "weak spots, with the real settings of this device"
        Use-Tab 'TabHome'; Push-Button (Find-Name 'Weak spots'); Test-That "it asks first: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'Look for weak spots?'); Push-Button (Find-Id 'SheetYes'); $at = Get-Date; Test-That 'it ends' (Wait-Until { (Read-Id 'Status') -match 'weak spot' } 180); "      $(Read-Id 'Status') It took $([int]((Get-Date) - $at).TotalSeconds) seconds"
        Save-View 'w-weak-cards'; Show-All; $t = Read-Texts; foreach ($part in 'Unsafe settings', 'Missing updates', 'Old apps') { Test-That "part: $part" ($t -contains $part) }; Test-That 'the made-up winget list' ($t -match '^\d+ apps have a newer version$'); Test-That 'no word safe as a promise' (-not ($t -match '\bis safe\b')); $t | Where-Object { $_.Length -gt 3 } | ForEach-Object { "      $_" }; Scroll-More 60; Save-View 'w-weak'; Scroll-More 0
        Push-Button (Find-Name ($root.FindAll($TS::Descendants, [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name } | Where-Object { $_ -match '^App updates: \d' } | Select-Object -First 1)); Start-Sleep -Milliseconds 500; Test-That 'its button opens App updates, already filled' ((Read-Texts) -match '^Checked at'); Save-View 'w-updates'
    } finally { if ($p -and -not $p.HasExited) { $p.Kill() }; Start-Sleep -Milliseconds 300; Remove-Item "$dir\wifi.txt" -ErrorAction Ignore; if (-not $had) { Remove-Item "$dir\test-files\Local\Google" -Recurse -Force -ErrorAction Ignore } }
}
"done in $([int]((Get-Date) - $t0).TotalSeconds) seconds"
