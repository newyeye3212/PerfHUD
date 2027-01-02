using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PerfHud
{
    /// <summary>One-click memory release (same behavior as the desktop 一键释放内存 tool).</summary>
    public static class MemoryRelease
    {
        [DllImport("psapi.dll", SetLastError = true)]
        static extern bool EmptyWorkingSet(IntPtr hProcess);

        [DllImport("kernel32.dll")]
        static extern IntPtr GetCurrentProcess();

        /// <summary>v3.14: 批量加载/大块释放后整理托管堆（含 LOH 压缩）并把本进程工作集归还系统；只影响本进程。</summary>
        public static void TrimSelf()
        {
            try
            {
                // 大对象堆（字符串/数组/反序列化缓冲）需要显式 CompactOnce 才会压缩，否则 LOH 段会一直占着私有内存
                System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
                GC.Collect(2, GCCollectionMode.Forced, true, true);
                GC.WaitForPendingFinalizers();
                GC.Collect(2, GCCollectionMode.Forced, true, false);
            }
            catch { }
            try { EmptyWorkingSet(GetCurrentProcess()); } catch { }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr h);

        [StructLayout(LayoutKind.Sequential)]
        class MEMORYSTATUSEX
        {
            public uint dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            public uint dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile,
                         ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        [DllImport("shell32.dll")]
        static extern uint SHEmptyRecycleBin(IntPtr hwnd, string root, uint flags);

        [DllImport("user32.dll")]
        static extern bool OpenClipboard(IntPtr hWndNewOwner);

        [DllImport("user32.dll")]
        static extern bool EmptyClipboard();

        [DllImport("user32.dll")]
        static extern bool CloseClipboard();

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

        const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        const uint PROCESS_SET_QUOTA = 0x0100;

        public static double FreeGB()
        {
            try
            {
                MEMORYSTATUSEX m = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(m)) return Math.Round(m.ullAvailPhys / 1073741824.0, 2);
            }
            catch { }
            return 0;
        }

        /// <summary>Releases working sets of all processes, clears clipboard/recycle bin, triggers idle tasks; returns the original result text.</summary>
        public static string Release()
        {
            return Release(null, 0);
        }

        public static string Release(Config cfg, int extraSkipPid)
        {
            double before = FreeGB();
            int skipped = 0;
            int self = Process.GetCurrentProcess().Id;
            int fgPid = 0;
            try { uint fp; IntPtr fw = GetForegroundWindow(); if (fw != IntPtr.Zero && GetWindowThreadProcessId(fw, out fp) != 0) fgPid = (int)fp; } catch { }

            // 1. v2.72: only trim a small set of large background working sets.
            //    - never touch the foreground app / active game / protected processes
            //    - skip small processes (< 160 MB), which aren't worth the page faults and disk reads caused by re-loading them later
            //    - do NOT run ProcessIdleTasks or empty the recycle bin here: both triggered heavy disk reads (~400 MB/s) after "release memory"
            List<int[]> candidates = new List<int[]>();
            Process[] procs = Process.GetProcesses();
            foreach (Process p in procs)
            {
                try
                {
                    if (p.Id == self || p.Id <= 4 || (extraSkipPid > 0 && p.Id == extraSkipPid) || (fgPid > 0 && p.Id == fgPid)) continue;
                    string name = PcCleaner.NormName(p.ProcessName);
                    if (PcCleaner.IsProtectedName(cfg, name)) { skipped++; continue; }
                    long ws = 0;
                    try { ws = p.WorkingSet64; } catch { continue; }
                    if (ws < 160L * 1024 * 1024) continue;
                    candidates.Add(new int[] { p.Id, (int)Math.Min(int.MaxValue, ws / (1024 * 1024)) });
                }
                catch { }
                finally
                {
                    try { p.Dispose(); } catch { }
                }
            }
            candidates.Sort(delegate(int[] a, int[] b) { return b[1].CompareTo(a[1]); });
            int limit = Math.Min(12, candidates.Count);
            for (int i = 0; i < limit; i++)
            {
                try
                {
                    IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION | PROCESS_SET_QUOTA, false, candidates[i][0]);
                    if (h != IntPtr.Zero)
                    {
                        EmptyWorkingSet(h);
                        CloseHandle(h);
                    }
                }
                catch { }
            }

            // 2. 清空剪贴板（仅内存操作，不产生磁盘 IO）
            try
            {
                if (OpenClipboard(IntPtr.Zero)) { EmptyClipboard(); CloseClipboard(); }
            }
            catch { }

            System.Threading.Thread.Sleep(260);
            double after = FreeGB();
            double diff = Math.Round(after - before, 2);
            if (diff < 0) diff = 0;

            return string.Format("已释放内存：{0:0.00} GB → {1:0.00} GB\r\n本次释放：{2:0.00} GB（跳过保护/已记住不清理的进程 {3} 个）", before, after, diff, skipped);
        }

        public static void ShowResult(string msg)
        {
            try { MessageBoxW(IntPtr.Zero, msg, "一键释放内存", 0x40 | 0x00040000); } catch { }
        }
    }
}