$copy='light'
$t0=Get-Date; . "$PSScriptRoot\common.ps1"; $dir="$PSScriptRoot\$copy"
function Test-That([string]$n,$ok){ "$(if($ok){'pass'}else{'FAIL'})  $n" }
function Set-Place($x,$y,$a,$b){ $o=$root.GetCurrentPattern([Windows.Automation.TransformPattern]::Pattern); $o.Move($x,$y); $o.Resize($a,$b); Start-Sleep -Milliseconds 700; [void][T]::GetWindowRect($hw,[ref]$r); $script:w=$r.r-$r.l; $script:h=$r.b-$r.t; "window $w x $h" }
function Get-Toggle($id){ (Find-Id $id).GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern) }
try { Open-Copy; Start-Sleep -Milliseconds 2500; Set-Place 380 180 1500 1000
 Use-Tab 'TabStorage'; Test-That 'no Clean button before a scan' (-not (Find-Name 'Clean')); Push-Button (Find-Name 'Scan for temporary files'); Push-Button (Find-Id 'SheetYes'); for($i=0;$i -lt 60 -and -not (Find-Name 'Clean');$i++){ Start-Sleep -Milliseconds 300 }; Save-View 'n-scan'
 $boxes={ $root.FindAll($TS::Descendants,(New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty,[Windows.Automation.ControlType]::CheckBox))) | %{ "$($_.Current.Name)=$($_.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Current.ToggleState)" } }
 "after the scan: $((& $boxes) -join ', ')"; Test-That 'what is safe to clean is ticked' ([bool]((& $boxes) -match '^Temporary files=On')); Test-That 'the bin is not ticked' (-not ((& $boxes) -match 'Recycle Bin=On')); Save-View 'n-ticked'
 Push-Button (Find-Name 'Temporary files'); Test-That 'one click takes it away' ([bool]((& $boxes) -match '^Temporary files=Off')); Push-Button (Find-Name 'Temporary files')
 Use-Tab 'TabHome'; $was=Read-Id 'HomeNote'; "Home now: $was"; $p.Kill(); $p.WaitForExit(); Open-Copy; Start-Sleep -Milliseconds 2500; Set-Place 380 180 1500 1110; "Home after opening again: $(Read-Id 'HomeNote')"; Save-View 'n-home'
} finally { $p.Kill(); "took $([int]((Get-Date)-$t0).TotalSeconds) s" }
