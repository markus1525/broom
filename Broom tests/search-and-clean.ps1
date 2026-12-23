$t0 = Get-Date; $dir = "$PSScriptRoot\dark"; . "$dir\..\common.ps1"
function Set-Text([string]$id, [string]$v) { (Find-Id $id).GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue($v); Start-Sleep -Milliseconds 350 }
function Get-Shown { ($root.FindAll($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button))) | Where-Object { -not $_.Current.IsOffscreen } | ForEach-Object { $_.Current.Name }) -join ' | ' }
function Switch-Box([string]$n) { (Find-Name $n).GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Start-Sleep -Milliseconds 250 }
function Box-On([string]$n) { (Find-Name $n).GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Current.ToggleState }
Open-Copy; Start-Sleep -Milliseconds 2200; Save-View 'd-home'
foreach ($q in 'duplicate','laggy','ram','zoom','xyzq') { Set-Text 'HomeSearch' $q; "[$q] " + (Get-Shown); if ($q -eq 'ram') { Save-View 'd-find' } }
Save-View 'd-none'; Push-Button (Find-Id 'HomeClear'); "after x: text '" + (Find-Id 'HomeSearch').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value + "', tiles back: " + [bool](Find-Name 'App updates')
"--- files"; Use-Tab 'TabStorage'; Push-Button (Find-Name 'Scan for temporary files'); Push-Button (Find-Id 'SheetYes')
for ($k = 0; $k -lt 40 -and -not (Find-Name 'See files: Temporary files'); $k++) { Start-Sleep -Milliseconds 250 }; Save-View 'd-storage'
"ticked at first: " + (Box-On 'Temporary files'); Switch-Box 'Temporary files'
Push-Button (Find-Name 'See files: Temporary files'); "page: " + (Read-Id 'PageTitle') + ' / ' + (Read-Id 'PageNote'); Save-View 'd-files'; Push-Button (Find-Id 'PageBack'); "still ticked: " + (Box-On 'Temporary files')
Switch-Box 'Edge cache'; $bin = Find-Name 'Recycle Bin'; "bin row shown: " + [bool]$bin
$late = "$dir\test-files\Temp\came later.tmp"; 'x' | Out-File $late; $o = (Get-Date).AddDays(-30); [IO.File]::SetCreationTime($late, $o); [IO.File]::SetLastWriteTime($late, $o)
$go = $root.FindAll($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button))) | Where-Object { $_.Current.Name -match '^(Clean|Empty)' } | Select-Object -First 1; "button: " + $go.Current.Name; Push-Button $go; Start-Sleep -Milliseconds 700; Save-View 'd-notice'; Push-Button (Find-Name 'Open full list'); Start-Sleep -Milliseconds 1500; "list file: " + @(Get-Content "$dir\data\cleaning-list.txt").Count + ' lines, first: ' + (Get-Content "$dir\data\cleaning-list.txt" -TotalCount 2 | Out-String).Trim()
if ((Find-Id 'SheetYes').Current.Name -eq 'Clean') { Push-Button (Find-Id 'SheetYes'); Start-Sleep -Seconds 2; "message: " + (Read-Id 'Status') } else { 'NOT CLEANED, bin was in it' }
"left on disk: " + ((Get-ChildItem "$dir\test-files" -Recurse -File | ForEach-Object { $_.FullName.Substring($dir.Length + 12) }) -join '; '); Save-View 'd-after'
"alive $(-not $p.HasExited)"; $p.Kill(); "took $([int]((Get-Date)-$t0).TotalSeconds) s"
