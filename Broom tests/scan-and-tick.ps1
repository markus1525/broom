$copy='light'
$t0=Get-Date; . "$PSScriptRoot\common.ps1"; $dir="$PSScriptRoot\$copy"
function Test-That([string]$n,$ok){ "$(if($ok){'pass'}else{'FAIL'})  $n" }
function Set-Place($x,$y,$a,$b){ $o=$root.GetCurrentPattern([Windows.Automation.TransformPattern]::Pattern); $o.Move($x,$y); $o.Resize($a,$b); Start-Sleep -Milliseconds 700; [void][T]::GetWindowRect($hw,[ref]$r); $script:w=$r.r-$r.l; $script:h=$r.b-$r.t; "window $w x $h" }
function Get-Toggle($id){ (Find-Id $id).GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern) }
try { Open-Copy; Start-Sleep -Milliseconds 2500; Set-Place 380 180 1500 1000
 Use-Tab 'TabStorage'; Test-That 'no Tick button before a scan' (-not (Find-Name 'Tick the safe ones')); Push-Button (Find-Name 'Scan for temporary files'); Push-Button (Find-Id 'SheetYes'); for($i=0;$i -lt 60 -and -not (Find-Name 'Tick the safe ones');$i++){ Start-Sleep -Milliseconds 300 }; Save-View 'n-scan'
 $boxes={ $root.FindAll($TS::Descendants,(New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty,[Windows.Automation.ControlType]::CheckBox))) | %{ "$($_.Current.Name)=$($_.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Current.ToggleState)" } }
 "before: $((& $boxes) -join ', ')"; Push-Button (Find-Name 'Tick the safe ones'); "after: $((& $boxes) -join ', ')"; Test-That 'the bin is not ticked' (-not ((& $boxes) -match 'Recycle Bin=On')); Save-View 'n-ticked'
 Push-Button (Find-Name 'Untick'); Test-That 'Untick takes them away' (-not ((& $boxes) -match '^(Temporary files|Crash reports)=On'))
 Use-Tab 'TabHome'; $was=Read-Id 'HomeNote'; "Home now: $was"; $p.Kill(); $p.WaitForExit(); Open-Copy; Start-Sleep -Milliseconds 2500; Set-Place 380 180 1500 1110; "Home after opening again: $(Read-Id 'HomeNote')"; Save-View 'n-home'
} finally { $p.Kill(); "took $([int]((Get-Date)-$t0).TotalSeconds) s" }
