// Who made each app. Windows apps can carry a digital signature: a seal from a company whose name was checked by a third party.
// Broom reads that seal on this device only. It never goes online for it, so nothing leaves the device.
// A confirmed name says who made an app, not that the app is good. A missing one is common for small free apps.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;

public enum Trust { NotChecked, Confirmed, Unknown, Closer }

public class Maker
{
    public Trust Level; public string Signer = "", Why = "", File = "";

    // The short form under an app's name. "claimed" is the name the app gives itself.
    public string Text(string claimed)
    {
        if (Level == Trust.Confirmed) return claimed + Signer == "" ? "Part of Windows" : claimed != "" && Signer != "" && !Makers.Same(claimed, Signer) ? claimed + ", signed by " + Signer : (Signer != "" ? Signer : claimed) + ", confirmed";
        string n = claimed == "" ? "No company named" : claimed;
        return Level == Trust.Closer ? n + ", suspicious" : Level == Trust.Unknown && claimed != "" ? n + ", not confirmed" : n;
    }
}

public static class Makers
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct FileInfoW { public uint size; [MarshalAs(UnmanagedType.LPWStr)] public string path; public IntPtr file, subject; }
    [StructLayout(LayoutKind.Sequential)]
    struct Data { public uint size; public IntPtr policy, sip; public uint ui, revocation, choice; public IntPtr info; public uint action; public IntPtr state, url; public uint flags, context; public IntPtr settings; }

    [DllImport("wintrust.dll")] static extern int WinVerifyTrust(IntPtr window, ref Guid action, ref Data data);
    [DllImport("msi.dll", CharSet = CharSet.Unicode)] static extern int MsiGetProductInfo(string product, string property, StringBuilder value, ref int length);
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int SHLoadIndirectString(string source, StringBuilder value, int length, IntPtr reserved);

    // Windows' own answer about a file's signature. 0 means it is valid. Uses only what is already on the device.
    public static int Verify(string file)
    {
        var generic = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
        var f = new FileInfoW { path = file }; f.size = (uint)Marshal.SizeOf(typeof(FileInfoW));
        IntPtr p = Marshal.AllocHGlobal((int)f.size);
        try
        {
            Marshal.StructureToPtr(f, p, false);
            var d = new Data { ui = 2, choice = 1, info = p, action = 1, flags = 0x1000 | 0x10 }; d.size = (uint)Marshal.SizeOf(typeof(Data)); // no windows, no downloads
            int answer = WinVerifyTrust(new IntPtr(-1), ref generic, ref d);
            d.action = 2; WinVerifyTrust(new IntPtr(-1), ref generic, ref d); // lets Windows free what it kept
            return answer;
        }
        finally { Marshal.DestroyStructure(p, typeof(FileInfoW)); Marshal.FreeHGlobal(p); }
    }

    [DllImport("wintrust.dll", CharSet = CharSet.Unicode)] static extern bool CryptCATAdminAcquireContext2(out IntPtr admin, IntPtr system, string hash, IntPtr policy, uint flags);
    [DllImport("wintrust.dll")] static extern bool CryptCATAdminCalcHashFromFileHandle2(IntPtr admin, IntPtr file, ref uint size, byte[] hash, uint flags);
    [DllImport("wintrust.dll")] static extern IntPtr CryptCATAdminEnumCatalogFromHash(IntPtr admin, byte[] hash, uint size, uint flags, IntPtr previous);
    [DllImport("wintrust.dll")] static extern bool CryptCATAdminReleaseCatalogContext(IntPtr admin, IntPtr catalog, uint flags);
    [DllImport("wintrust.dll")] static extern bool CryptCATAdminReleaseContext(IntPtr admin, uint flags);

    // Parts of Windows and some drivers carry no seal themselves. Windows keeps a protected list with the fingerprint of each one.
    static bool InWindowsList(string file)
    {
        IntPtr admin;
        foreach (string kind in new[] { "SHA256", "SHA1" })
        {
            if (!CryptCATAdminAcquireContext2(out admin, IntPtr.Zero, kind, IntPtr.Zero, 0)) continue;
            try
            {
                using (var s = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    uint size = 64; var hash = new byte[64]; if (!CryptCATAdminCalcHashFromFileHandle2(admin, s.SafeFileHandle.DangerousGetHandle(), ref size, hash, 0)) continue;
                    IntPtr c = CryptCATAdminEnumCatalogFromHash(admin, hash, size, 0, IntPtr.Zero); if (c == IntPtr.Zero) continue;
                    CryptCATAdminReleaseCatalogContext(admin, c, 0); return true;
                }
            }
            catch { }
            finally { CryptCATAdminReleaseContext(admin, 0); }
        }
        return false;
    }

    static string Signer(string file)
    {
        try { using (var c = new X509Certificate2(X509Certificate.CreateFromSignedFile(file))) { string n = Part(c.SubjectName.Decode(X500DistinguishedNameFlags.UseNewLines), "O"); return n != "" ? n : c.GetNameInfo(X509NameType.SimpleName, false); } }
        catch { return ""; }
    }

    static string Part(string subject, string key) { var m = Regex.Match(subject, @"(?:^|[\r\n,]\s*)" + key + @"=(?:""((?:[^""]|"""")+)""|([^\r\n]+))"); return m.Success ? (m.Groups[1].Value + m.Groups[2].Value).Replace("\"\"", "\"").Trim() : ""; }

    // Names that fake apps like to borrow.
    static readonly string[] Famous = { "microsoft", "google", "apple", "adobe", "intel", "hp", "hewlett", "zoom", "canva", "bitdefender", "anthropic", "openai", "mozilla", "nvidia", "amd", "realtek", "oracle", "spotify", "brave", "whatsapp", "meta", "discord", "valve" };
    static string First(string name) { return Regex.Match(name.ToLowerInvariant(), @"[\p{L}\p{N}]+").Value; }
    static string Short(string name) { string f = First(name); return f == "hewlett" ? "hp" : f.StartsWith("asustek") ? "asus" : f == "advanced" ? "amd" : f; }
    public static bool Same(string a, string b) { return Short(a) != "" && Short(a) == Short(b); }

    // Big companies sometimes forget to sign one small program. It must sit in the company's own folder in Program Files, where only an administrator
    // can add files, next to a program with that company's valid signature. That makes it likely, not proven, so it is never "confirmed".
    static bool Beside(string file, string claimed)
    {
        try
        {
            string full = Path.GetFullPath(file), folder = Path.GetDirectoryName(full);
            string home = new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }.Select(f => Environment.GetFolderPath(f)).FirstOrDefault(f => f != "" && Leftovers.Inside(full, f));
            if (home == null || !Same(full.Substring(home.Length + 1).Split('\\')[0], claimed)) return false;
            return Directory.GetFiles(folder, "*.exe").Where(f => !f.Equals(full, StringComparison.OrdinalIgnoreCase)).Take(20).Any(f => Verify(f) == 0 && Same(Signer(f), claimed));
        }
        catch { return false; }
    }

    public static Maker OfFile(string file, string claimed)
    {
        var m = new Maker { File = file, Level = Trust.Unknown };
        uint answer = unchecked((uint)Verify(file));
        if (answer != 0x800B0100) m.Signer = Signer(file);
        switch (answer)
        {
            case 0: m.Why = "signed"; m.Level = Trust.Confirmed;
                if (m.Signer != "" && Famous.Contains(First(claimed)) && !Same(claimed, m.Signer)) { m.Level = Trust.Closer; m.Why = "other"; } // borrows a well-known name
                return m;
            case 0x80096010: m.Level = Trust.Closer; m.Why = "changed"; return m;             // the file isn't what the company signed
            case 0x800B010C: case 0x800B0111: m.Level = Trust.Closer; m.Why = "blocked"; return m; // withdrawn, or distrusted by Windows
            case 0x800B0100: case 0x800B0003: case 0x800B0004:
                if (InWindowsList(file)) { m.Level = Trust.Confirmed; m.Why = "windows"; return m; }
                m.Why = "none"; break;
            default: m.Why = "weak"; break;                                                    // self-made or out of date
        }
        if (Famous.Contains(First(claimed))) { if (m.Why == "none" && Beside(file, claimed)) m.Why = "beside"; else { m.Level = Trust.Closer; m.Why = "famous"; } }
        else if (Leftovers.Inside(file, Path.GetTempPath().TrimEnd('\\'))) { m.Level = Trust.Closer; m.Why = "temp"; }
        return m;
    }

    public static Maker Of(AppItem a)
    {
        if (a.IsStore)
        {
            // Windows only installs these when the signature is right, and the name in it can't be made up.
            bool ok = a.Kind == "Store" || a.Kind == "System" || a.Kind == "Developer" || a.Kind == "Enterprise";
            return new Maker { Level = a.Kind == "" ? Trust.NotChecked : ok ? Trust.Confirmed : Trust.Unknown, Signer = ok ? a.Publisher : "", Why = a.Kind == "Store" || a.Kind == "System" ? "store" : ok ? "outside" : "none" };
        }
        string file = FileOf(a);
        return file == "" ? new Maker { Level = Trust.Unknown, Why = "nofile" } : OfFile(file, a.Publisher);
    }

    // ---- which file stands for an app

    static bool IsProgram(string f) { return f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(f); }
    static bool Helper(string f) { return Regex.IsMatch(Path.GetFileName(f), @"unins|setup|install|update|crash|helper|elevat|report", RegexOptions.IgnoreCase); }

    // Its main program. If that can't be found: its uninstaller, or the installer Windows kept.
    public static string FileOf(AppItem a)
    {
        try
        {
            string icon = Regex.Replace(a.IconPath.Trim().Trim('"'), @"""?,\s*-?\d+$", "");
            if (icon.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !IsProgram(icon)) icon = "";
            if (icon != "" && !Helper(icon)) return icon;
            if (Leftovers.InAppFolder(a.Location))
            {
                string near = a.Name.Replace(" ", "");
                var all = Directory.GetFiles(a.Location, "*.exe").Where(f => !Helper(f)).OrderByDescending(f => near.StartsWith(Path.GetFileNameWithoutExtension(f).Replace(" ", ""), StringComparison.OrdinalIgnoreCase)).ThenByDescending(f => new FileInfo(f).Length).ToList();
                if (all.Count > 0) return all[0];
            }
            if (icon != "") return icon;
            string file, args, windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (Catalog.Split(a.Command, out file, out args) && !Leftovers.Inside(file, windows)) return file;
            string code = a.KeyPath.Substring(a.KeyPath.LastIndexOf('\\') + 1); int n = 1024; var kept = new StringBuilder(n);
            if (code.StartsWith("{") && MsiGetProductInfo(code, "LocalPackage", kept, ref n) == 0 && File.Exists(kept.ToString())) return kept.ToString();
        }
        catch { }
        return "";
    }

    // The name a Store app shows. Some only give a reference to a text in their own files, which Windows looks up.
    public static string StoreName(string shown, string full, string name, string subject)
    {
        if (shown.StartsWith("ms-resource:", StringComparison.OrdinalIgnoreCase))
        {
            string key = shown.Substring(12).TrimStart('/'); var text = new StringBuilder(512);
            foreach (string at in new[] { "ms-resource://" + name + "/resources/" + key, "ms-resource://" + name + "/" + key, shown })
                if (SHLoadIndirectString("@{" + full + "?" + at + "}", text, text.Capacity, IntPtr.Zero) == 0 && text.Length > 0) return text.ToString().Trim();
            shown = "";
        }
        if (shown != "") return shown;
        string from = Part(subject, "O"); if (from == "") from = Regex.Match(subject, @"CN=""?([^,""]+)").Groups[1].Value;
        return Regex.IsMatch(from, @"^[0-9A-Fa-f\-]{36}$") ? "" : from;
    }

    // ---- what was found last time, in "makers.txt". Only used while the app's file is still the same one.

    const string Note = "makers.txt";
    static string Key(AppItem a) { return (a.IsStore ? a.Package : a.Hive + " " + a.View + " " + a.KeyPath).Replace('\t', ' '); }
    static string Stamp(string file) { if (file == "") return ""; var f = new FileInfo(file); return f.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture) + " " + f.Length.ToString(CultureInfo.InvariantCulture); }

    public static void Remember(List<AppItem> apps)
    {
        var lines = new List<string>();
        foreach (var a in apps.Where(x => x.Made.Level != Trust.NotChecked)) try { var m = a.Made; lines.Add(string.Join("\t", new[] { Key(a), m.File, Stamp(m.File), m.Level.ToString(), m.Signer.Replace('\t', ' '), m.Why })); } catch { }
        Notes.Write(Note, lines, false);
    }

    public static bool Asked { get { return Notes.Read(Note).Length > 0; } }

    // For every app: what is known about it, or "not checked" for new and changed ones.
    public static Dictionary<AppItem, Maker> Known(List<AppItem> apps)
    {
        var old = new Dictionary<string, string[]>();
        foreach (string line in Notes.Read(Note)) { var p = line.Split('\t'); if (p.Length == 6) old[p[0]] = p; }
        var d = new Dictionary<AppItem, Maker>();
        foreach (var a in apps)
        {
            string[] p; Trust level; var m = new Maker();
            try { if (old.TryGetValue(Key(a), out p) && Enum.TryParse(p[3], out level) && (p[1] == "" || File.Exists(p[1])) && Stamp(p[1]) == p[2]) m = new Maker { File = p[1], Level = level, Signer = p[4], Why = p[5] }; } catch { }
            d[a] = m;
        }
        return d;
    }

    // ---- the apps that start with Windows

    static readonly Dictionary<string, Maker> seen = new Dictionary<string, Maker>(StringComparer.OrdinalIgnoreCase);

    public static void Fill(List<StartupApp> start)
    {
        foreach (var s in start)
            try
            {
                if (s.Made.Level != Trust.NotChecked || s.Path == "") continue; // Store apps are already known
                string file = s.Path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? Target(s.Path)[0] : s.Path; if (file == "" || !File.Exists(file)) continue;
                s.Company = Catalog.Named(FileVersionInfo.GetVersionInfo(file).CompanyName);
                string key = file + " " + Stamp(file); Maker m; lock (seen) if (!seen.TryGetValue(key, out m)) m = null;
                if (m == null) { m = OfFile(file, s.Company); lock (seen) seen[key] = m; }
                s.Made = m;
            }
            catch { }
    }

    // The program a shortcut opens, and what it gets told.
    public static string[] Target(string shortcut)
    {
        Type t = Type.GetTypeFromProgID("WScript.Shell"); if (t == null) return new[] { "", "" };
        dynamic shell = Activator.CreateInstance(t); dynamic to = shell.CreateShortcut(shortcut); return new[] { (string)to.TargetPath ?? "", (string)to.Arguments ?? "" };
    }

    // ---- the words in the panel about one app

    public static string Explain(AppItem a)
    {
        var m = a.Made; string claim = a.Publisher == "" ? "It doesn't name a company." : "It says it's made by " + a.Publisher + ".";
        const string care = "\n\nDid you, or someone you trust, install it on purpose? Then it's probably fine. If you don't know it, scan its file with your antivirus: choose Show its file, then right-click the file. You can also remove the app.";
        switch (m.Why)
        {
            case "signed": return "The company is confirmed: " + m.Signer + "." + (a.Publisher == "" || Same(a.Publisher, m.Signer) ? "" : "\n\nThe app calls its maker " + a.Publisher + ". Two names are common.")
                + "\n\nIts signature is valid, so this is who made it. That doesn't say if the app is good.";
            case "windows": return "The company is confirmed" + (a.Publisher == "" ? "." : ": " + a.Publisher + ".") + "\n\nIt's a protected part of Windows.";
            case "other": return "This app looks suspicious. " + claim + " But it was signed by " + m.Signer + ", which is a different company. Fake apps like to use well-known names." + care;
            case "store": return "The company is confirmed" + (a.Publisher == "" ? "." : ": " + a.Publisher + ".") + "\n\nIt's from the Microsoft Store, and Windows checked its signature.";
            case "outside": return "The company is confirmed" + (a.Publisher == "" ? "." : ": " + a.Publisher + ".") + "\n\nIt's not from the Microsoft Store, but Windows checked its signature.";
            case "changed": return "This app looks suspicious. It was signed by " + (m.Signer == "" ? "a company" : m.Signer) + ", but its file was changed after that. A virus can do this, and so can a broken update.\n\nScan its file with your antivirus: choose Show its file, then right-click the file. If you still want the app, install it again from its own website.";
            case "blocked": return "This app looks suspicious. Its signature was withdrawn, or Windows doesn't trust it any more.\n\nScan its file with your antivirus: choose Show its file, then right-click the file. If you don't need the app, remove it.";
            case "famous": return "This app looks suspicious. " + claim + " Programs from a company that size are nearly always signed, and this one isn't. It can still be real, but fake apps like to use well-known names." + care;
            case "beside": return "Broom can't confirm the company. " + claim + " It isn't signed, but it sits in that company's own folder, next to a program with the company's valid signature. So it's probably real, but not proven." + care;
            case "temp": return "This app looks suspicious. " + claim + " It isn't signed, and it runs from the folder for temporary files, where normal apps don't live." + care;
            case "weak": return "Broom can't confirm the company. " + claim + " It's signed" + (m.Signer == "" ? "" : " as " + m.Signer) + ", but the signature is out of date or was made by the app's own maker, so nobody checked the name." + care;
            case "nofile": return "Broom can't confirm the company. " + claim + " Broom didn't find its main program, so there was nothing to check." + care.Replace(" scan its file with your antivirus: choose Show its file, then right-click the file. You can also remove the app.", " look it up, or remove it.");
            case "none": return "Broom can't confirm the company. " + claim + " It has no digital signature to prove the name.\n\nThat doesn't mean it's bad. Many small free apps don't have one." + care;
        }
        return claim + "\n\nThat is only what the app says about itself. Choose Check the companies above the list to see if it's true.";
    }
}
