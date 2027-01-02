using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace PerfHud
{
    public class StatsSummary
    {
        public int Frames;
        public double WallSeconds;      // first frame -> last frame
        public double RenderSeconds;    // sum of frame times
        public double AvgFps, AvgFtMs;
        public double Low1Fps, Low01Fps, MinFps, MaxFps;
        public double MaxFtMs;
        public int Over33, Over50;
    }

    public class FrameStats
    {
        const int MaxSamples = 2000000;
        readonly List<int> all = new List<int>(4096);
        public bool Truncated;
        public int Frames;
        public double SumUs;
        public int MinUs, MaxUs;
        public int Over33, Over50;
        public DateTime FirstFrame, LastFrame;
        public bool HasFrames { get { return Frames > 0; } }

        public void Add(int us)
        {
            if (us <= 0) return;
            if (us > 10000000) us = 10000000;
            DateTime now = DateTime.Now;
            Frames++;
            SumUs += us;
            if (Frames == 1) { MinUs = us; MaxUs = us; FirstFrame = now; }
            else { if (us < MinUs) MinUs = us; if (us > MaxUs) MaxUs = us; }
            if (us >= 33333) Over33++;
            if (us >= 50000) Over50++;
            LastFrame = now;
            if (all.Count < MaxSamples) all.Add(us); else Truncated = true;
        }

        public double InstantAvgFps { get { return (Frames > 0 && SumUs > 0) ? 1e6 * Frames / SumUs : 0; } }
        public double AvgFtMs { get { return (Frames > 0) ? SumUs / Frames / 1000.0 : 0; } }

        /// <summary>v2.70: 只统计 [fromFrame, toFrameExclusive) 这些原始帧的 1% / 0.1% Low，用于每秒采样点直接绘制。</summary>
        public double LowFpsRange(int fromFrame, int toFrameExclusive, double pctPercent)
        {
            int n = all.Count;
            int lo = Math.Max(0, fromFrame);
            int hi = Math.Min(n, toFrameExclusive);
            int cnt = hi - lo;
            if (cnt <= 0) return double.NaN;
            int[] a = new int[cnt];
            all.CopyTo(lo, a, 0, cnt);
            Array.Sort(a);
            return LowFps(a, pctPercent);
        }

        /// <summary>v2.77: 0.1% Low 提高敏感度——取最慢 0.1% 帧中最极端的 0.05% 部分，掉帧/瞬时卡顿更明显。</summary>
        public static double EffectiveLowPct(double pct)
        {
            if (pct >= 0.0005 && pct <= 0.0015) return pct * 0.5;
            return pct;
        }

        public static double LowFps(int[] sortedAsc, double pct)
        {
            int n = sortedAsc.Length;
            if (n == 0) return double.NaN;
            pct = EffectiveLowPct(pct);
            int k = (int)Math.Ceiling(n * pct / 100.0);
            if (k < 1) k = 1;
            if (k > n) k = n;
            double sum = 0;
            for (int i = n - k; i < n; i++) sum += sortedAsc[i];
            return 1e6 * k / sum;
        }

        public StatsSummary Summarize()
        {
            StatsSummary s = new StatsSummary();
            s.Frames = Frames;
            if (Frames == 0) return s;
            s.RenderSeconds = SumUs / 1e6;
            s.WallSeconds = Math.Max(0, (LastFrame - FirstFrame).TotalSeconds);
            s.AvgFps = 1e6 * Frames / SumUs;
            s.AvgFtMs = SumUs / Frames / 1000.0;
            s.MaxFtMs = MaxUs / 1000.0;
            s.MinFps = MaxUs > 0 ? 1e6 / MaxUs : 0;
            s.MaxFps = MinUs > 0 ? 1e6 / MinUs : 0;
            s.Over33 = Over33; s.Over50 = Over50;
            int[] sorted = all.ToArray();
            Array.Sort(sorted);
            s.Low1Fps = LowFps(sorted, 1.0);
            s.Low01Fps = LowFps(sorted, 0.1);
            return s;
        }

        /// <summary>最高帧率按 1 秒统计样本取最大值，忽略帧生成/启动瞬间的亚毫秒单帧毛刺。</summary>
        public static double SampleMaxFps(List<ReportSample> samples)
        {
            double max = 0;
            if (samples == null) return max;
            for (int i = 0; i < samples.Count; i++)
            {
                ReportSample s = samples[i];
                if (s != null && s.Fps > max) max = s.Fps;
            }
            return max;
        }

        public void WriteCsv(string path)
        {
            using (StreamWriter sw = new StreamWriter(path, false, new UTF8Encoding(false), 1 << 16))
            {
                sw.WriteLine("frame,frametime_ms");
                for (int i = 0; i < all.Count; i++)
                {
                    sw.Write(i + 1);
                    sw.Write(',');
                    sw.WriteLine((all[i] / 1000.0).ToString("F3", CultureInfo.InvariantCulture));
                }
            }
        }
    }

    public class RollingWindow
    {
        readonly int[] ring = new int[65536];
        int count, pos, version;
        int cachedVer = -1;
        double cachedLow1, cachedLow01;
        public void Clear() { count = 0; pos = 0; version++; }
        public void Add(int us)
        {
            if (us <= 0) return;
            ring[pos] = us;
            pos = (pos + 1) & 65535;
            if (count < 65536) count++;
            version++;
        }
        int[] Copy()
        {
            int[] a = new int[count];
            if (count < 65536) Array.Copy(ring, 0, a, 0, count);
            else
            {
                int tail = 65536 - pos;
                Array.Copy(ring, pos, a, 0, tail);
                Array.Copy(ring, 0, a, tail, pos);
            }
            return a;
        }
        public double LowFps(double pct)
        {
            if (count == 0) return double.NaN;
            int[] a = Copy();
            Array.Sort(a);
            return FrameStats.LowFps(a, pct);
        }
        /// <summary>v2.61: 只统计最近 windowUs 微秒内的帧，再算 Low，实时读数不再被整场历史钉死。</summary>
        public double LowWindow(double pct, long windowUs)
        {
            if (count == 0 || windowUs <= 0) return double.NaN;
            int take = 0; long sum = 0;
            for (int i = 0; i < count; i++)
            {
                int idx = (pos - 1 - i) & 65535;
                int us = ring[idx];
                if (us <= 0) continue;
                take++; sum += us;
                if (sum >= windowUs) break;
            }
            if (take == 0) return double.NaN;
            int[] a = new int[take];
            for (int i = 0; i < take; i++) a[take - 1 - i] = ring[(pos - 1 - i) & 65535];
            Array.Sort(a);
            return FrameStats.LowFps(a, pct);
        }
        /// <summary>v2.52: sort once for both 1% Low and 0.1% Low, and reuse cache when no new frames arrived.</summary>
        public void LowPair(double pct1, double pct01, out double low1, out double low01)
        {
            if (count == 0) { low1 = double.NaN; low01 = double.NaN; return; }
            if (cachedVer != version)
            {
                int[] a = Copy();
                Array.Sort(a);
                cachedLow1 = FrameStats.LowFps(a, pct1);
                cachedLow01 = FrameStats.LowFps(a, pct01);
                cachedVer = version;
            }
            low1 = cachedLow1; low01 = cachedLow01;
        }
        /// <summary>Copies up to max most recent samples (oldest first). Returns count copied.</summary>
        public int Recent(int[] dest, int max)
        {
            int n = Math.Min(count, Math.Min(max, dest.Length));
            for (int i = 0; i < n; i++)
            {
                int idx = (pos - n + i) & 65535;
                dest[i] = ring[idx];
            }
            return n;
        }
        /// <summary>v2.54: 按最近 windowUs 微秒内的真实帧时间和计算 FPS（等同 RTSS/Afterburner 的 1 秒帧率窗口，
        /// 不受轮询步进和墙钟抖动影响）。</summary>
        public double AvgFpsWindow(int windowUs)
        {
            if (count == 0 || windowUs <= 0) return double.NaN;
            long sum = 0;
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                int idx = (pos - 1 - i) & 65535;
                int us = ring[idx];
                if (us <= 0) continue;
                sum += us; n++;
                if (sum >= windowUs) break;
            }
            if (n == 0 || sum <= 0) return double.NaN;
            return 1e6 * n / sum;
        }
        public double AvgFps()
        {
            if (count == 0) return double.NaN;
            double sum = 0;
            for (int i = 0; i < count; i++) sum += ring[i];
            return 1e6 * count / sum;
        }
    }

    public class LiveView
    {
        public double InstantFps, AvgFps, Low1Fps, Low01Fps, AvgFtMs;
        public double ProcMemMb = double.NaN; // foreground game working set (MB)
        public double SessionSeconds = 0;     // current game session runtime (s)
        public int Frames;
    }

    public class GameSession
    {
        public int Pid;
        public string GameName;
        public DateTime StartTime;
        public bool ChartCapture = true;   // v2.22: per-game 图像数据采集 switch (1 Hz samples / csv / html charts)
        public FrameStats Stats = new FrameStats();
        public int ResolutionX, ResolutionY;
        public readonly List<ReportSample> Samples = new List<ReportSample>();
    }

    public static class ReportWriter
    {
        public static string Sanitize(string name)
        {
            if (string.IsNullOrEmpty(name)) name = "game";
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4);
            char[] bad = Path.GetInvalidFileNameChars();
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < name.Length; i++) sb.Append(Array.IndexOf(bad, name[i]) >= 0 ? '_' : name[i]);
            return sb.ToString();
        }

        /// <summary>Writes .txt report (+ optional .csv frametime log, timeline JSON and HTML dashboard). Returns txt path or null.</summary>
        public static string Save(GameSession ses, Snapshot snapshot, bool writeCsv, string reportDir, out string csvPath, out string jsonPath, out string htmlPath, string note)
        {
            csvPath = null; jsonPath = null; htmlPath = null;
            if (ses == null || ses.Stats == null || ses.Stats.Frames < 10) return null;
            string partialDir = null, partialBase = null;
            try
            {
                Directory.CreateDirectory(reportDir);
                StatsSummary s = ses.Stats.Summarize();
                double sampleMax = FrameStats.SampleMaxFps(PerformanceReportStore.SmoothSamples(ses.Samples));
                if (sampleMax > 0) s.MaxFps = sampleMax;
                string stamp = ses.StartTime.ToString("yyyyMMdd-HHmmss");
                string baseName = UniqueBaseName(reportDir, Sanitize(ses.GameName) + "_" + stamp);
                partialDir = reportDir; partialBase = baseName;
                string txt = Path.Combine(reportDir, baseName + ".txt");
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("PerfHUD 帧数统计报告");
                sb.AppendLine("========================");
                sb.AppendLine("程序/游戏 : " + ses.GameName + "  (PID " + ses.Pid + ")");
                sb.AppendLine("开始时间  : " + ses.StartTime.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("结束时间  : " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                if (!string.IsNullOrEmpty(note)) sb.AppendLine("备注      : " + note);
                sb.AppendLine();
                sb.AppendLine("帧数(样本)        : " + s.Frames + (ses.Stats.Truncated ? " (已采样, 明细超出上限被截断)" : ""));
                sb.AppendLine("帧时间累计        : " + s.RenderSeconds.ToString("F2", CultureInfo.InvariantCulture) + " s");
                sb.AppendLine("墙钟跨度          : " + s.WallSeconds.ToString("F2", CultureInfo.InvariantCulture) + " s");
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "平均帧率(AVG)     : {0:F1} FPS   平均帧时间 {1:F2} ms", s.AvgFps, s.AvgFtMs));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "1% Low            : {0:F1} FPS  (最慢 1% 帧的平均帧率)", s.Low1Fps));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "0.1% Low          : {0:F1} FPS  (最慢 0.1% 帧的平均帧率)", s.Low01Fps));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "最低瞬时帧率      : {0:F1} FPS  (最长帧 {1:F2} ms)", s.MinFps, s.MaxFtMs));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "最高瞬时帧率      : {0:F1} FPS", s.MaxFps));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, ">=33.3ms 帧数     : {0}  ({1:F2}%)", s.Over33, s.Frames > 0 ? 100.0 * s.Over33 / s.Frames : 0));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, ">=50ms 卡顿帧数   : {0}  ({1:F2}%)", s.Over50, s.Frames > 0 ? 100.0 * s.Over50 / s.Frames : 0));
                bool chart = ses.ChartCapture || (ses.Samples != null && ses.Samples.Count > 0); // v3.01: 以实际是否采集到样本为准
                if (!chart) sb.AppendLine("备注      : 该游戏已关闭图像数据采集（仅记录基础帧率统计）");
                File.WriteAllText(txt, sb.ToString(), new UTF8Encoding(true));
                bool ok = true;
                if (writeCsv && chart)
                {
                    csvPath = Path.Combine(reportDir, baseName + ".csv");
                    ses.Stats.WriteCsv(csvPath);
                    if (!File.Exists(csvPath) || new FileInfo(csvPath).Length <= 0) ok = false;
                }
                if (ok)
                {
                    try { PerformanceReportStore.WriteReportFiles(ses, snapshot, reportDir, baseName, out jsonPath, out htmlPath); }
                    catch { ok = false; }
                }
                if (!ok)
                {
                    CleanupPartial(reportDir, baseName);
                    csvPath = jsonPath = htmlPath = null;
                    return null;
                }
                return txt;
            }
            catch
            {
                if (partialDir != null && partialBase != null) CleanupPartial(partialDir, partialBase);
                csvPath = jsonPath = htmlPath = null;
                return null;
            }
        }

        static string UniqueBaseName(string dir, string baseName)
        {
            string cand = baseName; int n = 2;
            while (HasAny(dir, cand)) cand = baseName + "_" + (n++);
            return cand;
        }

        static bool HasAny(string dir, string baseName)
        {
            try
            {
                string[] exts = new string[] { ".json", ".txt", ".csv", ".html" };
                for (int i = 0; i < exts.Length; i++)
                    if (File.Exists(Path.Combine(dir, baseName + exts[i]))) return true;
            }
            catch { }
            return false;
        }

        static void CleanupPartial(string dir, string baseName)
        {
            try
            {
                string[] exts = new string[] { ".json", ".txt", ".csv", ".html" };
                for (int i = 0; i < exts.Length; i++)
                {
                    string f = Path.Combine(dir, baseName + exts[i]);
                    try { if (File.Exists(f)) File.Delete(f); } catch { }
                }
            }
            catch { }
        }
    }
}
