// Broom: a small, friendly app remover. Runs without administrator rights.
// It starts each app's own uninstaller, then offers leftover folders for the Recycle Bin.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using System.Windows.Automation.Peers;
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
[assembly: AssemblyCompany("Markus")]
[assembly: AssemblyCopyright("Developed by Markus with love")]
[assembly: AssemblyVersion("2.4.0.0")]

public class AppItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;
    public string Name { get; set; }
    public string Publisher = "";
    public string Command = "";
    public string Location = "";
    public string IconPath = "";
    public string KeyPath = "";
    public RegistryHive Hive;
    public RegistryView View;
    public string Package = "";      // full name with version, Store apps only
    public string PackageName = "";  // short name, the same for every version
    public string Logo = "";
    public string AppId = "";
    public string Kind = "";         // how Windows says a Store app was signed
    public Maker Made = new Maker(); // what Broom found out about its company
    public long SizeKb;
    public bool Locked { get; set; }

    public List<string> Homes;       // folders its programs run from, worked out once
    public long Ram;                 // bytes in use right now
    public double Cpu;               // percent of the whole processor right now
    public string Usage { get { return Ram <= 0 ? "" : Folders.Text(Ram) + " RAM\n" + Cpu.ToString(Cpu < 10 ? "0.#" : "0") + "% processor"; } }
    public string Keep { get { return Locked ? "Better to keep: " + Why.Substring(0, 1).ToLowerInvariant() + Why.Substring(1) : ""; } }

    void Tell(string name) { if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(name)); }
    public void SetSize(long kb) { SizeKb = kb; Tell("Detail"); }
    public void SetUse(long ram, double cpu) { if (ram == Ram && cpu == Cpu) return; Ram = ram; Cpu = cpu; Tell("Usage"); }

    public void SetMaker(Maker m) { Made = m; foreach (string p in new[] { "Detail", "Level", "Symbol", "MakerLabel" }) Tell(p); }
    public string Level { get { return Made.Level.ToString(); } }
    public string Symbol { get { return Made.Level == Trust.Confirmed ? "\uE73E" : Made.Level == Trust.Closer ? "\uE7BA" : "\uE897"; } }
    public string Company { get { return Publisher != "" ? Publisher : Made.Signer; } }
    public string MakerLabel { get { return "Who made " + Name + ": " + Made.Text(Publisher); } }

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
            parts.Add(Made.Text(Publisher));
            if (SizeKb > 0) parts.Add(Folders.Text(SizeKb * 1024));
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
        "Microsoft.OutlookForWindows", "MSTeams", "Microsoft.ZuneMusic", "Microsoft.CommandPalette", "Clipchamp.Clipchamp",
        // Windows 10: Skype, Solitaire, Paint 3D, Print 3D, 3D Viewer, Mixed Reality Portal, Mobile Plans, OneNote for Windows 10, Xbox Console Companion, Tips, Films & TV
        "Microsoft.SkypeApp", "Microsoft.MicrosoftSolitaireCollection", "Microsoft.MSPaint", "Microsoft.Print3D", "Microsoft.Microsoft3DViewer", "Microsoft.MixedReality.Portal",
        "Microsoft.OneConnect", "Microsoft.Office.OneNote", "Microsoft.XboxApp", "Microsoft.Getstarted", "Microsoft.ZuneVideo" };

    static bool Has(string text, string pattern) { return Regex.IsMatch(text ?? "", pattern, RegexOptions.IgnoreCase); }

    // The companies that make PCs, each with its own help tools: the words in the names of those tools, how the device names its maker, and the app that brings the updates.
    // "B9ECED6F" and "E046963F" are the names ASUS and Lenovo use in the Microsoft Store. A word such as "Pegasus" must not count, and neither must "MSI" alone, the name of Windows' own setup files.
    // SVLoadSense, by Savitech, is a part of the sound on ASUS main boards.
    class Company { public string Name, Tools, Maker, Helper; }
    static readonly Company[] PcMakers = {
        new Company { Name = "HP", Tools = @"\bHP\b|\bHP |HP Inc|Hewlett|AD2F1837", Maker = @"^HP\b|Hewlett", Helper = "HP Support Assistant" },
        new Company { Name = "ASUS", Tools = @"\b(My)?ASUS|Armou?ry ?Crate|\bROG Live|\bAura (Service|Sync|Creator|Wallpaper)\b|GameSDK Service|\bSVLoadSense\b|\\LightingService\\|B9ECED6F", Maker = @"^ASUS", Helper = "Armoury Crate or MyASUS" },
        new Company { Name = "Dell", Tools = @"\bDell\b|\bDellInc\b|\bAlienware\b", Maker = @"^Dell\b|^Alienware", Helper = "Dell SupportAssist" },
        new Company { Name = "Lenovo", Tools = @"\bLenovo|E046963F|\bThinkPad\b|\bThinkVantage\b", Maker = @"^Lenovo", Helper = "Lenovo Vantage" },
        new Company { Name = "Acer", Tools = @"\bAcer\b|\bAcerIncorporated\b|\bPredatorSense\b|\bNitroSense\b", Maker = @"^Acer\b|^Gateway\b|^Packard Bell", Helper = "Acer Care Center" },
        new Company { Name = "MSI", Tools = @"Micro-?Star|\bMSI (Center|Dragon|Companion|True Color|Mystic|SDK|Driver|NBFoundation|Live Update|Gaming|Super Charger|Command)|\| MSI( \||$)|\bDragon Center\b|\\Program Files[^\\]*\\MSI\\", Maker = @"^MSI\b|^Micro-?Star", Helper = "MSI Center" },
        new Company { Name = "Gigabyte", Tools = @"\bGIGABYTE\b|\bGIGA-BYTE\b|\bAORUS\b", Maker = @"^Gigabyte|^GIGA-BYTE|^AORUS", Helper = "Gigabyte Control Center" },
        new Company { Name = "ASRock", Tools = @"\bASRock", Maker = @"^ASRock", Helper = "" },
        new Company { Name = "Samsung", Tools = @"\bSamsung (Settings|Update|Device Care|Security|Recovery|System|Magician|Control|Account Plugin)|SAMSUNGELECTRONICSCO.*(Settings|Update|DeviceCare|Security|Recovery)", Maker = @"^Samsung", Helper = "Samsung Update" },
        new Company { Name = "Razer", Tools = @"\bRazer (Synapse|Central|Chroma|Game Manager)", Maker = @"^Razer", Helper = "Razer Synapse" },
        new Company { Name = "Huawei", Tools = @"\bHuawei PC ?Manager|\bHwPCManager|\\Huawei\\PCManager", Maker = @"^Huawei", Helper = "Huawei PC Manager" },
        new Company { Name = "Honor", Tools = @"\bHONOR (PC ?Manager|Workstation)|\\HONOR\\PCManager", Maker = @"^Honor", Helper = "Honor PC Manager" },
        new Company { Name = "LG", Tools = @"\bLG (Control Center|Update|Smart Assistant|Power Manager|Gram|Glance|Security Guard|OSD)\b|\bLG ?Electronics", Maker = @"^LG\b", Helper = "" },
        new Company { Name = "Dynabook", Tools = @"\bdynabook\b|\bToshiba\b", Maker = @"^dynabook|^Toshiba", Helper = "" },
        new Company { Name = "Fujitsu", Tools = @"\bFujitsu\b", Maker = @"^Fujitsu", Helper = "" },
        new Company { Name = "VAIO", Tools = @"\bVAIO\b", Maker = @"^VAIO|^Sony", Helper = "" } };

    // Whose own tools these are: a maker of PCs, or of graphics cards. Empty for anything else.
    public static string Brand(string all)
    {
        if (Has(all, FanApps)) return ""; // made by MSI, but for every graphics card
        var c = PcMakers.FirstOrDefault(x => Has(all, x.Tools)); if (c != null) return c.Name;
        return Has(all, @"\bNVIDIA") ? "NVIDIA" : Has(all, @"\bAMD\b|\bAdvanced Micro Devices\b|\bRadeon\b|AdvancedMicroDevices") ? "AMD" : Has(all, @"\bIntel\b|\bAppUp\.") ? "Intel" : "";
    }

    public static bool MakesPcs(string brand) { return PcMakers.Any(x => x.Name == brand); }
    public static string MakerOf(string windowsSays) { var c = PcMakers.FirstOrDefault(x => Has((windowsSays ?? "").Trim(), x.Maker)); return c == null ? "" : c.Name; }
    public static string Helper(string brand) { var c = PcMakers.FirstOrDefault(x => x.Name == brand); return c == null ? "" : c.Helper; }

    // Apps that run the fans or the pump. PawnIO is the driver FanControl reads the sensors with.
    const string FanApps = @"\bAfterburner\b|\bRivaTuner\b";
    public static bool Cooling(string all) { return Has(all, FanApps + @"|\bCorsair\b|\biCUE|\bFan ?Control\b|Remi Mercier|\bPawnIO|\bNZXT\b|\bArgus Monitor\b|\bSpeedFan\b|\bL-Connect\b|\bMasterPlus\b|\bMasterCTRL\b"); }

    // The well-known virus scanners.
    public static bool Antivirus(string all) { return Has(all, @"bitdefender|\bKaspersky|\bMcAfee|\bNorton\b|\bSymantec\b|\bAvast\b|\bAVG\b|\bAvira\b|\bESET\b|\bMalwarebytes\b|\bSophos\b|\bTrend Micro\b|\bF-Secure\b|\bWebroot\b|\bPanda (Security|Dome)\b"); }

    // A path without the name of the Windows account, because an account can be called "Asus" or "HP" too.
    public static string NoUser(string path) { return Regex.Replace(path ?? "", @"^""?[a-z]:\\Users\\[^\\]+", "", RegexOptions.IgnoreCase); }

    // A name or company from a program file. Some makers forget to fill it in, which leaves "TODO: <File description>".
    public static string Named(string text) { string t = (text ?? "").Trim(); return Has(t, @"(?-i)^TODO:|^<.*>$") ? "" : t; }

    // Windows' own tools that only run something else. A file with the same name outside the Windows folder doesn't count.
    public static bool IsHost(string file)
    {
        return Has(file, @"^(.*\\)?(rundll32|cmd|wscript|cscript|powershell|mshta|conhost)(\.exe)?$")
            && (file.IndexOf('\\') < 0 || Leftovers.Inside(file, Environment.GetFolderPath(Environment.SpecialFolder.Windows)));
    }

    // The file that really runs: the script or library such a tool was given. Empty when that isn't clear.
    public static string Runs(string file, string args)
    {
        if (!IsHost(file)) return file;
        var full = Regex.Match(args ?? "", @"[a-z]:\\[^""]+?\.(cmd|bat|dll|vbs|js|exe|ps1|cpl)\b", RegexOptions.IgnoreCase);
        if (full.Success) return File.Exists(full.Value) ? full.Value : "";
        var bare = Regex.Match(args ?? "", @"^\s*""?([\w .\-]+\.dll)""?\s*,", RegexOptions.IgnoreCase);
        if (bare.Success)
            foreach (var place in new[] { Environment.SpecialFolder.System, Environment.SpecialFolder.SystemX86 })
            { string f = Path.Combine(Environment.GetFolderPath(place), bare.Groups[1].Value); if (File.Exists(f)) return f; }
        return "";
    }

    public static string LockReason(string name, string publisher, string package)
    {
        string all = name + " | " + publisher + " | " + package;
        if (Antivirus(all) || Has(all, @"defender|windows security")) return "Protects the device";
        string brand = Brand(all); if (MakesPcs(brand)) return "Made for this device";
        if (Cooling(all)) return "Runs the cooling";
        if (Has(all, @"\bintel\b|AppUp\.|realtek|\bDTS|synaptics|\belan\b|wacom|goodix|driver|chipset|firmware|nvidia|\bAMD\b|\bRadeon\b|dolby")) return "Sound, screen or driver";
        if (Has(name, @"^(google )?chrome\b|google drive|^zoom\b|^canva\b|^claude\b|onedrive|microsoft (office|365)")) return "Used every day";
        if (Has(name, @"\.NET|visual c\+\+|webview|runtime|redistributable")) return "Other apps need it";
        bool ms = Has(publisher, @"^microsoft") || Has(package, @"^(microsoft|windows|MSTeams)");
        if (ms && !Has(name, @"^powertoys") && !OptionalMicrosoft.Contains(package)) return "Part of Windows";
        return "";
    }

    public static List<AppItem> Desktop()
    {
        var list = new List<AppItem>();
        TryHive(list, RegistryHive.LocalMachine, RegistryView.Registry64);
        TryHive(list, RegistryHive.LocalMachine, RegistryView.Registry32);
        TryHive(list, RegistryHive.CurrentUser, RegistryView.Default);
        return list;
    }

    static void TryHive(List<AppItem> list, RegistryHive hive, RegistryView view) { try { ReadHive(list, hive, view); } catch { } }

    const string Root = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    static void ReadHive(List<AppItem> list, RegistryHive hive, RegistryView view)
    {
        using (var b = RegistryKey.OpenBaseKey(hive, view))
        using (var root = b.OpenSubKey(Root))
        {
            if (root == null) return;
            foreach (string sub in root.GetSubKeyNames())
                try { using (var k = root.OpenSubKey(sub)) if (k != null) ReadEntry(list, k, sub, hive, view); }
                catch { } // one unreadable entry must not hide the others
        }
    }

    static void ReadEntry(List<AppItem> list, RegistryKey k, string sub, RegistryHive hive, RegistryView view)
    {
        string name = Text(k, "DisplayName");
        string cmd = Text(k, "UninstallString");
        if (name == "" || cmd == "" || Text(k, "ParentKeyName") != "" || Text(k, "SystemComponent") == "1") return;
        if (list.Any(a => a.Name == name && a.Command == cmd)) return;
        long size; long.TryParse(Text(k, "EstimatedSize"), out size);
        var item = new AppItem {
            Name = name, Publisher = Text(k, "Publisher"), Command = cmd, Location = Text(k, "InstallLocation").Trim('"'),
            IconPath = Text(k, "DisplayIcon"), KeyPath = Root + "\\" + sub, Hive = hive, View = view, SizeKb = size };
        item.Why = LockReason(item.Name, item.Publisher, "");
        item.Locked = item.Why != "";
        item.Icon = Icons.FromDisplayIcon(item.IconPath);
        list.Add(item);
    }

    static string Text(RegistryKey k, string v) { object o = k.GetValue(v); return o == null ? "" : o.ToString().Trim(); }

    public static bool StillInstalled(AppItem a)
    {
        try
        {
            using (var b = RegistryKey.OpenBaseKey(a.Hive, a.View))
            using (var k = b.OpenSubKey(a.KeyPath)) return k != null && Text(k, "DisplayName") != "";
        }
        catch { return true; } // when unsure, never treat an app as gone
    }

    // The Store apps as they were last time, so the list appears at once. Locks are always worked out again.
    public static List<AppItem> Remembered() { return Notes.Read("store.txt").Select(FromLine).Where(a => a != null && Directory.Exists(a.Location)).ToList(); }

    public static void Remember(IEnumerable<AppItem> items)
    {
        Notes.Write("store.txt", items.Where(a => a.IsStore).Select(a => string.Join("|", new[] { a.Name, a.PackageName, a.Package, a.Location, a.Logo, a.AppId, a.SizeKb.ToString(), a.Publisher.Replace("|", " "), a.Kind })), false);
    }

    static AppItem FromLine(string line)
    {
        try
        {
            string[] p = line.Trim().Split('|');
            if (p.Length < 6 || p[0] == "" || p[2] == "") return null;
            var item = new AppItem { Name = p[0], PackageName = p[1], Package = p[2], Location = p[3], Logo = p[4], AppId = p[5] };
            if (p.Length > 6) long.TryParse(p[6], out item.SizeKb);
            if (p.Length > 8) { item.Kind = p[8]; item.Publisher = Makers.StoreName(p[7], p[2], p[1], p.Length > 9 ? p[9] : ""); }
            item.Why = LockReason(p[0], "", p[1]);
            item.Locked = item.Why != "";
            item.Icon = Icons.FromStoreLogo(p[3], p[4]) ?? Icons.FromWindows(p[5]);
            return item;
        }
        catch { return null; }
    }

    // Removes a Store app by its short name, because an update may have changed its version since the list was read.
    // 0 removed, 2 already gone, 1 not allowed.
    public static int RemoveStore(AppItem a)
    {
        string output;
        return RunPowerShell("try{$p=Get-AppxPackage -Name '" + a.PackageName + "' -ErrorAction Stop;if(-not $p){exit 2};$p|Remove-AppxPackage -ErrorAction Stop;exit 0}catch{exit 1}", out output);
    }

    // Works out the size of an app that didn't give one. Only looks inside the usual app folders.
    public static long Measure(AppItem a)
    {
        if (!a.IsStore && !Leftovers.InAppFolder(a.Location)) return 0;
        bool complete; long bytes = Folders.Bytes(a.Location, out complete);
        return complete && bytes > 0 ? Math.Max(1, bytes / 1024) : 0; // no size is better than a wrong one
    }

    // Null when Windows gave no answer.
    public static List<AppItem> Store()
    {
        const string script =
            "$ErrorActionPreference='SilentlyContinue';[Console]::OutputEncoding=[Text.Encoding]::UTF8;$n=@{};" +
            "Get-StartApps|?{$_.AppID -match '!'}|%{$f=($_.AppID -split '!')[0];if(-not $n[$f]){$n[$f]=@($_.Name,$_.AppID)}};" +
            "Get-AppxPackage|?{-not $_.IsFramework -and -not $_.NonRemovable -and $n[$_.PackageFamilyName]}|%{" +
            "$m=([xml](Get-Content -LiteralPath (Join-Path $_.InstallLocation 'AppxManifest.xml') -Raw -Encoding UTF8)).Package.Properties;" +
            "'{0}|{1}|{2}|{3}|{4}|{5}|0|{6}|{7}|{8}' -f $n[$_.PackageFamilyName][0],$_.Name,$_.PackageFullName,$_.InstallLocation,[string]$m.Logo,$n[$_.PackageFamilyName][1],([string]$m.PublisherDisplayName -replace '[|]',' '),$_.SignatureKind,$_.Publisher}";
        try
        {
            string output; RunPowerShell(script, out output);
            var list = output.Split('\n').Select(FromLine).Where(a => a != null).ToList();
            return list.Count == 0 ? null : list;
        }
        catch { return null; }
    }

    public static int RunPowerShell(string script, out string output)
    {
        var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
            "-NoProfile -NonInteractive -Command \"" + script + "\"") { // in plain text, so scripts here must not contain double quotes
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
        if (file == "" || !Path.IsPathRooted(file))
        {
            // Some apps only name a Windows tool, for example: cmd /c "C:\...\uninstall.cmd"
            var tool = Regex.Match(c, @"^""?(cmd|rundll32|wscript|cscript)(\.exe)?""?\s+(.+)$", RegexOptions.IgnoreCase);
            if (!tool.Success) return false;
            file = Path.Combine(Environment.SystemDirectory, tool.Groups[1].Value + ".exe"); args = tool.Groups[3].Value;
            // The script or library it names must still be there
            var target = Regex.Match(args, @"[a-z]:\\[^""]+?\.(cmd|bat|dll|vbs|js|exe)\b", RegexOptions.IgnoreCase);
            return target.Success && File.Exists(target.Value) && File.Exists(file);
        }
        return File.Exists(file);
    }
}

public static class Leftovers
{
    static readonly string[] Shared = {
        "microsoft", "windows", "windowsapps", "windows nt", "windows defender", "internet explorer", "google", "hp", "dell", "dell inc", "alienware", "lenovo", "acer", "acer incorporated", "msi", "micro-star", "gigabyte", "aorus", "asrock", "samsung", "razer", "huawei", "honor", "lg", "lg electronics", "toshiba", "dynabook", "fujitsu", "vaio", "sony", "amd", "ati", "ati technologies", "realtek", "nzxt", "asus", "asustekcomputer.inc", "nvidia", "nvidia corporation", "corsair", "intel", "common files", "packages", "temp", "programs", "bitdefender", "zoom", "claude",
        "canva", "adobe", "apps", "app", "application", "bin", "data", "cache", "system", "users", "public", "drivers", "fonts", "program files",
        "package cache", "microsoft office", "onedrive", "setup", "installer", "update", "updater", "local", "roaming", "default" };

    static IEnumerable<string> Bases()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        yield return local;
        yield return Path.Combine(local, "Programs");
        yield return Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        foreach (string b in Everyone()) yield return b;
    }

    // The folders for all people on this device. Changing something there needs an administrator.
    static IEnumerable<string> Everyone() { return new[] { Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }.Select(x => Norm(Environment.GetFolderPath(x))).Where(x => x != ""); }
    public static bool ForEveryone(string p) { return Everyone().Any(b => Inside(p, b)); }

    static IEnumerable<string> Used(IEnumerable<AppItem> apps) { return apps.SelectMany(o => new[] { o.Location, o.IconPath.Split(',')[0].Trim('"') }).Where(p => p.Length > 3 && p.IndexOfAny(Path.GetInvalidPathChars()) < 0 && Path.IsPathRooted(p)).Select(Norm).Where(p => p != ""); }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr safety, uint how, uint flags, IntPtr like);

    // The last look before the helper moves a folder with an administrator's rights. It trusts nothing it was told: only one plain folder below those for everyone, that no app on the list uses, and no link on the way.
    // The folders above it stay open in "held", so nobody can swap one for a link until the move is done. Read again by the helper, never taken from Broom's window.
    public static bool Safe(string path, List<IDisposable> held)
    {
        string p = Norm(path), b = Everyone().FirstOrDefault(x => Inside(p, x));
        if (b == null || p != path || Regex.IsMatch(p, @"~\d") || !InAppFolder(p) || Shared.Contains(Path.GetFileName(p).ToLowerInvariant())) return false;
        string at = b;
        foreach (string part in p.Substring(b.Length + 1).Split('\\'))
        {
            at += "\\" + part; if (at.Length == p.Length) break;
            var h = CreateFile(at, 1, 3, IntPtr.Zero, 3, 0x02200000, IntPtr.Zero); held.Add(h); // reads the folder itself, not what a link points to, and others can't rename or delete it
            if (h.IsInvalid || (File.GetAttributes(at) & FileAttributes.ReparsePoint) != 0) return false;
        }
        return (File.GetAttributes(p) & FileAttributes.ReparsePoint) == 0 && !Used(Catalog.Desktop()).Any(u => Inside(u, p) || Inside(p, u));
    }

    static string Norm(string p) { try { return Path.GetFullPath(p).TrimEnd('\\'); } catch { return ""; } }
    public static bool Inside(string child, string parent) { return (child + "\\").StartsWith(parent + "\\", StringComparison.OrdinalIgnoreCase); }

    // True for a folder that sits below one of the usual app folders, never for those folders themselves.
    public static bool InAppFolder(string folder) { return InAppFolder(folder, true); }

    public static bool InAppFolder(string folder, bool mustExist)
    {
        if (folder.Length < 4 || folder.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !Path.IsPathRooted(folder)) return false;
        string p = Norm(folder); var bases = Bases().Select(Norm).Where(b => b != "").ToList();
        return p != "" && (!mustExist || Directory.Exists(p)) && bases.Any(b => Inside(p, b)) && !bases.Any(b => Inside(b, p));
    }

    static string CleanName(string name)
    {
        string n = Regex.Replace(name, @"\(.*?\)", " ");
        n = Regex.Replace(n, @"\s+version\b.*$", "", RegexOptions.IgnoreCase);
        n = Regex.Replace(n, @"\s+(v?\d+(\.\d+)+|x64|x86|64-bit|32-bit)\b.*$", "", RegexOptions.IgnoreCase);
        return Regex.Replace(n, @"\s+", " ").Trim();
    }

    public static HashSet<string> Names(AppItem app) { string clean = CleanName(app.Name); return new HashSet<string>(StringComparer.OrdinalIgnoreCase) { clean, clean.Replace(" ", "") }; }
    public static string Publisher(AppItem app) { return Regex.Replace(app.Publisher, @",?\s+(inc|llc|ltd|gmbh|corporation|corp)\.?$", "", RegexOptions.IgnoreCase).Trim(); }

    // Only exact folder names in the usual app folders. Never looks in Documents, Desktop, Downloads or Pictures.
    public static List<string> Find(AppItem app, IEnumerable<AppItem> others)
    {
        var found = new List<string>();
        if (app.IsStore) return found; // Windows clears a Store app's own folder itself
        var names = Names(app); string pub = Publisher(app);
        var bases = Bases().Select(Norm).Where(b => b != "").Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var inUse = Used(others.Where(o => o != app)).ToList();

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
        bool complete; long total = Folders.Bytes(folder, out complete);
        return (complete ? "" : "At least ") + Folders.Text(total);
    }
}

public static class Icons
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint PrivateExtractIcons(string file, int index, int width, int height, IntPtr[] icons, uint[] ids, uint count, uint flags);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string path, IntPtr context, [MarshalAs(UnmanagedType.LPStruct)] Guid id, out IShellItemImageFactory item);
    [StructLayout(LayoutKind.Sequential)] struct PixelSize { public int cx, cy; }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(PixelSize size, int flags, out IntPtr bitmap); }

    // The picture Windows itself shows in Start, for Store apps that keep no picture in their own folder.
    public static ImageSource FromWindows(string appId) { return string.IsNullOrEmpty(appId) ? null : FromFile("shell:AppsFolder\\" + appId); }

    public static ImageSource FromFile(string place)
    {
        IntPtr h = IntPtr.Zero;
        try
        {
            IShellItemImageFactory item;
            SHCreateItemFromParsingName(place, IntPtr.Zero, typeof(IShellItemImageFactory).GUID, out item);
            if (item.GetImage(new PixelSize { cx = 96, cy = 96 }, 4, out h) != 0) return null; // 4 = icon only
            var src = Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            src.Freeze(); return src;
        }
        catch { return null; }
        finally { if (h != IntPtr.Zero) DeleteObject(h); }
    }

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
            PrivateExtractIcons(path, index, 96, 96, big, new uint[1], 1, 0); // 96 pixels stays sharp on a 150% screen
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

public partial class Broom
{
    readonly Window win;
    readonly ListBox list;
    readonly TextBox search;
    const string LockNote = "";
    readonly RadioButton tabHome, tabStorage, tabMine, tabStart, tabHealth, tabHistory;
    readonly HomeView home;
    readonly PagesView pages;
    readonly RadioButton[] more; // tabs whose page is built in Pages.cs
    readonly WrapPanel sort;
    bool resort = true; // put the next fresh reading in order, even while the mouse is over the list
    readonly HealthView health;
    readonly TextBlock empty, status, title, text, hint;
    readonly Grid sheet, main;
    readonly StackPanel left;
    readonly Button yes, no;
    List<AppItem> all = new List<AppItem>();
    readonly ObservableCollection<AppItem> rows = new ObservableCollection<AppItem>(); // what the list shows, in order
    string order = "name"; // name, size, ram, cpu or maker
    string level = "";     // which companies the list shows: all, or one kind of trust
    bool checking;
    bool measuring;
    readonly DispatcherTimer useTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
    int loads, watches; // each new load or wait makes the older ones stop
    Action onYes, onNo;

    T Get<T>(string n) where T : class { return win.FindName(n) as T; }

    Broom(string first)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Broom.xaml")) win = (Window)XamlReader.Load(s);
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        if (File.Exists(Path.Combine(dir, "Quicksand.otf"))) win.FontFamily = new FontFamily(new Uri(dir), "./#Quicksand, Segoe UI");
        list = Get<ListBox>("Apps"); list.ItemsSource = rows; search = Get<TextBox>("Search"); hint = Get<TextBlock>("SearchHint");
        tabMine = Get<RadioButton>("TabMine"); tabHealth = Get<RadioButton>("TabHealth");
        empty = Get<TextBlock>("Empty"); status = Get<TextBlock>("Status"); title = Get<TextBlock>("SheetTitle"); text = Get<TextBlock>("SheetText");
        sheet = Get<Grid>("Sheet"); main = Get<Grid>("Main"); left = Get<StackPanel>("Left"); yes = Get<Button>("SheetYes"); no = Get<Button>("SheetNo");

        search.TextChanged += delegate { hint.Visibility = search.Text == "" ? Visibility.Visible : Visibility.Hidden; Get<Button>("SearchClear").Visibility = search.Text == "" ? Visibility.Collapsed : Visibility.Visible; Show(); };
        Get<Button>("SearchClear").Click += delegate { search.Clear(); search.Focus(); };
        tabHistory = Get<RadioButton>("TabHistory"); sort = Get<WrapPanel>("Sort");
        tabHome = Get<RadioButton>("TabHome"); tabStorage = Get<RadioButton>("TabStorage"); tabStart = Get<RadioButton>("TabStart");
        foreach (var b in Get<WrapPanel>("MakerChips").Children.OfType<RadioButton>()) { var choice = b; b.Checked += delegate { level = (string)choice.Tag; Show(); if (rows.Count > 0) list.ScrollIntoView(rows[0]); }; }
        Get<Button>("MakerCheck").Click += delegate { AskMakers(); };
        more = new[] { "Pc", "Notices", "Account", "Settings", "About", "Updates", "Safety" }.Select(x => Get<RadioButton>("Tab" + x)).ToArray();
        var tabs = new[] { tabHome, tabStorage, tabMine, tabStart, tabHealth, tabHistory }.Concat(more).ToArray(); // in House the menu is hidden and Windows doesn't build it, so its buttons don't switch each other off
        foreach (var tab in tabs) { var on = tab; tab.Checked += delegate { foreach (var t in tabs) if (t != on && t.IsChecked == true) t.IsChecked = false; View(); }; }
        foreach (var b in sort.Children.OfType<RadioButton>()) { var choice = b; b.Checked += delegate { SortBy((string)choice.Tag); }; }
        win.Activated += delegate { if (Get<ScrollViewer>("More").IsVisible && sheet.Visibility != Visibility.Visible) pages.Renamed(); }; // back from Windows' settings
        useTimer.Tick += delegate { Use(); if (tabHome.IsChecked == true && win.WindowState != WindowState.Minimized) home.Now(); };
        win.Loaded += delegate { useTimer.Start(); };
        Get<Button>("OpenBin").Click += delegate { string e = Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "shell:RecycleBinFolder"); if (e != "") status.Text = e; };
        Action<string, string, string, Action> ask = delegate(string head, string body, string yesText, Action go) {
            Action hide = delegate { sheet.Visibility = Visibility.Collapsed; main.IsEnabled = true; Here.Focus(); };
            Open(head, body, yesText, "Cancel", delegate { hide(); go(); }, hide); yes.Style = (Style)win.FindResource("Primary");
        };
        asks = ask; Func<List<AppItem>> known = delegate { return all; }; // each load makes a new list, so this one never changes while it's read
        health = new HealthView(win, ask, Say, known);
        home = new HomeView(win, health, ask, Say, known, delegate { SortBy("size"); tabMine.IsChecked = true; }, delegate(string t) { Get<RadioButton>("Tab" + t).IsChecked = true; }, AskMakers);
        pages = new PagesView(win, home, (a, b, c, d) => { if (act == null) Say(""); ask(a, b, c, d); }, Say, // a new question: the old line goes, unless it has a button
            delegate(string t) { Get<RadioButton>("Tab" + t).IsChecked = true; }, Look);
        tabHome.Click += delegate { home.Front(); }; home.TellDone = Tell; win.Closed += delegate { Notices.Hide(); };
        Get<Button>("Refresh").Click += delegate { Reload(); };
        Get<Button>("OpenBackups").Click += delegate { string e = Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"" + RegistryLeft.BackupFolder + "\""); if (e != "") status.Text = e; };
        list.AddHandler(Button.ClickEvent, new RoutedEventHandler(delegate(object o, RoutedEventArgs e) {
            var b = e.OriginalSource as Button; var a = b == null ? null : b.Tag as AppItem;
            if (a == null) return;
            if (b.Content is DockPanel) About(a); else if (a.Locked) Warn(a); else Confirm(a);
        }));
        yes.Click += delegate { if (onYes != null) onYes(); };
        no.Click += delegate { if (onNo != null) onNo(); };
        win.PreviewKeyDown += delegate(object o, KeyEventArgs e) {
            if (sheet.Visibility == Visibility.Visible) { if (e.Key == Key.Escape && no.IsVisible && no.IsEnabled) { e.Handled = true; onNo(); } }
            else if (e.Key == Key.Escape && Listing && search.Text != "") { e.Handled = true; search.Clear(); }
            else if ((e.Key == Key.Escape || e.Key == Key.BrowserBack || e.Key == Key.System && e.SystemKey == Key.Left) && Back()) e.Handled = true;
            else if (e.Key == Key.F5) { e.Handled = true; Reload(); }
            else if (e.Key == Key.PageDown || e.Key == Key.PageUp)
            {
                var v = Listing ? Glide.Inside(list) : new[] { "Room", "Home", "Storage", "Startup", "Health", "More", "History" }.Select(x => Get<ScrollViewer>(x)).FirstOrDefault(x => x.IsVisible);
                if (v != null) { e.Handled = true; Glide.By(v, (e.Key == Key.PageDown ? 0.9 : -0.9) * v.ViewportHeight, 0.08); }
            }
            else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true; if (House.On) { Get<TextBox>("HouseSearch").Focus(); return; } if (tabHome.IsChecked == true && home.FocusFind()) return;
                if (!Listing) tabMine.IsChecked = true;
                search.Focus(); search.SelectAll();
            }
        };
        win.PreviewMouseDown += delegate(object o, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.XButton1 && sheet.Visibility != Visibility.Visible && Back()) e.Handled = true; };
        sheet.IsVisibleChanged += delegate { if (sheet.Visibility != Visibility.Visible) GiveBack(); }; calm.Tick += delegate { calm.Stop(); Stand(false); }; AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        SetUpHouse(); Offer.Make = SayWith; pages.Renew = Renew; win.Closing += delegate(object o, System.ComponentModel.CancelEventArgs e) { if (swapping) e.Cancel = true; }; Get<Button>("Act").Click += delegate { var go = act; Say(""); if (go != null) go(); };
        Bigger.Set(win, Prefs.Get("bigger", "off") == "on"); RestoreSize(); SortBy(order);
        win.Closing += delegate { SaveSize(); };
        // A file dropped anywhere on the window is scanned, after a question. It's never moved from where it is.
        win.AllowDrop = true; DragEventHandler over = delegate(object o, DragEventArgs e) { if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return; e.Effects = sheet.Visibility == Visibility.Visible ? DragDropEffects.None : DragDropEffects.Copy; e.Handled = true; };
        win.PreviewDragEnter += over; win.PreviewDragOver += over;
        win.PreviewDrop += delegate(object o, DragEventArgs e) { over(o, e); var files = e.Data.GetData(DataFormats.FileDrop) as string[]; if (files == null || e.Effects == DragDropEffects.None) return; win.Activate(); win.Dispatcher.BeginInvoke(new Action(delegate { pages.AskOne(files); })); };
        win.SourceInitialized += delegate { TitleBar(); Hide(true); };
        Motion.Wanted = Prefs.Get("motion", "on") == "on"; House.On = Prefs.Get("style", "") == "house"; Colours.Set(win, string.Join("", Notes.Read("look.txt")) == "light"); Glide.SetUp(win); Tips.SetUp(win); if (House.On) Frame();
        if (Motion.On && first == "Home") Get<Grid>("Cover").Visibility = Visibility.Visible; // opened from a notification: straight to the page
        win.Loaded += delegate { Load(""); Get<RadioButton>("Tab" + first).IsChecked = true; };
        bool shown = false; win.ContentRendered += delegate { if (shown) return; shown = true; Hide(false); Intro.Play(win, delegate { Listen(); if (!Handed() && first == "Home" && !home.Remind()) pages.Remind(); }); };
    }

    void Look(bool light) { Colours.Set(win, light); TitleBar(); home.Theme(); if (House.On) HouseView(); Notes.Write("look.txt", new[] { light ? "light" : "dark" }, false); }

    // A file that was dropped on Broom's icon. The new start writes its name down, and tells the window that's open to read it.
    // Waiting for the window to come to the front isn't enough: it may be there already, or Windows keeps it back. If a question is open, the file comes after it.
    void Listen()
    {
        HwndSource.FromHwnd(new WindowInteropHelper(win).Handle).AddHook(delegate(IntPtr h, int m, IntPtr a, IntPtr b, ref bool done) { if (Dropped != 0 && m == (int)Dropped) { done = true; Later(); } return IntPtr.Zero; });
        win.Activated += delegate { Handed(); }; sheet.IsVisibleChanged += delegate { if (!sheet.IsVisible) Later(); };
    }
    void Later() { win.Dispatcher.BeginInvoke(new Action(delegate { Handed(); }), DispatcherPriority.Background); }

    bool Handed()
    {
        var file = Notes.Read("scan.txt"); if (file.Length == 0 || sheet.Visibility == Visibility.Visible) return false;
        try { File.Delete(Notes.PathOf("scan.txt")); } catch { return false; } pages.AskOne(file); return true;
    }

    // A Windows notification when something long is done and another window is in front.
    void Tell(string head, string body, string page)
    {
        if (win.IsActive || Prefs.Get("tell", "on") != "on") return;
        Notices.Pop(head, body, delegate { if (win.WindowState == WindowState.Minimized) win.WindowState = WindowState.Normal; win.Activate(); if (sheet.Visibility != Visibility.Visible) Get<RadioButton>("Tab" + page).IsChecked = true; }, null);
    }

    // Broom itself gets newer. Nothing else can be started meanwhile, because the panel is in front.
    bool swapping;
    async void Renew(Release r)
    {
        if (home.Occupied) { Say("Broom is still busy. Try again when it's done."); return; }
        bool stop = false; string bad = null;
        Open("Updating to Broom " + r.Name, "Broom downloads it from GitHub and checks that nothing is damaged.", "", "Stop", null, delegate { stop = true; no.IsEnabled = false; }); Progress(0, "Downloading");
        Action<double> show = x => win.Dispatcher.BeginInvoke(new Action(delegate { if (!swapping && !stop) Progress(x, "Downloading"); }));
        try
        {
            await Task.Run(() => SelfUpdate.Get(r, show, () => stop)); swapping = true; no.Visibility = Visibility.Collapsed; text.Text = "The new version opens now, and this window closes. That can take a minute."; Progress(-1, "Opening Broom " + r.Name + "…");
            await Task.Run(() => SelfUpdate.Swap()); swapping = false; win.Close(); return;
        }
        catch (OperationCanceledException) { } catch (Exception e) { bad = e.Message; }
        swapping = false; no.IsEnabled = true; Action hide = delegate { sheet.Visibility = Visibility.Collapsed; main.IsEnabled = true; Here.Focus(); };
        if (bad == null) { hide(); Say("Stopped. Nothing was installed."); return; }
        Open("Broom wasn't updated", bad, "Open the page", "Close", delegate { hide(); try { Process.Start(new ProcessStartInfo(SelfUpdate.Page) { UseShellExecute = true }); } catch { Say("Windows didn't open the page. It's " + SelfUpdate.Page); } }, hide); yes.Style = (Style)win.FindResource("Primary");
    }

    // After the start: an update that just ended, or one that is waiting.
    async void After(int old)
    {
        bool hint = Prefs.Get("style", "") == ""; if (hint) Prefs.Set("style", "classic"); Action tell = delegate { SayWith((old == 0 ? "" : "Broom is now version " + SelfUpdate.Name + ". ") + "There is a second style now: House, with rooms and a cat that cleans.", "Try it", delegate { Choose(true); }); }; // told once, to who had Broom before
        if (old == 0) { if (hint) tell(); await Task.Run(() => SelfUpdate.Clean()); pages.CheckDaily(); return; }
        SelfUpdate.Ready(old); await Task.Run(() => SelfUpdate.Finish(old)); if (hint) { tell(); return; } Say("Broom is now version " + SelfUpdate.Name + ". Your settings and history are still here.");
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);

    // A new window is white until its first picture is ready, so Windows keeps it out of sight until then.
    void Hide(bool on) { int v = on ? 1 : 0; IntPtr h = new WindowInteropHelper(win).Handle; if (h != IntPtr.Zero) DwmSetWindowAttribute(h, 13, ref v, 4); }

    void TitleBar() { TitleBar(win); }
    public static void TitleBar(Window win)
    {
        IntPtr h = new WindowInteropHelper(win).Handle; if (h == IntPtr.Zero) return;
        int dark = Colours.Light ? 0 : 1, back = House.On ? (Colours.Light ? 0xFFFFFF : 0x62251C) : Colours.Light ? 0xF7EBE8 : 0x33120A; // blue, green, red
        DwmSetWindowAttribute(h, 20, ref dark, 4); DwmSetWindowAttribute(h, 35, ref back, 4);
    }

    RadioButton Here { get { return new[] { tabStorage, tabMine, tabStart, tabHealth, tabHistory }.Concat(more).FirstOrDefault(t => t.IsChecked == true) ?? tabHome; } }
    bool Listing { get { return tabMine.IsChecked == true; } }

    void SortBy(string by)
    {
        order = by; resort = true;
        var chip = sort.Children.OfType<RadioButton>().First(b => (string)b.Tag == by);
        if (chip.IsChecked != true) { chip.IsChecked = true; return; } // comes back here through Checked
        Show(); Use();
        if (rows.Count > 0) list.ScrollIntoView(rows[0]);
    }

    // Runs a step and turns any surprise into a message, so one bad file or registry entry can't close Broom.
    async void Guard(Func<Task> step)
    {
        string bad = null;
        try { await step(); } catch (Exception e) { bad = e.Message; }
        if (bad != null) Trouble(bad);
    }

    void Trouble(string bad)
    {
        watches++;
        if (sheet.Visibility == Visibility.Visible) Open("Something went wrong", "Broom stopped this step to be safe. Windows said: " + bad, "", "Back to the list", null, delegate { Close(""); });
        else status.Text = "Something went wrong, so Broom stopped that step. Windows said: " + bad;
    }

    void Reload() { if (more.Contains(Here)) View(); else if (tabHome.IsChecked == true) home.AskScan(""); else if (tabStorage.IsChecked == true) home.Again(); else if (tabStart.IsChecked == true) health.Starting(); else if (tabHealth.IsChecked == true) health.Start(); else if (tabHistory.IsChecked == true) ShowHistory(); else Load(""); }

    void Load(string message)
    {
        int mine = loads + 1;
        Guard(async () => { try { await LoadNow(message); } catch { if (mine == loads) Loading(100, ""); throw; } }); // or the bar, and a check that waits for the list, would never end
    }

    async Task LoadNow(string message)
    {
        int mine = ++loads;
        Loading(10, message == "" ? "Looking for apps…" : message);
        var desktop = await Task.Run(() => Catalog.Desktop());
        var old = await Task.Run(() => Catalog.Remembered());
        if (mine != loads) return;
        desktop = Reuse(desktop); old = Reuse(old);
        all = desktop.Concat(old).ToList(); Show();
        Loading(30, message == "" ? "Looking for Store apps…" : message);

        var store = await Task.Run(() => Catalog.Store());
        if (mine != loads) return;
        bool failed = store == null;
        if (failed) store = old;
        foreach (var a in store) { var b = old.FirstOrDefault(x => x.Package == a.Package); if (b != null && a.SizeKb == 0) a.SizeKb = b.SizeKb; }
        store = Reuse(store);
        all = desktop.Concat(store).ToList(); Show();
        if (tabHealth.IsChecked == true) health.Start();
        if (tabStart.IsChecked == true) health.Starting();
        var now = all; var made = await Task.Run(() => Makers.Known(now));
        if (mine != loads) return;
        if (!checking) { foreach (var x in made) x.Key.SetMaker(x.Value); ShowMakers(); Show(); }

        var unsized = all.Where(x => x.SizeKb == 0).ToList();
        for (int i = 0; i < unsized.Count; i++)
        {
            Loading(60 + 40.0 * i / unsized.Count, message != "" ? message : "Working out the size of " + unsized[i].Name + "…");
            var app = unsized[i]; long kb = await Task.Run(() => Catalog.Measure(app));
            if (mine != loads) return;
            if (kb > 0) app.SetSize(kb);
        }
        Loading(100, message != "" ? message : failed ? "Windows didn't list the Store apps this time. Choose Refresh to try again." : LockNote);
        if (message != "" && Listing) Say(message); health.ReadStart();
        if (order == "size") Show();
        if (!failed) Catalog.Remember(store);
    }

    // The thin bar under the lists. 100 hides it.
    double loading = 100; string loadLine = "";
    void Loading(double percent, string line)
    {
        loading = percent; loadLine = line;
        var bar = Get<ProgressBar>("TaskBar"); bar.Value = percent; bar.Visibility = Listing && percent < 100 ? Visibility.Visible : Visibility.Collapsed;
        if (Listing) status.Text = line + (percent < 100 && line.EndsWith("…") ? " " + percent.ToString("0") + "%" : "");
    }

    // Progress inside the panel on top. Below zero means Broom can't know how far it is, so the bar only moves.
    void Progress(double percent, string line)
    {
        var bar = Get<ProgressBar>("SheetBar"); Get<StackPanel>("SheetProgress").Visibility = Visibility.Visible;
        bar.IsIndeterminate = percent < 0; if (percent >= 0) bar.Value = percent;
        Get<TextBlock>("SheetStep").Text = percent < 0 ? line : line + " " + percent.ToString("0") + "%";
    }

    // What each app uses right now. Only while a list is open and in view.
    async void Use()
    {
        if (measuring || !Listing || win.WindowState == WindowState.Minimized || sheet.Visibility == Visibility.Visible) return;
        measuring = true;
        try
        {
            var items = all;
            var use = await Task.Run(() => AppUsage.Read(items));
            foreach (var a in items) { double[] u; if (use.TryGetValue(a, out u)) a.SetUse((long)u[0], u[1]); else a.SetUse(0, 0); }
            // Keep the rows still while someone is pointing at them or using them with the keyboard.
            // The first reading after choosing an order is always put in order, or the list would stay as it was.
            if ((order == "ram" || order == "cpu") && (resort || (!list.IsMouseOver && !list.IsKeyboardFocusWithin && !(House.On && shelves.IsMouseOver)))) Show();
            if (items == all && use.Count > 0 && (order != "cpu" || use.Values.Any(u => u[1] > 0))) resort = false; // processor use needs two readings
        }
        catch { } // tried again in three seconds
        finally { measuring = false; }
    }

    // Keeps the items already on screen when nothing about them changed, so the list doesn't flicker or lose a measured size.
    List<AppItem> Reuse(List<AppItem> fresh)
    {
        return fresh.Select(f => all.FirstOrDefault(p => p.Name == f.Name && p.Package == f.Package && p.Command == f.Command && p.KeyPath == f.KeyPath && p.Hive == f.Hive && p.View == f.View
            && p.Location == f.Location && p.Publisher == f.Publisher && p.Kind == f.Kind && p.IconPath == f.IconPath && (f.SizeKb == 0 || p.SizeKb == f.SizeKb)) ?? f).ToList();
    }

    RadioButton at; // the page on screen

    // Esc, Alt+Left and the back button of a mouse.
    bool Back() { if (House.On) return HouseBack(); return tabHome.IsChecked == true && home.Back() || tabStorage.IsChecked == true && home.BackFiles() || more.Contains(Here) && pages.Back(); }

    IInputElement opener; // what had the keyboard when a notice opened
    void GiveBack()
    {
        var to = opener as FrameworkElement; opener = null; if (to == null) return;
        win.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate { if (sheet.Visibility != Visibility.Visible && to.IsVisible && to.IsEnabled && (Keyboard.FocusedElement == null || Keyboard.FocusedElement == win || Keyboard.FocusedElement == search || Keyboard.FocusedElement == Here)) to.Focus(); }));
    }

    // One line about what just happened. It stands out for a few seconds, and screen readers say it.
    readonly DispatcherTimer calm = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
    void Say(string t)
    {
        Get<Button>("Act").Visibility = Visibility.Collapsed; act = null; status.Text = t; Stand(t != ""); if (t == "") return; calm.Stop(); calm.Start();
        if (!AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged)) return;
        var peer = UIElementAutomationPeer.CreatePeerForElement(status); if (peer != null) peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
    Action act;
    void SayWith(string t, string button, Action todo) { Say(t); act = todo; var b = Get<Button>("Act"); b.Content = button; b.Visibility = Visibility.Visible; }
    void Stand(bool on) { Colours.Paint(status, on || House.On ? "Cream" : "Soft"); status.FontSize = on ? 14 : 12; status.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal; }

    void View()
    {
        if (Here != at) { at = Here; calm.Stop(); Stand(false); Get<Button>("Act").Visibility = Visibility.Collapsed; act = null; }
        bool m = tabHome.IsChecked == true, h = tabHealth.IsChecked == true, c = tabStorage.IsChecked == true, s = tabStart.IsChecked == true, r = tabHistory.IsChecked == true, apps = Listing; string other = more.Contains(Here) ? Here.Name.Substring(3) : "";
        foreach (var x in new Dictionary<string, bool> { { "Home", m && !home.Checking }, { "Check", m && home.Checking }, { "Storage", c }, { "Startup", s }, { "Health", h }, { "History", r }, { "More", other != "" } })
        {
            var pane = Get<FrameworkElement>(x.Key); bool was = pane.Visibility == Visibility.Visible; pane.Visibility = x.Value ? Visibility.Visible : Visibility.Collapsed; if (x.Value && !was) Motion.Enter(pane);
        }
        if (apps && list.Visibility != Visibility.Visible) Motion.Enter(list);
        list.Visibility = apps ? Visibility.Visible : Visibility.Collapsed;
        Get<Border>("SearchBox").Visibility = sort.Visibility = Get<DockPanel>("MakerBar").Visibility = apps ? Visibility.Visible : Visibility.Collapsed;
        Get<DockPanel>("PageHead").Visibility = Get<Button>("Refresh").Visibility = m || c || other == "About" ? Visibility.Collapsed : Visibility.Visible; if (other != "" || r) Get<Button>("Refresh").Visibility = Visibility.Collapsed; // Home has its own heading and Scan button
        Get<TextBlock>("HeadTitle").Text = apps ? "Apps" : s ? "Startup" : h ? "Health" : r ? "History" : other == "Pc" ? "This Device" : other == "Updates" ? "App updates" : other;
        Get<TextBlock>("HeadNote").Text = s ? "Turn off what you don't need right after starting" : ""; Get<TextBlock>("HeadNote").Visibility = s ? Visibility.Visible : Visibility.Collapsed;
        if (apps) { resort = true; Use(); }
        Get<Button>("OpenBin").Visibility = r ? Visibility.Visible : Visibility.Collapsed;
        Get<Button>("OpenBackups").Visibility = r && Directory.Exists(RegistryLeft.BackupFolder) ? Visibility.Visible : Visibility.Collapsed;
        status.Text = LockNote;
        if (apps) Loading(loading, loadLine); else Get<ProgressBar>("TaskBar").Visibility = Visibility.Collapsed;
        home.Bar(c); if (c) home.OpenStorage(); if (m) { home.Now(); home.States(); }
        health.Stop(); if (h) health.Start(); if (s) health.Starting();
        if (r) ShowHistory(); if (other != "") pages.Show(other); pages.Bell();
        Show(); if (House.On) HouseView();
    }

    // ---- who made the apps

    void AskMakers()
    {
        if (checking) { status.Text = "Broom is still checking the companies."; return; }
        Open("Check who made your apps?", "Broom checks the digital signature of each app, which proves who made it:\n\n•  Confirmed: the company is proven\n•  Unknown: no proof. Common for small free apps\n•  Suspicious: something doesn't add up\n\nIt only looks, and nothing leaves the device. It isn't a virus scan. Your antivirus does that.", "Check them", "Cancel",
            delegate { sheet.Visibility = Visibility.Collapsed; main.IsEnabled = true; tabMine.Focus(); Guard(CheckMakers); }, delegate { sheet.Visibility = Visibility.Collapsed; main.IsEnabled = true; tabMine.Focus(); });
        yes.Style = (Style)win.FindResource("Primary");
    }

    async Task CheckMakers()
    {
        var began = DateTime.Now; var button = Get<Button>("MakerCheck"); checking = true; button.IsEnabled = false; button.Content = "Checking…";
        try
        {
            while (loading < 100) await Task.Delay(200); // the list of apps is still filling
            var apps = all; int n = 0;
            foreach (var a in apps)
            {
                var app = a; Loading(Math.Min(99, 100.0 * n++ / apps.Count), "Checking who made " + a.Name + "…");
                a.SetMaker(await Task.Run(() => { try { return Makers.Of(app); } catch { return new Maker { Level = Trust.Unknown, Why = "nofile" }; } }));
            }
            await Task.Run(() => Makers.Remember(apps));
        }
        finally { checking = false; button.IsEnabled = true; Loading(100, LockNote); ShowMakers(); Show(); }
        int odd = all.Count(a => a.Made.Level == Trust.Closer);
        loadLine = odd == 0 ? "Checked. Nothing suspicious." : odd + " suspicious. Click the company to see why."; if (Listing) status.Text = loadLine;
        if ((DateTime.Now - began).TotalSeconds > 4) Tell("The company check is done", loadLine, "Mine");
    }

    void ShowMakers()
    {
        bool any = all.Any(a => a.Made.Level != Trust.NotChecked); var chips = Get<WrapPanel>("MakerChips");
        chips.Visibility = any ? Visibility.Visible : Visibility.Collapsed; Get<TextBlock>("MakerHint").Visibility = any ? Visibility.Collapsed : Visibility.Visible;
        if (!checking) Get<Button>("MakerCheck").Content = any ? "Check again" : "Check the companies";
        foreach (var b in chips.Children.OfType<RadioButton>())
        {
            string t = (string)b.Tag; int n = all.Count(a => t == "" || a.Level == t);
            b.Content = (t == "" ? "All " : t == "Closer" ? "Suspicious " : t == "NotChecked" ? "Not checked " : t + " ") + n;
            if (t == "NotChecked") { b.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed; if (n == 0 && level == t) ((RadioButton)chips.Children[1]).IsChecked = true; }
        }
    }

    // What Broom knows about the company behind one app, and what to do about it.
    void About(AppItem a)
    {
        string file = a.Made.File; Action hide = delegate { sheet.Visibility = Visibility.Collapsed; main.IsEnabled = true; search.Focus(); };
        Open("Who made " + a.Name + "?", Makers.Explain(a), file == "" ? "" : "Show its file", "Close", delegate {
            hide(); string e = Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "/select,\"" + file + "\""); if (e != "") status.Text = e; }, hide);
        yes.Style = (Style)win.FindResource(typeof(Button));
        if (file != "") left.Children.Add(new TextBlock { Text = "Checked file: " + file, Style = (Style)win.FindResource("Note") });
    }

    // The apps that fit the search and the chosen companies, in the chosen order.
    List<AppItem> Sorted()
    {
        string q = search.Text.Trim(); return all.Where(a => (level == "" || a.Level == level) && (q == "" || (a.Name + "\n" + a.Publisher + "\n" + a.Made.Signer).IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0))
            .OrderByDescending(a => order == "size" ? a.SizeKb : order == "ram" ? a.Ram : order == "cpu" ? a.Cpu : 0).ThenByDescending(a => order == "cpu" ? a.Ram : 0).ThenBy(a => order != "maker" ? "" : a.Company == "" ? "\uFFFF" : a.Company, StringComparer.CurrentCultureIgnoreCase).ThenBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    void Show()
    {
        string q = search.Text.Trim();
        if (!Listing) { empty.Visibility = Visibility.Collapsed; Rooms(); return; }
        var shown = Sorted();
        Arrange(shown);

        empty.Visibility = shown.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (House.On) { empty.Visibility = list.Visibility = Visibility.Collapsed; Rooms(); }
        empty.Text = all.Count == 0 ? "Looking for apps…" : q != "" ? "No app or company called “" + q + "” in this list" : level == "Closer" ? "No app looks suspicious" : "Nothing here";
    }

    // Moves only the rows that changed place, because building every row again each few seconds is slow.
    void Arrange(List<AppItem> shown)
    {
        var keep = new HashSet<AppItem>(shown);
        for (int i = rows.Count - 1; i >= 0; i--) if (!keep.Contains(rows[i])) rows.RemoveAt(i);
        for (int i = 0; i < shown.Count; i++)
        {
            if (i < rows.Count && rows[i] == shown[i]) continue;
            int at = rows.IndexOf(shown[i]);
            if (at < 0) rows.Insert(i, shown[i]); else rows.Move(at, i);
        }
    }

    void ShowHistory()
    {
        var box = Get<StackPanel>("HistoryList"); box.Children.Clear();
        var items = History.Read();
        status.Text = items.Count > 0 ? "To get files back, restore them before the bin is emptied" : ""; Get<Button>("OpenBin").Visibility = items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (items.Count == 0) pages.Empty(box, "\uE81C", "Nothing removed yet", "Apps you remove show up here, with what Broom moved to the Recycle Bin", "Go to Apps", delegate { tabMine.IsChecked = true; });
        foreach (var r in items)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = r.Name, FontWeight = FontWeights.SemiBold, FontSize = 14, TextWrapping = TextWrapping.Wrap });
            string line = r.When.ToString("d MMM yyyy, HH:mm") + (r.SizeKb > 0 ? "  ·  " + Folders.Text(r.SizeKb * 1024) : "") + (r.Store ? "  ·  Store app" : "");
            sp.Children.Add(new TextBlock { Text = line, Style = (Style)win.FindResource("Note") });
            foreach (string f in r.Binned) sp.Children.Add(new TextBlock { Text = "Moved to the Recycle Bin: " + f, Style = (Style)win.FindResource("Note"), Margin = new Thickness(0, 6, 0, 0) });
            foreach (string f in r.Unlisted) sp.Children.Add(new TextBlock { Text = "Registry entry removed, copy saved: " + f, Style = (Style)win.FindResource("Note"), Margin = new Thickness(0, 6, 0, 0) });
            foreach (string f in r.Kept) sp.Children.Add(new TextBlock { Text = "Left in place: " + f, Style = (Style)win.FindResource("Note"), Margin = new Thickness(0, 6, 0, 0) });
            var entry = new DockPanel(); var tile = AppIcons.Tile(win, History.IconOf(r.Name), r.Name, "", 38); tile.VerticalAlignment = VerticalAlignment.Top;
            entry.Children.Add(tile); entry.Children.Add(sp);
            box.Children.Add(new Border { Style = (Style)win.FindResource("Card"), Child = entry });
        }
    }

    void RestoreSize()
    {
        string[] p = string.Join("", Notes.Read("window.txt")).Split(' '); int w, h;
        if (p.Length != 4 || !int.TryParse(p[0], out w) || !int.TryParse(p[1], out h)) return;
        win.Width = Math.Max(win.MinWidth, Math.Min(w, SystemParameters.WorkArea.Width));
        win.Height = Math.Max(win.MinHeight, Math.Min(h, SystemParameters.WorkArea.Height));
        if (p[2] == "max") win.WindowState = WindowState.Maximized;
        if (new[] { "name", "size", "ram", "cpu", "maker" }.Contains(p[3])) order = p[3];
    }

    void SaveSize()
    {
        Rect r = win.WindowState == WindowState.Normal ? new Rect(0, 0, win.ActualWidth, win.ActualHeight) : win.RestoreBounds;
        if (r.IsEmpty) return;
        Notes.Write("window.txt", new[] { (int)r.Width + " " + (int)r.Height + " " + (win.WindowState == WindowState.Maximized ? "max" : "normal") + " " + order }, false);
    }

    void Open(string head, string body, string yesText, string noText, Action y, Action n)
    {
        title.Text = head; text.Text = body; left.Children.Clear(); Get<StackPanel>("SheetProgress").Visibility = Visibility.Collapsed;
        yes.Style = (Style)win.FindResource("Danger"); yes.Content = yesText; yes.Visibility = yesText == "" ? Visibility.Collapsed : Visibility.Visible; yes.IsEnabled = true;
        no.Content = noText; no.Visibility = noText == "" ? Visibility.Collapsed : Visibility.Visible;
        onYes = y; onNo = n; if (sheet.Visibility != Visibility.Visible) opener = Keyboard.FocusedElement; main.IsEnabled = false; Get<ScrollViewer>("LeftScroll").ScrollToTop(); if (sheet.Visibility != Visibility.Visible) Motion.Open(sheet, Get<Border>("SheetCard")); sheet.Visibility = Visibility.Visible;
        if (noText != "") no.Focus();
    }

    void Close(string message)
    {
        watches++; sheet.Visibility = Visibility.Collapsed; main.IsEnabled = true; search.Focus(); Load(message);
    }

    void Confirm(AppItem a)
    {
        Open("Remove " + a.Name + "?",
            a.IsStore ? "Windows removes the app and its settings. The Microsoft Store has it if you want it back."
                      : "The app's own uninstaller opens. Follow its steps, and click Yes if Windows asks. Broom then looks for leftovers.",
            "Remove", "Cancel", delegate { Guard(() => Remove(a)); },
            delegate { sheet.Visibility = Visibility.Collapsed; main.IsEnabled = true; search.Focus(); });
    }

    static string Risk(AppItem a)
    {
        if (a.PackageName == "Microsoft.WindowsStore") return "Without the Store you can't install or update Store apps, and it's hard to get back.";
        string brand = Catalog.Brand(a.Name + " | " + a.Publisher + " | " + a.PackageName);
        switch (a.Why)
        {
            case "Protects the device": return "It protects the device from viruses and unsafe websites. Without it, the device is less safe until other protection is on.";
            case "Made for this device": return brand + " made it for its own PCs and parts. " + (brand == "HP" ? "Special keys, updates or HP's help tools may stop working." : "Lights, sound, fan modes, special keys or updates may stop working.");
            case "Runs the cooling": return "It helps run the fans, the cooling pump or the lights. Without it, the device can get hotter or louder.";
            case "Sound, screen or driver": return brand == "NVIDIA" || a.Name.IndexOf("Radeon", StringComparison.OrdinalIgnoreCase) >= 0 || a.Name.StartsWith("AMD Software") ? "It belongs to the " + brand + " graphics. Games, the screen, recording or driver updates may stop working properly." : "Sound, touch, the screen or another part of the device may stop working properly.";
            case "Other apps need it": return "Other apps use it to run, so some of them may stop opening.";
            case "Used every day": return "It's one of the apps used every day here. You would have to install and set it up again to get it back.";
        }
        return "It belongs to Windows. Some parts of Windows may stop working, and an update may bring it back.";
    }

    // Needed apps: says what could break, and the button stays off until the box is ticked.
    void Warn(AppItem a)
    {
        Open("Remove " + a.Name + " anyway?", Risk(a) + "\n\nMost people should keep it.", "Remove", "Keep it", delegate { Guard(() => Remove(a, true)); },
            delegate { sheet.Visibility = Visibility.Collapsed; main.IsEnabled = true; search.Focus(); });
        var sure = new CheckBox { Content = new TextBlock { Text = "I understand, and I still want to remove it", TextWrapping = TextWrapping.Wrap }, Margin = new Thickness(4, 6, 8, 8) };
        AutomationProperties.SetName(sure, "I understand, and I still want to remove it");
        sure.Checked += delegate { yes.IsEnabled = true; }; sure.Unchecked += delegate { yes.IsEnabled = false; };
        left.Children.Add(sure); yes.IsEnabled = false;
    }

    // For an app whose own uninstaller is missing or broken: take its line out of Windows' list, then look for what it left.
    void ByHand(AppItem a, string why)
    {
        watches++;
        if (a.Locked) { Failed(a, why + " This app is too important to take apart by hand, so Broom left it alone. Installing it again usually repairs its uninstaller."); return; }
        Open("Remove " + a.Name + " by hand?", why + " Broom can take it off Windows' list of apps and then show you what it left behind. A copy of its entry is saved first. Close the app before you go on.",
            "Remove by hand", "Cancel", delegate { Guard(() => Forget(a)); }, delegate { Close(""); });
    }

    async Task Forget(AppItem a)
    {
        Open("Removing " + a.Name + "…", "Windows may ask for permission.", "", "", null, null);
        string entry = RegistryLeft.EntryOf(a);
        var gone = await Task.Run(() => RegistryLeft.Remove(new List<string> { entry }, a.Name));
        if (gone.Count == 0) { Failed(a, "Windows didn't allow it or permission wasn't given, so nothing changed."); return; }
        History.Removed(a);
        await Sweep(a);
    }

    async Task Remove(AppItem a, bool sure = false)
    {
        if (a.Locked && !sure) return;
        if (a.IsStore)
        {
            if (!Regex.IsMatch(a.PackageName, @"^[\w.\-]+$")) { Failed(a, "Its name looks unusual, so Broom left it alone."); return; }
            Open("Removing " + a.Name + "…", "This takes a few seconds.", "", "", null, null); Progress(-1, "Windows doesn't say how far it is.");
            int code = await Task.Run(() => Catalog.RemoveStore(a));
            if (code != 0 && code != 2) { Failed(a, "Windows didn't allow it. Close the app if it's open, then try again."); return; }
            if (code == 0) History.Removed(a);
            Catalog.Remember(all.Where(x => x != a)); // so the remembered list doesn't show it again
            Close(a.Name + (code == 0 ? " was removed." : " was already gone."));
            return;
        }
        string file, args;
        if (!Catalog.Split(a.Command, out file, out args)) { ByHand(a, "Its own uninstaller is missing."); return; }
        var tree = new ProcessTree(); int pid;
        string error;
        if (a.Hive == RegistryHive.LocalMachine && Once.On)
        {
            string said = await Task.Run(() => Once.Ask("uninstall", a.KeyPath, a.View.ToString())); if (said == null) { Failed(a, "Permission was not given, so nothing changed."); return; }
            error = int.TryParse(said, out pid) ? "" : Start(file, args, out pid);
        }
        else error = Start(file, args, out pid);
        if (error != "") { Failed(a, error); return; }
        tree.Follow(pid, file);
        await Watch(a, tree);
    }

    async Task Watch(AppItem a, ProcessTree tree)
    {
        int mine = ++watches, quiet = 0;
        Open("Waiting for " + a.Name + "'s uninstaller", "Finish the steps in its window. If Windows asks for your permission, the app can only be removed after a Yes.\n\nBroom notices by itself when it's gone.\n\nIf you changed your mind, close that window and choose Stop waiting.",
            "", "Stop waiting", null, delegate { Close(a.Name + " is still installed."); });
        Progress(-1, "Its own window shows how far it is.");
        while (await Task.Run(() => Catalog.StillInstalled(a)))
        {
            bool running = await Task.Run(() => tree.Busy());
            if (mine != watches) return;
            quiet = running ? 0 : quiet + 1;
            if (quiet == 8) // about 4 seconds without any part of the uninstaller running
            {
                title.Text = a.Name + " is still installed"; Get<StackPanel>("SheetProgress").Visibility = Visibility.Collapsed;
                text.Text = "Its uninstaller closed before it finished, or it didn't get permission from Windows. If one of its windows is still open, finish the steps there and Broom will notice.\n\nIf it's broken, Broom can remove the app by hand instead.";
                no.Content = "Back to the list";
                if (!a.Locked) { yes.Content = "Remove by hand"; yes.IsEnabled = true; yes.Visibility = Visibility.Visible; onYes = delegate { ByHand(a, "Its own uninstaller didn't finish."); }; }
                else text.Text = text.Text.Substring(0, text.Text.IndexOf("\n\n"));
            }
            await Task.Delay(500);
            if (mine != watches) return;
        }
        if (mine != watches) return;
        History.Removed(a);

        // Uninstallers often delete their last files after the app has left the list, so wait until they have closed.
        bool skip = false; quiet = 0;
        Open(a.Name + " is gone", "Its uninstaller is tidying up. Broom looks for leftovers when it's done.", "", "Look now", null, delegate { skip = true; }); Progress(-1, "Waiting for it to close.");
        for (int i = 0; i < 240 && quiet < 3 && !skip; i++) // two minutes at most
        {
            quiet = await Task.Run(() => tree.Busy()) ? 0 : quiet + 1;
            if (!skip) await Task.Delay(500);
        }
        if (!tree.Found && !skip) await Task.Delay(1500);
        await Sweep(a);
    }

    void Failed(AppItem a, string why) { watches++; Open(a.Name + " was not removed", why, "", "Back to the list", null, delegate { Close(""); }); }

    static string Start(string file, string args) { int pid; return Start(file, args, out pid); }

    static string Start(string file, string args, out int pid)
    {
        pid = 0;
        try
        {
            var p = Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(file) });
            try { if (p != null) pid = p.Id; } catch { } // Windows can hide this for programs with administrator rights
            return "";
        }
        catch (Win32Exception e) { return e.NativeErrorCode == 1223 ? "Permission was not given, so nothing changed." : "It could not start: " + e.Message; }
        catch (Exception e) { return "It could not start: " + e.Message; }
    }

    async Task Sweep(AppItem a)
    {
        Open(a.Name + " is gone", "Looking for leftovers…", "", "", null, null); Progress(0, "Reading the list of apps…");
        var now = await Task.Run(() => Catalog.Desktop());
        Progress(25, "Looking for folders…");
        var folders = await Task.Run(() => Leftovers.Find(a, now));
        var found = new List<string[]>();
        for (int i = 0; i < folders.Count; i++) { string f = folders[i]; Progress(40 + 30.0 * i / folders.Count, "Working out their size…"); string size = await Task.Run(() => Leftovers.Size(f)); found.Add(new[] { f, size }); }
        Progress(70, "Looking for shortcuts…");
        found.AddRange(await Task.Run(() => { try { return Shortcuts.Find(a, folders).Select(p => new[] { p, "Start menu shortcut" }).ToList(); } catch { return new List<string[]>(); } }));
        Progress(85, "Looking for registry entries…");
        found.AddRange(await Task.Run(() => RegistryLeft.Find(a, now).Select(p => new[] { p, "Registry entry, only settings" }).ToList()));
        Progress(100, "Done.");
        win.Activate();
        if (found.Count == 0) { Open(a.Name + " is gone", "It left nothing behind. All clean.", "", "Done", null, delegate { Close(a.Name + " was removed. All clean."); }); return; }
        bool registry = found.Any(f => RegistryLeft.Is(f[0])), files = found.Any(f => !RegistryLeft.Is(f[0]));
        Open(a.Name + " is gone", "It left these things behind. " + (files ? "Folders can hold settings, chats or saved files. Ticked ones go to the Recycle Bin." : "Tick what you don't need.")
                + (registry ? " Broom saves a copy of each registry entry first." : "") + " You can still get everything back.",
            "Remove ticked", "Keep them", null, delegate {
                foreach (var f in found) History.Leftover(a, f[0], false);
                Close(a.Name + " was removed. Its leftovers were kept.");
            });
        var boxes = new List<CheckBox>();
        foreach (var f in found)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = f[0], TextWrapping = TextWrapping.Wrap });
            sp.Children.Add(Colours.Paint(new TextBlock { Text = f[1], FontSize = 12 }, "Soft"));
            var c = new CheckBox { Content = sp, Tag = f[0], Margin = new Thickness(4, 6, 8, 8) };
            AutomationProperties.SetName(c, f[0]);
            RoutedEventHandler changed = delegate { yes.IsEnabled = boxes.Any(x => x.IsChecked == true); }; c.Checked += changed; c.Unchecked += changed;
            boxes.Add(c); left.Children.Add(c);
        }
        yes.IsEnabled = false;
        onYes = delegate {
            var ticked = boxes.Where(x => x.IsChecked == true).Select(x => (string)x.Tag).ToList();
            foreach (var x in boxes) if (x.IsChecked != true) History.Leftover(a, (string)x.Tag, false);
            Guard(() => Bin(a, ticked));
        };
    }

    async Task Bin(AppItem a, List<string> items)
    {
        Open("Cleaning up…", "Big folders can take a moment." + (Once.Ready ? "" : " Windows may ask for permission."), "", "", null, null); Progress(0, "Starting…");
        var keys = items.Where(RegistryLeft.Is).ToList(); int ok = 0;
        if (keys.Count > 0)
        {
            var gone = await Task.Run(() => RegistryLeft.Remove(keys, a.Name));
            foreach (string k in keys) History.Leftover(a, k, gone.Contains(k));
            ok += gone.Count;
        }
        if (items.Count > keys.Count)
        {
            var tell = new Progress<double>(p => Progress(p, "Moving to the Recycle Bin…")) as IProgress<double>;
            ok += (await global::Bin.Move(items.Except(keys).ToList(), new WindowInteropHelper(win).Handle, (f, gone) => History.Leftover(a, f, gone), x => tell.Report(x), true)).Count;
        }
        Close(a.Name + " was removed. " + ok + " of " + items.Count + (items.Count == 1 ? " leftover" : " leftovers") + " cleared." + (ok < items.Count ? (keys.Count > 0 && RegistryLeft.Refused ? " Permission was not given for the rest, so it's still there." : " The rest is still there. It's in use, or Windows had no permission to remove it.") : ""));
    }

    // "--report file" writes what Broom would do for every app. It changes nothing. Before the yes of the first start it refuses, unless "--agreed" follows: whoever types that gives the permission for this one report.
    static void Report(string file)
    {
        var o = new StringBuilder(); var desk = Catalog.Desktop();
        var store = Catalog.Store() ?? new List<AppItem>();
        foreach (var a in desk.Concat(store).OrderBy(x => x.Locked).ThenBy(x => x.Name))
        {
            if (a.SizeKb == 0) a.SizeKb = Catalog.Measure(a);
            string f = "", g = ""; bool ok = a.IsStore || Catalog.Split(a.Command, out f, out g);
            o.AppendLine((a.Locked ? "LOCKED    " : "REMOVABLE ") + a.Name + " | " + (a.Locked ? a.Why : a.IsStore ? "store " + a.Package : (ok ? f + " " + g : "NO SAFE COMMAND")) + " | icon " + (a.Icon != null) + " | " + (a.SizeKb > 0 ? Folders.Text(a.SizeKb * 1024) : "no size"));
            var m = Makers.Of(a); o.AppendLine("            company: " + m.Text(a.Publisher) + " | " + m.Level + " " + m.Why + " | says " + a.Publisher + " | " + (a.IsStore ? a.Kind : m.File));
            var folders = Leftovers.Find(a, desk);
            foreach (string p in folders) o.AppendLine("            folder: " + p);
            foreach (string p in Shortcuts.Find(a, folders)) o.AppendLine("            shortcut: " + p);
            foreach (string p in RegistryLeft.Find(a, desk)) o.AppendLine("            registry: " + p);
        }
        var starts = Probe.Startup(store); Makers.Fill(starts);
        foreach (var s in starts) o.AppendLine("STARTUP   " + s.Name + " | " + s.Made.Text(s.Company) + " " + s.Made.Why + " | " + (s.On ? "on" : "off") + (s.Task ? " | scheduled" : ""));
        var b = Battery.Read();
        o.AppendLine(b == null ? "BATTERY   not available" : "BATTERY   " + b.Full + " of " + b.Design + " mWh, " + b.Cycles + " cycles, charge " + Battery.Percent() + "%");
        File.WriteAllText(file, o.ToString(), Encoding.UTF8);
    }

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint message, IntPtr a, IntPtr b);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string name);
    static readonly uint Dropped = RegisterWindowMessage("Broom: read scan.txt");
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int how);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string kind, string title);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int id);

    // Only one Broom window at a time. A second start brings the open one to the front.
    static System.Threading.Mutex only; static string Only { get { return @"Local\Broom " + Assembly.GetExecutingAssembly().Location.ToLowerInvariant().Replace('\\', '/'); } }
    static bool Already()
    {
        bool first; only = new System.Threading.Mutex(true, Only, out first);
        for (int i = 0; !first && i < 25; i++) // the other one may still be opening its window, or closing
        {
            if (Front()) return true;
            try { first = only.WaitOne(200); } catch (System.Threading.AbandonedMutexException) { first = true; }
        }
        return first && Front();
    }

    // Looks for the window by its name. The "main window" Windows gives can also be a small tip that happens to be open.
    static bool Front()
    {
        var me = Process.GetCurrentProcess(); IntPtr h = IntPtr.Zero;
        while ((h = FindWindowEx(IntPtr.Zero, h, null, "Broom")) != IntPtr.Zero)
            try
            {
                int id; GetWindowThreadProcessId(h, out id); if (id == me.Id || !IsWindowVisible(h)) continue;
                using (var p = Process.GetProcessById(id)) if (p.ProcessName != me.ProcessName || p.MainModule.FileName != me.MainModule.FileName) continue;
                if (IsIconic(h)) ShowWindow(h, 9); SetForegroundWindow(h); if (Dropped != 0) PostMessage(h, Dropped, IntPtr.Zero, IntPtr.Zero); return true;
            }
            catch { }
        return false;
    }

    // A Broom from another folder, such as an older version. The guard above only knows copies of the same file. Gives its version, or null when there is none.
    public static string Other()
    {
        int me = Process.GetCurrentProcess().Id; IntPtr h = IntPtr.Zero;
        while ((h = FindWindowEx(IntPtr.Zero, h, null, "Broom")) != IntPtr.Zero)
            try
            {
                int id; GetWindowThreadProcessId(h, out id); if (id == me || !IsWindowVisible(h)) continue;
                using (var p = Process.GetProcessById(id))
                {
                    if (!p.ProcessName.StartsWith("Broom", StringComparison.OrdinalIgnoreCase)) continue; // a folder can be called Broom too
                    try { var v = p.MainModule.FileVersionInfo; return "Broom " + v.FileMajorPart + "." + v.FileMinorPart + (v.FileBuildPart > 0 ? "." + v.FileBuildPart : ""); } catch { return "Another Broom"; }
                }
            }
            catch { }
        return null;
    }

    [STAThread]
    static void Main(string[] args)
    {
        // Nothing is read or changed without permission, also not from a command line or a task of Windows.
        bool report = args.Length > 1 && args[0] == "--report", once = report && args.Length == 3 && args[2] == "--agreed";
        if (!Welcome.Agreed && !once && (report || args.Length > 0 && new[] { "--remove-keys", "--startup", "--check", "--note", "--helper" }.Contains(args[0])))
        {
            if (report) File.WriteAllText(args[1], "Broom has read nothing, because it needs your permission first. Open Broom and agree, or add --agreed after the file name.", Encoding.UTF8);
            Environment.ExitCode = 5; return; // 5 is Windows' number for "access denied"
        }
        if (report) { Report(args[1]); return; }
        if (args.Length > 0 && args[0] == "--remove-keys") { Environment.ExitCode = RegistryLeft.RemoveWithPermission(args.Skip(1)); return; }
        if (args.Length == 3 && args[0] == "--startup") { Environment.ExitCode = Probe.SwitchForAll(args[2], args[1] == "on") ? 0 : 1; return; }
        if (args.Length == 3 && args[0] == "--helper") { try { Once.Help(args[1], args[2]); } catch { } return; }
        if (args.Length == 1 && args[0] == "--check") { try { Notices.Daily(); } catch { } return; } // tried again tomorrow
        if (args.Length == 1 && args[0] == "--note") { try { RamLog.Note(); } catch { } return; }
        if (args.Length > 0 && Welcome.Agreed && args.All(x => File.Exists(x) || Directory.Exists(x))) Notes.Write("scan.txt", args, false);
        int old = 0; if (args.Length == 2 && args[0] == "--updated" && int.TryParse(args[1], out old) && old > 0) { bool mine; only = new System.Threading.Mutex(false, Only, out mine); } // the old version still waits, to see if this one opens
        else if (Already()) return;
        string first = args.Length == 2 && args[0] == "--open" && new[] { "Storage", "Mine", "Start", "Notices", "Safety" }.Contains(args[1]) ? args[1] : "Home";
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; if ((!Welcome.Agreed || old == 0 && (Prefs.Get("admin", "") == "" || Welcome.Missing)) && !Welcome.Ask() || old == 0 && Other() != null && !Welcome.Closed()) return;
        app.ShutdownMode = ShutdownMode.OnLastWindowClose; var broom = new Broom(first); bool shown = false; broom.win.ContentRendered += delegate { if (!shown) { shown = true; broom.After(old); } };
        app.DispatcherUnhandledException += delegate(object o, DispatcherUnhandledExceptionEventArgs e) { e.Handled = true; broom.Trouble(e.Exception.Message); };
        app.Run(broom.win);
    }
}
