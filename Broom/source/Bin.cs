// Moves files and folders to the Recycle Bin and reports how far it is. If Windows could only delete something for good, it's left alone.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

public static class Bin
{
    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellItem { }

    [ComImport, Guid("947aab5f-0a5c-4c13-b4d6-4bf7836fc9f8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileOperation
    {
        uint Advise(ISink sink); void Unadvise(uint cookie); void SetOperationFlags(uint flags); void SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)] string m);
        void SetProgressDialog(IntPtr d); void SetProperties(IntPtr p); void SetOwnerWindow(IntPtr h); void ApplyPropertiesToItem(IShellItem i); void ApplyPropertiesToItems(IntPtr i);
        void RenameItem(IShellItem i, [MarshalAs(UnmanagedType.LPWStr)] string n, ISink s); void RenameItems(IntPtr i, [MarshalAs(UnmanagedType.LPWStr)] string n);
        void MoveItem(IShellItem i, IShellItem d, [MarshalAs(UnmanagedType.LPWStr)] string n, ISink s); void MoveItems(IntPtr i, IShellItem d);
        void CopyItem(IShellItem i, IShellItem d, [MarshalAs(UnmanagedType.LPWStr)] string n, ISink s); void CopyItems(IntPtr i, IShellItem d);
        void DeleteItem(IShellItem i, ISink s); void DeleteItems(IntPtr i);
        void NewItem(IShellItem d, uint a, [MarshalAs(UnmanagedType.LPWStr)] string n, [MarshalAs(UnmanagedType.LPWStr)] string t, ISink s);
        [PreserveSig] int PerformOperations(); [return: MarshalAs(UnmanagedType.Bool)] bool GetAnyOperationsAborted();
    }

    [ComImport, Guid("04b0f1a7-9490-44bc-96e1-4296a31252e2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISink
    {
        [PreserveSig] int StartOperations(); [PreserveSig] int FinishOperations(int hr);
        [PreserveSig] int PreRenameItem(uint f, IntPtr i, IntPtr n); [PreserveSig] int PostRenameItem(uint f, IntPtr i, IntPtr n, int hr, IntPtr c);
        [PreserveSig] int PreMoveItem(uint f, IntPtr i, IntPtr d, IntPtr n); [PreserveSig] int PostMoveItem(uint f, IntPtr i, IntPtr d, IntPtr n, int hr, IntPtr c);
        [PreserveSig] int PreCopyItem(uint f, IntPtr i, IntPtr d, IntPtr n); [PreserveSig] int PostCopyItem(uint f, IntPtr i, IntPtr d, IntPtr n, int hr, IntPtr c);
        [PreserveSig] int PreDeleteItem(uint f, IntPtr i); [PreserveSig] int PostDeleteItem(uint f, IntPtr i, int hr, IntPtr c);
        [PreserveSig] int PreNewItem(uint f, IntPtr d, IntPtr n); [PreserveSig] int PostNewItem(uint f, IntPtr d, IntPtr n, IntPtr t, uint a, int hr, IntPtr c);
        [PreserveSig] int UpdateProgress(uint total, uint done); [PreserveSig] int ResetTimer(); [PreserveSig] int PauseTimer(); [PreserveSig] int ResumeTimer();
    }

    class Sink : ISink
    {
        public Action<double> Tell;
        public int StartOperations() { return 0; } public int FinishOperations(int hr) { return 0; }
        public int PreRenameItem(uint f, IntPtr i, IntPtr n) { return 0; } public int PostRenameItem(uint f, IntPtr i, IntPtr n, int hr, IntPtr c) { return 0; }
        public int PreMoveItem(uint f, IntPtr i, IntPtr d, IntPtr n) { return 0; } public int PostMoveItem(uint f, IntPtr i, IntPtr d, IntPtr n, int hr, IntPtr c) { return 0; }
        public int PreCopyItem(uint f, IntPtr i, IntPtr d, IntPtr n) { return 0; } public int PostCopyItem(uint f, IntPtr i, IntPtr d, IntPtr n, int hr, IntPtr c) { return 0; }
        public int PreDeleteItem(uint f, IntPtr i) { return (f & 0x80) != 0 ? 0 : unchecked((int)0x80004004); } // 0x80: it goes to the Recycle Bin. Otherwise stop.
        public int PostDeleteItem(uint f, IntPtr i, int hr, IntPtr c) { return 0; }
        public int PreNewItem(uint f, IntPtr d, IntPtr n) { return 0; } public int PostNewItem(uint f, IntPtr d, IntPtr n, IntPtr t, uint a, int hr, IntPtr c) { return 0; }
        public int UpdateProgress(uint total, uint done) { if (total > 0 && Tell != null) Tell(Math.Min(1, done / (double)total)); return 0; }
        public int ResetTimer() { return 0; } public int PauseTimer() { return 0; } public int ResumeTimer() { return 0; }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string path, IntPtr context, [MarshalAs(UnmanagedType.LPStruct)] Guid id, out IShellItem item);

    public static bool There(string p) { return Directory.Exists(p) || File.Exists(p); }

    // One operation of Windows, on this thread. For several items together Windows needs to ask for permission only once.
    // "quiet" is for leftovers: when one is in use, Windows shows no window of its own and goes on with the next. Who calls this looks at what is still there and says so.
    public static void Now(IEnumerable<string> paths, IntPtr owner, Action<double> tell, bool quiet = false)
    {
        var op = (IFileOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3ad05575-8857-4850-9277-11b85bdb8e09")));
        try
        {
            // allow undo, no extra question, no second progress window, warn before a permanent delete, ask for permission when needed, use the Recycle Bin
            op.SetOperationFlags(0x40u | 0x10 | 0x4 | 0x4000 | 0x40000 | 0x80000 | (quiet ? 0x400u : 0)); // 0x40000 still lets Windows ask for permission when it's quiet
            op.SetOwnerWindow(owner);
            foreach (string path in paths) { IShellItem item; SHCreateItemFromParsingName(path, IntPtr.Zero, typeof(IShellItem).GUID, out item); op.DeleteItem(item, null); }
            var sink = new Sink { Tell = tell }; uint cookie = op.Advise(sink);
            op.PerformOperations();
            op.Unadvise(cookie);
        }
        finally { Marshal.FinalReleaseComObject(op); }
    }

    // Runs away from the window's own thread, so Broom keeps answering. Not a background thread: closing Broom must not cut a move in half.
    // "each" hears about every item as soon as it's finished, "tell" hears 0 to 100.
    // "leftovers": what an app left behind. When the one yes was already given, the helper moves what lies in the folders for everyone, and the rest goes in one operation.
    public static Task<List<string>> Move(List<string> items, IntPtr owner, Action<string, bool> each, Action<double> tell, bool leftovers = false)
    {
        var done = new TaskCompletionSource<List<string>>();
        var t = new Thread(delegate() {
            var moved = new List<string>();
            try
            {
                int done1 = 0; Action<string, bool> end = (x, ok) => { if (ok) moved.Add(x); if (each != null) each(x, ok); done1++; tell(100.0 * done1 / items.Count); };
                var rest = items.ToList();
                if (leftovers) foreach (string x in items.Where(Leftovers.ForEveryone))
                {
                    int said = Once.Ready ? Once.Bin(x, owner) : Once.NotMine; if (said == Once.NotMine) continue; // it goes with the rest below, where Windows asks if it has to
                    rest.Remove(x); end(x, said == 0 && !There(x));
                }
                foreach (var part in leftovers ? new[] { rest } : rest.Select(x => new List<string> { x }))
                {
                    var here = part.Where(There).ToList(); int before = done1;
                    try { if (here.Count > 0) Now(here, owner, delegate(double x) { tell(100 * (before + x * part.Count) / items.Count); }, leftovers); } catch { }
                    foreach (string x in part) end(x, here.Contains(x) && !There(x));
                }
                done.SetResult(moved);
            }
            catch (Exception e) { done.SetException(e); }
        });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = false; t.Start();
        return done.Task;
    }
}
