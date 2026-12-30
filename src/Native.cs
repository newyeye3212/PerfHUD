using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace PerfHud
{
    public static class Native
    {
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MEMORYSTATUSEX
        {
            public uint dwLength; public uint dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
        }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX st);

        public static void GetRam(out double usedMb, out double totalMb)
        {
            MEMORYSTATUSEX st = new MEMORYSTATUSEX();
            st.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            if (GlobalMemoryStatusEx(ref st))
            {
                totalMb = st.ullTotalPhys / 1048576.0;
                usedMb = (st.ullTotalPhys - st.ullAvailPhys) / 1048576.0;
            }
            else { usedMb = 0; totalMb = 0; }
        }

        public static int GetForegroundPid()
        {
            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero) return 0;
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            return (int)pid;
        }

        // ---------------- file mapping ----------------
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr OpenFileMapping(uint access, bool inherit, string name);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr MapViewOfFile(IntPtr h, uint access, uint offHigh, uint offLow, UIntPtr bytes);
        [DllImport("kernel32.dll")] public static extern bool UnmapViewOfFile(IntPtr p);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr OpenMutex(uint access, bool inherit, string name);
        [DllImport("kernel32.dll")] public static extern uint WaitForSingleObject(IntPtr h, uint ms);
        [DllImport("kernel32.dll")] public static extern bool ReleaseMutex(IntPtr h);

        // ---------------- screen capture ----------------
        public static bool CaptureScreenToPng(Rectangle bounds, string path)
        {
            return CaptureScreenToFile(bounds, path, "png", 100);
        }

        /// <summary>GDI screen capture fallback; supports png / jpg (with quality) / bmp like Afterburner.</summary>
        public static bool CaptureScreenToFile(Rectangle bounds, string path, string format, long quality)
        {
            try
            {
                if (bounds.Width <= 0 || bounds.Height <= 0) return false;
                format = (format ?? "png").ToLowerInvariant();
                if (format == "jpeg") format = "jpg";
                using (Bitmap bmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
                    }
                    if (format == "jpg")
                    {
                        if (quality < 1) quality = 1;
                        if (quality > 100) quality = 100;
                        ImageCodecInfo jpg = null;
                        ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();
                        for (int i = 0; i < codecs.Length; i++)
                            if (string.Equals(codecs[i].MimeType, "image/jpeg", StringComparison.OrdinalIgnoreCase)) { jpg = codecs[i]; break; }
                        if (jpg == null) { bmp.Save(path, ImageFormat.Jpeg); return true; }
                        EncoderParameters ep = new EncoderParameters(1);
                        ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
                        try { bmp.Save(path, jpg, ep); }
                        finally { ep.Dispose(); }
                    }
                    else if (format == "bmp") bmp.Save(path, ImageFormat.Bmp);
                    else bmp.Save(path, ImageFormat.Png);
                }
                return true;
            }
            catch { return false; }
        }
    }

    // =====================================================================
    // RTSS shared memory client (statistics reader + OSD writer + capture)
    // =====================================================================
    public class AppEntryInfo
    {
        public int Index;
        public int Offset;
        public int Pid;
        public string Name;
        public uint Flags;
        public int Time0, Time1;
        public int Frames;
        public int FrameTimeUs;
        public int StatFlags;
        public int ResolutionX, ResolutionY;
        public int FtBufPos;
        public int FtBufFramerate;
        public int FgFactor = 1;   // v2.44: RTSS frame generation multiplier (2/3/4), 1 = off
    }

    public class RtssSm : IDisposable
    {
        IntPtr h = IntPtr.Zero, p = IntPtr.Zero;
        public bool IsOpen { get { return p != IntPtr.Zero; } }
        public uint Version;
        public int AppEntrySize, AppArrOff, AppArrSize;
        public int OsdEntrySize, OsdArrOff, OsdArrSize;
        public int[] OsdOwnerSeen = new int[8];
        int mySlot = -1;
        public int MySlot { get { return mySlot; } }
        static readonly Encoding Latin1 = Encoding.GetEncoding(28591);
        static readonly byte[] OwnNameBytes = Encoding.ASCII.GetBytes("PerfHUD\0");
        string lastOsdText;
        bool lastOsdGraph; float lastOsdGraphMax; int lastOsdGraphW, lastOsdGraphH;
        readonly byte[] strBuf = new byte[512];

        public bool Open()
        {
            Close();
            uint access = 0x0006; // FILE_MAP_READ | FILE_MAP_WRITE
            h = Native.OpenFileMapping(access, false, "RTSSSharedMemoryV2");
            if (h == IntPtr.Zero) return false;
            p = Native.MapViewOfFile(h, access, 0, 0, UIntPtr.Zero);
            if (p == IntPtr.Zero) { Native.CloseHandle(h); h = IntPtr.Zero; return false; }
            int sig = Marshal.ReadInt32(p, 0);
            if (sig != 0x52545353) { Close(); return false; } // 'RTSS' multichar constant R<<24|T<<16|S<<8|S
            Version = (uint)Marshal.ReadInt32(p, 4);
            AppEntrySize = Marshal.ReadInt32(p, 8);
            AppArrOff = Marshal.ReadInt32(p, 12);
            AppArrSize = Marshal.ReadInt32(p, 16);
            OsdEntrySize = Marshal.ReadInt32(p, 20);
            OsdArrOff = Marshal.ReadInt32(p, 24);
            OsdArrSize = Marshal.ReadInt32(p, 28);
            if (AppEntrySize < 9300 || OsdEntrySize < 270000) { Close(); return false; }
            mySlot = -1;
            return true;
        }

        public void Close()
        {
            if (p != IntPtr.Zero) { Native.UnmapViewOfFile(p); p = IntPtr.Zero; }
            if (h != IntPtr.Zero) { Native.CloseHandle(h); h = IntPtr.Zero; }
            mySlot = -1; lastOsdText = null;
        }

        public void Dispose() { Close(); }

        string ReadStr(int off, int max)
        {
            if (max > strBuf.Length) max = strBuf.Length;
            // v2.37: bulk copy instead of byte-by-byte Marshal.ReadByte (ReadAll runs at 10 Hz)
            Marshal.Copy(new IntPtr(p.ToInt64() + off), strBuf, 0, max);
            int n = 0;
            while (n < max && strBuf[n] != 0) n++;
            if (n == 0) return "";
            return Encoding.Default.GetString(strBuf, 0, n);
        }

        public AppEntryInfo ReadApp(int index)
        {
            if (!IsOpen || index < 0 || index >= AppArrSize) return null;
            int e = AppArrOff + index * AppEntrySize;
            int pid = Marshal.ReadInt32(p, e);
            if (pid == 0) return null;
            AppEntryInfo a = new AppEntryInfo();
            a.Index = index; a.Offset = e; a.Pid = pid;
            a.Name = ReadStr(e + 4, 260);
            a.Flags = (uint)Marshal.ReadInt32(p, e + 264);
            a.Time0 = Marshal.ReadInt32(p, e + 268);
            a.Time1 = Marshal.ReadInt32(p, e + 272);
            a.Frames = Marshal.ReadInt32(p, e + 276);
            a.FrameTimeUs = Marshal.ReadInt32(p, e + 280);
            a.StatFlags = Marshal.ReadInt32(p, e + 284);
            a.ResolutionX = Marshal.ReadInt32(p, e + 9224);
            a.ResolutionY = Marshal.ReadInt32(p, e + 9228);
            a.FtBufPos = Marshal.ReadInt32(p, e + 5020);
            a.FtBufFramerate = Marshal.ReadInt32(p, e + 5024);
            // v2.44: RTSS 2.15+ APP_ENTRY +9188 stores DLSS/FSR frame generation factor (3 for On3X).
            // The frametime ring contains one real frame interval plus (factor-1) tiny generated-frame intervals;
            // collapse them to real rendered frames so FPS/1% Low/FT match the game's actual render rate.
            if (AppEntrySize > 9192)
            {
                int fg = Marshal.ReadInt32(p, e + 9188);
                if (fg >= 2 && fg <= 4) a.FgFactor = fg;
            }
            return a;
        }

        public AppEntryInfo FindByPid(int pid)
        {
            if (!IsOpen || pid == 0) return null;
            for (int i = 0; i < AppArrSize; i++)
            {
                int e = AppArrOff + i * AppEntrySize;
                if (Marshal.ReadInt32(p, e) == pid) return ReadApp(i);
            }
            return null;
        }

        public List<AppEntryInfo> ReadAll()
        {
            List<AppEntryInfo> list = new List<AppEntryInfo>();
            if (!IsOpen) return list;
            for (int i = 0; i < AppArrSize; i++)
            {
                AppEntryInfo a = ReadApp(i);
                if (a != null) list.Add(a);
            }
            return list;
        }

        /// <summary>Pull newly appended frame times (microseconds) from the 1024-entry ring buffer.</summary>
        public void ConsumeRing(int entryOffset, ref int lastPos, List<int> outFts)
        {
            outFts.Clear();
            if (!IsOpen) return;
            int cur = Marshal.ReadInt32(p, entryOffset + 5020) & 1023;
            if (lastPos < 0) { lastPos = cur; return; }
            if (cur == lastPos) return;
            int count = (cur - lastPos + 1024) % 1024;
            if (count <= 0) return;
            int baseOff = entryOffset + 924;
            for (int i = 0; i < count; i++)
            {
                int idx = (lastPos + i) & 1023;
                outFts.Add(Marshal.ReadInt32(p, baseOff + idx * 4));
            }
            lastPos = cur;
        }

        int LockBusy()
        {
            int waited = 0;
            int v;
            while (((v = Marshal.ReadInt32(p, 36)) & 1) != 0 && waited < 100) { Thread.Sleep(1); waited++; }
            Marshal.WriteInt32(p, 36, v | 1);
            return v;
        }
        void UnlockBusy()
        {
            int v = Marshal.ReadInt32(p, 36);
            Marshal.WriteInt32(p, 36, v & ~1);
        }

        int PickSlot()
        {
            if (mySlot >= 0) return mySlot;
            lastOsdText = null;
            for (int i = 1; i < OsdArrSize; i++)
            {
                int e = OsdArrOff + i * OsdEntrySize;
                string owner = ReadStr(e + 256, 256);
                if (owner.Length == 0 || owner == "PerfHUD") { mySlot = i; return i; }
            }
            return -1;
        }

        /// <summary>Write OSD text (slot owned by PerfHUD) and optional embedded frametime graph.</summary>
        public bool WriteOsd(string text, bool withGraph, float graphMaxUs, int graphWidthChars, int graphHeightChars)
        {
            if (!IsOpen) return false;
            int slot = PickSlot();
            if (slot < 0) return false;
            int e = OsdArrOff + slot * OsdEntrySize;
            // v2.53: avoid re-writing identical OSD text and avoid clearing 32KB shared memory every refresh.
            if (lastOsdText == text && lastOsdGraph == withGraph && (!withGraph || (lastOsdGraphMax == graphMaxUs && lastOsdGraphW == graphWidthChars && lastOsdGraphH == graphHeightChars)))
                return true;
            byte[] tb = Latin1.GetBytes(text);
            if (tb.Length > 32760) { byte[] cut = new byte[32760]; Array.Copy(tb, cut, 32760); tb = cut; }

            LockBusy();
            try
            {
                for (int k = 0; k < 7; k++) Marshal.WriteByte(p, e + 256 + k, OwnNameBytes[k]);
                // Write only the current text + a single NUL terminator (no 32KB bulk clear).
                Marshal.Copy(tb, 0, p + e + 266752, tb.Length);
                Marshal.WriteByte(p, e + 266752 + tb.Length, 0);
                // Do NOT mirror into legacy szOSDEx: RTSS 7.3.7 renders szOSDEx and szOSDEx2 as two
                // separate overlays, which produced doubled OSD text in screenshots.
                Marshal.WriteByte(p, e + 512, 0);

                if (withGraph)
                {
                    int b = e + 4608;
                    byte[] g = new byte[40];
                    PutI32(g, 0, 0x30305247);                 // 'GR00'
                    PutI32(g, 4, 36);                         // size
                    PutI32(g, 8, -Math.Max(4, graphWidthChars));  // width in chars
                    PutI32(g, 12, -Math.Max(2, graphHeightChars)); // height in chars
                    PutI32(g, 16, 1);                         // margin
                    PutI32(g, 20, 1 | 4);                     // FILLED | FRAMETIME
                    PutF32(g, 24, 0.0f);                      // min us
                    PutF32(g, 28, graphMaxUs);                // max us
                    PutI32(g, 32, 0);                         // data count (auto)
                    Marshal.Copy(g, 0, p + b, 36);
                }
            }
            finally { UnlockBusy(); }

            lastOsdText = text; lastOsdGraph = withGraph; lastOsdGraphMax = graphMaxUs; lastOsdGraphW = graphWidthChars; lastOsdGraphH = graphHeightChars;
            Marshal.WriteInt32(p, 32, Marshal.ReadInt32(p, 32) + 1);
            return true;
        }

        static void PutI32(byte[] b, int off, int v) { byte[] t = BitConverter.GetBytes(v); Array.Copy(t, 0, b, off, 4); }
        static void PutF32(byte[] b, int off, float v) { byte[] t = BitConverter.GetBytes(v); Array.Copy(t, 0, b, off, 4); }

        /// <summary>v2.21: clear OSD slots left behind by a previous PerfHUD instance (force-killed / crashed),
        /// so a stale frozen OSD doesn't linger on screen after restart.</summary>
        public void ClearStaleOwnOsd()
        {
            if (!IsOpen) return;
            bool any = false;
            LockBusy();
            try
            {
                for (int i = 1; i < OsdArrSize; i++)
                {
                    int e = OsdArrOff + i * OsdEntrySize;
                    string owner = ReadStr(e + 256, 256);
                    if (owner != "PerfHUD") continue;
                    for (int k = 0; k < 8; k++) Marshal.WriteByte(p, e + 256 + k, 0);
                    Marshal.WriteByte(p, e + 266752, 0);
                    Marshal.WriteByte(p, e + 512, 0);
                    any = true;
                }
                if (any) Marshal.WriteInt32(p, 32, Marshal.ReadInt32(p, 32) + 1);
            }
            finally { UnlockBusy(); }
            if (any) { mySlot = -1; lastOsdText = null; }
        }

        public void ReleaseOsd()
        {
            if (!IsOpen || mySlot < 0) { mySlot = -1; return; }
            int e = OsdArrOff + mySlot * OsdEntrySize;
            string owner = ReadStr(e + 256, 256);
            if (owner == "PerfHUD")
            {
                LockBusy();
                try
                {
                    for (int k = 0; k < 8; k++) Marshal.WriteByte(p, e + 256 + k, 0);
                    Marshal.WriteByte(p, e + 266752, 0);
                    Marshal.WriteByte(p, e + 512, 0);
                    Marshal.WriteInt32(p, 32, Marshal.ReadInt32(p, 32) + 1);
                }
                finally { UnlockBusy(); }
            }
            mySlot = -1; lastOsdText = null;
        }

        /// <summary>Ask RTSS to save a screenshot of the hooked app on its next presented frame.</summary>
        public bool RequestCapture(int appEntryOffset, string path, bool includeOsd, int quality)
        {
            if (!IsOpen) return false;
            byte[] pb = Encoding.Default.GetBytes(path);
            int n = Math.Min(pb.Length, 259);
            int baseOff = appEntryOffset + 340;
            for (int k = 0; k < 260; k++) Marshal.WriteByte(p, baseOff + k, k < n ? pb[k] : (byte)0);
            if (quality < 1) quality = 100;
            if (quality > 100) quality = 100;
            // RTSS 7.3.7 AppEntry: +336 dwScreenCaptureFlags, +340 szScreenCapturePath[260], +888 dwScreenCaptureQuality
            Marshal.WriteInt32(p, appEntryOffset + 888, quality);
            int flags = 1 | (includeOsd ? 0x10 : 0);
            Marshal.WriteInt32(p, appEntryOffset + 336, flags);
            return true;
        }
    }

    // =====================================================================
    // RTSS profile interface via RTSSHooks64.dll: lets us move the global OSD anchor
    // (PositionX/PositionY) live with UpdateProfiles(), without restarting RTSS/game.
    // Anchor 1,1 makes <P=x,y> cover the whole screen: screen top-left = (x + 1, y + 2).
    // =====================================================================
    public static class RtssProfileApi
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)] static extern IntPtr LoadLibrary(string p);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)] static extern IntPtr GetProcAddress(IntPtr h, string n);
        delegate void PFNLoad(string p);
        delegate void PFNSave(string p);
        delegate void PFNUpdate();
        delegate bool PFNGet(string name, byte[] data, uint size);
        delegate bool PFNSet(string name, byte[] data, uint size);

        static IntPtr hDll = IntPtr.Zero;
        static PFNLoad fnLoad; static PFNSave fnSave; static PFNUpdate fnUpdate; static PFNGet fnGet; static PFNSet fnSet;
        static readonly object sync = new object();
        static bool initialized, changedByUs;
        static int origX, origY;
        static string backupFile;

        static bool Init(string profilePath)
        {
            if (initialized) return fnSet != null;
            initialized = true;
            try
            {
                string dir = null;
                if (!string.IsNullOrEmpty(profilePath)) dir = Directory.GetParent(Directory.GetParent(profilePath).FullName).FullName;
                if (string.IsNullOrEmpty(dir)) dir = @"C:\Program Files (x86)\RivaTuner Statistics Server";
                string dll = Path.Combine(dir, "RTSSHooks64.dll");
                if (!File.Exists(dll)) return false;
                hDll = LoadLibrary(dll);
                if (hDll == IntPtr.Zero) return false;
                IntPtr a = GetProcAddress(hDll, "LoadProfile"); if (a == IntPtr.Zero) return false; fnLoad = (PFNLoad)Marshal.GetDelegateForFunctionPointer(a, typeof(PFNLoad));
                a = GetProcAddress(hDll, "SaveProfile"); if (a == IntPtr.Zero) return false; fnSave = (PFNSave)Marshal.GetDelegateForFunctionPointer(a, typeof(PFNSave));
                a = GetProcAddress(hDll, "UpdateProfiles"); if (a == IntPtr.Zero) return false; fnUpdate = (PFNUpdate)Marshal.GetDelegateForFunctionPointer(a, typeof(PFNUpdate));
                a = GetProcAddress(hDll, "GetProfileProperty"); if (a == IntPtr.Zero) return false; fnGet = (PFNGet)Marshal.GetDelegateForFunctionPointer(a, typeof(PFNGet));
                a = GetProcAddress(hDll, "SetProfileProperty"); if (a == IntPtr.Zero) return false; fnSet = (PFNSet)Marshal.GetDelegateForFunctionPointer(a, typeof(PFNSet));
                return true;
            }
            catch { fnSet = null; return false; }
        }

        static bool ReadBackup(string path, out int x, out int y)
        {
            x = 0; y = 0;
            try
            {
                if (!File.Exists(path)) return false;
                string[] p = File.ReadAllText(path).Trim().Split(new char[] { ' ', ',', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                return p.Length >= 2 && int.TryParse(p[0], out x) && int.TryParse(p[1], out y);
            }
            catch { return false; }
        }
        static void WriteBackup(string path, int x, int y)
        {
            try { File.WriteAllText(path, x + " " + y); } catch { }
        }
        static void DeleteBackup(string path)
        {
            try { if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path); } catch { }
        }

        public static bool EnsureAnchor11(string profilePath, string backupPath, out string msg)
        {
            lock (sync)
            {
                msg = "";
                backupFile = backupPath;
                if (!Init(profilePath)) { msg = "profile API unavailable"; return false; }
                try
                {
                    fnLoad("");
                    byte[] b = new byte[4];
                    int x = 999, y = 999;
                    if (fnGet("PositionX", b, 4)) x = BitConverter.ToInt32(b, 0);
                    if (fnGet("PositionY", b, 4)) y = BitConverter.ToInt32(b, 0);
                    int savedX, savedY;
                    bool hasSaved = ReadBackup(backupPath, out savedX, out savedY);
                    if (x == 1 && y == 1)
                    {
                        if (hasSaved && !(savedX == 1 && savedY == 1))
                        {
                            // leftover from a previous run (crash) or already applied: remember the real original
                            origX = savedX; origY = savedY; changedByUs = true;
                            msg = "anchor already 1,1 (restore backup orig " + origX + "," + origY + ")";
                        }
                        else
                        {
                            origX = 1; origY = 1; changedByUs = false;
                            if (hasSaved) DeleteBackup(backupPath);
                            msg = "anchor already 1,1";
                        }
                        return false;
                    }
                    origX = x; origY = y;
                    WriteBackup(backupPath, origX, origY);
                    byte[] bx = BitConverter.GetBytes(1), by = BitConverter.GetBytes(1);
                    bool ok = fnSet("PositionX", bx, 4) && fnSet("PositionY", by, 4);
                    if (!ok) { msg = "SetProfileProperty failed"; return false; }
                    fnSave("");
                    fnUpdate();
                    changedByUs = true;
                    msg = "anchor " + x + "," + y + " -> 1,1 (live)";
                    return true;
                }
                catch (Exception ex) { msg = "profile API err: " + ex.Message; return false; }
            }
        }

        public static void RestoreAnchor()
        {
            lock (sync)
            {
                if (!changedByUs || fnSet == null) return;
                try
                {
                    if (!(origX == 1 && origY == 1))
                    {
                        byte[] bx = BitConverter.GetBytes(origX), by = BitConverter.GetBytes(origY);
                        fnSet("PositionX", bx, 4); fnSet("PositionY", by, 4);
                        fnSave(""); fnUpdate();
                    }
                    DeleteBackup(backupFile);
                    changedByUs = false;
                }
                catch { }
            }
        }
    }

    // =====================================================================
    // Hidden message window: global hotkeys + external control messages
    // =====================================================================
    public class MessageWindow : NativeWindow, IDisposable
    {
        public const int WM_HOTKEY = 0x0312;
        public const int WM_APP = 0x8000;
        public const string Title = "PerfHUD_Ctl";

        public event Action<int> HotkeyPressed;
        public event Action<int> ControlMessage;

        public MessageWindow()
        {
            CreateParams cp = new CreateParams();
            cp.Caption = Title;
            cp.Style = 0;
            cp.ExStyle = 0;
            cp.Parent = IntPtr.Zero;
            CreateHandle(cp);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                Action<int> h = HotkeyPressed;
                if (h != null) h(m.WParam.ToInt32());
                return;
            }
            if (m.Msg >= WM_APP && m.Msg < WM_APP + 64)
            {
                Action<int> c = ControlMessage;
                if (c != null) c(m.Msg - WM_APP);
                return;
            }
            base.WndProc(ref m);
        }

        public static bool SendControl(int cmd)
        {
            IntPtr h = Native.FindWindow(null, Title);
            if (h == IntPtr.Zero) return false;
            return Native.PostMessage(h, WM_APP + cmd, IntPtr.Zero, IntPtr.Zero);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero) DestroyHandle();
        }
    }

    public static class HotkeyParser
    {
        public const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_WIN = 8, MOD_NOREPEAT = 0x4000;

        public static bool Parse(string s, out uint mods, out uint vk)
        {
            mods = MOD_NOREPEAT; vk = 0;
            if (string.IsNullOrEmpty(s)) return false;
            string[] parts = s.Split(new char[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return false;
            for (int i = 0; i < parts.Length; i++)
            {
                string t = parts[i].Trim().ToUpperInvariant();
                if (t == "CTRL" || t == "CONTROL") mods |= MOD_CONTROL;
                else if (t == "ALT") mods |= MOD_ALT;
                else if (t == "SHIFT") mods |= MOD_SHIFT;
                else if (t == "WIN") mods |= MOD_WIN;
                else
                {
                    if (t.Length >= 2 && t[0] == 'F')
                    {
                        int n;
                        if (int.TryParse(t.Substring(1), out n) && n >= 1 && n <= 24) vk = (uint)(0x70 + n - 1);
                    }
                    else if (t.Length == 1 && ((t[0] >= 'A' && t[0] <= 'Z') || (t[0] >= '0' && t[0] <= '9'))) vk = (uint)t[0];
                    else if (t == "PRINTSCREEN" || t == "PRTSC") vk = 0x2C;
                    else if (t == "PAUSE") vk = 0x13;
                    else if (t == "INSERT" || t == "INS") vk = 0x2D;
                    else if (t == "DELETE" || t == "DEL") vk = 0x2E;
                    else if (t == "HOME") vk = 0x24;
                    else if (t == "END") vk = 0x23;
                    else if (t == "PAGEUP" || t == "PGUP") vk = 0x21;
                    else if (t == "PAGEDOWN" || t == "PGDN") vk = 0x22;
                }
            }
            return vk != 0;
        }
    }
}