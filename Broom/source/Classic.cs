// The pages Storage, Startup and Safety in the style Classic: one big thing on top, what needs a look as cards, and tools as tiles.
// House draws the same results in its rooms, see Rooms.cs. Broom for Mac has the same three pages (Pages.swift).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

static class Bits
{
    // Things next to each other, as many as fit: three at most.
    public static UniformGrid Many(double least)
    {
        var g = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 2, 0) }; g.SizeChanged += delegate { g.Columns = Math.Max(1, Math.Min(3, (int)(g.ActualWidth / least))); }; return g;
    }

    public static TextBlock Sign(Window win, string symbol, double size, string colour) { return Colours.Paint(new TextBlock { Text = symbol, FontFamily = (FontFamily)win.FindResource("Symbols"), FontSize = size, VerticalAlignment = VerticalAlignment.Center }, colour); }

    // A tool: its sign, its name and a few words. "say" is what it does, for a screen reader.
    public static Button Tile(Window win, string symbol, string title, string note, string say, Action act)
    {
        var d = new DockPanel(); var pic = Sign(win, symbol, 20, "Accent"); pic.Width = 34; d.Children.Add(pic); var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, FontSize = 14, TextWrapping = TextWrapping.Wrap }); sp.Children.Add(new TextBlock { Text = note, Style = (Style)win.FindResource("Note"), Margin = new Thickness(0, 2, 0, 0) }); d.Children.Add(sp);
        var b = new Button { Content = d, Style = (Style)win.FindResource("Tile") }; AutomationProperties.SetName(b, say); AutomationProperties.SetHelpText(b, note); b.Click += delegate { act(); }; return b;
    }

    // A switch that doesn't move by itself: "act" asks or does it, and then the page is drawn again.
    public static CheckBox Flip(Window win, bool on, string name, Action act)
    {
        bool mine = false; var c = new CheckBox { Style = (Style)win.FindResource("Switch"), IsChecked = on, VerticalAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(c, name);
        RoutedEventHandler moved = delegate { if (mine) return; mine = true; c.IsChecked = on; mine = false; act(); }; c.Checked += moved; c.Unchecked += moved; return c;
    }

    // The weekly reminder, at the end of a page.
    public static CheckBox Remind(Window win, string id, string name, string tip, bool on, Action<bool> set)
    {
        var line = new StackPanel { Orientation = Orientation.Horizontal }; var pic = Sign(win, "\uE787", 16, "Soft"); pic.Margin = new Thickness(0, 0, 10, 0); line.Children.Add(pic); line.Children.Add(new TextBlock { Text = "Remind me once a week", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
        var c = new CheckBox { Name = id, Style = (Style)win.FindResource("Switch"), IsChecked = on, Content = line, ToolTip = tip, Margin = new Thickness(-14, 0, 4, 8), HorizontalAlignment = HorizontalAlignment.Left }; AutomationProperties.SetName(c, name); c.Checked += delegate { set(true); }; c.Unchecked += delegate { set(false); }; return c;
    }
}

public partial class HomeView
{
    string shutNote = ""; Button useLook; // useLook: "Show what fills it"

    Button Little(string text, string name, Action act) { var b = new Button { Content = text, Style = (Style)win.FindResource("Small"), VerticalAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(b, name); b.Click += delegate { act(); }; return b; }

    void ClassicStorage()
    {
        var disk = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)); long total = disk.TotalSize, free = disk.AvailableFreeSpace; double left = 100.0 * free / total; bool known = Slices != null;
        if (known) foreach (var s in Slices) if (s.Colour == "UseRest") s.Bytes = Math.Max(0, total - free - Slices.Where(x => x != s && x.Name != "Free").Sum(x => x.Bytes)); // what isn't listed, also after a cleaning
        pageNote.Text = Folders.Text(free) + " of " + Folders.Text(total) + " is free" + (left < 5 ? ". It's nearly full, so Windows can get slow and updates may fail" : left < 15 ? ". It's getting full, and then Windows can get slow" : ". That's enough");

        var top = new DockPanel { Margin = new Thickness(0, 2, 12, 8) }; useLook = Little(known ? "Look again" : "Show what fills it", "Look: Storage use", AskUse); DockPanel.SetDock(useLook, Dock.Right); top.Children.Add(useLook);
        var name = Heading("What fills it", 0); name.Margin = new Thickness(0); name.VerticalAlignment = VerticalAlignment.Center; top.Children.Add(name); rows.Children.Add(top);
        var l = (known ? Slices.Where(s => s.Name != "Free") : new[] { new Slice { Name = "Used", Colour = "UseRest", Bytes = total - free } }).Concat(new[] { new Slice { Name = "Free", Colour = "Track", Bytes = free } }).ToList();
        var bar = new Grid { Height = 48, Margin = new Thickness(0, 0, 12, 10) }; AutomationProperties.SetName(bar, "Storage: " + string.Join(", ", l.Select(s => s.Name + " " + Folders.Text(s.Bytes)))); var some = l.Where(s => s.Bytes > 0).ToList();
        for (int i = 0; i < some.Count; i++)
        {
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(some[i].Bytes, GridUnitType.Star), MinWidth = 5 }); double a = i == 0 ? 10 : 0, b = i == some.Count - 1 ? 10 : 0;
            var part = new Border { CornerRadius = new CornerRadius(a, b, b, a), Margin = new Thickness(0, 0, b > 0 ? 0 : 2, 0), ToolTip = some[i].Name + ", " + Folders.Text(some[i].Bytes) }; part.SetResourceReference(Border.BackgroundProperty, some[i].Colour); Grid.SetColumn(part, i); bar.Children.Add(part);
        }
        rows.Children.Add(bar);
        if (known) { var g = Bits.Many(230); foreach (var s in l.Where(x => x.Name != "Free")) g.Children.Add(Kind(s)); rows.Children.Add(g); if (shutNote != "") rows.Children.Add(new TextBlock { Text = shutNote.Trim(), Style = (Style)win.FindResource("Note"), Margin = new Thickness(0, 0, 12, 0) }); }

        rows.Children.Add(Heading("Old files that can go", 14)); OldFiles();
        rows.Children.Add(Heading("Look through your own files", 16)); var tools = Bits.Many(200); foreach (var t in Tools()) { var x = t; tools.Children.Add(Bits.Tile(win, x.Symbol, x.Title, x.Short, "Look: " + x.Title, delegate { AskTool(x); })); } rows.Children.Add(tools);

        browsers = Heading("Browser history and cookies", 8); var web = Bits.Many(200);
        foreach (var x in new[] { new[] { "Chrome", "chrome.exe" }, new[] { "Edge", "msedge.exe" }, new[] { "Brave", "brave.exe" } }) { string browser = x[0], program = x[1]; if (ProgramPath(program) != "") web.Children.Add(Bits.Tile(win, "\uE774", browser, "You choose in " + browser, "Open " + browser, delegate { AskBrowser(browser, program); })); }
        if (web.Children.Count > 0) { rows.Children.Add(browsers); rows.Children.Add(web); }

        var end = new WrapPanel { Margin = new Thickness(0, 6, 12, 0) }; end.Children.Add(Bits.Remind(win, "StorageWeekly", "Weekly reminder", "Offers to clean when you open Broom", AutoOn(), on => { SaveAuto(on, LastClean()); States(); }));
        foreach (var b in new[] { Little("Biggest apps", "Open: See the biggest apps", biggest), Little("Windows' own cleanup", "Open: Windows' own cleanup", delegate { Open("ms-settings:storagerecommendations"); }), Little("Recycle Bin", "Open: Recycle Bin", delegate { Open("shell:RecycleBinFolder"); }) }) { b.Margin = new Thickness(0, 0, 8, 8); end.Children.Add(b); }
        rows.Children.Add(end);
    }

    // One colour of the bar. The user's own files open as a list, apps on their page. What belongs to Windows has no list.
    Button Kind(Slice s)
    {
        var d = new DockPanel(); var dot = new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center }; dot.SetResourceReference(Border.BackgroundProperty, s.Colour); d.Children.Add(dot);
        bool shut = s.Colour == "UseRest"; var go = Bits.Sign(win, "\uE76C", 11, "Soft"); go.Margin = new Thickness(8, 0, 0, 0); if (shut) go.Visibility = Visibility.Hidden; DockPanel.SetDock(go, Dock.Right); d.Children.Add(go);
        var size = Colours.Paint(new TextBlock { Text = Folders.Text(s.Bytes), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) }, "Soft"); DockPanel.SetDock(size, Dock.Right); d.Children.Add(size); d.Children.Add(new TextBlock { Text = s.Name, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
        var b = new Button { Content = d, Style = (Style)win.FindResource("Tile"), MinHeight = 38, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 10, 2), Background = Brushes.Transparent, BorderBrush = Brushes.Transparent, ToolTip = s.Note == "" ? null : s.Note, IsHitTestVisible = !shut, Focusable = !shut };
        AutomationProperties.SetName(b, s.Name + ", " + Folders.Text(s.Bytes)); b.Click += delegate { if (s.Colour == "Use1") biggest(); else if (s.Colour == "Use6") Open("shell:RecycleBinFolder"); else if (!shut) Run(KindTool(s.Name, s.Colour)); }; return b;
    }
    static Tool KindTool(string name, string colour)
    {
        string drive = Path.GetPathRoot(Environment.SystemDirectory), low = name.ToLowerInvariant();
        return new Tool { Title = name, Page = name, None = "Broom found none.", Tip = "Tick what you don't need.", Head = "Look through " + low + "?", Body = "Broom goes through your own folders, at names, sizes and dates only." + OnlyLooks, Go = t => Personal.Kind(Personal.OwnFolders(), colour, drive, t) };
    }

    void OldFiles()
    {
        if (last != null) foreach (var j in last.Junk) Cleaner.Recheck(j);
        var l = last == null ? new List<Junk>() : last.Junk; Func<List<Junk>> picked = delegate { return l.Where(j => j.Blocked == "" && chosen.Contains(j.Name)).ToList(); };
        var clean = Little("Clean", "Clean", delegate { Confirm(picked()); }); clean.Style = (Style)win.FindResource("Primary"); clean.FontSize = 14; clean.Margin = new Thickness(10, 0, 0, 0);
        var scan = Little(last == null ? "Scan" : "Scan again", "Scan for temporary files", delegate { AskScan("Storage"); }); if (last == null) scan.Style = (Style)win.FindResource("Primary"); scan.FontSize = 14;
        var words = Words("", last == null ? "Broom looks for what apps and Windows left behind. It only looks" : l.Count == 0 ? "It's tidy already. Scanned at " + scanned : "Left behind by apps and Windows. None of your own files. Scanned at " + scanned, false); var sum = (TextBlock)words.Children[0]; sum.Style = (Style)win.FindResource("PageTitleText"); sum.FontSize = l.Count == 0 ? 20 : 28;
        Action count = delegate { long n = picked().Sum(j => j.Bytes); clean.IsEnabled = n > 0; sum.Text = last == null ? "Not scanned yet" : l.Count == 0 ? "Nothing to clean" : n == 0 ? "Nothing ticked" : Folders.Text(n); };
        var top = new DockPanel(); if (l.Count > 0) { DockPanel.SetDock(clean, Dock.Right); top.Children.Add(clean); } DockPanel.SetDock(scan, Dock.Right); top.Children.Add(scan); top.Children.Add(words); var all = new StackPanel(); all.Children.Add(top);
        if (l.Count > 0)
        {
            var g = Bits.Many(250); g.Margin = new Thickness(0, 12, 0, 0);
            foreach (var x in l)
            {
                var j = x; bool shut = j.Blocked != ""; var d = new DockPanel { Margin = new Thickness(0, 0, 14, 0) }; var see = Little("\uE76C", (j.Bin ? "Open: " : "See files: ") + j.Name, delegate { if (j.Bin) Open("shell:RecycleBinFolder"); else ShowFiles(j); }); see.FontFamily = (FontFamily)win.FindResource("Symbols"); see.FontSize = 11; see.Padding = new Thickness(9, 4, 9, 4); see.MinHeight = 28; see.ToolTip = j.Bin ? "Open the Recycle Bin" : "See the files"; DockPanel.SetDock(see, Dock.Right); d.Children.Add(see);
                var line = new DockPanel(); var size = Colours.Paint(new TextBlock { Text = shut ? "Close it first" : Folders.Text(j.Bytes), Margin = new Thickness(8, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center }, "Soft"); DockPanel.SetDock(size, Dock.Right); line.Children.Add(size); line.Children.Add(new TextBlock { Text = j.Name, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
                var c = new CheckBox { IsChecked = !shut && chosen.Contains(j.Name), IsEnabled = !shut, Opacity = shut ? 0.6 : 1, Content = line, ToolTip = shut ? j.Blocked : j.Note, VerticalAlignment = VerticalAlignment.Center }; ToolTipService.SetShowOnDisabled(c, true); AutomationProperties.SetName(c, j.Name);
                c.Checked += delegate { chosen.Add(j.Name); count(); }; c.Unchecked += delegate { chosen.Remove(j.Name); count(); }; d.Children.Add(c); g.Children.Add(d);
            }
            all.Children.Add(g);
        }
        count(); var card = Card(all); card.Padding = new Thickness(20, 16, 20, 14); card.SetResourceReference(Border.BackgroundProperty, "Hero"); rows.Children.Add(card);
    }
}

public partial class HealthView
{
    readonly HashSet<int> opened = new HashSet<int>(); readonly HashSet<string> warned = new HashSet<string>(); bool locked;

    // The page Startup: how many, then what belongs together with one switch, and what is better left alone in one line.
    void ClassicStart(List<StartupApp> l)
    {
        startRows.Children.Clear(); var free = l.Where(a => a.CanSwitch).ToList(); var shut = l.Where(a => !a.CanSwitch).ToList(); int on = l.Count(a => a.On), last = StartupApp.Bunches.Length - 1; var easy = free.Where(a => a.On && a.Bunch < 2).ToList();
        foreach (var a in free.Where(x => x.Made.Level == Trust.Closer)) if (warned.Add(a.Name)) opened.Add(a.Bunch); // one that needs a closer look is never hidden at first
        var top = new DockPanel(); if (easy.Count > 0) { var b = new Button { Content = easy.Count == 1 ? "Turn it off" : "Turn off those " + easy.Count, Style = (Style)win.FindResource("Primary"), FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) }; b.Click += delegate { Several(easy, false); }; DockPanel.SetDock(b, Dock.Right); top.Children.Add(b); }
        top.Children.Add(new TextBlock { Text = on.ToString(), Style = (Style)win.FindResource("PageTitleText"), FontSize = 40, Margin = new Thickness(0, 0, 18, 0), VerticalAlignment = VerticalAlignment.Center }); var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; top.Children.Add(words);
        words.Children.Add(new TextBlock { Text = on == 1 ? "app starts with Windows" : "apps start with Windows", Style = (Style)win.FindResource("PageTitleText"), FontSize = 20 }); words.Children.Add(Soft(easy.Count == 1 ? easy[0].Name + " can be off. You can open it yourself when you need it" : easy.Count > 1 ? easy.Count + " of them can be off. You can open those yourself when you need them" : free.Any(a => a.On) ? "Turn off what you don't need right after starting. The apps themselves stay" : "Nothing here needs your attention"));
        var hero = new Border { Style = (Style)win.FindResource("Card"), Padding = new Thickness(20, 14, 20, 14), Margin = new Thickness(0, 0, 0, 8), Child = top }; hero.SetResourceReference(Border.BackgroundProperty, "Hero"); startRows.Children.Add(hero);
        Group("Can be off", 0, 1, free); Group("Better keep on, if you use them", 2, last - 1, free); Group("You decide", last, last, free);
        if (shut.Count == 0) return;
        var line = new WrapPanel { Margin = new Thickness(0, 14, 0, 6) }; var pic = Bits.Sign(win, "\uE72E", 15, "Soft"); pic.Margin = new Thickness(0, 0, 10, 0); line.Children.Add(pic); line.Children.Add(Colours.Paint(new TextBlock { Text = shut.Count + (shut.Count == 1 ? " more is" : " more are") + " better left alone", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) }, "Soft"));
        var show = new Button { Content = locked ? "Hide" : "Show", Style = (Style)win.FindResource("Small") }; AutomationProperties.SetName(show, (locked ? "Hide" : "Show") + " what is better left alone"); show.Click += delegate { locked = !locked; Redraw(l, "what is better left alone"); }; line.Children.Add(show); startRows.Children.Add(line);
        if (locked) foreach (var a in shut) startRows.Children.Add(new Border { Style = (Style)win.FindResource("Card"), Margin = new Thickness(0, 0, 0, 8), Padding = new Thickness(14, 5, 14, 5), Child = Row(a.Icon, a.Name, a.On ? "On" : "Off", null, Who(a, a.Lock != "" ? a.Lock : "Change it in the app itself"), a.Made.Level == Trust.Closer) });
    }

    // Draws it again, and gives the keyboard back to the button that was pressed.
    void Redraw(List<StartupApp> l, string name) { ClassicStart(l); startRows.UpdateLayout(); var b = Buttons(startRows).FirstOrDefault(x => AutomationProperties.GetName(x).EndsWith(name)); if (b != null) b.Focus(); }
    static IEnumerable<Button> Buttons(DependencyObject o) { foreach (var x in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()) { var b = x as Button; if (b != null) yield return b; foreach (var y in Buttons(x)) yield return y; } }

    static string Who(StartupApp a, string why) { return string.Join("  ·  ", new[] { a.Made.Level == Trust.NotChecked && a.Company == "" ? "" : a.Made.Text(a.Company), why }.Where(x => x != "").ToArray()); }

    void Several(List<StartupApp> l, bool on) { if (l.Count == 1) AskSwitch(l[0]); else AskAll(l, on); }

    void Group(string name, int from, int to, List<StartupApp> free)
    {
        if (!free.Any(a => a.Bunch >= from && a.Bunch <= to)) return; startRows.Children.Add(new TextBlock { Text = name, Style = (Style)win.FindResource("CardTitle"), Margin = new Thickness(0, 12, 0, 8) });
        for (int i = from; i <= to; i++)
        {
            int at = i; var l = free.Where(a => a.Bunch == at).ToList(); if (l.Count == 0) continue; string title = StartupApp.Bunches[i][0]; int on = l.Count(a => a.On); bool all = opened.Contains(i);
            var d = new DockPanel(); var flip = Bits.Flip(win, on > 0, title + ", all", delegate { Several(l.Where(a => a.On == on > 0).ToList(), on == 0); }); DockPanel.SetDock(flip, Dock.Right); d.Children.Add(flip);
            var more = new Button { Content = all ? "\uE70E" : "\uE70D", FontFamily = (FontFamily)win.FindResource("Symbols"), Style = (Style)win.FindResource("Small"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), ToolTip = all ? "Close" : "See each one" }; AutomationProperties.SetName(more, (all ? "Close: " : "Open: ") + title); more.Click += delegate { if (!opened.Remove(at)) opened.Add(at); Redraw(Starters, ": " + title); }; DockPanel.SetDock(more, Dock.Right); d.Children.Add(more);
            var how = Soft(l.Count == 1 ? (on == 1 ? "On" : "Off") : on + " of " + l.Count + " on"); how.Margin = new Thickness(12, 0, 0, 0); DockPanel.SetDock(how, Dock.Right); d.Children.Add(how);
            var pics = new StackPanel { Orientation = Orientation.Horizontal, Width = 92 }; foreach (var a in l.Take(3)) { var p = AppIcons.Tile(win, a.Icon, a.Name, "", 30); p.Margin = new Thickness(0, 0, -6, 0); pics.Children.Add(p); } d.Children.Add(pics);
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; words.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, FontSize = 14, TextWrapping = TextWrapping.Wrap }); words.Children.Add(Soft(StartupApp.Bunches[i][1])); if (!all) words.Children.Add(new TextBlock { Text = string.Join(", ", l.Select(a => a.Name)), FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) }); d.Children.Add(words);
            var inside = new StackPanel(); inside.Children.Add(d);
            if (all) { var each = new StackPanel { Margin = new Thickness(92, 8, 0, 0) }; foreach (var a in l) { var x = a; each.Children.Add(Row(a.Icon, a.Name, "", Bits.Flip(win, a.On, (a.On ? "Turn off " : "Turn on ") + a.Name + " at startup", delegate { AskSwitch(x); }), Who(a, ""), a.Made.Level == Trust.Closer)); } inside.Children.Add(each); }
            var card = new Border { Style = (Style)win.FindResource("Card"), Margin = new Thickness(0, 0, 0, 8), Padding = new Thickness(16, 10, 4, 10), Child = inside }; Whole.Row(card, more); startRows.Children.Add(card);
        }
    }
}

public partial class PagesView
{
    bool fine; int cards = 4; // fine: what looks fine is shown too

    void ClassicSafety()
    {
        bool can = working == "", clam = Virus.Scanner != ""; string last = Prefs.Get("virusscan", ""); fresh = null;
        var s = Over(clam, last); var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; // the next step, and the whole check again
        if (s.Part != "") { var next = Small(s.Part == "check" || s.Part == "wifi" ? "Check" : s.Part != "scan" ? "Look" : clam ? "Scan" : "Get it", s.Part == "check" ? "Start the safety check" : s.Note, delegate { if (s.Part == "check") AskSafety(); else if (s.Part == "scan") AskVirus(); else AskLook(s.Part); }); next.Style = (Style)win.FindResource("Primary"); next.FontSize = 14; right.Children.Add(next); }
        if (s.Part != "check") right.Children.Add(Small(sure == null ? "Check" : "Check again", "Start the safety check", delegate { AskSafety(); })); foreach (Button b in right.Children) { b.IsEnabled = can; b.Margin = new Thickness(10, 0, 0, 0); }
        var pic = Round(s.Level < 0 ? "\uEA18" : Colours.Sign(s.Level)); if (s.Level >= 0) { Colours.Paint((TextBlock)pic.Child, Colours.Of(s.Level)); pic.SetResourceReference(Border.BorderBrushProperty, Colours.Of(s.Level) + "Edge"); } Top(pic, s.Title, s.Note, right);
        if (!can)
        {
            var d = new DockPanel(); var stop = Small("Stop", "Stop: " + working, delegate { Virus.Stop(); say("Stopping…"); }); DockPanel.SetDock(stop, Dock.Right); if (working != Getting) d.Children.Add(stop); // winget's own window has the say there
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; workText = new TextBlock { Name = "SafetyWork", FontWeight = FontWeights.SemiBold, FontSize = 14 }; workBar = new ProgressBar { Margin = new Thickness(0, 8, 0, 2) }; AutomationProperties.SetName(workBar, working); sp.Children.Add(workText); sp.Children.Add(workBar); d.Children.Add(sp);
            box.Children.Add(new Border { Style = (Style)win.FindResource("Card"), Child = d }); Bar();
        }
        if (one != null) Shown(one);
        if (bad.Count > 0) { Head("What the scan found"); foreach (var c in bad) Found(c); var maybe = Note("A scanner can be wrong, mostly about small free programs. Before you remove an app, let your antivirus look at the file too: choose Show, then right-click it."); maybe.Margin = new Thickness(0, 4, 12, 8); box.Children.Add(maybe); }

        // What needs a look, as cards. What was just asked for comes first.
        var results = new[] { new { Key = "check", Name = "Protection", All = sure }, new { Key = "weak", Name = "Weak spots", All = weak }, new { Key = "wifi", Name = "Wi-Fi", All = wifi }, new { Key = "extensions", Name = "Extensions", All = added }, new { Key = "uses", Name = "Camera and microphone", All = uses } }.Where(x => x.All != null).OrderBy(x => x.Key == newest ? 0 : 1).ToList();
        var just = results.Where(x => x.Key == newest && x.Key != "check").SelectMany(x => x.All).Where(x => x.Level > 0).ToList(); var odd = Odds.Where(x => x != one).OrderBy(x => just.Any(j => j.Title == x.Title && j.Note == x.Note) ? 0 : 1).ToList();
        if (odd.Count > 0)
        {
            var g = Bits.Many(300); g.Margin = new Thickness(0, 6, 0, 0); foreach (var x in odd.Take(cards)) g.Children.Add(OddCard(x)); box.Children.Add(g); if (just.Count > 0) fresh = g;
            if (odd.Count > cards) { var more = Small("Show " + (odd.Count - cards) + " more", "Show all that needs a look", delegate { cards = 999; Mine(); }); more.HorizontalAlignment = HorizontalAlignment.Left; more.Margin = new Thickness(0, 0, 0, 8); box.Children.Add(more); }
        }

        // What needs none, in one line that opens.
        if (results.Any(x => x.All.Any(y => y.Level <= 0)))
        {
            var good = results.Where(x => !x.All.Any(y => y.Level > 0)).Select(x => x.Name).ToList(); bool show = fine || newest != "" && newest != "check" && newest != "trackers" && just.Count == 0;
            var d = new DockPanel { Margin = new Thickness(4, 8, 12, 8) }; var b = Small(show ? "Hide" : "Show", (show ? "Hide" : "Show") + " what looks fine", delegate { fine = !show; if (newest != "trackers") newest = "check"; Mine(); }); DockPanel.SetDock(b, Dock.Right); d.Children.Add(b); var tick = Bits.Sign(win, "\uE73E", 16, "Good"); tick.Margin = new Thickness(0, 0, 12, 0); d.Children.Add(tick);
            d.Children.Add(new TextBlock { Text = good.Count == 0 ? "Also looked at" : good.Count == 1 ? "1 part looks fine" : good.Count + " parts look fine", FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) }); d.Children.Add(Colours.Paint(new TextBlock { Text = string.Join(", ", good), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }, "Soft")); box.Children.Add(d); if (fresh == null) fresh = d;
            if (show) foreach (var x in results) foreach (string part in x.All.Where(y => y.Level <= 0).Select(y => y.Part).Distinct()) Part(part, x.All.Where(y => y.Level <= 0 && y.Part == part).ToList());
        }
        if (trackers != null && trackers.Count > 0) { int at = box.Children.Count; Part(Trackers, trackers); if (newest == "trackers") fresh = box.Children[at]; }

        Head("When you need it"); var tiles = Bits.Many(200);
        tiles.Children.Add(Bits.Tile(win, "\uE8E5", "Scan one file", "Before you open it. You can also drop it here", "Choose a file to scan", ChooseOne));
        tiles.Children.Add(Bits.Tile(win, "\uEBE8", clam ? "Virus scan" : "Get ClamAV", !clam ? "A free virus scanner" : last == "" ? "Not done yet" : last, clam ? "Scan for viruses" : "Get ClamAV", AskVirus));
        tiles.Children.Add(Bits.Tile(win, "\uE701", "Wi-Fi check", "For a network you don't know", "Check the Wi-Fi", delegate { AskLook("wifi"); }));
        tiles.Children.Add(Bits.Tile(win, "\uEA86", "Browser extensions", "What each one can read", "Look at browser extensions", delegate { AskLook("extensions"); }));
        tiles.Children.Add(Bits.Tile(win, "\uE72E", "Tracker help", "Privacy in each browser", "Show the privacy setting of each browser", ShowTrackers));
        tiles.Children.Add(Bits.Tile(win, "\uEB95", "App companies", "Spot apps that were changed", "Check the companies of your apps", home.Companies)); tiles.IsEnabled = can; box.Children.Add(tiles);
        box.Children.Add(Bits.Remind(win, "SafetyWeeklySwitch", "Weekly safety reminder", "Offers the safety check when you open Broom", Weekly, SetWeekly));
        var foot = Note("Broom only looks when you ask. It doesn't replace the antivirus on this device, which watches all the time."); foot.Margin = new Thickness(0, 4, 12, 8); box.Children.Add(foot);
    }

    void Part(string part, List<Sure> l)
    {
        Head(part); foreach (var s in l.Take(most)) Shown(s); if (l.Count <= most) return;
        var more = Small("Show more (" + (l.Count - most) + " left)", "Show more: " + part, delegate { most *= 3; Mine(); }); more.HorizontalAlignment = HorizontalAlignment.Left; more.Margin = new Thickness(0, 4, 0, 8); box.Children.Add(more);
    }

    // An extension has no button of its own. It's changed in its browser, and that has a line with one.
    Border OddCard(Sure s)
    {
        var from = Helps(s).Length > 0 || added == null ? s : added.FirstOrDefault(x => x.Part == s.Part && x.From != null) ?? s; var top = new StackPanel { Orientation = Orientation.Horizontal }; var pic = AppIcons.Tile(win, s.Icon, s.App, s.App != "" ? "" : Colours.Sign(s.Level), 24); top.Children.Add(pic); var part = Note(s.Part); part.VerticalAlignment = VerticalAlignment.Center; top.Children.Add(part);
        var name = new TextBlock { Text = s.Title, FontWeight = FontWeights.SemiBold, FontSize = 16, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 4) }; var ends = new WrapPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 10, 0, 0) }; foreach (var b in Helps(from)) { b.Margin = new Thickness(0, 0, 8, 0); ends.Children.Add(b); }
        var d = new DockPanel(); foreach (var x in new FrameworkElement[] { top, name }) { DockPanel.SetDock(x, Dock.Top); d.Children.Add(x); } var note = new TextBlock { Text = s.Note, TextWrapping = TextWrapping.Wrap, FontSize = 13 }; DockPanel.SetDock(note, Dock.Top); d.Children.Add(note); d.Children.Add(ends);
        var card = new Border { Style = (Style)win.FindResource("Card"), Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 0, 10, 10), Child = d }; Colours.Result(card, name, s.App == "" && s.Icon == null ? (TextBlock)((Grid)pic).Children[0] : null, s.Level); return card;
    }
}
