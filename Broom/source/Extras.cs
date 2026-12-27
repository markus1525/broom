// Helpers added in 1.2: saved notes (history, app list, window size), folder sizes, watching an uninstaller, battery, startup tasks.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml;
using Microsoft.Win32;

// Small text files in a "data" folder next to Broom.exe. Losing them is never a problem.
public static class Notes
{
    public static string PathOf(string name) { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", name); }

    public static string[] Read(string name)
    {
        try { string p = PathOf(name); return File.Exists(p) ? File.ReadAllLines(p, Encoding.UTF8) : new string[0]; } catch { return new string[0]; }
    }

    public static bool Write(string name, IEnumerable<string> lines, bool append)
    {
        try
        {
            string p = PathOf(name); Directory.CreateDirectory(Path.GetDirectoryName(p));
            if (append) File.AppendAllLines(p, lines, Encoding.UTF8); else File.WriteAllLines(p, lines, Encoding.UTF8);
            return true;
        }
        catch { return false; }
    }
}

// A message with a button that belongs to it, such as Undo. It stays until the next message or another page.
public static class Offer { public static Action<string, string, Action> Make = delegate { }; }

// Everything a little bigger, for easier reading. The smallest window grows with it, so nothing gets cut off.
public static class Bigger
{
    public static bool On;
    public static void Set(Window win, bool on)
    {
        On = on; double k = on ? 1.15 : 1; ((FrameworkElement)win.Content).LayoutTransform = on ? new ScaleTransform(k, k) : null;
        win.MinWidth = Math.Min(860 * k, SystemParameters.WorkArea.Width); win.MinHeight = Math.Min(600 * k, SystemParameters.WorkArea.Height);
    }
}

// Makes a whole row answer a click or a tap, not only the small button or switch at its end.
public static class Whole
{
    public static void Row(Border card, FrameworkElement end)
    {
        bool down = false; card.Cursor = Cursors.Hand;
        card.MouseEnter += delegate { card.SetResourceReference(Border.BorderBrushProperty, "CardOver"); };
        card.MouseLeave += delegate { down = false; card.SetResourceReference(Border.BorderBrushProperty, "CardEdge"); };
        card.MouseLeftButtonDown += delegate { down = true; };
        card.MouseLeftButtonUp += delegate {
            if (!down || !end.IsEnabled) return; down = false; // the button handles its own clicks, so they never come here
            var tick = end as System.Windows.Controls.Primitives.ToggleButton; if (tick != null) tick.IsChecked = tick.IsChecked != true; else end.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        };
    }
}

// Dark and light mode. Broom.xaml names every colour, and light mode swaps the brush behind each name.
public static class Colours
{
    static readonly Dictionary<string, string> light = new Dictionary<string, string> {
        { "Back", "#F5F6FC" }, { "Side", "#E8EBF7" }, { "Panel", "#FFFFFF" }, { "PanelHi", "#DCE2F5" }, { "Line", "#AEB8DD" }, { "Rule", "#D5DBEE" },
        { "Cream", "#161C46" }, { "Soft", "#4A5382" }, { "Body", "#2B3363" }, { "OnText", "#FFFFFF" }, { "Accent", "#5B3FBF" }, { "Care", "#946200" }, { "CareBar", "#D08A00" }, { "CareTint", "#FFF5DC" }, { "CareEdge", "#E3C27C" }, { "Warn", "#B8202F" },
        { "Bar", "#7B5BD6" }, { "Track", "#DCE1F4" }, { "Thumb", "#8089B8" }, { "Field", "#8089B8" }, { "Ring", "#1F6FB2" }, { "Dim", "#99161C46" }, { "Use1", "#257DE0" }, { "Use2", "#E56BA8" }, { "Use3", "#6A3FD0" }, { "Use4", "#1597B8" }, { "Use5", "#A3207F" }, { "Use6", "#9C86E0" }, { "UseRest", "#8A93B5" }, { "Face", "#161C46" }, { "Eyes", "#C4AEFF" },
        { "Good", "#0A7A52" }, { "GoodTint", "#E4F3EC" }, { "GoodEdge", "#A3D2BF" }, { "WarnTint", "#FBECEB" }, { "WarnEdge", "#E5B3B1" }, { "CardEdge", "#D5DBEE" }, { "CardOver", "#4A5382" }, { "CardBack", "#FFFFFF" }, { "IsoTop", "#C3CBEA" }, { "IsoLeft", "#9CA7D4" }, { "IsoRight", "#808CC0" }, { "BoardTop", "#DDE3F6" }, { "BoardLeft", "#BCC6E8" }, { "BoardRight", "#A6B1DC" } };
    static readonly Dictionary<string, string> lightPaint = new Dictionary<string, string> {
        { "Hero", "<LinearGradientBrush xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' StartPoint='0,0' EndPoint='1,0.6'><GradientStop Color='#FFFFFF' Offset='0'/><GradientStop Color='#EEF2FF' Offset='0.55'/><GradientStop Color='#CFDBFA' Offset='1'/></LinearGradientBrush>" },
        { "Sky", "<RadialGradientBrush xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Center='0.9,0' GradientOrigin='0.9,0' RadiusX='0.8' RadiusY='0.7'><GradientStop Color='#5588AEF5' Offset='0'/><GradientStop Color='#0088AEF5' Offset='1'/></RadialGradientBrush>" } };
    static readonly Dictionary<string, object> dark = new Dictionary<string, object>();
    public static bool Light;

    public static void Set(Window win, bool on)
    {
        House.Undo(win); foreach (var c in light)
        {
            if (!dark.ContainsKey(c.Key)) dark[c.Key] = win.Resources[c.Key];
            win.Resources[c.Key] = on ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(c.Value)) : dark[c.Key];
        }
        foreach (var c in lightPaint)
        {
            if (!dark.ContainsKey(c.Key)) dark[c.Key] = win.Resources[c.Key];
            win.Resources[c.Key] = on ? System.Windows.Markup.XamlReader.Parse(c.Value) : dark[c.Key];
        }
        Light = on; House.Paint(win, on);
    }

    // What a result means: 0 is fine (green), 1 is be careful (yellow), 2 is a real problem (red). Lavender is for everything that isn't a result.
    public static string Of(int level) { return level == 0 ? "Good" : level == 1 ? "Care" : "Warn"; }
    public static string BarOf(int level) { return level == 0 ? "Bar" : level == 1 ? "CareBar" : "Warn"; }
    public static string Sign(int level) { return level == 0 ? "\uE73E" : level == 1 ? "\uE7BA" : "\uE783"; }

    // Gives the card of a result the colour of what it means. "sign" is its symbol, or null when it shows an app.
    public static void Result(Border card, TextBlock title, TextBlock sign, int level)
    {
        string kind = Of(level); if (level > 0) Paint(title, kind); card.SetResourceReference(Border.BackgroundProperty, kind + "Tint"); card.SetResourceReference(Border.BorderBrushProperty, kind + "Edge"); if (sign != null) Paint(sign, kind);
    }

    // Gives text a named colour that follows the switch.
    public static TextBlock Paint(TextBlock t, string name) { t.SetResourceReference(TextBlock.ForegroundProperty, name); return t; }
}

public class Removal
{
    public DateTime When;
    public string Name = "";
    public bool Store;
    public long SizeKb;
    public List<string> Binned = new List<string>();
    public List<string> Kept = new List<string>();
    public List<string> Unlisted = new List<string>();
}

// One line per event, only ever added to: "removed", then "binned", "unlisted" (registry) or "kept" for each leftover.
public static class History
{
    const string File = "history.txt";

    static string Clean(string s) { return (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '); }

    static void Add(string kind, string name, string a, string b)
    {
        Notes.Write(File, new[] { string.Join("\t", new[] { kind, DateTime.Now.ToString("s", CultureInfo.InvariantCulture), Clean(name), Clean(a), Clean(b) }) }, true);
    }

    // The app is gone afterwards, so a small copy of its icon is kept for the History page.
    static string IconFile(string name) { return Notes.PathOf(Path.Combine("icons", new string(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c).ToArray()) + ".png")); }

    static void SaveIcon(AppItem a)
    {
        var picture = a.Icon as BitmapSource; if (picture == null) return;
        try
        {
            string file = IconFile(a.Name); Directory.CreateDirectory(Path.GetDirectoryName(file));
            var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(picture));
            using (var s = System.IO.File.Create(file)) png.Save(s);
        }
        catch { } // the page shows the first letter instead
    }

    public static ImageSource IconOf(string name)
    {
        try
        {
            string file = IconFile(name); if (!System.IO.File.Exists(file)) return null;
            var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(file); b.EndInit(); b.Freeze(); return b;
        }
        catch { return null; }
    }

    public static void Removed(AppItem a) { SaveIcon(a); Add("removed", a.Name, a.IsStore ? "store" : "desktop", a.SizeKb.ToString(CultureInfo.InvariantCulture)); }
    public static void Leftover(AppItem a, string item, bool gone) { Add(!gone ? "kept" : RegistryLeft.Is(item) ? "unlisted" : "binned", a.Name, item, ""); }

    public static List<Removal> Read()
    {
        var list = new List<Removal>();
        foreach (string line in Notes.Read(File))
        {
            string[] p = line.Split('\t'); DateTime when;
            if (p.Length != 5 || !DateTime.TryParseExact(p[1], "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out when)) continue;
            if (p[0] == "removed") { long kb; long.TryParse(p[4], out kb); list.Add(new Removal { When = when, Name = p[2], Store = p[3] == "store", SizeKb = kb }); continue; }
            var last = list.LastOrDefault(r => r.Name == p[2]);
            if (last == null) continue;
            if (p[0] == "binned") last.Binned.Add(p[3]); else if (p[0] == "kept") last.Kept.Add(p[3]); else if (p[0] == "unlisted") last.Unlisted.Add(p[3]);
        }
        list.Reverse();
        return list;
    }
}

public static class Folders
{
    public static string Text(long bytes)
    {
        if (bytes >= 1073741824) return (bytes / 1073741824.0).ToString("0.0") + " GB";
        if (bytes >= 1048576) return (bytes / 1048576.0).ToString("0") + " MB";
        return bytes <= 0 ? "0 KB" : Math.Max(1, bytes / 1024) + " KB";
    }

    // Adds up file sizes. It never opens a file. "complete" is false when Windows didn't let it see everything.
    public static long Bytes(string folder, out bool complete)
    {
        long total = 0; complete = true;
        var stack = new Stack<string>(); stack.Push(folder);
        while (stack.Count > 0)
        {
            try
            {
                foreach (var e in new DirectoryInfo(stack.Pop()).EnumerateFileSystemInfos())
                {
                    var f = e as FileInfo;
                    if (f != null) total += f.Length;
                    else if ((e.Attributes & FileAttributes.ReparsePoint) == 0) stack.Push(e.FullName);
                }
            }
            catch { complete = false; }
        }
        return total;
    }
}

// Follows an uninstaller and every program it starts, because many copy themselves elsewhere and carry on from there.
public class ProcessTree
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Entry
    {
        public uint size, usage, pid; public IntPtr heap; public uint module, threads, parent; public int priority; public uint flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string exe;
    }
    [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32First(IntPtr h, ref Entry e);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32Next(IntPtr h, ref Entry e);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

    // A goodbye page in the browser isn't part of the uninstaller.
    static readonly string[] NotPart = { "chrome.exe", "msedge.exe", "firefox.exe", "brave.exe", "opera.exe", "explorer.exe", "conhost.exe" };

    readonly HashSet<uint> before = new HashSet<uint>();
    readonly Dictionary<uint, string> known = new Dictionary<uint, string>();
    string seed = "";

    public ProcessTree() { foreach (var e in Snapshot()) before.Add(e.pid); }

    // Without a process number, the uninstaller is found by its file name.
    public void Follow(int pid, string file) { if (pid > 0) known[(uint)pid] = ""; seed = Path.GetFileName(file); }

    public bool Found { get { return known.Count > 0; } }

    public bool Busy()
    {
        var now = Snapshot();
        if (known.Count == 0) foreach (var e in now) if (!before.Contains(e.pid) && e.exe.Equals(seed, StringComparison.OrdinalIgnoreCase)) known[e.pid] = e.exe;
        bool grew = true;
        while (grew)
        {
            grew = false;
            foreach (var e in now)
                if (known.ContainsKey(e.parent) && !known.ContainsKey(e.pid) && !before.Contains(e.pid) && !NotPart.Contains(e.exe.ToLowerInvariant())) { known[e.pid] = e.exe; grew = true; }
        }
        foreach (var e in now)
        {
            string name;
            if (!known.TryGetValue(e.pid, out name)) continue;
            if (name == "") known[e.pid] = e.exe; // first look at the uninstaller itself
            if (name == "" || name == e.exe) return true;
        }
        return false;
    }

    // Which program started which.
    public static Dictionary<int, int> Parents() { var d = new Dictionary<int, int>(); foreach (var e in Snapshot()) d[(int)e.pid] = (int)e.parent; return d; }

    static List<Entry> Snapshot()
    {
        var list = new List<Entry>();
        IntPtr h = CreateToolhelp32Snapshot(2, 0);
        if (h == new IntPtr(-1)) return list;
        var e = new Entry(); e.size = (uint)Marshal.SizeOf(typeof(Entry));
        for (bool ok = Process32First(h, ref e); ok; ok = Process32Next(h, ref e)) list.Add(e);
        CloseHandle(h);
        return list;
    }
}

public class BatteryInfo { public double Design, Full; public int Cycles = -1; }

public static class Battery
{
    [StructLayout(LayoutKind.Sequential)] struct Status { public byte line, flag, percent, saver; public int left, total; }
    [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out Status s);

    // Charge right now, or -1.
    public static int Percent() { Status s; return GetSystemPowerStatus(out s) && s.percent <= 100 ? s.percent : -1; }

    // True when Windows says there is no battery (flag 128). "Unknown" (255) doesn't count.
    public static bool None() { Status s; return GetSystemPowerStatus(out s) && s.flag == 128; }

    static BatteryInfo known;

    // From Windows' own battery report. Asked once each time Broom runs, because it changes very slowly.
    public static BatteryInfo Read()
    {
        if (known != null) return known;
        string file = Path.Combine(Path.GetTempPath(), "broom-" + Guid.NewGuid().ToString("N") + ".xml");
        try
        {
            var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "powercfg.exe"), "/batteryreport /xml /output \"" + file + "\"") { UseShellExecute = false, CreateNoWindow = true };
            using (var p = Process.Start(info)) if (!p.WaitForExit(15000)) return null;
            var x = new XmlDocument { XmlResolver = null }; x.Load(file);
            var b = new BatteryInfo();
            foreach (XmlNode n in x.SelectNodes("//*[local-name()='Batteries']/*[local-name()='Battery']"))
            {
                b.Design += Number(n, "DesignCapacity"); b.Full += Number(n, "FullChargeCapacity");
                int cycles = (int)Number(n, "CycleCount"); if (cycles > 0) b.Cycles = Math.Max(b.Cycles, cycles);
            }
            if (b.Design <= 0 || b.Full <= 0) return null;
            known = b; BatteryLog.Add(DateTime.Now, Math.Min(100, 100 * b.Full / b.Design)); return b;
        }
        catch { return null; }
        finally { try { File.Delete(file); } catch { } }
    }

    // What the health number means, in plain words. Used on the Health page and on Home's battery page.
    public static string Explain(BatteryInfo b, double health)
    {
        string s = "Holds about " + (b.Full / 1000).ToString("0.0") + " of " + (b.Design / 1000).ToString("0.0") + " Wh. ";
        if (health < 60) return s + "That's low. " + (ThisPc.Maker == "" ? "The device's maker" : ThisPc.Maker) + " can replace it.";
        if (health < 80) return s + "Normal after a few years. If the device is under a year old, ask " + ThisPc.Who() + ".";
        if (health < 100 && b.Cycles > 0 && b.Cycles <= 20) s += "Hardly used, so this isn't wear. ";
        return s + "A few percent under 100% is common for a new battery. Ask " + ThisPc.Who() + " if it falls below 80% in the first year.";
    }

    static double Number(XmlNode n, string name)
    {
        var c = n.SelectSingleNode("*[local-name()='" + name + "']"); double v;
        return c != null && double.TryParse(c.InnerText, NumberStyles.Any, CultureInfo.InvariantCulture, out v) ? v : 0;
    }
}

// The tips name the maker of this device and its own help app. Without a known maker they stay general.
public static class ThisPc
{
    public static string Maker = Read();

    static string Read()
    {
        try
        {
            using (var k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS"))
            {
                if (k == null) return "";
                string b = Known((k.GetValue("SystemManufacturer") ?? "").ToString());
                return b != "" ? b : Known((k.GetValue("BaseBoardManufacturer") ?? "").ToString()); // a self-built PC only names the maker of its main board
            }
        }
        catch { return ""; }
    }

    public static string Known(string maker) { return Catalog.MakerOf(maker); }
    public static string Who() { return Maker == "" ? "its maker" : Maker; }
    public static string Helper() { string h = Catalog.Helper(Maker); return h == "" ? "Windows Update" : h; }

    // Words a maker left in place of a real name. Common on self-built PCs.
    static bool Blank(string s) { return Regex.IsMatch(s ?? "", @"^\W*$|^(System (manufacturer|Product Name|Version|Model)|To be filled by .*|Default string|O\.?E\.?M\.?|Not (Applicable|Available|Specified)|None|Unknown|Undefined|Invalid|N/?A|All Series|Type1.*|[0x]+|1\.0|Base ?Board.*)$", RegexOptions.IgnoreCase); }

    // "ASUSTeK COMPUTER INC." is ASUS, and "Example Devices Co., Ltd." is Example Devices.
    static string Short(string maker)
    {
        string k = Known(maker); if (k != "") return k; string s = (maker ?? "").Trim();
        for (string old = ""; old != s; ) { old = s; s = Regex.Replace(s, @"[\s,]+(Inc|Corp|Corporation|Co|Ltd|Limited|LLC|GmbH)[.,]*$", "", RegexOptions.IgnoreCase); } return s;
    }

    // What this device is called by its maker. Without a real name there, its main board says more. Empty when neither says anything.
    public static string Model(string maker, string model, string version, string boardMaker, string board)
    {
        maker = (maker ?? "").Trim(); model = (model ?? "").Trim(); version = (version ?? "").Trim(); board = (board ?? "").Trim();
        if (Known(maker) == "Lenovo" && !Blank(version) && version.IndexOf(' ') > 0) model = version; // Lenovo's "model" is only a number, such as 20XW
        if (Blank(model)) { model = Blank(board) ? "" : board; if (Blank(maker) || model != "" && !Blank(boardMaker)) maker = boardMaker; }
        string m = Blank(maker) ? "" : Short(maker); if (model == "") return m;
        return m == "" || model.StartsWith(m, StringComparison.OrdinalIgnoreCase) ? model : m + " " + model;
    }

    public static string Icon { get { return Desktop ? "\uE977" : "\uE7F8"; } }

    // The name people give their device in Windows' settings. A new name only counts after a restart, so it can be waiting.
    public static string Name(out string waiting)
    {
        waiting = "";
#if TEST
        return "Test device"; // pictures of the test copy show nobody's name
#else
        try
        {
            using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters"))
            {
                string now = (k.GetValue("Hostname") ?? "").ToString(), next = (k.GetValue("NV Hostname") ?? "").ToString();
                if (now != "") { if (next != "" && next != now) waiting = next; return now; }
            }
        }
        catch { }
        return Environment.MachineName;
#endif
    }

    // No battery at all: a desktop. Advice about chargers and pillows makes no sense there.
#if TEST
    public static bool Desktop = !File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "laptop.txt")) && Battery.None(); // to see the laptop's pictures on a PC without a battery
#else
    public static bool Desktop = Battery.None();
#endif

    public static string HeatTip()
    {
        if (Desktop) return "Clean the dust from the fans and vents, and check that every fan turns. If it goes on, have the cooling checked.";
        if (Maker == "HP") return "Use HP's own charger. If it goes on, run HP Support Assistant.";
        if (Maker == "ASUS") return "Use the ASUS charger that came with it. If it goes on, check the fan mode in Armoury Crate or MyASUS.";
        return "Use the charger that came with it. If it goes on, ask its maker.";
    }

    public static string AirTip() { return (Desktop ? "Keep the vents clear and free of dust. " : "Not on a bed or pillow, and keep the vents clear. ") + FanTip(); }

    public static string FanTip() { return Desktop ? "The BIOS or a cooling app sets the fan speed." : Maker == "ASUS" ? "Armoury Crate or MyASUS can change the fan mode." : "Broom can't control the fan."; }
}

// The battery health once a month, in "battery.txt": the date and the percentage.
public static class BatteryLog
{
    const string File = "battery.txt";

    public static List<KeyValuePair<DateTime, double>> Read()
    {
        var l = new List<KeyValuePair<DateTime, double>>();
        foreach (string line in Notes.Read(File))
        {
            string[] p = line.Split(' '); DateTime when; double health;
            if (p.Length == 2 && DateTime.TryParseExact(p[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out when) && double.TryParse(p[1], NumberStyles.Any, CultureInfo.InvariantCulture, out health)) l.Add(new KeyValuePair<DateTime, double>(when, health));
        }
        return l.OrderBy(x => x.Key).ToList();
    }

    public static void Add(DateTime now, double health)
    {
        if (Read().Any(x => x.Key.Year == now.Year && x.Key.Month == now.Month)) return;
        Notes.Write(File, new[] { now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " " + health.ToString("0.0", CultureInfo.InvariantCulture) }, true);
    }
}

// Finds the icon for a running program: from the installed app it belongs to, or from its own file.
public static class AppIcons
{
    static readonly Dictionary<string, ImageSource> known = new Dictionary<string, ImageSource>();

    public static ImageSource For(string name, string path, List<AppItem> apps)
    {
        if (name == "Windows and drivers") return null;
        ImageSource icon;
        lock (known) if (known.TryGetValue(name, out icon)) return icon;
        string n = name.EndsWith(" tools") && name != "Cooling tools" ? name.Substring(0, name.Length - 6) : name;
        var a = path == "" ? null : apps.FirstOrDefault(x => x.Icon != null && Leftovers.InAppFolder(x.Location) && Leftovers.Inside(path, x.Location.TrimEnd('\\')));
        if (a == null) a = apps.FirstOrDefault(x => x.Icon != null && (x.Name == n || x.Name.StartsWith(n + " ") || n.StartsWith(x.Name + " ")));
        icon = a != null ? a.Icon : path == "" ? null : path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? Icons.FromFile(path) : Icons.FromDisplayIcon(path);
        if (icon != null || path != "") lock (known) known[name] = icon;
        return icon;
    }

    public static void Fill(List<AppUse> use, List<AppItem> apps) { foreach (var u in use) u.Icon = For(u.Name, u.Path, apps); }
    public static void Fill(List<StartupApp> start, List<AppItem> apps) { foreach (var s in start) if (s.Icon == null) s.Icon = For(s.Name, s.Path, apps); Makers.Fill(start); }

    // The picture in front of a row: an app's icon, a symbol, or the first letter of its name.
    public static FrameworkElement Tile(Window win, ImageSource icon, string name, string symbol, double size)
    {
        if (House.On && size > 24) size = 24; var g = new Grid { Width = size, Height = size, Margin = new Thickness(0, 0, size > 30 ? 14 : 11, 0), VerticalAlignment = VerticalAlignment.Center };
        if (icon != null) { var i = new Image { Source = icon }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); g.Children.Add(i); return g; }
        bool letter = symbol == "";
        var t = new TextBlock { Text = letter ? name.Substring(0, 1).ToUpperInvariant() : symbol, FontSize = letter ? size * 0.48 : Math.Min(22, size * 0.8), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        if (letter) { t.FontWeight = FontWeights.Bold; var tile = new Border { CornerRadius = new CornerRadius(size * 0.26) }; tile.SetResourceReference(Border.BackgroundProperty, "Track"); g.Children.Add(tile); }
        else { t.FontFamily = (FontFamily)win.FindResource("Symbols"); Colours.Paint(t, "Soft"); }
        g.Children.Add(t); return g;
    }
}

// Adds up RAM and processor use for each installed app, by the folder its programs run from.
public static class AppUsage
{
    static List<string> HomesOf(AppItem a, List<AppItem> all)
    {
        var homes = new List<string>();
        if (a.IsStore) { if (a.Location != "") homes.Add(a.Location.TrimEnd('\\')); return homes; }
        if (Leftovers.InAppFolder(a.Location)) homes.Add(a.Location.TrimEnd('\\'));
        string icon = System.Text.RegularExpressions.Regex.Replace(a.IconPath.Trim('"'), @"""?,\s*-?\d+$", "");
        if (icon.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && icon.IndexOf("\\Package Cache\\", StringComparison.OrdinalIgnoreCase) < 0 && icon.IndexOfAny(Path.GetInvalidPathChars()) < 0)
        {
            string dir = Path.GetDirectoryName(icon);
            if (dir != null && Leftovers.InAppFolder(dir) && !homes.Any(h => Leftovers.Inside(dir, h))) homes.Add(dir);
        }
        if (homes.Count == 0) homes.AddRange(Leftovers.Find(a, all.Where(x => !x.IsStore)));
        return homes;
    }

    public static Dictionary<AppItem, double[]> Read(List<AppItem> apps)
    {
        foreach (var a in apps) if (a.Homes == null) a.Homes = HomesOf(a, apps);
        var snap = Probe.Read(); var parents = ProcessTree.Parents();
        var paths = new Dictionary<int, string>(); foreach (var p in snap.Processes) paths[p.Pid] = p.Path;
        var use = new Dictionary<AppItem, double[]>();
        foreach (var p in snap.Processes)
        {
            string path = p.Path; int pid = p.Pid;
            // Many apps show their pages through Edge's web parts. Count those for the app that started them.
            for (int i = 0; i < 6 && path.EndsWith("\\msedgewebview2.exe", StringComparison.OrdinalIgnoreCase); i++) { int up; string q; if (!parents.TryGetValue(pid, out up) || !paths.TryGetValue(up, out q)) break; pid = up; path = q; }
            if (path == "") continue;
            AppItem best = null; int length = 0;
            foreach (var a in apps) foreach (string h in a.Homes) if (h.Length > length && Leftovers.Inside(path, h)) { best = a; length = h.Length; }
            if (best == null) continue;
            double[] u; if (!use.TryGetValue(best, out u)) use[best] = u = new double[2];
            u[0] += p.Memory; u[1] += p.Cpu;
        }
        return use;
    }
}

// A step that needs an administrator. Windows asks its own question for that one step, or once for all of them (Once.cs). Broom's window keeps running without those rights.
public static class Admin
{
    public const int No = 1223; // Windows' number for "the user said no"

    // Waits until the step is done. Gives its answer, 0 for good.
    public static int Run(string file, string args)
    {
#if TEST
        return File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "permission.txt")) ? 0 : No; // the test copy never asks Windows: with this file the answer was yes
#else
        try { using (var p = Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden })) { if (p == null) return 1; p.WaitForExit(); return p.ExitCode; } }
        catch (System.ComponentModel.Win32Exception e) { return e.NativeErrorCode == No ? No : 1; }
#endif
    }

    static int Answer(string said) { int code; return said == null ? No : int.TryParse(said, out code) ? code : 1; }

    // "keys" with the entries, or "startup" with on or off and the place.
    public static int Broom(string step, params string[] words)
    {
        return Once.On ? Answer(Once.Ask(new[] { step }.Concat(words).ToArray())) : Run(System.Reflection.Assembly.GetExecutingAssembly().Location, (step == "keys" ? "--remove-keys" : "--startup") + " " + string.Join(" ", words.Select(x => "\"" + x + "\"")));
    }

    // Without "force" it's the same as clicking an app's X.
    public static int Stop(IEnumerable<int> pids, bool force) { return Once.On ? Answer(Once.Ask(new[] { "stop", force ? "force" : "ask" }.Concat(pids.Select(p => p.ToString())).ToArray())) : Run(Path.Combine(Environment.SystemDirectory, "taskkill.exe"), (force ? "/F " : "") + string.Join(" ", pids.Select(p => "/PID " + p))); }
}

// Registry entries an app left behind. Only exact names, only below SOFTWARE, and never without a saved copy.
public static class RegistryLeft
{
    const string Uninstall = @"Microsoft\Windows\CurrentVersion\Uninstall\";
    static readonly string[] Never = {
        "classes", "policies", "clients", "wow6432node", "registeredapplications", "odbc", "oem", "microsoft", "windows", "windows nt", "windows defender", "windows security",
        "windows script host", ".netframework", "cryptography", "office", "google", "hp", "hewlett-packard", "dell", "dell inc", "dell computer corporation", "alienware", "lenovo", "acer", "acer incorporated", "msi", "micro-star", "gigabyte", "aorus", "asrock", "samsung", "razer", "huawei", "honor", "lg", "lg electronics", "toshiba", "dynabook", "fujitsu", "vaio", "sony", "amd", "ati", "ati technologies", "nzxt",  "asus", "asustek", "asustek computer inc.", "asustekcomputer.inc", "nvidia", "nvidia corporation", "corsair", "intel", "realtek", "bitdefender", "adobe", "khronos",
        "openssh", "partner", "setup", "system", "software", "driver", "drivers", "update", "app", "apps", "application" };

    public static bool Is(string item) { return item.StartsWith("HKCU\\") || item.StartsWith("HKLM\\"); }

    // The app's own line in Windows' list of installed apps.
    public static string EntryOf(AppItem a)
    {
        string p = a.KeyPath;
        if (a.Hive == RegistryHive.LocalMachine && a.View == RegistryView.Registry32) p = @"SOFTWARE\WOW6432Node\" + p.Substring("SOFTWARE\\".Length);
        return (a.Hive == RegistryHive.CurrentUser ? "HKCU\\" : "HKLM\\") + p;
    }

    // The last gate before anything is deleted. Checked again by the part that runs with permission.
    public static bool Allowed(string item)
    {
        if (!Is(item) || item.IndexOf('"') >= 0) return false;
        string p = item.Substring(5);
        if (!p.StartsWith("SOFTWARE\\", StringComparison.OrdinalIgnoreCase)) return false;
        p = p.Substring(9);
        if (p.StartsWith("WOW6432Node\\", StringComparison.OrdinalIgnoreCase)) p = p.Substring(12);
        if (p.StartsWith(Uninstall, StringComparison.OrdinalIgnoreCase)) { string sub = p.Substring(Uninstall.Length).Trim(); return sub != "" && sub.IndexOf('\\') < 0; }
        string[] parts = p.Split('\\');
        if (parts.Length > 2 || parts.Any(x => x.Trim().Length < 3)) return false;
        if (Never.Contains(parts[parts.Length - 1].Trim().ToLowerInvariant())) return false;
        return parts.Length == 1 || !new[] { "classes", "policies", "clients", "wow6432node" }.Contains(parts[0].Trim().ToLowerInvariant());
    }

    static RegistryKey Open(string item)
    {
        using (var b = RegistryKey.OpenBaseKey(item.StartsWith("HKCU") ? RegistryHive.CurrentUser : RegistryHive.LocalMachine, RegistryView.Registry64)) return b.OpenSubKey(item.Substring(5));
    }

    public static bool Exists(string item) { try { using (var k = Open(item)) return k != null; } catch { return true; } }

    public static List<string> Find(AppItem app, IEnumerable<AppItem> others)
    {
        var found = new List<string>();
        if (app.IsStore) return found;
        var names = Leftovers.Names(app); string pub = Leftovers.Publisher(app);
        if (others.Any(o => o.KeyPath != app.KeyPath && names.Overlaps(Leftovers.Names(o)))) return found; // another version still uses them
        foreach (string root in new[] { @"HKCU\SOFTWARE\", @"HKLM\SOFTWARE\", @"HKLM\SOFTWARE\WOW6432Node\" })
            foreach (string n in names)
                foreach (string item in new[] { root + n, pub == "" ? "" : root + pub + "\\" + n })
                    if (item != "" && n.IndexOf('\\') < 0 && pub.IndexOf('\\') < 0 && Allowed(item) && Exists(item) && !found.Contains(item, StringComparer.OrdinalIgnoreCase)) found.Add(item);
        return found;
    }

    public static string BackupFolder { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "backups"); } }

    static bool Backup(string item, string app)
    {
        try
        {
            Directory.CreateDirectory(BackupFolder);
            string name = new string(app.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c).ToArray()), file; int i = 1;
            do file = Path.Combine(BackupFolder, DateTime.Now.ToString("yyyy-MM-dd HHmmss") + " " + name + " " + i++ + ".reg"); while (File.Exists(file));
            var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "reg.exe"), "export \"" + item + "\" \"" + file + "\" /reg:64") { UseShellExecute = false, CreateNoWindow = true };
            using (var p = Process.Start(info)) { p.WaitForExit(); return p.ExitCode == 0 && File.Exists(file) && new FileInfo(file).Length > 0; }
        }
        catch { return false; }
    }

    public static bool Refused; // the last time, the user said no to Windows' question

    // Returns what was really removed. Entries for the whole PC need permission, asked once for all of them.
    public static List<string> Remove(List<string> items, string app)
    {
        var ready = items.Where(i => Allowed(i) && Exists(i) && Backup(i, app)).ToList();
        foreach (string i in ready.Where(x => x.StartsWith("HKCU"))) try { Registry.CurrentUser.DeleteSubKeyTree(i.Substring(5), false); } catch { }
        var whole = ready.Where(x => x.StartsWith("HKLM")).ToList();
        Refused = whole.Count > 0 && Admin.Broom("keys", whole.ToArray()) == Admin.No;
        return ready.Where(i => !Exists(i)).ToList();
    }

    // Runs in the copy of Broom that was given permission.
    public static int RemoveWithPermission(IEnumerable<string> items)
    {
        int bad = 0;
        foreach (string i in items)
            try
            {
                if (!i.StartsWith("HKLM\\") || !Allowed(i)) { bad++; continue; }
                using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) b.DeleteSubKeyTree(i.Substring(5), false);
            }
            catch { bad++; }
        return bad;
    }
}

// Start menu shortcuts that pointed at the app.
public static class Shortcuts
{
    public static List<string> Find(AppItem app, List<string> folders)
    {
        var found = new List<string>();
        Type t = Type.GetTypeFromProgID("WScript.Shell");
        if (t == null || app.IsStore) return found;
        var homes = new List<string>(folders); if (Leftovers.InAppFolder(app.Location, false)) homes.Add(app.Location.TrimEnd('\\'));
        if (homes.Count == 0) return found;
        dynamic shell = Activator.CreateInstance(t);
        foreach (var menu in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms })
        {
            string dir = Environment.GetFolderPath(menu);
            if (dir == "" || !Directory.Exists(dir)) continue;
            foreach (string f in Directory.GetFiles(dir, "*.lnk").Concat(Directory.GetDirectories(dir).SelectMany(d => { try { return Directory.GetFiles(d, "*.lnk"); } catch { return new string[0]; } })))
                try
                {
                    string target = (string)shell.CreateShortcut(f).TargetPath ?? "";
                    if (target == "" || !homes.Any(h => Leftovers.Inside(target, h))) continue;
                    if (!File.Exists(target) || folders.Any(h => Leftovers.Inside(target, h))) found.Add(f);
                }
                catch { }
        }
        return found;
    }
}

// Apps that start through Windows' Task Scheduler. Windows' own tasks are left out.
public static class StartupTasks
{
    public static List<StartupApp> Read(Func<string, string, string> nameOf)
    {
        var list = new List<StartupApp>();
        Type t = Type.GetTypeFromProgID("Schedule.Service");
        if (t == null) return list;
        dynamic service = Activator.CreateInstance(t);
        service.Connect();
        Walk(list, service.GetFolder("\\"), nameOf);
        return list;
    }

    static void Walk(List<StartupApp> list, dynamic folder, Func<string, string, string> nameOf)
    {
        foreach (dynamic task in folder.GetTasks(1))
            try
            {
                bool starts = false, on = false;
                foreach (dynamic g in task.Definition.Triggers)
                {
                    int type = (int)g.Type; // 8 when Windows starts, 9 when someone signs in
                    if (type != 8 && (type != 9 || !Mine((string)g.UserId))) continue;
                    starts = true; on = on || (bool)g.Enabled;
                }
                if (!starts) continue;
                string path = "", args = ""; var commands = new List<string>();
                foreach (dynamic a in task.Definition.Actions) if ((int)a.Type == 0) { string file = (string)a.Path ?? "", with = (string)a.Arguments ?? ""; if (commands.Count == 0) { path = file; args = with; } commands.Add("\"" + file.Trim('"') + "\" " + with); }
                path = Environment.ExpandEnvironmentVariables(path).Trim('"');
                list.Add(new StartupApp { Name = nameOf(path, (string)task.Name), On = on && (bool)task.Enabled, Task = true, Path = Catalog.Runs(path, Environment.ExpandEnvironmentVariables(args)), Commands = commands });
            }
            catch { }
        foreach (dynamic f in folder.GetFolders(0))
            try { if (!((string)f.Path).Equals("\\Microsoft", StringComparison.OrdinalIgnoreCase)) Walk(list, f, nameOf); } catch { }
    }

    static bool Mine(string user)
    {
        if (string.IsNullOrEmpty(user)) return true;
        if (user.StartsWith("S-1-")) return user == System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
        return user.Substring(user.LastIndexOf('\\') + 1).Equals(Environment.UserName, StringComparison.OrdinalIgnoreCase);
    }
}
