// Moves files and folders to the Recycle Bin and reports how far it is. If Windows could only delete something for good, it's left alone.
using System;
using System.Collections.Generic;
using System.IO;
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

    static bool There(string p) { return Directory.Exists(p) || File.Exists(p); }

    static bool One(string path, IntPtr owner, Action<double> tell)
    {
        var op = (IFileOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3ad05575-8857-4850-9277-11b85bdb8e09")));
        try
        {
            // allow undo, no extra question, no second progress window, warn before a permanent delete, ask for permission when needed, use the Recycle Bin
            op.SetOperationFlags(0x40 | 0x10 | 0x4 | 0x4000 | 0x40000 | 0x80000);
            op.SetOwnerWindow(owner);
            IShellItem item; SHCreateItemFromParsingName(path, IntPtr.Zero, typeof(IShellItem).GUID, out item);
            var sink = new Sink { Tell = tell }; uint cookie = op.Advise(sink);
            op.DeleteItem(item, null);
            int hr = op.PerformOperations();
            op.Unadvise(cookie);
            return hr == 0 && !There(path);
        }
        finally { Marshal.FinalReleaseComObject(op); }
    }

    // Runs away from the window's own thread, so Broom keeps answering. Not a background thread: closing Broom must not cut a move in half.
    // "each" hears about every item as soon as it's finished, "tell" hears 0 to 100.
    public static Task<List<string>> Move(List<string> items, IntPtr owner, Action<string, bool> each, Action<double> tell)
    {
        var done = new TaskCompletionSource<List<string>>();
        var t = new Thread(delegate() {
            var moved = new List<string>();
            try
            {
                for (int i = 0; i < items.Count; i++)
                {
                    int at = i; bool ok = false;
                    try { ok = One(items[i], owner, delegate(double x) { tell(100 * (at + x) / items.Count); }); } catch { }
                    if (ok) moved.Add(items[i]);
                    if (each != null) each(items[i], ok);
                    tell(100.0 * (i + 1) / items.Count);
                }
                done.SetResult(moved);
            }
            catch (Exception e) { done.SetException(e); }
        });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = false; t.Start();
        return done.Task;
    }
}
