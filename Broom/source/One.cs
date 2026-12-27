// Safety, two smaller things: a scan of one file, such as a download before it's opened, and a reminder for the safety check once a week.
// The file is only read. Microsoft Defender looks at it if it's on, otherwise ClamAV if the user has it. Broom never calls a file safe, only says that nothing was found.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

public class Verdict { public string By = "", Threat = "", Trouble = ""; } // no threat and no trouble: nothing was found

public static class OneFile
{
    public const string Microsoft = "Microsoft Defender", Clam = "ClamAV";
    const long Limit = 2000000000; // the most ClamAV takes. The big scan stops at 100 MB for each file, to be done sooner

    // Defender's own program for scans, or "" when Defender is off, such as with another antivirus.
    static string Defender
    {
        get
        {
#if TEST
            string p = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "defender", "MpCmdRun.exe"); return File.Exists(p) ? p : "";
#else
            try
            {
                var d = PagesView.Ask(@"root\Microsoft\Windows\Defender", "MSFT_MpComputerStatus", "AntivirusEnabled").FirstOrDefault(); if (d == null || !true.Equals(d["AntivirusEnabled"])) return "";
                string at = ""; using (var k = global::Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows Defender")) if (k != null) at = (k.GetValue("InstallLocation") ?? "").ToString();
                return new[] { at, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Windows Defender") }.Where(x => x != "").Select(x => Path.Combine(x, "MpCmdRun.exe")).FirstOrDefault(File.Exists) ?? "";
            }
            catch { return ""; }
#endif
        }
    }

    // Who can look at a file on this device, the best first.
    public static List<string> Scanners() { var l = new List<string>(); if (Defender != "") l.Add(Microsoft); if (Virus.Scanner != "") l.Add(Clam); return l; }

    // Why a file can't be looked at, or "".
    public static string Unfit(string path)
    {
        try
        {
            if (Directory.Exists(path)) return "That's a folder. Broom looks at one file at a time.";
            var f = new FileInfo(path); if (!f.Exists) return "Broom can't find that file.";
            if (((int)f.Attributes & Personal.Cloud) != 0) return "That file is only in the cloud. Open its folder and download it first.";
            return f.Length == 0 ? "That file is empty, so there's nothing to scan." : "";
        }
        catch (Exception e) { return "Broom can't read that file. Windows said: " + e.Message; }
    }

    // What Defender's program said. It ends with 0 when it found nothing, and with 2 for a virus, but also when it couldn't work.
    public static Verdict Read(int code, string said)
    {
        var v = new Verdict { By = Microsoft }; var m = Regex.Match(said, @"^\s*Threat\s*:\s*(\S.*?)\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        if (m.Success) v.Threat = m.Groups[1].Value; else if (Regex.IsMatch(said, @"found [1-9]\d* threat", RegexOptions.IgnoreCase)) v.Threat = "a known threat";
        else if (code != 0 || !Regex.IsMatch(said, "found no threats", RegexOptions.IgnoreCase)) v.Trouble = Microsoft + " couldn't look at it.";
        return v;
    }

    // What ClamAV said. It leaves out what's too big or locked with a password, and calls that fine unless it's asked to say so.
    public static Verdict Read(Virus.Result r)
    {
        var v = new Verdict { By = Clam }; string name = r == null || r.Bad.Count == 0 ? "" : r.Bad[0].Note;
        if (name.StartsWith("Heuristics.Encrypted")) v.Trouble = "It's locked with a password, so ClamAV can't look inside. Be careful if a stranger sent you the password."; else if (name.StartsWith("Heuristics.Limits")) v.Trouble = "There's too much in it for ClamAV to look at all of it.";
        else if (name != "") v.Threat = name; else if (r == null || r.Looked == 0) v.Trouble = "ClamAV couldn't look at it.";
        return v;
    }

    // Asks the first scanner, and the next one only if that one couldn't look.
    public static Verdict Scan(string path, List<string> by)
    {
        Directory.CreateDirectory(Virus.Folder); var v = new Verdict { Trouble = "No scanner is ready." };
        foreach (string s in by)
        {
            if (s == Microsoft) { var said = new StringBuilder(); int code = Virus.Run(Defender, "-Scan -ScanType 3 -File \"" + path + "\" -DisableRemediation", l => said.AppendLine(l)); v = Read(code, said.ToString()); }
            else if (new FileInfo(path).Length > Limit) v = new Verdict { By = Clam, Trouble = "It's over 2 GB, which is too big for ClamAV." };
            else v = Virus.Refresh() ? Read(Virus.Scan(new List<FileInfo> { new FileInfo(path) }, x => { }, " --alert-encrypted=yes --alert-exceeds-max=yes --max-filesize=2000M --max-scansize=2000M --max-scantime=600000")) : new Verdict { By = Clam, Trouble = "The virus list didn't arrive. Check the internet and try again." };
            if (v.Trouble == "") break;
        }
        if (v.Threat == "" && !File.Exists(path)) v = new Verdict { By = v.By, Trouble = "It's gone. Your antivirus may have taken it away already." };
        return v;
    }
}

public partial class PagesView
{
    Sure one; // what came out for the last single file

    void OnePart()
    {
        var b = Small("Choose a file", "Choose a file to scan", ChooseOne); b.IsEnabled = working == ""; Row("\uE8E5", "Scan one file", "Before you open a download. Drop it anywhere on this window, or choose it", b, true);
        if (one != null) Shown(one);
    }

    public void ChooseOne()
    {
        if (!Free()) return;
#if TEST
        string[] test = Notes.Read("one.txt"); if (test.Length > 0) { AskOne(test); return; } // the test copy has no window of Windows for choosing
#endif
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose a file to scan", InitialDirectory = Personal.DownloadFolder(), DereferenceLinks = false }; if (d.ShowDialog(win) == true) AskOne(new[] { d.FileName });
    }

    public async void AskOne(string[] files)
    {
        if (!Free()) return; if (files.Length != 1) { say("Broom looks at one file at a time."); return; }
        string path = files[0], name = Path.GetFileName(path), no = await Task.Run(() => OneFile.Unfit(path)); if (no != "") { say(no); return; }
        var by = await Task.Run(() => OneFile.Scanners());
        if (by.Count == 0)
        {
            ask("No virus scanner is ready", "Broom can't check " + name + ". It uses Microsoft Defender, which is off, or ClamAV, which isn't on this device.\n\nIf you have another antivirus, right-click the file and choose its scan.\n\nOr get ClamAV. It's free.", "Get ClamAV", GetScanner); return;
        }
        ask("Scan " + name + "?", (by[0] == OneFile.Microsoft ? "Microsoft Defender looks inside the file. Defender follows its own settings in Windows, so it may ask Microsoft about it." : "ClamAV looks inside the file, which stays on this device. First ClamAV gets its newest virus list from the internet, if the last one is from yesterday or older.") + "\n\nThe file isn't opened or changed. A scan only knows viruses that others found before, so it can't promise that a file is harmless.", "Scan", delegate { ScanOne(path, name, by); });
    }

    async void ScanOne(string path, string name, List<string> by)
    {
        if (!Free()) return; one = null; go("Safety"); Guardian = "virus"; Virus.Begin(); var began = DateTime.Now; Verdict v = null; string failed = "";
        try { v = await Work("Scanning " + name + "…", t => OneFile.Scan(path, by)); } catch (OperationCanceledException) { Mine(); say("Stopped. Nothing was changed."); return; } catch (Exception e) { failed = e.Message; }
        At = ""; if (v == null) v = new Verdict { Trouble = "Windows said: " + failed };
        bad.RemoveAll(c => c.Path.Equals(path, StringComparison.OrdinalIgnoreCase)); string text;
        if (v.Threat != "")
        {
            text = name + " looks dangerous. Don't open it."; try { var f = new FileInfo(path); bad.Insert(0, new Choice { Path = path, Name = name, Note = v.Threat, Bytes = f.Length, When = f.LastWriteTimeUtc }); } catch { }
        }
        else if (v.Trouble != "") { text = "Broom couldn't check " + name + ". " + v.Trouble; one = new Sure { Title = "Not checked: " + name, Note = v.Trouble, Level = 1 }; }
        else { text = v.By + " found nothing in " + name + "."; one = new Sure { Title = "Nothing found in " + name, Note = v.By + " looked at it at " + began.ToString("HH:mm") + ". That's no promise, so open it only if you know who it's from", File = path }; }
        Mine(); say(text); Finished("The file scan is done", text, began, "Safety");
    }

    // ---- a reminder once a week, only when Broom is opened. Off until the user turns it on

    public static bool Weekly { get { return Prefs.Get("safetyweekly", "off") == "on"; } }
    static DateTime LastSafety { get { DateTime d; return DateTime.TryParseExact(Prefs.Get("safetychecked", ""), "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : DateTime.MinValue; } }
    public static bool SafetyDue { get { return Weekly && (DateTime.Now - LastSafety).TotalDays >= 7; } }
    static void SafetyDone() { Prefs.Set("safetychecked", DateTime.Now.ToString("s", CultureInfo.InvariantCulture)); }

    void WeeklySafety()
    {
        Switch("SafetyWeeklySwitch", "\uE787", "Weekly safety reminder", "Offers the safety check when you open Broom", Weekly, c => { bool on = c.IsChecked == true; Prefs.Set("safetyweekly", on ? "on" : "off"); say(on ? "Broom reminds you once a week." : "The safety reminder is off."); });
    }

    public void Remind() { if (SafetyDue && working == "") AskSafety("Time for the weekly safety check"); }
}
