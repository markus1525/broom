// The style House: the bar on top, the picture at the left and the panel at the right. The panel is the page of Classic wherever that page is fine as it is,
// so checks, questions, lists and progress are the same in both styles. The drawings are in House.cs.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

// The pieces of a panel.
public class Kit
{
    readonly Window win; readonly Panel into; public Kit(Window w, Panel p) { win = w; into = p; }
    public static string Count(int n, string one, string many) { return n + " " + (n == 1 ? one : many); }
    Style S(string n) { return (Style)win.FindResource(n); }

    public void Small(string t) { into.Children.Add(new TextBlock { Text = t, Style = S("HouseHead"), Margin = new Thickness(0, into.Children.Count == 0 ? 2 : 16, 8, 5), TextWrapping = TextWrapping.Wrap }); }
    public void Fine(string t) { into.Children.Add(new TextBlock { Text = t, Style = S("Note"), Margin = new Thickness(0, 1, 8, 3) }); }

    // One line: a picture, a name, and what there is to say about it.
    public DockPanel Line(string name, string value, string note, ImageSource icon, string symbol, UIElement right)
    {
        var d = new DockPanel(); if (right != null) { DockPanel.SetDock(right, Dock.Right); d.Children.Add(right); }
        if (value != "") { var v = Colours.Paint(new TextBlock { Text = value, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) }, "Soft"); DockPanel.SetDock(v, Dock.Right); d.Children.Add(v); }
        if (icon != null || symbol != "") d.Children.Add(AppIcons.Tile(win, icon, name, symbol == "letter" ? "" : symbol, 22));
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; sp.Children.Add(new TextBlock { Text = name, FontSize = 13.5, TextTrimming = TextTrimming.CharacterEllipsis }); if (note != "") sp.Children.Add(new TextBlock { Text = note, Style = S("Note") }); d.Children.Add(sp); return d;
    }

    public void Fact(string name, string value = "", string note = "", ImageSource icon = null, string symbol = "", UIElement right = null)
    {
        var b = new Border { MinHeight = 34, Padding = new Thickness(0, 5, 0, 5), Margin = new Thickness(0, 0, 8, 0), BorderThickness = new Thickness(0, 0, 0, 1), Child = Line(name, value, note, icon, symbol, right) }; b.SetResourceReference(Border.BorderBrushProperty, "Rule"); into.Children.Add(b);
    }

    // A line that opens something.
    public Button Go(string symbol, string name, string note, Action act, ImageSource icon = null, string value = "", bool chosen = false)
    {
        var b = new Button { Style = S("PanelLine"), Content = Line(name, value, note, icon, symbol, null) }; AutomationProperties.SetName(b, name); AutomationProperties.SetHelpText(b, (value + " " + note).Trim()); b.Click += delegate { act(); };
        if (chosen) { var ink = H.B(Colours.Light ? H.Cream : H.Ink); b.SetResourceReference(Control.BackgroundProperty, "Cream"); b.Foreground = ink; foreach (var t in Words((DockPanel)b.Content)) t.Foreground = ink; AutomationProperties.SetItemStatus(b, "Chosen"); } into.Children.Add(b); return b;
    }

    static IEnumerable<TextBlock> Words(DependencyObject o) { foreach (var c in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()) { if (c is TextBlock) yield return (TextBlock)c; else foreach (var t in Words(c)) yield return t; } }

    // A problem in one line.
    public void Worry(int level, string text, Action act)
    {
        var b = Go(Colours.Sign(level), text, "", act); var l = Words((DockPanel)b.Content).ToList(); Colours.Paint(l[0], Colours.Of(level)); l[l.Count - 1].TextWrapping = TextWrapping.Wrap;
    }

    public Button Wide(string text, Action act, bool main = false, bool on = true)
    {
        var b = new Button { Style = S(main ? "WideMain" : "Wide"), Content = new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis }, IsEnabled = on }; AutomationProperties.SetName(b, text); b.Click += delegate { act(); }; into.Children.Add(b); return b;
    }

    public Button Chip(string text, string name, Action act) { var b = new Button { Style = S("Small"), Content = text, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) }; AutomationProperties.SetName(b, name); b.Click += delegate { act(); }; return b; }

    public void Level(string name, double percent, int level)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 6, 8, 6) }; var d = new DockPanel(); var v = Colours.Paint(new TextBlock { Text = percent < 0 ? "…" : percent.ToString("0") + "%" }, "Soft"); DockPanel.SetDock(v, Dock.Right); d.Children.Add(v);
        if (level > 0) { var s = Colours.Paint(new TextBlock { Text = Colours.Sign(level), FontFamily = (FontFamily)win.FindResource("Symbols"), Margin = new Thickness(0, 2, 8, 0) }, Colours.Of(level)); DockPanel.SetDock(s, Dock.Right); d.Children.Add(s); }
        d.Children.Add(new TextBlock { Text = name, FontSize = 13.5 }); sp.Children.Add(d); var bar = new ProgressBar { Value = Math.Max(0, percent), Margin = new Thickness(0, 6, 0, 0) }; bar.SetResourceReference(Control.ForegroundProperty, Colours.BarOf(level)); AutomationProperties.SetName(bar, name); sp.Children.Add(bar); into.Children.Add(sp);
    }

    public void Add(UIElement e) { into.Children.Add(e); }
}

// One of the two boards. Its parts can be pressed, and Broom's broom goes to the one it looks at.
class Board
{
    public readonly Grid Root = new Grid(); readonly Viewbox holder = new Viewbox { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false }; readonly Canvas things = new Canvas(); public readonly Scene Scene;
    readonly Dictionary<string, int> seen = new Dictionary<string, int>(); readonly Dictionary<string, Point> at; string busy = "", now = ""; bool runs;

    public Board(Window w, string set, Dictionary<string, Point> at)
    {
        this.at = at; Root.Children.Add(new Art((c, sw, sh, t) => { c.Box(0, 0, sw, sh, H.Calm); c.Box(0, sh * 0.62, sw, sh * 0.38, H.Soft(H.Wall, 0.45)); })); Root.Children.Add(holder); Root.Children.Add(things); Scene = new Scene(w, holder, set, false);
    }

    public void Sync(Dictionary<string, int> levels, string part, bool running)
    {
        Scene.Theme(); if (running && !runs) { Scene.Begin(); seen.Clear(); busy = ""; } runs = running;
        if (part != busy) { busy = part; if (part != "" && at.ContainsKey(part)) { seen.Remove(part); Scene.Look(part); } }
        foreach (var l in levels) { int was; if (l.Key == part || !at.ContainsKey(l.Key) || seen.TryGetValue(l.Key, out was) && was == l.Value) continue; seen[l.Key] = l.Value; Scene.Found(l.Key, "", l.Value); }
        if (!running) Scene.End();
    }

    public void Fill(double w, double h, string sig, Func<string, string> name, Func<string, string> value, Func<string, int> level, string chosen, Action<string> act)
    {
        double k = Math.Min(w / 620, h / 470); holder.Width = 590 * k; holder.Height = 400 * k; sig = w + " " + h + sig + chosen + (act == null) + Colours.Light + string.Join("|", at.Keys.Select(x => value(x) + level(x))); if (sig == now) return; now = sig;
        var f = Keyboard.FocusedElement as Thing; string had = f != null && things.IsAncestorOf(f) ? f.Key : ""; things.Children.Clear(); double big = Math.Max(1, k); LiveCat.Place(things, 64 * big, h - 14, 0.62 * big, H.Cream); var names = new List<UIElement>();
        foreach (var x in at)
        {
            string key = x.Key; double tw = 122 * k, th = 100 * k; int l = level(key); var line = new StackPanel { Orientation = Orientation.Horizontal };
            if (l >= 0) line.Children.Add(Colours.Paint(new TextBlock { Text = Colours.Sign(l), FontFamily = (FontFamily)Application(things, "Symbols"), FontSize = 12, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center }, Colours.Of(l)));
            line.Children.Add(Colours.Paint(new TextBlock { Text = name(key), FontSize = 12.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center }, "Cream"));
            var pill = new Border { Child = line, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Padding = new Thickness(10, 3, 10, 4), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 4) }; pill.SetResourceReference(Border.BackgroundProperty, "Panel"); pill.SetResourceReference(Border.BorderBrushProperty, "Line");
            string v = value(key); var t = new Thing("Part" + key, name(key), v == "" ? "Not checked yet" : v, act == null ? "" : "Click to see more", Thing.Round(tw, th, 14), new Grid { Width = tw, Height = th }, act == null ? null : new Action(delegate { act(key); }), key == chosen);
            Canvas.SetLeft(t, w / 2 + (x.Value.X - 295) * k - tw / 2); Canvas.SetTop(t, h / 2 + (x.Value.Y - 200) * k - th / 2 + 8 * k); things.Children.Add(t); if (t.Key == had) t.Loaded += delegate { t.Focus(); };
            var over = new Grid { Width = tw + 80, Height = th, IsHitTestVisible = false, Children = { pill } }; Canvas.SetLeft(over, Canvas.GetLeft(t) - 40); Canvas.SetTop(over, Canvas.GetTop(t)); names.Add(over);
        }
        foreach (var n in names) things.Children.Add(n); // the names stand above every border
    }
    static object Application(FrameworkElement e, string name) { return e.TryFindResource(name) ?? new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"); }
}

// Two pictures to choose the style from. The chosen one has a thick border and a tick.
public static class StylePick
{
    static ImageSource Picture(string name) { using (var s = typeof(StylePick).Assembly.GetManifestResourceStream(name + (Colours.Light ? "-light.jpg" : "-dark.jpg"))) { if (s == null) return null; var b = BitmapDecoder.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0]; b.Freeze(); return b; } }

    public static UIElement Make(Window win, bool house, Action<bool> act)
    {
        var g = new UniformGrid { Columns = 2, Margin = new Thickness(0, 2, 12, 8), MaxWidth = 640, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (bool h in new[] { false, true })
        {
            bool mine = h; string name = h ? "House" : "Classic", note = h ? "Rooms, and a cat that cleans" : "Cards and a menu at the side"; var sign = Colours.Paint(new TextBlock { FontFamily = (FontFamily)win.FindResource("Symbols"), FontSize = 17, Margin = new Thickness(0, 2, 10, 0) }, "Cream");
            var words = new StackPanel(); words.Children.Add(new TextBlock { Text = name, FontSize = 16, FontWeight = FontWeights.SemiBold }); words.Children.Add(new TextBlock { Text = note, Style = (Style)win.FindResource("Note") });
            var under = new DockPanel { Margin = new Thickness(0, 9, 0, 0) }; under.Children.Add(sign); under.Children.Add(words); var all = new StackPanel(); var pic = new Image { Source = Picture("style-" + name.ToLowerInvariant()), Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(pic, BitmapScalingMode.HighQuality); all.Children.Add(pic); all.Children.Add(under);
            var card = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(9), Child = all, Background = Brushes.Transparent };
            var b = new RadioButton { Name = "Style" + name, GroupName = "Style", IsChecked = h == house, Content = card, Margin = new Thickness(0, 0, 12, 0), Cursor = Cursors.Hand, Template = new ControlTemplate(typeof(RadioButton)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) }, FocusVisualStyle = (Style)win.TryFindResource("Focus") }; b.SetResourceReference(Control.ForegroundProperty, "Cream");
            AutomationProperties.SetName(b, name + ". " + note); Action draw = delegate { bool on = b.IsChecked == true; double w = on ? 3 : b.IsMouseOver ? 2 : 1; card.BorderThickness = new Thickness(w); card.Margin = new Thickness(3 - w); card.SetResourceReference(Border.BorderBrushProperty, on || b.IsMouseOver ? "Cream" : "Line"); sign.Text = on ? "\uEC61" : "\uEA3A"; };
            draw(); b.MouseEnter += delegate { draw(); }; b.MouseLeave += delegate { draw(); }; b.Unchecked += delegate { draw(); }; b.Checked += delegate { draw(); act(mine); }; g.Children.Add(b);
        }
        return g;
    }
}

public class PartSeen { public string Value = ""; public int Level; }
public class Crate { public string Key = "", Name = "", Line = "", Value = "", Does = ""; public double Bytes; public int Look; public bool Open, Chosen; public Action Act; }
public class Hit { public string Symbol = "", Name = "", About = ""; public ImageSource Icon; public Action Go; }

// ---- the window

public partial class Broom
{
    static readonly string[] Pages5 = { "Storage", "Start", "Mine", "Health", "Safety" }, Wides = { "History", "Notices", "Settings", "Pc", "Account", "About" };
    Action<string, string, string, Action> asks; readonly HouseArt house = new HouseArt(); readonly Grid homeStage = new Grid(); readonly Canvas homeThings = new Canvas(); readonly DockPanel appStage = new DockPanel(), appTools = new DockPanel(); readonly Grid away = new Grid { Visibility = Visibility.Collapsed }; readonly Canvas appFloor = new Canvas { Height = 82, ClipToBounds = true }; readonly Border shelves = new Border();
    Board parts, guards; int room; AppItem pick; bool everything, halt, queued, keep, inGround; string oddNow = "", stageNow = "", rowsNow = "", liveNow = "", endsNow = "", barNow = "", was = ""; readonly List<Action> back = new List<Action>(); Thing backOne;

    void SetUpHouse()
    {
        home.Changed = health.Changed = pages.Changed = Rooms; pages.Choose = Choose; Tip.SetUp(Get<Canvas>("TipLayer")); homeStage.Children.Add(house.Picture); homeStage.Children.Add(house.Cat); win.Activated += delegate { LiveCat.Front(true); }; win.Deactivated += delegate { LiveCat.Front(false); }; homeStage.Children.Add(homeThings);
        var bar = new Border { Padding = new Thickness(18, 9, 14, 7), BorderThickness = new Thickness(0, 0, 0, 1), Child = appTools }; bar.SetResourceReference(Border.BackgroundProperty, "Panel"); bar.SetResourceReference(Border.BorderBrushProperty, "Rule"); DockPanel.SetDock(bar, Dock.Top); appStage.Children.Add(bar); DockPanel.SetDock(appFloor, Dock.Bottom); appStage.Children.Add(appFloor); appStage.Children.Add(shelves); // the cat sits on the floor under the shelves
        var line = new Rectangle { Height = 10, Fill = H.B(H.Wall) }; appFloor.SizeChanged += delegate { line.Width = appFloor.ActualWidth; }; Canvas.SetBottom(line, 0); appFloor.Children.Add(line); var cat = LiveCat.Make(0.55, H.Cream, true); Canvas.SetRight(cat, 62 - 180 * 0.55); Canvas.SetBottom(cat, 10 - 12 * 0.55); appFloor.Children.Add(cat);
        Get<Grid>("Stage").SizeChanged += delegate { Rooms(); }; useTimer.Tick += delegate { if (tabHome.IsChecked == true || Listing) Rooms(); }; Get<Button>("HouseCheck").Click += delegate { AskAll(); }; Get<Button>("RoomStop").Click += delegate { StopAll(); };
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(status, delegate { Get<TextBlock>("GroundHint").Visibility = status.Text == "" ? Visibility.Visible : Visibility.Hidden; });
        win.StateChanged += delegate { house.Picture.Go(); Rooms(); };
        var find = Get<TextBox>("HouseSearch"); find.TextChanged += delegate { Get<TextBlock>("HouseHint").Visibility = find.Text == "" ? Visibility.Visible : Visibility.Hidden; if (Shelves) search.Text = find.Text; ShowHits(); }; search.TextChanged += delegate { if (Shelves && find.Text != search.Text) find.Text = search.Text; };
        find.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key != Key.Enter) return; e.Handled = true; if (Shelves) { pick = Sorted().FirstOrDefault(); Rooms(); return; } var first = Get<StackPanel>("HitRows").Children.OfType<Button>().FirstOrDefault(); if (first != null) first.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); };
        win.PreviewMouseDown += delegate { if (House.On && !Shelves && find.Text != "" && !Get<Border>("Hits").IsMouseOver && !Get<Border>("HouseFind").IsMouseOver) find.Clear(); };
    }

    // In the Apps room the search in the bar looks through the shelves, so there is only one.
    bool Shelves { get { return House.On && (Here.Name == "TabMine" || Here.Name == "TabUpdates"); } }

    // Everything that is somewhere else in House, and the way back to Classic.
    void Shift(FrameworkElement e, Panel to) { var from = (Panel)e.Parent; int i = from.Children.IndexOf(e); from.Children.RemoveAt(i); to.Children.Add(e); back.Insert(0, delegate { to.Children.Remove(e); from.Children.Insert(i, e); }); }
    void Put(DependencyObject o, DependencyProperty p, object v) { var old = o.ReadLocalValue(p); o.SetValue(p, v); back.Insert(0, delegate { if (old == DependencyProperty.UnsetValue) o.ClearValue(p); else o.SetValue(p, old); }); }

    void Frame()
    {
        var bodyBack = Get<Border>("BodyBack"); stageNow = rowsNow = endsNow = barNow = was = "";
        if (!House.On)
        {
            PutStatus(false); foreach (var b in back) b(); back.Clear(); bodyBack.SetResourceReference(Border.BackgroundProperty, "Back"); Get<TextBox>("HouseSearch").Clear(); Get<StackPanel>("HealthOdd").Children.Clear(); foreach (string x in new[] { "Room", "RoomWork", "RoomEnds" }) See(x, false); return;
        }
        if (back.Count > 0) return;
        Put(Get<FrameworkElement>("SideMenu"), UIElement.VisibilityProperty, Visibility.Collapsed); Put(Get<FrameworkElement>("HouseBar"), UIElement.VisibilityProperty, Visibility.Visible); Put(Get<FrameworkElement>("HouseLeft"), UIElement.VisibilityProperty, Visibility.Visible);
        Put(Get<ColumnDefinition>("LeftSide"), ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star)); Put(Get<ColumnDefinition>("RightSide"), ColumnDefinition.WidthProperty, new GridLength(372)); Put(Get<Grid>("Body"), FrameworkElement.MarginProperty, new Thickness(18, 18, 8, 14)); Put(bodyBack, Border.CornerRadiusProperty, new CornerRadius(0));
        Put(Get<ColumnDefinition>("HealthRight"), ColumnDefinition.WidthProperty, new GridLength(0)); Put(Get<FrameworkElement>("HealthSide"), Grid.ColumnProperty, 0); Put(Get<FrameworkElement>("HealthSide"), Grid.RowProperty, 1); Put(Get<FrameworkElement>("CpuApps"), FrameworkElement.MinHeightProperty, 0.0);
        foreach (string x in new[] { "PickMove", "PickExtra", "PickSum" }) { var e = Get<FrameworkElement>(x); Put(e, DockPanel.DockProperty, Dock.Top); Put(e, FrameworkElement.MarginProperty, new Thickness(0, 4, 0, 4)); }
        var box = Get<Border>("SearchBox"); if (away.Parent == null) appTools.Children.Add(away); Shift(box, away); Shift(sort, appTools);
        var all = Get<WrapPanel>("MakerChips").Children.OfType<RadioButton>().First(); all.IsChecked = true; // no filter that nobody can see
    }

    void PutStatus(bool ground)
    {
        if (inGround == ground) return; inGround = ground; var a = Get<Button>("Act"); Panel from = Get<DockPanel>(ground ? "FootBar" : "GroundLine"), to = Get<DockPanel>(ground ? "GroundLine" : "FootBar");
        foreach (FrameworkElement e in new FrameworkElement[] { a, status }) { from.Children.Remove(e); to.Children.Add(e); } a.Margin = ground ? new Thickness(14, 0, 0, 0) : new Thickness(0, 10, 10, 0); status.Margin = ground ? new Thickness(0) : new Thickness(0, 10, 16, 0);
    }

    // From Settings, or from the line that tells about the second style. It works right away, and changes nothing but the look.
    void Choose(bool on)
    {
        if (on == House.On) { Prefs.Set("style", on ? "house" : "classic"); return; }
        if (home.Occupied || pages.Busy != "" || checking) { Say("Broom is still busy. Try again when it's done."); if (Here.Name == "TabSettings") pages.Show("Settings"); return; }
        Prefs.Set("style", on ? "house" : "classic"); House.On = on; Tip.Hide(); Colours.Set(win, Colours.Light); TitleBar(); Frame(); home.Restyle(); at = null; View(); if (Here.Name == "TabSettings") pages.FocusStyle();
        Say(on ? "This is House. You can go back to Classic here in Settings any time." : "This is Classic."); if (on && Here.Name != "TabSettings") SayWith("This is House. You can go back in Settings any time.", "Back to Classic", delegate { Choose(false); });
    }

    void See(string name, bool on) { Get<UIElement>(name).Visibility = on ? Visibility.Visible : Visibility.Collapsed; }
    void Rooms() { if (!House.On || queued) return; queued = true; win.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate { queued = false; HouseView(); })); }

    // ---- what every part of the picture needs to know

    static DriveInfo Disk { get { return new DriveInfo(System.IO.Path.GetPathRoot(Environment.SystemDirectory)); } }
    class Light { public bool On; public string Line = ""; }
    Light State(int r)
    {
        if (r == 0) { var d = Disk; long b = home.OldBytes; return new Light { On = 100.0 * d.AvailableFreeSpace / d.TotalSize < 15 || b > 1073741824, Line = b > 0 ? Folders.Text(b) + " of old files" : Folders.Text(d.AvailableFreeSpace) + " free" }; }
        if (r == 1) { int n = health.Loose.Count, on = health.Starters == null ? 0 : health.Starters.Count(x => x.On); return new Light { On = n > 0, Line = health.Starters == null ? "" : n > 0 ? n + " to look at" : on == 0 ? "Nothing extra" : on + " at sign-in" }; }
        if (r == 2) { int bad = all.Count(a => a.Made.Level == Trust.Closer), n = pages.NewApps.Count; return new Light { On = bad + n > 0, Line = bad > 0 ? bad + " suspicious" : n > 0 ? Kit.Count(n, "update", "updates") : all.Count == 0 ? "" : Kit.Count(all.Count, "app", "apps") }; }
        if (r == 3) { string why; bool lit = home.Unwell(out why); return new Light { On = lit, Line = why }; }
        return new Light { On = pages.Odds.Count + pages.Dangerous > 0, Line = pages.Standing };
    }

    // What Broom is doing now, "" when it's idle, and how far it is. Below zero: it can't know.
    string Waiting { get { return everything ? "Checking everything" : home.BusyLine != "" ? Regex.Replace(home.BusyLine, @"…( \d+%)?$", "") : pages.Busy != "" ? pages.Busy.TrimEnd('…') : checking ? "Checking who made your apps" : ""; } }
    double Far { get { return everything ? (pages.Many >= 0 ? 45 + 0.55 * pages.Far : home.Occupied ? 0.45 * home.Percent : 45) : home.BusyLine != "" ? home.Percent : pages.Busy != "" ? pages.Far : loading; } }
    void StopAll() { halt = true; home.Halt(); if (pages.Busy != "") Virus.Stop(); Say("Stopping…"); }

    void AskAll()
    {
        if (Waiting != "") { Say("Broom is still busy with this. You can stop it."); return; }
        asks("Check everything?", "Broom looks into every room:\n•  Storage: free space and old files\n•  Startup: what starts by itself\n•  Health: speed, heat" + (ThisPc.Desktop ? "" : " and battery") + "\n•  Safety: protection, extensions, camera, Wi-Fi\n•  Apps: old ones and missing updates\n\nFor the newer versions, Windows' own app installer, winget, gets Microsoft's public list from the internet. Windows may ask once if Broom may use your location, because it counts Wi-Fi as that.\n\nIt only looks. Nothing is changed, and your files stay on this device.", "Check everything", async delegate {
            if (Waiting != "") return; tabHome.IsChecked = true; everything = true; halt = false; bool fine = false;
            try { fine = await home.CheckAll() && !halt && await pages.Guards(); } finally { everything = false; Rooms(); }
            if (!fine) { Say(halt ? "Stopped. Nothing was changed." : "Broom couldn't check everything. " + home.Failed); return; }
            int n = Enumerable.Range(0, 5).Count(i => State(i).On); string text = n == 0 ? "All lights are off. Nothing needs you now." : "A light is on in " + Kit.Count(n, "room", "rooms") + "."; Say(text); Tell("The check is done", text, "Home");
        });
    }

    // Esc, Alt+Left and the back button of a mouse.
    bool HouseBack()
    {
        var find = Get<TextBox>("HouseSearch"); string p = Here.Name.Substring(3); if (find.Text != "") { find.Clear(); return true; }
        if (p == "Home") return false; if (p == "Storage" && home.BackFiles()) return true; if (p == "Health" && home.Opened != "") return home.Back(); if (p == "Safety" && pages.Up()) return true; if (p == "Mine" && pick != null) { pick = null; Rooms(); return true; }
        if (p == "Updates") tabMine.IsChecked = true; else if (p == "About") return pages.Back(); else tabHome.IsChecked = true; return true;
    }

    // ---- drawing

    void HouseView()
    {
        if (!House.On) return; string p = Here.Name.Substring(3), wait = Waiting; bool wide = Wides.Contains(p), busy = wait != "", problem = p == "Health" && home.Opened != "";
        LiveCat.Now(home.Sweeping || Regex.IsMatch(wait, "^(Moving|Removing)") ? Mood.Sweep : busy || p == "Mine" && loading < 100 ? Mood.Look : Mood.Rest, p + room + home.Opened + pages.Guardian + home.EndSign + home.TickedBytes + health.StartSign + (pick == null ? "" : pick.Name), !status.Text.StartsWith("Stopp"));
        if (p != "Health" && home.Opened != "") home.Shut();
        if (p != was) { if (was == "Safety") pages.Leave(); if (p == "Mine" && !keep) pick = null; keep = false; bool shop = p == "Mine" || p == "Updates"; var find = Get<TextBox>("HouseSearch"); if (!shop && (was == "Mine" || was == "Updates")) search.Clear(); string word = shop ? "Find an app or company" : "Find a tool or an app"; Get<TextBlock>("HouseHint").Text = word; AutomationProperties.SetName(find, word); if (shop) find.Text = search.Text; else if (was != "") find.Clear(); ShowHits(); was = p; Tip.Hide(); Get<ScrollViewer>("Room").ScrollToTop(); }
        Get<ColumnDefinition>("LeftSide").Width = wide ? new GridLength(214) : new GridLength(1, GridUnitType.Star); Get<ColumnDefinition>("RightSide").Width = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(372); Get<Grid>("Body").Margin = wide ? new Thickness(30, 22, 14, 12) : new Thickness(18, 18, 8, 14); Get<Grid>("Body").MaxWidth = wide ? 860 : double.PositiveInfinity;
        Get<Border>("BodyBack").SetResourceReference(Border.BackgroundProperty, wide ? "Back" : "Panel"); See("Ground", !wide); PutStatus(!wide); Get<TextBlock>("GroundHint").Text = Hint(p);
        foreach (string x in new[] { "Check", "Startup", "Apps", "Empty", "MakerBar" }) See(x, false); See("Home", problem); See("Health", p == "Health" && !problem); bool own = p == "Home" || p == "Start" || p == "Mine"; See("Room", own); if (!wide) { See("Refresh", false); See("PageHead", p != "Storage" && !problem); }
        TopBar(p); See("RoomWork", busy && !wide && p != "Storage"); See("RoomEnds", !busy && !wide);
        if (busy) { double x = Far; var bar = Get<ProgressBar>("RoomWorkBar"); bar.IsIndeterminate = x < 0 && Motion.On; bar.Value = Math.Max(0, x); Get<TextBlock>("RoomWorkText").Text = wait + (x < 0 ? "…" : "… " + x.ToString("0") + "%"); See("RoomStop", everything || home.CanHalt || pages.CanStop); }
        See("TaskBar", p == "Mine" && !busy && loading < 100); if (p == "Home") HomePanel(); else if (p == "Start") StartPanel(); else if (p == "Mine") AppPanel(); else if (p == "Health") Rest("Health", home.CheckText, problem ? null : new Action<Kit>(k => k.Wide(home.Checked ? "Check again" : "Check the health", delegate { home.AskScan(""); }, !home.Checked)));
        else if (p == "Storage") Rest("", "", home.Ends); else if (p == "Updates") Rest(null, "", k => k.Wide("Back to the apps", delegate { tabMine.IsChecked = true; }));
        if (p == "Health" && !problem) { var l = home.Worries(); string now = Colours.Light + string.Join("|", l.Select(x => x.Value)); var odd = Get<StackPanel>("HealthOdd"); if (now != oddNow || odd.Children.Count != l.Count) { oddNow = now; odd.Children.Clear(); var k = new Kit(win, odd); foreach (var x in l) { string key = x.Key; k.Worry(1, x.Value, delegate { home.Problem(key); }); } } }
        var stage = Get<Grid>("Stage"); double w = stage.ActualWidth, h = stage.ActualHeight; if (w < 40 || h < 40) return; string size = p + "|" + (int)w + "|" + (int)h + "|" + Colours.Light + "|";
        if (wide) Menu(p, size); else if (p == "Home") HomeStage(w, h, size); else if (p == "Storage") { if (home.Using) UseStage(w, h, size); else Attic(w, h, size); } else if (p == "Start") StartStage(w, size); else if (p == "Mine" || p == "Updates") AppStage(w, size); else if (p == "Health") HealthStage(w, h); else SafeStage(w, h);
    }

    string Hint(string p)
    {
        switch (p)
        {
            case "Home": return Enumerable.Range(0, 5).Any(i => State(i).On) ? "A light is on where something needs you." : !home.Checked ? "Broom hasn't looked yet. “Check everything” is a good start." : "All lights are off. Nothing needs you now.";
            case "Storage": return home.Using ? "Everything on this device, each in its real size." : home.AnyOpen ? "A bigger box takes more space. Click one to see what's inside." : "Click a box to look inside. Nothing goes without your yes.";
            case "Start": return "Click a block to put it to sleep, or to wake it up."; case "Mine": case "Updates": return "A bigger picture takes more space. Click an app to see more.";
            case "Health": return "Click a part to see how it's doing."; case "Safety": return "Click a part to see more. Your antivirus keeps watch all the time.";
        }
        return "";
    }

    Thing Icon(string key, string symbol, string name, string does, bool on, Action act, bool dot = false)
    {
        var g = new Grid { Width = 34, Height = 32 }; g.Children.Add(Colours.Paint(new TextBlock { Text = symbol, FontFamily = (FontFamily)win.FindResource("Symbols"), FontSize = 17, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, "Cream")); if (on) { ((TextBlock)g.Children[0]).Foreground = H.B(Colours.Light ? H.Cream : H.Ink); var full = new Border { CornerRadius = new CornerRadius(7) }; full.SetResourceReference(Border.BackgroundProperty, "Cream"); g.Children.Insert(0, full); }
        if (dot) { var e = new Ellipse { Width = 9, Height = 9, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 3, 3, 0) }; e.SetResourceReference(Shape.FillProperty, "Coral"); g.Children.Add(e); }
        return new Thing(key, name, dot ? "Something new" : "", does, Thing.Round(34, 32, 7), g, act, on, true) { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 3, 0) };
    }

    bool Seen { get { return home.LastLook != "Not checked yet"; } } // before the first check the bright button is "Check everything"

    void TopBar(string p)
    {
        int r = Array.IndexOf(Pages5, p == "Updates" ? "Mine" : p); bool diary = p == "History" || p == "Notices", set = Wides.Contains(p) && !diary, dot = Get<FrameworkElement>("BellDot").Visibility == Visibility.Visible;
        Get<TextBlock>("HouseTitle").Text = r >= 0 ? HouseArt.Rooms[r] : diary ? "Diary" : set ? "Settings" : "Broom"; Get<TextBlock>("HouseLine").Text = r >= 0 ? State(r).Line : diary ? "What Broom did and noticed" : set ? "" : home.LastLook; Get<TextBlock>("HouseLine").Visibility = Get<TextBlock>("HouseLine").Text == "" ? Visibility.Collapsed : Visibility.Visible; var check = Get<Button>("HouseCheck"); check.IsEnabled = Waiting == ""; bool first = p == "Home" && !Seen; if (first) { check.SetResourceReference(Control.BackgroundProperty, "Main"); check.SetResourceReference(Control.ForegroundProperty, "Ink"); } else { check.ClearValue(Control.BackgroundProperty); check.ClearValue(Control.ForegroundProperty); }
        string sig = (p == "Home") + "|" + diary + set + dot + Colours.Light + (p == "About" || p == "Updates"); if (sig == barNow) return; barNow = sig; var tools = Get<StackPanel>("HouseTools"); while (tools.Children.Count > 2) tools.Children.RemoveAt(2);
        tools.Children.Add(Icon("Diary", "\uE82D", "Diary", "What Broom did and noticed", diary, delegate { Get<RadioButton>(dot ? "TabNotices" : "TabHistory").IsChecked = true; }, dot)); tools.Children.Add(Icon("Settings", "\uE713", "Settings", "Style, reminders, this device", set, delegate { Get<RadioButton>("TabSettings").IsChecked = true; }));
        var left = Get<StackPanel>("HouseBack"); bool had = backOne != null && backOne.IsKeyboardFocused; left.Children.Clear(); backOne = null; if (p == "Home") return;
        backOne = Icon("Back", "\uE72B", "Back", p == "About" || p == "Updates" ? "One step back" : "To the house", false, delegate { HouseBack(); }); left.Children.Add(backOne); if (had) backOne.Focus();
    }

    void ShowHits()
    {
        string t = Get<TextBox>("HouseSearch").Text.Trim(); var rows = Get<StackPanel>("HitRows"); rows.Children.Clear(); if (Shelves) t = ""; See("Hits", t != ""); if (t == "") return; var k = new Kit(win, rows); var l = home.Hits(t);
        if (l.Count == 0) k.Fine("Nothing found. Try another word, such as slow, battery or clean."); foreach (var x in l) { var hit = x; var b = k.Go(x.Icon != null ? "" : x.Symbol == "" ? "letter" : x.Symbol, x.Name, x.About, delegate { Get<TextBox>("HouseSearch").Clear(); hit.Go(); }, x.Icon); b.Margin = new Thickness(0); }
    }

    // Puts a picture on the stage when something about it changed, and keeps the keyboard where it was.
    void Fill(string sig, Func<FrameworkElement> make)
    {
        if (sig == stageNow) return; var stage = Get<Grid>("Stage"); var f = Keyboard.FocusedElement as FrameworkElement; string had = f is Thing && stage.IsAncestorOf(f) ? ((Thing)f).Key : ""; bool same = stageNow.Split('|')[0] == sig.Split('|')[0]; stageNow = sig; if (!same) Tip.Hide();
        var next = make(); if (stage.Children.Count != 1 || stage.Children[0] != next) { stage.Children.Clear(); stage.Children.Add(next); if (!same) Motion.Enter(next); }
        if (had != "") win.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate { var t = Things(stage).FirstOrDefault(x => x.Key == had); if (t != null) t.Focus(); }));
    }
    static IEnumerable<Thing> Things(DependencyObject o) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is Thing) yield return (Thing)c; else foreach (var t in Things(c)) yield return t; } }
    static void Place(Canvas c, UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); }
    TextBlock Big(string text, double size, Color c) { var t = new TextBlock { Text = text, FontSize = size, Foreground = H.B(c), TextTrimming = TextTrimming.CharacterEllipsis }; t.SetResourceReference(TextBlock.FontFamilyProperty, "TitleFont"); return t; }

    // ---- the house

    void HomeStage(double w, double h, string sig)
    {
        var s = Enumerable.Range(0, 5).Select(State).ToArray(); bool sweeps = home.Sweeping; string part = home.PartNow, guard = pages.At; double dust = home.OldBytes;
        int cat = part == "Storage" || part == "Junk" ? 0 : part == "Start" ? 1 : part != "" ? 3 : guard == "weak" ? 2 : guard != "" ? 4 : home.Occupied && !home.Checking ? 0 : room;
        var blocks = health.Loose.Select(x => new double[] { 0, 0 }).Concat(health.Nap.Select(x => new double[] { 1, 0 })).Concat(health.Kept.Select(x => new double[] { 0, 1 })).ToList();
        house.Set(s.Select(x => x.On).ToArray(), dust <= 0 ? 0 : Math.Max(0.12, Math.Min(1, dust / 6e9)), s[4].On, cat, blocks, sweeps);
        Fill(sig + room + sweeps + string.Join("|", s.Select(x => x.Line + x.On)), delegate
        {
            var f = HouseArt.Fit(w, h); double k = f[0]; homeThings.Children.Clear();
            for (int i = 0; i < 5; i++)
            {
                int r = i; var m = new Matrix(k, 0, 0, k, f[1] + 5 * k, f[2] + 54 * k); var g = Pencil.Path(HouseArt.Walls[i]).Clone(); g.Transform = new MatrixTransform(m); var b = g.Bounds; m.Translate(-b.X, -b.Y); g.Transform = new MatrixTransform(m); g.Freeze();
                Place(homeThings, new Thing("Room" + HouseArt.Rooms[i], HouseArt.Rooms[i], s[i].Line, room == i ? "Click again to go in" : "Click to see more here", g, null, delegate { if (room == r && Waiting == "") Get<RadioButton>("Tab" + Pages5[r]).IsChecked = true; else { room = r; Rooms(); } }, room == i && !sweeps) { Width = b.Width, Height = b.Height }, b.X, b.Y);
            }
            for (int i = 0; i < 5; i++)
            {
                var c = s[i].On ? H.Ink : H.Cream; var sp = new StackPanel { IsHitTestVisible = false, Width = i == 0 ? 300 * k : double.NaN }; var name = Big(HouseArt.Rooms[i], 21 * Math.Max(0.9, k), c); var line = new TextBlock { Text = s[i].Line, FontSize = 13 * Math.Max(0.94, k), Foreground = H.B(c) };
                if (i == 0) name.HorizontalAlignment = line.HorizontalAlignment = HorizontalAlignment.Center; sp.Children.Add(name); sp.Children.Add(line); Place(homeThings, sp, f[1] + (HouseArt.Words[i].X + 5 - (i == 0 ? 150 : 0)) * k, f[2] + (HouseArt.Words[i].Y + 54) * k);
            }
            return homeStage;
        });
    }

    // ---- the panel at the right

    void Title(string title, string note) { Get<TextBlock>("HeadTitle").Text = title; var n = Get<TextBlock>("HeadNote"); n.Text = note; n.Visibility = note == "" ? Visibility.Collapsed : Visibility.Visible; }

    // "still" is what the lines are made of. What changes all the time is in "live": it waits while the pointer or the keyboard is in the panel.
    void Panel(string title, string note, string still, string live, Action<Kit> inside, string end, Action<Kit> ends)
    {
        Title(title, note); var rows = Get<StackPanel>("RoomRows"); still = was + room + title + "|" + still; if (still != rowsNow || live != liveNow && !rows.IsMouseOver && !rows.IsKeyboardFocusWithin) { rowsNow = still; liveNow = live; rows.Children.Clear(); inside(new Kit(win, rows)); }
        Ends(was + room + title + end, ends);
    }
    void Ends(string sig, Action<Kit> ends)
    {
        if (sig == endsNow) return; endsNow = sig; var box = Get<StackPanel>("RoomEnds"); var f = Keyboard.FocusedElement as Button; int at = f == null ? -1 : box.Children.IndexOf(f); box.Children.Clear(); if (ends != null) ends(new Kit(win, box)); if (at >= 0 && at < box.Children.Count) box.Children[at].Focus();
    }
    void Rest(string title, string note, Action<Kit> ends) { if (!string.IsNullOrEmpty(title)) Title(title, note); Ends(was + home.Checked + home.Opened + home.EndSign, ends); }

    void HomePanel()
    {
        int r = room; Action<Kit, bool> go = (k, main) => k.Wide("Go into " + HouseArt.Rooms[r], delegate { Get<RadioButton>("Tab" + Pages5[r]).IsChecked = true; }, main); Action<Kit> into = k => go(k, false); var light = State(r);
        if (r == 0)
        {
            var d = Disk; long b = home.TickedBytes; bool some = home.HasOld;
            Panel("Storage", Folders.Text(d.AvailableFreeSpace) + " free of " + Folders.Text(d.TotalSize), home.OldSign, "", k => { k.Add(FullBar(d)); home.OldRows(k); }, "" + Seen + home.Checked + some + b, k => {
                if (some) { k.Fine("Your own files stay where they are."); k.Wide(b > 0 ? "Clean " + Folders.Text(b) : "Nothing ticked", home.AskClean, true, b > 0); } else if (!home.Checked) k.Wide("Look for old files", delegate { home.AskScan("Here"); }, Seen); into(k); });
        }
        else if (r == 1)
        {
            var l = health.Loose; int on = health.Starters == null ? 0 : health.Starters.Count(x => x.On);
            Panel("Startup", health.Starters == null ? "Reading what starts with Windows…" : l.Count == 0 ? Kit.Count(on, "app starts", "apps start") + " when you sign in." : Kit.Count(l.Count, "app starts by itself. Do you need it", "apps start by themselves. Do you need them") + " right away?", (health.Starters == null) + health.StartSign, "", k => {
                if (l.Count > 0) foreach (var x in l) Helper(k, x); else if (health.Nap.Count > 0) { k.Small("These no longer start by themselves"); foreach (string x in health.Nap) k.Fact(x, "Off"); } else if (health.Starters != null) { k.Small("You looked at all of them"); k.Fine("Broom tells you here when a new one comes."); } }, health.StartSign, k => { StartEnds(k, l); into(k); });
        }
        else if (r == 2)
        {
            var big = all.OrderByDescending(a => a.SizeKb).Take(5).ToList(); var n = pages.NewApps;
            Panel("Apps", all.Count == 0 ? "Reading your apps…" : Kit.Count(all.Count, "app", "apps") + " on this device.", string.Join("|", big.Select(a => a.Name + a.SizeKb)) + n.Count, "", k => {
                if (n.Count > 0) { k.Small("Newer versions"); foreach (var x in n.Take(6)) k.Fact(x.Name, x.New); } k.Small("These take the most space"); foreach (var a in big) { var app = a; k.Go(a.Icon == null ? "letter" : "", a.Name, "", delegate { pick = app; keep = true; tabMine.IsChecked = true; }, a.Icon, a.SizeKb > 0 ? Folders.Text(a.SizeKb * 1024) : "…"); } }, "" + n.Count + Seen, k => {
                if (n.Count > 0) k.Wide("See the updates", delegate { Get<RadioButton>("TabUpdates").IsChecked = true; }, Seen); go(k, Seen && n.Count == 0); });
        }
        else if (r == 3)
        {
            double used, total; Probe.Ram(out used, out total); double ram = 100 * used / total, cpu = Probe.Cpu(); int charge = ThisPc.Desktop ? -1 : Battery.Percent();
            var worries = home.Worries(); Panel("Health", worries.Count > 0 ? Kit.Count(worries.Count, "thing needs", "things need") + " a look." : light.On ? light.Line + "." : "Nothing is holding this device up now.", string.Join("|", worries.Select(x => x.Value)), (int)ram + "|" + (int)cpu + "|" + charge, k => { foreach (var x in worries) { string key = x.Key; k.Worry(1, x.Value, delegate { tabHealth.IsChecked = true; home.Problem(key); }); } k.Small("Right now"); k.Level("RAM in use", ram, ram >= 95 ? 2 : ram >= 85 ? 1 : 0); k.Level("Processor", cpu, cpu >= 85 ? 1 : 0); if (charge >= 0) k.Level("Battery charge", charge, charge > 20 ? 0 : charge > 7 ? 1 : 2); }, "" + Seen + home.Checked, k => { k.Wide(home.Checked ? "Check again" : "Check the health", delegate { home.AskScan(""); }, Seen && !home.Checked); into(k); });
        }
        else pages.HomePanel((note, still, inside, first, ask) => Panel("Safety", note, still, "", inside, first, k => { k.Wide(first, ask, Seen && first == "Check the safety"); into(k); }));
    }

    UIElement FullBar(DriveInfo d)
    {
        double all = d.TotalSize, used = all - d.AvailableFreeSpace, old = Math.Min(home.OldBytes, used); var g = new Grid { Height = 10, Margin = new Thickness(0, 4, 8, 6) }; AutomationProperties.SetName(g, "Storage in use, " + (100 * used / all).ToString("0") + "%");
        foreach (var x in new[] { new { W = used - old, C = (Brush)H.B(H.Plum) }, new { W = old, C = (Brush)H.B(H.Coral) }, new { W = all - used, C = (Brush)win.FindResource("Track") } }) { if (x.W <= 0) continue; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(x.W, GridUnitType.Star), MinWidth = 3 }); var b = new Border { Background = x.C }; Grid.SetColumn(b, g.ColumnDefinitions.Count - 1); g.Children.Add(b); }
        return g;
    }

    void Helper(Kit k, StartupApp s) { k.Fact(s.Name, "", s.Does != "" ? s.Does : s.Company, s.Icon, s.Icon == null ? "letter" : "", k.Chip("Turn off", "Turn off " + s.Name + " at startup", delegate { health.AskSwitch(s); })); }
    void StartEnds(Kit k, List<StartupApp> l)
    {
        if (l.Count == 0) return; k.Fine("You can still open them yourself any time."); k.Wide(l.Count == 1 ? "Turn it off" : "Turn off all " + l.Count, delegate { if (l.Count == 1) health.AskSwitch(l[0]); else health.AskAll(l); }, true); k.Wide("Keep " + (l.Count == 1 ? "it" : "them") + " on", health.KeepLoose);
    }

    // ---- Storage: every tool is a box. Opened, it's as big as what it holds

    static readonly Color[][] Looks = { new[] { H.Ink, H.Cream }, new[] { H.Plum, H.Cream }, new[] { H.Cream, H.Ink }, new[] { H.Coral, H.Ink }, new[] { H.Ink, H.Cream }, new[] { H.Plum, H.Cream }, new[] { H.Cream, H.Ink } };

    static Art AtticWall()
    {
        return new Art((c, w, h, t) => {
            double r = h * 0.3; c.Box(0, 0, w, h, H.Violet); c.Shape(Pencil.F("M0 0H{0:0.#}V{1:0.#}L{2:0.#} 30L0 {1:0.#}Z", w, r + 20, w / 2), H.Wall); c.Shape(Pencil.F("M0 0H{0:0.#}V{1:0.#}L{2:0.#} 10L0 {1:0.#}Z", w, r, w / 2), H.Sky); c.Box(0, h - 12, w, 12, H.Wall);
            c.Dot(w / 2, h * 0.17, 28, H.Sky); c.Line(Pencil.F("M{0:0.#} {1:0.#}V{2:0.#}M{3:0.#} {4:0.#}H{5:0.#}", w / 2, h * 0.17 - 28, h * 0.17 + 28, w / 2 - 28, h * 0.17, w / 2 + 28), H.Cream, 4); });
    }

    void Box(Canvas c, Crate x, Rect r, bool shut)
    {
        var look = Looks[x.Look % 7]; var g = new Grid { Width = r.Width, Height = r.Height, Background = H.B(look[0]), ClipToBounds = true }; g.Children.Add(new Border { BorderBrush = H.B(H.Soft(look[1], 0.75)), BorderThickness = new Thickness(1.5) });
        if (r.Height > 70 || shut) g.Children.Add(new Border { Background = H.B(H.Soft(look[1], 0.85)), Width = shut ? 9 : 16, Height = shut ? 10 : Math.Min(24, r.Height / 4), VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center });
        if (shut) g.Children.Add(new TextBlock { Text = x.Name, FontSize = r.Width < 84 ? 9.8 : 12, FontWeight = FontWeights.SemiBold, Foreground = H.B(look[1]), TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.WrapWithOverflow, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(2, 11, 2, 0) });
        else
        {
            bool low = r.Height < 66; var sp = new StackPanel(); sp.Children.Add(Big(x.Name, low ? 15 : r.Width > 200 && r.Height > 100 ? 23 : 18, look[1])); sp.Children.Add(new TextBlock { Text = x.Line, FontSize = low ? 12 : 13, Foreground = H.B(look[1]) });
            g.Children.Add(new Viewbox { Child = sp, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = low ? VerticalAlignment.Center : VerticalAlignment.Bottom, Margin = new Thickness(low ? 9 : 12, low ? 2 : 12, low ? 9 : 12, low ? 2 : 11) });
        }
        Place(c, new Thing("Box" + x.Key.Replace(" ", ""), x.Name, x.Value, x.Does, Thing.Round(r.Width, r.Height, 0, 4), g, x.Act, x.Chosen && !shut), r.X, r.Y);
    }

    void Attic(double sw, double sh, string sig)
    {
        var l = home.Crates(); bool sweeps = home.Sweeping;
        Fill(sig + "boxes" + sweeps + string.Join("|", l.Select(x => x.Line + x.Value + x.Bytes + x.Open + x.Chosen)), delegate
        {
            var root = new Grid(); root.Children.Add(AtticWall()); var c = new Canvas(); root.Children.Add(c); double w = sw - 56, h = sh - 12; var open = l.Where(x => x.Open).ToList(); var shut = l.Where(x => !x.Open).ToList();
            Action<double, double, double> cat = (x, y, size) => LiveCat.Place(c, x, y, size, H.Ink);
            if (open.Count == 0) // nothing opened yet: seven boxes of the same size
            {
                double bw = (w - 24) / 4, bh = Math.Min(92, h * 0.17); cat(28 + w / 2, h - 2 * bh - 7, 0.8); for (int i = 0; i < shut.Count; i++) Box(c, shut[i], new Rect(28 + (i < 4 ? i : i - 3.5) * (bw + 8), h - bh - (i < 4 ? 0 : bh + 7), bw, bh), true); return root;
            }
            double high = h * (shut.Count == 0 ? 0.6 : 0.42); var floor = Pile.Stack(open.Select(x => x.Bytes).ToList(), w, high);
            if (shut.Count > 0)
            {
                double bw = Math.Min(96, (w - (shut.Count - 1) * 8) / shut.Count), y = h * 0.47, x = 28 + (w - bw * shut.Count - 8 * (shut.Count - 1)) / 2; Place(c, new Rectangle { Width = w + 16, Height = 7, Fill = H.B(H.Wall) }, 20, y); for (int i = 0; i < shut.Count; i++) Box(c, shut[i], new Rect(x + i * (bw + 8), y - 54, bw, 54), true); cat(28 + w * 0.64, y - 54, 0.62);
            }
            else { var first = floor.Where(r => r.X == 0).ToList(); cat(28 + (first.Count > 0 ? first[0].Width : w) * 0.62, h - high + (first.Count > 0 ? first.Min(r => r.Y) : 0), 0.8); }
            for (int i = 0; i < open.Count; i++) { var r = floor[i]; r.Offset(28, h - high); Box(c, open[i], r, false); } return root;
        });
    }

    void UseStage(double sw, double sh, string sig)
    {
        var l = home.Slices.Where(s => s.Bytes > 0 && s.Name != "Free").ToList(); long free = Disk.AvailableFreeSpace; var looks = new[] { 1, 3, 0, 2, 5, 4 };
        Fill(sig + "use" + string.Join("|", l.Select(x => x.Name + x.Bytes)), delegate
        {
            var root = new Grid(); root.Children.Add(AtticWall()); var c = new Canvas(); root.Children.Add(c); double w = sw - 56, h = sh - 12, high = h * 0.62; var r = Pile.Stack(l.Select(x => (double)x.Bytes).Concat(new double[] { free }).ToList(), w, high);
            for (int i = 0; i < l.Count; i++) { var at = r[i]; at.Offset(28, h - high); Box(c, new Crate { Key = "Use" + i, Name = l[i].Name, Line = Folders.Text(l[i].Bytes), Value = Folders.Text(l[i].Bytes), Does = l[i].Note, Look = looks[i % 6] }, at, false); }
            var f = r[l.Count]; var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var name = Big("Free", 18, H.Ink); name.HorizontalAlignment = HorizontalAlignment.Center; sp.Children.Add(name); sp.Children.Add(new TextBlock { Text = Folders.Text(free), FontSize = 13, Foreground = H.B(H.Ink), HorizontalAlignment = HorizontalAlignment.Center });
            var g = new Grid { Width = f.Width, Height = f.Height }; g.Children.Add(new Rectangle { Stroke = H.B(H.Ink), StrokeThickness = 2, StrokeDashArray = new DoubleCollection { 3.5, 2.5 } }); g.Children.Add(sp); Place(c, g, 28 + f.X, h - high + f.Y); return root;
        });
    }

    // ---- Startup: a block for each app. Click one and it falls asleep

    void StartStage(double sw, string sig)
    {
        var l = health.Starters; bool lit = health.Loose.Count > 0; Fill(sig + lit + (l == null) + (l == null ? "" : string.Join("|", l.Select(s => s.Name + s.On + s.CanSwitch + (s.Icon != null)))), delegate
        {
            Color ink = lit ? H.Ink : H.Cream; var root = new DockPanel { Background = H.B(lit ? H.Violet : H.Calm) }; var floor = new Art((c, w, h, t) => {
                c.Box(0, h - 12, w, 12, H.Wall); c.At(w - 250, h - 12); c.Box(120, -66, 84, 9, H.Ink); c.Box(128, -58, 9, 58, H.Ink); c.Box(187, -58, 9, 58, H.Ink); c.Line("M144-122L132-112M180-122L192-112", H.Coral, 9); c.Dot(162, -98, 31, H.Ink); c.Dot(162, -98, 24, H.Cream); c.Line("M162-113V-98L173-91", H.Ink, 5); c.Back(); }) { Height = 146 };
            var cat = LiveCat.Make(0.85, ink); Canvas.SetRight(cat, 199 - 180 * 0.85); Canvas.SetBottom(cat, 12 - 12 * 0.85); var under = new Grid { Height = 146, Children = { floor, new Canvas { Children = { cat } } } }; DockPanel.SetDock(under, Dock.Bottom); root.Children.Add(under); var rows = new StackPanel { Margin = new Thickness(24, 20, 14, 10) }; root.Children.Add(Scroll(rows));
            foreach (int part in new[] { 0, 1, 2 })
            {
                var some = (l ?? new List<StartupApp>()).Where(s => (part == 2 ? !s.CanSwitch : s.CanSwitch && s.On == (part == 0))).ToList(); if (some.Count == 0) continue;
                var name = Big(part == 0 ? "Start by themselves" : part == 1 ? "Asleep" : "Better left alone", 18, ink); name.Margin = new Thickness(4, rows.Children.Count == 0 ? 0 : 14, 0, 8); rows.Children.Add(name); var wrap = new WrapPanel(); rows.Children.Add(wrap); foreach (var s in some) wrap.Children.Add(Block(s, ink));
            }
            if (rows.Children.Count == 0) { var none = Big(l == null ? "Looking…" : "Nothing extra starts by itself", 20, ink); none.Margin = new Thickness(4, 60, 0, 0); rows.Children.Add(none); } return root;
        });
    }
    static ScrollViewer Scroll(UIElement inside) { return new ScrollViewer { Content = inside, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, PanningMode = PanningMode.VerticalOnly, Focusable = false }; }

    Thing Block(StartupApp s, Color ink)
    {
        bool can = s.CanSwitch; int i = s.Name.Sum(c => c) % 3; var face = new Grid { Width = 62, Height = 62, Opacity = s.On ? 1 : 0.75, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new RotateTransform(s.On ? 0 : 90) };
        face.Children.Add(new Border { CornerRadius = new CornerRadius(13), Background = H.B(!can || !s.On ? H.Shape : new[] { H.Coral, H.Cream, H.Plum }[i]), BorderBrush = H.B(H.Soft(H.Ink, 0.5)), BorderThickness = new Thickness(1.5) });
        if (s.Icon != null) { var pic = new Image { Source = s.Icon, Width = 38, Height = 38 }; RenderOptions.SetBitmapScalingMode(pic, BitmapScalingMode.HighQuality); face.Children.Add(pic); } else { var letter = Big(s.Name.Substring(0, 1).ToUpperInvariant(), 28, s.On && can && i < 2 ? H.Ink : H.Cream); letter.HorizontalAlignment = HorizontalAlignment.Center; letter.VerticalAlignment = VerticalAlignment.Center; face.Children.Add(letter); }
        var top = new Grid { Width = 92, Height = 66 }; top.Children.Add(face); if (!s.On) { var z = Big("z z", 15, ink); z.HorizontalAlignment = HorizontalAlignment.Right; z.VerticalAlignment = VerticalAlignment.Top; z.Margin = new Thickness(0, -6, 0, 0); top.Children.Add(z); }
        var sp = new StackPanel { Width = 104, Height = 118, Margin = new Thickness(0) }; top.Margin = new Thickness(0, 8, 0, 6); sp.Children.Add(top); sp.Children.Add(new TextBlock { Text = s.Name, FontSize = 12, FontWeight = FontWeights.Medium, Foreground = H.B(ink), TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 33, Margin = new Thickness(4, 0, 4, 0) });
        return new Thing("Start" + s.Name.GetHashCode().ToString("x"), s.Name, !can ? "Better left alone" : s.On ? "Starts by itself" : "Asleep", !can ? (s.Lock != "" ? s.Lock : "Change it in the app itself") : (s.Does == "" ? "" : s.Does + ". ") + (s.On ? "Click to turn it off" : "Click to turn it on again"), Thing.Round(104, 118, 12), sp, can ? new Action(delegate { health.AskSwitch(s); }) : null) { Margin = new Thickness(0, 0, 8, 6) };
    }

    void StartPanel()
    {
        var l = health.Loose; Panel("Startup", "What starts by itself when you sign in.", health.StartSign, "", k => {
            if (l.Count > 0) { k.Small("Do you need " + (l.Count == 1 ? "this one" : "these") + " right away?"); foreach (var s in l) Helper(k, s); }
            k.Small("Good to know"); k.Fine("Turning one off doesn't remove the app. Some look for updates, so that app may not update by itself any more.");
            k.Small("More"); k.Go("\uE713", "Windows' startup settings", "", delegate { Get<Button>("StartupButton").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); }); }, health.StartSign, k => StartEnds(k, l));
    }

    // ---- Apps: all of them on shelves. A big one takes more space

    void AppStage(double sw, string sig)
    {
        var l = Sorted(); double most = Math.Max(1, all.Count == 0 ? 1 : all.Max(a => a.SizeKb)); var fresh = new HashSet<string>(pages.NewApps.Select(x => x.Name), StringComparer.CurrentCultureIgnoreCase); int n = Math.Max(3, (int)((sw - 44) / 112)); double w = Math.Floor((sw - 44) / n);
        Fill(sig + (pick == null ? "" : pick.Name) + "|" + string.Join("|", l.Select(a => a.Name + a.SizeKb + a.Level + (a.Icon != null))) + fresh.Count, delegate
        {
            var old = shelves.Child as ScrollViewer; double at = old == null ? 0 : old.VerticalOffset; var rows = new StackPanel { Margin = new Thickness(16, 0, 16, 16) }; appStage.Background = H.B(H.Calm); appFloor.Visibility = l.Count == 0 ? Visibility.Collapsed : Visibility.Visible; ((Rectangle)appFloor.Children[0]).Fill = H.B(H.Wall);
            if (l.Count == 0) { var cat = LiveCat.Make(0.9, H.Cream); cat.Margin = new Thickness(81, 40, 0, 0); rows.Children.Add(cat); /* it sits left of the middle of its picture */ var none = Big(all.Count == 0 ? "Reading your apps…" : "No app found", 18, H.Cream); none.HorizontalAlignment = HorizontalAlignment.Center; none.Margin = new Thickness(0, 12, 0, 0); rows.Children.Add(none); }
            for (int i = 0; i < l.Count; i += n)
            {
                var up = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) }; var names = new StackPanel { Orientation = Orientation.Horizontal, Height = 40, Margin = new Thickness(0, 5, 0, 0) };
                foreach (var a in l.Skip(i).Take(n))
                {
                    var app = a; double s = 38 + 42 * Math.Sqrt(a.SizeKb / most), tw = Math.Max(44, w - 14); bool bad = a.Made.Level == Trust.Closer, up2 = fresh.Contains(a.Name); var g = new Grid { Width = tw, Height = 86 }; UIElement pic;
                    if (a.Icon != null) { pic = new Image { Source = a.Icon, Width = s, Height = s, VerticalAlignment = VerticalAlignment.Bottom }; RenderOptions.SetBitmapScalingMode(pic, BitmapScalingMode.HighQuality); } else { var letter = Big(a.Letter, s * 0.5, H.Cream); letter.HorizontalAlignment = HorizontalAlignment.Center; letter.VerticalAlignment = VerticalAlignment.Center; pic = new Border { Width = s, Height = s, CornerRadius = new CornerRadius(s * 0.24), Background = H.B(H.Shape), VerticalAlignment = VerticalAlignment.Bottom, Child = letter }; } g.Children.Add(pic);
                    if (bad || up2) g.Children.Add(new Border { Width = 21, Height = 21, CornerRadius = new CornerRadius(11), Background = H.B(H.Coral), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(s, 0, 0, s - 12), Child = new TextBlock { Text = bad ? "\uE7BA" : "\uE74A", FontFamily = (FontFamily)win.FindResource("Symbols"), FontSize = 12, Foreground = H.B(H.Ink), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
                    up.Children.Add(new Thing("App" + a.Name.GetHashCode().ToString("x"), a.Name, a.SizeKb > 0 ? Folders.Text(a.SizeKb * 1024) : "", bad ? "Its signature looks wrong. Click to see more" : up2 ? "A newer version is there. Click to see more" : "Click to see more, or to remove it", Thing.Round(tw, 88, 10), g, delegate { pick = app; if (!Listing) { keep = true; tabMine.IsChecked = true; } Rooms(); }, pick == a) { Margin = new Thickness(7, 0, w - tw - 7, 2) });
                    names.Children.Add(new TextBlock { Text = a.Name, Width = w, Padding = new Thickness(5, 0, 5, 0), FontSize = 12, FontWeight = pick == a ? FontWeights.Bold : FontWeights.Medium, Foreground = H.B(H.Cream), TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 34, VerticalAlignment = VerticalAlignment.Top });
                }
                rows.Children.Add(up); rows.Children.Add(new Rectangle { Height = 7, Fill = H.B(H.Ink), Margin = new Thickness(-4, 0, -4, 0) }); rows.Children.Add(names);
            }
            var view = Scroll(rows); shelves.Child = view; if (at > 0) { view.UpdateLayout(); view.ScrollToVerticalOffset(at); } return appStage;
        });
    }

    void AppPanel()
    {
        if (pick != null && !all.Contains(pick)) pick = all.FirstOrDefault(a => a.Name == pick.Name); var app = pick;
        if (app == null)
        {
            var open = all.Where(a => a.Ram > 0).OrderByDescending(a => a.Ram).Take(6).ToList(); int seen = all.Count(a => a.Made.Level != Trust.NotChecked), odd = all.Count(a => a.Made.Level == Trust.Closer);
            Panel("Apps", all.Count == 0 ? "Reading your apps…" : Kit.Count(all.Count, "app", "apps") + ", " + Folders.Text(all.Sum(a => a.SizeKb) * 1024) + ". The parts of Windows itself aren't here.", "" + seen + odd, string.Join("|", open.Select(a => a.Name + Folders.Text(a.Ram))), k => {
                if (open.Count > 0) { k.Small("Open now, by RAM"); foreach (var a in open) { var x = a; k.Go(a.Icon == null ? "letter" : "", a.Name, "", delegate { pick = x; Rooms(); }, a.Icon, Folders.Text(a.Ram)); } }
                k.Small("Who made them?"); k.Fine(seen == 0 ? "Each app names its own company. Broom can check which names are real." : seen + " checked, " + (odd == 0 ? "none is" : odd + (odd == 1 ? " is" : " are")) + " suspicious."); k.Go("\uEB95", seen == 0 ? "Check the companies" : "Check them again", "", AskMakers); }, "", k => k.Wide("App updates", delegate { Get<RadioButton>("TabUpdates").IsChecked = true; }, true)); return;
        }
        string company = app.Company == "" ? (app.IsStore ? "From the Microsoft Store" : "No company named") : app.Company; var made = app.Made;
        Panel(app.Name, company, "" + app.SizeKb + made.Level + (app.Icon != null), app.Ram + "|" + (int)app.Cpu, k => {
            if (app.Icon != null) { var i = new Image { Source = app.Icon, Width = 72, Height = 72, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 8) }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); k.Add(i); }
            k.Fact("Size", app.SizeKb > 0 ? Folders.Text(app.SizeKb * 1024) : "Not known"); k.Fact("From", app.IsStore ? "Microsoft Store" : "Not the Store"); if (app.Ram > 0) { k.Fact("RAM now", Folders.Text(app.Ram)); k.Fact("Processor now", app.Cpu.ToString(app.Cpu < 10 ? "0.#" : "0") + "%"); } else k.Fact("Now", "Not open");
            if (made.Level != Trust.NotChecked) { k.Small(made.Level == Trust.Confirmed ? "The company is confirmed" : made.Level == Trust.Unknown ? "The company is unknown" : "It looks suspicious"); k.Fine(Makers.Explain(app)); } if (app.Locked) { k.Small("Better to keep it"); k.Fine(app.Why + "."); } }, "" + app.Locked, k => {
            k.Wide(app.Locked ? "Remove it anyway" : "Remove " + app.Name, delegate { if (app.Locked) Warn(app); else Confirm(app); }, !app.Locked); k.Wide("Who made it?", delegate { About(app); }); k.Wide("All apps", delegate { pick = null; Rooms(); }); });
    }

    // ---- Health and Safety

    void HealthStage(double w, double h)
    {
        if (parts == null) parts = new Board(win, "", new Dictionary<string, Point> { { "Start", new Point(295, 101) }, { "Slow", new Point(295, 182) }, { "Fan", new Point(450, 184) }, { "Junk", new Point(122, 184) }, { "Battery", new Point(206, 244) }, { "Storage", new Point(346, 266) } });
        parts.Sync(home.Parts.ToDictionary(x => x.Key, x => x.Value.Level), home.PartNow, home.Checking); var names = new Dictionary<string, string> { { "Start", "Startup" }, { "Slow", "Speed" }, { "Fan", "Heat" }, { "Junk", "Temporary files" }, { "Battery", ThisPc.Desktop ? "Power" : "Battery" }, { "Storage", "Storage" } };
        parts.Fill(w, h, "", x => names[x], x => home.Parts.ContainsKey(x) ? home.Parts[x].Value : "", x => home.Parts.ContainsKey(x) ? home.Parts[x].Level : -1, home.Opened, Waiting != "" ? null : new Action<string>(x => { if (x == "Storage" || x == "Junk") tabStorage.IsChecked = true; else if (x == "Start") tabStart.IsChecked = true; else home.Problem(x); }));
        Fill("Health|board", () => parts.Root);
    }

    void SafeStage(double w, double h)
    {
        if (guards == null) guards = new Board(win, "safe-", new Dictionary<string, Point> { { "wifi", new Point(295, 100) }, { "check", new Point(295, 186) }, { "uses", new Point(448, 170) }, { "extensions", new Point(137, 183) }, { "weak", new Point(200, 242) }, { "virus", new Point(339, 264) } });
        var l = pages.Levels(); guards.Sync(l, pages.At, pages.At != ""); guards.Fill(w, h, "", PagesView.PartName, x => l.ContainsKey(x) ? (l[x] == 0 ? "Looks fine" : "Needs a look") : "", x => l.ContainsKey(x) ? l[x] : -1, pages.Guardian, Waiting != "" ? null : new Action<string>(pages.Pick)); Fill("Safety|board", () => guards.Root);
    }

    // The list at the left of the pages without a room.
    void Menu(string p, string sig)
    {
        Fill("Menu|" + p + Colours.Light, delegate {
            var sp = new StackPanel { Margin = new Thickness(18, 16, 10, 0) }; var k = new Kit(win, sp); bool diary = p == "History" || p == "Notices";
            foreach (var x in diary ? new[] { new[] { "History", "\uE81C", "What Broom did" }, new[] { "Notices", "\uEA8F", "What Broom noticed" } } : new[] { new[] { "Settings", "\uE713", "Settings" }, new[] { "Pc", ThisPc.Icon, "This Device" }, new[] { "Account", "\uE77B", "Account" }, new[] { "About", "\uE946", "About Broom" } }) { string tab = x[0]; k.Go(x[1], x[2], "", delegate { Get<RadioButton>("Tab" + tab).IsChecked = true; }, null, "", tab == p).Margin = new Thickness(-7, 0, 0, 4); }
            return sp; });
    }
}

// ---- what the rooms need from the pages of Classic

public partial class HomeView
{
    public Action Changed = delegate { }; public readonly Dictionary<string, PartSeen> Parts = new Dictionary<string, PartSeen>(); public string PartNow = "", BusyLine = "", Failed = ""; public double Percent; public long Cleaned = -1; public List<Slice> Slices;
    List<Junk> Cleaning; readonly Dictionary<string, List<Choice>> boxes = new Dictionary<string, List<Choice>>(); readonly HashSet<string> silent = new HashSet<string>();

    void Seen(Step p, bool show)
    {
        if (p == null) { PartNow = ""; Changed(); return; } Percent = p.Percent; if (p.Value == null) PartNow = p.Key; else { Parts[p.Key] = new PartSeen { Value = p.Value, Level = p.Level }; } Changed();
    }

    public string Opened { get { return open; } } public bool Checked { get { return last != null; } } public bool Sweeping { get { return Cleaning != null; } } public bool AnyOpen { get { return last != null || boxes.Count > 0; } }
    public bool CanHalt { get { return looking || busy && Cleaning == null && (PartNow != "" || Checking); } }
    public void Halt() { if (looking) BackFiles(); else if (busy) cancel = true; }
    public void Shut() { open = ""; page.Visibility = Visibility.Collapsed; main.Visibility = Visibility.Visible; }
    public void Restyle() { Checking = false; if (open != "") Shut(); clean = ""; found = new List<Choice>(); picks.Clear(); rows.Children.Clear(); if (House.On) { var box = Get<TextBox>("HomeSearch"); box.Clear(); } else if (last != null) Summary(); }
    public string CheckText { get { return busy ? "Broom looks at one part after the other." : last == null ? "What this device is doing right now." : title.Text + "."; } }
    public string LastLook { get { return last != null ? "Checked today at " + scanned : note.Text.StartsWith("Last check") ? note.Text.Split(':')[0] + (note.Text.Contains(" today at ") ? ":" + note.Text.Split(':')[1] : "") : "Not checked yet"; } }

    // What the health check found, by name: the part, and its worst problem.
    public List<KeyValuePair<string, string>> Worries()
    {
        var l = new List<KeyValuePair<string, string>>(); if (last == null) return l;
        foreach (var x in new[] { new { K = "Slow", L = SlowList() }, new { K = "Fan", L = FanList() }, new { K = "Battery", L = BatteryList() } }) { var f = x.L.FirstOrDefault(y => y.Bad); if (f != null) l.Add(new KeyValuePair<string, string>(x.K, f.Title)); }
        return l;
    }

    // True with the reason when the Health room needs a look.
    public bool Unwell(out string line)
    {
        double used, total; Probe.Ram(out used, out total); double ram = 100 * used / total; bool slow = false, hot = false, weak = false; if (last != null) { slow = SlowList().Any(f => f.Bad); hot = last.Slowdowns > 0; weak = last.BatteryLevel > 0; }
        line = ram >= 85 ? "RAM nearly full" : hot ? "It got hot lately" : weak ? "The battery is weak" : slow ? "Speed needs a look" : "RAM " + ram.ToString("0") + "%"; return ram >= 85 || hot || weak || slow;
    }

    // ---- old files

    List<double> Left() { double seen = Percent / 100 * Cleaning.Sum(j => j.Bytes); return Cleaning.Select(j => { double l = Math.Max(0, j.Bytes - Math.Max(0, seen)); seen -= j.Bytes; return l; }).ToList(); }
    public long OldBytes { get { if (last == null) return 0; long still = last.Junk.Where(j => !j.Bin && (Cleaning == null || !Cleaning.Contains(j))).Sum(j => j.Bytes); if (Cleaning != null) { var l = Left(); for (int i = 0; i < l.Count; i++) if (!Cleaning[i].Bin) still += (long)l[i]; } return still; } }
    public bool HasOld { get { return last != null && last.Junk.Count > 0; } } public long TickedBytes { get { return last == null ? 0 : last.Junk.Where(j => j.Blocked == "" && chosen.Contains(j.Name)).Sum(j => j.Bytes); } }
    public void AskClean() { Confirm(last.Junk.Where(j => j.Blocked == "" && chosen.Contains(j.Name)).ToList()); }
    public string OldSign { get { return Cleaning != null ? "cleaning" + (int)Percent : (last == null) + "|" + Cleaned + (last == null ? "" : string.Join("|", last.Junk.Select(j => j.Name + j.Bytes + j.Blocked))); } }

    public void OldRows(Kit k)
    {
        if (Cleaning != null) { k.Small("Cleaning"); var l = Left(); for (int i = 0; i < l.Count; i++) k.Fact(Cleaning[i].Name, l[i] <= 0 ? "Deleted" : Folders.Text((long)l[i])); return; }
        if (Cleaned >= 0) { k.Small(Folders.Text(Cleaned) + " is free again"); k.Fine("Your own files are all still there."); }
        if (last == null) { k.Small("Old files"); k.Fine("Apps and browsers leave files behind. Broom can look how many there are. It only looks."); return; }
        if (last.Junk.Count == 0) { if (Cleaned < 0) { k.Small("Nothing to clean"); k.Fine("It's tidy already."); } return; }
        k.Small("Old files you can delete");
        foreach (var j in last.Junk)
        {
            var x = j; var c = new CheckBox { IsChecked = j.Blocked == "" && chosen.Contains(j.Name), IsEnabled = j.Blocked == "", Content = k.Line(j.Name, Folders.Text(j.Bytes), j.Blocked, null, "", null), Margin = new Thickness(0, 4, 8, 4) }; AutomationProperties.SetName(c, j.Name + ", " + Folders.Text(j.Bytes));
            c.Checked += delegate { chosen.Add(x.Name); Changed(); }; c.Unchecked += delegate { chosen.Remove(x.Name); Changed(); }; k.Add(c);
        }
    }

    // ---- the boxes

    public bool Using { get { return clean == "Tool" && tool == null && listed == null && !looking && Slices != null; } }
    public string EndSign { get { return clean + (tool == null ? "" : tool.Title) + (listed != null) + Using + boxes.Count + (last == null); } }

    public List<Crate> Crates()
    {
        long old = OldBytes; string line = old > 0 ? Folders.Text(old) : "Clean"; var l = new List<Crate> { new Crate { Key = "Old", Name = "Old files", Line = line, Bytes = old, Look = 3, Open = last != null, Chosen = clean == "Storage" || listed != null, Value = last == null ? "Not opened yet" : line, Does = last == null ? "Click to look for temporary files and caches" : "Click to choose what Broom cleans", Act = delegate { if (busy) return; Storage(); if (last == null) AskScan("Here"); } } }; int n = 0;
        foreach (var t in Tools())
        {
            var x = t; List<Choice> had; bool open = boxes.TryGetValue(t.Title, out had); var all = had ?? new List<Choice>(); long sum = all.Sum(c => c.Bytes); string what = all.Count == 0 ? "Empty" : (sum > 0 ? Folders.Text(sum) + ", " : "") + (all.All(c => c.Folder) ? Count(all.Count, "folder", "folders") : Count(all.Count, "item", "items"));
            l.Add(new Crate { Key = t.Title, Name = t.Title, Line = what, Bytes = sum, Look = new[] { 1, 2, 4, 6, 0, 5 }[n++ % 6], Open = open, Chosen = clean == "Tool" && tool != null && tool.Title == t.Title, Value = !open ? "Not opened yet" : what, Does = !open ? "Click to look for them" : all.Count == 0 ? "Nothing found in here" : "Click to choose what can go", Act = delegate { if (busy) return; if (open) OpenKnown(x); else AskTool(x); } });
        }
        return l;
    }

    // A box that was opened before: what was in it, without what is gone meanwhile.
    void OpenKnown(Tool t)
    {
        clean = "Tool"; listed = null; tool = t; step = 0; more = 1; pageNumber++; picks.Clear(); found = boxes[t.Title] = Still(boxes[t.Title], t.Sets); Get<ScrollViewer>("Storage").ScrollToTop(); pageTitle.Text = t.Page; say(""); Get<Button>("PageBack").Visibility = Visibility.Visible; ShowFound();
    }

    public void Ends(Kit k)
    {
        if (Using) k.Wide("Back to the boxes", delegate { BackFiles(); }); else if (clean == "Tool" && listed == null && tool != null) { var t = tool; k.Wide("Look again", delegate { AskTool(t); }); } else if (listed == null) k.Wide(boxes.Count < Tools().Count ? "Open every box" : "Look into every box again", AskBoxes);
    }

    void AskBoxes()
    {
        if (busy) { Wait(); return; }
        ask("Look into every box?", "Broom looks for:\n•  temporary files, crash reports and caches\n•  old downloads and big files\n•  duplicate files and similar photos\n•  screenshots and empty folders\n\nIt only looks. With many files this can take some minutes, and you can stop it any time.", "Look", async delegate {
            if (last == null) { await StartNow("Here", null, false); if (last == null) return; } if (busy) return; tool = null; Slices = null;
            var got = await Looking("Looking into the boxes", c => {
                var d = new List<string>(); var l = Tools(); for (int i = 0; i < l.Count; i++) { int n = i; var t = l[i]; var r = Personal.Mark(t.Go(x => c((100 * n + x) / l.Count)), Personal.OwnFolders()); win.Dispatcher.BeginInvoke(new Action(delegate { boxes[t.Title] = r; Changed(); })); d.Add(t.Title); } return d; });
            if (got != null) { Storage(); say("Every box is open. Click one to see what's in it."); }
        });
    }

    // ---- the big check, and the search

    public async Task<bool> CheckAll() { var old = last; Failed = ""; await StartNow("Here", null, false); return last != null && last != old; }

    public List<Hit> Hits(string text)
    {
        List<Place> tools, apps; Match(text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries), out tools, out apps); return tools.Concat(apps).Take(12).Select(p => new Hit { Symbol = p.Symbol, Name = p.Name, About = p.About, Icon = p.Icon, Go = p.Go }).ToList();
    }
}

public partial class HealthView
{
    public Action Changed = delegate { }; public List<StartupApp> Starters; public readonly List<string> Nap = new List<string>(); // turned off since Broom was opened

    static HashSet<string> KeptNames { get { return new HashSet<string>(Prefs.Get("startup kept", "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)); } }
    List<StartupApp> Free1 { get { return (Starters ?? new List<StartupApp>()).Where(s => s.On && s.CanSwitch).ToList(); } }
    public List<StartupApp> Loose { get { var k = KeptNames; return Free1.Where(s => !k.Contains(s.Name.Replace("|", ""))).ToList(); } }
    public List<StartupApp> Kept { get { var k = KeptNames; return Free1.Where(s => k.Contains(s.Name.Replace("|", ""))).ToList(); } }
    public string StartSign { get { return string.Join("|", Loose.Select(s => s.Name + (s.Icon != null))) + "/" + Nap.Count + "/" + (Starters == null ? 0 : Starters.Count(s => s.On)); } }
    public void KeepLoose() { var k = KeptNames; foreach (var s in Loose) k.Add(s.Name.Replace("|", "")); Prefs.Set("startup kept", string.Join("|", k.OrderBy(x => x))); say("They stay on. You can turn them off here any time."); Changed(); }

    // For the light in the house, once the apps are known. Only in House, Classic reads it when its page is opened.
    public async void ReadStart()
    {
        if (!House.On) return; try { var apps = store(); Starters = await Task.Run(() => { var l = Probe.Startup(apps); AppIcons.Fill(l, apps); return l; }); Changed(); } catch { } // the page says what's wrong
    }

    public void AskAll(List<StartupApp> l, bool on = false)
    {
        string names = string.Join("\n", l.Take(12).Select(s => "•  " + s.Name)) + (l.Count > 12 ? "\n•  and " + (l.Count - 12) + " more" : ""), all = l.Any(s => s.ForAll) ? "\n\nSome start for everyone on this device, so Windows asks for your permission." : "";
        ask("Turn " + (on ? "on " : "off ") + l.Count + " startup apps?", names + (on ? "\n\nThey open when you sign in. Starting can take a little longer." : "\n\nThey no longer open when you sign in. They stay installed, and you can turn them on again here." + (l.Any(s => s.Name.Contains("OneDrive")) ? "\n\nOneDrive doesn't sync your files until you open it." : "")) + all, "Turn them " + (on ? "on" : "off"), async delegate {
            var done = await Task.Run(() => l.Where(s => Probe.Switch(s, on) == "").ToList()); foreach (var s in done) { Nap.Remove(s.Name); if (!on) Nap.Add(s.Name); } Starting();
            string t = (on ? Kit.Count(done.Count, "app starts", "apps start") : Kit.Count(done.Count, "app no longer starts", "apps no longer start")) + " with Windows." + (done.Count < l.Count ? " Windows didn't allow the rest." : ""); if (done.Count == 0) { say("Windows didn't allow it."); return; }
            Offer.Make(t, "Undo", async delegate { await Task.Run(() => { foreach (var s in done) Probe.Switch(s, !on); }); foreach (var s in done) { Nap.Remove(s.Name); if (on) Nap.Add(s.Name); } Starting(); say(on ? "They no longer start with Windows." : "They start with Windows again."); });
        });
    }
}

public partial class PagesView
{
    public Action Changed = delegate { }; public Action<bool> Choose = delegate { }; public string At = "", Guardian = ""; public int Many = -1; RadioButton styleNow; // Many: which of the five looks runs, or -1
    static readonly string[] Five = { "check", "extensions", "uses", "wifi", "weak" };
    public string Busy { get { return working; } } public bool CanStop { get { return working != "" && working != Getting; } } public double Far { get { return Many < 0 ? workAt : (100 * Many + Math.Max(0, workAt)) / Five.Length; } }
    public List<AppUpdate> NewApps { get { return updates ?? new List<AppUpdate>(); } } public int Dangerous { get { return bad.Count; } }
    static string Part(string line) { return line.StartsWith("Checking the safety") ? "check" : line.Contains("weak spots") ? "weak" : line.Contains("Wi-Fi") ? "wifi" : line.Contains("extensions") ? "extensions" : line.Contains("at the apps") ? "uses" : "virus"; }
    public static string PartName(string key) { return key == "check" ? "Protection" : key == "weak" ? "Weak spots" : key == "wifi" ? "Wi-Fi" : key == "extensions" ? "Extensions" : key == "uses" ? "Camera" : "Virus scan"; }
    void Title(string title, string note) { Get<TextBlock>("HeadTitle").Text = title; var n = Get<TextBlock>("HeadNote"); n.Text = note; n.Visibility = Visibility.Visible; }

    void StyleRow()
    {
        var g = (Panel)StylePick.Make(win, House.On, x => Choose(x)); box.Children.Add(g);
        styleNow = g.Children.OfType<RadioButton>().First(b => b.IsChecked == true);
    }
    public void FocusStyle() { if (styleNow != null) win.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate { styleNow.Focus(); })); }

    public List<Sure> Odds { get { return new[] { sure, added, uses, wifi, weak, one == null ? null : new List<Sure> { one } }.Where(l => l != null).SelectMany(l => l).Where(s => s.Level > 0).GroupBy(s => s.Title + "|" + s.Note).Select(g => g.First()).OrderByDescending(s => s.Level).ToList(); } }
    public string Standing { get { int n = Odds.Count; return bad.Count > 0 ? Kit.Count(bad.Count, "dangerous file", "dangerous files") : n > 0 ? n + " to look at" : sure != null ? "Nothing odd" : LastSafety == DateTime.MinValue ? "Not checked yet" : "Checked " + LastSafety.ToString("d MMM"); } }
    public Dictionary<string, int> Levels()
    {
        var d = new Dictionary<string, int>(); foreach (var x in new[] { new { K = "check", L = sure }, new { K = "weak", L = weak }, new { K = "extensions", L = added }, new { K = "uses", L = uses }, new { K = "wifi", L = wifi } }) if (x.L != null) d[x.K] = Math.Max(0, x.L.Select(s => s.Level).DefaultIfEmpty(0).Max());
        string v = Overview.LastScan(Prefs.Get("virusscan", ""), DateTime.Now); if (bad.Count > 0 || v == Overview.Found || one != null && one.Level > 0) d["virus"] = 2; else if (v == Overview.Fine) d["virus"] = 0; return d;
    }

    public void Leave() { Guardian = ""; if (newest == "trackers") newest = "check"; }
    public bool Up() { if (Guardian == "" && newest != "trackers") return false; Leave(); Mine(); Top0(); return true; }
    public void Pick(string key) { newest = "check"; Guardian = key; most = 20; Mine(); Top0(); }
    void Top0() { Get<ScrollViewer>("More").ScrollToTop(); }

    // Draws rows with the same code as everywhere, but into another panel.
    void Into(StackPanel to, Action draw) { var old = box; box = to; try { draw(); } finally { box = old; } }

    // The Safety room as seen from the house.
    public void HomePanel(Action<string, string, Action<Kit>, string, Action> show)
    {
        var l = Odds; var levels = Levels(); string first = sure == null ? "Check the safety" : "Check again";
        show(bad.Count > 0 ? Kit.Count(bad.Count, "file looks", "files look") + " dangerous. Go in to see." : l.Count > 0 ? Kit.Count(l.Count, "thing needs", "things need") + " a look." : sure == null ? "Broom hasn't checked it since you opened it." : "Broom found nothing to worry about.", string.Join("|", l.Select(s => s.Title)) + string.Join("|", levels.Select(x => x.Key + x.Value)), k => {
            foreach (var s in l.Take(3)) k.Worry(s.Level, s.Title, delegate { go("Safety"); }); if (l.Count > 3) k.Fine("And " + (l.Count - 3) + " more in the Safety room.");
            k.Small("The six parts"); foreach (string x in new[] { "check", "weak", "wifi", "extensions", "uses", "virus" }) k.Fact(PartName(x), !levels.ContainsKey(x) ? "Not checked" : levels[x] == 0 ? "Looks fine" : "Needs a look"); }, first, delegate { AskSafety(); });
    }

    // The five looks one after the other, for the safety check and for "Check everything".
    void AskGuards(string title)
    {
        ask(title, "Broom looks at:\n•  the protection that's built into Windows, what starts by itself, and internet settings\n•  your browser extensions, and what they may do\n•  which apps may use the camera, microphone and screen\n•  how your Wi-Fi is protected\n•  weak spots: old apps, missing updates and unsafe settings\n\nFor the newer versions, Windows' own app installer, winget, gets Microsoft's public list from the internet. Windows may ask once if Broom may use your location, because it counts Wi-Fi as that.\n\nIt only looks. Nothing is changed, and your files stay on this device.", "Start check", async delegate {
            if (!Free()) return; go("Safety"); var began = DateTime.Now; stopped5 = false; bool fine = await Guards(); if (stopped5) { say("Stopped. Nothing was changed."); return; }
            int n = Odds.Count; string text = n == 0 ? "Broom found nothing to worry about." : n == 1 ? "1 thing needs a look." : n + " things need a look."; if (!fine) text += " Broom couldn't check everything."; say(text); Finished("The safety check is done", text, began, "Safety");
        });
    }
    bool stopped5;

    public async Task<bool> Guards()
    {
        Virus.Begin(); stopped5 = false; bool fine = true; var apps = home.Known(); Leave();
        try
        {
            for (int i = 0; i < Five.Length && !stopped5; i++)
            {
                string k = Five[i]; Many = i; At = k;
                try
                {
                    var l = await Work(k == "check" ? "Checking the safety…" : k == "weak" ? "Looking for weak spots…" : k == "wifi" ? "Looking at the Wi-Fi…" : k == "extensions" ? "Looking at the extensions…" : "Looking at the apps…", t => {
                        var w = Stopwatch.StartNew(); Action<double> step = x => { Virus.Go(); t(x); }; step(0); var r = k == "check" ? Safe.Check(apps, step) : LookFor(k, apps, step); if (Motion.On && w.ElapsedMilliseconds < 900) System.Threading.Thread.Sleep((int)(900 - w.ElapsedMilliseconds)); return r; }); // long enough to follow the cat
                    if (k == "check") { sure = l; SafetyDone(); int n = l.Count(x => x.Level > 0); home.Line("Safety", n == 0 ? "Nothing to worry about" : n + " to look at"); } else Keep(k, l);
                }
                catch (OperationCanceledException) { stopped5 = true; } catch { fine = false; }
            }
        }
        finally { Many = -1; At = ""; newest = "check"; Guardian = ""; Mine(); Changed(); } return fine && !stopped5;
    }

    // The panel of the Safety room.
    void HouseSafety()
    {
        fresh = null; if (Get<RadioButton>("TabSafety").IsChecked != true) return; var ends = Get<StackPanel>("RoomEnds"); ends.Children.Clear(); var e = new Kit(win, ends); var k = new Kit(win, box); bool clam = Virus.Scanner != ""; string last = Prefs.Get("virusscan", ""), g = Guardian;
        Action<List<Sure>> list = delegate(List<Sure> l) {
            foreach (string part in l.Select(s => s.Part).Distinct()) { if (part != "" && part != "Tracker help") Head(part); foreach (var s in l.Where(x => x.Part == part).Take(most)) Shown(s); }
            if (l.GroupBy(s => s.Part).Any(x => x.Count() > most)) k.Wide("Show more", delegate { most *= 3; Mine(); }); };
        Action found = delegate { if (one != null) Shown(one); foreach (var c in bad) Found(c); if (bad.Count > 0) k.Fine("A scanner can be wrong, mostly about small free programs. Before you remove an app, let your antivirus look at the file too: choose Show, then right-click it."); };
        if (At != "") { var l = Levels(); Title("Safety", "Looking at " + (At == "wifi" ? "Wi-Fi" : PartName(At).ToLowerInvariant()) + "."); foreach (string x in new[] { "check", "weak", "wifi", "extensions", "uses", "virus" }) k.Fact(PartName(x), x == At ? "Looking…" : !l.ContainsKey(x) ? "" : l[x] == 0 ? "Looks fine" : "Needs a look"); }
        else if (g == "" && newest == "trackers" && trackers != null) { Title("Tracker help", "The privacy setting in each browser. You choose there."); if (trackers.Count == 0) k.Fine("Broom found no browser it knows."); list(trackers); e.Wide("Back to Safety", delegate { Up(); }); }
        else if (g != "")
        {
            var l = g == "check" ? sure : g == "weak" ? weak : g == "wifi" ? wifi : g == "extensions" ? added : g == "uses" ? uses : null;
            Title(g == "uses" ? "Camera and microphone" : PartName(g), g == "check" ? "How Windows protects itself, what starts by itself, and internet settings." : g == "weak" ? "Old apps, missing updates and unsafe settings." : g == "wifi" ? "If the network you're on is protected." : g == "extensions" ? "What each one can read and change." : g == "uses" ? "Which apps may use them, and the screen." : !clam ? "Needs ClamAV, a free virus scanner." : last == "" ? "Not scanned yet." : "Last scan: " + last + ".");
            if (g == "virus") { found(); k.Small("One file"); k.Fine("Before you open a download. Drop it anywhere on this window, or choose it."); k.Go("\uE8E5", "Choose a file", "", ChooseOne); } else if (l == null) k.Fine("Not checked yet. Broom only looks."); else if (l.Count == 0) k.Fine("Nothing found."); else list(l);
            e.Wide(g == "virus" ? (clam ? "Scan for viruses" : "Get ClamAV") : l == null ? "Look now" : "Look again", delegate { if (g == "virus") AskVirus(); else if (g == "check") AskSafety(); else AskLook(g); }, g == "virus" ? last == "" : l == null); e.Wide("All of Safety", delegate { Up(); });
        }
        else
        {
            var s = Over(clam, last); var odd = Odds; Title(s.Title, s.Level < 0 || s.Part != "" ? s.Note + "." : odd.Count == 0 ? s.Note + "." : "Here is what, and what helps."); if (bad.Count > 0 || one != null) found(); foreach (var x in odd.Where(x => x != one)) Shown(x);
            k.Small("More"); k.Go("\uE8E5", "Scan one file", "", ChooseOne); k.Go("\uE72E", "Tracker help", "", ShowTrackers); k.Go("\uEB95", "Check who made your apps", "", home.Companies); WeeklySafety();
            if (s.Part != "" && s.Part != "check") e.Wide(s.Part == "scan" ? (clam ? "Scan for viruses" : "Get ClamAV") : s.Part == "weak" ? "Look for weak spots" : s.Part == "wifi" ? "Check the Wi-Fi" : s.Part == "extensions" ? "Look at the extensions" : "Look at the camera", delegate { if (s.Part == "scan") AskVirus(); else AskLook(s.Part); }, true);
            e.Wide(sure == null ? "Check the safety" : "Check it all again", delegate { AskSafety(); }, sure == null && (s.Part == "" || s.Part == "check"));
        }
        Changed();
    }
}
