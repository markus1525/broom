// Two things for Home and Storage: the search box on Home, and the exact list of files before a cleaning.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

public partial class HomeView
{
    // ---- search

    class Place { public string Symbol = "", Name = "", About = "", Words = ""; public Action Go; public ImageSource Icon; }
    readonly List<Place> places = new List<Place>(); // every tile adds itself here

    // Other words people may type for a tile.
    static readonly Dictionary<string, string> Also = new Dictionary<string, string> {
        { "Storage", "disk drive space full free ssd" }, { "Slow", "slow lag laggy freeze frozen stuck hang memory cpu performance" }, { "Fan", "hot temperature noise noisy cooler overheating" }, { "Battery", "battery charge power drain health sleep energy" },
        { "Junk", "temp cache clean cleanup delete junk trash crash reports" }, { "Use", "what uses disk space chart full" }, { "ToolDownloads", "installer zip old files clean" }, { "ToolDuplicatefiles", "twice double copies copy same" }, { "ToolScreenshots", "pictures images snip" },
        { "ToolSimilarphotos", "duplicate pictures images" }, { "ToolBigfiles", "large huge videos space" }, { "ToolEmptyfolders", "directories tidy" }, { "Browsers", "chrome edge brave cookies passwords history" }, { "Remove", "uninstall delete program software" },
        { "Makers", "who made company makers publisher virus safe trust signature" }, { "Updates", "upgrade version new latest outdated winget" }, { "Start", "starts with windows boot login autostart" }, { "Safety", "security secure protection firewall hacker malware antivirus defender smartscreen hosts proxy" }, { "Virus", "malware antivirus trojan clamav scanner infected security" }, { "One", "virus malware download check file defender clamav" }, { "Extensions", "addons plugins chrome edge brave firefox opera adblock permissions privacy" }, { "Weak", "old apps missing updates unsafe settings gaps vulnerable outdated security" }, { "Wifi", "wifi wireless network wpa wep hotspot router password security" }, { "Trackers", "tracking cookies ads privacy chrome edge brave firefox opera vivaldi" }, { "Uses", "webcam mic record listen spy screen capture permissions privacy" }, { "Ram", "ram processor memory cpu task manager close end background" }, { "RamWeek", "memory history log week" },
        { "Quiet", "power mode silent saver fan" }, { "Weekly", "schedule remind automatic clean" } };

    void SetUpFind()
    {
        Action<string, string, string, string, string> page = delegate(string symbol, string name, string about, string words, string tab) { places.Add(new Place { Symbol = symbol, Name = name, About = about, Words = words, Go = delegate { go(tab); } }); };
        page("\uE706", "Light or dark mode", "In Settings", "theme colour color night look appearance", "Settings"); page("\uE8E9", "Bigger text", "In Settings", "font size zoom large small read letters", "Settings"); page("\uE765", "Keyboard shortcuts", "In Settings", "keys hotkeys", "Settings"); page("\uE7AD", "Animations", "In Settings", "motion move smooth", "Settings"); page("\uEA8F", "Notification settings", "In Settings", "daily look alerts messages", "Settings"); page("\uE787", "Weekly safety reminder", "On the page Safety", "schedule remind security check", "Safety");
        if (!ThisPc.Desktop) page("\uE95E", "Battery health", "Month by month, on the Health page", "capacity cycles wear", "Health"); page("\uEA8F", "Notices", "What Broom noticed", "notifications news", "Notices"); page("\uE81C", "History", "Apps you removed", "restore undo back registry", "History"); page(ThisPc.Icon, "This Device", "Name, model, processor, RAM", "this pc computer laptop desktop bios rename specs serial number windows version screen graphics", "Pc");
        page("\uE77B", "Account", "Who is signed in", "user name password sign in", "Account"); page("\uE946", "About Broom", "Version and thanks", "markus help", "About");
        var box = Get<TextBox>("HomeSearch");
        box.TextChanged += delegate { Get<TextBlock>("HomeHint").Visibility = box.Text == "" ? Visibility.Visible : Visibility.Hidden; Get<Button>("HomeClear").Visibility = box.Text == "" ? Visibility.Collapsed : Visibility.Visible; Find(); };
        box.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key != Key.Enter) return; e.Handled = true; var first = Get<StackPanel>("HomeFound").Children.OfType<Button>().FirstOrDefault(); if (first != null) ((Action)first.Tag)(); };
        Get<Button>("HomeClear").Click += delegate { box.Clear(); box.Focus(); };
    }

    // Ctrl+F on Home. False when Home shows something else, such as a running check.
    public bool FocusFind() { if (Checking || open != "") return false; var box = Get<TextBox>("HomeSearch"); Get<ScrollViewer>("Home").ScrollToTop(); box.Focus(); box.SelectAll(); return true; }
    bool ClearFind() { var box = Get<TextBox>("HomeSearch"); if (box.Text == "") return false; box.Clear(); return true; }

    // 0: the name starts with it, 1: it's in the name, 2: in the other words, 3: no match. Every word that was typed has to fit.
    static int Fit(Place p, string[] typed)
    {
        const StringComparison any = StringComparison.CurrentCultureIgnoreCase; int worst = 0;
        foreach (string w in typed)
        {
            int f = p.Name.StartsWith(w, any) ? 0 : (" " + p.Name).IndexOf(" " + w, any) >= 0 ? 1 : (" " + p.About + " " + p.Words).IndexOf(" " + w, any) >= 0 ? 2 : 3;
            if (f == 3) return 3; worst = Math.Max(worst, f);
        }
        return worst;
    }

    void Find()
    {
        var typed = Get<TextBox>("HomeSearch").Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); var list = Get<StackPanel>("HomeFound"); list.Children.Clear(); bool on = typed.Length > 0;
        Get<StackPanel>("HomeBody").Visibility = on ? Visibility.Collapsed : Visibility.Visible; list.Visibility = on ? Visibility.Visible : Visibility.Collapsed; if (!on) return;
        Get<ScrollViewer>("Home").ScrollToTop();
        List<Place> tools, apps; Match(typed, out tools, out apps);
        if (tools.Count > 0) { list.Children.Add(Heading("In Broom", 4)); foreach (var p in tools) list.Children.Add(Result(p)); }
        if (apps.Count > 0) { list.Children.Add(Heading("Your apps", tools.Count > 0 ? 16 : 4)); foreach (var p in apps) list.Children.Add(Result(p)); }
        if (list.Children.Count == 0) list.Children.Add(Card(Words("Nothing found", "Try another word, such as slow, battery or clean", false)));
    }

    void Match(string[] typed, out List<Place> tools, out List<Place> apps)
    {
        tools = places.Select(p => new { p, f = Fit(p, typed) }).Where(x => x.f < 3).OrderBy(x => x.f).Take(8).Select(x => x.p).ToList(); // OrderBy keeps the order of the tiles
        apps = store().Select(a => new Place { Name = a.Name, About = a.SizeKb > 0 ? Folders.Text(a.SizeKb * 1024) : "Installed", Icon = a.Icon, Go = delegate { Get<TextBox>("Search").Text = a.Name; go("Mine"); } })
            .Select(p => new { p, f = Fit(p, typed) }).Where(x => x.f < 2).OrderBy(x => x.f).ThenBy(x => x.p.Name, StringComparer.CurrentCultureIgnoreCase).Take(6).Select(x => x.p).ToList();
    }

    Button Result(Place p)
    {
        var d = new DockPanel(); d.Children.Add(AppIcons.Tile(win, p.Icon, p.Name, p.Symbol, 34)); d.Children.Add(Words(p.Name, p.About, false));
        Action act = delegate { ClearFind(); p.Go(); };
        var b = new Button { Content = d, Tag = act, Style = (Style)win.FindResource("Tile"), MinHeight = 56, Margin = new Thickness(0, 0, 12, 8) }; AutomationProperties.SetName(b, p.Name); AutomationProperties.SetHelpText(b, p.About); b.Click += delegate { act(); }; return b;
    }

    public List<AppItem> Known() { return store(); }
    public void UpdatesFound(int n) { lines["Updates"].Text = n == 0 ? "All up to date" : n == 1 ? "1 to update" : n + " to update"; }

    void RamWeek() { go("Health"); health.ToWeek = true; }

    // ---- the files that a cleaning would remove

    Junk listed; readonly HashSet<string> chosen = new HashSet<string>(); // chosen: what the user ticked, so it's still ticked after a look at the files

    static string Files(int n) { return n.ToString("N0") + (n == 1 ? " file" : " files"); }

    Button SeeFiles(Junk j)
    {
        var b = new Button { Content = j.Bin ? "Open" : "See files", Style = (Style)win.FindResource("Small"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) }; AutomationProperties.SetName(b, b.Content + ": " + j.Name); DockPanel.SetDock(b, Dock.Right);
        b.Click += delegate { if (j.Bin) Open("shell:RecycleBinFolder"); else ShowFiles(j); }; return b;
    }

    void ShowFiles(Junk j)
    {
        if (busy) return;
        clean = "Tool"; tool = null; listed = j; pageNumber++; found = new List<Choice>(); picks.Clear(); Bar(here); Get<ScrollViewer>("Storage").ScrollToTop(); rows.Children.Clear();
        pageTitle.Text = j.Name; pageNote.Text = Files(j.Files.Count) + ", " + Folders.Text(j.Bytes) + ". Only these go when you clean. Files in use stay."; var back = Get<Button>("PageBack"); back.Visibility = Visibility.Visible; back.Focus();
        const int most = 100; var head = new DockPanel { Margin = new Thickness(0, 4, 12, 8) };
        var full = new Button { Content = "Open full list", Style = (Style)win.FindResource("Small"), VerticalAlignment = VerticalAlignment.Center }; full.Click += delegate { FullList(new List<Junk> { j }); }; DockPanel.SetDock(full, Dock.Right); head.Children.Add(full);
        var name = Heading(j.Files.Count > most ? "The " + most + " biggest" : "Biggest first", 0); name.VerticalAlignment = VerticalAlignment.Center; name.Margin = new Thickness(0); head.Children.Add(name); rows.Children.Add(head);
        var lines = new StackPanel();
        foreach (var f in j.Files.OrderByDescending(x => x.Bytes).Take(most))
        {
            var d = new DockPanel { Margin = new Thickness(0, 5, 0, 5) }; var size = new TextBlock { Text = Folders.Text(f.Bytes), FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) }; DockPanel.SetDock(size, Dock.Right); d.Children.Add(size);
            var words = new StackPanel(); words.Children.Add(new TextBlock { Text = Path.GetFileName(f.Path), FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = f.Path });
            words.Children.Add(Colours.Paint(new TextBlock { Text = f.When.ToString("d MMM yyyy") + "  ·  " + Personal.Short(Path.GetDirectoryName(f.Path)), FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis }, "Soft")); d.Children.Add(words); lines.Children.Add(d);
        }
        rows.Children.Add(Card(lines)); if (j.Files.Count > most) rows.Children.Add(More("And " + Files(j.Files.Count - most) + " more. Open full list shows every one."));
    }

    // Every file with its size, in Notepad.
    void FullList(List<Junk> items)
    {
        var l = new List<string>(); foreach (var j in items) { l.Add(j.Name + ": " + (j.Bin ? "everything in it" : Files(j.Files.Count)) + ", " + Folders.Text(j.Bytes)); l.AddRange(j.Files.OrderByDescending(f => f.Bytes).Select(f => Folders.Text(f.Bytes).PadLeft(9) + "  " + f.Path)); l.Add(""); }
        if (!Notes.Write("cleaning-list.txt", l, false)) { say("Broom couldn't write the list."); return; }
        try { Process.Start(new ProcessStartInfo("notepad.exe", "\"" + Notes.PathOf("cleaning-list.txt") + "\"")); } catch { say("Notepad didn't open."); }
    }

    // In the notice before a cleaning, under its text.
    void FilesInNotice(List<Junk> picked)
    {
        var files = picked.SelectMany(j => j.Files).ToList(); if (files.Count == 0) return; var box = Get<StackPanel>("Left");
        box.Children.Add(new TextBlock { Text = "The biggest of " + Files(files.Count), FontWeight = FontWeights.SemiBold, FontSize = 14, Margin = new Thickness(0, 0, 0, 4) });
        foreach (var f in files.OrderByDescending(x => x.Bytes).Take(5))
        {
            var d = new DockPanel { Margin = new Thickness(0, 1, 0, 1) }; var size = Colours.Paint(new TextBlock { Text = Folders.Text(f.Bytes), FontSize = 12, Margin = new Thickness(12, 0, 0, 0) }, "Soft"); DockPanel.SetDock(size, Dock.Right); d.Children.Add(size);
            d.Children.Add(Colours.Paint(new TextBlock { Text = Path.GetFileName(f.Path), FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = f.Path }, "Soft")); box.Children.Add(d);
        }
        var b = new Button { Content = "Open full list", Style = (Style)win.FindResource("Small"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 10, 0, 0) }; b.Click += delegate { FullList(picked); }; box.Children.Add(b);
    }
}
