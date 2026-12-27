Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes
Add-Type @"
using System; using System.Text; using System.Runtime.InteropServices; using System.Collections.Generic;
public static class T { delegate bool F(IntPtr h, IntPtr l);
 [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y);
 [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h,int n);
 [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
 [DllImport("user32.dll")] public static extern void mouse_event(uint f,int x,int y,int d,IntPtr e);
 [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out R r);
 [DllImport("user32.dll")] static extern bool EnumWindows(F f, IntPtr l); [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int p); [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
 public struct R { public int l,t,r,b; }
 public static List<string> Shown(int pid) { var o=new List<string>(); EnumWindows((h,l)=>{ int p; GetWindowThreadProcessId(h,out p); if(p==pid&&IsWindowVisible(h)){ var a=new StringBuilder(99); GetWindowText(h,a,99); o.Add(h+"|"+a);} return true; }, IntPtr.Zero); return o; }
}
"@
[void][T]::SetProcessDPIAware()
$A = [Windows.Automation.AutomationElement]; $TS = [Windows.Automation.TreeScope]
function Open-Copy { $script:p = Start-Process "$dir\Broom.exe" -PassThru; Find-Window }
function Find-Window { $script:hw = $null; for ($q=0; $q -lt 300 -and -not $script:hw; $q++) { Start-Sleep -Milliseconds 100; $m = [T]::Shown($p.Id) | Where-Object { $_ -match '\|Broom$' }; if ($m) { $script:hw = [IntPtr][int64]($m.Split('|')[0]) } }; $script:root = $A::FromHandle($hw); $script:r = New-Object T+R; [void][T]::GetWindowRect($hw,[ref]$r); $script:w=$r.r-$r.l; $script:h=$r.b-$r.t }
function Find-Id([string]$n) { $root.FindFirst($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::AutomationIdProperty, $n))) }
function Find-Name([string]$n) { $root.FindFirst($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::NameProperty, $n))) }
function Read-Id([string]$n) { $e = Find-Id $n; if ($e) { $e.Current.Name } else { '(not shown)' } }
function Use-Tab([string]$id) { (Find-Id $id).GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Start-Sleep -Milliseconds 350 }
function Test-Tab([string]$id) { (Find-Id $id).GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected }
function Push-Button($e) { $x = $null; if ($e.TryGetCurrentPattern([Windows.Automation.InvokePattern]::Pattern, [ref]$x)) { $x.Invoke() } else { $e.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle() }; Start-Sleep -Milliseconds 350 } # a button, or a switch
# On the page Safety: every card, and what looks fine too.
function Show-All { foreach ($n in 'Show all that needs a look', 'Show what looks fine') { $e = Find-Name $n; if ($e) { Push-Button $e } } }
function Save-View([string]$n) { $i = New-Object Drawing.Bitmap $w, $h; $g = [Drawing.Graphics]::FromImage($i); $dc = $g.GetHdc(); [void][T]::PrintWindow($hw, $dc, 2); $g.ReleaseHdc($dc); $g.Dispose(); $o = New-Object Drawing.Bitmap $i, ([int]($w * 0.6)), ([int]($h * 0.6)); $o.Save("$dir\$n.png"); $i.Dispose(); $o.Dispose() }