// The board of the Safety page: a shield with the cat, and around it one part for each safety check. The parts stand where the parts of the health check stand,
// so both boards share their lines and names. The same picture is used on Windows and Mac. See make.sh.
using System; using System.Collections.Generic; using System.Linq;

static partial class Render {
    // A flat piece of any shape, seen upright in the picture: u goes right, v goes up. Its corners are round.
    static void Piece(double x, double y, double z, double h, double r, double e, Mat m, int part, params double[] p) {
        double q = Math.Sqrt(0.5); int n = p.Length / 2; Action<double, double> disc = (u, v) => Cyl(x + (u - v) * q, y + (-u - v) * q, z, r, h, e, m, part);
        Func<double, double, bool> inside = (u, v) => { bool c = false; for (int i = 0, j = n - 1; i < n; j = i++) if (p[i * 2 + 1] > v != p[j * 2 + 1] > v && u < (p[j * 2] - p[i * 2]) * (v - p[i * 2 + 1]) / (p[j * 2 + 1] - p[i * 2 + 1]) + p[i * 2]) c = !c; return c; };
        for (int i = 0; i < n; i++) { int j = (i + 1) % n; double du = p[j * 2] - p[i * 2], dv = p[j * 2 + 1] - p[i * 2 + 1]; int k = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(du * du + dv * dv) / (r * 0.35))); for (int s = 0; s < k; s++) disc(p[i * 2] + du * s / k, p[i * 2 + 1] + dv * s / k); }
        double g = r * 0.9; for (double u = -3; u < 3; u += g) for (double v = -3; v < 3; v += g) if (inside(u, v)) disc(u, v); }
    static double[] Oval(double w, double h) { return Enumerable.Range(0, 28).SelectMany(i => new[] { w * Math.Cos(i * Math.PI / 14), h * Math.Sin(i * Math.PI / 14) }).ToArray(); }

    static void SafetyBoard() {
        all = new List<Prim>(); Mats(); double q = Math.Sqrt(0.5); var floor = light ? M(C(0.80, 0.84, 0.95), 0.35, 0, true) : M(C(0.13, 0.16, 0.30), 0.38, 0, true); if (light) board = M(C(0.42, 0.49, 0.77), 0.35, 0.05);
        Func<double, double, double, double, double, V> at = (x, y, z, u, v) => new V(x + (u - v) * q, y + (-u - v) * q, z);
        Round(5, 5, -0.95, 10.7, 10.7, 0.62, 1.5, 0.16, chassis); Rim(5, 5, -0.2, 10.4, 10.4, 1.35, 0.17, chassis); Round(5, 5, -0.36, 10.3, 10.3, 0.2, 1.3, 0.03, floor);
        foreach (int a in new[] { 0, 1 }) foreach (int b in new[] { 0, 1 }) { Cyl(0.75 + a * 8.5, 0.75 + b * 8.5, -0.17, 0.17, 0.08, 0.03, metal); Cyl(0.75 + a * 8.5, 0.75 + b * 8.5, -0.1, 0.07, 0.02, 0.008, dark); }
        // one round board under the shield, with lines to every part
        Cyl(5, 5, -0.16, 2.75, 0.16, 0.04, board); Round(5, 5, -0.16, 9.2, 1.5, 0.16, 0.35, 0.04, board); Round(5, 5, -0.16, 1.5, 9.2, 0.16, 0.35, 0.04, board);
        for (int i = 0; i < 4; i++) { double k = i * 0.16; Trace(3.1, 4.76 + k, 1.9, 4.76 + k, 1.5, 5.1 + k * 0.6, 0.7, 5.1 + k * 0.6); Trace(6.9, 4.76 + k, 8.1, 4.76 + k, 8.4, 5.0 + k * 0.6, 9.2, 5.0 + k * 0.6); Trace(4.76 + k, 3.1, 4.76 + k, 1.9, 5.0 + k * 0.6, 1.5, 5.0 + k * 0.6, 0.7); Trace(4.76 + k, 6.9, 4.76 + k, 7.4); }

        // 0 the safety check: the shield, with the cat
        Func<double, double[]> shield = s => new[] { 0, 1.55, 0.62, 1.28, 1.28, 1.16, 1.26, 0.2, 1.02, -0.5, 0.58, -1.08, 0, -1.5, -0.58, -1.08, -1.02, -0.5, -1.26, 0.2, -1.28, 1.16, -0.62, 1.28 }.Select(c => c * s).ToArray();
        Piece(5, 5, 0, 0.4, 0.28, 0.1, metal, 0, shield(1.08)); Piece(5, 5, 0.36, 0.34, 0.24, 0.1, acc, 0, shield(0.92));
        for (int s = -1; s <= 1; s += 2) { V e = at(5, 5, 0, s * 0.22, 0.05), ear = at(5, 5, 0, s * 0.4, 0.58), eye = at(5, 5, 0, s * 0.28, 0.07); Cyl(e.x, e.y, 0.66, 0.56, 0.1, 0.035, soft, 0); Box(ear.x, ear.y, 0.66, 0.5, 0.5, 0.1, 0.025, soft, 0, s * 8); Box(eye.x, eye.y, 0.745, 0.32, 0.16, 0.03, 0.012, dark, 0, 45); } { V nose = at(5, 5, 0, 0, -0.18); Cyl(nose.x, nose.y, 0.745, 0.06, 0.03, 0.01, acc, 0); }

        // 1 camera and microphone: a camera that looks at you
        { double x = 7.85, y = 2.15; Round(x, y, -0.16, 2.9, 2.9, 0.24, 0.5, 0.07, grey, 1); Cyl(x, y, 0.06, 0.8, 0.14, 0.05, metal, 1); Cyl(x, y, 0.18, 0.2, 0.3, 0.04, metal, 1); Box(x, y, 0.42, 2.15, 0.95, 1.4, 0.24, acc, 1, -45);
          V f = new V(q, q, 0); Action<double, double, double, Mat, double, double> front = (u, z, r, m, from, h) => { var c = Cyl(0, 0, 0, r, h, Math.Min(0.05, h * 0.4), m, 1); c.P = new V(x + u * q, y - u * q, z) + f * (from + h / 2); Axis(c, f); };
          front(0, 1.12, 0.52, metal, 0.44, 0.16); front(0, 1.12, 0.41, chip, 0.56, 0.08); front(0, 1.12, 0.2, acc, 0.62, 0.05); front(0.1, 1.24, 0.06, soft, 0.665, 0.02); front(0.82, 1.52, 0.075, soft, 0.46, 0.04); for (int i = 0; i < 3; i++) front(-0.84, 0.86 + i * 0.16, 0.045, dark, 0.46, 0.03); }

        // 2 Wi-Fi: its sign on a round key
        { double x = 2.1, y = 2.1; Round(x, y, -0.16, 2.75, 2.75, 0.24, 0.55, 0.07, grey, 2); Rim(x, y, 0.12, 2.36, 2.36, 0.45, 0.085, acc, 2); Round(x, y, 0.05, 2.25, 2.25, 0.5, 0.42, 0.13, chip, 2); V o = at(x, y, 0.58, 0, -0.62); Cyl(o.x, o.y, 0.52, 0.17, 0.16, 0.06, acc, 2);
          foreach (double r in new[] { 0.5, 0.88, 1.26 }) { var a = Ring(o.x, o.y, 0.59, r, 0.095, acc, 2, 0.78); a.Y = new V(1, 1, 0).N; a.X = new V(1, -1, 0).N; a.Bound(); } }

        // 3 extensions: a piece of a puzzle
        { double x = 1.95, y = 8.1; Round(x, y, -0.16, 2.9, 2.9, 0.24, 0.5, 0.07, grey, 3); var o = new List<double> { -0.7, 0.62, 0.66, 0.62, 0.66, -0.74 }; const double w = 0.36; // two sides are straight, the other two have a round notch
          Action<double, double, double> notch = (cu, cv, from) => { for (int i = 0; i <= 14; i++) { double a = (from + i * 280.0 / 14) * Math.PI / 180; o.Add(cu + w * Math.Cos(a)); o.Add(cv + w * Math.Sin(a)); } };
          notch(-0.02, -0.5, -50); o.Add(-0.7); o.Add(-0.74); notch(-0.46, -0.06, 220 - 360); Piece(x, y, 0.06, 0.55, 0.1, 0.07, acc, 3, o.ToArray()); foreach (var k in new[] { at(x, y, 0, -0.02, 0.86), at(x, y, 0, 0.9, -0.06) }) Cyl(k.x, k.y, 0.06, 0.3, 0.55, 0.07, acc, 3); }

        // 4 weak spots: an open lock
        { double x = 5.05, y = 8.55; Round(x, y, -0.16, 3.3, 2.5, 0.2, 0.4, 0.06, grey, 4); Piece(x, y, 0.02, 0.62, 0.18, 0.09, acc, 4, -0.78, -0.72, 0.78, -0.72, 0.78, 0.22, -0.78, 0.22); V k = at(x, y, 0, 0, -0.18), k2 = at(x, y, 0.65, 0, -0.5); Cyl(k.x, k.y, 0.62, 0.16, 0.04, 0.015, dark, 4); Cap(new V(k.x, k.y, 0.63), new V(k2.x, k2.y, 0.63), 0.07, dark, 4);
          V o = at(x, y, 0.34, -0.36, 0.78); var a = Ring(o.x, o.y, 0.34, 0.5, 0.13, metal, 4, Math.PI / 2); a.Y = new V(1, 1, 0).N; a.X = new V(1, -1, 0).N; a.Bound(); Cap(at(x, y, 0.34, 0.14, 0.78), at(x, y, 0.34, 0.14, 0.2), 0.13, metal, 4); Cap(at(x, y, 0.34, -0.86, 0.78), at(x, y, 0.34, -0.86, 0.62), 0.13, metal, 4); }

        // 5 viruses: a beetle under a lens
        { double x = 8.4, y = 6.75; Round(x, y, -0.16, 2.6, 3.1, 0.24, 0.45, 0.07, grey, 5); Piece(x, y, 0.2, 0.42, 0.2, 0.17, acc, 5, Oval(0.42, 0.6)); { V h = at(x, y, 0, 0, 0.84); Cyl(h.x, h.y, 0.2, 0.3, 0.32, 0.13, chip, 5); } Cap(at(x, y, 0.61, 0, 0.62), at(x, y, 0.61, 0, -0.68), 0.035, dark, 5);
          foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) { double v = 0.42 - i * 0.42; V knee = at(x, y, 0.42, s * 0.86, v + 0.1 - i * 0.08); Cap(at(x, y, 0.3, s * 0.5, v), knee, 0.05, chip, 5); Cap(knee, at(x, y, 0.13, s * 1.02, v - 0.12 - i * 0.06), 0.05, chip, 5); } Cap(at(x, y, 0.4, s * 0.12, 1.02), at(x, y, 0.5, s * 0.34, 1.3), 0.035, chip, 5); foreach (double v in new[] { 0.22, -0.26 }) { V d = at(x, y, 0, s * 0.3, v); Cyl(d.x, d.y, 0.6, 0.1, 0.035, 0.012, dark, 5); } } }

        foreach (var c in new[] { new[] { 4.6, 0.95, 0.5, 0.3 }, new[] { 5.75, 0.95, 0.3, 0.45 }, new[] { 0.95, 4.65, 0.45, 0.3 }, new[] { 0.95, 5.75, 0.3, 0.45 }, new[] { 9.1, 4.6, 0.5, 0.3 } }) Box(c[0], c[1], 0, c[2], c[3], 0.16, 0.04, chip); }
}
