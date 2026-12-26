// Draws the board of the health check as a lit 3D picture (a small path tracer). Only needed when the picture itself changes.
// With "desk" as the fifth word it draws a PC without a battery. The desk-* files are the part of those pictures from 200, 310 to 640, 640: Scene.cs lays them over the others.
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Threading.Tasks;

struct V {
    public double x, y, z; public V(double a, double b, double c) { x = a; y = b; z = c; }
    public static V operator +(V a, V b) { return new V(a.x + b.x, a.y + b.y, a.z + b.z); } public static V operator -(V a, V b) { return new V(a.x - b.x, a.y - b.y, a.z - b.z); }
    public static V operator *(V a, double s) { return new V(a.x * s, a.y * s, a.z * s); } public static V operator *(V a, V b) { return new V(a.x * b.x, a.y * b.y, a.z * b.z); }
    public double Dot(V b) { return x * b.x + y * b.y + z * b.z; } public V Cross(V b) { return new V(y * b.z - z * b.y, z * b.x - x * b.z, x * b.y - y * b.x); }
    public double Len { get { return Math.Sqrt(x * x + y * y + z * z); } } public V N { get { double l = Len; return new V(x / l, y / l, z / l); } }
}
class Mat { public V C, Emit; public double Rough = 0.4, F0 = 0.04; public bool Metal, Glass; }
class Prim {
    public int Kind, Part = -1; public V P, X = new V(1, 0, 0), Y = new V(0, 1, 0), Z = new V(0, 0, 1), S, Lo, Hi; public double R; public Mat M;
    public void Bound() { V h = Kind == 0 ? new V(S.x + R, S.y + R, S.z + R) : Kind == 1 ? new V(S.x, S.x, S.y) : Kind == 2 ? new V(S.x + R, S.x + R, R) : new V(R, R, S.x + R);
        V e = new V(Math.Abs(X.x) * h.x + Math.Abs(Y.x) * h.y + Math.Abs(Z.x) * h.z, Math.Abs(X.y) * h.x + Math.Abs(Y.y) * h.y + Math.Abs(Z.y) * h.z, Math.Abs(X.z) * h.x + Math.Abs(Y.z) * h.y + Math.Abs(Z.z) * h.z); Lo = P - e; Hi = P + e; }
    double D(V p) {
        if (Kind == 1) { double a = Math.Sqrt(p.x * p.x + p.y * p.y) - S.x + R, b = Math.Abs(p.z) - S.y + R, m = Math.Max(a, 0), n = Math.Max(b, 0); return Math.Min(Math.Max(a, b), 0) + Math.Sqrt(m * m + n * n) - R; }
        if (S.y > 0) { double an = Math.Atan2(p.x, -p.y); if (Math.Abs(an) > S.y) { double s = p.x < 0 ? -S.y : S.y; V q = p - new V(Math.Sin(s) * S.x, -Math.Cos(s) * S.x, 0); return q.Len - R; } }
        double l = Math.Sqrt(p.x * p.x + p.y * p.y) - S.x; return Math.Sqrt(l * l + p.z * p.z) - R; }
    public double Hit(V wo, V wd, double best, out V n) {
        n = new V(); V r = wo - P; V o = new V(r.Dot(X), r.Dot(Y), r.Dot(Z)), d = new V(wd.Dot(X), wd.Dot(Y), wd.Dot(Z)); double t = -1; V m = new V();
        if (Kind == 0) { t = Box(o, d); if (t < 1e-5 || t >= best) return -1; V p = o + d * t; m = new V(Math.Sign(p.x) * Math.Max(Math.Abs(p.x) - S.x, 0), Math.Sign(p.y) * Math.Max(Math.Abs(p.y) - S.y, 0), Math.Sign(p.z) * Math.Max(Math.Abs(p.z) - S.z, 0)).N; }
        else if (Kind == 3) { double a = d.x * d.x + d.y * d.y, b = o.x * d.x + o.y * d.y, c = o.x * o.x + o.y * o.y - R * R, h = b * b - a * c; if (h < 0) return -1; t = (-b - Math.Sqrt(h)) / Math.Max(a, 1e-12); double z = o.z + t * d.z;
            if (Math.Abs(z) > S.x) { V q = o - new V(0, 0, z > 0 ? S.x : -S.x); b = q.Dot(d); c = q.Dot(q) - R * R; h = b * b - c; if (h < 0) return -1; t = -b - Math.Sqrt(h); }
            if (t < 1e-5 || t >= best) return -1; V p = o + d * t; m = new V(p.x, p.y, p.z - Math.Max(-S.x, Math.Min(S.x, p.z))).N; }
        else { V hb = Kind == 1 ? new V(S.x, S.x, S.y) : new V(S.x + R, S.x + R, R); double a, b; if (!Slab(o, d, hb * -1, hb, out a, out b)) return -1; t = Math.Max(a, 0); if (t >= best) return -1; bool ok = false;
            for (int i = 0; i < 90 && t <= b; i++) { double q = D(o + d * t); if (q < 1.5e-4) { ok = true; break; } t += q; } if (!ok || t < 1e-5 || t >= best) return -1;
            V p = o + d * t; const double e = 1e-4; m = new V(D(p + new V(e, 0, 0)) - D(p - new V(e, 0, 0)), D(p + new V(0, e, 0)) - D(p - new V(0, e, 0)), D(p + new V(0, 0, e)) - D(p - new V(0, 0, e))).N; }
        n = X * m.x + Y * m.y + Z * m.z; double len = n.Len; if (!(len > 0.5 && len < 2)) n = wd * -1; return t; }
    public static bool Slab(V o, V d, V lo, V hi, out double a, out double b) {
        double ix = 1 / d.x, iy = 1 / d.y, iz = 1 / d.z, x0 = (lo.x - o.x) * ix, x1 = (hi.x - o.x) * ix, y0 = (lo.y - o.y) * iy, y1 = (hi.y - o.y) * iy, z0 = (lo.z - o.z) * iz, z1 = (hi.z - o.z) * iz;
        a = Math.Max(Math.Max(Math.Min(x0, x1), Math.Min(y0, y1)), Math.Min(z0, z1)); b = Math.Min(Math.Min(Math.Max(x0, x1), Math.Max(y0, y1)), Math.Max(z0, z1)); return b >= Math.Max(a, 0); }
    double Box(V o, V d) {
        V h = new V(S.x + R, S.y + R, S.z + R); double t, f; if (!Slab(o, d, h * -1, h, out t, out f)) return -1;
        V p = o + d * t; double sx = p.x < 0 ? -1 : 1, sy = p.y < 0 ? -1 : 1, sz = p.z < 0 ? -1 : 1; V s = new V(sx, sy, sz); o = o * s; d = d * s; p = p * s - S;
        double a = Math.Max(p.x, p.y), b = Math.Max(p.y, p.z), c = Math.Max(p.z, p.x); if (Math.Min(Math.Min(a, b), c) < 0) return t;
        V oc = o - S; double r2 = R * R; t = 1e20;
        { double bb = oc.Dot(d), cc = oc.Dot(oc) - r2, hh = bb * bb - cc; if (hh > 0) t = -bb - Math.Sqrt(hh); }
        t = Edge(d.y, d.z, oc.y, oc.z, r2, o.x, d.x, S.x, t); t = Edge(d.z, d.x, oc.z, oc.x, r2, o.y, d.y, S.y, t); t = Edge(d.x, d.y, oc.x, oc.y, r2, o.z, d.z, S.z, t);
        return t > 1e19 ? -1 : t; }
    static double Edge(double d1, double d2, double o1, double o2, double r2, double o, double d, double s, double t) {
        double a = d1 * d1 + d2 * d2, b = o1 * d1 + o2 * d2, c = o1 * o1 + o2 * o2 - r2, h = b * b - a * c; if (h > 0) { h = (-b - Math.Sqrt(h)) / a; if (h > 0 && h < t && Math.Abs(o + d * h) < s) t = h; } return t; }
}
class Node { public V Lo, Hi; public Node A, B; public Prim[] L; }
class Rnd { ulong s; public Rnd(ulong a) { s = a * 0x9E3779B97F4A7C15UL + 88172645463325252UL; for (int i = 0; i < 4; i++) D(); } public double D() { s ^= s << 13; s ^= s >> 7; s ^= s << 17; return (s >> 11) * (1.0 / 9007199254740992.0); } }

static class Render {
    static bool light; static List<Prim> all; static Node root; static V accent; static double glow; static bool lit, noHub, desk;
    static Mat board, chassis, grey, metal, chip, copper, pins, trace, paper, glass, dark, acc, soft;
    static V C(double r, double g, double b) { return new V(r, g, b); }
    static Mat M(V c, double rough, double f0 = 0.04, bool isMetal = false) { return new Mat { C = c, Rough = rough, F0 = f0, Metal = isMetal }; }

    static Prim Add(Prim p) { p.Bound(); all.Add(p); return p; }
    static Prim Box(double x, double y, double z, double w, double d, double h, double r, Mat m, int part = -1, double yaw = 0) {
        r = Math.Min(r, 0.499 * Math.Min(w, Math.Min(d, h))); double a = yaw * Math.PI / 180; return Add(new Prim { Kind = 0, P = new V(x, y, z + h / 2), S = new V(w / 2 - r, d / 2 - r, h / 2 - r), R = r, M = m, Part = part, X = new V(Math.Cos(a), Math.Sin(a), 0), Y = new V(-Math.Sin(a), Math.Cos(a), 0) }); } // x, y: middle, z: bottom
    static Prim Cyl(double x, double y, double z, double r, double h, double e, Mat m, int part = -1) { return Add(new Prim { Kind = 1, P = new V(x, y, z + h / 2), S = new V(r, h / 2, 0), R = e, M = m, Part = part }); }
    static Prim Ring(double x, double y, double z, double big, double small, Mat m, int part = -1, double arc = 0) { return Add(new Prim { Kind = 2, P = new V(x, y, z), S = new V(big, arc, 0), R = small, M = m, Part = part }); }
    static void Axis(Prim p, V z) { p.Z = z.N; V h = Math.Abs(p.Z.z) < 0.9 ? new V(0, 0, 1) : new V(1, 0, 0); p.X = h.Cross(p.Z).N; p.Y = p.Z.Cross(p.X); p.Bound(); }
    static Prim Cap(V a, V b, double r, Mat m, int part = -1) { V d = b - a; var p = new Prim { Kind = 3, P = (a + b) * 0.5, S = new V(d.Len / 2, 0, 0), R = r, M = m, Part = part }; Axis(p, d); all.Add(p); return p; }
    static void Trace(params double[] p) { for (int i = 0; i + 3 < p.Length; i += 2) { double x = p[i], y = p[i + 1], u = p[i + 2], v = p[i + 3], l = Math.Sqrt((u - x) * (u - x) + (v - y) * (v - y)); Box((x + u) / 2, (y + v) / 2, 0, l + 0.05, 0.05, 0.03, 0.012, trace, -1, Math.Atan2(v - y, u - x) * 180 / Math.PI); } Cyl(p[0], p[1], 0, 0.09, 0.04, 0.015, pins); Cyl(p[p.Length - 2], p[p.Length - 1], 0, 0.09, 0.04, 0.015, pins); }

    static void Mats() {
        glass = new Mat { C = C(0.96, 0.98, 1), Rough = 0.02, F0 = 0.05, Glass = true }; copper = M(C(0.93, 0.5, 0.32), 0.22, 0, true); pins = M(C(0.95, 0.7, 0.32), 0.25, 0, true);
        if (!light) { board = M(C(0.030, 0.042, 0.115), 0.35, 0.05); chassis = M(C(0.30, 0.35, 0.58), 0.3, 0, true); grey = M(C(0.16, 0.19, 0.33), 0.35, 0.05); metal = M(C(0.66, 0.71, 0.86), 0.2, 0, true); chip = M(C(0.016, 0.02, 0.05), 0.12, 0.06); trace = M(C(0.11, 0.16, 0.42), 0.3, 0.06); paper = M(C(0.46, 0.5, 0.68), 0.6); dark = M(C(0.008, 0.01, 0.03), 0.3); soft = M(C(0.8, 0.84, 0.95), 0.5); }
        else { board = M(C(0.55, 0.62, 0.86), 0.35, 0.05); chassis = M(C(0.84, 0.88, 0.97), 0.28, 0, true); grey = M(C(0.6, 0.66, 0.86), 0.35, 0.05); metal = M(C(0.93, 0.95, 0.99), 0.18, 0, true); chip = M(C(0.085, 0.105, 0.27), 0.12, 0.06); trace = M(C(0.3, 0.39, 0.74), 0.3, 0.06); paper = M(C(0.86, 0.89, 0.97), 0.6); dark = M(C(0.05, 0.06, 0.16), 0.3); soft = M(C(0.95, 0.96, 1), 0.5); }
        acc = M(lit ? accent : light ? C(0.5, 0.56, 0.78) : C(0.2, 0.24, 0.42), 0.22, 0.05); if (lit) acc.Emit = accent * glow; }

    static void Board() {
        all = new List<Prim>(); Mats();
        Box(5, 5, -0.82, 10.7, 10.7, 0.5, 0.22, chassis); Box(5, 5, -0.36, 10.3, 10.3, 0.36, 0.1, board);
        foreach (double s in new[] { 3.2, 4.4, 5.3 }) Box(10.35, s, -0.68, 0.02, s == 3.2 ? 0.9 : 0.5, 0.2, 0.009, dark); for (int i = 0; i < 9; i++) Box(6 + i * 0.28, 10.35, -0.66, 0.12, 0.02, 0.18, 0.009, dark);
        foreach (var q in new[] { new[] { 0.3, 0.3 }, new[] { 9.7, 0.3 }, new[] { 0.3, 9.7 }, new[] { 9.7, 9.7 } }) { Cyl(q[0], q[1], 0, 0.2, 0.07, 0.03, metal); Box(q[0], q[1], 0.06, 0.22, 0.04, 0.02, 0.005, dark, -1, 40); }
        // lines on the board
        for (int i = 0; i < 5; i++) { double k = i * 0.14; Trace(3.3 + k, 3.4, 3.3 + k, 2.9 - k, 3.9 + k, 2.3 - k, 3.9 + k, 0.5); Trace(6.6, 5.0 + k, 7.0, 5.0 + k, 7.4, 5.4 + k, 7.6, 5.4 + k); Trace(4.4 + k, 6.6, 4.4 + k, 7.1, 4.2 + k, 7.3); Trace(3.4, 5.6 + k, 3.0, 5.6 + k, 2.7, 5.9 + k, 2.7, 6.9 - k * 0.2); }
        for (int i = 0; i < 4; i++) { double k = i * 0.14; Trace(5.6 + k, 3.4, 5.6 + k, 2.6 - k, 5.9 + k, 2.3 - k, 5.9 + k, 1.9); Trace(0.5 + k, 3.7, 0.5 + k, 6.6 + k); Trace(7.2, 9.1 + k, 9.1, 9.1 + k); Trace(3.2 + k, 9.6 - k, 3.2 + k, 8.2); }

        // 0 speed: the processor with the cat
        Box(5, 5, 0, 3.1, 3.1, 0.16, 0.07, grey, 0); Box(5, 5, 0.14, 2.75, 2.75, 0.16, 0.05, chip, 0);
        for (int i = 0; i < 11; i++) { double k = 3.85 + i * 0.23; Box(k, 6.45, 0.05, 0.11, 0.24, 0.14, 0.03, pins, 0); Box(6.45, k, 0.05, 0.24, 0.11, 0.14, 0.03, pins, 0); Box(k, 3.55, 0.05, 0.11, 0.24, 0.14, 0.03, pins, 0); Box(3.55, k, 0.05, 0.24, 0.11, 0.14, 0.03, pins, 0); }
        Box(5, 5, 0.28, 2.3, 2.3, 0.22, 0.08, metal, 0); Box(5, 5, 0.46, 1.95, 1.95, 0.26, 0.11, acc, 0);
        { double q = Math.Sqrt(0.5); Func<double, double, V> at = (u, v) => new V(5.06 + (u - v) * q, 5.06 + (-u - v) * q, 0); // u: right, v: up, as seen in the picture
          for (int s = -1; s <= 1; s += 2) { V e = at(s * 0.2, 0), ear = at(s * 0.36, 0.5), eye = at(s * 0.26, 0.02); Cyl(e.x, e.y, 0.70, 0.52, 0.08, 0.03, soft, 0); Box(ear.x, ear.y, 0.70, 0.46, 0.46, 0.08, 0.02, soft, 0, s * 8); Box(eye.x, eye.y, 0.765, 0.3, 0.15, 0.03, 0.012, dark, 0, 45); } V nose = at(0, -0.2); Cyl(nose.x, nose.y, 0.765, 0.055, 0.03, 0.01, acc, 0); }

        // 1 heat: fan and copper pipes
        Box(7.85, 2.15, 0, 3.4, 3.4, 0.2, 0.09, grey, 1); Cyl(7.85, 2.15, 0.18, 1.6, 0.1, 0.04, chip, 1); Ring(7.85, 2.15, 0.45, 1.5, 0.13, metal, 1); Ring(7.85, 2.15, 0.27, 1.5, 0.12, acc, 1);
        foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { Cyl(7.85 + a * 1.45, 2.15 + b * 1.45, 0.18, 0.15, 0.07, 0.03, metal, 1); }
        for (int i = 0; i < 11; i++) for (int j = 0; j < 7; j++) { double r = 0.42 + j * 0.145, a = i * 2 * Math.PI / 11 + j * 0.115, yaw = a * 180 / Math.PI + 38; var p = Box(7.85 + r * Math.Cos(a), 2.15 + r * Math.Sin(a), 0.3, 0.24, 0.05, 0.28, 0.02, acc, 1, yaw); V t = (p.Z + p.Y * 0.55).N; p.Y = t.Cross(p.X); p.Z = t; p.Bound(); }
        if (!noHub) { Cyl(7.85, 2.15, 0.26, 0.46, 0.42, 0.09, metal, 1); Cyl(7.85, 2.15, 0.66, 0.26, 0.05, 0.02, acc, 1); }
        if (!noHub) foreach (double k in new[] { 0.0, 0.3 }) { Cap(C(6.05 + k, 4.2, 0.36), C(6.05 + k, 3.5 - k, 0.36), 0.11, copper, 1); Cap(C(6.05 + k, 3.5 - k, 0.36), C(6.75 + k * 0.6, 3.05 - k, 0.36), 0.11, copper, 1); }

        // 2 startup: a power button
        Cyl(2.1, 2.1, 0, 1.45, 0.22, 0.08, grey, 2); Ring(2.1, 2.1, 0.27, 1.24, 0.09, acc, 2); Cyl(2.1, 2.1, 0.2, 1.17, 0.5, 0.14, metal, 2); Cyl(2.1, 2.1, 0.66, 0.97, 0.1, 0.04, chip, 2);
        var arc = Ring(2.1, 2.1, 0.79, 0.52, 0.085, acc, 2, 2.45); arc.Y = new V(-1, -1, 0).N; arc.X = new V(1, -1, 0).N; arc.Bound(); Cap(C(1.62, 1.62, 0.79), C(2.0, 2.0, 0.79), 0.085, acc, 2);

        // 3 temporary files: a messy pile of paper
        double[] turn = { 4, -9, 12, -4, 8, -14, 3 }; for (int i = 0; i < 7; i++) Box(2.0 + (i % 3 - 1) * 0.07, 8.25 + (i % 2) * 0.08, 0.03 + i * 0.125, 1.75, 2.2, 0.07, 0.03, i % 2 == 0 ? acc : paper, 3, turn[i]);
        { double a = 3 * Math.PI / 180; Func<double, double, V> at = (u, v) => new V(1.93 + u * Math.Cos(a) - v * Math.Sin(a), 8.25 + u * Math.Sin(a) + v * Math.Cos(a), 0); double[] len = { 0.7, 1.25, 1.1, 1.25, 0.85 }; for (int i = 0; i < 5; i++) { V q = at(-0.65 + len[i] / 2, -0.75 + i * 0.36); Box(q.x, q.y, 0.84, len[i], i == 0 ? 0.17 : 0.1, 0.03, 0.013, soft, 3, 3); } }

        // 4 power: on a PC without a battery the power supply, with a lightning bolt, stands where the cells are
        if (desk) {
            Box(5.3, 8.55, 0, 3.5, 2.3, 0.2, 0.08, grey, 4); Box(5.3, 8.55, 0.18, 3.1, 1.95, 0.56, 0.1, metal, 4); Box(5.3, 8.55, 0.7, 2.75, 1.62, 0.2, 0.08, acc, 4);
            for (int i = 0; i < 9; i++) Box(4.3 + i * 0.25, 9.525, 0.3, 0.11, 0.03, 0.32, 0.012, dark, 4); for (int i = 0; i < 3; i++) { double y = 8.0 + i * 0.5; Box(6.86, y, 0.3, 0.05, 0.34, 0.3, 0.02, dark, 4); Box(6.95, y, 0.38, 0.2, 0.16, 0.14, 0.03, pins, 4); }
            double q = Math.Sqrt(0.5); Func<double, double, V> at = (u, v) => new V(5.3 + (u - v) * q, 8.55 + (-u - v) * q, 0.92); var bolt = new[] { at(0.26, 0.72), at(-0.3, -0.06), at(0.3, 0.06), at(-0.26, -0.72) }; for (int i = 0; i < 3; i++) Cap(bolt[i], bolt[i + 1], 0.115, soft, 4);
        }
        // 4 battery: three glass cells
        else {
        Box(5.3, 8.55, 0, 3.5, 2.3, 0.22, 0.09, grey, 4); Box(5.3, 8.55, 0.2, 3.2, 2.05, 0.08, 0.03, chip, 4);
        for (int i = 0; i < 3; i++) { double y = 7.87 + i * 0.68, z = 0.6; Cap(C(4.25, y, z), C(6.3, y, z), 0.2, acc, 4); Cap(C(4.15, y, z), C(6.4, y, z), 0.3, glass, 4); foreach (double x in new[] { 4.02, 6.55 }) { var p = Cyl(x, y, z - 0.15, 0.32, 0.36, 0.07, metal, 4); Axis(p, C(1, 0, 0)); } var tip = Cyl(6.78, y, z - 0.07, 0.13, 0.16, 0.04, pins, 4); Axis(tip, C(1, 0, 0)); } }

        // 5 storage: an SSD stick
        Box(8.45, 4.78, 0, 1.75, 0.5, 0.5, 0.08, grey, 5); Box(8.45, 6.85, 0.24, 1.5, 4.0, 0.12, 0.04, board, 5); Box(8.45, 8.6, 0, 0.6, 0.5, 0.26, 0.06, grey, 5); Cyl(8.45, 8.72, 0.34, 0.24, 0.1, 0.04, metal, 5);
        Box(8.45, 5.7, 0.34, 1.22, 1.1, 0.24, 0.07, acc, 5); Box(8.45, 7.0, 0.34, 1.22, 1.1, 0.24, 0.07, acc, 5); Box(8.45, 8.05, 0.34, 0.75, 0.6, 0.16, 0.05, metal, 5);
        for (int i = 0; i < 2; i++) { Box(8.2, 5.55 + i * 1.3, 0.57, 0.5, 0.09, 0.02, 0.008, soft, 5); Box(8.3, 5.75 + i * 1.3, 0.57, 0.7, 0.09, 0.02, 0.008, soft, 5); } for (int i = 0; i < 4; i++) Box(7.88, 7.8 + i * 0.16, 0.34, 0.14, 0.08, 0.07, 0.02, pins, 5); for (int i = 0; i < 3; i++) Box(9.02, 7.8 + i * 0.2, 0.34, 0.14, 0.1, 0.07, 0.02, pins, 5);

        // the rest: memory, capacitors, small chips, a heat sink
        for (int i = 0; i < 3; i++) { double x = 1.15 + i * 0.6; Box(x, 5.3, 0, 0.34, 2.75, 0.2, 0.05, grey); Box(x, 5.3, 0.12, 0.1, 2.5, 0.95, 0.03, board); for (int j = 0; j < 4; j++) Box(x + 0.08, 4.4 + j * 0.6, 0.42, 0.12, 0.44, 0.48, 0.03, chip); for (int j = 0; j < 12; j++) Box(x + 0.05, 4.2 + j * 0.2, 0.2, 0.03, 0.1, 0.12, 0.01, pins); }
        foreach (var q in new[] { new[] { 4.75, 0.75, 0.27, 0.85 }, new[] { 5.45, 0.75, 0.27, 0.85 }, new[] { 4.75, 1.42, 0.27, 0.85 }, new[] { 5.45, 1.42, 0.2, 0.55 }, new[] { 0.65, 3.95, 0.14, 0.35 }, new[] { 9.55, 4.4, 0.17, 0.45 }, new[] { 9.55, 4.9, 0.17, 0.45 }, new[] { 3.4, 7.5, 0.16, 0.4 }, new[] { 3.4, 7.95, 0.16, 0.4 }, new[] { 7.45, 8.3, 0.15, 0.38 }, new[] { 7.45, 8.7, 0.15, 0.38 } }) { Cyl(q[0], q[1], 0, q[2], q[3], 0.05, grey); Cyl(q[0], q[1], q[3] - 0.02, q[2] * 0.78, 0.05, 0.02, metal); }
        foreach (var q in new[] { new[] { 3.1, 0.7, 0.8, 0.5 }, new[] { 4.1, 3.05, 0.5, 0.35 }, new[] { 4.8, 3.05, 0.5, 0.35 }, new[] { 7.1, 4.6, 0.4, 0.5 }, new[] { 7.1, 7.1, 0.5, 0.7 }, new[] { 8.2, 9.6, 1.0, 0.35 }, new[] { 0.75, 9.75, 0.6, 0.3 }, new[] { 3.5, 6.9, 0.45, 0.35 } }) Box(q[0], q[1], 0, q[2], q[3], 0.18, 0.05, chip);
        for (int i = 0; i < 6; i++) Box(9.6, 5.6 + i * 0.3, 0, 0.5, 0.12, 0.5, 0.04, grey); }

    static void BroomItself() {
        all = new List<Prim>(); var wood = M(C(0.62, 0.3, 0.12), 0.3, 0.05); var straw = M(C(1, 0.62, 0.14), 0.55, 0.03); var straw2 = M(C(0.9, 0.48, 0.08), 0.55, 0.03); var red = M(C(0.95, 0.25, 0.22), 0.3, 0.05); var cap = M(C(0.95, 0.75, 0.4), 0.22, 0, true);
        V up = new V(0.42, -0.42, 1).N, side = new V(1, 1, 0).N, front = up.Cross(side); Cap(up * 1.0, up * 4.0, 0.1, wood); Cap(up * 3.95, up * 4.05, 0.13, cap);
        for (int k = 0; k < 2; k++) { var b = Cyl(0, 0, 0, k == 0 ? 0.27 : 0.33, 0.2, 0.08, red); b.P = up * (1.3 - k * 0.22); Axis(b, up); } var neck = Cyl(0, 0, 0, 0.2, 0.5, 0.1, cap); neck.P = up * 1.5; Axis(neck, up);
        var r = new Rnd(7); for (int i = 0; i < 260; i++) { double a = r.D() * 2 * Math.PI, d = Math.Sqrt(r.D()); V o = side * (Math.Cos(a) * d) + front * (Math.Sin(a) * d); V a0 = up * 1.08 + o * 0.27, a1 = up * 0.5 + o * 0.5, a2 = up * (-0.1 - r.D() * 0.14) + o * 0.82; var m = r.D() < 0.35 ? straw2 : straw; Cap(a0, a1, 0.045, m); Cap(a1, a2, 0.04, m); } }

    static Node Build(Prim[] l) {
        var n = new Node { Lo = new V(1e9, 1e9, 1e9), Hi = new V(-1e9, -1e9, -1e9) }; foreach (var p in l) { n.Lo = new V(Math.Min(n.Lo.x, p.Lo.x), Math.Min(n.Lo.y, p.Lo.y), Math.Min(n.Lo.z, p.Lo.z)); n.Hi = new V(Math.Max(n.Hi.x, p.Hi.x), Math.Max(n.Hi.y, p.Hi.y), Math.Max(n.Hi.z, p.Hi.z)); }
        if (l.Length <= 3) { n.L = l; return n; } V s = n.Hi - n.Lo; Func<Prim, double> k; if (s.x >= s.y && s.x >= s.z) k = p => p.P.x; else if (s.y >= s.z) k = p => p.P.y; else k = p => p.P.z;
        l = l.OrderBy(k).ToArray(); n.A = Build(l.Take(l.Length / 2).ToArray()); n.B = Build(l.Skip(l.Length / 2).ToArray()); return n; }
    static void Walk(Node n, V o, V d, ref double best, ref Prim hit, ref V nor) {
        double a, b; if (!Prim.Slab(o, d, n.Lo, n.Hi, out a, out b) || a >= best) return;
        if (n.L != null) { foreach (var p in n.L) { if (!Prim.Slab(o, d, p.Lo, p.Hi, out a, out b) || a >= best) continue; V m; double t = p.Hit(o, d, best, out m); if (t > 0) { best = t; hit = p; nor = m; } } return; }
        Walk(n.A, o, d, ref best, ref hit, ref nor); Walk(n.B, o, d, ref best, ref hit, ref nor); }

    static double Soft(double a, double b, double x) { x = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x); }
    static readonly V key = new V(-0.35, 0.5, 0.85).N, rim = new V(-0.6, -0.9, 0.5).N, side2 = new V(1, -0.35, 0.45).N;
    static V Sky(V d) { // a photo studio: one big soft lamp, a cool one behind, a faint warm one at the side
        double u = d.z * 0.5 + 0.5; V c = light ? C(0.62, 0.68, 0.86) * (0.45 + 0.65 * u) : C(0.10, 0.14, 0.32) * (0.3 + 1.0 * u);
        c += (light ? C(1, 0.98, 0.95) * 2.3 : C(1, 0.97, 0.95) * 3.2) * Soft(0.72, 0.93, d.Dot(key)); c += (light ? C(0.75, 0.85, 1) * 1.6 : C(0.42, 0.6, 1) * 3.4) * Soft(0.75, 0.95, d.Dot(rim)); c += C(1, 0.82, 0.62) * (light ? 0.8 : 1.1) * Soft(0.82, 0.97, d.Dot(side2)); return c; }

    static V Shoot(V o, V d, Rnd r, out Prim first, out V nor, out V at) { nor = new V(); at = new V();
        V sum = new V(), w = new V(1, 1, 1); first = null;
        for (int b = 0; b < 6; b++) {
            double t = 1e9; Prim h = null; V n = new V(); Walk(root, o, d, ref t, ref h, ref n); if (b == 0) { first = h; nor = n; at = o + d * t; } if (h == null) { if (b > 0) sum += w * Sky(d); break; }
            var m = h.M; if (n.Dot(d) > 0) n = n * -1; V p = o + d * t; sum += w * m.Emit; double cos = -n.Dot(d), f = m.F0 + (1 - m.F0) * Math.Pow(1 - cos, 5); if (!m.Metal && !m.Glass) f *= 1 - m.Rough * 0.6;
            if (m.Glass && r.D() >= f) { w = w * m.C; o = p + d * 2e-3; continue; }
            V rd = new V(); do { rd = new V(r.D() * 2 - 1, r.D() * 2 - 1, r.D() * 2 - 1); } while (rd.Dot(rd) > 1 || rd.Dot(rd) < 1e-6);
            if (m.Metal || m.Glass || r.D() < f) { if (m.Metal) w = w * m.C; d = (d - n * (2 * d.Dot(n)) + rd * m.Rough).N; if (d.Dot(n) <= 0) d = (d - n * (2 * d.Dot(n))).N; }
            else { w = w * m.C; d = (n + rd.N * 0.999).N; }
            o = p + n * 1e-3; if (b > 2) { double q = Math.Max(w.x, Math.Max(w.y, w.z)); if (q < 0.02 || r.D() > q) break; w = w * (1 / q); } }
        double mx = Math.Max(sum.x, Math.Max(sum.y, sum.z)); if (!(mx >= 0 && mx < 1e9)) return new V(); return mx > 6 ? sum * (6 / mx) : sum; }

    static byte Tone(double v) { v *= light ? 0.62 : 0.58; v = v * (2.51 * v + 0.03) / (v * (2.43 * v + 0.59) + 0.14); return (byte)(255 * Math.Pow(Math.Max(0, Math.Min(1, v)), 1 / 2.2) + 0.5); }

    static void Save(string file, int w, int h, Func<int, uint> px, bool jpg) {
        using (var b = new Bitmap(w, h, jpg ? PixelFormat.Format24bppRgb : PixelFormat.Format32bppArgb)) using (var f = new Bitmap(w, h, PixelFormat.Format32bppArgb)) {
            var l = f.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); var a = new int[w * h]; for (int i = 0; i < a.Length; i++) a[i] = (int)px(i); Marshal.Copy(a, 0, l.Scan0, a.Length); f.UnlockBits(l);
            if (!jpg) { f.Save(file, ImageFormat.Png); return; } using (var g = Graphics.FromImage(b)) g.DrawImageUnscaled(f, 0, 0); var e = new EncoderParameters(1); e.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 92L); b.Save(file, ImageCodecInfo.GetImageEncoders().First(x => x.MimeType == "image/jpeg"), e); } }

    static double[][] cover; // how much of each pixel belongs to each part
    static void Picture(string name, double scale, double ox, double oy, int w, int h, int spp, bool jpg, out byte[] alpha) {
        root = Build(all.ToArray()); var lin = new V[w * h]; var fn = new V[w * h]; var fc = new V[w * h]; var rgb = new uint[w * h]; var al = new byte[w * h]; V right = new V(1, -1, 0) * (1 / Math.Sqrt(2)), up = new V(-1, -1, 2) * (1 / Math.Sqrt(6)), dir = new V(-1, -1, -1).N; double k = 1 / (scale * 1.2247449); var cov = new double[6][]; for (int i = 0; i < 6; i++) cov[i] = new double[w * h]; int side = (int)Math.Round(Math.Sqrt(spp));
        Parallel.For(0, h, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 4) }, y => { for (int x = 0; x < w; x++) {
            var r = new Rnd((ulong)(y * w + x + 1)); V s = new V(); int hit = 0; for (int i = 0; i < side * side; i++) { double sx = (x + (i % side + r.D()) / side - ox) * k, sy = -(y + (i / side + r.D()) / side - oy) * k; Prim f; V fnor, fat; V c = Shoot(right * sx + up * sy - dir * 60, dir, r, out f, out fnor, out fat); if (f == null) continue; hit++; s += c; fn[y * w + x] += fnor; fc[y * w + x] += f.M.C + f.M.Emit + new V(f.M.Rough, fat.z * 0.6, 0); if (f.Part >= 0) cov[f.Part][y * w + x] += 1.0 / (side * side); }
            if (hit > 0) { s = s * (1.0 / hit); lin[y * w + x] = s; fn[y * w + x] = fn[y * w + x] * (1.0 / hit); fc[y * w + x] = fc[y * w + x] * (1.0 / hit); } al[y * w + x] = (byte)(255.0 * hit / (side * side) + 0.5); } });
        for (int step = 1; step <= 8; step *= 2) { var next = new V[w * h]; double sig = 0.9 / step; Parallel.For(0, h, y => { double[] kern = { 0.375, 0.25, 0.0625 }; for (int x = 0; x < w; x++) { int i = y * w + x; if (al[i] == 0) continue; V s = new V(); double tot = 0; double lum = (lin[i].x + lin[i].y + lin[i].z) / 3 + 0.15;
            for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) { int u = x + b * step, v = y + a * step; if (u < 0 || v < 0 || u >= w || v >= h) continue; int j = v * w + u; if (al[j] == 0) continue; V dn = fn[i] - fn[j], dc = fc[i] - fc[j], dl = (lin[i] - lin[j]) * (1 / lum);
                double g = kern[Math.Abs(a)] * kern[Math.Abs(b)] * Math.Exp(-dn.Dot(dn) * 40 - dc.Dot(dc) * 400 - dl.Dot(dl) / (sig * sig * 3)); s += lin[j] * g; tot += g; } next[i] = s * (1 / tot); } }); lin = next; }
        for (int i = 0; i < rgb.Length; i++) rgb[i] = al[i] == 0 ? light ? 0xFFB0B8D8u : 0xFF1A2350u : 0xFF000000u | (uint)Tone(lin[i].x) << 16 | (uint)Tone(lin[i].y) << 8 | Tone(lin[i].z);
        Save(name + (jpg ? ".jpg" : ".png"), w, h, i => jpg ? rgb[i] : (rgb[i] & 0xFFFFFFu) | (uint)al[i] << 24, jpg); alpha = al; cover = cov; }

    static void Main(string[] a) {
        System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal; string to = a[0]; int spp = int.Parse(a[1]); double q = double.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture); string only = a.Length > 3 ? a[3] : ""; double U = 31 * q; int w = (int)(590 * q), h = (int)(400 * q); byte[] al; desk = a.Length > 4 && a[4] == "desk";
        var states = new[] { Tuple.Create("off", new V()), Tuple.Create("care", C(1, 0.56, 0.08)), Tuple.Create("good", C(0.05, 0.72, 0.36)), Tuple.Create("warn", C(1, 0.2, 0.16)), Tuple.Create("busy", C(0.39, 0.27, 0.78)) };
        foreach (string theme in new[] { "dark", "light" }) foreach (var s in states) { string n = theme + "-" + s.Item1; if (only != "" && !only.Split(',').Contains(n)) continue; var clock = System.Diagnostics.Stopwatch.StartNew(); light = theme == "light"; lit = s.Item1 != "off"; accent = s.Item2; glow = light ? 0.14 : 0.4; Board(); Picture(Path.Combine(to, n), U, 295 * q, 40 * q, w, h, spp, true, out al);
            if (n == "dark-off") { Save(Path.Combine(to, "alpha.png"), w, h, i => (uint)al[i] << 24 | 0xFFFFFFu, false); for (int p = 0; p < 6; p++) { var m = Mask(p, w, h, 34 * q); Save(Path.Combine(to, "mask" + p + ".png"), w, h, i => (uint)(255 * m[i] * al[i] / 255.0 + 0.5) << 24 | 0xFFFFFFu, false); } }
            Console.WriteLine(n + " " + all.Count + " shapes " + clock.Elapsed.TotalSeconds.ToString("0") + " s"); }
        if (only == "" || only == "fan") { noHub = true; foreach (string theme in new[] { "dark", "light" }) foreach (var s in states) { light = theme == "light"; lit = s.Item1 != "off"; accent = s.Item2; glow = light ? 0.14 : 0.4; Board(); Picture(Path.Combine(to, "fan-" + theme + "-" + s.Item1), U, (295 - 375) * q, (40 - 130) * q, (int)(150 * q), (int)(100 * q), spp, true, out al); } noHub = false; Console.WriteLine("fans"); }
        if (only == "" || only.Split(',').Contains("broom")) { light = true; BroomItself(); Picture(Path.Combine(to, "broom"), U * 0.8, 40 * q, 112 * q, (int)(130 * q), (int)(136 * q), spp, false, out al); } }

    static double[] Mask(int part, int w, int h, double reach) { // the part itself, fading out over the board around it, but never over another part
        var d = new double[w * h]; for (int i = 0; i < d.Length; i++) d[i] = cover[part][i] > 0.5 ? 0 : 1e9;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * w + x; if (x > 0) d[i] = Math.Min(d[i], d[i - 1] + 1); if (y > 0) { d[i] = Math.Min(d[i], d[i - w] + 1); if (x > 0) d[i] = Math.Min(d[i], d[i - w - 1] + 1.414); if (x < w - 1) d[i] = Math.Min(d[i], d[i - w + 1] + 1.414); } }
        for (int y = h - 1; y >= 0; y--) for (int x = w - 1; x >= 0; x--) { int i = y * w + x; if (x < w - 1) d[i] = Math.Min(d[i], d[i + 1] + 1); if (y < h - 1) { d[i] = Math.Min(d[i], d[i + w] + 1); if (x < w - 1) d[i] = Math.Min(d[i], d[i + w + 1] + 1.414); if (x > 0) d[i] = Math.Min(d[i], d[i + w - 1] + 1.414); } }
        var m = new double[w * h]; for (int i = 0; i < m.Length; i++) { double other = 0; for (int p = 0; p < 6; p++) if (p != part) other += cover[p][i]; m[i] = Math.Min(1, cover[part][i] + Math.Max(0, 1 - other - cover[part][i]) * (1 - Soft(0, reach, d[i]))); } return m; }
}