// The pages This Device, Notices, Account, Settings and About.
// They only read what Windows already knows, and nothing is sent anywhere.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

public partial class PagesView
{
    readonly Window win; readonly Action<string, string, string, Action> ask; readonly Action<string> say, go; readonly Action<bool> look; readonly HomeView home;
    StackPanel box; string shown = ""; int turn;

    T Get<T>(string n) where T : class { return win.FindName(n) as T; }

    public PagesView(Window w, HomeView home, Action<string, string, string, Action> ask, Action<string> say, Action<string> go, Action<bool> look)
    {
        win = w; this.home = home; this.ask = ask; this.say = say; this.go = go; this.look = look; box = Get<StackPanel>("MoreRows"); Bell(); w.Closed += delegate { Virus.Stop(); };
        home.Safety = what => { go("Safety"); if (what == "virus") AskVirus(); else if (what == "check") AskSafety(); else if (what == "one") ChooseOne(); else if (what == "trackers") ShowTrackers(); else AskLook(what); };
    }

    public void Show(string page)
    {
        shown = page; turn++; box.Children.Clear(); Get<ScrollViewer>("More").ScrollToTop();
        if (page == "Pc") Pc(); else if (page == "Notices") List(); else if (page == "Account") Account(); else if (page == "About") About(); else if (page == "Updates") UpdatesPage(); else if (page == "Safety") SafetyPage(); else Settings();
    }

    public bool Back() { if (shown != "About" && shown != "Updates") return false; go(shown == "About" ? "Settings" : "Home"); return true; }

    // ---- pieces

    void Head(string text) { box.Children.Add(new TextBlock { Text = text, Style = (Style)win.FindResource("CardTitle"), Margin = new Thickness(0, box.Children.Count == 0 ? 10 : 16, 12, 8) }); }

    TextBlock Note(string text) { return new TextBlock { Text = text, Style = (Style)win.FindResource("Note") }; }

    Button Small(string text, string name, Action act)
    {
        var b = new Button { Content = text, Style = (Style)win.FindResource("Small"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) }; AutomationProperties.SetName(b, name); b.Click += delegate { act(); }; return b;
    }

    TextBlock Row(string symbol, string title, string note, UIElement right, bool whole = false)
    {
        var d = new DockPanel(); if (right != null) { DockPanel.SetDock(right, Dock.Right); d.Children.Add(right); }
        d.Children.Add(AppIcons.Tile(win, null, title, symbol, 34)); var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, FontSize = 14, TextWrapping = TextWrapping.Wrap }); var n = Note(note); n.Margin = new Thickness(0, 2, 0, 0); if (note != "") sp.Children.Add(n);
        d.Children.Add(sp); var card = new Border { Style = (Style)win.FindResource("Card"), Child = d }; if (whole) Whole.Row(card, (FrameworkElement)right); box.Children.Add(card); return n;
    }

    bool setting; // Broom moves a switch itself
    void Put(CheckBox c, bool on) { setting = true; c.IsChecked = on; setting = false; }

    CheckBox Switch(string id, string symbol, string title, string note, bool on, Action<CheckBox> changed)
    {
        var c = new CheckBox { Name = id, Style = (Style)win.FindResource("Switch"), IsChecked = on, VerticalAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(c, title);
        RoutedEventHandler moved = delegate { if (!setting) changed(c); }; c.Checked += moved; c.Unchecked += moved; Row(symbol, title, note, c, true); return c;
    }

    void Link(string symbol, string title, string note, string page) { Row(symbol, title, note, Small("Open", "Open: " + title, delegate { try { Process.Start(new ProcessStartInfo(page) { UseShellExecute = true }); } catch { say("Windows didn't open it."); } }), true); }

    // The card on top of a page: a picture, a big line and a small one.
    void Top(UIElement picture, string title, string note, UIElement right)
    {
        if (House.On && shown == "Updates") { Title(title, note); if (right != null) box.Children.Add(right); return; } // a panel of House has its title on top already
        var d = new DockPanel(); if (right != null) { DockPanel.SetDock(right, Dock.Right); d.Children.Add(right); } DockPanel.SetDock(picture, Dock.Left); d.Children.Add(picture);
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(18, 0, 0, 0) }; sp.Children.Add(new TextBlock { Text = title, Style = (Style)win.FindResource("PageTitleText"), FontSize = 20 }); sp.Children.Add(Note(note)); d.Children.Add(sp);
        var b = new Border { Style = (Style)win.FindResource("Card"), Padding = new Thickness(20, 18, 20, 18), Child = d }; b.SetResourceReference(Border.BackgroundProperty, "Hero"); box.Children.Add(b);
    }

    // A page with nothing on it yet: what it is for, and where to go.
    public void Empty(StackPanel into, string symbol, string title, string note, string button, Action act)
    {
        var d = new DockPanel(); var b = Small(button, button, act); DockPanel.SetDock(b, Dock.Right); d.Children.Add(b); d.Children.Add(Round(symbol));
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(18, 0, 0, 0) }; sp.Children.Add(new TextBlock { Text = title, Style = (Style)win.FindResource("PageTitleText"), FontSize = 20 }); sp.Children.Add(Note(note)); d.Children.Add(sp);
        var card = new Border { Style = (Style)win.FindResource("Card"), Padding = new Thickness(20, 18, 20, 18), Child = d }; card.SetResourceReference(Border.BackgroundProperty, "Hero"); into.Children.Add(card);
    }

    Border Round(string symbol)
    {
        var t = new TextBlock { Text = symbol, FontFamily = (FontFamily)win.FindResource("Symbols"), FontSize = 28, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; Colours.Paint(t, "Accent");
        var b = new Border { Width = 64, Height = 64, CornerRadius = new CornerRadius(32), BorderThickness = new Thickness(3), Child = t }; b.SetResourceReference(Border.BorderBrushProperty, "Bar"); return b;
    }

    // ---- This Device

    internal static List<Dictionary<string, object>> Ask(string space, string from, params string[] what)
    {
        var l = new List<Dictionary<string, object>>();
        try
        {
            using (var s = new ManagementObjectSearcher(space, "SELECT " + string.Join(",", what) + " FROM " + from))
                foreach (ManagementObject o in s.Get()) { l.Add(what.ToDictionary(w => w, w => o[w])); o.Dispose(); }
        }
        catch { }
        return l;
    }

    static string Text(Dictionary<string, object> d, string name) { return d == null || d[name] == null ? "" : System.Text.RegularExpressions.Regex.Replace(d[name].ToString(), @"\s+", " ").Trim(); }

    static List<string[]> facts; static string model = "", system = "";

    static void ReadPc()
    {
        const string cim = @"root\cimv2"; var l = new List<string[]>(); Func<double, string> gb = b => (b / 1073741824.0).ToString("0") + " GB";
        var pc = Ask(cim, "Win32_ComputerSystem", "Manufacturer", "Model").FirstOrDefault(); var product = Ask(cim, "Win32_ComputerSystemProduct", "Version").FirstOrDefault(); var board = Ask(cim, "Win32_BaseBoard", "Manufacturer", "Product").FirstOrDefault(); var os = Ask(cim, "Win32_OperatingSystem", "Caption", "OSArchitecture").FirstOrDefault();
        model = ThisPc.Model(Text(pc, "Manufacturer"), Text(pc, "Model"), Text(product, "Version"), Text(board, "Manufacturer"), Text(board, "Product"));
        string version = "", build = "";
        using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) if (k != null) { version = (k.GetValue("DisplayVersion") ?? "").ToString(); build = k.GetValue("CurrentBuild") + "." + k.GetValue("UBR"); }
        system = Text(os, "Caption").Replace("Microsoft ", "") + (version == "" ? "" : ", version " + version);

        var cpu = Ask(cim, "Win32_Processor", "Name", "NumberOfCores", "NumberOfLogicalProcessors").FirstOrDefault(); if (cpu != null) l.Add(new[] { "\uE950", "Processor", Text(cpu, "Name") + ", " + Text(cpu, "NumberOfCores") + (Text(cpu, "NumberOfCores") == "1" ? " core" : " cores") });
        var ram = Ask(cim, "Win32_PhysicalMemory", "Capacity", "Speed", "SMBIOSMemoryType");
        if (ram.Count > 0)
        {
            string kind = Text(ram[0], "SMBIOSMemoryType"); kind = kind == "26" ? " DDR4" : kind == "34" ? " DDR5" : kind == "30" ? " LPDDR4" : kind == "35" ? " LPDDR5" : "";
            l.Add(new[] { "\uE964", "RAM", gb(ram.Sum(r => Convert.ToDouble(r["Capacity"] ?? 0))) + kind + (Text(ram[0], "Speed") == "" ? "" : ", " + Text(ram[0], "Speed") + " MT/s") });
        }
        var disks = Ask(@"root\Microsoft\Windows\Storage", "MSFT_PhysicalDisk", "FriendlyName", "Size", "MediaType");
        foreach (var d in disks.Where(x => Convert.ToDouble(x["Size"] ?? 0) > 1e9 && !Text(x, "FriendlyName").Contains("Virtual"))) l.Add(new[] { "\uEDA2", "Storage", Text(d, "FriendlyName") + ", " + (Convert.ToDouble(d["Size"] ?? 0) / 1e9).ToString("0") + " GB" + (Text(d, "MediaType") == "4" ? " SSD" : Text(d, "MediaType") == "3" ? " hard disk" : "") });
        foreach (var g in Ask(cim, "Win32_VideoController", "Name", "CurrentHorizontalResolution", "CurrentVerticalResolution", "CurrentRefreshRate").Where(x => x["CurrentHorizontalResolution"] != null))
        {
            l.Add(new[] { "\uE790", "Graphics", Text(g, "Name") }); l.Add(new[] { "\uE7F4", "Screen", Text(g, "CurrentHorizontalResolution") + " × " + Text(g, "CurrentVerticalResolution") + ", " + Text(g, "CurrentRefreshRate") + " Hz" });
        }
        l.Add(new[] { "\uECA5", "Windows", system + ", build " + build });
        var bios = Ask(cim, "Win32_BIOS", "SMBIOSBIOSVersion", "ReleaseDate").FirstOrDefault();
        if (bios != null) { string when = ""; try { when = ", " + ManagementDateTimeConverter.ToDateTime(bios["ReleaseDate"].ToString()).ToString("d MMM yyyy"); } catch { } l.Add(new[] { "\uE90F", "BIOS", Text(bios, "SMBIOSBIOSVersion") + when }); }
        string whole = ThisPc.Model("", "", "", Text(board, "Manufacturer"), Text(board, "Product")); if (ThisPc.Desktop && whole != "" && whole != model) l.Add(new[] { "\uE964", "Main board", whole });
        facts = l;
    }

    // Read again each time, because people can rename their device and their account in Windows while Broom is open.
    string names = "";
    static string Names() { string next, now = ThisPc.Name(out next); return string.Join("\t", now, next, Person(), Photo()); }
    public async void Renamed()
    {
        string page = shown; if (page != "Pc" && page != "Account") return; int mine = turn; string now = "";
        try { now = await Task.Run(() => Names()); } catch { return; } if (mine == turn && now != names) Show(page);
    }

    static string Called { get { return model == "" ? "This Device" : model; } } // some makers give no name at all

    async Task<bool> Facts()
    {
        int mine = turn; var wait = Note("Reading…"); box.Children.Add(wait);
        try { names = await Task.Run(() => { if (facts == null) ReadPc(); return Names(); }); } catch (Exception e) { if (mine == turn) say("Broom couldn't read everything. Windows said: " + e.Message); }
        if (mine != turn) return false; box.Children.Remove(wait); return facts != null;
    }

    void NameRow()
    {
        string next, now = ThisPc.Name(out next); Action open = delegate { try { Process.Start(new ProcessStartInfo("ms-settings:about") { UseShellExecute = true }); } catch { say("Windows didn't open it."); } };
        Row("\uE8AC", "Device name", now + (next == "" ? "" : "\n" + next + " after a restart"), Small("Rename", "Rename this device in Windows' settings", open));
    }

    async void Pc()
    {
        if (!await Facts()) return;
        Top(Round(ThisPc.Icon), Called, system, Small("Copy details", "Copy details", delegate {
            try { Clipboard.SetText(Called + "\r\n" + string.Join("\r\n", facts.Select(f => f[1] + ": " + f[2]))); say("Copied, without the serial number and the device name."); } catch { say("Windows didn't let Broom copy. Try again."); } }));
        NameRow();
        foreach (var f in facts) Row(f[0], f[1], f[2], null);
        TextBlock serial = null; serial = Row("\uE8EC", "Serial number", "Hidden", Small("Show", "Show the serial number", delegate {
            string s = Text(Ask(@"root\cimv2", "Win32_BIOS", "SerialNumber").FirstOrDefault(), "SerialNumber"); serial.Text = Regex.IsMatch(s, "^(System Serial Number|To be filled.*|Default string|0*)$", RegexOptions.IgnoreCase) ? "Not given by the maker" : s; }));
        Head("More in Windows"); Link("\uE946", "Windows' own page about this device", "", "ms-settings:about"); Link("\uE895", "Windows Update", "", "ms-settings:windowsupdate");
    }

    // ---- Notices

    // The small dot on the bell.
    public void Bell() { Get<FrameworkElement>("BellDot").Visibility = Notices.Unread() > 0 ? Visibility.Visible : Visibility.Collapsed; }

    void List()
    {
        var all = Notices.Read(); bool daily = Prefs.Get("daily", "off") == "on";
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; buttons.Children.Add(Small("Look now", "Look now", AskLook)); buttons.Children.Add(Small("Settings", "Notification settings", delegate { go("Settings"); }));
        Top(Round("\uEA8F"), all.Count == 0 ? "Nothing new" : "What Broom noticed", daily ? "Looks once a day" : "Daily look is off", buttons);
        foreach (var n in all)
        {
            var x = n; string symbol = n.Page == "Storage" ? "\uEDA2" : n.Page == "Start" ? "\uE7E8" : n.Page == "Safety" ? "\uEA18" : "\uE71D";
            Row(symbol, n.Title, n.Text + "\n" + n.When.ToString("d MMM yyyy, HH:mm"), Small("Open", "Open: " + n.Title, delegate { go(x.Page); }), true);
        }
        Notices.MarkRead(); Bell();
    }

    void AskLook()
    {
        ask("Look for news now?", "Broom compares with last time:\n•  new apps, and which company made them\n•  new apps that start with Windows\n•  free space and temporary files\n\nIt only looks. Nothing is changed, and nothing leaves the device.", "Look now", async delegate {
            say("Looking…"); int n = 0; string bad = "";
            try { n = (await Task.Run(() => Notices.Look())).Count; } catch (Exception e) { bad = e.Message; }
            if (shown == "Notices") Show("Notices"); else Bell();
            say(bad != "" ? "Broom couldn't look. Windows said: " + bad : n == 0 ? "Nothing new since last time." : n == 1 ? "One new thing." : n + " new things.");
        });
    }

    // ---- Account

    // The name and picture of the Windows account, as they are now.
    static string Person()
    {
#if TEST
        return "Test user"; // pictures of the test copy show nobody's name or photo
#else
        try { string full = Text(Ask(@"root\cimv2", "Win32_UserAccount WHERE SID='" + WindowsIdentity.GetCurrent().User.Value + "'", "FullName").FirstOrDefault(), "FullName"); if (full != "") return full; } catch { }
        return Environment.UserName;
#endif
    }

    static string Photo()
    {
#if !TEST
        try
        {
            using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\AccountPicture\Users\" + WindowsIdentity.GetCurrent().User.Value))
            { string file = k == null ? "" : (k.GetValue("Image192") ?? k.GetValue("Image96") ?? "").ToString(); if (file != "" && File.Exists(file)) return file; }
        }
        catch { }
#endif
        return "";
    }

    async void Account()
    {
        if (!await Facts()) return;
        var me = WindowsIdentity.GetCurrent(); string[] now = names.Split('\t'); string name = now[2], file = now[3]; UIElement picture = null;
        bool online = false, admin = me.Claims.Any(c => c.Value == "S-1-5-32-544");
        try { using (var k = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\IdentityCRL\UserExtendedProperties")) online = k != null && k.SubKeyCount > 0; } catch { }
        try
        {
            if (file != "")
            {
                var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(file); b.EndInit();
                picture = new System.Windows.Shapes.Ellipse { Width = 64, Height = 64, Fill = new ImageBrush(b) { Stretch = Stretch.UniformToFill } };
            }
        }
        catch { }
        Top(picture ?? Round("\uE77B"), name, online ? "Signed in to Windows with a Microsoft account" : "A local account, only on this device", null);
        Row("\uE7EF", admin ? "Administrator" : "Standard user", admin ? "Can change the whole device" : "Big changes need an administrator's password", null);
        Row("\uE72E", "Broom has no account of its own", "Nothing to sign in to", null);
        Head("Your device"); NameRow(); Row(ThisPc.Icon, "Model", model == "" ? "Its maker gave it no name" : model, Small("See all", "See all details of this device", delegate { go("Pc"); }));
        foreach (var f in facts.Where(x => x[1] == "Windows" || x[1] == "Processor" || x[1] == "RAM" || x[1] == "Graphics" || x[1] == "Storage")) Row(f[0], f[1], f[2], null);
        Head("Change it in Windows");
        Link("\uE77B", "Your info", "", "ms-settings:yourinfo"); Link("\uE8D7", "Sign-in options", "", "ms-settings:signinoptions"); Link("\uE715", "Email and accounts", "", "ms-settings:emailandaccounts"); Link("\uE716", "Other users", "", "ms-settings:otherusers");
    }

    // ---- Settings

    void Settings()
    {
        Head("Appearance"); StyleRow();
        Switch("LightSwitch", "\uE706", "Light mode", "", Colours.Light, c => look(c.IsChecked == true));
        Switch("MotionSwitch", "\uE7AD", "Animations", SystemParameters.ClientAreaAnimation ? "" : "Off in Windows, so Broom keeps still too", Motion.Wanted, c => { Motion.Wanted = c.IsChecked == true; Prefs.Set("motion", Motion.Wanted ? "on" : "off"); });
        Switch("BigSwitch", "\uE8E9", "Bigger text", "Buttons and pictures grow too", Bigger.On, c => { Bigger.Set(win, c.IsChecked == true); Prefs.Set("bigger", Bigger.On ? "on" : "off"); });
        Head("Notifications");
        Switch("TellSwitch", "\uE73E", "When a long task is done", "If another window is in front", Prefs.Get("tell", "on") == "on", c => { Prefs.Set("tell", c.IsChecked == true ? "on" : "off"); if (c.IsChecked == true && Notices.Silent) Quiet("Broom tells you when a long task is done."); });
        Switch("DailySwitch", "\uEA8F", "Look once a day", "New apps, full storage, temporary files", Prefs.Get("daily", "off") == "on", AskDaily);
        Link("\uE8BD", "Windows' notification settings", Notices.Silent ? "Off in Windows now, so nothing from Broom appears" : "If nothing appears, check here", "ms-settings:notifications");
        Head("Cleaning");
        Switch("WeeklySwitch", "\uE787", "Weekly reminder", "Offers to clean when you open Broom", HomeView.AutoOn(), c => home.SetWeekly(c.IsChecked == true)); Head("Safety"); WeeklySafety();
        Head("Broom itself");
        Link("\uE8B7", "Broom's own files", "Settings and history, as plain files", System.IO.Path.GetDirectoryName(Notes.PathOf("x")));
        Row("\uE777", newer == null ? "Check for updates" : "Broom " + newer.Name + " is ready", newer == null ? "You have Broom " + SelfUpdate.Name + ". Broom asks GitHub, which sees your internet address" : "You have Broom " + SelfUpdate.Name, newer == null ? Small(seeking ? "Checking…" : "Check now", "Check for a new Broom", delegate { CheckSelf(false); }) : Small("See what's new", "See what's new in Broom " + newer.Name, delegate { AskSelf(); }), true);
        Switch("SelfSwitch", "\uE916", "Check by itself", "Once a day, when you open Broom", Prefs.Get("selfcheck", "off") == "on", AskSelfDaily);
        Head("More");
        Row("\uE765", "Keyboard shortcuts", "Ctrl + F to search, F5 to refresh, Esc to go back", null);
        Row("\uE72E", "Your permission", "Given. See what Broom may read and change", Small("See", "See or take back your permission", delegate { ask("What you allowed", Welcome.What, "Take it back", delegate { Welcome.TakeBack(); win.Close(); }); }), true);
        Switch("OnceSwitch", "\uEA18", "One yes for administrator steps", "Windows asks at the first one, and it counts until you close Broom", Once.On, c => { bool on = c.IsChecked == true; Task.Run(() => Once.Set(on)); });
        if (Notices.Guarded) Link("\uE8B7", "Windows protects your folders", "Allow Broom there if files you pick don't move", "windowsdefender://threat");
        Row("\uE946", "About Broom", "", Small("Open", "About Broom", delegate { go("About"); }), true);
    }

    // ---- newer versions of Broom itself

    public Action<Release> Renew = delegate { }; Release newer; bool seeking;

    // Draws Settings again and stays where it was.
    void Redraw() { if (shown != "Settings") return; var s = Get<ScrollViewer>("More"); double at = s.VerticalOffset; Show(shown); s.UpdateLayout(); s.ScrollToVerticalOffset(at); }

    // Quiet: by itself, so it only speaks up when there is something.
    async void CheckSelf(bool quiet)
    {
        if (seeking) return; seeking = true; if (!quiet) { say("Asking GitHub…"); Redraw(); }
        string bad = ""; try { newer = await Task.Run(() => SelfUpdate.Check()); } catch (Exception e) { bad = e.Message; }
        seeking = false; Redraw();
        if (quiet) { if (bad == "") Prefs.Set("selfchecked", DateTime.Now.ToString("yyyy-MM-dd")); if (newer != null) Offer.Make("Broom " + newer.Name + " is ready.", "See what's new", AskSelf); return; }
        if (bad != "") say(bad); else if (newer == null) say("You have the newest Broom, version " + SelfUpdate.Name + "."); else { say(""); AskSelf(); }
    }

    public void CheckDaily() { if (Prefs.Get("selfcheck", "off") == "on" && Prefs.Get("selfchecked", "") != DateTime.Now.ToString("yyyy-MM-dd")) CheckSelf(true); }

    void AskSelf()
    {
        if (asking || installing != "" || working != "") { say("Broom is still busy. Try again when it's done."); return; }
        var r = newer; ask("Broom " + r.Name + " is here", (r.News == "" ? "" : "New in " + r.Name + ":\n" + r.News + "\n\n") + "Broom downloads " + (r.Bytes > 0 ? Folders.Text(r.Bytes) + " " : "") + "from GitHub, closes and opens again. Your settings and history stay. If the new version doesn't open, this one comes back.", "Update", delegate { Renew(r); });
    }

    void AskSelfDaily(CheckBox c)
    {
        if (c.IsChecked != true) { Prefs.Set("selfcheck", "off"); return; }
        Put(c, false); ask("Check for a new Broom by itself?", "Once a day, when you open Broom, it asks GitHub for the newest version. GitHub sees your internet address then, like any website you visit. The maker of Broom gets nothing.\n\nBroom only tells you. It installs nothing before you say yes.", "Turn on", delegate { Prefs.Set("selfcheck", "on"); Put(c, true); CheckDaily(); });
    }

    // Broom may not turn that switch on, so it says where it is.
    void Quiet(string done) { Offer.Make(done + " But notifications are off in Windows, so you won't see any.", "Allow in Windows", delegate { try { Process.Start(new ProcessStartInfo("ms-settings:notifications") { UseShellExecute = true }); } catch { say("Windows didn't open it."); } }); }

    void AskDaily(CheckBox c)
    {
        bool on = c.IsChecked == true; Put(c, !on); // the switch moves when it's really done
        Action set = async delegate { string bad = await Task.Run(() => Notices.SetDaily(on)); Put(c, Prefs.Get("daily", "off") == "on"); if (bad == "" && on && Notices.Silent) Quiet("Broom looks once a day, at about 19:00."); else say(bad != "" ? "Windows didn't allow it: " + bad : on ? "Broom looks once a day, at about 19:00." : "The daily look is off, and its task is gone."); };
        if (!on) { set(); return; }
        ask("Let Broom look once a day?", "Windows starts Broom at about 19:00, without a window, for a few seconds.\n\nIt looks for new apps, new startup apps, little free space and many temporary files. You get a notification only when there's something new.\n\nIt never cleans or changes anything, and nothing leaves the device.", "Turn on", set);
    }

    // ---- About

    void About()
    {
        var face = (UIElement)System.Windows.Markup.XamlReader.Parse(System.Windows.Markup.XamlWriter.Save(Get<Canvas>("Cat"))); face.RenderTransform = null; var cat = new Viewbox { Width = 72, Height = 72, Child = face };
        Version v = typeof(PagesView).Assembly.GetName().Version; Top(cat, "Broom " + v.Major + "." + v.Minor + (v.Build > 0 ? "." + v.Build : ""), "A small broom for your device", Small("Back", "Back to settings", delegate { Back(); }));
        var love = new StackPanel { Orientation = Orientation.Horizontal }; love.Children.Add(new TextBlock { Text = "Developed by Markus with love", FontSize = 16, FontWeight = FontWeights.SemiBold }); love.Children.Add(Colours.Paint(new TextBlock { Text = "\uEB52", FontFamily = (FontFamily)win.FindResource("Symbols"), FontSize = 16, Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }, "Accent"));
        box.Children.Add(new Border { Style = (Style)win.FindResource("Card"), Child = love });
        Head("What you can count on");
        Row("\uE8BD", "Broom always asks first", "", null);
        Row("\uE72E", "Broom sends nothing about you", "No ads, no tracking, no passwords read", null);
        Row("\uE74D", "Your own files go to the Recycle Bin", "Temporary files are deleted right away", null);
        Head("New in this version");
        Row("\uEB05", "Storage in one bar", "See what fills this device, and click a kind of file to look through it", null);
        Row("\uE768", "Startup in groups", "Apps that do the same thing have one switch, and Broom says what happens if you turn it off", null);
        Row("\uEA18", "Safety in cards", "What needs a look comes first, and one check looks at everything", null);
        Row("\uE76E", "The cat in House is alive", "It rests, sleeps, looks around, cleans and is happy, in every room", null);
        Row("\uE8FD", "House is easier to read", "One bright button, one search, and it names what needs a look", null);
        Row("\uE790", "Two styles", "Classic, or House with rooms and a cat that cleans. Choose in Settings", null);
        Row("\uEA18", "Safety overview", "One clear status on top of Safety, and what to do next", null);
        Row("\uE785", "Weak spots", "Old apps, missing updates and unsafe settings", null);
        Row("\uE701", "Wi-Fi check", "Warns you if the network is badly protected", null);
        Row("\uE72E", "Tracker help", "Opens the right privacy setting in each browser", null);
        Row("\uE8A5", "Scan one file", "Drop a download on Broom before you open it", null);
        Row("\uE787", "Weekly safety reminder", "Off until you turn it on under Safety", null);
        Row("\uEA86", "Browser extensions", "What each one can read and change", null);
        Row("\uE722", "Camera, microphone and screen", "Which apps may use them", null);
        Head("Thanks to"); Row("\uE8D2", "Quicksand, the font by Andrew Paglinawan", "Classic's layout is inspired by Microsoft PC Manager, not made by Microsoft", null); Row("\uE8D2", "Caprasimo, the font of the titles in House", "By the Caprasimo Project Authors. Both fonts have the SIL Open Font License 1.1", null);
    }
}
