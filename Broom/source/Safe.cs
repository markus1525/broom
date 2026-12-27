// The page Safety: gaps in Windows' own protection, odd things that start by themselves, changed internet settings, and a virus scan with ClamAV.
// The check only looks. Broom doesn't watch in the background, the antivirus on the device does that.
// Virus-like commands are never written out here, also not in the search patterns: an antivirus could take Broom for the virus.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

// Level: -1 is only information, 0 is fine, 1 is be careful, 2 is a real problem. Open: a page of Windows that helps. File: what to show in its folder.
public class Sure { public string Part = "", Title = "", Note = "", Open = "", File = "", App = "", Page = ""; public int Level = -1; public bool Start; public ImageSource Icon; public Browser From; }

public static class Safe
{
    public const string Guarding = "Windows' protection", Starting = "What starts by itself", Net = "Internet settings";
    static readonly string Windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
    static bool Has(string t, string p) { return Regex.IsMatch(t ?? "", p, RegexOptions.IgnoreCase | RegexOptions.Singleline); }

    public static List<Sure> Check(List<AppItem> apps, Action<double> tell)
    {
        tell(2); var l = Protection(); tell(25);
        var starts = Probe.Startup(apps); tell(45);
#if TEST
        string made = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "starts.txt"); // made-up startup apps: name, tab, command
        if (File.Exists(made)) starts = File.ReadAllLines(made).Select(x => x.Split('\t')).Select(x => new StartupApp { Name = x[0], On = true, Commands = { x[1] }, Path = x.Length > 2 ? x[2] : "" }).ToList();
#endif
        AppIcons.Fill(starts, apps); tell(80);
        foreach (var s in starts) { var o = Odd(s); if (o != null) l.Add(o); }
        if (!l.Any(x => x.Part == Starting && x.Level > 0)) l.Add(new Sure { Part = Starting, Level = 0, Title = "Nothing looks dangerous", Note = "Broom looked at " + starts.Count + (starts.Count == 1 ? " startup app" : " startup apps") });
        tell(90); l.AddRange(Internet()); tell(100);
        return l.OrderByDescending(x => x.Level).ToList(); // what needs a look comes first. OrderBy keeps the rest in order
    }

    // ---- Windows' own protection. What can't be read without an administrator is left out, never guessed.

    public static object Value(string key, string name) { try { using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) using (var k = b.OpenSubKey(key)) return k == null ? null : k.GetValue(name); } catch { return null; } }
    static Sure Row(bool ok, string good, string bad, string why, int level, string open) { return new Sure { Part = Guarding, Title = ok ? good : bad, Note = why, Level = ok ? 0 : level, Open = ok ? "" : open }; }
    static void Try(Action a) { try { a(); } catch { } }

    static List<KeyValuePair<string, int>> Named(string kind)
    {
        return PagesView.Ask(@"root\SecurityCenter2", kind, "displayName", "productState").Select(d => new KeyValuePair<string, int>((d["displayName"] ?? "").ToString(), Convert.ToInt32(d["productState"] ?? 0))).ToList();
    }
    static bool On(int state) { return (state & 0xF000) == 0x1000; }

    // From the list of protection apps that Windows keeps. With another one on, Defender is off, and that's fine. Null when the list is empty.
    public static Sure Antivirus(List<KeyValuePair<string, int>> all)
    {
        if (all.Count == 0) return null;
        var on = all.Where(x => On(x.Value)).ToList(); var fresh = on.Where(x => (x.Value & 0xF0) == 0).ToList(); string names = string.Join(", ", (fresh.Count > 0 ? fresh : on.Count > 0 ? on : all).Select(x => x.Key).Distinct());
        if (on.Count == 0) return Row(false, "", "No virus protection is on", names + " is on this device, but it's off", 2, "windowsdefender://threat");
        return Row(fresh.Count > 0, "Virus protection is on", "The virus list is old", fresh.Count > 0 ? names + " watches all the time" : names + " is on, but needs an update", 1, "windowsdefender://threat");
    }

    public static List<Sure> Protection()
    {
        var l = new List<Sure>();
        Try(() => {
            var a = Antivirus(Named("AntiVirusProduct"));
            if (a == null) // Windows Server keeps no such list
            {
                var d = PagesView.Ask(@"root\Microsoft\Windows\Defender", "MSFT_MpComputerStatus", "RealTimeProtectionEnabled", "AntivirusSignatureAge").FirstOrDefault();
                if (d != null && d["RealTimeProtectionEnabled"] != null) a = !(bool)d["RealTimeProtectionEnabled"] ? Row(false, "", "No virus protection is on", "Microsoft Defender doesn't watch now", 2, "windowsdefender://threat") : Row(Convert.ToInt64(d["AntivirusSignatureAge"] ?? 0) <= 7, "Virus protection is on", "The virus list is old", "Microsoft Defender", 1, "windowsdefender://threat");
            }
            if (a != null) l.Add(a);
        });
        Try(() => {
            object policy = Value(@"SOFTWARE\Policies\Microsoft\Windows\System", "EnableSmartScreen"), own = Value(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer", "SmartScreenEnabled");
            if (policy != null || own != null) l.Add(Row(policy != null ? !0.Equals(policy) : !own.ToString().Equals("Off", StringComparison.OrdinalIgnoreCase), "New apps are checked", "New apps aren't checked", "SmartScreen warns about apps nobody knows yet", 2, "windowsdefender://appbrowser"));
        });
        Try(() => {
            DateTime until; string paused = (Value(@"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", "PauseUpdatesExpiryTime") ?? "").ToString(); const System.Globalization.DateTimeStyles utc = System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal;
            bool wait = DateTime.TryParse(paused, System.Globalization.CultureInfo.InvariantCulture, utc, out until) && until > DateTime.UtcNow, off = 1.Equals(Value(@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate")) || 4.Equals(Value(@"SYSTEM\CurrentControlSet\Services\wuauserv", "Start"));
            l.Add(Row(!wait && !off, "Windows updates come by themselves", off ? "Windows doesn't update by itself" : "Windows updates are paused", off || !wait ? "Updates close gaps that viruses use" : "Until " + until.ToLocalTime().ToString("d MMM yyyy") + ". Updates close gaps that viruses use", 1, "ms-settings:windowsupdate"));
        });
        Try(() => {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); object said = shell.NameSpace(Path.GetPathRoot(Environment.SystemDirectory)).Self.ExtendedProperty("System.Volume.BitLockerProtection"); int lock_ = Convert.ToInt32(said ?? 0);
            if (lock_ == 1 || lock_ == 2 || lock_ == 3 || lock_ == 5) l.Add(Row(lock_ != 2 && lock_ != 5, "Your files are locked if someone steals this device", lock_ == 5 ? "The lock on your files is paused" : "A thief could read your files", "Device encryption, or BitLocker", 1, "ms-settings:deviceencryption"));
        });
        Try(() => {
            var others = Named("FirewallProduct").Where(x => On(x.Value)).Select(x => x.Key).ToList(); bool on = others.Count > 0;
            if (!on) { dynamic f = Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2")); int now = (int)f.CurrentProfileTypes; on = new[] { 1, 2, 4 }.Where(x => (now & x) != 0).All(x => (bool)f.FirewallEnabled[x]); }
            l.Add(Row(on, "The firewall is on", "The firewall is off", others.Count > 0 ? "From " + string.Join(", ", others) : "It stops others on the same network from reaching this device", 1, "windowsdefender://network"));
        });
        Try(() => { object v = Value(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State", "UEFISecureBootEnabled"); if (v != null) l.Add(Row(1.Equals(v), "Only real Windows can start", "Secure Boot is off", "Secure Boot stops viruses that start before Windows" + (1.Equals(v) ? "" : ". Some older devices can't use it"), 1, "windowsdefender://devicesecurity")); });
        Try(() => { object v = Value(@"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled"); if (v != null) l.Add(Row(1.Equals(v), "The core of Windows is shielded", "Core isolation is off", "Memory integrity keeps bad drivers out" + (1.Equals(v) ? "" : ". Some older devices can't use it"), 1, "windowsdefender://devicesecurity")); });
        return l;
    }

    // ---- what starts by itself

    static readonly string[] Shady = { Path.GetTempPath(), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp"), Path.Combine(Windows, "Temp"), Environment.GetEnvironmentVariable("PUBLIC") ?? "", Personal.DownloadFolder() };
    static string Full(string p) { try { return Path.GetFullPath(p); } catch { return p; } } // also writes out short names such as RUNNER~1

    // What a startup app runs says a lot. These are the ways known viruses come back after a restart. "" when nothing is wrong.
    public static string Danger(string command)
    {
        string c = Environment.ExpandEnvironmentVariables(command ?? "");
        const string gets = @"\b(curl|wget|iwr|irm|bitsadmin|certutil)\b|invoke.(web|rest)|bits.?transfer|net\.web.?client|down.?load.?(string|file|data)";
        const string runs = @"\bi.?e.?x\b|invoke.expr|start.process|\bsaps\b|[|&;]\s*[""'(]*(start|cmd|powershell|pwsh|cscript|wscript|call|[a-z]:\\|%|\$|\.\\)";
        if (Has(c, gets) && Has(c, runs) || Has(c, @"\b(ms.?hta|regsvr32|wscript|cscript|msiexec|rundll32)(\.exe)?\b.*(https?:|(java|vb)script:)")) return "It downloads something and runs it";
        if (Has(c, @"\b(powershell|pwsh)(\.exe)?\b.*\s[-/](e|ec|en[a-z]*)\s+[""']?[a-z0-9+/=]{16,}") || Has(c, @"from.?base.?64")) return "It hides what it runs";
        var files = Regex.Matches(c, @"[a-z]:\\[^""*?<>|]+?\.(exe|com|scr|pif|cmd|bat|dll|cpl|vbs|vbe|js|jse|wsf|hta|ps1|lnk)\b", RegexOptions.IgnoreCase).Cast<Match>().Select(m => m.Value).ToList();
        string first = c.Trim(); first = first.StartsWith("\"") ? first.Substring(1).Split('"')[0] : first.Split(' ')[0]; if (Has(first, @"^[a-z]:\\")) files.Add(first);
        if (files.Select(Full).Any(f => Shady.Where(s => s != "").Any(s => Leftovers.Inside(f, Full(s).TrimEnd('\\'))))) return "It runs from a folder where nothing should start from";
        return "";
    }

    static Sure Odd(StartupApp s)
    {
        var commands = s.Commands.ToList(); string file = s.Path, off = s.On ? "" : ". It's turned off now";
        if (file.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) try { string[] p = Makers.Target(file); file = p[0]; commands.Add("\"" + p[0] + "\" " + p[1]); } catch { } else if (commands.Count == 0 && file != "") commands.Add("\"" + file + "\"");
        if (file.Equals(System.Reflection.Assembly.GetExecutingAssembly().Location, StringComparison.OrdinalIgnoreCase)) return null; // Broom's own daily look
        var o = new Sure { Part = Starting, Title = s.Name, App = s.Name, Icon = s.Icon, File = file != "" && File.Exists(file) ? file : "" };
        string why = commands.Select(Danger).FirstOrDefault(x => x != "");
        if (why != null) { o.Level = s.On ? 2 : 1; o.Note = why + off + ". If you don't know it, turn it off"; o.Start = true; return o; }
        if (s.Made.Level == Trust.Closer) { o.Level = s.On && (s.Made.Why == "changed" || s.Made.Why == "blocked") ? 2 : 1; o.Note = (s.Made.Why == "changed" ? "Its file was changed after its company signed it" : s.Made.Why == "blocked" ? "Windows doesn't trust its signature any more" : "Something about its company doesn't add up") + off; o.Start = true; return o; }
        if (s.Made.Level == Trust.Confirmed || s.Company != "") return null;
        if (file != "" && Path.IsPathRooted(file) && !File.Exists(file)) { o.Note = "Its program is gone, so it does nothing"; return o; }
        if (file == "" && commands.Count == 0) return null; // a shortcut to a Store app or a page
        o.Note = file == "" ? "It runs a command of its own. Normal if you set it up yourself" : "It doesn't say who made it. Normal if you set it up yourself"; return o;
    }

    // ---- internet settings that some viruses change

    // Names the file "hosts" sends somewhere else. The device's own name is normal there.
    public static List<string> Sent(string hosts)
    {
        string me = Environment.MachineName.ToLowerInvariant(); var own = new[] { "localhost", "broadcasthost", "local", "kubernetes.docker.internal", "host.docker.internal", "gateway.docker.internal", me };
        return hosts.Split('\n').SelectMany(x => x.Split('#')[0].Split(new[] { ' ', '\t', '\r' }, StringSplitOptions.RemoveEmptyEntries).Skip(1)).Select(x => x.ToLowerInvariant().TrimEnd('.')).Where(x => !own.Contains(x) && !x.StartsWith(me + ".")).Distinct().ToList();
    }
    // Nobody sends these away for a good reason.
    public static List<string> Serious(List<string> names)
    {
        var big = new[] { "microsoft.com", "windowsupdate.com", "live.com", "google.com", "apple.com", "icloud.com", "paypal.com", "facebook.com", "instagram.com", "github.com", "virustotal.com", "malwarebytes.com", "bitdefender.com", "norton.com", "clamav.net", "avast.com", "kaspersky.com", "sophos.com", "mcafee.com", "eset.com" };
        var front = new[] { "", "www.", "accounts.", "login.", "mail.", "update.", "windowsupdate.", "download.", "definitionupdates.", "database." };
        return names.Where(n => big.Any(b => n.EndsWith(b) && front.Contains(n.Substring(0, n.Length - b.Length)))).ToList();
    }

    static List<Sure> Internet()
    {
        var l = new List<Sure>();
#if TEST
        string hosts = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-files", "hosts");
#else
        string hosts = Path.Combine(Environment.SystemDirectory, @"drivers\etc\hosts");
#endif
        Try(() => {
            if (!File.Exists(hosts)) return; var names = Sent(File.ReadAllText(hosts)); var bad = Serious(names);
            if (bad.Count > 0) l.Add(new Sure { Part = Net, Level = 2, Title = "Well-known websites are sent somewhere else", Note = string.Join(", ", bad.Take(5)) + ". This is in the file “hosts”. If you didn't do this, ask someone who knows Windows", File = hosts });
            else if (names.Count > 0) l.Add(new Sure { Part = Net, Title = names.Count + (names.Count == 1 ? " website is" : " websites are") + " sent somewhere else", Note = string.Join(", ", names.Take(3)) + (names.Count > 3 ? " and more" : "") + ". Normal if you or an app set it up", File = hosts });
        });
        Try(() => {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings"))
            {
                string by = k == null ? "" : 1.Equals(k.GetValue("ProxyEnable")) ? (k.GetValue("ProxyServer") ?? "").ToString() : ""; if (by == "" && k != null) by = (k.GetValue("AutoConfigURL") ?? "").ToString();
                if (by != "") l.Add(new Sure { Part = Net, Level = 1, Title = "Your internet goes through a proxy", Note = by + ". Normal for work, school or a VPN. If you don't know it, turn it off", Open = "ms-settings:network-proxy" });
            }
        });
        Try(() => {
            var pc = PagesView.Ask(@"root\cimv2", "Win32_ComputerSystem", "PartOfDomain").FirstOrDefault(); bool managed = pc != null && true.Equals(pc["PartOfDomain"]);
            using (var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) using (var root = b.OpenSubKey(@"SOFTWARE\Microsoft\Enrollments"))
                if (root != null) foreach (string id in root.GetSubKeyNames()) using (var k = root.OpenSubKey(id)) managed = managed || k != null && 1.Equals(k.GetValue("EnrollmentState")) && (k.GetValue("UPN") ?? "").ToString() != ""; // Windows has some of its own here, without a user
            if (managed) l.Add(new Sure { Part = Net, Level = 1, Title = "Work or school controls some settings", Note = "Normal for a device from work or school. If it's only yours, look at it and disconnect what you don't know", Open = "ms-settings:workplace" });
        });
        if (!l.Any(x => x.Level > 0)) l.Add(new Sure { Part = Net, Level = 0, Title = "Nothing sends your internet away", Note = "No proxy, not managed by others, no well-known website changed" });
        return l;
    }
}

// ---- the virus scan. ClamAV is a free scanner with an open list of known viruses. It's the user's own copy, Broom only starts it.

public static class Virus
{
    public const long Limit = 100000000; // ClamAV leaves bigger files out
    public static string Folder { get { return Notes.PathOf("Virus list"); } }
    public static string Scanner
    {
        get
        {
#if TEST
            var at = new[] { Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "clam") };
#else
            var at = new[] { Environment.GetEnvironmentVariable("ProgramW6432"), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) }.Where(x => !string.IsNullOrEmpty(x)).Select(x => Path.Combine(x, "ClamAV")).ToArray();
#endif
            return at.Select(x => Path.Combine(x, "clamscan.exe")).FirstOrDefault(File.Exists) ?? "";
        }
    }
    public static bool HasList { get { try { return Directory.GetFiles(Folder).Any(f => f.EndsWith(".cvd") || f.EndsWith(".cld")); } catch { return false; } } }

    // What Broom started and still runs. Closing Broom or pressing Stop ends it.
    static readonly List<Process> running = new List<Process>(); static bool stopped;
    public static void Begin() { lock (running) stopped = false; }
    public static void Stop() { lock (running) { stopped = true; foreach (var p in running) try { p.Kill(); } catch { } } }
    public static void Go() { lock (running) if (stopped) throw new OperationCanceledException(); }

    // The program works inside the folder of the virus list, so letters it can't read in a folder's name never matter.
    public static int Run(string program, string args, Action<string> line)
    {
        using (var p = new Process { StartInfo = new ProcessStartInfo(program, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, WorkingDirectory = Folder } })
        {
            lock (running) { if (stopped) throw new OperationCanceledException(); p.Start(); running.Add(p); }
            try
            {
                try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { } // the device stays quick meanwhile
                p.ErrorDataReceived += delegate { }; p.BeginErrorReadLine(); string l; while ((l = p.StandardOutput.ReadLine()) != null) line(l); p.WaitForExit();
            }
            finally { lock (running) running.Remove(p); try { if (!p.HasExited) p.Kill(); } catch { } }
            Go(); return p.ExitCode;
        }
    }

    // The newest list, at most once a day. Nothing about the user is sent. Without internet the old one stays.
    public static bool Refresh()
    {
        Directory.CreateDirectory(Folder); string done = Path.Combine(Folder, "checked.txt"); if (HasList && File.Exists(done) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(done)).TotalHours < 24) return true;
        File.WriteAllText(Path.Combine(Folder, "freshclam.conf"), "DatabaseMirror database.clamav.net\n");
        if (Run(Path.Combine(Path.GetDirectoryName(Scanner), "freshclam.exe"), "--config-file=freshclam.conf --datadir=. --stdout", x => { }) == 0) File.WriteAllText(done, "");
        return HasList;
    }

    // What can carry a virus: risky files in Downloads, Desktop and Documents, the main program of each app, and what starts by itself.
    public static List<FileInfo> Files(List<AppItem> apps)
    {
        var l = Personal.Risky(Limit, x => Go()); var more = new List<string>();
        foreach (var a in apps.Where(x => !x.IsStore)) { Go(); more.Add(Makers.FileOf(a)); } // Windows checks the ones from the Store itself
        foreach (var s in Probe.Startup(apps)) { Go(); string f = s.Path; if (f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) try { f = Makers.Target(f)[0]; } catch { } more.Add(f); }
        string kept = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Installer"); // Windows' own copies of installers, not programs that run. They took most of the time
        foreach (string f in more) try { if (f == "" || !Path.IsPathRooted(f) || Leftovers.Inside(f, kept)) continue; var i = new FileInfo(f); if (i.Exists && i.Length > 0 && i.Length <= Limit) l.Add(i); } catch { }
        return l.GroupBy(f => f.FullName, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).OrderBy(f => f.Length).ToList(); // small ones first, so the percentage moves from the start
    }

    // One line of ClamAV: "C:\a\b.zip: Name.Of.Virus FOUND". Gives the file and what was said about it.
    public static KeyValuePair<string, string> Read(string line) { int at = line.LastIndexOf(": "); return at < 0 ? new KeyValuePair<string, string>("", "") : new KeyValuePair<string, string>(line.Substring(0, at), line.Substring(at + 2)); }

    public class Result { public List<Choice> Bad = new List<Choice>(); public int Looked, Missed; }

    // Null when ClamAV couldn't work. Each scanner uses one core and about 1 GB of RAM, so only a device with enough of both runs more than one.
    public static Result Scan(List<FileInfo> files, Action<double> tell, string more = "")
    {
        var r = new Result(); if (files.Count == 0) return r;
        double used, gb; Probe.Ram(out used, out gb); int many = Math.Max(1, new[] { 4, (int)(gb / 7.4), Environment.ProcessorCount - 1, files.Count }.Min());
        var left = files.ToDictionary(f => f.FullName, StringComparer.OrdinalIgnoreCase); double total = files.Sum(f => f.Length + 20000.0), done = 0; bool broken = false;
        Action<int> one = delegate(int n)
        {
            string list = "files " + n + ".txt", at = Path.Combine(Folder, list); int mine = 0;
            try
            {
                File.WriteAllLines(at, files.Where((f, i) => i % many == n).Select(f => f.FullName), new UTF8Encoding(false));
                int code = Run(Scanner, "--database=. --file-list=\"" + list + "\" --no-summary --stdout" + more, delegate(string l)
                {
                    var x = Read(l);
                    lock (left)
                    {
                        FileInfo f; if (!left.TryGetValue(x.Key, out f)) return; left.Remove(x.Key); mine++; done += f.Length + 20000.0; bool bad = x.Value.EndsWith(" FOUND"); if (bad || x.Value == "OK" || x.Value == "Empty file") r.Looked++;
                        if (bad) r.Bad.Add(new Choice { Path = f.FullName, Name = f.Name, Note = Regex.Replace(x.Value, @"(\.UNOFFICIAL)? FOUND$", ""), Bytes = f.Length, When = f.LastWriteTimeUtc });
                        tell(100 * done / total);
                    }
                });
                lock (left) if (mine == 0 || code < 0 || code > 2) broken = true; // 0 is clean, 1 found something, 2 couldn't read some. Everything else is a crash
            }
            finally { try { File.Delete(at); } catch { } }
        };
        try { Task.WaitAll(Enumerable.Range(0, many).Select(n => Task.Factory.StartNew(() => one(n), TaskCreationOptions.LongRunning)).ToArray()); }
        catch (AggregateException e) { Go(); throw e.Flatten().InnerExceptions[0]; }
        r.Missed = files.Count - r.Looked; return broken && r.Bad.Count == 0 ? null : r; // what it found before a crash still counts
    }
}

// The one status on top of Safety, and the next step. The same words as Overview in the Mac's Safe.swift.
public static class Overview
{
    public const string Fine = "", Never = "never", Old = "old", Found = "found"; // the last virus scan

    // The saved line of the last scan starts with its day, as "26 Dec 2026, 1,234 files, no virus found".
    public static string LastScan(string line, DateTime now)
    {
        DateTime d; if (line == "") return Never; if (!line.Contains("no virus found")) return Found;
        return DateTime.TryParseExact(line.Split(',')[0], "d MMM yyyy", CultureInfo.CurrentCulture, DateTimeStyles.None, out d) && (now - d).TotalDays <= 31 ? Fine : Old;
    }

    // Part is what the button does. "last" is the day of the last safety check, "check" is what came out since Broom was opened.
    public static Sure Of(int dangerous, IEnumerable<Sure> all, bool check, string last, string scan, bool clam, ICollection<string> done)
    {
        var odd = all.Where(x => x != null && x.Level > 0).GroupBy(x => x.Title + "|" + x.Note).Select(g => g.First()).ToList(); /* the safety check and the weak spots share some */ const string soFar = "Nothing to worry about so far";
        if (dangerous > 0) return new Sure { Level = 2, Title = dangerous == 1 ? "1 file looks dangerous" : dangerous + " files look dangerous", Note = "Next: don't open what the scan found. It's listed further down" };
        if (odd.Count > 0) return new Sure { Level = odd.Max(x => x.Level), Title = odd.Count == 1 ? "1 thing needs a look" : odd.Count + " things need a look", Note = "Next: read the coloured lines further down" };
        if (scan == Found) return new Sure { Level = 1, Title = "The last virus scan found something", Note = "Next: scan again to see if it's still there", Part = "scan" };
        if (!check) return new Sure { Title = last == "" ? "Not checked yet" : "Last checked on " + last, Note = "Next: start the safety check. It only looks", Part = "check" };
        if (scan != Fine) return new Sure { Level = 0, Title = soFar, Note = !clam ? "Next: get ClamAV, a free scanner, to look for viruses" : scan == Old ? "Next: scan for viruses again. The last scan is over a month old" : "Next: scan for viruses", Part = "scan" };
        var steps = new[] { new[] { "weak", "Next: look for weak spots, such as old apps and missing updates" }, new[] { "extensions", "Next: look at your browser extensions" }, new[] { "uses", "Next: see which apps may use the camera, microphone and screen" }, new[] { "wifi", "Next: check how your Wi-Fi is protected" } };
        foreach (var s in steps) if (!done.Contains(s[0])) return new Sure { Level = 0, Title = soFar, Note = s[1], Part = s[0] };
        return new Sure { Level = 0, Title = "Broom found nothing to worry about", Note = "That's no promise. Keep your antivirus on, and check again in a week" };
    }
}

public partial class PagesView
{
    Sure Over(bool clam, string last)
    {
        return Overview.Of(bad.Count, new[] { sure, weak, wifi, added, uses }.Where(l => l != null).SelectMany(l => l).Concat(new[] { one }), sure != null, LastSafety == DateTime.MinValue ? "" : LastSafety.ToString("d MMM yyyy"), Overview.LastScan(last, DateTime.Now), clam, Done());
    }
    void Status(bool can, bool clam, string last)
    {
        var s = Over(clam, last);
        Button next = s.Part == "" ? null : Small(s.Part == "check" || s.Part == "wifi" ? "Check" : s.Part != "scan" ? "Look" : clam ? "Scan" : "Get it", s.Note, delegate { if (s.Part == "check") AskSafety(); else if (s.Part == "scan") AskVirus(); else AskLook(s.Part); }); if (next != null) next.IsEnabled = can;
        var pic = Round(s.Level < 0 ? "\uEA18" : Colours.Sign(s.Level)); if (s.Level >= 0) { Colours.Paint((TextBlock)pic.Child, Colours.Of(s.Level)); pic.SetResourceReference(Border.BorderBrushProperty, Colours.Of(s.Level) + "Edge"); }
        Top(pic, s.Title, s.Note, next);
    }

    const string Getting = "Getting ClamAV…"; List<Sure> sure; List<Choice> bad = new List<Choice>(); string working = ""; double workAt; ProgressBar workBar; TextBlock workText;

    // Runs something long for this page. Its bar is there again after a look at another page.
    async Task<T> Work<T>(string line, Func<Action<double>, T> todo)
    {
        working = line; workAt = -1; if (At == "") At = Part(line); Mine(); Changed(); int shown = -1;
        var p = new Progress<int>(x => { if (working != line) return; workAt = x; Bar(); }) as IProgress<int>;
        try { return await Task.Run(() => todo(x => { int now = (int)x; if (now != shown) { shown = now; p.Report(now); } })); } finally { working = ""; At = ""; Changed(); }
    }
    void Bar() { Changed(); if (workBar == null) return; workBar.IsIndeterminate = workAt < 0 && Motion.On; workBar.Value = Math.Max(0, workAt); workText.Text = working + (workAt < 0 ? "" : " " + workAt.ToString("0") + "%"); }
    void Mine() { if (shown != "Safety") return; var pane = Get<ScrollViewer>("More"); double at = pane.VerticalOffset; Show("Safety"); pane.UpdateLayout(); pane.ScrollToVerticalOffset(at); }
    // Down to the newest list, so nobody has to look for it under all the rows.
    void Down() { Mine(); if (shown != "Safety" || fresh == null) return; var pane = Get<ScrollViewer>("More"); pane.UpdateLayout(); pane.ScrollToVerticalOffset(pane.VerticalOffset + fresh.TranslatePoint(new Point(0, 0), pane).Y); }
    bool Free() { if (working == "") return true; go("Safety"); say("Broom is still busy with this. You can stop it."); return false; }

    void SafetyPage()
    {
        workBar = null; if (House.On) { HouseSafety(); return; } bool can = working == "", clam = Virus.Scanner != ""; int needs = sure == null ? 0 : sure.Count(x => x.Level > 0); string last = Prefs.Get("virusscan", "");
        Status(can, clam, last);
        var look = Small(sure == null ? "Check" : "Check again", "Start the safety check", delegate { AskSafety(); }); look.IsEnabled = can;
        Row("\uEA18", "Safety check", sure == null ? "Gaps in the protection, odd startup apps and changed settings" : needs == 0 ? "Nothing to worry about" : needs == 1 ? "1 thing needs a look. See below" : needs + " things need a look. See below", look, true);
        var spots = Small(weak == null ? "Look" : "Look again", "Look for weak spots", delegate { AskLook("weak"); }); spots.IsEnabled = can; Row("\uE785", "Weak spots", "Old apps, missing updates and unsafe settings", spots, true);
        var scan = Small(clam ? "Scan" : "Get it", clam ? "Scan for viruses" : "Get ClamAV", AskVirus); scan.IsEnabled = can;
        Row("\uEBE8", "Virus scan", !clam ? "Needs ClamAV, a free virus scanner" : last == "" ? "Not done yet" : last, scan, true);
        OnePart();
        var net = Small(wifi == null ? "Check" : "Check again", "Check the Wi-Fi", delegate { AskLook("wifi"); }); net.IsEnabled = can; Row("\uE701", "Wi-Fi check", "Warns you if the network is badly protected", net, true);
        var ext = Small(added == null ? "Look" : "Look again", "Look at browser extensions", delegate { AskLook("extensions"); }); ext.IsEnabled = can; Row("\uEA86", "Browser extensions", "What each one can read and change", ext, true);
        var track = Small("Show", "Show the privacy setting of each browser", ShowTrackers); track.IsEnabled = can; Row("\uE72E", "Tracker help", "Opens the right privacy setting in each browser", track, true);
        var who = Small(uses == null ? "Look" : "Look again", "Look at camera, microphone and screen", delegate { AskLook("uses"); }); who.IsEnabled = can; Row("\uE722", "Camera, microphone and screen", "Which apps may use them", who, true);
        Row("\uEB95", "App companies", "Finds apps that were changed, or that don't say who made them", Small("Check", "Check the companies of your apps", home.Companies), true);
        WeeklySafety();
        if (!can)
        {
            var d = new DockPanel(); var stop = Small("Stop", "Stop: " + working, delegate { Virus.Stop(); say("Stopping…"); }); DockPanel.SetDock(stop, Dock.Right); if (working != Getting) d.Children.Add(stop); // winget's own window has the say there
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; workText = new TextBlock { Name = "SafetyWork", FontWeight = FontWeights.SemiBold, FontSize = 14 }; workBar = new ProgressBar { Margin = new Thickness(0, 8, 0, 2) }; AutomationProperties.SetName(workBar, working); sp.Children.Add(workText); sp.Children.Add(workBar); d.Children.Add(sp);
            box.Children.Add(new Border { Style = (Style)win.FindResource("Card"), Child = d }); Bar();
        }
        if (bad.Count > 0) { Head("What the scan found"); foreach (var c in bad) Found(c); var maybe = Note("A scanner can be wrong, mostly about small free programs. Before you remove an app, let your antivirus look at the file too: choose Show, then right-click it."); maybe.Margin = new Thickness(0, 4, 12, 4); box.Children.Add(maybe); }
        Listed();
        var foot = Note("Broom only looks when you ask. It doesn't replace the antivirus on this device, which watches all the time."); foot.Margin = new Thickness(0, 8, 12, 8); box.Children.Add(foot);
    }

    void Result(ImageSource icon, string app, string title, string note, int level, params Button[] right)
    {
        var d = new DockPanel(); if (House.On && right.Any(x => x != null)) { var line = new WrapPanel { Margin = new Thickness(35, 7, 0, 2) }; foreach (var b in right.Where(x => x != null)) { b.Margin = new Thickness(0, 0, 8, 0); line.Children.Add(b); } DockPanel.SetDock(line, Dock.Bottom); d.Children.Add(line); } // a panel of House is narrow, so the buttons go under the words
        else foreach (var b in right.Where(x => x != null).Reverse()) { b.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(b, Dock.Right); d.Children.Add(b); }
        var pic = AppIcons.Tile(win, icon, app, app != "" ? "" : level < 0 ? "\uE946" : Colours.Sign(level), 34); d.Children.Add(pic); var name = new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, FontSize = 14, TextWrapping = TextWrapping.Wrap };
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) }; sp.Children.Add(name); var n = Note(note); n.Margin = new Thickness(0, 2, 0, 0); sp.Children.Add(n); d.Children.Add(sp);
        var card = new Border { Style = (Style)win.FindResource("Card"), Child = d }; if (level >= 0) Colours.Result(card, name, app == "" ? (TextBlock)((Grid)pic).Children[0] : null, level); box.Children.Add(card);
    }

    void Open(string address) { try { Process.Start(new ProcessStartInfo(address) { UseShellExecute = true }); } catch { say("Windows didn't open it."); } }
    Button ShowFile(string file, string name)
    {
        return Small("Show", "Show in its folder: " + name, delegate { try { Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "/select,\"" + file + "\"")); } catch { say("Windows didn't open the folder."); } });
    }

    void Shown(Sure s)
    {
        Result(s.Icon, s.App, s.Title, s.Note, s.Level, s.Page != "" ? Small(s.Page == "Mine" ? "Apps" : "App updates", (s.Page == "Mine" ? "Find on the page Apps: " : "App updates: ") + s.Title, delegate { if (s.Page == "Mine") Get<TextBox>("Search").Text = s.App; go(s.Page); }) : null, s.Start ? Small("Startup", "Startup apps: " + s.Title, delegate { go("Start"); }) : null, s.From != null ? Small(s.Part == Trackers && !s.From.Page.StartsWith("about:") ? "Copy and open" : "Open", (s.Part == Trackers ? "Open the privacy setting of " : "Open the extensions of ") + s.From.Name, delegate { OpenBrowser(s.From); }) : null, s.Open != "" ? Small("Open", "Open in Windows: " + (s.App == "" && s.Level < 0 ? s.Part : s.Title), delegate { Open(s.Open); }) : null, s.File != "" ? ShowFile(s.File, s.Title) : null);
    }

    void AskSafety(string title = "Start a safety check?")
    {
        if (!Free()) return; if (House.On) { AskGuards(title); return; }
        ask(title, "Broom looks at:\n•  the protection that's built into Windows\n•  what starts by itself\n•  internet settings that viruses like to change\n\nIt only looks. Nothing is changed, and nothing leaves the device.", "Start check", async delegate {
            if (!Free()) return; go("Safety"); Virus.Begin(); var apps = home.Known(); var began = DateTime.Now; string failed = ""; bool stopped = false;
            try { sure = await Work("Checking the safety…", t => Safe.Check(apps, x => { Virus.Go(); t(x); })); } catch (OperationCanceledException) { stopped = true; } catch (Exception e) { failed = e.Message; } if (!stopped && failed == "") { newest = "check"; SafetyDone(); }
            int n = sure == null ? 0 : sure.Count(x => x.Level > 0); Mine(); if (stopped) { say("Stopped. Nothing was changed."); return; } if (failed != "") { say("Broom couldn't check everything. Windows said: " + failed); return; }
            string text = n == 0 ? "Broom found nothing to worry about." : n == 1 ? "1 thing needs a look." : n + " things need a look."; home.Line("Safety", n == 0 ? "Nothing to worry about" : n + " to look at"); say(text); Finished("The safety check is done", text, began, "Safety");
        });
    }

    void AskVirus()
    {
        if (!Free()) return;
        if (Virus.Scanner == "") { GetScanner(); return; }
        ask("Scan for viruses?", "ClamAV looks inside:\n•  programs, installers, zip files and documents in Downloads, Desktop and Documents\n•  the main program of each app\n•  what starts by itself\n\nFirst it gets its newest virus list from the internet, about 110 MB the first time. Its website sees your internet address then, like any website. Your files stay on this device.\n\nIt can take 10 minutes or more, and needs 1 to 3 GB of RAM while it runs. You can go on using the device, and stop it any time.", "Scan", Scan);
    }

    void GetScanner()
    {
        if (!Updates.Ready) { ask("Get ClamAV?", "ClamAV is a free virus scanner with an open list of known viruses. Windows' own app installer, winget, isn't on this device, so Broom opens the website of ClamAV. Install it from there, then come back and scan.", "Open the website", delegate { Open("https://www.clamav.net/downloads"); }); return; }
        ask("Get ClamAV?", "ClamAV is a free virus scanner with an open list of known viruses. It's made by Cisco.\n\nA winget window opens and downloads it, about 220 MB. Windows asks for a Yes, because it's installed for everyone on this device. Broom starts it only when you ask for a scan, and you can remove it under Apps.", "Get it", async delegate {
            if (!Free()) return; Virus.Begin(); string failed = "";
            try { await Work(Getting, t => Updates.Start("install", "Cisco.ClamAV", true)); } catch (Exception e) { failed = " Windows said: " + e.Message; }
            Mine(); say(Virus.Scanner != "" ? "ClamAV is ready. You can scan now." : "ClamAV wasn't installed. If you chose No when Windows asked for permission, nothing changed." + failed);
        });
    }

    async void Scan()
    {
        if (!Free()) return; go("Safety"); Guardian = "virus"; Virus.Begin(); var apps = home.Known(); var began = DateTime.Now; Virus.Result r = null; string failed = ""; bool list = false, stopped = false; int closed = 0;
        try
        {
            list = await Work("Getting the newest virus list…", t => Virus.Refresh());
            if (list) { Personal.Closed = 0; var files = await Work("Finding the files…", t => Virus.Files(apps)); closed = Personal.Closed; r = await Work("Scanning for viruses…", t => Virus.Scan(files, t)); }
        }
        catch (OperationCanceledException) { stopped = true; } catch (Exception e) { failed = " Windows said: " + e.Message; }
        if (r != null)
        {
            bad = r.Bad; string files = r.Looked.ToString("N0") + (r.Looked == 1 ? " file" : " files"), text = (bad.Count == 0 ? "No known virus in " + files + "." : bad.Count == 1 ? "1 file looks dangerous." : bad.Count + " files look dangerous.") + (r.Missed > 0 ? " " + r.Missed + (r.Missed == 1 ? " file" : " files") + " couldn't be read." : "") + (closed == 0 ? "" : " Windows kept " + closed + (closed == 1 ? " folder" : " folders") + " closed.");
            Prefs.Set("virusscan", began.ToString("d MMM yyyy") + ", " + files + (bad.Count == 0 ? ", no virus found" : ", " + bad.Count + " found")); home.Line("Virus", bad.Count == 0 ? "No virus found" : bad.Count + " found"); Mine(); say(text); Finished("The virus scan is done", text, began, "Safety"); return;
        }
        Mine(); string end = stopped ? "Stopped. Nothing was changed." : !list ? "The virus list didn't arrive. Check the internet and try again." + failed : "ClamAV couldn't scan, so Broom can't say if there's a virus. Try again later." + failed; say(end); if (!stopped) Finished("The virus scan didn't finish", end, began, "Safety");
    }

    // The user's own files can go to the Recycle Bin here. A program of an app goes with the app.
    void Found(Choice c)
    {
        bool own = Personal.OwnFolders().Any(f => Leftovers.Inside(c.Path, f)); var app = own ? null : home.Known().FirstOrDefault(a => Leftovers.InAppFolder(a.Location) && Leftovers.Inside(c.Path, a.Location.TrimEnd('\\'))) ?? home.Known().FirstOrDefault(a => !a.IsStore && Makers.FileOf(a).Equals(c.Path, StringComparison.OrdinalIgnoreCase));
        Result(null, "", c.Name, c.Note + ", in " + Personal.Short(Path.GetDirectoryName(c.Path)) + (own ? "" : app != null ? ". It's part of " + app.Name : ". Let your antivirus look at it"), 2, ShowFile(c.Path, c.Name),
            own ? Small("Move to bin", "Move " + c.Name + " to the Recycle Bin", delegate { AskBad(c); }) : app != null ? Small("Remove app", "Remove " + app.Name + " on the page Apps", delegate { Get<TextBox>("Search").Text = app.Name; go("Mine"); }) : null);
    }

    void AskBad(Choice c)
    {
        if (!Free()) return;
        ask("Move " + c.Name + " to the Recycle Bin?", "The scanner calls it " + c.Note + ". A scanner can be wrong, so think about where you got the file.\n\nIt's in " + Personal.Short(Path.GetDirectoryName(c.Path)) + ". Empty the bin afterwards, and don't open the file.", "Move to Recycle Bin", async delegate {
            bool ok = false; var all = new List<Choice> { c }; try { var ready = Personal.Ready(all, all).Select(x => x.Path).ToList(); ok = ready.Count > 0 && (await Bin.Move(ready, new System.Windows.Interop.WindowInteropHelper(win).Handle, null, x => { })).Count > 0; } catch { }
            if (ok) bad.Remove(c); Mine(); if (ok) Offer.Make(c.Name + " is in the Recycle Bin. Empty it to be rid of it.", "Open Recycle Bin", delegate { Open("shell:RecycleBinFolder"); }); else say(c.Name + " wasn't moved. It changed or is in use, or your antivirus already took it.");
        });
    }
}
