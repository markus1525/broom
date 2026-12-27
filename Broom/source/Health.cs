// The Health tab: RAM, processor, heat and storage. And the Startup tab.
// It only reads. After a notice it can ask an app to close, the same way its X button does, or end an app that has no window.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

public class AppUse
{
    public string Name = "";
    public string Lock = "";      // why it can't be closed here, or ""
    public string Path = "";      // its biggest program, only used to find the icon
    public long Biggest;
    public ImageSource Icon;
    public long Memory;
    public double Cpu;            // percent of the whole processor
    public List<int> Pids = new List<int>();
    public bool HasWindow;
}

public class Snapshot
{
    public double UsedGb, TotalGb, Cpu = -1;
    public List<AppUse> Apps = new List<AppUse>();
    public List<OneProcess> Processes = new List<OneProcess>();
}

public class OneProcess { public int Pid; public string Path = ""; public long Memory; public double Cpu; }

// Task: only starts through the Task Scheduler. Switches: where Windows keeps its on and off, "All:" in front of a place for everyone on this device, which only an administrator can change.
public class StartupApp
{
    public string Name; public bool On, Task; public string Path = "", Lock = ""; public ImageSource Icon; public List<string> Switches = new List<string>(), Commands = new List<string>(); public string Company = ""; public Maker Made = new Maker();
    public bool CanSwitch { get { return Lock == "" && !Task && Switches.Count > 0; } }
    public bool ForAll { get { return Switches.Any(s => s.StartsWith("All:")); } }
    // What an unknown name is for, in a few words, and its group on the page Startup. The same list is in Broom for Mac (Apps.swift).
    string[] About { get { string n = Name.ToLowerInvariant(); return Known.FirstOrDefault(x => x[1].Split('|').Any(n.Contains)); } }
    public string Does { get { return About == null ? "" : About[0]; } }
    public int Bunch { get { return About == null ? Bunches.Length - 1 : int.Parse(About[2]); } }
    static readonly string[][] Known = {
        new[] { "Tidies up after Steam, the games shop", "steamclean", "1" }, new[] { "Sends print jobs to office or school printers", "safeq", "4" },
        new[] { "Looks for updates", "update", "2" }, new[] { "Part of Adobe's apps", "creative cloud|ccxprocess|adobe desktop service|adobegc", "5" },
        new[] { "Keeps cloud files up to date", "onedrive|dropbox|google drive|googledrive|netdisk", "3" },
        new[] { "Opens the app so messages and calls come in", "teams|zoom|slack|discord|whatsapp|telegram", "0" }, new[] { "Opens a games shop", "steam|epic games|epicgames", "1" } };
    public static readonly string[][] Bunches = { // the first two can be off without a loss
        new[] { "Open chat apps", "Off: messages wait until you open the app" }, new[] { "Open games shops", "Off: they open when you want to play" },
        new[] { "Look for updates", "Off: these apps may stay old, and that's less safe" }, new[] { "Keep cloud files up to date", "Off: files don't sync until you open the app" },
        new[] { "Print at school or the office", "Off: that printer may not get your pages" }, new[] { "Belong to Adobe's apps", "Off: some extras of Adobe's apps may be missing" },
        new[] { "Other helpers", "Broom doesn't know what these are for. Keep on what you need" } };
}

public static class Probe
{
    [StructLayout(LayoutKind.Sequential)]
    class MemStatus { public uint len = 64; public uint load; public ulong total, avail, totalPage, availPage, totalVirt, availVirt, ext; }
    [StructLayout(LayoutKind.Sequential)]
    struct MemCounters { public uint cb, faults; public UIntPtr peakWs, ws, peakPaged, paged, peakNonPaged, nonPaged, pagefile, peakPagefile, priv, privWs; public ulong shared; }
    [StructLayout(LayoutKind.Sequential)] struct BinInfo { public int cb; public long size, items; }

    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] MemStatus m);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr h, out long created, out long exit, out long kernel, out long user);
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("kernel32.dll")] static extern bool K32GetProcessMemoryInfo(IntPtr h, ref MemCounters c, uint size);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, uint flags, StringBuilder name, ref uint size);
    [DllImport("powrprof.dll")] static extern uint PowerGetEffectiveOverlayScheme(out Guid scheme);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBin(string root, ref BinInfo info);

    static Dictionary<string, long> before = new Dictionary<string, long>();
    static long idle0, busy0;
    static readonly Dictionary<string, string[]> identity = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

    static bool Has(string t, string p) { return Regex.IsMatch(t ?? "", p, RegexOptions.IgnoreCase); }

    // Friendly name and lock reason for a program file.
    static string[] Identify(string path, string process, int pid)
    {
        if (pid == Process.GetCurrentProcess().Id) return new[] { "Broom", "This app" };
        if (path == "") return Has(process, "^(bd|vsserv|updatesrv|productagent)") ? new[] { "Bitdefender", "Protects the device" } : Catalog.Antivirus(process) ? new[] { process, "Protects the device" } : new[] { "Windows and drivers", "Needed" };
        string[] known;
        if (identity.TryGetValue(path, out known)) return known;
        string desc = "", company = "";
        try { var v = FileVersionInfo.GetVersionInfo(path); desc = Catalog.Named(v.FileDescription); company = v.CompanyName ?? ""; } catch { }
        if (desc == "") desc = process;
        string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\";
        string[] r; string brand;
        if (desc == "Broom") r = new[] { "Broom", "This app" };
        else if (Has(path, @"\\Microsoft\.YourPhone_|CrossDevice")) r = new[] { "Phone Link", "" };
        else if (Has(path + company, "bitdefender")) r = new[] { "Bitdefender", "Protects the device" };
        else if (Catalog.Antivirus(company)) r = new[] { desc, "Protects the device" };
        else if (path.StartsWith(win, StringComparison.OrdinalIgnoreCase) && Has(path, @"\\(notepad|mspaint|win32calc|charmap|snippingtool|mstsc)\.exe$")) r = new[] { desc, "" }; // small apps the user opens, they only live in Windows' folder
        else if (path.StartsWith(win, StringComparison.OrdinalIgnoreCase) || Has(path, @"\\Windows Defender\\|\\WindowsApps\\MicrosoftWindows\.")) r = new[] { "Windows and drivers", "Needed" };
        else if (Has(path, @"\\HP\\|\\HP Inc\\|AD2F1837") || Has(company, @"^HP\b|Hewlett")) r = new[] { "HP tools", "Needed" };
        else if (Has(company, "^NVIDIA") || Has(path, @"\\NVIDIA Corporation\\|\\NVIDIACorp\.")) r = new[] { "NVIDIA tools", "Needed" };
        else if (Has(company, @"^AMD\b|^Advanced Micro") || Has(path, @"\\AMD\\|AdvancedMicroDevices")) r = new[] { "AMD tools", "Needed" };
        else if (Catalog.MakesPcs(brand = Catalog.Brand(Catalog.NoUser(path) + " | " + company)) && brand != "HP") r = new[] { brand + " tools", "Needed" };
        else if (Catalog.Cooling(Catalog.NoUser(path) + " | " + company + " | " + desc)) r = new[] { "Cooling tools", "Needed" };
        else if (Has(company, "intel|realtek|^DTS|synaptics")) r = new[] { "Windows and drivers", "Needed" };
        else if (Has(path, "msedgewebview2")) r = new[] { "Web parts of apps", "Shared" };
        else if (Has(path, @"\\Rainmeter\\|TranslucentTB")) r = new[] { desc, "Desktop look" };
        else if (Has(path, @"\\Lively Wallpaper\\")) r = new[] { "Lively Wallpaper", "Desktop look" };
        else if (Has(path, @"\\PowerToys\\")) r = new[] { "PowerToys", "" };
        else r = new[] { desc, "" };
        identity[path] = r;
        return r;
    }

    public static string PathOf(int pid)
    {
        IntPtr h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return "";
        try { var sb = new StringBuilder(1024); uint n = 1024; return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : ""; } finally { CloseHandle(h); }
    }

    // Stops every part of one app. The parts are looked up again right now, because a number from an old list may belong to something else by now.
    // Anything with a lock is never touched. A part that runs as administrator needs the user's yes in Windows.
    // Returns how many parts are still running, -1 when it has opened a window meanwhile, or -2 when the answer was no.
    public static int End(string name, bool windowsToo)
    {
        var parts = new List<Process>(); int left = 0;
        foreach (var p in Process.GetProcesses())
        {
            bool mine = false; try { if (p.Id > 4) { string[] id = Identify(PathOf(p.Id), p.ProcessName, p.Id); mine = id[0] == name && id[1] == ""; } } catch { }
            if (mine) parts.Add(p); else p.Dispose();
        }
        var open = AppWindows.Visible(); if (!windowsToo && parts.Any(p => open.ContainsKey(p.Id))) { foreach (var p in parts) p.Dispose(); return -1; }
        var closed = new List<int>(); foreach (var p in parts) try { p.Kill(); } catch (System.ComponentModel.Win32Exception e) { if (e.NativeErrorCode == 5) closed.Add(p.Id); } catch { }
        if (closed.Count > 0)
        {
            int answer = Admin.Stop(closed, true); if (answer == Admin.No) { foreach (var p in parts) p.Dispose(); return -2; }
            for (int i = 0; i < 12 && closed.Any(Alive); i++) System.Threading.Thread.Sleep(250);
            left = closed.Count(Alive); foreach (var p in parts.Where(x => closed.Contains(x.Id)).ToList()) { parts.Remove(p); p.Dispose(); }
        }
        foreach (var p in parts) using (p) try { if (!p.WaitForExit(3000)) left++; } catch { left++; }
        return left;
    }

    public static bool Alive(int pid) { try { using (var p = Process.GetProcessById(pid)) return !p.HasExited; } catch (ArgumentException) { return false; } catch { return true; } }

    // Only the two numbers for Home, without looking at any app.
    public static void Ram(out double used, out double total) { var m = new MemStatus(); GlobalMemoryStatusEx(m); total = m.total / 1073741824.0; used = (m.total - m.avail) / 1073741824.0; }

    static long idleBefore, allBefore; static double cpuNow = -1;
    // The whole processor since the last time this was asked. -1 the first time.
    public static double Cpu()
    {
        long i, k, u; if (!GetSystemTimes(out i, out k, out u)) return -1;
        long all = k + u; if (allBefore > 0 && all - allBefore > 2000000) cpuNow = Math.Max(0, Math.Min(100, 100.0 * (1 - (double)(i - idleBefore) / (all - allBefore))));
        if (allBefore == 0 || all - allBefore > 2000000) { idleBefore = i; allBefore = all; } return cpuNow;
    }

    static readonly object gate = new object();

    // One at a time, because processor use is worked out from the reading before.
    public static Snapshot Read() { lock (gate) return ReadNow(); }

    static Snapshot ReadNow()
    {
        var snap = new Snapshot();
        var m = new MemStatus(); GlobalMemoryStatusEx(m);
        snap.TotalGb = m.total / 1073741824.0; snap.UsedGb = (m.total - m.avail) / 1073741824.0;

        long idle, kernel, user; GetSystemTimes(out idle, out kernel, out user);
        long busy = kernel + user, span = busy0 == 0 ? 0 : busy - busy0; // kernel time already includes idle time
        if (span > 0) snap.Cpu = Math.Max(0, Math.Min(100, 100.0 * (span - (idle - idle0)) / span));
        idle0 = idle; busy0 = busy;

        var windows = AppWindows.Visible();
        var now = new Dictionary<string, long>();
        var groups = new Dictionary<string, AppUse>();
        foreach (var p in Process.GetProcesses())
        {
            using (p)
            {
                if (p.Id == 0) continue;
                string path = ""; long memory = 0, cpu = 0; string key = "";
                IntPtr h = OpenProcess(0x1000, false, p.Id);
                if (h != IntPtr.Zero)
                {
                    var sb = new StringBuilder(1024); uint n = 1024;
                    if (QueryFullProcessImageName(h, 0, sb, ref n)) path = sb.ToString();
                    var c = new MemCounters(); c.cb = (uint)Marshal.SizeOf(typeof(MemCounters));
                    if (K32GetProcessMemoryInfo(h, ref c, c.cb)) memory = (long)c.privWs;
                    long created, e, k, u;
                    if (GetProcessTimes(h, out created, out e, out k, out u)) { cpu = k + u; key = p.Id + ":" + created; }
                    CloseHandle(h);
                }
                string process = "";
                try { process = p.ProcessName; if (memory == 0) memory = p.WorkingSet64; } catch { continue; }
                string[] id = Identify(path, process, p.Id);
                AppUse a;
                if (!groups.TryGetValue(id[0], out a)) { a = new AppUse { Name = id[0], Lock = id[1] }; groups[id[0]] = a; }
                a.Memory += memory; a.Pids.Add(p.Id);
                if (path != "" && memory > a.Biggest) { a.Biggest = memory; a.Path = path; }
                if (windows.ContainsKey(p.Id)) a.HasWindow = true;
                double share = 0;
                if (key != "")
                {
                    long old; now[key] = cpu;
                    if (span > 0) share = 100.0 * (cpu - (before.TryGetValue(key, out old) ? old : cpu)) / span;
                }
                a.Cpu += share;
                snap.Processes.Add(new OneProcess { Pid = p.Id, Path = path, Memory = memory, Cpu = share });
            }
        }
        before = now;
        snap.Apps = groups.Values.OrderByDescending(a => a.Memory).ToList();
        return snap;
    }

    public static string PowerMode()
    {
        Guid g;
        if (PowerGetEffectiveOverlayScheme(out g) != 0) return "";
        switch (g.ToString())
        {
            case "961cc777-2547-4f9d-8174-7d86181b8a7a": return "Best power efficiency";
            case "ded574b5-45a0-4f42-8737-46345c09c238": return "Best performance";
            case "3af9b8d9-7c97-431d-ad78-34a8bfea439f": return "Better performance";
            case "00000000-0000-0000-0000-000000000000": return "Balanced";
        }
        return "";
    }

    // How often Windows noted that the device's own limits slowed the processor. -1 when the log can't be read.
    public static int Slowdowns()
    {
        try
        {
            var q = new EventLogQuery("System", PathType.LogName, "*[System[Provider[@Name='Microsoft-Windows-Kernel-Processor-Power'] and (EventID=37) and TimeCreated[timediff(@SystemTime) <= 1209600000]]]");
            var hours = new HashSet<string>(); // one entry per core is written, so count separate hours
            using (var r = new EventLogReader(q))
                for (EventRecord e = r.ReadEvent(); e != null; e = r.ReadEvent()) using (e) if (e.TimeCreated != null) hours.Add(e.TimeCreated.Value.ToString("yyyyMMddHH"));
            return hours.Count;
        }
        catch { return -1; }
    }

    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

#if TEST
    static bool TestOn = true, TestAll = true;
#endif
    public static List<StartupApp> Startup(List<AppItem> store)
    {
        var list = new List<StartupApp>();
#if TEST
        list.Add(new StartupApp { Name = "Broom test entry", On = TestOn, Switches = new List<string> { "Test" } });
        list.Add(new StartupApp { Name = "Broom test for everyone", On = TestAll, Switches = new List<string> { "All:Test" } });
#endif
        // Each place is read on its own, so one that can't be read doesn't hide the others.
        Try(() => ReadRun(list, RegistryHive.CurrentUser, RegistryView.Default, "Run"));
        Try(() => ReadRun(list, RegistryHive.LocalMachine, RegistryView.Registry64, "Run"));
        Try(() => ReadRun(list, RegistryHive.LocalMachine, RegistryView.Registry32, "Run32"));
        Try(() => ReadFolder(list, Environment.SpecialFolder.Startup, RegistryHive.CurrentUser));
        Try(() => ReadFolder(list, Environment.SpecialFolder.CommonStartup, RegistryHive.LocalMachine));
        Try(() => ReadStore(list, store));
        Try(() => {
            foreach (var t in StartupTasks.Read(TaskFileName))
            {
                var old = list.FirstOrDefault(a => a.Name.Equals(t.Name, StringComparison.OrdinalIgnoreCase));
                if (old == null) { list.Add(t); continue; }
                if (old.Path == "") old.Path = t.Path; old.Commands.AddRange(t.Commands);
                if (t.On && !old.On) { old.On = true; old.Task = true; }
            }
        });
        foreach (var a in list)
        {
            string why = Catalog.LockReason(a.Name, Catalog.NoUser(a.Path), string.Join(" ", a.Switches));
            if (new[] { "Protects the device", "Made for this device", "Runs the cooling", "Sound, screen or driver" }.Contains(why)) a.Lock = why;
        }
        return list.OrderByDescending(a => a.On).ThenBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    // The same switch as in Windows' own startup settings. A place for everyone on this device goes first, because Windows asks for that one: after a no, nothing changes.
    // Gives "" when it worked, or what to tell.
    public static string Switch(StartupApp a, bool on)
    {
        const string not = "Windows didn't allow it. Change it in Settings, under Apps and Startup.";
        if (!a.CanSwitch) return not;
        foreach (string s in a.Switches.Where(x => x.StartsWith("All:")))
        {
            if (s.IndexOf('"') >= 0 || s.EndsWith("\\")) return not; // could be read as another command
            int answer = Admin.Broom("startup", on ? "on" : "off", s.Substring(4));
            if (answer != 0) return answer == Admin.No ? "Permission was not given, so " + a.Name + " didn't change." : not;
        }
#if TEST
        if (a.Switches[0] == "Test") TestOn = on; else if (a.Switches[0] == "All:Test") TestAll = on; else return not; return ""; // the test copy never changes a real startup app
#else
        try { foreach (string s in a.Switches.Where(x => !x.StartsWith("All:"))) Switch(Registry.CurrentUser, s, on); return ""; } catch { return not; }
#endif
    }

    // Runs in the copy of Broom that was given permission. Only for something that really starts with Windows, for everyone.
    public static bool SwitchForAll(string place, bool on)
    {
#if TEST
        if (place == "Test") return true;
#endif
        string[] p = place.Split(new[] { '|' }, 2); if (p.Length != 2 || p[1] == "") return false;
        try
        {
            if (p[0] == "StartupFolder") { if (p[1] != Path.GetFileName(p[1]) || !File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), p[1]))) return false; }
            else if (p[0] != "Run" && p[0] != "Run32") return false;
            else using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, p[0] == "Run" ? RegistryView.Registry64 : RegistryView.Registry32)) using (var k = b.OpenSubKey(Run)) if (k == null || k.GetValue(p[1]) == null) return false;
            using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) Switch(b, place, on);
            return true;
        }
        catch { return false; }
    }

    public static void Switch(RegistryKey root, string place, bool on)
    {
        string[] p = place.Split(new[] { '|' }, 2);
        if (p[0] != "Store")
        {
            var v = new byte[12]; v[0] = (byte)(on ? 2 : 3); if (!on) BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(v, 4);
            using (var k = root.CreateSubKey(Approved + p[0])) k.SetValue(p[1], v, RegistryValueKind.Binary);
            return;
        }
        using (var k = root.OpenSubKey(StoreTasks + "\\" + p[1], true))
        {
            k.SetValue("State", on ? 2 : 1, RegistryValueKind.DWord);
            if (on) { k.SetValue("UserEnabledStartupOnce", 1, RegistryValueKind.DWord); k.DeleteValue("ShowNotification", false); }
            else k.SetValue("LastDisabledTime", (int)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds, RegistryValueKind.DWord);
        }
    }

    static void Try(Action a) { try { a(); } catch { } }

    const string StoreTasks = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData";

    static void ReadStore(List<StartupApp> list, List<AppItem> store)
    {
        // Store apps keep their switch per startup task. State 2 and 4 mean allowed, but while ShowNotification is 1
        // Settings still shows the switch as off. Microsoft doesn't document this; it was checked against Settings on 25H2.
        using (var root = Registry.CurrentUser.OpenSubKey(StoreTasks))
            if (root != null)
                foreach (string family in root.GetSubKeyNames())
                {
                    var app = store.FirstOrDefault(a => Family(a.Package).Equals(family, StringComparison.OrdinalIgnoreCase));
                    if (app == null && !family.StartsWith("MicrosoftWindows.CrossDevice_", StringComparison.OrdinalIgnoreCase)) continue;
                    using (var f = root.OpenSubKey(family))
                        foreach (string task in f.GetSubKeyNames())
                            using (var t = f.OpenSubKey(task))
                            {
                                object s = t == null ? null : t.GetValue("State");
                                if (!(s is int)) continue;
                                var made = Add(list, TaskName(app, task), ((int)s == 2 || (int)s == 4) && !1.Equals(t.GetValue("ShowNotification")), "", app == null ? null : app.Icon, "Store|" + family + "\\" + task);
                                made.Company = app == null ? "Microsoft" : app.Publisher; made.Made = app == null ? new Maker { Level = Trust.Confirmed } : Makers.Of(app);
                            }
                }
    }

    // The name Settings uses, from the app's own manifest. Falls back to the app's name.
    static string TaskName(AppItem app, string task)
    {
        if (app == null) return "Mobile devices";
        try
        {
            string manifest = File.ReadAllText(Path.Combine(app.Location, "AppxManifest.xml"));
            foreach (Match m in Regex.Matches(manifest, @"<\w*:?StartupTask\b[^>]*>"))
                if (m.Value.Contains("TaskId=\"" + task + "\""))
                {
                    var n = Regex.Match(m.Value, "DisplayName=\"([^\"]+)\"");
                    if (n.Success && !n.Groups[1].Value.StartsWith("ms-resource", StringComparison.OrdinalIgnoreCase)) return System.Net.WebUtility.HtmlDecode(n.Groups[1].Value);
                }
        }
        catch { }
        return app.Name;
    }

    static string Family(string full) { string[] p = full.Split('_'); return p.Length < 2 ? "" : p[0] + "_" + p[p.Length - 1]; }

    static StartupApp Add(List<StartupApp> list, string name, bool on, string path, ImageSource icon, string place)
    {
        var old = list.FirstOrDefault(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (old == null) list.Add(old = new StartupApp { Name = name, On = on, Path = path, Icon = icon }); else old.On = old.On || on;
        old.Switches.Add(place); return old;
    }

    // Windows stores the Settings switch as a first byte: odd means switched off. No entry means on.
    static bool IsOn(RegistryHive hive, string list, string name)
    {
        using (var b = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64))
        using (var k = b.OpenSubKey(Approved + list))
        {
            var v = k == null ? null : k.GetValue(name) as byte[];
            return v == null || v.Length == 0 || v[0] % 2 == 0;
        }
    }

    static void ReadRun(List<StartupApp> list, RegistryHive hive, RegistryView view, string approved)
    {
        using (var b = RegistryKey.OpenBaseKey(hive, view))
        using (var k = b.OpenSubKey(Run))
        {
            if (k == null) return;
            foreach (string name in k.GetValueNames())
            {
                string cmd = Environment.ExpandEnvironmentVariables((k.GetValue(name) ?? "").ToString());
                if (cmd.Trim() == "") continue;
                string file, args; bool known = Catalog.Split(cmd, out file, out args);
                Add(list, NameOf(cmd, name), IsOn(hive, approved, name), known ? Catalog.Runs(file, args) : "", null, (hive == RegistryHive.CurrentUser ? "" : "All:") + approved + "|" + name).Commands.Add(cmd);
            }
        }
    }

    static void ReadFolder(List<StartupApp> list, Environment.SpecialFolder folder, RegistryHive hive)
    {
        string dir = Environment.GetFolderPath(folder);
        if (dir == "" || !Directory.Exists(dir)) return;
        foreach (string f in Directory.GetFiles(dir))
            if (!f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase))
                Add(list, Path.GetFileNameWithoutExtension(f), IsOn(hive, "StartupFolder", Path.GetFileName(f)), f, null, (hive == RegistryHive.CurrentUser ? "" : "All:") + "StartupFolder|" + Path.GetFileName(f));
    }

    static string NameOf(string command, string fallback)
    {
        string file, args;
        return Catalog.Split(command, out file, out args) ? FileName(file, fallback) : fallback;
    }

    // Scheduled programs often have technical names, such as "PowerToys.Runner", so the product name comes first for those.
    static string TaskFileName(string file, string fallback)
    {
        string d = FileName(file, fallback);
        if (Catalog.IsHost(file)) return d;
        if (d.Contains(" ")) return d;
        try { string p = Catalog.Named(FileVersionInfo.GetVersionInfo(file).ProductName); if (p != "") d = p; } catch { }
        return Regex.Replace(d, "(?<=[a-z])(?=[A-Z][a-z])|(?<=[A-Z])(?=[A-Z][a-z])", d.StartsWith("HP") ? " " : "");
    }

    // The name a program gives itself, for example "Microsoft OneDrive".
    static string FileName(string file, string fallback)
    {
        if (Catalog.IsHost(file)) return fallback; // "Windows host process" says nothing about what starts
        try { string d = Catalog.Named(FileVersionInfo.GetVersionInfo(file).FileDescription); if (d != "") return d; } catch { }
        return fallback;
    }

    public static long RecycleBinBytes() { var b = new BinInfo(); b.cb = Marshal.SizeOf(typeof(BinInfo)); return SHQueryRecycleBin(null, ref b) == 0 ? b.size : -1; }
}

public static class AppWindows
{
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll", SetLastError = true)] static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int size);

    // Ordinary app windows only: visible, with a title, not a tool window and not hidden by Windows.
    public static Dictionary<int, List<IntPtr>> Visible()
    {
        var found = new Dictionary<int, List<IntPtr>>();
        EnumWindows(delegate(IntPtr h, IntPtr l) {
            int cloaked, pid;
            if (!IsWindowVisible(h) || GetWindowTextLength(h) == 0 || GetWindow(h, 4) != IntPtr.Zero || (GetWindowLong(h, -20) & 0x80) != 0) return true;
            if (DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
            GetWindowThreadProcessId(h, out pid);
            if (!found.ContainsKey(pid)) found[pid] = new List<IntPtr>();
            found[pid].Add(h);
            return true;
        }, IntPtr.Zero);
        return found;
    }

    // "closed" gets the parts that run as administrator, where Windows doesn't let Broom ask.
    public static int AskToClose(IEnumerable<int> pids, List<int> closed)
    {
        int sent = 0; var all = Visible();
        foreach (int pid in pids) if (all.ContainsKey(pid)) foreach (IntPtr h in all[pid]) if (PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero)) sent++; else if (Marshal.GetLastWin32Error() == 5 && !closed.Contains(pid)) closed.Add(pid);
        return sent;
    }
}

public partial class HealthView
{
    readonly Window win;
    readonly Action<string, string, string, Action> ask;
    readonly Action<string> say;
    readonly Func<List<AppItem>> store;
    readonly ProgressBar ramBar, cpuBar, diskBar, batBar;
    readonly TextBlock batText, batHint, ramText, ramHint, cpuText, cpuMode, heatText, heatTips, diskText, binText;
    readonly StackPanel ramApps, cpuApps, startRows;
    readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
    bool busy; int tick;

    T Get<T>(string n) where T : class { return win.FindName(n) as T; }

    public HealthView(Window w, Action<string, string, string, Action> ask, Action<string> say, Func<List<AppItem>> store)
    {
        win = w; this.ask = ask; this.say = say; this.store = store;
        ramBar = Get<ProgressBar>("RamBar"); cpuBar = Get<ProgressBar>("CpuBar"); diskBar = Get<ProgressBar>("DiskBar");
        ramText = Get<TextBlock>("RamText"); ramHint = Get<TextBlock>("RamHint"); cpuText = Get<TextBlock>("CpuText"); cpuMode = Get<TextBlock>("CpuMode");
        heatText = Get<TextBlock>("HeatText"); heatTips = Get<TextBlock>("HeatTips"); diskText = Get<TextBlock>("DiskText"); binText = Get<TextBlock>("BinText");
        ramApps = Get<StackPanel>("RamApps"); cpuApps = Get<StackPanel>("CpuApps"); startRows = Get<StackPanel>("StartRows");
        batBar = Get<ProgressBar>("BatBar"); batText = Get<TextBlock>("BatText"); batHint = Get<TextBlock>("BatHint");
        SetUpWeek(); Link("PowerButton","ms-settings:powersleep"); Link("StartupButton", "ms-settings:startupapps"); Link("StorageButton", "ms-settings:storagerecommendations");
        timer.Tick += delegate { if (win.WindowState != WindowState.Minimized) Update(false); };
        win.Activated += delegate { if (timer.IsEnabled) Slow(); if (listing) Starting(); }; // back from Settings: show the new switches
    }

    void Link(string button, string page)
    {
        Get<Button>(button).Click += delegate { try { Process.Start(new ProcessStartInfo(page) { UseShellExecute = true }); } catch { say("Windows Settings didn't open."); } };
    }

    public void Start() { tick = 0; timer.Start(); Update(true); Slow(); ShowWeek(); }
    public void Stop() { timer.Stop(); listing = false; ToWeek = false; }

    async void Update(bool rows)
    {
        if (busy) return;
        busy = true;
        try
        {
            var apps = store();
            var s = await Task.Run(() => { var r = Probe.Read(); AppIcons.Fill(r.Apps, apps); return r; });
            double pct = 100 * s.UsedGb / s.TotalGb;
            Level(ramBar, pct, 85);
            ramText.Text = s.UsedGb.ToString("0.0") + " of " + s.TotalGb.ToString("0.0") + " GB in use";
            ramHint.Text = pct < 70 ? "Plenty left." : pct < 85 ? "Busy, but fine." : "Nearly full. Close an app you don't need.";
            if (s.Cpu >= 0)
            {
                Level(cpuBar, s.Cpu, 85); cpuText.Text = s.Cpu.ToString("0") + "% busy";
                cpuApps.Children.Clear();
                var top = s.Apps.Where(a => a.Cpu >= 1).OrderByDescending(a => a.Cpu).ToList();
                cpuApps.MinHeight = Math.Max(cpuApps.MinHeight, 40 * top.Count); // it only grows, so the page below keeps still
                foreach (var a in top) cpuApps.Children.Add(Row(a.Icon, a.Name, a.Cpu.ToString("0") + "%", null));
                if (top.Count == 0) cpuApps.Children.Add(Soft("Nothing is working hard"));
            }
            string mode = Probe.PowerMode();
            cpuMode.Text = (mode == "" ? "Power mode: see Settings" : "Power mode: " + mode) + (ThisPc.Desktop ? "" : SystemParameters.PowerLineStatus == PowerLineStatus.Online ? " (charging or plugged in)" : " (on battery)");
            // Keep the list still while someone is pointing at it or using it with the keyboard.
            if (rows || ramApps.Children.Count == 0 || (++tick % 5 == 0 && !ramApps.IsMouseOver && !ramApps.IsKeyboardFocusWithin)) ShowApps(s);
        }
        catch (Exception e) { say("Broom couldn't check the device just now. Windows said: " + e.Message); }
        finally { busy = false; }
    }

    async void Slow()
    {
        try { await SlowNow(); } catch (Exception e) { say("Some of this page couldn't be checked. Windows said: " + e.Message); }
    }

    async Task SlowNow()
    {
        int slow = await Task.Run(() => Probe.Slowdowns());
        long bin = await Task.Run(() => Probe.RecycleBinBytes());
        var bat = await Task.Run(() => Battery.Read());
        if (ThisPc.Desktop) Get<Border>("BatCard").Visibility = Visibility.Collapsed; // no battery, so nothing to say
        else if (bat == null) { batText.Text = "Not available"; batHint.Text = "Windows gave no battery details."; batBar.Value = 0; }
        else
        {
            double health = Math.Min(100, 100 * bat.Full / bat.Design);
            batBar.Value = health; batBar.SetResourceReference(Control.ForegroundProperty, Colours.BarOf(health < 40 ? 2 : health < 60 ? 1 : 0));
            batText.Text = health.ToString("0") + "% of new";
            int now = Battery.Percent();
            batHint.Text = (health >= 80 ? "Normal. " : "") + (now >= 0 ? "Charged to " + now + "%. " : "") + (bat.Cycles > 0 ? "" + bat.Cycles + (bat.Cycles == 1 ? " full charge" : " full charges") + " used." : "")
                + "\n\n" + Battery.Explain(bat, health);
        }
        heatText.Text = slow == 0 ? "No slowdowns in 14 days" : slow < 0 ? "Windows' log couldn't be read." : "Slowed down in " + slow + (slow == 1 ? " hour" : " hours") + " of the last 14 days";
        heatTips.Text = slow > 0
            ? (ThisPc.Desktop ? "" : "Use a hard, flat surface. ") + ThisPc.HeatTip()
            : "Windows doesn't show fan speed or temperature here";
        ShowMonths();
        var c = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
        double free = c.AvailableFreeSpace / 1073741824.0, total = c.TotalSize / 1073741824.0;
        Level(diskBar, 100 * (total - free) / total, 85);
        diskText.Text = free.ToString("0") + " GB free of " + total.ToString("0") + " GB";
        binText.Text = bin < 0 ? "Recycle Bin: size not available" : bin == 0 ? "The Recycle Bin is empty." : "Recycle Bin: " + Size(bin);
    }

    // ---- the Startup tab

    bool listing; int lists;

    public async void Starting()
    {
        listing = true; int mine = ++lists;
        if (startRows.Children.Count == 0) startRows.Children.Add(Soft("Checking…"));
        try
        {
            var apps = store(); var start = await Task.Run(() => { var l = Probe.Startup(apps); AppIcons.Fill(l, apps); return l; }); Starters = start; Changed();
            if (mine != lists) return;
            ClassicStart(start);
        }
        catch (Exception e) { if (mine == lists) { startRows.Children.Clear(); startRows.Children.Add(Soft("Broom couldn't read the list. Choose Refresh to try again.")); } say("Windows said: " + e.Message); }
    }

    public void AskSwitch(StartupApp a)
    {
        bool on = !a.On; string extra = on ? "" : a.Name.Contains("OneDrive") ? " Your files don't sync until you open it." : a.Name == "Rainmeter" || a.Name == "TranslucentTB" || a.Name.StartsWith("Lively") ? " It's part of how the desktop looks, so that stays off until you open it." : "";
        ask((on ? "Start " : "Stop starting ") + a.Name + " with Windows?", (on ? "It opens when you sign in. Starting can take a little longer." : "It no longer opens when you sign in." + extra + " It stays installed, and you can turn it on again here.") + (a.ForAll ? "\n\nIt starts for everyone on this device, so Windows asks for your permission." : ""),
            on ? "Turn on" : "Turn off", delegate { Turn(a, on, true); });
    }

    async void Turn(StartupApp a, bool on, bool undo) // one app
    {
        string done = a.Name + (on ? " starts with Windows from now on." : " no longer starts with Windows.");
        string bad = await Task.Run(() => Probe.Switch(a, on)); if (bad == "") { Nap.Remove(a.Name); if (!on) Nap.Add(a.Name); } if (bad != "") say(bad); else if (undo) Offer.Make(done, "Undo", delegate { Turn(a, !on, false); }); else say(done);
        Starting();
    }

    // The battery health Broom noted, newest first.
    void ShowMonths()
    {
        var box = Get<StackPanel>("BatMonths"); box.Children.Clear(); var all = BatteryLog.Read(); if (all.Count == 0) return;
        all.Reverse();
        var head = Soft("Month by month"); head.Margin = new Thickness(0, 12, 0, 2); box.Children.Add(head);
        foreach (var m in all)
        {
            var d = new DockPanel { MinHeight = 28 }; d.Children.Add(new TextBlock { Text = m.Key.ToString("MMM yyyy"), Width = 84, VerticalAlignment = VerticalAlignment.Center });
            var v = new TextBlock { Text = m.Value.ToString("0") + "%", FontWeight = FontWeights.SemiBold, Width = 48, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(v, Dock.Right); d.Children.Add(v);
            var bar = new ProgressBar { Value = m.Value, Margin = new Thickness(0), VerticalAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(bar, "Battery health in " + m.Key.ToString("MMMM yyyy")); d.Children.Add(bar); box.Children.Add(d);
        }
        var foot = Soft(all.Count == 1 ? "One line a month, to see if it gets weaker" : all[0].Value < all[all.Count - 1].Value - 0.5 ? "Down " + (all[all.Count - 1].Value - all[0].Value).ToString("0") + " since " + all[all.Count - 1].Key.ToString("MMMM yyyy") + "." : "No drop since " + all[all.Count - 1].Key.ToString("MMMM yyyy") + "."); foot.Margin = new Thickness(0, 4, 0, 0); box.Children.Add(foot);
    }

    void ShowApps(Snapshot s)
    {
        ramApps.Children.Clear();
        ramApps.Children.Add(Soft("All " + s.Apps.Count + ", the biggest first. Scroll down to see them."));
        foreach (var a in s.Apps)
        {
            UIElement right = null; var app = a; string under = a.Lock != "" ? a.Lock : a.HasWindow ? "" : "In the background";
            if (a.Lock == "")
            {
                var b = new Button { Content = a.HasWindow ? "Close" : "End", MinWidth = 66, Style = (Style)win.FindResource("Small") };
                AutomationProperties.SetName(b, b.Content + " " + a.Name);
                b.Click += delegate { if (app.HasWindow) Confirm(app); else AskEnd(app, false, delegate { }); };
                right = b;
            }
            ramApps.Children.Add(Row(a.Icon, a.Name, Size(a.Memory), right, under));
        }
    }

    void Confirm(AppUse a) { Confirm(a, delegate { }); }

    public void Confirm(AppUse a, Action after)
    {
        ask("Close " + a.Name + "?", "The same as clicking its X. It can still ask you to save." + Once.Warning + "\n\nIf you're in a call or a class, you will leave it.", "Close it", delegate { CloseApp(a, after); });
    }

    // For an app without a window, or one that is stuck. There is nothing to ask politely, so Broom says what can be lost.
    public void AskEnd(AppUse a, bool stuck, Action after)
    {
        ask("End " + a.Name + "?", (stuck ? "It isn't responding, so Broom stops it right away. Unsaved work in it is lost." : "It runs in the background and has no window to close, so Broom stops it right away. What it's doing now is cut off, and anything unsaved is lost.")
            + "\n\nIt stays installed. It may start again by itself, or when you open it." + Once.Warning, "End it", delegate { EndApp(a, stuck, after); });
    }

    async void EndApp(AppUse a, bool stuck, Action after)
    {
        try
        {
            say("Ending " + a.Name + "…"); int left = await Task.Run(() => Probe.End(a.Name, stuck));
            say(left == -2 ? "Permission was not given, so part of " + a.Name + " still runs." : left < 0 ? a.Name + " has a window open now, so Broom left it alone. Choose Close." : left > 0 ? "Windows didn't let Broom end all of " + a.Name + "." : a.Name + " has ended.");
            while (busy) await Task.Delay(50);
            Update(true); if (left == 0) after();
        }
        catch (Exception e) { say("Broom couldn't end " + a.Name + ". Windows said: " + e.Message); }
    }

    async void CloseApp(AppUse a, Action after)
    {
        try { await CloseNow(a); after(); } catch (Exception e) { say("Broom couldn't close " + a.Name + ". Windows said: " + e.Message); }
    }

    async Task CloseNow(AppUse a)
    {
        say("Asking " + a.Name + " to close…");
        var closed = new List<int>(); int sent = AppWindows.AskToClose(a.Pids, closed);
        if (closed.Count > 0) { if (await Task.Run(() => Admin.Stop(closed, false)) == Admin.No) { say("Permission was not given, so " + a.Name + " is still open."); Update(true); return; } }
        else if (sent == 0) { say(a.Name + " had no open window to close."); Update(true); return; }
        bool open = true;
        for (int i = 0; i < 20 && open; i++)
        {
            await Task.Delay(250);
            var w = await Task.Run(() => AppWindows.Visible());
            open = a.Pids.Any(p => w.ContainsKey(p));
        }
        bool running = a.Pids.Any(Alive);
        say(open ? a.Name + " is still open. It may be asking you something, so look at its window."
            : running ? a.Name + "'s window is closed, but part of it still runs in the background. You can end it here." : a.Name + " is closed.");
        while (busy) await Task.Delay(50);
        Update(true);
    }

    static bool Alive(int pid) { return Probe.Alive(pid); }

    void Level(ProgressBar b, double value, double high) { b.Value = value; b.SetResourceReference(Control.ForegroundProperty, Colours.BarOf(value >= 95 ? 2 : value >= high ? 1 : 0)); }

    static string Size(long bytes) { return Folders.Text(bytes); }

    TextBlock Soft(string t) { return Colours.Paint(new TextBlock { Text = t, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }, "Soft"); }

    UIElement Row(ImageSource icon, string name, string value, UIElement right, string under = "", bool warn = false)
    {
        var d = new DockPanel { MinHeight = 40, LastChildFill = true };
        d.Children.Add(AppIcons.Tile(win, icon, name, name == "Windows and drivers" ? "\uE770" : "", 24));
        if (right != null)
        {
            var f = (FrameworkElement)right; f.Margin = new Thickness(12, 0, 0, 0); f.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(f, Dock.Right); d.Children.Add(f);
        }
        var v = new TextBlock { Text = value, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        DockPanel.SetDock(v, Dock.Right); d.Children.Add(v);
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        words.Children.Add(new TextBlock { Text = name, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = name });
        if (under != "") { var u = Soft(under); u.FontSize = 12; if (warn) Colours.Paint(u, "Care"); words.Children.Add(u); d.MinHeight = 46; }
        d.Children.Add(words);
        return d;
    }
}
