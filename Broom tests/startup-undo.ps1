$copy='dark'
$t0=Get-Date; . "$PSScriptRoot\common.ps1"; $dir="$PSScriptRoot\$copy"
function Test-That([string]$n,$ok){ "$(if($ok){'pass'}else{'FAIL'})  $n" }
function Set-Place($x,$y,$a,$b){ $o=$root.GetCurrentPattern([Windows.Automation.TransformPattern]::Pattern); $o.Move($x,$y); $o.Resize($a,$b); Start-Sleep -Milliseconds 700; [void][T]::GetWindowRect($hw,[ref]$r); $script:w=$r.r-$r.l; $script:h=$r.b-$r.t; "window $w x $h" }
function Get-Toggle($id){ (Find-Id $id).GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern) }
try { Open-Copy; Start-Sleep -Milliseconds 2500; Set-Place 20 20 300 300
 foreach($x in 'Mine','Settings','History'){ Use-Tab "Tab$x"; Start-Sleep -Milliseconds 500; Save-View "m-$x" }
 Use-Tab 'TabStart'; Start-Sleep -Milliseconds 2500; Save-View 'm-start'; Test-That 'groups are closed at first' (-not (Find-Name 'Turn off Broom test entry at startup')); Push-Button (Find-Name 'Open: Other helpers'); Save-View 'm-start-open'
 Push-Button (Find-Name 'Turn off Broom test entry at startup'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 1800; "message: $(Read-Id 'Status')"; Test-That 'Undo is offered' ((Read-Id 'Act') -eq 'Undo'); Save-View 'm-undo'
 Test-That 'it is off' ([bool](Find-Name 'Turn on Broom test entry at startup')); Push-Button (Find-Id 'Act'); Start-Sleep -Milliseconds 1800; Test-That 'Undo turned it on again' ([bool](Find-Name 'Turn off Broom test entry at startup')); Test-That 'Undo is gone' (-not (Find-Id 'Act')); "message: $(Read-Id 'Status')"
 Use-Tab 'TabSettings'; (Get-Toggle 'BigSwitch').Toggle(); Start-Sleep -Milliseconds 600; [void][T]::GetWindowRect($hw,[ref]$r); $w=$r.r-$r.l; $h=$r.b-$r.t; "bigger text, smallest window: $w x $h"; Save-View 'g-Settings'
 foreach($x in 'Home','Mine','Storage'){ Use-Tab "Tab$x"; Start-Sleep -Milliseconds 500; Save-View "g-$x" }
 Use-Tab 'TabSettings'; (Get-Toggle 'BigSwitch').Toggle(); Start-Sleep -Milliseconds 300
} finally { $p.Kill(); "took $([int]((Get-Date)-$t0).TotalSeconds) s" }
