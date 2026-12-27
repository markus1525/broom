# The style House: every room and its panel, borders and tooltips, the keyboard, a small window, the check of everything, and the way back to Classic. Run prepare.ps1 first.
$t0 = Get-Date; if ($env:CI) { Add-Type 'using System; using System.Runtime.InteropServices; public static class Ani { [DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint a, uint b, IntPtr c, uint f); }'; [void][Ani]::SystemParametersInfo(0x1043, 0, [IntPtr]1, 2) } # GitHub's machines have animations off
 . "$PSScriptRoot\common.ps1"; Add-Type -AssemblyName System.Windows.Forms
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
function Wait-Until($what, [int]$seconds = 60) { for ($i = 0; $i -lt $seconds * 4; $i++) { if (& $what) { return $true }; Start-Sleep -Milliseconds 250 }; $false }
function Save-Whole([string]$n) { [void][T]::GetWindowRect($hw, [ref]$r); $script:w = $r.r - $r.l; $script:h = $r.b - $r.t; $i = New-Object Drawing.Bitmap $w, $h; $g = [Drawing.Graphics]::FromImage($i); $dc = $g.GetHdc(); [void][T]::PrintWindow($hw, $dc, 2); $g.ReleaseHdc($dc); $g.Dispose(); $i.Save("$dir\house-$n.png"); $i.Dispose() }
function Push-Thing([string]$id) { $e = Find-Id $id; if ($e) { Push-Button $e; Start-Sleep -Milliseconds 500 } else { "FAIL  not there: $id" } }
function Enter-Room([string]$n) { for ($k = 0; $k -lt 3 -and -not (Find-Id "HouseRoom$n"); $k++) { Push-Thing 'HouseBack' }; for ($k = 0; $k -lt 2 -and (Find-Id "HouseRoom$n"); $k++) { Push-Thing "HouseRoom$n" }; Start-Sleep -Milliseconds 700 }
function Alive { -not $p.HasExited }
foreach ($look in 'dark', 'light') {
    "--- $look"; $dir = "$PSScriptRoot\$look"; [IO.File]::WriteAllText("$dir\data\prefs.txt", "agreed=yes`nadmin=each`nstyle=house")
    try {
        Open-Copy; Test-That 'it opens as a house' (Wait-Until { Find-Id 'HouseRoomStorage' } 20); Start-Sleep -Seconds 6; Test-That 'no side menu' (-not (Find-Id 'TabHome')); Save-Whole '1-home'
        foreach ($room in 'Startup', 'Apps', 'Health', 'Safety') { Push-Thing "HouseRoom$room"; Test-That "$room selected: $(Read-Id 'HeadTitle')" ((Read-Id 'HeadTitle') -eq $room); Save-Whole "2-home-$room" }
        foreach ($room in 'Storage', 'Startup', 'Apps', 'Health', 'Safety') { Enter-Room $room; Test-That "in $room" (-not (Find-Id "HouseRoom$room") -and (Find-Id 'HouseBack')); Save-Whole "3-$room" }
        Push-Thing 'HouseSettings'; Test-That 'Settings, with both pictures' ((Find-Id 'StyleClassic') -and (Find-Id 'StyleHouse')); Save-Whole '4-settings'
        Push-Thing 'HouseDiary'; Save-Whole '4-diary'; Push-Thing 'HouseBack'

        "borders and tooltips"
        $e = Find-Id 'HouseRoomApps'; $b = $e.Current.BoundingRectangle; [void][T]::SetForegroundWindow($hw); [void][T]::SetCursorPos([int]($b.X + $b.Width / 2), [int]($b.Y + $b.Height / 2)); [T]::mouse_event(1, 1, 1, 0, [IntPtr]::Zero); Start-Sleep -Milliseconds 1500; Save-Whole '5-pointer'
        [void][T]::SetCursorPos(0, 0); $e = Find-Id 'HouseRoomHealth'; $e.SetFocus(); [Windows.Forms.SendKeys]::SendWait('{TAB}'); Start-Sleep -Milliseconds 1200; Test-That "keyboard on: $($A::FocusedElement.Current.Name)" ($A::FocusedElement.Current.AutomationId -like 'House*'); Save-Whole '5-keyboard'; Test-That "read aloud: $($e.Current.Name) / $($e.Current.HelpText)" ($e.Current.Name -match 'Health' -and $e.Current.HelpText)

        "a box, and an app"
        Enter-Room 'Storage'; Push-Thing 'HouseBoxBigfiles'; Test-That "it asks first: $(Read-Id 'SheetTitle')" (Read-Id 'SheetTitle'); Save-Whole '6-ask'; Push-Button (Find-Id 'SheetYes'); Start-Sleep -Seconds 5; Save-Whole '6-box'
        Enter-Room 'Apps'; $app = $root.FindAll($TS::Descendants, [Windows.Automation.Condition]::TrueCondition) | Where-Object { $_.Current.AutomationId -like 'HouseApp*' } | Select-Object -First 1; Test-That 'apps on the shelves' $app; if ($app) { Push-Button $app; Start-Sleep -Milliseconds 700; Save-Whole '6-app' }

        "a small window"
        $t = $root.GetCurrentPattern([Windows.Automation.TransformPattern]::Pattern); $old = $root.Current.BoundingRectangle; $t.Resize(860, 600); Start-Sleep -Seconds 1; Save-Whole '7-small-apps'; Enter-Room 'Storage'; Save-Whole '7-small-storage'; Push-Thing 'HouseBack'; Save-Whole '7-small-home'; $t.Resize($old.Width, $old.Height); Start-Sleep -Milliseconds 700

        "check everything"
        Push-Thing 'HouseCheck'; Test-That "it asks first: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'Check everything?'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 600; $said = Read-Id 'RoomWorkText'; Test-That "progress: $said" ($said -match 'Checking everything'); foreach ($i in 1..12) { Save-Whole "8-checking$i"; Start-Sleep -Milliseconds 450 }
        Test-That "done: $(if (Wait-Until { (Read-Id 'Status') -match 'light|check everything' } 240) { Read-Id 'Status' })" ((Read-Id 'Status') -match 'light'); Save-Whole '9-done'; foreach ($room in 'Storage', 'Health', 'Safety') { Enter-Room $room; Save-Whole "9-$room" }

        "cleaning the made-up files"
        Enter-Room 'Storage'; Push-Thing 'HouseBack'; Push-Thing 'HouseRoomStorage'; if (-not (Find-Id 'HouseRoomStorage')) { Push-Thing 'HouseBack' }
        $clean = $root.FindAll($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty, [Windows.Automation.ControlType]::Button))) | Where-Object { $_.Current.Name -match '^Clean \d' } | Select-Object -First 1; Test-That "a button to clean: $($clean.Current.Name)" $clean
        if ($clean) { Push-Button $clean; Test-That "it asks first: $(Read-Id 'SheetTitle')" (Read-Id 'SheetTitle'); Push-Button (Find-Id 'SheetYes'); foreach ($i in 1..6) { Save-Whole "b-cleaning$i"; Start-Sleep -Milliseconds 250 }; Test-That 'it says how much is free again' (Wait-Until { (Read-Id 'Status') -match 'free|clean' } 40); "      $(Read-Id 'Status')"; Save-Whole 'b-cleaned'; Test-That 'the new file stays' (Test-Path "$dir\test-files\Temp\new file.txt") }

        "back to Classic, without a restart"
        Push-Thing 'HouseSettings'; (Find-Id 'StyleClassic').GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Start-Sleep -Seconds 1; Test-That 'Classic, with its menu' (Find-Id 'TabHome'); Test-That 'no house left' (-not (Find-Id 'HouseBack')); Save-Whole 'a-classic-settings'
        foreach ($tab in 'TabHome', 'TabStorage', 'TabMine', 'TabStart', 'TabHealth', 'TabSafety') { Use-Tab $tab; Start-Sleep -Milliseconds 500; Save-Whole "a-classic-$tab" }
        Use-Tab 'TabSettings'; (Find-Id 'StyleHouse').GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Start-Sleep -Seconds 1; Test-That 'and House again' (Find-Id 'HouseBack'); Test-That 'the choice is kept' ([IO.File]::ReadAllText("$dir\data\prefs.txt") -match 'style=house'); Test-That 'still running' (Alive)
    } catch { "FAIL  $($_.Exception.Message) at $($_.InvocationInfo.ScriptLineNumber)"; if (Alive) { Save-Whole 'x-stopped' } } finally { if ($p -and -not $p.HasExited) { $p.Kill(); [void]$p.WaitForExit(5000) }; [IO.File]::WriteAllText("$dir\data\prefs.txt", "agreed=yes`nadmin=each`nstyle=classic") }
}
"took $([int]((Get-Date) - $t0).TotalSeconds) s"
