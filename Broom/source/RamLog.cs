// "RAM this week" on the Health page: which apps used the most RAM over seven days.
// Off until the user turns it on. Then Windows' own Task Scheduler starts Broom for a moment every 30 minutes. It notes the numbers and ends.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

public static class RamLog
{
    public class Use { public string Name = "", Path = ""; public long Sum, Most; public int Times; public long Average { get { return Sum / Math.Max(1, Times); } } }
    class Look { public DateTime When; public List<string[]> Apps; }

    const string File = "ram.txt";
#if TEST
    const string TaskName = "Broom test RAM notes";
#else
    const string TaskName = "Broom RAM notes";
#endif
    public static bool On { get { return Prefs.Get("ramlog", "off") == "on"; } }

    // One line for each look: when, then "name|MB|program" for each of the biggest apps.
    static Look Parse(string line)
    {
        string[] p = line.Split('\t'); DateTime when; if (!DateTime.TryParseExact(p[0], "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out when)) return null;
        long mb; return new Look { When = when, Apps = p.Skip(1).Select(x => x.Split('|')).Where(x => x.Length == 3 && long.TryParse(x[1], out mb)).ToList() };
    }
    static bool Recent(Look l) { return l != null && l.When <= DateTime.Now.AddMinutes(5) && (DateTime.Now - l.When).TotalDays < 7; }

    public static List<Use> Week(out int looks, out DateTime since)
    {
        var all = Notes.Read(File).Select(Parse).Where(Recent).ToList(); looks = all.Count; since = all.Count == 0 ? DateTime.Now : all.Min(l => l.When);
        var use = new Dictionary<string, Use>();
        foreach (var l in all) foreach (var a in l.Apps)
        {
            Use u; if (!use.TryGetValue(a[0], out u)) use[a[0]] = u = new Use { Name = a[0] };
            long bytes = long.Parse(a[1]) * 1048576; u.Sum += bytes; u.Most = Math.Max(u.Most, bytes); u.Times++; u.Path = a[2];
        }
        return use.Values.OrderByDescending(u => u.Average).ToList();
    }

    // Not more often than every ten minutes. Lines older than a week go.
    public static void Note()
    {
        if (!On) return;
        var old = Notes.Read(File).Where(x => Recent(Parse(x))).ToList(); if (old.Count > 0 && (DateTime.Now - Parse(old[old.Count - 1]).When).TotalMinutes < 10) return;
        var apps = Probe.Read().Apps.Where(a => a.Name != "Windows and drivers" && a.Name != "Broom" && a.Memory >= 31457280).Take(12);
        old.Add(DateTime.Now.ToString("s", CultureInfo.InvariantCulture) + string.Concat(apps.Select(a => "\t" + a.Name.Replace('|', ' ').Replace('\t', ' ') + "|" + a.Memory / 1048576 + "|" + a.Path)));
        Notes.Write(File, old, false);
    }

    // Returns what Windows said when it didn't work, or "".
    public static string Set(bool on)
    {
        try
        {
            dynamic service = Notices.Service(), root = service.GetFolder("\\");
            if (!on) { Prefs.Set("ramlog", "off"); bool there = true; try { root.GetTask(TaskName); } catch { there = false; } if (there) root.DeleteTask(TaskName, 0); return ""; }
            dynamic t = service.NewTask(0); t.RegistrationInfo.Description = "Broom notes every 30 minutes which apps use the most RAM. Turn it off on Broom's Health page.";
            t.Settings.StartWhenAvailable = true; t.Settings.DisallowStartIfOnBatteries = false; t.Settings.StopIfGoingOnBatteries = false; t.Settings.ExecutionTimeLimit = "PT2M";
            dynamic when = t.Triggers.Create(2); when.StartBoundary = DateTime.Today.ToString("s", CultureInfo.InvariantCulture); when.DaysInterval = 1; when.Repetition.Interval = "PT30M"; when.Repetition.Duration = "P1D";
            dynamic run = t.Actions.Create(0); run.Path = Assembly.GetExecutingAssembly().Location; run.Arguments = "--note";
            root.RegisterTaskDefinition(TaskName, t, 6, null, null, 3); Prefs.Set("ramlog", "on"); Note(); return "";
        }
        catch (Exception e) { return e.Message; }
    }
}

public partial class HealthView
{
    bool weekMoves; // Broom moves the switch itself
    public bool ToWeek; // came here from the tile on Home, so the page goes to that card

    void SetUpWeek()
    {
        var c = Get<CheckBox>("WeekSwitch"); RoutedEventHandler moved = delegate { if (!weekMoves) AskWeek(c); }; c.Checked += moved; c.Unchecked += moved;
    }

    void PutWeek() { weekMoves = true; Get<CheckBox>("WeekSwitch").IsChecked = RamLog.On; weekMoves = false; }

    async void ShowWeek()
    {
        try
        {
            PutWeek(); int looks = 0; DateTime since = DateTime.Now; var apps = store();
            var top = await Task.Run(() => { RamLog.Note(); return RamLog.Week(out looks, out since).Take(5).ToList(); });
            var box = Get<StackPanel>("WeekApps"); box.Children.Clear(); double most = top.Count == 0 ? 1 : Math.Max(1, top.Max(u => u.Average));
            foreach (var u in top)
            {
                box.Children.Add(Row(AppIcons.For(u.Name, u.Path, apps), u.Name, Size(u.Average), null, "Up to " + Size(u.Most) + (looks > 1 ? ", running in " + u.Times + " of " + looks + " looks" : "")));
                var bar = new ProgressBar { Value = 100 * u.Average / most, Margin = new Thickness(0, 2, 0, 6) }; AutomationProperties.SetName(bar, u.Name + " compared with the biggest"); box.Children.Add(bar);
            }
            Get<TextBlock>("WeekHint").Text = top.Count > 0 ? "Average while running. " + looks + (looks == 1 ? " look" : " looks") + " since " + since.ToString("d MMM, HH:mm") + "." : RamLog.On ? "The first numbers come in a moment." : "Turn this on to see which apps use the most RAM over a week.";
        }
        catch (Exception e) { say("Broom couldn't read its RAM notes. Windows said: " + e.Message); }
        if (!ToWeek) return;
        while (busy) await Task.Delay(50); // the list above it is still filling
        if (!ToWeek) return;
        ToWeek = false; var page = Get<ScrollViewer>("Health"); page.UpdateLayout(); page.ScrollToVerticalOffset(page.VerticalOffset + Get<Border>("WeekCard").TranslatePoint(new Point(0, 0), page).Y);
    }

    void AskWeek(CheckBox c)
    {
        bool on = c.IsChecked == true; PutWeek(); // the switch moves when it's really done
        ask(on ? "Note RAM use this week?" : "Stop noting RAM use?", on ? "Every 30 minutes, Windows starts Broom for a moment without a window, also when Broom is closed.\n\nIt notes the names of the apps that use the most RAM, and how much. Notes older than 7 days are removed.\n\nNothing is closed or changed, and the notes stay on this device."
            : "Broom stops noting, and its Windows task is removed. The numbers so far stay for up to 7 days.", on ? "Turn on" : "Turn off", async delegate {
            string bad = await Task.Run(() => RamLog.Set(on)); ShowWeek(); say(bad != "" ? "Windows didn't allow it: " + bad : on ? "Broom notes RAM use every 30 minutes." : "Broom no longer notes RAM use.");
        });
    }
}
