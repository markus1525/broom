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
    // Something Broom was allowed, or wants to use, is off in Windows now. "Ask me each time" and notifications that are off in Broom are the user's own choice, so they don't count.
    static bool Mute { get { return Prefs.Get("tell", "on") == "on" && Notices.Silent; } }
    public static bool Missing { get { return Once.Refused || Mute || Notices.Guarded; } }
    public static void TakeBack() { Prefs.Set("agreed", "no"); }

    public const string What =
        "Broom reads:\n" +
        "•  this device: its name, maker, model and parts, such as the processor, RAM, graphics, drives and battery\n" +
        "•  your apps, their companies, what is running and what starts with Windows\n" +
        "•  the names, sizes and dates of files. It looks inside files only to find copies and similar photos, when you ask\n" +
        "•  for a safety check, when you ask: how Windows' protection is set, the whole command of each startup app, the hosts file, the proxy, and if work or school manages this device\n" +
        "•  for a virus scan, when you ask: ClamAV, a free scanner you can get, looks inside your files on this device\n" +
        "•  for a scan of one file, when you ask: Microsoft Defender or ClamAV looks inside that file. Defender follows its own settings in Windows, so it may ask Microsoft about it\n" +
        "•  when you ask: which extensions your browsers have and what they may do, and Windows' list of apps that may use the camera, microphone and screen\n" +
        "•  your Windows account name and picture, for the Account page\n\n" +
        "Broom changes these only after you choose it:\n" +
        "•  apps: remove or update them, and remove what they leave behind\n" +
        "•  files: delete temporary ones, and move the ones you pick to the Recycle Bin\n" +
        "•  startup apps, quiet mode and reminders: turn them on or off\n\n" +
        "Everything stays on this device. Nothing is sent to the maker of Broom or anyone else. Broom itself uses the internet only for App updates, to get ClamAV and its virus list, and to check for a new Broom, when you press the button. It can also check once a day, if you turn that on. GitHub then sees your internet address, like any website.\n\n" +
        "Windows permissions Broom may need. It asks for them together on the first start, and at a later start only when one is missing:\n" +
        "•  administrator: to remove or update some apps, clear what they leave behind, change a startup app for everyone, or close a program that runs as administrator. With Allow all, one yes in Windows counts until you close Broom. Otherwise Windows asks each time\n" +
        "•  notifications: to tell you when a task or a daily look is done\n" +
        "•  your folders: only if Windows' protection against ransomware is on. You allow Broom in Windows Security\n\n" +
        "If you say no to one of these, that step isn't done and Broom tells you. A folder Windows keeps closed is left out. Broom's window never runs as administrator, only a small helper for these steps.";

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
    static bool fresh; static Window win; static TextBlock title, text; static Button yes, no;
    static void Make()
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Broom.xaml")) win = (Window)XamlReader.Load(s);
        string dir = AppDomain.CurrentDomain.BaseDirectory; if (File.Exists(Path.Combine(dir, "Quicksand.otf"))) win.FontFamily = new FontFamily(new Uri(dir), "./#Quicksand, Segoe UI");
        House.On = Prefs.Get("style", "") == "house"; Colours.Set(win, string.Join("", Notes.Read("look.txt")) == "light"); Bigger.Set(win, Prefs.Get("bigger", "off") == "on");
        title = (TextBlock)win.FindName("SheetTitle"); text = (TextBlock)win.FindName("SheetText"); yes = (Button)win.FindName("SheetYes"); no = (Button)win.FindName("SheetNo");
        ((UIElement)win.FindName("Main")).Visibility = Visibility.Collapsed; ((UIElement)win.FindName("Sheet")).Visibility = Visibility.Visible; ((Grid)win.FindName("Sheet")).Background = Brushes.Transparent;
        ((ScrollViewer)win.FindName("LeftScroll")).MaxHeight = 520; yes.Style = (Style)win.FindResource("Primary");
        win.SourceInitialized += delegate { Broom.TitleBar(win); }; win.Loaded += delegate { yes.Focus(); };
    }

    public static bool Ask()
    {
        bool agreed = Agreed; Make(); bool second = false, unsaved = false; Action allow = null, skip = null;
        Action first = delegate { second = false; title.Text = "May Broom look at this device?"; text.Text = What + "\n\nNothing has been read yet."; yes.Content = "Agree and start"; no.Content = "Not now"; };
        if (agreed) Windows((a, s) => { allow = a; skip = s; }, Prefs.Get("admin", "") != ""); else first(); // someone who agreed in an older version only sees the page about Windows
        yes.Click += delegate {
            if (agreed) { allow(); return; }
            if (second) { first(); return; }
            if (unsaved || Prefs.Set("agreed", "yes")) { agreed = fresh = true; Windows((a, s) => { allow = a; skip = s; }, false); return; }
            unsaved = true; title.Text = "Broom can't save here"; yes.Content = "Open anyway"; no.Content = "Close Broom";
            text.Text = "Windows doesn't let Broom write in its own folder:\n" + AppDomain.CurrentDomain.BaseDirectory + "\n\nYour answer, settings and history would be lost each time, and steps that need an administrator won't work.\n\nClose Broom, move its folder to one of your own, such as Documents, and open it there.";
        };
        no.Click += delegate { if (agreed) { skip(); return; } if (second || unsaved) { win.Close(); return; } second = true; title.Text = "Broom can't work without it"; text.Text = Without; yes.Content = "Read it again"; no.Content = "Close Broom"; };
        win.PreviewKeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Escape && !second && no.IsEnabled) { e.Handled = true; no.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); } };
        win.ShowDialog(); if (agreed && Prefs.Get("admin", "") == "") Once.Set(false); return agreed;
    }

    // Right after the yes: one page for everything Windows lets an app ask for. "again" is a later start, and only shows what is missing. Closing the window here only skips what is left.
    static void Windows(Action<Action, Action> on, bool again)
    {
        Action<string, string, string, string, Action, Action> page = delegate(string head, string body, string y, string n, Action a, Action s)
        {
            title.Text = head; text.Text = body; yes.Content = y; no.Content = n; no.Visibility = n == "" ? Visibility.Collapsed : Visibility.Visible; ((ScrollViewer)win.FindName("LeftScroll")).ScrollToTop(); yes.Focus(); on(a, s);
        };
        Action end = delegate
        {
            if (!fresh || Prefs.Get("style", "") != "") { win.Close(); return; } // who had Broom before stays with Classic, and is told once about the other
            bool house = false; Prefs.Set("style", "classic"); page("How should Broom look?", "Both do the same. You can change it any time in Settings.", "Continue", "", delegate { Prefs.Set("style", house ? "house" : "classic"); win.Close(); }, delegate { win.Close(); });
            ((Border)win.FindName("SheetCard")).MaxWidth = 720; var left = (StackPanel)win.FindName("Left"); left.Children.Clear(); left.Children.Add(StylePick.Make(win, false, x => house = x));
        };
        Action folders = delegate
        {
            if (!Notices.Guarded) { end(); return; }
            page("Windows protects your folders", "Windows' protection against ransomware is on. It can stop Broom from moving files you pick, for example in Documents or Pictures.\n\nYou can allow Broom in Windows Security, under Ransomware protection, \"Allow an app through Controlled folder access\". Choose this file:\n" + Assembly.GetExecutingAssembly().Location + "\n\nLeave the protection on. Without this Broom still works, but some files may stay.", "Open Windows Security", "Start Broom", delegate { Open("windowsdefender://threat"); }, end);
        };
        Action test = delegate { if (!Notices.Silent) Notices.Pop("Notifications work", "Broom tells you here when a long task is done.", null, null); folders(); };
        Action notify = delegate
        {
            Prefs.Set("tell", "on"); if (!Notices.Silent) { test(); return; }
            page("Notifications are off in Windows", "They are off for every app, and only you can turn them on.\n\nOpen Windows' settings, turn on Notifications, come back here and choose Continue." + (again ? "\n\nDon't want them? Turn them off in Broom's Settings, and Broom stops asking." : ""), "Open settings", "Continue", delegate { Open("ms-settings:notifications"); }, test);
        };
        Action rest = delegate { if (again && !Mute) folders(); else notify(); };
        Action all = null; all = async delegate
        {
            title.Text = "Choose Yes in Windows"; text.Text = "Windows shows its own question now. If you don't see it, look for a blinking shield at the bottom of the screen."; yes.IsEnabled = no.IsEnabled = false;
            Prefs.Set("admin", "once"); bool ok = await System.Threading.Tasks.Task.Run(() => Once.Open()); yes.IsEnabled = no.IsEnabled = true; if (!win.IsVisible) return; win.Activate();
            if (ok) rest(); else page("Windows didn't get a yes", "That's fine. Broom works without it, and Windows asks again when a step needs it.", "Continue", "Try again", rest, all);
        };
        if (again)
        {
            if (Once.Refused) page("Windows hasn't given its yes yet", "You chose one yes for administrator steps, but the last answer in Windows was no. Broom needs it to remove and update some apps, and to close programs that run as administrator.\n\nAllow asks Windows again. One Yes counts until you close Broom.\n\nRather have a question for each step? Turn off \"One yes for administrator steps\" in Settings.", "Allow", "Not now", all, rest); else rest();
            return;
        }
        page("Allow everything with one yes?", "Broom needs Windows' permission for some things. Allow all asks for them now:\n\n•  Administrator: Windows shows its own question. One Yes covers removing and updating apps, clearing what they leave behind, startup apps for everyone, getting the virus scanner, and closing programs that run as administrator. It counts until you close Broom\n•  Notifications: Broom tells you when a long task is done. A test one appears"
            + (Notices.Guarded ? "\n•  Protected folders: Broom shows you where to allow it" : "") + "\n\nThe next time, Broom opens without a question. Windows asks once more only when you first do such a step.\n\nWhy not one Yes forever? Any other program on this device could then use it too, without you seeing it.\n\nYou can change this in Settings.", "Allow all", "Ask me each time", all, delegate
        {
            Once.Set(false); page("May Broom send you notifications?", "Broom can tell you when a long task is done while another window is in front.\n\nIf you allow it, a test notification appears now. You can change this later in Settings.", "Allow", "Don't allow", notify, delegate { Prefs.Set("tell", "off"); folders(); });
        });
    }
    static void Open(string address) { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(address) { UseShellExecute = true }); } catch { text.Text = "Windows didn't open it. You can find it in the Start menu.\n\n" + text.Text; } }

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
