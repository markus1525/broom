// The question before anything else: may Broom read this device? Without a yes Broom reads nothing, and closes.
// The answer is one line in "prefs.txt" next to Broom, so it can be taken back, and it goes when the folder goes.
using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

public static class Welcome
{
    public static bool Agreed { get { return Prefs.Get("agreed", "") == "yes"; } }
    public static void TakeBack() { Prefs.Set("agreed", "no"); }

    public const string What =
        "Broom reads:\n" +
        "•  this device: its name, maker, model and parts, such as the processor, RAM, graphics, drives and battery\n" +
        "•  your apps, their companies, what is running and what starts with Windows\n" +
        "•  the names, sizes and dates of files. It looks inside files only to find copies and similar photos, when you ask\n" +
        "•  your Windows account name and picture, for the Account page\n\n" +
        "Broom changes these only after you choose it:\n" +
        "•  apps: remove or update them, and remove what they leave behind\n" +
        "•  files: delete temporary ones, and move the ones you pick to the Recycle Bin\n" +
        "•  startup apps, quiet mode and reminders: turn them on or off\n\n" +
        "Everything stays on this device. Nothing is sent to the maker of Broom or anyone else. Broom itself uses the internet only for App updates and to check for a new Broom, when you press the button. It can also check once a day, if you turn that on. GitHub then sees your internet address, like any website.\n\n" +
        "Windows permissions Broom may need later:\n" +
        "•  administrator: to remove or update some apps, clear what they leave behind, change a startup app for everyone, or close a program that runs as administrator. Windows asks each time\n" +
        "•  notifications: to tell you when a task or a daily look is done. You allow them in Windows' settings\n\n" +
        "If you say no to one of these, that step isn't done and Broom tells you. A folder Windows keeps closed is left out. Broom never runs as administrator all the time.";

    const string Without =
        "Without your permission Broom can't:\n" +
        "•  show the details of this device\n" +
        "•  check its health, or what makes it slow\n" +
        "•  list, remove or update apps\n" +
        "•  find files to clean\n" +
        "•  turn startup apps on or off\n\n" +
        "That is everything Broom does, so it closes now. It has read and changed nothing.\n\n" +
        "You can open Broom again at any time. It will ask you again.";

    // Its own window, made before the real one, so nothing of Broom has started yet.
    static Window win; static TextBlock title, text; static Button yes, no;
    static void Make()
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Broom.xaml")) win = (Window)XamlReader.Load(s);
        string dir = AppDomain.CurrentDomain.BaseDirectory; if (File.Exists(Path.Combine(dir, "Quicksand.otf"))) win.FontFamily = new FontFamily(new Uri(dir), "./#Quicksand, Segoe UI");
        Colours.Set(win, string.Join("", Notes.Read("look.txt")) == "light"); Bigger.Set(win, Prefs.Get("bigger", "off") == "on");
        title = (TextBlock)win.FindName("SheetTitle"); text = (TextBlock)win.FindName("SheetText"); yes = (Button)win.FindName("SheetYes"); no = (Button)win.FindName("SheetNo");
        ((UIElement)win.FindName("Main")).Visibility = Visibility.Collapsed; ((UIElement)win.FindName("Sheet")).Visibility = Visibility.Visible; ((Grid)win.FindName("Sheet")).Background = Brushes.Transparent;
        ((ScrollViewer)win.FindName("LeftScroll")).MaxHeight = 520; yes.Style = (Style)win.FindResource("Primary");
        win.SourceInitialized += delegate { Broom.TitleBar(win); }; win.Loaded += delegate { yes.Focus(); };
    }

    public static bool Ask()
    {
        Make(); bool agreed = false, second = false, unsaved = false;
        Action first = delegate { second = false; title.Text = "May Broom look at this device?"; text.Text = What + "\n\nNothing has been read yet."; yes.Content = "Agree and start"; no.Content = "Not now"; };
        first();
        yes.Click += delegate {
            if (second) { first(); return; }
            if (unsaved || Prefs.Set("agreed", "yes")) { agreed = true; win.Close(); return; }
            unsaved = true; title.Text = "Broom can't save here"; yes.Content = "Open anyway"; no.Content = "Close Broom";
            text.Text = "Windows doesn't let Broom write in its own folder:\n" + AppDomain.CurrentDomain.BaseDirectory + "\n\nYour answer, settings and history would be lost each time, and steps that need an administrator won't work.\n\nClose Broom, move its folder to one of your own, such as Documents, and open it there.";
        };
        no.Click += delegate { if (second || unsaved) { win.Close(); return; } second = true; title.Text = "Broom can't work without it"; text.Text = Without; yes.Content = "Read it again"; no.Content = "Close Broom"; };
        win.PreviewKeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape && !second) { e.Handled = true; no.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); } };
        win.ShowDialog(); return agreed;
    }

    // Two versions at once would each show and change the same things. Broom never closes the other one itself. True when it is gone.
    public static bool Closed()
    {
        Make(); bool gone = false; string start = "";
        Action look = delegate
        {
            string other = Broom.Other(); if (other == null) { gone = true; win.Close(); return; }
            title.Text = other + " is still open"; text.Text = start + "Two versions at once can get in each other's way.\n\nClose the window of the other one first. This one doesn't close it for you, in case it's busy.\n\nThen choose Try again.";
        };
        yes.Content = "Try again"; no.Content = "Close this one"; look(); if (gone) return true; start = "The other one hasn't closed yet. ";
        yes.Click += delegate { look(); }; no.Click += delegate { win.Close(); };
        win.ShowDialog(); return gone;
    }
}
