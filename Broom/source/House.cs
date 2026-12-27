// The style House: every room of a house is a part of the device. A light is on where something needs the user, and the cat cleans.
// Only the look is here and in Rooms.cs. What Broom knows and does is the same for both styles. The drawings use the same path strings as House.swift on the Mac.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

// Which style is on, and what it changes in the window's own colours and shapes.
public static class House
{
    public static bool On;
    static readonly Dictionary<string, string> dark = new Dictionary<string, string> {
        { "Back", "#141A4B" }, { "Side", "#1C2562" }, { "Panel", "#1C2562" }, { "PanelHi", "#2F3A80" }, { "Line", "#4A5599" }, { "Rule", "#3A4588" }, { "Cream", "#FFF3D6" }, { "Soft", "#C6C3DC" }, { "Body", "#FFF3D6" }, { "Main", "#B79CFF" }, { "Ink", "#171B47" }, { "Bar", "#B79CFF" }, { "Track", "#141A4B" }, { "Field", "#6C79C2" }, { "Ring", "#FFF3D6" }, { "Earth", "#0C103A" } };
    static readonly Dictionary<string, string> light = new Dictionary<string, string> {
        { "Back", "#F4F5FA" }, { "Side", "#FFFFFF" }, { "Panel", "#FFFFFF" }, { "PanelHi", "#E9EAF3" }, { "Line", "#C3C7DA" }, { "Rule", "#D3D6E4" }, { "Cream", "#171B47" }, { "Soft", "#545A80" }, { "Body", "#171B47" }, { "Main", "#171B47" }, { "Ink", "#FFF3D6" }, { "Bar", "#5B4BB8" }, { "Track", "#E1E4F0" }, { "Field", "#8089B8" }, { "Ring", "#171B47" }, { "Earth", "#6FA58A" } };
    static readonly string[] clear = { "Hero", "Sky", "CardBack", "CardEdge", "GoodTint", "GoodEdge", "CareTint", "CareEdge", "WarnTint", "WarnEdge" };
    static readonly Dictionary<object, object> first = new Dictionary<object, object>(); // how the window came out of Broom.xaml

    static void Put(Window w, string key, object to) { if (!first.ContainsKey(key)) first[key] = w.Resources[key]; w.Resources[key] = to; }

    // Before the colours of light or dark are set: everything back to Classic.
    public static void Undo(Window w) { foreach (var f in first) w.Resources[f.Key] = f.Value; }

    public static void Paint(Window w, bool lightMode)
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        if (!On) { Put(w, "TitleFont", w.FontFamily); return; }
        foreach (var c in lightMode ? light : dark) Put(w, c.Key, new SolidColorBrush((Color)ColorConverter.ConvertFromString(c.Value)));
        foreach (string c in clear) Put(w, c, Brushes.Transparent);
        Put(w, "CardOver", w.Resources["Cream"]); Put(w, "Halo", w.Resources["Cream"]); Put(w, "Ring2", w.Resources["Cream"]); Put(w, "Round", new CornerRadius(7));
        Put(w, "Card", w.Resources["HouseCard"]); Put(w, "Small", w.Resources["HouseSmall"]); Put(w, "CardTitle", w.Resources["HouseHead"]);
        bool font = File.Exists(Path.Combine(dir, "Caprasimo.ttf")); Put(w, "TitleFont", font ? new FontFamily(new Uri(dir), "./#Caprasimo, Segoe UI Black") : new FontFamily("Segoe UI Black, Segoe UI")); Put(w, "TitleWeight", FontWeights.Normal);
    }
}

public static class H // the colours of the drawings. The same in light and dark, but for the sky and the walls
{
    public static readonly Color Ink = C(0x171B47), Cream = C(0xFFF3D6), Violet = C(0xB79CFF), Coral = C(0xFF8A80), Plum = C(0x5B4BB8);
    public static Color Sky { get { return C(Colours.Light ? 0xA9D3F2 : 0x141A4B); } } public static Color Wall { get { return C(Colours.Light ? 0x171B47 : 0x3A4794); } }
    public static Color Calm { get { return C(Colours.Light ? 0x5C62A8 : 0x262F72); } } public static Color Shape { get { return C(Colours.Light ? 0x7E84C6 : 0x3D4794); } }
    static readonly Dictionary<Color, Brush> brushes = new Dictionary<Color, Brush>();
    public static Color C(int rgb) { return Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb); }
    public static Color Soft(Color c, double a) { return Color.FromArgb((byte)(255 * a), c.R, c.G, c.B); }
    public static Color Mix(Color a, Color b, double k) { k = Math.Min(1, Math.Max(0, k)); return Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k)); }
    public static Brush B(Color c) { Brush b; if (brushes.TryGetValue(c, out b)) return b; if (brushes.Count > 400) brushes.Clear(); b = new SolidColorBrush(c); b.Freeze(); brushes[c] = b; return b; }
}

// Draws the simple shapes that every picture is made of.
public class Pencil
{
    const string StarShape = "M0-51L14-14L51 0L14 14L0 51L-14 14L-51 0L-14-14Z";
    static readonly Dictionary<string, Geometry> made = new Dictionary<string, Geometry>();
    public readonly DrawingContext D; public Pencil(DrawingContext d) { D = d; }

    public static Geometry Path(string d) { Geometry g; if (made.TryGetValue(d, out g)) return g; if (made.Count > 300) made.Clear(); g = Geometry.Parse(d); g.Freeze(); made[d] = g; return g; }
    public static string F(string s, params object[] a) { return string.Format(CultureInfo.InvariantCulture, s, a); }
    static Pen P(Color c, double w) { var p = new Pen(H.B(c), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); return p; }

    public void Box(double x, double y, double w, double h, Color f, double r = 0) { if (w > 0 && h > 0) D.DrawRoundedRectangle(H.B(f), null, new Rect(x, y, w, h), Math.Min(r, w / 2), Math.Min(r, h / 2)); }
    public void Dot(double x, double y, double r, Color f) { D.DrawEllipse(H.B(f), null, new Point(x, y), r, r); }
    public void Oval(double x, double y, double w, double h, Color f) { D.DrawEllipse(H.B(f), null, new Point(x + w / 2, y + h / 2), w / 2, h / 2); }
    public void Shape(string d, Color f) { D.DrawGeometry(H.B(f), null, Path(d)); }
    public void Line(string d, Color f, double w) { D.DrawGeometry(null, P(f, w), Path(d)); }
    public void At(double x, double y) { D.PushTransform(new TranslateTransform(x, y)); }
    public void Scale(double k) { D.PushTransform(new ScaleTransform(k, k)); }
    public void Turn(double a, double x, double y) { D.PushTransform(new RotateTransform(a, x, y)); }
    public void Back(int n = 1) { for (int i = 0; i < n; i++) D.Pop(); }

    public void Star(double x, double y, double r, Color f, Color? edge = null) { if (r <= 0.3) return; At(x, y); Scale(r / 51); if (edge != null) Line(StarShape, edge.Value, Math.Min(5, r * 0.4) * 51 / r); Shape(StarShape, f); Back(2); }

    // The dust: k goes from 0, clean, to 1.
    static readonly double[][] grains = { new[] { 0.0, -10, 13 }, new[] { 24.0, -18, 17 }, new[] { 50.0, -11, 14 }, new[] { 70.0, -6, 8 }, new[] { 12.0, -32, 9 }, new[] { 36.0, -40, 9 }, new[] { 88.0, -5, 6 } };
    public void Dust(double x, double y, double k) { if (k <= 0.01) return; double s = Math.Sqrt(k); foreach (var g in grains) Star(x + g[0] * s, y + g[1] * s, g[2] * 1.3 * s, H.Ink, H.Soft(H.Cream, 0.55)); }

    // The cat of the logo, sitting. x and y are where it sits. "ink" is for its dust and its sleep, to be seen on the wall behind it.
    public void Cat(double x, double y, Pose p, Color ink, bool left = false)
    {
        At(x, y - p.Hop); D.PushTransform(new ScaleTransform(1, p.Breath)); At(-22, -6); Turn(p.Tail, 0, 0); Line("M0 0c-24 4-34-8-28-26", H.Cream, 10); Back(2); Shape("M-30 0c-2-42 8-62 30-62c22 0 32 20 30 62Z", H.Cream);
        At(0, -52 + p.Nod); Turn(p.Tilt, 0, 0); At(-512 * 0.17, 4 - 752 * 0.17); Scale(0.17); Shape("M348 306L478 409H546L675 306L700 505C718 640 640 752 512 752C384 752 306 640 323 505Z", H.Cream);
        foreach (double e in new[] { 430.0, 593 })
        {
            double tall = 104 * (1 - p.Shut); At(e + p.Dx, 563 + p.Dy); if (p.Glad) Line("M-42 12c20-42 64-42 84 0", H.Ink, 15); else if (tall < 22) Line("M-42-8c20 42 64 42 84 0", H.Ink, 15); else Oval(-39, -tall / 2, 78, tall, H.Ink); Back();
        }
        At(p.Dx * 0.6, p.Dy * 0.6); Shape("M486 632H538L512 667Z", H.Coral); Back(6);
        if (p.Broom != null) { Turn(p.Broom.Value, 18, -44); Line("M14-62L52-24", H.Ink, 5); At(52, -25); Turn(-42, 0, 0); Box(-12, 0, 24, 8, H.Ink, 3); Shape("M-11 8H11L19 34H-19Z", H.Coral); Line("M-6 13L-9 32M0 13V32M6 13L9 32", H.Ink, 1.6); Back(3); }
        if (p.Glass != null) { At(44 + p.Glass.Value.X, -46 + p.Glass.Value.Y); Line("M-9 9L-24 24", H.Coral, 7); Dot(0, 0, 14, H.Violet); Dot(0, 0, 14, H.Soft(H.Cream, 0.45)); Line("M-14 0a14 14 0 1 0 28 0a14 14 0 1 0-28 0Z", H.Ink, 4.5); Line("M-6-5c2-3 5-4 8-3", H.Cream, 2.5); Back(); }
        Back();
        if (p.Dust != null) for (int i = 0; i < 9; i++) { double u = (p.Dust.Value + i / 9.0) % 1; Star(x + 70 + (34 + i % 4 * 17) * u, y - 8 - (46 + i % 3 * 22) * u * (1.7 - u), (3 + i % 3 * 2) * (1 - u), ink); }
        if (p.Sleep != null) for (int i = 0; i < 3; i++) { double u = p.Sleep.Value - i / 3.0; if (u < 0) continue; double k = u % 1, s = 6 + 6 * k; At(x + (left ? -1 : 1) * (44 + 36 * k) - s / 2, y - 108 - 38 * k); Scale(s / 10); Line("M0 0h10l-10 10h10", H.Soft(ink, Math.Sin(Math.PI * k)), 26 / s); Back(2); }
    }
}

// What the cat does now. The same numbers as in House.swift.
public enum Mood { Rest, Look, Sweep }
public class Pose
{
    public double Shut, Dx, Dy, Tilt, Nod, Breath = 1, Tail, Hop; public bool Glad; public double? Broom, Dust, Sleep; public Point? Glass; // Shut: 0 is open, 1 is closed
    public const double Tired = 9; // seconds without anything new, then it falls asleep
    static double Bump(double t, double a, double b) { return t <= a || t >= b ? 0 : Math.Min(1, Math.Min(t - a, b - t) / 0.18); } // a soft way there and back between two moments

    // t: seconds since it began with this. Below zero nothing moves, for people who turned animations off.
    public Pose(Mood m, double t, bool glad = false)
    {
        double blink = Bump(t % 3.7, 3.3, 3.62);
        if (m == Mood.Sweep) { Broom = t < 0 ? 0 : Math.Sin(t * 9) * 13; Dy = 12; Dx = 14; if (t >= 0) { Dust = t * 1.7; Dx += Math.Sin(t * 9) * 8; Tilt = Math.Sin(t * 9) * 2.5; Tail = Math.Sin(t * 4.5) * 7; Shut = blink; } }
        else if (m == Mood.Look) { Glass = new Point(0, 0); Dx = 12; if (t >= 0) { Dx = Math.Sin(t * 2.1) * 24; Dy = Math.Cos(t * 2.9) * 9 - 5; Tilt = Math.Sin(t * 2.1) * 5; Tail = Math.Sin(t * 3) * 6; Shut = blink; Glass = new Point(Math.Sin(t * 2.1) * 11, Math.Cos(t * 2.9) * 7); } }
        else
        {
            if (t < 0) return; if (glad && t < 1.8) { Glad = true; Hop = t < 1.2 ? Math.Abs(Math.Sin(Math.PI * t / 0.6)) * 13 : 0; Tail = Math.Sin(t * 12) * 9; return; }
            double s = t - Tired; if (s < 0) { double g = t % 7.4; Shut = blink; Dx = Bump(g, 4.4, 5.8) * 26 - Bump(g, 1.4, 2.8) * 26; Tilt = Dx / 7; Tail = Math.Sin(t * 1.6) * 6; return; }
            double k = Shut = Math.Min(1, s / 0.9); Nod = 5 * k; Breath = 1 + 0.022 * k * Math.Sin(s * 1.7); Tilt = 4 * k; if (s > 1) Sleep = (s - 1) * 0.3;
        }
    }
}

// The one cat. Every room draws it in its own place, and all of them know what it does.
public static class LiveCat
{
    public static Mood Mood; static bool glad, front = true; static double began; static string sign = ""; static event Action changed = delegate { };

    // Called whenever something in House changed. A new sign, such as another room, wakes it up.
    public static void Now(Mood m, string what, bool fine) { if (m != Mood) { glad = m == Mood.Rest && fine; Mood = m; } else if (what == sign) return; else if (m == Mood.Rest) glad = false; else { sign = what; return; } sign = what; began = Art.Now; changed(); }
    public static void Front(bool on) { front = on; changed(); }
    public static bool Moves { get { return Motion.On && (front || Mood != Mood.Rest); } } // resting in a window that isn't in front would only cost power
    public static Pose Pose { get { return new Pose(Mood, Motion.On ? Math.Max(0, Art.Now - began) : -1, glad); } }
    static double Beat { get { return Mood == Mood.Rest && Art.Now - began > global::Pose.Tired + 1 ? 83 : 33; } } // asleep it needs fewer pictures

    public static void Follow(Art a) { a.Beat = () => Beat; Action go = a.Go; a.Loaded += delegate { changed -= go; changed += go; }; a.Unloaded += delegate { changed -= go; }; }
    // The cat sits at 90, 180 of its picture, times k.
    public static Art Make(double k, Color ink, bool left = false) { var a = new Art((c, w, h, t) => { c.Scale(k); c.Cat(90, 180, Pose, ink, left); c.Back(); }) { Width = 270 * k, Height = 192 * k, Moves = () => Moves }; Follow(a); return a; }
    public static void Place(Canvas c, double x, double y, double k, Color ink, bool left = false) { var a = Make(k, ink, left); Canvas.SetLeft(a, x - 90 * k); Canvas.SetTop(a, y - 180 * k); c.Children.Add(a); }
}

// A picture that draws itself. Beat makes it draw again about 30 times a second, but only while something moves and somebody can see it.
public class Art : FrameworkElement
{
    readonly Action<Pencil, double, double, double> draw; readonly DispatcherTimer clock = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) }; static readonly System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
    public Func<bool> Moves = () => false; public Func<double> Beat = () => 33;
    public Art(Action<Pencil, double, double, double> draw)
    {
        this.draw = draw; IsHitTestVisible = false; clock.Tick += delegate { InvalidateVisual(); double ms = Beat(); if (clock.Interval.TotalMilliseconds != ms) clock.Interval = TimeSpan.FromMilliseconds(ms); if (!Moves()) clock.Stop(); };
        Loaded += delegate { Go(); }; Unloaded += delegate { clock.Stop(); };
    }
    public static double Now { get { return time.Elapsed.TotalSeconds; } }
    public void Go()
    {
        InvalidateVisual(); var w = Window.GetWindow(this); if (Moves() && IsVisible && w != null && w.WindowState != WindowState.Minimized) { clock.Interval = TimeSpan.FromMilliseconds(33); clock.Start(); } else clock.Stop();
    }
    protected override void OnRender(DrawingContext d) { if (ActualWidth > 0 && ActualHeight > 0) draw(new Pencil(d), ActualWidth, ActualHeight, Now); }
}

// The whole house. Every number of the picture goes smoothly to its next value.
public class HouseArt
{
    public static readonly string[] Rooms = { "Storage", "Startup", "Apps", "Health", "Safety" };
    public static readonly string[] Walls = { "M44 222L84 108L340 28L596 108L636 222Z", "M40 242H300V400H40Z", "M310 242H640V400H310Z", "M40 410H380V576H40Z", "M390 410H640V576H390Z" };
    public static readonly Point[] Seat = { new Point(338, 222), new Point(206, 400), new Point(612, 400), new Point(196, 576), new Point(556, 576) };
    public static readonly Point[] Words = { new Point(340, 44), new Point(56, 252), new Point(326, 252), new Point(56, 420), new Point(406, 420) };
    static readonly double[][] boxes = { new[] { 104.0, 176, 62, 46 }, new[] { 172.0, 162, 50, 60 }, new[] { 176.0, 122, 40, 40 }, new[] { 228.0, 184, 54, 38 } };
    static readonly double[][] jars = { new[] { 0.0, 30 }, new[] { 36.0, 42 }, new[] { 84.0, 34 }, new[] { 120.0, 24 }, new[] { 152.0, 38 }, new[] { 200.0, 28 }, new[] { 234.0, 42 } };

    // Five lights, dust, the open window, how often the cat hopped, where it sits, then for each block: asleep, and looked at.
    double[] now = new double[20], from = new double[20], to = new double[20]; double began = -9, takes = 0.45; int blocks, seat = -1, hops; bool ready; public readonly Art Picture, Cat; // the cat is drawn on its own, so the house stays still while it only looks around

    public HouseArt() { Picture = new Art(Draw) { Moves = () => Hopping }; Cat = new Art(DrawCat) { Moves = () => Hopping || LiveCat.Moves }; LiveCat.Follow(Cat); var slow = Cat.Beat; Cat.Beat = () => Hopping ? 33 : slow(); }
    bool Hopping { get { return Motion.On && Art.Now - began < takes; } }

    public static double[] Fit(double w, double h) { double k = Math.Min(Math.Min(w / 690, h / 636), 1.7); return new[] { k, (w - 690 * k) / 2, h - 636 * k }; }

    public void Set(bool[] lights, double dust, bool window, int room, List<double[]> helpers, bool sweeping)
    {
        if (room != seat) { seat = room; hops++; } var next = new double[20]; for (int i = 0; i < 5; i++) next[i] = lights[i] ? 1 : 0;
        next[5] = dust; next[6] = window ? 1 : 0; next[7] = hops; next[8] = Seat[room].X; next[9] = Seat[room].Y; blocks = Math.Min(5, helpers.Count); for (int i = 0; i < blocks; i++) { next[10 + 2 * i] = helpers[i][0]; next[11 + 2 * i] = helpers[i][1]; }
        if (!ready || !Motion.On) { ready = true; now = from = to = next; began = -9; } else if (!next.SequenceEqual(to)) { Step(); from = (double[])now.Clone(); to = next; began = Art.Now; takes = sweeping ? 0.8 : 0.45; }
        Picture.Go(); Cat.Go();
    }

    void Step() { double u = Motion.On ? Math.Min(1, (Art.Now - began) / takes) : 1; u = u < 0.5 ? 2 * u * u : 1 - Math.Pow(-2 * u + 2, 2) / 2; now = from.Zip(to, (a, b) => a + (b - a) * u).ToArray(); }

    void Draw(Pencil c, double sw, double sh, double t)
    {
        Step(); var f = Fit(sw, sh); double k = f[0], w = sw / k; var v = now; bool light = Colours.Light; Color wall = H.Wall, off = H.Shape;
        c.Box(0, 0, sw, sh, H.Sky); c.At(f[1], f[2]); c.Scale(k); double right = 690 + (w - 690) / 2, left = -(w - 690) / 2, top = -f[2] / k;
        c.Dot(right - 54, top + 52, 24, light ? Colors.White : H.Violet); if (!light) { c.Star(left + 70, top + 60, 9, H.Violet); c.Star(left + 170, top + 28, 6, H.Violet); c.Star(left + 560, top + 30, 6, H.Violet); }
        c.At(5, 54); c.Box(120, 18, 34, 74, wall); c.Shape("M10 232L62 92L340 4L618 92L670 232Z", wall); c.Box(30, 230, 620, 354, wall); for (int i = 0; i < 5; i++) c.Shape(Walls[i], H.Mix(H.Calm, H.Violet, v[i]));
        // storage
        for (int i = 0; i < 4; i++) { var b = boxes[i]; c.Box(b[0], b[1], b[2], b[3], i % 2 == 1 ? H.Ink : H.Plum); c.Box(b[0] + b[2] / 2 - 5, b[1], 10, b[3] / 3, i % 2 == 1 ? H.Plum : H.Ink); }
        c.Dot(560, 150, 26, H.Sky); c.Line("M560 124V176M534 150H586", H.Cream, 4); c.Dust(398, 222, v[5]); c.Box(40, 222, 600, 10, wall);
        // startup: a clock, and one block for each helper. Asleep, it lies down
        c.Box(238, 346, 58, 7, H.Ink); c.Box(242, 353, 7, 47, H.Ink); c.Box(285, 353, 7, 47, H.Ink); c.Dot(267, 322, 23, H.Ink); c.Dot(267, 322, 18, H.Cream); c.Line("M267 311V322L275 327", H.Ink, 4); c.Line("M249 303L256 297M285 303L278 297", H.Coral, 7);
        for (int i = 0; i < blocks; i++) { double n = v[10 + i * 2], dim = v[11 + i * 2]; c.Box(52 + i * 34, 372 + 14 * n - 18 * Math.Sin(Math.PI * n), 28, 28 - 14 * n, H.Mix(new[] { H.Coral, H.Cream, H.Plum }[i % 3], off, Math.Max(n * 0.75, dim)), 7); }
        // apps: a shelf
        foreach (var j in jars) { double l = j[1] * 7 % 20 + 22; c.Box(332 + j[0], 350 - j[1], 28, j[1], off, 5); c.Box(332 + j[0], 400 - l, 28, l, off, 5); } c.Box(324, 350, 276, 5, H.Ink);
        // health: a stove
        c.Box(290, 410, 14, 62, off); c.Box(252, 470, 90, 98, off, 7); c.Box(268, 496, 58, 44, H.Ink, 5); c.Shape("M297 502c12 12 14 32 0 36c-14-4-12-20 0-36Z", H.Coral); c.Box(260, 568, 9, 8, off); c.Box(325, 568, 9, 8, off);
        // safety: a window, open while there's a weak spot
        double o = v[6]; c.Box(420, 490, 62, 56, H.Sky); c.Line("M451 490V546", H.Cream, 4); c.Box(414, 546, 74, 6, H.Cream);
        if (o > 0.01) c.Shape(Pencil.F("M420 490l{0:0.#} {1:0.#}v{2:0.#}l{3:0.#} {4:0.#}Z", -16 * o, 12 * o, 56 - 4 * o, 16 * o, -7 * o), H.Cream); if (o < 0.4) { c.Line("M420 490H482V546H420ZM451 490V546", H.Cream, 4); c.Box(446, 512, 10, 14, H.Coral, 2); }
        c.Box(572, 462, 54, 114, H.Ink); c.Dot(582, 522, 4, H.Coral);
        c.Back(3);
    }

    // On its way to another room it hops.
    void DrawCat(Pencil c, double sw, double sh, double t) { Step(); var f = Fit(sw, sh); var v = now; double p = v[7] - Math.Floor(v[7]); c.At(f[1], f[2]); c.Scale(f[0]); c.At(5, 54); c.Cat(v[8], v[9] - 46 * Math.Sin(Math.PI * p), LiveCat.Pose, to[Math.Max(0, seat)] > 0.5 ? H.Ink : H.Cream, seat == 2); c.Back(3); }
}

// The border around a thing. Under the pointer: thin. Chosen in a picture: thick. With the keyboard: two lines. Buttons in the bar are filled when they're chosen, so they need none.
class Edge : FrameworkElement
{
    readonly Geometry shape; readonly bool plain; public bool Over, Chosen, Keys; // plain: one line in the colour of the text, for the bar on top. Else a light line on a dark one, to be seen on every wall
    public Edge(Geometry g, bool plain) { shape = g; this.plain = plain; IsHitTestVisible = false; }
    static void Line(DrawingContext d, Geometry g, Color c, double w) { var p = new Pen(H.B(c), w) { LineJoin = PenLineJoin.Round }; p.Freeze(); d.DrawGeometry(null, p, g); }
    protected override void OnRender(DrawingContext d)
    {
        Color a = Colours.Light ? H.Ink : H.Cream, b = Colours.Light ? H.Cream : H.Ink; double w = Chosen ? 4.5 : 2;
        if (Keys) { Line(d, shape, a, 9); Line(d, shape, b, 5); Line(d, shape, a, 1.5); } else if (Chosen || Over) { if (plain) { if (!Chosen) Line(d, shape, a, 2); } else { Line(d, shape, H.Ink, w + 3.5); Line(d, shape, H.Cream, w); } }
    }
}

// Something to press in a picture: a border follows the pointer, and a small note says what it is and what a press does. Screen readers hear the same words.
public class Thing : Button
{
    readonly Edge edge; public readonly string Key, Title, Value, Does;
    static readonly ControlTemplate bare = new ControlTemplate(typeof(Button)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) };

    public Thing(string key, string name, string value, string does, Geometry shape, UIElement inside, Action act, bool chosen = false, bool plain = false)
    {
        Key = key; Title = name; Value = value; Does = does; Template = bare; FocusVisualStyle = null; Cursor = act == null ? Cursors.Arrow : Cursors.Hand; Padding = new Thickness(0); Focusable = act != null;
        AutomationProperties.SetAutomationId(this, "House" + key); AutomationProperties.SetName(this, value == "" ? name : name + ", " + value); AutomationProperties.SetHelpText(this, does); if (chosen) AutomationProperties.SetItemStatus(this, "Chosen");
        edge = new Edge(shape, plain) { Chosen = chosen }; var g = new Grid(); g.Children.Add(new System.Windows.Shapes.Path { Data = shape, Fill = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top });
        if (inside != null) { inside.IsHitTestVisible = false; g.Children.Add(inside); } g.Children.Add(edge); Content = g; if (act != null) Click += delegate { Tip.Hide(); act(); };
        MouseEnter += delegate { edge.Over = true; edge.InvalidateVisual(); Tip.Soon(this); }; MouseLeave += delegate { edge.Over = false; edge.InvalidateVisual(); Tip.Hide(); };
        GotKeyboardFocus += delegate { edge.Keys = InputManager.Current.MostRecentInputDevice is KeyboardDevice; edge.InvalidateVisual(); if (edge.Keys) Tip.Show(this); }; LostKeyboardFocus += delegate { edge.Keys = false; edge.InvalidateVisual(); Tip.Hide(); };
        PreviewMouseDown += delegate { if (edge.Keys) { edge.Keys = false; edge.InvalidateVisual(); } }; Unloaded += delegate { Tip.Gone(this); }; // a click takes the keyboard's border away
    }

    public static Geometry Round(double w, double h, double r, double grow = 0) { var g = new RectangleGeometry(new Rect(-grow, -grow, w + 2 * grow, h + 2 * grow), r, r); g.Freeze(); return g; }
}

// The note next to a thing: under it, else above it, else inside at its bottom. Never outside the window.
public static class Tip
{
    static Canvas layer; static Thing on; static readonly DispatcherTimer wait = new DispatcherTimer { Interval = TimeSpan.FromSeconds(0.3) };
    public static void SetUp(Canvas c) { layer = c; wait.Tick += delegate { wait.Stop(); if (on != null && on.IsMouseOver) Show(on); }; }
    public static void Soon(Thing t) { Hide(); on = t; wait.Start(); }
    public static void Hide() { wait.Stop(); on = null; if (layer != null) layer.Children.Clear(); }
    public static void Gone(Thing t) { if (on == t) Hide(); }

    public static void Show(Thing t)
    {
        Hide(); if (layer == null || !t.IsVisible || !House.On) return; on = t; Rect r; try { r = t.TransformToVisual(layer).TransformBounds(new Rect(t.RenderSize)); } catch (InvalidOperationException) { return; }
        Brush ink = H.B(Colours.Light ? H.Cream : H.Ink), back = H.B(Colours.Light ? H.Ink : H.Cream); var rows = new StackPanel(); var top = new TextBlock { FontSize = 12.5, Foreground = ink }; top.Inlines.Add(new System.Windows.Documents.Run(t.Title) { FontWeight = FontWeights.SemiBold }); if (t.Value != "") top.Inlines.Add(new System.Windows.Documents.Run("   " + t.Value)); rows.Children.Add(top);
        if (t.Does != "") rows.Children.Add(new TextBlock { Text = t.Does, FontSize = 12.5, Foreground = ink, Opacity = 0.85, Margin = new Thickness(0, 2, 0, 0), TextWrapping = TextWrapping.Wrap });
        var note = new Border { Background = back, BorderBrush = ink, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(7), Padding = new Thickness(11, 7, 11, 8), MaxWidth = 380, Child = rows }; note.Measure(new Size(380, 400)); double w = note.DesiredSize.Width, h = note.DesiredSize.Height;
        double x = Math.Min(layer.ActualWidth - w - 8, Math.Max(8, r.X + r.Width / 2 - w / 2)), y = r.Bottom + 10 + h < layer.ActualHeight - 6 ? r.Bottom + 10 : r.Top - 10 - h > 6 ? r.Top - 10 - h : r.Bottom - h - 12;
        Canvas.SetLeft(note, x); Canvas.SetTop(note, y); layer.Children.Add(note);
    }
}

// Boxes in three stacks on the floor, the biggest at the bottom. The size of a box is its real share, but none gets too small to press.
public static class Pile
{
    public static List<Rect> Stack(IList<double> l, double w, double high, double least = 50, double gap = 7)
    {
        var wide = l.Count < 3 ? new[] { 0.6, 0.4 } : new[] { 0.45, 0.31, 0.24 }; var cols = wide.Select(x => (w - gap * (wide.Length - 1)) * x).ToArray(); double total = Math.Max(1, l.Sum()); var has = cols.Select(x => new List<int>()).ToArray(); var sum = new double[cols.Length]; var r = new Rect[l.Count];
        foreach (int i in Enumerable.Range(0, l.Count).OrderByDescending(x => l[x])) { int c = Enumerable.Range(0, cols.Length).OrderBy(x => sum[x] + l[i] / total / cols[x] + has[x].Count * 1e-6).First(); has[c].Add(i); sum[c] += l[i] / total / cols[c]; }
        double k = high / Math.Max(1e-9, sum.Max()); for (int c = 0; c < cols.Length; c++) foreach (int i in has[c]) k = Math.Min(k, cols[c] * 1.15 / Math.Max(1e-9, l[i] / total / cols[c]));
        Func<int, int, double> tall = (i, c) => Math.Max(least, l[i] / total / cols[c] * k);
        for (int n = 0; n < 60 && !Enumerable.Range(0, cols.Length).All(c => has[c].Sum(i => tall(i, c) + gap) <= high + gap); n++) k *= 0.94;
        double at = 0; for (int c = 0; c < cols.Length; c++) { double y = high; foreach (int i in has[c]) { double h = tall(i, c); r[i] = new Rect(at, y - h, cols[c], h); y -= h + gap; } at += cols[c] + gap; }
        return r.ToList();
    }
}
