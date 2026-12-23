// The Home tab: a quick scan, and one button for each common problem.
// Nothing is scanned or cleaned before a notice says what it looks at and what it changes.
// Cleaning means temporary files, crash reports and browser caches. Big files are only offered when the user asks to choose them.
// They are never ticked beforehand, and they go to the Recycle Bin. History, cookies and passwords are never touched:
// Broom only opens the browser and says which keys open its own page for that.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

public class Junk
{
    public string Name, Note, Effect = "", Blocked = ""; // Blocked: why it can't be cleaned right now
    public List<string> Folders = new List<string>();
    public int Days;            // only files at least this old
    public bool Bin, Safe;      // Safe: may be cleaned without asking each time
    public long Bytes;
}

// Something personal the user may choose to remove. Always goes to the Recycle Bin.
public class Choice
{
    public string Name = "", Note = "";
    public List<string> Files = new List<string>();
    public long Bytes;
}

public static class Personal
{
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, [MarshalAs(UnmanagedType.LPWStr)] out string path);

    public static List<string> OwnFolders()
    {
        var l = new[] { Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyVideos }.Select(Environment.GetFolderPath).ToList();
        string down; if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out down) == 0) l.Add(down);
        return l.Where(x => x != "" && Directory.Exists(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    // Names, sizes and dates only. Files that are only in the cloud take no space here, so they are left out.
    public static List<Choice> Big(List<string> roots, long atLeast, Action<double> tell)
    {
        var found = new Dictionary<string, FileInfo>(StringComparer.OrdinalIgnoreCase); int at = 0;
        foreach (string root in roots)
        {
            var stack = new Stack<string>(); stack.Push(root);
            while (stack.Count > 0)
                try
                {
                    foreach (var e in new DirectoryInfo(stack.Pop()).EnumerateFileSystemInfos())
                    {
                        var f = e as FileInfo;
                        if (f == null) { if ((e.Attributes & FileAttributes.ReparsePoint) == 0) stack.Push(e.FullName); }
                        else if (f.Length >= atLeast && ((int)f.Attributes & 0x401000) == 0) found[f.FullName] = f;
                    }
                }
                catch { }
            tell(100.0 * ++at / roots.Count);
        }
        return found.Values.OrderByDescending(f => f.Length).Take(40).Select(f => new Choice { Name = f.Name, Bytes = f.Length, Note = f.DirectoryName + ", last changed " + f.LastWriteTime.ToString("d MMM yyyy"), Files = new List<string> { f.FullName } }).ToList();
    }
}

public static class Cleaner
{
    public static List<string> Profiles(string root)
    {
        try { return Directory.GetDirectories(root).Where(d => Regex.IsMatch(Path.GetFileName(d), @"^(Default|Profile \d+|Guest Profile)$")).ToList(); } catch { return new List<string>(); }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBin(IntPtr owner, string root, uint flags);

    static readonly string[] CacheNames = { "Cache", "Code Cache", "GPUCache" };

    public static List<Junk> Scan() { return Scan(Path.GetTempPath(), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)); }

    public static List<Junk> Scan(string temp, string local)
    {
        var list = new List<Junk>();
        var t = new Junk { Name = "Temporary files", Note = "Left by apps and installers. Only files older than 7 days.", Effect = "Nothing you saved is lost. Apps make new ones when they need them.", Days = 7, Safe = true };
        t.Folders.Add(temp.TrimEnd('\\')); list.Add(t);
        var c = new Junk { Name = "Crash reports", Note = "Saved when an app closed unexpectedly.", Effect = "Nothing changes for you. They only help when you report a problem.", Safe = true };
        c.Folders.AddRange(new[] { "CrashDumps", @"Microsoft\Windows\WER\ReportArchive", @"Microsoft\Windows\WER\ReportQueue" }.Select(x => Path.Combine(local, x))); list.Add(c);
        Browser(list, "Chrome", "chrome", Path.Combine(local, @"Google\Chrome\User Data"));
        Browser(list, "Edge", "msedge", Path.Combine(local, @"Microsoft\Edge\User Data"));
        Browser(list, "Brave", "brave", Path.Combine(local, @"BraveSoftware\Brave-Browser\User Data"));
        foreach (var j in list)
        {
            j.Folders = j.Folders.Where(IsPlainFolder).ToList();
            foreach (string f in j.Folders) j.Bytes += Walk(f, j.Days, false, null);
        }
        long bin = Probe.RecycleBinBytes();
        if (bin > 0) list.Add(new Junk { Name = "Recycle Bin", Note = "Emptying it is final. Nothing in it can be restored after that.", Effect = "Everything in it is gone for good, also the app folders Broom moved there.", Bin = true, Bytes = bin });
        return list.Where(j => j.Bytes > 0).ToList();
    }

    static void Browser(List<Junk> list, string name, string process, string root)
    {
        if (!IsPlainFolder(root)) return;
        var j = new Junk { Name = name + " cache", Note = "Copies of web pages. Passwords, history and sign-ins stay.", Effect = "Websites may open a little slower the first time.", Safe = true };
        foreach (string d in Profiles(root)) j.Folders.AddRange(CacheNames.Select(x => Path.Combine(d, x)));
        var running = Process.GetProcessesByName(process); if (running.Length > 0) j.Blocked = "Close " + name + " first."; foreach (var p in running) p.Dispose();
        list.Add(j);
    }

    static bool IsPlainFolder(string f) { try { return Directory.Exists(f) && (File.GetAttributes(f) & FileAttributes.ReparsePoint) == 0; } catch { return false; } }

    // Adds up what may go, or removes it. Files in use are skipped, and links to other places are never followed.
    static long Walk(string folder, int days, bool delete, Action<long> cleared)
    {
        long total = 0; DateTime limit = DateTime.UtcNow.AddDays(-days);
        FileSystemInfo[] items;
        try { items = new DirectoryInfo(folder).GetFileSystemInfos(); } catch { return 0; }
        foreach (var e in items)
            try
            {
                if ((e.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                var f = e as FileInfo;
                if (f == null)
                {
                    DateTime made = e.CreationTimeUtc;
                    total += Walk(e.FullName, days, delete, cleared);
                    if (delete && (days == 0 || made < limit)) try { Directory.Delete(e.FullName, false); } catch { } // only when it's empty
                    continue;
                }
                if (days > 0 && (f.LastWriteTimeUtc > limit || f.CreationTimeUtc > limit)) continue;
                long size = f.Length;
                if (delete) f.Delete();
                total += size; if (cleared != null) cleared(size);
            }
            catch { }
        return total;
    }

    // Returns how much was really cleared.
    public static long Clean(List<Junk> items, Action<double> tell)
    {
        long total = 0, all = Math.Max(1, items.Sum(x => x.Bytes)), seen = 0;
        Action<long> cleared = delegate(long n) { seen += n; tell(Math.Min(99, 100.0 * seen / all)); };
        foreach (var j in items)
        {
            if (j.Blocked != "") continue;
            if (j.Bin) { long had = Probe.RecycleBinBytes(); if (SHEmptyRecycleBin(IntPtr.Zero, null, 7) == 0) total += Math.Max(0, had - Math.Max(0, Probe.RecycleBinBytes())); }
            else foreach (string f in j.Folders) total += Walk(f, j.Days, true, cleared);
        }
        tell(100);
        return total;
    }
}

public class HomeView
{
    [DllImport("powrprof.dll")] static extern uint PowerSetActiveOverlayScheme(Guid scheme);
    [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
    static readonly Guid Quiet = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a");

    // App: its name when the row is about an app, so the row shows that app's icon. Other rows show Symbol.
    class Finding { public string Title = "", Note = "", Button = "", App = "", Symbol = "\uE946"; public ImageSource Icon; public bool Bad; public Action Go; }

    class Scan
    {
        public Snapshot Snap; public double RamPct, FreePct, FreeGb; public int Days, StartOn, Slowdowns; public string Mode = "";
        public BatteryInfo Battery; public List<Junk> Junk = new List<Junk>(); public List<AppUse> Stuck = new List<AppUse>();
        public double Health { get { return Battery == null ? -1 : Math.Min(100, 100 * Battery.Full / Battery.Design); } }
        public long JunkBytes { get { return Junk.Where(j => !j.Bin).Sum(j => j.Bytes); } }
    }

    readonly Window win;
    readonly HealthView health;
    readonly Action<string, string, string, Action> ask;
    readonly Action<string> say;
    readonly Func<List<AppItem>> store;
    readonly Action biggest;
    readonly TextBlock title, note, pageTitle, pageNote;
    readonly ProgressBar homeBar, pageBar;
    readonly StackPanel rows, main, page;
    readonly Button again;
    Scan last; bool busy; string open = "";

    T Get<T>(string n) where T : class { return win.FindName(n) as T; }

    public HomeView(Window w, HealthView health, Action<string, string, string, Action> ask, Action<string> say, Func<List<AppItem>> store, Action biggest)
    {
        win = w; this.health = health; this.ask = ask; this.say = say; this.store = store; this.biggest = biggest;
        title = Get<TextBlock>("HomeTitle"); note = Get<TextBlock>("HomeNote"); pageTitle = Get<TextBlock>("PageTitle"); pageNote = Get<TextBlock>("PageNote");
        rows = Get<StackPanel>("PageRows"); main = Get<StackPanel>("HomeMain"); page = Get<StackPanel>("HomePage"); again = Get<Button>("ScanAgain");
        homeBar = Get<ProgressBar>("HomeBar"); pageBar = Get<ProgressBar>("PageBar");
        again.Click += delegate { AskScan(""); };
        foreach (string name in new[] { "Slow", "Storage", "Fan", "Battery" }) { string n = name; Get<Button>("Fix" + n).Click += delegate { if (last == null) AskScan(n); else Show(n); }; }
        Get<Button>("PageBack").Click += delegate { Back(); };
    }

    public bool Back()
    {
        if (open == "" || busy) return false;
        if (open == "Big") { Show("Storage"); return true; }
        string was = open; open = ""; page.Visibility = Visibility.Collapsed; main.Visibility = Visibility.Visible; Get<Button>("Fix" + was).Focus(); return true;
    }

    // Always says what a scan looks at before it starts.
    public void AskScan(string then)
    {
        if (busy) { say("Broom is still busy. Try again in a moment."); return; }
        ask("Scan the laptop?", "Broom looks at:\n•  RAM and processor use, and apps that are stuck\n•  battery health, power mode and slowdowns from heat\n•  apps that start with Windows\n•  free space, and the size of temporary files, crash reports and browser caches\n\nIt only looks. Nothing is closed, changed or removed, and nothing leaves the laptop. It takes a few seconds.",
            "Start scan", delegate { Start(then, null); });
    }

    // Once each time Broom opens, and only when the weekly reminder is on and due.
    public void Remind()
    {
        if (!AutoOn() || (DateTime.Now - LastClean()).TotalDays < 7) return;
        ask("Time for the weekly cleaning", "Broom first scans for old temporary files, crash reports and browser caches. That only looks.\n\nThen it shows what it found and what cleaning changes. Nothing is removed before you say yes.",
            "Scan now", delegate { Start("Storage", delegate { Confirm(last.Junk.Where(j => j.Safe && j.Blocked == "").ToList()); }); });
    }

    async void Start(string then, Action after)
    {
        if (busy) return;
        busy = true; again.IsEnabled = false; homeBar.Visibility = Visibility.Visible; string failed = "";
        var tell = new Progress<KeyValuePair<double, string>>(p => {
            if (!busy) return;
            homeBar.Value = p.Key; title.Text = "Scanning… " + p.Key.ToString("0") + "%"; note.Text = p.Value;
            if (open != "") { pageBar.Visibility = Visibility.Visible; pageBar.Value = p.Key; pageNote.Text = "Scanning… " + p.Key.ToString("0") + "%. " + p.Value; }
        }) as IProgress<KeyValuePair<double, string>>;
        try { var apps = store(); last = await Task.Run(() => Look(apps, (p, t) => tell.Report(new KeyValuePair<double, string>(p, t)))); }
        catch (Exception e) { failed = e.Message; }
        busy = false; again.IsEnabled = true; again.Content = "Scan again"; again.Style = (Style)win.FindResource(typeof(Button)); homeBar.Visibility = pageBar.Visibility = Visibility.Collapsed;
        if (failed != "") { title.Text = "The scan didn't finish"; note.Text = "Windows said: " + failed; return; }
        Summary();
        if (then != "") Show(then); else if (open != "") Show(open);
        if (after != null) after();
    }

    static Scan Look(List<AppItem> apps, Action<double, string> tell)
    {
        var s = new Scan();
        tell(5, "RAM, processor and open apps");
        Probe.Read(); System.Threading.Thread.Sleep(1200); s.Snap = Probe.Read(); // processor use needs two readings
        AppIcons.Fill(s.Snap.Apps, apps);
        s.RamPct = 100 * s.Snap.UsedGb / s.Snap.TotalGb;
        foreach (var w in AppWindows.Visible()) if (w.Value.Any(IsHungAppWindow)) { var a = s.Snap.Apps.FirstOrDefault(x => x.Pids.Contains(w.Key)); if (a != null) s.Stuck.Add(a); }
        tell(30, "Free space");
        var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
        s.FreeGb = d.AvailableFreeSpace / 1073741824.0; s.FreePct = 100.0 * d.AvailableFreeSpace / d.TotalSize;
        s.Days = (int)(GetTickCount64() / 86400000);
        tell(35, "Apps that start with Windows"); s.StartOn = Probe.Startup(apps).Count(a => a.On);
        tell(50, "Slowdowns from heat"); s.Slowdowns = Probe.Slowdowns();
        tell(60, "Battery and power mode"); s.Mode = Probe.PowerMode(); s.Battery = Battery.Read();
        tell(70, "Temporary files and caches"); s.Junk = Cleaner.Scan();
        tell(100, "Done");
        return s;
    }

    void Summary()
    {
        var s = last;
        bool slow = SlowList().Any(f => f.Bad), full = s.FreePct < 15 || s.JunkBytes > 1073741824, hot = FanList().Any(f => f.Bad), weak = s.Health >= 0 && s.Health < 60;
        int n = new[] { slow, full, hot, weak }.Count(x => x);
        title.Text = n == 0 ? "The laptop looks fine" : n == 1 ? "One thing needs a look" : n + " things need a look";
        note.Text = "Scanned at " + DateTime.Now.ToString("HH:mm") + ". Nothing was changed.";
        Card("Slow", slow, slow ? SlowList().First(f => f.Bad).Title : "RAM " + s.RamPct.ToString("0") + "% used, processor " + Math.Max(0, s.Snap.Cpu).ToString("0") + "% busy");
        Card("Storage", full, s.FreeGb.ToString("0") + " GB free, " + (s.JunkBytes > 0 ? Folders.Text(s.JunkBytes) + " can be cleaned" : "nothing to clean"));
        Card("Fan", hot, hot ? FanList().First(f => f.Bad).Title : "No sign of overheating");
        Card("Battery", weak, s.Health < 0 ? "Windows gave no battery details" : "Battery health " + s.Health.ToString("0") + "%, charged to " + Battery.Percent() + "%");

        // What needs a look comes first, and the first of those gets the gold button.
        var bad = new Dictionary<string, bool> { { "Storage", full }, { "Slow", slow }, { "Fan", hot }, { "Battery", weak } };
        var box = Get<StackPanel>("HomeRows"); box.Children.Clear(); bool gold = false;
        foreach (string name in new[] { "Storage", "Slow", "Fan", "Battery" }.OrderByDescending(x => bad[x]))
        {
            box.Children.Add(Get<Border>("Row" + name));
            var b = Get<Button>("Fix" + name); b.Style = (Style)win.FindResource(bad[name] && !gold ? "Primary" : "Small"); b.FontSize = 14; gold = gold || bad[name];
        }
    }

    void Card(string name, bool bad, string line) { var t = Get<TextBlock>(name + "Line"); t.Text = line; Colours.Paint(t, bad ? "Warn" : "Soft"); }

    // ---- what each button shows

    List<AppUse> Busy(double atLeast) { return last.Snap.Apps.Where(a => a.Cpu >= atLeast).OrderByDescending(a => a.Cpu).Take(3).ToList(); }

    Finding Closer(AppUse a, string use, bool bad)
    {
        bool can = a.Lock == "" && a.HasWindow;
        return new Finding { App = a.Name, Icon = a.Icon, Title = a.Name + ": " + use, Bad = bad, Note = can ? "Close it if you're not using it." : a.Lock != "" ? "Needed, so leave it running." : "It runs in the background. Its own settings can turn that off.", Button = can ? "Close" : "", Go = delegate { health.Confirm(a, delegate { if (last != null && open != "" && !a.Pids.Any(p => AppWindows.Visible().ContainsKey(p))) { last.Snap.Apps.Remove(a); Show(open); } }); } };
    }

    Finding Link(string symbol, string t, string n, string button, string page, bool bad) { return new Finding { Symbol = symbol, Title = t, Note = n, Button = button, Bad = bad, Go = delegate { Open(page); } }; }

    List<Finding> SlowList()
    {
        var s = last; var l = new List<Finding>();
        foreach (var x in s.Stuck) l.Add(new Finding { App = x.Name, Icon = x.Icon, Title = x.Name + " isn't responding", Note = "Wait a minute first. If it stays stuck, end it in Task Manager. Anything not saved in it is lost.", Button = "Open Task Manager", Bad = true, Go = delegate { Open("taskmgr.exe"); } });
        bool full = s.RamPct >= 85;
        l.Add(new Finding { Symbol = "\uE950", Title = full ? "RAM is nearly full (" + s.RamPct.ToString("0") + "%)" : "RAM is fine (" + s.RamPct.ToString("0") + "% used)", Note = full ? "Closing one of the big apps below helps most." : "", Bad = full });
        if (s.RamPct >= 70) foreach (var a in s.Snap.Apps.Where(x => x.Lock == "" && x.HasWindow).Take(3)) l.Add(Closer(a, Folders.Text(a.Memory) + " of RAM", full));
        foreach (var a in Busy(25)) l.Add(Closer(a, a.Cpu.ToString("0") + "% of the processor", true));
        if (s.Days >= 7) l.Add(new Finding { Symbol = "\uE72C", Title = "It hasn't been restarted for " + s.Days + " days", Note = "Choose Restart in the Start menu. Shut down doesn't refresh Windows as fully.", Bad = true });
        if (s.FreePct < 15) l.Add(new Finding { Symbol = "\uEDA2", Title = "Storage is nearly full", Note = "Windows needs some free space to run well.", Button = "Clean up", Bad = true, Go = delegate { Show("Storage"); } });
        if (s.Mode == "Best power efficiency") l.Add(Link("\uE945", "Power mode saves energy", "That makes the laptop slower. Choose Balanced if you want more speed.", "Change", "ms-settings:powersleep", false));
        l.Add(Link("\uE768", s.StartOn + " apps start with Windows", "Turning off the ones you don't need makes starting faster.", "Change", "ms-settings:startupapps", false));
        return l.OrderByDescending(f => f.Bad).ToList();
    }

    List<Finding> FanList()
    {
        var s = last; var l = new List<Finding>();
        if (s.Slowdowns > 0) l.Add(Link("\uECAD", "It slowed itself down in " + s.Slowdowns + (s.Slowdowns == 1 ? " hour" : " hours") + " of the last 14 days", "That can be heat or the charger. Use HP's own charger. If it keeps happening, run HP Support Assistant.", "", "", true));
        foreach (var a in Busy(15)) l.Add(Closer(a, a.Cpu.ToString("0") + "% of the processor", true));
        if (l.Count == 0) l.Add(new Finding { Symbol = "\uE73E", Title = "Nothing is heating it up right now", Note = "The processor is " + Math.Max(0, s.Snap.Cpu).ToString("0") + "% busy." });
        l.Add(PowerRow("Less heat and a quieter fan, but the laptop gets a bit slower."));
        l.Add(new Finding { Title = "Give it air", Note = "Put it on a hard, flat surface, not a bed or a pillow, and keep the vents at the back and bottom clear. Broom can't control the fan itself, because the laptop doesn't let apps do that." });
        return l.OrderByDescending(f => f.Bad).ToList();
    }

    List<Finding> BatteryList()
    {
        var s = last; var l = new List<Finding>();
        if (s.Health >= 0) l.Add(new Finding { Symbol = "\uE95E", Title = "The battery holds " + s.Health.ToString("0") + "% of what it did when new", Note = (s.Health >= 80 ? "That's normal, so something else is using it up. " : "") + Battery.Explain(s.Battery, s.Health), Bad = s.Health < 60 });
        foreach (var a in Busy(5)) l.Add(Closer(a, a.Cpu.ToString("0") + "% of the processor", a.Cpu >= 25));
        l.Add(PowerRow("Lasts longer on battery, but the laptop gets a bit slower."));
        l.Add(Link("\uE706", "Screen brightness", "The screen often uses the most energy. A little darker helps a lot.", "Open", "ms-settings:display", false));
        l.Add(Link("\uE83F", "Battery saver and use per app", "Windows shows which apps used the battery.", "Open", "ms-settings:batterysaver", false));
        return l;
    }

    Finding PowerRow(string why)
    {
        bool quiet = Probe.PowerMode() == "Best power efficiency";
        return new Finding { Symbol = "\uE708", Title = quiet ? "Quiet mode is on" : "Quiet mode", Note = quiet ? "Windows' power mode is Best power efficiency." : why, Button = quiet ? "Back to Balanced" : "Turn on", Go = delegate {
            uint r = PowerSetActiveOverlayScheme(quiet ? Guid.Empty : Quiet);
            say(r != 0 ? "Windows didn't allow it. Change it in Settings, under Power." : quiet ? "Power mode is Balanced again." : "Quiet mode is on. You can turn it off here too.");
            if (last != null) last.Mode = Probe.PowerMode();
            Show(open);
        } };
    }

    void Open(string what) { if (what == "") return; try { Process.Start(new ProcessStartInfo(what) { UseShellExecute = true }); } catch { say("Windows didn't open it."); } }

    void Show(string name)
    {
        open = name; main.Visibility = Visibility.Collapsed; page.Visibility = Visibility.Visible; rows.Children.Clear();
        pageTitle.Text = name == "Slow" ? "The laptop is slow" : name == "Storage" ? "Clean up storage" : name == "Fan" ? "Hot, or a loud fan" : "The battery runs out fast";
        pageNote.Text = name == "Storage" ? last.FreeGb.ToString("0") + " GB is free. Before anything goes, Broom shows you what it is and what changes." : "What helps most comes first.";
        if (name == "Storage") ShowStorage(); else foreach (var f in name == "Slow" ? SlowList() : name == "Fan" ? FanList() : BatteryList()) rows.Children.Add(Row(f));
        if (!page.IsKeyboardFocusWithin) Get<Button>("PageBack").Focus();
    }

    UIElement Row(Finding f)
    {
        var d = new DockPanel();
        if (f.Button != "")
        {
            var b = new Button { Content = f.Button, Style = (Style)win.FindResource("Small"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
            AutomationProperties.SetName(b, f.Button + ": " + f.Title); var go = f.Go; b.Click += delegate { go(); };
            DockPanel.SetDock(b, Dock.Right); d.Children.Add(b);
        }
        d.Children.Add(AppIcons.Tile(win, f.Icon, f.App, f.App == "" ? f.Symbol : "", 34));
        d.Children.Add(Words(f.Title, f.Note, f.Bad));
        return Card(d);
    }

    Border Card(UIElement inside) { return new Border { Style = (Style)win.FindResource("Card"), Child = inside }; }

    StackPanel Words(string head, string body, bool bad)
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(Colours.Paint(new TextBlock { Text = head, FontWeight = FontWeights.SemiBold, FontSize = 16, TextWrapping = TextWrapping.Wrap }, bad ? "Warn" : "Cream"));
        if (body != "") sp.Children.Add(new TextBlock { Text = body, Style = (Style)win.FindResource("Note"), Margin = new Thickness(0, 2, 0, 0) });
        return sp;
    }

    // ---- storage

    UIElement Tick(List<CheckBox> boxes, object tag, ImageSource icon, string symbol, string name, long bytes, string text, string blocked, bool ticked, RoutedEventHandler changed)
    {
        var inside = new DockPanel(); inside.Children.Add(AppIcons.Tile(win, icon, name, symbol, 34));
        inside.Children.Add(Words(name + ", " + Folders.Text(bytes), blocked != "" ? blocked + " " + text : text, false));
        var c = new CheckBox { Tag = tag, IsChecked = ticked && blocked == "", IsEnabled = blocked == "", Content = inside, Opacity = blocked == "" ? 1 : 0.6 };
        AutomationProperties.SetName(c, name); c.Checked += changed; c.Unchecked += changed; boxes.Add(c);
        return Card(c);
    }

    Button Big(string text) { return new Button { Content = text, Style = (Style)win.FindResource("Primary"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 16, 0, 12) }; }

    void ShowStorage()
    {
        var boxes = new List<CheckBox>(); var clean = Big("Clean ticked");
        RoutedEventHandler count = delegate {
            long sum = boxes.Where(b => b.IsChecked == true).Sum(b => ((Junk)b.Tag).Bytes);
            clean.IsEnabled = sum > 0; clean.Content = sum > 0 ? "Clean " + Folders.Text(sum) + "…" : "Clean ticked";
        };
        foreach (var j in last.Junk) rows.Children.Add(Tick(boxes, j, Browser(j.Name), j.Bin ? "\uE74D" : j.Days > 0 ? "\uE7C3" : "\uE7BA", j.Name, j.Bytes, j.Note, j.Blocked, j.Safe, count));
        if (boxes.Count == 0) rows.Children.Add(Card(Words("Nothing to clean", "There are no old temporary files, crash reports or caches.", false)));
        else { rows.Children.Add(clean); count(null, null); }
        clean.Click += delegate { Confirm(boxes.Where(b => b.IsChecked == true).Select(b => (Junk)b.Tag).ToList()); };

        rows.Children.Add(Row(new Finding { Symbol = "\uE8B7", Title = "Choose big files yourself", Note = "Large videos, downloads and other files of your own. Nothing is ticked for you.", Button = "Choose…", Go = delegate {
            ask("Look for big files?", "Broom goes through Documents, Downloads, Desktop, Pictures, Music and Videos, and lists files over 100 MB.\n\nIt only looks at names, sizes and dates, never inside a file. Nothing is removed.", "Look for files", delegate {
                Find("Big", "Your big files", tell => Personal.Big(Personal.OwnFolders(), 104857600, tell)); }); } }));
        foreach (var x in new[] { new[] { "Chrome", "chrome.exe" }, new[] { "Edge", "msedge.exe" }, new[] { "Brave", "brave.exe" } })
        {
            string browser = x[0], program = x[1];
            if (ProgramPath(program) == "") continue;
            rows.Children.Add(Row(new Finding { App = browser, Icon = Browser(browser), Title = browser + " history, cookies and passwords", Note = "You choose and delete these in " + browser + " itself. Broom never touches them.", Button = "Open " + browser, Go = delegate {
                ask("Open " + browser + "?", "In " + browser + ", press Ctrl + Shift + Delete. Its own page opens, and you tick what should go.\n\nDeleting history: the address bar forgets those sites.\n\nDeleting cookies: you're signed out of websites.\n\nDeleting passwords: you may lose access to an account if you don't have its password somewhere else.\n\nIf " + browser + " syncs with an account, this can also delete them on your other devices.", "Open " + browser, delegate { Open(program); }); } }));
        }
        rows.Children.Add(Row(new Finding { Symbol = "\uE71D", Title = "See the biggest apps", Note = "Removing one big app can free more than all the cleaning.", Button = "Show", Go = biggest }));
        rows.Children.Add(Row(Link("\uE770", "Windows' own cleanup", "Finds old updates and large files that Broom leaves alone.", "Open", "ms-settings:storagerecommendations", false)));

        var auto = new CheckBox { IsChecked = AutoOn(), Content = Words("Remind me once a week", "When you open Broom, it offers to clean. It still asks before anything is removed.", false) };
        AutomationProperties.SetName(auto, "Remind me once a week");
        auto.Checked += delegate { SaveAuto(true, LastClean()); }; auto.Unchecked += delegate { SaveAuto(false, LastClean()); };
        rows.Children.Add(Card(auto));
    }

    // The notice before every cleaning: what goes, and what changes because of it.
    void Confirm(List<Junk> picked)
    {
        if (picked.Count == 0) { say("There is nothing to clean right now."); return; }
        ask("Clean " + Folders.Text(picked.Sum(j => j.Bytes)) + "?", string.Join("\n\n", picked.Select(j => j.Name + " (" + Folders.Text(j.Bytes) + ")\n" + j.Effect))
            + "\n\nThis is deleted right away and can't be restored. Documents, photos, history and passwords are not touched. Broom then scans again to show the new free space.", picked.Any(j => j.Bin) ? "Empty and clean" : "Clean", delegate { Clean(picked); });
    }

    async void Clean(List<Junk> picked)
    {
        if (busy) return;
        string done; var tell = Working("Cleaning…");
        try { long got = await Task.Run(() => Cleaner.Clean(picked, tell)); SaveAuto(AutoOn(), DateTime.Now); done = "Cleaned " + Folders.Text(got) + ". Files that were in use were left alone."; }
        catch (Exception e) { done = "Cleaning stopped. Windows said: " + e.Message; }
        Finished(); say(done); Start("Storage", null);
    }

    Action<double> Working(string line)
    {
        busy = true; rows.IsEnabled = false; pageBar.Value = 0; pageBar.Visibility = Visibility.Visible; pageNote.Text = line + " 0%"; int shown = 0;
        var p = new Progress<int>(x => { if (busy) { pageBar.Value = x; pageNote.Text = line + " " + x + "%"; } }) as IProgress<int>;
        return delegate(double x) { int now = (int)x; if (now != shown) { shown = now; p.Report(now); } }; // not for every single file
    }

    void Finished() { busy = false; rows.IsEnabled = true; pageBar.Visibility = Visibility.Collapsed; }

    async void Find(string name, string heading, Func<Action<double>, List<Choice>> look)
    {
        if (busy) return;
        open = name; rows.Children.Clear(); pageTitle.Text = heading; List<Choice> found = null; string failed = ""; var tell = Working("Looking…");
        try { found = await Task.Run(() => look(tell)); } catch (Exception e) { failed = e.Message; }
        Finished();
        if (failed != "") { pageNote.Text = "Broom couldn't look. Windows said: " + failed; return; }
        ShowChoices(name, found);
    }

    void ShowChoices(string name, List<Choice> found)
    {
        rows.Children.Clear();
        pageNote.Text = found.Count == 0 ? "Broom found nothing." : "Tick only what you don't need. It goes to the Recycle Bin, so you can get it back until the bin is emptied.";
        var boxes = new List<CheckBox>(); var move = Big("Move ticked to Recycle Bin");
        RoutedEventHandler count = delegate { move.IsEnabled = boxes.Any(b => b.IsChecked == true); };
        foreach (var c in found) rows.Children.Add(Tick(boxes, c, null, "\uE8A5", c.Name, c.Bytes, c.Note, "", false, count));
        if (found.Count > 0) { rows.Children.Add(move); count(null, null); }
        move.Click += delegate {
            var picked = boxes.Where(b => b.IsChecked == true).Select(b => (Choice)b.Tag).ToList();
            string what = string.Join("\n", picked.Take(6).Select(c => "•  " + c.Name + " (" + Folders.Text(c.Bytes) + ")")) + (picked.Count > 6 ? "\n•  and " + (picked.Count - 6) + " more" : "") + "\n\nIf a file is in OneDrive, it also disappears from OneDrive and your other devices.";
            ask("Move " + picked.Count + (picked.Count == 1 ? " file" : " files") + " to the Recycle Bin?", what + "\n\nYou can restore it from the Recycle Bin until the bin is emptied.", "Move to Recycle Bin", delegate { MoveChoices(name, found, picked); });
        };
    }

    // Where Windows says a program is, or "" when it isn't installed.
    static string ProgramPath(string program)
    {
        foreach (var root in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
            try { using (var k = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + program)) { string p = k == null ? "" : (k.GetValue("") ?? "").ToString().Trim('"'); if (p != "") return p; } } catch { }
        return "";
    }

    // The browser's icon for rows such as "Chrome cache". Null for everything else.
    static ImageSource Browser(string name)
    {
        string p = name.StartsWith("Chrome") ? "chrome.exe" : name.StartsWith("Edge") ? "msedge.exe" : name.StartsWith("Brave") ? "brave.exe" : "";
        return p == "" ? null : Icons.FromDisplayIcon(ProgramPath(p));
    }

    async void MoveChoices(string name, List<Choice> found, List<Choice> picked)
    {
        if (busy) return;
        var files = picked.SelectMany(c => c.Files).ToList(); var tell = Working("Moving to the Recycle Bin…"); int ok = 0; string failed = "";
        try { ok = (await Bin.Move(files, new System.Windows.Interop.WindowInteropHelper(win).Handle, null, tell)).Count; } catch (Exception e) { failed = " Windows said: " + e.Message; }
        Finished();
        say((ok == files.Count ? "Moved to the Recycle Bin." : ok + " of " + files.Count + " files were moved. The rest are still there.") + failed);
        foreach (var c in found) c.Files = c.Files.Where(File.Exists).ToList();
        ShowChoices(name, found.Where(c => c.Files.Count > 0).ToList());
    }

    // "clean.txt" holds: reminder on or off, then when the last cleaning was.
    static string[] AutoNote() { string[] p = string.Join("", Notes.Read("clean.txt")).Split(' '); return p.Length == 2 ? p : new[] { "off", "" }; }
    static bool AutoOn() { return AutoNote()[0] == "on"; }
    static DateTime LastClean() { DateTime d; return DateTime.TryParseExact(AutoNote()[1], "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : DateTime.MinValue; }
    static void SaveAuto(bool on, DateTime when) { Notes.Write("clean.txt", new[] { (on ? "on " : "off ") + when.ToString("s", CultureInfo.InvariantCulture) }, false); }
}