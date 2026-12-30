using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;

namespace PerfHud
{
    public class CleanProcRow
    {
        public string Name = "";
        public int Pid;
        public long Mb;
        public string Title = "";
        public string Path = "";
        public bool Recommended;
        public string Rule = "";       // "" / "clean" / "keep"
    }

    /// <summary>
    /// Built-in "一键净机" engine migrated from the desktop tool, with persistent per-process memory rules.
    /// CleanRules: process name (lowercase) -> "clean" (always recommended) or "keep" (never touch).
    /// </summary>
    public static class PcCleaner
    {
        public static readonly string[] PauseServices = new string[]
        {
            "SysMain", "WSearch", "Spooler", "DiagTrack", "MapsBroker", "XblAuthManager", "XblGameSave",
            "XboxNetApiSvc", "XboxGipSvc", "Fax", "WMPNetworkSvc", "upnphost", "SSDPSRV"
        };

        // Processes the desktop 一键净机 marked as recommended (background / vendor / launcher helpers).
        public static readonly string[] Recommended = new string[]
        {
            "steam", "steamwebhelper", "steamservice", "widgetboard", "widgetservice", "phoneexperiencehost",
            "crossdeviceservice", "crossdeviceresume", "microsoftstartfeedprovider", "armourycrate.service",
            "armourycrate.usersessionhelper", "armouryhtmldebugserver", "armourysocketserver", "armouryswagent",
            "asus_framework", "asuscertservice", "atkexcomsvc", "rogliveservice", "lightingservice",
            "aac3572mbhal_x86", "extensioncardhal_x86"
        };

        // Windows shell / input / security and other processes that must never be killed by this tool.
        public static readonly string[] Protected = new string[]
        {
            "system", "idle", "registry", "memory compression", "secure system", "smss", "csrss", "wininit",
            "winlogon", "services", "lsass", "lsaiso", "svchost", "dwm", "explorer", "sihost", "taskhostw",
            "runtimebroker", "startmenuexperiencehost", "shellexperiencehost", "searchexperiencehost",
            "searchhost", "searchapp", "searchindexer", "searchprotocolhost", "searchfilterhost",
            "textinputhost", "ctfmon", "chsime", "metasequoiaimeserver", "metasequoiaimewatchdog", "msime",
            "tabtip", "applicationframehost", "audiodg", "conhost", "fontdrvhost", "securityhealthservice",
            "securityhealthsystray", "msmpeng", "nissrv", "mpdefendercoreservice", "defendersessionhelper",
            "wudfhost", "spoolsv", "dllhost", "wmiprvse", "wmiapsrv", "unsecapp", "useroobebroker",
            "powershell", "pwsh", "cmd", "wscript", "cscript", "mvolt+", "nvcontainer", "nvdisplay.container",
            "nvsphelper64", "nvidia overlay", "rtkauduservice64", "dtsapo4service", "doubao", "aha_doctor",
            "encoderserver", "screen", "srvstub", "udb", "kanali", "fmsisvc",
            // PerfHUD itself and the monitoring/overlay stack must survive cleaning.
            "perfhud", "hwinfo64", "hwinfo32", "msiafterburner", "msi afterburner", "afterburner",
            "rtss", "rtsshooksloader", "rtsshooksloader64"
        };

        static readonly string[] ProtectedPathParts = new string[]
        {
            "\\doubao\\", "doubao\\user data", "sandbox_runtime", "\\3dmark\\", "\\rtss\\", "\\mvolt", "\\perfhud\\"
        };

        static readonly HashSet<string> recSet = new HashSet<string>(Recommended, StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> protectSet = new HashSet<string>(Protected, StringComparer.OrdinalIgnoreCase);

        public static string NormName(string name)
        {
            return (name ?? "").Trim().ToLowerInvariant();
        }

        public static void EnsureRules(Config c)
        {
            if (c == null) return;
            if (c.CleanRules == null) c.CleanRules = new Dictionary<string, string>();
            List<string> dead = null;
            foreach (KeyValuePair<string, string> kv in c.CleanRules)
            {
                string k = NormName(kv.Key);
                string v = (kv.Value ?? "").Trim().ToLowerInvariant();
                if (k.Length == 0 || (v != "clean" && v != "keep"))
                {
                    if (dead == null) dead = new List<string>();
                    dead.Add(kv.Key);
                }
                else if (k != kv.Key || v != kv.Value) { /* normalized in copy pass below */ }
            }
            if (dead != null) for (int i = 0; i < dead.Count; i++) c.CleanRules.Remove(dead[i]);
            // normalize keys/values through a copy to avoid modifying while enumerating
            Dictionary<string, string> copy = new Dictionary<string, string>(c.CleanRules, StringComparer.OrdinalIgnoreCase);
            bool need = false;
            foreach (KeyValuePair<string, string> kv in copy)
                if (kv.Key != NormName(kv.Key) || kv.Value != (kv.Value ?? "").Trim().ToLowerInvariant()) { need = true; break; }
            if (need)
            {
                c.CleanRules.Clear();
                foreach (KeyValuePair<string, string> kv in copy)
                {
                    string k = NormName(kv.Key), v = (kv.Value ?? "").Trim().ToLowerInvariant();
                    if (k.Length > 0 && (v == "clean" || v == "keep")) c.CleanRules[k] = v;
                }
            }
        }

        public static string GetRule(Config c, string name)
        {
            if (c == null) return "";
            EnsureRules(c);
            string v;
            return c.CleanRules.TryGetValue(NormName(name), out v) ? v : "";
        }

        public static void SetRule(Config c, string name, string rule)
        {
            EnsureRules(c);
            string k = NormName(name);
            if (k.Length == 0) return;
            rule = (rule ?? "").Trim().ToLowerInvariant();
            if (rule == "clean" || rule == "keep") c.CleanRules[k] = rule;
            else c.CleanRules.Remove(k);
        }

        public static bool IsDefaultRecommended(string name) { return recSet.Contains(NormName(name)); }

        public static bool IsProtectedName(Config c, string name)
        {
            string n = NormName(name);
            if (n.Length == 0) return true;
            if (protectSet.Contains(n)) return true;
            if (GetRule(c, n) == "keep") return true;
            return false;
        }

        public static bool IsProtectedPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string p = path.ToLowerInvariant();
            for (int i = 0; i < ProtectedPathParts.Length; i++)
                if (p.IndexOf(ProtectedPathParts[i], StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(IntPtr hProcess, int flags, StringBuilder exeName, ref int size);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);
        const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        static string TryPath(Process p)
        {
            // v2.64: 不再读 p.MainModule（受保护/跨位数进程上可能阻塞 UI 数秒，导致一键净机后界面像卡死）
            int pid;
            try { pid = p.Id; } catch { return ""; }
            IntPtr h = IntPtr.Zero;
            try
            {
                if (pid <= 0) return "";
                h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
                if (h == IntPtr.Zero) return "";
                StringBuilder sb = new StringBuilder(1024);
                int len = sb.Capacity;
                if (QueryFullProcessImageName(h, 0, sb, ref len)) return sb.ToString(0, len);
                return "";
            }
            catch { return ""; }
            finally { if (h != IntPtr.Zero) try { CloseHandle(h); } catch { } }
        }

        static string TryTitle(Process p)
        {
            try { return p.MainWindowTitle ?? ""; } catch { return ""; }
        }

        public static List<CleanProcRow> Scan(Config cfg, int protectedPid)
        {
            EnsureRules(cfg);
            List<CleanProcRow> list = new List<CleanProcRow>();
            int self = Process.GetCurrentProcess().Id;
            Process[] procs = Process.GetProcesses();
            for (int i = 0; i < procs.Length; i++)
            {
                Process p = procs[i];
                try
                {
                    int pid = p.Id;
                    if (pid == self || pid == protectedPid) continue;
                    string name = NormName(p.ProcessName);
                    if (name.Length == 0 || IsProtectedName(cfg, name)) continue;
                    string path = TryPath(p);
                    if (IsProtectedPath(path)) continue;
                    string title = TryTitle(p);
                    long mb = 0;
                    try { mb = p.WorkingSet64 / 1048576; } catch { }
                    string rule = GetRule(cfg, name);
                    bool defRec = recSet.Contains(name);
                    // keep the original desktop tool's filter: visible / recommended / >= 80MB
                    if (title.Length == 0 && !defRec && rule != "clean" && mb < 80) continue;
                    CleanProcRow r = new CleanProcRow();
                    r.Name = name; r.Pid = pid; r.Mb = mb; r.Title = title; r.Path = path ?? "";
                    r.Rule = rule;
                    r.Recommended = rule == "clean" || (rule != "keep" && defRec);
                    list.Add(r);
                }
                catch { }
                finally { try { p.Dispose(); } catch { } }
            }
            list.Sort(delegate(CleanProcRow a, CleanProcRow b)
            {
                if (a.Recommended != b.Recommended) return a.Recommended ? -1 : 1;
                int c = b.Mb.CompareTo(a.Mb);
                if (c != 0) return c;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }

        /// <summary>Remember the user's checked/unchecked decisions relative to the default recommendation list.</summary>
        public static void CommitLearning(Config cfg, List<CleanProcRow> rows, HashSet<int> checkedPids, out int learnedClean, out int learnedKeep)
        {
            EnsureRules(cfg);
            learnedClean = 0; learnedKeep = 0;
            // Rules are per process name, so aggregate multiple instances (e.g. several steamwebhelper PIDs)
            // and only learn when all instances of a name are checked or all are unchecked.
            Dictionary<string, int> totalByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> checkedByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (rows != null)
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    CleanProcRow r = rows[i];
                    string name = NormName(r.Name);
                    if (name.Length == 0) continue;
                    int t, c;
                    totalByName.TryGetValue(name, out t);
                    totalByName[name] = t + 1;
                    checkedByName.TryGetValue(name, out c);
                    checkedByName[name] = c + ((checkedPids != null && checkedPids.Contains(r.Pid)) ? 1 : 0);
                }
            }
            foreach (KeyValuePair<string, int> kv in totalByName)
            {
                string name = kv.Key;
                int total = kv.Value;
                int checkedCount;
                checkedByName.TryGetValue(name, out checkedCount);
                if (checkedCount > 0 && checkedCount < total) continue; // mixed choice among instances: leave rule unchanged
                bool allChecked = checkedCount == total && total > 0;
                bool defRec = recSet.Contains(name);
                string cur = GetRule(cfg, name);
                if (allChecked)
                {
                    if (!defRec)
                    {
                        if (cur != "clean") { cfg.CleanRules[name] = "clean"; learnedClean++; }
                    }
                    else if (cur == "keep")
                    {
                        cfg.CleanRules.Remove(name);
                    }
                }
                else
                {
                    if (defRec || cur == "clean")
                    {
                        if (cur != "keep") { cfg.CleanRules[name] = "keep"; learnedKeep++; }
                    }
                }
            }
        }

        public static int RuleCount(Config c, string rule)
        {
            EnsureRules(c);
            int n = 0;
            foreach (KeyValuePair<string, string> kv in c.CleanRules) if (kv.Value == rule) n++;
            return n;
        }

        /// <summary>Kill only processes that are still checked and pass all safety checks at kill time.</summary>
        public static string KillChecked(Config cfg, List<CleanProcRow> rows, HashSet<int> checkedPids)
        {
            StringBuilder sb = new StringBuilder();
            int ok = 0, fail = 0, skipped = 0;
            long freed = 0;
            if (rows != null)
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    CleanProcRow r = rows[i];
                    if (checkedPids == null || !checkedPids.Contains(r.Pid)) continue;
                    try
                    {
                        Process p = Process.GetProcessById(r.Pid);
                        try
                        {
                            string name = NormName(p.ProcessName);
                            string path = TryPath(p);
                            if (name != r.Name || IsProtectedName(cfg, name) || IsProtectedPath(path))
                            {
                                skipped++;
                                sb.AppendLine("跳过保护进程：" + r.Name + " (" + r.Pid + ")");
                                continue;
                            }
                            p.Kill();
                            ok++; freed += r.Mb;
                            sb.AppendLine("已结束 " + r.Name + " (" + r.Pid + ") 释放 " + r.Mb + " MB");
                        }
                        finally { p.Dispose(); }
                    }
                    catch (Exception ex)
                    {
                        fail++;
                        sb.AppendLine("结束失败 " + r.Name + " (" + r.Pid + ")：" + ex.Message);
                    }
                }
            }
            sb.AppendLine("本轮结果：成功 " + ok + " 个，失败 " + fail + " 个，跳过保护 " + skipped + " 个，释放约 " + freed + " MB");
            return sb.ToString();
        }

        public static string StopServices(StringBuilder log = null)
        {
            // v2.64: 不再对每个服务单独 WaitForStatus(8s)（13 项顺序等待最长可卡 100 多秒）。
            // 统一发出 Stop 请求后只做一次短轮询，没停完的交给系统后台继续，界面立即返回。
            int done = 0, skipped = 0, fail = 0;
            StringBuilder sb = log ?? new StringBuilder();
            List<ServiceController> pending = new List<ServiceController>();
            for (int i = 0; i < PauseServices.Length; i++)
            {
                string name = PauseServices[i];
                ServiceController sc = null;
                try
                {
                    sc = new ServiceController(name);
                    ServiceControllerStatus st = sc.Status;
                    if (st == ServiceControllerStatus.Stopped || st == ServiceControllerStatus.StopPending)
                    {
                        skipped++;
                        sb.AppendLine("服务无需处理：" + name + "（" + st + "）");
                        try { sc.Dispose(); } catch { }
                        continue;
                    }
                    sc.Stop();
                    pending.Add(sc);
                    done++;
                }
                catch (Exception ex)
                {
                    fail++;
                    sb.AppendLine("服务处理失败：" + name + " —— " + ex.Message);
                    if (sc != null) try { sc.Dispose(); } catch { }
                }
            }
            if (pending.Count > 0)
            {
                DateTime deadline = DateTime.UtcNow.AddMilliseconds(1500);
                while (DateTime.UtcNow < deadline)
                {
                    bool allSettled = true;
                    for (int i = 0; i < pending.Count; i++)
                    {
                        try
                        {
                            ServiceControllerStatus st = pending[i].Status;
                            if (st != ServiceControllerStatus.Stopped && st != ServiceControllerStatus.StopPending) allSettled = false;
                        }
                        catch { }
                    }
                    if (allSettled) break;
                    System.Threading.Thread.Sleep(120);
                }
                for (int i = 0; i < pending.Count; i++)
                {
                    string name = "";
                    try { name = pending[i].ServiceName; } catch { }
                    string state = "已暂停";
                    try
                    {
                        ServiceControllerStatus st = pending[i].Status;
                        if (st == ServiceControllerStatus.StopPending) state = "停止中";
                        else if (st == ServiceControllerStatus.Running) state = "仍运行（已请求停止）";
                    }
                    catch { }
                    sb.AppendLine("服务：" + name + " -> " + state);
                    try { pending[i].Dispose(); } catch { }
                }
            }
            sb.AppendLine("服务暂停请求完成，共 " + done + " 项，无需处理 " + skipped + " 项，失败 " + fail + " 项；重启电脑即恢复。");
            return sb.ToString();
        }

        public static string StartServices()
        {
            // v2.64: 同样去掉逐项 WaitForStatus(8s)，批量发出启动请求后短暂轮询，避免界面卡住
            int done = 0, fail = 0;
            StringBuilder sb = new StringBuilder();
            List<ServiceController> pending = new List<ServiceController>();
            for (int i = 0; i < PauseServices.Length; i++)
            {
                string name = PauseServices[i];
                ServiceController sc = null;
                try
                {
                    sc = new ServiceController(name);
                    ServiceControllerStatus st = sc.Status;
                    if (st == ServiceControllerStatus.Running || st == ServiceControllerStatus.StartPending)
                    {
                        sb.AppendLine("服务已运行：" + name);
                        try { sc.Dispose(); } catch { }
                        continue;
                    }
                    sc.Start();
                    pending.Add(sc);
                    done++;
                }
                catch (Exception ex)
                {
                    fail++;
                    sb.AppendLine("服务恢复失败：" + name + " —— " + ex.Message);
                    if (sc != null) try { sc.Dispose(); } catch { }
                }
            }
            if (pending.Count > 0)
            {
                DateTime deadline = DateTime.UtcNow.AddMilliseconds(2000);
                while (DateTime.UtcNow < deadline)
                {
                    bool allSettled = true;
                    for (int i = 0; i < pending.Count; i++)
                    {
                        try
                        {
                            ServiceControllerStatus st = pending[i].Status;
                            if (st != ServiceControllerStatus.Running && st != ServiceControllerStatus.StartPending) allSettled = false;
                        }
                        catch { }
                    }
                    if (allSettled) break;
                    System.Threading.Thread.Sleep(120);
                }
                for (int i = 0; i < pending.Count; i++)
                {
                    string name = "";
                    try { name = pending[i].ServiceName; } catch { }
                    string state = "已启动";
                    try
                    {
                        ServiceControllerStatus st = pending[i].Status;
                        if (st == ServiceControllerStatus.StartPending) state = "启动中";
                    }
                    catch { }
                    sb.AppendLine("服务：" + name + " -> " + state);
                    try { pending[i].Dispose(); } catch { }
                }
            }
            sb.AppendLine("服务恢复请求完成，共 " + done + " 项，失败 " + fail + " 项。");
            return sb.ToString();
        }
    }
}