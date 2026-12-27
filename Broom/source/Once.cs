// One yes for every step that needs an administrator. After it, a small part of Broom without a window has those rights until Broom closes. The window itself never has them.
// The yes can't be kept for good: a part that starts with those rights without a question could be used by any other program on the device too.
// The two parts talk through a pipe with a random name, and each looks if the other end really is the one it knows. The helper only does the few steps below.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

public static class Once
{
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetNamedPipeClientProcessId(IntPtr pipe, out int id);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetNamedPipeServerProcessId(IntPtr pipe, out int id);
    static string Me { get { return Assembly.GetExecutingAssembly().Location; } }

    // ---- in Broom's window

    static NamedPipeServerStream pipe; static StreamReader hear; static StreamWriter tell; static readonly object one = new object();

    public static bool On { get { return Prefs.Get("admin", "") == "once"; } } // "each" lets Windows ask for every step
    public static void Set(bool on) { Prefs.Set("admin", on ? "once" : "each"); if (!on) lock (one) Close(); }
    // True once the yes was given: the helper runs.
    public static bool Ready { get { var p = pipe; return On && p != null && p.IsConnected; } }
    // For a question about something that may run as administrator. Nothing once the yes was given, because it counts until Broom closes.
    public static string Warning { get { return Ready ? "" : " If it runs as administrator, Windows asks for your permission first."; } }
    // The last answer in Windows was no, so the next start asks again.
    public static bool Refused { get { return On && Prefs.Get("refused", "") == "yes"; } }
    static bool Said(bool yes) { if ((Prefs.Get("refused", "") == "yes") == yes) Prefs.Set("refused", yes ? "no" : "yes"); return yes; }
    static void Close() { if (pipe != null) try { pipe.Dispose(); } catch { } pipe = null; } // the helper ends when its pipe closes

    // Windows asks here, unless the yes was already given since Broom opened. False after a no.
    public static bool Open()
    {
        lock (one)
        {
            if (pipe != null && pipe.IsConnected) return true; Close();
            string name = "Broom " + Guid.NewGuid().ToString("N"); pipe = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
            try
            {
                var start = new ProcessStartInfo(Me, "--helper \"" + name + "\" " + Process.GetCurrentProcess().Id) { UseShellExecute = true, Verb = "runas" };
#if TEST
                if (!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "permission.txt"))) { Close(); return Said(false); } // the test copy never asks Windows
                start.Verb = "";
#endif
                using (var p = Process.Start(start))
                {
                    int id; var wait = pipe.BeginWaitForConnection(null, null); for (int i = 0; i < 100 && !wait.AsyncWaitHandle.WaitOne(200); i++) if (p.HasExited) break;
                    if (wait.IsCompleted) { pipe.EndWaitForConnection(wait); if (GetNamedPipeClientProcessId(pipe.SafePipeHandle.DangerousGetHandle(), out id) && id == p.Id) { hear = new StreamReader(pipe, new UTF8Encoding(false)); tell = new StreamWriter(pipe, new UTF8Encoding(false)) { AutoFlush = true }; return Said(true); } }
                }
            }
            catch { }
            Close(); return Said(false);
        }
    }

    // One step. Null when the answer in Windows was no, "" when the helper refused or broke off, otherwise a number.
    public static string Ask(params string[] words)
    {
        lock (one)
        {
            if (!Open()) return null;
            try { tell.WriteLine(string.Join("\t", words)); return hear.ReadLine() ?? ""; } catch { Close(); return ""; }
        }
    }

    static string User { get { using (var i = System.Security.Principal.WindowsIdentity.GetCurrent()) return i.User.Value; } }
    public const int NotMine = 2;
    // Moves one leftover of an app to the Recycle Bin. 0 when it's gone, "NotMine" when the helper doesn't do it.
    public static int Bin(string path, IntPtr owner) { int code; return int.TryParse(Ask("bin", User, owner.ToInt64().ToString(), path), out code) ? code : NotMine; }

    // ---- in the helper

    public static void Help(string name, string parent)
    {
        using (var to = new NamedPipeClientStream(".", name, PipeDirection.InOut))
        {
            int id, from; to.Connect(10000);
            if (!int.TryParse(parent, out from) || !GetNamedPipeServerProcessId(to.SafePipeHandle.DangerousGetHandle(), out id) || id != from || !Probe.PathOf(id).Equals(Probe.PathOf(Process.GetCurrentProcess().Id), StringComparison.OrdinalIgnoreCase)) return;
            var hear = new StreamReader(to, new UTF8Encoding(false)); var tell = new StreamWriter(to, new UTF8Encoding(false)) { AutoFlush = true }; string line;
            try { while ((line = hear.ReadLine()) != null) { string answer; try { answer = Do(line.Split('\t')).ToString(); } catch { answer = ""; } tell.WriteLine(answer); } } catch (IOException) { }
        }
    }

    static readonly Dictionary<int, Process> started = new Dictionary<int, Process>();
    static int Follow(Process p) { started[p.Id] = p; return p.Id; }

    static int Do(string[] w)
    {
        if (w[0] == "keys") return RegistryLeft.RemoveWithPermission(w.Skip(1));
        if (w[0] == "startup" && w.Length == 3) return Probe.SwitchForAll(w[2], w[1] == "on") ? 0 : 1;
        if (w[0] == "stop") using (var p = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "taskkill.exe"), (w[1] == "force" ? "/F " : "") + string.Join(" ", w.Skip(2).Select(x => "/PID " + int.Parse(x)))) { UseShellExecute = false, CreateNoWindow = true })) { p.WaitForExit(); return p.ExitCode; }
        if (w[0] == "winget" && (w[1] == "install" || w[1] == "upgrade" || w[1] == "show") && Regex.IsMatch(w[2], @"^[\w.+\-]+$")) return Follow(Process.Start(Updates.Line(w[1], w[2])));
        if (w[0] == "uninstall") // only what stands in Windows' own list for everyone on this device, which only an administrator can write
        {
            var a = Catalog.Desktop().First(x => x.Hive == RegistryHive.LocalMachine && x.KeyPath == w[1] && x.View.ToString() == w[2]); string file, args; if (!Catalog.Split(a.Command, out file, out args)) throw new FileNotFoundException();
            return Follow(Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(file) }));
        }
        if (w[0] == "bin" && w.Length == 4)
        {
            if (w[1] != User) return NotMine; // another account said yes: it would land in the Recycle Bin of that one
            var held = new List<IDisposable>();
            try { if (!Leftovers.Safe(w[3], held)) return NotMine; global::Bin.Now(new[] { w[3] }, new IntPtr(long.Parse(w[2])), null, true); return global::Bin.There(w[3]) ? 1 : 0; } finally { held.ForEach(x => x.Dispose()); }
        }
        if (w[0] == "ended") { var p = started[int.Parse(w[1])]; if (!p.HasExited) return Busy; int code = p.ExitCode; started.Remove(p.Id); p.Dispose(); return code; }
        throw new ArgumentException();
    }

    const int Busy = 259; // Windows' own number for "still active"

    // Waits for a program the helper started, without keeping other steps waiting. "pid" is what "Ask" gave.
    public static int Wait(string pid) { while (true) { int code; if (!int.TryParse(Ask("ended", pid), out code)) return -1; if (code != Busy) return code; Thread.Sleep(500); } }
}
