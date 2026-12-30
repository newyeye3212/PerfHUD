using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace PerfHud
{
    /// <summary>One 1 Hz sample of frame rate + hardware state for a game session.</summary>
    public class ReportSample
    {
        public double T;             // seconds since session start
        public double Fps;
        public double FrameMs;
        public double CpuLoad = -1, CpuTemp = -1, CpuClock = -1, CpuPower = -1, CpuVoltage = -1, CpuFan = -1;
        public double CpuCcd0Clock = -1, CpuCcd1Clock = -1; // v2.30: AMD 双 CCD 平均频率（单 CCD 时不拆分，均为 -1）
        public double CpuPClock = -1, CpuEClock = -1, CpuLpeClock = -1; // v2.30: Intel 大小核 / LPE 能效核平均频率（无该类核心为 -1）
        public double GpuLoad = -1, GpuD3DLoad = -1, GpuTemp = -1, GpuHot = -1, GpuClock = -1;
        public double GpuPower = -1, GpuFan = -1, GpuMemClock = -1, GpuMemTemp = -1;
        public double VramUsedMb = -1, VramTotalMb = -1, VramPct = -1;
        public double RamUsedMb = -1, RamTotalMb = -1, RamPct = -1, RamTemp = -1;
        public double ProcMemMb = -1;

        static double V(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v) || v < 0) return -1;
            return v;
        }

        public static ReportSample Capture(double t, double fps, Snapshot s, LiveView lv)
        {
            ReportSample r = new ReportSample();
            r.T = Math.Max(0, t);
            r.Fps = (double.IsNaN(fps) || double.IsInfinity(fps) || fps < 0) ? 0 : fps;
            r.FrameMs = r.Fps > 0 ? 1000.0 / r.Fps : 0;
            if (s != null)
            {
                r.CpuLoad = V(s.CpuLoad);
                r.CpuTemp = V(s.CpuTemp);
                r.CpuClock = V(s.CpuClock);
                r.CpuPower = V(s.CpuPower);
                double cv = !double.IsNaN(s.Vcore) ? s.Vcore : s.CpuVoltage;
                r.CpuVoltage = V(cv);
                r.CpuFan = V(s.CpuFan);
                // v2.29: average per-CCD clocks from Snapshot.CoreClock (AMD Ryzen only)
                string cpuName = s.CpuName ?? "";
                bool isAmd = cpuName.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0 || cpuName.IndexOf("Ryzen", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isAmd && s.CoreClock != null && s.CoreCount > 0)
                {
                    int cc = Math.Min(s.CoreCount, s.CoreClock.Length);
                    if (cc > 8)
                    {
                        int half = cc / 2;
                        double sum0 = 0, sum1 = 0; int n0 = 0, n1 = 0;
                        for (int k = 0; k < cc; k++)
                        {
                            double cv2 = s.CoreClock[k];
                            if (double.IsNaN(cv2) || cv2 <= 0) continue;
                            if (k < half) { sum0 += cv2; n0++; } else { sum1 += cv2; n1++; }
                        }
                        r.CpuCcd0Clock = n0 > 0 ? sum0 / n0 : -1;
                        r.CpuCcd1Clock = n1 > 0 ? sum1 / n1 : -1;
                    }
                    // 单 CCD 不做拆分，回退显示整体频率
                }
                else if (s.CoreClock != null && s.CoreCount > 2)
                {
                    // v2.30: Intel 混合架构按 EfficiencyClass 区分大核心(P) / 小核心(E) / LPE 能效核
                    byte[] cls = CoreTopology.GetCoreEfficiencyClasses();
                    int cc = Math.Min(s.CoreCount, Math.Min(s.CoreClock.Length, cls != null ? cls.Length : 0));
                    if (cc > 0 && cls != null)
                    {
                        SortedSet<int> distinct = new SortedSet<int>();
                        for (int k = 0; k < cc; k++) distinct.Add(cls[k]);
                        if (distinct.Count >= 2)
                        {
                            List<int> vals = new List<int>(distinct);
                            int cMin = vals[0], cMax = vals[vals.Count - 1];
                            double sumP = 0, sumE = 0, sumL = 0; int nP = 0, nE = 0, nL = 0;
                            for (int k = 0; k < cc; k++)
                            {
                                double cv2 = s.CoreClock[k];
                                if (double.IsNaN(cv2) || cv2 <= 0) continue;
                                int c = cls[k];
                                if (c == cMin) { sumP += cv2; nP++; }
                                else if (vals.Count >= 3 && c == cMax) { sumL += cv2; nL++; }
                                else { sumE += cv2; nE++; }
                            }
                            r.CpuPClock = nP > 0 ? sumP / nP : -1;
                            r.CpuEClock = nE > 0 ? sumE / nE : -1;
                            if (vals.Count >= 3) r.CpuLpeClock = nL > 0 ? sumL / nL : -1;
                        }
                    }
                }
                r.GpuLoad = V(s.GpuLoad);
                r.GpuD3DLoad = V(s.GpuD3DLoad);
                r.GpuTemp = V(s.GpuTemp);
                r.GpuHot = V(s.GpuHot);
                r.GpuClock = V(s.GpuClock);
                r.GpuPower = V(s.GpuPower);
                r.GpuFan = V(s.GpuFan);
                r.GpuMemClock = V(s.GpuMemClock);
                r.GpuMemTemp = V(s.GpuMemTemp);
                r.VramUsedMb = V(s.GpuVramUsedMb);
                r.VramTotalMb = V(s.GpuVramTotalMb);
                r.VramPct = V(s.GpuVramPct);
                if (r.VramPct < 0 && r.VramUsedMb >= 0 && r.VramTotalMb > 0)
                    r.VramPct = 100.0 * r.VramUsedMb / r.VramTotalMb;
                r.RamUsedMb = V(s.RamUsedMb);
                r.RamTotalMb = V(s.RamTotalMb);
                r.RamPct = V(s.RamPct);
                if (r.RamPct < 0 && r.RamUsedMb >= 0 && r.RamTotalMb > 0)
                    r.RamPct = 100.0 * r.RamUsedMb / r.RamTotalMb;
                r.RamTemp = V(s.RamTemp);
            }
            if (lv != null) r.ProcMemMb = V(lv.ProcMemMb);
            return r;
        }
    }

    public class SessionReport
    {
        public string GameName = "";
        public int Pid;
        public DateTime StartTime;
        public DateTime EndTime;
        public double DurationSeconds;
        public int ResolutionX, ResolutionY;
        public string CpuName = "", GpuName = "";
        public int CpuCores, CpuThreads;
        public double RamTotalMb, VramTotalMb;
        public int Frames;
        public double AvgFps, MaxFps, MinFps, Low1Fps, Low01Fps, AvgFtMs, MaxFtMs;
        public int Over33, Over50;
        public bool Live;
        public bool NoChartData;   // v2.22: this game has 图像数据采集 disabled — summary only, no 1 Hz samples
        public bool Trimmed;       // v2.23: this report is a trimmed segment saved as a new report
        public double TrimStartSeconds, TrimEndSeconds, OriginalDurationSeconds;
        public bool FpsSmoothed;   // v2.48: sample Fps already 5s-smoothed
        public bool MetricsSmoothed; // v2.49: hardware metrics already 5s-smoothed
        public List<ReportSample> Samples = new List<ReportSample>();
        [ScriptIgnore] public string FilePath = "";
        [ScriptIgnore] public string HtmlPath = "";
        [ScriptIgnore] public bool IsFavorite = false;
    }

    public class MetricDef
    {
        public string Id, Title, Unit;
        public int Decimals;
        public Color Color;
        public Func<ReportSample, double> Get;
        public double FixedMax; // 0 = auto

        public string Format(double v)
        {
            if (double.IsNaN(v) || v < 0) return "--";
            return v.ToString(Decimals > 0 ? "F" + Decimals : "F0", CultureInfo.InvariantCulture) + (string.IsNullOrEmpty(Unit) ? "" : (" " + Unit));
        }
    }

    public static class ReportMetrics
    {
        public static readonly List<MetricDef> All = Build();

        static List<MetricDef> Build()
        {
            List<MetricDef> a = new List<MetricDef>();
            Color blue = Color.FromArgb(56, 189, 248);
            Color amber = Color.FromArgb(245, 158, 11);
            Color coral = Color.FromArgb(248, 113, 113);
            Color green = Color.FromArgb(52, 211, 153);
            Color teal = Color.FromArgb(45, 212, 191);
            Color violet = Color.FromArgb(167, 139, 250);
            Color orange = Color.FromArgb(251, 146, 60);

            Add(a, "fps", "FPS", "", 0, blue, 0, delegate(ReportSample s) { return s.Fps; });
            // v2.36: 1% Low / 0.1% Low 也进入图表指标下拉（滚动低帧窗口值，由 ReportView 计算）
            Add(a, "fps_low1", "FPS 1% Low", "", 1, Color.FromArgb(250, 204, 21), 0, null);
            Add(a, "fps_low01", "FPS 0.1% Low", "", 1, Color.FromArgb(244, 114, 182), 0, null);
            Add(a, "frametime", "帧时间", "ms", 2, orange, 0, delegate(ReportSample s) { return s.FrameMs > 0 ? s.FrameMs : (s.Fps > 0 ? 1000.0 / s.Fps : -1); });
            Add(a, "cpu_load", "处理器占用", "%", 0, amber, 100, delegate(ReportSample s) { return s.CpuLoad; });
            Add(a, "cpu_temp", "处理器温度", "°C", 0, coral, 100, delegate(ReportSample s) { return s.CpuTemp; });
            Add(a, "cpu_clock", "处理器频率", "MHz", 0, amber, 0, delegate(ReportSample s) { return s.CpuClock; });
            Add(a, "cpu_ccd0", "CCD0 频率", "MHz", 0, amber, 0, delegate(ReportSample s) { return s.CpuCcd0Clock; });
            Add(a, "cpu_ccd1", "CCD1 频率", "MHz", 0, amber, 0, delegate(ReportSample s) { return s.CpuCcd1Clock; });
            Add(a, "cpu_pcore", "大核心频率", "MHz", 0, amber, 0, delegate(ReportSample s) { return s.CpuPClock; });
            Add(a, "cpu_ecore", "小核心频率", "MHz", 0, amber, 0, delegate(ReportSample s) { return s.CpuEClock; });
            Add(a, "cpu_lpe", "LPE 能效核频率", "MHz", 0, amber, 0, delegate(ReportSample s) { return s.CpuLpeClock; });
            Add(a, "cpu_power", "处理器功耗", "W", 0, amber, 0, delegate(ReportSample s) { return s.CpuPower; });
            Add(a, "cpu_voltage", "CPU 电压", "V", 3, teal, 0, delegate(ReportSample s) { return s.CpuVoltage; });
            Add(a, "cpu_fan", "处理器风扇", "RPM", 0, teal, 0, delegate(ReportSample s) { return s.CpuFan; });
            Add(a, "gpu_d3d", "显卡占用 (D3D)", "%", 0, green, 100, delegate(ReportSample s) { return s.GpuD3DLoad >= 0 ? s.GpuD3DLoad : s.GpuLoad; });
            Add(a, "gpu_total", "显卡占用 (Total)", "%", 0, green, 100, delegate(ReportSample s) { return s.GpuLoad; });
            Add(a, "gpu_temp", "显卡温度", "°C", 0, coral, 100, delegate(ReportSample s) { return s.GpuTemp; });
            Add(a, "gpu_hot", "显卡热点温度", "°C", 0, coral, 110, delegate(ReportSample s) { return s.GpuHot; });
            Add(a, "gpu_clock", "显卡频率", "MHz", 0, green, 0, delegate(ReportSample s) { return s.GpuClock; });
            Add(a, "gpu_power", "显卡功耗", "W", 0, green, 0, delegate(ReportSample s) { return s.GpuPower; });
            Add(a, "gpu_mem_clock", "显存频率", "MHz", 0, green, 0, delegate(ReportSample s) { return s.GpuMemClock; });
            Add(a, "vram_pct", "显存占用", "%", 0, teal, 100, delegate(ReportSample s) { return s.VramPct; });
            Add(a, "vram_gb", "显存占用量", "GB", 2, teal, 0, delegate(ReportSample s) { return s.VramUsedMb >= 0 ? s.VramUsedMb / 1024.0 : -1; });
            Add(a, "vram_temp", "显存温度", "°C", 0, coral, 110, delegate(ReportSample s) { return s.GpuMemTemp; });
            Add(a, "ram_pct", "内存占用", "%", 0, violet, 100, delegate(ReportSample s) { return s.RamPct; });
            Add(a, "ram_gb", "内存占用量", "GB", 1, violet, 0, delegate(ReportSample s) { return s.RamUsedMb >= 0 ? s.RamUsedMb / 1024.0 : -1; });
            Add(a, "ram_temp", "内存温度", "°C", 0, violet, 100, delegate(ReportSample s) { return s.RamTemp; });
            Add(a, "proc_mem", "游戏内存", "GB", 2, violet, 0, delegate(ReportSample s) { return s.ProcMemMb >= 0 ? s.ProcMemMb / 1024.0 : -1; });
            Add(a, "gpu_fan", "显卡风扇", "RPM", 0, green, 0, delegate(ReportSample s) { return s.GpuFan; });
            return a;
        }

        static void Add(List<MetricDef> a, string id, string title, string unit, int dec, Color c, double fixedMax, Func<ReportSample, double> get)
        {
            MetricDef m = new MetricDef();
            m.Id = id; m.Title = title; m.Unit = unit; m.Decimals = dec; m.Color = c; m.FixedMax = fixedMax; m.Get = get;
            a.Add(m);
        }

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return i;
            return 0;
        }
    }

    public static class PerformanceReportStore
    {
        static JavaScriptSerializer NewSerializer()
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            return js;
        }

        public static bool Valid(double v) { return !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0; }

        static ReportSample CloneSample(ReportSample s)
        {
            ReportSample c = new ReportSample();
            c.T = s.T; c.Fps = s.Fps; c.FrameMs = s.FrameMs;
            c.CpuLoad = s.CpuLoad; c.CpuTemp = s.CpuTemp; c.CpuClock = s.CpuClock; c.CpuPower = s.CpuPower; c.CpuVoltage = s.CpuVoltage; c.CpuFan = s.CpuFan;
            c.CpuCcd0Clock = s.CpuCcd0Clock; c.CpuCcd1Clock = s.CpuCcd1Clock; c.CpuPClock = s.CpuPClock; c.CpuEClock = s.CpuEClock; c.CpuLpeClock = s.CpuLpeClock;
            c.GpuLoad = s.GpuLoad; c.GpuD3DLoad = s.GpuD3DLoad; c.GpuTemp = s.GpuTemp; c.GpuHot = s.GpuHot; c.GpuClock = s.GpuClock;
            c.GpuPower = s.GpuPower; c.GpuFan = s.GpuFan; c.GpuMemClock = s.GpuMemClock; c.GpuMemTemp = s.GpuMemTemp;
            c.VramUsedMb = s.VramUsedMb; c.VramTotalMb = s.VramTotalMb; c.VramPct = s.VramPct;
            c.RamUsedMb = s.RamUsedMb; c.RamTotalMb = s.RamTotalMb; c.RamPct = s.RamPct; c.RamTemp = s.RamTemp; c.ProcMemMb = s.ProcMemMb;
            return c;
        }

        delegate double SampleGetter(ReportSample s);
        delegate void SampleSetter(ReportSample s, double v);

        static void SmoothMetric(List<ReportSample> dst, double[] raw, SampleGetter get, SampleSetter set, int radius)
        {
            int n = raw.Length;
            for (int i = 0; i < n; i++)
            {
                if (raw[i] < 0) continue; // invalid / unavailable stays -1
                int lo = Math.Max(0, i - radius), hi = Math.Min(n - 1, i + radius);
                double sum = 0; int cnt = 0;
                for (int k = lo; k <= hi; k++) { if (raw[k] >= 0) { sum += raw[k]; cnt++; } }
                if (cnt > 0) set(dst[i], sum / cnt);
            }
        }

        static void SmoothHardwareInPlace(List<ReportSample> dst)
        {
            int n = dst.Count;
            if (n == 0) return;
            const int radius = 2; // 5-second centered moving average
            double[] raw = new double[n];
            List<SampleGetter> gs = new List<SampleGetter>();
            List<SampleSetter> ss = new List<SampleSetter>();
            gs.Add(delegate(ReportSample s) { return s.CpuLoad; }); ss.Add(delegate(ReportSample s, double v) { s.CpuLoad = v; });
            gs.Add(delegate(ReportSample s) { return s.CpuTemp; }); ss.Add(delegate(ReportSample s, double v) { s.CpuTemp = v; });
            gs.Add(delegate(ReportSample s) { return s.CpuClock; }); ss.Add(delegate(ReportSample s, double v) { s.CpuClock = v; });
            gs.Add(delegate(ReportSample s) { return s.CpuPower; }); ss.Add(delegate(ReportSample s, double v) { s.CpuPower = v; });
            gs.Add(delegate(ReportSample s) { return s.CpuVoltage; }); ss.Add(delegate(ReportSample s, double v) { s.CpuVoltage = v; });
            gs.Add(delegate(ReportSample s) { return s.CpuFan; }); ss.Add(delegate(ReportSample s, double v) { s.CpuFan = v; });
            gs.Add(delegate(ReportSample s) { return s.CpuCcd0Clock; }); ss.Add(delegate(ReportSample s, double v) { s.CpuCcd0Clock = v; });
            gs.Add(delegate(ReportSample s) { return s.CpuCcd1Clock; }); ss.Add(delegate(ReportSample s, double v) { s.CpuCcd1Clock = v; });
            gs.Add(delegate(ReportSample s) { return s.CpuPClock; }); ss.Add(delegate(ReportSample s, double v) { s.CpuPClock = v; });
            gs.Add(delegate(ReportSample s) { return s.CpuEClock; }); ss.Add(delegate(ReportSample s, double v) { s.CpuEClock = v; });
            gs.Add(delegate(ReportSample s) { return s.CpuLpeClock; }); ss.Add(delegate(ReportSample s, double v) { s.CpuLpeClock = v; });
            gs.Add(delegate(ReportSample s) { return s.GpuLoad; }); ss.Add(delegate(ReportSample s, double v) { s.GpuLoad = v; });
            gs.Add(delegate(ReportSample s) { return s.GpuD3DLoad; }); ss.Add(delegate(ReportSample s, double v) { s.GpuD3DLoad = v; });
            gs.Add(delegate(ReportSample s) { return s.GpuTemp; }); ss.Add(delegate(ReportSample s, double v) { s.GpuTemp = v; });
            gs.Add(delegate(ReportSample s) { return s.GpuHot; }); ss.Add(delegate(ReportSample s, double v) { s.GpuHot = v; });
            gs.Add(delegate(ReportSample s) { return s.GpuClock; }); ss.Add(delegate(ReportSample s, double v) { s.GpuClock = v; });
            gs.Add(delegate(ReportSample s) { return s.GpuPower; }); ss.Add(delegate(ReportSample s, double v) { s.GpuPower = v; });
            gs.Add(delegate(ReportSample s) { return s.GpuFan; }); ss.Add(delegate(ReportSample s, double v) { s.GpuFan = v; });
            gs.Add(delegate(ReportSample s) { return s.GpuMemClock; }); ss.Add(delegate(ReportSample s, double v) { s.GpuMemClock = v; });
            gs.Add(delegate(ReportSample s) { return s.GpuMemTemp; }); ss.Add(delegate(ReportSample s, double v) { s.GpuMemTemp = v; });
            gs.Add(delegate(ReportSample s) { return s.VramUsedMb; }); ss.Add(delegate(ReportSample s, double v) { s.VramUsedMb = v; });
            gs.Add(delegate(ReportSample s) { return s.VramPct; }); ss.Add(delegate(ReportSample s, double v) { s.VramPct = v; });
            gs.Add(delegate(ReportSample s) { return s.RamUsedMb; }); ss.Add(delegate(ReportSample s, double v) { s.RamUsedMb = v; });
            gs.Add(delegate(ReportSample s) { return s.RamPct; }); ss.Add(delegate(ReportSample s, double v) { s.RamPct = v; });
            gs.Add(delegate(ReportSample s) { return s.RamTemp; }); ss.Add(delegate(ReportSample s, double v) { s.RamTemp = v; });
            gs.Add(delegate(ReportSample s) { return s.ProcMemMb; }); ss.Add(delegate(ReportSample s, double v) { s.ProcMemMb = v; });
            for (int fi = 0; fi < gs.Count; fi++)
            {
                SampleGetter g = gs[fi]; SampleSetter st = ss[fi];
                for (int i = 0; i < n; i++) raw[i] = dst[i] != null ? g(dst[i]) : -1;
                SmoothMetric(dst, raw, g, st, radius);
            }
        }

        static void SmoothFpsInPlace(List<ReportSample> dst)
        {
            int n = dst.Count;
            if (n == 0) return;
            const int radius = 2;
            double[] raw = new double[n];
            for (int i = 0; i < n; i++) raw[i] = dst[i] != null ? dst[i].Fps : 0;
            for (int i = 0; i < n; i++)
            {
                if (dst[i] == null) continue;
                if (raw[i] <= 0) { dst[i].Fps = 0; dst[i].FrameMs = 0; continue; }
                int lo = Math.Max(0, i - radius), hi = Math.Min(n - 1, i + radius);
                double sum = 0; int cnt = 0;
                for (int k = lo; k <= hi; k++) { if (raw[k] > 0) { sum += raw[k]; cnt++; } }
                double avg = cnt > 0 ? sum / cnt : raw[i];
                dst[i].Fps = avg;
                dst[i].FrameMs = avg > 0 ? 1000.0 / avg : 0;
            }
        }

        /// <summary>v2.49: 1Hz 采样做 5 秒居中滑动平均，FPS 与硬件指标曲线统一降抖动；原始帧统计不变。</summary>
        public static List<ReportSample> SmoothSamples(List<ReportSample> src)
        {
            List<ReportSample> dst = new List<ReportSample>();
            if (src == null) return dst;
            for (int i = 0; i < src.Count; i++) dst.Add(src[i] != null ? CloneSample(src[i]) : new ReportSample());
            SmoothFpsInPlace(dst);
            SmoothHardwareInPlace(dst);
            return dst;
        }

        public static void EnsureSmoothed(SessionReport r)
        {
            if (r == null || r.Samples == null || r.Samples.Count == 0) return;
            if (!r.FpsSmoothed) { SmoothFpsInPlace(r.Samples); r.FpsSmoothed = true; }
            if (!r.MetricsSmoothed) { SmoothHardwareInPlace(r.Samples); r.MetricsSmoothed = true; }
        }

        public static SessionReport FromSession(GameSession ses, Snapshot snap, bool live, List<ReportSample> samples)
        {
            SessionReport r = new SessionReport();
            r.GameName = ses.GameName ?? "";
            r.Pid = ses.Pid;
            r.StartTime = ses.StartTime;
            r.EndTime = DateTime.Now;
            r.DurationSeconds = Math.Max(0, (r.EndTime - r.StartTime).TotalSeconds);
            r.ResolutionX = ses.ResolutionX; r.ResolutionY = ses.ResolutionY;
            r.CpuName = (snap != null ? snap.CpuName : "") ?? "";
            r.GpuName = (snap != null ? snap.GpuName : "") ?? "";
            r.CpuThreads = Math.Max(1, Environment.ProcessorCount);
            r.CpuCores = snap != null && snap.CoreCount > 0 ? snap.CoreCount : r.CpuThreads;
            r.RamTotalMb = snap != null && Valid(snap.RamTotalMb) ? snap.RamTotalMb : 0;
            r.VramTotalMb = snap != null && Valid(snap.GpuVramTotalMb) ? snap.GpuVramTotalMb : 0;
            r.Live = live;
            r.NoChartData = !ses.ChartCapture;
            r.Samples = samples ?? new List<ReportSample>();

            if (!live)
            {
                r.Samples = SmoothSamples(r.Samples);
                r.FpsSmoothed = true;
                r.MetricsSmoothed = true;
                StatsSummary st = ses.Stats.Summarize();
                double sampleMax = FrameStats.SampleMaxFps(r.Samples);
                if (sampleMax > 0) st.MaxFps = sampleMax;
                r.Frames = st.Frames;
                r.AvgFps = st.AvgFps; r.MaxFps = st.MaxFps; r.MinFps = st.MinFps;
                r.Low1Fps = st.Low1Fps; r.Low01Fps = st.Low01Fps;
                r.AvgFtMs = st.AvgFtMs; r.MaxFtMs = st.MaxFtMs;
                r.Over33 = st.Over33; r.Over50 = st.Over50;
            }
            else
            {
                r.Frames = ses.Stats.Frames;
                SummarizeSamples(r);
            }
            return r;
        }

        static void SummarizeSamples(SessionReport r)
        {
            List<double> fps = new List<double>();
            double sum = 0;
            for (int i = 0; i < r.Samples.Count; i++)
            {
                ReportSample s = r.Samples[i];
                if (s.Fps > 0) { fps.Add(s.Fps); sum += s.Fps; }
            }
            if (fps.Count == 0) { r.AvgFps = 0; return; }
            r.AvgFps = sum / fps.Count;
            r.AvgFtMs = r.AvgFps > 0 ? 1000.0 / r.AvgFps : 0;
            fps.Sort();
            r.MinFps = fps[0];
            r.MaxFps = fps[fps.Count - 1];
            r.Low1Fps = LowFromSorted(fps, 0.01);
            r.Low01Fps = LowFromSorted(fps, 0.001);
            double ft = 1000.0 / r.AvgFps;
            r.MaxFtMs = r.MinFps > 0 ? 1000.0 / r.MinFps : 0;
        }

        static double LowFromSorted(List<double> sorted, double pct)
        {
            int n = sorted.Count;
            if (n == 0) return 0;
            int k = (int)Math.Ceiling(n * pct);
            if (k < 1) k = 1;
            if (k > n) k = n;
            double sum = 0;
            for (int i = 0; i < k; i++) sum += sorted[i];
            return sum / k;
        }

        public static string BaseName(GameSession ses)
        {
            return ReportWriter.Sanitize(ses.GameName) + "_" + ses.StartTime.ToString("yyyyMMdd-HHmmss");
        }

        public static void WriteJson(SessionReport r, string path)
        {
            r.FilePath = path;
            r.HtmlPath = Path.ChangeExtension(path, ".html");
            string json = NewSerializer().Serialize(r);
            File.WriteAllText(path, json, new UTF8Encoding(false));
        }

        public static SessionReport ReadJson(string path)
        {
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                SessionReport r = NewSerializer().Deserialize<SessionReport>(json);
                if (r == null) return null;
                if (r.Samples == null) r.Samples = new List<ReportSample>();
                // v2.48: 旧报告读取时做 5 秒滑动平均，降低曲线抖动敏感度
                EnsureSmoothed(r);
                // v2.47: 最高帧率按 1 秒样本取最大值，消除开头几千帧的假峰值
                double sampleMax = FrameStats.SampleMaxFps(r.Samples);
                if (sampleMax > 0) r.MaxFps = sampleMax;
                if (r.StartTime.Kind == DateTimeKind.Utc) r.StartTime = r.StartTime.ToLocalTime();
                if (r.EndTime.Kind == DateTimeKind.Utc) r.EndTime = r.EndTime.ToLocalTime();
                r.Live = false;
                r.FilePath = path;
                r.HtmlPath = Path.ChangeExtension(path, ".html");
                return r;
            }
            catch { return null; }
        }

        public static void WriteHtml(SessionReport r, string path)
        {
            File.WriteAllText(path, BuildHtml(r), new UTF8Encoding(false));
        }

        /// <summary>v2.23: deep-clone a report (trimmed segments / favorite snapshots).</summary>
        public static SessionReport CloneReport(SessionReport src)
        {
            if (src == null) return null;
            SessionReport r = NewSerializer().Deserialize<SessionReport>(NewSerializer().Serialize(src));
            if (r != null && r.Samples == null) r.Samples = new List<ReportSample>();
            return r;
        }

        /// <summary>v2.23: build a new report containing only samples [a..b]; timestamps and summary are recalculated.</summary>
        public static SessionReport TrimReport(SessionReport src, int a, int b)
        {
            if (src == null || src.Samples == null || src.Samples.Count == 0) return null;
            int n = src.Samples.Count;
            a = Math.Max(0, Math.Min(n - 1, a));
            b = Math.Max(a, Math.Min(n - 1, b));
            SessionReport r = CloneReport(src);
            r.Samples = new List<ReportSample>();
            double t0 = src.Samples[a].T;
            double t1 = src.Samples[b].T;
            for (int i = a; i <= b; i++)
            {
                ReportSample s = NewSerializer().Deserialize<ReportSample>(NewSerializer().Serialize(src.Samples[i]));
                s.T = Math.Max(0, s.T - t0);
                r.Samples.Add(s);
            }
            double span = Math.Max(0, t1 - t0);
            double origDur = src.DurationSeconds > 0 ? src.DurationSeconds : span;
            r.Trimmed = true;
            r.TrimStartSeconds = t0;
            r.TrimEndSeconds = t1;
            r.OriginalDurationSeconds = origDur;
            r.StartTime = src.StartTime.AddSeconds(t0);
            r.EndTime = src.StartTime.AddSeconds(t1);
            r.DurationSeconds = span;
            r.Live = false;
            r.NoChartData = src.NoChartData && r.Samples.Count == 0;
            double ratio = origDur > 0 ? Math.Max(0, Math.Min(1, span / origDur)) : 1;
            r.Frames = Math.Max(1, (int)Math.Round(src.Frames * ratio));
            r.Over33 = (int)Math.Round(src.Over33 * ratio);
            r.Over50 = (int)Math.Round(src.Over50 * ratio);
            SummarizeSamples(r);
            r.FilePath = ""; r.HtmlPath = ""; r.IsFavorite = false;
            return r;
        }

        public static string BaseNameOf(SessionReport r)
        {
            if (r == null) return "report";
            if (!string.IsNullOrEmpty(r.FilePath)) return Path.GetFileNameWithoutExtension(r.FilePath);
            return ReportWriter.Sanitize(r.GameName) + "_" + r.StartTime.ToString("yyyyMMdd-HHmmss");
        }

        public static string BuildTextReport(SessionReport r)
        {
            if (r == null) return "";
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PerfHUD 帧数统计报告" + (r.Trimmed ? "（裁切片段）" : ""));
            sb.AppendLine("========================");
            sb.AppendLine("程序/游戏 : " + (r.GameName ?? ""));
            sb.AppendLine("开始时间  : " + r.StartTime.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("结束时间  : " + r.EndTime.ToString("yyyy-MM-dd HH:mm:ss"));
            if (r.Trimmed) sb.AppendLine("裁切片段  : 原报告 " + DurationText(r.OriginalDurationSeconds) + " 中的 " + DurationText(r.TrimStartSeconds) + " – " + DurationText(r.TrimEndSeconds));
            if (r.NoChartData) sb.AppendLine("备注      : 该游戏已关闭图像数据采集（仅记录基础帧率统计）");
            sb.AppendLine();
            sb.AppendLine("帧数(样本)        : " + r.Frames);
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "平均帧率(AVG)     : {0:F1} FPS   平均帧时间 {1:F2} ms", r.AvgFps, r.AvgFtMs));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "1% Low            : {0:F1} FPS  (最慢 1% 帧的平均帧率)", r.Low1Fps));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "0.1% Low          : {0:F1} FPS  (最慢 0.1% 帧的平均帧率)", r.Low01Fps));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "最低瞬时帧率      : {0:F1} FPS  (最长帧 {1:F2} ms)", r.MinFps, r.MaxFtMs));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "最高瞬时帧率      : {0:F1} FPS", r.MaxFps));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, ">=33.3ms 帧数     : {0}  ({1:F2}%)", r.Over33, r.Frames > 0 ? 100.0 * r.Over33 / r.Frames : 0));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, ">=50ms 卡顿帧数   : {0}  ({1:F2}%)", r.Over50, r.Frames > 0 ? 100.0 * r.Over50 / r.Frames : 0));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "时长              : {0:F1} s", r.DurationSeconds));
            return sb.ToString();
        }

        public static void WriteFavoriteFiles(SessionReport r, string dir, string baseName, out string jsonPath)
        {
            jsonPath = null;
            if (r == null) return;
            Directory.CreateDirectory(dir);
            SessionReport copy = CloneReport(r);
            copy.Live = false; copy.FilePath = ""; copy.HtmlPath = ""; copy.IsFavorite = true;
            jsonPath = Path.Combine(dir, baseName + ".json");
            WriteJson(copy, jsonPath);
            File.WriteAllText(Path.Combine(dir, baseName + ".txt"), BuildTextReport(copy), new UTF8Encoding(false));
            if (copy.Samples != null && copy.Samples.Count > 0) WriteHtml(copy, Path.Combine(dir, baseName + ".html"));
        }

        public static void WriteTrimmedFiles(SessionReport trimmed, string dir, string baseName, out string jsonPath, out string htmlPath, out string txtPath)
        {
            jsonPath = null; htmlPath = null; txtPath = null;
            Directory.CreateDirectory(dir);
            jsonPath = Path.Combine(dir, baseName + ".json");
            WriteJson(trimmed, jsonPath);
            txtPath = Path.Combine(dir, baseName + ".txt");
            File.WriteAllText(txtPath, BuildTextReport(trimmed), new UTF8Encoding(false));
            if (trimmed.Samples != null && trimmed.Samples.Count > 0)
            {
                htmlPath = Path.Combine(dir, baseName + ".html");
                WriteHtml(trimmed, htmlPath);
            }
        }

        public static void WriteReportFiles(GameSession ses, Snapshot snap, string reportDir, string baseName, out string jsonPath, out string htmlPath)
        {
            jsonPath = null; htmlPath = null;
            try
            {
                Directory.CreateDirectory(reportDir);
                bool chart = ses.ChartCapture;
                List<ReportSample> samples = chart ? new List<ReportSample>(ses.Samples) : new List<ReportSample>();
                SessionReport r = FromSession(ses, snap, false, samples);
                jsonPath = Path.Combine(reportDir, baseName + ".json");
                WriteJson(r, jsonPath);
                if (chart)
                {
                    htmlPath = Path.Combine(reportDir, baseName + ".html");
                    WriteHtml(r, htmlPath);
                }
            }
            catch { }
        }

        static string H(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        static string F(double v, string fmt)
        {
            if (double.IsNaN(v) || v < 0) return "--";
            return v.ToString(fmt, CultureInfo.InvariantCulture);
        }

        static double Avg(SessionReport r, MetricDef m)
        {
            double sum = 0; int n = 0;
            for (int i = 0; i < r.Samples.Count; i++)
            {
                double v = m.Get(r.Samples[i]);
                if (Valid(v)) { sum += v; n++; }
            }
            return n > 0 ? sum / n : -1;
        }

        static void MinMax(SessionReport r, MetricDef m, out double min, out double max)
        {
            min = double.MaxValue; max = double.MinValue;
            for (int i = 0; i < r.Samples.Count; i++)
            {
                double v = m.Get(r.Samples[i]);
                if (!Valid(v)) continue;
                if (v < min) min = v;
                if (v > max) max = v;
            }
            if (min == double.MaxValue) { min = -1; max = -1; }
        }

        static string RingSvg(string label, double value, double maxVal, string unit, string color)
        {
            double pct = (Valid(value) && maxVal > 0) ? Math.Max(0, Math.Min(1, value / maxVal)) : 0;
            double r = 42, c = 2 * Math.PI * r;
            string dash = (pct * c).ToString("F1", CultureInfo.InvariantCulture) + " " + c.ToString("F1", CultureInfo.InvariantCulture);
            string txt = Valid(value) ? value.ToString(value >= 100 ? "F0" : "F1", CultureInfo.InvariantCulture) : "--";
            return "<div class=\"ringwrap\"><svg viewBox=\"0 0 110 110\"><circle cx=\"55\" cy=\"55\" r=\"42\" stroke=\"#213149\" stroke-width=\"9\" fill=\"none\"/>" +
                "<circle cx=\"55\" cy=\"55\" r=\"42\" stroke=\"" + color + "\" stroke-width=\"9\" fill=\"none\" stroke-linecap=\"round\" stroke-dasharray=\"" + dash + "\" transform=\"rotate(-90 55 55)\"/></svg>" +
                "<div class=\"ringtxt\"><b>" + txt + "</b><small>" + H(unit) + "</small></div></div><div class=\"ringcap\">" + H(label) + "</div>";
        }

        public static string BuildHtml(SessionReport r)
        {
            MetricDef fpsM = ReportMetrics.All[0];
            double cpuLoad = Avg(r, ReportMetrics.All[ReportMetrics.IndexOf("cpu_load")]);
            double cpuTemp = Avg(r, ReportMetrics.All[ReportMetrics.IndexOf("cpu_temp")]);
            double gpuD3d = Avg(r, ReportMetrics.All[ReportMetrics.IndexOf("gpu_d3d")]);
            double gpuTemp = Avg(r, ReportMetrics.All[ReportMetrics.IndexOf("gpu_temp")]);
            double ramPct = Avg(r, ReportMetrics.All[ReportMetrics.IndexOf("ram_pct")]);
            double ramUsed = Avg(r, ReportMetrics.All[ReportMetrics.IndexOf("ram_gb")]);
            double vramPct = Avg(r, ReportMetrics.All[ReportMetrics.IndexOf("vram_pct")]);
            double gpuTotal = Avg(r, ReportMetrics.All[ReportMetrics.IndexOf("gpu_total")]);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html lang=\"zh-CN\"><head><meta charset=\"utf-8\">");
            sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
            sb.AppendLine("<title>PerfHUD 性能报告 - " + H(r.GameName) + "</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("*{box-sizing:border-box}body{margin:0;background:#080d16;color:#e7eef8;font-family:'Microsoft YaHei UI','Segoe UI',sans-serif;font-size:14px}");
            sb.AppendLine(".wrap{max-width:1360px;margin:0 auto;padding:20px 24px 46px}");
            sb.AppendLine(".top{display:flex;align-items:center;gap:14px;padding:6px 0 16px;border-bottom:1px solid #1d2c43}");
            sb.AppendLine(".logo{width:38px;height:38px;border-radius:10px;background:linear-gradient(135deg,#38cfff,#7b6cff);display:flex;align-items:center;justify-content:center;font-weight:800;color:#07101d;font-size:22px}");
            sb.AppendLine(".brand b{font-size:18px;letter-spacing:.5px}.brand span{display:block;color:#7d93b4;font-size:12px;margin-top:2px}");
            sb.AppendLine(".game{margin-left:24px;flex:1;min-width:0}.game b{font-size:20px}.game small{display:block;color:#8ba0be;margin-top:4px;font-size:12px}");
            sb.AppendLine(".badge{padding:5px 12px;border-radius:999px;background:#102238;border:1px solid #25476b;color:#38cfff;font-size:12px}");
            sb.AppendLine(".cards{display:grid;grid-template-columns:repeat(5,1fr);gap:12px;margin-top:16px}");
            sb.AppendLine(".card{background:linear-gradient(180deg,#131e30,#0f1828);border:1px solid #20324c;border-radius:12px;padding:14px 16px}");
            sb.AppendLine(".sum .lb{font-size:12px;color:#8ba0be}.sum .val{font-size:36px;font-weight:700;color:#34e3a5;line-height:1.2;margin-top:5px;font-variant-numeric:tabular-nums}.sum .sub{font-size:11px;color:#6f87a8;margin-top:2px}");
            sb.AppendLine("h2{font-size:15px;margin:24px 0 10px;color:#dbe7f7;font-weight:600;display:flex;align-items:center;gap:8px}h2:before{content:'';width:3px;height:15px;background:linear-gradient(#38cfff,#7b6cff);border-radius:2px}");
            sb.AppendLine(".hw{display:grid;grid-template-columns:repeat(4,1fr);gap:12px}");
            sb.AppendLine(".hwc{padding:12px 14px;min-height:178px}.hwc .name{font-size:13px;color:#c8d6ea;text-align:center;margin-bottom:4px}.subname{font-size:11px;color:#748aa9;text-align:center;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;margin-top:4px}");
            sb.AppendLine(".rings{display:flex;justify-content:center;gap:14px}.ringbox{text-align:center;flex:1}.ringwrap{position:relative;width:96px;height:96px;margin:0 auto}.ringwrap svg{width:100%;height:100%}.ringtxt{position:absolute;inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center}.ringtxt b{font-size:20px;line-height:1.1}.ringtxt small{font-size:10px;color:#8ba0be}.ringcap{font-size:11px;color:#8ba0be;margin-top:3px}");
            sb.AppendLine(".charts{display:grid;gap:12px}.chartcard{padding:12px 16px 12px}.chead{display:flex;align-items:center;gap:14px;flex-wrap:wrap}.chartcard select{background:#0b1524;color:#e7eef8;border:1px solid #29435f;border-radius:8px;padding:6px 10px;font-size:13px;outline:none}.legend{margin-left:auto;display:flex;gap:16px;font-size:12px;color:#91a7c4}.legend i{display:inline-block;width:10px;height:10px;border-radius:3px;margin-right:5px}.legend b{color:#e7eef8;font-weight:500}");
            sb.AppendLine(".canvasbox{position:relative;height:170px;margin-top:6px}.canvasbox canvas{width:100%;height:100%;display:block}.tip{position:absolute;pointer-events:none;background:#0d1727;border:1px solid #2c4a6b;border-radius:8px;padding:7px 10px;font-size:12px;color:#dce8f7;display:none;white-space:nowrap;z-index:5;box-shadow:0 8px 24px #0008}");
            sb.AppendLine(".details{display:grid;grid-template-columns:1fr 1fr;gap:12px}.dcard{padding:14px 16px}.dtitle{font-size:14px;font-weight:600;margin-bottom:2px}.dsub{font-size:11px;color:#7890ae;margin-bottom:10px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}");
            sb.AppendLine(".grid{display:grid;grid-template-columns:repeat(3,1fr);gap:8px}.tile{background:#0c1625;border:1px solid #1c2d44;border-radius:8px;padding:8px 10px}.tile .l{font-size:11px;color:#859bb9}.tile .v{font-size:17px;font-weight:600;margin-top:3px;font-variant-numeric:tabular-nums}.tile .m{font-size:10px;color:#6f87a8;margin-top:1px}");
            sb.AppendLine(".meta{font-size:12px;color:#93a8c5;line-height:1.9}.meta b{color:#e7eef8;font-weight:500}");
            sb.AppendLine("@media(max-width:900px){.cards,.hw{grid-template-columns:repeat(2,1fr)}.details{grid-template-columns:1fr}}");
            sb.AppendLine("</style></head><body><div class=\"wrap\">");
            sb.AppendLine("<div class=\"top\"><div class=\"logo\">P</div><div class=\"brand\"><b>PerfHUD</b><span>性能报告 · RTSS + HWiNFO</span></div>" +
                "<div class=\"game\"><b>" + H(r.GameName) + "</b><small>开始 " + r.StartTime.ToString("yyyy-MM-dd HH:mm:ss") + "　·　结束 " + r.EndTime.ToString("yyyy-MM-dd HH:mm:ss") +
                "　·　时长 " + DurationText(r.DurationSeconds) + "　·　" + (r.ResolutionX > 0 ? (r.ResolutionX + " × " + r.ResolutionY) : "分辨率未记录") + "</small></div>" +
                "<div class=\"badge\">" + (r.Live ? "实时采集" : (r.Trimmed ? "裁切片段" : "已完成")) + "</div></div>");
            if (r.Trimmed) sb.AppendLine("<div class=\"badge\" style=\"margin-top:12px\">裁切片段 · 原报告 " + DurationText(r.OriginalDurationSeconds) + " 中的 " + DurationText(r.TrimStartSeconds) + " – " + DurationText(r.TrimEndSeconds) + "</div>");
            if (r.NoChartData) sb.AppendLine("<div class=\"badge\" style=\"margin-top:12px\">该游戏已关闭图像数据采集 · 仅记录基础帧率统计，无每秒曲线/硬件图表</div>");

            sb.AppendLine("<div class=\"cards\">");
            Sbc(sb, "平均帧率 AVG", F(r.AvgFps, "F1"), "平均帧时间 " + F(r.AvgFtMs, "F2") + " ms");
            Sbc(sb, "最大值 MAX", F(r.MaxFps, "F0"), "最高瞬时帧率");
            Sbc(sb, "最小值 MIN", F(r.MinFps, "F0"), "最低瞬时帧率");
            Sbc(sb, "1% Low", F(r.Low1Fps, "F1"), "最慢 1% 帧平均");
            Sbc(sb, "0.1% Low", F(r.Low01Fps, "F1"), "最慢 0.1% 帧平均");
            sb.AppendLine("</div>");

            sb.AppendLine("<h2>硬件状态</h2><div class=\"hw\">");
            double fpsRingMax = Math.Max(1, r.MaxFps > 0 ? r.MaxFps : r.AvgFps);
            sb.AppendLine("<div class=\"card hwc\"><div class=\"name\">帧率</div><div class=\"rings\"><div class=\"ringbox\">" + RingSvg("平均 FPS", r.AvgFps, fpsRingMax, "FPS", "#38bdf8") + "</div></div><div class=\"subname\">" + (r.Samples.Count > 0 ? (r.Samples[r.Samples.Count - 1].Fps > 0 ? "最近 " + F(r.Samples[r.Samples.Count - 1].Fps, "F0") + " FPS" : "暂无实时帧") : "无采样") + "</div></div>");
            sb.AppendLine("<div class=\"card hwc\"><div class=\"name\">处理器</div><div class=\"rings\"><div class=\"ringbox\">" + RingSvg("占用率", cpuLoad, 100, "%", "#f5b942") + "</div><div class=\"ringbox\">" + RingSvg("温度", cpuTemp, 100, "°C", "#ff8e7c") + "</div></div><div class=\"subname\">" + H(r.CpuName.Length > 0 ? r.CpuName : "处理器") + "</div></div>");
            sb.AppendLine("<div class=\"card hwc\"><div class=\"name\">显卡</div><div class=\"rings\"><div class=\"ringbox\">" + RingSvg("D3D 占用", gpuD3d, 100, "%", "#44dd9a") + "</div><div class=\"ringbox\">" + RingSvg("温度", gpuTemp, 100, "°C", "#ff8e7c") + "</div></div><div class=\"subname\">" + H(r.GpuName.Length > 0 ? r.GpuName : "显卡") + "</div></div>");
            string ramInfo = (Valid(ramUsed) && r.RamTotalMb > 0) ? (ramUsed.ToString("F1", CultureInfo.InvariantCulture) + " / " + (r.RamTotalMb / 1024.0).ToString("F1", CultureInfo.InvariantCulture) + " GB") : "";
            sb.AppendLine("<div class=\"card hwc\"><div class=\"name\">内存</div><div class=\"rings\"><div class=\"ringbox\">" + RingSvg("占用率", ramPct, 100, "%", "#a78bfa") + "</div></div><div class=\"subname\">" + H(ramInfo) + "</div></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<h2>性能图表</h2><div class=\"charts\">");
            HtmlChart(sb, "c0", "fps");
            HtmlChart(sb, "c1", "cpu_load");
            HtmlChart(sb, "c2", "gpu_d3d");
            sb.AppendLine("</div>");

            sb.AppendLine("<h2>硬件详情</h2><div class=\"details\">");
            // CPU card
            sb.AppendLine("<div class=\"card dcard\"><div class=\"dtitle\">处理器</div><div class=\"dsub\">" + H(r.CpuName.Length > 0 ? r.CpuName : "处理器") + "　·　" + r.CpuCores + " 核 / " + r.CpuThreads + " 线程</div><div class=\"grid\">");
            DetailTile(sb, r, "cpu_load", "%", "占用率");
            DetailTile(sb, r, "cpu_temp", "°C", "温度");
            if (Valid(MaxOf(r, "cpu_ccd1")))
            {
                DetailTile(sb, r, "cpu_ccd0", "MHz", "CCD0 频率");
                DetailTile(sb, r, "cpu_ccd1", "MHz", "CCD1 频率");
            }
            else if (Valid(MaxOf(r, "cpu_pcore")))
            {
                DetailTile(sb, r, "cpu_pcore", "MHz", "大核心频率");
                if (Valid(MaxOf(r, "cpu_ecore"))) DetailTile(sb, r, "cpu_ecore", "MHz", "小核心频率");
                if (Valid(MaxOf(r, "cpu_lpe"))) DetailTile(sb, r, "cpu_lpe", "MHz", "LPE 能效核频率");
            }
            else DetailTile(sb, r, "cpu_clock", "MHz", "频率");
            DetailTile(sb, r, "cpu_power", "W", "功耗");
            DetailTile(sb, r, "cpu_voltage", "V", "电压");
            DetailTile(sb, r, "cpu_fan", "RPM", "风扇");
            sb.AppendLine("</div></div>");
            // GPU card
            sb.AppendLine("<div class=\"card dcard\"><div class=\"dtitle\">显卡</div><div class=\"dsub\">" + H(r.GpuName.Length > 0 ? r.GpuName : "显卡") + (r.VramTotalMb > 0 ? ("　·　显存 " + (r.VramTotalMb / 1024.0).ToString("F0", CultureInfo.InvariantCulture) + " GB") : "") + "</div><div class=\"grid\">");
            DetailTile(sb, r, "gpu_d3d", "%", "D3D 占用");
            DetailTile(sb, r, "gpu_total", "%", "Total 占用");
            DetailTile(sb, r, "gpu_temp", "°C", "显卡温度");
            if (Valid(MaxOf(r, "gpu_hot"))) DetailTile(sb, r, "gpu_hot", "°C", "热点温度");
            DetailTile(sb, r, "gpu_clock", "MHz", "显卡频率");
            DetailTile(sb, r, "gpu_power", "W", "显卡功耗");
            DetailTile(sb, r, "vram_pct", "%", "显存占用");
            if (Valid(MaxOf(r, "vram_gb"))) DetailTile(sb, r, "vram_gb", "GB", "显存占用量");
            DetailTile(sb, r, "vram_temp", "°C", "显存温度");
            DetailTile(sb, r, "gpu_mem_clock", "MHz", "显存频率");
            sb.AppendLine("</div></div>");
            // RAM + session
            sb.AppendLine("<div class=\"card dcard\"><div class=\"dtitle\">内存</div><div class=\"dsub\">系统内存" + (r.RamTotalMb > 0 ? ("　·　" + (r.RamTotalMb / 1024.0).ToString("F1", CultureInfo.InvariantCulture) + " GB") : "") + "</div><div class=\"grid\" style=\"grid-template-columns:repeat(2,1fr)\">");
            DetailTile(sb, r, "ram_pct", "%", "内存占用");
            if (Valid(ramUsed)) sb.AppendLine("<div class=\"tile\"><div class=\"l\">内存占用量</div><div class=\"v\">" + ramUsed.ToString("F1", CultureInfo.InvariantCulture) + " GB</div><div class=\"m\">平均 / 峰值 " + MaxOf(r, "ram_gb").ToString("F1", CultureInfo.InvariantCulture) + " GB</div></div>");
            DetailTile(sb, r, "ram_temp", "°C", "内存温度");
            DetailTile(sb, r, "proc_mem", "GB", "游戏进程内存");
            sb.AppendLine("</div></div>");
            sb.AppendLine("<div class=\"card dcard\"><div class=\"dtitle\">对局概要</div><div class=\"dsub\">采样点 " + r.Samples.Count + " 个　·　每秒 1 次采集</div><div class=\"meta\">" +
                "总帧数：<b>" + r.Frames + "</b><br>平均帧率：<b>" + F(r.AvgFps, "F1") + " FPS</b>　平均帧时间：<b>" + F(r.AvgFtMs, "F2") + " ms</b><br>" +
                "≥33.3 ms 卡顿帧：<b>" + r.Over33 + "</b>　≥50 ms 卡顿帧：<b>" + r.Over50 + "</b><br>" +
                "帧率范围：<b>" + F(r.MinFps, "F0") + " – " + F(r.MaxFps, "F0") + " FPS</b><br>" +
                "分辨率：<b>" + (r.ResolutionX > 0 ? (r.ResolutionX + " × " + r.ResolutionY) : "未记录") + "</b>　时长：<b>" + DurationText(r.DurationSeconds) + "</b></div></div>");
            sb.AppendLine("</div></div>");

            string json = NewSerializer().Serialize(r);
            sb.AppendLine("<script>var REPORT=" + json + ";");
            sb.AppendLine("var METRICS=" + BuildMetricJs() + ";");
            sb.AppendLine(@"
var charts=[];
function fmt(v,d){ if(v===undefined||v===null||v<0||isNaN(v)) return '--'; return Number(v).toFixed(d); }
function initChart(id, metricId){
  var box=document.getElementById(id); var canvas=box.querySelector('canvas'); var wrap=box.parentNode; var sel=wrap.querySelector('select'); var tip=box.querySelector('.tip');
  var ch={id:id,box:box,canvas:canvas,sel:sel,tip:tip,metric:metricId,legend:wrap.querySelector('.legend'),hover:-1};
  var opts=''; for(var i=0;i<METRICS.length;i++){ opts+='<option value=""'+METRICS[i].id+'""'+(METRICS[i].id===metricId?' selected':'')+'>'+METRICS[i].title+'</option>'; }
  sel.innerHTML=opts;
  sel.onchange=function(){ ch.metric=sel.value; drawChart(ch); };
  canvas.onmousemove=function(e){ var r=canvas.getBoundingClientRect(); var x=e.clientX-r.left; var w=canvas.clientWidth; var padL=8,padR=52; var pw=w-padL-padR; var n=REPORT.Samples.length; if(n<1) return; var frac=Math.max(0,Math.min(1,(x-padL)/pw)); ch.hover=Math.round(frac*(n-1)); drawChart(ch); showTip(ch,e,r); };
  canvas.onmouseleave=function(){ ch.hover=-1; tip.style.display='none'; drawChart(ch); };
  window.addEventListener('resize',function(){ drawChart(ch); });
  charts.push(ch); drawChart(ch);
}
function getMetric(id){ for(var i=0;i<METRICS.length;i++) if(METRICS[i].id===id) return METRICS[i]; return METRICS[0]; }
function metricVal(s,id){
  switch(id){case 'fps':return s.Fps;case 'frametime':return s.FrameMs>0?s.FrameMs:(s.Fps>0?1000/s.Fps:-1);
  case 'vram_gb':return s.VramUsedMb>=0?s.VramUsedMb/1024:-1;case 'ram_gb':return s.RamUsedMb>=0?s.RamUsedMb/1024:-1;
  case 'proc_mem':return s.ProcMemMb>=0?s.ProcMemMb/1024:-1;case 'cpu_voltage':return s.CpuVoltage;
  case 'gpu_d3d':return s.GpuD3DLoad>=0?s.GpuD3DLoad:s.GpuLoad;}
  var k={cpu_load:'CpuLoad',cpu_temp:'CpuTemp',cpu_clock:'CpuClock',cpu_ccd0:'CpuCcd0Clock',cpu_ccd1:'CpuCcd1Clock',cpu_pcore:'CpuPClock',cpu_ecore:'CpuEClock',cpu_lpe:'CpuLpeClock',cpu_power:'CpuPower',cpu_fan:'CpuFan',gpu_total:'GpuLoad',gpu_temp:'GpuTemp',gpu_hot:'GpuHot',gpu_clock:'GpuClock',gpu_power:'GpuPower',gpu_mem_clock:'GpuMemClock',gpu_fan:'GpuFan',vram_pct:'VramPct',vram_temp:'GpuMemTemp',ram_pct:'RamPct',ram_temp:'RamTemp'}[id];
  return k?s[k]:-1;
}
function niceMax(v){ if(v<=0) return 100; var e=Math.pow(10,Math.floor(Math.log(v)/Math.LN10)); var n=v/e; var m=n<=1?1:n<=2?2:n<=5?5:10; return m*e; }
function drawChart(ch){
  var m=getMetric(ch.metric); var dpr=window.devicePixelRatio||1; var w=ch.canvas.clientWidth||800; var h=ch.canvas.clientHeight||170;
  if(ch.canvas.width!==Math.round(w*dpr)||ch.canvas.height!==Math.round(h*dpr)){ ch.canvas.width=Math.round(w*dpr); ch.canvas.height=Math.round(h*dpr); }
  var ctx=ch.canvas.getContext('2d'); ctx.setTransform(dpr,0,0,dpr,0,0); ctx.clearRect(0,0,w,h);
  var S=REPORT.Samples||[]; var padL=8,padR=52,padT=10,padB=18; var pw=w-padL-padR,ph=h-padT-padB;
  if(S.length<1){ ctx.fillStyle='#6f87a8'; ctx.font='13px Microsoft YaHei UI'; ctx.fillText('暂无采样数据',padL+8,padT+ph/2); return; }
  var mn=Infinity,mx=-Infinity,sum=0,cnt=0; for(var i=0;i<S.length;i++){ var v=metricVal(S[i],m.id); if(v>=0){ if(v<mn)mn=v; if(v>mx)mx=v; sum+=v; cnt++; } }
  if(cnt===0){ mn=0;mx=1;sum=0; }
  var avg=cnt?sum/cnt:0; var ymin=0,ymax=niceMax(mx*1.08); var rng=mx-mn; if(m.unit==='%'){ var pad0=Math.max(2,rng*0.12); ymin=Math.max(0,Math.floor((mn-pad0)/5)*5); ymax=Math.min(100,Math.ceil((mx+pad0)/5)*5); if(ymax-ymin<10){ ymin=Math.max(0,ymin-5); ymax=Math.min(100,ymax+5); } if(ymax<=ymin){ ymin=0; ymax=100; } } else if(m.id==='cpu_voltage'||m.id==='ram_gb'||m.id==='vram_gb'||m.id==='proc_mem'){ ymin=Math.max(0,mn-(mx-mn)*0.35-0.05); ymax=mx+(mx-mn)*0.15+0.05; if(ymax<=ymin) ymax=ymin+1; } else if(m.id==='cpu_temp'||m.id==='gpu_temp'||m.id==='gpu_hot'||m.id==='vram_temp'||m.id==='ram_temp'){ ymin=Math.max(0,Math.floor((mn-8)/10)*10); ymax=Math.ceil((mx+5)/10)*10; if(ymax<=ymin) ymax=ymin+10; } else if(m.id==='cpu_clock'||m.id==='cpu_ccd0'||m.id==='cpu_ccd1'||m.id==='cpu_pcore'||m.id==='cpu_ecore'||m.id==='cpu_lpe'||m.id==='gpu_clock'||m.id==='gpu_mem_clock'){ ymin=Math.max(0,Math.floor((mn-(mx-mn)*0.25)/100)*100); ymax=Math.ceil((mx+ (mx-mn)*0.1)/100)*100; if(ymax<=ymin) ymax=ymin+100; }
  function X(t){ var t0=S[0].T,t1=S[S.length-1].T; return padL+(t1>t0?(t-t0)/(t1-t0):0)*pw; }
  function Y(v){ return padT+ph-(Math.max(ymin,Math.min(ymax,v))-ymin)/(ymax-ymin)*ph; }
  ctx.save(); ctx.strokeStyle='rgba(47,70,98,.38)'; ctx.lineWidth=1;
  for(var g=0;g<=4;g++){ var yy=padT+ph*g/4; ctx.beginPath(); ctx.moveTo(padL,yy); ctx.lineTo(padL+pw,yy); ctx.stroke(); }
  for(var gx=0;gx<=10;gx++){ var xx=padL+pw*gx/10; ctx.beginPath(); ctx.moveTo(xx,padT); ctx.lineTo(xx,padT+ph); ctx.stroke(); }
  ctx.restore();
  ctx.save(); ctx.beginPath(); ctx.rect(padL,padT,pw,ph); ctx.clip();
  var grad=ctx.createLinearGradient(0,padT,0,padT+ph); grad.addColorStop(0,m.color+'55'); grad.addColorStop(1,m.color+'08');
  ctx.beginPath(); var started=false,firstX=0,lastX=0,firstY=0,lastY=0;
  for(var i=0;i<S.length;i++){ var v=metricVal(S[i],m.id); if(v<0) continue; var px=X(S[i].T),py=Y(v); if(!started){ ctx.moveTo(px,py); started=true; firstX=px; firstY=py; } else ctx.lineTo(px,py); lastX=px; lastY=py; }
  if(started){ ctx.lineTo(lastX,padT+ph); ctx.lineTo(firstX,padT+ph); ctx.closePath(); ctx.fillStyle=grad; ctx.fill(); }
  ctx.beginPath(); started=false; for(var i=0;i<S.length;i++){ var v=metricVal(S[i],m.id); if(v<0) continue; var px=X(S[i].T),py=Y(v); if(!started){ ctx.moveTo(px,py); started=true; } else ctx.lineTo(px,py); }
  ctx.strokeStyle=m.color; ctx.lineWidth=2; ctx.lineJoin='round'; ctx.stroke(); ctx.restore();
  ctx.setLineDash([4,3]); ctx.lineWidth=1;
  function hline(v,c){ if(v<0) return; var yy=Y(v); ctx.strokeStyle=c; ctx.beginPath(); ctx.moveTo(padL,yy); ctx.lineTo(padL+pw,yy); ctx.stroke(); ctx.setLineDash([]); ctx.fillStyle=c; ctx.font='11px Consolas,monospace'; ctx.fillText(fmt(v,m.dec),padL+pw+6,yy+4); ctx.setLineDash([4,3]); }
  hline(mx,'#4aa8ff'); hline(avg,'#44dd9a'); hline(mn,'#f5b942'); ctx.setLineDash([]);
  // legend
  ch.legend.innerHTML='<span><i style=""background:#4aa8ff""></i>最大值 <b>'+fmt(mx,m.dec)+'</b></span><span><i style=""background:#44dd9a""></i>平均值 <b>'+fmt(avg,m.dec)+'</b></span><span><i style=""background:#f5b942""></i>最小值 <b>'+fmt(mn,m.dec)+'</b></span>';
  var t0=S[0].T,t1=S[S.length-1].T; ctx.fillStyle='#6f87a8'; ctx.font='11px Consolas,monospace';
  var dur=t1-t0; ctx.fillText(formatT(t0),padL,padT+ph+14); ctx.textAlign='right'; ctx.fillText(formatT(t1),padL+pw,padT+ph+14); ctx.textAlign='start';
  if(ch.hover>=0 && S[ch.hover]){ var s=S[ch.hover]; var px=X(s.T); var v=metricVal(s,m.id); ctx.strokeStyle='rgba(220,235,255,.65)'; ctx.lineWidth=1; ctx.setLineDash([3,3]); ctx.beginPath(); ctx.moveTo(px,padT); ctx.lineTo(px,padT+ph); ctx.stroke(); ctx.setLineDash([]); if(v>=0){ ctx.fillStyle=m.color; ctx.beginPath(); ctx.arc(px,Y(v),4,0,6.283); ctx.fill(); ctx.strokeStyle='#0b1423'; ctx.lineWidth=2; ctx.stroke(); } }
}
function formatT(t){ var s=Math.round(t); var m=Math.floor(s/60); s=s%60; return (m<10?'0':'')+m+':'+(s<10?'0':'')+s; }
function showTip(ch,e,r){ var S=REPORT.Samples||[]; var i=ch.hover; if(i<0||i>=S.length||!S[i]) return; var m=getMetric(ch.metric); var v=metricVal(S[i],m.id); ch.tip.innerHTML='<b style=""color:#e7eef8"">'+m.title+'</b>　'+fmt(v,m.dec)+' '+m.unit+'<br><span style=""color:#7f96b5"">采样点 '+formatT(S[i].T)+'</span>'; ch.tip.style.display='block'; var tw=ch.tip.offsetWidth; var x=e.clientX-r.left+14; if(x+tw>r.width-4) x=e.clientX-r.left-tw-14; ch.tip.style.left=Math.max(4,x)+'px'; ch.tip.style.top=Math.max(4,e.clientY-r.top-18)+'px'; }
initChart('c0','fps'); initChart('c1','cpu_load'); initChart('c2','gpu_d3d');
</script></body></html>");
            return sb.ToString();
        }

        static void Sbc(StringBuilder sb, string label, string val, string sub)
        {
            sb.AppendLine("<div class=\"card sum\"><div class=\"lb\">" + H(label) + "</div><div class=\"val\">" + val + "</div><div class=\"sub\">" + H(sub) + "</div></div>");
        }

        static void HtmlChart(StringBuilder sb, string id, string metric)
        {
            MetricDef m = ReportMetrics.All[ReportMetrics.IndexOf(metric)];
            sb.AppendLine("<div class=\"card chartcard\"><div class=\"chead\"><select id=\"" + id + "_sel\"></select><div class=\"legend\"></div></div><div class=\"canvasbox\" id=\"" + id + "\"><canvas></canvas><div class=\"tip\"></div></div></div>");
        }

        static double MaxOf(SessionReport r, string id)
        {
            double min, max; MinMax(r, ReportMetrics.All[ReportMetrics.IndexOf(id)], out min, out max);
            return max;
        }

        static void DetailTile(StringBuilder sb, SessionReport r, string id, string unit, string label)
        {
            MetricDef m = ReportMetrics.All[ReportMetrics.IndexOf(id)];
            double sum = 0; int n = 0; double mn = double.MaxValue, mx = double.MinValue;
            for (int i = 0; i < r.Samples.Count; i++)
            {
                double v = m.Get(r.Samples[i]);
                if (!Valid(v)) continue;
                sum += v; n++;
                if (v < mn) mn = v;
                if (v > mx) mx = v;
            }
            string avgTxt = n > 0 ? (sum / n).ToString(m.Decimals > 0 ? "F" + m.Decimals : "F0", CultureInfo.InvariantCulture) : "--";
            string sub = n > 0 ? ("最低 " + mn.ToString(m.Decimals > 0 ? "F" + m.Decimals : "F0", CultureInfo.InvariantCulture) + " / 最高 " + mx.ToString(m.Decimals > 0 ? "F" + m.Decimals : "F0", CultureInfo.InvariantCulture)) : "无数据";
            sb.AppendLine("<div class=\"tile\"><div class=\"l\">" + H(label) + "</div><div class=\"v\" style=\"color:" + ColorHex(m.Color) + "\">" + avgTxt + " <span style=\"font-size:11px;color:#8ba0be\">" + H(unit) + "</span></div><div class=\"m\">" + sub + "</div></div>");
        }

        static string ColorHex(Color c)
        {
            return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }

        static string BuildMetricJs()
        {
            StringBuilder sb = new StringBuilder();
            bool sawMetric = false;
            sb.Append("[");
            for (int i = 0; i < ReportMetrics.All.Count; i++)
            {
                MetricDef m = ReportMetrics.All[i];
                if (m.Id == "fps_low1" || m.Id == "fps_low01") continue; // rolling low metrics are desktop-only for now
                if (sawMetric) sb.Append(",");
                sawMetric = true;
                sb.Append("{\"id\":\"" + m.Id + "\",\"title\":\"" + m.Title + "\",\"unit\":\"" + m.Unit + "\",\"dec\":" + m.Decimals + ",\"max\":\"" + m.FixedMax.ToString(CultureInfo.InvariantCulture) + "\",\"color\":\"" + ColorHex(m.Color) + "\"}");
            }
            sb.Append("]");
            return sb.ToString();
        }

        public static string DurationText(double sec)
        {
            if (sec < 60) return sec.ToString("F0", CultureInfo.InvariantCulture) + " 秒";
            int total = (int)Math.Round(sec);
            int h = total / 3600, m = (total % 3600) / 60, s = total % 60;
            if (h > 0) return h + " 小时 " + m + " 分钟";
            return m + " 分钟 " + s + " 秒";
        }
    }
}