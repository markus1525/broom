// The Home tab: a quick scan, and one button for each common problem.
// Nothing is scanned or cleaned before a notice says what it looks at and what it changes.
// Cleaning means temporary files, crash reports and browser caches. The user's own files are in Tidy.cs. History, cookies and passwords are never touched:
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
    public string Program = ""; // the browser it belongs to
    public List<Leaf> Files = new List<Leaf>(); // exactly what would go
}

public class Leaf { public string Path; public long Bytes; public DateTime When; }

public static class Cleaner
{
    public static List<string> Profiles(string root)
    {
        try { return Directory.GetDirectories(root).Where(d => Regex.IsMatch(Path.GetFileName(d), @"^(Default|Profile \d+|Guest Profile)$")).ToList(); } catch { return new List<string>(); }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBin(IntPtr owner, string root, uint flags);

    static readonly string[] CacheNames = { "Cache", "Code Cache", "GPUCache" };

#if TEST
    public static List<Junk> Scan() { string made = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-files"); return Scan(Path.Combine(made, "Temp"), Path.Combine(made, "Local")); } // the test copy never cleans the real folders
#else
    public static List<Junk> Scan() { return Scan(Path.GetTempPath(), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)); }
#endif

    public static List<Junk> Scan(string temp, string local)
    {
        var list = new List<Junk>();
        var t = new Junk { Name = "Temporary files", Note = "Older than 7 days", Effect = "Nothing you saved is lost. Apps make new ones.", Days = 7, Safe = true };
        t.Folders.Add(temp.TrimEnd('\\')); list.Add(t);
        var c = new Junk { Name = "Crash reports", Note = "", Effect = "Nothing changes for you.", Safe = true };
        c.Folders.AddRange(new[] { "CrashDumps", @"Microsoft\Windows\WER\ReportArchive", @"Microsoft\Windows\WER\ReportQueue" }.Select(x => Path.Combine(local, x))); list.Add(c);
        Browser(list, "Chrome", "chrome", Path.Combine(local, @"Google\Chrome\User Data"));
        Browser(list, "Edge", "msedge", Path.Combine(local, @"Microsoft\Edge\User Data"));
        Browser(list, "Brave", "brave", Path.Combine(local, @"BraveSoftware\Brave-Browser\User Data"));
        foreach (var j in list)
        {
            j.Folders = j.Folders.Where(IsPlainFolder).ToList();
            foreach (string f in j.Folders) j.Bytes += Walk(f, j.Days, j.Files, null, null);
        }
        list.AddRange(RecycleBin());
        return list.Where(j => j.Bytes > 0).ToList();
    }

    // One line, or none when the bin is empty.
    public static List<Junk> RecycleBin()
    {
        var l = new List<Junk>(); long bin = Probe.RecycleBinBytes();
        if (bin > 0) l.Add(new Junk { Name = "Recycle Bin", Note = "Emptying it can't be undone", Effect = "Gone for good, also what Broom moved there.", Bin = true, Bytes = bin });
        return l;
    }

    static void Browser(List<Junk> list, string name, string process, string root)
    {
        if (!IsPlainFolder(root)) return;
        var j = new Junk { Program = process, Name = name + " cache", Note = "Passwords and history stay", Effect = "Websites may open slower the first time.", Safe = true };
        foreach (string d in Profiles(root)) j.Folders.AddRange(CacheNames.Select(x => Path.Combine(d, x)));
        Recheck(j); list.Add(j);
    }

    // The browser may have been opened or closed since the scan.
    public static void Recheck(Junk j)
    {
        if (j.Program == "") return;
        var running = Process.GetProcessesByName(j.Program); j.Blocked = running.Length > 0 ? "Close " + j.Name.Replace(" cache", "") + " first." : ""; foreach (var p in running) p.Dispose();
    }

    static bool IsPlainFolder(string f) { try { return Directory.Exists(f) && (File.GetAttributes(f) & FileAttributes.ReparsePoint) == 0; } catch { return false; } }

    // Without "only" it writes down what may go. With "only" it removes those files, and nothing that was added since.
    // Files in use are skipped, and links to other places are never followed.
    static long Walk(string folder, int days, List<Leaf> listed, HashSet<string> only, Action<long> cleared)
    {
        bool delete = only != null;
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
                    total += Walk(e.FullName, days, listed, only, cleared);
                    if (delete && (days == 0 || made < limit)) try { Directory.Delete(e.FullName, false); } catch { } // only when it's empty
                    continue;
                }
                if (days > 0 && (f.LastWriteTimeUtc > limit || f.CreationTimeUtc > limit)) continue;
                long size = f.Length; if (delete && !only.Contains(f.FullName)) continue;
                if (delete) f.Delete(); else listed.Add(new Leaf { Path = f.FullName, Bytes = size, When = f.LastWriteTime });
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
            Recheck(j); if (j.Blocked != "") continue; var only = new HashSet<string>(j.Files.Select(f => f.Path), StringComparer.OrdinalIgnoreCase);
            if (j.Bin) { long had = Probe.RecycleBinBytes(); if (SHEmptyRecycleBin(IntPtr.Zero, null, 7) == 0) total += Math.Max(0, had - Math.Max(0, Probe.RecycleBinBytes())); }
            else foreach (string f in j.Folders) total += Walk(f, j.Days, null, only, cleared);
        }
        tell(100);
        return total;
    }
}

public partial class HomeView
{
    [DllImport("powrprof.dll")] static extern uint PowerSetActiveOverlayScheme(Guid scheme);
    [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
    static readonly Guid Quiet = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a");

    // App: its name when the row is about an app, so the row shows that app's icon. Other rows show Symbol.
    class Finding { public string Title = "", Note = "", Button = "", App = "", Symbol = "\uE946"; public ImageSource Icon; public bool Bad, Serious, Fact, Whole; public Action Go; public int Level { get { return !Bad ? 0 : Serious ? 2 : 1; } } } // Fact: what Broom found, shown apart from what the user can do

    class Scan
    {
        public Snapshot Snap; public double RamPct, FreePct, FreeGb; public int Days, StartOn, Slowdowns; public string Mode = "";
        public BatteryInfo Battery; public List<Junk> Junk = new List<Junk>(); public List<AppUse> Stuck = new List<AppUse>();
        public double Health { get { return Battery == null ? -1 : Math.Min(100, 100 * Battery.Full / Battery.Design); } }
        public int RamLevel { get { return Stuck.Count > 0 || RamPct >= 95 ? 2 : RamPct >= 85 ? 1 : 0; } }
        public int FreeLevel { get { return FreePct < 5 ? 2 : FreePct < 15 ? 1 : 0; } }
        public int BatteryLevel { get { return Health < 0 || Health >= 60 ? 0 : Health >= 40 ? 1 : 2; } }
        public long JunkBytes { get { return Junk.Where(j => !j.Bin).Sum(j => j.Bytes); } }
    }

    readonly Window win;
    readonly HealthView health;
    readonly Action<string, string, string, Action> ask;
    readonly Action<string> say;
    readonly Func<List<AppItem>> store;
    readonly Action biggest;
    readonly TextBlock title, note, pageTitle, pageNote, tipTitle, tipNote;
    readonly ProgressBar homeBar, pageBar; readonly TextBlock checkTitle, checkNote; readonly Scene scene; bool cancel;
    public bool Checking { get; private set; } // the moving picture is in view
    readonly StackPanel rows, main, page, tipRows; // rows: the Storage tab. tipRows: a problem on Home.
    readonly Button again;
    readonly Action<string> go; readonly Action makers;
    Scan last; bool busy; string open = "", clean = "", scanned = ""; TextBlock browsers; // open: the problem shown on Home. clean: "Storage" or "Tool" on the Storage tab

    T Get<T>(string n) where T : class { return win.FindName(n) as T; }

    public HomeView(Window w, HealthView health, Action<string, string, string, Action> ask, Action<string> say, Func<List<AppItem>> store, Action biggest, Action<string> go, Action makers)
    {
        win = w; this.health = health; this.ask = ask; this.say = say; this.store = store; this.biggest = biggest; this.go = go; this.makers = makers;
        title = Get<TextBlock>("HomeTitle"); note = Get<TextBlock>("HomeNote"); pageTitle = Get<TextBlock>("PageTitle"); pageNote = Get<TextBlock>("PageNote"); tipTitle = Get<TextBlock>("TipTitle"); tipNote = Get<TextBlock>("TipNote"); tipRows = Get<StackPanel>("TipRows");
        rows = Get<StackPanel>("PageRows"); main = Get<StackPanel>("HomeMain"); page = Get<StackPanel>("HomePage"); again = Get<Button>("ScanAgain");
        homeBar = Get<ProgressBar>("CheckBar"); checkTitle = Get<TextBlock>("CheckTitle"); checkNote = Get<TextBlock>("CheckNote"); scene = new Scene(w, Get<Viewbox>("SceneBox"));
        if (ThisPc.Desktop) { Get<RadioButton>("TabPc").Tag = ThisPc.Icon; Get<Canvas>("DrawnLaptop").Visibility = Visibility.Collapsed; Get<Canvas>("DrawnDesk").Visibility = Visibility.Visible; }
        SetUpCheck(); var cat = Get<Canvas>("Cat"); Canvas.SetLeft(cat, 89); Canvas.SetTop(cat, ThisPc.Desktop ? 53 : 60); cat.RenderTransform = new ScaleTransform(0.5, 0.5); pageBar = Get<ProgressBar>("PageBar");
        again.Click += delegate { AskScan(""); };
        Get<Button>("TipBack").Click += delegate { Back(); }; Get<Button>("PageBack").Click += delegate { BackFiles(); }; SetUpPicks(); Tiles(); SetUpFind(); LastCheck();
    }

    int needs; // how many parts need a look

    // From an earlier day: when the last check was, and how it ended.
    void LastCheck()
    {
        string[] p = Prefs.Get("checked", "").Split('|'); DateTime when; if (p.Length != 2 || p[1] == "" || !DateTime.TryParseExact(p[0], "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out when)) return;
        int days = (DateTime.Today - when.Date).Days; if (days < 0) return;
        note.Text = "Last check " + (days == 0 ? "today at " + when.ToString("HH:mm") : days == 1 ? "yesterday" : days + " days ago") + ": " + char.ToLower(p[1][0]) + p[1].Substring(1);
    }

    // From a problem to the tiles.
    public bool Back()
    {
        if (Checking) { if (busy) { cancel = true; checkNote.Text = "Stopping…"; } else Picture(false); return true; }
        if (open == "") return ClearFind();
        string was = open; open = ""; page.Visibility = Visibility.Collapsed; main.Visibility = Visibility.Visible; if (House.On) Changed(); else tiles[was].Focus(); return true;
    }

    // Home was clicked in the side menu: back to the tiles. A running check stays as it is.
    public void Front() { if (!Checking && open != "") Back(); }

    // From a list of files to the Storage page. While Broom looks, it stops the look.
    public bool BackFiles()
    {
        if (looking) { stop = true; var b = Get<Button>("PageBack"); b.Content = "Stopping…"; b.IsEnabled = false; return true; }
        if (clean != "Tool" || busy) return false;
        Storage(); say(""); return true;
    }

    // The Storage tab was opened from the side menu.
    public void OpenStorage() { if (clean == "") Storage(); }

    void GoStorage() { if (!busy) Storage(); go("Storage"); }

    // Always says what a scan looks at before it starts.
    public void AskScan(string then)
    {
        if (busy) { Wait(); return; }
        ask(then == "Here" ? "Look for old files?" : "Start a health check?", (then == "Here" ? "This is a part of the health check. " : "") + "Broom looks at:\n•  RAM and processor use, and apps that are stuck\n•  " + (ThisPc.Desktop ? "" : "battery health, ") + "power mode and slowdowns from heat\n•  apps that start with Windows\n•  free space, and the size of temporary files, crash reports and browser caches\n\nIt only looks. Nothing is changed, and nothing leaves the device.",
            then == "Here" ? "Look" : "Start check", delegate { Start(then, null); });
    }

    // F5 on the Storage page: the list that is open is made again, instead of being thrown away.
    public bool Occupied { get { return busy; } }
    public void Again() { if (clean != "Tool" || busy || listed != null) AskScan("Storage"); else if (tool == null) AskUse(); else AskTool(tool); }

    // Once each time Broom opens, and only when the weekly reminder is on and due.
    public bool Remind()
    {
        if (!AutoOn() || (DateTime.Now - LastClean()).TotalDays < 7) return false;
        ask("Time for the weekly cleaning", "Broom looks for old temporary files, crash reports and browser caches.\n\nIt only looks. Nothing is removed before you say yes.",
            "Scan now", delegate { Start("Storage", delegate {
                var can = last.Junk.Where(j => j.Safe && j.Blocked == "").ToList(); if (can.Count > 0) { Confirm(can); return; } // nothing there counts as done, or it would ask again at every start
                if (last.Junk.Any(j => j.Safe)) say("Close your browsers first, then scan again."); else { SaveAuto(true, DateTime.Now); say("There's nothing to clean this week."); } }); }); return true;
    }

    // "quiet" is the second scan after a cleaning: it stays in the background and leaves the user where they are.
    async void Start(string then, Action after, bool quiet = false) { await StartNow(then, after, quiet); }
    async Task StartNow(string then, Action after, bool quiet)
    {
        if (busy) return;
        busy = true; cancel = false; rows.IsEnabled = false; Running("Checking…"); string failed = ""; bool show = !quiet && (Get<RadioButton>("TabHome").IsChecked == true || House.On && Get<RadioButton>("TabHealth").IsChecked == true), stopped = false; Scan got = null; var began = DateTime.Now;
        var tell = new Progress<Step>(p => {
            if (!busy) return; Seen(p, show);
            homeBar.Value = p.Percent; Running("Checking… " + p.Percent.ToString("0") + "%"); checkTitle.Text = "Checking the device… " + p.Percent.ToString("0") + "%";
            if (show && !House.On) { if (p.Value == null) { checkNote.Text = "Looking at " + p.Text; scene.Look(p.Key); } else { scene.Found(p.Key, p.Value, p.Level); Tell(p.Key, p.Value, p.Level); } }
            if (clean == "Storage") { pageBar.Visibility = Visibility.Visible; pageBar.Value = p.Percent; pageNote.Text = "Scanning… " + p.Percent.ToString("0") + "%. " + p.Text; }
        }) as IProgress<Step>;
        try { if (show) { Parts.Clear(); Picture(true); } var apps = store(); bool calm = show && Motion.On;
#if TEST
            calm |= File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "slow.txt"));
#endif
            got = await Task.Run(() => Look(apps, calm, p => { if (cancel) throw new OperationCanceledException(); tell.Report(p); })); }
        catch (OperationCanceledException) { stopped = true; }
        catch (Exception e) { failed = e.Message; }
        busy = false; if (got != null) last = got; rows.IsEnabled = true; Seen(null, show); Running(""); pageBar.Visibility = Visibility.Collapsed; if (show) scene.End(); if (House.On) Checking = false; if (got != null) { if (Slices != null) foreach (var s in Slices) if (s.Colour == "Use6") s.Bytes = got.Junk.Where(j => j.Bin).Sum(j => j.Bytes); chosen.Clear(); foreach (var j in got.Junk.Where(x => x.Safe && x.Blocked == "")) chosen.Add(j.Name); }
        if (clean == "Storage" && got == null) Storage(); // takes the half-finished percentage away
        if (stopped) { if (!quiet) { Picture(false); say("Stopped. Nothing was changed."); } return; } // quiet: it comes after a cleaning, and that is done
        if (failed != "") { Failed = "Windows said: " + failed; Picture(false); title.Text = "The check didn't finish"; note.Text = pageNote.Text = "Windows said: " + failed; return; }
        Summary(); homeBar.Visibility = Visibility.Hidden; checkTitle.Text = title.Text; checkNote.Text = needs > 0 ? "Choose a marked one below to see what helps" : "Choose one below to see more"; Get<Button>("CheckStop").Content = "Done"; foreach (var r in results.Values) r.IsEnabled = true;
        if (clean == "Storage") { var pane = Get<ScrollViewer>("Storage"); double at = pane.VerticalOffset; Storage(); if (quiet) pane.ScrollToVerticalOffset(at); }
        // Someone who went on to something else meanwhile stays there: no jump to another page, and no notice on top of another one.
        bool free = Get<Grid>("Sheet").Visibility != Visibility.Visible && (Get<RadioButton>("TabHome").IsChecked == true || Get<RadioButton>("TabStorage").IsChecked == true || House.On && Get<RadioButton>("TabHealth").IsChecked == true);
        if (then == "Storage") { Picture(false); if (free) GoStorage(); } else if (then == "Here") { } else if (then != "") { Picture(false); Show(then); }
        if (!free && !quiet && !House.On) say("The health check is done. See Home."); else if (House.On && !quiet && then == "") say(title.Text + ".");
        if (!quiet && then != "Here") Told("The health check is done", title.Text + ".", "Home", began);
        if (after != null && free) after();
    }

    // ---- the page with the moving picture

    class Step { public double Percent; public string Key, Text, Value; public int Level; } // Value: null when the look at this part starts
    readonly Dictionary<string, Button> results = new Dictionary<string, Button>();

    void SetUpCheck()
    {
        var grid = Get<System.Windows.Controls.Primitives.UniformGrid>("CheckRows");
        foreach (var x in new[] { new[] { "Slow", "\uEC4A", "Speed" }, new[] { "Storage", "\uEDA2", "Storage" }, new[] { "Start", "\uE7E8", "Startup" }, new[] { "Fan", "\uECAD", "Heat" }, ThisPc.Desktop ? new[] { "Battery", "\uE945", "Power" } : new[] { "Battery", "\uE83F", "Battery" }, new[] { "Junk", "\uEA99", "Temporary files" } })
        {
            string key = x[0]; var d = new DockPanel(); var mark = new TextBlock { FontFamily = (FontFamily)win.FindResource("Symbols"), FontSize = 16, VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(mark, Dock.Right); d.Children.Add(mark);
            d.Children.Add(new TextBlock { Text = x[1], Style = (Style)win.FindResource("RowIcon"), FontSize = 20, Width = 32 }); d.Children.Add(new TextBlock { Text = x[2], FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            var b = new Button { Name = "Result" + key, Content = d, Style = (Style)win.FindResource("Tile"), MinHeight = 44, Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(0, 0, 12, 8) }; AutomationProperties.SetName(b, x[2]);
            b.Click += delegate { Picture(false); if (key == "Storage" || key == "Junk") GoStorage(); else if (key == "Start") go("Start"); else Show(key); };
            results[key] = b; grid.Children.Add(b);
        }
        Get<Button>("CheckStop").Click += delegate { if (busy) { cancel = true; checkNote.Text = "Stopping…"; } else Picture(false); };
    }

    void Tell(string key, string value, int level)
    {
        var d = (DockPanel)results[key].Content; var mark = (TextBlock)d.Children[0]; mark.Text = Colours.Sign(level); Colours.Paint(mark, Colours.Of(level)); AutomationProperties.SetHelpText(results[key], value);
    }

    void Picture(bool on)
    {
        if (House.On) { Checking = on; if (on) { open = ""; page.Visibility = Visibility.Collapsed; main.Visibility = Visibility.Visible; } Changed(); return; }
        Checking = on; if (on) { foreach (var r in results) { Tell(r.Key, "", 0); ((TextBlock)((DockPanel)r.Value.Content).Children[0]).Text = ""; r.Value.IsEnabled = false; } homeBar.Value = 0; homeBar.Visibility = Visibility.Visible; checkTitle.Text = "Checking the device…"; checkNote.Text = ""; Get<Button>("CheckStop").Content = "Cancel"; scene.Begin(); }
        bool home = Get<RadioButton>("TabHome").IsChecked == true; Get<Grid>("Check").Visibility = home && on ? Visibility.Visible : Visibility.Collapsed; Get<ScrollViewer>("Home").Visibility = home && !on ? Visibility.Visible : Visibility.Collapsed;
        if (home) { if (on) Motion.Enter(Get<Grid>("Check")); else { say(""); Motion.Enter(Get<ScrollViewer>("Home")); } }
        if (on) { open = ""; page.Visibility = Visibility.Collapsed; main.Visibility = Visibility.Visible; Get<Button>("CheckStop").Focus(); }
    }

    // A notification, but only after a longer task and when another window is in front.
    void Told(string head, string text, string page, DateTime began) { if (TellDone != null && (DateTime.Now - began).TotalSeconds > 4) TellDone(head, text, page); }
    public Action<string, string, string> TellDone;
    // Says when it starts with a part and what it found there. "calm" gives each part at least half a second, so the picture can be followed.
    static Scan Look(List<AppItem> apps, bool calm, Action<Step> tell)
    {
        var s = new Scan(); double done = 0; var clock = new Stopwatch();
        Action<string, string> start = delegate(string key, string text) { clock.Restart(); tell(new Step { Percent = done, Key = key, Text = text }); };
        Action<string, double, string, int> found = delegate(string key, double percent, string value, int level) {
            if (calm && clock.ElapsedMilliseconds < 650) System.Threading.Thread.Sleep((int)(650 - clock.ElapsedMilliseconds));
            done = percent; tell(new Step { Percent = percent, Key = key, Text = "", Value = value, Level = level }); };

        start("Slow", "RAM, processor and open apps");
        Probe.Read(); System.Threading.Thread.Sleep(1200); s.Snap = Probe.Read(); // processor use needs two readings
        AppIcons.Fill(s.Snap.Apps, apps);
#if TEST
        if (File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "full.txt"))) { double part; s.Snap.UsedGb = (double.TryParse(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "full.txt")).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out part) ? part : 0.92) * s.Snap.TotalGb; } // how a full PC looks
#endif
        s.RamPct = 100 * s.Snap.UsedGb / s.Snap.TotalGb; s.Days = (int)(GetTickCount64() / 86400000);
        foreach (var w in AppWindows.Visible()) if (w.Value.Any(IsHungAppWindow)) { var a = s.Snap.Apps.FirstOrDefault(x => x.Pids.Contains(w.Key)); if (a != null) s.Stuck.Add(a); }
        found("Slow", 25, "RAM " + s.RamPct.ToString("0") + "%", s.RamLevel);

        start("Storage", "free space");
        var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
        s.FreeGb = d.AvailableFreeSpace / 1073741824.0; s.FreePct = 100.0 * d.AvailableFreeSpace / d.TotalSize;
        found("Storage", 35, s.FreeGb.ToString("0") + " GB free", s.FreeLevel);

        start("Start", "apps that start with Windows"); s.StartOn = Probe.Startup(apps).Count(a => a.On);
        found("Start", 50, s.StartOn + " on", 0);

        start("Fan", "slowdowns from heat"); s.Slowdowns = Probe.Slowdowns();
        found("Fan", 65, s.Slowdowns > 0 ? "It slowed down" : "Normal", s.Slowdowns > 0 ? 1 : 0);

        start("Battery", ThisPc.Desktop ? "the power mode" : "the battery and power mode"); s.Mode = Probe.PowerMode(); s.Battery = ThisPc.Desktop ? null : global::Battery.Read();
        found("Battery", 80, ThisPc.Desktop ? Power(s.Mode) : s.Health < 0 ? "No details" : s.Health.ToString("0") + "% health", s.BatteryLevel);

        start("Junk", "temporary files and caches"); s.Junk = Cleaner.Scan();
        found("Junk", 100, s.JunkBytes > 0 ? Folders.Text(s.JunkBytes) : "Clean", s.JunkBytes > 1073741824 ? 1 : 0);
        return s;
    }

    // The power mode in one or two words, for a PC without a battery.
    static string Power(string mode) { return mode == "Best power efficiency" ? "Quiet mode" : mode.EndsWith("performance") ? "Fast" : mode == "" ? "Normal" : mode; }

    void Summary()
    {
        var s = last;
        bool lot = s.JunkBytes > 1073741824; int slow = SlowList().Max(f => f.Level), full = Math.Max(s.FreeLevel, lot ? 1 : 0), hot = FanList().Max(f => f.Level), weak = s.BatteryLevel;
        int n = new[] { slow, full, hot, weak }.Count(x => x > 0), worst = new[] { slow, full, hot, weak }.Max();
        Get<TextBlock>("HomeIcon").Text = Colours.Sign(worst); Colours.Paint(Get<TextBlock>("HomeIcon"), Colours.Of(worst)); Get<System.Windows.Shapes.Path>("HomeRing").SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, Colours.Of(worst));
        title.Text = n == 0 ? "The device looks fine" : n == 1 ? "One thing needs a look" : n + " things need a look";
        needs = n; scanned = DateTime.Now.ToString("HH:mm"); note.Text = "Checked at " + scanned; Prefs.Set("checked", DateTime.Now.ToString("s") + "|" + title.Text);
        Card("Slow", slow, slow > 0 ? "Needs a look" : "Normal, RAM " + s.RamPct.ToString("0") + "%");
        Final("Slow", slow, slow > 0 ? "Needs a look" : "RAM " + s.RamPct.ToString("0") + "%"); Final("Fan", hot, s.Slowdowns > 0 ? "It slowed down" : hot > 0 ? "Busy app" : "Normal"); Final("Junk", lot ? 1 : 0, s.JunkBytes > 0 ? Folders.Text(s.JunkBytes) : "Clean");
        Card("Storage", full, s.FreePct < 15 ? "Low, " + s.FreeGb.ToString("0") + " GB free" : lot ? "Can clean " + Folders.Text(s.JunkBytes) : "Plenty, " + s.FreeGb.ToString("0") + " GB free");
        Card("Fan", hot, hot > 0 ? "Needs a look" : "Normal");
        Card("Battery", weak, ThisPc.Desktop ? Power(s.Mode) : s.Health < 0 ? "No details" : (weak > 0 ? "Low, " : s.Health >= 80 ? "Good, " : "Normal, ") + s.Health.ToString("0") + "% health");

        lines["Junk"].Text = s.JunkBytes > 0 ? Folders.Text(s.JunkBytes) : "Clean";
        lines["Start"].Text = s.StartOn + " on";
        States(); Now();
    }

    public void Theme() { if (!House.On) scene.Theme(); }

    void Final(string key, int level, string value) { Parts[key] = new PartSeen { Value = value, Level = level }; if (!House.On) scene.Found(key, value, level); Tell(key, value, level); }

    // A problem tile after a scan: the colour and the sign both say how it stands.
    void Card(string name, int level, string line)
    {
        var t = lines[name]; t.Inlines.Clear(); t.Inlines.Add(new System.Windows.Documents.Run(Colours.Sign(level)) { FontFamily = (FontFamily)win.FindResource("Symbols") }); t.Inlines.Add(new System.Windows.Documents.Run("  " + line));
        Colours.Paint(t, Colours.Of(level)); AutomationProperties.SetName(t, line); AutomationProperties.SetHelpText(tiles[name], line); tiles[name].SetResourceReference(Control.BorderBrushProperty, level == 0 ? "Rule" : Colours.Of(level));
    }
    // ---- what each button shows

    List<AppUse> Busy(double atLeast) { return last.Snap.Apps.Where(a => a.Cpu >= atLeast && a.Name != "Broom").OrderByDescending(a => a.Cpu).Take(3).ToList(); }

    Finding Closer(AppUse a, string use, bool bad)
    {
        bool can = a.Lock == ""; Action gone = delegate { if (last != null) { last.Snap.Apps.Remove(a); if (open != "") Show(open); } };
        return new Finding { App = a.Name, Icon = a.Icon, Title = a.Name + ": " + use, Bad = bad, Fact = !can, Note = !can ? (a.Lock == "Desktop look" ? "Part of how the desktop looks." : "Needed, so leave it running.") : a.HasWindow ? "Close it if you're not using it." : "Runs in the background. End it if you don't need it.", Button = !can ? "" : a.HasWindow ? "Close" : "End", Go = delegate { if (!a.HasWindow) { health.AskEnd(a, false, gone); return; } health.Confirm(a, delegate { if (last != null && open != "" && !a.Pids.Any(p => AppWindows.Visible().ContainsKey(p))) gone(); }); } };
    }

    Finding Link(string symbol, string t, string n, string button, string page, bool bad) { return new Finding { Symbol = symbol, Title = t, Note = n, Button = button, Bad = bad, Go = delegate { Open(page); } }; }

    List<Finding> SlowList()
    {
        var s = last; var l = new List<Finding>();
        foreach (var x in s.Stuck) { var a = x; bool can = a.Lock == ""; l.Add(new Finding { App = a.Name, Icon = a.Icon, Title = a.Name + " isn't responding", Note = "Wait a minute first. If you end it, unsaved work is lost.", Button = can ? "End" : "Open Task Manager", Bad = true, Serious = true, Go = delegate { if (can) health.AskEnd(a, true, delegate { if (last == null) return; last.Stuck.Remove(a); last.Snap.Apps.Remove(a); if (open != "") Show(open); }); else Open("taskmgr.exe"); } }); }
        bool full = s.RamPct >= 85;
        l.Add(new Finding { Symbol = "\uE950", Title = full ? "RAM is nearly full (" + s.RamPct.ToString("0") + "%)" : "RAM is fine (" + s.RamPct.ToString("0") + "% used)", Note = s.Snap.UsedGb.ToString("0.0") + " of " + s.Snap.TotalGb.ToString("0.0") + " GB is in use. RAM holds what's open right now. " + (full ? "When it's this full, apps get slow. Close a big one below." : "Up to about 85% is normal. Above that, apps can get slow."), Bad = full, Serious = s.RamPct >= 95, Fact = true });
        if (s.RamPct >= 70) foreach (var a in s.Snap.Apps.Where(x => x.Lock == "" && x.Name != "Broom").Take(3)) l.Add(Closer(a, Folders.Text(a.Memory) + " of RAM", false));
        foreach (var a in Busy(25)) l.Add(Closer(a, a.Cpu.ToString("0") + "% of the processor", true));
        double cpu = Math.Max(0, s.Snap.Cpu);
        if (cpu >= 85) l.Add(new Finding { Symbol = "\uE9D9", Title = "The processor is very busy (" + cpu.ToString("0") + "%)", Note = "Everything waits its turn now. Give it a few minutes, then check again.", Bad = true });
        else if (Busy(25).Count == 0) l.Add(new Finding { Symbol = "\uE9D9", Title = "The processor is fine (" + cpu.ToString("0") + "% busy)", Note = "No app is holding it up. Short jumps are normal, such as when an app opens.", Fact = true });
        if (s.Days >= 7) l.Add(new Finding { Symbol = "\uE72C", Title = "It hasn't been restarted for " + s.Days + " days", Note = "A restart clears out what piled up. Choose Restart, not Shut down.", Bad = true });
        if (s.FreePct < 15) l.Add(new Finding { Symbol = "\uEDA2", Title = s.FreeLevel == 2 ? "Storage is nearly full" : "Storage is getting full", Note = "Windows needs some free space", Button = "Clean up", Bad = true, Serious = s.FreeLevel == 2, Go = GoStorage });
        if (s.Mode == "Best power efficiency") l.Add(Link("\uE945", "Power mode saves energy", ThisPc.Desktop ? "Quieter, but apps run a bit slower. Choose Balanced for more speed." : "Quieter and longer battery, but apps run a bit slower. Choose Balanced for more speed.", "Change", "ms-settings:powersleep", false));
        l.Add(new Finding { Symbol = "\uE768", Title = Count(s.StartOn, "app starts", "apps start") + " with Windows", Note = "They open by themselves and use some RAM all day. Turn off what you don't need right away.", Button = "Change", Go = delegate { go("Start"); } });
        return l.OrderByDescending(f => f.Level).ToList();
    }

    List<Finding> FanList()
    {
        var s = last; var l = new List<Finding>();
        if (s.Slowdowns > 0) l.Add(Link("\uECAD", "It slowed itself down in " + s.Slowdowns + (s.Slowdowns == 1 ? " hour" : " hours") + " of the last 14 days", ThisPc.HeatTip(), "", "", true));
        foreach (var a in Busy(15)) l.Add(Closer(a, a.Cpu.ToString("0") + "% of the processor", true));
        if (l.Count == 0) l.Add(new Finding { Symbol = "\uE73E", Title = "Nothing is heating it up right now", Note = "The processor is " + Math.Max(0, s.Snap.Cpu).ToString("0") + "% busy. The fan gets louder when it works hard, such as in video calls, games and updates. That's normal.", Fact = true });
        if (s.Slowdowns == 0) l.Add(new Finding { Symbol = "\uECAD", Title = "No slowdowns from heat found", Note = "A device that gets too hot slows itself down to cool off. Windows noted none in the last 14 days.", Fact = true });
        l.Add(PowerRow("Less heat and noise, but apps run a bit slower."));
        l.Add(new Finding { Title = "Give it air", Note = ThisPc.AirTip() });
        return l.OrderByDescending(f => f.Level).ToList();
    }

    List<Finding> BatteryList()
    {
        var s = last; var l = new List<Finding>();
        if (ThisPc.Desktop)
        {
            l.Add(new Finding { Symbol = "\uE945", Title = "This device has no battery", Note = "It runs on power from the wall, so there is no battery to check. Save your work often, because it's gone if the power goes out.", Fact = true });
            l.Add(PowerRow("Less heat and noise, but apps run a bit slower."));
            l.Add(Link("\uE7E8", "Screen and sleep", "Choose when the screen turns off and when the device goes to sleep. That saves the most power.", "Open", "ms-settings:powersleep", false));
            return l;
        }
        if (s.Health >= 0) l.Add(new Finding { Symbol = "\uE95E", Title = "The battery holds " + s.Health.ToString("0") + "% of what it did when new", Note = (s.Health >= 80 ? "Normal. " : "") + Battery.Explain(s.Battery, s.Health), Bad = s.Health < 60, Serious = s.BatteryLevel == 2, Fact = true });
        foreach (var a in Busy(5)) l.Add(Closer(a, a.Cpu.ToString("0") + "% of the processor", a.Cpu >= 25));
        l.Add(PowerRow("The battery lasts longer, but apps run a bit slower."));
        l.Add(Link("\uE706", "Screen brightness", "The screen uses a lot of power. A little darker makes the battery last longer.", "Open", "ms-settings:display", false));
        l.Add(Link("\uE83F", "Battery saver and use per app", "Windows shows which apps used the most, and can save power when the battery is low.", "Open", "ms-settings:batterysaver", false));
        return l.OrderByDescending(f => f.Level).ToList();
    }

    Finding PowerRow(string why)
    {
        bool quiet = IsQuiet;
        return new Finding { Symbol = "\uE708", Title = quiet ? "Quiet mode is on" : "Quiet mode", Note = quiet ? "The device uses less power, so it stays cooler" + (ThisPc.Desktop ? "" : " and lasts longer") + ", but apps run a bit slower." : why, Button = quiet ? "Back to Balanced" : "Turn on", Go = delegate {
            SetQuiet(!quiet); Show(open);
        } };
    }
    void Open(string what) { if (what == "") return; try { Process.Start(new ProcessStartInfo(what) { UseShellExecute = true }); } catch { say("Windows didn't open it."); } }

    void Show(string name)
    {
        open = name; Get<ScrollViewer>("Home").ScrollToTop(); main.Visibility = Visibility.Collapsed; page.Visibility = Visibility.Visible; tipRows.Children.Clear();
        var list = name == "Slow" ? SlowList() : name == "Fan" ? FanList() : BatteryList(); int bad = list.Count(f => f.Bad);
        tipTitle.Text = name == "Slow" ? "Speed" : name == "Fan" ? "Heat or a loud fan" : ThisPc.Desktop ? "Power" : "Battery"; tipNote.Text = (bad == 0 && name == "Battery" && ThisPc.Desktop ? "Power mode: " + Power(last.Mode) + "." : bad == 0 ? "Looks normal." : bad == 1 ? "One thing needs a look. It comes first." : bad + " things need a look. They come first.") + " Checked at " + scanned + ".";
        foreach (bool fact in new[] { true, false })
        {
            var part = list.Where(f => (f.Fact || f.Bad) == fact).ToList(); if (part.Count == 0) continue;
            tipRows.Children.Add(Heading(fact ? "What Broom found" : "What you can do", tipRows.Children.Count == 0 ? 4 : 18)); foreach (var f in part) tipRows.Children.Add(Row(f));
        }
        if (House.On) { go("Health"); Changed(); } if (!page.IsKeyboardFocusWithin) Get<Button>("TipBack").Focus();
    }

    // The Storage tab. It works without a scan: only the part about leftovers needs one.
    void Storage()
    {
        clean = "Storage"; listed = null; pageNumber++; found = new List<Choice>(); picks.Clear(); Bar(here); Get<ScrollViewer>("Storage").ScrollToTop(); rows.Children.Clear(); Get<Button>("PageBack").Visibility = Visibility.Collapsed;
        pageTitle.Text = "Storage"; pageNote.Text = "How full it is, and what can go"; if (House.On) { pageTitle.Text = "Old files"; pageNote.Text = "What apps and Windows leave behind"; ShowStorage(); } else ClassicStorage(); Changed();
    }
    UIElement Row(Finding f)
    {
        var d = new DockPanel(); Button end = null;
        if (f.Button != "")
        {
            var b = new Button { Content = f.Button, Style = (Style)win.FindResource("Small"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
            AutomationProperties.SetName(b, f.Button + ": " + f.Title); var go = f.Go; b.Click += delegate { go(); };
            DockPanel.SetDock(b, Dock.Right); d.Children.Add(b); end = b;
        }
        var pic = AppIcons.Tile(win, f.Icon, f.App, f.App == "" ? f.Symbol : "", 34); d.Children.Add(pic);
        var words = Words(f.Title, f.Note, false); d.Children.Add(words); var card = Card(d); if (!f.Fact && !f.Bad) { if (f.Whole && end != null) global::Whole.Row(card, end); return card; }
        Colours.Result(card, (TextBlock)words.Children[0], f.App == "" && f.Icon == null ? (TextBlock)((Grid)pic).Children[0] : null, f.Level); return card;
    }

    Border Card(UIElement inside) { return new Border { Style = (Style)win.FindResource("Card"), Child = inside }; }

    StackPanel Words(string head, string body, bool bad)
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(Colours.Paint(new TextBlock { Text = head, FontWeight = FontWeights.SemiBold, FontSize = 14, TextWrapping = TextWrapping.Wrap }, bad ? "Care" : "Cream"));
        if (body != "") sp.Children.Add(new TextBlock { Text = body, Style = (Style)win.FindResource("Note"), Margin = new Thickness(0, 2, 0, 0) });
        return sp;
    }

    // ---- storage

    UIElement Tick(List<CheckBox> boxes, Junk tag, ImageSource icon, string symbol, string name, long bytes, string text, string blocked, bool ticked, RoutedEventHandler changed)
    {
        var inside = new DockPanel(); inside.Children.Add(AppIcons.Tile(win, icon, name, symbol, 34));
        inside.Children.Add(Words(name + ", " + Folders.Text(bytes), blocked != "" ? blocked + " " + text : text, false));
        var c = new CheckBox { Tag = tag, IsChecked = ticked && blocked == "", IsEnabled = blocked == "", Content = inside, Opacity = blocked == "" ? 1 : 0.6 };
        AutomationProperties.SetName(c, name); c.Checked += delegate { chosen.Add(name); }; c.Unchecked += delegate { chosen.Remove(name); }; c.Checked += changed; c.Unchecked += changed; boxes.Add(c);
        var d = new DockPanel(); d.Children.Add(SeeFiles(tag)); d.Children.Add(c); return Card(d);
    }

    Button Big(string text) { return new Button { Content = text, Style = (Style)win.FindResource("Primary"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 16, 0, 12) }; }

    void ShowStorage() // the panel of the Storage room in House. Classic has its own page, see Classic.cs
    {
        var boxes = new List<CheckBox>(); var clean = Big("Clean ticked"); var easy = new Button { Style = (Style)win.FindResource("Small"), Margin = new Thickness(0, 0, 10, 0) }; Func<List<CheckBox>> safe = delegate { return boxes.Where(b => b.IsEnabled && ((Junk)b.Tag).Safe).ToList(); };
        RoutedEventHandler count = delegate {
            long sum = boxes.Where(b => b.IsChecked == true).Sum(b => ((Junk)b.Tag).Bytes);
            clean.IsEnabled = sum > 0; clean.Content = sum > 0 ? "Clean " + Folders.Text(sum) + "…" : "Clean ticked";
            var s = safe(); easy.Visibility = s.Count > 1 ? Visibility.Visible : Visibility.Collapsed; easy.Content = s.All(b => b.IsChecked == true) ? "Untick" : "Tick the safe ones";
        };
        var disk = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)); double left = 100.0 * disk.AvailableFreeSpace / disk.TotalSize; bool low = left < 15;
        if (low) rows.Children.Add(Row(new Finding { Symbol = "\uE7BA", Title = "Storage is " + (left < 5 ? "nearly" : "getting") + " full (" + left.ToString("0") + "% free)", Bad = true, Serious = left < 5, Fact = true,
            Note = Folders.Text(disk.AvailableFreeSpace) + " of " + Folders.Text(disk.TotalSize) + " is free. " + "Windows can get slow and updates may fail. Clean up below, then look at your big files." }));
        var head = new DockPanel { Margin = new Thickness(0, 14, 12, 10) }; var scan = new Button { Content = last == null ? "Scan" : "Scan again", Style = (Style)win.FindResource(last == null ? "Primary" : "Small"), FontSize = 14 }; AutomationProperties.SetName(scan, "Scan for temporary files"); scan.Click += delegate { AskScan("Storage"); };
        easy.Visibility = Visibility.Collapsed; easy.Click += delegate { var s = safe(); bool on = !s.All(b => b.IsChecked == true); foreach (var b in s) b.IsChecked = on; };
        DockPanel.SetDock(scan, Dock.Right); head.Children.Add(scan); DockPanel.SetDock(easy, Dock.Right); head.Children.Add(easy); head.Children.Add(Words("Left behind by apps and Windows", last == null ? "Scan to see how much" : "Scanned at " + scanned, false)); ((TextBlock)((StackPanel)head.Children[2]).Children[0]).Style = (Style)win.FindResource("CardTitle"); rows.Children.Add(head);
        if (last != null) foreach (var j in last.Junk) Cleaner.Recheck(j); if (last != null) foreach (var j in last.Junk) rows.Children.Add(Tick(boxes, j, Browser(j.Name), j.Bin ? "\uE74D" : j.Days > 0 ? "\uE7C3" : "\uE9D9", j.Name, j.Bytes, j.Note, j.Blocked, chosen.Contains(j.Name), count));
        if (last == null) { } else if (boxes.Count == 0) rows.Children.Add(Card(Words("Nothing to clean", "Nothing old to clean", false)));
        else { rows.Children.Add(clean); count(null, null); }
        clean.Click += delegate { Confirm(boxes.Where(b => b.IsChecked == true).Select(b => (Junk)b.Tag).ToList()); };

        rows.Children.Add(Heading("More", 24)); rows.Children.Add(Row(new Finding { Symbol = "\uEB05", Title = "What fills this device", Note = "All in one picture", Button = "Look", Whole = true, Go = AskUse })); // every tool is a box in the picture
        browsers = Heading("Browsers and more", 24); rows.Children.Add(browsers);
        foreach (var x in new[] { new[] { "Chrome", "chrome.exe" }, new[] { "Edge", "msedge.exe" }, new[] { "Brave", "brave.exe" } })
        {
            string browser = x[0], program = x[1];
            if (ProgramPath(program) == "") continue;
            rows.Children.Add(Row(new Finding { App = browser, Icon = Browser(browser), Title = browser + " history and cookies", Note = "You choose in " + browser + " itself", Button = "Open " + browser, Whole = true, Go = delegate { AskBrowser(browser, program); } }));
        }
        rows.Children.Add(Row(new Finding { Symbol = "\uE71D", Title = "See the biggest apps", Note = "", Button = "Open", Whole = true, Go = biggest }));
        rows.Children.Add(Row(Link("\uE770", "Windows' own cleanup", "", "Open", "ms-settings:storagerecommendations", false)));

        var auto = new CheckBox { IsChecked = AutoOn(), Content = Words("Weekly reminder", "Offers to clean when you open Broom", false) };
        AutomationProperties.SetName(auto, "Weekly reminder");
        auto.Checked += delegate { SaveAuto(true, LastClean()); States(); }; auto.Unchecked += delegate { SaveAuto(false, LastClean()); States(); };
        rows.Children.Add(Card(auto));
    }

    void AskBrowser(string browser, string program)
    {
        ask("Open " + browser + "?", "In " + browser + ", press Ctrl + Shift + Delete. Its own page opens, and you tick what should go.\n\nDeleting history: the address bar forgets those sites.\n\nDeleting cookies: you're signed out of websites.\n\nDeleting passwords: you may lose access to an account if you don't have its password somewhere else.\n\nIf " + browser + " syncs with an account, this can also delete them on your other devices.", "Open " + browser, delegate { Open(program); });
    }

    // The notice before every cleaning: what goes, and what changes because of it.
    void Confirm(List<Junk> picked)
    {
        foreach (var j in picked) Cleaner.Recheck(j);
        var shut = picked.FirstOrDefault(j => j.Blocked != ""); if (shut != null) { say(shut.Blocked + " Then try again."); return; }
        if (picked.Count == 0) { say("There is nothing to clean right now."); return; }
        ask("Clean " + Folders.Text(picked.Sum(j => j.Bytes)) + "?", string.Join("\n\n", picked.Select(j => j.Name + " (" + Folders.Text(j.Bytes) + ")\n" + j.Effect))
            + "\n\nThis can't be restored. Documents, photos, history and passwords are not touched.", picked.Any(j => j.Bin) ? "Empty and clean" : "Clean", delegate { Clean(picked); });
        FilesInNotice(picked);
    }

    async void Clean(List<Junk> picked)
    {
        if (busy) return;
        string done; var began = DateTime.Now; Cleaned = -1; Cleaning = picked; var tell = Working("Cleaning…");
        try { long got = await Task.Run(() => { var w = Stopwatch.StartNew(); long n = Cleaner.Clean(picked, tell); if (House.On && Motion.On && w.ElapsedMilliseconds < 1800) System.Threading.Thread.Sleep((int)(1800 - w.ElapsedMilliseconds)); return n; }); Cleaned = got; // in House long enough to see the cat sweep
            SaveAuto(AutoOn(), DateTime.Now); done = "Cleaned " + Folders.Text(got) + ". Files that are in use, or that Windows keeps closed, were left alone."; }
        catch (Exception e) { done = "Cleaning stopped. Windows said: " + e.Message; }
        if (last != null) foreach (var j in picked) last.Junk.Remove(j); Cleaning = null; chosen.Clear(); Finished(); say(done); Told("Cleaning is done", done, "Storage", began); Start("", null, true);
    }

    Action<double> Working(string line)
    {
        busy = true; rows.IsEnabled = false; pageBar.Value = 0; pageBar.Visibility = Visibility.Visible; pageNote.Text = line + " 0%"; Running(line); int shown = 0;
        var p = new Progress<int>(x => { if (busy) { Percent = x; pageBar.Value = x; pageNote.Text = line + " " + x + "%"; Running(line + " " + x + "%"); } }) as IProgress<int>;
        return delegate(double x) { int now = (int)x; if (now != shown) { shown = now; p.Report(now); } }; // not for every single file
    }

    void Finished() { busy = false; Running(""); rows.IsEnabled = true; pageBar.Visibility = Visibility.Collapsed; }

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

    // "clean.txt" holds: reminder on or off, then when the last cleaning was.
    static string[] AutoNote() { string[] p = string.Join("", Notes.Read("clean.txt")).Split(' '); return p.Length == 2 ? p : new[] { "off", "" }; }
    public static bool AutoOn() { return AutoNote()[0] == "on"; }
    static DateTime LastClean() { DateTime d; return DateTime.TryParseExact(AutoNote()[1], "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : DateTime.MinValue; }
    static void SaveAuto(bool on, DateTime when) { Notes.Write("clean.txt", new[] { (on ? "on " : "off ") + when.ToString("s", CultureInfo.InvariantCulture) }, false); }
}