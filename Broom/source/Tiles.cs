// The tiles on Home: one for each thing Broom can do, so nothing has to be discovered by accident.
// A tile opens the page where the tool lives, or its notice. It never does anything by itself.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

public partial class HomeView
{
    readonly Dictionary<string, Button> tiles = new Dictionary<string, Button>();
    readonly Dictionary<string, TextBlock> lines = new Dictionary<string, TextBlock>();
    readonly List<UniformGrid> grids = new List<UniformGrid>();

    void Tiles()
    {
        SetUpMeters(); var box = Get<StackPanel>("HomeTiles"); big = true;
        var g = Group(box, "How is it doing?");
        Tile(g, "Storage", "\uEDA2", "Storage", "Free space", delegate { if (last == null) AskScan("Storage"); else GoStorage(); });
        Tile(g, "Slow", "\uEC4A", "Speed", "RAM and busy apps", delegate { Problem("Slow"); });
        Tile(g, "Fan", "\uECAD", "Heat or a loud fan", "What can cause it", delegate { Problem("Fan"); });
        if (ThisPc.Desktop) Tile(g, "Battery", "\uE945", "Power", "Power mode and sleep", delegate { Problem("Battery"); });
        else Tile(g, "Battery", "\uE83F", "Battery", "Health and use", delegate { Problem("Battery"); });

        big = false; g = Group(box, "Free up space");
        Tile(g, "Junk", "\uEA99", "Temporary files", "Safe to clean", delegate { if (last == null) AskScan("Storage"); else GoStorage(); });
        Tile(g, "Use", "\uEB05", "Storage use", "All in one picture", AskUse);
        foreach (var t in Tools()) { var x = t; Tile(g, "Tool" + x.Title.Replace(" ", ""), x.Symbol, x.Title, x.Short, delegate { AskTool(x); }); }
        Tile(g, "Browsers", "\uE774", "Browser history", "Cookies too", delegate { if (busy) { Wait(); return; } GoStorage(); if (browsers != null) { browsers.UpdateLayout(); browsers.BringIntoView(new Rect(0, 0, 10, 400)); } });

        g = Group(box, "Your apps");
        Tile(g, "Remove", "\uE74D", "Remove an app", "Leftovers too", delegate { go("Mine"); });
        Tile(g, "Makers", "\uEB95", "App companies", "Spot suspicious ones", Companies);
        Tile(g, "Updates", "\uE777", "App updates", "Newer versions", delegate { go("Updates"); });
        Tile(g, "Start", "\uE7E8", "Startup apps", "Turn off extras", delegate { go("Start"); });

        g = Group(box, "Health and upkeep");
        Tile(g, "Safety", "\uEA18", "Safety check", "Gaps and odd startup apps", delegate { Safety("check"); });
        Tile(g, "Weak", "\uE785", "Weak spots", "Old apps and settings", delegate { Safety("weak"); });
        Tile(g, "Virus", "\uEBE8", "Virus scan", "With ClamAV", delegate { Safety("virus"); });
        Tile(g, "One", "\uE8E5", "Scan one file", "Before you open it", delegate { Safety("one"); });
        Tile(g, "Wifi", "\uE701", "Wi-Fi check", "Is it protected?", delegate { Safety("wifi"); });
        Tile(g, "Extensions", "\uEA86", "Browser extensions", "What they can read", delegate { Safety("extensions"); });
        Tile(g, "Trackers", "\uE72E", "Tracker help", "Privacy in each browser", delegate { Safety("trackers"); });
        Tile(g, "Uses", "\uE722", "Camera and microphone", "Who may use them", delegate { Safety("uses"); });
        Tile(g, "Ram", "\uE950", "What's running", "RAM and processor", delegate { go("Health"); });
        Tile(g, "RamWeek", "\uE9D2", "RAM this week", "The biggest apps", RamWeek);
        Tile(g, "Quiet", "\uE708", "Quiet mode", "Cooler, a bit slower", AskQuiet);
        Tile(g, "Weekly", "\uE787", "Weekly reminder", "Offers to clean", AskWeekly);

        box.SizeChanged += delegate { Columns(box.ActualWidth); };
        States();
    }

    // Two, three or four side by side, whatever fits. The problems stay in twos, so their longer lines have room.
    void Columns(double width)
    {
        if (width <= 0) return;
        int n = Math.Max(2, Math.Min(4, (int)(width / 205)));
        for (int i = 0; i < grids.Count; i++) grids[i].Columns = i == 0 ? (n == 4 ? 4 : 2) : n;
    }

    UniformGrid Group(StackPanel box, string name)
    {
        var h = Heading(name, grids.Count == 0 ? 2 : 14); h.Margin = new Thickness(0, h.Margin.Top, 12, 8); box.Children.Add(h);
        var g = new UniformGrid { Columns = grids.Count == 0 ? 2 : 3, Margin = new Thickness(0, 0, 2, 0) }; grids.Add(g); box.Children.Add(g); return g;
    }

    bool big; // tiles with the picture at the top right, for the most common questions

    // A name with a few words under it. After a check, the value takes the place of those words.
    void Tile(UniformGrid g, string key, string symbol, string name, string about, Action act)
    {
        var line = new TextBlock { Text = about, Style = (Style)win.FindResource("Value") }; lines[key] = line; var d = new DockPanel();
        var pic = new TextBlock { Text = symbol, Style = (Style)win.FindResource("RowIcon"), Width = big ? double.NaN : 36, VerticalAlignment = big ? VerticalAlignment.Top : VerticalAlignment.Center }; DockPanel.SetDock(pic, big ? Dock.Right : Dock.Left); d.Children.Add(pic);
        var words = new StackPanel { VerticalAlignment = big ? VerticalAlignment.Top : VerticalAlignment.Center }; words.Children.Add(new TextBlock { Text = name, FontWeight = FontWeights.SemiBold, FontSize = big ? 16 : 14, TextWrapping = TextWrapping.Wrap }); words.Children.Add(line); d.Children.Add(words);
        var b = new Button { Name = "Tile" + key, Content = d, Style = (Style)win.FindResource("Tile"), MinHeight = big ? 74 : 56}; AutomationProperties.SetName(b, name); AutomationProperties.SetHelpText(b, about);
        b.Click += delegate { act(); }; tiles[key] = b; g.Children.Add(b); string also; places.Add(new Place { Symbol = symbol, Name = name, About = about, Words = Also.TryGetValue(key, out also) ? also : "", Go = act });
    }

    // ---- the four live numbers

    class Meter { public Border Bar; public TextBlock Value; }
    readonly Dictionary<string, Meter> meters = new Dictionary<string, Meter>();

    void SetUpMeters()
    {
        var g = Get<UniformGrid>("Meters"); if (ThisPc.Desktop) g.Columns = 3;
        foreach (var x in new[] { new[] { "Ram", "RAM in use" }, new[] { "Cpu", "Processor" }, new[] { "Disk", "Storage in use" }, new[] { "Charge", "Battery charge" } }.Where(x => x[0] != "Charge" || !ThisPc.Desktop)) // no battery, no meter
        {
            var m = new Meter { Bar = new Border { CornerRadius = new CornerRadius(4), VerticalAlignment = VerticalAlignment.Bottom, Height = 0 }, Value = new TextBlock { Name = "Now" + x[0], Text = "…", FontSize = 20, FontWeight = FontWeights.Bold } }; meters[x[0]] = m; m.Bar.SetResourceReference(Border.BackgroundProperty, "Bar");
            var track = new Border { Width = 8, Height = 48, CornerRadius = new CornerRadius(4), Child = m.Bar, Margin = new Thickness(0, 0, 14, 0) }; track.SetResourceReference(Border.BackgroundProperty, "Track");
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; words.Children.Add(m.Value); words.Children.Add(new TextBlock { Text = x[1], Style = (Style)win.FindResource("Note") });
            var d = new DockPanel(); d.Children.Add(track); d.Children.Add(words); g.Children.Add(d);
        }
        var sweep = (RotateTransform)win.FindName("ScanSweep");
        again.MouseEnter += delegate { Motion.Swing(sweep, RotateTransform.AngleProperty, -14, 12, 0.22); }; again.MouseLeave += delegate { sweep.BeginAnimation(RotateTransform.AngleProperty, null); };
    }

    public void Now()
    {
        double used, total; Probe.Ram(out used, out total); var d = new System.IO.DriveInfo(System.IO.Path.GetPathRoot(Environment.SystemDirectory)); int charge = Battery.Percent(); double cpu = Probe.Cpu();
        double ram = 100 * used / total; Meters("Ram", ram, ram >= 95 ? 2 : ram >= 85 ? 1 : 0); Meters("Cpu", cpu, cpu >= 85 ? 1 : 0); double full = 100.0 * (d.TotalSize - d.AvailableFreeSpace) / d.TotalSize; Meters("Disk", full, full >= 95 ? 2 : full >= 85 ? 1 : 0); if (!ThisPc.Desktop) Meters("Charge", charge, charge < 0 || charge > 20 ? 0 : charge > 7 ? 1 : 2);
    }

    void Meters(string key, double value, int level)
    {
        var m = meters[key]; m.Value.Text = value < 0 ? "…" : value.ToString("0") + "%"; m.Bar.SetResourceReference(Border.BackgroundProperty, Colours.BarOf(level)); Motion.To(m.Bar, FrameworkElement.HeightProperty, Math.Max(0, value) * 0.48, 0.6);
    }

    // Something is still running: go to where it shows its progress, and where a look can be stopped.
    void Wait() { go("Storage"); }

    // The big button on Home says what is running. "" puts its own words back.
    void Running(string line)
    {
        string words = line != "" ? line : last == null ? "Start health check" : "Check again"; Get<TextBlock>("ScanText").Text = words; AutomationProperties.SetName(again, words); BusyLine = line; if (line == "") Percent = 0; Changed();
    }
    public void Problem(string name) { if (last == null) AskScan(name); else Show(name); }

    // The tiles that are switches say how they stand.
    public void States()
    {
        lines["Quiet"].Text = IsQuiet ? "On" : "Off"; lines["Weekly"].Text = AutoOn() ? "On" : "Off";
    }

    static bool IsQuiet { get { return Probe.PowerMode() == "Best power efficiency"; } }

    void SetQuiet(bool on)
    {
        uint r = PowerSetActiveOverlayScheme(on ? Quiet : Guid.Empty);
        say(r != 0 ? "Windows didn't allow it. Change it in Settings, under Power." : on ? "Quiet mode is on. You can turn it off here too." : "Power mode is Balanced again.");
        if (last != null) last.Mode = Probe.PowerMode();
        States();
    }

    public void Companies() { go("Mine"); makers(); }
    public Action<string> Safety = delegate { }; // "check", "virus", "one", "weak", "wifi", "trackers", "extensions" or "uses"
    public void Line(string key, string text) { lines[key].Text = text; }

    void AskQuiet()
    {
        bool on = !IsQuiet;
        ask(on ? "Turn on quiet mode?" : "Turn off quiet mode?", on ? "Windows' power mode changes to Best power efficiency. Less heat, a quieter fan" + (ThisPc.Desktop ? "" : " and longer battery") + ", but everything runs a bit slower.\n\nYou can turn it off here again." : "Windows' power mode goes back to Balanced. The device is faster again, and can get a bit warmer.",
            on ? "Turn on" : "Turn off", delegate { SetQuiet(on); });
    }

    void AskWeekly()
    {
        bool on = !AutoOn();
        ask(on ? "Remind you once a week?" : "Stop the weekly reminder?", on ? "Once a week, when you open Broom, it offers to clean temporary files, crash reports and browser caches. It still asks first." : "Broom stops offering. You can still clean from the Storage page.",
            on ? "Turn on" : "Turn off", delegate { SetWeekly(on); });
    }

    public void SetWeekly(bool on) { SaveAuto(on, LastClean()); States(); if (clean == "Storage" && !busy) Storage(); say(on ? "Broom reminds you once a week." : "The weekly reminder is off."); }
    void AskTool(Tool t) { if (busy) { Wait(); return; } ask(t.Head, t.Body, "Look", delegate { Run(t); }); }

    void AskUse()
    {
        if (busy) { Wait(); return; }
        ask("Work out what's using the storage?", "Broom adds up the sizes of your files in Documents, Downloads, Desktop, Pictures, Music and Videos, and of your apps.\n\nIt only looks at names and sizes. Nothing is changed.", "Work it out", ShowUse);
    }
}
