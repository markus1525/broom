$t0 = Get-Date; $dir = "$PSScriptRoot\light"; . "$dir\..\common.ps1"
$l = foreach ($i in 0..90) { $w = (Get-Date).AddHours(-2 * $i - 1); $w.ToString('s') + "`tClaude|" + (1400 + 9 * $i) + "|C:\none\claude.exe`tGoogle Chrome|" + (900 + ($i % 7) * 120) + "|C:\Program Files\Google\Chrome\Application\chrome.exe" + $(if ($i % 5 -eq 0) { "`tZoom Workplace|760|C:\none\zoom.exe" }) + "`tNotepad++|310|C:\none\n.exe`tVLC media player|240|C:\none\v.exe`tHP tools|120|C:\none\h.exe" }
[array]::Reverse($l); [IO.File]::WriteAllLines("$dir\data\ram.txt", $l); [IO.File]::WriteAllLines("$dir\data\prefs.txt", [string[]]('motion=off','ramlog=on'))
Open-Copy; Start-Sleep -Milliseconds 1200; Save-View 'l-home'
Push-Button (Find-Name 'App updates'); "title: " + (Read-Id 'HeadTitle'); Save-View 'l-up0'; Push-Button (Find-Name 'Check for app updates'); Save-View 'l-upask'; Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 900; Save-View 'l-up'
$b = Find-Name 'Update VLC media player'; "update button there: " + [bool]$b; "HP one without button: " + (-not (Find-Name 'Update HP Connection Optimizer')); Push-Button $b; Start-Sleep -Milliseconds 300; Save-View 'l-upone'; Push-Button (Find-Id 'SheetNo')
Push-Button (Find-Name 'Back to Home'); "home tile: " + [bool](Find-Name '8 to update')
Push-Button (Find-Name 'RAM this week'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 2600; "hint: " + (Read-Id 'WeekHint'); Save-View 'l-week'
$sp = (Find-Id 'Health').GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern); $sp.SetScrollPercent(-1, 60); Start-Sleep -Milliseconds 700; Save-View 'l-week2'
Use-Tab 'TabSettings'; Push-Button (Find-Name 'About Broom'); Save-View 'l-about'
"alive $(-not $p.HasExited)"; $p.Kill(); "took $([int]((Get-Date)-$t0).TotalSeconds) s"
