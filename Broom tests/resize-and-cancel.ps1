param($copy = 'dark', $first = 700)
$t0=Get-Date; . "$PSScriptRoot\common.ps1"; $dir="$PSScriptRoot\$copy"
function Get-Colours($n){ $b=New-Object Drawing.Bitmap "$dir\$n.png"; $q=@{}; for($x=5;$x -lt $b.Width;$x+=40){ for($y=5;$y -lt $b.Height;$y+=40){ $q[$b.GetPixel($x,$y).ToArgb()]=1 } }; $b.Dispose(); $q.Count }
try { Open-Copy; Start-Sleep -Milliseconds 2500; Save-View 'q0'; "$copy start $w x $h : $(Get-Colours 'q0')"
 $o=$root.GetCurrentPattern([Windows.Automation.TransformPattern]::Pattern); $o.Resize($first,300); Start-Sleep -Milliseconds 700; [void][T]::GetWindowRect($hw,[ref]$r); $w=$r.r-$r.l; $h=$r.b-$r.t; Save-View 'q1'; "resized to $w x $h : $(Get-Colours 'q1')"
 $i=New-Object Drawing.Bitmap $w,$h; $g=[Drawing.Graphics]::FromImage($i); $g.CopyFromScreen($r.l,$r.t,0,0,$i.Size); $i.Save("$dir\q2.png"); $i.Dispose(); "from the screen: $(Get-Colours 'q2')"
 Push-Button (Find-Id 'ScanAgain'); $y=Find-Id 'SheetYes'; if($y){Push-Button $y}; Start-Sleep -Milliseconds 1500; Save-View 'q3'; "check page: $(Get-Colours 'q3')"; $k=Find-Id 'CheckStop'; $c0=Get-Date; if($k){Push-Button $k; while(((Get-Date)-$c0).TotalSeconds -lt 15 -and (Find-Id 'Check')){Start-Sleep -Milliseconds 100}; "cancel took $([math]::Round(((Get-Date)-$c0).TotalSeconds,1)) s, message: $(Read-Id 'Status')"; Save-View 'q4'} 
} finally { $p.Kill(); "took $([int]((Get-Date)-$t0).TotalSeconds) s" }
