// Broom: a small, friendly app remover. Runs without administrator rights.
// It starts each app's own uninstaller, then offers leftover folders for the Recycle Bin.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly: AssemblyTitle("Broom")]
[assembly: AssemblyProduct("Broom")]
[assembly: AssemblyVersion("1.1.0.0")]

public class AppItem
{
    public string Name { get; set; }
    public string Publisher = "";
    public string Command = "";
    public string Location = "";
    public string IconPath = "";
    public string KeyPath = "";
    public RegistryHive Hive;
    public RegistryView View;
    public string Package = "";
    public long SizeKb;
    public bool Locked { get; set; }

    public string Why { get; set; }
    public ImageSource Icon { get; set; }
    public bool IsStore { get { return Package != ""; } }
    public string Letter { get { return Name.Substring(0, 1).ToUpperInvariant(); } }
    public string RemoveLabel { get { return "Remove " + Name; } }
    public Visibility LetterVisibility { get { return Icon == null ? Visibility.Visible : Visibility.Collapsed; } }


    public string Detail
    {
        get
        {
            var parts = new List<string>();
            if (Publisher != "") parts.Add(Publisher);
            if (SizeKb > 0) parts.Add(SizeKb >= 1048576 ? (SizeKb / 1048576.0).ToString("0.0") + " GB" : Math.Max(1, SizeKb / 1024) + " MB");
            if (IsStore) parts.Add("Store app");
            return string.Join("  ·  ", parts.ToArray());
        }
    }
}

public static class Catalog
{
    // Microsoft apps that are optional extras. Every other Microsoft app stays locked.
    static readonly string[] OptionalMicrosoft = {
        "Microsoft.Whiteboard", "Microsoft.MicrosoftJournal", "Microsoft.MicrosoftStickyNotes", "Microsoft.BingWeather",
        "Microsoft.BingNews", "Microsoft.Todos", "Microsoft.GetHelp", "MicrosoftCorporationII.QuickAssist",
        "Microsoft.WindowsSoundRecorder", "Microsoft.MicrosoftOfficeHub", "Microsoft.XboxGamingOverlay", "Microsoft.YourPhone",
        "Microsoft.OutlookForWindows", "MSTeams", "Microsoft.ZuneMusic", "Microsoft.CommandPalette", "Clipchamp.Clipchamp" };

    static bool Has(string text, string pattern) { return Regex.IsMatch(text ?? "", pattern, RegexOptions.IgnoreCase); }

    public static string LockReason(string name, string publisher, string package)
    {
        string all = name + " | " + publisher + " | " + package;
        if (Has(all, @"bitdefender|defender|windows security")) return "Protects the laptop";
        if (Has(all, @"\bHP\b|\bHP |HP Inc|Hewlett|AD2F1837")) return "Made for this laptop";
        if (Has(all, @"\bintel\b|AppUp\.|realtek|\bDTS|synaptics|\belan\b|wacom|goodix|driver|chipset|firmware|nvidia|\bAMD\b|dolby")) return "Sound, screen or driver";
        if (Has(name, @"^(google )?chrome\b|google drive|^zoom\b|^canva\b|^claude\b|onedrive|microsoft (office|365)")) return "Used every day";
        if (Has(name, @"\.NET|visual c\+\+|webview|runtime|redistributable")) return "Other apps need it";
        bool ms = Has(publisher, @"^microsoft") || Has(package, @"^(microsoft|windows|MSTeams)");
        if (ms && !Has(name, @"^powertoys") && !OptionalMicrosoft.Contains(package)) return "Part of Windows";
        return "";
    }

    public static List<AppItem> Desktop()
    {
        var list = new List<AppItem>();
        ReadHive(list, RegistryHive.LocalMachine, RegistryView.Registry64);
        ReadHive(list, RegistryHive.LocalMachine, RegistryView.Registry32);
        ReadHive(list, RegistryHive.CurrentUser, RegistryView.Default);
        return list;
    }

    const string Root = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    static void ReadHive(List<AppItem> list, RegistryHive hive, RegistryView view)
    {
        using (var b = RegistryKey.OpenBaseKey(hive, view))
        using (var root = b.OpenSubKey(Root))
        {
            if (root == null) return;
            foreach (string sub in root.GetSubKeyNames())
            using (var k = root.OpenSubKey(sub))
            {
                if (k == null) continue;
                string name = Text(k, "DisplayName");
                string cmd = Text(k, "UninstallString");
                if (name == "" || cmd == "" || Text(k, "ParentKeyName") != "" || Text(k, "SystemComponent") == "1") continue;
                if (list.Any(a => a.Name == name && a.Command == cmd)) continue;
                long size; long.TryParse(Text(k, "EstimatedSize"), out size);
                var item = new AppItem {
                    Name = name, Publisher = Text(k, "Publisher"), Command = cmd, Location = Text(k, "InstallLocation").Trim('"'),
                    IconPath = Text(k, "DisplayIcon"), KeyPath = Root + "\\" + sub, Hive = hive, View = view, SizeKb = size };
                item.Why = LockReason(item.Name, item.Publisher, "");
                item.Locked = item.Why != "";
                item.Icon = Icons.FromDisplayIcon(item.IconPath);
                list.Add(item);
            }
        }
    }

    static string Text(RegistryKey k, string v) { object o = k.GetValue(v); return o == null ? "" : o.ToString().Trim(); }

    public static bool StillInstalled(AppItem a)
    {
        using (var b = RegistryKey.OpenBaseKey(a.Hive, a.View))
        using (var k = b.OpenSubKey(a.KeyPath)) return k != null && Text(k, "DisplayName") != "";
    }

    public static List<AppItem> Store()
    {
        const string script =
            "$ErrorActionPreference='SilentlyContinue';[Console]::OutputEncoding=[Text.Encoding]::UTF8;$n=@{};" +
            "Get-StartApps|?{$_.AppID -match '!'}|%{$f=($_.AppID -split '!')[0];if(-not $n[$f]){$n[$f]=$_.Name}};" +
            "Get-AppxPackage|?{-not $_.IsFramework -and -not $_.NonRemovable -and $n[$_.PackageFamilyName]}|%{" +
            "$l=[string]([xml](Get-Content -LiteralPath (Join-Path $_.InstallLocation 'AppxManifest.xml') -Raw)).Package.Properties.Logo;" +
            "'{0}|{1}|{2}|{3}|{4}' -f $n[$_.PackageFamilyName],$_.Name,$_.PackageFullName,$_.InstallLocation,$l}";
        var list = new List<AppItem>();
        string output; RunPowerShell(script, out output);
        foreach (string line in output.Split('\n'))
        {
            string[] p = line.Trim().Split('|');
            if (p.Length != 5) continue;
            var item = new AppItem { Name = p[0], Package = p[2], Location = p[3] };
            item.Why = LockReason(p[0], "", p[1]);
            item.Locked = item.Why != "";
            item.Icon = Icons.FromStoreLogo(p[3], p[4]);
            list.Add(item);
        }
        return list;
    }

    public static int RunPowerShell(string script, out string output)
    {
        var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
            "-NoProfile -NonInteractive -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(script))) {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
        using (var p = Process.Start(info)) { output = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return p.ExitCode; }
    }

    // Turns the registered uninstall command into a program and its arguments. Returns false when unsure.
    public static bool Split(string command, out string file, out string args)
    {
        file = ""; args = "";
        string c = Environment.ExpandEnvironmentVariables(command.Trim());
        var msi = Regex.Match(c, @"^""?([a-z]:\\[^""]*\\)?msiexec(\.exe)?""?\s+.*?(\{[0-9a-f\-]{36}\})", RegexOptions.IgnoreCase);
        if (msi.Success)
        {
            file = Path.Combine(Environment.SystemDirectory, "msiexec.exe"); args = "/X" + msi.Groups[3].Value;
            return true;
        }
        var quoted = Regex.Match(c, @"^""([^""]+)""\s*(.*)$");
        if (quoted.Success) { file = quoted.Groups[1].Value; args = quoted.Groups[2].Value; }
        else
        {
            foreach (Match m in Regex.Matches(c, @"\.exe(?=\s|$)", RegexOptions.IgnoreCase))
            {
                string f = c.Substring(0, m.Index + 4);
                if (File.Exists(f)) { file = f; args = c.Substring(m.Index + 4).Trim(); break; }
            }
        }
        return file != "" && Path.IsPathRooted(file) && File.Exists(file);
    }
}

public static class Leftovers
{
    static readonly string[] Shared = {
        "microsoft", "windows", "google", "hp", "intel", "common files", "packages", "temp", "programs", "bitdefender", "zoom", "claude",
        "canva", "adobe", "apps", "app", "application", "bin", "data", "cache", "system", "users", "public", "drivers", "fonts", "program files",
        "package cache", "microsoft office", "onedrive", "setup", "installer", "update", "updater", "local", "roaming", "default" };

    static IEnumerable<string> Bases()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        yield return local;
        yield return Path.Combine(local, "Programs");
        yield return Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
    }

    static string Norm(string p) { try { return Path.GetFullPath(p).TrimEnd('\\'); } catch { return ""; } }
    static bool Inside(string child, string parent) { return (child + "\\").StartsWith(parent + "\\", StringComparison.OrdinalIgnoreCase); }

    static string CleanName(string name)
    {
        string n = Regex.Replace(name, @"\(.*?\)", " ");
        n = Regex.Replace(n, @"\s+version\b.*$", "", RegexOptions.IgnoreCase);
        n = Regex.Replace(n, @"\s+(v?\d+(\.\d+)+|x64|x86|64-bit|32-bit)\b.*$", "", RegexOptions.IgnoreCase);
        return Regex.Replace(n, @"\s+", " ").Trim();
    }

    // Only exact folder names in the usual app folders. Never looks in Documents, Desktop, Downloads or Pictures.
    public static List<string> Find(AppItem app, IEnumerable<AppItem> others)
    {
        var found = new List<string>();
        if (app.IsStore) return found; // Windows clears a Store app's own folder itself
        string clean = CleanName(app.Name);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { clean, clean.Replace(" ", "") };
        string pub = Regex.Replace(app.Publisher, @",?\s+(inc|llc|ltd|gmbh|corporation|corp)\.?$", "", RegexOptions.IgnoreCase).Trim();
        var bases = Bases().Select(Norm).Where(b => b != "").Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var inUse = others.Where(o => o != app).SelectMany(o => new[] { o.Location, o.IconPath.Split(',')[0].Trim('"') })
            .Where(p => p.Length > 3 && Path.IsPathRooted(p)).Select(Norm).Where(p => p != "").ToList();

        var tries = new List<string>();
        foreach (string b in bases)
            foreach (string n in names)
            {
                if (n.Length < 3 || n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) continue;
                tries.Add(Path.Combine(b, n));
                if (pub.Length > 2 && pub.IndexOfAny(Path.GetInvalidFileNameChars()) < 0) tries.Add(Path.Combine(b, pub, n));
            }
        if (app.Location.Length > 3 && app.Location.IndexOfAny(Path.GetInvalidPathChars()) < 0 && Path.IsPathRooted(app.Location)) tries.Add(app.Location);

        foreach (string t in tries)
        {
            string p = Norm(t);
            if (p == "" || !Directory.Exists(p)) continue;
            if (Shared.Contains(Path.GetFileName(p).ToLowerInvariant())) continue;
            if (!bases.Any(b => Inside(p, b) && p.Length > b.Length)) continue;
            if (bases.Any(b => Inside(b, p))) continue;
            if (inUse.Any(u => Inside(u, p) || Inside(p, u))) continue;
            if ((File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0) continue;
            if (found.Any(f => Inside(p, f))) continue;
            found.RemoveAll(f => Inside(f, p));
            found.Add(p);
        }
        return found;
    }

    public static string Size(string folder)
    {
        long total = 0;
        var stack = new Stack<string>(); stack.Push(folder);
        while (stack.Count > 0)
        {
            string d = stack.Pop();
            try
            {
                foreach (var f in new DirectoryInfo(d).GetFiles()) total += f.Length;
                foreach (var s in new DirectoryInfo(d).GetDirectories()) if ((s.Attributes & FileAttributes.ReparsePoint) == 0) stack.Push(s.FullName);
            }
            catch { }
        }
        return total >= 1048576 ? (total / 1048576.0).ToString("0") + " MB" : Math.Max(1, total / 1024) + " KB";
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct FileOp { public IntPtr hwnd; public uint func; public string from; public string to; public ushort flags; public bool aborted; public IntPtr maps; public string title; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref FileOp op);

    // Recycle Bin only. 0x40 allow undo, 0x10 no extra question, 0x4000 warn if Windows could only delete it for good.
    public static bool Recycle(string folder, IntPtr owner)
    {
        var op = new FileOp { hwnd = owner, func = 3, from = folder + "\0\0", flags = 0x40 | 0x10 | 0x4000 };
        return SHFileOperation(ref op) == 0 && !op.aborted && !Directory.Exists(folder);
    }
}

public static class Icons
{
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern uint ExtractIconEx(string file, int index, IntPtr[] large, IntPtr[] small, uint count);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

    public static ImageSource FromDisplayIcon(string value)
    {
        try
        {
            string path = value.Trim().Trim('"'); int index = 0;
            var m = Regex.Match(path, @"^(.*?)""?,\s*(-?\d+)$");
            if (m.Success) { path = m.Groups[1].Value.Trim('"'); index = int.Parse(m.Groups[2].Value); }
            if (!File.Exists(path)) return null;
            if (path.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
            {
                var dec = new IconBitmapDecoder(new Uri(path), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                var best = dec.Frames.OrderByDescending(f => f.PixelWidth).First(); best.Freeze(); return best;
            }
            var big = new IntPtr[1];
            ExtractIconEx(path, index, big, null, 1);
            if (big[0] == IntPtr.Zero) return null;
            var src = Imaging.CreateBitmapSourceFromHIcon(big[0], Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            src.Freeze(); DestroyIcon(big[0]); return src;
        }
        catch { return null; }
    }

    public static ImageSource FromStoreLogo(string folder, string logo)
    {
        try
        {
            string full = Path.Combine(folder, logo);
            string stem = Path.GetFileNameWithoutExtension(full);
            string pick = Directory.GetFiles(Path.GetDirectoryName(full), stem + "*.png")
                .Where(f => f.IndexOf("contrast", StringComparison.OrdinalIgnoreCase) < 0)
                .OrderByDescending(f => new FileInfo(f).Length).FirstOrDefault();
            if (pick == null) return null;
            var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 96; b.UriSource = new Uri(pick); b.EndInit(); b.Freeze();
            return b;
        }
        catch { return null; }
    }
}

public class Broom
{
    const string Bcu = @"C:\Program Files\BCUninstaller\BCUninstaller.exe";
    readonly Window win;
    readonly ListBox list;
    readonly TextBox search;
    readonly RadioButton tabMine, tabLocked, tabHealth;
    readonly HealthView health;
    readonly TextBlock empty, status, title, text, hint;
    readonly Grid sheet, main;
    readonly StackPanel left;
    readonly Button yes, no;
    readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
    List<AppItem> all = new List<AppItem>();
    AppItem current;
    Action onYes, onNo;

    T Get<T>(string n) where T : class { return win.FindName(n) as T; }

    Broom()
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Broom.xaml")) win = (Window)XamlReader.Load(s);
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        if (File.Exists(Path.Combine(dir, "Quicksand.otf"))) win.FontFamily = new FontFamily(new Uri(dir), "./#Quicksand, Segoe UI");
        list = Get<ListBox>("Apps"); search = Get<TextBox>("Search"); hint = Get<TextBlock>("SearchHint");
        tabMine = Get<RadioButton>("TabMine"); tabLocked = Get<RadioButton>("TabLocked"); tabHealth = Get<RadioButton>("TabHealth");
        empty = Get<TextBlock>("Empty"); status = Get<TextBlock>("Status"); title = Get<TextBlock>("SheetTitle"); text = Get<TextBlock>("SheetText");
        sheet = Get<Grid>("Sheet"); main = Get<Grid>("Main"); left = Get<StackPanel>("Left"); yes = Get<Button>("SheetYes"); no = Get<Button>("SheetNo");

        search.TextChanged += delegate { hint.Visibility = search.Text == "" ? Visibility.Visible : Visibility.Hidden; Show(); };
        tabMine.Checked += delegate { Show(); }; tabLocked.Checked += delegate { Show(); };
        health = new HealthView(win, delegate(string head, string body, string yesText, Action go) {
            Action hide = delegate { sheet.Visibility = Visibility.Collapsed; main.IsEnabled = true; tabHealth.Focus(); };
            Open(head, body, yesText, "Cancel", delegate { hide(); go(); }, hide);
        }, delegate(string t) { status.Text = t; }, delegate { return all.Where(a => a.IsStore).ToList(); });
        tabHealth.Checked += delegate { Switch(true); health.Start(); };
        tabHealth.Unchecked += delegate { health.Stop(); Switch(false); };
        Get<Button>("Refresh").Click += delegate { if (tabHealth.IsChecked == true) health.Start(); else Load(""); };
        var deep = Get<Button>("DeepClean");
        deep.ToolTip = "For experts: also finds leftover registry entries. Asks for permission.";
        deep.Visibility = File.Exists(Bcu) ? Visibility.Visible : Visibility.Collapsed;
        deep.Click += delegate { string e = Start(Bcu, ""); if (e != "") status.Text = e; };
        list.AddHandler(Button.ClickEvent, new RoutedEventHandler(delegate(object o, RoutedEventArgs e) {
            var b = e.OriginalSource as Button; var a = b == null ? null : b.Tag as AppItem;
            if (a != null && !a.Locked) Confirm(a);
        }));
        yes.Click += delegate { if (onYes != null) onYes(); };
        no.Click += delegate { if (onNo != null) onNo(); };
        win.PreviewKeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape && sheet.Visibility == Visibility.Visible && no.IsVisible && no.IsEnabled) { e.Handled = true; onNo(); } };
        timer.Tick += delegate { if (current != null && !Catalog.StillInstalled(current)) { timer.Stop(); Sweep(current); } };
        win.SourceInitialized += delegate {
            IntPtr h = new WindowInteropHelper(win).Handle; int on = 1, navy = 0x42180E;
            DwmSetWindowAttribute(h, 20, ref on, 4); DwmSetWindowAttribute(h, 35, ref navy, 4);
        };
        win.Loaded += delegate { Load(""); };
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);

    async void Load(string message)
    {
        status.Text = message == "" ? "Looking for apps…" : message;
        var desktop = await Task.Run(() => Catalog.Desktop());
        all = desktop.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList(); Show();
        var store = await Task.Run(() => Catalog.Store());
        all = desktop.Concat(store).OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList(); Show();
        if (tabHealth.IsChecked == true) { health.Start(); return; }
        status.Text = message == "" ? "Locked apps can't be removed here, so nothing important goes by mistake." : message;
    }

    void Switch(bool on)
    {
        Get<ScrollViewer>("Health").Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        list.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
        // Hidden, not collapsed, so the header keeps its height
        Get<Border>("SearchBox").Visibility = on ? Visibility.Hidden : Visibility.Visible;
        Get<Button>("DeepClean").Visibility = !on && File.Exists(Bcu) ? Visibility.Visible : Visibility.Collapsed;
        if (on) empty.Visibility = Visibility.Collapsed;
        status.Text = on ? "Broom only checks while this page is open." : "Locked apps can't be removed here, so nothing important goes by mistake.";
    }

    void Show()
    {
        bool locked = tabLocked.IsChecked == true; string q = search.Text.Trim();
        tabMine.Content = "Can be removed (" + all.Count(a => !a.Locked) + ")";
        tabLocked.Content = "Needed, locked (" + all.Count(a => a.Locked) + ")";
        var shown = all.Where(a => a.Locked == locked && (q == "" || a.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0)).ToList();
        list.ItemsSource = shown;
        empty.Visibility = shown.Count == 0 && tabHealth.IsChecked != true ? Visibility.Visible : Visibility.Collapsed;
        empty.Text = all.Count == 0 ? "Looking for apps…" : q != "" ? "No app called “" + q + "” in this list" : "Nothing here";
    }

    void Open(string head, string body, string yesText, string noText, Action y, Action n)
    {
        title.Text = head; text.Text = body; left.Children.Clear();
        yes.Content = yesText; yes.Visibility = yesText == "" ? Visibility.Collapsed : Visibility.Visible; yes.IsEnabled = true;
        no.Content = noText; no.Visibility = noText == "" ? Visibility.Collapsed : Visibility.Visible;
        onYes = y; onNo = n; main.IsEnabled = false; sheet.Visibility = Visibility.Visible;
        if (noText != "") no.Focus();
    }

    void Close(string message)
    {
        timer.Stop(); current = null; sheet.Visibility = Visibility.Collapsed; main.IsEnabled = true; search.Focus(); Load(message);
    }

    void Confirm(AppItem a)
    {
        Open("Remove " + a.Name + "?",
            a.IsStore ? "Windows will remove the app and its settings. You can install it again from the Microsoft Store."
                      : "The app's own uninstaller will open. Follow its steps, and click Yes if Windows asks for permission. Broom then looks for anything left behind.",
            "Remove", "Cancel", delegate { Remove(a); },
            delegate { sheet.Visibility = Visibility.Collapsed; main.IsEnabled = true; search.Focus(); });
    }

    async void Remove(AppItem a)
    {
        if (a.Locked) return;
        if (a.IsStore)
        {
            if (!Regex.IsMatch(a.Package, @"^[\w.\-~]+$")) { Failed(a, "Its name looks unusual, so Broom left it alone."); return; }
            Open("Removing " + a.Name + "…", "This takes a few seconds.", "", "", null, null);
            string output;
            int code = await Task.Run(() => Catalog.RunPowerShell("try{Remove-AppxPackage -Package '" + a.Package + "' -ErrorAction Stop;exit 0}catch{exit 1}", out output));
            if (code == 0) Close(a.Name + " was removed."); else Failed(a, "Windows didn't allow it. Close the app if it's open, then try again.");
            return;
        }
        string file, args;
        if (!Catalog.Split(a.Command, out file, out args)) { Failed(a, "Its uninstaller is missing or unusual. BCUninstaller can handle this one."); return; }
        string error = Start(file, args);
        if (error != "") { Failed(a, error); return; }
        current = a; timer.Start();
        Open("Waiting for " + a.Name + "'s uninstaller", "Finish the steps in its window. Broom notices by itself when the app is gone.\n\nIf you changed your mind, close that window and choose Stop waiting.",
            "", "Stop waiting", null, delegate { Close(a.Name + " is still installed."); });
    }

    void Failed(AppItem a, string why) { timer.Stop(); Open(a.Name + " was not removed", why, "", "Back to the list", null, delegate { Close(""); }); }

    static string Start(string file, string args)
    {
        try { Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(file) }); return ""; }
        catch (Win32Exception e) { return e.NativeErrorCode == 1223 ? "Permission was not given, so nothing changed." : "It could not start: " + e.Message; }
    }

    async void Sweep(AppItem a)
    {
        Open(a.Name + " is gone", "Looking for leftovers…", "", "", null, null);
        // Uninstallers often delete their last files a moment after the app disappears from the list.
        await Task.Delay(2500);
        var now = await Task.Run(() => Catalog.Desktop());
        var found = await Task.Run(() => Leftovers.Find(a, now).Select(p => new[] { p, Leftovers.Size(p) }).ToList());
        win.Activate();
        if (found.Count == 0) { Open(a.Name + " is gone", "It left no folders behind. All clean.", "", "Done", null, delegate { Close(a.Name + " was removed. All clean."); }); return; }
        Open(a.Name + " is gone", "It left these folders behind. They can hold its settings, chats or saved files, so tick only what you don't need. They go to the Recycle Bin, so you can still get them back.",
            "Move to Recycle Bin", "Keep them", null, delegate { Close(a.Name + " was removed. Its leftover folders were kept."); });
        var boxes = new List<CheckBox>();
        foreach (var f in found)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = f[0], TextWrapping = TextWrapping.Wrap, FontSize = 14 });
            sp.Children.Add(new TextBlock { Text = f[1], FontSize = 13, Foreground = (Brush)win.FindResource("Soft") });
            var c = new CheckBox { Content = sp, Tag = f[0], Margin = new Thickness(4, 6, 8, 8) };
            AutomationProperties.SetName(c, f[0]);
            RoutedEventHandler changed = delegate { yes.IsEnabled = boxes.Any(x => x.IsChecked == true); }; c.Checked += changed; c.Unchecked += changed;
            boxes.Add(c); left.Children.Add(c);
        }
        yes.IsEnabled = false;
        onYes = delegate {
            IntPtr h = new WindowInteropHelper(win).Handle;
            var ticked = boxes.Where(x => x.IsChecked == true).Select(x => (string)x.Tag).ToList();
            int ok = ticked.Count(p => Leftovers.Recycle(p, h));
            Close(a.Name + " was removed. " + ok + " of " + ticked.Count + (ticked.Count == 1 ? " folder" : " folders") + " moved to the Recycle Bin.");
        };
    }

    // "--report file" writes what Broom would do for every app. It changes nothing.
    static void Report(string file)
    {
        var o = new StringBuilder(); var desk = Catalog.Desktop();
        foreach (var a in desk.Concat(Catalog.Store()).OrderBy(x => x.Locked).ThenBy(x => x.Name))
        {
            string f = "", g = ""; bool ok = a.IsStore || Catalog.Split(a.Command, out f, out g);
            o.AppendLine((a.Locked ? "LOCKED    " : "REMOVABLE ") + a.Name + " | " + (a.Locked ? a.Why : a.IsStore ? "store " + a.Package : (ok ? f + " " + g : "NO SAFE COMMAND")) + " | icon " + (a.Icon != null));
            if (!a.Locked) foreach (string p in Leftovers.Find(a, desk)) o.AppendLine("            folder: " + p);
        }
        File.WriteAllText(file, o.ToString(), Encoding.UTF8);
    }

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--report") { Report(args[1]); return; }
        new Application().Run(new Broom().win);
    }
}
