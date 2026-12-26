// The page App updates. winget, the app installer that comes with Windows, knows which apps have a newer version.
// Broom only shows its answer. An update starts after a notice, and runs in winget's own window.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

public class AppUpdate { public string Name = "", Id = "", Now = "", New = "", Lock = ""; }

public static class Updates
{
    static string Program { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe"); } }

    public static List<AppUpdate> Check()
    {
#if TEST
        string made = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "winget.txt"); if (File.Exists(made)) return Read(File.ReadAllText(made));
#endif
        if (!File.Exists(Program)) throw new Exception("winget isn't on this device. It comes with App Installer in the Microsoft Store.");
        using (var p = Process.Start(new ProcessStartInfo(Program, "upgrade --source winget --disable-interactivity") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 }))
        {
            var text = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit(90000)) { try { p.Kill(); } catch { } throw new Exception("It took too long. Check the internet and try again."); }
            var l = Read(text.Result); uint code = unchecked((uint)p.ExitCode);
            if (l.Count > 0 || code == 0 || code == 0x8A150014 || code == 0x8A15002B) return l; // the last two mean: nothing newer
            throw new Exception(text.Result.Split('\n').Select(x => x.Trim()).LastOrDefault(x => x != "") ?? "winget stopped with code " + code.ToString("X") + ".");
        }
    }

    // winget prints a table: a line with the names of the columns, a line of dashes, then one line for each app.
    public static List<AppUpdate> Read(string text)
    {
        var l = new List<AppUpdate>(); var lines = text.Split('\n').Select(x => { x = x.TrimEnd('\r', ' '); return x.Substring(x.LastIndexOf('\r') + 1); }).ToList();
        for (int i = 1; i < lines.Count; i++)
        {
            if (!Regex.IsMatch(lines[i], "^-{20,}$")) continue;
            var at = Regex.Matches(lines[i - 1], @"\S+").Cast<Match>().Select(m => m.Index).ToList(); if (at.Count < 4) continue;
            for (i++; i < lines.Count && lines[i].Length > at[3] && lines[i][at[3] - 1] == ' '; i++)
            {
                string s = lines[i]; Func<int, string> part = n => (n + 1 < at.Count && s.Length > at[n + 1] ? s.Substring(at[n], at[n + 1] - at[n]) : s.Substring(at[n])).Trim();
                var u = new AppUpdate { Name = part(0), Id = part(1), Now = part(2), New = part(3) };
                if (u.Name == "" || u.New == "" || !Regex.IsMatch(u.Id, @"^[\w.+\-]+$") || l.Any(x => x.Id == u.Id)) continue; // a name that was cut off ends in "…"
                string why = Catalog.LockReason(u.Name, "", u.Id);
                string brand = Catalog.Brand(u.Name + " | " + u.Id);
                if (why == "Made for this device") u.Lock = (Catalog.Helper(brand) == "" ? brand + "'s own app" : Catalog.Helper(brand)) + " takes care of this one";
                else if (why == "Runs the cooling") u.Lock = "It runs the cooling. Update it in the app itself";
                else if (why == "Sound, screen or driver") u.Lock = brand == "NVIDIA" ? "Leave it to the NVIDIA app" : brand == "AMD" ? "Leave it to AMD Software" : "A driver. Leave it to " + ThisPc.Helper();
                l.Add(u);
            }
        }
        return l.OrderBy(u => u.Lock != "").ThenBy(u => u.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    // Opens winget's own window, so its progress and its questions can be seen. True when it says the update is in. "all": the app is there for everyone on this device, so it needs an administrator.
    public static bool Install(AppUpdate u, bool all) { return Start("upgrade", u.Id, all); }
    public static bool Ready { get { return File.Exists(Program); } }
    public static ProcessStartInfo Line(string what, string id) { return new ProcessStartInfo(Program, what + " --id " + id + " --exact --source winget") { UseShellExecute = true }; }
    public static bool Start(string what, string id, bool all)
    {
#if TEST
        what = "show"; // the test copy never changes an app
#endif
        if (all && Once.On)
        {
            string pid = Once.Ask("winget", what, id); if (pid == null) return false;
            if (pid != "") { int code = Once.Wait(pid); if (code != unchecked((int)0x8A150056)) return code == 0; } // this number: the installer doesn't want an administrator, so it goes the usual way
        }
        using (var p = Process.Start(Line(what, id))) { p.WaitForExit(); return p.ExitCode == 0; }
    }
}

public partial class PagesView
{
    List<AppUpdate> updates; string updatesAt = "", updatesBad = "", installing = ""; bool asking;

    int Newer { get { return updates == null ? 0 : updates.Count(u => u.Lock == ""); } } // without the ones their own maker takes care of

    void UpdatesPage()
    {
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var check = Small(updates == null ? "Check now" : "Check again", "Check for app updates", AskUpdates); check.IsEnabled = !asking && installing == ""; right.Children.Add(check); right.Children.Add(Small("Back", "Back to Home", delegate { Back(); }));
        int n = Newer;
        Top(Round("\uE777"), asking ? "Checking…" : updatesBad != "" ? "The check didn't finish" : updates == null ? "Which apps are out of date?" : n == 0 ? "Nothing to update here" : n == 1 ? "1 app has a newer version" : n + " apps have a newer version",
            asking ? "This can take a minute" : updatesBad != "" ? updatesBad : updates == null ? "Not checked yet" : "Checked at " + updatesAt, right);
        if (asking) { var bar = new ProgressBar { IsIndeterminate = Motion.On, Margin = new Thickness(0, 4, 12, 12) }; AutomationProperties.SetName(bar, "Checking for app updates"); box.Children.Add(bar); return; }
        if (updates == null) return;
        foreach (var x in updates)
        {
            var u = x; var d = new DockPanel();
            if (u.Lock == "") { var b = Small(installing == u.Id ? "Updating…" : "Update", "Update " + u.Name, delegate { AskInstall(u); }); b.IsEnabled = installing == ""; DockPanel.SetDock(b, Dock.Right); d.Children.Add(b); }
            d.Children.Add(AppIcons.Tile(win, AppIcons.For(u.Name, "", home.Known()), u.Name, "", 34)); var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock { Text = u.Name, FontWeight = FontWeights.SemiBold, FontSize = 14, TextWrapping = TextWrapping.Wrap }); var note = Note(u.Now + "  →  " + u.New + (u.Lock == "" ? "" : "\n" + u.Lock)); note.Margin = new Thickness(0, 2, 0, 0); sp.Children.Add(note);
            d.Children.Add(sp); box.Children.Add(new Border { Style = (Style)win.FindResource("Card"), Child = d });
        }
        var foot = Note("Some apps aren't in winget's list, such as some antivirus apps. They update by themselves or in the Microsoft Store."); foot.Margin = new Thickness(0, 8, 12, 8); box.Children.Add(foot);
    }

    void Again() { if (shown == "Updates") { var pane = Get<ScrollViewer>("More"); double at = pane.VerticalOffset; Show("Updates"); pane.UpdateLayout(); pane.ScrollToVerticalOffset(at); } }

    void AskUpdates()
    {
        if (asking || installing != "") return;
        ask("Check for app updates?", "Windows' own app installer, winget, downloads Microsoft's public list of app versions and compares it with your apps. It needs the internet.\n\nIt only looks. Nothing is updated until you choose an app.", "Check now", async delegate {
            asking = true; updatesBad = ""; Again(); var began = DateTime.Now;
            try { updates = await Task.Run(() => Updates.Check()); updatesAt = DateTime.Now.ToString("HH:mm"); home.UpdatesFound(Newer); } catch (Exception e) { updatesBad = e.Message; }
            asking = false; Again(); if (updatesBad == "") Finished("The update check is done", Newer == 0 ? "Nothing to update here." : Newer == 1 ? "1 app has a newer version." : Newer + " apps have a newer version.", began);
        });
    }

    void Finished(string head, string text, DateTime began, string page = "Updates") { if (shown != page || Get<ScrollViewer>("More").Visibility != Visibility.Visible) say(text); if (home.TellDone != null && (DateTime.Now - began).TotalSeconds > 4) home.TellDone(head, text, page); }

    void AskInstall(AppUpdate u)
    {
        if (installing != "") return;
        ask("Update " + u.Name + "?", "From " + u.Now + " to " + u.New + ".\n\nA winget window opens, downloads the new version and installs it. Windows may ask for a Yes.\n\nThe app can close while it updates. Save your work first, and don't do this during a call or a class.", "Update", async delegate {
            installing = u.Id; Again(); bool ok = false; string bad = ""; var began = DateTime.Now;
            try { ok = await Task.Run(() => Updates.Install(u, home.Known().Any(a => a.Hive == Microsoft.Win32.RegistryHive.LocalMachine && !a.IsStore && (a.Name == u.Name || u.Name.EndsWith("…") && a.Name.StartsWith(u.Name.TrimEnd('…')))))); } catch (Exception e) { bad = " Windows said: " + e.Message; }
            installing = ""; if (ok) { updates.Remove(u); home.UpdatesFound(Newer); } Again();
            string text = ok ? u.Name + " is updated." : u.Name + " wasn't updated. If you chose No when Windows asked for permission, nothing changed. Otherwise close the app and try again, or update it in the app itself." + bad; say(text); Finished(ok ? "The update is done" : "The update didn't finish", text, began);
        });
    }
}
