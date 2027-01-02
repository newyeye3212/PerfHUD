using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace PerfHud
{
    class ReportColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder { get { return Theme.G(64); } }
        public override Color ToolStripDropDownBackground { get { return Theme.G(20); } }
        public override Color ImageMarginGradientBegin { get { return Theme.G(20); } }
        public override Color ImageMarginGradientMiddle { get { return Theme.G(20); } }
        public override Color ImageMarginGradientEnd { get { return Theme.G(20); } }
        public override Color MenuItemSelected { get { return Theme.G(44); } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.G(44); } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.G(44); } }
        public override Color MenuItemBorder { get { return Theme.G(66); } }
        public override Color ToolStripBorder { get { return Theme.G(64); } }
    }

    public class PerformanceReportView : Control
    {
        readonly float scale;
        readonly PerfHudCore core;
        readonly float VW = 874, VH = 622;

        List<SessionReport> sessions = new List<SessionReport>();
        int selectedIndex = 0;
        int tab = 0;
        int overviewMetric = 0;
        int[] chartMetrics;
        double[] metAvg, metMin, metMax;
        int lastRevision = -1;
        long lastDataTick = -1;
        string lastSelKey = "";
        int lastSampleSig = -1;
        // v2.36: 图表专用彩色（界面保持黑白风，曲线/参考线用彩色区分，一眼看出掉帧）
        static readonly Color ChartBlue = Color.FromArgb(56, 189, 248);
        static readonly Color ChartYellow = Color.FromArgb(250, 204, 21);
        static readonly Color ChartPink = Color.FromArgb(244, 114, 182);
        static readonly Color ChartGreen = Color.FromArgb(52, 211, 153);
        static readonly Color ChartOrange = Color.FromArgb(251, 146, 60);
        static readonly Color ChartRed = Color.FromArgb(248, 113, 113);
        static readonly Color ChartCyan = Color.FromArgb(34, 211, 238);
        static readonly Color ChartViolet = Color.FromArgb(167, 139, 250);
        int loadedRevision = -1;
        long lastLiveStamp = -1;
        int lastLiveSamples = -1;
        bool lastLiveCap = false;
        bool showLiveOverview = true; // v3.05: 对局进行中默认显示当前游戏与采集状态，不把旧历史报告置顶
        string autoLiveKey = "";
        bool selectNewestAfterLive = false; // v2.73: one-shot draw after the live session finishes
        // v2.43: 日历视图（按天聚合分析报告）
        DateTime calMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        DateTime calDay = DateTime.Today;
        bool calInit = false;
        string pendingSelectPath = "";
        // v2.33: asynchronous report-library loading (no UI-thread freeze when entering report page)
        readonly object loadLock = new object();
        volatile bool loading;
        volatile bool loadShowOverlay;
        volatile bool loadDone;
        volatile bool loadForce;
        volatile bool reloadQueued;
        volatile bool reloadQueuedOverlay;
        List<SessionReport> loadResult;
        System.Windows.Forms.Timer loadAnimTimer;
        long loadAnimStart;

        int hoverChart = -1;
        int hoverIndex = -1;
        float hoverMX, hoverMY;

        // time-segment selection (index range over Samples; segActive=false means full report)
        bool segActive = false;
        int segA = 0, segB = -1;
        int dragHandle = 0; // 1 = start handle, 2 = end handle
        double segAvgFps, segMinFps, segMaxFps, segLow1, segLow01, segAvgFtMs, segMaxFtMs;
        int segFrames, segOver33, segOver50;
        bool showLow1 = true, showLow01 = true;

        string statusMsg = "";
        long statusUntil = 0;
        ContextMenuStrip openMenu;

        static readonly string[] TabNames = new string[] { "性能报告", "性能图表", "硬件详情", "禁用名单", "日历" };

        public PerformanceReportView(float scale, PerfHudCore core)
        {
            this.scale = scale;
            this.core = core;
            chartMetrics = new int[] { ReportMetrics.IndexOf("fps"), ReportMetrics.IndexOf("cpu_load"), ReportMetrics.IndexOf("gpu_d3d") };
            metAvg = new double[ReportMetrics.All.Count];
            metMin = new double[ReportMetrics.All.Count];
            metMax = new double[ReportMetrics.All.Count];
            showLow1 = core.Cfg.ReportShowLow1;
            showLow01 = core.Cfg.ReportShowLow01;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.ContentBg;
            TabStop = false;
            loadAnimTimer = new System.Windows.Forms.Timer();
            loadAnimTimer.Interval = 33;
            loadAnimTimer.Tick += OnLoadAnimTick;
            lastLiveStamp = core.CurrentSessionStamp;
            StartLoad(true, true, false); // v2.33: background load + spinner instead of blocking constructor
        }

        void StartLoad(bool force, bool showOverlay, bool queueIfBusy)
        {
            if (IsDisposed) return;
            lock (loadLock)
            {
                if (loading)
                {
                    if (queueIfBusy) { reloadQueued = true; reloadQueuedOverlay |= showOverlay; }
                    return;
                }
                loading = true;
                loadShowOverlay = showOverlay || sessions.Count == 0;
                loadDone = false;
                loadResult = null;
                loadForce = force;
                loadAnimStart = NowMs();
            }
            try { if (!loadAnimTimer.Enabled) loadAnimTimer.Start(); } catch { }
            Invalidate();
            Thread th = new Thread(delegate()
            {
                List<SessionReport> list = null;
                try { list = core.GetReportSessions(force); } catch { list = new List<SessionReport>(); }
                lock (loadLock) { loadResult = list ?? new List<SessionReport>(); loadDone = true; }
            });
            th.IsBackground = true;
            th.Name = "PerfHUD-ReportLoad";
            try { th.Priority = ThreadPriority.BelowNormal; } catch { }
            th.Start();
        }

        void OnLoadAnimTick(object sender, EventArgs e)
        {
            if (IsDisposed) { try { loadAnimTimer.Stop(); } catch { } return; }
            List<SessionReport> res = null; bool done; bool force; bool queued = false, queuedOv = false;
            lock (loadLock)
            {
                done = loadDone;
                if (done)
                {
                    res = loadResult; loadResult = null; loadDone = false; force = loadForce;
                    queued = reloadQueued; queuedOv = reloadQueuedOverlay; reloadQueued = false; reloadQueuedOverlay = false;
                    loading = false; // release before restarting queued load
                }
                else force = false;
            }
            if (!done) { Invalidate(); return; }
            ApplyLoadedSessions(res, force);
            if (queued) { StartLoad(true, queuedOv, false); return; }
            try { loadAnimTimer.Stop(); } catch { }
            Invalidate();
        }

        void ApplyLoadedSessions(List<SessionReport> list, bool force)
        {
            string prevKey = (selectedIndex >= 0 && selectedIndex < sessions.Count) ? KeyOf(sessions[selectedIndex]) : "";
            bool wasLive = selectedIndex >= 0 && selectedIndex < sessions.Count && sessions[selectedIndex].Live;
            int oldSig = lastSampleSig;
            sessions = list ?? new List<SessionReport>();
            string newLiveKey = (sessions.Count > 0 && sessions[0].Live) ? KeyOf(sessions[0]) : "";
            bool autoPickLive = newLiveKey.Length > 0 && newLiveKey != autoLiveKey;
            if (autoPickLive) autoLiveKey = newLiveKey;
            if (!calInit || autoPickLive)
            {
                DateTime d = sessions.Count > 0 ? sessions[0].StartTime.Date : DateTime.Today;
                calDay = d;
                calMonth = new DateTime(d.Year, d.Month, 1);
                calInit = true;
            }
            int idx = -1;
            if (selectNewestAfterLive && sessions.Count > 0) { idx = 0; selectNewestAfterLive = false; } // v2.73: show the just-finished report once
            if (idx < 0 && autoPickLive) idx = 0;
            if (idx < 0 && pendingSelectPath.Length > 0)
            {
                for (int i = 0; i < sessions.Count; i++)
                    if (!string.IsNullOrEmpty(sessions[i].FilePath) && string.Equals(sessions[i].FilePath, pendingSelectPath, StringComparison.OrdinalIgnoreCase)) { idx = i; break; }
                if (idx >= 0) pendingSelectPath = "";
            }
            if (idx < 0 && prevKey.Length > 0)
            {
                for (int i = 0; i < sessions.Count; i++)
                    if (KeyOf(sessions[i]) == prevKey) { idx = i; break; }
            }
            if (idx < 0) idx = 0;
            if (idx >= sessions.Count) idx = Math.Max(0, sessions.Count - 1);
            selectedIndex = idx;
            SessionReport cur = CurrentReport;
            string key = KeyOf(cur);
            int sig = cur != null ? cur.Samples.Count : -1;
            bool changed = key != lastSelKey || sig != lastSampleSig || core.ReportRevision != lastRevision || wasLive || force;
            bool sameReport = prevKey.Length > 0 && key == prevKey;
            bool followEnd = segActive && oldSig > 0 && segB >= oldSig - 1;
            selectedIndex = idx;
            if (!sameReport) { segActive = false; dragHandle = 0; }
            else if (segActive && followEnd && sig > oldSig) segB = sig - 1;
            lastSelKey = key; lastSampleSig = sig; lastRevision = core.ReportRevision; loadedRevision = core.ReportRevision;
            if (changed)
            {
                RecomputeStats();
                hoverIndex = -1; hoverChart = -1;
            }
            Invalidate();
        }

        static long NowMs() { return DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond; }
        float S(float v) { return v * scale; }
        RectangleF R(float x, float y, float w, float h) { return new RectangleF(x * scale, y * scale, w * scale, h * scale); }
        static bool In(RectangleF lr, float mx, float my) { return mx >= lr.X && mx <= lr.Right && my >= lr.Y && my <= lr.Bottom; }

        SessionReport CurrentReport
        {
            get
            {
                if (selectedIndex >= 0 && selectedIndex < sessions.Count) return sessions[selectedIndex];
                return null;
            }
        }

        static string KeyOf(SessionReport r)
        {
            if (r == null) return "";
            if (r.Live) return "LIVE|" + r.GameName + "|" + r.StartTime.Ticks;
            return "FILE|" + (r.FilePath ?? "") + "|" + r.StartTime.Ticks;
        }

        void NormalizeSegment(SessionReport r)
        {
            int n = (r != null && r.Samples != null) ? r.Samples.Count : 0;
            if (n <= 0) { segActive = false; segA = 0; segB = 0; return; }
            if (!segActive) { segA = 0; segB = n - 1; return; }
            if (segA < 0) segA = 0;
            if (segB < 0 || segB > n - 1) segB = n - 1;
            if (segA > n - 1) segA = n - 1;
            if (segB < segA) segB = segA;
            if (segA == 0 && segB >= n - 1) { segActive = false; segA = 0; segB = n - 1; }
        }

        void GetSegRange(SessionReport r, out int a, out int b)
        {
            int n = (r != null && r.Samples != null) ? r.Samples.Count : 0;
            if (n <= 0) { a = 0; b = 0; return; }
            if (!segActive) { a = 0; b = n - 1; return; }
            a = Math.Max(0, Math.Min(n - 1, segA));
            b = Math.Max(a, Math.Min(n - 1, segB));
        }

        bool SegmentPartial()
        {
            SessionReport r = CurrentReport;
            if (r == null || r.Samples == null || r.Samples.Count == 0 || !segActive) return false;
            int a, b; GetSegRange(r, out a, out b);
            return a > 0 || b < r.Samples.Count - 1;
        }

        static double LowFromSorted(List<double> sorted, double pct)
        {
            int n = sorted.Count;
            if (n == 0) return 0;
            pct = FrameStats.EffectiveLowPct(pct);
            int k = (int)Math.Ceiling(n * pct);
            if (k < 1) k = 1;
            if (k > n) k = n;
            double sum = 0;
            for (int i = 0; i < k; i++) sum += sorted[i];
            return sum / k;
        }

        // 滚动低帧：v2.49 缩短窗口提高敏感度（1% Low 最近 60s，0.1% Low 最近 120s）
        static double RollingLowAt(List<ReportSample> smp, int segStart, int idx, double pct)
        {
            if (smp == null || idx < segStart || idx >= smp.Count) return double.NaN;
            int winLimit = pct <= 0.0100001 ? 60 : 120;
            int win = Math.Min(winLimit, idx - segStart + 1);
            List<double> vals = new List<double>(win);
            for (int k = idx - win + 1; k <= idx; k++) { double f = smp[k].Fps; if (PerformanceReportStore.Valid(f) && f > 0) vals.Add(f); }
            if (vals.Count < 2) return double.NaN;
            vals.Sort();
            pct = FrameStats.EffectiveLowPct(pct);
            int take = (int)Math.Ceiling(vals.Count * pct);
            if (take < 1) take = 1;
            if (take > vals.Count) take = vals.Count;
            double sum = 0;
            for (int k = 0; k < take; k++) sum += vals[k];
            return sum / take;
        }

        static bool IsLowMetric(string id) { return id == "fps_low1" || id == "fps_low01"; }

        int ReportSmoothRadius()
        {
            if (core == null || core.Cfg == null) return 0;
            int r = core.Cfg.ReportSmoothRadius;
            return r < 0 ? 0 : (r > 3 ? 3 : r);
        }

        double SmoothFpsAt(List<ReportSample> smp, int idx, int lo, int hi)
        {
            if (smp == null || idx < 0 || idx >= smp.Count) return double.NaN;
            double raw = smp[idx].Fps;
            int radius = ReportSmoothRadius();
            if (radius <= 0) return raw;
            double sum = 0; int n = 0;
            int a = Math.Max(lo, idx - radius), b = Math.Min(hi, idx + radius);
            for (int k = a; k <= b; k++)
            {
                double f = smp[k].Fps;
                if (PerformanceReportStore.Valid(f) && f > 0) { sum += f; n++; }
            }
            return n > 0 ? sum / n : raw;
        }

        double SmoothLowAt(List<ReportSample> smp, int segLo, int segHi, int idx, bool low1)
        {
            if (smp == null || idx < 0 || idx >= smp.Count) return double.NaN;
            double raw = low1 ? smp[idx].Low1Fps : smp[idx].Low01Fps;
            if (!PerformanceReportStore.Valid(raw) || raw <= 0)
                return RollingLowAt(smp, segLo, idx, low1 ? 0.01 : 0.001); // 旧报告没有逐秒 Low 字段时保持旧显示
            int radius = ReportSmoothRadius();
            if (radius <= 0) return raw;
            double sum = 0; int n = 0;
            int a = Math.Max(segLo, idx - radius), b = Math.Min(segHi, idx + radius);
            for (int k = a; k <= b; k++)
            {
                double v = low1 ? smp[k].Low1Fps : smp[k].Low01Fps;
                if (PerformanceReportStore.Valid(v) && v > 0) { sum += v; n++; }
            }
            return n > 0 ? sum / n : raw;
        }

        double MetricValueAt(int mi, SessionReport r, int sampleIdx)
        {
            MetricDef m = ReportMetrics.All[mi];
            int segLo, segHi; GetSegRange(r, out segLo, out segHi);
            if (IsLowMetric(m.Id))
                return SmoothLowAt(r.Samples, segLo, segHi, sampleIdx, m.Id == "fps_low1");
            if (m.Id == "fps")
                return SmoothFpsAt(r.Samples, sampleIdx, segLo, segHi);
            return m.Get != null ? m.Get(r.Samples[sampleIdx]) : double.NaN;
        }

        // v2.31: 按当前报告 CPU 架构与有效数据过滤频率指标，避免 AMD 报告出现 Intel 指标或空图
        bool MetricAvailable(int mi)
        {
            if (mi < 0 || mi >= ReportMetrics.All.Count) return false;
            string id = ReportMetrics.All[mi].Id;
            int iCcd0 = ReportMetrics.IndexOf("cpu_ccd0"), iCcd1 = ReportMetrics.IndexOf("cpu_ccd1");
            int iP = ReportMetrics.IndexOf("cpu_pcore"), iE = ReportMetrics.IndexOf("cpu_ecore"), iL = ReportMetrics.IndexOf("cpu_lpe");
            bool dualCcd = PerformanceReportStore.Valid(metAvg[iCcd1]);
            bool intelHybrid = PerformanceReportStore.Valid(metAvg[iP]);
            if (id == "cpu_ccd0" || id == "cpu_ccd1") return dualCcd;
            if (id == "cpu_pcore") return intelHybrid;
            if (id == "cpu_ecore") return intelHybrid && PerformanceReportStore.Valid(metAvg[iE]);
            if (id == "cpu_lpe") return intelHybrid && PerformanceReportStore.Valid(metAvg[iL]);
            if (id == "cpu_clock") return !dualCcd && !intelHybrid;
            if (id == "fps_low1" || id == "fps_low01") return PerformanceReportStore.Valid(metAvg[ReportMetrics.IndexOf("fps")]);
            return true;
        }

        void SanitizeMetricSelection()
        {
            int fps = ReportMetrics.IndexOf("fps"), load = ReportMetrics.IndexOf("cpu_load"), gpu = ReportMetrics.IndexOf("gpu_d3d");
            if (overviewMetric < 0 || overviewMetric >= ReportMetrics.All.Count || !MetricAvailable(overviewMetric)) overviewMetric = fps;
            for (int i = 0; i < chartMetrics.Length; i++)
            {
                if (chartMetrics[i] < 0 || chartMetrics[i] >= ReportMetrics.All.Count || !MetricAvailable(chartMetrics[i]))
                    chartMetrics[i] = (i == 0 ? fps : (i == 1 ? load : gpu));
                if (chartMetrics[i] < 0) chartMetrics[i] = fps;
            }
        }

        void RecomputeStats()
        {
            for (int i = 0; i < ReportMetrics.All.Count; i++) { metAvg[i] = -1; metMin[i] = -1; metMax[i] = -1; }
            segAvgFps = segMinFps = segMaxFps = segLow1 = segLow01 = segAvgFtMs = segMaxFtMs = 0;
            segFrames = 0; segOver33 = 0; segOver50 = 0;
            SessionReport r = CurrentReport;
            if (r == null || r.Samples == null || r.Samples.Count == 0) return;
            NormalizeSegment(r);
            int n = r.Samples.Count;
            int a, b; GetSegRange(r, out a, out b);
            for (int mi = 0; mi < ReportMetrics.All.Count; mi++)
            {
                MetricDef m = ReportMetrics.All[mi];
                if (m.Id == "fps_low1" || m.Id == "fps_low01" || m.Get == null) continue;
                double sum = 0, mn = double.MaxValue, mx = double.MinValue;
                int cnt = 0;
                for (int i = a; i <= b; i++)
                {
                    double v = m.Get(r.Samples[i]);
                    if (!PerformanceReportStore.Valid(v)) continue;
                    sum += v; cnt++;
                    if (v < mn) mn = v;
                    if (v > mx) mx = v;
                }
                if (cnt > 0) { metAvg[mi] = sum / cnt; metMin[mi] = mn; metMax[mi] = mx; }
            }
            // v2.36: 计算 1% Low / 0.1% Low 滚动曲线指标的平均/最小/最大值
            {
                int segCnt = b - a + 1;
                int step = Math.Max(1, (int)Math.Ceiling(segCnt / 600.0));
                string[] lowIds = new string[] { "fps_low1", "fps_low01" };
                double[] lowPcts = new double[] { 0.01, 0.001 };
                for (int li = 0; li < 2; li++)
                {
                    double sum = 0, mn = double.MaxValue, mx = double.MinValue; int cnt = 0;
                    // v2.72: prefer the stored per-second Low values (same source as the curve); fall back to legacy rolling calc only for old reports
                    bool useStored = false;
                    for (int i = a; i <= b; i += step)
                    {
                        double sv = li == 0 ? r.Samples[i].Low1Fps : r.Samples[i].Low01Fps;
                        if (PerformanceReportStore.Valid(sv)) { useStored = true; break; }
                    }
                    for (int i = a; i <= b; i += step)
                    {
                        double lv = useStored ? (li == 0 ? r.Samples[i].Low1Fps : r.Samples[i].Low01Fps) : RollingLowAt(r.Samples, a, i, lowPcts[li]);
                        if (!PerformanceReportStore.Valid(lv)) continue;
                        sum += lv; cnt++; if (lv < mn) mn = lv; if (lv > mx) mx = lv;
                    }
                    int lmi = ReportMetrics.IndexOf(lowIds[li]);
                    if (cnt > 0) { metAvg[lmi] = sum / cnt; metMin[lmi] = mn; metMax[lmi] = mx; }
                }
            }
            SanitizeMetricSelection();
            bool partial = segActive && (a > 0 || b < n - 1);
            if (!partial)
            {
                segAvgFps = r.AvgFps; segMaxFps = r.MaxFps; segMinFps = r.MinFps;
                segLow1 = r.Low1Fps; segLow01 = r.Low01Fps;
                segAvgFtMs = r.AvgFtMs; segMaxFtMs = r.MaxFtMs;
                segFrames = r.Frames; segOver33 = r.Over33; segOver50 = r.Over50;
                return;
            }
            List<double> fps = new List<double>();
            double sumF = 0, sumFt = 0; int nft = 0, o33 = 0, o50 = 0;
            for (int i = a; i <= b; i++)
            {
                ReportSample s = r.Samples[i];
                if (s.Fps > 0)
                {
                    fps.Add(s.Fps); sumF += s.Fps;
                    double ft = s.FrameMs > 0 ? s.FrameMs : 1000.0 / s.Fps;
                    sumFt += ft; nft++;
                    if (ft >= 33.3333) o33++;
                    if (ft >= 50.0) o50++;
                }
            }
            if (fps.Count > 0)
            {
                segAvgFps = sumF / fps.Count;
                segAvgFtMs = nft > 0 ? sumFt / nft : (segAvgFps > 0 ? 1000.0 / segAvgFps : 0);
                fps.Sort();
                segMinFps = fps[0]; segMaxFps = fps[fps.Count - 1];
                segLow1 = LowFromSorted(fps, 0.01);
                segLow01 = LowFromSorted(fps, 0.001);
                segMaxFtMs = segMinFps > 0 ? 1000.0 / segMinFps : 0;
                segFrames = (int)Math.Round(sumF); // estimate ~1 sample per second
                segOver33 = o33; segOver50 = o50;
            }
        }

        public void RefreshData(bool force)
        {
            long prevLiveStamp = lastLiveStamp;
            long liveStamp = core != null ? core.CurrentSessionStamp : 0L;
            bool liveChanged = liveStamp != lastLiveStamp;
            if (liveChanged)
            {
                lastLiveStamp = liveStamp;
                // v2.73: live session just ended -> after the report is saved, auto-select and draw it once
                if (prevLiveStamp != 0 && liveStamp == 0) selectNewestAfterLive = true;
                if (liveStamp != 0) showLiveOverview = true; // 新对局开始自动回到当前对局视图
            }
            if (force) { StartLoad(true, true, true); return; }
            if (sessions.Count == 0) { StartLoad(false, true, false); return; }
            if (loading) return;
            bool revChanged = core.ReportRevision != loadedRevision;
            if (core != null && core.Cfg.LiveReportDraw)
            {
                // v3.04: 实时绘图开关开启时才随样本刷新实时报告；默认关闭，结束后统一生成并绘制
                int liveSamples = core.CurrentLiveSampleCount;
                bool liveCap = core.CurrentLiveChartCapture;
                bool liveDataChanged = liveSamples != lastLiveSamples || liveCap != lastLiveCap;
                if (liveDataChanged) { lastLiveSamples = liveSamples; lastLiveCap = liveCap; }
                if (revChanged || liveChanged || liveDataChanged) StartLoad(false, false, false);
            }
            else
            {
                lastLiveSamples = -1; lastLiveCap = false;
                if (revChanged || liveChanged) StartLoad(false, false, false); // v3.04: 默认对局中只做内存采样，结束后统一生成并绘制报告
            }
        }

        public void TickFromPanel()
        {
            long now = NowMs();
            if (statusMsg.Length > 0 && now > statusUntil) { statusMsg = ""; Invalidate(); }
            long minTickMs = (core != null && core.Cfg.LiveReportDraw) ? 500 : 1500; if (now - lastDataTick < minTickMs) return; // v3.04: 实时绘图开启时 2Hz 检查样本，否则低频检查会话切换
            lastDataTick = now;
            RefreshData(false);
        }

        // ---------------- hit rectangles (logical 874 x 622) ----------------
        RectangleF TabRect(int i) { return new RectangleF(14 + i * 94, 64, 88, 32); } // v3.06: 给右侧“实时绘图”开关让位
        RectangleF LiveDrawToggleRect() { return new RectangleF(486, 67, 104, 24); } // v3.06: 对局中实时绘图开关
        RectangleF SampleToggleRect() { return new RectangleF(688, 67, 170, 24); }   // v2.38: 性能报告页“是否启用采样”开关
        RectangleF DeleteLogRect() { return new RectangleF(596, 67, 84, 24); }        // v2.80: 删除运行日志
        string SampleTargetGame()
        {
            if (core != null && !string.IsNullOrEmpty(core.CurrentGameName)) return core.CurrentGameName;
            SessionReport r = CurrentReport;
            return r != null ? r.GameName : null;
        }
        RectangleF NavRect() { return new RectangleF(420, 15, 180, 28); }   // v2.43: 上下场切换改为下拉框（去掉左右箭头）
        RectangleF ExportRect() { return new RectangleF(606, 15, 78, 28); }
        RectangleF DirRect() { return new RectangleF(688, 15, 62, 28); }
        RectangleF RefreshRect() { return new RectangleF(754, 15, 46, 28); }
        RectangleF CancelMonitorRect() { return new RectangleF(804, 15, 54, 28); } // v2.25: 取消监控此应用
        RectangleF OverviewSelector() { return new RectangleF(30, 379, 118, 24); }
        RectangleF OverviewPlot() { return new RectangleF(30, 414, 764, 170); }
        RectangleF OverviewChip(int which) { return which == 0 ? new RectangleF(154, 379, 92, 24) : new RectangleF(250, 379, 104, 24); }
        RectangleF ChartCard(int i) { return new RectangleF(14, 156 + i * 154, 846, 146); }
        RectangleF ChartSelector(int i) { RectangleF c = ChartCard(i); return new RectangleF(c.X + 14, c.Y + 8, 150, 26); }
        RectangleF ChartChip(int i, int which) { RectangleF c = ChartCard(i); return which == 0 ? new RectangleF(c.X + 172, c.Y + 9, 92, 24) : new RectangleF(c.X + 268, c.Y + 9, 104, 24); }
        RectangleF ChartPlot(int i) { RectangleF c = ChartCard(i); return new RectangleF(c.X + 16, c.Y + 42, 764, 78); }
        RectangleF TimelineCardRect() { return new RectangleF(14, 102, 846, 50); }
        RectangleF TimelineTrackRect() { return new RectangleF(164, 118, 476, 14); }
        RectangleF TimelineFavRect() { return new RectangleF(646, 112, 70, 28); }
        RectangleF TimelineSaveRect() { return new RectangleF(722, 112, 82, 28); }
        RectangleF TimelineResetRect() { return new RectangleF(810, 112, 46, 28); }

        float TimelineX(SessionReport r, int idx)
        {
            RectangleF tr = TimelineTrackRect();
            if (r == null || r.Samples == null || r.Samples.Count == 0) return tr.X;
            double t0 = r.Samples[0].T, t1 = r.Samples[r.Samples.Count - 1].T;
            if (t1 <= t0) return tr.X;
            idx = Math.Max(0, Math.Min(r.Samples.Count - 1, idx));
            return tr.X + (float)((r.Samples[idx].T - t0) / (t1 - t0)) * tr.Width;
        }

        int TimelineIndexAt(SessionReport r, float mx)
        {
            if (r == null || r.Samples == null || r.Samples.Count == 0) return 0;
            int n = r.Samples.Count;
            if (n == 1) return 0;
            RectangleF tr = TimelineTrackRect();
            float frac = (mx - tr.X) / Math.Max(1f, tr.Width);
            frac = Math.Max(0f, Math.Min(1f, frac));
            double t0 = r.Samples[0].T, t1 = r.Samples[n - 1].T;
            double target = t0 + (t1 - t0) * frac;
            int lo = 0, hi = n - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (r.Samples[mid].T < target) lo = mid + 1; else hi = mid;
            }
            if (lo > 0 && Math.Abs(r.Samples[lo - 1].T - target) < Math.Abs(r.Samples[lo].T - target)) lo--;
            return lo;
        }

        bool InTimelineDragArea(SessionReport r, float mx, float my)
        {
            if (r == null || r.Samples == null || r.Samples.Count < 2) return false;
            if (In(TimelineResetRect(), mx, my) || In(TimelineFavRect(), mx, my) || In(TimelineSaveRect(), mx, my)) return false;
            RectangleF tr = TimelineTrackRect();
            return mx >= tr.X - 12 && mx <= tr.Right + 12 && my >= tr.Y - 12 && my <= tr.Bottom + 16;
        }

        int ChartAt(float mx, float my)
        {
            if (CurrentReport == null) return -1;
            if (tab == 0)
            {
                if (In(OverviewPlot(), mx, my)) return 0;
                return -1;
            }
            if (tab == 1)
            {
                for (int i = 0; i < 3; i++) if (In(ChartPlot(i), mx, my)) return i;
            }
            return -1;
        }

        int FindSampleAt(int chart, float mx)
        {
            SessionReport r = CurrentReport;
            if (r == null || r.Samples == null || r.Samples.Count == 0) return -1;
            int a, b; GetSegRange(r, out a, out b);
            if (b <= a) return a;
            RectangleF plot = tab == 0 ? OverviewPlot() : ChartPlot(chart);
            float frac = (mx - plot.X) / Math.Max(1f, plot.Width);
            frac = Math.Max(0f, Math.Min(1f, frac));
            double t0 = r.Samples[a].T;
            double t1 = r.Samples[b].T;
            if (t1 <= t0) return a;
            double target = t0 + (t1 - t0) * frac;
            int lo = a, hi = b;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (r.Samples[mid].T < target) lo = mid + 1; else hi = mid;
            }
            if (lo > a && Math.Abs(r.Samples[lo - 1].T - target) < Math.Abs(r.Samples[lo].T - target)) lo--;
            return lo;
        }

        // ---------------- drawing primitives ----------------
        void Card(Graphics g, RectangleF lr)
        {
            RectangleF r = R(lr.X, lr.Y, lr.Width, lr.Height);
            UiDraw.FillRoundGradient(g, r, S(12), Theme.G(26), Theme.G(19), 90f);
            UiDraw.DrawRound(g, r, S(12), Theme.G(43), Math.Max(1f, scale));
        }

        void Tile(Graphics g, RectangleF lr)
        {
            RectangleF r = R(lr.X, lr.Y, lr.Width, lr.Height);
            UiDraw.FillRound(g, r, S(7), Theme.G(21));
            UiDraw.DrawRound(g, r, S(7), Theme.G(43), Math.Max(1f, scale));
        }

        void Text(Graphics g, string s, float px, bool bold, Color c, float x, float y)
        {
            using (Font f = UiDraw.Font(scale, px, bold))
            using (SolidBrush b = new SolidBrush(c))
                g.DrawString(s ?? "", f, b, S(x), S(y));
        }

        void TextMono(Graphics g, string s, float px, bool bold, Color c, float x, float y)
        {
            using (Font f = UiDraw.Mono(scale, px, bold))
            using (SolidBrush b = new SolidBrush(c))
                g.DrawString(s ?? "", f, b, S(x), S(y));
        }

        void TextAt(Graphics g, string s, Font f, Color c, float x, float y, StringAlignment align)
        {
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = align;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                float xx = align == StringAlignment.Far ? S(x) - g.MeasureString(s ?? "", f).Width : (align == StringAlignment.Center ? S(x) - g.MeasureString(s ?? "", f).Width / 2f : S(x));
                g.DrawString(s ?? "", f, b, xx, S(y));
            }
        }

        void TextInRect(Graphics g, string s, Font f, Color c, RectangleF lr, StringAlignment hAlign, StringAlignment vAlign, bool ellipsis)
        {
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = hAlign; sf.LineAlignment = vAlign;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Trimming = ellipsis ? StringTrimming.EllipsisCharacter : StringTrimming.None;
                g.DrawString(s ?? "", f, b, R(lr.X, lr.Y, lr.Width, lr.Height), sf);
            }
        }

        string Truncate(Graphics g, string s, Font f, float maxLogicalWidth)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (g.MeasureString(s, f).Width <= S(maxLogicalWidth)) return s;
            string t = s;
            while (t.Length > 1 && g.MeasureString(t + "…", f).Width > S(maxLogicalWidth)) t = t.Substring(0, t.Length - 1);
            return t + "…";
        }

        static string Fmt(double v, string fmt)
        {
            if (double.IsNaN(v) || v < 0) return "--";
            return v.ToString(fmt, CultureInfo.InvariantCulture);
        }

        static string FmtAuto(double v, int dec)
        {
            if (double.IsNaN(v) || v < 0) return "--";
            if (Math.Abs(v) >= 1000) return v.ToString("F0", CultureInfo.InvariantCulture);
            return v.ToString(dec > 0 ? "F" + dec : "F0", CultureInfo.InvariantCulture);
        }

        static string ClockOf(SessionReport r, double t)
        {
            try { return r.StartTime.AddSeconds(Math.Max(0, t)).ToString("HH:mm:ss"); }
            catch { return ""; }
        }

        // ---------------- paint ----------------
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.ContentBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            SessionReport r = CurrentReport;
            if (ShouldShowLiveOverview()) PaintLiveHeader(g); else PaintHeader(g, r);
            PaintTabs(g);
            if (ShouldShowLiveOverview())
            {
                PaintLiveSession(g);
                PaintStatus(g);
                return;
            }
            if (tab == 4)
            {
                PaintCalendar(g);
            }
            else if (tab == 3)
            {
                PaintDisabledLists(g);
            }
            else if (r == null || r.Samples == null || r.Samples.Count == 0)
            {
                if (r != null && r.NoChartData) PaintNoChart(g, r);
                else PaintEmpty(g);
            }
            else
            {
                PaintTimeline(g, r);
                if (tab == 0) PaintOverview(g, r);
                else if (tab == 1) PaintCharts(g, r);
                else PaintDetails(g, r);
            }
            PaintStatus(g);
            if (loading && loadShowOverlay) PaintLoadingOverlay(g);
        }

        // v2.33: 黑白风加载遮罩 + 旋转圆环动画（后台线程读报告库，不阻塞 UI）
        void PaintLoadingOverlay(Graphics g)
        {
            using (SolidBrush dim = new SolidBrush(Color.FromArgb(205, 8, 8, 8)))
                g.FillRectangle(dim, 0, 0, Width, Height);
            float cx = Width / 2f, cy = Height / 2f - S(10);
            float rad = S(22);
            using (Pen track = new Pen(Theme.G(70), Math.Max(2f, S(4))))
                g.DrawEllipse(track, cx - rad, cy - rad, rad * 2, rad * 2);
            float ang = ((NowMs() - loadAnimStart) % 1000) / 1000f * 360f - 90f;
            using (Pen arc = new Pen(Theme.G(245), Math.Max(2.5f, S(4.5f))))
            {
                arc.StartCap = LineCap.Round; arc.EndCap = LineCap.Round;
                g.DrawArc(arc, cx - rad, cy - rad, rad * 2, rad * 2, ang, 105f);
            }
            using (Pen arc2 = new Pen(Theme.G(150), Math.Max(1.5f, S(2.5f))))
            {
                arc2.StartCap = LineCap.Round; arc2.EndCap = LineCap.Round;
                g.DrawArc(arc2, cx - rad * 0.55f, cy - rad * 0.55f, rad * 1.1f, rad * 1.1f, -ang * 0.7f, 70f);
            }
            using (Font ft = UiDraw.Font(scale, 16f, true))
            using (Font fs = UiDraw.Font(scale, 10.5f, false))
            {
                string t1 = "正在加载性能报告…";
                string t2 = "读取报告库与采样数据（后台加载，不卡界面）";
                float w1 = g.MeasureString(t1, ft).Width, w2 = g.MeasureString(t2, fs).Width;
                using (SolidBrush b1 = new SolidBrush(Theme.G(245)))
                    g.DrawString(t1, ft, b1, cx - w1 / 2f, cy + rad + S(18));
                using (SolidBrush b2 = new SolidBrush(Theme.G(150)))
                    g.DrawString(t2, fs, b2, cx - w2 / 2f, cy + rad + S(46));
            }
        }

        void PaintHeader(Graphics g, SessionReport r)
        {
            using (LinearGradientBrush bg = new LinearGradientBrush(R(0, 0, VW, 58), Theme.G(25), Theme.G(16), 0f))
                g.FillRectangle(bg, R(0, 0, VW, 58));
            using (Pen p = new Pen(Theme.G(36), Math.Max(1f, scale)))
                g.DrawLine(p, 0, S(58), S(VW), S(58));
            using (LinearGradientBrush acc = new LinearGradientBrush(R(14, 12, 3.5f, 34), Theme.Cyan, Theme.Violet, 90f))
                g.FillRectangle(acc, R(14, 12, 3.5f, 34));
            if (r == null)
            {
                Text(g, "性能报告", 19f, true, Theme.Text, 26, 9);
                Text(g, "等待游戏对局 · 每秒自动记录帧率与硬件状态", 10.8f, false, Theme.Muted, 26, 34);
                PaintNavChip(g, "报告库设置 ▾", Theme.Cyan);
                PaintSmallButton(g, RefreshRect(), "刷新", Theme.Cyan);
                return;
            }
            string title = r.GameName ?? "未知游戏";
            float titleW;
            using (Font tf = UiDraw.Font(scale, 18f, true))
            {
                // measure with the SAME font the title is drawn with, otherwise the live badge
                // lands on top of the title (e.g. "quark_cloud_drive.exe" + "● 实时采集")
                title = Truncate(g, title, tf, r.Live ? 292 : 330);
                titleW = g.MeasureString(title, tf).Width / scale;
            }
            Text(g, title, 18f, true, Theme.Text, 26, 7);
            if (r.Live)
            {
                bool liveCap = core != null && core.CurrentLiveChartCapture;
                Text(g, liveCap ? "● 实时采集" : "● 实时统计", 10.5f, true, liveCap ? Theme.Green : Theme.Muted, 26 + Math.Min(292, titleW) + 10, 14);
            }
            // v3.11: 压缩时间/时长文案，保证分辨率、采样方式完整显示，不被右侧“历史报告”下拉截断
            string datePart = r.StartTime.Date == DateTime.Today ? "" : (r.StartTime.ToString("MM-dd ") + " ");
            string meta = datePart + r.StartTime.ToString("HH:mm:ss") + "–" + r.EndTime.ToString("HH:mm:ss")
                + "  ·  " + CompactDuration(r.DurationSeconds)
                + (r.ResolutionX > 0 ? ("  ·  " + r.ResolutionX + "×" + r.ResolutionY) : "")
                + (r.NoChartData ? "  ·  无图像数据" : "  ·  1Hz");
            using (Font mf = UiDraw.Font(scale, 10.4f, false))
                Text(g, Truncate(g, meta, mf, 386), 10.4f, false, Theme.Muted, 26, 34);

            // session nav（v2.43: 下拉选择，不再用左右箭头）
            PaintNavChip(g, (selectedIndex + 1) + " / " + sessions.Count + (r.Live ? "  当前对局" : "  历史报告") + "  ▾", r.Live ? Theme.Green : Theme.Cyan);
            PaintSmallButton(g, ExportRect(), "导出 HTML", Theme.Cyan);
            PaintSmallButton(g, DirRect(), "打开目录", Theme.Sub);
            PaintSmallButton(g, RefreshRect(), "刷新", Theme.Sub);
            PaintSmallButton(g, CancelMonitorRect(), "取消监控", Theme.G(172));
        }

        // v3.05: 对局进行中（默认结束后绘图）的顶栏：显示当前运行游戏，不把旧历史报告放在顶部
        void PaintLiveHeader(Graphics g)
        {
            using (LinearGradientBrush bg = new LinearGradientBrush(R(0, 0, VW, 58), Theme.G(25), Theme.G(16), 0f))
                g.FillRectangle(bg, R(0, 0, VW, 58));
            using (Pen p = new Pen(Theme.G(36), Math.Max(1f, scale)))
                g.DrawLine(p, 0, S(58), S(VW), S(58));
            using (LinearGradientBrush acc = new LinearGradientBrush(R(14, 12, 3.5f, 34), Theme.Cyan, Theme.Violet, 90f))
                g.FillRectangle(acc, R(14, 12, 3.5f, 34));

            string title = core.CurrentGameName ?? "当前运行游戏";
            using (Font tf = UiDraw.Font(scale, 18f, true))
                title = Truncate(g, title, tf, 368); // v3.06: 顶部状态文字已移除，标题可用宽度放宽到历史报告按钮左侧
            Text(g, title, 18f, true, Theme.Text, 26, 7);
            string stamp = core.CurrentSessionStamp > 0 ? new DateTime(core.CurrentSessionStamp).ToString("HH:mm:ss") : "--:--:--";
            bool on = core.ChartCaptureFor(core.CurrentGameName);
            string meta = "● 当前运行  ·  " + (on ? "采样中" : "采样已暂停") + "  ·  开始 " + stamp
                + "  ·  已运行 " + PerformanceReportStore.DurationText(core.CurrentLiveElapsedSeconds);
            using (Font mf = UiDraw.Font(scale, 10.4f, false))
                Text(g, Truncate(g, meta, mf, 380), 10.4f, false, on ? Theme.Green : Theme.Muted, 26, 34); // v3.06: 第二行限制在 406 逻辑像素内，不进入右侧下拉区

            PaintNavChip(g, "历史报告  " + sessions.Count + "  ▾", Theme.Cyan);
            PaintSmallButton(g, ExportRect(), "导出 HTML", Theme.Dim);
            PaintSmallButton(g, DirRect(), "打开目录", Theme.Sub);
            PaintSmallButton(g, RefreshRect(), "刷新", Theme.Sub);
            PaintSmallButton(g, CancelMonitorRect(), "取消监控", Theme.G(172));
        }
        // v3.05: 当前运行游戏 + 采集状态窗口（性能报告页对局进行中默认显示）
        void PaintLiveSession(Graphics g)
        {
            string game = core.CurrentGameName ?? "未知游戏";
            bool on = core.ChartCaptureFor(game);
            double sec = core.CurrentLiveElapsedSeconds;
            string stamp = core.CurrentSessionStamp > 0 ? new DateTime(core.CurrentSessionStamp).ToString("HH:mm:ss") : "--:--:--";

            // 卡片 1：当前运行游戏
            Card(g, new RectangleF(14, 106, 846, 150));
            Text(g, "当前运行游戏", 10.4f, false, Theme.Muted, 34, 122);
            string shownGame = game;
            using (Font gf = UiDraw.Font(scale, 22f, true))
                shownGame = Truncate(g, game, gf, 520);
            Text(g, shownGame, 22f, true, Theme.Text, 34, 143);
            Text(g, "已运行 " + PerformanceReportStore.DurationText(sec) + "  ·  开始 " + stamp, 10.8f, false, Theme.Sub, 34, 194);
            double fps = core.CurrentLiveFps;
            Text(g, "实时帧率  " + (fps > 0.5 && fps < 100000 ? Fmt(fps, "F0") + " FPS" : "--"), 11f, false, fps > 0.5 ? Theme.Cyan : Theme.Dim, 340, 194);

            RectangleF pill = new RectangleF(668, 122, 170, 30);
            RectangleF pr = R(pill.X, pill.Y, pill.Width, pill.Height);
            UiDraw.FillRound(g, pr, S(15), on ? Color.FromArgb(22, 52, 40) : Theme.G(28));
            UiDraw.DrawRound(g, pr, S(15), on ? Color.FromArgb(44, 110, 82) : Theme.G(72), Math.Max(1f, scale));
            using (Font pf = UiDraw.Font(scale, 11f, true))
                TextInRect(g, on ? "● 采样已开启" : "○ 采样已关闭", pf, on ? Theme.Green : Theme.Muted, pill, StringAlignment.Center, StringAlignment.Center, false);
            Text(g, on ? "后台 1Hz 内存采样中" : "当前游戏不记录采样", 9.8f, false, on ? Theme.Green : Theme.Dim, 692, 160);

            // 卡片 2：采集状态说明
            Card(g, new RectangleF(14, 270, 846, 150));
            Text(g, "采集状态", 10.4f, false, Theme.Muted, 34, 286);
            if (on)
            {
                Text(g, "● 正在后台采样（仅写入内存，对局中不绘图）", 14.5f, true, Theme.Green, 34, 308);
                Text(g, "正在记录：帧率 / 1% Low / 0.1% Low / 显卡与处理器状态", 10.8f, false, Theme.Sub, 34, 340);
                Text(g, "对局结束后自动统一计算并绘制报告曲线，期间不占用 UI 绘制资源。", 10.8f, false, Theme.Muted, 34, 364);
            }
            else
            {
                Text(g, "○ 当前游戏采样已关闭", 14.5f, true, Theme.Muted, 34, 308);
                Text(g, "关闭期间不记录帧率曲线与硬件状态，仅保留 OSD 与基础帧率统计。", 10.8f, false, Theme.Sub, 34, 340);
                Text(g, "点击右上角「当前游戏采样：已关闭」可立即开启，无需重启软件。", 10.8f, false, Theme.Muted, 34, 364);
            }

            Text(g, "顶部「实时绘图」开关：关 = 结束后统一绘图（低开销）；开 = 对局中实时构建并绘制。", 10.2f, false, Theme.Dim, 34, 390);
            // 卡片 3：说明与历史报告入口
            Card(g, new RectangleF(14, 434, 846, 166));
            Text(g, "当前对局", 10.4f, false, Theme.Muted, 34, 450);
            Text(g, "这里只显示正在运行的游戏与采集状态，不会把旧历史报告放在顶部。", 12.2f, true, Theme.Text, 34, 474);
            Text(g, "查看旧报告：点击顶部「历史报告 ▾」，选中后才会离开当前对局页面。", 10.8f, false, Theme.Sub, 34, 508);
            Text(g, "对局结束后，本次报告会自动生成并排在历史报告第一位。", 10.8f, false, Theme.Sub, 34, 534);
            Text(g, "快捷键：顶部右侧可切换当前游戏采样、取消监控或打开报告目录。", 10.8f, false, Theme.Dim, 34, 560);
        }
        static string CompactDuration(double sec)
        {
            int total = (int)Math.Round(Math.Max(0, sec));
            int h = total / 3600, m = (total % 3600) / 60, s = total % 60;
            if (h > 0) return h + "时" + m.ToString("00") + "分" + s.ToString("00") + "秒";
            if (m > 0) return m + "分" + s.ToString("00") + "秒";
            return s + "秒";
        }
        void PaintSmallButton(Graphics g, RectangleF lr, string label, Color fg)
        {
            RectangleF rr = R(lr.X, lr.Y, lr.Width, lr.Height);
            UiDraw.FillRound(g, rr, S(7), Theme.G(27));
            UiDraw.DrawRound(g, rr, S(7), Theme.G(58), Math.Max(1f, scale));
            using (Font f = UiDraw.Font(scale, 10.4f, false))
                TextInRect(g, label, f, fg, lr, StringAlignment.Center, StringAlignment.Center, false);
        }

        void PaintNavChip(Graphics g, string label, Color fg)
        {
            RectangleF lr = NavRect();
            RectangleF rr = R(lr.X, lr.Y, lr.Width, lr.Height);
            UiDraw.FillRound(g, rr, S(7), Theme.G(27));
            UiDraw.DrawRound(g, rr, S(7), Theme.G(58), Math.Max(1f, scale));
            using (Font f = UiDraw.Font(scale, 10f, false))
                TextInRect(g, label, f, fg, lr, StringAlignment.Center, StringAlignment.Center, true);
        }

        // v2.22: 该游戏关闭了「图像数据采集」——只有基础帧率汇总（AVG/MAX/MIN/1% Low/0.1% Low），无每秒曲线
        void PaintNoChart(Graphics g, SessionReport r)
        {
            if (tab != 0) return; // v2.66: 无图像数据时，图表/硬件详情页直接留空，不显示占位提示
            string[] labels = new string[] { "平均帧率  AVG", "最大值  MAX", "最小值  MIN", "1% Low", "0.1% Low" };
            string[] vals = new string[] { Fmt(r.AvgFps, "F1"), Fmt(r.MaxFps, "F0"), Fmt(r.MinFps, "F0"), Fmt(r.Low1Fps, "F1"), Fmt(r.Low01Fps, "F1") };
            string[] subs = new string[] { "平均帧时间 " + Fmt(r.AvgFtMs, "F2") + " ms", "最高瞬时帧率", "最低瞬时帧率", "最慢 1% 帧平均", "最慢 0.1% 帧平均" };
            Color[] cols = new Color[] { ChartBlue, ChartCyan, ChartOrange, ChartYellow, ChartPink };
            for (int i = 0; i < 5; i++)
            {
                float x = 14 + i * 171;
                Card(g, new RectangleF(x, 156, 162, 64));
                Text(g, labels[i], 10f, false, Theme.Muted, x + 14, 164);
                using (Font vf = UiDraw.Mono(scale, 25f, true))
                using (SolidBrush vb = new SolidBrush(cols[i]))
                    g.DrawString(vals[i], vf, vb, S(x + 12), S(179));
                Text(g, subs[i], 8.8f, false, Theme.Dim, x + 14, 201);
            }
            // v2.66: 关闭图像数据采集后不再显示空状态占位卡片/提示，只保留上方基础帧率汇总
        }

        void PaintTabs(Graphics g)
        {
            using (Pen basePen = new Pen(Theme.G(38), Math.Max(1f, scale)))
                g.DrawLine(basePen, S(14), S(95), S(860), S(95));
            for (int i = 0; i < TabNames.Length; i++)
            {
                RectangleF tr = TabRect(i);
                bool sel = i == tab;
                using (Font f = UiDraw.Font(scale, 12.6f, sel))
                    TextInRect(g, TabNames[i], f, sel ? Theme.Cyan : Theme.Muted, new RectangleF(tr.X, tr.Y - 2, tr.Width, 28), StringAlignment.Center, StringAlignment.Center, false);
                if (sel)
                {
                    RectangleF bar = new RectangleF(tr.X + 18, 94, tr.Width - 36, 3);
                    using (LinearGradientBrush bg = new LinearGradientBrush(R(bar.X, bar.Y, bar.Width, bar.Height), Theme.Cyan, Theme.Violet, 0f))
                        g.FillRectangle(bg, R(bar.X, bar.Y, bar.Width, bar.Height));
                }
            }
            // v3.06: 对局中实时绘图开关常驻标签栏，与“当前游戏采样”并排
            {
                bool liveDraw = core != null && core.Cfg != null && core.Cfg.LiveReportDraw;
                RectangleF tr = LiveDrawToggleRect();
                RectangleF rr = R(tr.X, tr.Y, tr.Width, tr.Height);
                UiDraw.FillRound(g, rr, S(12), liveDraw ? Color.FromArgb(18, 44, 54) : Theme.G(27));
                UiDraw.DrawRound(g, rr, S(12), liveDraw ? Theme.Cyan : Theme.G(70), Math.Max(1f, scale));
                using (Font f = UiDraw.Font(scale, 9.6f, liveDraw))
                    TextInRect(g, liveDraw ? "实时绘图：开" : "实时绘图：关", f, liveDraw ? Theme.Cyan : Theme.Muted, tr, StringAlignment.Center, StringAlignment.Center, false);
            }
            // v3.09: 报告页主删除按钮改为直接删除当前显示的报告；运行日志删除移到「历史报告」菜单
            {
                SessionReport curForDel = CurrentReport;
                bool canDel = curForDel != null && !curForDel.Live && !ShouldShowLiveOverview();
                RectangleF dr = R(DeleteLogRect().X, DeleteLogRect().Y, DeleteLogRect().Width, DeleteLogRect().Height);
                UiDraw.FillRound(g, dr, S(8), canDel ? Color.FromArgb(54, 27, 27) : Theme.G(24));
                UiDraw.DrawRound(g, dr, S(8), canDel ? Color.FromArgb(145, 90, 90) : Theme.G(62), Math.Max(1f, scale));
                using (Font f = UiDraw.Font(scale, 9.4f, false))
                    TextInRect(g, "删除报告", f, canDel ? Color.FromArgb(238, 124, 124) : Theme.Dim, DeleteLogRect(), StringAlignment.Center, StringAlignment.Center, false);
            }            // v2.42: 当前游戏（实时）优先；没有实时游戏时才指向当前历史报告
            SessionReport curRep = CurrentReport;
            string curLive = core != null ? core.CurrentGameName : null;
            bool hasLive = !string.IsNullOrEmpty(curLive);
            string tg = hasLive ? curLive : (curRep != null ? curRep.GameName : null);
            if (!string.IsNullOrEmpty(tg))
            {
                bool on = core.ChartCaptureFor(tg);
                // v3.06: 顶部不再叠画第二行采样状态，状态已在当前对局卡片与右侧开关中显示，避免与标题/历史报告按钮重叠

                RectangleF lr = SampleToggleRect();
                RectangleF rr = R(lr.X, lr.Y, lr.Width, lr.Height);
                string state = on ? "已开启" : "已关闭";
                string label = (hasLive ? "当前游戏采样：" : "本报告采样：") + state;
                if (on)
                {
                    UiDraw.FillRound(g, rr, S(12), Theme.G(225));
                    using (SolidBrush b = new SolidBrush(Theme.G(20)))
                    using (Font f = UiDraw.Font(scale, 10.2f, true))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                        g.DrawString(label, f, b, rr, sf);
                }
                else
                {
                    UiDraw.FillRound(g, rr, S(12), Theme.G(27));
                    UiDraw.DrawRound(g, rr, S(12), Theme.G(105), Math.Max(1f, scale));
                    using (SolidBrush b = new SolidBrush(Theme.Muted))
                    using (Font f = UiDraw.Font(scale, 10.2f, false))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                        g.DrawString(label, f, b, rr, sf);
                }
            }
        }

        // ---- v2.38: 禁用名单（哪些游戏禁用采样 / 哪些禁用 OSD 和采样） ----
        static readonly RectangleF DisCardLeft = new RectangleF(14, 104, 414, 478);
        static readonly RectangleF DisCardRight = new RectangleF(446, 104, 414, 478);
        const int DisMaxRows = 12;

        static string DisPlayName(string k)
        {
            k = (k ?? "").Trim();
            if (k.Length == 0) return k;
            if (k.IndexOf('.') < 0) k += ".exe";
            return k;
        }

        List<string> GetDisabledSampleGames()
        {
            List<string> list = new List<string>();
            try
            {
                if (core != null && core.Cfg != null && core.Cfg.GameChartCapture != null)
                    foreach (KeyValuePair<string, bool> kv in core.Cfg.GameChartCapture)
                        if (!kv.Value && !string.IsNullOrEmpty(kv.Key)) list.Add(DisPlayName(kv.Key));
            }
            catch { }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        List<string> GetIgnoredGames()
        {
            List<string> list = new List<string>();
            try
            {
                string[] arr = core != null && core.Cfg != null ? core.Cfg.UserIgnoredProcesses : null;
                if (arr != null)
                    for (int i = 0; i < arr.Length; i++) if (!string.IsNullOrWhiteSpace(arr[i])) list.Add(DisPlayName(arr[i]));
            }
            catch { }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        RectangleF DisRowButton(RectangleF card, int row)
        {
            return new RectangleF(card.X + card.Width - 92, card.Y + 74 + row * 30 + 3, 78, 24);
        }

        RectangleF DisRowRect(RectangleF card, int row)
        {
            return new RectangleF(card.X + 10, card.Y + 74 + row * 30, card.Width - 20, 28);
        }

        void PaintDisabledCard(Graphics g, RectangleF card, string title, string subtitle, string emptyText, string btnText, List<string> names)
        {
            RectangleF rr = R(card.X, card.Y, card.Width, card.Height);
            UiDraw.FillRound(g, rr, S(9), Theme.G(22));
            UiDraw.DrawRound(g, rr, S(9), Theme.G(45), Math.Max(1f, scale));
            Text(g, title, 13.2f, true, Theme.Text, card.X + 18, card.Y + 14);
            Text(g, subtitle, 9.2f, false, Theme.Muted, card.X + 18, card.Y + 40);
            using (Font cf = UiDraw.Font(scale, 10.2f, true))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Far, FormatFlags = StringFormatFlags.NoWrap })
            using (SolidBrush cb = new SolidBrush(Theme.Sub))
                g.DrawString(names.Count + " 个", cf, cb, R(card.X + card.Width - 104, card.Y + 14, 86, 22), sf);
            using (Pen sep = new Pen(Theme.G(40), Math.Max(1f, scale)))
                g.DrawLine(sep, S(card.X + 16), S(card.Y + 62), S(card.X + card.Width - 16), S(card.Y + 62));
            if (names.Count == 0)
            {
                TextInRect(g, emptyText, UiDraw.Font(scale, 10.6f, false), Theme.Dim,
                    new RectangleF(card.X + 18, card.Y + 86, card.Width - 36, 28), StringAlignment.Near, StringAlignment.Center, false);
                return;
            }
            int shown = Math.Min(names.Count, DisMaxRows);
            for (int i = 0; i < shown; i++)
            {
                RectangleF rowR = R(card.X + 10, card.Y + 74 + i * 30, card.Width - 20, 28);
                UiDraw.FillRound(g, rowR, S(5), i % 2 == 0 ? Theme.G(27) : Theme.G(21));
                using (Font nf = UiDraw.Font(scale, 10.4f, false))
                    TextInRect(g, Truncate(g, names[i], nf, card.Width - 132), nf, Theme.Sub,
                        new RectangleF(card.X + 20, card.Y + 74 + i * 30, card.Width - 130, 28), StringAlignment.Near, StringAlignment.Center, true);
                RectangleF br = R(DisRowButton(card, i).X, DisRowButton(card, i).Y, 78, 24);
                UiDraw.FillRound(g, br, S(6), Theme.G(42));
                UiDraw.DrawRound(g, br, S(6), Theme.G(78), Math.Max(1f, scale));
                using (Font bf = UiDraw.Font(scale, 9.4f, false))
                    TextInRect(g, btnText, bf, Theme.Text, DisRowButton(card, i), StringAlignment.Center, StringAlignment.Center, false);
            }
            if (names.Count > shown)
            {
                Text(g, "… 还有 " + (names.Count - shown) + " 个，可在「报告 › 报告库设置」中查看", 9.2f, false, Theme.Dim, card.X + 18, card.Y + card.Height - 24);
            }
        }

        void PaintDisabledLists(Graphics g)
        {
            List<string> noSample = GetDisabledSampleGames();
            List<string> noBoth = GetIgnoredGames();
            PaintDisabledCard(g, DisCardLeft, "仅禁用采样", "仍显示 OSD，仅保留基础帧率统计（不采集每秒硬件曲线 / CSV）", "暂无：所有游戏均启用采样", "恢复采样", noSample);
            PaintDisabledCard(g, DisCardRight, "禁用 OSD 和采样", "已取消监控：不显示 OSD，也不记录帧率与采样", "暂无：没有被取消监控的游戏", "恢复监控", noBoth);
        }

        bool HandleDisabledListsClick(float mx, float my)
        {
            List<string> noSample = GetDisabledSampleGames();
            for (int i = 0; i < Math.Min(noSample.Count, DisMaxRows); i++)
            {
                if (In(DisRowButton(DisCardLeft, i), mx, my))
                {
                    string n = noSample[i];
                    core.SetChartCaptureFor(n, true);
                    try { core.SaveConfig(); } catch { }
                    ShowStatus("已恢复采样：" + n);
                    Invalidate();
                    return true;
                }
            }
            List<string> noBoth = GetIgnoredGames();
            for (int i = 0; i < Math.Min(noBoth.Count, DisMaxRows); i++)
            {
                if (In(DisRowButton(DisCardRight, i), mx, my))
                {
                    string n = noBoth[i];
                    if (core.RestoreMonitoringApp(n))
                    {
                        ShowStatus("已恢复 OSD 和采样：" + n);
                        Invalidate();
                    }
                    else ShowStatus("恢复失败：" + n);
                    return true;
                }
            }
            return false;
        }

        void ToggleSamplingForReport()
        {
            SessionReport r = CurrentReport;
            bool liveGame = core != null && !string.IsNullOrEmpty(core.CurrentGameName);
            string g = liveGame ? core.CurrentGameName : (r != null && !string.IsNullOrEmpty(r.GameName) ? r.GameName : null);
            if (string.IsNullOrEmpty(g)) { ShowStatus("没有可切换采样的游戏"); return; }
            bool before = core.ChartCaptureFor(g);
            core.SetChartCaptureFor(g, !before);
            try { core.SaveConfig(); } catch { }
            bool live = liveGame || (r != null && r.Live);
            if (before) ShowStatus("已关闭采样：" + g + (live ? "（当前对局立即停止采样）" : "（下次该游戏生效）"));
            else ShowStatus("已开启采样：" + g + (live ? ((core.Cfg.LiveReportDraw) ? "（当前对局边采样边绘图）" : "（后台内存采样，结束后统一生成曲线）") : "（下次该游戏生效）"));
            Invalidate();
            RefreshData(false);
        }

        void PaintStatus(Graphics g)
        {
            if (statusMsg.Length == 0) return;
            using (Font f = UiDraw.Font(scale, 10.5f, false))
            {
                float w = Math.Min(500, g.MeasureString(statusMsg, f).Width / scale + 26);
                RectangleF r = new RectangleF(VW - 14 - w, 158, w, 28);
                UiDraw.FillRound(g, R(r.X, r.Y, r.Width, r.Height), S(8), Theme.G(35));
                UiDraw.DrawRound(g, R(r.X, r.Y, r.Width, r.Height), S(8), Theme.G(95), Math.Max(1f, scale));
                TextInRect(g, statusMsg, f, Theme.Green, r, StringAlignment.Center, StringAlignment.Center, true);
            }
        }

        void PaintEmpty(Graphics g)
        {
            float cx = VW / 2f, cy = 320;
            using (Pen ring = new Pen(Theme.G(48), S(1.5f)))
                g.DrawEllipse(ring, S(cx - 40), S(cy - 98), S(80), S(80));
            using (Pen wave = new Pen(Theme.Cyan, S(2.2f)))
            {
                wave.StartCap = LineCap.Round; wave.EndCap = LineCap.Round;
                PointF[] pts = new PointF[] { new PointF(S(cx - 24), S(cy - 58)), new PointF(S(cx - 10), S(cy - 58)), new PointF(S(cx - 2), S(cy - 78)), new PointF(S(cx + 7), S(cy - 38)), new PointF(S(cx + 16), S(cy - 64)), new PointF(S(cx + 25), S(cy - 58)) };
                g.DrawLines(wave, pts);
            }
            using (Font f = UiDraw.Font(scale, 19f, true))
                TextInRect(g, "还没有性能报告", f, Theme.Text, new RectangleF(0, cy - 6, VW, 32), StringAlignment.Center, StringAlignment.Center, false);
            using (Font f2 = UiDraw.Font(scale, 11.5f, false))
                TextInRect(g, "启动游戏后 PerfHUD 会每秒记录帧率与硬件状态；对局结束、切换游戏或点击「保存并重置统计」后自动生成报告。", f2, Theme.Muted,
                    new RectangleF(120, cy + 34, VW - 240, 44), StringAlignment.Center, StringAlignment.Center, false);
            using (Font f3 = UiDraw.Font(scale, 10.5f, false))
                TextInRect(g, "支持：FPS / 帧时间 / CPU 占用·温度·频率·功耗·电压 / GPU 占用·温度·热点·频率·功耗 / 显存 / 内存 / 游戏内存", f3, Theme.Dim,
                    new RectangleF(80, cy + 82, VW - 160, 30), StringAlignment.Center, StringAlignment.Center, false);
        }

        void PaintTimeline(Graphics g, SessionReport r)
        {
            Card(g, TimelineCardRect());
            int n = r.Samples.Count;
            int a, b; GetSegRange(r, out a, out b);
            RectangleF tr = TimelineTrackRect();
            double t0 = r.Samples[0].T, t1 = r.Samples[n - 1].T;
            if (t1 <= t0) t1 = t0 + 1;
            float xA = TimelineX(r, a), xB = TimelineX(r, b);
            if (xB < xA + 1) xB = Math.Min(tr.Right, xA + 1);
            bool partial = SegmentPartial();
            Text(g, "时间分段", 10.8f, true, Theme.Text, 26, 107);
            string line2 = partial
                ? ("已选 " + ClockOf(r, r.Samples[a].T) + "–" + ClockOf(r, r.Samples[b].T))
                : ("全部 " + FormatElapsed(Math.Max(0, r.Samples[n - 1].T)));
            Text(g, line2, 9.0f, false, partial ? Theme.Cyan : Theme.Sub, 26, 124);
            string line3 = partial
                ? ("时长 " + FormatElapsed(Math.Max(0, r.Samples[b].T - r.Samples[a].T)) + " · 已重算")
                : "拖动两端选时段";
            Text(g, line3, 8.4f, false, Theme.Dim, 26, 138);
            RectangleF trr = R(tr.X, tr.Y, tr.Width, tr.Height);
            UiDraw.FillRound(g, trr, S(7), Theme.G(19));
            UiDraw.DrawRound(g, trr, S(7), Theme.G(51), Math.Max(1f, scale));
            // faint full-session FPS silhouette as context
            if (n >= 2)
            {
                double fmax = 1;
                for (int i = 0; i < n; i++) if (r.Samples[i].Fps > fmax) fmax = r.Samples[i].Fps;
                GraphicsState st = g.Save();
                using (GraphicsPath cp = UiDraw.Round(trr, S(7))) g.SetClip(cp);
                using (Pen pp = new Pen(Color.FromArgb(95, 156, 156, 156), Math.Max(1f, 1.0f * scale)))
                {
                    int step = Math.Max(1, n / 260);
                    PointF last = PointF.Empty; bool has = false;
                    for (int i = 0; i < n; i += step)
                    {
                        float x = tr.X + (float)((r.Samples[i].T - t0) / (t1 - t0)) * tr.Width;
                        float y = tr.Y + tr.Height - 2f - (float)(Math.Max(0, Math.Min(fmax, r.Samples[i].Fps)) / fmax) * (tr.Height - 4f);
                        PointF cur = new PointF(S(x), S(y));
                        if (has) g.DrawLine(pp, last, cur);
                        last = cur; has = true;
                    }
                }
                g.Restore(st);
            }
            // selected window
            RectangleF sel = R(xA, tr.Y, Math.Max(1f, xB - xA), tr.Height);
            UiDraw.FillRound(g, sel, S(7), partial ? Color.FromArgb(105, 167, 167, 167) : Color.FromArgb(50, 167, 167, 167));
            if (partial)
            {
                using (Pen sp = new Pen(Color.FromArgb(170, Theme.Cyan), Math.Max(1f, 1.2f * scale)))
                    g.DrawLine(sp, S(xA), S(tr.Y), S(xA), S(tr.Bottom));
            }
            DrawTimelineHandle(g, xA, tr, dragHandle == 1);
            DrawTimelineHandle(g, xB, tr, dragHandle == 2);
            using (Font tf = UiDraw.Mono(scale, 8.8f, false))
            {
                TextAt(g, ClockOf(r, t0), tf, Theme.Dim, tr.X, tr.Bottom + 5, StringAlignment.Near);
                TextAt(g, ClockOf(r, t1), tf, Theme.Dim, tr.X + tr.Width, tr.Bottom + 5, StringAlignment.Far);
            }
            bool favOn = core.IsReportFavorite(r);
            PaintSmallButton(g, TimelineFavRect(), favOn ? "★ 已收藏" : "★ 收藏", favOn ? Theme.Amber : Theme.Sub);
            PaintSmallButton(g, TimelineSaveRect(), "裁切另存", partial ? Theme.Cyan : Theme.Dim);
            PaintSmallButton(g, TimelineResetRect(), "全部", (segActive || partial) ? Theme.Cyan : Theme.Dim);
        }

        void DrawTimelineHandle(Graphics g, float x, RectangleF tr, bool active)
        {
            float w = 8f, h = 22f;
            float y = tr.Y + tr.Height / 2f - h / 2f;
            RectangleF hx = R(x - w / 2f, y, w, h);
            Color fill = active ? Theme.Amber : Color.FromArgb(225, 248, 248, 248);
            UiDraw.FillRound(g, hx, S(4), fill);
            UiDraw.DrawRound(g, hx, S(4), Theme.G(54), Math.Max(1f, scale));
            using (Pen p = new Pen(Theme.G(21), Math.Max(1f, 1.2f * scale)))
                g.DrawLine(p, S(x), S(y + 5), S(x), S(y + h - 5));
        }

        void PaintLowChip(Graphics g, RectangleF lr, string label, string val, Color col, bool on)
        {
            RectangleF rr = R(lr.X, lr.Y, lr.Width, lr.Height);
            UiDraw.FillRound(g, rr, S(6), on ? Color.FromArgb(30, col.R, col.G, col.B) : Theme.G(20));
            UiDraw.DrawRound(g, rr, S(6), on ? Color.FromArgb(150, col.R, col.G, col.B) : Theme.G(55), Math.Max(1f, scale));
            Color lc = on ? col : Theme.G(94);
            using (Pen lp = new Pen(lc, Math.Max(1.4f, 1.8f * scale)))
            {
                lp.DashStyle = DashStyle.Custom;
                lp.DashPattern = new float[] { 2f, 1.5f };
                float yy = lr.Y + lr.Height / 2f;
                g.DrawLine(lp, S(lr.X + 8), S(yy), S(lr.X + 20), S(yy));
            }
            using (Font f = UiDraw.Font(scale, 9.4f, on))
            using (SolidBrush b = new SolidBrush(on ? col : Theme.Dim))
                g.DrawString(label + " " + val, f, b, S(lr.X + 24), S(lr.Y + 5));
        }

        void PaintLowChips(Graphics g, RectangleF chip1, RectangleF chip2)
        {
            PaintLowChip(g, chip1, "1% Low", Fmt(segLow1, "F1"), ChartYellow, showLow1);
            PaintLowChip(g, chip2, "0.1% Low", Fmt(segLow01, "F1"), ChartPink, showLow01);
        }

        void PaintOverview(Graphics g, SessionReport r)
        {
            // summary cards (reflect selected timeline segment)
            string[] labels = new string[] { "平均帧率  AVG", "最大值  MAX", "最小值  MIN", "1% Low", "0.1% Low" };
            string[] vals = new string[] { Fmt(segAvgFps, "F1"), Fmt(segMaxFps, "F0"), Fmt(segMinFps, "F0"), Fmt(segLow1, "F1"), Fmt(segLow01, "F1") };
            string[] subs = new string[] { "平均帧时间 " + Fmt(segAvgFtMs, "F2") + " ms", "最高瞬时帧率", "最低瞬时帧率", "最慢 1% 帧平均", "最慢 0.1% 帧平均" };
            Color[] cols = new Color[] { ChartBlue, ChartCyan, ChartOrange, ChartYellow, ChartPink };
            for (int i = 0; i < 5; i++)
            {
                float x = 14 + i * 171;
                Card(g, new RectangleF(x, 156, 162, 64));
                Text(g, labels[i], 10f, false, Theme.Muted, x + 14, 164);
                using (Font vf = UiDraw.Mono(scale, 25f, true))
                using (SolidBrush vb = new SolidBrush(cols[i]))
                    g.DrawString(vals[i], vf, vb, S(x + 12), S(179));
                Text(g, subs[i], 8.8f, false, Theme.Dim, x + 14, 201);
            }
            // hardware cards
            float[] cx = new float[] { 14, 228, 442, 656 };
            float cy = 224, cw = 204, ch = 140;
            int sa, sb; GetSegRange(r, out sa, out sb);
            double fpsAvg = segAvgFps;
            double fpsMax = segMaxFps > 0 ? segMaxFps : Math.Max(1, fpsAvg);
            string foot = r.Samples.Count > 0 && sb >= 0 && sb < r.Samples.Count
                ? ("区间末 " + (r.Samples[sb].Fps > 0 ? Fmt(r.Samples[sb].Fps, "F0") + " FPS" : "无帧")) : "";
            PaintRingCardSingle(g, cx[0], cy, cw, ch, 0, "帧率", fpsAvg / Math.Max(1, fpsMax), Fmt(fpsAvg, "F0"), "FPS", "平均 FPS", ChartBlue, foot);

            PaintRingCardDouble(g, cx[1], cy, cw, ch, 1, "处理器", metAvg[ReportMetrics.IndexOf("cpu_load")], metAvg[ReportMetrics.IndexOf("cpu_temp")], "%", "°C", "占用率", "温度", (r.CpuName ?? ""));
            // 仪表卡片恢复柔和彩色，便于区分占用/温度/帧率
            PaintRingCardDouble(g, cx[2], cy, cw, ch, 2, "显卡", metAvg[ReportMetrics.IndexOf("gpu_d3d")], metAvg[ReportMetrics.IndexOf("gpu_temp")], "%", "°C", "D3D 占用", "温度", (r.GpuName ?? ""));

            string ramSub = "";
            double ramUsedGb = metAvg[ReportMetrics.IndexOf("ram_gb")];
            if (PerformanceReportStore.Valid(ramUsedGb) && r.RamTotalMb > 0)
                ramSub = ramUsedGb.ToString("F1", CultureInfo.InvariantCulture) + " / " + (r.RamTotalMb / 1024.0).ToString("F1", CultureInfo.InvariantCulture) + " GB";
            double ramP = metAvg[ReportMetrics.IndexOf("ram_pct")];
            PaintRingCardSingle(g, cx[3], cy, cw, ch, 3, "内存", ramP, Fmt(ramP, "F0"), "%", "占用率", ChartViolet, ramSub);

            // mini chart card
            Card(g, new RectangleF(14, 370, 846, 246));
            MetricDef om = ReportMetrics.All[overviewMetric];
            PaintSelector(g, OverviewSelector(), om.Title, om.Color);
            bool fpsMetric = om.Id == "fps";
            if (fpsMetric) PaintLowChips(g, OverviewChip(0), OverviewChip(1));
            // legend
            using (Font lf = UiDraw.Font(scale, 10f, false))
            {
                string t = "最大值 " + om.Format(metMax[overviewMetric]) + "     平均值 " + om.Format(metAvg[overviewMetric]) + "     最小值 " + om.Format(metMin[overviewMetric]);
                float lx = fpsMetric ? 360 : 160;
                TextInRect(g, t, lf, Theme.Muted, new RectangleF(lx, 379, 836 - lx, 24), StringAlignment.Far, StringAlignment.Center, true);
            }
            PaintMetricChart(g, OverviewPlot(), r, overviewMetric, 0, tab == 0 ? 0 : -1);
            if (hoverIndex >= 0 && hoverIndex < r.Samples.Count && hoverChart == 0)
                PaintOverviewTooltip(g, r, r.Samples[hoverIndex]);
        }

        void PaintGaugeCard(Graphics g, string title, float x, float y, float w, float h, int idx) { }

        void PaintRingCardSingle(Graphics g, float x, float y, float w, float h, int idx, string title, double value, string valText, string unit, string cap, Color color, string foot)
        {
            Card(g, new RectangleF(x, y, w, h));
            using (Font tf = UiDraw.Font(scale, 11.2f, true))
                TextInRect(g, title, tf, Theme.Sub, new RectangleF(x, y + 7, w, 19), StringAlignment.Center, StringAlignment.Center, false);
            float ccx = x + w / 2f, ccy = y + 64, rad = 32;
            double pct = double.IsNaN(value) || value < 0 ? 0 : Math.Max(0, Math.Min(1, value / 100.0));
            if (title == "帧率") pct = Math.Max(0, Math.Min(1, value));
            DrawRing(g, ccx, ccy, rad, pct, color);
            using (Font vf = UiDraw.Mono(scale, 18f, true))
                TextInRect(g, valText, vf, color, new RectangleF(ccx - 42, ccy - 14, 84, 22), StringAlignment.Center, StringAlignment.Center, false);
            using (Font uf = UiDraw.Font(scale, 8.2f, false))
                TextInRect(g, unit, uf, Theme.Muted, new RectangleF(ccx - 34, ccy + 7, 68, 13), StringAlignment.Center, StringAlignment.Center, false);
            using (Font cf = UiDraw.Font(scale, 9.4f, false))
                TextInRect(g, cap, cf, Theme.Muted, new RectangleF(x, y + 100, w, 15), StringAlignment.Center, StringAlignment.Center, false);
            if (!string.IsNullOrEmpty(foot))
            {
                using (Font ff = UiDraw.Font(scale, 8.6f, false))
                    TextInRect(g, foot, ff, Theme.Dim, new RectangleF(x + 8, y + 116, w - 16, 16), StringAlignment.Center, StringAlignment.Center, true);
            }
        }

        void PaintRingCardDouble(Graphics g, float x, float y, float w, float h, int idx, string title, double v1, double v2, string u1, string u2, string cap1, string cap2, string foot)
        {
            Card(g, new RectangleF(x, y, w, h));
            using (Font tf = UiDraw.Font(scale, 11.2f, true))
                TextInRect(g, title, tf, Theme.Sub, new RectangleF(x, y + 7, w, 19), StringAlignment.Center, StringAlignment.Center, false);
            float c1 = x + 54, c2 = x + w - 54, cy = y + 62, rad = 25;
            Color col1 = idx == 1 ? Color.FromArgb(245, 158, 11) : Color.FromArgb(52, 211, 153);
            Color col2 = Color.FromArgb(248, 113, 113);
            DrawRing(g, c1, cy, rad, v1 < 0 ? 0 : Math.Max(0, Math.Min(1, v1 / 100.0)), col1);
            DrawRing(g, c2, cy, rad, v2 < 0 ? 0 : Math.Max(0, Math.Min(1, v2 / 100.0)), col2);
            using (Font vf = UiDraw.Mono(scale, 14f, true))
            {
                TextInRect(g, Fmt(v1, "F0"), vf, col1, new RectangleF(c1 - 34, cy - 10, 68, 19), StringAlignment.Center, StringAlignment.Center, false);
                TextInRect(g, Fmt(v2, "F0"), vf, col2, new RectangleF(c2 - 34, cy - 10, 68, 19), StringAlignment.Center, StringAlignment.Center, false);
            }
            using (Font uf = UiDraw.Font(scale, 7.8f, false))
            {
                TextInRect(g, u1, uf, Theme.Muted, new RectangleF(c1 - 20, cy + 7, 40, 12), StringAlignment.Center, StringAlignment.Center, false);
                TextInRect(g, u2, uf, Theme.Muted, new RectangleF(c2 - 20, cy + 7, 40, 12), StringAlignment.Center, StringAlignment.Center, false);
            }
            using (Font cf = UiDraw.Font(scale, 9.2f, false))
            {
                TextInRect(g, cap1, cf, Theme.Muted, new RectangleF(c1 - 46, y + 95, 92, 14), StringAlignment.Center, StringAlignment.Center, false);
                TextInRect(g, cap2, cf, Theme.Muted, new RectangleF(c2 - 46, y + 95, 92, 14), StringAlignment.Center, StringAlignment.Center, false);
            }
            string extra = foot;
            using (Font ff = UiDraw.Font(scale, 8.6f, false))
                TextInRect(g, extra, ff, Theme.Dim, new RectangleF(x + 8, y + 114, w - 16, 16), StringAlignment.Center, StringAlignment.Center, true);
        }

        void DrawRing(Graphics g, float cx, float cy, float radius, double pct, Color color)
        {
            int wpx = (int)Math.Max(2, Math.Round(S(titleRingWidth())));
            float x = S(cx - radius), y = S(cy - radius), d = S(radius * 2);
            using (Pen track = new Pen(Theme.G(47), wpx))
                g.DrawEllipse(track, x, y, d, d);
            if (pct <= 0.001) return;
            using (Pen glow = new Pen(Color.FromArgb(50, color), wpx + (int)S(4)))
                g.DrawArc(glow, x, y, d, d, -90f, (float)(359.5 * pct));
            using (Pen pen = new Pen(color, wpx))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                g.DrawArc(pen, x, y, d, d, -90f, (float)(359.5 * pct));
            }
        }
        float titleRingWidth() { return 5.5f; }

        void PaintSelector(Graphics g, RectangleF lr, string text, Color accent)
        {
            RectangleF r = R(lr.X, lr.Y, lr.Width, lr.Height);
            UiDraw.FillRound(g, r, S(6), Theme.G(18));
            UiDraw.DrawRound(g, r, S(6), Theme.G(60), Math.Max(1f, scale));
            using (SolidBrush sb = new SolidBrush(accent))
                g.FillRectangle(sb, S(lr.X + 8), S(lr.Y + 7), S(3), S(lr.Height - 14));
            using (Font f = UiDraw.Font(scale, 11f, false))
                TextInRect(g, text, f, Theme.Text, new RectangleF(lr.X + 16, lr.Y, lr.Width - 34, lr.Height), StringAlignment.Near, StringAlignment.Center, true);
            using (Font af = UiDraw.Font(scale, 9f, false))
                TextInRect(g, "▼", af, accent, new RectangleF(lr.Right - 22, lr.Y, 16, lr.Height), StringAlignment.Center, StringAlignment.Center, false);
        }

        void PaintCharts(Graphics g, SessionReport r)
        {
            for (int i = 0; i < 3; i++)
            {
                RectangleF c = ChartCard(i);
                Card(g, c);
                MetricDef m = ReportMetrics.All[chartMetrics[i]];
                PaintSelector(g, ChartSelector(i), m.Title, m.Color);
                bool isFps = m.Id == "fps";
                if (isFps) PaintLowChips(g, ChartChip(i, 0), ChartChip(i, 1));
                using (Font lf = UiDraw.Font(scale, 10f, false))
                {
                    string leg = "最大值 " + m.Format(metMax[chartMetrics[i]]) + "     平均值 " + m.Format(metAvg[chartMetrics[i]]) + "     最小值 " + m.Format(metMin[chartMetrics[i]]);
                    float lx = isFps ? c.X + 390 : 180;
                    TextInRect(g, leg, lf, Theme.Muted, new RectangleF(lx, c.Y + 9, c.Right - 14 - lx, 26), StringAlignment.Far, StringAlignment.Center, true);
                }
                PaintMetricChart(g, ChartPlot(i), r, chartMetrics[i], i, tab == 1 ? i : -1);
            }
            if (hoverIndex >= 0 && hoverIndex < r.Samples.Count && hoverChart >= 0 && hoverChart < 3)
                PaintChartTooltip(g, r, hoverChart, r.Samples[hoverIndex], hoverIndex);
        }

        void PickYRange(MetricDef m, double mn, double mx, out double ymin, out double ymax)
        {
            if (!PerformanceReportStore.Valid(mx) || !PerformanceReportStore.Valid(mn)) { ymin = 0; ymax = 100; return; }
            string id = m.Id;
            if (m.Unit == "%")
            {
                double range0 = mx - mn;
                double pad = Math.Max(2.0, range0 * 0.12);
                ymin = Math.Max(0, Math.Floor((mn - pad) / 5.0) * 5.0);
                ymax = Math.Min(100, Math.Ceiling((mx + pad) / 5.0) * 5.0);
                if (ymax - ymin < 10) { ymin = Math.Max(0, ymin - 5); ymax = Math.Min(100, ymax + 5); }
                if (ymax <= ymin) { ymin = 0; ymax = 100; }
                return;
            }
            if (m.FixedMax > 0) { ymin = 0; ymax = m.FixedMax; return; }
            bool temp = id == "cpu_temp" || id == "gpu_temp" || id == "gpu_hot" || id == "vram_temp" || id == "ram_temp";
            bool small = id == "cpu_voltage" || id == "ram_gb" || id == "vram_gb" || id == "proc_mem";
            bool clock = id == "cpu_clock" || id == "cpu_ccd0" || id == "cpu_ccd1" || id == "cpu_pcore" || id == "cpu_ecore" || id == "cpu_lpe" || id == "gpu_clock" || id == "gpu_mem_clock";
            double range = mx - mn;
            if (temp)
            {
                ymin = Math.Max(0, Math.Floor((mn - 8) / 10.0) * 10);
                ymax = Math.Ceiling((mx + 5) / 10.0) * 10;
                if (ymax <= ymin) ymax = ymin + 10;
            }
            else if (small)
            {
                ymin = Math.Max(0, mn - range * 0.35 - 0.05);
                ymax = mx + range * 0.15 + 0.05;
                if (ymax - ymin < 0.1) { ymin = Math.Max(0, mn - 0.3); ymax = mx + 0.3; }
            }
            else if (clock)
            {
                ymin = Math.Max(0, Math.Floor((mn - range * 0.25) / 100.0) * 100);
                ymax = Math.Ceiling((mx + range * 0.1) / 100.0) * 100;
                if (ymax <= ymin) ymax = ymin + 100;
            }
            else
            {
                ymin = 0;
                double padded = mx * 1.1;
                if (padded <= 0) ymax = 10;
                else
                {
                    double e = Math.Pow(10, Math.Floor(Math.Log10(padded)));
                    double n = padded / e;
                    double mult = n <= 1 ? 1 : (n <= 2 ? 2 : (n <= 5 ? 5 : 10));
                    ymax = mult * e;
                }
            }
        }

        static double NiceCeil(double v)
        {
            if (v <= 0) return 100;
            double e = Math.Pow(10, Math.Floor(Math.Log10(v)));
            double n = v / e;
            double m = n <= 1 ? 1 : (n <= 2 ? 2 : (n <= 5 ? 5 : 10));
            return m * e;
        }

        void PaintMetricChart(Graphics g, RectangleF plotL, SessionReport r, int metricIdx, int chartIndex, int activeHoverChart)
        {
            MetricDef m = ReportMetrics.All[metricIdx];
            RectangleF pr = R(plotL.X, plotL.Y, plotL.Width, plotL.Height);
            // grid
            using (Pen grid = new Pen(Theme.G(62), Math.Max(1f, scale)))
            {
                grid.DashStyle = DashStyle.Solid;
                for (int i = 0; i <= 4; i++)
                {
                    float yy = pr.Top + pr.Height * i / 4f;
                    g.DrawLine(grid, pr.Left, yy, pr.Right, yy);
                }
                using (Pen vg = new Pen(Theme.G(34), Math.Max(1f, scale)))
                    for (int i = 0; i <= 10; i++)
                    {
                        float xx = pr.Left + pr.Width * i / 10f;
                        g.DrawLine(vg, xx, pr.Top, xx, pr.Bottom);
                    }
            }
            List<ReportSample> smp = r.Samples;
            if (smp == null || smp.Count == 0) return;
            double mn = metMin[metricIdx], mx = metMax[metricIdx], av = metAvg[metricIdx];
            if (!PerformanceReportStore.Valid(mn) || !PerformanceReportStore.Valid(mx))
            {
                using (Font f = UiDraw.Font(scale, 11f, false))
                    TextInRect(g, "暂无该指标数据", f, Theme.Dim, plotL, StringAlignment.Center, StringAlignment.Center, false);
                return;
            }
            double ymin, ymax;
            PickYRange(m, mn, mx, out ymin, out ymax);
            int segA0, segB0; GetSegRange(r, out segA0, out segB0);
            double t0 = smp[segA0].T, t1 = smp[segB0].T;
            if (t1 <= t0) t1 = t0 + 1;
            // downsampled points (bucket average) over the active segment only
            bool lowMetric = IsLowMetric(m.Id);
            // v2.74: FPS / 1% Low / 0.1% Low 共用同一采样与同一降采样上限，避免 FPS 曲线被额外桶平均而显得更平滑
            int maxPts = 800;
            int segCount = segB0 - segA0 + 1;
            List<PointF> pts = new List<PointF>();
            List<double> tpts = new List<double>();
            if (segCount <= maxPts)
            {
                for (int i = segA0; i <= segB0; i++)
                {
                    double v = MetricValueAt(metricIdx, r, i);
                    if (!PerformanceReportStore.Valid(v)) continue;
                    pts.Add(new PointF(pr.Left + (float)((smp[i].T - t0) / (t1 - t0)) * pr.Width, pr.Bottom - (float)((Math.Max(ymin, Math.Min(ymax, v)) - ymin) / (ymax - ymin)) * pr.Height));
                    tpts.Add(smp[i].T);
                }
            }
            else
            {
                int step = (int)Math.Ceiling(segCount / (double)maxPts);
                for (int i = segA0; i <= segB0; i += step)
                {
                    int end = Math.Min(segB0 + 1, i + step);
                    double sum = 0, ts = 0; int n = 0;
                    for (int k = i; k < end; k++)
                    {
                        double v = MetricValueAt(metricIdx, r, k);
                        if (!PerformanceReportStore.Valid(v)) continue;
                        sum += v; ts += smp[k].T; n++;
                    }
                    if (n == 0) continue;
                    double vv = sum / n, tt = ts / n;
                    pts.Add(new PointF(pr.Left + (float)((tt - t0) / (t1 - t0)) * pr.Width, pr.Bottom - (float)((Math.Max(ymin, Math.Min(ymax, vv)) - ymin) / (ymax - ymin)) * pr.Height));
                    tpts.Add(tt);
                }
            }
            if (pts.Count == 0) return;
            // v2.36: 彩色曲线 + 面积渐变；FPS 曲线额外标出掉帧点
            Color lineColor = m.Id == "fps" ? ChartBlue : (m.Id == "fps_low1" ? ChartYellow : (m.Id == "fps_low01" ? ChartPink : m.Color));
            GraphicsState state = g.Save();
            g.SetClip(pr);
            if (pts.Count >= 2)
            {
                using (GraphicsPath fillPath = new GraphicsPath())
                {
                    fillPath.AddLines(pts.ToArray());
                    fillPath.AddLine(pts[pts.Count - 1], new PointF(pts[pts.Count - 1].X, pr.Bottom));
                    fillPath.AddLine(new PointF(pts[pts.Count - 1].X, pr.Bottom), new PointF(pts[0].X, pr.Bottom));
                    fillPath.CloseFigure();
                    int topAlpha = m.Id == "fps" ? 115 : 70;
                    using (LinearGradientBrush grad = new LinearGradientBrush(new RectangleF(pr.Left - 1, pr.Top - 1, pr.Width + 2, pr.Height + 2), Color.FromArgb(topAlpha, lineColor), Color.FromArgb(6, lineColor), 90f))
                        g.FillPath(grad, fillPath);
                }
                using (Pen pen = new Pen(lineColor, S(m.Id == "fps" ? 2.2f : 2.0f)))
                {
                    pen.LineJoin = LineJoin.Round; pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    g.DrawLines(pen, pts.ToArray());
                }
                if (m.Id == "fps")
                {
                    // 掉帧点：低于 1% Low 的采样画红点，最低点画橙点，最高点画青点 —— 一掉帧就能看出来
                    double dropThr = segLow1 > 0 ? segLow1 * 0.99 : -1;
                    int stepDrop = Math.Max(1, segCount / 900);
                    int minI = -1, maxI = -1; double minV = double.MaxValue, maxV = double.MinValue;
                    for (int i = segA0; i <= segB0; i++)
                    {
                        double f = smp[i].Fps;
                        if (!PerformanceReportStore.Valid(f) || f <= 0) continue;
                        if (f < minV) { minV = f; minI = i; }
                        if (f > maxV) { maxV = f; maxI = i; }
                    }
                    if (dropThr > 0)
                    {
                        using (SolidBrush rb = new SolidBrush(Color.FromArgb(220, ChartRed)))
                        using (Pen rp = new Pen(Theme.G(20), Math.Max(1f, scale)))
                        {
                            for (int i = segA0; i <= segB0; i += stepDrop)
                            {
                                double f = smp[i].Fps;
                                if (!PerformanceReportStore.Valid(f) || f <= 0 || f >= dropThr) continue;
                                float px = pr.Left + (float)((smp[i].T - t0) / (t1 - t0)) * pr.Width;
                                float py = pr.Bottom - (float)((Math.Max(ymin, Math.Min(ymax, f)) - ymin) / (ymax - ymin)) * pr.Height;
                                g.FillEllipse(rb, px - S(2.8f), py - S(2.8f), S(5.6f), S(5.6f));
                                g.DrawEllipse(rp, px - S(2.8f), py - S(2.8f), S(5.6f), S(5.6f));
                            }
                        }
                    }
                    DrawChartDot(g, pr, smp, minI, segA0, segB0, t0, t1, ymin, ymax, ChartOrange, 3.6f);
                    DrawChartDot(g, pr, smp, maxI, segA0, segB0, t0, t1, ymin, ymax, ChartCyan, 3.6f);
                }
            }
            g.Restore(state);
            // max / avg / min dashed lines + right labels（彩色，便于区分）
            bool fpsLike = m.Id == "fps" || lowMetric;
            Color maxCol = fpsLike ? ChartCyan : Color.FromArgb(210, m.Color);
            Color avgCol = fpsLike ? ChartGreen : Color.FromArgb(255, m.Color);
            Color minCol = fpsLike ? ChartOrange : Color.FromArgb(255, m.Color);
            PaintHLine(g, pr, ymax, ymin, mx, mx, maxCol, m, plotL);
            PaintHLine(g, pr, ymax, ymin, av, av, avgCol, m, plotL);
            PaintHLine(g, pr, ymax, ymin, mn, mn, minCol, m, plotL);
            // 1% Low / 0.1% Low 彩色实线滚动曲线叠加在 FPS 图上
            if (m.Id == "fps")
            {
                if (showLow1) PaintRollingLowCurve(g, pr, smp, segA0, segB0, t0, t1, ymin, ymax, 0.01, ChartYellow);
                if (showLow01) PaintRollingLowCurve(g, pr, smp, segA0, segB0, t0, t1, ymin, ymax, 0.001, ChartPink);
            }
            // time labels
            using (Font tf = UiDraw.Mono(scale, 9.2f, false))
            {
                TextAt(g, ClockOf(r, t0), tf, Theme.Dim, plotL.X, plotL.Bottom + 4, StringAlignment.Near);
                TextAt(g, ClockOf(r, t1), tf, Theme.Dim, plotL.Right, plotL.Bottom + 4, StringAlignment.Far);
            }
            // hover line & dot
            if (chartIndex >= 0 && activeHoverChart == chartIndex && hoverIndex >= 0 && hoverIndex < smp.Count)
            {
                ReportSample hs = smp[hoverIndex];
                float hx = pr.Left + (float)((hs.T - t0) / (t1 - t0)) * pr.Width;
                using (Pen hp = new Pen(Color.FromArgb(150, 233, 233, 233), Math.Max(1f, scale)))
                {
                    hp.DashStyle = DashStyle.Dash;
                    g.DrawLine(hp, hx, pr.Top, hx, pr.Bottom);
                }
                double hv = MetricValueAt(metricIdx, r, hoverIndex);
                if (PerformanceReportStore.Valid(hv))
                {
                    float hy = pr.Bottom - (float)((Math.Max(ymin, Math.Min(ymax, hv)) - ymin) / (ymax - ymin)) * pr.Height;
                    using (SolidBrush b = new SolidBrush(lineColor)) g.FillEllipse(b, hx - S(4), hy - S(4), S(8), S(8));
                    using (Pen p = new Pen(Theme.G(19), S(2f))) g.DrawEllipse(p, hx - S(4), hy - S(4), S(8), S(8));
                }
            }
        }

        void DrawChartDot(Graphics g, RectangleF pr, List<ReportSample> smp, int idx, int a, int b, double t0, double t1, double ymin, double ymax, Color col, float radius)
        {
            if (idx < a || idx > b || idx < 0 || idx >= smp.Count) return;
            double v = smp[idx].Fps;
            if (!PerformanceReportStore.Valid(v) || v <= 0) return;
            float px = pr.Left + (float)((smp[idx].T - t0) / (t1 - t0)) * pr.Width;
            float py = pr.Bottom - (float)((Math.Max(ymin, Math.Min(ymax, v)) - ymin) / (ymax - ymin)) * pr.Height;
            float rr = S(radius);
            using (SolidBrush br = new SolidBrush(col)) g.FillEllipse(br, px - rr, py - rr, rr * 2, rr * 2);
            using (Pen p = new Pen(Theme.G(15), Math.Max(1.2f, scale * 1.4f))) g.DrawEllipse(p, px - rr, py - rr, rr * 2, rr * 2);
        }

        void PaintRollingLowCurve(Graphics g, RectangleF pr, List<ReportSample> smp, int a, int b, double t0, double t1, double ymin, double ymax, double pct, Color color)
        {
            if (smp == null || b <= a || t1 <= t0) return;
            int segCount = b - a + 1;
            int maxPts = 800; // v2.74: same point budget + bucket average as the FPS curve
            bool isLow1 = pct <= 0.0100001;
            List<PointF> pts = new List<PointF>();
            if (segCount <= maxPts)
            {
                for (int i = a; i <= b; i++)
                {
                    double low = SmoothLowAt(smp, a, b, i, isLow1);
                    if (!PerformanceReportStore.Valid(low) || low <= 0) continue;
                    pts.Add(new PointF(pr.Left + (float)((smp[i].T - t0) / (t1 - t0)) * pr.Width, pr.Bottom - (float)((Math.Max(ymin, Math.Min(ymax, low)) - ymin) / (ymax - ymin)) * pr.Height));
                }
            }
            else
            {
                int step = (int)Math.Ceiling(segCount / (double)maxPts);
                for (int i = a; i <= b; i += step)
                {
                    int end = Math.Min(b + 1, i + step);
                    double sum = 0, ts = 0; int n = 0;
                    for (int k = i; k < end; k++)
                    {
                        double low = SmoothLowAt(smp, a, b, k, isLow1);
                        if (!PerformanceReportStore.Valid(low) || low <= 0) continue;
                        sum += low; ts += smp[k].T; n++;
                    }
                    if (n == 0) continue;
                    double vv = sum / n, tt = ts / n;
                    pts.Add(new PointF(pr.Left + (float)((tt - t0) / (t1 - t0)) * pr.Width, pr.Bottom - (float)((Math.Max(ymin, Math.Min(ymax, vv)) - ymin) / (ymax - ymin)) * pr.Height));
                }
            }
            if (pts.Count < 2) return;
            GraphicsState st = g.Save();
            g.SetClip(pr);
            using (Pen pen = new Pen(color, S(1.9f)))
            {
                pen.LineJoin = LineJoin.Round; pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                pen.DashStyle = DashStyle.Solid;
                g.DrawLines(pen, pts.ToArray());
            }
            g.Restore(st);
        }

        void PaintOverlayHLine(Graphics g, RectangleF pr, double ymax, double ymin, double val, Color c, float[] dash)
        {
            if (!PerformanceReportStore.Valid(val)) return;
            float yy = pr.Bottom - (float)((Math.Max(ymin, Math.Min(ymax, val)) - ymin) / (ymax - ymin)) * pr.Height;
            using (Pen p = new Pen(c, Math.Max(1.2f, 1.5f * scale)))
            {
                p.DashStyle = DashStyle.Custom;
                p.DashPattern = dash;
                g.DrawLine(p, pr.Left, yy, pr.Right, yy);
            }
        }

        void PaintHLine(Graphics g, RectangleF pr, double ymax, double ymin, double val, double rawVal, Color c, MetricDef m, RectangleF plotL)
        {
            if (!PerformanceReportStore.Valid(val)) return;
            float yy = pr.Bottom - (float)((Math.Max(ymin, Math.Min(ymax, val)) - ymin) / (ymax - ymin)) * pr.Height;
            using (Pen p = new Pen(c, Math.Max(1f, scale)))
            {
                p.DashStyle = DashStyle.Dash;
                p.DashPattern = new float[] { 4f, 3f };
                g.DrawLine(p, pr.Left, yy, pr.Right, yy);
            }
            using (Font f = UiDraw.Mono(scale, 9.6f, false))
                TextAt(g, m.Format(rawVal), f, c, plotL.Right + 8, (yy - pr.Top) / scale + plotL.Y - 6, StringAlignment.Near);
        }

        void PaintChartTooltip(Graphics g, SessionReport r, int chart, ReportSample s, int sampleIdx)
        {
            MetricDef m = ReportMetrics.All[chartMetrics[chart]];
            double v = MetricValueAt(chartMetrics[chart], r, sampleIdx);
            string title = m.Title + "   " + m.Format(v);
            string sub = "采样点 " + ClockOf(r, s.T) + "  (" + FormatElapsed(s.T) + ")";
            using (Font tf = UiDraw.Font(scale, 11f, true))
            using (Font sf = UiDraw.Font(scale, 9.5f, false))
            {
                float w = Math.Max(g.MeasureString(title, tf).Width, g.MeasureString(sub, sf).Width) / scale + 24;
                float boxW = Math.Min(280, w), boxH = 46;
                float bx = hoverMX + 14;
                if (bx + boxW > VW - 12) bx = hoverMX - boxW - 14;
                bx = Math.Max(12, bx);
                float by = Math.Max(102, Math.Min(VH - boxH - 10, hoverMY - 20));
                RectangleF br = R(bx, by, boxW, boxH);
                UiDraw.FillRound(g, br, S(8), Color.FromArgb(238, 21, 21, 21));
                UiDraw.DrawRound(g, br, S(8), Theme.G(79), Math.Max(1f, scale));
                TextInRect(g, title, tf, Theme.Text, new RectangleF(bx + 12, by + 5, boxW - 24, 19), StringAlignment.Near, StringAlignment.Center, true);
                TextInRect(g, sub, sf, Theme.Muted, new RectangleF(bx + 12, by + 24, boxW - 24, 16), StringAlignment.Near, StringAlignment.Center, true);
            }
        }

        void PaintOverviewTooltip(Graphics g, SessionReport r, ReportSample s)
        {
            float boxW = 374, boxH = 208;
            float bx = hoverMX + 18;
            if (bx + boxW > VW - 14) bx = hoverMX - boxW - 18;
            bx = Math.Max(14, Math.Min(VW - boxW - 14, bx));
            float by = Math.Max(102, Math.Min(VH - boxH - 12, hoverMY - 40));
            RectangleF br = R(bx, by, boxW, boxH);
            UiDraw.FillRound(g, br, S(9), Color.FromArgb(244, 19, 19, 19));
            UiDraw.DrawRound(g, br, S(9), Theme.G(87), Math.Max(1f, scale));
            using (Font hf = UiDraw.Font(scale, 10.4f, true))
                TextInRect(g, "时间 " + ClockOf(r, s.T) + "  ·  " + FormatElapsed(s.T), hf, Theme.Text, new RectangleF(bx + 12, by + 7, boxW - 24, 20), StringAlignment.Near, StringAlignment.Center, false);

            string[][] left = new string[][] {
                new string[] { "FPS", Fmt(s.Fps, "F0") },
                new string[] { "处理器占用", Fmt(s.CpuLoad, "F0") + "%" },
                new string[] { "处理器温度", Fmt(s.CpuTemp, "F0") + "°C" },
                new string[] { "处理器频率", Fmt(s.CpuClock, "F0") + "MHz" },
                new string[] { "处理器功耗", Fmt(s.CpuPower, "F0") + "W" },
                new string[] { "CPU 电压", Fmt(s.CpuVoltage, "F3") + "V" },
                new string[] { "显卡占用 D3D", Fmt(s.GpuD3DLoad >= 0 ? s.GpuD3DLoad : s.GpuLoad, "F0") + "%" },
                new string[] { "显卡占用 Total", Fmt(s.GpuLoad, "F0") + "%" },
                new string[] { "显卡温度", Fmt(s.GpuTemp, "F0") + "°C" }
            };
            string[][] right = new string[][] {
                new string[] { "显卡热点", Fmt(s.GpuHot, "F0") + "°C" },
                new string[] { "显卡频率", Fmt(s.GpuClock, "F0") + "MHz" },
                new string[] { "显卡功耗", Fmt(s.GpuPower, "F0") + "W" },
                new string[] { "显存占用", Fmt(s.VramPct, "F0") + "%" },
                new string[] { "显存温度", Fmt(s.GpuMemTemp, "F0") + "°C" },
                new string[] { "显存频率", Fmt(s.GpuMemClock, "F0") + "MHz" },
                new string[] { "内存占用", Fmt(s.RamPct, "F0") + "%" },
                new string[] { "内存温度", Fmt(s.RamTemp, "F0") + "°C" },
                new string[] { "游戏内存", Fmt(s.ProcMemMb >= 0 ? s.ProcMemMb / 1024.0 : -1, "F2") + "GB" }
            };
            using (Font f = UiDraw.Font(scale, 9.7f, false))
            {
                for (int i = 0; i < 9; i++)
                {
                    float y = by + 32 + i * 18.6f;
                    Text(g, left[i][0], 9.7f, false, Theme.Muted, bx + 14, y);
                    Text(g, left[i][1], 9.7f, true, Theme.Text, bx + 104, y);
                    Text(g, right[i][0], 9.7f, false, Theme.Muted, bx + 194, y);
                    Text(g, right[i][1], 9.7f, true, Theme.Text, bx + 286, y);
                }
            }
        }

        static string FormatElapsed(double t)
        {
            int s = (int)Math.Max(0, Math.Round(t));
            int m = s / 60; s = s % 60;
            return (m < 10 ? "0" : "") + m + ":" + (s < 10 ? "0" : "") + s;
        }

        void PaintDetails(Graphics g, SessionReport r)
        {
            int sa, sb; GetSegRange(r, out sa, out sb);
            bool partial = SegmentPartial();
            // CPU card — v2.29: split frequency into CCD0 / CCD1 when available, hide CCD1 if none
            RectangleF cpuCard = new RectangleF(14, 156, 417, 250);
            Card(g, cpuCard);
            PaintDetailHeader(g, cpuCard, "处理器", r.CpuName, r.CpuCores + " 核 / " + r.CpuThreads + " 线程", Theme.Amber);
            List<string> cIds = new List<string>(); List<string> cUnits = new List<string>(); List<string> cLabels = new List<string>();
            cIds.Add("cpu_load"); cUnits.Add("%"); cLabels.Add("占用率");
            cIds.Add("cpu_temp"); cUnits.Add("°C"); cLabels.Add("温度");
            int iCcd0 = ReportMetrics.IndexOf("cpu_ccd0"), iCcd1 = ReportMetrics.IndexOf("cpu_ccd1");
            int iP = ReportMetrics.IndexOf("cpu_pcore"), iE = ReportMetrics.IndexOf("cpu_ecore"), iL = ReportMetrics.IndexOf("cpu_lpe");
            if (PerformanceReportStore.Valid(metAvg[iCcd1]))
            {
                // AMD 双 CCD 才拆分；单 CCD 不做拆分
                cIds.Add("cpu_ccd0"); cUnits.Add("MHz"); cLabels.Add("CCD0 频率");
                cIds.Add("cpu_ccd1"); cUnits.Add("MHz"); cLabels.Add("CCD1 频率");
            }
            else if (PerformanceReportStore.Valid(metAvg[iP]))
            {
                // Intel 大小核 / LPE 能效核
                cIds.Add("cpu_pcore"); cUnits.Add("MHz"); cLabels.Add("大核心频率");
                if (PerformanceReportStore.Valid(metAvg[iE])) { cIds.Add("cpu_ecore"); cUnits.Add("MHz"); cLabels.Add("小核心频率"); }
                if (PerformanceReportStore.Valid(metAvg[iL])) { cIds.Add("cpu_lpe"); cUnits.Add("MHz"); cLabels.Add("LPE 能效核"); }
            }
            else { cIds.Add("cpu_clock"); cUnits.Add("MHz"); cLabels.Add("频率"); }
            cIds.Add("cpu_power"); cUnits.Add("W"); cLabels.Add("功耗");
            cIds.Add("cpu_voltage"); cUnits.Add("V"); cLabels.Add("电压");
            cIds.Add("cpu_fan"); cUnits.Add("RPM"); cLabels.Add("风扇");
            PaintDetailTiles(g, cpuCard, cIds.ToArray(), cUnits.ToArray(), cLabels.ToArray(), 9);
            PaintStaticTile(g, cpuCard, cIds.Count, "核心 / 线程", r.CpuCores + " / " + r.CpuThreads, "物理核心 / 逻辑线程", Theme.Amber);

            // GPU card — v2.29: hide 热点温度 if no data, 显存占用 shows GB as well
            RectangleF gpuCard = new RectangleF(443, 156, 417, 250);
            Card(g, gpuCard);
            string gpuSub = r.VramTotalMb > 0 ? ("显存 " + (r.VramTotalMb / 1024.0).ToString("F0", CultureInfo.InvariantCulture) + " GB") : "";
            PaintDetailHeader(g, gpuCard, "显卡", r.GpuName, gpuSub, Theme.Green);
            List<string> gIds = new List<string>(); List<string> gUnits = new List<string>(); List<string> gLabels = new List<string>();
            gIds.Add("gpu_d3d"); gUnits.Add("%"); gLabels.Add("D3D 占用");
            gIds.Add("gpu_total"); gUnits.Add("%"); gLabels.Add("Total 占用");
            gIds.Add("gpu_temp"); gUnits.Add("°C"); gLabels.Add("显卡温度");
            int iHot = ReportMetrics.IndexOf("gpu_hot"), iFan = ReportMetrics.IndexOf("gpu_fan"), iPct = ReportMetrics.IndexOf("vram_pct");
            bool hasHot = PerformanceReportStore.Valid(metAvg[iHot]);
            if (hasHot) { gIds.Add("gpu_hot"); gUnits.Add("°C"); gLabels.Add("热点温度"); }
            gIds.Add("gpu_clock"); gUnits.Add("MHz"); gLabels.Add("显卡频率");
            gIds.Add("gpu_power"); gUnits.Add("W"); gLabels.Add("显卡功耗");
            if (!hasHot && PerformanceReportStore.Valid(metAvg[iFan])) { gIds.Add("gpu_fan"); gUnits.Add("RPM"); gLabels.Add("显卡风扇"); }
            if (PerformanceReportStore.Valid(metAvg[iPct])) { gIds.Add("vram_pct"); gUnits.Add("GB"); gLabels.Add("显存占用"); }
            gIds.Add("vram_temp"); gUnits.Add("°C"); gLabels.Add("显存温度");
            gIds.Add("gpu_mem_clock"); gUnits.Add("MHz"); gLabels.Add("显存频率");
            PaintDetailTiles(g, gpuCard, gIds.ToArray(), gUnits.ToArray(), gLabels.ToArray(), 9);

            // bottom card
            RectangleF bot = new RectangleF(14, 412, 846, 204);
            Card(g, bot);
            Text(g, "内存与对局概况", 13.5f, true, Theme.Text, 28, 420);
            if (partial) Text(g, "分段统计", 9.2f, true, Theme.Cyan, 164, 426);
            using (Pen div = new Pen(Theme.G(42), Math.Max(1f, scale)))
                g.DrawLine(div, S(432), S(440), S(432), S(602));

            // left memory tiles 2x2 (60px tall each? 70)
            PaintMetricTileAt(g, 28, 444, 190, 70, "ram_pct", "%", "内存占用");
            // memory GB tile derived
            PaintDerivedTile(g, 228, 444, 190, 70, "ram_gb", "GB", "内存占用量");
            PaintMetricTileAt(g, 28, 522, 190, 70, "ram_temp", "°C", "内存温度");
            PaintMetricTileAt(g, 228, 522, 190, 70, "proc_mem", "GB", "游戏进程内存");

            // right session summary
            float rx = 452, ry = 432;
            if (partial)
            {
                Text(g, "估算帧数  ≈ " + segFrames.ToString("N0", CultureInfo.InvariantCulture), 10.4f, false, Theme.Sub, rx, ry);
                Text(g, "平均帧率  " + Fmt(segAvgFps, "F1") + " FPS    平均帧时间  " + Fmt(segAvgFtMs, "F2") + " ms", 10.4f, false, Theme.Sub, rx, ry + 25);
                Text(g, "帧率范围  " + Fmt(segMinFps, "F0") + " – " + Fmt(segMaxFps, "F0") + " FPS", 10.4f, false, Theme.Sub, rx, ry + 50);
                Text(g, "≥33.3 ms 采样  " + segOver33 + " 秒     ≥50 ms 采样  " + segOver50 + " 秒", 10.4f, false, Theme.Sub, rx, ry + 75);
                Text(g, "分辨率  " + (r.ResolutionX > 0 ? (r.ResolutionX + " × " + r.ResolutionY) : "未记录") + "    分段时长  " + FormatElapsed(Math.Max(0, r.Samples[sb].T - r.Samples[sa].T)), 10.4f, false, Theme.Sub, rx, ry + 100);
                Text(g, "分段采样点  " + (sb - sa + 1) + " / " + r.Samples.Count + " 个（每秒 1 次）  ·  Low 帧按分段样本重算", 9.6f, false, Theme.Dim, rx, ry + 127);
            }
            else
            {
                Text(g, "总帧数  " + r.Frames.ToString("N0", CultureInfo.InvariantCulture), 10.8f, false, Theme.Sub, rx, ry);
                Text(g, "平均帧率  " + Fmt(segAvgFps, "F1") + " FPS    平均帧时间  " + Fmt(segAvgFtMs, "F2") + " ms", 10.8f, false, Theme.Sub, rx, ry + 25);
                Text(g, "帧率范围  " + Fmt(segMinFps, "F0") + " – " + Fmt(segMaxFps, "F0") + " FPS", 10.8f, false, Theme.Sub, rx, ry + 50);
                Text(g, "≥33.3 ms 卡顿帧  " + r.Over33 + "     ≥50 ms 卡顿帧  " + r.Over50, 10.8f, false, Theme.Sub, rx, ry + 75);
                Text(g, "分辨率  " + (r.ResolutionX > 0 ? (r.ResolutionX + " × " + r.ResolutionY) : "未记录") + "    时长  " + PerformanceReportStore.DurationText(r.DurationSeconds), 10.8f, false, Theme.Sub, rx, ry + 100);
                Text(g, "采样点  " + r.Samples.Count + " 个（每秒 1 次）  ·  帧时间明细与报告同目录保存", 10f, false, Theme.Dim, rx, ry + 127);
            }
        }

        void PaintDetailHeader(Graphics g, RectangleF card, string title, string name, string sub, Color accent)
        {
            float x = card.X + 14, y = card.Y + 8;
            UiDraw.FillRoundGradient(g, R(x, y + 2, 4, 21), S(2), accent, Color.FromArgb(60, accent), 90f);
            Text(g, title, 12.2f, true, Theme.Text, x + 12, y);
            if (!string.IsNullOrEmpty(sub)) Text(g, sub, 9.4f, false, Theme.Muted, x + 70, y + 4);
            using (Font nf = UiDraw.Font(scale, 10.6f, true))
                TextInRect(g, string.IsNullOrEmpty(name) ? "未知型号" : name, nf, Theme.Sub, new RectangleF(x + 12, y + 21, card.Width - 28, 19), StringAlignment.Near, StringAlignment.Center, true);
        }

        void PaintDetailTiles(Graphics g, RectangleF card, string[] ids, string[] units, string[] labels, int maxTiles)
        {
            int cols = 3; float gap = 7, tileH = 52, gapY = 5;
            float tileW = (card.Width - 28 - gap * 2) / 3f;
            float x0 = card.X + 14, y0 = card.Y + 62;
            for (int i = 0; i < ids.Length && i < maxTiles; i++)
            {
                int col = i % cols, row = i / cols;
                if (ids[i] == "vram_pct") PaintVramDetailTileAt(g, x0 + col * (tileW + gap), y0 + row * (tileH + gapY), tileW, tileH, labels[i]);
                else PaintMetricTileAt(g, x0 + col * (tileW + gap), y0 + row * (tileH + gapY), tileW, tileH, ids[i], units[i], labels[i]);
            }
        }

        // v2.29: 显存占用 tile shows GB explicitly (with percent as secondary info)
        void PaintVramDetailTileAt(Graphics g, float x, float y, float w, float h, string label)
        {
            RectangleF t = new RectangleF(x, y, w, h);
            Tile(g, t);
            int gi = ReportMetrics.IndexOf("vram_gb"), pi = ReportMetrics.IndexOf("vram_pct");
            Text(g, label, 9.0f, false, Theme.Muted, x + 8, y + 4);
            string main; string sub;
            if (PerformanceReportStore.Valid(metAvg[gi]))
            {
                main = FmtAuto(metAvg[gi], 1) + " GB";
                string pctTxt = PerformanceReportStore.Valid(metAvg[pi]) ? (FmtAuto(metAvg[pi], 0) + "% · ") : "";
                sub = pctTxt + FmtAuto(metMin[gi], 1) + "–" + FmtAuto(metMax[gi], 1) + " GB";
            }
            else
            {
                main = FmtAuto(metAvg[pi], 0) + "%";
                sub = PerformanceReportStore.Valid(metMin[pi]) ? ("最低 " + FmtAuto(metMin[pi], 0) + " / 最高 " + FmtAuto(metMax[pi], 0) + " %") : "无数据";
            }
            using (Font vf = UiDraw.Mono(scale, 12.2f, true))
            using (SolidBrush vb = new SolidBrush(Theme.G(160)))
                g.DrawString(main, vf, vb, S(x + 8), S(y + 18));
            float subY = y + Math.Max(37f, h - 16f);
            Text(g, sub, 8.1f, false, Theme.Dim, x + 8, subY);
        }

        void PaintStaticTile(Graphics g, RectangleF card, int index, string label, string value, string sub, Color accent)
        {
            int cols = 3; float gap = 7, tileH = 52, gapY = 5;
            float tileW = (card.Width - 28 - gap * 2) / 3f;
            float x0 = card.X + 14, y0 = card.Y + 62;
            int col = index % cols, row = index / cols;
            RectangleF t = new RectangleF(x0 + col * (tileW + gap), y0 + row * (tileH + gapY), tileW, tileH);
            Tile(g, t);
            Text(g, label, 9.0f, false, Theme.Muted, t.X + 8, t.Y + 4);
            Text(g, value, 13.2f, true, accent, t.X + 8, t.Y + 17);
            Text(g, sub, 8.0f, false, Theme.Dim, t.X + 8, t.Y + 38);
        }

        void PaintMetricTileAt(Graphics g, float x, float y, float w, float h, string id, string unit, string label)
        {
            int mi = ReportMetrics.IndexOf(id);
            RectangleF t = new RectangleF(x, y, w, h);
            Tile(g, t);
            MetricDef m = ReportMetrics.All[mi];
            Text(g, label, 9.0f, false, Theme.Muted, x + 8, y + 4);
            string v = FmtAuto(metAvg[mi], m.Decimals);
            using (Font vf = UiDraw.Mono(scale, 13.2f, true))
            using (SolidBrush vb = new SolidBrush(m.Color))
                g.DrawString(v, vf, vb, S(x + 8), S(y + 17));
            string sub = PerformanceReportStore.Valid(metMin[mi]) ? ("最低 " + FmtAuto(metMin[mi], m.Decimals) + " / 最高 " + FmtAuto(metMax[mi], m.Decimals) + " " + unit) : "无数据";
            float subY = y + Math.Max(37f, h - 16f);
            Text(g, sub, 8.1f, false, Theme.Dim, x + 8, subY);
        }

        void PaintDerivedTile(Graphics g, float x, float y, float w, float h, string id, string unit, string label)
        {
            int mi = ReportMetrics.IndexOf(id);
            RectangleF t = new RectangleF(x, y, w, h);
            Tile(g, t);
            MetricDef m = ReportMetrics.All[mi];
            Text(g, label, 9.0f, false, Theme.Muted, x + 8, y + 4);
            string v = FmtAuto(metAvg[mi], 1);
            using (Font vf = UiDraw.Mono(scale, 13.2f, true))
            using (SolidBrush vb = new SolidBrush(m.Color))
                g.DrawString(v, vf, vb, S(x + 8), S(y + 17));
            string sub = PerformanceReportStore.Valid(metMin[mi]) ? ("最低 " + FmtAuto(metMin[mi], 1) + " / 最高 " + FmtAuto(metMax[mi], 1) + " " + unit) : "无数据";
            float subY = y + Math.Max(37f, h - 16f);
            Text(g, sub, 8.1f, false, Theme.Dim, x + 8, subY);
        }

        // ---------------- v2.43: 日历视图（按天聚合每日报告） ----------------
        static readonly string[] CalWeek = new string[] { "周一", "周二", "周三", "周四", "周五", "周六", "周日" };
        static readonly string[] CalWd = new string[] { "周日", "周一", "周二", "周三", "周四", "周五", "周六" };
        const int CalMaxRows = 5;

        RectangleF CalCard() { return new RectangleF(14, 104, 520, 488); }
        RectangleF CalDetailCard() { return new RectangleF(542, 104, 318, 488); }
        RectangleF CalPrevRect() { return new RectangleF(28, 117, 28, 26); }
        RectangleF CalNextRect() { return new RectangleF(172, 117, 28, 26); }
        RectangleF CalTodayRect() { return new RectangleF(208, 117, 58, 26); }
        RectangleF CalDeleteAllRect() { return new RectangleF(760, 117, 86, 26); }
        RectangleF CalCellRect(int i) { return new RectangleF(24 + (i % 7) * 68, 174 + (i / 7) * 66, 64, 60); }
        RectangleF CalReportRowRect(int i) { return new RectangleF(558, 374 + i * 40, 286, 34); }

        static double CalDur(SessionReport r)
        {
            if (r == null) return 0;
            if (r.Live && r.DurationSeconds <= 0)
            {
                try { return Math.Max(0, (DateTime.Now - r.StartTime).TotalSeconds); } catch { return 0; }
            }
            return Math.Max(0, r.DurationSeconds);
        }

        static string CalDurShort(double sec)
        {
            if (double.IsNaN(sec) || sec <= 0) return "0m";
            if (sec < 60) return sec.ToString("F0", CultureInfo.InvariantCulture) + "s";
            int total = (int)Math.Round(sec);
            int h = total / 3600, m = (total % 3600) / 60;
            if (h > 0) return h + "h" + m.ToString("00", CultureInfo.InvariantCulture) + "m";
            return m + "m";
        }

        List<SessionReport> SessionsOnDay(DateTime day)
        {
            List<SessionReport> list = new List<SessionReport>();
            for (int i = 0; i < sessions.Count; i++)
            {
                SessionReport s = sessions[i];
                if (s != null && s.StartTime.Date == day.Date) list.Add(s);
            }
            list.Sort(delegate(SessionReport a, SessionReport b) { return b.StartTime.CompareTo(a.StartTime); });
            return list;
        }

        void CalAgg(List<SessionReport> list, out int count, out double duration, out double avgFps, out double low1, out double low01, out double samples)
        {
            count = list != null ? list.Count : 0;
            duration = 0; samples = 0;
            double wSum = 0, avgSum = 0, l1Sum = 0, l1W = 0, l01Sum = 0, l01W = 0;
            if (list != null)
            {
                foreach (SessionReport r in list)
                {
                    if (r == null) continue;
                    double dur = CalDur(r);
                    duration += dur;
                    if (r.Samples != null) samples += r.Samples.Count;
                    double w = r.Frames > 0 ? r.Frames : Math.Max(1, dur);
                    if (PerformanceReportStore.Valid(r.AvgFps)) { avgSum += r.AvgFps * w; wSum += w; }
                    if (PerformanceReportStore.Valid(r.Low1Fps)) { l1Sum += r.Low1Fps * w; l1W += w; }
                    if (PerformanceReportStore.Valid(r.Low01Fps)) { l01Sum += r.Low01Fps * w; l01W += w; }
                }
            }
            avgFps = wSum > 0 ? avgSum / wSum : -1;
            low1 = l1W > 0 ? l1Sum / l1W : -1;
            low01 = l01W > 0 ? l01Sum / l01W : -1;
        }

        int CalMonthOffset()
        {
            return ((int)new DateTime(calMonth.Year, calMonth.Month, 1).DayOfWeek + 6) % 7;
        }

        DateTime? CalCellDateAt(float mx, float my)
        {
            int days = DateTime.DaysInMonth(calMonth.Year, calMonth.Month);
            int off = CalMonthOffset();
            for (int i = 0; i < 42; i++)
            {
                if (!In(CalCellRect(i), mx, my)) continue;
                int dn = i - off + 1;
                if (dn < 1 || dn > days) return null;
                return new DateTime(calMonth.Year, calMonth.Month, dn);
            }
            return null;
        }

        void SelectCalMonth(DateTime m)
        {
            calMonth = new DateTime(m.Year, m.Month, 1);
            DateTime? pick = null;
            foreach (SessionReport s in sessions)
            {
                if (s == null) continue;
                if (s.StartTime.Year == calMonth.Year && s.StartTime.Month == calMonth.Month)
                    if (!pick.HasValue || s.StartTime.Date > pick.Value) pick = s.StartTime.Date;
            }
            calDay = pick.HasValue ? pick.Value : calMonth;
            Invalidate();
        }

        void PaintCalMonthButton(Graphics g, RectangleF lr, string s)
        {
            RectangleF rr = R(lr.X, lr.Y, lr.Width, lr.Height);
            UiDraw.FillRound(g, rr, S(7), Theme.G(27));
            UiDraw.DrawRound(g, rr, S(7), Theme.G(52), Math.Max(1f, scale));
            using (Font f = UiDraw.Font(scale, 10.2f, false))
                TextInRect(g, s, f, Theme.Sub, lr, StringAlignment.Center, StringAlignment.Center, false);
        }

        void PaintCalendar(Graphics g)
        {
            // 确保选中日期落在当前月份内
            if (calDay.Year != calMonth.Year || calDay.Month != calMonth.Month)
            {
                int daysMax = DateTime.DaysInMonth(calMonth.Year, calMonth.Month);
                calDay = new DateTime(calMonth.Year, calMonth.Month, Math.Min(calDay.Day, daysMax));
            }
            Card(g, CalCard());
            Card(g, CalDetailCard());

            // 月份标题与切换
            PaintCalMonthButton(g, CalPrevRect(), "◀");
            PaintCalMonthButton(g, CalNextRect(), "▶");
            PaintCalMonthButton(g, CalTodayRect(), "今天");
            // v2.78: 日历页全部删除按钮
            {
                RectangleF dr = R(CalDeleteAllRect().X, CalDeleteAllRect().Y, CalDeleteAllRect().Width, CalDeleteAllRect().Height);
                bool hasAny = sessions != null && sessions.Count > 0;
                Color dc = hasAny ? Color.FromArgb(235, 120, 120) : Theme.Dim;
                UiDraw.FillRound(g, dr, S(7), hasAny ? Color.FromArgb(58, 28, 28) : Theme.G(24));
                UiDraw.DrawRound(g, dr, S(7), hasAny ? Color.FromArgb(150, 92, 92) : Theme.G(42), Math.Max(1f, scale));
                using (Font f = UiDraw.Font(scale, 9.8f, false))
                    TextInRect(g, "全部删除", f, dc, CalDeleteAllRect(), StringAlignment.Center, StringAlignment.Center, false);
            }
            Text(g, calMonth.ToString("yyyy年M月"), 14.5f, true, Theme.Text, 64, 119);

            // 月汇总（右侧）
            List<SessionReport> monthList = new List<SessionReport>();
            foreach (SessionReport s in sessions)
                if (s != null && s.StartTime.Year == calMonth.Year && s.StartTime.Month == calMonth.Month) monthList.Add(s);
            int mCount; double mDur, mAvg, mL1, mL01, mSamp;
            CalAgg(monthList, out mCount, out mDur, out mAvg, out mL1, out mL01, out mSamp);
            string mText = mCount > 0
                ? ("本月 " + mCount + " 场 · " + CalDurShort(mDur) + " · 均帧 " + Fmt(mAvg, "F0") + " FPS")
                : "本月暂无报告";
            using (Font mf = UiDraw.Font(scale, 9.4f, false))
                TextAt(g, mText, mf, Theme.Muted, 518, 122, StringAlignment.Far);

            // 星期表头
            using (Font wf = UiDraw.Font(scale, 9.0f, false))
            {
                for (int c = 0; c < 7; c++)
                {
                    RectangleF wr = new RectangleF(24 + c * 68, 146, 64, 22);
                    TextInRect(g, CalWeek[c], wf, c >= 5 ? Theme.Dim : Theme.Muted, wr, StringAlignment.Center, StringAlignment.Center, false);
                }
            }

            // 日期格子
            int days = DateTime.DaysInMonth(calMonth.Year, calMonth.Month);
            int off = CalMonthOffset();
            using (Font df = UiDraw.Font(scale, 11.2f, true))
            using (Font cf = UiDraw.Font(scale, 8.2f, false))
            {
                for (int i = 0; i < 42; i++)
                {
                    int dn = i - off + 1;
                    RectangleF lr = CalCellRect(i);
                    RectangleF rr = R(lr.X, lr.Y, lr.Width, lr.Height);
                    if (dn < 1 || dn > days)
                    {
                        UiDraw.FillRound(g, rr, S(8), Theme.G(17));
                        UiDraw.DrawRound(g, rr, S(8), Theme.G(28), Math.Max(1f, scale));
                        continue;
                    }
                    DateTime date = new DateTime(calMonth.Year, calMonth.Month, dn);
                    List<SessionReport> dayList = SessionsOnDay(date);
                    int count; double dur, avg, l1, l01, samp;
                    CalAgg(dayList, out count, out dur, out avg, out l1, out l01, out samp);
                    bool has = count > 0;
                    bool selected = date == calDay;
                    bool today = date == DateTime.Today;
                    Color cellBg = selected ? Theme.G(46) : (has ? Theme.G(30) : Theme.G(21));
                    UiDraw.FillRound(g, rr, S(8), cellBg);
                    Color border = selected ? ChartBlue : (has ? Theme.G(76) : Theme.G(36));
                    using (Pen bp = new Pen(border, Math.Max(1f, scale * (selected ? 1.7f : 1f))))
                        UiDraw.DrawRound(g, rr, S(8), border, Math.Max(1f, scale * (selected ? 1.7f : 1f)));
                    // 日期数字
                    using (SolidBrush db = new SolidBrush(selected ? Color.White : (today ? ChartCyan : (has ? Theme.Text : Theme.Muted))))
                        g.DrawString(dn.ToString(CultureInfo.InvariantCulture), df, db, S(lr.X + 7), S(lr.Y + 4));
                    if (today && !selected)
                    {
                        using (SolidBrush tb = new SolidBrush(ChartCyan))
                            g.FillEllipse(tb, S(lr.X + lr.Width - 11), S(lr.Y + 8), S(4), S(4));
                    }
                    if (has)
                    {
                        using (Font bf = UiDraw.Font(scale, 8.0f, false))
                        using (SolidBrush bb = new SolidBrush(selected ? Theme.G(225) : Theme.Muted))
                        using (StringFormat sf = new StringFormat())
                        {
                            sf.Alignment = StringAlignment.Far;
                            g.DrawString(count + " 场", bf, bb, R(lr.X, lr.Y + 5, lr.Width - 7, 14), sf);
                        }
                        TextMono(g, Fmt(avg, "F0") + " FPS", 9.2f, true, ChartBlue, lr.X + 7, lr.Y + 30);
                        Text(g, CalDurShort(dur), 8.3f, false, Theme.Dim, lr.X + 7, lr.Y + 43);
                    }
                }
            }

            // 图例
            using (SolidBrush lb = new SolidBrush(ChartBlue))
                g.FillEllipse(lb, S(26), S(574), S(6), S(6));
            Text(g, "有报告的日期：显示场次、时长与平均 FPS", 8.6f, false, Theme.Dim, 37, 569);

            // 右侧：选中日期详情
            PaintCalDetail(g);
        }

        void PaintCalDetail(Graphics g)
        {
            List<SessionReport> list = SessionsOnDay(calDay);
            int count; double dur, avg, low1, low01, samples;
            CalAgg(list, out count, out dur, out avg, out low1, out low01, out samples);
            string title = calDay.ToString("M月d日", CultureInfo.InvariantCulture) + "  " + CalWd[(int)calDay.DayOfWeek];
            if (calDay == DateTime.Today) title += "  · 今天";
            Text(g, title, 14.2f, true, Theme.Text, 560, 118);
            Text(g, count > 0 ? ("共 " + count + " 份报告 · 点击右侧列表可跳转查看") : "当天暂无性能报告，点击日历中的高亮日期查看", 9.0f, false, Theme.Muted, 560, 143);

            // 2x3 汇总块
            float tw = 137, th = 54, gx = 8, gy = 8, ty0 = 168;
            string[] labels = new string[] { "报告场次", "总时长", "平均 FPS", "1% Low FPS", "0.1% Low FPS", "采样点" };
            string[] vals = new string[]
            {
                count.ToString(CultureInfo.InvariantCulture) + " 场",
                CalDurShort(dur),
                count > 0 ? Fmt(avg, "F0") : "--",
                count > 0 ? FmtAuto(low1, 1) : "--",
                count > 0 ? FmtAuto(low01, 1) : "--",
                samples.ToString("F0", CultureInfo.InvariantCulture)
            };
            Color[] vcols = new Color[] { Theme.Text, Theme.Text, ChartBlue, ChartYellow, ChartPink, Theme.Sub };
            for (int i = 0; i < 6; i++)
            {
                float x = 558 + (i % 2) * (tw + gx);
                float y = ty0 + (i / 2) * (th + gy);
                RectangleF lr = new RectangleF(x, y, tw, th);
                Tile(g, lr);
                Text(g, labels[i], 8.8f, false, Theme.Muted, x + 9, y + 6);
                TextMono(g, vals[i], 13.4f, true, vcols[i], x + 9, y + 23);
            }

            // 当日报告列表
            float listLabelY = 356;
            Text(g, "当日报告", 10.8f, true, Theme.Text, 560, listLabelY);
            if (count == 0)
            {
                using (Font ef = UiDraw.Font(scale, 10.0f, false))
                    TextInRect(g, "这一天没有记录到游戏对局\n先切换到有高亮标记的日期", ef, Theme.Dim, new RectangleF(558, 392, 286, 130), StringAlignment.Center, StringAlignment.Center, false);
                return;
            }
            int rows = Math.Min(list.Count, CalMaxRows);
            using (Font nf = UiDraw.Font(scale, 10.0f, true))
            using (Font sf = UiDraw.Font(scale, 8.4f, false))
            using (Font vf = UiDraw.Mono(scale, 10.2f, true))
            {
                for (int i = 0; i < rows; i++)
                {
                    SessionReport r = list[i];
                    RectangleF lr = CalReportRowRect(i);
                    Tile(g, lr);
                    string name = string.IsNullOrEmpty(r.GameName) ? "未知游戏" : r.GameName;
                    name = Truncate(g, name, nf, 196);
                    TextInRect(g, name, nf, Theme.Text, new RectangleF(lr.X + 8, lr.Y + 3, 198, 16), StringAlignment.Near, StringAlignment.Center, false);
                    string sub = r.StartTime.ToString("HH:mm") + " · " + CalDurShort(CalDur(r));
                    if (PerformanceReportStore.Valid(r.Low1Fps)) sub += " · 1%L " + FmtAuto(r.Low1Fps, 1);
                    if (r.Live) sub += " · LIVE";
                    TextInRect(g, sub, sf, Theme.Muted, new RectangleF(lr.X + 8, lr.Y + 18, 205, 13), StringAlignment.Near, StringAlignment.Center, false);
                    string v = PerformanceReportStore.Valid(r.AvgFps) ? (Fmt(r.AvgFps, "F0") + " FPS") : "--";
                    TextInRect(g, v, vf, r.Live ? ChartGreen : ChartBlue, new RectangleF(lr.X + 210, lr.Y + 3, 68, 28), StringAlignment.Far, StringAlignment.Center, false);
                }
            }
            if (list.Count > CalMaxRows)
            {
                int more = list.Count - CalMaxRows;
                Text(g, "另有 " + more + " 份未列出，可用顶部下拉框选择", 8.5f, false, Theme.Dim, 560, 574);
            }
        }

        bool HandleCalendarClick(float mx, float my)
        {
            if (In(CalDeleteAllRect(), mx, my))
            {
                if (sessions == null || sessions.Count == 0) { ShowStatus("当前没有可删除的报告"); return true; }
                if (!AppDialog.Confirm(FindForm(), scale, "全部删除", "将删除全部性能报告（含收藏夹副本），\n不可恢复。\n\n确定要全部删除吗？", "全部删除", true)) return true;
                int n = core.DeleteAllReports();
                selectedIndex = -1; segActive = false; dragHandle = 0; hoverIndex = -1; hoverChart = -1;
                RefreshData(true);
                ShowStatus("已全部删除：" + n + " 份报告");
                Invalidate();
                return true;
            }
            if (In(CalPrevRect(), mx, my)) { SelectCalMonth(calMonth.AddMonths(-1)); return true; }
            if (In(CalNextRect(), mx, my)) { SelectCalMonth(calMonth.AddMonths(1)); return true; }
            if (In(CalTodayRect(), mx, my))
            {
                calDay = DateTime.Today;
                calMonth = new DateTime(calDay.Year, calDay.Month, 1);
                Invalidate();
                return true;
            }
            DateTime? d = CalCellDateAt(mx, my);
            if (d.HasValue) { calDay = d.Value; Invalidate(); return true; }
            List<SessionReport> list = SessionsOnDay(calDay);
            for (int i = 0; i < Math.Min(list.Count, CalMaxRows); i++)
            {
                if (!In(CalReportRowRect(i), mx, my)) continue;
                int idx = sessions.IndexOf(list[i]);
                if (idx >= 0)
                {
                    selectedIndex = idx;
                    tab = 0; segActive = false; dragHandle = 0; hoverIndex = -1; hoverChart = -1;
                    RecomputeStats(); Invalidate();
                }
                return true;
            }
            return In(CalDetailCard(), mx, my) || In(CalCard(), mx, my);
        }

        // ---------------- interaction ----------------
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            float mx = e.X / scale, my = e.Y / scale;
            SessionReport cur = CurrentReport;
            if (dragHandle != 0 && cur != null)
            {
                ApplyTimelineDrag(cur, mx);
                Cursor = Cursors.SizeWE;
                hoverChart = -1; hoverIndex = -1;
                return;
            }
            int ci = ChartAt(mx, my);
            int ni = -1;
            if (ci >= 0) ni = FindSampleAt(ci, mx);
            bool changed = ci != hoverChart || ni != hoverIndex || Math.Abs(mx - hoverMX) > 0.6f || Math.Abs(my - hoverMY) > 0.6f;
            hoverMX = mx; hoverMY = my;
            if (ci >= 0) { hoverChart = ci; hoverIndex = ni; } else { hoverChart = -1; hoverIndex = -1; }
            Cursor = InTimelineDragArea(cur, mx, my) ? Cursors.SizeWE : (IsClickable(mx, my) ? Cursors.Hand : Cursors.Default);
            if (changed) Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (dragHandle == 0 && (hoverChart >= 0 || hoverIndex >= 0)) { hoverChart = -1; hoverIndex = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            float mx = e.X / scale, my = e.Y / scale;
            SessionReport r = CurrentReport;
            if (r == null || r.Samples == null || r.Samples.Count < 2) return;
            if (InTimelineDragArea(r, mx, my))
            {
                int a, b; GetSegRange(r, out a, out b);
                float xa = TimelineX(r, a), xb = TimelineX(r, b);
                if (Math.Abs(mx - xa) <= 12 && Math.Abs(mx - xb) > 12) dragHandle = 1;
                else if (Math.Abs(mx - xb) <= 12 && Math.Abs(mx - xa) > 12) dragHandle = 2;
                else dragHandle = Math.Abs(mx - xa) <= Math.Abs(mx - xb) ? 1 : 2;
                segA = a; segB = b;
                segActive = true;
                ApplyTimelineDrag(r, mx);
                Capture = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragHandle != 0)
            {
                dragHandle = 0;
                Capture = false;
                if (CurrentReport != null) RecomputeStats();
                Invalidate();
            }
        }

        void ApplyTimelineDrag(SessionReport r, float mx)
        {
            if (r == null || r.Samples == null || r.Samples.Count < 2) return;
            int n = r.Samples.Count;
            int idx = TimelineIndexAt(r, mx);
            int a, b; GetSegRange(r, out a, out b);
            if (dragHandle == 1)
            {
                a = Math.Min(idx, b - 1);
                if (a < 0) a = 0;
                if (a > b - 1) a = b - 1;
            }
            else if (dragHandle == 2)
            {
                b = Math.Max(idx, a + 1);
                if (b > n - 1) b = n - 1;
                if (b < a + 1) b = a + 1;
            }
            segActive = true; segA = a; segB = b;
            if (segA <= 0 && segB >= n - 1) { segActive = false; segA = 0; segB = n - 1; }
            RecomputeStats();
            Invalidate();
        }

        void ResetSegmentSelection()
        {
            segActive = false; dragHandle = 0;
            SessionReport r = CurrentReport;
            if (r != null && r.Samples != null)
            {
                segA = 0; segB = Math.Max(0, r.Samples.Count - 1);
            }
            RecomputeStats();
            Invalidate();
        }

        bool IsClickable(float mx, float my)
        {
            for (int i = 0; i < TabNames.Length; i++) if (In(TabRect(i), mx, my)) return true;
            if (In(NavRect(), mx, my) || In(ExportRect(), mx, my) || In(DirRect(), mx, my) || In(RefreshRect(), mx, my) || In(CancelMonitorRect(), mx, my) || In(DeleteLogRect(), mx, my)) return true;
            SessionReport r = CurrentReport;
            string tg = SampleTargetGame();
            if (!string.IsNullOrEmpty(tg) && In(SampleToggleRect(), mx, my)) return true;
            if (tab == 4)
            {
                if (In(CalPrevRect(), mx, my) || In(CalNextRect(), mx, my) || In(CalTodayRect(), mx, my) || In(CalDeleteAllRect(), mx, my)) return true;
                if (CalCellDateAt(mx, my).HasValue) return true;
                int crow = Math.Min(SessionsOnDay(calDay).Count, CalMaxRows);
                for (int i = 0; i < crow; i++) if (In(CalReportRowRect(i), mx, my)) return true;
                return false;
            }
            if (tab == 3)
            {
                List<string> ns = GetDisabledSampleGames();
                for (int i = 0; i < Math.Min(ns.Count, DisMaxRows); i++) if (In(DisRowButton(DisCardLeft, i), mx, my)) return true;
                List<string> nb = GetIgnoredGames();
                for (int i = 0; i < Math.Min(nb.Count, DisMaxRows); i++) if (In(DisRowButton(DisCardRight, i), mx, my)) return true;
                return false;
            }
            if (r != null && r.Samples != null && r.Samples.Count > 0)
            {
                if (In(TimelineResetRect(), mx, my) || In(TimelineFavRect(), mx, my) || In(TimelineSaveRect(), mx, my)) return true;
                if (tab == 0 && overviewMetric == fpsIdx && (In(OverviewChip(0), mx, my) || In(OverviewChip(1), mx, my))) return true;
                if (tab == 1)
                {
                    for (int i = 0; i < 3; i++)
                        if (chartMetrics[i] == fpsIdx && (In(ChartChip(i, 0), mx, my) || In(ChartChip(i, 1), mx, my))) return true;
                }
            }
            if (tab == 0 && In(OverviewSelector(), mx, my)) return true;
            if (tab == 1)
            {
                for (int i = 0; i < 3; i++) if (In(ChartSelector(i), mx, my)) return true;
            }
            return false;
        }

        int fpsIdx { get { return ReportMetrics.IndexOf("fps"); } }

        void ToggleLowOverlay(int which)
        {
            if (which == 1) { showLow1 = !showLow1; core.Cfg.ReportShowLow1 = showLow1; }
            else { showLow01 = !showLow01; core.Cfg.ReportShowLow01 = showLow01; }
            try { core.SaveConfig(); } catch { }
            Invalidate();
        }

        // v3.09: 直接删除当前显示的历史报告，成功后立即从当前列表移除并刷新界面
        void DeleteCurrentReportConfirm()
        {
            if (ShouldShowLiveOverview())
            {
                AppDialog.Info(FindForm(), scale, "删除报告", "当前显示的是正在运行的游戏，尚未生成报告。\n对局结束后才会保存为可删除的历史报告。");
                return;
            }
            SessionReport r = CurrentReport;
            if (r == null || r.Live)
            {
                AppDialog.Info(FindForm(), scale, "删除报告", "当前没有可删除的历史报告。");
                return;
            }
            string desc = (r.GameName ?? "未知游戏") + "  " + r.StartTime.ToString("yyyy-MM-dd HH:mm");
            if (!AppDialog.Confirm(FindForm(), scale, "删除报告",
                "确定删除这份报告吗？\n" + desc + "\n\n将同时删除 json / txt / csv / html 及收藏夹副本，不可恢复。", "删除", true)) return;
            bool ok = core.DeleteReport(r);
            if (!ok)
            {
                AppDialog.Info(FindForm(), scale, "删除报告", "删除失败：报告文件可能被占用或已不存在。");
                return;
            }
            for (int i = sessions.Count - 1; i >= 0; i--)
            {
                SessionReport s = sessions[i];
                if (s == null) continue;
                bool same = ReferenceEquals(s, r)
                    || (!string.IsNullOrEmpty(r.FilePath) && s.FilePath == r.FilePath && s.StartTime == r.StartTime);
                if (same) sessions.RemoveAt(i);
            }
            if (sessions.Count == 0)
            {
                selectedIndex = -1;
                tab = 0;
            }
            else
            {
                if (selectedIndex >= sessions.Count) selectedIndex = sessions.Count - 1;
                if (selectedIndex < 0) selectedIndex = 0;
            }
            segActive = false; dragHandle = 0; hoverIndex = -1; hoverChart = -1;
            core.InvalidateReportCache();
            RecomputeStats();
            Invalidate();
            ShowStatus("报告已删除");
            AppDialog.Info(FindForm(), scale, "删除报告", "报告已删除。");
        }
        void DeleteRuntimeLogConfirm()
        {
            string logPath = Path.Combine(core.ExeDir, "perfhud.log");
            if (!RuntimeLogActive())
            {
                // v3.08: 已关闭/无日志文件时也给出明确弹窗反馈，不再只闪一下状态文字
                AppDialog.Info(FindForm(), scale, "删除日志",
                    "当前没有运行日志文件。\n\n" + logPath + "\n\n运行日志已关闭，重启后也保持关闭。");
                return;
            }
            bool existed = File.Exists(logPath);
            if (!AppDialog.Confirm(FindForm(), scale, "删除日志",
                "确定删除 PerfHUD 运行日志吗？\n" + logPath + "\n\n删除后会关闭运行日志，重启也不会再生成（可在 config.json 把 Log 改回 true 恢复）。", "删除", true)) return;
            string err;
            if (core.DeleteRuntimeLog(out err))
            {
                // v3.08: 明确弹窗告知结果，避免感觉“点了没反应”
                AppDialog.Info(FindForm(), scale, "删除日志",
                    existed ? ("运行日志已删除：\n" + logPath + "\n\n日志功能已关闭，重启后也不会再生成。")
                            : ("当前没有日志文件，日志功能已关闭。\n\n重启后也不会再生成。"));
                Invalidate();
            }
            else AppDialog.Info(FindForm(), scale, "删除日志", "删除日志失败：\n" + err);
        }
        // v3.06: 标签栏直接切换「对局中实时绘图」，即时保存并刷新视图
        void ToggleLiveDraw()
        {
            if (core == null || core.Cfg == null) return;
            bool v = !core.Cfg.LiveReportDraw;
            core.Cfg.LiveReportDraw = v;
            try { core.SaveConfig(); } catch { }
            core.InvalidateReportCache();
            if (v)
            {
                showLiveOverview = false;
                if (selectedIndex < 0) selectedIndex = 0;
            }
            else
            {
                showLiveOverview = true;
                selectedIndex = -1;
            }
            RefreshData(true);
            Invalidate();
            ShowStatus(v ? "已开启实时绘图：对局中边采样边构建/绘制报告，会增加性能开销" : "已关闭实时绘图：对局结束后统一生成并绘制报告");
        }
        bool RuntimeLogActive()
        {
            if (core == null) return false;
            if (core.Cfg != null && core.Cfg.Log) return true;
            try { return File.Exists(Path.Combine(core.ExeDir, "perfhud.log")); } catch { return false; }
        }

        bool ShouldShowLiveOverview()
        {
            return core != null && !string.IsNullOrEmpty(core.CurrentGameName)
                && core.Cfg != null && !core.Cfg.LiveReportDraw && showLiveOverview;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            float mx = e.X / scale, my = e.Y / scale;
            SessionReport r = CurrentReport;
            if (In(DeleteLogRect(), mx, my)) { DeleteCurrentReportConfirm(); return; }
            if (In(LiveDrawToggleRect(), mx, my)) { ToggleLiveDraw(); return; }
            if (ShouldShowLiveOverview())
            {
                string liveTg = SampleTargetGame();
                if (!string.IsNullOrEmpty(liveTg) && In(SampleToggleRect(), mx, my)) { ToggleSamplingForReport(); return; }
                if (In(NavRect(), mx, my)) { OpenReportMenu(); return; }
                if (In(ExportRect(), mx, my)) { ShowStatus("对局结束后统一生成报告，再导出 HTML"); return; }
                if (In(DirRect(), mx, my)) { core.OpenFolder(core.Resolve(core.Cfg.ReportDir)); ShowStatus("已打开报告目录"); return; }
                if (In(RefreshRect(), mx, my)) { RefreshData(false); Invalidate(); ShowStatus("当前对局状态已刷新"); return; }
                if (In(CancelMonitorRect(), mx, my)) { CancelMonitoringCurrent(); return; }
                for (int ti = 0; ti < TabNames.Length; ti++)
                    if (In(TabRect(ti), mx, my)) { ShowStatus("对局进行中不绘图，结束后统一生成报告和曲线"); return; }
                return;
            }
            for (int i = 0; i < TabNames.Length; i++)
                if (In(TabRect(i), mx, my)) { if (tab != i) { tab = i; hoverIndex = -1; hoverChart = -1; Invalidate(); } return; }
            {
                string tg = SampleTargetGame();
                if (!string.IsNullOrEmpty(tg) && In(SampleToggleRect(), mx, my)) { ToggleSamplingForReport(); return; }
            }
            if (tab == 3 && HandleDisabledListsClick(mx, my)) return;
            if (In(NavRect(), mx, my)) { OpenReportMenu(); return; }
            if (In(ExportRect(), mx, my)) { DoExport(); return; }
            if (In(DirRect(), mx, my)) { core.OpenFolder(core.Resolve(core.Cfg.ReportDir)); ShowStatus("已打开报告目录"); return; }
            if (In(RefreshRect(), mx, my)) { RefreshData(true); ShowStatus("报告列表已刷新"); return; }
            if (In(CancelMonitorRect(), mx, my)) { CancelMonitoringCurrent(); return; }
            if (tab == 4) { HandleCalendarClick(mx, my); return; }
            if (r != null && r.Samples != null && r.Samples.Count > 0)
            {
                if (In(TimelineResetRect(), mx, my)) { ResetSegmentSelection(); return; }
                if (In(TimelineFavRect(), mx, my)) { ToggleFavoriteCurrent(); return; }
                if (In(TimelineSaveRect(), mx, my)) { OpenTrimSaveDialog(); return; }
                if (tab == 0 && overviewMetric == fpsIdx)
                {
                    if (In(OverviewChip(0), mx, my)) { ToggleLowOverlay(1); return; }
                    if (In(OverviewChip(1), mx, my)) { ToggleLowOverlay(2); return; }
                }
                if (tab == 1)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        if (chartMetrics[i] != fpsIdx) continue;
                        if (In(ChartChip(i, 0), mx, my)) { ToggleLowOverlay(1); return; }
                        if (In(ChartChip(i, 1), mx, my)) { ToggleLowOverlay(2); return; }
                    }
                }
            }
            if (tab == 0 && In(OverviewSelector(), mx, my)) { OpenMetricMenu(false, 0); return; }
            if (tab == 1)
            {
                for (int i = 0; i < 3; i++)
                    if (In(ChartSelector(i), mx, my)) { OpenMetricMenu(true, i); return; }
            }
        }

        // v2.22: 点击「1 / N 历史报告」→ 列出报告库里全部对局（最多 150 个栏位），直达任意一场；底部是报告库设置与清理
        void OpenReportMenu()
        {
            if (openMenu != null) { try { openMenu.Dispose(); } catch { } openMenu = null; }
            RefreshData(false); // v2.33: use cache; background refresh if library changed
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new ToolStripProfessionalRenderer(new ReportColorTable());
            menu.BackColor = Theme.G(20);
            menu.ForeColor = Theme.Text;
            menu.ShowImageMargin = false;
            menu.Font = UiDraw.Font(scale, 11f, false);
            menu.MaximumSize = new Size((int)(560 * scale), (int)(640 * scale));
            // v3.05: 对局进行中把“当前运行游戏”放在菜单最上方，可直接切回当前对局状态
            if (core != null && !string.IsNullOrEmpty(core.CurrentGameName))
            {
                string liveName = core.CurrentGameName;
                bool liveOn = core.ChartCaptureFor(liveName);
                ToolStripMenuItem miLive = new ToolStripMenuItem("● 当前运行：" + liveName + "  ·  " + (liveOn ? "采样中" : "采样已关闭"));
                miLive.Checked = ShouldShowLiveOverview();
                miLive.ForeColor = liveOn ? Theme.Green : Theme.Muted;
                miLive.BackColor = Theme.G(20);
                miLive.Click += delegate { showLiveOverview = true; Invalidate(); };
                menu.Items.Add(miLive);
                menu.Items.Add(new ToolStripSeparator());
            }
            // v2.83: 批量删除入口放到列表最上方，39 条报告时不用滚到底部找
            ToolStripMenuItem miBatchDelTop = new ToolStripMenuItem("🗑 批量删除历史报告…");
            miBatchDelTop.ForeColor = Color.FromArgb(248, 113, 113);
            miBatchDelTop.Click += delegate { OpenBatchDeleteDialog(); };
            menu.Items.Add(miBatchDelTop);
            ToolStripMenuItem miLogDel = new ToolStripMenuItem("🧹 删除运行日志…");
            miLogDel.ForeColor = Theme.Muted;
            miLogDel.Click += delegate { DeleteRuntimeLogConfirm(); };
            menu.Items.Add(miLogDel);
            menu.Items.Add(new ToolStripSeparator());
            int shown = 0;
            for (int i = 0; i < sessions.Count; i++)
            {
                SessionReport s = sessions[i];
                int idx = i;
                string stat = s.NoChartData ? "仅基础统计" : (Fmt(s.AvgFps, "F0") + " FPS · " + PerformanceReportStore.DurationText(s.DurationSeconds));
                string line = (s.Live ? "● " : "") + (s.GameName ?? "未知游戏") + "   " + s.StartTime.ToString("MM-dd HH:mm") + "   " + stat;
                ToolStripMenuItem it = new ToolStripMenuItem(line);
                bool curHistorySel = !ShouldShowLiveOverview() && i == selectedIndex;
                it.Checked = curHistorySel;
                it.ForeColor = curHistorySel ? Theme.Cyan : Theme.Sub;
                it.BackColor = Theme.G(20);
                it.Click += delegate
                {
                    if (idx < 0 || idx >= sessions.Count) return;
                    showLiveOverview = false; // 用户主动选择历史报告时才查看旧记录
                    selectedIndex = idx; segActive = false; dragHandle = 0; hoverIndex = -1; hoverChart = -1;
                    RecomputeStats(); Invalidate();
                };
                menu.Items.Add(it);
                shown++;
            }
            if (shown == 0)
            {
                ToolStripMenuItem none = new ToolStripMenuItem("（报告库为空）");
                none.Enabled = false; none.ForeColor = Theme.Dim;
                menu.Items.Add(none);
            }
            if (shown > 0) menu.Items.Add(new ToolStripSeparator());
            SessionReport curRep = CurrentReport;
            string activeMon = core.ActiveMonitoredApp;
            string cancelTarget = !string.IsNullOrEmpty(activeMon) ? activeMon : (curRep != null ? curRep.GameName : "");
            if (!string.IsNullOrEmpty(cancelTarget))
            {
                ToolStripMenuItem miCancelApp = new ToolStripMenuItem((!string.IsNullOrEmpty(activeMon) ? "取消监控当前应用（正在监控 " : "取消监控此应用（以后不再自动监控 ") + cancelTarget + (activeMon.Length > 0 ? "）" : "）"));
                miCancelApp.ForeColor = Theme.G(172);
                miCancelApp.Click += delegate { CancelMonitoringCurrent(); };
                menu.Items.Add(miCancelApp);
            }
            string[] userIgn = core.Cfg.UserIgnoredProcesses ?? new string[0];
            if (userIgn.Length > 0)
            {
                ToolStripMenuItem miRestore = new ToolStripMenuItem("恢复监控已取消的应用");
                miRestore.ForeColor = Theme.Sub;
                for (int ui = 0; ui < userIgn.Length; ui++)
                {
                    string nm = userIgn[ui];
                    ToolStripMenuItem sub = new ToolStripMenuItem(nm + "  （点击恢复监控）");
                    sub.ForeColor = Theme.Sub;
                    sub.Click += delegate
                    {
                        core.RestoreMonitoringApp(nm);
                        ShowStatus("已恢复监控：" + nm);
                    };
                    miRestore.DropDownItems.Add(sub);
                }
                menu.Items.Add(miRestore);
            }
            menu.Items.Add(new ToolStripSeparator());
            SessionReport curRepForFav = curRep;
            bool isFav = core.IsReportFavorite(curRepForFav);
            ToolStripMenuItem miFavToggle = new ToolStripMenuItem(isFav ? "★ 取消收藏当前报告" : "★ 收藏当前报告到收藏夹");
            miFavToggle.ForeColor = Theme.Amber;
            miFavToggle.Click += delegate { ToggleFavoriteCurrent(); };
            menu.Items.Add(miFavToggle);
            int favCount = 0;
            try { string fd = core.ResolveReportFavoritesDir(); if (Directory.Exists(fd)) favCount = Directory.GetFiles(fd, "*.json").Length; } catch { }
            ToolStripMenuItem miFavOpen = new ToolStripMenuItem("★ 打开收藏夹（" + favCount + " 份重要文件，不会被自动清理）");
            miFavOpen.ForeColor = Theme.Cyan;
            miFavOpen.Click += delegate
            {
                string fd = core.ResolveReportFavoritesDir();
                try { Directory.CreateDirectory(fd); } catch { }
                core.OpenFolder(fd);
                ShowStatus("已打开收藏夹目录（重要文件不会被清理）");
            };
            menu.Items.Add(miFavOpen);
            menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem miSet = new ToolStripMenuItem("报告库设置（栏位 / 保留期 / 实时绘图 / 图像数据采集）…");
            miSet.ForeColor = Theme.Cyan;
            miSet.Click += delegate { OpenLibrarySettings(); };
            menu.Items.Add(miSet);
            ToolStripMenuItem miClean = new ToolStripMenuItem("立即清理过期 / 超出栏位的报告");
            miClean.ForeColor = Theme.Sub;
            miClean.Click += delegate
            {
                int n = core.RunReportCleanup("manual");
                RefreshData(true);
                ShowStatus(n > 0 ? ("已清理 " + n + " 份旧报告") : "没有需要清理的旧报告");
            };
            menu.Items.Add(miClean);
            openMenu = menu;
            menu.Show(this, new Point((int)S(NavRect().X), (int)S(NavRect().Bottom + 4)));
        }

        void OpenBatchDeleteDialog()
        {
            RefreshData(false);
            List<SessionReport> list = new List<SessionReport>();
            if (sessions != null)
                for (int i = 0; i < sessions.Count; i++) if (sessions[i] != null) list.Add(sessions[i]);
            if (list.Count == 0) { ShowStatus("报告库为空，没有可删除的报告"); return; }
            float s = scale > 0.1f ? scale : 1f;
            bool anyDeleted = false; int totalDeleted = 0, totalFailed = 0;
            using (Form dlg = new Form())
            {
                dlg.FormBorderStyle = FormBorderStyle.None;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ShowInTaskbar = false;
                dlg.ShowIcon = false;
                dlg.BackColor = Theme.G(18);
                dlg.ForeColor = Theme.Text;
                dlg.KeyPreview = true;
                int W = (int)Math.Round(660 * s), H = (int)Math.Round(560 * s);
                dlg.ClientSize = new Size(W, H);
                dlg.Paint += delegate(object sender, PaintEventArgs e)
                {
                    using (Pen border = new Pen(Theme.G(58), Math.Max(1f, s))) e.Graphics.DrawRectangle(border, 0, 0, dlg.Width - 1, dlg.Height - 1);
                    using (SolidBrush accent = new SolidBrush(Color.FromArgb(220, 92, 92))) e.Graphics.FillRectangle(accent, 0, 0, Math.Max(3, (int)Math.Round(4 * s)), dlg.Height);
                };
                Label title = new Label();
                title.Text = "批量删除历史报告";
                title.Font = UiDraw.Font(s, 14f, true);
                title.ForeColor = Theme.Text; title.BackColor = Color.Transparent;
                title.SetBounds((int)Math.Round(24 * s), (int)Math.Round(18 * s), (int)Math.Round(320 * s), (int)Math.Round(32 * s));
                Label countLbl = new Label();
                countLbl.Font = UiDraw.Font(s, 10f, false);
                countLbl.ForeColor = Theme.Muted; countLbl.BackColor = Color.Transparent;
                countLbl.TextAlign = ContentAlignment.MiddleRight;
                countLbl.SetBounds(W - (int)Math.Round(260 * s), (int)Math.Round(20 * s), (int)Math.Round(236 * s), (int)Math.Round(28 * s));
                Panel body = new Panel();
                body.BackColor = Theme.G(18);
                body.SetBounds((int)Math.Round(20 * s), (int)Math.Round(58 * s), W - (int)Math.Round(40 * s), H - (int)Math.Round(158 * s));
                body.Padding = new Padding((int)Math.Round(2 * s));
                CheckedListBox clb = new CheckedListBox();
                clb.Dock = DockStyle.Fill;
                clb.CheckOnClick = true;
                clb.BackColor = Theme.G(23);
                clb.ForeColor = Theme.Text;
                clb.BorderStyle = BorderStyle.FixedSingle;
                clb.IntegralHeight = false;
                clb.Font = UiDraw.Font(s, 10.2f, false);
                body.Controls.Add(clb);
                Panel bottom = new Panel();
                bottom.BackColor = Theme.G(18);
                bottom.SetBounds((int)Math.Round(20 * s), H - (int)Math.Round(92 * s), W - (int)Math.Round(40 * s), (int)Math.Round(72 * s));
                Button bAll = MakeFlatButton("全选", s, false, false);
                bAll.SetBounds(0, (int)Math.Round(4 * s), (int)Math.Round(82 * s), (int)Math.Round(34 * s));
                Button bNone = MakeFlatButton("取消全选", s, false, false);
                bNone.SetBounds((int)Math.Round(92 * s), (int)Math.Round(4 * s), (int)Math.Round(98 * s), (int)Math.Round(34 * s));
                Button bDel = MakeFlatButton("删除选中", s, true, false);
                bDel.SetBounds(bottom.Width - (int)Math.Round(206 * s), (int)Math.Round(4 * s), (int)Math.Round(100 * s), (int)Math.Round(34 * s));
                Button bCancel = MakeFlatButton("关闭", s, false, false);
                bCancel.SetBounds(bottom.Width - (int)Math.Round(96 * s), (int)Math.Round(4 * s), (int)Math.Round(96 * s), (int)Math.Round(34 * s));
                Label tip = new Label();
                tip.AutoSize = false;
                tip.Font = UiDraw.Font(s, 9.8f, false);
                tip.ForeColor = Theme.Muted; tip.BackColor = Color.Transparent;
                tip.TextAlign = ContentAlignment.MiddleLeft;
                tip.SetBounds(0, (int)Math.Round(44 * s), bottom.Width, (int)Math.Round(24 * s));
                tip.Text = "勾选要删除的报告；删除后直接从列表移除，同时删除收藏夹副本。";
                Action rebuild = delegate
                {
                    clb.BeginUpdate();
                    clb.Items.Clear();
                    for (int i = 0; i < list.Count; i++)
                    {
                        SessionReport sr = list[i];
                        string stat = sr.NoChartData ? "仅基础统计" : (Fmt(sr.AvgFps, "F0") + " FPS · " + PerformanceReportStore.DurationText(sr.DurationSeconds));
                        clb.Items.Add((sr.GameName ?? "未知游戏") + "    " + sr.StartTime.ToString("yyyy-MM-dd HH:mm") + "    " + stat, false);
                    }
                    clb.EndUpdate();
                    countLbl.Text = "共 " + list.Count + " 份报告";
                };
                rebuild();
                bAll.Click += delegate
                {
                    for (int i = 0; i < clb.Items.Count; i++) clb.SetItemChecked(i, true);
                    tip.ForeColor = Theme.Muted; tip.Text = "已全选 " + clb.Items.Count + " 份报告";
                };
                bNone.Click += delegate
                {
                    for (int i = 0; i < clb.Items.Count; i++) clb.SetItemChecked(i, false);
                    tip.ForeColor = Theme.Muted; tip.Text = "已取消全选";
                };
                bCancel.Click += delegate { dlg.Close(); };
                bDel.Click += delegate
                {
                    List<SessionReport> sel = new List<SessionReport>();
                    for (int i = 0; i < clb.Items.Count; i++) if (clb.GetItemChecked(i) && i < list.Count) sel.Add(list[i]);
                    if (sel.Count == 0)
                    {
                        tip.ForeColor = Color.FromArgb(248, 113, 113);
                        tip.Text = "请先勾选要删除的报告";
                        return;
                    }
                    bool yes = AppDialog.Confirm(dlg, s, "确认批量删除",
                        "将删除选中的 " + sel.Count + " 份报告，\n并同时删除收藏夹副本，不可恢复。", "删除", true);
                    if (!yes) return;
                    int ok = 0, fail = 0;
                    for (int i = 0; i < sel.Count; i++)
                    {
                        if (core.DeleteReport(sel[i])) { ok++; list.Remove(sel[i]); }
                        else fail++;
                    }
                    if (ok > 0)
                    {
                        anyDeleted = true; totalDeleted += ok; totalFailed += fail;
                        core.InvalidateReportCache();
                        rebuild();
                        tip.ForeColor = fail == 0 ? Color.FromArgb(110, 220, 160) : Color.FromArgb(248, 180, 100);
                        tip.Text = fail == 0 ? ("已删除 " + ok + " 份，列表已更新") : ("已删除 " + ok + " 份，失败 " + fail + " 份（文件可能被占用）");
                    }
                    else
                    {
                        totalFailed += fail;
                        tip.ForeColor = Color.FromArgb(248, 113, 113);
                        tip.Text = "删除失败：文件可能被其他程序占用";
                    }
                };
                dlg.KeyDown += delegate(object sender, KeyEventArgs e)
                {
                    if (e.KeyCode == Keys.Escape) { dlg.Close(); e.Handled = true; e.SuppressKeyPress = true; }
                };
                bottom.Controls.Add(bAll); bottom.Controls.Add(bNone); bottom.Controls.Add(bDel); bottom.Controls.Add(bCancel); bottom.Controls.Add(tip);
                dlg.Controls.Add(title); dlg.Controls.Add(countLbl); dlg.Controls.Add(body); dlg.Controls.Add(bottom);
                dlg.Shown += delegate { clb.Focus(); };
                dlg.ShowDialog(FindForm());
            }
            if (anyDeleted)
            {
                selectedIndex = -1; segActive = false; dragHandle = 0; hoverIndex = -1; hoverChart = -1;
                core.InvalidateReportCache();
                RefreshData(true);
                ShowStatus(totalFailed == 0 ? ("已删除报告：" + totalDeleted + " 份") : ("已删除 " + totalDeleted + " 份，失败 " + totalFailed + " 份"));
            }
        }

        Button MakeFlatButton(string text, float s, bool danger, bool primary)
        {
            Button b = new Button();
            b.Text = text;
            b.Font = UiDraw.Font(s, 10.2f, false);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.UseVisualStyleBackColor = false;
            b.TabStop = false;
            if (danger)
            {
                b.BackColor = Color.FromArgb(82, 30, 30);
                b.ForeColor = Color.FromArgb(255, 196, 196);
                b.FlatAppearance.BorderColor = Color.FromArgb(150, 70, 70);
            }
            else if (primary)
            {
                b.BackColor = Color.FromArgb(24, 54, 72);
                b.ForeColor = Theme.Cyan;
                b.FlatAppearance.BorderColor = Color.FromArgb(55, 110, 140);
            }
            else
            {
                b.BackColor = Theme.G(34);
                b.ForeColor = Theme.Text;
                b.FlatAppearance.BorderColor = Theme.G(75);
            }
            return b;
        }

        void OpenLibrarySettings()
        {
            using (ReportLibraryDialog dlg = new ReportLibraryDialog(scale, core))
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try { core.SaveConfig(); } catch { }
            try { core.ApplyConfigFromPanel(); } catch { }
            core.RunReportCleanup("settings");
            core.InvalidateReportCache();
            RefreshData(true);
            ShowStatus("报告库设置已保存：" + core.Cfg.ReportMaxCount + " 栏位 / " + core.Cfg.ReportRetentionDays + " 天");
        }

        // ---------------- v2.25: cancel monitoring current app ----------------
        void CancelMonitoringCurrent()
        {
            SessionReport r = CurrentReport;
            // v2.26: 优先取消当前正在监控的应用（即使报告页正在查看历史报告），避免点错把历史游戏加入忽略名单
            string activeApp = core.ActiveMonitoredApp;
            string appName = !string.IsNullOrEmpty(activeApp) ? activeApp : (r != null ? r.GameName : "");
            if (string.IsNullOrEmpty(appName)) { ShowStatus("没有可取消监控的应用"); return; }
            string norm;
            if (!core.CancelMonitoringApp(appName, out norm)) { ShowStatus("取消监控失败"); return; }
            ShowStatus("已取消监控 " + norm + "，以后不再自动监控（可在下拉菜单恢复）");
            RefreshData(true);
            Invalidate();
        }

        // ---------------- v2.23: favorites + trimmed report save ----------------
        void ToggleFavoriteCurrent()
        {
            SessionReport r = CurrentReport;
            if (r == null) { ShowStatus("没有可收藏的报告"); return; }
            string fp, fd;
            bool now = core.ToggleFavoriteReport(r, out fp, out fd);
            if (now) ShowStatus("★ 已加入收藏夹：" + Path.GetFileName(fp) + "（不会被自动清理）");
            else ShowStatus("已取消收藏");
            Invalidate();
        }

        void OpenTrimSaveDialog()
        {
            SessionReport r = CurrentReport;
            if (r == null || r.Samples == null || r.Samples.Count == 0) { ShowStatus("没有可裁切的报告数据"); return; }
            if (!SegmentPartial()) { ShowStatus("先在时间条上拖动两端选择片段，再点「裁切另存」"); return; }
            int a, b; GetSegRange(r, out a, out b);
            // v2.72: don't build a full trimmed report copy just to fill the dialog; the actual trim happens once on save
            double previewT0 = r.Samples[a].T, previewT1 = r.Samples[b].T;
            double previewSpan = Math.Max(0, previewT1 - previewT0);
            DateTime previewStart = r.StartTime.AddSeconds(previewT0);
            string defaultName = ReportWriter.Sanitize(r.GameName) + "_trim_" + previewStart.ToString("yyyyMMdd-HHmmss");
            string baseName = defaultName;
            bool alsoFav = false;
            using (Form dlg = new Form())
            {
                float s = scale > 0 ? scale : 1f;
                int W = (int)(540 * s), H = (int)(292 * s), M = (int)(20 * s), IW = W - 2 * M;
                using (Font fNorm = UiDraw.Font(s, 15f, false))
                using (Font fBold = UiDraw.Font(s, 15f, true))
                {
                    dlg.Text = "裁切并删除原报告";
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false; dlg.MinimizeBox = false;
                dlg.ShowInTaskbar = false;
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.BackColor = Theme.G(18);
                dlg.ForeColor = Theme.Text;
                dlg.Font = fNorm;
                dlg.ClientSize = new Size(W, H);
                Label l1 = new Label();
                l1.Text = "保留片段：" + ClockOf(r, r.Samples[a].T) + " – " + ClockOf(r, r.Samples[b].T) + "（" + PerformanceReportStore.DurationText(previewSpan) + "）";
                l1.AutoSize = false; l1.Location = new Point(M, (int)(14 * s)); l1.Size = new Size(IW, (int)(26 * s)); l1.ForeColor = Theme.Cyan; l1.Font = fNorm;
                dlg.Controls.Add(l1);
                Label l2 = new Label();
                l2.Text = "保存为裁切后的报告，并直接删除原报告（旧数据不保留）";
                l2.AutoSize = false; l2.Location = new Point(M, (int)(44 * s)); l2.Size = new Size(IW, (int)(24 * s)); l2.ForeColor = Theme.Muted; l2.Font = fNorm;
                dlg.Controls.Add(l2);
                Label l3 = new Label();
                l3.Text = "文件名（可修改）：";
                l3.AutoSize = false; l3.Location = new Point(M, (int)(80 * s)); l3.Size = new Size(IW, (int)(24 * s)); l3.ForeColor = Theme.Sub; l3.Font = fNorm;
                dlg.Controls.Add(l3);
                TextBox tb = new TextBox();
                tb.Text = defaultName;
                tb.Location = new Point(M, (int)(108 * s)); tb.Size = new Size(IW, (int)(32 * s));
                tb.Font = fNorm;
                tb.BackColor = Theme.G(27); tb.ForeColor = Theme.Text; tb.BorderStyle = BorderStyle.FixedSingle;
                dlg.Controls.Add(tb);
                CheckBox chk = new CheckBox();
                chk.Text = "同时加入收藏夹（★ 重要文件，不会被自动清理）";
                chk.AutoSize = false; chk.Location = new Point(M, (int)(152 * s)); chk.Size = new Size(IW, (int)(28 * s));
                chk.ForeColor = Theme.Amber; chk.BackColor = Color.Transparent; chk.Font = fNorm;
                dlg.Controls.Add(chk);
                Label l4 = new Label();
                l4.Text = "收藏夹位置：reports\\favorites";
                l4.AutoSize = false; l4.Location = new Point(M + (int)(20 * s), (int)(184 * s)); l4.Size = new Size(IW - (int)(20 * s), (int)(22 * s)); l4.ForeColor = Theme.Dim; l4.Font = fNorm;
                dlg.Controls.Add(l4);
                int bwOk = (int)(112 * s), bwCancel = (int)(96 * s), bh = (int)(36 * s), gap = (int)(12 * s);
                int by = H - M - bh;
                Button ok = new Button();
                ok.Text = "裁切并删除原报告"; ok.DialogResult = DialogResult.None;
                ok.Location = new Point(W - M - bwCancel - gap - bwOk, by); ok.Size = new Size(bwOk, bh);
                ok.Font = fBold;
                ok.FlatStyle = FlatStyle.Flat; ok.FlatAppearance.BorderColor = Theme.G(167);
                ok.BackColor = Theme.G(45); ok.ForeColor = Theme.Cyan;
                Button cancel = new Button();
                cancel.Text = "取消"; cancel.DialogResult = DialogResult.Cancel;
                cancel.Location = new Point(W - M - bwCancel, by); cancel.Size = new Size(bwCancel, bh);
                cancel.Font = fNorm;
                cancel.FlatStyle = FlatStyle.Flat; cancel.FlatAppearance.BorderColor = Theme.G(66);
                cancel.BackColor = Theme.G(27); cancel.ForeColor = Theme.Sub;
                ok.Click += delegate
                {
                    string v = (tb.Text ?? "").Trim();
                    if (v.Length == 0) { AppDialog.Info(dlg, scale, "裁切另存", "请输入文件名。"); return; }
                    baseName = v;
                    alsoFav = chk.Checked;
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };
                dlg.Controls.Add(ok); dlg.Controls.Add(cancel);
                dlg.AcceptButton = ok; dlg.CancelButton = cancel;
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
                }
            }
            string jp, hp, tp, fp;
            SessionReport saved = core.SaveTrimmedReport(r, a, b, baseName, alsoFav, out jp, out hp, out tp, out fp);
            if (saved == null) { ShowStatus("裁切另存失败，请检查报告目录"); return; }
            pendingSelectPath = jp;
            RefreshData(true); // v2.33: 后台刷新并在结果到达后自动选中另存的新报告
            ShowStatus("裁切完成，已删除原报告：" + Path.GetFileName(jp) + (alsoFav ? " · 已加入收藏夹" : ""));
            Invalidate();
        }

        void ShowStatus(string msg)
        {
            statusMsg = msg; statusUntil = NowMs() + 4200; Invalidate();
        }

        void DoExport()
        {
            SessionReport r = CurrentReport;
            if (r == null) { ShowStatus("没有可导出的报告"); return; }
            string p = core.ExportReportHtml(r);
            if (!string.IsNullOrEmpty(p)) ShowStatus("已导出 HTML: " + Path.GetFileName(p));
            else ShowStatus("导出失败，请检查报告目录");
        }

        void OpenMetricMenu(bool forChart, int chartIndex)
        {
            if (openMenu != null) { try { openMenu.Dispose(); } catch { } openMenu = null; }
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new ToolStripProfessionalRenderer(new ReportColorTable());
            menu.BackColor = Theme.G(20);
            menu.ForeColor = Theme.Text;
            menu.ShowImageMargin = false;
            menu.Font = UiDraw.Font(scale, 11f, false);
            for (int i = 0; i < ReportMetrics.All.Count; i++)
            {
                if (!MetricAvailable(i)) continue;
                MetricDef m = ReportMetrics.All[i];
                ToolStripMenuItem it = new ToolStripMenuItem(m.Title);
                it.ForeColor = Theme.Sub;
                it.BackColor = Theme.G(20);
                it.Tag = i;
                int chosen = i;
                it.Click += delegate
                {
                    if (forChart) chartMetrics[chartIndex] = chosen; else overviewMetric = chosen;
                    Invalidate();
                };
                menu.Items.Add(it);
            }
            openMenu = menu;
            menu.Show(Cursor.Position);
        }
    }
}


