// Two lists on the page Safety: what the extensions of each browser may do, and which apps may use the camera, the microphone and the screen.
// Both only look. From a browser Broom takes the names and permissions of its extensions, never history, cookies or passwords. Changes are made in the browser or in Windows' own settings.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Controls;
using Microsoft.Win32;

public class Browser { public string Name, Exe, Page, Folder, Privacy = "", Hint = ""; public bool Roaming; }

public static class Extensions
{
    public static readonly Browser[] All = {
        new Browser { Name = "Chrome", Privacy = "chrome://settings/cookies", Hint = "Choose Block third-party cookies", Exe = "chrome.exe", Page = "chrome://extensions", Folder = @"Google\Chrome\User Data" }, new Browser { Name = "Edge", Privacy = "edge://settings/privacy", Hint = "Under Tracking prevention, choose Balanced or Strict", Exe = "msedge.exe", Page = "edge://extensions", Folder = @"Microsoft\Edge\User Data" },
        new Browser { Name = "Brave", Privacy = "brave://settings/shields", Hint = "Under Trackers & ads blocking, choose Standard or Aggressive", Exe = "brave.exe", Page = "brave://extensions", Folder = @"BraveSoftware\Brave-Browser\User Data" }, new Browser { Name = "Vivaldi", Privacy = "vivaldi://settings/privacy", Hint = "Under Tracker and Ad Blocking, choose Block Trackers", Exe = "vivaldi.exe", Page = "vivaldi://extensions", Folder = @"Vivaldi\User Data" },
        new Browser { Name = "Opera", Privacy = "opera://settings/privacy", Hint = "Turn on Block trackers", Exe = "opera.exe", Page = "opera://extensions", Folder = @"Opera Software\Opera Stable", Roaming = true }, new Browser { Name = "Firefox", Privacy = "about:preferences#privacy", Hint = "Under Enhanced Tracking Protection, choose Standard or Strict", Exe = "firefox.exe", Page = "about:addons", Folder = @"Mozilla\Firefox\Profiles", Roaming = true } };

    class One { public string Name = "", Why = ""; public int Level = -1, Profiles; public bool On; public HashSet<string> May = new HashSet<string>(), Sites = new HashSet<string>(); }

    // ---- what the permissions mean

    // The websites as short names. "*" stands for every website.
    public static List<string> Places(IEnumerable<string> sites)
    {
        var l = new List<string>();
        foreach (string s in sites)
        {
            if (s == "<all_urls>") { l.Add("*"); continue; } var m = Regex.Match(s, @"^(\*|https?|wss?)://([^/]*)", RegexOptions.IgnoreCase); if (!m.Success) continue; // its own pages and files on the device
            string h = m.Groups[2].Value.ToLowerInvariant(); if (h.StartsWith("*.")) h = h.Substring(2); if (h.StartsWith("www.")) h = h.Substring(4); l.Add(h.Contains(".") || h.StartsWith("localhost") ? h : "*"); // "*.com" is as good as every website
        }
        return l.Distinct().OrderBy(x => x).ToList();
    }
    static string And(List<string> l) { return l.Count < 2 ? string.Join("", l) : string.Join(", ", l.Take(l.Count - 1)) + " and " + l[l.Count - 1]; }

    public static string Can(ICollection<string> may, ICollection<string> sites)
    {
        var p = Places(sites); bool all = p.Contains("*"); var l = new List<string>(); var sees = new List<string>();
        if (all) l.Add("Can read and change every website"); else if (p.Count > 0) l.Add("Can read and change " + (p.Count <= 2 ? And(p) : p[0] + ", " + p[1] + " and " + (p.Count - 2) + " more"));
        if (may.Contains("history")) sees.Add("your history"); else if (!all && (may.Contains("tabs") || may.Contains("webNavigation"))) sees.Add("which pages are open");
        if (may.Contains("cookies") && p.Count > 0) sees.Add("cookies"); if (may.Contains("bookmarks")) sees.Add("bookmarks"); if (may.Contains("downloads")) sees.Add("downloads"); if (may.Contains("clipboardRead")) sees.Add("what you copy");
        if (sees.Count > 0) l.Add("Sees " + And(sees));
        if (may.Contains("debugger")) l.Add("Can control the whole browser"); if (may.Contains("proxy")) l.Add("Can send your internet another way"); if (may.Contains("management")) l.Add("Can turn other extensions off"); if (may.Contains("nativeMessaging")) l.Add("Talks to an app on this device");
        return l.Count == 0 ? "Asks for nothing special" : string.Join(". ", l);
    }

    // ---- reading

    static readonly string Local = Dir(false), Roaming = Dir(true);
    static string Dir(bool roaming)
    {
#if TEST
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-files", roaming ? "Roaming" : "Local");
#else
        return Environment.GetFolderPath(roaming ? Environment.SpecialFolder.ApplicationData : Environment.SpecialFolder.LocalApplicationData);
#endif
    }
    // Null when the file isn't there. The browser may be writing it, so it stays free for others.
    static Dictionary<string, object> Json(string file)
    {
        if (!File.Exists(file)) return null;
        using (var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var r = new StreamReader(f, Encoding.UTF8))
        {
            if (f.Length > 100000000) throw new IOException("too big"); return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 500 }.DeserializeObject(r.ReadToEnd()) as Dictionary<string, object>;
        }
    }
    static object At(object o, params string[] way) { foreach (string w in way) { var d = o as Dictionary<string, object>; if (d == null || !d.TryGetValue(w, out o)) return null; } return o; }
    static string Text(object o) { return o as string ?? ""; }
    static int Number(object o) { try { return o == null ? 0 : Convert.ToInt32(o); } catch { return 0; } }
    static IEnumerable<string> Words(object o) { var l = o as IEnumerable; if (l == null || o is string) yield break; foreach (object x in l) { if (x is string) yield return (string)x; var d = x as Dictionary<string, object>; if (d != null) foreach (string k in d.Keys) yield return k; } }

    // Many extensions keep their name in a file for each language.
    static string Name(object manifest, string folder)
    {
        string n = Text(At(manifest, "name")); var m = Regex.Match(n, "^__MSG_(.+)__$"); if (!m.Success) return n.Trim();
        foreach (string lang in new[] { "en", "en_US", "en_GB", Text(At(manifest, "default_locale")) }.Where(x => Regex.IsMatch(x, "^[A-Za-z0-9_-]+$")))
            try { var d = Json(Path.Combine(folder, "_locales", lang, "messages.json")); if (d == null) continue; string k = d.Keys.FirstOrDefault(x => x.Equals(m.Groups[1].Value, StringComparison.OrdinalIgnoreCase)); string t = k == null ? "" : Text(At(d[k], "message")); if (t != "") return t.Trim(); } catch { }
        return "";
    }

    static void Add(Dictionary<string, One> all, string id, string name, bool on, int level, string why, IEnumerable<string> may, IEnumerable<string> sites)
    {
        One o; if (!all.TryGetValue(id, out o)) all[id] = o = new One(); if (o.Name == "") o.Name = name; o.Profiles++; o.On = o.On || on; if (level > o.Level) { o.Level = level; o.Why = why; } else if (o.Why == "") o.Why = why; o.May.UnionWith(may); o.Sites.UnionWith(sites);
    }

    // Chrome and its relatives. False when a list was there, but couldn't be read.
    static bool Chrome(string top, Dictionary<string, One> all)
    {
        bool ok = true;
        foreach (string dir in new[] { top }.Concat(Directory.GetDirectories(top)).Where(d => !Regex.IsMatch(Path.GetFileName(d), "^(System|Guest) Profile$")))
        {
            var found = new Dictionary<string, Dictionary<string, object>>();
            foreach (string f in new[] { "Secure Preferences", "Preferences" })
                try
                {
                    var l = At(Json(Path.Combine(dir, f)), "extensions", "settings") as Dictionary<string, object>; if (l == null) continue;
                    foreach (var x in l) { var v = x.Value as Dictionary<string, object>; if (v == null) continue; if (!found.ContainsKey(x.Key)) found[x.Key] = v; else foreach (var y in v) if (!found[x.Key].ContainsKey(y.Key)) found[x.Key][y.Key] = y.Value; }
                }
                catch { ok = false; }
            foreach (var x in found)
                try
                {
                    var v = x.Value; int from = Number(At(v, "location")); string path = Text(At(v, "path")); if (from == 0 || from == 5 || from == 10 || path == "" || path.StartsWith(@"\\")) continue; // 5 and 10 are parts of the browser itself, and 0 was removed
                    string folder = Path.Combine(dir, "Extensions", path); if (!Directory.Exists(folder)) continue; object about = At(v, "manifest"); if (about == null) try { about = Json(Path.Combine(folder, "manifest.json")); } catch { }
                    if (about == null || At(about, "theme") != null || At(about, "app") != null) continue;
                    object why = At(v, "disable_reasons"); bool on = !(At(v, "state") != null && Number(At(v, "state")) == 0) && (why is IEnumerable ? !((IEnumerable)why).Cast<object>().Any() : Number(why) == 0);
                    int bad = Number(At(v, "blacklist_state")), more = Number(At(v, "omaha_blocklist_state")), level = -1; string note = "";
                    bool store = true.Equals(At(v, "from_webstore")) || Regex.IsMatch(Text(At(about, "update_url")), @"^https://(clients2\.google\.com|edge\.microsoft\.com|extension-updates\.opera\.com)/", RegexOptions.IgnoreCase);
                    if (bad == 1 || (more & 1) != 0) { level = 2; on = false; note = "Your browser calls it harmful and blocked it. Remove it there"; } else if (bad >= 2 && bad <= 4 || (more & 14) != 0) { level = 1; note = "Your browser warns about it"; }
                    else if (from == 4 || from == 8) { level = 1; note = "It comes from a folder on this device, not from a store. Normal if you or an app of yours put it there"; }
                    else if (from == 7 || from == 9) { level = 1; note = "A rule put it there and keeps it on. Normal for work or school. If this device is only yours, look into it"; }
                    else if (!store) { level = 1; note = "It isn't from the browser's store"; } else if (from != 1 && !true.Equals(At(v, "was_installed_by_default"))) note = "Another app added it";
                    object a = At(v, "active_permissions"); var may = a != null ? Words(At(a, "api")) : Words(At(about, "permissions")); // what it may do now. Without that, what it asks for
                    var sites = a != null ? Words(At(a, "explicit_host")).Concat(Words(At(a, "scriptable_host"))) : Words(At(about, "permissions")).Concat(Words(At(about, "host_permissions"))).Concat(((At(about, "content_scripts") as IEnumerable) ?? new object[0]).Cast<object>().SelectMany(c => Words(At(c, "matches"))));
                    Add(all, x.Key, Name(about, folder), on, on || level == 2 ? level : -1, note, may, sites);
                }
                catch { ok = false; }
        }
        return ok;
    }

    static bool Firefox(string top, Dictionary<string, One> all)
    {
        bool ok = true;
        foreach (string dir in Directory.GetDirectories(top))
            try
            {
                var l = At(Json(Path.Combine(dir, "extensions.json")), "addons") as IEnumerable; if (l == null) continue;
                foreach (object x in l)
                {
                    string where = Text(At(x, "location")); if (Text(At(x, "type")) != "extension" || true.Equals(At(x, "hidden")) || where.StartsWith("app-builtin") || where.StartsWith("app-system")) continue; // parts of Firefox itself
                    bool on = true.Equals(At(x, "active")); int bad = Number(At(x, "blocklistState")), level = -1; object signed = At(x, "signedState"); string note = "";
                    if (bad == 2) { level = 2; on = false; note = "Firefox calls it harmful and blocked it. Remove it there"; } else if (bad != 0) { level = 1; note = "Firefox warns about it"; } else if (signed != null && Number(signed) <= 0) { level = 1; note = "Mozilla didn't check it"; } else if (true.Equals(At(x, "foreignInstall"))) note = "Another app added it";
                    Add(all, Text(At(x, "id")), Text(At(x, "defaultLocale", "name")), on, on || level == 2 ? level : -1, note, Words(At(x, "userPermissions", "permissions")), Words(At(x, "userPermissions", "origins")));
                }
            }
            catch { ok = false; }
        return ok;
    }

    public static bool Here(Browser b) { return Directory.Exists(Path.Combine(b.Roaming ? Roaming : Local, b.Folder)); }

    // For each browser one line that sums it up, then its extensions: what needs a look first, and the ones that are off last.
    public static List<Sure> Look(Action<double> tell)
    {
        var l = new List<Sure>(); int n = 0;
        foreach (var b in All)
        {
            tell(100.0 * n++ / All.Length); string top = Path.Combine(b.Roaming ? Roaming : Local, b.Folder); if (!Here(b)) continue;
            var found = new Dictionary<string, One>(); bool ok; try { ok = b.Name == "Firefox" ? Firefox(top, found) : Chrome(top, found); } catch (IOException) { ok = false; } catch (UnauthorizedAccessException) { ok = false; }
            var all = found.Values.ToList(); int on = all.Count(x => x.On), wide = all.Count(x => x.On && Places(x.Sites).Contains("*"));
            l.Add(new Sure { Part = b.Name, From = b, Title = all.Count == 0 ? (ok ? "No extensions" : "Broom couldn't read its list") : on + " on" + (all.Count > on ? ", " + (all.Count - on) + " off" : ""),
                Note = (all.Count == 0 ? "" : wide == 0 ? "None of them can read every website. " : wide + " of them can read every website. Ad blockers and translators need that, but keep only what you use. ") + (all.Count > 0 && !ok ? "Broom couldn't read all of them. " : "") + "You turn them off or remove them in " + b.Name });
            foreach (var x in all.OrderByDescending(x => x.Level).ThenByDescending(x => x.On).ThenByDescending(x => Places(x.Sites).Contains("*")).ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                string name = x.Name == "" ? "An extension without a name" : x.Name; l.Add(new Sure { Part = b.Name, App = name, Title = name, Level = x.Level, Note = (x.On ? "" : "Off. ") + (x.Why == "" ? "" : x.Why + ". ") + Can(x.May, x.Sites) + (x.Profiles > 1 ? ". In " + x.Profiles + " profiles" : "") });
            }
        }
        tell(100); return l;
    }
}

public static class Uses
{
#if TEST
    const string Store = @"Software\Broom test\ConsentStore"; // the tests fill it, and take it away again
#else
    const string Store = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore";
#endif
    class One { public string Name = "", Note = "", File = ""; public int Level = -1; public bool May; public System.Windows.Media.ImageSource Icon; }

    static string Said(RegistryKey k) { return k == null ? "" : k.GetValue("Value") as string ?? ""; }
    static bool Off(RegistryHive hive, string way) { try { using (var b = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64)) using (var k = b.OpenSubKey(way)) return Said(k) == "Deny"; } catch { return false; } }
    static bool Off(string way) { return Off(RegistryHive.CurrentUser, way) || Off(RegistryHive.LocalMachine, way); }

    static string Last(RegistryKey k)
    {
        long from = 0, to = 0; try { from = Convert.ToInt64(k.GetValue("LastUsedTimeStart") ?? 0L); to = Convert.ToInt64(k.GetValue("LastUsedTimeStop") ?? 0L); } catch { }
        try { return from > 0 && to == 0 ? "In use now" : to > 0 ? "Last used on " + DateTime.FromFileTimeUtc(to).ToLocalTime().ToString("d MMM yyyy") : "Hasn't used it yet"; } catch (ArgumentOutOfRangeException) { return ""; }
    }

    // "Microsoft.WindowsCamera_8wekyb3d8bbwe" as people know it.
    static string Pretty(string family)
    {
        string s = family.Split('_')[0].Split('.').Last(); if (Regex.IsMatch(s, "^[0-9a-f]{8}-", RegexOptions.IgnoreCase)) return "A part of Windows"; return Regex.Replace(s, "(?<=[a-z])(?=[A-Z])", " ");
    }

    static List<One> Read(string way, List<AppItem> apps)
    {
        var l = new List<One>();
        using (var b = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)) using (var root = b.OpenSubKey(way))
        {
            if (root == null) return l;
            foreach (string n in root.GetSubKeyNames().Where(x => x != "NonPackaged")) using (var k = root.OpenSubKey(n))
            {
                string v = Said(k); if (v != "Allow" && v != "Deny") continue; var a = apps.FirstOrDefault(x => x.IsStore && x.PackageName.Equals(n.Split('_')[0], StringComparison.OrdinalIgnoreCase));
                l.Add(new One { Name = a != null ? a.Name : Pretty(n), Icon = a != null ? a.Icon : null, May = v == "Allow", Note = Last(k) });
            }
            bool closed = Off(way + @"\NonPackaged");
            using (var desk = root.OpenSubKey("NonPackaged")) if (desk != null) foreach (string n in desk.GetSubKeyNames()) using (var k = desk.OpenSubKey(n))
            {
                string file = n.Replace('#', '\\'), name = ""; bool there = File.Exists(file); var a = apps.FirstOrDefault(x => !x.IsStore && Leftovers.InAppFolder(x.Location) && Leftovers.Inside(file, x.Location.TrimEnd('\\')));
                string who = ""; if (there) try { var v = FileVersionInfo.GetVersionInfo(file); name = Catalog.Named(v.FileDescription); who = Catalog.Named(v.CompanyName); } catch { }
                var o = new One { Name = a != null ? a.Name : name != "" ? name : Path.GetFileNameWithoutExtension(file), File = there ? file : "", May = !closed && Said(k) != "Deny", Note = Last(k) };
                string odd = there ? Safe.Danger("\"" + file + "\"") : ""; o.Icon = there ? AppIcons.For(o.Name, file, apps) : null;
                if (!there) o.Note += ". Its program is gone"; else if (a != null && a.Made.Level == Trust.Closer) { o.Level = 2; o.Note += ". Something about its company doesn't add up"; } else if (odd != "") { o.Level = 1; o.Note += ". " + odd; } else if (who == "" && (a == null || a.Company == "")) o.Note += ". It doesn't say who made it";
                l.Add(o);
            }
        }
        return l.GroupBy(x => x.Name + "|" + x.File).Select(g => g.OrderByDescending(x => x.May).First()).OrderByDescending(x => x.Level).ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    static string Count(int n) { return n == 1 ? "1 app" : n + " apps"; }

    public static List<Sure> Look(List<AppItem> apps, Action<double> tell)
    {
        var l = new List<Sure>(); int n = 0;
        foreach (var x in new[] { new[] { "Camera", "webcam", "the camera", "ms-settings:privacy-webcam" }, new[] { "Microphone", "microphone", "the microphone", "ms-settings:privacy-microphone" }, new[] { "Screen", "graphicsCaptureProgrammatic", "the screen", "ms-settings:privacy-graphicscaptureprogrammatic" } })
        {
            tell(100.0 * n++ / 3); string way = Store + "\\" + x[1]; bool screen = x[0] == "Screen", known; using (var b = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)) using (var k = b.OpenSubKey(way)) known = k != null;
            if (!known) { l.Add(new Sure { Part = x[0], Title = screen ? "Windows keeps no list for the screen here" : "Windows keeps no list for " + x[2] + " here", Note = screen ? "Any app you open can take a picture of the screen, so only open apps you trust" : "Look in Windows' own settings", Open = screen ? "" : x[3] }); continue; }
            bool off = Off(way); var all = Read(way, apps); var may = off ? new List<One>() : all.Where(a => a.May).ToList(); var not = all.Except(may).Select(a => a.Name).Distinct().ToList();
            l.Add(new Sure { Part = x[0], Open = x[3], Title = off ? "It's off for every app" : may.Count > 0 ? Count(may.Count) + " may use " + x[2] : not.Count > 0 ? "No app may use " + x[2] : "No app has asked for " + x[2] + " yet",
                Note = (not.Count > 0 && !off ? "Not allowed: " + string.Join(", ", not) + ". " : "") + (screen ? "Older ways to take a picture of the screen work without asking, so only open apps you trust" : "Windows lists a desktop app only after it used " + x[2]) });
            foreach (var a in may) l.Add(new Sure { Part = x[0], App = a.Name, Title = a.Name, Icon = a.Icon, Level = a.Level, File = a.File, Note = a.Note });
        }
        tell(100); return l;
    }
}

public partial class PagesView
{
    List<Sure> added, uses; string newest = ""; int most = 20; System.Windows.UIElement fresh;

    void OpenBrowser(Browser b)
    {
        bool copied = true; try { System.Windows.Clipboard.SetText(b.Page); } catch { copied = false; } // some browsers, such as Chrome, don't let another app open their settings and show a new tab
        try { Process.Start(new ProcessStartInfo(b.Exe, b.Page) { UseShellExecute = true }); say(b.Name + " is open. If you see another page, " + (copied ? "paste the address that Broom copied" : "type " + b.Page) + " in its address bar and press Enter."); } catch { say("Windows couldn't open " + b.Name + ". Open it yourself, and type " + b.Page + " in its address bar."); }
    }

    // The newest result comes first on the page.
    void Listed()
    {
        fresh = null; var parts = new[] { Safe.Guarding, Safe.Starting, Safe.Net };
        foreach (var l in new[] { new { Name = "check", All = sure }, new { Name = "weak", All = weak }, new { Name = "wifi", All = wifi }, new { Name = "extensions", All = added }, new { Name = "trackers", All = trackers }, new { Name = "uses", All = uses } }.Where(x => x.All != null).OrderBy(x => x.Name == newest ? 0 : 1))
            foreach (string part in l.Name == "check" ? parts : l.All.Select(s => s.Part).Distinct())
            {
                var rows = l.All.Where(x => x.Part == part).ToList(); if (rows.Count > 0) Head(part); if (fresh == null && rows.Count > 0) fresh = box.Children[box.Children.Count - 1]; foreach (var s in rows.Take(most)) Shown(s); if (rows.Count <= most) continue;
                var more = Small("Show more (" + (rows.Count - most) + " left)", "Show more: " + part, delegate { most *= 3; Mine(); }); more.HorizontalAlignment = System.Windows.HorizontalAlignment.Left; more.Margin = new System.Windows.Thickness(0, 4, 0, 8); box.Children.Add(more);
            }
    }

    void AskLook(string what)
    {
        if (!Free()) return; bool web = what == "extensions";
        ask(what == "weak" ? "Look for weak spots?" : what == "wifi" ? "Check your Wi-Fi?" : web ? "Look at your browser extensions?" : "Look at who may use the camera?",
            what == "weak" ? "Broom looks at:\n•  unsafe settings of Windows\n•  updates that Windows is waiting with\n•  apps with a newer version, and very old ones\n\nFor the newer versions, Windows' own app installer, winget, gets Microsoft's public list from the internet. It can take a minute or two.\n\nNothing is changed or updated."
            : what == "wifi" ? "Broom reads how the Wi-Fi you're on now is protected. It doesn't read passwords or what goes over the network.\n\nNewer versions of Windows count this as location, so Windows may ask you once if Broom may use it. Broom doesn't read where you are.\n\nNothing is changed, and nothing leaves the device."
            : web ? "Broom reads which extensions your browsers have, and what each one may do.\n\nIt doesn't read your history, cookies or passwords. Nothing is changed, and nothing leaves the device."
            : "Broom reads Windows' own list of the apps that may use the camera, the microphone and the screen.\n\nIt only looks. Nothing is changed, and nothing leaves the device.", what == "wifi" ? "Check" : "Look", async delegate {
            if (!Free()) return; go("Safety"); Virus.Begin(); var apps = home.Known(); string failed = ""; bool stopped = false; List<Sure> l = null;
            try { l = await Work(what == "weak" ? "Looking for weak spots…" : what == "wifi" ? "Looking at the Wi-Fi…" : web ? "Looking at the extensions…" : "Looking at the apps…", t => { Action<double> step = x => { Virus.Go(); t(x); }; return LookFor(what, apps, step); }); } catch (OperationCanceledException) { stopped = true; } catch (Exception e) { failed = e.Message; }
            if (l != null) { Keep(what, l); Down(); } else Mine(); if (stopped) { say("Stopped. Nothing was changed."); return; } if (failed != "") { say("Broom couldn't look. Windows said: " + failed); return; }
            int n = l.Count(x => x.Level > 0), all = l.Count(x => x.App != ""); string look = n == 0 ? " Nothing odd." : n == 1 ? " 1 needs a look." : " " + n + " need a look.";
            if (what == "wifi") { say(l[0].Title + "."); return; } if (what == "weak") { say(n == 0 ? "Broom found no weak spot." : n == 1 ? "1 weak spot. See below." : n + " weak spots. See below."); return; }
            say(web ? (l.Count == 0 ? "Broom found no browser it can read." : all == 0 ? "Broom found no extensions." : (all == 1 ? "Broom found 1 extension." : "Broom found " + all + " extensions.") + look) : "Here is who may use the camera, the microphone and the screen." + (n == 0 ? "" : look));
        });
    }
}
