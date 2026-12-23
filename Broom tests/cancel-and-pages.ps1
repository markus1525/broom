$t0 = Get-Date; $dir = "$PSScriptRoot\light"; . "$dir\..\common.ps1"
Open-Copy; Start-Sleep -Milliseconds 900; $c = Find-Id 'CoverName'; "motion off, cover shown: " + [bool]($c -and -not $c.Current.IsOffscreen); Save-View 'light-home'
"storage check, stay"; Use-Tab 'TabStorage'; Push-Button (Find-Name 'Scan for temporary files'); Save-View 'light-sheet'; Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 900; "  during: " + (Read-Id 'PageNote')
"go to History meanwhile"; Use-Tab 'TabHistory'; for ($k = 0; $k -lt 14; $k++) { Start-Sleep -Milliseconds 700; $m = Read-Id 'Status'; if ($m -match 'done') { break } }; "  on History: $(Test-Tab 'TabHistory'), message: $m"
Use-Tab 'TabStorage'; "  Storage afterwards: " + (Read-Id 'PageNote'); Save-View 'light-storage'
"cancel from Home"; Push-Button (Find-Name 'Scan for temporary files'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 800; "  during: " + (Read-Id 'PageNote')
Use-Tab 'TabHome'; $stop = Find-Id 'CheckStop'; "  cancel button on Home: " + [bool]($stop -and -not $stop.Current.IsOffscreen)
Start-Sleep -Seconds 5; Use-Tab 'TabHome'; Start-Sleep -Milliseconds 300; $go = $root.FindAll($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button))) | Where-Object { $_.Current.Name -match 'health check|Check again' -and -not $_.Current.IsOffscreen } | Select-Object -First 1
"  start with: " + $go.Current.Name; Push-Button $go; Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 700; "  title: " + (Read-Id 'CheckTitle'); Push-Button (Find-Id 'CheckStop'); "  note right after Cancel: " + (Read-Id 'CheckNote'); Start-Sleep -Milliseconds 1200; "  message: " + (Read-Id 'Status')
Use-Tab 'TabStorage'; "  Storage says: " + (Read-Id 'PageNote')
Use-Tab 'TabHealth'; $y = Find-Id 'SheetYes'; if ($y -and -not $y.Current.IsOffscreen) { Push-Button $y }; Start-Sleep -Milliseconds 2500; Save-View 'light-health'
"alive $(-not $p.HasExited)"; $p.Kill(); "took $([int]((Get-Date)-$t0).TotalSeconds) s"