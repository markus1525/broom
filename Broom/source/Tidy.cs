// The "choose files" pages of Home: Downloads, copies, screenshots, similar photos, big files and empty folders, and the storage picture.
// Every page starts with a notice, but for a colour of the bar that was just added up. Nothing is ticked beforehand, and what the user ticks goes to the Recycle Bin.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

public partial class HomeView
{
    class Tool
    {
        public string Symbol = "", Title = "", Short = "", Note = "", Head = "", Body = "", Page = "", Tip = "", None = "Broom found nothing here.";
        public bool Sizes;          // the user can choose how big
        public bool Pictures, Sets; // Sets: each group is one set of copies, and one of each stays
        public int Most = 60;       // rows for each group, or groups when they are sets
        public Func<Action<double>, List<Choice>> Go;
    }

    const string OnlyLooks = "\n\nNothing is changed, and nothing leaves the device. You choose afterwards.";
    // Big files: the sizes to choose from, and the one chosen now. Only what is shown changes, so Broom doesn't look again.
    static readonly long[] Steps = { 100L << 20, 1L << 30, 10L << 30 }; static readonly string[] StepNames = { "100 MB", "1 GB", "10 GB" }; int step;
    bool Fits(Choice c) { return !tool.Sizes || c.Bytes >= Steps[step]; }

    void SizeRow()
    {
        var line = new WrapPanel { Margin = new Thickness(0, 4, 12, 0) };
        for (int i = 0; i < Steps.Length; i++)
        {
            int at = i; var b = new RadioButton { Content = "Over " + StepNames[i], GroupName = "Sizes" + pageNumber, IsChecked = i == step, Style = (Style)win.FindResource("Chip") };
            b.Checked += delegate { if (busy) return; step = at; ShowFound(); ((WrapPanel)rows.Children[0]).Children[at].Focus(); }; line.Children.Add(b);
        }
        rows.Children.Add(line);
    }

    Tool tool; List<Choice> found = new List<Choice>(); readonly List<CheckBox> picks = new List<CheckBox>();
    volatile bool stop; bool looking, here; int pageNumber, more = 1;

    static List<Tool> Tools()
    {
        string own = "Documents, Downloads, Desktop, Pictures, Music and Videos"; var l = new List<Tool>();
        l.Add(new Tool { Symbol = "\uE896", Title = "Downloads", Short = "Old and forgotten files", Note = "Old installers, zip files that are already unpacked, and files you forgot.", Head = "Look through Downloads?",
            Body = "Broom looks at names, sizes and dates in Downloads, and at the list of files inside each zip." + OnlyLooks,
            Page = "Your Downloads", None = "Downloads is empty.", Tip = "Tick what you don't need.", Go = t => Personal.Downloads(Personal.DownloadFolder(), t) });
        l.Add(new Tool { Symbol = "\uE8C8", Title = "Duplicate files", Short = "One always stays", Note = "Finds exact copies, even when their names are different.", Head = "Look for copies?",
            Body = "Broom goes through " + own + ", and reads files to compare them.\n\nThis can take a few minutes. You can stop at any time." + OnlyLooks,
            Page = "Duplicate files", None = "Broom found no copies.", Tip = "One of each always stays.", Sets = true, Go = t => Personal.Copies(Personal.OwnFolders(), Personal.DownloadFolder(), t) });
        l.Add(new Tool { Symbol = "\uE722", Title = "Screenshots", Short = "Oldest first", Note = "Shows them as small pictures, oldest first.", Head = "Show your screenshots?",
            Body = "Broom looks for screenshots in " + own + ", and shows them as small pictures. Others who see the screen see them too." + OnlyLooks,
            Page = "Your screenshots", None = "Broom found no screenshots.", Tip = "Tick the ones you don't need.", Pictures = true, Most = 90, Go = t => Personal.Shots(Personal.OwnFolders(), t) });
        l.Add(new Tool { Symbol = "\uE91B", Title = "Similar photos", Short = "Almost the same", Note = "Photos that look almost the same, such as five of one pose.", Head = "Look for similar photos?",
            Body = "Broom opens the photos in " + own + ", and shows the ones that look alike. Others who see the screen see them too.\n\nThis can take a few minutes. You can stop at any time." + OnlyLooks,
            Page = "Similar photos", None = "Broom found no similar photos.", Tip = "Look closely, Broom can be wrong. One always stays.", Pictures = true, Sets = true, Most = 30, Go = t => Personal.Similar(Personal.OwnFolders(), t) });
        l.Add(new Tool { Symbol = "\uE8A5", Title = "Big files", Short = "You choose the size", Note = "Files over 100 MB, 1 GB or 10 GB, the biggest first.", Head = "Look for big files?",
            Body = "Broom goes through " + own + ", at names, sizes and dates only.\n\nIt looks once for everything over 100 MB. Then you can switch to over 1 GB or 10 GB right away." + OnlyLooks,
            Page = "Your big files", Sizes = true, None = "You have no files over 100 MB there.", Tip = "Tick what you don't need.", Go = t => Personal.Big(Personal.OwnFolders(), Steps[0], t) });
        l.Add(new Tool { Symbol = "\uE8B7", Title = "Empty folders", Short = "Just tidying", Note = "Tidies up, but frees almost no space.", Head = "Look for empty folders?",
            Body = "Broom looks for folders with nothing in them in " + own + "." + OnlyLooks,
            Page = "Empty folders", None = "Broom found no empty folders.", Tip = "Not sure? Leave it. Some apps need theirs.", Go = t => Personal.Hollows(Personal.OwnFolders(), t) });
        return l;
    }

    void SetUpPicks()
    {
        Get<Button>("PickMove").Click += delegate { AskMove(); };
        Get<Button>("PickExtra").Click += delegate { // everything but the first of each set, which is the one worth keeping, and nothing from a project or an app
            foreach (var g in picks.GroupBy(b => ((Choice)b.Tag).Keep)) { var l = g.Where(b => !((Choice)b.Tag).Needed).ToList(); if (l.Count == 0) continue; l[0].IsChecked = false; foreach (var b in l.Skip(1)) b.IsChecked = true; }
        };
    }

    // The bar with the move button. It stays in view while the list scrolls, but only on these pages.
    public void Bar(bool onHome)
    {
        here = onHome; bool on = here && clean == "Tool" && !busy && found.Any(Fits);
        Get<DockPanel>("PickBar").Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        Get<Button>("PickExtra").Visibility = on && tool.Sets && !tool.Pictures ? Visibility.Visible : Visibility.Collapsed;
    }

    TextBlock Heading(string text, double top) { return new TextBlock { Text = text, Style = (Style)win.FindResource("CardTitle"), Margin = new Thickness(0, top, 12, 8), TextWrapping = TextWrapping.Wrap }; }

    // Runs a look away from the window's own thread. Back turns into Stop meanwhile. Null when it was stopped or didn't work.
    async Task<T> Looking<T>(string heading, Func<Action<double>, T> work) where T : class
    {
        clean = "Tool"; listed = null; found = new List<Choice>(); picks.Clear(); pageNumber++; Bar(here); go("Storage"); Get<ScrollViewer>("Storage").ScrollToTop(); rows.Children.Clear(); pageTitle.Text = heading; say("");
        var back = Get<Button>("PageBack"); stop = false; looking = true; Personal.Closed = 0; back.Content = "Stop"; back.Visibility = Visibility.Visible; back.Focus(); T got = null; string failed = ""; var began = DateTime.Now;
        var tell = Working("Looking…"); Action<double> check = delegate(double x) { if (stop) throw new OperationCanceledException(); tell(x); };
#if TEST
        if (File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "slow.txt"))) { var fast = work; work = c => { for (int i = 0; i < 100; i++) { c(i); System.Threading.Thread.Sleep(80); } return fast(c); }; } // a look that takes a while
#endif
        try { got = await Task.Run(() => work(check)); } catch (OperationCanceledException) { } catch (Exception e) { failed = e.Message; }
        looking = false; back.Content = "Back"; back.IsEnabled = true; Finished();
        if (got != null) { if (Get<RadioButton>("TabStorage").IsChecked != true) say("“" + heading + "” is ready on the Storage page."); Told(heading, "Done. You can choose what goes.", "Storage", began); return got; }
        if (failed != "") pageNote.Text = "Broom couldn't look. Windows said: " + failed; else { Storage(); say("Stopped. Nothing was changed."); }
        return null;
    }

    async void Run(Tool t)
    {
        if (busy) return;
        tool = t; step = 0; more = 1; var got = await Looking(t.Page, c => Personal.Mark(t.Go(c), Personal.OwnFolders()));
        if (got != null) { found = got; if (t.Symbol != "") boxes[t.Title] = got; /* a colour of the bar is no box of House */ ShowFound(); }
    }

    static string Count(int n, string one, string many) { return n + " " + (n == 1 ? one : many); }

    void ShowFound()
    {
        rows.Children.Clear(); picks.Clear(); int page = ++pageNumber, most; var pictures = new List<KeyValuePair<Image, string>>(); var t = tool; most = t.Most * more;
        pageNote.Text = (found.Count == 0 ? t.None : t.Tip + " Ticked files go to the Recycle Bin.") + Personal.ClosedNote;
        if (t.Sizes && found.Count > 0) { SizeRow(); if (!found.Any(Fits)) pageNote.Text = "You have no files over " + StepNames[step] + " there. Choose a smaller size." + Personal.ClosedNote; }
        var groups = found.Where(Fits).GroupBy(c => c.Group).ToList();
        foreach (var g in t.Sets ? groups.Take(most) : groups)
        {
            var all = g.ToList(); var shown = t.Sets ? all : all.Take(most).ToList(); var mine = new List<CheckBox>(); long sum = all.Sum(c => c.Bytes);
            string name = !t.Sets ? g.Key : t.Pictures ? Count(all.Count, "photo", "photos") + " that look alike" : all[0].Name;
            string about = t.Sets && !t.Pictures ? all.Count + " copies, " + Folders.Text(all[0].Bytes) + " each" : (t.Sets ? "" : Count(all.Count, "item", "items")) + (sum == 0 ? "" : (t.Sets ? "" : ", ") + Folders.Text(sum));
            var head = new DockPanel { Margin = new Thickness(0, rows.Children.Count == 0 ? 4 : 18, 12, 8) };
            if (!t.Sets && shown.Count(c => !c.Needed) > 1)
            {
                var every = new Button { Content = "Tick all", Style = (Style)win.FindResource("Small"), VerticalAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(every, "Tick all: " + name);
                every.Click += delegate { var those = mine.Where(b => b.IsEnabled && !((Choice)b.Tag).Needed).ToList(); bool on = those.Any(b => b.IsChecked != true); foreach (var b in those) b.IsChecked = on; };
                DockPanel.SetDock(every, Dock.Right); head.Children.Add(every);
            }
            var words = new StackPanel(); var title = Heading(name, 0); title.Margin = new Thickness(0); words.Children.Add(title);
            words.Children.Add(new TextBlock { Text = about, Style = (Style)win.FindResource("Note") }); head.Children.Add(words); rows.Children.Add(head);
            if (t.Pictures)
            {
                var wrap = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
                foreach (var c in shown) wrap.Children.Add(Picture(c, mine, pictures));
                rows.Children.Add(wrap);
            }
            else foreach (var c in shown) rows.Children.Add(FileRow(c, t.Sets, mine));
            picks.AddRange(mine);
            if (shown.Count < all.Count) rows.Children.Add(ShowMore(all.Count - shown.Count, name));
        }
        if (t.Sets && groups.Count > most) rows.Children.Add(ShowMore(groups.Count - most, "groups"));
        Bar(here); Counted(); LoadPictures(page, pictures); Changed();
    }

    // The next part of a long list. What was ticked stays ticked, and the keyboard goes to the first new one.
    Button ShowMore(int left, string of)
    {
        var b = new Button { Content = "Show more (" + left + " left)", Style = (Style)win.FindResource("Small"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0) }; AutomationProperties.SetName(b, b.Content + ": " + of);
        b.Click += delegate {
            if (busy) return; var had = picks.ToDictionary(p => (Choice)p.Tag, p => p.IsChecked == true); var pane = Get<ScrollViewer>("Storage"); double at = pane.VerticalOffset;
            more *= 3; ShowFound(); foreach (var p in picks) { bool on; if (had.TryGetValue((Choice)p.Tag, out on) && on) p.IsChecked = true; }
            pane.UpdateLayout(); pane.ScrollToVerticalOffset(at); var next = picks.FirstOrDefault(p => !had.ContainsKey((Choice)p.Tag)); if (next != null) next.Focus();
        };
        return b;
    }

    TextBlock More(string text) { return new TextBlock { Text = text, Style = (Style)win.FindResource("Note"), Margin = new Thickness(0, 12, 12, 0) }; }

    CheckBox Box(Choice c, object inside, List<CheckBox> mine)
    {
        var b = new CheckBox { Tag = c, Content = inside }; AutomationProperties.SetName(b, c.Name + (c.Bytes > 0 ? ", " + Folders.Text(c.Bytes) : "") + ", " + Personal.Short(Path.GetDirectoryName(c.Path)));
        b.Checked += delegate { Counted(); }; b.Unchecked += delegate { Counted(); }; mine.Add(b); return b;
    }

    Button ShowButton(Choice c)
    {
        var b = new Button { Content = "Show", ToolTip = "Show it in its folder", Style = (Style)win.FindResource("Small"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        AutomationProperties.SetName(b, "Show " + c.Name + " in its folder");
        b.Click += delegate { try { Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "/select,\"" + c.Path + "\"")); } catch { say("Windows didn't open the folder."); } };
        DockPanel.SetDock(b, Dock.Right); return b;
    }

    UIElement FileRow(Choice c, bool copy, List<CheckBox> mine)
    {
        var inside = new DockPanel(); inside.Children.Add(AppIcons.Tile(win, null, c.Name, c.Folder ? "\uE8B7" : "\uE8A5", 34));
        inside.Children.Add(Words(copy ? Personal.Short(Path.GetDirectoryName(c.Path)) : c.Name + (c.Bytes > 0 ? ", " + Folders.Text(c.Bytes) : ""), c.Note, false));
        var d = new DockPanel(); d.Children.Add(ShowButton(c)); d.Children.Add(Box(c, inside, mine)); return Card(d);
    }

    UIElement Picture(Choice c, List<CheckBox> mine, List<KeyValuePair<Image, string>> pictures)
    {
        var image = new Image { Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality); pictures.Add(new KeyValuePair<Image, string>(image, c.Path));
        var box = Box(c, image, mine); box.Style = (Style)win.FindResource("Pick"); box.Height = 132;
        var under = new DockPanel { Margin = new Thickness(2, 6, 0, 0) }; var show = ShowButton(c); show.Padding = new Thickness(10, 4, 10, 4); show.FontSize = 14; under.Children.Add(show);
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        words.Children.Add(new TextBlock { Text = c.Name, ToolTip = Personal.Short(c.Path), FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis });
        words.Children.Add(Colours.Paint(new TextBlock { Text = c.Note + ", " + Folders.Text(c.Bytes), FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis }, "Soft")); under.Children.Add(words);
        var all = new StackPanel { Width = 206, Margin = new Thickness(0, 0, 16, 18) }; all.Children.Add(box); all.Children.Add(under); return all;
    }

    // One after the other, so the page is there at once and the pictures fill in. Leaving the page ends it.
    async void LoadPictures(int page, List<KeyValuePair<Image, string>> pictures)
    {
        foreach (var p in pictures)
        {
            string file = p.Value; var small = await Task.Run(() => Personal.Thumb(file));
            if (page != pageNumber) return;
            p.Key.Source = small;
        }
    }

    // After every tick: how much is chosen, and the last one of a set can't be ticked.
    void Counted()
    {
        var ticked = new HashSet<Choice>(picks.Where(b => b.IsChecked == true).Select(b => (Choice)b.Tag));
        var left = found.Where(c => c.Keep != "" && !ticked.Contains(c)).GroupBy(c => c.Keep).ToDictionary(g => g.Key, g => g.Count());
        foreach (var b in picks)
        {
            var c = (Choice)b.Tag; if (c.Keep == "") continue;
            bool stays = !ticked.Contains(c) && left[c.Keep] == 1;
            b.IsEnabled = !stays; b.ToolTip = stays ? "This one stays" : null; b.Opacity = stays ? 0.6 : 1; ToolTipService.SetShowOnDisabled(b, true);
        }
        long sum = ticked.Sum(c => c.Bytes);
        Get<Button>("PickMove").IsEnabled = ticked.Count > 0;
        Get<TextBlock>("PickSum").Text = ticked.Count == 0 ? "Nothing is ticked." : ticked.Count + " ticked" + (sum > 0 ? ", " + Folders.Text(sum) : "") + ".";
    }

    static string Kind(List<Choice> l) { return l.All(c => c.Folder) ? Count(l.Count, "folder", "folders") : l.Any(c => c.Folder) ? Count(l.Count, "item", "items") : Count(l.Count, "file", "files"); }

    void AskMove()
    {
        var picked = picks.Where(b => b.IsChecked == true).Select(b => (Choice)b.Tag).ToList(); if (picked.Count == 0 || busy) return;
        string cloud = Environment.GetEnvironmentVariable("OneDrive") ?? "";
        bool synced = cloud == "" || picked.Any(c => c.Path.StartsWith(cloud + "\\", StringComparison.OrdinalIgnoreCase));
        string what = string.Join("\n", picked.Take(6).Select(c => "•  " + c.Name + (c.Bytes > 0 ? " (" + Folders.Text(c.Bytes) + ")" : ""))) + (picked.Count > 6 ? "\n•  and " + (picked.Count - 6) + " more" : "")
            + (picked.Any(c => c.Folder && !c.Empty) ? "\n\nA folder goes with everything in it." : "") + (synced ? "\n\nFiles in OneDrive also disappear from OneDrive and your other devices." : "");
        ask("Move " + Kind(picked) + " to the Recycle Bin?", what + "\n\nYou can restore " + (picked.Count == 1 ? "it" : "them") + " until you empty the bin. That also frees the space.", "Move to Recycle Bin", delegate { Move(picked); });
    }

    // What's still on the disk. A set with only one left isn't a set any more: there's nothing to compare it with.
    static List<Choice> Still(List<Choice> all, bool sets)
    {
        var l = all.Where(c => c.Folder ? Directory.Exists(c.Path) : File.Exists(c.Path)).ToList(); var alone = new HashSet<string>(l.Where(c => c.Keep != "").GroupBy(c => c.Keep).Where(g => g.Count() == 1).Select(g => g.Key));
        if (sets) l.RemoveAll(c => alone.Contains(c.Keep)); else foreach (var c in l) if (alone.Contains(c.Keep)) c.Keep = "";
        return l;
    }

    async void Move(List<Choice> picked)
    {
        if (busy) return;
        var all = found; var tell = Working("Moving to the Recycle Bin…"); Bar(here); List<Choice> ready = new List<Choice>(); int ok = 0; string failed = "";
        try
        {
            ready = await Task.Run(() => Personal.Ready(all, picked));
            ok = (await Bin.Move(ready.Select(c => c.Path).ToList(), new System.Windows.Interop.WindowInteropHelper(win).Handle, null, tell)).Count;
        }
        catch (Exception e) { failed = " Windows said: " + e.Message; }
        Finished();
        int changed = picked.Count - ready.Count; var gone = ready.Where(c => !(c.Folder ? Directory.Exists(c.Path) : File.Exists(c.Path))).ToList(); if (gone.Count > 0) Slices = Personal.Less(Slices, gone, Path.GetPathRoot(Environment.SystemDirectory));
        found = Still(all, tool.Sets); if (tool.Symbol != "") boxes[tool.Title] = found; foreach (var t in Tools()) if (boxes.ContainsKey(t.Title) && t.Title != tool.Title) boxes[t.Title] = Still(boxes[t.Title], t.Sets); // the same file can be in more than one box
        if (last != null) { last.Junk.RemoveAll(j => j.Bin); last.Junk.AddRange(Cleaner.RecycleBin()); }
        ShowFound(); // also says what is left
        Action<string> tellEnd = delegate(string t) { if (ok < picked.Count && Notices.Guarded) Offer.Make(t + " Windows protects your folders.", "Allow Broom", delegate { Open("windowsdefender://threat"); }); else if (ok > 0) Offer.Make(t, "Open Recycle Bin", delegate { Open("shell:RecycleBinFolder"); }); else say(t); };
        int stuck = ready.Count - ok; tellEnd((ok == picked.Count ? "Moved to the Recycle Bin." : ok == 0 ? "Nothing was moved." : ok + " of " + picked.Count + (ok == 1 ? " was" : " were") + " moved.") + (stuck > 0 ? " " + Count(stuck, "item is", "items are") + " in use, or Windows had no permission to move " + (stuck == 1 ? "it." : "them.") : "") + (changed > 0 ? " " + Count(changed, "item", "items") + " changed since Broom looked and stayed." : "") + failed);
    }

    // ---- the storage picture

    async void ShowUse()
    {
        if (busy) return;
        tool = null; var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)); long total = d.TotalSize, free = d.AvailableFreeSpace; var apps = store();
        var got = await Looking("Storage use", t => Personal.Use(Personal.OwnFolders(), apps, Probe.RecycleBinBytes(), total - free, d.Name, t));
        if (got == null) return;
        pageNote.Text = Folders.Text(total - free) + " of " + Folders.Text(total) + " is used, and " + Folders.Text(free) + " is free." + Personal.ClosedNote;
        got.Add(new Slice { Name = "Free", Colour = "Track", Bytes = free }); Slices = got; if (!House.On) { shutNote = Personal.ClosedNote; Storage(); useLook.Focus(); return; } Changed();
        var bar = new Grid { Height = 28, Margin = new Thickness(0, 8, 12, 14) }; AutomationProperties.SetName(bar, "Storage: " + string.Join(", ", got.Select(s => s.Name + " " + Folders.Text(s.Bytes))));
        foreach (var s in got.Where(x => x.Bytes > 0))
        {
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(s.Bytes, GridUnitType.Star), MinWidth = 5 });
            var part = new Border { CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 0, 2, 0), ToolTip = s.Name + ", " + Folders.Text(s.Bytes) }; part.SetResourceReference(Border.BackgroundProperty, s.Colour);
            Grid.SetColumn(part, bar.ColumnDefinitions.Count - 1); bar.Children.Add(part);
        }
        rows.Children.Add(bar);
        foreach (var s in got)
        {
            var line = new DockPanel(); var dot = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center }; dot.SetResourceReference(Border.BackgroundProperty, s.Colour); line.Children.Add(dot);
            double part = 100.0 * s.Bytes / total;
            var size = new TextBlock { Text = (s.Bytes == 0 ? "0" : Folders.Text(s.Bytes)) + "\n" + (part > 0 && part < 1 ? "under 1" : part.ToString("0")) + "%", TextAlignment = TextAlignment.Right, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) }; DockPanel.SetDock(size, Dock.Right); line.Children.Add(size);
            if (s.Name == "Apps") { var b = new Button { Content = "See apps", Style = (Style)win.FindResource("Small"), VerticalAlignment = VerticalAlignment.Center }; b.Click += delegate { biggest(); }; DockPanel.SetDock(b, Dock.Right); line.Children.Add(b); }
            line.Children.Add(Words(s.Name, s.Note, false)); rows.Children.Add(Card(line));
        }
    }
}
