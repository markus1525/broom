// Looks through the user's own folders: big files, Downloads, copies, screenshots, similar photos, empty folders, and what fills the storage.
// Everything here only looks. Bin.cs moves things, after the user ticked them and said yes.
// Files that are only in the cloud are left out everywhere: they take no space here, and opening one would download it.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// One file or folder the user may choose to remove. Always goes to the Recycle Bin.
public class Choice
{
    public string Path = "", Name = "", Note = "", Group = "";
    public string Keep = "";         // one of everything with the same Keep always stays
    public long Bytes;
    public bool Folder, Empty;       // Empty: only offered because nothing is in it
    public bool Needed;              // looks like a part of a project or an app: listed, but no button ticks it
    public DateTime When;            // last changed, to notice a change after the look
}

public class Slice { public string Name = "", Note = "", Colour = ""; public long Bytes; }

public static class Personal
{
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, [MarshalAs(UnmanagedType.LPWStr)] out string path);

#if TEST
    // Test builds only ever see made-up files next to the program.
    static readonly string Fake = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-files");
    public static List<string> OwnFolders() { return Directory.GetDirectories(Fake).ToList(); }
    public static string DownloadFolder() { return Path.Combine(Fake, "Downloads"); }
    static string ShotFolder() { return Path.Combine(Fake, "Pictures", "Screenshots"); }
#else
    static string Known(string id) { string p; return SHGetKnownFolderPath(new Guid(id), 0, IntPtr.Zero, out p) == 0 && Directory.Exists(p) ? p : ""; }
    public static string DownloadFolder() { return Known("374DE290-123F-4565-9164-39C4925E467B"); }
    static string ShotFolder() { return Known("B7BEDE81-DF94-4682-A7D8-57A52620B86F"); }

    public static List<string> OwnFolders()
    {
        var l = new[] { Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyVideos }.Select(Environment.GetFolderPath).ToList();
        l.Add(DownloadFolder());
        return l.Where(x => x != "" && Directory.Exists(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
#endif

    public const int Cloud = 0x441000; // offline, or fetched when opened
    static readonly string[] Photos = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".heic", ".heif", ".tif", ".tiff", ".raw", ".dng", ".cr2", ".cr3", ".nef", ".arw" };
    static readonly string[] Videos = { ".mp4", ".mov", ".mkv", ".avi", ".wmv", ".webm", ".m4v", ".3gp", ".mpg", ".mpeg", ".mts", ".m2ts" };
    static readonly string[] Music = { ".mp3", ".wav", ".m4a", ".flac", ".aac", ".ogg", ".wma", ".opus" };
    static readonly string[] Documents = { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".md", ".rtf", ".csv", ".odt", ".odp", ".ods", ".epub", ".pages", ".key", ".numbers" };
    static readonly string[] Archives = { ".zip", ".rar", ".7z", ".iso", ".exe", ".msi" };
    static readonly string[] Unfinished = { ".crdownload", ".part", ".partial", ".download", ".tmp" };

    static bool In(string[] list, string file) { return list.Contains(Path.GetExtension(file).ToLowerInvariant()); }
    static bool Hidden(FileSystemInfo e) { return (e.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0; }

    // Folders that belong to an app or a project. What's in them is needed there, even when it's a copy of something.
    static bool Passed(FileSystemInfo d) { return Hidden(d) || (d.Attributes & FileAttributes.ReparsePoint) != 0 || ((int)d.Attributes & 0x40000) != 0 || d.Name.StartsWith(".") || d.Name.Equals("node_modules", StringComparison.OrdinalIgnoreCase) || d.Name.Equals("Rainmeter", StringComparison.OrdinalIgnoreCase); }

    // A project that Git looks after needs every file, also a second copy, a picture or an empty folder. Only Big files and Storage use still count them.
    static bool Git(string dir) { string g = Path.Combine(dir, ".git"); return Directory.Exists(g) || File.Exists(g); }
    static Func<FileInfo, bool> Outside(List<string> roots)
    {
        var known = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase); Func<string, bool> inside = null;
        foreach (string r in roots) known[Path.GetDirectoryName(r) ?? ""] = false; // a user folder that is itself in Git doesn't hide everything
        inside = dir => { bool yes; if (string.IsNullOrEmpty(dir)) return false; if (!known.TryGetValue(dir, out yes)) known[dir] = yes = Git(dir) || inside(Path.GetDirectoryName(dir)); return yes; };
        return f => !inside(f.DirectoryName);
    }

    // A project without Git, or an app that sits in a user's folder. This is only a guess from the files next to it, so what's in there is still listed, but last and with a warning.
    const string Work = @"\.(sln|csproj|vbproj|vcxproj|fsproj|pbxproj|py|pyw|ipynb|ps1|psm1|sh|bat|cmd|js|mjs|tsx|jsx|css|cs|swift|java|kt|c|cpp|h|go|rs|php|rb|lua|sql|dll|pak)$|^(\.git.*|package\.json|requirements\.txt|docker-compose\.ya?ml|dockerfile|makefile|cmakelists\.txt|cargo\.toml|pyproject\.toml|pom\.xml|pubspec\.yaml|build\.gradle.*|index\.html?|(readme|license|licence|changelog)(\.\w+)?)$";
    public static List<Choice> Mark(List<Choice> l, List<string> roots)
    {
        var known = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase); Func<string, bool> inside = null; foreach (string r in roots) known[r] = false; // a loose script in Downloads says nothing about the rest
        inside = dir =>
        {
            bool yes; if (string.IsNullOrEmpty(dir)) return false; if (known.TryGetValue(dir, out yes)) return yes;
            try { yes = Directory.EnumerateFileSystemEntries(dir).Any(x => Regex.IsMatch(Path.GetFileName(x), Work, RegexOptions.IgnoreCase)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return known[dir] = yes || inside(Path.GetDirectoryName(dir));
        };
        foreach (var c in l) if (inside(c.Folder ? c.Path : Path.GetDirectoryName(c.Path))) { c.Needed = true; c.Note = "Part of a project or an app, better leave it. " + c.Note; }
        return l.All(c => c.Keep != "") ? l.GroupBy(c => c.Keep).SelectMany(g => g.OrderBy(c => c.Needed)).ToList() : l;
    }

    static DateTime Newest(FileSystemInfo e) { return e.CreationTimeUtc > e.LastWriteTimeUtc ? e.CreationTimeUtc : e.LastWriteTimeUtc; }
    static string Date(DateTime utc) { return utc.ToLocalTime().ToString("d MMM yyyy"); }

    // "Downloads\school" instead of the whole path.
    public static string Short(string path)
    {
#if TEST
        string home = Fake;
#else
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
#endif
        return path.StartsWith(home + "\\", StringComparison.OrdinalIgnoreCase) ? path.Substring(home.Length + 1) : path;
    }

    // How many folders Windows kept closed during the last look, so the page can say that something is missing.
    public static int Closed;
    public static string ClosedNote { get { return Closed == 0 ? "" : Closed == 1 ? " Windows doesn't let Broom open 1 folder, so it isn't included." : " Windows doesn't let Broom open " + Closed + " folders, so they aren't included."; } }

    // Every file "want" says yes to. "tell" is called for each folder, so the user can stop it there.
    static List<FileInfo> Walk(List<string> roots, Func<FileInfo, bool> want, Action<double> tell, double upTo, bool risky = false)
    {
        var found = new List<FileInfo>(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); int at = 0;
        foreach (string root in roots)
        {
            var stack = new Stack<string>(); stack.Push(root);
            while (stack.Count > 0)
            {
                tell(upTo * at / roots.Count);
                string dir = stack.Pop(); if (!seen.Add(dir)) continue;
                try
                {
                    var inside = new DirectoryInfo(dir).GetFileSystemInfos(); bool project = risky && inside.Any(e => Regex.IsMatch(e.Name, Project, RegexOptions.IgnoreCase));
                    foreach (var e in inside)
                    {
                        var f = e as FileInfo;
                        if (f == null) { if (risky ? !ToolMade(e, project) : !Passed(e)) stack.Push(e.FullName); }
                        else if ((risky || !Hidden(f)) && ((int)f.Attributes & Cloud) == 0 && want(f)) found.Add(f);
                    }
                }
                catch (IOException) { } catch (UnauthorizedAccessException) { Closed++; }
            }
            at++;
        }
        tell(upTo);
        return found;
    }

    static Choice Make(FileInfo f, string group, string note) { return new Choice { Path = f.FullName, Name = f.Name, Bytes = f.Length, When = f.LastWriteTimeUtc, Group = group, Note = note }; }
    static string Where(FileInfo f) { return "In " + Short(f.DirectoryName) + ", last changed " + Date(f.LastWriteTimeUtc) + "."; }

    // ---- files that can carry a virus

    static readonly string[] Dangerous = { ".exe", ".dll", ".msi", ".msix", ".appx", ".scr", ".com", ".pif", ".cpl", ".ocx", ".sys", ".bat", ".cmd", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".hta", ".ps1", ".lnk", ".chm", ".jar", ".zip", ".rar", ".7z", ".gz", ".tgz", ".tar", ".bz2", ".xz", ".cab", ".iso", ".img", ".pdf", ".doc", ".docm", ".xls", ".xlsm", ".xlsb", ".ppt", ".pptm", ".rtf", ".one", ".crx", ".xpi" }; // docx, xlsx and pptx can't hold a program, and take a scanner very long
    const string Project = @"\.(sln|csproj|vbproj|vcxproj|fsproj|pbxproj)$|^(package\.json|build\.gradle(\.kts)?|CMakeLists\.txt|Cargo\.toml|pom\.xml|pubspec\.yaml|makefile)$";

    // What programming tools make by themselves, thousands of files. "bin" and "build" only count next to a project: elsewhere they hold ordinary programs.
    static bool ToolMade(FileSystemInfo d, bool project)
    {
        return (d.Attributes & FileAttributes.ReparsePoint) != 0 || ((int)d.Attributes & 0x40000) != 0 || new[] { "node_modules", ".git", ".venv", "venv", "__pycache__", ".gradle", ".vs" }.Contains(d.Name.ToLowerInvariant()) || project && new[] { "bin", "obj", "build", "out", "dist", "target" }.Contains(d.Name.ToLowerInvariant());
    }

    // Hidden files too, because viruses like to hide.
    public static List<FileInfo> Risky(long atMost, Action<double> tell)
    {
#if TEST
        var roots = new[] { "Downloads", "Desktop", "Documents" }.Select(x => Path.Combine(Fake, x)).ToList();
#else
        var roots = new List<string> { DownloadFolder(), Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) };
#endif
        return Walk(roots.Where(x => x != "" && Directory.Exists(x)).ToList(), f => f.Length > 0 && f.Length <= atMost && In(Dangerous, f.Name), tell, 100, true);
    }

    // ---- big files

    public static List<Choice> Big(List<string> roots, long atLeast, Action<double> tell)
    {
        return Walk(roots, f => f.Length >= atLeast, tell, 100).OrderByDescending(f => f.Length).Select(f => Make(f, "Biggest first", Where(f))).ToList();
    }

    // ---- Downloads

    static bool Installer(FileInfo f)
    {
        string x = f.Extension.ToLowerInvariant();
        if (new[] { ".msi", ".msix", ".msixbundle", ".appx", ".appxbundle" }.Contains(x)) return true;
        if (x != ".exe") return false;
        const string words = "setup|install"; // a program that just runs from Downloads is not an installer
        if (Regex.IsMatch(f.Name, words, RegexOptions.IgnoreCase)) return true;
        try { var v = FileVersionInfo.GetVersionInfo(f.FullName); return Regex.IsMatch(v.FileDescription + " " + v.OriginalFilename + " " + v.InternalName, words, RegexOptions.IgnoreCase); } catch { return false; }
    }

    // The folder a zip was unpacked to, or "". Every file in the zip must be there, with the same size.
    static string Unpacked(FileInfo zip)
    {
        try
        {
            string own = Path.Combine(zip.DirectoryName, Path.GetFileNameWithoutExtension(zip.Name)); var files = new List<KeyValuePair<string, long>>();
            using (var s = new FileStream(zip.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var z = new ZipArchive(s, ZipArchiveMode.Read))
                foreach (var e in z.Entries) if (e.Name != "") files.Add(new KeyValuePair<string, long>(e.FullName.Replace('/', '\\'), e.Length));
            if (files.Count == 0) return "";
            Func<string, bool> there = root => files.All(e => { var f = new FileInfo(Path.Combine(root, e.Key)); return f.Exists && f.Length == e.Value; });
            if (Directory.Exists(own) && there(own)) return own;
            var tops = files.Select(e => e.Key.Split('\\')[0]).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            return tops.Count == 1 && Directory.Exists(Path.Combine(zip.DirectoryName, tops[0])) && there(zip.DirectoryName) ? Path.Combine(zip.DirectoryName, tops[0]) : "";
        }
        catch { return ""; } // locked with a password, damaged or in use: treat it as an ordinary file
    }

    // A whole folder in Downloads is one thing to choose. False when part of it is only in the cloud or can't be read.
    static bool Inside(DirectoryInfo dir, out long bytes, out int files, out DateTime newest)
    {
        bytes = 0; files = 0; newest = Newest(dir); var stack = new Stack<DirectoryInfo>(); stack.Push(dir);
        try
        {
            while (stack.Count > 0)
                foreach (var e in stack.Pop().EnumerateFileSystemInfos())
                {
                    if (((int)e.Attributes & Cloud) != 0) return false;
                    var f = e as FileInfo;
                    if (f != null) { bytes += f.Length; files++; if (Newest(f) > newest) newest = Newest(f); }
                    else if ((e.Attributes & FileAttributes.ReparsePoint) == 0) stack.Push((DirectoryInfo)e);
                }
            return true;
        }
        catch (IOException) { return false; } catch (UnauthorizedAccessException) { Closed++; return false; }
    }

    public const string Installers = "Installers over a week old", Zips = "Zip files that are already unpacked", Old = "Not changed for 3 months", Rest = "Everything else";

    public static List<Choice> Downloads(string root, Action<double> tell)
    {
        var all = new List<Choice>(); if (root == "" || !Directory.Exists(root)) return all;
        var items = new DirectoryInfo(root).GetFileSystemInfos(); DateTime now = DateTime.UtcNow;
        for (int i = 0; i < items.Length; i++)
        {
            tell(100.0 * i / items.Length);
            try
            {
                var e = items[i]; var f = e as FileInfo;
                if (Hidden(e) || (e.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                if (f == null)
                {
                    long bytes; int files; DateTime newest;
                    if (((int)e.Attributes & 0x40000) != 0 || !Inside((DirectoryInfo)e, out bytes, out files, out newest) || files == 0) continue; // empty ones have their own page
                    all.Add(new Choice { Path = e.FullName, Name = e.Name, Bytes = bytes, Folder = true, When = newest, Group = (now - newest).TotalDays >= 90 ? Old : Rest, Note = "Folder with " + files + (files == 1 ? " file" : " files") + ", last changed " + Date(newest) + "." });
                    continue;
                }
                if (((int)f.Attributes & Cloud) != 0 || In(Unfinished, f.Name)) continue;
                double days = (now - Newest(f)).TotalDays; string from = "Downloaded " + Date(Newest(f)) + ".";
                if (days >= 7 && Installer(f)) { all.Add(Make(f, Installers, from + " Only needed to install again.")); continue; }
                string folder = f.Extension.Equals(".zip", StringComparison.OrdinalIgnoreCase) ? Unpacked(f) : "";
                if (folder != "") { var z = Make(f, Zips, "The folder “" + Path.GetFileName(folder) + "” holds the same files."); z.Keep = folder; all.Add(z); continue; }
                all.Add(Make(f, days >= 90 ? Old : Rest, from));
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        // A zip and its folder are the same files, so one of the two always stays.
        foreach (var d in all.Where(c => c.Folder)) if (all.Any(z => z.Keep.Equals(d.Path, StringComparison.OrdinalIgnoreCase))) { foreach (var z in all.Where(z => z.Keep.Equals(d.Path, StringComparison.OrdinalIgnoreCase))) z.Keep = d.Path; d.Keep = d.Path; }
        tell(100);
        var order = new[] { Installers, Zips, Old, Rest };
        return all.OrderBy(c => Array.IndexOf(order, c.Group)).ThenByDescending(c => c.Bytes).ToList();
    }

    // ---- exact copies

    static string Hash(FileInfo f, long atMost, Action<long> read)
    {
        try
        {
            using (var sha = new SHA256CryptoServiceProvider())
            using (var s = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 4096, FileOptions.SequentialScan))
            {
                var b = new byte[1048576]; long left = Math.Min(atMost, f.Length); if (s.Length != f.Length) return "";
                while (left > 0)
                {
                    int n = s.Read(b, 0, (int)Math.Min(b.Length, left)); if (n == 0) return "";
                    sha.TransformBlock(b, 0, n, null, 0); left -= n; read(n);
                }
                sha.TransformFinalBlock(b, 0, 0); return Convert.ToBase64String(sha.Hash);
            }
        }
        catch (IOException) { return ""; } catch (UnauthorizedAccessException) { return ""; }
    }

    // Same size first, then the start of the file, then all of it. Only files that match completely are called copies.
    public static List<Choice> Copies(List<string> roots, string downloads, Action<double> tell)
    {
        var outside = Outside(roots); var files = Walk(roots, f => f.Length >= 10240 && (In(Photos, f.Name) || In(Videos, f.Name) || In(Music, f.Name) || In(Documents, f.Name) || In(Archives, f.Name)) && outside(f), tell, 10);
        var likely = files.GroupBy(f => f.Length).Where(g => g.Count() > 1).SelectMany(g => g).ToList(); int at = 0;
        var start = likely.Select(f => { tell(10 + 10.0 * at++ / likely.Count); return new { f, hash = Hash(f, 65536, n => { }) }; }).Where(x => x.hash != "").ToList();
        var close = start.GroupBy(x => x.f.Length + x.hash).Where(g => g.Count() > 1).SelectMany(g => g.Select(x => x.f)).ToList();
        long all = Math.Max(1, close.Sum(f => f.Length)), done = 0;
        var full = close.Select(f => new { f, hash = Hash(f, long.MaxValue, n => { done += n; tell(20 + 80.0 * Math.Min(done, all) / all); }) }).Where(x => x.hash != "").ToList();
        tell(100);
        var sets = full.GroupBy(x => x.f.Length + x.hash).Where(g => g.Count() > 1).OrderByDescending(g => (g.Count() - 1) * g.First().f.Length);
        var l = new List<Choice>();
        foreach (var g in sets)
        {
            // The one worth keeping comes first: not in Downloads, not called a copy, and the oldest.
            var order = g.Select(x => x.f).OrderBy(f => downloads != "" && f.FullName.StartsWith(downloads + "\\", StringComparison.OrdinalIgnoreCase)).ThenBy(f => Regex.IsMatch(Path.GetFileNameWithoutExtension(f.Name), @"(\(\d+\)|\bcopy\b.*)$", RegexOptions.IgnoreCase)).ThenBy(f => f.CreationTimeUtc).ToList();
            foreach (var f in order) { var c = Make(f, order[0].Name + "|" + g.Key, f.Name + ", last changed " + Date(f.LastWriteTimeUtc) + "."); c.Keep = g.Key; l.Add(c); }
        }
        return l;
    }

    // ---- screenshots

    static bool IsShot(FileInfo f) { return Regex.IsMatch(f.Name, @"^(screen ?shot|screen_shot|screencapture)", RegexOptions.IgnoreCase) || f.DirectoryName.Split('\\').Any(p => p.Equals("Screenshots", StringComparison.OrdinalIgnoreCase)); }

    public static List<Choice> Shots(List<string> roots, Action<double> tell)
    {
        var all = roots.ToList(); string own = ShotFolder(); if (own != "" && Directory.Exists(own)) all.Add(own);
        var outside = Outside(all); return Walk(all, f => new[] { ".png", ".jpg", ".jpeg" }.Contains(f.Extension.ToLowerInvariant()) && (IsShot(f) || f.DirectoryName.Equals(own, StringComparison.OrdinalIgnoreCase)) && outside(f), tell, 100)
            .OrderBy(f => f.CreationTimeUtc).Select(f => Make(f, (DateTime.UtcNow - f.CreationTimeUtc).TotalDays >= 30 ? "Older than a month" : "From the last month", Date(f.CreationTimeUtc))).ToList();
    }

    // ---- photos that look almost the same

    public class Glance { public FileInfo File; public float[] Grey; public double R, G, B; }

    // A tiny version of the picture, 16 by 16 dots, evened out so that a little more light makes no difference.
    public static Glance See(FileInfo f)
    {
        try
        {
            const int n = 16; var b = new BitmapImage();
            using (var s = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; b.DecodePixelWidth = n; b.DecodePixelHeight = n; b.StreamSource = s; b.EndInit(); b.Freeze();
            }
            var p = new byte[n * n * 4]; new FormatConvertedBitmap(b, PixelFormats.Bgr32, null, 0).CopyPixels(p, n * 4, 0);
            var g = new Glance { File = f, Grey = new float[n * n] }; double mean = 0, spread = 0;
            for (int i = 0; i < n * n; i++)
            {
                double bl = p[i * 4], gr = p[i * 4 + 1], re = p[i * 4 + 2], v = 0.114 * bl + 0.587 * gr + 0.299 * re;
                g.B += bl / (n * n); g.G += gr / (n * n); g.R += re / (n * n); g.Grey[i] = (float)v; mean += v / (n * n);
            }
            foreach (float v in g.Grey) spread += (v - mean) * (v - mean);
            spread = Math.Sqrt(spread); if (spread < 8 * n) return null; // almost one flat colour, so nothing to compare
            for (int i = 0; i < n * n; i++) g.Grey[i] = (float)((g.Grey[i] - mean) / spread);
            return g;
        }
        catch { return null; } // not a picture Windows can read
    }

    // 1 means the same picture. Photos of the same moment are usually above 0.95.
    public static double Alike(Glance a, Glance b)
    {
        if (Math.Abs(a.R - b.R) > 30 || Math.Abs(a.G - b.G) > 30 || Math.Abs(a.B - b.B) > 30) return 0;
        double sum = 0; for (int i = 0; i < a.Grey.Length; i++) sum += a.Grey[i] * b.Grey[i];
        return sum;
    }

    public static List<Choice> Similar(List<string> roots, Action<double> tell)
    {
        var outside = Outside(roots); var files = Walk(roots, f => f.Length >= 20480 && new[] { ".jpg", ".jpeg", ".png", ".bmp", ".webp", ".heic", ".heif" }.Contains(f.Extension.ToLowerInvariant()) && !IsShot(f) && outside(f), tell, 5).OrderBy(f => f.LastWriteTimeUtc).ToList();
        var seen = new Glance[files.Count]; int done = 0;
        Parallel.For(0, files.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 3) }, (i, state) => {
            seen[i] = See(files[i]);
            try { tell(5 + 85.0 * Interlocked.Increment(ref done) / files.Count); } catch (OperationCanceledException) { state.Stop(); }
        });
        tell(90);
        var left = seen.Where(g => g != null).ToList(); var used = new bool[left.Count]; var groups = new List<List<Glance>>();
        for (int i = 0; i < left.Count; i++)
        {
            if (i % 50 == 0) tell(90 + 10.0 * i / left.Count);
            if (used[i]) continue;
            var g = new List<Glance> { left[i] }; // always compared with the first one, so a group can't drift away
            for (int j = i + 1; j < left.Count; j++) if (!used[j] && Alike(left[i], left[j]) >= 0.95) { used[j] = true; g.Add(left[j]); }
            if (g.Count > 1) groups.Add(g);
        }
        tell(100); int at = 0; var l = new List<Choice>();
        foreach (var g in groups.OrderByDescending(x => x.Sum(y => y.File.Length)))
        {
            at++;
            foreach (var x in g) { var c = Make(x.File, "similar|" + at, Date(x.File.LastWriteTimeUtc)); c.Keep = "similar " + at; l.Add(c); }
        }
        return l;
    }

    // A small picture for the page, the right way up.
    public static ImageSource Thumb(string file)
    {
        try
        {
            using (var s = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                int turn = 0;
                try { var m = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0].Metadata as BitmapMetadata; object o = m == null ? null : m.GetQuery("System.Photo.Orientation"); if (o is ushort) turn = (ushort)o == 6 ? 90 : (ushort)o == 8 ? 270 : (ushort)o == 3 ? 180 : 0; } catch { }
                s.Position = 0;
                var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 380; b.StreamSource = s; b.EndInit(); b.Freeze();
                if (turn == 0) return b;
                var t = new TransformedBitmap(b, new RotateTransform(turn)); t.Freeze(); return t;
            }
        }
        catch { return null; }
    }

    // ---- empty folders

    public static bool IsEmpty(string dir)
    {
        try { return Directory.Exists(dir) && !Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).Any(); } catch { return false; }
    }

    // True when there is no file anywhere below. An empty folder inside an empty folder isn't listed by itself.
    static bool Hollow(DirectoryInfo d, List<DirectoryInfo> found, Action tell)
    {
        tell(); if (Git(d.FullName)) return false; bool hollow = true; var mine = new List<DirectoryInfo>();
        try
        {
            foreach (var e in d.EnumerateFileSystemInfos())
            {
                var sub = e as DirectoryInfo;
                if (sub == null || Passed(sub) || ((int)sub.Attributes & Cloud) != 0) { hollow = false; continue; }
                if (Hollow(sub, found, tell)) mine.Add(sub); else hollow = false;
            }
        }
        catch (IOException) { hollow = false; } catch (UnauthorizedAccessException) { hollow = false; Closed++; }
        if (!hollow) found.AddRange(mine.Where(x => (DateTime.UtcNow - Newest(x)).TotalDays >= 7)); // a new one may be about to be used
        return hollow;
    }

    public static List<Choice> Hollows(List<string> roots, Action<double> tell)
    {
        var found = new List<DirectoryInfo>(); var all = new List<Choice>(); int at = 0;
        foreach (string r in roots)
        {
            double now = 100.0 * at++ / roots.Count; var list = new List<DirectoryInfo>(); var d = new DirectoryInfo(r);
            if (Hollow(d, list, () => tell(now))) try { list.AddRange(d.GetDirectories().Where(x => (DateTime.UtcNow - Newest(x)).TotalDays >= 7)); } catch (IOException) { } catch (UnauthorizedAccessException) { } // Documents and the like stay themselves
            found.AddRange(list);
        }
        tell(100);
        return found.GroupBy(d => d.FullName.ToLowerInvariant()).Select(g => g.First()).Where(d => !roots.Contains(d.FullName, StringComparer.OrdinalIgnoreCase)).OrderBy(d => d.FullName, StringComparer.CurrentCultureIgnoreCase)
            .Select(d => new Choice { Path = d.FullName, Name = d.Name, Folder = true, Empty = true, When = d.LastWriteTimeUtc, Group = "Nothing is in these", Note = "In " + Short(d.Parent.FullName) + ", made " + Date(d.CreationTimeUtc) + "." }).ToList();
    }

    // ---- what fills the storage

    static string Colour(string name) { return In(Photos, name) ? "Use3" : In(Videos, name) ? "Use2" : In(Documents, name) ? "Use4" : "Use5"; }

    // One colour of the picture, with the same numbers. Only the biggest: nobody goes through ten thousand rows.
    public static List<Choice> Kind(List<string> roots, string colour, string drive, Action<double> tell)
    {
        var all = Walk(roots.Where(r => r.StartsWith(drive, StringComparison.OrdinalIgnoreCase)).ToList(), f => Colour(f.Name) == colour, tell, 100).OrderByDescending(f => f.Length).ToList(); string name = all.Count > 300 ? "The 300 biggest" : "Biggest first";
        return all.Take(300).Select(f => Make(f, name, Where(f))).ToList();
    }

    // The picture after these files went to the Recycle Bin. A folder can hold every kind, so then only a new look is right: null.
    public static List<Slice> Less(List<Slice> l, List<Choice> gone, string drive)
    {
        if (l == null || gone.Any(c => c.Folder && !c.Empty)) return null;
        foreach (var c in gone.Where(x => !x.Folder && x.Path.StartsWith(drive, StringComparison.OrdinalIgnoreCase)))
        {
            string colour = Colour(Path.GetFileName(c.Path)); foreach (var s in l) if (s.Colour == colour) s.Bytes = Math.Max(0, s.Bytes - c.Bytes); else if (s.Colour == "Use6") s.Bytes += c.Bytes;
        }
        return l;
    }

    public static List<Slice> Use(List<string> roots, List<AppItem> apps, long bin, long usedBytes, string drive, Action<double> tell)
    {
        long photos = 0, videos = 0, docs = 0, other = 0, installed = 0;
        Walk(roots.Where(r => r.StartsWith(drive, StringComparison.OrdinalIgnoreCase)).ToList(), f => {
            switch (Colour(f.Name)) { case "Use3": photos += f.Length; break; case "Use2": videos += f.Length; break; case "Use4": docs += f.Length; break; default: other += f.Length; break; } return false; }, tell, 70);
        for (int i = 0; i < apps.Count; i++) { tell(70 + 30.0 * i / apps.Count); installed += 1024 * (apps[i].SizeKb > 0 ? apps[i].SizeKb : Catalog.Measure(apps[i])); }
        tell(100); bin = Math.Max(0, bin);
        long mine = photos + videos + docs + other + bin; installed = Math.Min(installed, Math.Max(0, usedBytes - mine)); // the sizes apps report are only about right
        return new List<Slice> {
            new Slice { Name = "Apps", Note = "About, as apps report it", Colour = "Use1", Bytes = installed },
            new Slice { Name = "Videos", Colour = "Use2", Bytes = videos },
            new Slice { Name = "Photos", Note = "Also screenshots", Colour = "Use3", Bytes = photos },
            new Slice { Name = "Documents", Colour = "Use4", Bytes = docs },
            new Slice { Name = "Music and other files", Note = "Also zip files and installers", Colour = "Use5", Bytes = other },
            new Slice { Name = "Recycle Bin", Note = "Emptying it makes this free", Colour = "Use6", Bytes = bin },
            new Slice { Name = "Windows and the rest", Note = "Windows, updates and app data", Colour = "UseRest", Bytes = Math.Max(0, usedBytes - mine - installed) } };
    }

    // ---- the last check before anything moves

    static bool Same(Choice c)
    {
        try { if (c.Empty) return IsEmpty(c.Path); if (c.Folder) return Directory.Exists(c.Path); var f = new FileInfo(c.Path); return f.Exists && f.Length == c.Bytes && f.LastWriteTimeUtc == c.When; } catch { return false; }
    }

    // Leaves out what changed since the look, and any set where nothing would stay.
    public static List<Choice> Ready(List<Choice> all, List<Choice> picked)
    {
        var out_ = picked.Where(c => c.Keep != "").Select(c => c.Keep).Distinct().Where(k => !all.Any(c => c.Keep == k && !picked.Contains(c) && Same(c))).ToList();
        return picked.Where(c => !out_.Contains(c.Keep) && Same(c)).ToList();
    }
}
