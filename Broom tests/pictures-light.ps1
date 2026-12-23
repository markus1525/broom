$t0 = Get-Date; . "$PSScriptRoot\common.ps1"; $dir = "$PSScriptRoot\light"
function Scroll-Pane([string]$id, [double]$to) { $sp = (Find-Id $id).GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern); if ($sp.Current.VerticallyScrollable) { $sp.SetScrollPercent(-1, $to); Start-Sleep -Milliseconds 500 } }
Open-Copy; Start-Sleep -Milliseconds 2300; Save-View 'u-home'; Scroll-Pane 'Home' 100; Save-View 'u-home2'
Use-Tab 'TabMine'; Start-Sleep -Milliseconds 2500; Save-View 'u-apps'
Use-Tab 'TabStart'; Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 1800; Save-View 'u-start'
Use-Tab 'TabHealth'; Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 2500; Save-View 'u-health'
Use-Tab 'TabStorage'; Save-View 'u-storage'; Use-Tab 'TabHistory'; Save-View 'u-history'; Use-Tab 'TabPc'; Start-Sleep -Milliseconds 1500; Save-View 'u-pc'
Use-Tab 'TabNotices'; Save-View 'u-notices'; Use-Tab 'TabAccount'; Save-View 'u-account'; Use-Tab 'TabSettings'; Save-View 'u-settings'
Use-Tab 'TabHome'; $go = $root.FindAll($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button))) | Where-Object { $_.Current.Name -match 'health check' } | Select-Object -First 1; Push-Button $go; Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 7500; Save-View 'u-check'; $b = Find-Id 'CheckStop'; if ($b) { Push-Button $b }; Start-Sleep -Milliseconds 500; Save-View 'u-result'
$p.Kill(); "took $([int]((Get-Date)-$t0).TotalSeconds) s"

