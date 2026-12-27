// The moving picture of the health check: the inside of the device, and a broom that goes to each part while it's being checked.
// Everything is drawn here, so there are no picture files. The parts only light up when the real check of that part starts or ends.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

// Small movements. All of them are skipped when motion is off in Broom's settings or in Windows.
public static class Motion
{
    public static bool Wanted = true;
    public static bool On { get { return Wanted && SystemParameters.ClientAreaAnimation; } }

    public static void To(IAnimatable what, DependencyProperty p, double value, double seconds)
    {
        if (!On) { what.BeginAnimation(p, null); ((DependencyObject)what).SetValue(p, value); return; }
        what.BeginAnimation(p, new DoubleAnimation(value, TimeSpan.FromSeconds(seconds)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    public static void Swing(IAnimatable what, DependencyProperty p, double from, double to, double seconds)
    {
        if (On) what.BeginAnimation(p, new DoubleAnimation(from, to, TimeSpan.FromSeconds(seconds)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
    }

    // The panel on top: the page behind it goes dim, and the card comes up a little.
    public static void Open(UIElement sheet, FrameworkElement card)
    {
        if (!On) return;
        var t = new TranslateTransform(); card.RenderTransform = t; var move = new DoubleAnimation(14, 0, TimeSpan.FromSeconds(0.2)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }; move.Completed += delegate { Rings(card); }; t.BeginAnimation(TranslateTransform.YProperty, move);
        sheet.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.14)) { FillBehavior = FillBehavior.Stop });
    }

    // The ring around the chosen button is drawn on its own layer, and stays behind when only a picture of the page moves.
    static void Rings(FrameworkElement moved) { var layer = System.Windows.Documents.AdornerLayer.GetAdornerLayer(moved); if (layer != null) layer.Update(); }

    // A page that comes into view.
    public static void Enter(FrameworkElement page)
    {
        if (!On) return;
        var t = new TranslateTransform(); page.RenderTransform = t;
        var move = new DoubleAnimation(10, 0, TimeSpan.FromSeconds(0.22)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }; move.Completed += delegate { Rings(page); }; t.BeginAnimation(TranslateTransform.YProperty, move);
        page.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.2, 1, TimeSpan.FromSeconds(0.18)) { FillBehavior = FillBehavior.Stop });
    }
}

public class Scene
{
    class Part
    {
        public int Mask; public Point At; public string State = "off"; public Canvas Look = new Canvas(), Done = new Canvas(); public TextBlock Name, Value; public Ellipse Dot, Halo, Glow; public ScaleTransform Wide = new ScaleTransform(1, 1);
    }

    // The pictures are made by art\Render.cs: 590 x 400 at double size, with the far corner of the board at 295, 40.
    const double U = 31, CX = 480, CY = 72, W = 590, H = 400, Left = CX - 295, Top = CY - 40;

    readonly Window win; readonly Canvas board = new Canvas { Width = 960, Height = 462, UseLayoutRounding = false }, under = new Canvas();
    readonly Dictionary<string, Part> parts = new Dictionary<string, Part>();
    readonly string set; readonly bool names; // set: "" for the device, "safe-" for the board of the Safety room. names: with the names of the parts around it, as in Classic
    readonly RotateTransform spin = new RotateTransform(), swish = new RotateTransform(0, 46, -64);
    readonly TranslateTransform walk = new TranslateTransform(480, 60), sweep = new TranslateTransform(-1, 0);
    readonly System.Windows.Shapes.Rectangle shine; readonly Image broom; bool light, loaded, house;

    static Point P(double x, double y, double z) { return new Point(CX + (x - y) * 0.866 * U, CY + (x + y) * 0.5 * U - z * U); }

    public Scene(Window w, Viewbox holder, string set = "", bool names = true)
    {
        win = w; this.set = set; this.names = names;
        var glow = new Ellipse { Width = 820, Height = 430, IsHitTestVisible = false }; glow.SetResourceReference(Shape.FillProperty, "SceneGlow"); Canvas.SetLeft(glow, 70); Canvas.SetTop(glow, 30); if (names) board.Children.Add(glow); board.Children.Add(under);
        if (set != "") { Add("check", "", 0, P(5.75, 4.25, 0.72)); Add("uses", "", 1, P(7.85, 2.15, 1.22)); Add("wifi", "", 2, P(1.25, 2.95, 0.6)); Add("extensions", "", 3, P(2, 8.25, 0.9)); Add("weak", "", 4, P(5.3, 8.55, 0.95)); Add("virus", "", 5, P(8.45, 6.35, 0.6)); }
        else { Add("Slow", "Speed", 0, P(5.75, 4.25, 0.72)); Add("Fan", "Heat", 1, P(7.85, 2.15, 0.72)); Add("Start", "Startup", 2, P(1.25, 2.95, 0.6)); Add("Junk", "Temporary files", 3, P(2, 8.25, 0.9)); Add("Battery", ThisPc.Desktop ? "Power" : "Battery", 4, P(5.3, 8.55, 0.85)); Add("Storage", "Storage", 5, P(8.45, 6.35, 0.6)); }
        var band = new LinearGradientBrush { StartPoint = new Point(0, 0.2), EndPoint = new Point(1, 0.8), RelativeTransform = sweep }; foreach (var g in new[] { new[] { 0.38, 0 }, new[] { 0.5, 1 }, new[] { 0.62, 0 } }) band.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(g[1] * 70), 255, 255, 255), g[0]));
        shine = new System.Windows.Shapes.Rectangle { Width = W, Height = H, Fill = band, IsHitTestVisible = false, Opacity = 0 }; Canvas.SetLeft(shine, Left); Canvas.SetTop(shine, Top); board.Children.Add(shine);
        if (names) { Label("Start", 335, 62, true); Label("Junk", 236, 146, true); Label("Battery", 290, 408, true); Label("Slow", 640, 62, false); Label("Fan", 735, 146, false); Label("Storage", 672, 408, false); }
        broom = new Image { Width = 130, Height = 136, IsHitTestVisible = false }; var t = new TransformGroup(); t.Children.Add(new TranslateTransform(-40, -112)); t.Children.Add(swish); t.Children.Add(walk); broom.RenderTransform = t; board.Children.Add(broom);
        if (names) holder.Child = board; else { board.Margin = new Thickness(-Left, -Top, Left + W - board.Width, Top + H - board.Height); holder.Child = new Grid { Width = W, Height = H, Children = { board } }; } Reset();
    }

    void Add(string key, string name, int mask, Point at)
    {
        var p = new Part { At = at, Mask = mask, Name = new TextBlock { Text = name, FontSize = 15, FontWeight = FontWeights.SemiBold }, Value = new TextBlock { FontSize = 15, FontWeight = FontWeights.SemiBold } }; parts[key] = p;
        p.Glow = new Ellipse { Width = 300, Height = 190, IsHitTestVisible = false, Opacity = 0 }; Canvas.SetLeft(p.Glow, at.X - 150); Canvas.SetTop(p.Glow, at.Y - 80); board.Children.Add(p.Done); board.Children.Add(p.Look); board.Children.Add(p.Glow);
    }

    // The name of a part, with a line to it.
    void Label(string key, double edge, double y, bool leftSide)
    {
        var p = parts[key]; double mid = (edge + p.At.X) / 2;
        var line = new Path { StrokeThickness = 1.5, Opacity = 0.6, Data = new PathGeometry(new[] { new PathFigure(new Point(edge, y), new[] { new BezierSegment(new Point(mid, y), new Point(p.At.X, (y + p.At.Y) / 2), p.At, true) }, false) }) }; line.SetResourceReference(Shape.StrokeProperty, "Soft"); board.Children.Add(line);
        p.Halo = new Ellipse { Width = 28, Height = 28, Fill = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)), RenderTransform = p.Wide, RenderTransformOrigin = new Point(0.5, 0.5) }; Canvas.SetLeft(p.Halo, p.At.X - 14); Canvas.SetTop(p.Halo, p.At.Y - 14); board.Children.Add(p.Halo);
        p.Dot = new Ellipse { Width = 15, Height = 15, StrokeThickness = 3.5, Stroke = Brushes.White }; Canvas.SetLeft(p.Dot, p.At.X - 7.5); Canvas.SetTop(p.Dot, p.At.Y - 7.5); board.Children.Add(p.Dot);
        var words = new StackPanel { Orientation = Orientation.Horizontal }; words.Children.Add(p.Name); words.Children.Add(p.Value);
        var pill = new Border { CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1), Padding = new Thickness(15, 7, 15, 8), Child = words }; pill.SetResourceReference(Border.BackgroundProperty, "Panel"); pill.SetResourceReference(Border.BorderBrushProperty, "Line");
        Canvas.SetTop(pill, y - 18); if (leftSide) Canvas.SetRight(pill, board.Width - edge); else Canvas.SetLeft(pill, edge); board.Children.Add(pill);
    }

    // ---- the pictures

    // In House the metal and the board are violet. The parts keep the colours of their results.
    static byte[] Violet(byte[] a)
    {
        double c = Math.Cos(0.28), s = Math.Sin(0.28); // the usual way to turn all colours, with the brightness kept
        double[] m = { 0.213 + c * 0.787 - s * 0.213, 0.715 - c * 0.715 - s * 0.715, 0.072 - c * 0.072 + s * 0.928, 0.213 - c * 0.213 + s * 0.143, 0.715 + c * 0.285 + s * 0.140, 0.072 - c * 0.072 - s * 0.283, 0.213 - c * 0.213 - s * 0.787, 0.715 - c * 0.715 + s * 0.715, 0.072 + c * 0.928 + s * 0.072 };
        for (int i = 0; i < a.Length; i += 4) { double b = a[i], g = a[i + 1], r = a[i + 2]; a[i + 2] = Byte(m[0] * r + m[1] * g + m[2] * b); a[i + 1] = Byte(m[3] * r + m[4] * g + m[5] * b); a[i] = Byte(m[6] * r + m[7] * g + m[8] * b); } return a;
    }
    static byte Byte(double x) { return (byte)(x < 0 ? 0 : x > 255 ? 255 : x); }

    static BitmapSource Read(string name)
    {
        using (var s = typeof(Scene).Assembly.GetManifestResourceStream(name)) { var b = BitmapDecoder.Create(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0]; return new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0); }
    }

    // One picture as plain colours. A PC without a battery has a power supply in its place: the desk-* pictures hold only that corner, and go over the others.
    static byte[] Colour(string name)
    {
        var b = Read(name); var a = Bytes(b); if (!ThisPc.Desktop || typeof(Scene).Assembly.GetManifestResourceInfo("desk-" + name) == null) return a;
        var d = Read("desk-" + name); var o = Bytes(d); for (int y = 0; y < d.PixelHeight; y++) Buffer.BlockCopy(o, y * d.PixelWidth * 4, a, ((y + 310) * b.PixelWidth + 200) * 4, d.PixelWidth * 4); return a;
    }

    static byte[] Bytes(BitmapSource b) { var a = new byte[b.PixelWidth * b.PixelHeight * 4]; b.CopyPixels(a, b.PixelWidth * 4, 0); return a; }

    // The colours of one picture with the see-through part of another, cut to what can be seen.
    static Image Cut(byte[] colour, byte[] mask, int w, int h)
    {
        int x0 = w, y0 = h, x1 = -1, y1 = -1; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (mask[(y * w + x) * 4 + 3] > 2) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        int cw = x1 - x0 + 1, ch = y1 - y0 + 1; var o = new byte[cw * ch * 4];
        for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) { int i = ((y + y0) * w + x + x0) * 4, j = (y * cw + x) * 4, a = mask[i + 3]; o[j] = (byte)(colour[i] * a / 255); o[j + 1] = (byte)(colour[i + 1] * a / 255); o[j + 2] = (byte)(colour[i + 2] * a / 255); o[j + 3] = (byte)a; }
        var b = BitmapSource.Create(cw, ch, 96, 96, PixelFormats.Pbgra32, null, o, cw * 4); b.Freeze(); return Place(b, Left + x0 * W / w, Top + y0 * H / h, cw * W / w, ch * H / h);
    }

    static Image Place(ImageSource b, double x, double y, double w, double h) { var i = new Image { Source = b, Width = w, Height = h, Stretch = Stretch.Fill, IsHitTestVisible = false }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); Canvas.SetLeft(i, x); Canvas.SetTop(i, y); return i; }

    static EllipseGeometry Disc(double z, double r) { return new EllipseGeometry(P(7.85, 2.15, z), r * U * 1.2247, r * U * 0.7071); }

    // The fan again, with blades that turn and the hub standing still on top.
    void Fan(Canvas c, string state, byte[] colour, byte[] alpha, int w, int h)
    {
        var o = P(7.85, 2.15, 0.45); var m = new Matrix(0.866 * U, 0.5 * U, -0.866 * U, 0.5 * U, o.X, o.Y); var back = m; back.Invert();
        var turn = new TransformGroup(); turn.Children.Add(new MatrixTransform(back)); turn.Children.Add(spin); turn.Children.Add(new MatrixTransform(m));
        var blades = new Canvas { Clip = Disc(0.45, 1.36), RenderTransform = turn }; var turned = Read("fan-" + (light ? "light-" : "dark-") + state + ".jpg"); if (House.On && state == "off") turned = BitmapSource.Create(turned.PixelWidth, turned.PixelHeight, 96, 96, PixelFormats.Bgra32, null, Violet(Bytes(turned)), turned.PixelWidth * 4); blades.Children.Add(Place(turned, Left + 375, Top + 130, 150, 100)); c.Children.Add(blades);
        var hub = new Canvas { Clip = new CombinedGeometry(GeometryCombineMode.Union, Disc(0.68, 0.45), Disc(0.44, 0.45)) }; hub.Children.Add(Cut(colour, alpha, w, h)); c.Children.Add(hub);
    }

    public void Theme()
    {
        if (loaded && light == Colours.Light && house == House.On) return; house = House.On;
        light = Colours.Light; loaded = true; string theme = set + (light ? "light-" : "dark-"); var seen = Read(set + "alpha.png"); int w = seen.PixelWidth, h = seen.PixelHeight; byte[] alpha = Bytes(seen), off = Colour(theme + "off.jpg"); if (house) off = Violet(off);
        under.Children.Clear(); under.Children.Add(Cut(off, alpha, w, h)); if (set == "") Fan(under, "off", off, alpha, w, h);
        shine.OpacityMask = new ImageBrush(seen); if (broom.Source == null) { broom.Source = Read("broom.png"); RenderOptions.SetBitmapScalingMode(broom, BitmapScalingMode.HighQuality); }
        var lit = new[] { "busy", "good", "care", "warn" }.ToDictionary(x => x, x => Colour(theme + x + ".jpg"));
        foreach (var p in parts) { p.Value.Look.Children.Clear(); p.Value.Done.Children.Clear(); byte[] mask = Colour(set + "mask" + p.Value.Mask + ".png"); foreach (var l in lit) { var c = new Canvas { Tag = l.Key, Visibility = Visibility.Collapsed }; c.Children.Add(Cut(l.Value, mask, w, h)); if (p.Key == "Fan") Fan(c, l.Key, l.Value, alpha, w, h); if (l.Key == "busy") { c.Visibility = Visibility.Visible; p.Value.Look.Children.Add(c); } else p.Value.Done.Children.Add(c); } Show(p.Value); }
    }

    void Show(Part p) { foreach (Canvas c in p.Done.Children) c.Visibility = (string)c.Tag == p.State ? Visibility.Visible : Visibility.Collapsed; string n = p.State == "busy" ? "Main" : p.State == "warn" ? "Warn" : p.State == "care" ? "Care" : p.State == "good" ? "Good" : "Soft"; if (p.Dot != null) p.Dot.SetResourceReference(Shape.FillProperty, n); var k = ((SolidColorBrush)win.FindResource(n)).Color; p.Glow.Fill = new RadialGradientBrush(Color.FromArgb((byte)(light ? 70 : 95), k.R, k.G, k.B), Color.FromArgb(0, k.R, k.G, k.B)); }

    public void Reset()
    {
        foreach (var p in parts.Values)
        {
            foreach (UIElement e in new UIElement[] { p.Look, p.Done, p.Glow }) { e.BeginAnimation(UIElement.OpacityProperty, null); e.Opacity = 0; } p.State = "off"; Show(p);
            Colours.Paint(p.Name, "Soft"); p.Value.Text = ""; p.Wide.BeginAnimation(ScaleTransform.ScaleXProperty, null); p.Wide.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        }
        broom.Visibility = Visibility.Collapsed;
    }

    public void Begin()
    {
        Theme(); Reset(); if (!Motion.On) return;
        broom.Visibility = Visibility.Visible; broom.BeginAnimation(UIElement.OpacityProperty, null); broom.Opacity = 1; Motion.Swing(swish, RotateTransform.AngleProperty, -12, 10, 0.22);
        spin.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.1)) { RepeatBehavior = RepeatBehavior.Forever });
        Motion.To(shine, UIElement.OpacityProperty, 1, 0.3); sweep.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-0.9, 0.9, TimeSpan.FromSeconds(1.7)) { RepeatBehavior = RepeatBehavior.Forever });
    }

    // Broom starts on this part.
    public void Look(string key)
    {
        var p = parts[key]; p.State = "busy"; Show(p); Colours.Paint(p.Name, "Cream");
        if (!Motion.On) { p.Look.Opacity = p.Glow.Opacity = 1; return; }
        Motion.To(p.Look, UIElement.OpacityProperty, 1, 0.25); Motion.Swing(p.Glow, UIElement.OpacityProperty, 0.35, 1, 0.4); Motion.Swing(p.Wide, ScaleTransform.ScaleXProperty, 1, 1.5, 0.4); Motion.Swing(p.Wide, ScaleTransform.ScaleYProperty, 1, 1.5, 0.4);
        Motion.To(walk, TranslateTransform.XProperty, p.At.X + 4, 0.4); Motion.To(walk, TranslateTransform.YProperty, p.At.Y - 6, 0.4);
    }

    // This part is done. Called again at the end, when everything together gives the final answer.
    public void Found(string key, string value, int level)
    {
        var p = parts[key]; p.State = Colours.Of(level).ToLowerInvariant(); Show(p); Colours.Paint(p.Name, "Cream"); Colours.Paint(p.Value, Colours.Of(level)); p.Value.Text = "  " + value;
        p.Done.BeginAnimation(UIElement.OpacityProperty, null); p.Done.Opacity = 1; Motion.To(p.Look, UIElement.OpacityProperty, 0, 0.45); Motion.To(p.Glow, UIElement.OpacityProperty, names ? 0.6 : 0, 0.4); Motion.To(p.Wide, ScaleTransform.ScaleXProperty, 1, 0.3); Motion.To(p.Wide, ScaleTransform.ScaleYProperty, 1, 0.3);
    }

    public void End()
    {
        swish.BeginAnimation(RotateTransform.AngleProperty, null); double now = spin.Angle % 360; spin.BeginAnimation(RotateTransform.AngleProperty, null); spin.Angle = now;
        if (Motion.On) Motion.To(spin, RotateTransform.AngleProperty, now + 300, 1.6); // it slows down by itself
        foreach (var p in parts.Values.Where(x => x.State == "busy")) { Motion.To(p.Look, UIElement.OpacityProperty, 0, 0.3); Motion.To(p.Glow, UIElement.OpacityProperty, 0, 0.3); Motion.To(p.Wide, ScaleTransform.ScaleXProperty, 1, 0.3); Motion.To(p.Wide, ScaleTransform.ScaleYProperty, 1, 0.3); } // cancelled halfway
        Motion.To(broom, UIElement.OpacityProperty, 0, 0.4); Motion.To(shine, UIElement.OpacityProperty, 0, 0.5); sweep.BeginAnimation(TranslateTransform.XProperty, null);
    }
}
