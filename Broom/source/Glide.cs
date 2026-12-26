// Smooth scrolling, and the short picture when Broom opens. Both keep still when motion is off in Broom's settings or in Windows.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

// Windows' own scrolling here jumps 48 dots for every message, however small. A touchpad sends many tiny ones, so that felt rough.
// This one goes as far as the fingers did, and glides there.
public static class Glide
{
    class Run { public double Before, At, Target, Soft; } // Before and At: where it was put last. Soft: how long it takes, in seconds.
    static readonly Dictionary<ScrollViewer, Run> runs = new Dictionary<ScrollViewer, Run>();
    static TimeSpan last; static bool going;
#if TEST
    static readonly System.Text.StringBuilder log = new System.Text.StringBuilder();
#endif

    public static void SetUp(Window win)
    {
        win.PreviewMouseWheel += delegate(object o, MouseWheelEventArgs e) {
            var v = Around(e.OriginalSource as DependencyObject); if (v == null || e.Delta == 0) return;
            int lines = SystemParameters.WheelScrollLines; if (lines == 0) return;
            double step = lines < 0 ? v.ViewportHeight * 0.9 : lines * 36; // one click of a mouse wheel is 120
            By(v, -e.Delta / 120.0 * step, e.Delta % 120 == 0 ? 0.08 : 0.035); e.Handled = true;
        };
        // The keys for a whole page also work when nothing on the page has been chosen yet.
        win.PreviewKeyDown += delegate(object o, KeyEventArgs e) {
            if ((e.Key != Key.PageDown && e.Key != Key.PageUp) || Keyboard.Modifiers != ModifierKeys.None || Around(Keyboard.FocusedElement as DependencyObject) != null) return;
            var v = new[] { "Home", "Storage", "Startup", "Health", "More", "History" }.Select(n => win.FindName(n) as ScrollViewer).FirstOrDefault(x => x != null && x.IsVisible && x.IsEnabled && x.ScrollableHeight > 0); if (v == null) return;
            By(v, v.ViewportHeight * (e.Key == Key.PageDown ? 0.9 : -0.9), 0.08); e.Handled = true;
        };
        win.ManipulationBoundaryFeedback += delegate(object o, ManipulationBoundaryFeedbackEventArgs e) { e.Handled = true; }; // a finger at the end of a page doesn't pull the whole window
    }

    // The closest thing around this spot that can scroll.
    static ScrollViewer Around(DependencyObject d)
    {
        while (d != null)
        {
            var v = d as ScrollViewer; if (v != null && v.ScrollableHeight > 0) return v;
            d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
        }
        return null;
    }

    // The scrolling part inside a list.
    public static ScrollViewer Inside(DependencyObject d)
    {
        if (d == null || d is ScrollViewer) return d as ScrollViewer;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) { var v = Inside(VisualTreeHelper.GetChild(d, i)); if (v != null) return v; }
        return null;
    }

    public static void By(ScrollViewer v, double far, double soft)
    {
        Run r; if (!runs.TryGetValue(v, out r) || Moved(v, r)) runs[v] = r = new Run { Before = v.VerticalOffset, At = v.VerticalOffset, Target = v.VerticalOffset };
        if ((r.Target - r.At) * far < 0) r.Target = r.At; // the other way: turn at once
        r.Target = Math.Max(0, Math.Min(v.ScrollableHeight, r.Target + far)); r.Soft = Motion.On ? soft : 0;
        if (!going) { going = true; last = TimeSpan.Zero; CompositionTarget.Rendering += Frame; }
    }

    // Something else scrolled it meanwhile, such as the bar at the side or another page.
    static bool Moved(ScrollViewer v, Run r) { return Math.Abs(v.VerticalOffset - r.At) > 2 && Math.Abs(v.VerticalOffset - r.Before) > 2; }

    static void Frame(object o, EventArgs e)
    {
        var now = ((RenderingEventArgs)e).RenderingTime; if (now == last) return; // Windows can ask twice for one frame
        double t = last == TimeSpan.Zero ? 1 / 60.0 : Math.Min(0.05, (now - last).TotalSeconds); last = now;
        foreach (var x in runs.ToList())
        {
            var v = x.Key; var r = x.Value; if (!v.IsVisible || Moved(v, r)) { runs.Remove(v); continue; }
            r.Target = Math.Min(r.Target, v.ScrollableHeight); r.Before = r.At;
            r.At = r.Soft <= 0 || Math.Abs(r.Target - r.At) < 0.5 ? r.Target : r.At + (r.Target - r.At) * (1 - Math.Exp(-t / r.Soft));
            v.ScrollToVerticalOffset(r.At); if (r.At == r.Target) runs.Remove(v);
#if TEST
            log.AppendLine(now.TotalMilliseconds.ToString("0.0") + " " + r.At.ToString("0.0") + " " + r.Target.ToString("0.0"));
#endif
        }
        if (runs.Count > 0) return;
        going = false; CompositionTarget.Rendering -= Frame;
#if TEST
        System.IO.File.AppendAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "glide.txt"), log + "end\r\n"); log.Clear();
#endif
    }
}

// A tip goes away together with the row it belongs to. Otherwise an empty one stays behind in the corner of the screen when a list is drawn again.
public static class Tips
{
    static FrameworkElement owner;
    public static void SetUp(Window win)
    {
        win.AddHandler(ToolTipService.ToolTipOpeningEvent, new ToolTipEventHandler(delegate(object o, ToolTipEventArgs e) { owner = e.OriginalSource as FrameworkElement; }), true);
        EventManager.RegisterClassHandler(typeof(ToolTip), ToolTip.OpenedEvent, new RoutedEventHandler(delegate(object o, RoutedEventArgs e) {
            var tip = (ToolTip)o; var on = owner; if (on == null) return;
            RoutedEventHandler gone = delegate { tip.IsOpen = false; }, shut = null; on.Unloaded += gone;
            shut = delegate { on.Unloaded -= gone; tip.Closed -= shut; }; tip.Closed += shut;
        }));
    }
}

// The cat says hello, then the broom sweeps the cover off the window. A click ends it at once.
public static class Intro
{
    public static void Play(Window win, Action after)
    {
        var cover = (Grid)win.FindName("Cover"); if (cover.Visibility != Visibility.Visible) { after(); return; }
        var broom = (Image)win.FindName("CoverBroom"); var cat = (FrameworkElement)win.FindName("CoverCat"); var name = (FrameworkElement)win.FindName("CoverName");
        using (var s = typeof(Intro).Assembly.GetManifestResourceStream("broom.png")) { broom.Source = BitmapDecoder.Create(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0]; }

        var pop = new ScaleTransform(0.6, 0.6); cat.RenderTransformOrigin = new Point(0.5, 0.8); cat.RenderTransform = pop; var rise = new TranslateTransform(0, 10); name.RenderTransform = rise;
        var bounce = new DoubleAnimation(0.6, 1, TimeSpan.FromSeconds(0.38)) { EasingFunction = new BackEase { Amplitude = 0.5, EasingMode = EasingMode.EaseOut } };
        pop.BeginAnimation(ScaleTransform.ScaleXProperty, bounce); pop.BeginAnimation(ScaleTransform.ScaleYProperty, bounce); Motion.To(cat, UIElement.OpacityProperty, 1, 0.2);
        name.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.25)) { BeginTime = TimeSpan.FromSeconds(0.12) });
        rise.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, TimeSpan.FromSeconds(0.3)) { BeginTime = TimeSpan.FromSeconds(0.12), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });

        // What is left of the edge is gone, what is right of it is still covered. The broom goes with the edge.
        double w = cover.ActualWidth, h = cover.ActualHeight; const double soft = 110; var edge = new TranslateTransform(-soft - 160, 0);
        cover.OpacityMask = new LinearGradientBrush(Colors.Transparent, Colors.Black, new Point(0, 0), new Point(soft, 0)) { MappingMode = BrushMappingMode.Absolute, Transform = edge };
        var place = new TranslateTransform(-soft - 160, h * 0.5 - 150); var swish = new RotateTransform(0, 170, 60); var both = new TransformGroup(); both.Children.Add(swish); both.Children.Add(place); broom.RenderTransform = both;
        Motion.Swing(swish, RotateTransform.AngleProperty, -14, 12, 0.13);
        var go = new DoubleAnimation(-soft - 160, w + 40, TimeSpan.FromSeconds(0.75)) { BeginTime = TimeSpan.FromSeconds(0.6), EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };

        bool over = false; Action end = delegate {
            if (over) return; over = true; cover.Visibility = Visibility.Collapsed; cover.OpacityMask = null; swish.BeginAnimation(RotateTransform.AngleProperty, null); broom.Source = null; after();
        };
        go.Completed += delegate { end(); }; cover.PreviewMouseDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; end(); };
        edge.BeginAnimation(TranslateTransform.XProperty, go); place.BeginAnimation(TranslateTransform.XProperty, go);
    }
}
