// Three parts of the page Safety: weak spots (old apps, missing updates, unsafe settings), the Wi-Fi check, and help against trackers.
// All of them only look. The Mac has the same in Weak.swift, with the same words.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;

public static class Weak
{
    public const string Unsafe = "Unsafe settings", Missing = "Missing updates", Old = "Old apps";
    public static List<AppUpdate> Newer; // what winget said, also for the page App updates

    // Apps whose maker stopped fixing them. Only well-known ones, so an app that isn't here can be old too.
    static readonly string[,] Ended = {
        { @"^Adobe Flash Player", "Adobe ended it in 2020" }, { @"^(Adobe )?Shockwave Player", "Adobe ended it in 2019" }, { @"^Microsoft Silverlight", "Microsoft ended it in 2021" }, { @"^QuickTime( Player)? 7", "Apple ended it years ago" },
        { @"^Java(\(TM\))?( SE)?( Runtime Environment)? [67]\b", "This Java gets no free fixes any more" }, { @"^Python 2\.", "Python 2 ended in 2020" }, { @"^Adobe (Reader|Acrobat)( Reader)? (8|9|X|XI)\b", "Adobe ended this version years ago" },
        { @"^Microsoft Office (Professional|Standard|Home|Personal|Ultimate|Enterprise|Small Business|Starter)\b.*\b(2007|2010|2013|2016|2019)\b", "Microsoft ended this version" } };
    public static string Over(string name) { for (int i = 0; i < Ended.GetLength(0); i++) if (Regex.IsMatch(name, Ended[i, 0], RegexOptions.IgnoreCase)) return Ended[i, 1]; return ""; }

    // Long names in a list of names: without what nobody needs, and never more than a line.
    public static string Short(string name)
    {
        name = Regex.Replace(name, @"^Microsoft Visual C\+\+ (\S+)( Redistributable)?( \((x64|x86|arm64)\))?.*$", "Visual C++ $1$3", RegexOptions.IgnoreCase); return name.Length > 48 ? name.Substring(0, 47).TrimEnd() + "…" : name;
    }
    // Windows 10 numbers its builds. The last free update, of 14 Oct 2025, was 6456, and only extended updates bring much higher ones.
    public static bool Extended(int revision) { return revision > 6500; }
    static string Some(List<string> l) { return string.Join(", ", l.Take(3).Select(Short)) + (l.Count > 3 ? " and " + (l.Count - 3) + " more" : ""); }
    static string Day(DateTime d) { return d.ToString("d MMM yyyy"); }

    // What Windows itself found the last time it looked. Broom doesn't go online for this.
    static List<Sure> System_()
    {
        const string page = "ms-settings:windowsupdate"; var l = new List<Sure>();
        try
        {
            dynamic q = ((dynamic)Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session"))).CreateUpdateSearcher(); q.Online = false; dynamic all = q.Search("IsInstalled=0 and IsHidden=0 and Type='Software' and BrowseOnly=0").Updates; var names = new List<string>();
            for (int i = 0; i < all.Count; i++) { string t = all.Item(i).Title; if (!t.Contains("KB2267602")) names.Add(t); } // Defender's virus list, new a few times a day
            if (names.Count > 0) l.Add(new Sure { Part = Missing, Level = 1, Title = names.Count == 1 ? "1 update for Windows is waiting" : names.Count + " updates for Windows are waiting", Note = Some(names), Open = page });
            if ((bool)((dynamic)Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.SystemInfo"))).RebootRequired) l.Add(new Sure { Part = Missing, Level = 1, Title = "An update waits for a restart", Note = "Restart when you're done with your work", Open = page });
            object when = ((dynamic)Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.AutoUpdate"))).Results.LastSearchSuccessDate; // in UTC
            if (when is DateTime && (DateTime.UtcNow - (DateTime)when).TotalDays > 30) l.Add(new Sure { Part = Missing, Level = 1, Title = "Windows hasn't looked for updates lately", Note = "The last time was " + Day(((DateTime)when).ToLocalTime()), Open = page });
            else if (l.Count == 0) l.Add(new Sure { Part = Missing, Level = 0, Title = "No update for Windows is waiting", Note = when is DateTime ? "Windows looked on " + Day(((DateTime)when).ToLocalTime()) : "" });
        }
        catch { l.Clear(); l.Add(new Sure { Part = Missing, Title = "Windows didn't say if an update is waiting", Note = "Look in Windows' own settings", Open = page }); }
        const string about = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion"; int build; int.TryParse((Safe.Value(about, "CurrentBuildNumber") ?? "").ToString(), out build);
        if (build > 0 && build < 22000 && "Client".Equals(Safe.Value(about, "InstallationType")) && !(Safe.Value(about, "EditionID") ?? "").ToString().Contains("EnterpriseS")) // that edition is supported longer
        {
            int revision; int.TryParse((Safe.Value(about, "UBR") ?? "").ToString(), out revision);
            l.Add(Extended(revision) ? new Sure { Part = Missing, Level = 0, Title = "This device got extended updates for Windows 10", Note = "Free ones ended on 14 Oct 2025. The Windows Update settings say how long yours go on", Open = page }
                : new Sure { Part = Missing, Level = 1, Title = "Free updates for Windows 10 have ended", Note = "Since 14 Oct 2025 only devices with extended updates get fixes. None has arrived here yet", Open = page });
        }
        return l;
    }

    static Sure Apps()
    {
        try
        {
            Newer = Updates.Check(); var names = Newer.Where(u => u.Lock == "").Select(u => u.Name).ToList();
            return new Sure { Part = Missing, Level = names.Count == 0 ? 0 : 1, Title = names.Count == 0 ? "No newer version of your apps found" : names.Count == 1 ? "1 app has a newer version" : names.Count + " apps have a newer version", Note = names.Count == 0 ? "winget doesn't know every app" : Some(names) + ". winget doesn't know every app", Page = names.Count == 0 ? "" : "Updates" };
        }
        catch (Exception e) { return new Sure { Part = Missing, Title = "Broom couldn't look for newer versions of your apps", Note = e.Message }; }
    }

    static List<Sure> Aged(List<AppItem> apps)
    {
        var l = new List<Sure>(); var old = new List<KeyValuePair<DateTime, Sure>>(); int looked = 0;
        foreach (var a in apps.Where(x => !x.IsStore))
        {
            string over = Over(a.Name); if (over != "") { l.Add(new Sure { Part = Old, Level = 1, App = a.Name, Icon = a.Icon, Title = a.Name, Note = over + ", so new gaps stay open. Remove it if you don't need it", Page = "Mine" }); continue; }
            string file = Makers.FileOf(a); if (a.Locked || file == "" || !File.Exists(file)) continue; looked++; DateTime d; try { d = File.GetLastWriteTime(file); } catch { continue; }
            if (d.Year >= 1995 && d < DateTime.Now.AddYears(-3)) old.Add(new KeyValuePair<DateTime, Sure>(d, new Sure { Part = Old, App = a.Name, Icon = a.Icon, Title = a.Name, Note = "Not changed since " + Day(d) + ". That can be fine, but look if there's a newer one" }));
        }
        l.AddRange(old.OrderBy(x => x.Key).Select(x => x.Value)); if (l.Count == 0) l.Add(new Sure { Part = Old, Level = 0, Title = "No old app found", Note = "Broom looked at " + looked + (looked == 1 ? " app" : " apps") }); return l;
    }

    public static List<Sure> Look(List<AppItem> apps, Action<double> tell)
    {
        tell(3); var l = Safe.Protection().Where(x => x.Level > 0).ToList(); foreach (var x in l) x.Part = Unsafe; if (l.Count == 0) l.Add(new Sure { Part = Unsafe, Level = 0, Title = "No unsafe setting found", Note = "In Windows' own protection" });
        tell(20); l.AddRange(System_()); tell(55); l.Add(Apps()); tell(85); l.AddRange(Aged(apps)); tell(100);
        return l;
    }
}

public static class Wifi
{
    public const string Part = "Wi-Fi", Place = "ms-settings:privacy-location";

    [DllImport("wlanapi.dll")] static extern int WlanOpenHandle(int version, IntPtr none, out int found, out IntPtr h);
    [DllImport("wlanapi.dll")] static extern int WlanCloseHandle(IntPtr h, IntPtr none);
    [DllImport("wlanapi.dll")] static extern int WlanEnumInterfaces(IntPtr h, IntPtr none, out IntPtr list);
    [DllImport("wlanapi.dll")] static extern int WlanQueryInterface(IntPtr h, ref Guid card, int what, IntPtr none, out int size, out IntPtr data, IntPtr type);
    [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr p);

    // Windows' numbers for the kind of sign-in and of locking, from wlantypes.h.
    public static string Kind(bool secure, int auth, int cipher)
    {
        if (auth == 10) return "owe"; if (cipher == 1 || cipher == 5 || cipher == 0x101 || auth == 2) return "wep"; if (!secure || cipher == 0) return "open";
        if (auth == 3 || auth == 4 || auth == 5 || cipher == 2) return "wpa"; return auth == 6 || auth == 7 ? "wpa2" : auth == 8 || auth == 9 || auth == 11 ? "wpa3" : "";
    }

    // "none": not on Wi-Fi. "shut": Windows doesn't tell. Since Windows 11 24H2 it counts this as location, and asks the user once.
    static string Now()
    {
#if TEST
        string made = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wifi.txt"); if (File.Exists(made)) return File.ReadAllText(made).Trim();
#endif
        IntPtr h, list; int n; try { if (WlanOpenHandle(2, IntPtr.Zero, out n, out h) != 0) return "none"; } catch (DllNotFoundException) { return "none"; }
        try
        {
            if (WlanEnumInterfaces(h, IntPtr.Zero, out list) != 0) return "none"; string found = "none";
            try
            {
                for (int i = 0, all = Marshal.ReadInt32(list); i < all; i++)
                {
                    var at = new IntPtr(list.ToInt64() + 8 + 532L * i); if (Marshal.ReadInt32(at, 528) != 1) continue; // 1: connected
                    var card = (Guid)Marshal.PtrToStructure(at, typeof(Guid)); IntPtr d; int code = WlanQueryInterface(h, ref card, 7, IntPtr.Zero, out n, out d, IntPtr.Zero); // 7: the connection of now
                    if (code == 5) { found = "shut"; continue; } if (code != 0) { found = ""; continue; }
                    try { return n < 604 ? "" : Kind(Marshal.ReadInt32(d, 588) != 0, Marshal.ReadInt32(d, 596), Marshal.ReadInt32(d, 600)); } finally { WlanFreeMemory(d); }
                }
            }
            finally { WlanFreeMemory(list); } return found;
        }
        finally { WlanCloseHandle(h, IntPtr.Zero); }
    }

    public static Sure Say(string kind)
    {
        Func<int, string, string, string, Sure> s = (level, title, note, open) => new Sure { Part = Part, Level = level, Title = title, Note = note, Open = open }; const string page = "ms-settings:network-wifi";
        switch (kind)
        {
            case "open": return s(1, "This Wi-Fi has no password", "Others nearby can read what a website or app doesn't lock itself. Leave banking for another network", page);
            case "wep": return s(2, "This Wi-Fi is badly protected", "It uses WEP, which can be broken in minutes. If it's yours, choose WPA2 or WPA3 in the router", page);
            case "wpa": return s(1, "This Wi-Fi uses an old protection", "The first WPA has known gaps. If it's yours, choose WPA2 or WPA3 in the router", page);
            case "mixed": return s(-1, "This Wi-Fi also lets old devices in", "It takes the first WPA too, which has known gaps. If it's yours, choose WPA2 or WPA3 in the router", page);
            case "wpa2": return s(0, "This Wi-Fi is well protected", "With WPA2. WPA3 is newer, if your router has it", "");
            case "wpa3": return s(0, "This Wi-Fi is well protected", "With WPA3, the newest kind", "");
            case "owe": return s(0, "This Wi-Fi has no password, but it's locked", "Others nearby can't read along. It doesn't prove whose network it is", "");
            case "none": return s(-1, "You're not on Wi-Fi now", "Connect to a network, then check again. A cable isn't checked", page);
            case "shut": return s(-1, "Windows doesn't let Broom read this", "Windows counts Wi-Fi details as location. Turn on Location, also for desktop apps, then check again. Broom doesn't read where you are", Place);
            default: return s(-1, "Broom doesn't know this kind of protection", "Look in the Wi-Fi settings", page);
        }
    }

    public static List<Sure> Look()
    {
        string kind = Now(); var l = new List<Sure> { Say(kind) };
        if (kind != "none" && kind != "shut") l.Add(new Sure { Part = Part, Title = "What Broom can't see", Note = "How good the password is, who else is on the network, and if someone copied its name. It only looks at the network you're on now" }); return l;
    }
}

public partial class PagesView
{
    public const string Trackers = "Tracker help"; List<Sure> weak, wifi, trackers;

    // No question first: this only lists the browsers that are here. Every change is made in the browser, by the user.
    void ShowTrackers()
    {
        if (!Free()) return; go("Safety"); var apps = home.Known();
        trackers = Extensions.All.Where(Extensions.Here).Select(b => new Sure { Part = Trackers, App = b.Name, Icon = AppIcons.For(b.Name, "", apps), Title = b.Name, Note = (b.Privacy.StartsWith("about:") ? "" : "Broom copies the address. If a new tab opens, press Ctrl+V and Enter there. ") + b.Hint, From = new Browser { Name = b.Name, Exe = b.Exe, Page = b.Privacy } }).ToList();
        newest = "trackers"; Guardian = ""; most = 20; Down(); say(trackers.Count == 0 ? "Broom found no browser it knows." : "Broom opens the right setting, and you choose.");
    }

    List<Sure> LookFor(string what, List<AppItem> apps, Action<double> step) { return what == "extensions" ? Extensions.Look(step) : what == "uses" ? Uses.Look(apps, step) : what == "weak" ? Weak.Look(apps, step) : Wifi.Look(); }
    void Keep(string what, List<Sure> l)
    {
        newest = what; Guardian = what; most = 20; if (what == "extensions") added = l; else if (what == "uses") uses = l; else if (what == "wifi") wifi = l; else { weak = l; if (Weak.Newer != null) { updates = Weak.Newer; updatesAt = DateTime.Now.ToString("HH:mm"); updatesBad = ""; home.UpdatesFound(Newer); } }
    }
    // What the overview counts as done. A Wi-Fi that Windows didn't show isn't.
    List<string> Done()
    {
        var l = new List<string>(); if (weak != null) l.Add("weak"); if (added != null) l.Add("extensions"); if (uses != null) l.Add("uses"); if (wifi != null && wifi[0].Open != Wifi.Place) l.Add("wifi"); return l;
    }
}
