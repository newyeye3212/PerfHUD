using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PerfHud
{
    /// <summary>One-click memory release (same behavior as the desktop 一键释放内存 tool).</summary>
    public static class MemoryRelease
    {
        [DllImport("psapi.dll", SetLastError = true)]
        static extern bool EmptyWorkingSet(IntPtr hProcess);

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

            // 1. 把每个进程的工作集尽量换出/释放回物理内存（跳过系统关键进程、PerfHUD/HWiNFO/RTSS 以及记住“不清理”的进程）
            Process[] procs = Process.GetProcesses();
            foreach (Process p in procs)
            {
                try
                {
                    if (p.Id == self || (extraSkipPid > 0 && p.Id == extraSkipPid)) continue;
                    string name = PcCleaner.NormName(p.ProcessName);
                    if (PcCleaner.IsProtectedName(cfg, name)) { skipped++; continue; }
                    IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION | PROCESS_SET_QUOTA, false, p.Id);
                    if (h != IntPtr.Zero)
                    {
                        EmptyWorkingSet(h);
                        CloseHandle(h);
                    }
                }
                catch { }
                finally
                {
                    try { p.Dispose(); } catch { }
                }
            }

            // 2. 清空剪贴板
            try
            {
                if (OpenClipboard(IntPtr.Zero)) { EmptyClipboard(); CloseClipboard(); }
            }
            catch { }

            // 3. 清空回收站（不弹确认/进度/声音）—— v2.64: 回收站很大时可能清理很久，放后台线程执行，不阻塞一键净机返回
            try
            {
                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                {
                    try { SHEmptyRecycleBin(IntPtr.Zero, null, 7); } catch { }
                });
            }
            catch { }

            // 4. 触发系统空闲任务回收内存
            try
            {
                ProcessStartInfo si = new ProcessStartInfo("rundll32.exe", "advapi32.dll,ProcessIdleTasks");
                si.WindowStyle = ProcessWindowStyle.Hidden;
                si.CreateNoWindow = true;
                Process.Start(si);
            }
            catch { }

            System.Threading.Thread.Sleep(800);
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