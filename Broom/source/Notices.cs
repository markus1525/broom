// Notifications. Two kinds, each with its own switch in Settings:
// 1. A long task is done while another window is in front.
// 2. A short look once a day. Off until the user turns it on. Windows' own Task Scheduler starts it, and it closes again by itself.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

// Choices in Settings: "name=value" lines in prefs.txt.
public static class Prefs
{
    public static string Get(string name, string otherwise)
    {
        string line = Notes.Read("prefs.txt").FirstOrDefault(l => l.StartsWith(name + "=")); return line == null ? otherwise : line.Substring(name.Length + 1);
    }
    public static bool Set(string name, string value) { return Notes.Write("prefs.txt", Notes.Read("prefs.txt").Where(l => !l.StartsWith(name + "=")).Concat(new[] { name + "=" + value }).ToList(), false); }
}

public class Notice { public DateTime When = DateTime.Now; public string Title = "", Text = "", Page = ""; }

public static class Notices
{
    const string File = "notices.txt", TaskName = "Broom daily look";
    static string Program { get { return Assembly.GetExecutingAssembly().Location; } }
    static string Clean(string s) { return s.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '); }

    // Newest first.
    public static List<Notice> Read()
    {
        var l = new List<Notice>(); DateTime when;
        foreach (string line in Notes.Read(File)) { string[] p = line.Split('\t'); if (p.Length == 4 && DateTime.TryParseExact(p[0], "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out when)) l.Add(new Notice { When = when, Title = p[1], Text = p[2], Page = p[3] }); }
        l.Reverse(); return l;
    }

    // The newest fifty are kept.
    static void Add(IEnumerable<Notice> more)
    {
        var all = Notes.Read(File).Concat(more.Select(n => string.Join("\t", new[] { n.When.ToString("s", CultureInfo.InvariantCulture), Clean(n.Title), Clean(n.Text), n.Page }))).ToList();
        Notes.Write(File, all.Skip(Math.Max(0, all.Count - 50)), false);
    }

    public static int Unread() { string seen = Prefs.Get("read", ""); return Read().Count(n => string.CompareOrdinal(n.When.ToString("s", CultureInfo.InvariantCulture), seen) > 0); }
    public static void MarkRead() { Prefs.Set("read", DateTime.Now.ToString("s", CultureInfo.InvariantCulture)); }

    // Windows has one switch for the notifications of every app. While it's off, nothing from Broom appears.
    public static bool Silent
    {
        get
        {
#if TEST
            if (System.IO.File.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "silent.txt"))) return true;
#endif
            try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\PushNotifications")) return k != null && 0.Equals(k.GetValue("ToastEnabled")); } catch { return false; }
        }
    }

    // Windows' protection against ransomware ("Controlled folder access") is on and doesn't know this Broom. Off unless someone turned it on. Broom only reads this.
    public static bool Guarded
    {
        get
        {
#if TEST
            return System.IO.File.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "guarded.txt"));
#else
            const string key = @"Windows Defender\Windows Defender Exploit Guard\Controlled Folder Access"; object on = null;
            foreach (string root in new[] { @"SOFTWARE\Policies\Microsoft\", @"SOFTWARE\Microsoft\" })
                try
                {
                    using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(root + key)) if (k != null && on == null) on = k.GetValue("EnableControlledFolderAccess");
                    using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(root + key + @"\AllowedApplications")) if (k != null && k.GetValueNames().Contains(Program, StringComparer.OrdinalIgnoreCase)) return false;
                }
                catch { }
            return on != null && on.ToString() == "1";
#endif
        }
    }

    // Compares with last time and looks at the free space. It only looks, and nothing leaves the device.
    public static List<Notice> Look()
    {
        var found = new List<Notice>(); var past = Read(); Func<string, int, bool> lately = (t, days) => past.Any(n => n.Title == t && (DateTime.Now - n.When).TotalDays < days);
        Action<string, string, string, int> add = delegate(string t, string text, string page, int days) { if (!lately(t, days)) found.Add(new Notice { Title = t, Text = text, Page = page }); };

        var apps = Catalog.Desktop(); var starts = Probe.Startup(Catalog.Remembered()).Where(s => s.On).ToList();
        var seen = new HashSet<string>(Notes.Read("seen.txt")); var now = apps.Select(a => "app\t" + a.Name).Concat(starts.Select(s => "start\t" + s.Name)).Distinct().ToList();
        if (seen.Count > 0)
        {
            foreach (var a in apps.Where(a => !seen.Contains("app\t" + a.Name)).Take(5))
            {
                Maker m; try { m = Makers.Of(a); } catch { m = new Maker(); }
                if (m.Level == Trust.Closer) add(a.Name + " looks suspicious", "It's new, and something about its company doesn't add up.", "Mine", 1);
                else add("New app: " + a.Name, "Made by " + (a.Publisher == "" ? "an unnamed company" : a.Publisher) + (m.Level == Trust.Confirmed ? ", confirmed." : ", not confirmed.") + " If you didn't install it, take a look.", "Mine", 1);
            }
            foreach (var s in starts.Where(s => !seen.Contains("start\t" + s.Name)).Take(5)) add(s.Name + " now starts with Windows", "Turn it off if you don't need it right after starting.", "Start", 1);
        }
        Notes.Write("seen.txt", now, false);

        var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)); double pct = 100.0 * d.AvailableFreeSpace / d.TotalSize;
        if (pct < 10) add("Storage is nearly full", Folders.Text(d.AvailableFreeSpace) + " is left. Broom can show you what to clear.", "Storage", 7);
        long junk = Cleaner.Scan().Where(j => !j.Bin).Sum(j => j.Bytes);
        if (junk > 1073741824) add("There are many temporary files", Folders.Text(junk) + " can be cleaned.", "Storage", 7);
        if (PagesView.SafetyDue) add("Time for the weekly safety check", "It takes a few seconds, and only looks.", "Safety", 7);
        if (found.Count > 0) Add(found);
        return found;
    }

    // A Windows notification. The small icon near the clock is only there as long as the notification needs it.
    static System.Windows.Forms.NotifyIcon icon;
    public static void Pop(string title, string text, Action click, Action gone)
    {
        Hide(); var i = icon = new System.Windows.Forms.NotifyIcon { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Program), Text = "Broom", Visible = true };
        var t = new System.Windows.Forms.Timer { Interval = 12000 }; Action end = delegate { t.Stop(); if (icon == i) Hide(); if (gone != null) gone(); };
        t.Tick += delegate { end(); }; i.BalloonTipClicked += delegate { if (click != null) click(); end(); }; t.Start();
        i.ShowBalloonTip(8000, title, text, System.Windows.Forms.ToolTipIcon.None);
    }
    public static void Hide() { if (icon != null) { icon.Visible = false; icon.Dispose(); icon = null; } }

    // "Broom.exe --check": what Task Scheduler starts once a day. No window, and it ends by itself.
    public static void Daily()
    {
        if (Prefs.Get("daily", "off") != "on") return;
        var found = Look(); if (found.Count == 0) return;
        var f = found[0];
        Pop(f.Title, f.Text + (found.Count > 1 ? " And " + (found.Count - 1) + " more in Broom." : ""), delegate { Process.Start(Program, "--open " + f.Page); }, System.Windows.Forms.Application.Exit);
        System.Windows.Forms.Application.Run();
    }

    internal static dynamic Service() { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")); s.Connect(); return s; }

    // Returns what Windows said when it didn't work, or "".
    public static string SetDaily(bool on)
    {
        try
        {
            dynamic service = Service(), root = service.GetFolder("\\");
            if (!on) { Prefs.Set("daily", "off"); if (HasTask()) root.DeleteTask(TaskName, 0); return ""; }
            dynamic t = service.NewTask(0); t.RegistrationInfo.Description = "Broom's short look once a day. Turn it off in Broom's settings.";
            t.Settings.StartWhenAvailable = true; t.Settings.DisallowStartIfOnBatteries = false; t.Settings.StopIfGoingOnBatteries = false; t.Settings.ExecutionTimeLimit = "PT10M";
            dynamic when = t.Triggers.Create(2); when.StartBoundary = DateTime.Today.AddHours(19).ToString("s", CultureInfo.InvariantCulture); when.DaysInterval = 1;
            dynamic run = t.Actions.Create(0); run.Path = Program; run.Arguments = "--check";
            root.RegisterTaskDefinition(TaskName, t, 6, null, null, 3); Prefs.Set("daily", "on");
            if (Notes.Read("seen.txt").Length == 0) Look(); // the first look only remembers what is here now
            return "";
        }
        catch (Exception e) { return e.Message; }
    }

    public static bool HasTask() { try { return Service().GetFolder("\\").GetTask(TaskName) != null; } catch { return false; } }
}
