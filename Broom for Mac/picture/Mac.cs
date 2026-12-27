// The inside of a Mac for the health check of Broom for Mac: an aluminium case with round corners, one chip with its memory beside it, a flat fan, flat batteries and flash storage on the board.
// Uses the drawing program of Broom for Windows (Broom/source/art/Render.cs). See make.sh.
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.IO.Compression;

static partial class Render {
    // A box with round corners seen from above
    static void Round(double x, double y, double z, double w, double d, double h, double c, double e, Mat m, int part = -1) {
        Box(x, y, z, w - 2 * c + 0.02, d, h, e, m, part); Box(x, y, z, w, d - 2 * c + 0.02, h, e, m, part);
        foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Cyl(x + a * (w / 2 - c), y + b * (d / 2 - c), z, c, h, e, m, part); }
    // The edge of such a box, as a bar
    static void Rim(double x, double y, double z, double w, double d, double c, double r, Mat m, int part = -1) {
        foreach (int s in new[] { -1, 1 }) { Cap(C(x - w / 2 + c, y + s * d / 2, z), C(x + w / 2 - c, y + s * d / 2, z), r, m, part); Cap(C(x + s * w / 2, y - d / 2 + c, z), C(x + s * w / 2, y + d / 2 - c, z), r, m, part); }
        foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { var q = Ring(x + a * (w / 2 - c), y + b * (d / 2 - c), z, c, r, m, part, Math.PI / 4); q.Y = new V(-a, -b, 0).N; q.X = new V(-b, a, 0).N * (a * b > 0 ? 1 : 1); q.Bound(); } }

    static void MacBoard() {
        all = new List<Prim>(); Mats(); double q2 = Math.Sqrt(0.5); var floor = light ? M(C(0.80, 0.84, 0.95), 0.35, 0, true) : M(C(0.13, 0.16, 0.30), 0.38, 0, true); if (light) board = M(C(0.42, 0.49, 0.77), 0.35, 0.05);
        // the case: aluminium, with a raised edge
        Round(5, 5, -0.95, 10.7, 10.7, 0.62, 1.5, 0.16, chassis); Rim(5, 5, -0.2, 10.4, 10.4, 1.35, 0.17, chassis); Round(5, 5, -0.36, 10.3, 10.3, 0.2, 1.3, 0.03, floor);
        // sockets in the edge: power and two USB-C on one side, headphones and the card slot on the other
        Box(10.34, 7.6, -0.7, 0.03, 1.0, 0.17, 0.014, dark); foreach (double y in new[] { 6.1, 5.0 }) { Box(10.34, y, -0.68, 0.03, 0.62, 0.15, 0.014, dark); } { var j = Cyl(10.34, 3.9, -0.66, 0.09, 0.04, 0.01, dark); Axis(j, C(1, 0, 0)); }
        for (int i = 0; i < 14; i++) { var h = Cyl(3.4 + i * 0.25, 10.34, -0.62, 0.055, 0.03, 0.01, dark); Axis(h, C(0, 1, 0)); }
        // the logic board: one long piece around the chip, not the whole floor
        Round(5.25, 5.0, -0.16, 9.3, 3.9, 0.16, 0.35, 0.04, board); Round(8.35, 6.5, -0.16, 3.1, 5.4, 0.16, 0.35, 0.04, board); Round(5.3, 2.7, -0.16, 1.9, 3.0, 0.16, 0.3, 0.04, board);
        foreach (var s in new[] { C(0.95, 3.4, 0), C(0.95, 6.6, 0), C(9.55, 8.85, 0), C(9.55, 4.0, 0), C(4.7, 1.55, 0), C(5.9, 1.55, 0) }) { Cyl(s.x, s.y, 0, 0.16, 0.06, 0.025, metal); Cyl(s.x, s.y, 0.05, 0.07, 0.02, 0.008, dark); }
        foreach (int a in new[] { 0, 1 }) foreach (int b in new[] { 0, 1 }) { Cyl(0.75 + a * 8.5, 0.75 + b * 8.5, -0.17, 0.17, 0.08, 0.03, metal); Cyl(0.75 + a * 8.5, 0.75 + b * 8.5, -0.1, 0.07, 0.02, 0.008, dark); }
        for (int i = 0; i < 5; i++) { double k = i * 0.13; Trace(2.85, 4.5 + k, 2.3, 4.5 + k, 1.9 , 4.2 + k * 1.0, 1.2, 4.2 + k); Trace(7.1, 5.0 + k, 7.35, 5.0 + k, 7.6, 5.25 + k, 7.75, 5.25 + k); Trace(3.4 + k, 6.35, 3.4 + k, 6.75); Trace(5.0 + k, 3.55, 5.0 + k, 2.9 - k, 5.0 + k, 2.2); }

        // 0 speed: one chip, with the cat on it and its memory right beside it
        Round(5, 5, 0, 4.1, 2.75, 0.16, 0.22, 0.05, grey, 0); for (int i = 0; i < 17; i++) { double k = 3.2 + i * 0.225; foreach (double y in new[] { 3.66, 6.34 }) Box(k, y, 0.13, 0.1, 0.09, 0.05, 0.02, pins, 0); }
        Round(5, 5, 0.14, 2.35, 2.35, 0.28, 0.2, 0.06, metal, 0); Round(5, 5, 0.4, 2.0, 2.0, 0.28, 0.18, 0.07, acc, 0);
        foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) { double x = 5 + s * 1.62, y = 5 + t * 0.58; Box(x, y, 0.14, 0.68, 1.02, 0.3, 0.06, chip, 0); Box(x, y - 0.22, 0.435, 0.36, 0.07, 0.02, 0.008, trace, 0); Box(x - 0.06, y - 0.05, 0.435, 0.24, 0.07, 0.02, 0.008, trace, 0); }
        { Func<double, double, V> at = (u, v) => new V(5.06 + (u - v) * q2, 5.06 + (-u - v) * q2, 0);
          for (int s = -1; s <= 1; s += 2) { V e = at(s * 0.2, 0), ear = at(s * 0.36, 0.5), eye = at(s * 0.26, 0.02); Cyl(e.x, e.y, 0.66, 0.52, 0.08, 0.03, soft, 0); Box(ear.x, ear.y, 0.66, 0.46, 0.46, 0.08, 0.02, soft, 0, s * 8); Box(eye.x, eye.y, 0.725, 0.3, 0.15, 0.03, 0.012, dark, 0, 45); } V nose = at(0, -0.2); Cyl(nose.x, nose.y, 0.725, 0.055, 0.03, 0.01, acc, 0); }

        // 1 heat: a flat fan that blows out at the back, with a wide copper pipe from the chip
        Cyl(7.85, 2.15, -0.16, 1.78, 0.36, 0.08, grey, 1); Round(8.75, 1.35, -0.16, 1.9, 1.9, 0.36, 0.3, 0.08, grey, 1); Cyl(7.85, 2.15, 0.18, 1.56, 0.06, 0.02, chip, 1); Ring(7.85, 2.15, 0.36, 1.56, 0.12, metal, 1); Ring(7.85, 2.15, 0.24, 1.5, 0.1, acc, 1);
        const int blades = 31; for (int i = 0; i < blades; i++) for (int j = 0; j < 7; j++) { double r = 0.53 + j * 0.12, a = i * 2 * Math.PI / blades + j * 0.075, yaw = a * 180 / Math.PI + 32; Box(7.85 + r * Math.Cos(a), 2.15 + r * Math.Sin(a), 0.22, 0.17, 0.045, 0.26, 0.018, acc, 1, yaw); }
        if (!noHub) { Cyl(7.85, 2.15, 0.22, 0.45, 0.34, 0.08, metal, 1); Cyl(7.85, 2.15, 0.54, 0.3, 0.05, 0.02, acc, 1); }
        if (!noHub) foreach (double k in new[] { 0.0, 0.17, 0.34 }) { Cap(C(6.0 + k, 3.75, 0.27), C(6.0 + k, 2.35 - k, 0.27), 0.12, copper, 1); Cap(C(6.0 + k, 2.35 - k, 0.27), C(6.12 + k * 0.3, 2.0 - k, 0.27), 0.12, copper, 1); } Round(6.17, 3.72, 0.14, 0.95, 0.5, 0.2, 0.1, 0.05, copper, 1);

        // 2 startup: the power key with Touch ID
        Round(2.1, 2.1, -0.16, 2.75, 2.75, 0.24, 0.55, 0.07, grey, 2); Rim(2.1, 2.1, 0.12, 2.36, 2.36, 0.45, 0.085, acc, 2); Round(2.1, 2.1, 0.05, 2.25, 2.25, 0.5, 0.42, 0.13, chip, 2); Ring(2.1, 2.1, 0.55, 0.86, 0.05, metal, 2);
        var arc = Ring(2.1, 2.1, 0.58, 0.47, 0.08, acc, 2, 2.45); arc.Y = new V(-1, -1, 0).N; arc.X = new V(1, -1, 0).N; arc.Bound(); Cap(C(1.67, 1.67, 0.58), C(2.02, 2.02, 0.58), 0.08, acc, 2);

        // 3 temporary files: a messy pile of paper
        double[] turn = { 4, -9, 12, -4, 8, -14, 3 }; for (int i = 0; i < 7; i++) Box(1.85 + (i % 3 - 1) * 0.07, 8.25 + (i % 2) * 0.08, -0.13 + i * 0.125, 1.75, 2.2, 0.07, 0.03, i % 2 == 0 ? acc : paper, 3, turn[i]);
        { double a = 3 * Math.PI / 180; Func<double, double, V> at = (u, v) => new V(1.78 + u * Math.Cos(a) - v * Math.Sin(a), 8.25 + u * Math.Sin(a) + v * Math.Cos(a), 0); double[] len = { 0.7, 1.25, 1.1, 1.25, 0.85 }; for (int i = 0; i < 5; i++) { V q = at(-0.65 + len[i] / 2, -0.75 + i * 0.36); Box(q.x, q.y, 0.68, len[i], i == 0 ? 0.17 : 0.1, 0.03, 0.013, soft, 3, 3); } }

        Action<double, double, double> bolt = (x, y, z) => { Func<double, double, V> at = (u, v) => new V(x + (u - v) * q2, y + (-u - v) * q2, z); var b = new[] { at(0.17, 0.62), at(-0.2, -0.04), at(0.2, 0.04), at(-0.17, -0.62) }; for (int i = 0; i < 3; i++) Cap(b[i], b[i + 1], 0.08, soft, 4); };
        // 4 power: a Mac without a battery has a smooth power supply
        if (desk) {
            Round(5.1, 8.45, -0.16, 3.7, 2.5, 0.78, 0.45, 0.12, metal, 4); Round(5.1, 8.45, 0.58, 3.1, 1.9, 0.18, 0.35, 0.07, acc, 4); bolt(5.1, 8.45, 0.78);
            foreach (int s in new[] { -1, 1 }) { var h = Cyl(5.1 + s * 0.13, 9.69, 0.06, 0.13, 0.05, 0.015, dark, 4); Axis(h, C(0, 1, 0)); } for (int i = 0; i < 3; i++) Cap(C(6.9, 8.0 + i * 0.25, 0.1), C(7.35, 8.0 + i * 0.25, 0.1), 0.07, i == 1 ? pins : dark, 4);
        }
        // 4 battery: three flat cells
        else {
            Round(5.2, 8.5, -0.16, 3.9, 2.55, 0.14, 0.3, 0.04, chip, 4);
            for (int i = 0; i < 3; i++) { double x = 3.94 + i * 1.26; Round(x, 8.5, -0.03, 1.16, 2.32, 0.3, 0.2, 0.09, metal, 4); Round(x, 8.5, 0.2, 1.02, 2.18, 0.22, 0.17, 0.09, acc, 4); }
            bolt(5.2, 8.5, 0.44); Box(5.1, 7.05, -0.02, 1.0, 0.26, 0.2, 0.05, chip, 4); for (int i = 0; i < 5; i++) Box(4.74 + i * 0.18, 7.05, 0.16, 0.08, 0.16, 0.04, 0.015, pins, 4);
        }

        // 5 storage: flash chips on the board itself
        Round(8.45, 6.85, 0, 1.95, 3.6, 0.1, 0.2, 0.03, grey, 5); foreach (double y in new[] { 6.0, 7.7 }) { Round(8.45, y, 0.08, 1.6, 1.5, 0.16, 0.14, 0.05, chip, 5); Round(8.45, y, 0.22, 1.42, 1.32, 0.24, 0.12, 0.07, acc, 5); Box(8.25, y - 0.2, 0.45, 0.7, 0.1, 0.025, 0.01, soft, 5); Box(8.12, y + 0.04, 0.45, 0.44, 0.1, 0.025, 0.01, soft, 5); Cyl(8.95, y + 0.42, 0.45, 0.07, 0.025, 0.01, soft, 5); }

        // the rest: a speaker, small chips
        Round(1.25, 5.25, 0, 1.3, 2.5, 0.42, 0.5, 0.12, grey); for (int i = 0; i < 4; i++) for (int j = 0; j < 8; j++) Cyl(0.92 + i * 0.22, 4.48 + j * 0.22, 0.405, 0.062, 0.03, 0.008, dark);
        foreach (var q in new[] { new[] { 2.5, 5.9, 0.5, 0.5 }, new[] { 2.45, 3.75, 0.6, 0.4 }, new[] { 7.55, 4.35, 0.4, 0.55 }, new[] { 8.6, 4.3, 0.9, 0.5 }, new[] { 5.0, 1.75, 0.4, 0.3 } }) Box(q[0], q[1], 0, q[2], q[3], 0.16, 0.04, chip);
        foreach (var q in new[] { new[] { 7.55, 6.4 }, new[] { 7.55, 6.7 }, new[] { 7.55, 7.0 }, new[] { 9.35, 4.25 }, new[] { 2.45, 6.45 }, new[] { 2.75, 6.45 }, new[] { 5.4, 1.75 }, new[] { 5.65, 1.75 } }) { Box(q[0], q[1], 0, 0.17, 0.12, 0.1, 0.02, metal); } }

    // Windows' picture tools don't exist here, so this writes the file itself. sips makes the jpg.
    static void Save(string file, int w, int h, Func<int, uint> px, bool jpg) {
        var raw = new MemoryStream(); using (var z = new ZLibStream(raw, CompressionLevel.Optimal, true)) for (int y = 0; y < h; y++) { z.WriteByte(0); for (int x = 0; x < w; x++) { uint c = px(y * w + x); z.WriteByte((byte)(c >> 16)); z.WriteByte((byte)(c >> 8)); z.WriteByte((byte)c); if (!jpg) z.WriteByte((byte)(c >> 24)); } }
        string png = jpg ? file + ".png" : file; using (var f = File.Create(png)) { f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); Chunk(f, "IHDR", new byte[] { (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h, 8, (byte)(jpg ? 2 : 6), 0, 0, 0 }); Chunk(f, "IDAT", raw.ToArray()); Chunk(f, "IEND", new byte[0]); }
        if (jpg) { using (var p = Process.Start(new ProcessStartInfo("/usr/bin/sips", new[] { "-s", "format", "jpeg", "-s", "formatOptions", "92", png, "--out", file }) { RedirectStandardOutput = true })) { p.StandardOutput.ReadToEnd(); p.WaitForExit(); } File.Delete(png); } }
    static void Chunk(Stream f, string name, byte[] data) { Action<uint> n = v => f.Write(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }); n((uint)data.Length); var all = new byte[4 + data.Length]; for (int i = 0; i < 4; i++) all[i] = (byte)name[i]; data.CopyTo(all, 4); f.Write(all);
        uint crc = 0xFFFFFFFF; foreach (byte b in all) { crc ^= b; for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xEDB88320 : crc >> 1; } n(~crc); }
}
