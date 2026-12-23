$t0 = Get-Date; . "$PSScriptRoot\common.ps1"; $dir = "$PSScriptRoot\dark"
Add-Type -AssemblyName System.Windows.Forms, WindowsBase
Add-Type 'using System; using System.Runtime.InteropServices; public static class Fg { [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow(); }'
function Test-Front { if ([Fg]::GetForegroundWindow() -ne $hw) { [void][T]::SetForegroundWindow($hw); Start-Sleep -Milliseconds 300 }; [Fg]::GetForegroundWindow() -eq $hw }
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
# A real click, but only when the test window itself is under that spot.
function Click-At($e) {
    $b = $e.Current.BoundingRectangle; $x = [int]($b.X + [Math]::Min(20, $b.Width / 2)); $y = [int]($b.Y + $b.Height / 2)
    $under = $A::FromPoint((New-Object Windows.Point $x, $y)); if ($under.Current.ProcessId -ne $p.Id) { 'covered by another window'; return }
    [void][T]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 120; [T]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 60; [T]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 450
}
function Test-On([string]$id) { (Find-Id $id).GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Current.ToggleState -eq 'On' }
$old = [Windows.Forms.Cursor]::Position
try {
    Open-Copy; Start-Sleep -Milliseconds 2500
    Use-Tab 'TabStorage'; Use-Tab 'TabStart'; Test-That 'Startup asks first' ([bool](Find-Id 'SheetYes')); Push-Button (Find-Id 'SheetNo'); Test-That 'Not now: back on Storage' (Test-Tab 'TabStorage')
    Use-Tab 'TabHealth'; Push-Button (Find-Id 'SheetNo'); Test-That 'Not now on Health: back on Storage' (Test-Tab 'TabStorage')
    # Startup, then straight to Health without an answer possible: the notice blocks the tabs, so come from Home
    Use-Tab 'TabHome'; Use-Tab 'TabHealth'; Push-Button (Find-Id 'SheetNo'); Test-That 'Not now from Home: back on Home' (Test-Tab 'TabHome')

    Use-Tab 'TabStorage'; $look = Find-Name 'Look: Big files'; $look.SetFocus(); Push-Button $look; Test-That 'notice opened' ([bool](Find-Id 'SheetNo')); Push-Button (Find-Id 'SheetNo'); Start-Sleep -Milliseconds 200
    Test-That "Cancel gives the keyboard back to the button (now: $($A::FocusedElement.Current.Name))" ($A::FocusedElement.Current.Name -eq 'Look: Big files')

    Use-Tab 'TabSettings'
    if (Test-Front) {
        $was = Test-On 'TellSwitch'; Click-At (Find-Name 'If another window is in front'); Test-That 'click on the row turns the switch' ((Test-On 'TellSwitch') -ne $was)
        Click-At (Find-Id 'TellSwitch'); Test-That 'click left of the switch turns it once, not twice' ((Test-On 'TellSwitch') -eq $was)
        Use-Tab 'TabStorage'; Click-At (Find-Name 'Old and forgotten files'); $q = Read-Id 'SheetTitle'; Test-That "click on a Storage row opens its notice ($q)" ($q -eq 'Look through Downloads?')
        $n = Find-Id 'SheetNo'; if ($n) { Push-Button $n }
        Use-Tab 'TabSettings'; Push-Button (Find-Name 'About Broom' | ForEach-Object { $root.FindFirst($TS::Descendants, (New-Object Windows.Automation.AndCondition ((New-Object Windows.Automation.PropertyCondition ($A::NameProperty, 'About Broom')), (New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button)))) ) })
        Test-That "About opened" ([bool](Find-Name 'Broom 1.7')); Save-View 'v-about'
        if (Test-Front) { [Windows.Forms.SendKeys]::SendWait('%{LEFT}'); Start-Sleep -Milliseconds 400; Test-That 'Alt+Left goes back to Settings' (Test-Tab 'TabSettings') } else { 'not in front: Alt+Left not tested' }
    } else { 'not in front: clicks not tested' }

    Use-Tab 'TabHistory'; Test-That 'empty History has no bin button' (-not (Find-Id 'OpenBin')); Push-Button (Find-Name 'Go to Apps'); Test-That 'Go to Apps' (Test-Tab 'TabMine')
    Use-Tab 'TabHome'; Start-Sleep -Milliseconds 200; $box = Find-Id 'HomeSearch'
    foreach ($word in 'twice', 'windows', 'motion', 'who made', 'cycles', 'processor') { $box.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue($word); Start-Sleep -Milliseconds 250; $f = (Find-Id 'Home').FindAll($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button))) | ForEach-Object { $_.Current.Name } | Where-Object { $_ -notmatch 'Clear' } | Select-Object -First 3; "search '$word': $($f -join ', ')" }
}
finally { [Windows.Forms.Cursor]::Position = $old; if ($p) { $p.Kill() }; "took $([int]((Get-Date) - $t0).TotalSeconds) s" }

