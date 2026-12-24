// Newer versions of Broom itself. They come only from the releases of github.com/markus1525/broom, over HTTPS, and only when the version number is higher.
// How a release has to look, because every older Broom depends on it:
//   tag "v2.0", one file "Broom-2.0.zip" with a folder "Broom" inside that holds Broom.exe, and a text with a line "**New in 2.0**" and the news below it.
//   GitHub itself adds the SHA-256 of the file. It shows that the download isn't damaged. It can't show that the GitHub account is still in the right hands.
// The new Broom.exe is started with "--updated" and the number of the old process. When its window is there, it sets the event "Local\Broom updated <number>". Without that, the old one comes back.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

public class Release { public Version Number; public string Name = "", News = "", Hash = ""; public long Bytes; }

// What to tell the user when a step didn't work.
public class Told : Exception { public Told(string text) : base(text) { } }

public static class SelfUpdate
{
    public const string Page = "https://github.com/markus1525/broom/releases/latest";
    static string Dir { get { return AppDomain.CurrentDomain.BaseDirectory; } }
    static string Me { get { return Assembly.GetExecutingAssembly().Location; } }
    static string Old { get { return Path.Combine(Dir, "Broom-old.exe"); } }
    static string Folder { get { return Notes.PathOf("update"); } }
    static string Fresh { get { return Path.Combine(Folder, "Broom", "Broom.exe"); } }

    static Version Now
    {
        get
        {
#if TEST
            string v = Path.Combine(Dir, "version.txt"); if (File.Exists(v)) return Full(File.ReadAllText(v).Trim()); // the test copy can pretend to be older
#endif
            return Assembly.GetExecutingAssembly().GetName().Version;
        }
    }
    static Version Full(string s) { var v = new Version(s); return new Version(v.Major, v.Minor, Math.Max(0, v.Build), 0); }
    public static string Name { get { return Now.Major + "." + Now.Minor + (Now.Build > 0 ? "." + Now.Build : ""); } }

    static string Address(string tag, string file)
    {
#if TEST
        string f = Path.Combine(Dir, "update-from.txt"); if (File.Exists(f)) return File.ReadAllText(f).Trim() + (file == "" ? "latest" : file); // a made-up release on this machine
#endif
        return file == "" ? "https://api.github.com/repos/markus1525/broom/releases/latest" : "https://github.com/markus1525/broom/releases/download/" + tag + "/" + file;
    }

    // Sends only what every request has, and the word "Broom", because GitHub wants a name.
    static HttpWebResponse Ask(string address)
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12; // without this line .NET would try an older kind first
        var q = (HttpWebRequest)WebRequest.Create(address); q.UserAgent = "Broom"; q.Timeout = 20000; q.ReadWriteTimeout = 20000;
        try
        {
            var a = (HttpWebResponse)q.GetResponse();
            if (address.StartsWith("https:") && a.ResponseUri.Scheme != "https") { a.Close(); throw new Told("The connection to GitHub wasn't safe, so Broom stopped."); }
            return a;
        }
        catch (WebException e)
        {
            var a = e.Response as HttpWebResponse; if (a == null) throw new Told("Broom couldn't reach GitHub. Check your internet connection and try again.");
            int code = (int)a.StatusCode; a.Close();
            throw new Told(code == 403 || code == 429 ? "GitHub allows only some checks each hour from one internet address. Try again in an hour." : code == 404 ? "GitHub has no version of Broom to download right now." : "GitHub has a problem right now (" + code + "). Try again later.");
        }
    }

    // The newest release when it's newer than this Broom, or null.
    public static Release Check()
    {
        try
        {
            string json; using (var a = Ask(Address("", ""))) using (var r = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) json = r.ReadToEnd();
            var d = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(json); string tag = d["tag_name"] as string ?? "";
            if (!Regex.IsMatch(tag, @"^v\d{1,4}\.\d{1,4}(\.\d{1,4})?$") || true.Equals(d["draft"]) || true.Equals(d["prerelease"])) return null;
            var n = new Release { Name = tag.Substring(1), Number = Full(tag.Substring(1)), News = News(d["body"] as string ?? "") }; if (n.Number <= Now) return null;
            foreach (Dictionary<string, object> f in (IEnumerable)d["assets"])
            {
                if (f["name"] as string != "Broom-" + n.Name + ".zip") continue;
                n.Bytes = Convert.ToInt64(f["size"]); object hash; var m = Regex.Match(f.TryGetValue("digest", out hash) ? hash as string ?? "" : "", "^sha256:([0-9a-fA-F]{64})$"); n.Hash = m.Groups[1].Value.ToLowerInvariant();
            }
            return n;
        }
        catch (Told) { throw; }
        catch (IOException) { throw new Told("The connection stopped. Try again."); }
        catch (WebException) { throw new Told("The connection stopped. Try again."); }
        catch (Exception) { throw new Told("Broom didn't understand GitHub's answer. Try again later, or look at the page."); }
    }

    // The lines under "New in", without the marks GitHub uses for its layout.
    static string News(string body)
    {
        var lines = body.Replace("\r", "").Split('\n').Select(l => l.Trim()).ToList(); int at = lines.FindIndex(l => l.TrimStart('*', '#', ' ').StartsWith("New in"));
        if (at >= 0) lines = lines.Skip(at + 1).SkipWhile(l => l == "").TakeWhile(l => l != "").ToList();
        string s = string.Join("\n", lines.Select(l => Regex.Replace(l, @"^[-*] ", "•  "))); s = Regex.Replace(s, @"\[([^\]]*)\]\([^)]*\)", "$1").Replace("**", "").Replace("`", "").Trim();
        return s.Length > 900 ? s.Substring(0, 900) + "…" : s;
    }

    // Downloads, compares and unpacks. Broom itself is still untouched after this.
    public static void Get(Release r, Action<double> progress, Func<bool> stop)
    {
        if (r.Bytes <= 0) throw new Told("This version has no file that Broom can install by itself.");
        if (r.Hash == "") throw new Told("This version has no checksum, so Broom can't see if the download is complete. Nothing was installed.");
        try { string t = Path.Combine(Dir, "Broom-try.tmp"); File.WriteAllText(t, ""); File.Delete(t); Clear(); Directory.CreateDirectory(Folder); }
        catch { throw new Told("Windows doesn't let Broom change its own folder, so nothing was updated. Move the Broom folder to one of your own, such as Documents, or download the new version yourself."); }
        try
        {
            string zip = Path.Combine(Folder, "new.zip"); long done = 0;
            using (var a = Ask(Address("v" + r.Name, "Broom-" + r.Name + ".zip"))) using (var from = a.GetResponseStream()) using (var to = File.Create(zip))
            {
                var part = new byte[65536]; int n;
                while ((n = from.Read(part, 0, part.Length)) > 0) { if (stop()) throw new OperationCanceledException(); to.Write(part, 0, n); done += n; if (done > r.Bytes) break; progress(100.0 * done / r.Bytes); }
            }
            string hash; using (var h = SHA256.Create()) using (var f = File.OpenRead(zip)) hash = BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
            if (done != r.Bytes || hash != r.Hash) throw new Told("The download is damaged or not complete, so Broom threw it away. Nothing was installed. Try again.");
            string root = Path.GetFullPath(Folder) + Path.DirectorySeparatorChar;
            using (var f = File.OpenRead(zip)) using (var z = new ZipArchive(f, ZipArchiveMode.Read))
                foreach (var e in z.Entries.Where(x => x.Name != "" && x.FullName.Replace('\\', '/').StartsWith("Broom/")))
                {
                    string p = Path.GetFullPath(Path.Combine(Folder, e.FullName)); if (!p.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException();
                    Directory.CreateDirectory(Path.GetDirectoryName(p)); using (var i = e.Open()) using (var o = File.Create(p)) i.CopyTo(o);
                }
            var name = AssemblyName.GetAssemblyName(Fresh); if (name.Name != "Broom" || name.Version != r.Number) throw new InvalidDataException();
        }
        catch (Exception e)
        {
            Clear(); if (e is Told || e is OperationCanceledException) throw;
            if (e is WebException) throw new Told("The connection stopped, so nothing was installed. Try again.");
            throw new Told(e is IOException && !(e is FileNotFoundException) && !(e is DirectoryNotFoundException) ? "The download stopped, so nothing was installed. Check your internet connection and the free space, and try again." : "The download isn't the right version of Broom, so nothing was installed.");
        }
    }

    static string Event(int pid) { return @"Local\Broom updated " + pid; }

    // Puts the new Broom.exe in the place of this one, which Windows allows while it runs, and starts it. The old one is kept until the new window is there. Ends well, or tells what happened.
    public static void Swap()
    {
        bool open = false; Process p = null;
        using (var ready = new EventWaitHandle(false, EventResetMode.ManualReset, Event(Process.GetCurrentProcess().Id)))
        {
            try { File.Delete(Old); File.Move(Me, Old); } catch { Clear(); throw new Told("Windows didn't let Broom replace itself, so nothing was updated. Another copy may still be running. Restart the device and try again."); }
            try
            {
                File.Move(Fresh, Me); p = Process.Start(new ProcessStartInfo(Me, "--updated " + Process.GetCurrentProcess().Id) { UseShellExecute = false });
#if TEST
                const int most = 60;
#else
                const int most = 240;
#endif
                for (int i = 0; i < most && !open && !p.HasExited; i++) open = ready.WaitOne(250);
            }
            catch { }
            if (open || ready.WaitOne(0)) return;
        }
        try { if (p != null && !p.HasExited) { p.Kill(); p.WaitForExit(5000); } } catch { }
        for (int i = 0; i < 40; i++) try { File.Delete(Me); File.Move(Old, Me); Clear(); throw new Told("The new version didn't open properly, so Broom " + Name + " is back. Your settings and history are still there."); } catch (IOException) { Thread.Sleep(250); } catch (UnauthorizedAccessException) { Thread.Sleep(250); }
        throw new Told("The new version didn't open properly, and Windows didn't let Broom put the old one back. It's in the same folder, as Broom-old.exe. You can open it there.");
    }

    // In the new Broom: its window is there.
    public static void Ready(int pid) { try { using (var e = EventWaitHandle.OpenExisting(Event(pid))) e.Set(); } catch { } }

    // In the new Broom: waits until the old one has closed, takes over the other files, such as the font, and removes what is left. True when there was something.
    public static void Finish(int pid)
    {
        try { using (var p = Process.GetProcessById(pid)) p.WaitForExit(30000); } catch { }
        string from = Path.Combine(Folder, "Broom");
        try { foreach (string f in Directory.GetFiles(from)) if (Path.GetFileName(f) != "Broom.exe") try { File.Copy(f, Path.Combine(Dir, Path.GetFileName(f)), true); } catch { } } catch { } // a file that is the same and in use stays
        Clean();
    }

    // What an update that was cut off left behind.
    public static void Clean() { Clear(); for (int i = 0; i < 8 && File.Exists(Old) && File.Exists(Path.Combine(Dir, "Broom.exe")); i++) try { File.Delete(Old); } catch { Thread.Sleep(500); } }
    static void Clear() { try { if (Directory.Exists(Folder)) Directory.Delete(Folder, true); } catch { } }
}
