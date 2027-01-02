using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PerfHud
{
    public class CustomSensorRow
    {
        public string Id = "";
        public string Name = "";
        public string Sensor = "";
        public string Unit = "";
        public int Decimals = -1;   // -1 = auto
        public bool Enabled = false;
    }

    public class Config
    {
        public bool OsdEnabled = true;
        public bool DesktopOsd = true;          // also paint a click-through desktop overlay when no game OSD is active
        public int OsdScalePct = 300;          // RTSS <S=...> markup text scale, percent (100 = RTSS default, too small on 4K)
        public string OsdValueColor = "";      // "" = group colors (CPU amber / GPU pink / RAM violet ...); otherwise RRGGBB for all numeric values
        public int OsdOpacityPct = 100;        // OSD text opacity 10..100 (alpha applied in RTSS color tags and preview)
        public bool CompactHwRows = true;      // merge enabled CPU metrics into one horizontal row, GPU metrics into one horizontal row
        public string CompactCpuLabel = "";    // custom prefix for compact CPU row (empty = CPU / alias)
        public string CompactGpuLabel = "";    // custom prefix for compact GPU row (empty = GPU / alias)
        public string[] CompactBreakBefore = new string[] { "gpu_vram_pct" }; // metric ids that start a new line inside compact CPU/GPU rows
        public string Anchor = "TR";           // TL / TR / BL / BR / CUSTOM
        public string OsdMonitor = "";         // v2.40: screen device name for desktop OSD + preview; empty = primary
        public int PosX = 200;                 // CUSTOM: desired OSD top-left in screen pixels
        public int PosY = 300;
        public bool ShowFps = true;
        public bool ShowClock = false;         // wall clock row
        public bool ShowFpsLow1 = false;       // GamePP-style standalone 1% Low row
        public bool ShowFpsLow01 = false;      // GamePP-style standalone 0.1% Low row
        public bool ShowUptime = false;        // session runtime
        public bool ShowNetDown = false;       // download speed KB/s
        public bool ShowNetUp = false;         // upload speed KB/s
        public bool ShowVcore = false;         // motherboard Vcore voltage
        public bool ShowCpu = true;
        public bool ShowCpuVoltage = true;
        public bool ShowCpuTempItem = false;   // GamePP-style granular CPU rows (unchecked by default)
        public bool ShowCpuLoadItem = false;
        public bool ShowCpuPowerItem = false;
        public bool ShowCpuFanItem = false;
        public bool ShowCpuFreqItem = false;
        public bool ShowCpuVoltItem = false;
        public bool ShowGpu = true;
        public bool ShowGpuHot = true;         // GPU hotspot temperature on GPU row
        public bool ShowGpuVram = true;        // VRAM used/total on GPU row
        public bool ShowGpuFan = true;         // GPU fan RPM on GPU row
        public bool ShowGpuTempItem = false;   // GamePP-style granular GPU rows (unchecked by default)
        public bool ShowGpuHotItem = false;
        public bool ShowGpuLoadItem = false;
        public bool ShowGpuFreqItem = false;
        public bool ShowGpuPowerItem = false;
        public bool ShowGpuFanItem = false;
        public bool ShowGpuVramPctItem = false;
        public bool ShowGpuVramItem = false;
        public bool ShowGpuMemTempItem = false;
        public bool ShowGpuMemFreqItem = false;
        public bool ShowRam = true;
        public bool ShowRamPctItem = false;    // standalone memory usage %
        public bool ShowRamTempItem = false;   // memory temperature
        public bool ShowProcMem = true;        // game process working set row (GAME)
        public bool ShowDiskTempItem = false;  // disk rows (unchecked by default)
        public bool ShowDiskReadItem = false;
        public bool ShowDiskWriteItem = false;
        public bool ShowDiskBusyItem = false;
        public bool ShowExtras = true;         // legacy HWiNFO extra keyword rows
        public bool ShowGraph = true;
        public bool ShowCores = true;          // per-core rows
        public bool ShowCoreClock = true;
        public bool ShowCoreLoad = true;
        public int CoresPerLine = 4;
        public bool ShowCoreTemp = true;
        public bool ShowGpuExtra = true;       // GPU VRAM clock / memory temp / fan % extra row
        public string[] RowOrder = new string[0];                // display order of OSD rows (ids from RowCatalog)
        public Dictionary<string, string> RowAliases = new Dictionary<string, string>(); // custom display names for built-in rows
        public Dictionary<string, string> SensorBindings = new Dictionary<string, string>(); // row id -> "HWiNFO SensorName|Label" override
        public CustomSensorRow[] CustomRows = new CustomSensorRow[0]; // arbitrary HWiNFO sensor rows
        public bool ScreenshotUseAfterburner = true; // match MSI Afterburner format / folder / quality
        public string ScreenshotFormat = "jpg";
        public int ScreenshotQuality = 100;
        public int GraphWidthChars = 64;
        public int GraphHeightChars = 6;
        public float GraphMaxMs = 50f;
        public bool SmoothGraph = true;          // anti-aliased GDI+ curve overlay for FT graph (falls back to ASCII when off)
        public string[] ExtraSensors = new string[0];
        public string[] UserIgnoredProcesses = new string[0]; // v2.25: apps cancelled by user via 取消监控 (restorable)
        public Dictionary<string, string> CleanRules = new Dictionary<string, string>(); // v2.39: process name -> "clean" / "keep" learned for 内存清理 / 一键净机
        public bool CleanStopServices = true;            // v2.39: 一键净机 also pauses the 13 non-essential services
        public string[] IgnoreProcesses = new string[] {
            "chrome.exe", "msedge.exe", "firefox.exe", "opera.exe", "brave.exe", "discord.exe",
            "code.exe", "spotify.exe", "explorer.exe", "PerfHUD.exe", "Taskmgr.exe",
            "ApplicationFrameHost.exe", "HWiNFO64.exe", "RTSS.exe", "MSIAfterburner.exe",
            "SearchHost.exe", "StartMenuExperienceHost.exe", "ShellExperienceHost.exe",
            "QQ.exe", "WeChat.exe", "Weixin.exe", "Telegram.exe", "ms-teams.exe", "DingTalk.exe",
            "notepad.exe", "WindowsTerminal.exe", "pwsh.exe", "powershell.exe", "cmd.exe", "conhost.exe",
            "PotPlayerMini64.exe", "vlc.exe", "aha_doctor.exe" };
        public bool RequireGame3D = true;        // only auto-capture processes that really use the GPU 3D engine (ignore video players / browsers / cloud-drive playback)
        public string HotkeyOsd = "Ctrl+Alt+F9";
        public string HotkeyShotOsd = "End"; // v2.41: global screenshot hotkey (default End)
        public string HotkeyShotClean = ""; // v2.24: removed
        public string HotkeyStats = "";     // v2.24: removed (use 保存并重置统计 button)
        public string HotkeyMove = "";      // v2.24: removed (use 屏幕拖动定位 button)
        public string ScreenshotDir = "screenshots";
        public string ReportDir = "reports";
        public bool AutoSaveReports = true;
        public bool SaveFrametimeCsv = true;
        public bool ReportShowLow1 = true;       // overlay 1% Low reference line on FPS chart
        public bool ReportShowLow01 = true;      // overlay 0.1% Low reference line on FPS chart
        public int ReportMaxCount = 150;         // v2.22: report library slots (最多保留多少场对局报告)
        public int ReportRetentionDays = 90;     // v2.22: 保存时间（天），默认 3 个月
        public int ReportSmoothRadius = 0;       // v2.74: 报告 FPS / 1% Low / 0.1% Low 统一显示平滑半径（0=原始，1=3点，2=5点，3=7点）
        public bool LiveReportDraw = false;      // v3.04: 对局中边采样边绘图（默认关闭 = 结束后统一绘制，降低对局开销）
        public Dictionary<string, bool> GameChartCapture = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase); // v2.22: 游戏 exe → 是否采集图像数据（缺省 = true）
        public const string DefaultHWiNFOExe = @"C:\Program Files\HWiNFO64\HWiNFO64.exe";
        public string HWiNFOExe = DefaultHWiNFOExe;
        public bool AutoStartHWiNFO = true;      // auto-launch HWiNFO (sensors-only, minimized to tray) when PerfHUD starts / HW is closed
        public bool PreciseReadings = true;      // v2.55: 精确读数（HWiNFO 共享内存）；关闭时结束 HWiNFO 并回退 LHM
        public int HwPollMs = 1000;              // v3.14: HWiNFO SensorInterval + 共享内存读取周期（1000=1Hz 省 CPU；500=2Hz；250=4Hz 更跟手）
        public bool AutoStartRtss = true;
        public string RtssExe = @"C:\Program Files (x86)\RivaTuner Statistics Server\RTSS.exe";
        public int OsdRefreshMs = 100;
        public int PollMs = 100;
        public int UiZoomPct = 100;              // control panel zoom, percent of base layout (drag window edges to change)
        public string UiStyle = "thermal";       // v2.68: "thermal" = Thermal HUD 深海军蓝 / "classic" = 经典黑白
        public bool CloseToTray = true;          // v2.59: 点右上角 X 时隐藏到托盘（false = 直接退出 PerfHUD）
        public bool FirstRunShown = false;       // v2.59: 首次启动是否已自动显示主页面
        public int LiveRefreshMs = 500;          // v2.63: FPS/AVG/1% Low 实时刷新间隔（ms）
        public int LiveAvgWindowMs = 3000;       // v2.63: 实时 AVG/FT 滑动窗口（ms）
        public int LiveLow1WindowMs = 30000;     // v2.63: 实时 1% Low 滑动窗口（ms）
        public int LiveLow01WindowMs = 60000;    // v2.63: 实时 0.1% Low 滑动窗口（ms）
        public bool Log = true;

        static string FindPortableTool(string[] candidates)
        {
            for (int i = 0; i < candidates.Length; i++)
            {
                try
                {
                    if (!string.IsNullOrEmpty(candidates[i]) && File.Exists(candidates[i])) return candidates[i];
                }
                catch { }
            }
            return "";
        }

        public static Config Load(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    ser.MaxJsonLength = 1 << 22;
                    string rawConfig = File.ReadAllText(path, Encoding.UTF8);
                    Config c = ser.Deserialize<Config>(rawConfig);
                    if (c != null)
                    {
                        // v2.55: 旧配置没有该字段（JavaScriptSerializer 会给 bool 默认 false），迁移默认开启精确读数
                        if (rawConfig.IndexOf("\"PreciseReadings\"", StringComparison.Ordinal) < 0) c.PreciseReadings = true;
                        if (rawConfig.IndexOf("\"HwPollMs\"", StringComparison.Ordinal) < 0) c.HwPollMs = 1000;
                        if (c.HwPollMs != 250 && c.HwPollMs != 500 && c.HwPollMs != 1000) c.HwPollMs = 1000;
                        if (rawConfig.IndexOf("\"CloseToTray\"", StringComparison.Ordinal) < 0) c.CloseToTray = true;
                        if (c.LiveRefreshMs < 250 || c.LiveRefreshMs > 2000) c.LiveRefreshMs = 500;
                        if (c.LiveAvgWindowMs < 1000 || c.LiveAvgWindowMs > 15000) c.LiveAvgWindowMs = 3000;
                        if (c.LiveLow1WindowMs < 5000 || c.LiveLow1WindowMs > 180000) c.LiveLow1WindowMs = 30000;
                        if (c.LiveLow01WindowMs < 5000 || c.LiveLow01WindowMs > 300000) c.LiveLow01WindowMs = 60000;
                        if (c.OsdScalePct < 50 || c.OsdScalePct > 600) c.OsdScalePct = 300;
                        if (c.OsdOpacityPct < 10 || c.OsdOpacityPct > 100) c.OsdOpacityPct = 100;
                        if (c.OsdValueColor == null) c.OsdValueColor = "";
                        if (c.CompactCpuLabel == null) c.CompactCpuLabel = "";
                        if (c.CompactGpuLabel == null) c.CompactGpuLabel = "";
                        if (c.CompactBreakBefore == null) c.CompactBreakBefore = new string[] { "gpu_vram_pct" };
                        if (c.UiZoomPct < 75 || c.UiZoomPct > 220) c.UiZoomPct = 100;
                        if (rawConfig.IndexOf("\"UiStyle\"", StringComparison.Ordinal) < 0) c.UiStyle = "thermal";
                        if (!string.Equals(c.UiStyle, "thermal", StringComparison.OrdinalIgnoreCase) && !string.Equals(c.UiStyle, "classic", StringComparison.OrdinalIgnoreCase)) c.UiStyle = "thermal";
                        c.UiStyle = string.Equals(c.UiStyle, "classic", StringComparison.OrdinalIgnoreCase) ? "classic" : "thermal";
                        if (c.ReportMaxCount < 10 || c.ReportMaxCount > 1000) c.ReportMaxCount = 150;
                        if (c.ReportRetentionDays < 1 || c.ReportRetentionDays > 3650) c.ReportRetentionDays = 90;
                        if (c.ReportSmoothRadius < 0) c.ReportSmoothRadius = 0;
                        if (c.ReportSmoothRadius > 3) c.ReportSmoothRadius = 3;
                        if (c.PollMs < 16 || c.PollMs > 1000) c.PollMs = 100;
                        Dictionary<string, bool> gcc = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                        if (c.GameChartCapture != null)
                            foreach (KeyValuePair<string, bool> kv in c.GameChartCapture)
                                if (!string.IsNullOrEmpty(kv.Key)) gcc[kv.Key.Trim().ToLowerInvariant()] = kv.Value;
                        c.GameChartCapture = gcc;
                        if (string.IsNullOrEmpty(c.RtssExe)) c.RtssExe = FindPortableTool(new string[] {
                            @"C:\Program Files (x86)\RivaTuner Statistics Server\RTSS.exe",
                            @"C:\Program Files\RivaTuner Statistics Server\RTSS.exe" });
                        if (string.IsNullOrEmpty(c.HWiNFOExe) || !File.Exists(Environment.ExpandEnvironmentVariables(c.HWiNFOExe).Trim().Trim('"')))
                        {
                            string foundEmpty = FindPortableTool(new string[] {
                                DefaultHWiNFOExe,
                                @"C:\Program Files\HWiNFO64\HWiNFO64.exe",
                                @"C:\Program Files (x86)\HWiNFO64\HWiNFO64.exe",
                                @"C:\HWiNFO64\HWiNFO64.exe" });
                            if (foundEmpty.Length > 0) c.HWiNFOExe = foundEmpty;
                        }
                        else
                        {
                            string hp = Environment.ExpandEnvironmentVariables(c.HWiNFOExe).Trim().Trim('"');
                            if (!File.Exists(hp))
                            {
                                string foundH = FindPortableTool(new string[] {
                                    DefaultHWiNFOExe,
                                    @"C:\Program Files\HWiNFO64\HWiNFO64.exe",
                                    @"C:\Program Files (x86)\HWiNFO64\HWiNFO64.exe",
                                    @"C:\HWiNFO64\HWiNFO64.exe" });
                                if (foundH.Length > 0) c.HWiNFOExe = foundH;
                            }
                        }
                        RowCatalog.Normalize(c);
                        return c;
                    }
                }
            }
            catch
            {
                // v2.79: 配置解析失败时绝不直接覆盖原文件：先备份损坏配置，再写入默认配置。
                try
                {
                    if (File.Exists(path))
                    {
                        string bak = path + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".bak";
                        File.Copy(path, bak, true);
                        File.Delete(path);
                    }
                }
                catch { }
            }
            Config d = new Config();
            d.Save(path);
            return d;
        }

        public void Save(string path)
        {
            string tmp = path + ".tmp";
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                string json = ser.Serialize(this);
                // 写前校验，避免写出损坏 JSON
                ser.DeserializeObject(json);
                File.WriteAllText(tmp, json, new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
            catch
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            }
        }
    }

    /// <summary>Single source of truth for OSD rows: ids, UI titles, default labels, ordering and enable flags.</summary>
    public class RowDef
    {
        public string Id, Group, Title, Desc, DefLabel;
        public RowDef(string id, string group, string title, string desc, string defLabel)
        {
            Id = id; Group = group; Title = title; Desc = desc; DefLabel = defLabel;
        }
    }

    public static class RowCatalog
    {
        static readonly RowDef[] all = new RowDef[]
        {
            new RowDef("clock", "basic", "当前时间", "HH:mm:ss 实时时钟", "CLK"),
            new RowDef("fps", "basic", "FPS 帧率", "实时 FPS / 平均 FPS / 帧时间（开启 1% Low 时自动并入本行）", "FPS"),
            new RowDef("fps1", "basic", "1% Low（并入 FPS 行）", "在 FPS 行内附带 1%L · 不单独占行 · 关闭则不显示", "1%L"),
            new RowDef("fps01", "basic", "FPS Low 0.1%", "独立显示 0.1% Low 行 · 关闭则不显示", "0.1%L"),
            new RowDef("uptime", "basic", "运行时长", "当前游戏会话的运行时长", "UP"),
            new RowDef("netdown", "basic", "下载速度 (KB/s)", "所有活动网卡实时下行速度", "DL"),
            new RowDef("netup", "basic", "上传速度 (KB/s)", "所有活动网卡实时上行速度", "UL"),
            new RowDef("vcore", "basic", "主板 Vcore 电压", "主板 Vcore · 可绑定任意 HWiNFO 传感器", "VCORE"),

            new RowDef("cpu", "cpu", "CPU 总览行", "综合行 · 已单独启用的指标自动省略", "CPU"),
            new RowDef("cpu_temp", "cpu", "CPU 温度 (°C)", "CPU 封装温度独立行", "CPU T"),
            new RowDef("cpu_load", "cpu", "CPU 占用率 (%)", "CPU 总占用率独立行", "CPU %"),
            new RowDef("cpu_power", "cpu", "CPU 热功耗 (W)", "CPU 封装功耗独立行", "CPU W"),
            new RowDef("cpu_fan", "cpu", "CPU 风扇转速 (RPM)", "CPU 风扇 / 水冷泵转速", "CPU FAN"),
            new RowDef("cpu_freq", "cpu", "CPU 频率 (MHz)", "最快核心当前频率", "CPU MHz"),
            new RowDef("cpu_volt", "cpu", "CPU 电压 (V)", "CPU 核心电压独立行", "CPU V"),
            new RowDef("cores", "cpu", "每核心行", "每个物理核心独立一行 CPU1…CPU16", "CORES"),

            new RowDef("gpu", "gpu", "GPU 总览行", "综合行 · 已单独启用的指标自动省略", "GPU"),
            new RowDef("gpu_extra", "gpu", "GPU 扩展行", "显存与风扇% · 与独立行重复时自动省略", "GPU EX"),
            new RowDef("gpu_temp", "gpu", "GPU 温度 (°C)", "GPU 核心温度独立行", "GPU T"),
            new RowDef("gpu_hot", "gpu", "GPU 核心热点温度 (°C)", "Hot Spot / 结温独立行", "GPU HOT"),
            new RowDef("gpu_load", "gpu", "GPU 占用率 (D3D/Total)", "优先 D3D 占用，否则总占用", "GPU %"),
            new RowDef("gpu_freq", "gpu", "GPU 频率 (MHz)", "GPU 核心频率独立行", "GPU MHz"),
            new RowDef("gpu_power", "gpu", "GPU 热功耗 (W)", "GPU 功耗独立行", "GPU W"),
            new RowDef("gpu_fan", "gpu", "GPU 风扇转速 (RPM)", "GPU 风扇转速独立行", "GPU FAN"),
            new RowDef("gpu_vram_pct", "gpu", "显存占用 (%)", "显存使用百分比", "VRAM %"),
            new RowDef("gpu_vram", "gpu", "显存占用量 (已用/总量)", "显存已用 / 总容量（GB）", "VRAM"),
            new RowDef("gpu_mem_temp", "gpu", "显存温度 (°C)", "显存结温独立行", "VRAM T"),
            new RowDef("gpu_mem_freq", "gpu", "显存频率 (MHz)", "显存频率独立行", "VRAM MHz"),

            new RowDef("ram", "ram", "内存综合行", "已用/总量 · 已启用占用率行时自动省略百分比", "RAM"),
            new RowDef("ram_pct", "ram", "内存占用率 (%)", "系统内存占用率独立行", "RAM %"),
            new RowDef("ram_temp", "ram", "内存温度 (°C)", "内存 SPD / DIMM 温度（需 HWiNFO）", "RAM T"),
            new RowDef("proc", "ram", "游戏进程内存", "当前游戏进程 Working Set", "GAME"),

            new RowDef("disk_temp", "disk", "硬盘温度 (°C)", "HWiNFO 硬盘温度（多盘逐盘显示，OSD 取最高）", "DISK T"),

            new RowDef("extras", "custom", "旧版额外传感器", "config.json 中 ExtraSensors 关键字匹配行", "EXTRA"),
            new RowDef("graph", "basic", "帧时间曲线", "文本火花线，显示最近帧时间波动", "FT")
        };

        public static RowDef[] All { get { return all; } }

        public static string[] DefaultOrder
        {
            get
            {
                string[] a = new string[all.Length];
                for (int i = 0; i < all.Length; i++) a[i] = all[i].Id;
                return a;
            }
        }

        public static RowDef Find(string id)
        {
            for (int i = 0; i < all.Length; i++) if (all[i].Id == id) return all[i];
            return null;
        }

        public static string DefaultLabel(string id)
        {
            RowDef d = Find(id);
            return d != null ? d.DefLabel : "ROW";
        }

        public static string DefaultTitle(string id)
        {
            RowDef d = Find(id);
            return d != null ? d.Title : id;
        }

        public static string DefaultDesc(string id)
        {
            RowDef d = Find(id);
            return d != null ? d.Desc : "";
        }

        public static string GroupOf(string id)
        {
            RowDef d = Find(id);
            return d != null ? d.Group : "custom";
        }

        /// <summary>Built-in rows that read a single HWiNFO reading and can be manually bound to any sensor.</summary>
        public static bool SupportsSensorBinding(string id)
        {
            switch (id)
            {
                case "vcore":
                case "cpu_temp": case "cpu_load": case "cpu_power": case "cpu_fan": case "cpu_freq": case "cpu_volt":
                case "gpu_temp": case "gpu_hot": case "gpu_load": case "gpu_freq": case "gpu_power":
                case "gpu_fan": case "gpu_vram_pct": case "gpu_vram": case "gpu_mem_temp": case "gpu_mem_freq":
                case "ram_temp": case "disk_temp":
                    return true;
            }
            return false;
        }

        public static string ColorOf(string id)
        {
            if (id.StartsWith("cpu") || id == "cores") return "FFC24D";
            if (id.StartsWith("gpu") || id == "vcore") return "FF7B7B";
            if (id.StartsWith("ram") || id == "proc") return "C0A8FF";
            if (id.StartsWith("disk")) return "5FD0FF";
            if (id.StartsWith("net")) return "7DD3FC";
            if (id == "clock" || id == "uptime") return "E6EDF5";
            if (id == "fps" || id == "fps1" || id == "fps01" || id == "graph") return "9CF06E";
            return "5FD0FF";
        }

        public static string LabelOf(Config c, string id)
        {
            if (c != null && c.RowAliases != null)
            {
                string alias;
                if (c.RowAliases.TryGetValue(id, out alias) && !string.IsNullOrEmpty(alias)) return alias.Trim();
            }
            return DefaultLabel(id);
        }

        public static bool IsEnabled(Config c, string id)
        {
            switch (id)
            {
                case "clock": return c.ShowClock;
                case "fps": return c.ShowFps;
                case "fps1": return c.ShowFpsLow1;
                case "fps01": return c.ShowFpsLow01;
                case "uptime": return c.ShowUptime;
                case "netdown": return c.ShowNetDown;
                case "netup": return c.ShowNetUp;
                case "vcore": return c.ShowVcore;
                case "cpu": return c.ShowCpu;
                case "cpu_temp": return c.ShowCpuTempItem;
                case "cpu_load": return c.ShowCpuLoadItem;
                case "cpu_power": return c.ShowCpuPowerItem;
                case "cpu_fan": return c.ShowCpuFanItem;
                case "cpu_freq": return c.ShowCpuFreqItem;
                case "cpu_volt": return c.ShowCpuVoltItem;
                case "cores": return c.ShowCores;
                case "gpu": return c.ShowGpu;
                case "gpu_extra": return c.ShowGpuExtra;
                case "gpu_temp": return c.ShowGpuTempItem;
                case "gpu_hot": return c.ShowGpuHotItem;
                case "gpu_load": return c.ShowGpuLoadItem;
                case "gpu_freq": return c.ShowGpuFreqItem;
                case "gpu_power": return c.ShowGpuPowerItem;
                case "gpu_fan": return c.ShowGpuFanItem;
                case "gpu_vram_pct": return c.ShowGpuVramPctItem;
                case "gpu_vram": return c.ShowGpuVramItem;
                case "gpu_mem_temp": return c.ShowGpuMemTempItem;
                case "gpu_mem_freq": return c.ShowGpuMemFreqItem;
                case "ram": return c.ShowRam;
                case "ram_pct": return c.ShowRamPctItem;
                case "ram_temp": return c.ShowRamTempItem;
                case "proc": return c.ShowProcMem;
                case "disk_temp": return c.ShowDiskTempItem;
                case "disk_read": return c.ShowDiskReadItem;
                case "disk_write": return c.ShowDiskWriteItem;
                case "disk_busy": return c.ShowDiskBusyItem;
                case "extras": return c.ShowExtras;
                case "graph": return c.ShowGraph;
            }
            return false;
        }

        public static void SetEnabled(Config c, string id, bool v)
        {
            switch (id)
            {
                case "clock": c.ShowClock = v; break;
                case "fps": c.ShowFps = v; break;
                case "fps1": c.ShowFpsLow1 = v; break;
                case "fps01": c.ShowFpsLow01 = v; break;
                case "uptime": c.ShowUptime = v; break;
                case "netdown": c.ShowNetDown = v; break;
                case "netup": c.ShowNetUp = v; break;
                case "vcore": c.ShowVcore = v; break;
                case "cpu": c.ShowCpu = v; break;
                case "cpu_temp": c.ShowCpuTempItem = v; break;
                case "cpu_load": c.ShowCpuLoadItem = v; break;
                case "cpu_power": c.ShowCpuPowerItem = v; break;
                case "cpu_fan": c.ShowCpuFanItem = v; break;
                case "cpu_freq": c.ShowCpuFreqItem = v; break;
                case "cpu_volt": c.ShowCpuVoltItem = v; break;
                case "cores": c.ShowCores = v; break;
                case "gpu": c.ShowGpu = v; break;
                case "gpu_extra": c.ShowGpuExtra = v; break;
                case "gpu_temp": c.ShowGpuTempItem = v; break;
                case "gpu_hot": c.ShowGpuHotItem = v; break;
                case "gpu_load": c.ShowGpuLoadItem = v; break;
                case "gpu_freq": c.ShowGpuFreqItem = v; break;
                case "gpu_power": c.ShowGpuPowerItem = v; break;
                case "gpu_fan": c.ShowGpuFanItem = v; break;
                case "gpu_vram_pct": c.ShowGpuVramPctItem = v; break;
                case "gpu_vram": c.ShowGpuVramItem = v; break;
                case "gpu_mem_temp": c.ShowGpuMemTempItem = v; break;
                case "gpu_mem_freq": c.ShowGpuMemFreqItem = v; break;
                case "ram": c.ShowRam = v; break;
                case "ram_pct": c.ShowRamPctItem = v; break;
                case "ram_temp": c.ShowRamTempItem = v; break;
                case "proc": c.ShowProcMem = v; break;
                case "disk_temp": c.ShowDiskTempItem = v; break;
                case "disk_read": c.ShowDiskReadItem = v; break;
                case "disk_write": c.ShowDiskWriteItem = v; break;
                case "disk_busy": c.ShowDiskBusyItem = v; break;
                case "extras": c.ShowExtras = v; break;
                case "graph": c.ShowGraph = v; break;
            }
        }

        public static string CustomRowId(string customId) { return "custom:" + customId; }

        public static bool IsCustomId(string id) { return id != null && id.StartsWith("custom:", StringComparison.Ordinal); }

        public static bool IsBlankId(string id) { return id != null && id.StartsWith("blank:", StringComparison.Ordinal); }

        public static string NewBlankId(Config c)
        {
            int max = 0;
            if (c != null && c.RowOrder != null)
            {
                for (int i = 0; i < c.RowOrder.Length; i++)
                {
                    string id = c.RowOrder[i];
                    if (!IsBlankId(id)) continue;
                    int n;
                    if (int.TryParse(id.Substring(6), out n) && n > max) max = n;
                }
            }
            return "blank:" + (max + 1).ToString(CultureInfo.InvariantCulture);
        }

        public static void Normalize(Config c)
        {
            if (c == null) return;
            // v3.12: disk page now only exposes HDD temperature; retired disk read/write/busy rows stay off.
            c.ShowDiskReadItem = false; c.ShowDiskWriteItem = false; c.ShowDiskBusyItem = false;
            if (c.RowAliases == null) c.RowAliases = new Dictionary<string, string>();
            if (c.OsdMonitor == null) c.OsdMonitor = "";
            if (string.IsNullOrEmpty(c.HotkeyShotOsd)) c.HotkeyShotOsd = "End";
            if (string.IsNullOrEmpty(c.ScreenshotDir)) c.ScreenshotDir = "screenshots";
            if (c.SensorBindings == null) c.SensorBindings = new Dictionary<string, string>();
            PcCleaner.EnsureRules(c);
            if (c.CleanRules == null) c.CleanRules = new Dictionary<string, string>();
            else
            {
                List<string> dead = new List<string>();
                foreach (KeyValuePair<string, string> kv in c.SensorBindings)
                {
                    if (string.IsNullOrEmpty(kv.Key) || !SupportsSensorBinding(kv.Key) || string.IsNullOrEmpty(kv.Value) || kv.Value.Trim().Length == 0)
                        dead.Add(kv.Key);
                }
                for (int i = 0; i < dead.Count; i++) c.SensorBindings.Remove(dead[i]);
            }
            if (c.CustomRows == null) c.CustomRows = new CustomSensorRow[0];
            for (int i = 0; i < c.CustomRows.Length; i++)
            {
                CustomSensorRow r = c.CustomRows[i];
                if (r == null) { r = new CustomSensorRow(); c.CustomRows[i] = r; }
                if (string.IsNullOrEmpty(r.Id)) r.Id = "h" + i.ToString(CultureInfo.InvariantCulture);
                if (string.IsNullOrEmpty(r.Name)) r.Name = "CUSTOM" + (i + 1).ToString(CultureInfo.InvariantCulture);
                if (r.Sensor == null) r.Sensor = "";
                if (r.Unit == null) r.Unit = "";
                if (r.Decimals < -1) r.Decimals = -1;
                if (r.Decimals > 4) r.Decimals = 4;
            }
            List<string> order = new List<string>();
            if (c.RowOrder != null)
            {
                for (int i = 0; i < c.RowOrder.Length; i++)
                {
                    string id = c.RowOrder[i];
                    if (string.IsNullOrEmpty(id) || order.Contains(id)) continue;
                    if (Find(id) != null || CustomIndex(c, id) >= 0 || IsBlankId(id)) order.Add(id);
                }
            }
            string[] defaults = DefaultOrder;
            for (int i = 0; i < defaults.Length; i++) if (!order.Contains(defaults[i])) order.Add(defaults[i]);
            for (int i = 0; i < c.CustomRows.Length; i++)
            {
                string id = CustomRowId(c.CustomRows[i].Id);
                if (!order.Contains(id)) order.Add(id);
            }
            c.RowOrder = order.ToArray();
        }

        public static int CustomIndex(Config c, string rowId)
        {
            if (c == null || c.CustomRows == null || !IsCustomId(rowId)) return -1;
            string cid = rowId.Substring(7);
            for (int i = 0; i < c.CustomRows.Length; i++)
                if (c.CustomRows[i] != null && c.CustomRows[i].Id == cid) return i;
            return -1;
        }
    }

    /// <summary>Reads RTSS profile OSD settings (anchor offset, ZoomRatio, font) so PerfHUD's overlay can
    /// match RTSS's real on-screen text metrics on any machine (different font size / zoom / DPI).</summary>
    public static class RtssProfile
    {
        static int offX = 1, offY = 239;
        static DateTime last = DateTime.MinValue;
        static string cachedPath;

        public class OsdStyle
        {
            public int PosX = 1;
            public int PosY = 238;
            public int ZoomRatio = 1;
            public string Face = "Unispace";
            public int FontHeight = -9;
            public int FontWeight = 400;
            public bool HasFont;
            public string GameProfile = "";
        }

        static string styleGame = null;
        static DateTime styleStamp = DateTime.MinValue;
        static OsdStyle styleCache;
        static string metricKey = null;
        static DateTime metricStamp = DateTime.MinValue;
        static float metricCw = 6f, metricLh = 10.4f;
        static string metricDesc = "";

        public static string FindProfilePath()
        {
            if (cachedPath != null) return cachedPath;
            try
            {
                Process[] ps = Process.GetProcessesByName("RTSS");
                for (int i = 0; i < ps.Length; i++)
                {
                    try
                    {
                        string exe = ps[i].MainModule.FileName;
                        string dir = Path.GetDirectoryName(exe);
                        string p = Path.Combine(dir, "Profiles\\Global");
                        if (File.Exists(p)) { cachedPath = p; return p; }
                    }
                    catch { }
                    finally { try { ps[i].Dispose(); } catch { } }
                }
            }
            catch { }
            string[] guesses = new string[] {
                @"C:\Program Files (x86)\RivaTuner Statistics Server\Profiles\Global",
                @"C:\Program Files\RivaTuner Statistics Server\Profiles\Global" };
            for (int i = 0; i < guesses.Length; i++) if (File.Exists(guesses[i])) { cachedPath = guesses[i]; return cachedPath; }
            return null;
        }

        static void ParseProfile(string path, OsdStyle st, bool overrideFont)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            string sec = "";
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith(";")) continue;
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    sec = line.Substring(1, line.Length - 2).Trim();
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim();
                string v = line.Substring(eq + 1).Trim();
                int n;
                if (string.Equals(sec, "OSD", StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(v, out n))
                    {
                        if (string.Equals(k, "PositionX", StringComparison.OrdinalIgnoreCase)) st.PosX = n;
                        else if (string.Equals(k, "PositionY", StringComparison.OrdinalIgnoreCase)) st.PosY = n;
                        else if (string.Equals(k, "ZoomRatio", StringComparison.OrdinalIgnoreCase) && n > 0) st.ZoomRatio = n;
                    }
                }
                else if (string.Equals(sec, "Font", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(k, "Face", StringComparison.OrdinalIgnoreCase) && v.Length > 0) { st.Face = v; st.HasFont = true; }
                    else if (string.Equals(k, "Height", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out n) && n != 0) { st.FontHeight = n; st.HasFont = true; }
                    else if (string.Equals(k, "Weight", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out n) && n > 0) { st.FontWeight = n; st.HasFont = true; }
                }
            }
        }

        static OsdStyle LoadStyle(string gameName)
        {
            OsdStyle st = new OsdStyle();
            string global = FindProfilePath();
            if (global != null)
            {
                ParseProfile(global, st, true);
                string game = "";
                try { game = string.IsNullOrEmpty(gameName) ? "" : Path.GetFileName(gameName.Trim()); } catch { game = ""; }
                if (game.Length > 0)
                {
                    string gp = Path.Combine(Path.GetDirectoryName(global), game + ".cfg");
                    if (File.Exists(gp)) { ParseProfile(gp, st, false); st.GameProfile = gp; }
                }
            }
            return st;
        }

        static OsdStyle GetStyle(string gameName)
        {
            string g = gameName ?? "";
            if (styleCache != null && styleGame == g && (DateTime.Now - styleStamp).TotalMilliseconds < 2000) return styleCache;
            styleCache = LoadStyle(g);
            styleGame = g;
            styleStamp = DateTime.Now;
            return styleCache;
        }

        static bool MeasureBaseFont(OsdStyle st, out float baseCw, out float baseLh, out string fontDesc)
        {
            baseCw = 6.0f; baseLh = 10.4f; fontDesc = "fallback";
            float px = Math.Abs(st.FontHeight);
            if (px < 4f) px = 9f;
            if (px > 400f) px = 400f;
            string face = string.IsNullOrEmpty(st.Face) ? "Unispace" : st.Face.Trim();
            string[] tries = new string[] { face, "Unispace", "Consolas" };
            for (int ti = 0; ti < tries.Length; ti++)
            {
                try
                {
                    using (FontFamily fam = new FontFamily(tries[ti]))
                    using (Font font = new Font(fam, px, st.FontWeight >= 600 ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
                    using (Bitmap bmp = new Bitmap(8, 8))
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        float w = g.MeasureString("0000000000", font, 10000, StringFormat.GenericTypographic).Width / 10f;
                        float lh = font.GetHeight(g);
                        if (w > 0.5f && lh > 1f)
                        {
                            baseCw = w; baseLh = lh;
                            fontDesc = tries[ti] + " " + px.ToString("0.#", CultureInfo.InvariantCulture) + "px" + (st.FontWeight >= 600 ? " bold" : "");
                            return true;
                        }
                    }
                }
                catch { }
            }
            fontDesc = face + " (not found, fallback)";
            return false;
        }

        /// <summary>RTSS OSD cell size in the game's render pixels: base font metrics x profile ZoomRatio x PerfHUD &lt;S=pct&gt; scale.</summary>
        public static void GetCellMetrics(string gameName, int pct, out float cw, out float lh, out string desc)
        {
            if (pct < 50) pct = 50;
            if (pct > 600) pct = 600;
            string key = (gameName ?? "") + "|" + pct.ToString(CultureInfo.InvariantCulture);
            if (metricKey == key && (DateTime.Now - metricStamp).TotalMilliseconds < 2000 && metricDesc.Length > 0)
            {
                cw = metricCw; lh = metricLh; desc = metricDesc; return;
            }
            OsdStyle st = GetStyle(gameName);
            float bcw, blh; string fd;
            MeasureBaseFont(st, out bcw, out blh, out fd);
            float zoom = st.ZoomRatio;
            if (zoom < 0.25f) zoom = 0.25f;
            if (zoom > 8f) zoom = 8f;
            float s = zoom * pct / 100f;
            metricCw = bcw * s; metricLh = blh * s;
            metricDesc = fd + " zoom=" + zoom.ToString("0.##", CultureInfo.InvariantCulture) + " scale=" + pct + "% cw=" + metricCw.ToString("0.0#", CultureInfo.InvariantCulture) + " lh=" + metricLh.ToString("0.0#", CultureInfo.InvariantCulture);
            metricKey = key; metricStamp = DateTime.Now;
            cw = metricCw; lh = metricLh; desc = metricDesc;
        }

        public static void GetOsdOffset(out int x, out int y)
        {
            if ((DateTime.Now - last).TotalSeconds > 3)
            {
                last = DateTime.Now;
                try
                {
                    string path = FindProfilePath();
                    if (path != null)
                    {
                        int px = 1, py = 238;
                        bool inOsd = false;
                        foreach (string raw in File.ReadAllLines(path))
                        {
                            string line = raw.Trim();
                            if (line.StartsWith("[") && line.EndsWith("]")) { inOsd = string.Equals(line, "[OSD]", StringComparison.OrdinalIgnoreCase); continue; }
                            if (!inOsd) continue;
                            int eq = line.IndexOf('=');
                            if (eq <= 0) continue;
                            string k = line.Substring(0, eq).Trim();
                            string v = line.Substring(eq + 1).Trim();
                            int n;
                            if (int.TryParse(v, out n))
                            {
                                if (string.Equals(k, "PositionX", StringComparison.OrdinalIgnoreCase)) px = n;
                                else if (string.Equals(k, "PositionY", StringComparison.OrdinalIgnoreCase)) py = n;
                            }
                        }
                        offX = px;
                        offY = py + 1;
                    }
                }
                catch { }
            }
            x = offX; y = offY;
        }
    }

    public class ShotSettings
    {
        public string Dir = "";
        public string Ext = "jpg";
        public int Quality = 100;
        public string FormatLabel { get { return Ext.ToUpperInvariant(); } }
    }

    /// <summary>Reads MSI Afterburner's screenshot settings so PerfHUD captures match it (format / folder / quality).</summary>
    public static class AfterburnerConfig
    {
        public static string FindInstallDir()
        {
            try
            {
                string[] keys = new string[] { @"SOFTWARE\WOW6432Node\MSI\Afterburner", @"SOFTWARE\MSI\Afterburner" };
                for (int i = 0; i < keys.Length; i++)
                {
                    using (RegistryKey k = Registry.LocalMachine.OpenSubKey(keys[i]))
                    {
                        if (k != null)
                        {
                            string dir = k.GetValue("InstallDir") as string;
                            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) return dir;
                        }
                    }
                }
            }
            catch { }
            return @"C:\Program Files (x86)\MSI Afterburner";
        }

        public static ShotSettings Load()
        {
            ShotSettings s = new ShotSettings();
            string dir = FindInstallDir();
            string cfg = Path.Combine(dir, @"Profiles\MSIAfterburner.cfg");
            string fmt = "jpg";
            string folder = "";
            string q = "100";
            try
            {
                if (File.Exists(cfg))
                {
                    foreach (string raw in File.ReadAllLines(cfg))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("[")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = line.Substring(0, eq).Trim();
                        string v = line.Substring(eq + 1).Trim();
                        if (string.Equals(k, "ScreenCaptureFormat", StringComparison.OrdinalIgnoreCase)) fmt = v;
                        else if (string.Equals(k, "ScreenCaptureFolder", StringComparison.OrdinalIgnoreCase)) folder = v;
                        else if (string.Equals(k, "ScreenCaptureQuality", StringComparison.OrdinalIgnoreCase)) q = v;
                    }
                }
                else
                {
                    // Afterburner not installed: use its documented defaults.
                    dir = "";
                }
            }
            catch { }
            fmt = (fmt ?? "jpg").Trim().ToLowerInvariant();
            if (fmt == "jpeg") fmt = "jpg";
            if (fmt != "jpg" && fmt != "png" && fmt != "bmp") fmt = "jpg";
            int quality = 100;
            int.TryParse(q, out quality);
            if (quality < 1) quality = 1;
            if (quality > 100) quality = 100;
            string outDir;
            if (string.IsNullOrEmpty(folder))
                outDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPictures), "Screenshots");
            else
            {
                folder = Environment.ExpandEnvironmentVariables(folder.Trim().Trim('"'));
                outDir = Path.IsPathRooted(folder) ? folder : Path.Combine(string.IsNullOrEmpty(dir) ? AppDomain.CurrentDomain.BaseDirectory : dir, folder);
            }
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPictures), "Screenshots");
            s.Dir = outDir;
            s.Ext = fmt;
            s.Quality = quality;
            return s;
        }
    }

    /// <summary>One rendered OSD row for the control-panel preview window (label color + value color).</summary>
    public class OsdPreviewLine
    {
        public string Label = "";
        public string Value = "";
        public string ColorHex = "E6EDF5";
        public string LabelColorHex = "5FD0FF";
        public string RowId = "";          // RowOrder entry id for drag-reorder in the preview window
        public bool IsRaw;
        public List<string> MemberIds = new List<string>();   // v2.67: compact CPU/GPU metrics contained in this visual line
    }

    public static class OsdComposer
    {
        static readonly Encoding Latin1 = Encoding.GetEncoding(28591);

        static string AsciiSafe(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= 32 && c <= 126) sb.Append(c);
                else if (c == '\u00B0') sb.Append(c);
                else sb.Append('?');
            }
            return sb.ToString();
        }

        static string F(double v, int digits)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "--";
            return v.ToString("F" + digits.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }

        static readonly char[] SparkRamp = new char[] { ' ', '.', ':', '-', '=', '+', '*', '#' };

        /// <summary>Text-mode frametime sparkline (RTSS 7.3.7 does not render embedded GR00 graph objects via shared memory).</summary>
        public static string Sparkline(RollingWindow rolling, int width, float maxMs)
        {
            if (width < 8) width = 8;
            if (width > 96) width = 96;
            if (maxMs < 5f) maxMs = 5f;
            int[] buf = new int[width];
            int n = rolling != null ? rolling.Recent(buf, width) : 0;
            StringBuilder sb = new StringBuilder(width);
            for (int i = 0; i < width; i++)
            {
                int src = i - (width - n);
                if (src < 0) { sb.Append(' '); continue; }
                double ms = buf[src] / 1000.0;
                int lvl = (int)(ms / maxMs * 8.0);
                if (lvl < 0) lvl = 0;
                if (lvl > 7) lvl = 7;
                sb.Append(SparkRamp[lvl]);
            }
            return sb.ToString();
        }

        /// <summary>Multi-row ASCII frame-time area graph with fine peaks (columns x rows, max per bucket, auto vertical scale capped by maxMs).</summary>
        public static string[] GraphLines(RollingWindow rolling, int width, int height, float maxMs)
        {
            if (width < 8) width = 8;
            if (width > 120) width = 120;
            if (height < 1) height = 1;
            if (height > 8) height = 8;
            if (maxMs < 5f) maxMs = 5f;
            int samples = Math.Max(width * 16, 768);
            int[] buf = new int[samples];
            int n = rolling != null ? rolling.Recent(buf, samples) : 0;
            double[] vals = new double[width];
            for (int i = 0; i < width; i++) vals[i] = -1;
            double vmax = 0;
            if (n > 0 && n <= width)
            {
                int off = width - n;
                for (int i = 0; i < n; i++) { double v = buf[i] / 1000.0; vals[off + i] = v; if (v > vmax) vmax = v; }
            }
            else if (n > width)
            {
                for (int c = 0; c < width; c++)
                {
                    int a = (int)Math.Floor(c * (double)n / width);
                    int b = (int)Math.Floor((c + 1) * (double)n / width);
                    if (b <= a) b = Math.Min(n, a + 1);
                    double peak = 0, sum = 0; int cnt = 0;
                    for (int k = a; k < b; k++)
                    {
                        double v = buf[k] / 1000.0;
                        sum += v; cnt++;
                        if (v > peak) peak = v;
                    }
                    if (cnt > 0)
                    {
                        // blend mean and peak so spikes stay visible while the baseline stays readable
                        double v = peak * 0.55 + (sum / cnt) * 0.45;
                        vals[c] = v; if (v > vmax) vmax = v;
                    }
                }
            }
            double scale = Math.Max(5.0, Math.Min((double)maxMs, vmax > 0 ? vmax * 1.08 : maxMs));
            int rows = height;
            const int levelsPerRow = 8;
            int levels = rows * levelsPerRow;
            char[] ramp = new char[] { ' ', '.', ':', '-', '=', '+', '*', '#' };
            string[] res = new string[rows];
            for (int r = 0; r < rows; r++)
            {
                char[] line = new char[width];
                for (int c = 0; c < width; c++)
                {
                    double ms = vals[c];
                    if (ms < 0) { line[c] = ' '; continue; }
                    double norm = Math.Max(0, Math.Min(1.0, ms / scale));
                    int lvl = (int)Math.Round(norm * levels);
                    if (lvl < 1 && ms > 0) lvl = 1;
                    int coverage = lvl - (rows - 1 - r) * levelsPerRow;
                    if (coverage <= 0) line[c] = ' ';
                    else if (coverage >= levelsPerRow) line[c] = '#';
                    else line[c] = ramp[coverage];
                }
                res[r] = new string(line).TrimEnd();
            }
            return res;
        }

        public static string Compose(Config cfg, Snapshot s, LiveView lv, RollingWindow rolling)
        {
            List<string> markup = new List<string>();
            List<string> plain = new List<string>();
            const string C_TITLE = "49D7FF", C_FPS = "9CF06E", C_CPU = "FFC24D", C_GPU = "FF7B7B", C_RAM = "C0A8FF";

            if (cfg.ShowFps && lv != null)
            {
                string body = "FPS " + F(lv.InstantFps, 0) + "  AVG " + F(lv.AvgFps, 0) + "  1%L " + F(lv.Low1Fps, 0) + "  0.1%L " + F(lv.Low01Fps, 0) + "  FT " + F(lv.AvgFtMs, 1) + "ms";
                string p = "PERFHUD " + body;
                markup.Add("<C0=" + C_TITLE + "><C0>PERFHUD<C> <C1=" + C_FPS + "><C1>" + AsciiSafe(body) + "<C>");
                plain.Add(p);
            }
            if (cfg.ShowCpu && s != null)
            {
                string temp = s.CpuTempValid ? (F(s.CpuTemp, 0) + "\u00B0C") : "n/a";
                string body = "CPU " + temp + " " + F(s.CpuLoad, 0) + "% " + F(s.CpuClock > 0 ? s.CpuClock / 1000.0 : double.NaN, 2) + "GHz " + F(s.CpuPower, 1) + "W";
                if (!double.IsNaN(s.CpuVoltage) && s.CpuVoltage > 0) body += " " + F(s.CpuVoltage, 2) + "V";
                markup.Add("<C2=" + C_CPU + "><C2>" + AsciiSafe(body) + "<C>");
                plain.Add(body);
            }
            if (cfg.ShowCores && s != null && s.CoreCount > 0 && s.CoreClockSource.Length > 0)
            {
                int n = Math.Min(s.CoreCount, Snapshot.MaxCores);
                bool anyTemp = cfg.ShowCoreTemp;
                if (anyTemp)
                {
                    anyTemp = false;
                    for (int k = 0; k < n; k++) if (!double.IsNaN(s.CoreTemp[k]) && s.CoreTemp[k] > 0) { anyTemp = true; break; }
                }
                int perLine = cfg.CoresPerLine;
                if (perLine < 1) perLine = 1;
                if (perLine > 8) perLine = 8;
                StringBuilder row = new StringBuilder();
                int inRow = 0;
                for (int k = 0; k < n; k++)
                {
                    string idx = "C" + k.ToString(CultureInfo.InvariantCulture).PadLeft(2);
                    string clk = (!double.IsNaN(s.CoreClock[k]) && s.CoreClock[k] > 0) ? (F(s.CoreClock[k], 0).PadLeft(4) + "M") : " --M";
                    string load = (!double.IsNaN(s.CoreLoad[k])) ? (F(s.CoreLoad[k], 0).PadLeft(3) + "%") : " --%";
                    string tok = idx + " " + clk + " " + load;
                    if (anyTemp) tok += (!double.IsNaN(s.CoreTemp[k]) && s.CoreTemp[k] > 0) ? (" " + F(s.CoreTemp[k], 0).PadLeft(2) + "\u00B0") : " --\u00B0";
                    if (inRow > 0) row.Append(' ');
                    row.Append(tok);
                    inRow++;
                    if (inRow >= perLine || k == n - 1)
                    {
                        string line = row.ToString();
                        markup.Add("<C2=" + C_CPU + "><C2>" + AsciiSafe(line) + "<C>");
                        plain.Add(line);
                        row.Length = 0;
                        inRow = 0;
                    }
                }
            }
            if (cfg.ShowGpu && s != null)
            {
                string body = "GPU " + F(s.GpuTemp, 0) + "\u00B0C";
                if (!double.IsNaN(s.GpuHot) && s.GpuHot > 0) body += " HS " + F(s.GpuHot, 0);
                body += " " + F(s.GpuLoad, 0) + "% " + F(s.GpuClock > 0 ? s.GpuClock / 1000.0 : double.NaN, 2) + "GHz ";
                if (!double.IsNaN(s.GpuVramUsedMb))
                {
                    if (!double.IsNaN(s.GpuVramTotalMb) && s.GpuVramTotalMb > 0) body += F(s.GpuVramUsedMb / 1024.0, 1) + "/" + F(s.GpuVramTotalMb / 1024.0, 1) + "G ";
                    else body += F(s.GpuVramUsedMb / 1024.0, 1) + "G ";
                }
                body += F(s.GpuPower, 0) + "W";
                if (!double.IsNaN(s.GpuFan) && s.GpuFan > 0) body += " " + F(s.GpuFan, 0) + "RPM";
                markup.Add("<C3=" + C_GPU + "><C3>" + AsciiSafe(body) + "<C>");
                plain.Add(body);
                if (cfg.ShowGpuExtra)
                {
                    string ex = "";
                    if (!double.IsNaN(s.GpuMemClock) && s.GpuMemClock > 0) ex += "VRAM " + F(s.GpuMemClock, 0) + "MHz";
                    if (!double.IsNaN(s.GpuMemTemp) && s.GpuMemTemp > 0 && s.GpuMemTemp < 150)
                        ex += (ex.Length > 0 ? " " : "") + "TMEM " + F(s.GpuMemTemp, 0) + "\u00B0C";
                    if (!double.IsNaN(s.GpuFanPct) && s.GpuFanPct >= 0)
                        ex += (ex.Length > 0 ? " " : "") + "FAN " + F(s.GpuFanPct, 0) + "%";
                    if (ex.Length > 0)
                    {
                        markup.Add("<C3=" + C_GPU + "><C3>" + AsciiSafe(ex) + "<C>");
                        plain.Add(ex);
                    }
                }
            }
            if (cfg.ShowRam && s != null && s.RamTotalMb > 0)
            {
                string body = "RAM " + F(s.RamUsedMb / 1024.0, 1) + "/" + F(s.RamTotalMb / 1024.0, 1) + "GB";
                if (!double.IsNaN(s.RamPct)) body += " " + F(s.RamPct, 0) + "%";
                markup.Add("<C4=" + C_RAM + "><C4>" + AsciiSafe(body) + "<C>");
                plain.Add(body);
            }
            if (s != null && s.Extras != null)
            {
                for (int i = 0; i < s.Extras.Count; i++)
                {
                    string e = AsciiSafe(s.Extras[i]);
                    markup.Add(e);
                    plain.Add(e);
                }
            }
            if (cfg.ShowGraph)
            {
                string spark = Sparkline(rolling, cfg.GraphWidthChars, cfg.GraphMaxMs);
                markup.Add("<C1=" + C_FPS + "><C1>FT " + spark + " " + ((lv != null && lv.AvgFtMs > 0) ? F(lv.AvgFtMs, 1) + "ms" : "--ms") + "<C>");
                plain.Add("FT " + spark);
            }
            if (markup.Count == 0)
            {
                string body = "PERFHUD " + (lv != null ? ("FPS " + F(lv.InstantFps, 0)) : "ready");
                markup.Add("<C0=" + C_TITLE + "><C0>" + body + "<C>");
                plain.Add(body);
            }

            // RTSS sticky layer: anchors the whole OSD block to a screen corner regardless of
            // game resolution / window mode / RTSS profile anchor. Verified against RTSS 7.3.7 (SM v2.21):
            // "<P0><L0>" = top-left, "<P2><L1>" = top-right, "<P6><L2>" = bottom-left, "<P8><L3>" = bottom-right.
            string anchor = (cfg.Anchor ?? "TR").ToUpperInvariant();
            string prefix;
            if (anchor == "TL") prefix = "<P0><L0>";
            else if (anchor == "BL") prefix = "<P6><L2>";
            else if (anchor == "BR") prefix = "<P8><L3>";
            else if (anchor == "CUSTOM")
            {
                // RTSS <P=x,y> is an offset from RTSS Global profile OSD anchor: screen = P + (PositionX, PositionY+1).
                int ox, oy;
                RtssProfile.GetOsdOffset(out ox, out oy);
                int px = Math.Max(0, cfg.PosX - ox);
                int py = Math.Max(0, cfg.PosY - oy);
                prefix = "<P=" + px.ToString(CultureInfo.InvariantCulture) + "," + py.ToString(CultureInfo.InvariantCulture) + ">";
            }
            else prefix = "<P2><L1>";

            StringBuilder sb = new StringBuilder();
            sb.Append(prefix);
            for (int i = 0; i < markup.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(markup[i]);
            }
            return sb.ToString();
        }

        // ---- Afterburner-style rows: one hardware group per line, one core per line, scaled text ----
        static string Row(int pct, string label, string valueColor, string value)
        {
            return "<C0=5FD0FF><C0><S=" + pct.ToString(CultureInfo.InvariantCulture) + ">" + AsciiSafe(label)
                + "<C1=" + valueColor + "><C1>" + AsciiSafe(value) + "<C><S>";
        }

        static string RowEx(int pct, string label, string labelColor, string valueColor, string value)
        {
            return "<C0=" + labelColor + "><C0><S=" + pct.ToString(CultureInfo.InvariantCulture) + ">" + AsciiSafe(label)
                + "<C1=" + valueColor + "><C1>" + AsciiSafe(value) + "<C><S>";
        }

        static string HexVal(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            s = s.Trim().TrimStart('#');
            if (s.Length == 8) s = s.Substring(2);
            if (s.Length != 6) return null;
            for (int i = 0; i < 6; i++)
            {
                char ch = s[i];
                bool hex = (ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F');
                if (!hex) return null;
            }
            return s.ToUpperInvariant();
        }

        public static string EffectiveValueColor(Config cfg, string fallback)
        {
            string custom = cfg != null ? HexVal(cfg.OsdValueColor) : null;
            return custom != null ? custom : fallback;
        }

        public static string AlphaColor(string hex, int opacityPct)
        {
            string h = HexVal(hex);
            if (h == null) h = "E6EDF5";
            if (opacityPct >= 100) return h;
            if (opacityPct < 10) opacityPct = 10;
            int a = (int)Math.Round(opacityPct * 255.0 / 100.0);
            if (a < 1) a = 1;
            return a.ToString("X2", CultureInfo.InvariantCulture) + h;
        }

        static bool IsCpuGroupId(string id)
        {
            return id == "cpu" || id == "cpu_temp" || id == "cpu_load" || id == "cpu_power" || id == "cpu_fan" || id == "cpu_freq" || id == "cpu_volt";
        }

        static bool IsGpuGroupId(string id)
        {
            return id == "gpu" || id == "gpu_extra" || id == "gpu_temp" || id == "gpu_hot" || id == "gpu_load" || id == "gpu_freq"
                || id == "gpu_power" || id == "gpu_fan" || id == "gpu_vram_pct" || id == "gpu_vram" || id == "gpu_mem_temp" || id == "gpu_mem_freq";
        }

        /// <summary>Compact horizontal CPU row: temp / load / freq / power / fan / voltage in one line, only enabled items.</summary>
        static bool NeedBreak(Config cfg, string id)
        {
            if (cfg == null || cfg.CompactBreakBefore == null || string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < cfg.CompactBreakBefore.Length; i++)
            {
                string b = cfg.CompactBreakBefore[i];
                if (string.IsNullOrEmpty(b)) continue;
                if (string.Equals(b, id, StringComparison.OrdinalIgnoreCase)) return true;
                // VRAM % and VRAM used share one break slot: whichever one is enabled starts the new line
                if ((string.Equals(b, "gpu_vram_pct", StringComparison.OrdinalIgnoreCase) || string.Equals(b, "gpu_vram", StringComparison.OrdinalIgnoreCase))
                    && (string.Equals(id, "gpu_vram_pct", StringComparison.OrdinalIgnoreCase) || string.Equals(id, "gpu_vram", StringComparison.OrdinalIgnoreCase))) return true;
                if ((string.Equals(b, "gpu_fan_pct", StringComparison.OrdinalIgnoreCase) || string.Equals(b, "gpu_fan", StringComparison.OrdinalIgnoreCase))
                    && (string.Equals(id, "gpu_fan_pct", StringComparison.OrdinalIgnoreCase) || string.Equals(id, "gpu_fan", StringComparison.OrdinalIgnoreCase))) return true;
            }
            return false;
        }

        static List<OsdRowLine> AssembleCompactLines(Config cfg, string defaultId, string customLabel, string color, List<string> ids, List<string> vals)
        {
            List<OsdRowLine> res = new List<OsdRowLine>();
            OsdRowLine cur = null;
            for (int i = 0; i < ids.Count; i++)
            {
                if (cur == null || (cur.Value.Length > 1 && NeedBreak(cfg, ids[i])))
                {
                    cur = new OsdRowLine();
                    string label = (customLabel ?? "").Trim();
                    if (label.Length == 0) label = RowCatalog.LabelOf(cfg, defaultId);
                    cur.Label = res.Count == 0 ? label : "";
                    cur.Color = color;
                    cur.Value = " " + vals[i];
                    cur.MemberIds = new List<string>();
                    res.Add(cur);
                }
                else
                {
                    cur.Value += "  " + vals[i];
                }
                if (cur.MemberIds != null) cur.MemberIds.Add(ids[i]);
            }
            return res;
        }

        /// <summary>Compact CPU row(s): temp / load / freq / power / fan / voltage; custom line breaks via CompactBreakBefore.</summary>
        static List<OsdRowLine> BuildCompactCpuLines(Config cfg, Snapshot s, LiveView lv)
        {
            bool any = RowCatalog.IsEnabled(cfg, "cpu") || RowCatalog.IsEnabled(cfg, "cpu_temp") || RowCatalog.IsEnabled(cfg, "cpu_load")
                || RowCatalog.IsEnabled(cfg, "cpu_power") || RowCatalog.IsEnabled(cfg, "cpu_fan") || RowCatalog.IsEnabled(cfg, "cpu_freq")
                || RowCatalog.IsEnabled(cfg, "cpu_volt");
            if (!any) return new List<OsdRowLine>();
            bool fTemp = RowCatalog.IsEnabled(cfg, "cpu") || RowCatalog.IsEnabled(cfg, "cpu_temp");
            bool fLoad = RowCatalog.IsEnabled(cfg, "cpu") || RowCatalog.IsEnabled(cfg, "cpu_load");
            bool fFreq = RowCatalog.IsEnabled(cfg, "cpu") || RowCatalog.IsEnabled(cfg, "cpu_freq");
            bool fPower = RowCatalog.IsEnabled(cfg, "cpu") || RowCatalog.IsEnabled(cfg, "cpu_power");
            bool fFan = RowCatalog.IsEnabled(cfg, "cpu_fan");
            bool fVolt = (RowCatalog.IsEnabled(cfg, "cpu") && cfg.ShowCpuVoltage) || RowCatalog.IsEnabled(cfg, "cpu_volt");
            List<string> ids = new List<string>();
            List<string> parts = new List<string>();
            if (fTemp)
            {
                string v = HasSensorBinding(cfg, "cpu_temp") ? BoundText(cfg, "cpu_temp", s, "°C", 0, false, "--°C")
                    : ((s != null && s.CpuTempValid && !double.IsNaN(s.CpuTemp)) ? F(s.CpuTemp, 0) + "°C" : "--°C");
                ids.Add("cpu_temp"); parts.Add(v);
            }
            if (fLoad)
            {
                string v = HasSensorBinding(cfg, "cpu_load") ? BoundText(cfg, "cpu_load", s, "%", 0, false, "--%")
                    : (s != null && !double.IsNaN(s.CpuLoad) ? F(s.CpuLoad, 0) + "%" : "--%");
                ids.Add("cpu_load"); parts.Add(v);
            }
            if (fFreq)
            {
                string v = HasSensorBinding(cfg, "cpu_freq") ? BoundText(cfg, "cpu_freq", s, "MHz", 0, false, "--MHz")
                    : ((s != null && !double.IsNaN(s.CpuClock) && s.CpuClock > 0) ? F(s.CpuClock / 1000.0, 2) + "GHz" : "--GHz");
                ids.Add("cpu_freq"); parts.Add(v);
            }
            if (fPower)
            {
                string v = HasSensorBinding(cfg, "cpu_power") ? BoundText(cfg, "cpu_power", s, "W", 1, true, "-- W")
                    : ((s != null && !double.IsNaN(s.CpuPower) && s.CpuPower > 0.3) ? F(s.CpuPower, 1) + " W" : "-- W");
                ids.Add("cpu_power"); parts.Add(v);
            }
            if (fFan)
            {
                string v = HasSensorBinding(cfg, "cpu_fan") ? BoundText(cfg, "cpu_fan", s, "RPM", 0, true, "-- RPM")
                    : ((s != null && !double.IsNaN(s.CpuFan) && s.CpuFan > 0) ? F(s.CpuFan, 0) + " RPM" : "-- RPM");
                ids.Add("cpu_fan"); parts.Add(v);
            }
            if (fVolt)
            {
                string v;
                if (HasSensorBinding(cfg, "cpu_volt")) v = BoundText(cfg, "cpu_volt", s, "V", 2, true, "-- V");
                else
                {
                    double cv = s != null ? s.CpuVoltage : double.NaN;
                    v = (double.IsNaN(cv) || cv <= 0) ? "-- V" : F(cv, 2) + " V";
                }
                ids.Add("cpu_volt"); parts.Add(v);
            }
            return AssembleCompactLines(cfg, "cpu", cfg.CompactCpuLabel, "FFC24D", ids, parts);
        }

        /// <summary>Compact GPU row(s): temp / hot / load / freq / power / fan / VRAM / VRAM temp / VRAM freq; custom line breaks supported.</summary>
        static List<OsdRowLine> BuildCompactGpuLines(Config cfg, Snapshot s, LiveView lv)
        {
            bool any = false;
            for (int i = 0; i < cfg.RowOrder.Length; i++) { string id = cfg.RowOrder[i]; if (IsGpuGroupId(id) && RowCatalog.IsEnabled(cfg, id)) { any = true; break; } }
            if (!any) return new List<OsdRowLine>();
            bool fTemp = RowCatalog.IsEnabled(cfg, "gpu") || RowCatalog.IsEnabled(cfg, "gpu_temp");
            bool fHot = (RowCatalog.IsEnabled(cfg, "gpu") && cfg.ShowGpuHot) || RowCatalog.IsEnabled(cfg, "gpu_hot");
            bool fLoad = RowCatalog.IsEnabled(cfg, "gpu") || RowCatalog.IsEnabled(cfg, "gpu_load");
            bool fFreq = RowCatalog.IsEnabled(cfg, "gpu") || RowCatalog.IsEnabled(cfg, "gpu_freq");
            bool fPower = RowCatalog.IsEnabled(cfg, "gpu") || RowCatalog.IsEnabled(cfg, "gpu_power");
            bool fFan = (RowCatalog.IsEnabled(cfg, "gpu") && cfg.ShowGpuFan) || RowCatalog.IsEnabled(cfg, "gpu_fan");
            bool fVramPct = RowCatalog.IsEnabled(cfg, "gpu_vram_pct");
            bool fVram = (RowCatalog.IsEnabled(cfg, "gpu") && cfg.ShowGpuVram) || RowCatalog.IsEnabled(cfg, "gpu_vram");
            bool fMemTemp = RowCatalog.IsEnabled(cfg, "gpu_extra") || RowCatalog.IsEnabled(cfg, "gpu_mem_temp");
            bool fMemFreq = RowCatalog.IsEnabled(cfg, "gpu_extra") || RowCatalog.IsEnabled(cfg, "gpu_mem_freq");
            bool fFanPct = RowCatalog.IsEnabled(cfg, "gpu_extra");
            List<string> ids = new List<string>();
            List<string> parts = new List<string>();
            if (fTemp)
            {
                string v = HasSensorBinding(cfg, "gpu_temp") ? BoundText(cfg, "gpu_temp", s, "°C", 0, false, "--°C")
                    : ((s != null && !double.IsNaN(s.GpuTemp)) ? F(s.GpuTemp, 0) + "°C" : "--°C");
                ids.Add("gpu_temp"); parts.Add(v);
            }
            if (fHot && s != null && !double.IsNaN(s.GpuHot) && s.GpuHot > 0)
            {
                string v = HasSensorBinding(cfg, "gpu_hot") ? BoundText(cfg, "gpu_hot", s, "°C", 0, false, "--°C") : F(s.GpuHot, 0) + "°C";
                ids.Add("gpu_hot"); parts.Add("HS " + v);
            }
            if (fLoad)
            {
                string v;
                if (HasSensorBinding(cfg, "gpu_load")) v = BoundText(cfg, "gpu_load", s, "%", 0, false, "--%");
                else
                {
                    double gl = double.NaN;
                    if (s != null) gl = !double.IsNaN(s.GpuD3DLoad) ? s.GpuD3DLoad : s.GpuLoad;
                    v = double.IsNaN(gl) ? "--%" : F(gl, 0) + "%";
                }
                ids.Add("gpu_load"); parts.Add(v);
            }
            if (fFreq)
            {
                string v = HasSensorBinding(cfg, "gpu_freq") ? BoundText(cfg, "gpu_freq", s, "MHz", 0, false, "--MHz")
                    : ((s != null && !double.IsNaN(s.GpuClock) && s.GpuClock > 0) ? F(s.GpuClock / 1000.0, 2) + "GHz" : "--GHz");
                ids.Add("gpu_freq"); parts.Add(v);
            }
            if (fPower)
            {
                string v = HasSensorBinding(cfg, "gpu_power") ? BoundText(cfg, "gpu_power", s, "W", 0, true, "-- W")
                    : ((s != null && !double.IsNaN(s.GpuPower)) ? F(s.GpuPower, 0) + " W" : "-- W");
                ids.Add("gpu_power"); parts.Add(v);
            }
            if (fFan)
            {
                string v = HasSensorBinding(cfg, "gpu_fan") ? BoundText(cfg, "gpu_fan", s, "RPM", 0, true, "-- RPM")
                    : ((s != null && !double.IsNaN(s.GpuFan) && s.GpuFan > 0) ? F(s.GpuFan, 0) + " RPM" : "-- RPM");
                ids.Add("gpu_fan"); parts.Add(v);
            }
            if (fVramPct)
            {
                string v;
                if (HasSensorBinding(cfg, "gpu_vram_pct")) v = BoundText(cfg, "gpu_vram_pct", s, "%", 0, false, "--%");
                else
                {
                    double vp = double.NaN;
                    if (s != null)
                    {
                        vp = !double.IsNaN(s.GpuVramPct) ? s.GpuVramPct : s.GpuRamPct;
                        if (double.IsNaN(vp) && !double.IsNaN(s.GpuVramUsedMb) && !double.IsNaN(s.GpuVramTotalMb) && s.GpuVramTotalMb > 0)
                            vp = 100.0 * s.GpuVramUsedMb / s.GpuVramTotalMb;
                    }
                    v = double.IsNaN(vp) ? "--%" : F(vp, 0) + "%";
                }
                ids.Add("gpu_vram_pct"); parts.Add("VRAM " + v);
            }
            if (fVram)
            {
                string v;
                if (HasSensorBinding(cfg, "gpu_vram")) v = BoundText(cfg, "gpu_vram", s, "GB", 1, true, "-- GB");
                else
                {
                    v = "-- GB";
                    if (s != null && !double.IsNaN(s.GpuVramUsedMb))
                    {
                        if (!double.IsNaN(s.GpuVramTotalMb) && s.GpuVramTotalMb > 0)
                            v = F(s.GpuVramUsedMb / 1024.0, 1) + "/" + F(s.GpuVramTotalMb / 1024.0, 1) + " GB";
                        else v = F(s.GpuVramUsedMb / 1024.0, 1) + " GB";
                    }
                }
                ids.Add("gpu_vram"); parts.Add(v);
            }
            if (fMemTemp)
            {
                string v = HasSensorBinding(cfg, "gpu_mem_temp") ? BoundText(cfg, "gpu_mem_temp", s, "°C", 0, false, "--°C")
                    : ((s != null && !double.IsNaN(s.GpuMemTemp) && s.GpuMemTemp > 0 && s.GpuMemTemp < 150) ? F(s.GpuMemTemp, 0) + "°C" : "--°C");
                ids.Add("gpu_mem_temp"); parts.Add("TMEM " + v);
            }
            if (fMemFreq)
            {
                string v = HasSensorBinding(cfg, "gpu_mem_freq") ? BoundText(cfg, "gpu_mem_freq", s, "MHz", 0, false, "--MHz")
                    : ((s != null && !double.IsNaN(s.GpuMemClock) && s.GpuMemClock > 0) ? F(s.GpuMemClock, 0) + "MHz" : "--MHz");
                ids.Add("gpu_mem_freq"); parts.Add(v);
            }
            if (fFanPct && s != null && !double.IsNaN(s.GpuFanPct) && s.GpuFanPct >= 0) { ids.Add("gpu_fan_pct"); parts.Add("FAN " + F(s.GpuFanPct, 0) + "%"); }
            return AssembleCompactLines(cfg, "gpu", cfg.CompactGpuLabel, "FF7B7B", ids, parts);
        }

        public static void EstimatePixelSize(int lines, int maxChars, int pct, out int w, out int h)
        {
            if (lines < 1) lines = 22;
            if (maxChars < 8) maxChars = 68;
            if (pct < 50) pct = 50;
            if (pct > 600) pct = 600;
            // RTSS Unispace base cell at 100%: ~6.0 px/char, ~10.4 px/line (measured on 3840x2160 captures).
            double cw = 6.0 * pct / 100.0;
            double lh = 10.4 * pct / 100.0;
            w = (int)Math.Ceiling(maxChars * cw) + 16;
            h = (int)Math.Ceiling(lines * lh) + 18;
        }

        static string AnchorPrefix(Config cfg)
        {
            string anchor = (cfg.Anchor ?? "TR").ToUpperInvariant();
            if (anchor == "TL") return "<P0><L0>";
            if (anchor == "BL") return "<P6><L2>";
            if (anchor == "BR") return "<P8><L3>";
            if (anchor == "CUSTOM")
            {
                int ox, oy;
                RtssProfile.GetOsdOffset(out ox, out oy);
                int px = Math.Max(0, cfg.PosX - ox);
                int py = Math.Max(0, cfg.PosY - oy);
                return "<P=" + px.ToString(CultureInfo.InvariantCulture) + "," + py.ToString(CultureInfo.InvariantCulture) + ">";
            }
            return "<P2><L1>";
        }

class OsdRowLine
        {
            public string Label = "";
            public string Color = "E6EDF5";
            public string Value = "";
            public string Raw = "";
            public string RowId = "";
            public bool IsRaw;
            public List<string> MemberIds;
        }

        static void TagRows(List<OsdRowLine> lines, int start, string id)
        {
            if (lines == null || string.IsNullOrEmpty(id)) return;
            for (int i = Math.Max(0, start); i < lines.Count; i++)
                if (string.IsNullOrEmpty(lines[i].RowId)) lines[i].RowId = id;
        }

        static string PadNum(double v, int width, int digits, string suffix)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "--".PadLeft(Math.Max(0, width - suffix.Length)) + suffix;
            return F(v, digits).PadLeft(Math.Max(0, width - suffix.Length)) + suffix;
        }

        static string RateText(double kbps)
        {
            if (double.IsNaN(kbps) || double.IsInfinity(kbps) || kbps < 0) return "-- KB/s";
            if (kbps >= 1024.0 * 1024.0) return F(kbps / 1048576.0, 2) + " GB/s";
            if (kbps >= 1024.0) return F(kbps / 1024.0, 1) + " MB/s";
            return F(kbps, 1) + " KB/s";
        }

        static string DurationText(double seconds)
        {
            if (double.IsNaN(seconds) || seconds < 0) seconds = 0;
            long total = (long)seconds;
            long h = total / 3600;
            long m = (total % 3600) / 60;
            long sec = total % 60;
            return h.ToString("00", CultureInfo.InvariantCulture) + ":" + m.ToString("00", CultureInfo.InvariantCulture) + ":" + sec.ToString("00", CultureInfo.InvariantCulture);
        }

        static bool ContainsInsensitive(string text, string token)
        {
            return text != null && text.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Built-in calculated reading: average of all HWiNFO "Core N VID" voltage sensors.</summary>
        public static bool ComputeVidsAverage(List<HwReading> readings, out HwReading hit)
        {
            hit = null;
            if (readings == null || readings.Count == 0) return false;
            double sum = 0; int n = 0;
            for (int i = 0; i < readings.Count; i++)
            {
                HwReading r = readings[i];
                if (r == null) continue;
                string l = (r.Label ?? "").Trim();
                string u = (r.Unit ?? "").Trim();
                bool isVid = l.StartsWith("Core ", StringComparison.OrdinalIgnoreCase) && l.EndsWith(" VID", StringComparison.OrdinalIgnoreCase) && u.IndexOf("V", StringComparison.OrdinalIgnoreCase) == 0;
                if (!isVid) continue;
                if (double.IsNaN(r.Value) || r.Value <= 0 || r.Value > 5) continue;
                sum += r.Value; n++;
            }
            if (n == 0) return false;
            hit = new HwReading();
            hit.Type = 0;
            hit.SensorName = "PerfHUD 计算项（HWiNFO 多核 VID 合成）";
            hit.Label = "CPU VIDs 电压平均值";
            hit.Unit = "V";
            hit.Value = sum / n;
            return true;
        }

        public static bool ResolveCustomReading(Snapshot s, string spec, out HwReading hit)
        {
            hit = null;
            if (s == null || s.Readings == null || s.Readings.Count == 0 || string.IsNullOrEmpty(spec)) return false;
            string q = spec.Trim();
            if (q.Length == 0) return false;
            if (q.StartsWith("@calc:", StringComparison.OrdinalIgnoreCase))
            {
                string k = q.Substring(6).Trim().ToLowerInvariant();
                if (k == "vids_avg") return ComputeVidsAverage(s.Readings, out hit);
                return false;
            }
            int bar = q.IndexOf('|');
            if (bar >= 0)
            {
                string sp = q.Substring(0, bar).Trim();
                string lp = q.Substring(bar + 1).Trim();
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < s.Readings.Count; i++)
                    {
                        HwReading r = s.Readings[i];
                        bool sm = pass == 0 ? string.Equals(r.SensorName ?? "", sp, StringComparison.OrdinalIgnoreCase)
                                            : ContainsInsensitive(r.SensorName, sp);
                        bool lm = pass == 0 ? string.Equals(r.Label ?? "", lp, StringComparison.OrdinalIgnoreCase)
                                            : ContainsInsensitive(r.Label, lp);
                        if (sm && lm) { hit = r; return true; }
                        if (pass == 0 && sm && string.Equals(r.Label ?? "", lp, StringComparison.OrdinalIgnoreCase)) { hit = r; return true; }
                    }
                }
                // last resort: combined contains both parts
                for (int i = 0; i < s.Readings.Count; i++)
                {
                    HwReading r = s.Readings[i];
                    string combined = (r.SensorName ?? "") + " " + (r.Label ?? "");
                    if (ContainsInsensitive(combined, sp) && ContainsInsensitive(combined, lp)) { hit = r; return true; }
                }
                return false;
            }
            string[] tokens = q.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            // exact label / exact combined match first
            for (int i = 0; i < s.Readings.Count; i++)
            {
                HwReading r = s.Readings[i];
                string combined = ((r.SensorName ?? "") + " " + (r.Label ?? "")).Trim();
                if (string.Equals(r.Label ?? "", q, StringComparison.OrdinalIgnoreCase) || string.Equals(combined, q, StringComparison.OrdinalIgnoreCase))
                { hit = r; return true; }
            }
            // then all whitespace-separated keywords must appear in "SensorName Label"
            for (int i = 0; i < s.Readings.Count; i++)
            {
                HwReading r = s.Readings[i];
                string combined = (r.SensorName ?? "") + " " + (r.Label ?? "");
                bool ok = true;
                for (int k = 0; k < tokens.Length; k++)
                    if (!ContainsInsensitive(combined, tokens[k])) { ok = false; break; }
                if (ok) { hit = r; return true; }
            }
            return false;
        }

        public static string FormatCustomValue(CustomSensorRow row, Snapshot s)
        {
            string unit = row != null && row.Unit != null ? row.Unit : "";
            HwReading r;
            if (row == null || !ResolveCustomReading(s, row.Sensor, out r)) return "--" + (unit.Length > 0 ? (" " + unit) : "");
            int d = row.Decimals;
            if (d < 0)
            {
                double av = Math.Abs(r.Value);
                d = av >= 100 ? 0 : (av >= 10 ? 1 : 2);
            }
            if (d > 4) d = 4;
            if (d < 0) d = 0;
            string u = unit.Length > 0 ? unit : (r.Unit ?? "");
            return F(r.Value, d) + u;
        }

        public static bool HasSensorBinding(Config cfg, string rowId)
        {
            if (cfg == null || cfg.SensorBindings == null || string.IsNullOrEmpty(rowId)) return false;
            string spec;
            return cfg.SensorBindings.TryGetValue(rowId, out spec) && !string.IsNullOrEmpty(spec);
        }

        public static bool TryGetBoundReading(Config cfg, string rowId, Snapshot s, out HwReading hit)
        {
            hit = null;
            if (cfg == null || cfg.SensorBindings == null || string.IsNullOrEmpty(rowId)) return false;
            string spec;
            if (!cfg.SensorBindings.TryGetValue(rowId, out spec) || string.IsNullOrEmpty(spec)) return false;
            return ResolveCustomReading(s, spec, out hit);
        }

        /// <summary>Format a row reading when the row has a manual HWiNFO sensor binding; missing sensor shows "--".</summary>
        static string BoundText(Config cfg, string rowId, Snapshot s, string fallbackUnit, int decimals, bool space, string missing)
        {
            HwReading r;
            if (!TryGetBoundReading(cfg, rowId, s, out r)) return missing;
            int d = decimals;
            if (d < 0)
            {
                double av = Math.Abs(r.Value);
                d = av >= 100 ? 0 : (av >= 10 ? 1 : 2);
            }
            string u = !string.IsNullOrEmpty(r.Unit) ? r.Unit : (fallbackUnit ?? "");
            string val = F(r.Value, d);
            if (u.Length == 0) return val;
            return space ? val + " " + u : val + u;
        }

        /// <summary>Fully configurable row builder: arbitrary order, custom labels, granular items, dedupe, sensor bindings and custom rows.</summary>
        public static string ComposeRowsNew(Config cfg, Snapshot s, LiveView lv, RollingWindow rolling, List<string> plainOut = null, List<OsdPreviewLine> previewOut = null, OsdGraphLayout graphLayoutOut = null, bool blankGraph = false)
        {
            List<string> plain = plainOut != null ? plainOut : new List<string>();
            plain.Clear();
            if (previewOut != null) previewOut.Clear();
            RowCatalog.Normalize(cfg);
            const string C_FPS = "9CF06E", C_CPU = "FFC24D", C_GPU = "FF7B7B", C_RAM = "C0A8FF";
            int pct = cfg.OsdScalePct;
            if (pct < 50) pct = 50;
            if (pct > 600) pct = 600;
            List<OsdRowLine> lines = new List<OsdRowLine>();

            // automatic de-duplication: metrics already shown as a standalone row are omitted from summary rows
            bool sepFps1 = RowCatalog.IsEnabled(cfg, "fps1");
            bool sepFps01 = RowCatalog.IsEnabled(cfg, "fps01");
            bool sepCpuTemp = RowCatalog.IsEnabled(cfg, "cpu_temp");
            bool sepCpuLoad = RowCatalog.IsEnabled(cfg, "cpu_load");
            bool sepCpuPower = RowCatalog.IsEnabled(cfg, "cpu_power");
            bool sepCpuFreq = RowCatalog.IsEnabled(cfg, "cpu_freq");
            bool sepCpuVolt = RowCatalog.IsEnabled(cfg, "cpu_volt");
            bool sepGpuHot = RowCatalog.IsEnabled(cfg, "gpu_hot");
            bool sepGpuVram = RowCatalog.IsEnabled(cfg, "gpu_vram") || RowCatalog.IsEnabled(cfg, "gpu_vram_pct");
            bool sepGpuFan = RowCatalog.IsEnabled(cfg, "gpu_fan");
            bool sepGpuTemp = RowCatalog.IsEnabled(cfg, "gpu_temp");
            bool sepGpuLoad = RowCatalog.IsEnabled(cfg, "gpu_load");
            bool sepGpuFreq = RowCatalog.IsEnabled(cfg, "gpu_freq");
            bool sepGpuPower = RowCatalog.IsEnabled(cfg, "gpu_power");
            bool sepGpuMemTemp = RowCatalog.IsEnabled(cfg, "gpu_mem_temp");
            bool sepGpuMemFreq = RowCatalog.IsEnabled(cfg, "gpu_mem_freq");
            bool sepRamPct = RowCatalog.IsEnabled(cfg, "ram_pct");

            bool compactCpuEmitted = false, compactGpuEmitted = false;
            for (int oi = 0; oi < cfg.RowOrder.Length; oi++)
            {
                string id = cfg.RowOrder[oi];
                if (string.IsNullOrEmpty(id)) continue;
                int rowStart = lines.Count;
                try
                {
                if (RowCatalog.IsBlankId(id))
                {
                    OsdRowLine bl = new OsdRowLine();
                    bl.Label = "";
                    bl.Color = "E6EDF5";
                    bl.Value = " " + new string(' ', 8);
                    lines.Add(bl);
                    continue;
                }
                if (cfg.CompactHwRows && IsCpuGroupId(id))
                {
                    if (RowCatalog.IsEnabled(cfg, id) && !compactCpuEmitted)
                    {
                        List<OsdRowLine> cls = BuildCompactCpuLines(cfg, s, lv);
                        if (cls != null) for (int q = 0; q < cls.Count; q++) lines.Add(cls[q]);
                        compactCpuEmitted = true;
                    }
                    continue;
                }
                if (cfg.CompactHwRows && IsGpuGroupId(id))
                {
                    if (RowCatalog.IsEnabled(cfg, id) && !compactGpuEmitted)
                    {
                        List<OsdRowLine> gls = BuildCompactGpuLines(cfg, s, lv);
                        if (gls != null) for (int q = 0; q < gls.Count; q++) lines.Add(gls[q]);
                        compactGpuEmitted = true;
                    }
                    continue;
                }
                if (RowCatalog.IsCustomId(id))
                {
                    int ci = RowCatalog.CustomIndex(cfg, id);
                    if (ci < 0) continue;
                    CustomSensorRow cr = cfg.CustomRows[ci];
                    if (cr == null || !cr.Enabled) continue;
                    OsdRowLine cl = new OsdRowLine();
                    cl.Label = string.IsNullOrEmpty(cr.Name) ? "CUSTOM" : cr.Name;
                    cl.Color = "5FD0FF";
                    cl.Value = " " + FormatCustomValue(cr, s);
                    lines.Add(cl);
                    continue;
                }
                if (!RowCatalog.IsEnabled(cfg, id)) continue;
                string label = RowCatalog.LabelOf(cfg, id);
                OsdRowLine ln;
                if (id == "clock")
                {
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = "E6EDF5"; ln.Value = " " + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture); lines.Add(ln);
                }
                else if (id == "fps" && lv != null)
                {
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_FPS;
                    string fv = " " + F(lv.InstantFps, 0) + " FPS  AVG " + F(lv.AvgFps, 0);
                    if (cfg.ShowFpsLow1) fv += "  1%L " + F(lv.Low1Fps, 0);
                    fv += "  FT " + F(lv.AvgFtMs, 1) + "ms";
                    ln.Value = fv;
                    lines.Add(ln);
                }
                else if (id == "fps1")
                {
                    continue; // 1% Low is merged into the FPS row (controlled by ShowFpsLow1)
                }
                else if (id == "fps01" && lv != null)
                {
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_FPS; ln.Value = " " + PadNum(lv.Low01Fps, 4, 1, " FPS"); lines.Add(ln);
                }
                else if (id == "uptime")
                {
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = "E6EDF5"; ln.Value = " " + DurationText(lv != null ? lv.SessionSeconds : 0); lines.Add(ln);
                }
                else if (id == "netdown")
                {
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = "7DD3FC"; ln.Value = " " + RateText(s != null ? s.NetDownKBps : double.NaN); lines.Add(ln);
                }
                else if (id == "netup")
                {
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = "7DD3FC"; ln.Value = " " + RateText(s != null ? s.NetUpKBps : double.NaN); lines.Add(ln);
                }
                else if (id == "vcore")
                {
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = "FF7B7B";
                    if (HasSensorBinding(cfg, "vcore"))
                    {
                        ln.Value = " " + BoundText(cfg, "vcore", s, "V", 2, true, "-- V");
                    }
                    else
                    {
                        double vc = s != null ? (!double.IsNaN(s.Vcore) ? s.Vcore : s.CpuVoltage) : double.NaN;
                        ln.Value = " " + (double.IsNaN(vc) || vc <= 0 ? "-- V" : F(vc, 2) + " V");
                    }
                    lines.Add(ln);
                }
                else if (id == "cpu" && s != null)
                {
                    List<string> parts = new List<string>();
                    if (!sepCpuTemp) parts.Add((s.CpuTempValid ? F(s.CpuTemp, 0) : "--") + "\u00B0C");
                    if (!sepCpuLoad) parts.Add(F(s.CpuLoad, 0).PadLeft(3) + "%");
                    if (!sepCpuFreq) parts.Add(F(s.CpuClock > 0 ? s.CpuClock / 1000.0 : double.NaN, 2).PadLeft(5) + "GHz");
                    if (!sepCpuPower) parts.Add((!double.IsNaN(s.CpuPower) && s.CpuPower > 0.3) ? (F(s.CpuPower, 1).PadLeft(5) + "W") : ("   --W"));
                    if (cfg.ShowCpuVoltage && !sepCpuVolt)
                    {
                        string vt = HasSensorBinding(cfg, "cpu_volt")
                            ? BoundText(cfg, "cpu_volt", s, "V", 2, false, "--")
                            : (!double.IsNaN(s.CpuVoltage) && s.CpuVoltage > 0 ? F(s.CpuVoltage, 2) + "V" : "");
                        if (vt.Length > 0) parts.Add(vt);
                    }
                    if (parts.Count == 0) continue; // every metric already has its own standalone row
                    string vals = " " + string.Join("  ", parts.ToArray());
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_CPU; ln.Value = vals; lines.Add(ln);
                }
                else if (id == "cpu_temp")
                {
                    string v = HasSensorBinding(cfg, "cpu_temp")
                        ? BoundText(cfg, "cpu_temp", s, "\u00B0C", 0, false, "--\u00B0C")
                        : ((s != null && s.CpuTempValid && !double.IsNaN(s.CpuTemp)) ? F(s.CpuTemp, 0) + "\u00B0C" : "--\u00B0C");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_CPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "cpu_load")
                {
                    string v = HasSensorBinding(cfg, "cpu_load")
                        ? BoundText(cfg, "cpu_load", s, "%", 0, false, "--%")
                        : PadNum(s != null ? s.CpuLoad : double.NaN, 4, 0, "%");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_CPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "cpu_power")
                {
                    string v = HasSensorBinding(cfg, "cpu_power")
                        ? BoundText(cfg, "cpu_power", s, "W", 1, true, "-- W")
                        : (s != null && !double.IsNaN(s.CpuPower) && s.CpuPower > 0.3 ? F(s.CpuPower, 1) + " W" : "-- W");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_CPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "cpu_fan")
                {
                    string v = HasSensorBinding(cfg, "cpu_fan")
                        ? BoundText(cfg, "cpu_fan", s, "RPM", 0, true, "-- RPM")
                        : (s != null && !double.IsNaN(s.CpuFan) && s.CpuFan > 0 ? F(s.CpuFan, 0) + " RPM" : "-- RPM");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_CPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "cpu_freq")
                {
                    string v = HasSensorBinding(cfg, "cpu_freq")
                        ? BoundText(cfg, "cpu_freq", s, "MHz", 0, true, "-- MHz")
                        : (s != null && !double.IsNaN(s.CpuClock) && s.CpuClock > 0 ? F(s.CpuClock, 0) + " MHz" : "-- MHz");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_CPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "cpu_volt")
                {
                    string v;
                    if (HasSensorBinding(cfg, "cpu_volt")) v = BoundText(cfg, "cpu_volt", s, "V", 2, true, "-- V");
                    else
                    {
                        double cv = s != null ? s.CpuVoltage : double.NaN;
                        v = double.IsNaN(cv) || cv <= 0 ? "-- V" : F(cv, 2) + " V";
                    }
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_CPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "cores")
                {
                    bool coreClock = cfg.ShowCoreClock, coreLoad = cfg.ShowCoreLoad, coreTemp = cfg.ShowCoreTemp && s != null;
                    if (s == null || s.CoreCount <= 0 || !(coreClock || coreLoad || coreTemp)) continue;
                    int n = Math.Min(s.CoreCount, Snapshot.MaxCores);
                    bool anyTemp = coreTemp;
                    if (anyTemp)
                    {
                        anyTemp = false;
                        for (int k = 0; k < n; k++) if (!double.IsNaN(s.CoreTemp[k]) && s.CoreTemp[k] > 0) { anyTemp = true; break; }
                    }
                    string prefix = "CPU";
                    if (cfg.RowAliases != null)
                    {
                        string ca;
                        if (cfg.RowAliases.TryGetValue("cores", out ca) && !string.IsNullOrEmpty(ca)) prefix = ca.Trim();
                    }
                    for (int k = 0; k < n; k++)
                    {
                        ln = new OsdRowLine();
                        ln.Label = prefix + (k + 1).ToString(CultureInfo.InvariantCulture);
                        ln.Color = C_CPU;
                        string vals = "";
                        if (coreClock)
                        {
                            string clk = (!double.IsNaN(s.CoreClock[k]) && s.CoreClock[k] > 0)
                                ? (F(s.CoreClock[k], 0).PadLeft(5) + "MHz") : ("--".PadLeft(5) + "MHz");
                            vals += " " + clk;
                        }
                        if (coreLoad)
                        {
                            string load = (!double.IsNaN(s.CoreLoad[k])) ? (F(s.CoreLoad[k], 0).PadLeft(3) + "%") : " --%";
                            vals += (vals.Length > 0 ? "  " : " ") + load;
                        }
                        if (anyTemp)
                        {
                            string t = (!double.IsNaN(s.CoreTemp[k]) && s.CoreTemp[k] > 0) ? F(s.CoreTemp[k], 0) : "--";
                            vals += (vals.Length > 0 ? "  " : " ") + t.PadLeft(2) + "\u00B0C";
                        }
                        ln.Value = vals;
                        lines.Add(ln);
                    }
                }
                else if (id == "gpu" && s != null)
                {
                    List<string> parts = new List<string>();
                    if (!sepGpuTemp) parts.Add(F(s.GpuTemp, 0).PadLeft(3) + "\u00B0C");
                    if (cfg.ShowGpuHot && !sepGpuHot && !double.IsNaN(s.GpuHot) && s.GpuHot > 0) parts.Add("HS " + F(s.GpuHot, 0).PadLeft(2));
                    if (!sepGpuLoad) parts.Add(F(s.GpuLoad, 0).PadLeft(3) + "%");
                    if (!sepGpuFreq) parts.Add(F(s.GpuClock > 0 ? s.GpuClock / 1000.0 : double.NaN, 2).PadLeft(5) + "GHz");
                    if (cfg.ShowGpuVram && !sepGpuVram && !double.IsNaN(s.GpuVramUsedMb))
                    {
                        if (!double.IsNaN(s.GpuVramTotalMb) && s.GpuVramTotalMb > 0)
                            parts.Add(F(s.GpuVramUsedMb / 1024.0, 1) + "/" + F(s.GpuVramTotalMb / 1024.0, 1) + "GB");
                        else parts.Add(F(s.GpuVramUsedMb / 1024.0, 1) + "GB");
                    }
                    if (!sepGpuPower) parts.Add(F(s.GpuPower, 0).PadLeft(3) + "W");
                    if (cfg.ShowGpuFan && !sepGpuFan && !double.IsNaN(s.GpuFan) && s.GpuFan > 0) parts.Add(F(s.GpuFan, 0).PadLeft(4) + "RPM");
                    if (parts.Count == 0) continue; // every GPU metric already has its own standalone row
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_GPU; ln.Value = " " + string.Join("  ", parts.ToArray()); lines.Add(ln);
                }
                else if (id == "gpu_extra" && s != null)
                {
                    string ex = "";
                    if (!sepGpuMemFreq && !double.IsNaN(s.GpuMemClock) && s.GpuMemClock > 0) ex += F(s.GpuMemClock, 0) + "MHz";
                    if (!sepGpuMemTemp && !double.IsNaN(s.GpuMemTemp) && s.GpuMemTemp > 0 && s.GpuMemTemp < 150)
                        ex += (ex.Length > 0 ? "  " : "") + "TMEM " + F(s.GpuMemTemp, 0) + "\u00B0C";
                    if (!double.IsNaN(s.GpuFanPct) && s.GpuFanPct >= 0)
                        ex += (ex.Length > 0 ? "  " : "") + "FAN " + F(s.GpuFanPct, 0) + "%";
                    if (ex.Length > 0) { ln = new OsdRowLine(); ln.Label = label; ln.Color = C_GPU; ln.Value = " " + ex; lines.Add(ln); }
                }
                else if (id == "gpu_temp")
                {
                    string v = HasSensorBinding(cfg, "gpu_temp")
                        ? BoundText(cfg, "gpu_temp", s, "\u00B0C", 0, false, "--\u00B0C")
                        : ((s != null && !double.IsNaN(s.GpuTemp)) ? F(s.GpuTemp, 0) + "\u00B0C" : "--\u00B0C");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_GPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "gpu_hot")
                {
                    string v = HasSensorBinding(cfg, "gpu_hot")
                        ? BoundText(cfg, "gpu_hot", s, "\u00B0C", 0, false, "--\u00B0C")
                        : ((s != null && !double.IsNaN(s.GpuHot) && s.GpuHot > 0) ? F(s.GpuHot, 0) + "\u00B0C" : "--\u00B0C");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_GPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "gpu_load")
                {
                    if (HasSensorBinding(cfg, "gpu_load"))
                    {
                        ln = new OsdRowLine(); ln.Label = label; ln.Color = C_GPU;
                        ln.Value = " " + BoundText(cfg, "gpu_load", s, "%", 0, false, "--%"); lines.Add(ln);
                    }
                    else
                    {
                        double use = double.NaN;
                        if (s != null) use = !double.IsNaN(s.GpuD3DLoad) ? s.GpuD3DLoad : s.GpuLoad;
                        ln = new OsdRowLine(); ln.Label = label; ln.Color = C_GPU; ln.Value = " " + PadNum(use, 4, 0, "%"); lines.Add(ln);
                    }
                }
                else if (id == "gpu_freq")
                {
                    string v = HasSensorBinding(cfg, "gpu_freq")
                        ? BoundText(cfg, "gpu_freq", s, "MHz", 0, true, "-- MHz")
                        : (s != null && !double.IsNaN(s.GpuClock) && s.GpuClock > 0 ? F(s.GpuClock, 0) + " MHz" : "-- MHz");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_GPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "gpu_power")
                {
                    string v = HasSensorBinding(cfg, "gpu_power")
                        ? BoundText(cfg, "gpu_power", s, "W", 0, true, "-- W")
                        : (s != null && !double.IsNaN(s.GpuPower) ? F(s.GpuPower, 0) + " W" : "-- W");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_GPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "gpu_fan")
                {
                    string v = HasSensorBinding(cfg, "gpu_fan")
                        ? BoundText(cfg, "gpu_fan", s, "RPM", 0, true, "-- RPM")
                        : (s != null && !double.IsNaN(s.GpuFan) && s.GpuFan > 0 ? F(s.GpuFan, 0) + " RPM" : "-- RPM");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_GPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "gpu_vram_pct")
                {
                    string v;
                    if (HasSensorBinding(cfg, "gpu_vram_pct")) v = BoundText(cfg, "gpu_vram_pct", s, "%", 0, false, "--%");
                    else
                    {
                        double vp = double.NaN;
                        if (s != null)
                        {
                            vp = !double.IsNaN(s.GpuVramPct) ? s.GpuVramPct : s.GpuRamPct;
                            if (double.IsNaN(vp) && !double.IsNaN(s.GpuVramUsedMb) && !double.IsNaN(s.GpuVramTotalMb) && s.GpuVramTotalMb > 0)
                                vp = 100.0 * s.GpuVramUsedMb / s.GpuVramTotalMb;
                        }
                        v = PadNum(vp, 4, 0, "%");
                    }
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_GPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "gpu_vram")
                {
                    string v;
                    if (HasSensorBinding(cfg, "gpu_vram")) v = BoundText(cfg, "gpu_vram", s, "", -1, true, "-- GB");
                    else
                    {
                        v = "-- GB";
                        if (s != null && !double.IsNaN(s.GpuVramUsedMb))
                        {
                            if (!double.IsNaN(s.GpuVramTotalMb) && s.GpuVramTotalMb > 0)
                                v = F(s.GpuVramUsedMb / 1024.0, 1) + "/" + F(s.GpuVramTotalMb / 1024.0, 1) + " GB";
                            else v = F(s.GpuVramUsedMb / 1024.0, 1) + " GB";
                        }
                    }
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_GPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "gpu_mem_temp")
                {
                    string v = HasSensorBinding(cfg, "gpu_mem_temp")
                        ? BoundText(cfg, "gpu_mem_temp", s, "\u00B0C", 0, false, "--\u00B0C")
                        : ((s != null && !double.IsNaN(s.GpuMemTemp) && s.GpuMemTemp > 0 && s.GpuMemTemp < 150) ? F(s.GpuMemTemp, 0) + "\u00B0C" : "--\u00B0C");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_GPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "gpu_mem_freq")
                {
                    string v = HasSensorBinding(cfg, "gpu_mem_freq")
                        ? BoundText(cfg, "gpu_mem_freq", s, "MHz", 0, true, "-- MHz")
                        : (s != null && !double.IsNaN(s.GpuMemClock) && s.GpuMemClock > 0 ? F(s.GpuMemClock, 0) + " MHz" : "-- MHz");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_GPU; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "ram" && s != null && s.RamTotalMb > 0)
                {
                    string vals = " " + F(s.RamUsedMb / 1024.0, 1) + "/" + F(s.RamTotalMb / 1024.0, 1) + "GB";
                    if (!sepRamPct && !double.IsNaN(s.RamPct)) vals += "  " + F(s.RamPct, 0).PadLeft(3) + "%";
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_RAM; ln.Value = vals; lines.Add(ln);
                }
                else if (id == "ram_pct")
                {
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_RAM; ln.Value = " " + PadNum(s != null ? s.RamPct : double.NaN, 4, 0, "%"); lines.Add(ln);
                }
                else if (id == "ram_temp")
                {
                    string v = HasSensorBinding(cfg, "ram_temp")
                        ? BoundText(cfg, "ram_temp", s, "\u00B0C", 0, false, "--\u00B0C")
                        : ((s != null && !double.IsNaN(s.RamTemp) && s.RamTemp > 0) ? F(s.RamTemp, 0) + "\u00B0C" : "--\u00B0C");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_RAM; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "proc" && lv != null)
                {
                    string v = (!double.IsNaN(lv.ProcMemMb) && lv.ProcMemMb > 0) ? F(lv.ProcMemMb / 1024.0, 1) + " GB" : "-- GB";
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = C_RAM; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "disk_temp")
                {
                    string v = HasSensorBinding(cfg, "disk_temp")
                        ? BoundText(cfg, "disk_temp", s, "\u00B0C", 0, false, "--\u00B0C")
                        : ((s != null && !double.IsNaN(s.DiskTemp) && s.DiskTemp > 0) ? F(s.DiskTemp, 0) + "\u00B0C" : "--\u00B0C");
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = "5FD0FF"; ln.Value = " " + v; lines.Add(ln);
                }
                else if (id == "disk_read")
                {
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = "5FD0FF"; ln.Value = " " + RateText(s != null ? s.DiskReadKBps : double.NaN); lines.Add(ln);
                }
                else if (id == "disk_write")
                {
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = "5FD0FF"; ln.Value = " " + RateText(s != null ? s.DiskWriteKBps : double.NaN); lines.Add(ln);
                }
                else if (id == "disk_busy")
                {
                    ln = new OsdRowLine(); ln.Label = label; ln.Color = "5FD0FF"; ln.Value = " " + PadNum(s != null ? s.DiskBusy : double.NaN, 4, 0, "%"); lines.Add(ln);
                }
                else if (id == "extras" && s != null && s.Extras != null)
                {
                    for (int i = 0; i < s.Extras.Count; i++)
                    {
                        string e = AsciiSafe(s.Extras[i]);
                        ln = new OsdRowLine();
                        ln.IsRaw = true;
                        string rawCol = AlphaColor(EffectiveValueColor(cfg, "5FD0FF"), cfg.OsdOpacityPct);
                        ln.Color = rawCol;
                        ln.Raw = "<C0=" + rawCol + "><C0><S=" + pct.ToString(CultureInfo.InvariantCulture) + ">" + e + "<C><S>";
                        ln.Value = e;
                        lines.Add(ln);
                    }
                }
                else if (id == "graph")
                {
                    int gh = Math.Max(1, Math.Min(8, cfg.GraphHeightChars));
                    int gw = Math.Max(8, Math.Min(120, cfg.GraphWidthChars));
                    string[] glines = GraphLines(rolling, gw, gh, cfg.GraphMaxMs);
                    string ftTxt = (lv != null && !double.IsNaN(lv.AvgFtMs) && lv.AvgFtMs > 0) ? F(lv.AvgFtMs, 1) + "ms" : "--ms";
                    for (int gi = 0; gi < glines.Length; gi++)
                    {
                        OsdRowLine g = new OsdRowLine();
                        g.Label = gi == 0 ? label : "";
                        g.Color = C_FPS;
                        if (blankGraph)
                            g.Value = " " + new string(' ', gw) + (gi == 0 ? ("  " + ftTxt) : "");
                        else
                            g.Value = " " + glines[gi] + (gi == 0 ? ("  " + ftTxt) : "");
                        lines.Add(g);
                    }
                }
                }
                finally { TagRows(lines, rowStart, id); }
            }

            if (lines.Count == 0)
            {
                OsdRowLine ln = new OsdRowLine();
                ln.Label = "FPS"; ln.Color = C_FPS;
                ln.Value = lv != null ? (" " + F(lv.InstantFps, 0) + " FPS") : " ready";
                lines.Add(ln);
            }

            int labelW = 7;
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].IsRaw) continue;
                string al = AsciiSafe(lines[i].Label);
                if (al.Length > labelW) labelW = al.Length;
            }
            if (labelW > 16) labelW = 16;
            // Fit the FT graph block to the widest regular OSD row so its right edge lines up with the text above.
            int graphColsUsed = Math.Max(8, Math.Min(120, cfg.GraphWidthChars));
            int maxOtherLen = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].IsRaw || lines[i].RowId == "graph") continue;
                int ll = labelW + (lines[i].Value ?? "").Length;
                if (ll > maxOtherLen) maxOtherLen = ll;
            }
            string ftTxtUsed = (lv != null && !double.IsNaN(lv.AvgFtMs) && lv.AvgFtMs > 0) ? F(lv.AvgFtMs, 1) + "ms" : "--ms";
            bool hasGraphRows = false;
            for (int i = 0; i < lines.Count; i++) if (lines[i].RowId == "graph") { hasGraphRows = true; break; }
            if (hasGraphRows)
            {
                int tailCols = blankGraph ? 0 : (2 + ftTxtUsed.Length);
                if (maxOtherLen > 0)
                {
                    int fitCols = maxOtherLen - (labelW + 1) - tailCols;
                    if (fitCols < graphColsUsed) graphColsUsed = fitCols;
                }
                if (graphColsUsed < 8) graphColsUsed = 8;
                int ghUsed = Math.Max(1, Math.Min(8, cfg.GraphHeightChars));
                string[] gnew = blankGraph ? null : GraphLines(rolling, graphColsUsed, ghUsed, cfg.GraphMaxMs);
                int giUsed = 0;
                for (int i = 0; i < lines.Count; i++)
                {
                    if (lines[i].RowId != "graph") continue;
                    if (gnew != null && giUsed < gnew.Length)
                        lines[i].Value = " " + gnew[giUsed] + (giUsed == 0 ? ("  " + ftTxtUsed) : "");
                    else if (blankGraph)
                        lines[i].Value = " " + new string(' ', graphColsUsed);
                    else
                        lines[i].Value = " " + new string(' ', graphColsUsed) + (giUsed == 0 ? ("  " + ftTxtUsed) : "");
                    giUsed++;
                }
            }
            if (graphLayoutOut != null)
            {
                graphLayoutOut.Found = false; graphLayoutOut.RowIndex = -1; graphLayoutOut.StartCol = labelW + 1;
                graphLayoutOut.Rows = 0; graphLayoutOut.WidthCols = graphColsUsed;
                for (int li = 0; li < lines.Count; li++)
                {
                    if (lines[li].RowId == "graph")
                    {
                        if (!graphLayoutOut.Found) { graphLayoutOut.Found = true; graphLayoutOut.RowIndex = li; }
                        graphLayoutOut.Rows++;
                    }
                }
            }

            string labelHex = AlphaColor("5FD0FF", cfg.OsdOpacityPct);
            List<string> markup = new List<string>();
            for (int i = 0; i < lines.Count; i++)
            {
                OsdRowLine ln = lines[i];
                if (ln.IsRaw)
                {
                    markup.Add(ln.Raw);
                    plain.Add(ln.Value);
                    if (previewOut != null) { OsdPreviewLine pl = new OsdPreviewLine(); pl.Value = ln.Value ?? ""; pl.ColorHex = ln.Color ?? "5FD0FF"; pl.LabelColorHex = pl.ColorHex; pl.IsRaw = true; pl.RowId = ln.RowId ?? ""; previewOut.Add(pl); }
                    continue;
                }
                string al = AsciiSafe(ln.Label);
                if (al.Length > labelW) al = al.Substring(0, labelW);
                string padded = al.PadRight(labelW);
                string valHex = AlphaColor(EffectiveValueColor(cfg, ln.Color), cfg.OsdOpacityPct);
                markup.Add(RowEx(pct, padded, labelHex, valHex, ln.Value));
                plain.Add(padded + ln.Value);
                if (previewOut != null)
                {
                    OsdPreviewLine pl = new OsdPreviewLine();
                    pl.Label = padded; pl.Value = ln.Value ?? ""; pl.ColorHex = valHex; pl.LabelColorHex = labelHex; pl.IsRaw = false;
                    pl.RowId = ln.RowId ?? "";
                    if (ln.MemberIds != null && ln.MemberIds.Count > 0) pl.MemberIds = new List<string>(ln.MemberIds);
                    previewOut.Add(pl);
                }
            }

            StringBuilder sb = new StringBuilder();
            sb.Append(AnchorPrefix(cfg));
            for (int i = 0; i < markup.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(markup[i]);
            }
            return sb.ToString();
        }

        public static string ComposeRows(Config cfg, Snapshot s, LiveView lv, RollingWindow rolling, List<string> plainOut = null)
        {
            List<string> markup = new List<string>();
            List<string> plain = plainOut != null ? plainOut : new List<string>();
            plain.Clear();
            const string C_FPS = "9CF06E", C_CPU = "FFC24D", C_GPU = "FF7B7B", C_RAM = "C0A8FF";
            int pct = cfg.OsdScalePct;
            if (pct < 100) pct = 300;
            if (pct > 500) pct = 500;

            if (cfg.ShowFps && lv != null)
            {
                string vals = " " + F(lv.InstantFps, 0) + " FPS  AVG " + F(lv.AvgFps, 0) + "  1%L " + F(lv.Low1Fps, 0)
                    + "  0.1%L " + F(lv.Low01Fps, 0) + "  FT " + F(lv.AvgFtMs, 1) + "ms";
                string label = "FPS".PadRight(7);
                markup.Add(Row(pct, label, C_FPS, vals));
                plain.Add(label + vals);
            }
            if (cfg.ShowCpu && s != null)
            {
                string tempTxt = s.CpuTempValid ? F(s.CpuTemp, 0) : "--";
                string pwrTxt = (!double.IsNaN(s.CpuPower) && s.CpuPower > 0.3) ? (F(s.CpuPower, 1).PadLeft(5) + "W") : ("   --W");
                string vals = " " + tempTxt.PadLeft(3) + "\u00B0C  " + F(s.CpuLoad, 0).PadLeft(3) + "%  "
                    + F(s.CpuClock > 0 ? s.CpuClock / 1000.0 : double.NaN, 2).PadLeft(5) + "GHz  "
                    + pwrTxt;
                if (!double.IsNaN(s.CpuVoltage) && s.CpuVoltage > 0) vals += "  " + F(s.CpuVoltage, 2) + "V";
                string label = "CPU".PadRight(7);
                markup.Add(Row(pct, label, C_CPU, vals));
                plain.Add(label + vals);
            }
            if (cfg.ShowCores && s != null && s.CoreCount > 0 && s.CoreClockSource.Length > 0)
            {
                int n = Math.Min(s.CoreCount, Snapshot.MaxCores);
                bool anyTemp = cfg.ShowCoreTemp;
                if (anyTemp)
                {
                    anyTemp = false;
                    for (int k = 0; k < n; k++) if (!double.IsNaN(s.CoreTemp[k]) && s.CoreTemp[k] > 0) { anyTemp = true; break; }
                }
                for (int k = 0; k < n; k++)
                {
                    string label = ("CPU" + (k + 1).ToString(CultureInfo.InvariantCulture)).PadRight(7);
                    string clk = (!double.IsNaN(s.CoreClock[k]) && s.CoreClock[k] > 0)
                        ? (F(s.CoreClock[k], 0).PadLeft(5) + "MHz") : ("--".PadLeft(5) + "MHz");
                    string load = (!double.IsNaN(s.CoreLoad[k])) ? (F(s.CoreLoad[k], 0).PadLeft(3) + "%") : " --%";
                    string vals = " " + clk + "  " + load;
                    if (anyTemp)
                    {
                        string t = (!double.IsNaN(s.CoreTemp[k]) && s.CoreTemp[k] > 0) ? F(s.CoreTemp[k], 0) : "--";
                        vals += "  " + t.PadLeft(2) + "\u00B0C";
                    }
                    markup.Add(Row(pct, label, C_CPU, vals));
                    plain.Add(label + vals);
                }
            }
            if (cfg.ShowGpu && s != null)
            {
                string vals = " " + F(s.GpuTemp, 0).PadLeft(3) + "\u00B0C";
                if (!double.IsNaN(s.GpuHot) && s.GpuHot > 0) vals += "  HS " + F(s.GpuHot, 0).PadLeft(2);
                vals += "  " + F(s.GpuLoad, 0).PadLeft(3) + "%  "
                    + F(s.GpuClock > 0 ? s.GpuClock / 1000.0 : double.NaN, 2).PadLeft(5) + "GHz";
                if (!double.IsNaN(s.GpuVramUsedMb))
                {
                    if (!double.IsNaN(s.GpuVramTotalMb) && s.GpuVramTotalMb > 0)
                        vals += "  " + F(s.GpuVramUsedMb / 1024.0, 1) + "/" + F(s.GpuVramTotalMb / 1024.0, 1) + "GB";
                    else vals += "  " + F(s.GpuVramUsedMb / 1024.0, 1) + "GB";
                }
                vals += "  " + F(s.GpuPower, 0).PadLeft(3) + "W";
                if (!double.IsNaN(s.GpuFan) && s.GpuFan > 0) vals += "  " + F(s.GpuFan, 0).PadLeft(4) + "RPM";
                string label = "GPU".PadRight(7);
                markup.Add(Row(pct, label, C_GPU, vals));
                plain.Add(label + vals);
                if (cfg.ShowGpuExtra)
                {
                    string ex = "";
                    if (!double.IsNaN(s.GpuMemClock) && s.GpuMemClock > 0) ex += F(s.GpuMemClock, 0) + "MHz";
                    if (!double.IsNaN(s.GpuMemTemp) && s.GpuMemTemp > 0 && s.GpuMemTemp < 150)
                        ex += (ex.Length > 0 ? "  " : "") + "TMEM " + F(s.GpuMemTemp, 0) + "\u00B0C";
                    if (!double.IsNaN(s.GpuFanPct) && s.GpuFanPct >= 0)
                        ex += (ex.Length > 0 ? "  " : "") + "FAN " + F(s.GpuFanPct, 0) + "%";
                    if (ex.Length > 0)
                    {
                        string label2 = "VRAM".PadRight(7);
                        markup.Add(Row(pct, label2, C_GPU, " " + ex));
                        plain.Add(label2 + " " + ex);
                    }
                }
            }
            if (cfg.ShowRam && s != null && s.RamTotalMb > 0)
            {
                string vals = " " + F(s.RamUsedMb / 1024.0, 1) + "/" + F(s.RamTotalMb / 1024.0, 1) + "GB";
                if (!double.IsNaN(s.RamPct)) vals += "  " + F(s.RamPct, 0).PadLeft(3) + "%";
                string label = "RAM".PadRight(7);
                markup.Add(Row(pct, label, C_RAM, vals));
                plain.Add(label + vals);
            }
            if (s != null && s.Extras != null)
            {
                for (int i = 0; i < s.Extras.Count; i++)
                {
                    string e = AsciiSafe(s.Extras[i]);
                    markup.Add("<C0=5FD0FF><C0><S=" + pct.ToString(CultureInfo.InvariantCulture) + ">" + e + "<C><S>");
                    plain.Add(e);
                }
            }
            if (cfg.ShowGraph)
            {
                string spark = Sparkline(rolling, cfg.GraphWidthChars, cfg.GraphMaxMs);
                string vals = " " + spark + "  " + ((lv != null && lv.AvgFtMs > 0) ? F(lv.AvgFtMs, 1) + "ms" : "--ms");
                string label = "FT".PadRight(7);
                markup.Add(Row(pct, label, C_FPS, vals));
                plain.Add(label + vals);
            }
            if (markup.Count == 0)
            {
                string vals = lv != null ? (" " + F(lv.InstantFps, 0) + " FPS") : " ready";
                string label = "FPS".PadRight(7);
                markup.Add(Row(pct, label, C_FPS, vals));
                plain.Add(label + vals);
            }

            // RTSS sticky layer: anchors the whole OSD block to a screen corner regardless of
            // game resolution / window mode / RTSS profile anchor. Verified against RTSS 7.3.7 (SM v2.21):
            // "<P0><L0>" = top-left, "<P2><L1>" = top-right, "<P6><L2>" = bottom-left, "<P8><L3>" = bottom-right.
            string anchor = (cfg.Anchor ?? "TR").ToUpperInvariant();
            string prefix;
            if (anchor == "TL") prefix = "<P0><L0>";
            else if (anchor == "BL") prefix = "<P6><L2>";
            else if (anchor == "BR") prefix = "<P8><L3>";
            else if (anchor == "CUSTOM")
            {
                // RTSS <P=x,y> is an offset from RTSS Global profile OSD anchor: screen = P + (PositionX, PositionY+1).
                int ox, oy;
                RtssProfile.GetOsdOffset(out ox, out oy);
                int px = Math.Max(0, cfg.PosX - ox);
                int py = Math.Max(0, cfg.PosY - oy);
                prefix = "<P=" + px.ToString(CultureInfo.InvariantCulture) + "," + py.ToString(CultureInfo.InvariantCulture) + ">";
            }
            else prefix = "<P2><L1>";

            StringBuilder sb = new StringBuilder();
            sb.Append(prefix);
            for (int i = 0; i < markup.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(markup[i]);
            }
            return sb.ToString();
        }
    }

    // =====================================================================
    // Core application context: tray + monitor + actions
    // =====================================================================
    public class PerfHudCore : ApplicationContext
    {
        public readonly string ExeDir;
        public readonly string ConfigPath;
        public Config Cfg;
        readonly RtssSm rtss = new RtssSm();
        readonly SensorHub hub = new SensorHub();
        MessageWindow msgWnd;
        NotifyIcon tray;
        PanelForm panel;
        Thread monThread;
        volatile bool running;
        readonly object logLock = new object();
        volatile bool logMuted;
        readonly object stateLock = new object();

        // published state for UI
        public volatile AppEntryInfo Target;
        public volatile LiveView Live = new LiveView();
        public volatile string LastShot = "";
        public volatile string LastReport = "";
        public volatile string LastReportHtml = "";
        public volatile string HotkeyStatus = "";
        public volatile string RtssStatus = "未连接";
        public volatile string GameName = "";
        public volatile string[] LastPlainLines = new string[0];
        public Snapshot CurrentSnapshot { get { return hub.Current; } }
        public int TargetResX, TargetResY;
        public string SourceStatus { get { return hub.StatusLine; } }

        // monitor-owned state
        volatile GameSession cur;
        long lastSampleTick;
        int lastSampleFrames;
        double lastSampleSumUs;
        int sampleRebaseRequested;                 // v3.01: 重新开启采样时立即重置基线，避免把关闭期间的空档算进首个采样
        readonly object chartCfgLock = new object(); // v3.01: 采样开关跨 UI/监控线程安全读写
        long lastCleanupTick;
        public int ReportRevision;
        readonly object reportStoreLock = new object();
        List<SessionReport> reportCache;
        DateTime reportCacheStamp;
        int reportCacheCount;
        // v2.72: per-file parse cache so saving one report only parses that file, not the whole library
        sealed class ReportFileCacheEntry { public long Length; public DateTime WriteUtc; public SessionReport Report; }
        Dictionary<string, ReportFileCacheEntry> reportFileCache = new Dictionary<string, ReportFileCacheEntry>(StringComparer.OrdinalIgnoreCase);
        readonly RollingWindow rolling = new RollingWindow();
        int ringPos = -1;
        volatile bool osdShown;
        volatile bool resetRequested;
        volatile bool dragging;
        volatile int osdPlainLines = 22, osdPlainMaxChars = 68;
        readonly List<string> osdPlainTmp = new List<string>(24);
        DragOverlayEx dragOverlay;
        int releasingMemory;
        long lastIdleTrimTick;
        int idleTrimBusy;   // v3.16: 无游戏空闲时定期压缩本进程托管堆并归还工作集，防止长时间挂后台内存缓慢上涨
        readonly object graphStateLock = new object();
        GraphOverlayState graphState = new GraphOverlayState();
        readonly OsdGraphLayout osdGraphLayout = new OsdGraphLayout();
        readonly int[] graphOverlayBuf = new int[1024];
        System.Windows.Forms.Timer graphOverlayTimer;
        SmoothGraphOverlay graphOverlay;
        System.Windows.Forms.Timer desktopOverlayTimer;
        DesktopOsdOverlay desktopOverlay;
        bool anchorChecked;
        readonly Dictionary<int, int> lastFrames = new Dictionary<int, int>();
        readonly Dictionary<int, long> lastFrameTick = new Dictionary<int, long>();
        readonly Dictionary<int, long> aliveTick = new Dictionary<int, long>();
        readonly Dictionary<int, bool> aliveVal = new Dictionary<int, bool>();
        readonly List<int> tmpFts = new List<int>(1100);
        long[] instTick = new long[16];
        long[] instFrames = new long[16];
        int instPos, instCount;
        long procMemBits = BitConverter.DoubleToInt64Bits(double.NaN);
        int procMemBusy;
        // v2.21: GPU 3D-engine gate — RTSS also sees video players / browsers / cloud-drive playback
        readonly GpuEngineProbe gpuEng = new GpuEngineProbe();
        readonly Dictionary<int, double> gpu3dEma = new Dictionary<int, double>();
        readonly HashSet<int> gpu3dSkipLogged = new HashSet<int>();
        bool gpuEngUnavailableLogged;
        long lastGpuEngSample, gpuEngLastOkTick;
        List<int> gpu3dKeysScratch;
        const double Game3dThresholdPct = 4.0;   // per-process 3D engine load (%) that counts as "this is a game"

        public PerfHudCore(string exeDir)
        {
            ExeDir = exeDir;
            ConfigPath = Path.Combine(exeDir, "config.json");
            Cfg = Config.Load(ConfigPath);
            Theme.ApplyStyle(Cfg.UiStyle);
            Directory.CreateDirectory(Resolve(Cfg.ScreenshotDir));
            try { Directory.CreateDirectory(ResolveShotSettings().Dir); } catch { }
            Directory.CreateDirectory(Resolve(Cfg.ReportDir));
            Log("==== PerfHUD start, dir=" + exeDir + " ====");

            hub.SetExtraKeys(Cfg.ExtraSensors);
            hub.PreciseHw = Cfg.PreciseReadings;
            hub.HwPollMs = Cfg.HwPollMs;
            appliedHwPollMs = Cfg.HwPollMs;
            if (Cfg.PreciseReadings)
            {
                // v3.14: 即使 HWiNFO 已在运行（上次残留），也先把所选读取频率同步进 INI；有变化才重启使其生效
                string hwExe = ResolveHwinfoExe();
                bool iniChanged = !string.IsNullOrEmpty(hwExe) && File.Exists(hwExe) && EnsureHwinfoQuietIni(hwExe, Cfg.HwPollMs);
                if (IsHwinfoRunning())
                {
                    if (iniChanged)
                    {
                        StopHwinfoCore(false);
                        System.Threading.Thread.Sleep(300);
                        StartHwinfoCore(true);
                    }
                }
                else StartHwinfoCore(true);
            }
            else if (IsHwinfoRunning()) StopHwinfoCore(true);
            hub.Start();

            msgWnd = new MessageWindow();
            msgWnd.HotkeyPressed += OnHotkey;
            msgWnd.ControlMessage += OnControl;
            RegisterHotkeys();

            BuildTray();
            StartMonitor();
            graphOverlayTimer = new System.Windows.Forms.Timer();
            graphOverlayTimer.Interval = 500; // v2.60: 隐藏时降到 2Hz，仅在曲线覆盖层可见时切到 20Hz（50ms）
            graphOverlayTimer.Tick += OnGraphOverlayTick;
            graphOverlayTimer.Start();
            desktopOverlayTimer = new System.Windows.Forms.Timer();
            desktopOverlayTimer.Interval = 500; // v2.32: 4Hz -> 2Hz, lower idle CPU / repaint jitter
            desktopOverlayTimer.Tick += OnDesktopOverlayTick;
            desktopOverlayTimer.Start();
            try { RunReportCleanup("startup"); } catch { }
        }

        void OnDesktopOverlayTick(object sender, EventArgs e)
        {
            int fgPid;
            GameSession curSnap = cur;
            bool gameForeground = curSnap != null && GraphOverlayNative.TryGetForegroundPid(out fgPid) && fgPid == curSnap.Pid;
            bool show = Cfg.OsdEnabled && Cfg.DesktopOsd && !dragging && !gameForeground
                && (dragOverlay == null || dragOverlay.IsDisposed);
            if (show)
            {
                try
                {
                    foreach (Form f in Application.OpenForms)
                        if (f is OsdPreviewForm && f.Visible) { show = false; break; }
                }
                catch { }
            }
            if (show && DesktopOverlayNative.IsForegroundFullscreen()) show = false;
            if (!show)
            {
                if (desktopOverlay != null && !desktopOverlay.IsDisposed)
                {
                    try { desktopOverlay.HideOverlay(); } catch { }
                }
                return;
            }
            try
            {
                Config c = Cfg;
                RowCatalog.Normalize(c);
                Snapshot snap = hub.Current;
                LiveView lv = (cur != null && Live != null && Live.Frames > 0) ? Live : null;
                RollingWindow rw = new RollingWindow();
                float[] tmp = new float[1024];
                int n = CopyRecentFrameSamples(tmp, tmp.Length);
                for (int i = 0; i < n; i++)
                {
                    int us = (int)Math.Round(tmp[i] * 1000f);
                    if (us > 100) rw.Add(us);
                }
                List<OsdPreviewLine> lines = new List<OsdPreviewLine>();
                List<string> plain = new List<string>();
                OsdGraphLayout gl = new OsdGraphLayout();
                bool smooth = c.SmoothGraph && c.ShowGraph;
                try { OsdComposer.ComposeRowsNew(c, snap, lv, rw, plain, lines, gl, smooth); } catch { return; }
                if (lines.Count == 0) return;
                float[] samples = new float[n];
                Array.Copy(tmp, samples, n);
                if (desktopOverlay == null || desktopOverlay.IsDisposed) desktopOverlay = new DesktopOsdOverlay();
                float op = Math.Max(0.08f, Math.Min(1f, c.OsdOpacityPct / 100f));
                desktopOverlay.Render(lines, samples, n, Math.Max(5f, c.GraphMaxMs),
                    gl.Found ? gl.RowIndex : -1, gl.Rows, gl.WidthCols, c.OsdScalePct, c.Anchor, c.PosX, c.PosY, op, smooth, c.OsdMonitor);
            }
            catch { }
        }

        void OnGraphOverlayTick(object sender, EventArgs e)
        {
            bool vis; Rectangle rect; float[] samples; int count; float maxMs; Color col; float op;
            lock (graphStateLock)
            {
                vis = graphState.Visible; rect = graphState.Rect; samples = graphState.SamplesMs; count = graphState.Count;
                maxMs = graphState.MaxMs; col = graphState.LineColor; op = graphState.Opacity;
            }
            if (!vis || samples == null || count < 2)
            {
                if (graphOverlayTimer != null && graphOverlayTimer.Interval != 500) graphOverlayTimer.Interval = 500;
                if (graphOverlay != null && !graphOverlay.IsDisposed)
                {
                    try { graphOverlay.HideOverlay(); } catch { }
                }
                return;
            }
            if (graphOverlayTimer != null && graphOverlayTimer.Interval != 50) graphOverlayTimer.Interval = 50;
            try
            {
                if (graphOverlay == null || graphOverlay.IsDisposed) graphOverlay = new SmoothGraphOverlay();
                graphOverlay.Render(rect, samples, count, maxMs, col, op);
            }
            catch { }
        }

        static Color ParseRgbHex(string hex, Color fallback)
        {
            try
            {
                if (string.IsNullOrEmpty(hex)) return fallback;
                string h = hex.Trim().TrimStart('#');
                if (h.Length >= 8) h = h.Substring(h.Length - 6, 6);
                if (h.Length != 6) return fallback;
                return Color.FromArgb(255,
                    Convert.ToInt32(h.Substring(0, 2), 16),
                    Convert.ToInt32(h.Substring(2, 2), 16),
                    Convert.ToInt32(h.Substring(4, 2), 16));
            }
            catch { return fallback; }
        }

        void UpdateGraphOverlay(AppEntryInfo target, int fgPid)
        {
            bool vis = Cfg.OsdEnabled && osdShown && Cfg.ShowGraph && Cfg.SmoothGraph && !dragging
                && cur != null && target != null && fgPid == cur.Pid
                && osdGraphLayout.Found && osdGraphLayout.Rows > 0
                && target.ResolutionX > 0 && target.ResolutionY > 0;
            Rectangle outRect = Rectangle.Empty;
            float[] arr = null; int n = 0; float maxMs = Math.Max(5f, Cfg.GraphMaxMs);
            Color col = Theme.G(200);
            float op = Math.Max(0.08f, Math.Min(1f, Cfg.OsdOpacityPct / 100f));
            if (vis)
            {
                Rectangle cl;
                if (!GraphOverlayNative.TryGetForegroundClient(cur.Pid, out cl)) vis = false;
                else
                {
                    int lines = osdPlainLines > 0 ? osdPlainLines : 22;
                    int chars = osdPlainMaxChars > 0 ? osdPlainMaxChars : 68;
                    // v3.15: use the real RTSS profile font + ZoomRatio metrics instead of a fixed 6.0/10.4 px guess.
                    // On PCs with a larger RTSS font/zoom the old guess was far too small, so the graph overlay drifted upward over RAM/GAME.
                    float cw, lh; string md;
                    RtssProfile.GetCellMetrics(target.Name, Cfg.OsdScalePct, out cw, out lh, out md);
                    float blockW = chars * cw, blockH = lines * lh;
                    int w = Math.Max(1, (int)Math.Ceiling(blockW));
                    int h = Math.Max(1, (int)Math.Ceiling(blockH));
                    int sw = target.ResolutionX, sh = target.ResolutionY;
                    Rectangle gs = cl.Width > 0 && cl.Height > 0 ? Screen.FromRectangle(cl).Bounds : DisplayUtil.Resolve(Cfg.OsdMonitor).Bounds;
                    string a = (Cfg.Anchor ?? "TR").ToUpperInvariant();
                    int x, y;
                    if (a == "CUSTOM") { x = Cfg.PosX - gs.Left; y = Cfg.PosY - gs.Top; }
                    else if (a == "TL") { x = 1; y = 2; }
                    else if (a == "BL") { x = 1; y = sh - h - 2; }
                    else if (a == "BR") { x = sw - w - 2; y = sh - h - 2; }
                    else { x = sw - w - 2; y = 2; }
                    x = ClampInt(x, 1, Math.Max(1, sw - w));
                    y = ClampInt(y, 2, Math.Max(2, sh - h));
                    float sx = cl.Width / (float)target.ResolutionX;
                    float sy = cl.Height / (float)target.ResolutionY;
                    float gx = cl.X + (x + osdGraphLayout.StartCol * cw) * sx;
                    float gy = cl.Y + (y + osdGraphLayout.RowIndex * lh + 1f) * sy;
                    float gw = osdGraphLayout.WidthCols * cw * sx;
                    float gh = osdGraphLayout.Rows * lh * sy;
                    outRect = new Rectangle((int)Math.Floor(gx), (int)Math.Floor(gy), Math.Max(1, (int)Math.Ceiling(gw)), Math.Max(1, (int)Math.Ceiling(gh)));
                    if (outRect.Width < 8 || outRect.Height < 6) vis = false;
                    else
                    {
                        n = rolling.Recent(graphOverlayBuf, graphOverlayBuf.Length);
                        if (n >= 2)
                        {
                            arr = new float[n];
                            for (int i = 0; i < n; i++) arr[i] = graphOverlayBuf[i] / 1000f;
                        }
                        else vis = false;
                        string hex = OsdComposer.AlphaColor(OsdComposer.EffectiveValueColor(Cfg, "9CF06E"), Cfg.OsdOpacityPct);
                        col = ParseRgbHex(hex, col);
                    }
                }
            }
            lock (graphStateLock)
            {
                if (vis && arr != null)
                {
                    graphState.Visible = true;
                    graphState.Rect = outRect;
                    graphState.SamplesMs = arr;
                    graphState.Count = n;
                    graphState.MaxMs = maxMs;
                    graphState.LineColor = col;
                    graphState.Opacity = op;
                }
                else graphState.Visible = false;
            }
        }

        public int CopyRecentFrameSamples(float[] destMs, int max)
        {
            if (destMs == null || max <= 0) return 0;
            int cap = Math.Min(max, destMs.Length);
            if (cap <= 0) return 0;
            int[] buf = new int[Math.Min(cap, 2048)];
            int n = rolling.Recent(buf, buf.Length);
            for (int i = 0; i < n; i++) destMs[i] = buf[i] / 1000f;
            return n;
        }

        public ShotSettings ResolveShotSettings()
        {
            if (Cfg.ScreenshotUseAfterburner) return AfterburnerConfig.Load();
            string ext = (Cfg.ScreenshotFormat ?? "jpg").Trim().ToLowerInvariant();
            if (ext == "jpeg") ext = "jpg";
            if (ext != "jpg" && ext != "png" && ext != "bmp") ext = "jpg";
            int q = Cfg.ScreenshotQuality;
            if (q < 1) q = 1;
            if (q > 100) q = 100;
            ShotSettings s = new ShotSettings();
            s.Dir = Resolve(Cfg.ScreenshotDir);
            s.Ext = ext;
            s.Quality = q;
            return s;
        }

        public string ResolveScreenshotDir()
        {
            try
            {
                string d = ResolveShotSettings().Dir;
                if (!string.IsNullOrEmpty(d)) Directory.CreateDirectory(d);
                return d;
            }
            catch { return Resolve(Cfg.ScreenshotDir); }
        }

        public string Resolve(string p)
        {
            if (string.IsNullOrEmpty(p)) return ExeDir;
            return Path.IsPathRooted(p) ? p : Path.Combine(ExeDir, p);
        }

        public void Log(string s)
        {
            if (!Cfg.Log || logMuted) return;
            try
            {
                lock (logLock)
                {
                    string f = Path.Combine(ExeDir, "perfhud.log");
                    if (File.Exists(f) && new FileInfo(f).Length > 1500000) File.Delete(f);
                    File.AppendAllText(f, DateTime.Now.ToString("MM-dd HH:mm:ss.fff") + "  " + s + "\r\n", Encoding.UTF8);
                }
            }
            catch { }
        }

        /// <summary>v2.81: 删除全部 PerfHUD 运行日志并暂停本次运行的后续日志写入（重启后恢复），保证删完不会马上又出现。</summary>
        public bool DeleteRuntimeLog(out string err)
        {
            err = "";
            try
            {
                lock (logLock)
                {
                    logMuted = true;
                    try { Cfg.Log = false; SaveConfig(); } catch { } // v2.82: 删除后持久关闭日志，重启也不会再生成
                    string main = Path.Combine(ExeDir, "perfhud.log");
                    string[] files = null;
                    try { files = Directory.GetFiles(ExeDir, "perfhud.log*"); }
                    catch { files = File.Exists(main) ? new string[] { main } : new string[0]; }
                    for (int i = 0; i < files.Length; i++)
                    {
                        string f = files[i];
                        bool gone = false;
                        for (int attempt = 0; attempt < 5 && !gone; attempt++)
                        {
                            try { if (!File.Exists(f)) { gone = true; break; } File.Delete(f); gone = !File.Exists(f); }
                            catch { Thread.Sleep(40); }
                        }
                        if (!gone)
                        {
                            // 被占用时尝试清空内容
                            try
                            {
                                using (FileStream fs = new FileStream(f, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
                                { fs.SetLength(0); fs.Flush(); }
                                gone = true;
                            }
                            catch { }
                        }
                        if (!gone && File.Exists(f))
                        {
                            err = "无法删除（可能被其他程序占用）：" + f;
                            return false;
                        }
                    }
                }
                return true;
            }
            catch (Exception ex) { err = ex.Message; return false; }
        }

        public void SaveConfig()
        {
            try { Cfg.Save(ConfigPath); } catch (Exception ex) { Log("save config err: " + ex.Message); }
        }

        string lastHotkeySig;
        bool hotkeysSuspended;
        public bool HotkeysSuspended { get { return hotkeysSuspended; } }
        public void SuspendHotkeysForCapture()
        {
            if (hotkeysSuspended) return;
            hotkeysSuspended = true;
            try { for (int i = 1; i <= 5; i++) Native.UnregisterHotKey(msgWnd.Handle, i); } catch { }
            HotkeyStatus = "录制中…（全局热键已暂停）";
            Log("hotkeys suspended for capture");
        }
        public void ResumeHotkeysAfterCapture()
        {
            if (!hotkeysSuspended) return;
            hotkeysSuspended = false;
            RegisterHotkeys();
        }
        public void RegisterHotkeys()
        {
            List<string> errs = new List<string>();
            try { for (int i = 1; i <= 5; i++) Native.UnregisterHotKey(msgWnd.Handle, i); } catch { }
            int okCount = 0;
            if (RegisterOne(1, "OSD", Cfg.HotkeyOsd, errs)) okCount++;
            if (RegisterOne(2, "截图OSD", Cfg.HotkeyShotOsd, errs)) okCount++;
            if (RegisterOne(3, "截图纯", Cfg.HotkeyShotClean, errs)) okCount++;
            if (RegisterOne(4, "统计", Cfg.HotkeyStats, errs)) okCount++;
            if (RegisterOne(5, "拖动定位", Cfg.HotkeyMove, errs)) okCount++;
            lastHotkeySig = HotkeySig();
            HotkeyStatus = errs.Count == 0 ? (okCount > 0 ? ("已注册 " + okCount + " 项") : "未设置全局热键") : ("失败: " + string.Join(", ", errs.ToArray()));
            Log("hotkeys: " + HotkeyStatus);
        }

        string HotkeySig()
        {
            return (Cfg.HotkeyOsd ?? "") + "|" + (Cfg.HotkeyShotOsd ?? "") + "|" + (Cfg.HotkeyShotClean ?? "") + "|" + (Cfg.HotkeyStats ?? "") + "|" + (Cfg.HotkeyMove ?? "");
        }

        bool RegisterOne(int id, string name, string spec, List<string> errs)
        {
            if (string.IsNullOrWhiteSpace(spec)) return false; // v2.24: empty = hotkey disabled
            uint mods, vk;
            if (!HotkeyParser.Parse(spec, out mods, out vk)) { errs.Add(name + "(" + spec + "格式错误)"); return false; }
            if (!Native.RegisterHotKey(msgWnd.Handle, id, mods, vk)) { errs.Add(name + "(" + spec + ")"); return false; }
            return true;
        }

        void OnHotkey(int id)
        {
            Log("hotkey " + id);
            if (id == 1) { Cfg.OsdEnabled = !Cfg.OsdEnabled; SaveConfig(); if (panel != null) panel.SyncFromConfig(); }
            else if (id == 2) TakeShot(true);
            else if (id == 3) TakeShot(false);
            else if (id == 4) resetRequested = true;
            else if (id == 5) TogglePositionDrag();
        }

        void OnControl(int cmd)
        {
            // external automation: WM_APP+1 toggle OSD, +2 shot osd, +3 shot clean, +4 stats save/reset, +5 show panel, +6 hide panel
            if (cmd == 1) OnHotkey(1);
            else if (cmd == 2) TakeShot(true);
            else if (cmd == 3) TakeShot(false);
            else if (cmd == 4) resetRequested = true;
            else if (cmd == 5) ShowPanel();
            else if (cmd == 6) { if (panel != null) panel.Hide(); }
            else if (cmd == 7) ExitThread();
            else if (cmd == 8) TogglePositionDrag();
            else if (cmd == 9) { if (dragOverlay != null && !dragOverlay.IsDisposed) dragOverlay.CancelDrag(); }
        }

        // ---------------- screen drag positioning ----------------
        public bool IsDraggingPosition { get { return dragging || (dragOverlay != null && !dragOverlay.IsDisposed); } }
        public void TogglePositionDrag()
        {
            if (dragOverlay != null && !dragOverlay.IsDisposed) { dragOverlay.CancelDrag(); return; }
            BeginPositionDrag();
        }
        static int ClampInt(int v, int lo, int hi) { if (hi < lo) hi = lo; return v < lo ? lo : (v > hi ? hi : v); }
        public void BeginPositionDrag()
        {
            if (cur == null || Target == null) { Log("drag position skipped: no active game"); return; }
            if (dragOverlay != null && !dragOverlay.IsDisposed) return;
            if (panel != null && !panel.IsDisposed && panel.Visible) panel.Hide();
            int lines = osdPlainLines > 0 ? osdPlainLines : 22;
            int chars = osdPlainMaxChars > 0 ? osdPlainMaxChars : 68;
            float dcw, dlh; string dmd;
            RtssProfile.GetCellMetrics(Target != null ? Target.Name : "", Cfg.OsdScalePct, out dcw, out dlh, out dmd);
            int w = Math.Max(1, (int)Math.Ceiling(chars * dcw) + 8);
            int h = Math.Max(1, (int)Math.Ceiling(lines * dlh) + 8);
            Screen targetScreen = DisplayUtil.Resolve(Cfg.OsdMonitor);
            Rectangle scr = targetScreen.Bounds;
            string a = (Cfg.Anchor ?? "TR").ToUpperInvariant();
            int x, y;
            if (a == "CUSTOM") { x = Cfg.PosX; y = Cfg.PosY; }
            else if (a == "TL") { x = scr.Left + 1; y = scr.Top + 2; }
            else if (a == "BL") { x = scr.Left + 1; y = scr.Bottom - h - 2; }
            else if (a == "BR") { x = scr.Right - w - 2; y = scr.Bottom - h - 2; }
            else { x = scr.Right - w - 2; y = scr.Top + 2; }
            x = ClampInt(x, scr.Left + 1, Math.Max(scr.Left + 1, scr.Right - w));
            y = ClampInt(y, scr.Top + 2, Math.Max(scr.Top + 2, scr.Bottom - h));
            dragOverlay = new DragOverlayEx(this, scr, x, y, w, h, a, Cfg.PosX, Cfg.PosY, Cfg.OsdScalePct);
            dragOverlay.FormClosed += delegate { dragOverlay = null; if (panel != null && !panel.IsDisposed) panel.SyncFromConfig(); };
            dragOverlay.Show();
            Log("position drag started: box=" + w + "x" + h + " start=" + x + "," + y + " anchor=" + a + " scale=" + Cfg.OsdScalePct + "%");
        }
        public void DragMoveTo(int screenX, int screenY)
        {
            Cfg.Anchor = "CUSTOM"; Cfg.PosX = screenX; Cfg.PosY = screenY;
            dragging = true;
        }
        public void DragResizeTo(int screenX, int screenY, int scalePct)
        {
            Cfg.Anchor = "CUSTOM"; Cfg.PosX = screenX; Cfg.PosY = screenY; Cfg.OsdScalePct = scalePct;
            dragging = true;
        }
        public void DragCommit(int screenX, int screenY, int scalePct)
        {
            Cfg.Anchor = "CUSTOM"; Cfg.PosX = screenX; Cfg.PosY = screenY; Cfg.OsdScalePct = scalePct;
            dragging = false;
            SaveConfig();
            Log("position saved: CUSTOM " + screenX + "," + screenY + " scale=" + scalePct + "%");
        }
        public void RestorePosition(string anchor, int x, int y, int scalePct)
        {
            Cfg.Anchor = anchor; Cfg.PosX = x; Cfg.PosY = y; Cfg.OsdScalePct = scalePct;
            dragging = false;
        }

        // ---------------- tray ----------------
        Icon MakeIcon()
        {
            try
            {
                Icon exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (exeIcon != null) return exeIcon;
            }
            catch { }
            using (Bitmap b = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    using (SolidBrush bg = new SolidBrush(Theme.G(28))) g.FillEllipse(bg, 0, 0, 31, 31);
                    using (Pen p = new Pen(Theme.G(176), 2f)) g.DrawEllipse(p, 1, 1, 29, 29);
                    using (Pen p2 = new Pen(Theme.G(200), 2.4f))
                    {
                        g.DrawLines(p2, new Point[] { new Point(7, 22), new Point(11, 22), new Point(14, 10), new Point(18, 22), new Point(21, 16), new Point(25, 16) });
                    }
                }
                IntPtr h = b.GetHicon();
                return (Icon)Icon.FromHandle(h).Clone();
            }
        }

        void BuildTray()
        {
            tray = new NotifyIcon();
            tray.Icon = MakeIcon();
            tray.Text = "PerfHUD 性能监控";
            ContextMenuStrip m = new ContextMenuStrip();
            m.Items.Add("打开控制面板", null, delegate(object o, EventArgs e) { ShowPanel(); });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(string.IsNullOrEmpty(Cfg.HotkeyMove) ? "拖动定位 OSD" : ("拖动定位 OSD (" + Cfg.HotkeyMove + ")"), null, delegate(object o, EventArgs e) { TogglePositionDrag(); });
            ToolStripMenuItem miDesktop = new ToolStripMenuItem("在桌面显示 OSD");
            miDesktop.Checked = Cfg.DesktopOsd;
            miDesktop.Click += delegate
            {
                Cfg.DesktopOsd = !Cfg.DesktopOsd;
                miDesktop.Checked = Cfg.DesktopOsd;
                SaveConfig();
                if (panel != null && !panel.IsDisposed) panel.SyncFromConfig();
            };
            m.Items.Add(miDesktop);
            m.Items.Add("截图 (含 OSD)", null, delegate(object o, EventArgs e) { TakeShot(true); });
            m.Items.Add("截图 (纯画面)", null, delegate(object o, EventArgs e) { TakeShot(false); });
            m.Items.Add("一键释放内存", null, delegate(object o, EventArgs e) { ReleaseMemory(); });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("保存帧数统计并重置", null, delegate(object o, EventArgs e) { resetRequested = true; });
            m.Items.Add("打开截图目录", null, delegate(object o, EventArgs e) { OpenFolder(ResolveScreenshotDir()); });
            m.Items.Add("打开报告目录", null, delegate(object o, EventArgs e) { OpenFolder(Resolve(Cfg.ReportDir)); });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("退出", null, delegate(object o, EventArgs e) { ExitThread(); });
            tray.ContextMenuStrip = m;
            tray.DoubleClick += delegate(object o, EventArgs e) { ShowPanel(); };
            tray.Visible = true;
        }

        public void ReleaseMemory()
        {
            if (Interlocked.Exchange(ref releasingMemory, 1) == 1) return;
            Thread t = new Thread(delegate()
            {
                string msg;
                try { msg = MemoryRelease.Release(Cfg, Target != null ? Target.Pid : 0); }
                catch (Exception ex) { msg = "释放内存失败：" + ex.Message; }
                try { Log("one-click memory release: " + msg.Replace("\r\n", " | ")); } catch { }
                Interlocked.Exchange(ref releasingMemory, 0);
                MemoryRelease.ShowResult(msg);
            });
            t.IsBackground = true;
            t.Name = "MemoryRelease";
            t.Start();
        }

        public void OpenFolder(string dir)
        {
            try { Directory.CreateDirectory(dir); Process.Start("explorer.exe", "\"" + dir + "\""); } catch { }
        }

        public void ShowPanel()
        {
            if (panel == null || panel.IsDisposed) panel = new PanelForm(this);
            panel.SyncFromConfig();
            panel.Show();
            panel.WindowState = FormWindowState.Normal;
            panel.Activate();
        }

        /// <summary>v2.68: 界面风格切换后，按新主题关闭并重建主窗口。</summary>
        public void ReopenPanel()
        {
            try
            {
                if (panel != null && !panel.IsDisposed)
                {
                    panel.AllowClose = true;
                    panel.Close();
                    panel.Dispose();
                }
            }
            catch { }
            panel = null;
            ShowPanel();
        }

        System.Windows.Forms.Timer startupShowTimer;
        /// <summary>v2.59: 首次启动时等消息循环跑起来后自动显示主页面。</summary>
        public void ShowPanelSoon(int delayMs)
        {
            try
            {
                if (startupShowTimer != null) { startupShowTimer.Stop(); startupShowTimer.Dispose(); }
                startupShowTimer = new System.Windows.Forms.Timer();
                startupShowTimer.Interval = Math.Max(1, delayMs);
                startupShowTimer.Tick += delegate
                {
                    try { startupShowTimer.Stop(); startupShowTimer.Dispose(); startupShowTimer = null; } catch { }
                    try { ShowPanel(); } catch { }
                };
                startupShowTimer.Start();
            }
            catch { }
        }

        public void ApplyConfigFromPanel()
        {
            hub.SetExtraKeys(Cfg.ExtraSensors);
            hub.PreciseHw = Cfg.PreciseReadings;
            hub.HwPollMs = Cfg.HwPollMs;
            SaveConfig();
            if (!hotkeysSuspended && HotkeySig() != lastHotkeySig) RegisterHotkeys();
            Log("config applied: anchor=" + Cfg.Anchor + " osd=" + Cfg.OsdEnabled + " desktopOsd=" + Cfg.DesktopOsd + " scale=" + Cfg.OsdScalePct + "% graph=" + Cfg.ShowGraph + " shotAB=" + Cfg.ScreenshotUseAfterburner + " autoHW=" + Cfg.AutoStartHWiNFO + " precise=" + Cfg.PreciseReadings + " hwPoll=" + Cfg.HwPollMs);
            bool hwPollChanged = Cfg.HwPollMs != appliedHwPollMs;
            if (Cfg.PreciseReadings)
            {
                if (hwPollChanged)
                {
                    // v3.14: HWiNFO 只在启动时读取 SensorInterval；改频率后自动重启一次使其立即生效（INI 仍保持 SnapshotPolling=0）
                    appliedHwPollMs = Cfg.HwPollMs;
                    bool wasRunning = IsHwinfoRunning();
                    if (wasRunning) { StopHwinfoCore(false); System.Threading.Thread.Sleep(300); }
                    StartHwinfoCore(true);
                    Log("HWiNFO poll interval -> " + Cfg.HwPollMs + " ms (SensorInterval=" + Cfg.HwPollMs + ", SnapshotPolling=0)");
                }
                else if (!IsHwinfoRunning()) StartHwinfoCore(true);
            }
            else
            {
                appliedHwPollMs = Cfg.HwPollMs;
                if (IsHwinfoRunning()) StopHwinfoCore(true);
            }
        }

        public void ApplyConfigFromPreview()
        {
            ApplyConfigFromPanel();
            if (panel != null && !panel.IsDisposed)
            {
                try { panel.SyncFromConfig(); } catch { }
            }
        }

        public static bool IsHwinfoRunning()
        {
            Process[] ps = null;
            try
            {
                ps = Process.GetProcessesByName("HWiNFO64");
                if (ps.Length > 0) return true;
                Process[] ps32 = Process.GetProcessesByName("HWiNFO32");
                bool any = ps32.Length > 0;
                for (int i = 0; i < ps32.Length; i++) { try { ps32[i].Dispose(); } catch { } }
                return any;
            }
            catch { return false; }
            finally { if (ps != null) for (int i = 0; i < ps.Length; i++) { try { ps[i].Dispose(); } catch { } } }
        }

        public string ResolveHwinfoExe()
        {
            string p = "";
            try { p = Environment.ExpandEnvironmentVariables(Cfg.HWiNFOExe ?? "").Trim().Trim('"'); }
            catch { }
            if (p.Length > 0 && File.Exists(p)) return p;
            // 1) a currently running HWiNFO knows its own path (works even if the portable toolbox folder was renamed)
            try
            {
                Process[] ps = Process.GetProcessesByName("HWiNFO64");
                for (int i = 0; i < ps.Length; i++)
                {
                    try
                    {
                        string f = ps[i].MainModule.FileName;
                        if (!string.IsNullOrEmpty(f) && File.Exists(f)) { Cfg.HWiNFOExe = f; return f; }
                    }
                    catch { }
                    finally { try { ps[i].Dispose(); } catch { } }
                }
            }
            catch { }
            // 2) known default / standard install paths
            string[] cand = new string[] {
                Config.DefaultHWiNFOExe,
                @"C:\Program Files\HWiNFO64\HWiNFO64.exe",
                @"C:\Program Files (x86)\HWiNFO64\HWiNFO64.exe",
                @"C:\HWiNFO64\HWiNFO64.exe"
            };
            for (int i = 0; i < cand.Length; i++)
                if (!string.IsNullOrEmpty(cand[i]) && File.Exists(cand[i])) { Cfg.HWiNFOExe = cand[i]; return cand[i]; }
            return p;
        }

        // Make HWiNFO start in sensors-only mode, hidden/minimized in the tray, with shared memory on and no welcome dialog.
        // Mirrors HWiNFO's own [Settings] INI keys; preserves every other line and stores a one-time .perfhud.bak backup.
        static bool EnsureHwinfoQuietIni(string exe, int pollMs)
        {
            try
            {
                string dir = Path.GetDirectoryName(exe);
                if (string.IsNullOrEmpty(dir)) return false;
                string ini = Path.Combine(dir, Path.GetFileNameWithoutExtension(exe) + ".INI");
                if (!File.Exists(ini))
                {
                    string alt = Path.Combine(dir, Path.GetFileNameWithoutExtension(exe) + ".ini");
                    if (File.Exists(alt)) ini = alt;
                }
                string bak = ini + ".perfhud.bak";
                if (File.Exists(ini) && !File.Exists(bak))
                {
                    try { File.Copy(ini, bak, false); } catch { }
                }
                string[] wantedKeys = new string[] {
                    "SensorsOnly", "SensorsSM", "OpenSystemSummary", "OpenSensors",
                    "MinimalizeMainWnd", "MinimalizeSensors", "MinimalizeSensorsClose", "ShowWelcomeAndProgress",
                    "SensorInterval", "SnapshotPolling", "AutoUpdate", "AutoUpdateBetaDisable"
                };
                // v3.10: SnapshotPolling 固定为 0（AMD 9950X3D 实测 134% -> 8.4% CPU）；SnapshotPolling=1 会持续高频采样每个核心频率，是 HWiNFO 占用异常高的主因。
                // v3.14: SensorInterval 改为可调（1000 / 500 / 250 ms），默认 1000；只影响实时读数频率，不影响 1Hz 报告采样。
                int poll = (pollMs == 250 || pollMs == 500 || pollMs == 1000) ? pollMs : 1000;
                string[] wantedVals = new string[] { "1", "1", "0", "1", "1", "1", "1", "0", poll.ToString(CultureInfo.InvariantCulture), "0", "0", "1" };
                List<string> lines = new List<string>();
                if (File.Exists(ini)) lines.AddRange(File.ReadAllLines(ini, Encoding.UTF8));
                int secStart = -1, secEnd = lines.Count;
                for (int i = 0; i < lines.Count; i++)
                {
                    string t = lines[i].Trim();
                    if (t.StartsWith("[") && t.EndsWith("]"))
                    {
                        if (secStart >= 0 && secEnd == lines.Count) { secEnd = i; break; }
                        if (string.Equals(t, "[Settings]", StringComparison.OrdinalIgnoreCase)) secStart = i;
                    }
                }
                if (secStart < 0)
                {
                    if (lines.Count > 0 && lines[lines.Count - 1].Trim().Length > 0) lines.Add("");
                    lines.Add("[Settings]");
                    secStart = lines.Count - 1;
                    secEnd = lines.Count;
                }
                bool changed = false;
                bool[] done = new bool[wantedKeys.Length];
                for (int i = secStart + 1; i < secEnd; i++)
                {
                    string t = lines[i].Trim();
                    int eq = t.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = t.Substring(0, eq).Trim();
                    for (int j = 0; j < wantedKeys.Length; j++)
                    {
                        if (!done[j] && string.Equals(k, wantedKeys[j], StringComparison.OrdinalIgnoreCase))
                        {
                            string want = wantedKeys[j] + "=" + wantedVals[j];
                            if (lines[i] != want) { lines[i] = want; changed = true; }
                            done[j] = true;
                            break;
                        }
                    }
                }
                int insertAt = secEnd;
                for (int j = 0; j < wantedKeys.Length; j++)
                {
                    if (done[j]) continue;
                    lines.Insert(insertAt, wantedKeys[j] + "=" + wantedVals[j]);
                    insertAt++;
                    secEnd++;
                    changed = true;
                }
                if (changed || !File.Exists(ini))
                {
                    File.WriteAllText(ini, string.Join("\r\n", lines.ToArray()) + "\r\n", new UTF8Encoding(false));
                    return true;
                }
            }
            catch { }
            return false;
        }

        bool StartHwinfoCore(bool auto)
        {
            try
            {
                if (!Cfg.PreciseReadings) return false;
                if (IsHwinfoRunning()) return false;
                string p = ResolveHwinfoExe();
                if (string.IsNullOrEmpty(p) || !File.Exists(p)) { Log("HWiNFO exe not found: " + p); return false; }
                bool iniChanged = EnsureHwinfoQuietIni(p, Cfg.HwPollMs);
                if (iniChanged) Log("HWiNFO quiet INI ensured: " + p + " (SensorInterval=" + Cfg.HwPollMs + ", SnapshotPolling=0)");
                ProcessStartInfo psi = new ProcessStartInfo(p);
                psi.UseShellExecute = true;
                psi.WorkingDirectory = Path.GetDirectoryName(p);
                psi.WindowStyle = ProcessWindowStyle.Minimized;
                Process.Start(psi);
                if (!string.Equals(Cfg.HWiNFOExe, p, StringComparison.OrdinalIgnoreCase)) { Cfg.HWiNFOExe = p; SaveConfig(); }
                Log((auto ? "auto-start" : "launch") + " HWiNFO (sensors-only / minimized tray): " + p);
                return true;
            }
            catch (Exception ex) { Log("launch HWiNFO err: " + ex.Message); return false; }
        }

        public void StartHwinfo()
        {
            if (!Cfg.PreciseReadings) { Log("start HWiNFO ignored: precise readings disabled"); return; }
            if (IsHwinfoRunning()) { Log("HWiNFO already running"); return; }
            StartHwinfoCore(false);
        }

        /// <summary>v2.55: 关闭精确读数时结束 HWiNFO 进程，释放其轮询与共享内存开销。</summary>
        void StopHwinfoCore(bool log)
        {
            int killed = 0;
            string[] names = new string[] { "HWiNFO64", "HWiNFO32" };
            for (int n = 0; n < names.Length; n++)
            {
                Process[] ps = null;
                try
                {
                    ps = Process.GetProcessesByName(names[n]);
                    for (int i = 0; i < ps.Length; i++)
                    {
                        try
                        {
                            if (!ps[i].HasExited)
                            {
                                ps[i].Kill();
                                try { ps[i].WaitForExit(800); } catch { }
                                killed++;
                            }
                        }
                        catch { }
                    }
                }
                catch { }
                finally { if (ps != null) for (int i = 0; i < ps.Length; i++) { try { ps[i].Dispose(); } catch { } } }
            }
            if (log && killed > 0) Log("HWiNFO stopped (precise readings disabled): killed=" + killed);
        }

        int hwPriorityPid = 0;
        int appliedHwPollMs = 1000;
        /// <summary>v2.58: HWiNFO 正常优先级下即使 1 秒轮询也会和游戏抢调度；降到 BelowNormal 让游戏始终优先。</summary>
        void TryLowerHwinfoPriority()
        {
            string[] names = new string[] { "HWiNFO64", "HWiNFO32" };
            for (int n = 0; n < names.Length; n++)
            {
                Process[] ps = null;
                try
                {
                    ps = Process.GetProcessesByName(names[n]);
                    for (int i = 0; i < ps.Length; i++)
                    {
                        try
                        {
                            if (ps[i].HasExited || ps[i].Id == hwPriorityPid) continue;
                            if (ps[i].PriorityClass != ProcessPriorityClass.BelowNormal)
                            {
                                ps[i].PriorityClass = ProcessPriorityClass.BelowNormal;
                                Log("HWiNFO priority -> BelowNormal pid=" + ps[i].Id);
                            }
                            hwPriorityPid = ps[i].Id;
                        }
                        catch { }
                    }
                }
                catch { }
                finally { if (ps != null) for (int i = 0; i < ps.Length; i++) { try { ps[i].Dispose(); } catch { } } }
            }
        }

        // ---------------- monitor ----------------
        void StartMonitor()
        {
            running = true;
            // v2.50: keep the whole process at BelowNormal so monitoring never competes with the game
            try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
            monThread = new Thread(MonitorLoop);
            monThread.IsBackground = true;
            monThread.Name = "PerfHUD-Monitor";
            try { monThread.Priority = ThreadPriority.BelowNormal; } catch { }
            monThread.Start();
            // v2.79: 启动台优雅退出信号（避免直接 Kill 丢失最后一场对局）
            try
            {
                Thread ew = new Thread(delegate()
                {
                    try
                    {
                        using (EventWaitHandle ev = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\PerfHUD_GracefulExit"))
                        {
                            if (ev.WaitOne())
                            {
                                Log("graceful exit requested by launcher");
                                try { ExitThread(); } catch { }
                            }
                        }
                    }
                    catch { }
                });
                ew.IsBackground = true; ew.Name = "PerfHUD-ExitWatcher"; ew.Start();
            }
            catch { }
        }

        static bool IsRtssRunning()
        {
            Process[] ps = null;
            try
            {
                ps = Process.GetProcessesByName("RTSS");
                bool any = ps.Length > 0;
                for (int i = 0; i < ps.Length; i++) { try { ps[i].Dispose(); } catch { } }
                return any;
            }
            catch { return true; }
            finally
            {
                if (ps != null) for (int i = 0; i < ps.Length; i++) { try { ps[i].Dispose(); } catch { } }
            }
        }

        static readonly string[] BuiltinIgnore = new string[] {
            "steam.exe", "steamwebhelper.exe", "EpicGamesLauncher.exe", "wegame.exe", "Battle.net.exe",
            "doubao.exe", "lark.exe", "Feishu.exe", "WeChatAppEx.exe", "msedgewebview2.exe",
            "TextInputHost.exe", "Widgets.exe", "SearchApp.exe", "SystemSettings.exe", "LockApp.exe", "ShellHost.exe",
            "wallpaper32.exe", "wallpaper64.exe", "oopz.exe", "oopz-runner.exe", "Hiddify.exe",
            "obs64.exe", "obs32.exe", "NVIDIA App.exe", "NVIDIA Overlay.exe", "nvcontainer.exe", "ArmouryCrate.exe",
            "ArmouryCrate.UserSessionHelper.exe", "RadeonSoftware.exe", "WallpaperEngine.exe",
            // browsers / web wrappers (fullscreen video also presents through D3D)
            "chrome.exe", "msedge.exe", "firefox.exe", "opera.exe", "brave.exe", "360se.exe", "360chrome.exe",
            "qqbrowser.exe", "sogouexplorer.exe", "ucbrowser.exe", "heyboxbrowser.exe", "quark.exe",
            // cloud drives / downloaders (夸克网盘 etc.)
            "quark_cloud_drive.exe", "BaiduNetdisk.exe", "BaiduNetdiskHost.exe", "Thunder.exe", "ThunderPlatform.exe",
            // video / music players
            "PotPlayerMini64.exe", "PotPlayer64.exe", "PotPlayerMini.exe", "PotPlayer.exe", "vlc.exe", "mpv.exe",
            "potplayer", "vlc.exe", "mpv.exe",
            "mpc-hc64.exe", "mpc-be64.exe", "wmplayer.exe", "QQPlayer.exe", "QQLive.exe", "iQIYI.exe",
            "bilibili.exe", "douyin.exe", "XMP.exe", "kugou.exe", "CloudMusic.exe", "QQMusic.exe",
            // v2.25: 视频播放器与系统媒体应用（播放电影时 GPU 3D/视频渲染可能被误判为游戏）
            "VividPlayer.App.exe", "VividPlayer.exe", "Photos.exe", "Microsoft.Media.Player.exe",
            "Microsoft.Media.PlayerLegacy.exe", "Video.UI.exe", "Music.UI.exe" };

        bool IsIgnored(string name)
        {
            if (string.IsNullOrEmpty(name)) return true;
            string fn = Path.GetFileName(name);
            string[] ig = Cfg.IgnoreProcesses;
            if (ig != null)
            {
                for (int i = 0; i < ig.Length; i++)
                    if (string.Equals(fn, ig[i], StringComparison.OrdinalIgnoreCase)) return true;
            }
            for (int i = 0; i < BuiltinIgnore.Length; i++)
                if (string.Equals(fn, BuiltinIgnore[i], StringComparison.OrdinalIgnoreCase)) return true;
            string[] uig = Cfg.UserIgnoredProcesses;
            if (uig != null)
            {
                for (int i = 0; i < uig.Length; i++)
                    if (string.Equals(fn, uig[i], StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        string pendingCancelApp;

        /// <summary>Name of the application currently being monitored (empty if none).</summary>
        public string ActiveMonitoredApp
        {
            get { GameSession s = cur; return s != null ? (s.GameName ?? "") : ""; }
        }

        /// <summary>v2.25: add app to user ignore list so PerfHUD never auto-monitors it again; stops current session immediately.</summary>
        public bool CancelMonitoringApp(string appName, out string normalized)
        {
            normalized = "";
            try
            {
                if (string.IsNullOrWhiteSpace(appName)) return false;
                normalized = Path.GetFileName(appName.Trim());
                if (normalized.Length == 0) return false;
                List<string> list = new List<string>();
                if (Cfg.UserIgnoredProcesses != null) list.AddRange(Cfg.UserIgnoredProcesses);
                bool exists = false;
                for (int i = 0; i < list.Count; i++)
                    if (string.Equals(list[i], normalized, StringComparison.OrdinalIgnoreCase)) { exists = true; break; }
                if (!exists) list.Add(normalized);
                Cfg.UserIgnoredProcesses = list.ToArray();
                SaveConfig();
                pendingCancelApp = normalized;
                Log("monitor cancelled by user: " + normalized);
                return true;
            }
            catch (Exception ex) { Log("cancel monitor err: " + ex.Message); return false; }
        }

        public bool RestoreMonitoringApp(string appName)
        {
            if (string.IsNullOrWhiteSpace(appName)) return false;
            string fn = Path.GetFileName(appName.Trim());
            List<string> list = new List<string>();
            if (Cfg.UserIgnoredProcesses != null) list.AddRange(Cfg.UserIgnoredProcesses);
            int removed = list.RemoveAll(delegate(string s) { return string.Equals(s, fn, StringComparison.OrdinalIgnoreCase); });
            if (removed <= 0) return false;
            Cfg.UserIgnoredProcesses = list.ToArray();
            SaveConfig();
            Log("monitor restored by user: " + fn);
            return true;
        }

        // ---- v2.21: is this process a real game (not a fullscreen video / browser / cloud drive)? ----
        void SampleGpuEngines(long t)
        {
            if (!Cfg.RequireGame3D) return;
            if (t - lastGpuEngSample < 1000) return;   // v2.37: 400ms -> 1s (GPU Engine PDH counter is the heaviest per-tick query)
            lastGpuEngSample = t;
            if (!gpuEng.IsOpen)
            {
                if (!gpuEng.Open())
                {
                    if (!gpuEngUnavailableLogged) { gpuEngUnavailableLogged = true; Log("GPU Engine counter unavailable, game 3D check disabled (name ignore list still applies)"); }
                    return;
                }
            }
            if (!gpuEng.Update()) return;
            gpuEngLastOkTick = t;
            // EMA per pid; pids missing in this sample decay toward 0
            if (gpu3dEma.Count > 256) gpu3dEma.Clear();
            if (gpu3dKeysScratch == null) gpu3dKeysScratch = new List<int>(256);
            gpu3dKeysScratch.Clear();
            foreach (int k in gpu3dEma.Keys) gpu3dKeysScratch.Add(k);
            for (int i = 0; i < gpu3dKeysScratch.Count; i++)
            {
                int key = gpu3dKeysScratch[i];
                double smp;
                if (!gpuEng.Pid3d.TryGetValue(key, out smp)) smp = 0;
                double ema = gpu3dEma[key] * 0.55 + smp * 0.45;
                gpu3dEma[key] = ema;
            }
            foreach (KeyValuePair<int, double> kv in gpuEng.Pid3d)
            {
                if (gpu3dEma.ContainsKey(kv.Key)) continue;
                gpu3dEma[kv.Key] = kv.Value * 0.45;
            }
        }

        bool IsGameLike3D(int pid, long t)
        {
            if (!Cfg.RequireGame3D) return true;
            // counter set unavailable / no valid sample for a while -> never block games
            bool haveData = gpuEng.IsOpen && gpuEngLastOkTick > 0 && t - gpuEngLastOkTick <= 3000;
            // v2.50: during an active session GPU Engine PDH sampling is paused to avoid periodic stutter;
            // only the already-monitored game is allowed until its session ends.
            if (!haveData) return cur == null && t >= 2000;   // warming up: wait for the first 3D sample; if counters never work, don't block
            double ema;
            if (gpu3dEma.TryGetValue(pid, out ema) && ema >= Game3dThresholdPct) return true;
            if (gpu3dSkipLogged.Add(pid))
            {
                string nm = "";
                try { using (Process p = Process.GetProcessById(pid)) nm = p.ProcessName + ".exe"; } catch { }
                Log("skip non-game capture (GPU 3D idle, ema=" + SensorMapper.Fmt(ema, 1) + "%): " + (nm.Length > 0 ? nm : ("pid=" + pid)));
            }
            return false;
        }

        static bool IsProcessAlive(int pid)
        {
            if (pid <= 0) return false;
            try { using (Process p = Process.GetProcessById(pid)) { return !p.HasExited; } }
            catch { return false; }
        }

        bool IsProcessAliveCached(int pid, long t)
        {
            long lt;
            bool v;
            if (aliveTick.TryGetValue(pid, out lt) && t - lt < 1000 && aliveVal.TryGetValue(pid, out v)) return v;
            bool ok = IsProcessAlive(pid);
            if (aliveTick.Count > 96) { aliveTick.Clear(); aliveVal.Clear(); }
            aliveTick[pid] = t;
            aliveVal[pid] = ok;
            return ok;
        }

        static readonly Stopwatch clock = Stopwatch.StartNew();
        static long NowMs() { return clock.ElapsedMilliseconds; }

        // v2.56: fallback FPS smoothing state when RTSS's own framerate field is unavailable
        double fpsSmooth;
        readonly double[] fpsHist = new double[3];
        int fpsHistN, fpsHistPos;

        void ResetRolling() { rolling.Clear(); fpsSmooth = 0; fpsHistN = 0; fpsHistPos = 0; }

        void MonitorLoop()
        {
            long nextReopen = 0;
            long nextRtssLaunch = 0;
            long nextHwLaunch = NowMs() + 15000;
            int myPid = Process.GetCurrentProcess().Id;
            long lastLiveCalc = 0;
            long nextLowCalc = 0;
            double liveLow1 = double.NaN, liveLow01 = double.NaN;
            long lastOsd = 0;
            int lastResX = 0, lastResY = 0;
            bool lastOsdEnabled = true;
            bool loggedOpenFail = false;
            bool osdLogged = false, osdFailLogged = false;
            string lastSourceLine = "";
            long nextAliveCheck = 0;
            long lastProcMemTick = 0;
            int lastProcMemPid = 0;
            long nextRtssProcCheck = 0;
            bool rtssLostLogged = false;
            try
            {
                while (running)
                {
                  try
                  {
                    long t = NowMs();
                    // v2.50: if the user closes RTSS while a game is running, stop writing to its shared memory
                    // immediately and do NOT auto-relaunch RTSS mid-game (injecting/unhooking hooks mid-game can crash the game).
                    if (rtss.IsOpen && t >= nextRtssProcCheck)
                    {
                        nextRtssProcCheck = t + 1000;
                        if (!IsRtssRunning())
                        {
                            try { rtss.Close(); } catch { }
                            osdShown = false; osdLogged = false; osdFailLogged = false; ringPos = -1;
                            RtssStatus = "未连接 (RTSS 已关闭)";
                            if (!rtssLostLogged) { rtssLostLogged = true; Log("RTSS process exited; released shared memory, auto-relaunch paused while session active"); }
                        }
                    }
                    else if (rtss.IsOpen) rtssLostLogged = false;
                    // v2.55: 精确读数控制 HWiNFO 生命周期：关闭时确保 HWiNFO 退出；开启时按需拉起。
                    if (!Cfg.PreciseReadings)
                    {
                        if (t >= nextHwLaunch)
                        {
                            if (IsHwinfoRunning()) StopHwinfoCore(true);
                            nextHwLaunch = t + 5000;
                        }
                    }
                    else if (Cfg.AutoStartHWiNFO && t >= nextHwLaunch)
                    {
                        if (!IsHwinfoRunning())
                        {
                            bool started = StartHwinfoCore(true);
                            nextHwLaunch = t + (started ? 8000 : 60000);
                        }
                        else { TryLowerHwinfoPriority(); nextHwLaunch = t + 3000; }
                    }
                    if (!rtss.IsOpen)
                    {
                        if (t >= nextReopen)
                        {
                            nextReopen = t + 1000;
                            if (rtss.Open())
                            {
                                RtssStatus = "已连接 (共享内存 v" + ((rtss.Version >> 16) & 0xFFFF) + "." + (rtss.Version & 0xFFFF) + ")";
                                Log("RTSS connected, ver=0x" + rtss.Version.ToString("X"));
                                if (cur == null && !osdShown) { try { rtss.ClearStaleOwnOsd(); } catch { } }
                                loggedOpenFail = false;
                                ringPos = -1; // new shared memory: restart ring cursor, keep current session
                                if (!anchorChecked)
                                {
                                    anchorChecked = true;
                                    try
                                    {
                                        string am;
                                        RtssProfileApi.EnsureAnchor11(RtssProfile.FindProfilePath(), Path.Combine(ExeDir, "rtss_anchor_backup.txt"), out am);
                                        Log("RTSS anchor ensure: " + am);
                                    }
                                    catch (Exception ex) { Log("RTSS anchor ensure err: " + ex.Message); }
                                }
                            }
                            else
                            {
                                RtssStatus = "未连接 (等待 RTSS)";
                                if (!loggedOpenFail) { loggedOpenFail = true; Log("RTSS open failed err=" + System.Runtime.InteropServices.Marshal.GetLastWin32Error()); }
                                // auto-start RTSS minimized so other games get hooked without manual steps
                                // v2.50: never launch RTSS into an already-running monitored game (causes hook crash)
                                if (Cfg.AutoStartRtss && cur == null && t >= nextRtssLaunch)
                                {
                                    nextRtssLaunch = t + 15000;
                                    try
                                    {
                                        string rx = Environment.ExpandEnvironmentVariables(Cfg.RtssExe ?? "");
                                        if (File.Exists(rx))
                                        {
                                            ProcessStartInfo psi = new ProcessStartInfo(rx);
                                            psi.UseShellExecute = true;
                                            psi.WorkingDirectory = Path.GetDirectoryName(rx);
                                            psi.WindowStyle = ProcessWindowStyle.Minimized;
                                            Process.Start(psi);
                                            Log("auto-start RTSS: " + rx);
                                        }
                                    }
                                    catch (Exception ex) { Log("auto-start RTSS err: " + ex.Message); }
                                }
                            }
                        }
                    }

                    AppEntryInfo target = null;
                    int fgPid = Native.GetForegroundPid();
                    if (rtss.IsOpen)
                    {
                        // v2.50: the GPU Engine PDH query is the heaviest per-tick call; only poll it while idle
                        // (looking for a new game). During an active session it is skipped to avoid 1s hitches.
                        if (cur == null) SampleGpuEngines(t);
                        List<AppEntryInfo> apps = rtss.ReadAll();
                        AppEntryInfo fgApp = null, curApp = null, bestActive = null;
                        long bestTick = 0;
                        long fgTick = 0;
                        for (int i = 0; i < apps.Count; i++)
                        {
                            AppEntryInfo a = apps[i];
                            if (a.Pid <= 0 || a.Pid == myPid) continue;
                            if (IsIgnored(a.Name)) continue;
                            if (!IsProcessAliveCached(a.Pid, t)) continue; // drop stale RTSS entries from exited/crashed apps
                            // v2.21: a NEW process only counts as a game when it is really pushing the GPU 3D engine;
                            // fullscreen video in browsers / cloud drives / players presents frames but leaves 3D idle.
                            // The already-running session stays alive through dips (alt-tab, loading, menus).
                            if ((cur == null || a.Pid != cur.Pid) && !IsGameLike3D(a.Pid, t)) continue;
                            int prev;
                            bool seen = lastFrames.TryGetValue(a.Pid, out prev);
                            if (!seen)
                            {
                                lastFrames[a.Pid] = a.Frames;
                                if (a.Frames > 0) lastFrameTick[a.Pid] = t;
                            }
                            else if (prev != a.Frames)
                            {
                                lastFrames[a.Pid] = a.Frames;
                                lastFrameTick[a.Pid] = t;
                            }
                            long lc;
                            if (!lastFrameTick.TryGetValue(a.Pid, out lc)) lc = 0;
                            bool active = lc > 0 && (t - lc <= 2500) && a.ResolutionX > 0 && a.ResolutionY > 0;
                            if (a.Pid == fgPid) { fgApp = a; fgTick = lc; }
                            if (cur != null && a.Pid == cur.Pid) curApp = a;
                            if (active && lc >= bestTick) { bestTick = lc; bestActive = a; }
                        }
                        // Pick target:
                        // 1) foreground game that is actively presenting frames -> switch to it
                        // 2) otherwise keep the current game's OSD/session alive through alt-tab, panel, minimize
                        // 3) foreground game already has a swapchain (loading/paused) -> show on it
                        // 4) any background game still presenting frames (PerfHUD started after the game)
                        if (fgApp != null && fgTick > 0 && (t - fgTick <= 2500) && fgApp.ResolutionX > 0 && fgApp.ResolutionY > 0) target = fgApp;
                        else if (curApp != null) target = curApp;
                        else if (fgApp != null && fgApp.ResolutionX > 0 && fgApp.ResolutionY > 0) target = fgApp;
                        else if (bestActive != null) target = bestActive;
                    }

                    string srcLine = hub.StatusLine;
                    if (!string.IsNullOrEmpty(srcLine) && srcLine != lastSourceLine)
                    {
                        lastSourceLine = srcLine;
                        Snapshot s0 = hub.Current;
                        Log("sensor source: " + srcLine + " | cpuTemp=" + SensorMapper.Fmt(s0.CpuTemp, 1) + " cpuLoad=" + SensorMapper.Fmt(s0.CpuLoad, 0)
                            + " cpuPower=" + SensorMapper.Fmt(s0.CpuPower, 1) + " gpuTemp=" + SensorMapper.Fmt(s0.GpuTemp, 1) + " gpuLoad=" + SensorMapper.Fmt(s0.GpuLoad, 0) + " gpuPower=" + SensorMapper.Fmt(s0.GpuPower, 0) + " vram=" + SensorMapper.Fmt(s0.GpuVramUsedMb, 0)
                            + " ram=" + SensorMapper.Fmt(s0.RamUsedMb, 0) + "/" + SensorMapper.Fmt(s0.RamTotalMb, 0));
                    }

                    // Guard against stale RTSS entries left behind by crashed/killed games:
                    // never keep showing OSD for a process that no longer exists.
                    if (target != null && t >= nextAliveCheck)
                    {
                        nextAliveCheck = t + 1000;
                        if (!IsProcessAliveCached(target.Pid, t)) target = null;
                    }

                    // v2.25: 用户点了「取消监控」——立即停止当前会话，不保存这次被取消的监控
                    string pendingCancel = System.Threading.Interlocked.Exchange(ref pendingCancelApp, null);
                    if (!string.IsNullOrEmpty(pendingCancel))
                    {
                        if (cur != null && string.Equals(Path.GetFileName(cur.GameName ?? ""), pendingCancel, StringComparison.OrdinalIgnoreCase))
                        {
                            Log("monitor stopped immediately: " + cur.GameName);
                            cur = null; Target = null;
                        }
                        if (target != null && string.Equals(Path.GetFileName(target.Name ?? ""), pendingCancel, StringComparison.OrdinalIgnoreCase)) target = null;
                    }
                    // ----- session handling -----
                    if (target != null && cur != null && IsIgnored(cur.GameName))
                    {
                        Log("monitor dropped ignored app: " + cur.GameName);
                        cur = null; Target = null;
                        if (IsIgnored(target.Name)) target = null;
                    }
                    if (target != null)
                    {
                        if (cur == null || cur.Pid != target.Pid)
                        {
                            if (cur != null) FinalizeCurrent("切换游戏");
                            cur = new GameSession();
                            cur.Pid = target.Pid;
                            cur.GameName = Path.GetFileName(target.Name);
                            cur.StartTime = DateTime.Now;
                            cur.ResolutionX = target.ResolutionX; cur.ResolutionY = target.ResolutionY;
                            cur.ChartCapture = ChartCaptureFor(cur.GameName);
                            if (!cur.ChartCapture) Log("图像数据采集已关闭: " + cur.GameName + "（仅记录基础帧率统计）");
                            ringPos = -1;
                            ResetRolling();
                            instCount = 0; instPos = 0;
                            lastSampleTick = t; lastSampleFrames = 0; lastSampleSumUs = 0;
                            Log("session start: " + cur.GameName + " pid=" + cur.Pid + " res=" + target.ResolutionX + "x" + target.ResolutionY + " flags=0x" + target.Flags.ToString("X") + " fg=" + fgPid);
                        }
                        // v2.37: target always comes from the fresh RTSS snapshot above, no need to re-scan all slots
                        if (target.Offset > 0)
                        {
                            rtss.ConsumeRing(target.Offset, ref ringPos, tmpFts);
                            // v2.45: 按最终输出帧统计（含 DLSS/FSR 帧生成帧）；锁帧后 OSD 显示锁定后的输出帧率。
                            for (int i = 0; i < tmpFts.Count; i++)
                            {
                                cur.Stats.Add(tmpFts[i]);
                                rolling.Add(tmpFts[i]);
                            }
                        }
                        Target = target;
                        GameName = cur.GameName;
                        TargetResX = target.ResolutionX; TargetResY = target.ResolutionY;
                    }
                    else
                    {
                        Target = null;
                        // No RTSS entry for any game (or RTSS is restarting): keep the session as long as
                        // the game process is still alive, so alt-tab/minimize never drops stats mid-match.
                        if (cur != null && IsIgnored(cur.GameName)) { Log("monitor dropped ignored app: " + cur.GameName); cur = null; Target = null; }
                        else if (cur != null && !IsProcessAlive(cur.Pid)) FinalizeCurrent("进程退出");
                    }

                    if (resetRequested)
                    {
                        resetRequested = false;
                        AppEntryInfo keep = target;
                        FinalizeCurrent("手动保存", true);
                        if (keep != null)
                        {
                            cur = new GameSession();
                            cur.Pid = keep.Pid; cur.GameName = Path.GetFileName(keep.Name); cur.StartTime = DateTime.Now;
                            cur.ResolutionX = keep.ResolutionX; cur.ResolutionY = keep.ResolutionY;
                            cur.ChartCapture = ChartCaptureFor(cur.GameName);
                            ringPos = -1; ResetRolling(); instCount = 0; instPos = 0;
                            lastSampleTick = t; lastSampleFrames = 0; lastSampleSumUs = 0;
                            // init ring pos immediately to avoid ingesting old frames
                            rtss.ConsumeRing(keep.Offset, ref ringPos, tmpFts);
                        }
                    }

                    // ----- 1 Hz performance timeline sampling -----
                    if (cur != null)
                    {
                        // v3.01: 每个监控 tick 都同步采样开关，UI 切换后不再等 1 秒才生效
                        bool wantCap = ChartCaptureFor(cur.GameName);
                        if (cur.ChartCapture != wantCap)
                        {
                            cur.ChartCapture = wantCap;
                            Interlocked.Exchange(ref sampleRebaseRequested, wantCap ? 1 : 0);
                        }
                        MaybeSampleSession(t, false);
                    }
                    if (t - lastCleanupTick > 600000 && t > 8000) { lastCleanupTick = t; try { RunReportCleanup("periodic"); } catch { } }

                    // ----- live view (2 Hz, configurable) -----
                    int liveCalcMs = ClampInt(Cfg.LiveRefreshMs, 250, 2000);
                    if (cur != null && (t - lastLiveCalc >= liveCalcMs || lastLiveCalc == 0))
                    {
                        lastLiveCalc = t;
                        LiveView lv = new LiveView();
                        lv.Frames = cur.Stats.Frames;
                        // v2.63: 实时 AVG/1%/0.1% 窗口长度可在设置里调整
                        int avgWinMs = ClampInt(Cfg.LiveAvgWindowMs, 1000, 15000);
                        int low1WinMs = ClampInt(Cfg.LiveLow1WindowMs, 5000, 180000);
                        int low01WinMs = ClampInt(Cfg.LiveLow01WindowMs, 5000, 300000);
                        double liveAvg = rolling.AvgFpsWindow(avgWinMs * 1000);
                        if (double.IsNaN(liveAvg) || liveAvg <= 0) liveAvg = cur.Stats.InstantAvgFps;
                        lv.AvgFps = liveAvg;
                        lv.AvgFtMs = liveAvg > 0 ? 1000.0 / liveAvg : cur.Stats.AvgFtMs;
                        lv.InstantFps = CalcInstantFps(cur.Stats, t, target);
                        // v2.62: 与 FPS 同频刷新（跟随实时计算，去掉原来 1 秒才更新一次的限流）
                        liveLow1 = rolling.LowWindow(1.0, low1WinMs * 1000L);
                        liveLow01 = rolling.LowWindow(0.1, low01WinMs * 1000L);
                        lv.Low1Fps = liveLow1;
                        lv.Low01Fps = liveLow01;
                        lv.SessionSeconds = Math.Max(0, (DateTime.Now - cur.StartTime).TotalSeconds);
                        int memPid = target != null ? target.Pid : cur.Pid;
                        if (memPid > 0)
                        {
                            if (memPid != lastProcMemPid || t - lastProcMemTick >= 1500 || t < lastProcMemTick)
                            {
                                lastProcMemPid = memPid; lastProcMemTick = t;
                                // v2.46: query working set off the monitor thread — opening a large protected game
                                // process can occasionally block for ~0.5s, which used to stall the frame-time ring consumption.
                                if (Interlocked.CompareExchange(ref procMemBusy, 1, 0) == 0)
                                {
                                    int qpid = memPid;
                                    ThreadPool.QueueUserWorkItem(delegate
                                    {
                                        double mb = double.NaN;
                                        try { using (Process procs = Process.GetProcessById(qpid)) { mb = procs.WorkingSet64 / 1048576.0; } }
                                        catch { }
                                        Interlocked.Exchange(ref procMemBits, BitConverter.DoubleToInt64Bits(mb));
                                        Interlocked.Exchange(ref procMemBusy, 0);
                                    });
                                }
                            }
                            lv.ProcMemMb = BitConverter.Int64BitsToDouble(Interlocked.Read(ref procMemBits));
                        }
                        Live = lv;
                    }
                    // ----- OSD -----
                    bool canOsd = Cfg.OsdEnabled && target != null && cur != null && rtss.IsOpen && hub.Current.Source != "无";
                    int needResX = target != null ? target.ResolutionX : 0;
                    int needResY = target != null ? target.ResolutionY : 0;
                    if (canOsd)
                    {
                        if (!osdShown || t - lastOsd >= (dragging ? 33 : Math.Max(250, Cfg.OsdRefreshMs)) || needResX != lastResX || needResY != lastResY || lastOsdEnabled != Cfg.OsdEnabled)
                        {
                            Snapshot snap = hub.Current;
                            int rx = needResX, ry = needResY;
                            string text = OsdComposer.ComposeRowsNew(Cfg, snap, Live, rolling, osdPlainTmp, null, osdGraphLayout, Cfg.SmoothGraph && Cfg.ShowGraph);
                            int mx = 0;
                            for (int pi = 0; pi < osdPlainTmp.Count; pi++) if (osdPlainTmp[pi].Length > mx) mx = osdPlainTmp[pi].Length;
                            osdPlainLines = Math.Max(1, osdPlainTmp.Count);
                            osdPlainMaxChars = Math.Max(8, mx);
                            LastPlainLines = osdPlainTmp.ToArray();
                            osdShown = rtss.WriteOsd(text, false, 0, 0, 0);
                            if (osdShown && !osdLogged)
                            {
                                osdLogged = true; osdFailLogged = false;
                                float lcw, llh; string lmd;
                                RtssProfile.GetCellMetrics(target != null ? target.Name : "", Cfg.OsdScalePct, out lcw, out llh, out lmd);
                                Log("OSD shown slot=" + rtss.MySlot + " res=" + rx + "x" + ry + " anchor=" + Cfg.Anchor + " pos=" + Cfg.PosX + "," + Cfg.PosY + " scale=" + Cfg.OsdScalePct + "% metrics=[" + lmd + "] :: " + text.Replace("\n", " | "));
                            }
                            else if (!osdShown && !osdFailLogged)
                            {
                                osdFailLogged = true;
                                Log("OSD write failed (no free OSD slot or RTSS closed)");
                            }
                            lastOsd = t; lastResX = needResX; lastResY = needResY; lastOsdEnabled = Cfg.OsdEnabled;
                        }
                    }
                    else if (osdShown)
                    {
                        rtss.ReleaseOsd();
                        osdShown = false;
                        osdLogged = false;
                        lastOsdEnabled = Cfg.OsdEnabled;
                        string why = !Cfg.OsdEnabled ? "OSD toggled off" : (!rtss.IsOpen ? "RTSS closed" : (cur == null ? "game exited" : "game not presenting"));
                        Log("OSD released (" + why + ")");
                    }
                    try { UpdateGraphOverlay(target, fgPid); } catch { }
                    // v3.16: 空闲（无游戏会话）时每 5 分钟检查一次，工作集超过 110MB 才在后台线程静默 TrimSelf，游戏运行中不触发。
                    if (cur == null && t > 60000 && t - lastIdleTrimTick > 300000)
                    {
                        lastIdleTrimTick = t;
                        if (Interlocked.CompareExchange(ref idleTrimBusy, 1, 0) == 0)
                        {
                            ThreadPool.QueueUserWorkItem(delegate
                            {
                                try
                                {
                                    long ws = 0;
                                    try { using (Process sp = Process.GetCurrentProcess()) ws = sp.WorkingSet64; } catch { }
                                    if (ws > 110L * 1024 * 1024) MemoryRelease.TrimSelf();
                                }
                                catch { }
                                finally { Interlocked.Exchange(ref idleTrimBusy, 0); }
                            });
                        }
                    }
                  }
                  catch (Exception ex) { Log("monitor tick exception (recovered): " + ex.GetType().Name + ": " + ex.Message); }
                    Thread.Sleep(dragging ? 25 : Math.Max(16, Cfg.PollMs));
                }
            }
            catch (Exception ex) { Log("monitor loop exception: " + ex); }
            finally
            {
                try { FinalizeCurrent("程序退出"); } catch { }
                try { if (rtss.IsOpen) rtss.ReleaseOsd(); } catch { }
            }
        }

        // v2.76: RTSS 的 dwStatFrameTimeBufFramerate 在会话刚建立/加载切换时会残留上一个进程或异常的高值
        // （例如开局直接显示 2768 FPS），必须同时满足：本地已收到足够帧、与帧时间环实测帧率量级一致。
        bool TryValidRtssFps(AppEntryInfo target, FrameStats st, double measuredFps, out double rtFps)
        {
            rtFps = 0;
            if (target == null || target.FtBufFramerate <= 0 || st == null) return false;
            if (st.Frames < 5 || st.SumUs <= 0) return false;
            double f = target.FtBufFramerate / 10.0;
            if (f < 0.5 || f > 2000) return false;
            if (double.IsNaN(measuredFps) || measuredFps <= 0) return false;
            double hi = Math.Max(measuredFps * 3.0, measuredFps + 240.0);
            double lo = measuredFps / 3.0;
            if (f > hi || f < lo) return false;
            rtFps = f;
            return true;
        }

        double CalcInstantFps(FrameStats st, long now, AppEntryInfo target)
        {
            // v2.76: 优先用 RTSS 瞬时帧率，但先做有效性校验，拒绝开局残留的几千帧假值。
            double raw = rolling.AvgFpsWindow(1000000);
            if (double.IsNaN(raw) || raw <= 0) raw = st.InstantAvgFps;
            double rtFps;
            if (TryValidRtssFps(target, st, raw, out rtFps))
            {
                fpsSmooth = rtFps;
                fpsHistN = 0; fpsHistPos = 0;
                return rtFps;
            }
            // 回退：最近 1 秒帧时间窗口 → 三点中值 → EMA 平滑，避免单次窗口抖动直接显示到 OSD。
            if (double.IsNaN(raw) || raw <= 0) return fpsSmooth > 0 ? fpsSmooth : 0;
            fpsHist[fpsHistPos] = raw;
            fpsHistPos = (fpsHistPos + 1) % 3;
            if (fpsHistN < 3) fpsHistN++;
            double med = raw;
            if (fpsHistN == 3)
            {
                double a = fpsHist[0], b = fpsHist[1], c = fpsHist[2];
                med = Math.Max(Math.Min(a, b), Math.Min(Math.Max(a, b), c));
            }
            if (fpsSmooth <= 0) fpsSmooth = med;
            else fpsSmooth += (med - fpsSmooth) * 0.35;
            return fpsSmooth;
        }

        void MaybeSampleSession(long t, bool force)
        {
            GameSession s = cur;
            if (s == null) return;
            if (!s.ChartCapture)
            {
                // v3.01: 关闭后立即停采，并持续把基线跟到当前帧，重新开启时不会出现跨空档大样本
                lastSampleTick = 0; lastSampleFrames = s.Stats.Frames; lastSampleSumUs = s.Stats.SumUs;
                return;
            }
            if (Interlocked.Exchange(ref sampleRebaseRequested, 0) == 1)
            {
                lastSampleTick = 0; lastSampleFrames = s.Stats.Frames; lastSampleSumUs = s.Stats.SumUs;
                return;
            }
            if (lastSampleTick == 0)
            {
                lastSampleTick = t; lastSampleFrames = s.Stats.Frames; lastSampleSumUs = s.Stats.SumUs;
                if (!force) return;
            }
            long dt = t - lastSampleTick;
            if (!force && dt < 1000) return;
            if (force && dt < 250 && s.Samples.Count > 0) return;
            if (dt <= 0) { lastSampleTick = t; lastSampleFrames = s.Stats.Frames; lastSampleSumUs = s.Stats.SumUs; return; }
            int df = s.Stats.Frames - lastSampleFrames;
            double dsumUs = s.Stats.SumUs - lastSampleSumUs;
            // v2.76: 优先采用 RTSS 帧率，但经同一套量级校验；不可用时按实际帧时间和计算。
            AppEntryInfo tr = Target;
            double measured = (df > 0 && dsumUs > 0) ? df * 1e6 / dsumUs : (df > 0 ? df * 1000.0 / dt : 0);
            double fps, rtFps;
            if (TryValidRtssFps(tr, s.Stats, measured, out rtFps)) fps = rtFps;
            else fps = measured;
            if (force && s.Samples.Count == 0 && fps <= 0) fps = s.Stats.InstantAvgFps;
            double elapsed = Math.Max(0, (DateTime.Now - s.StartTime).TotalSeconds);
            ReportSample rs = ReportSample.Capture(elapsed, fps, hub.Current, Live);
            // v2.70: 1% Low / 0.1% Low 直接按这一秒间隔内的原始帧时间统计，不做 60/120 秒滚动
            rs.Low1Fps = s.Stats.LowFpsRange(lastSampleFrames, s.Stats.Frames, 1.0);
            rs.Low01Fps = s.Stats.LowFpsRange(lastSampleFrames, s.Stats.Frames, 0.1);
            if (double.IsNaN(rs.Low1Fps)) rs.Low1Fps = -1;
            if (double.IsNaN(rs.Low01Fps)) rs.Low01Fps = -1;
            lock (stateLock) { if (s.Samples.Count < 28800) s.Samples.Add(rs); }
            lastSampleTick = t; lastSampleFrames = s.Stats.Frames; lastSampleSumUs = s.Stats.SumUs;
        }

        // ---------------- v2.22: 图像数据采集 per-game switch + report library slots / retention ----------------
        /// <summary>Whether the given game (exe name as shown in RTSS) collects "图像数据" (1 Hz samples / csv / html charts). Default = true.</summary>
        public string CurrentGameName
        {
            get { GameSession s = cur; return s != null ? s.GameName : null; }
        }

        public long CurrentSessionStamp
        {
            get { GameSession s = cur; return s != null ? s.StartTime.Ticks : 0L; }
        }

        public int CurrentLiveSampleCount
        {
            get { GameSession s = cur; if (s == null) return -1; lock (stateLock) { return s.Samples != null ? s.Samples.Count : 0; } }
        }

        public bool CurrentLiveChartCapture
        {
            get { GameSession s = cur; return s != null && s.ChartCapture; }
        }

        public double CurrentLiveElapsedSeconds
        {
            get { GameSession s = cur; return s != null ? Math.Max(0, (DateTime.Now - s.StartTime).TotalSeconds) : 0; }
        }

        public double CurrentLiveFps
        {
            get { LiveView lv = Live; return lv != null ? lv.InstantFps : 0; }
        }


        public bool ChartCaptureFor(string gameName)
        {
            if (string.IsNullOrEmpty(gameName)) return true;
            string k = gameName.Trim().ToLowerInvariant();
            lock (chartCfgLock)
            {
                Dictionary<string, bool> map = Cfg != null ? Cfg.GameChartCapture : null;
                if (map == null) return true;
                bool v;
                if (map.TryGetValue(k, out v)) return v;
                // tolerate keys written without .exe
                if (k.EndsWith(".exe") && map.TryGetValue(k.Substring(0, k.Length - 4), out v)) return v;
                if (!k.EndsWith(".exe") && map.TryGetValue(k + ".exe", out v)) return v;
                return true;
            }
        }

        public void SetChartCaptureFor(string gameName, bool enabled)
        {
            if (string.IsNullOrEmpty(gameName)) return;
            string k = gameName.Trim().ToLowerInvariant();
            if (k.EndsWith(".exe")) k = k.Substring(0, k.Length - 4);
            lock (chartCfgLock)
            {
                if (Cfg.GameChartCapture == null) Cfg.GameChartCapture = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                // store base name (no .exe) -> false only; enabled = remove override (default on)
                Cfg.GameChartCapture.Remove(k + ".exe");
                if (enabled) Cfg.GameChartCapture.Remove(k);
                else Cfg.GameChartCapture[k] = false;
            }
            // v3.01: 直接同步到正在运行的对局，不等监控线程下次轮询
            GameSession s = cur;
            if (s != null)
            {
                string cg = Path.GetFileName(s.GameName ?? "").Trim().ToLowerInvariant();
                string ck = Path.GetFileName(gameName ?? "").Trim().ToLowerInvariant();
                if (!ck.EndsWith(".exe")) ck += ".exe";
                if (!cg.EndsWith(".exe")) cg += ".exe";
                if (cg == ck)
                {
                    bool was = s.ChartCapture;
                    s.ChartCapture = enabled;
                    if (enabled && !was) Interlocked.Exchange(ref sampleRebaseRequested, 1);
                    if (!enabled) Interlocked.Exchange(ref sampleRebaseRequested, 0);
                    Log(enabled ? "live sampling enabled: " + s.GameName : "live sampling disabled: " + s.GameName);
                }
            }
        }

        public void InvalidateReportCache()
        {
            reportCache = null;
            ReportRevision++;
        }

        // ---------------- v2.23: report favorites + trimmed report saving ----------------
        public string ResolveReportFavoritesDir()
        {
            return Path.Combine(Resolve(Cfg.ReportDir), "favorites");
        }

        static readonly string[] ReportCompanionExts = new string[] { ".json", ".txt", ".csv", ".html" };

        public bool IsReportFavorite(SessionReport r)
        {
            if (r == null) return false;
            try
            {
                string favDir = ResolveReportFavoritesDir();
                string bn = PerformanceReportStore.BaseNameOf(r);
                return File.Exists(Path.Combine(favDir, bn + ".json")) || File.Exists(Path.Combine(favDir, bn + ".html"));
            }
            catch { return false; }
        }

        /// <summary>Toggle favorite: copy full report (and companions) into reports\favorites. Returns true if now favorited.</summary>
        public bool ToggleFavoriteReport(SessionReport r, out string favPath, out string favDirOut)
        {
            favPath = null; favDirOut = "";
            if (r == null) return false;
            try
            {
                string favDir = ResolveReportFavoritesDir();
                favDirOut = favDir;
                string bn = PerformanceReportStore.BaseNameOf(r);
                string favJson = Path.Combine(favDir, bn + ".json");
                if (File.Exists(favJson))
                {
                    for (int i = 0; i < ReportCompanionExts.Length; i++)
                    {
                        try { string f = Path.Combine(favDir, bn + ReportCompanionExts[i]); if (File.Exists(f)) File.Delete(f); } catch { }
                    }
                    Log("report unfavorited: " + bn);
                    return false;
                }
                string jp;
                PerformanceReportStore.WriteFavoriteFiles(r, favDir, bn, out jp);
                // keep existing csv if source had one
                if (!string.IsNullOrEmpty(r.FilePath))
                {
                    string srcCsv = Path.ChangeExtension(r.FilePath, ".csv");
                    if (File.Exists(srcCsv)) { try { File.Copy(srcCsv, Path.Combine(favDir, bn + ".csv"), true); } catch { } }
                }
                favPath = jp;
                Log("report favorited: " + jp);
                return true;
            }
            catch (Exception ex) { Log("favorite err: " + ex.Message); return false; }
        }

        /// <summary>Trim selected samples [a..b] into a new report file (json/html/txt), optionally also copy to favorites.</summary>
        public SessionReport SaveTrimmedReport(SessionReport src, int a, int b, string baseName, bool alsoFavorite,
            out string jsonPath, out string htmlPath, out string txtPath, out string favPath)
        {
            jsonPath = htmlPath = txtPath = favPath = null;
            SessionReport trimmed = PerformanceReportStore.TrimReport(src, a, b);
            if (trimmed == null) return null;
            try
            {
                if (string.IsNullOrWhiteSpace(baseName))
                    baseName = ReportWriter.Sanitize(trimmed.GameName) + "_trim_" + trimmed.StartTime.ToString("yyyyMMdd-HHmmss");
                baseName = ReportWriter.Sanitize(baseName.Trim());
                if (baseName.Length == 0) baseName = "report_trim_" + trimmed.StartTime.ToString("yyyyMMdd-HHmmss");
                string dir = Resolve(Cfg.ReportDir);
                // v2.79: 文件名冲突时不覆盖其他历史报告；若正好沿用原报告名则允许替换（旧文件随后删除）
                string oldBaseName = !string.IsNullOrEmpty(src.FilePath) ? Path.GetFileNameWithoutExtension(src.FilePath) : "";
                string unique = baseName; int suffix = 2;
                while (!string.Equals(unique, oldBaseName, StringComparison.OrdinalIgnoreCase) && HasReportBase(dir, unique))
                    unique = baseName + "_" + (suffix++);
                baseName = unique;
                PerformanceReportStore.WriteTrimmedFiles(trimmed, dir, baseName, out jsonPath, out htmlPath, out txtPath);
                trimmed.FilePath = jsonPath; trimmed.HtmlPath = htmlPath ?? "";
                // v2.77: 裁切完成后直接删除原报告（旧数据不再保留），含原报告的 .csv / 收藏夹旧副本。
                if (!string.IsNullOrEmpty(src.FilePath))
                {
                    string oldBase = Path.Combine(dir, Path.GetFileNameWithoutExtension(src.FilePath));
                    string newBase = Path.Combine(dir, Path.GetFileNameWithoutExtension(jsonPath));
                    string[] exts = new string[] { ".json", ".txt", ".html", ".csv" };
                    int removedOld = 0;
                    for (int i = 0; i < exts.Length; i++)
                    {
                        string oldFile = oldBase + exts[i];
                        string newFile = newBase + exts[i];
                        if (exts[i] != ".csv" && string.Equals(oldFile, newFile, StringComparison.OrdinalIgnoreCase)) continue;
                        try { if (File.Exists(oldFile)) { File.Delete(oldFile); removedOld++; } } catch { }
                    }
                    try
                    {
                        string oldFavBase = Path.Combine(ResolveReportFavoritesDir(), Path.GetFileNameWithoutExtension(src.FilePath));
                        for (int i = 0; i < exts.Length; i++)
                        {
                            string f = oldFavBase + exts[i];
                            try { if (File.Exists(f)) File.Delete(f); } catch { }
                        }
                    }
                    catch { }
                    if (removedOld > 0) Log("trimmed report replaced original, deleted old files: " + removedOld + " (" + Path.GetFileName(src.FilePath) + ")");
                }
                if (alsoFavorite)
                {
                    string favDir = ResolveReportFavoritesDir();
                    string jp;
                    PerformanceReportStore.WriteFavoriteFiles(trimmed, favDir, baseName, out jp);
                    favPath = jp;
                    trimmed.IsFavorite = true;
                }
                InvalidateReportCache();
                Log("trimmed report saved: " + jsonPath + (alsoFavorite ? " + favorite" : ""));
                return trimmed;
            }
            catch (Exception ex) { Log("trim save failed: " + ex.Message); return null; }
        }

        public static bool HasReportBasePublic(string dir, string baseName) { return HasReportBase(dir, baseName); }

        static bool HasReportBase(string dir, string baseName)
        {
            if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(baseName)) return false;
            for (int i = 0; i < ReportCompanionExts.Length; i++)
                if (File.Exists(Path.Combine(dir, baseName + ReportCompanionExts[i]))) return true;
            return false;
        }

        /// <summary>v2.83: 删除单份报告（含报告目录与收藏夹中的配套文件），带直接路径兜底。</summary>
        public bool DeleteReport(SessionReport r)
        {
            if (r == null) return false;
            try
            {
                int removed = 0;
                string dir = Resolve(Cfg.ReportDir);
                string bn = PerformanceReportStore.BaseNameOf(r);
                if (!string.IsNullOrEmpty(bn)) DeleteReportBase(dir, bn, ref removed);
                // 兜底：直接按 FilePath 删除（防止裁切/重名/旧缓存导致基名不一致）
                if (!string.IsNullOrEmpty(r.FilePath))
                {
                    string fdir = Path.GetDirectoryName(r.FilePath);
                    string fbn = Path.GetFileNameWithoutExtension(r.FilePath);
                    if (!string.IsNullOrEmpty(fdir)) { DeleteReportBase(fdir, fbn, ref removed); DeleteReportBase(dir, fbn, ref removed); }
                    try { DeleteReportBase(ResolveReportFavoritesDir(), fbn, ref removed); } catch { }
                }
                else
                {
                    try { DeleteReportBase(ResolveReportFavoritesDir(), bn, ref removed); } catch { }
                }
                if (removed > 0) { InvalidateReportCache(); ReportRevision++; Log("report deleted: " + bn + " files=" + removed); return true; }
            }
            catch { }
            return false;
        }

        void DeleteReportBase(string dir, string baseName, ref int removed)
        {
            if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(baseName)) return;
            string bp = Path.Combine(dir, baseName);
            for (int i = 0; i < ReportCompanionExts.Length; i++)
            {
                try
                {
                    string f = bp + ReportCompanionExts[i];
                    if (!File.Exists(f)) continue;
                    try { File.SetAttributes(f, FileAttributes.Normal); } catch { }
                    File.Delete(f); removed++;
                }
                catch { }
            }
        }

        /// <summary>v2.78: 日历页「全部删除」——删除报告目录与收藏夹中的全部报告文件（不可恢复）。</summary>
        public int DeleteAllReports()
        {
            int reports = 0, files = 0;
            try
            {
                string dir = Resolve(Cfg.ReportDir);
                reports += DeleteAllReportFilesIn(dir, ref files);
                string favDir = ResolveReportFavoritesDir();
                if (Directory.Exists(favDir)) DeleteAllReportFilesIn(favDir, ref files);
                InvalidateReportCache();
                Log("all reports deleted: reports=" + reports + " files=" + files);
            }
            catch (Exception ex) { Log("delete all reports failed: " + ex.Message); }
            return reports;
        }

        int DeleteAllReportFilesIn(string dir, ref int files)
        {
            int reports = 0;
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return 0;
            try
            {
                string[] all = Directory.GetFiles(dir, "*.json");
                for (int i = 0; i < all.Length; i++)
                {
                    if (!IsOwnedReportJson(all[i])) continue;
                    string bn = Path.Combine(dir, Path.GetFileNameWithoutExtension(all[i]));
                    for (int k = 0; k < ReportCompanionExts.Length; k++)
                    {
                        try
                        {
                            string f = bn + ReportCompanionExts[k];
                            if (File.Exists(f)) { File.Delete(f); files++; }
                        }
                        catch { }
                    }
                    reports++;
                }
            }
            catch { }
            return reports;
        }

        /// <summary>v2.79: 只把 PerfHUD 自己生成的报告 JSON 视为可清理文件，避免误删同目录的用户 JSON/TXT/CSV/HTML。</summary>
        static bool IsOwnedReportJson(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                string head;
                using (StreamReader sr = new StreamReader(path, Encoding.UTF8, true, 4096))
                {
                    char[] buf = new char[4096];
                    int n = sr.Read(buf, 0, buf.Length);
                    head = new string(buf, 0, Math.Max(0, n));
                }
                return head.IndexOf("\"GameName\"", StringComparison.Ordinal) >= 0
                    && head.IndexOf("\"AvgFps\"", StringComparison.Ordinal) >= 0
                    && head.IndexOf("\"Samples\"", StringComparison.Ordinal) >= 0;
            }
            catch { return false; }
        }

        /// <summary>v2.22: enforce report library slots (ReportMaxCount) + retention (ReportRetentionDays). Deletes companion files of purged sessions.</summary>
        public int RunReportCleanup(string reason)
        {
            int removed = 0;
            try
            {
                string dir = Resolve(Cfg.ReportDir);
                if (!Directory.Exists(dir)) return 0;
                int max = Math.Max(10, Math.Min(1000, Cfg.ReportMaxCount));
                int days = Math.Max(1, Math.Min(3650, Cfg.ReportRetentionDays));
                string[] files = Directory.GetFiles(dir, "*.json");
                List<KeyValuePair<string, DateTime>> entries = new List<KeyValuePair<string, DateTime>>();
                for (int i = 0; i < files.Length; i++)
                {
                    if (!IsOwnedReportJson(files[i])) continue; // v2.79: skip unrelated json
                    string baseName = Path.GetFileNameWithoutExtension(files[i]);
                    DateTime t;
                    if (!TryParseStamp(baseName, out t)) t = File.GetLastWriteTimeUtc(files[i]).ToLocalTime();
                    entries.Add(new KeyValuePair<string, DateTime>(files[i], t));
                }
                entries.Sort(delegate(KeyValuePair<string, DateTime> a, KeyValuePair<string, DateTime> b) { return b.Value.CompareTo(a.Value); });
                DateTime cutoff = DateTime.Now.AddDays(-days);
                for (int i = 0; i < entries.Count; i++)
                {
                    string baseName = Path.GetFileNameWithoutExtension(entries[i].Key);
                    // v2.23: favorites folder copies are protected from automatic cleanup
                    try
                    {
                        string favJson = Path.Combine(ResolveReportFavoritesDir(), baseName + ".json");
                        if (File.Exists(favJson)) continue;
                    }
                    catch { }
                    bool overCount = i >= max;
                    bool expired = entries[i].Value < cutoff;
                    if (!overCount && !expired) continue;
                    string bp = Path.Combine(dir, baseName);
                    string[] exts = new string[] { ".json", ".txt", ".csv", ".html" };
                    bool deletedAny = false;
                    for (int e = 0; e < exts.Length; e++)
                    {
                        try
                        {
                            string f = bp + exts[e];
                            if (File.Exists(f)) { File.Delete(f); deletedAny = true; }
                        }
                        catch { }
                    }
                    if (deletedAny) { removed++; Log("report purged (" + reason + "): " + Path.GetFileName(entries[i].Key) + (expired ? " [超过 " + days + " 天]" : " [超出 " + max + " 个栏位]")); }
                }
            }
            catch (Exception ex) { Log("report cleanup err: " + ex.Message); }
            if (removed > 0) { reportCache = null; ReportRevision++; }
            return removed;
        }

        static bool TryParseStamp(string baseName, out DateTime t)
        {
            t = DateTime.MinValue;
            try
            {
                int us = baseName.LastIndexOf('_');
                if (us < 0 || us + 16 > baseName.Length) return false;
                string st = baseName.Substring(us + 1, 15);
                return DateTime.TryParseExact(st, "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out t);
            }
            catch { return false; }
        }

        public List<SessionReport> GetReportSessions(bool forceReload)
        {
            lock (reportStoreLock)
            {
                return GetReportSessionsCore(forceReload);
            }
        }

        List<SessionReport> GetReportSessionsCore(bool forceReload)
        {
            List<SessionReport> result = new List<SessionReport>();
            // v2.73: during a live session only collect samples in memory; do not build/copy a live report or draw charts.
            // The finished report is saved once when the game exits and then loaded/rendered once from disk.
            string dir = Resolve(Cfg.ReportDir);
            try
            {
                bool changed = forceReload || reportCache == null || ReportLibraryChanged(dir);
                if (changed)
                {
                    List<SessionReport> loaded = new List<SessionReport>();
                    string[] files = Directory.Exists(dir) ? Directory.GetFiles(dir, "*.json") : new string[0];
                    int n = files.Length;
                    SessionReport[] slots = new SessionReport[n];
                    long[] lens = new long[n];
                    DateTime[] writes = new DateTime[n];
                    Dictionary<string, ReportFileCacheEntry> next = new Dictionary<string, ReportFileCacheEntry>(StringComparer.OrdinalIgnoreCase);
                    List<int> todo = new List<int>();
                    for (int i = 0; i < n; i++)
                    {
                        try
                        {
                            FileInfo fi = new FileInfo(files[i]);
                            if (!fi.Exists) continue;
                            if (!IsOwnedReportJson(files[i])) continue;
                            lens[i] = fi.Length; writes[i] = fi.LastWriteTimeUtc;
                            ReportFileCacheEntry ce;
                            if (reportFileCache.TryGetValue(files[i], out ce) && ce != null && ce.Report != null && ce.Length == lens[i] && ce.WriteUtc == writes[i])
                            {
                                slots[i] = ce.Report;
                                next[files[i]] = ce;
                            }
                            else todo.Add(i);
                        }
                        catch { }
                    }
                    // v2.72: only parse new/changed files, in parallel on larger libraries
                    if (todo.Count > 0)
                    {
                        SessionReport[] read = new SessionReport[todo.Count];
                        if (todo.Count > 1)
                        {
                            // v3.14: 限制为 2 路并行反序列化，避免 36 份报告同时用 JavaScriptSerializer 解析把峰值内存推到 ~700MB
                            System.Threading.Tasks.Parallel.For(0, todo.Count, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 2 }, delegate(int k)
                            {
                                try { read[k] = PerformanceReportStore.ReadJson(files[todo[k]]); } catch { read[k] = null; }
                            });
                        }
                        else
                        {
                            try { read[0] = PerformanceReportStore.ReadJson(files[todo[0]]); } catch { read[0] = null; }
                        }
                        for (int k = 0; k < todo.Count; k++)
                        {
                            int idx = todo[k];
                            SessionReport r = read[k];
                            slots[idx] = r;
                            if (r != null)
                            {
                                ReportFileCacheEntry ce = new ReportFileCacheEntry();
                                ce.Length = lens[idx]; ce.WriteUtc = writes[idx]; ce.Report = r;
                                next[files[idx]] = ce;
                            }
                        }
                    }
                    for (int i = 0; i < n; i++)
                    {
                        SessionReport r = slots[i];
                        if (r != null && r.Samples != null && (r.Samples.Count > 0 || r.NoChartData)) loaded.Add(r);
                    }
                    loaded.Sort(delegate(SessionReport a, SessionReport b) { return b.StartTime.CompareTo(a.StartTime); });
                    reportCache = loaded;
                    reportFileCache = next;
                    reportCacheStamp = LastWriteStamp(dir);
                    reportCacheCount = n;
                    // v3.14: 批量反序列化（JavaScriptSerializer 临时字典/字符串）会在 LOH 留下大量待回收空间，
                    // 报告库加载完成（后台线程）后整理一次并归还工作集，空闲内存从 ~600MB 降到核心缓存大小。
                    MemoryRelease.TrimSelf();
                }
                if (reportCache != null) result.AddRange(reportCache);
                if (Cfg != null && Cfg.LiveReportDraw) { SessionReport liveRep = BuildLiveReport(); if (liveRep != null) result.Insert(0, liveRep); }
            }
            catch { }
            return result;
        }

        // v3.04: 仅在「实时绘图」开关开启时构建当前对局的实时快照；默认关闭，对局结束后统一生成报告
        SessionReport BuildLiveReport()
        {
            GameSession liveSes = cur;
            if (liveSes == null) return null;
            List<ReportSample> liveSamples = new List<ReportSample>();
            StatsSummary fast = null;
            bool liveCap = liveSes.ChartCapture;
            LiveView lv = Live;
            lock (stateLock)
            {
                if (liveSes.Samples != null) liveSamples.AddRange(liveSes.Samples);
                if (liveSamples.Count == 0)
                {
                    fast = new StatsSummary();
                    fast.Frames = liveSes.Stats.Frames;
                    fast.AvgFps = liveSes.Stats.InstantAvgFps;
                    fast.AvgFtMs = liveSes.Stats.AvgFtMs;
                    fast.MinFps = liveSes.Stats.MaxUs > 0 ? 1e6 / liveSes.Stats.MaxUs : 0;
                    fast.MaxFps = liveSes.Stats.MinUs > 0 ? 1e6 / liveSes.Stats.MinUs : 0;
                    fast.Over33 = liveSes.Stats.Over33; fast.Over50 = liveSes.Stats.Over50;
                    fast.Low1Fps = lv != null && !double.IsNaN(lv.Low1Fps) ? lv.Low1Fps : 0;
                    fast.Low01Fps = lv != null && !double.IsNaN(lv.Low01Fps) ? lv.Low01Fps : 0;
                }
            }
            if (liveSes.Stats.Frames <= 0 && liveSamples.Count == 0) return null;
            SessionReport liveRep = PerformanceReportStore.FromSession(liveSes, hub.Current, true, liveSamples);
            liveRep.Live = true; liveRep.FilePath = ""; liveRep.HtmlPath = "";
            if (liveSamples.Count == 0 && fast != null)
            {
                liveRep.Frames = fast.Frames;
                liveRep.AvgFps = fast.AvgFps; liveRep.AvgFtMs = fast.AvgFtMs;
                liveRep.MinFps = fast.MinFps; liveRep.MaxFps = fast.MaxFps;
                liveRep.Low1Fps = fast.Low1Fps; liveRep.Low01Fps = fast.Low01Fps;
                liveRep.Over33 = fast.Over33; liveRep.Over50 = fast.Over50;
                liveRep.MaxFtMs = fast.MinFps > 0 ? 1000.0 / fast.MinFps : 0;
                liveRep.NoChartData = !liveCap;
            }
            return liveRep;
        }


        static DateTime LastWriteStamp(string dir)
        {
            try
            {
                if (!Directory.Exists(dir)) return DateTime.MinValue;
                DateTime latest = DateTime.MinValue;
                string[] files = Directory.GetFiles(dir, "*.json");
                for (int i = 0; i < files.Length; i++)
                {
                    DateTime w = File.GetLastWriteTimeUtc(files[i]);
                    if (w > latest) latest = w;
                }
                return latest;
            }
            catch { return DateTime.MinValue; }
        }

        bool ReportLibraryChanged(string dir)
        {
            try
            {
                int count = Directory.Exists(dir) ? Directory.GetFiles(dir, "*.json").Length : 0;
                if (count != reportCacheCount) return true;
                DateTime stamp = LastWriteStamp(dir);
                return stamp != reportCacheStamp;
            }
            catch { return false; }
        }

        public string ExportReportHtml(SessionReport r)
        {
            if (r == null) return null;
            try
            {
                string dir = Resolve(Cfg.ReportDir);
                Directory.CreateDirectory(dir);
                string path;
                if (!string.IsNullOrEmpty(r.FilePath)) path = Path.ChangeExtension(r.FilePath, ".html");
                else
                {
                    string baseName = ReportWriter.Sanitize(r.GameName) + "_" + r.StartTime.ToString("yyyyMMdd-HHmmss") + (r.Live ? "_live" : "");
                    path = Path.Combine(dir, baseName + ".html");
                }
                PerformanceReportStore.WriteHtml(r, path);
                r.HtmlPath = path;
                Log("report html exported: " + path);
                return path;
            }
            catch (Exception ex) { Log("export html failed: " + ex.Message); return null; }
        }

        void FinalizeCurrent(string note, bool forceSave = false)
        {
            GameSession s = cur;
            if (s != null) MaybeSampleSession(NowMs(), true);
            cur = null;
            lastSampleTick = 0; lastSampleFrames = 0; lastSampleSumUs = 0;
            if (s == null) return;
            if ((forceSave || cfgAutoSave()) && s.Stats.Frames >= 30)
            {
                string csvPath, jsonPath, htmlPath;
                string txt = ReportWriter.Save(s, hub.Current, Cfg.SaveFrametimeCsv, Resolve(Cfg.ReportDir), out csvPath, out jsonPath, out htmlPath, note);
                if (txt != null)
                {
                    LastReport = txt;
                    LastReportHtml = htmlPath ?? "";
                    reportCache = null;
                    ReportRevision++;
                    Log("report saved: " + txt + (csvPath != null ? " + csv" : "") + (jsonPath != null ? " + json" : "") + (htmlPath != null ? " + html" : "")
                        + " frames=" + s.Stats.Frames + " avg=" + s.Stats.InstantAvgFps.ToString("F1", CultureInfo.InvariantCulture) + " samples=" + s.Samples.Count);
                    try { RunReportCleanup("after-save"); } catch { }
                }
                else { LastReport = "报告保存失败"; Log("report save failed for " + s.GameName); }
            }
            else if (s.Stats.Frames > 0)
            {
                LastReport = "帧数过少未保存 (" + s.Stats.Frames + " 帧)";
            }
        }
        bool cfgAutoSave() { return Cfg.AutoSaveReports; }

        // ---------------- actions ----------------
        public void TakeShot(bool withOsd)
        {
            System.Threading.Interlocked.Increment(ref pendingShots);
            ThreadPool.QueueUserWorkItem(delegate(object o)
            {
                try
                {
                    ShotSettings ss = ResolveShotSettings();
                    Directory.CreateDirectory(ss.Dir);
                    AppEntryInfo t = Target;
                    string baseName = t != null ? ReportWriter.Sanitize(Path.GetFileName(t.Name)) : "desktop";
                    if (baseName.Length > 60) baseName = baseName.Substring(0, 60);
                    // Same naming format as MSI Afterburner: <App>_yyyy_MM_dd_HH_mm_ss_fff.<ext>
                    string stamp = DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss_fff", CultureInfo.InvariantCulture);
                    string path = Path.Combine(ss.Dir, baseName + "_" + stamp + "." + ss.Ext);
                    bool ok = false;
                    bool viaRtss = false;
                    if (t != null && rtss.IsOpen)
                    {
                        rtss.RequestCapture(t.Offset, path, withOsd, ss.Quality);
                        for (int i = 0; i < 80; i++)
                        {
                            Thread.Sleep(50);
                            try
                            {
                                if (File.Exists(path))
                                {
                                    long l1 = new FileInfo(path).Length;
                                    if (l1 > 0)
                                    {
                                        Thread.Sleep(80);
                                        long l2 = new FileInfo(path).Length;
                                        if (l1 == l2 && ShotComplete(path, ss.Ext)) { ok = true; viaRtss = true; break; }
                                    }
                                }
                            }
                            catch { }
                        }
                    }
                    if (!ok)
                    {
                        try { if (File.Exists(path)) File.Delete(path); } catch { }
                        IntPtr fg = Native.GetForegroundWindow();
                        Rectangle r;
                        try { r = (fg != IntPtr.Zero) ? Screen.FromHandle(fg).Bounds : Screen.PrimaryScreen.Bounds; }
                        catch { r = Screen.PrimaryScreen.Bounds; }
                        ok = Native.CaptureScreenToFile(r, path, ss.Ext, ss.Quality);
                    }
                    LastShot = ok ? path : ("截图失败: " + path);
                    Log("shot(" + (withOsd ? "osd" : "clean") + ") -> " + LastShot + (viaRtss ? " [rtss]" : " [gdi]") + " format=" + ss.Ext + " q=" + ss.Quality);
                }
                catch (Exception ex)
                {
                    LastShot = "截图异常: " + ex.Message;
                    Log("shot exception: " + ex);
                }
                finally { System.Threading.Interlocked.Decrement(ref pendingShots); }
            });
        }
        int pendingShots;

        static bool ShotComplete(string path, string ext)
        {
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.Length < 64) return false;
                    byte[] head = new byte[8];
                    fs.Read(head, 0, 8);
                    if (ext == "jpg")
                    {
                        if (head[0] != 0xFF || head[1] != 0xD8) return false;
                        fs.Seek(-2, SeekOrigin.End);
                        byte[] tail = new byte[2];
                        return fs.Read(tail, 0, 2) == 2 && tail[0] == 0xFF && tail[1] == 0xD9;
                    }
                    if (ext == "bmp")
                    {
                        return head[0] == 0x42 && head[1] == 0x4D; // "BM"
                    }
                    // png
                    if (head[0] != 0x89 || head[1] != 0x50) return false;
                    fs.Seek(-8, SeekOrigin.End);
                    byte[] ptail = new byte[8];
                    int n = fs.Read(ptail, 0, 8);
                    return n == 8 && ptail[0] == 0x49 && ptail[1] == 0x45 && ptail[2] == 0x4E && ptail[3] == 0x44; // "IEND"
                }
            }
            catch { return false; }
        }

        protected override void ExitThreadCore()
        {
            Log("==== exit requested ====");
            running = false;
            try { if (graphOverlayTimer != null) { graphOverlayTimer.Stop(); graphOverlayTimer.Dispose(); graphOverlayTimer = null; } } catch { }
            try { if (graphOverlay != null && !graphOverlay.IsDisposed) { graphOverlay.HideOverlay(); graphOverlay.Close(); graphOverlay.Dispose(); graphOverlay = null; } } catch { }
            try { if (desktopOverlayTimer != null) { desktopOverlayTimer.Stop(); desktopOverlayTimer.Dispose(); desktopOverlayTimer = null; } } catch { }
            try { if (desktopOverlay != null && !desktopOverlay.IsDisposed) { desktopOverlay.HideOverlay(); desktopOverlay.Close(); desktopOverlay.Dispose(); desktopOverlay = null; } } catch { }
            try { if (dragOverlay != null && !dragOverlay.IsDisposed) { DragOverlayEx ov = dragOverlay; dragOverlay = null; ov.Close(); } } catch { }
            for (int i = 0; i < 90 && Thread.VolatileRead(ref pendingShots) > 0; i++) Thread.Sleep(50);
            try { if (monThread != null) monThread.Join(8000); } catch { }
            try { if (IsRtssRunning()) RtssProfileApi.RestoreAnchor(); } catch { }
            try { hub.Stop(); } catch { }
            try { if (rtss.IsOpen) { rtss.ReleaseOsd(); rtss.Close(); } } catch { }
            try { if (tray != null) { tray.Visible = false; tray.Dispose(); } } catch { }
            try { if (msgWnd != null) { Native.UnregisterHotKey(msgWnd.Handle, 1); Native.UnregisterHotKey(msgWnd.Handle, 2); Native.UnregisterHotKey(msgWnd.Handle, 3); Native.UnregisterHotKey(msgWnd.Handle, 4); Native.UnregisterHotKey(msgWnd.Handle, 5); msgWnd.Dispose(); } } catch { }
            try { if (panel != null && !panel.IsDisposed) { panel.AllowClose = true; panel.Close(); } } catch { }
            base.ExitThreadCore();
        }
    }

// =====================================================================
    // On-screen drag frame: topmost, non-activating, click-through interior.
    // Drag the top strip to move; drag any border edge / corner to scale the OSD.
    // Right click cancels and restores the original position + scale.
    // =====================================================================
    public class DragOverlayEx : Form
    {
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        const int WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOOLWINDOW = 0x80;
        const int WM_MOUSEACTIVATE = 0x0021, MA_NOACTIVATE = 3;
        const int EDGE_N = 1, EDGE_S = 2, EDGE_W = 4, EDGE_E = 8;

        readonly PerfHudCore core;
        readonly Rectangle screen;
        readonly string origAnchor;
        readonly int origX, origY, origScale;
        readonly float scale;
        readonly int pad, barH, gap, minBarW;
        readonly Font hintFont, coordFont;

        int boxX, boxY, boxW, boxH;
        int curScale;
        Rectangle startBox;
        int startScale;
        Point downScreen;
        int dragMode;              // 0 none, 1 move, 2 resize
        int resizeEdges;
        bool watchRelease;
        Rectangle barScreen = Rectangle.Empty;
        Rectangle formBounds = Rectangle.Empty;
        readonly System.Windows.Forms.Timer releaseWatch = new System.Windows.Forms.Timer();

        public DragOverlayEx(PerfHudCore core, Rectangle screen, int x, int y, int w, int h,
            string origAnchor, int origX, int origY, int origScale)
        {
            this.core = core; this.screen = screen;
            this.origAnchor = origAnchor; this.origX = origX; this.origY = origY; this.origScale = origScale;
            boxX = x; boxY = y; boxW = w; boxH = h; curScale = origScale;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = Math.Max(1f, g.DpiX / 96f);
            pad = S(12); barH = S(28); gap = S(4); minBarW = S(440);
            hintFont = new Font("Microsoft YaHei UI", 12.5f * scale, FontStyle.Bold, GraphicsUnit.Pixel);
            coordFont = new Font("Consolas", 12.5f * scale, FontStyle.Bold, GraphicsUnit.Pixel);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.Magenta;
            TransparencyKey = Color.Magenta;
            DoubleBuffered = true;
            Cursor = Cursors.SizeAll;
            Text = "PerfHUD 定位";
            releaseWatch.Interval = 40;
            releaseWatch.Tick += delegate(object o, EventArgs e)
            {
                if (dragMode != 0 && watchRelease && (Control.MouseButtons & MouseButtons.Left) == 0)
                {
                    finishDrag();
                }
            };
            UpdateWindowBounds();
        }

        int S(float v) { return (int)Math.Round(v * scale); }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
                return cp;
            }
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOUSEACTIVATE) { m.Result = (IntPtr)MA_NOACTIVATE; return; }
            base.WndProc(ref m);
        }
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ApplyFormBounds();
        }

        void ApplyFormBounds()
        {
            if (formBounds.Width <= 0 || formBounds.Height <= 0) return;
            SetWindowPos(Handle, new IntPtr(-1), formBounds.X, formBounds.Y, formBounds.Width, formBounds.Height, 0x0004 | 0x0010 | 0x0002 | 0x0001);
        }

        void UpdateWindowBounds()
        {
            int boxWpx = Math.Max(boxW + pad * 2, minBarW);
            int formH = barH + gap + pad + boxH + pad;
            int fx = boxX - pad;
            if (fx + boxWpx > screen.Right) fx = screen.Right - boxWpx;
            if (fx < screen.Left) fx = screen.Left;
            int fy = boxY - pad - barH - gap;
            if (fy < screen.Top) fy = screen.Top;
            formBounds = new Rectangle(fx, fy, boxWpx, formH);
            SetBounds(fx, fy, boxWpx, formH);
            if (IsHandleCreated) ApplyFormBounds();

            int boxLocalX = boxX - fx;
            int barW = Math.Min(boxWpx - S(8), Math.Max(S(360), boxW + pad * 2));
            int barX = boxLocalX + boxW / 2 - barW / 2;
            if (barX < S(4)) barX = S(4);
            if (barX + barW > boxWpx - S(4)) barX = boxWpx - S(4) - barW;
            if (barX < S(4)) barX = S(4);
            Rectangle barLocal = new Rectangle(barX, S(2), Math.Max(S(80), barW), barH);
            barScreen = new Rectangle(fx + barLocal.X, fy + barLocal.Y, barLocal.Width, barLocal.Height);
        }

        Rectangle BoxScreen { get { return new Rectangle(boxX, boxY, boxW, boxH); } }

        void MoveBox(int nx, int ny)
        {
            int maxX = Math.Max(1, screen.Right - boxW);
            int maxY = Math.Max(2, screen.Bottom - boxH);
            if (nx < screen.Left + 1) nx = screen.Left + 1; else if (nx > maxX) nx = maxX;
            if (ny < screen.Top + 2) ny = screen.Top + 2; else if (ny > maxY) ny = maxY;
            if (nx == boxX && ny == boxY) return;
            boxX = nx; boxY = ny;
            UpdateWindowBounds();
            core.DragMoveTo(boxX, boxY);
            Invalidate();
        }

        void ResizeTo(Point sp)
        {
            bool w = (resizeEdges & EDGE_W) != 0, e = (resizeEdges & EDGE_E) != 0;
            bool n = (resizeEdges & EDGE_N) != 0, s = (resizeEdges & EDGE_S) != 0;
            double rx = 1.0, ry = 1.0;
            if (w) rx = (startBox.Right - sp.X) / (double)Math.Max(1, startBox.Width);
            else if (e) rx = (sp.X - startBox.Left) / (double)Math.Max(1, startBox.Width);
            if (n) ry = (startBox.Bottom - sp.Y) / (double)Math.Max(1, startBox.Height);
            else if (s) ry = (sp.Y - startBox.Top) / (double)Math.Max(1, startBox.Height);
            double ratio;
            if ((w || e) && (n || s)) ratio = (rx + ry) / 2.0;
            else if (w || e) ratio = rx;
            else ratio = ry;

            // Opposite edge / corner stays anchored while scaling
            int anchorX = w ? startBox.Right : startBox.Left;
            int anchorY = n ? startBox.Bottom : startBox.Top;
            int availW = w ? anchorX - (screen.Left + 1) : screen.Right - anchorX;
            int availH = n ? anchorY - (screen.Top + 2) : screen.Bottom - anchorY;
            double maxRatio = Math.Min(availW / (double)Math.Max(1, startBox.Width), availH / (double)Math.Max(1, startBox.Height));
            double minRatio = 50.0 / startScale;
            double capRatio = Math.Min(600.0 / startScale, maxRatio);
            if (capRatio < minRatio) capRatio = minRatio;
            if (ratio < minRatio) ratio = minRatio;
            if (ratio > capRatio) ratio = capRatio;

            int newScale = (int)Math.Round(startScale * ratio);
            if (newScale < 50) newScale = 50;
            if (newScale > 600) newScale = 600;
            int maxFitScale = (int)Math.Floor(startScale * capRatio);
            if (maxFitScale > 600) maxFitScale = 600;
            if (maxFitScale < 50) maxFitScale = 50;
            if (newScale > maxFitScale) newScale = maxFitScale;

            double r2 = newScale / (double)startScale;
            int nw = Math.Max(S(120), (int)Math.Round(startBox.Width * r2));
            int nh = Math.Max(S(70), (int)Math.Round(startBox.Height * r2));
            if (nw > availW) nw = Math.Max(S(120), availW);
            if (nh > availH) nh = Math.Max(S(70), availH);
            int nx = w ? anchorX - nw : anchorX;
            int ny = n ? anchorY - nh : anchorY;
            if (nx < screen.Left + 1) nx = screen.Left + 1;
            if (ny < screen.Top + 2) ny = screen.Top + 2;

            if (nx == boxX && ny == boxY && nw == boxW && nh == boxH && newScale == curScale) return;
            boxX = nx; boxY = ny; boxW = nw; boxH = nh; curScale = newScale;
            UpdateWindowBounds();
            core.DragResizeTo(boxX, boxY, curScale);
            Invalidate();
        }

        int EdgeOuter { get { return S(10); } }
        int EdgeInner { get { return S(6); } }

        int HitEdges(Point sp)
        {
            Rectangle b = BoxScreen;
            int o = EdgeOuter, i = EdgeInner;
            int edges = 0;
            bool inY = sp.Y >= b.Top - o && sp.Y <= b.Bottom + o;
            bool inX = sp.X >= b.Left - o && sp.X <= b.Right + o;
            if (inY && sp.X >= b.Left - o && sp.X <= b.Left + i) edges |= EDGE_W;
            if (inY && sp.X >= b.Right - i && sp.X <= b.Right + o) edges |= EDGE_E;
            if (inX && sp.Y >= b.Top - o && sp.Y <= b.Top + i) edges |= EDGE_N;
            if (inX && sp.Y >= b.Bottom - i && sp.Y <= b.Bottom + o) edges |= EDGE_S;
            return edges;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (dragMode == 0) Cursor = Cursors.Default;
        }

        Cursor CursorForEdges(int edges)
        {
            bool w = (edges & EDGE_W) != 0, e = (edges & EDGE_E) != 0;
            bool n = (edges & EDGE_N) != 0, s = (edges & EDGE_S) != 0;
            if ((w && n) || (e && s)) return Cursors.SizeNWSE;
            if ((e && n) || (w && s)) return Cursors.SizeNESW;
            if (w || e) return Cursors.SizeWE;
            if (n || s) return Cursors.SizeNS;
            return Cursors.SizeAll;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Point sp = PointToScreen(e.Location);
            if (e.Button == MouseButtons.Right) { CancelDrag(); return; }
            if (e.Button != MouseButtons.Left) return;
            int edges = 0;
            if (barScreen.Contains(sp))
            {
                dragMode = 1; resizeEdges = 0;
            }
            else
            {
                edges = HitEdges(sp);
                if (edges == 0) return; // interior (transparent) or stray pixel
                dragMode = 2; resizeEdges = edges;
            }
            downScreen = sp;
            startBox = BoxScreen;
            startScale = curScale;
            watchRelease = (Control.MouseButtons & MouseButtons.Left) != 0;
            if (watchRelease) releaseWatch.Start();
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point sp = PointToScreen(e.Location);
            if (dragMode == 0)
            {
                if (barScreen.Contains(sp)) Cursor = Cursors.SizeAll;
                else
                {
                    int edges = HitEdges(sp);
                    if (edges != 0) Cursor = CursorForEdges(edges);
                    else Cursor = Cursors.Default;
                }
                return;
            }
            if (dragMode == 1)
            {
                MoveBox(startBox.X + (sp.X - downScreen.X), startBox.Y + (sp.Y - downScreen.Y));
            }
            else if (dragMode == 2)
            {
                ResizeTo(sp);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || dragMode == 0) return;
            Point sp = PointToScreen(e.Location);
            if (dragMode == 1) MoveBox(startBox.X + (sp.X - downScreen.X), startBox.Y + (sp.Y - downScreen.Y));
            else if (dragMode == 2) ResizeTo(sp);
            finishDrag();
        }

        void finishDrag()
        {
            if (dragMode == 0) { Close(); return; }
            dragMode = 0;
            watchRelease = false;
            releaseWatch.Stop();
            Capture = false;
            core.DragCommit(boxX, boxY, curScale);
            Close();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (dragMode != 0 && !Capture && !IsDisposed)
            {
                dragMode = 0;
                watchRelease = false;
                releaseWatch.Stop();
                core.RestorePosition(origAnchor, origX, origY, origScale);
                Close();
            }
        }

        public void CancelDrag()
        {
            if (IsDisposed) return;
            dragMode = 0;
            watchRelease = false;
            releaseWatch.Stop();
            core.RestorePosition(origAnchor, origX, origY, origScale);
            Close();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            releaseWatch.Stop();
            if (dragMode != 0)
            {
                dragMode = 0;
                core.RestorePosition(origAnchor, origX, origY, origScale);
            }
            try { hintFont.Dispose(); coordFont.Dispose(); } catch { }
            base.OnFormClosed(e);
        }

        void DrawBarText(Graphics g, Rectangle bar)
        {
            string coord = "X " + boxX + "  Y " + boxY + "  " + curScale + "%";
            SizeF csz = g.MeasureString(coord, coordFont);
            string[] hints = new string[] {
                "拖顶部条移动 · 拖边框/角缩放 · 右键取消",
                "拖顶部条移动 · 拖边框缩放 · 右键取消",
                "拖边框缩放 · 右键取消",
                "缩放"
            };
            string hint = hints[hints.Length - 1];
            for (int i = 0; i < hints.Length; i++)
            {
                SizeF hsz = g.MeasureString(hints[i], hintFont);
                if (hsz.Width + csz.Width + S(26) <= bar.Width) { hint = hints[i]; break; }
            }
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Alignment = StringAlignment.Near;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                using (SolidBrush tb = new SolidBrush(Theme.G(212)))
                    g.DrawString(hint, hintFont, tb, new RectangleF(bar.X + S(8), bar.Y, bar.Width - S(12), bar.Height), sf);
                if (bar.Width > csz.Width + S(40))
                {
                    sf.Alignment = StringAlignment.Far;
                    using (SolidBrush cb = new SolidBrush(Theme.G(201)))
                        g.DrawString(coord, coordFont, cb, new RectangleF(bar.X, bar.Y, bar.Width - S(8), bar.Height), sf);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            int boxLX = boxX - formBounds.X;
            int boxLY = boxY - formBounds.Y;
            int o = EdgeOuter, inn = EdgeInner;
            // Big opaque grab bands along all four sides + four corners (must not be Magenta:
            // TransparencyKey pixels are click-through, which previously made thin borders impossible to grab).
            Color bandCol = Theme.G(34);
            using (SolidBrush band = new SolidBrush(bandCol))
            {
                g.FillRectangle(band, boxLX - o, boxLY - o, boxW + o * 2, o + inn);                 // top
                g.FillRectangle(band, boxLX - o, boxLY + boxH - inn, boxW + o * 2, o + inn);     // bottom
                g.FillRectangle(band, boxLX - o, boxLY - o, o + inn, boxH + o * 2);               // left
                g.FillRectangle(band, boxLX + boxW - inn, boxLY - o, o + inn, boxH + o * 2);     // right
            }
            using (Pen outer = new Pen(Theme.G(164), S(2.5f)))
                g.DrawRectangle(outer, boxLX - o, boxLY - o, boxW + o * 2, boxH + o * 2);
            using (Pen inner = new Pen(Theme.G(207), S(1.2f)))
                g.DrawRectangle(inner, boxLX - 1, boxLY - 1, boxW + 2, boxH + 2);

            // corner handles
            using (SolidBrush cb = new SolidBrush(Theme.G(164)))
            using (SolidBrush dot = new SolidBrush(Theme.G(19)))
            {
                int sz = S(18);
                int[] cx2 = new int[] { boxLX - o, boxLX + boxW + o - sz, boxLX - o, boxLX + boxW + o - sz };
                int[] cy2 = new int[] { boxLY - o, boxLY - o, boxLY + boxH + o - sz, boxLY + boxH + o - sz };
                for (int k = 0; k < 4; k++)
                {
                    g.FillRectangle(cb, cx2[k], cy2[k], sz, sz);
                    g.FillRectangle(dot, cx2[k] + S(5), cy2[k] + S(5), S(8), S(8));
                }
                // edge midpoint grip pills (long bright handles so each side is obviously stretchable)
                int gl = S(52), gt = S(6), gp = S(5);
                int mx = boxLX + boxW / 2 - gl / 2;
                int my = boxLY + boxH / 2 - gl / 2;
                g.FillRectangle(cb, mx, boxLY - o + gp, gl, gt);                      // top
                g.FillRectangle(cb, mx, boxLY + boxH + o - gp - gt, gl, gt);          // bottom
                g.FillRectangle(cb, boxLX - o + gp, my, gt, gl);                      // left
                g.FillRectangle(cb, boxLX + boxW + o - gp - gt, my, gt, gl);          // right
            }

            // top hint bar (move handle)
            Rectangle bar = new Rectangle(barScreen.X - formBounds.X, barScreen.Y - formBounds.Y, barScreen.Width, barScreen.Height);
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(238, 18, 18, 18))) g.FillRectangle(bg, bar);
            using (Pen bp = new Pen(Theme.G(202), 1f)) g.DrawRectangle(bp, bar.X, bar.Y, bar.Width - 1, bar.Height - 1);
            DrawBarText(g, bar);
        }
    }
    public static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Native.SetProcessDPIAware();
            // v2.32: keep GC pauses short so UI / game overlay updates do not hitch
            try { System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency; } catch { }
            string exeDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            bool createdNew;
            using (Mutex one = new Mutex(true, "PerfHUD_SingleInstance_v1", out createdNew))
            {
                if (!createdNew)
                {
                    MessageWindow.SendControl(5); // ask running instance to show panel
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                // v2.28: SetUnhandledExceptionMode must be called BEFORE any control/window is created
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                PerfHudCore core = new PerfHudCore(exeDir);
                // v2.27: never crash with the WinForms unhandled-exception dialog; log and keep running
                Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs te)
                {
                    try { core.Log("ui exception: " + te.Exception.GetType().Name + ": " + te.Exception.Message); } catch { }
                };
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--panel") core.ShowPanel();
                }
                // v2.59: 第一次打开（新配置或旧配置首次升级）自动显示主页面
                if (!core.Cfg.FirstRunShown)
                {
                    core.Cfg.FirstRunShown = true;
                    core.SaveConfig();
                    if (args.Length == 0) core.ShowPanelSoon(150);
                }
                Application.Run(core);
            }
        }
    }
}


