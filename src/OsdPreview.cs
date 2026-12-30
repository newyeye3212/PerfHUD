using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace PerfHud
{
    /// <summary>Modeless OSD appearance preview: renders the real configured rows (order, names, colors, scale) over a simulated game frame.</summary>
    public class OsdPreviewForm : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        const int WM_NCLBUTTONDOWN = 0xA1, HTCAPTION = 2;

        readonly PerfHudCore core;
        readonly float scale;
        readonly float dpi;
        readonly float initW = 760f, initH = 620f;
        float VW { get { return Math.Max(360f, ClientSize.Width / scale); } }
        float VH { get { return Math.Max(240f, ClientSize.Height / scale); } }
        List<OsdPreviewLine> rows = new List<OsdPreviewLine>();
        bool demoData;
        System.Windows.Forms.Timer timer;
        bool hoverPin, hoverClose, hoverBreak, hoverBlank, hoverMonitor;
        RectangleF[] rowRects = new RectangleF[0];
        RectangleF[] deleteRects = new RectangleF[0];
        int hoverRow = -1;
        bool hoverDelete;
        string dragRowId;
        string pendingDragId;
        float dragStartY;
        bool dragActive;
        int selectedRow = -1;
        int hoverAction = -1;
        RectangleF actionBarRect = RectangleF.Empty;
        RectangleF[] actionRects = new RectangleF[0];
        string[] actionKinds = new string[0];
        string[] actionLabels = new string[0];
        float lastLineTop, lastLineH;
        int lastRowCount;
        float[] graphSamples = new float[0];
        int graphCount;
        float graphMaxMs = 50f;
        int graphColsUsed = 64;

        public OsdPreviewForm(PerfHudCore core)
        {
            this.core = core;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = Math.Max(1f, g.DpiX / 96f);
            scale = dpi;
            Text = "OSD 预览窗";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = Theme.Bg;
            Font = UiDraw.Font(scale, 12f, false);
            ClientSize = new Size((int)Math.Round(initW * scale), (int)Math.Round(initH * scale));
            MinimumSize = new Size((int)Math.Round(480 * scale), (int)Math.Round(320 * scale));
            RefreshPreview();
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 200;
            timer.Tick += delegate { if (!IsDisposed) RefreshPreview(); };
            timer.Start();
            KeyDown += delegate(object o, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Escape) return;
                if (selectedRow >= 0) { selectedRow = -1; actionRects = new RectangleF[0]; Invalidate(); }
                else Close();
            };
        }

        float S(float v) { return v * scale; }
        RectangleF R(float x, float y, float w, float h) { return new RectangleF(x * scale, y * scale, w * scale, h * scale); }
        static bool In(RectangleF lr, float mx, float my) { return mx >= lr.X && mx <= lr.Right && my >= lr.Y && my <= lr.Bottom; }
        RectangleF PinRect() { return new RectangleF(VW - 152, 8, 78, 28); }
        RectangleF BreakRect() { return new RectangleF(VW - 264, 8, 100, 28); }
        RectangleF BlankRect() { return new RectangleF(VW - 388, 8, 112, 28); }
        RectangleF MonitorRect() { return new RectangleF(128, 8, Math.Max(80, Math.Min(230, BlankRect().X - 136)), 28); }
        RectangleF CloseRect() { return new RectangleF(VW - 42, 8, 28, 28); }
        RectangleF ContentRect() { return new RectangleF(12, 46, VW - 24, VH - 58); }
        RectangleF MonitorScreenRect(RectangleF content, Screen mon)
        {
            float inset = 6f;
            float aw = Math.Max(40f, content.Width - inset * 2f);
            float ah = Math.Max(40f, content.Height - inset * 2f);
            float aspect = mon.Bounds.Width / (float)Math.Max(1, mon.Bounds.Height);
            float w = aw, h = w / aspect;
            if (h > ah) { h = ah; w = h * aspect; }
            float x = content.X + (content.Width - w) / 2f;
            float y = content.Y + (content.Height - h) / 2f;
            return new RectangleF(x, y, w, h);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && timer != null) { try { timer.Stop(); timer.Dispose(); } catch { } }
            base.Dispose(disposing);
        }

        public void RefreshPreview()
        {
            try { rows = BuildLines(out demoData); } catch { rows = new List<OsdPreviewLine>(); }
            if (selectedRow >= rows.Count) selectedRow = rows.Count - 1;
            if (selectedRow >= 0 && (string.IsNullOrEmpty(rows[selectedRow].RowId))) selectedRow = -1;
            deleteRects = new RectangleF[0];
            actionRects = new RectangleF[0];
            actionKinds = new string[0];
            actionLabels = new string[0];
            actionBarRect = RectangleF.Empty;
            Invalidate();
        }

        static Color HexColor(string hex, Color fallback)
        {
            try
            {
                if (string.IsNullOrEmpty(hex)) return fallback;
                string h = hex.Trim().TrimStart('#');
                int v = int.Parse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                if (h.Length <= 6) return Color.FromArgb(255, (v >> 16) & 255, (v >> 8) & 255, v & 255);
                int a = (v >> 24) & 255;
                if (a <= 0) a = 1;
                return Color.FromArgb(a, (v >> 16) & 255, (v >> 8) & 255, v & 255);
            }
            catch { return fallback; }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0084) // WM_NCHITTEST: borderless move + resize
            {
                base.WndProc(ref m);
                try
                {
                    long lp = m.LParam.ToInt64();
                    int sx = (short)(lp & 0xFFFF), sy = (short)((lp >> 16) & 0xFFFF);
                    Point cp = PointToClient(new Point(sx, sy));
                    int b = Math.Max(5, (int)Math.Round(7f * scale));
                    bool left = cp.X < b, right = cp.X >= Width - b, top = cp.Y < b, bottom = cp.Y >= Height - b;
                    int ht = 0;
                    if (top && left) ht = 13; else if (top && right) ht = 14; else if (bottom && left) ht = 16; else if (bottom && right) ht = 17;
                    else if (left) ht = 10; else if (right) ht = 11; else if (top) ht = 12; else if (bottom) ht = 15;
                    if (ht != 0) { m.Result = (IntPtr)ht; return; }
                    float mx = cp.X / scale, my = cp.Y / scale;
                    bool onBtn = In(PinRect(), mx, my) || In(CloseRect(), mx, my) || In(BreakRect(), mx, my) || In(BlankRect(), mx, my) || In(MonitorRect(), mx, my);
                    if (!onBtn && my >= 0 && my <= 44f) { m.Result = (IntPtr)2; return; } // HTCAPTION
                }
                catch { }
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }

        List<OsdPreviewLine> BuildLines(out bool demo)
        {
            Config c = core.Cfg;
            RowCatalog.Normalize(c);
            Snapshot snap = core.CurrentSnapshot;
            LiveView lv = core.Live;
            demo = !(lv != null && lv.Frames > 0);
            RollingWindow rw = new RollingWindow();
            if (demo)
            {
                lv = new LiveView();
                lv.Frames = 1000;
                lv.InstantFps = 132; lv.AvgFps = 128; lv.Low1Fps = 86; lv.Low01Fps = 71;
                lv.AvgFtMs = 7.4; lv.ProcMemMb = 5120; lv.SessionSeconds = 492;
                for (int i = 0; i < 640; i++)
                {
                    int us = 6800 + (int)(Math.Sin(i * 0.47) * 1100 + Math.Sin(i * 0.13) * 1700);
                    if (i % 23 == 0) us += 7200;
                    if (i % 97 == 0) us += 4800;
                    if (us > 100) rw.Add(us);
                }
            }
            else
            {
                float[] tmp = new float[1024];
                int n = core.CopyRecentFrameSamples(tmp, tmp.Length);
                for (int i = 0; i < n; i++)
                {
                    int us = (int)Math.Round(tmp[i] * 1000f);
                    if (us > 100) rw.Add(us);
                }
            }
            graphMaxMs = Math.Max(5f, c.GraphMaxMs);
            int[] gbuf = new int[1024];
            int gn = rw.Recent(gbuf, gbuf.Length);
            graphSamples = new float[gn];
            for (int i = 0; i < gn; i++) graphSamples[i] = gbuf[i] / 1000f;
            graphCount = gn;
            List<OsdPreviewLine> lines = new List<OsdPreviewLine>();
            List<string> plain = new List<string>();
            try { OsdGraphLayout gl = new OsdGraphLayout(); OsdComposer.ComposeRowsNew(c, snap, lv, rw, plain, lines, gl, c.SmoothGraph); graphColsUsed = gl.Found ? gl.WidthCols : Math.Max(8, Math.Min(120, c.GraphWidthChars)); } catch { }
            if (lines.Count == 0)
            {
                OsdPreviewLine pl = new OsdPreviewLine();
                pl.Label = "FPS    "; pl.Value = " 132 FPS"; pl.ColorHex = "9CF06E";
                lines.Add(pl);
            }
            return lines;
        }

        static string AnchorLabel(Config c)
        {
            string a = (c.Anchor ?? "TR").ToUpperInvariant();
            if (a == "TL") return "位置：左上角";
            if (a == "BL") return "位置：左下角";
            if (a == "BR") return "位置：右下角";
            if (a == "CUSTOM") return "位置：自定义 (" + c.PosX + ", " + c.PosY + ")";
            return "位置：右上角";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Config c = core.Cfg;
            int pct = c.OsdScalePct; if (pct < 50) pct = 50; if (pct > 600) pct = 600;
            g.Clear(Theme.Bg);
            // window frame
            RectangleF all = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            UiDraw.DrawRound(g, all, S(10), Color.FromArgb(61, 61, 61), Math.Max(1f, scale));
            // top bar
            using (LinearGradientBrush tb = new LinearGradientBrush(R(0, 0, VW, 44), Color.FromArgb(25, 25, 25), Color.FromArgb(16, 16, 16), 0f))
                g.FillRectangle(tb, R(1, 1, VW - 2, 43));
            using (Pen ln = new Pen(Color.FromArgb(36, 36, 36), Math.Max(1f, scale)))
                g.DrawLine(ln, S(1), S(44), S(VW - 1), S(44));
            using (LinearGradientBrush acc = new LinearGradientBrush(R(14, 10, 3.5f, 24), Theme.Cyan, Theme.Violet, 90f))
                g.FillRectangle(acc, R(14, 10, 3.5f, 24));
            using (Font tf = UiDraw.Font(scale, 14f, true))
            using (SolidBrush tb = new SolidBrush(Theme.Text))
                g.DrawString("OSD 预览窗", tf, tb, S(26), S(8));
            // monitor selector (multi-monitor: each screen can host the desktop OSD + preview)
            RectangleF mr = MonitorRect();
            RectangleF mrPx = R(mr.X, mr.Y, mr.Width, mr.Height);
            UiDraw.FillRound(g, mrPx, S(7), hoverMonitor ? Color.FromArgb(36, 36, 36) : Color.FromArgb(27, 27, 27));
            UiDraw.DrawRound(g, mrPx, S(7), hoverMonitor ? Color.FromArgb(124, 124, 124) : Color.FromArgb(58, 58, 58), Math.Max(1f, scale));
            Screen curMon = DisplayUtil.Resolve(c.OsdMonitor);
            string monText = DisplayUtil.ShortLabel(c.OsdMonitor) + " · " + curMon.Bounds.Width + "×" + curMon.Bounds.Height + " ▾";
            using (Font mf = UiDraw.Font(scale, 10f, false))
            using (StringFormat msf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (SolidBrush mb = new SolidBrush(hoverMonitor ? Theme.Cyan : Theme.Sub))
                g.DrawString(monText, mf, mb, new RectangleF(S(mr.X + 9), S(mr.Y + 5), S(mr.Width - 16), S(18)), msf);
            // add-options button (opens a grouped menu of disabled OSD items + blank line)
            RectangleF blk = BlankRect();
            RectangleF blkPx = R(blk.X, blk.Y, blk.Width, blk.Height);
            UiDraw.FillRound(g, blkPx, S(7), hoverBlank ? Color.FromArgb(36, 36, 36) : Color.FromArgb(27, 27, 27));
            UiDraw.DrawRound(g, blkPx, S(7), hoverBlank ? Color.FromArgb(124, 124, 124) : Color.FromArgb(58, 58, 58), Math.Max(1f, scale));
            using (Font bf = UiDraw.Font(scale, 10f, false))
            using (SolidBrush bb = new SolidBrush(hoverBlank ? Theme.Cyan : Theme.Sub))
                g.DrawString("＋ 添加选项", bf, bb, S(blk.X + 10), S(blk.Y + 5));
            // line-break button (opens CPU/GPU compact-row break dialog)
            RectangleF bk = BreakRect();
            RectangleF bkPx = R(bk.X, bk.Y, bk.Width, bk.Height);
            UiDraw.FillRound(g, bkPx, S(7), hoverBreak ? Color.FromArgb(36, 36, 36) : Color.FromArgb(27, 27, 27));
            UiDraw.DrawRound(g, bkPx, S(7), hoverBreak ? Color.FromArgb(124, 124, 124) : Color.FromArgb(58, 58, 58), Math.Max(1f, scale));
            using (Font bf = UiDraw.Font(scale, 10f, false))
            using (SolidBrush bb = new SolidBrush(hoverBreak ? Theme.Cyan : Theme.Sub))
                g.DrawString("≡ 分行…", bf, bb, S(bk.X + 12), S(bk.Y + 5));
            // pin button
            RectangleF pin = PinRect();
            bool pinned = TopMost;
            RectangleF pinPx = R(pin.X, pin.Y, pin.Width, pin.Height);
            UiDraw.FillRound(g, pinPx, S(7), pinned ? Color.FromArgb(45, 45, 45) : (hoverPin ? Color.FromArgb(36, 36, 36) : Color.FromArgb(27, 27, 27)));
            UiDraw.DrawRound(g, pinPx, S(7), pinned ? Color.FromArgb(124, 124, 124) : Color.FromArgb(58, 58, 58), Math.Max(1f, scale));
            using (Font pf = UiDraw.Font(scale, 10f, pinned))
            using (SolidBrush pb = new SolidBrush(pinned ? Theme.Cyan : Theme.Sub))
                g.DrawString(pinned ? "● 已置顶" : "○ 置顶", pf, pb, S(pin.X + 10), S(pin.Y + 5));
            // close button
            RectangleF cr = CloseRect();
            if (hoverClose) UiDraw.FillRound(g, R(cr.X, cr.Y, cr.Width, cr.Height), S(7), Color.FromArgb(66, 66, 66));
            using (Pen cp = new Pen(hoverClose ? Color.FromArgb(224, 224, 224) : Theme.Muted, 1.5f * scale))
            {
                float cx = S(cr.X + cr.Width / 2f), cy = S(cr.Y + cr.Height / 2f), d = 4.2f * scale;
                g.DrawLine(cp, cx - d, cy - d, cx + d, cy + d);
                g.DrawLine(cp, cx + d, cy - d, cx - d, cy + d);
            }

            RectangleF content = ContentRect();
            RectangleF cpx = R(content.X, content.Y, content.Width, content.Height);
            RectangleF sr = MonitorScreenRect(content, curMon);
            RectangleF spx = R(sr.X, sr.Y, sr.Width, sr.Height);
            using (GraphicsPath clip = UiDraw.Round(cpx, S(8)))
            {
                g.SetClip(clip);
                using (SolidBrush matte = new SolidBrush(Color.FromArgb(10, 10, 10))) g.FillRectangle(matte, cpx);
                GraphicsState saved = g.Save();
                using (GraphicsPath mclip = UiDraw.Round(spx, S(5))) g.SetClip(mclip, CombineMode.Intersect);
                using (LinearGradientBrush bg = new LinearGradientBrush(spx, Color.FromArgb(58, 58, 58), Color.FromArgb(17, 17, 17), 62f))
                    g.FillRectangle(bg, spx);
                // stylised game frame: hills + light shafts + subtle grid (fitted to selected monitor aspect ratio)
                using (SolidBrush hill = new SolidBrush(Color.FromArgb(36, 36, 36)))
                {
                    PointF[] pts = new PointF[] {
                        new PointF(spx.Left, spx.Bottom), new PointF(spx.Left, spx.Bottom - spx.Height * 0.24f),
                        new PointF(spx.Left + spx.Width * 0.24f, spx.Bottom - spx.Height * 0.38f),
                        new PointF(spx.Left + spx.Width * 0.50f, spx.Bottom - spx.Height * 0.26f),
                        new PointF(spx.Left + spx.Width * 0.78f, spx.Bottom - spx.Height * 0.44f),
                        new PointF(spx.Right, spx.Bottom - spx.Height * 0.30f), new PointF(spx.Right, spx.Bottom) };
                    g.FillPolygon(hill, pts);
                }
                using (SolidBrush glow = new SolidBrush(Color.FromArgb(18, 179, 179, 179)))
                {
                    PointF[] gl = new PointF[] {
                        new PointF(spx.Left + spx.Width * 0.58f, spx.Top), new PointF(spx.Left + spx.Width * 0.72f, spx.Top),
                        new PointF(spx.Left + spx.Width * 0.42f, spx.Bottom), new PointF(spx.Left + spx.Width * 0.24f, spx.Bottom) };
                    g.FillPolygon(glow, gl);
                }
                using (Pen gp = new Pen(Color.FromArgb(12, 255, 255, 255), Math.Max(1f, scale)))
                {
                    for (int i = 1; i < 4; i++) g.DrawLine(gp, spx.Left, spx.Top + spx.Height * i / 4f, spx.Right, spx.Top + spx.Height * i / 4f);
                    for (int i = 1; i < 6; i++) g.DrawLine(gp, spx.Left + spx.Width * i / 6f, spx.Top, spx.Left + spx.Width * i / 6f, spx.Bottom);
                }
                // simulated game HUD text at bottom-left
                using (Font hf = UiDraw.Mono(scale, 10f, false))
                using (SolidBrush hb = new SolidBrush(Color.FromArgb(70, 210, 210, 210)))
                    g.DrawString("SIMULATED GAME VIEW", hf, hb, S(sr.X + 14), S(sr.Bottom - 22));

                if (rows.Count == 0)
                {
                    rowRects = new RectangleF[0];
                    deleteRects = new RectangleF[0];
                    actionRects = new RectangleF[0];
                    using (Font ef = UiDraw.Font(scale, 13f, false))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    using (SolidBrush eb = new SolidBrush(Color.FromArgb(180, 207, 207, 207)))
                        g.DrawString("当前没有任何启用的 OSD 行\r\n请在左侧页面勾选要显示的监控项", ef, eb, spx, sf);
                }
                else
                {
                    // compute real RTSS-like text block size (physical 4K metrics -> logical units) and fit into selected monitor viewport
                    int maxLen = 12;
                    for (int i = 0; i < rows.Count; i++)
                    {
                        int len = (rows[i].Label ?? "").Length + (rows[i].Value ?? "").Length;
                        if (len > maxLen) maxLen = len;
                    }
                    double pctD = pct / 100.0;
                    float lineH = (float)(10.4 * pctD / dpi);
                    float charW = (float)(6.0 * pctD / dpi);
                    float blockW = maxLen * charW + 10f;
                    float blockH = rows.Count * lineH + 8f;
                    // fixed preview zoom calibrated so 200% / 40 rows fills the viewport; relative size stays visible across 50%-600%
                    float refH = 40f * (float)(10.4 * 2.0 / dpi);
                    float viewScale = (sr.Height * 0.92f) / Math.Max(1f, refH);
                    if (viewScale > 1f) viewScale = 1f;
                    float fitH = (sr.Height * 0.90f) / Math.Max(1f, blockH);
                    float fitW = (sr.Width * 0.90f) / Math.Max(1f, blockW);
                    float fit = Math.Min(viewScale, Math.Min(fitH, fitW));
                    if (fit > 2.2f) fit = 2.2f;
                    if (fit < 0.08f) fit = 0.08f;
                    float lineHL = lineH * fit;
                    float charWL = charW * fit;
                    float bw = blockW * fit, bh = blockH * fit;
                    float bx, by;
                    string a = (c.Anchor ?? "TR").ToUpperInvariant();
                    float margin = 16f;
                    if (a == "TL") { bx = sr.X + margin; by = sr.Y + margin; }
                    else if (a == "BL") { bx = sr.X + margin; by = sr.Bottom - margin - bh; }
                    else if (a == "BR") { bx = sr.Right - margin - bw; by = sr.Bottom - margin - bh; }
                    else if (a == "CUSTOM")
                    {
                        Rectangle mb = curMon.Bounds;
                        float sw = mb.Width, sh = mb.Height;
                        float fx = sw > 0 ? Math.Max(0f, Math.Min(1f, (c.PosX - mb.Left) / sw)) : 0f;
                        float fy = sh > 0 ? Math.Max(0f, Math.Min(1f, (c.PosY - mb.Top) / sh)) : 0f;
                        bx = sr.X + margin + (sr.Width - margin * 2 - bw) * fx;
                        by = sr.Y + margin + (sr.Height - margin * 2 - bh) * fy;
                    }
                    else { bx = sr.Right - margin - bw; by = sr.Y + margin; }
                    if (bx < sr.X + 4) bx = sr.X + 4;
                    if (by < sr.Y + 4) by = sr.Y + 4;
                    if (bx + bw > sr.Right - 4) bx = Math.Max(sr.X + 4, sr.Right - 4 - bw);
                    if (by + bh > sr.Bottom - 4) by = Math.Max(sr.Y + 4, sr.Bottom - 4 - bh);
                    // faint drop shadow backdrop behind OSD block (RTSS text has dark outline only; subtle vignette improves readability)
                    using (SolidBrush sh = new SolidBrush(Color.FromArgb(70, 6, 6, 6)))
                        g.FillRectangle(sh, S(bx - 4), S(by - 4), S(bw + 8), S(bh + 8));
                    float fontPx = Math.Max(4f, lineHL * 0.94f * scale);
                    using (Font f = new Font("Consolas", fontPx, FontStyle.Regular, GraphicsUnit.Pixel))
                    {
                        float cwPx = g.MeasureString("MMMMMMMMMM", f, 10000, StringFormat.GenericTypographic).Width / 10f;
                        float cwLogical = cwPx / scale;
                        float y0 = by + 4f * fit;
                        lastLineTop = y0; lastLineH = lineHL; lastRowCount = rows.Count;
                        RectangleF[] tmpRects = new RectangleF[rows.Count];
                        RectangleF[] tmpDelRects = new RectangleF[rows.Count];
                        int drawn = 0;
                        int firstGraph = -1, graphRows = 0;
                        for (int gi2 = 0; gi2 < rows.Count; gi2++)
                        {
                            if (rows[gi2].RowId == "graph")
                            {
                                if (firstGraph < 0) firstGraph = gi2;
                                graphRows++;
                            }
                        }
                        for (int i = 0; i < rows.Count; i++)
                        {
                            OsdPreviewLine pl = rows[i];
                            string label = pl.Label ?? "";
                            string value = pl.Value ?? "";
                            float ly = y0 + i * lineHL;
                            if (ly + lineHL > sr.Bottom + 2) break;
                            RectangleF lineRect = new RectangleF(sr.X, ly, sr.Width, lineHL);
                            tmpRects[i] = lineRect;
                            drawn = i + 1;
                            bool dragLine = dragRowId != null && pl.RowId == dragRowId;
                            bool hovLine = dragRowId == null && hoverRow == i && !string.IsNullOrEmpty(pl.RowId);
                            bool selLine = selectedRow == i && !string.IsNullOrEmpty(pl.RowId);
                            if (dragLine || hovLine || selLine)
                            {
                                int alpha = dragLine ? 46 : (selLine ? 58 : 32);
                                using (SolidBrush hb = new SolidBrush(Color.FromArgb(alpha, 199, 199, 199)))
                                    g.FillRectangle(hb, S(lineRect.X + 2), S(ly), S(lineRect.Width - 4), S(lineHL));
                                using (Pen hp = new Pen(dragLine ? Color.FromArgb(190, 199, 199, 199) : (selLine ? Color.FromArgb(210, 235, 235, 235) : Color.FromArgb(120, 167, 167, 167)), Math.Max(1f, scale)))
                                {
                                    if (selLine)
                                    {
                                        hp.DashStyle = DashStyle.Solid;
                                        g.DrawRectangle(hp, S(lineRect.X + 2), S(ly), S(lineRect.Width - 4), S(Math.Max(1f, lineHL - 0.5f)));
                                    }
                                    else
                                    {
                                        hp.DashStyle = DashStyle.Dash;
                                        g.DrawLine(hp, S(lineRect.X + 4), S(ly), S(lineRect.Right - 4), S(ly));
                                    }
                                }
                            }
                            // hover row: delete button at the right edge
                            if (hovLine && !string.IsNullOrEmpty(pl.RowId))
                            {
                                float dbW = 18f, dbH = Math.Max(14f, lineHL - 2f);
                                RectangleF dr = new RectangleF(sr.Right - dbW - 6f, ly + (lineHL - dbH) / 2f, dbW, dbH);
                                tmpDelRects[i] = dr;
                                bool hot = hoverDelete && hoverRow == i;
                                if (hot) UiDraw.FillRound(g, R(dr.X, dr.Y, dr.Width, dr.Height), S(4), Color.FromArgb(210, 70, 70, 70));
                                using (Pen xp = new Pen(hot ? Color.FromArgb(255, 255, 255, 255) : Color.FromArgb(190, 190, 190), Math.Max(1.2f, 1.25f * scale)))
                                {
                                    float cxd = S(dr.X + dr.Width / 2f), cyd = S(dr.Y + dr.Height / 2f), dd = 3.2f * scale;
                                    g.DrawLine(xp, cxd - dd, cyd - dd, cxd + dd, cyd + dd);
                                    g.DrawLine(xp, cxd + dd, cyd - dd, cxd - dd, cyd + dd);
                                }
                            }
                            Color vc = HexColor(pl.ColorHex, Color.FromArgb(237, 237, 237));
                            Color lc = HexColor(pl.LabelColorHex, Color.FromArgb(180, 180, 180));
                            using (SolidBrush sb = new SolidBrush(Color.FromArgb(190, 0, 0, 0)))
                            using (SolidBrush lb = new SolidBrush(lc))
                            using (SolidBrush vb = new SolidBrush(vc))
                            using (StringFormat tsf = StringFormat.GenericTypographic)
                            {
                                float textY = S(ly);
                                if (!pl.IsRaw && label.Length > 0)
                                {
                                    g.DrawString(label, f, sb, S(bx) + 1.4f * scale, textY + 1.4f * scale, tsf);
                                    g.DrawString(label, f, lb, S(bx), textY, tsf);
                                }
                                if (value.Length > 0)
                                {
                                    float vx = pl.IsRaw ? 0f : label.Length * cwLogical;
                                    g.DrawString(value, f, sb, S(bx + vx) + 1.4f * scale, textY + 1.4f * scale, tsf);
                                    g.DrawString(value, f, vb, S(bx + vx), textY, tsf);
                                }
                            }
                        }
                        if (c.SmoothGraph && graphCount >= 2 && firstGraph >= 0 && graphRows > 0 && drawn >= firstGraph + graphRows)
                        {
                            float gl = ((rows[firstGraph].Label ?? "").Length + 1) * cwLogical;
                            float gx0 = bx + gl;
                            float gy0 = y0 + firstGraph * lineHL;
                            float gw0 = Math.Max(8, graphColsUsed) * cwLogical;
                            float gh0 = graphRows * lineHL;
                            Color gcol = HexColor(rows[firstGraph].ColorHex, Color.FromArgb(200, 200, 200));
                            float gop = Math.Max(0.08f, Math.Min(1f, gcol.A / 255f));
                            SmoothGraphRenderer.Draw(g, new RectangleF(S(gx0), S(gy0), S(gw0), S(gh0)), graphSamples, graphCount, graphMaxMs,
                                Color.FromArgb(255, gcol.R, gcol.G, gcol.B), gop);
                        }
                        if (drawn < tmpRects.Length) Array.Resize(ref tmpRects, drawn);
                        if (drawn < tmpDelRects.Length) Array.Resize(ref tmpDelRects, drawn);
                        rowRects = tmpRects;
                        deleteRects = tmpDelRects;
                        PaintRowActionBar(g, sr, bx, bw);
                    }
                    if (rowRects.Length == 0)
                    {
                        rowRects = new RectangleF[rows.Count];
                        deleteRects = new RectangleF[rows.Count];
                        for (int i = 0; i < rows.Count; i++) rowRects[i] = RectangleF.Empty;
                    }
                }
                g.Restore(saved);
                g.ResetClip();
            }
            UiDraw.DrawRound(g, spx, S(5), Color.FromArgb(82, 82, 82), Math.Max(1f, scale));
            UiDraw.DrawRound(g, cpx, S(8), Color.FromArgb(62, 62, 62), Math.Max(1f, scale));
            // resize grip hint at bottom-right frame corner
            using (Pen rp = new Pen(Color.FromArgb(120, Theme.Dim), Math.Max(1f, 1.1f * scale)))
            {
                float gx = S(VW - 6), gy = S(VH - 6);
                for (int i = 0; i < 3; i++)
                {
                    float o = i * 3f * scale;
                    g.DrawLine(rp, gx - o, gy, gx, gy - o);
                }
            }
            // badges inside content: monitor + anchor + scale
            string badge = DisplayUtil.ShortLabel(c.OsdMonitor) + " " + curMon.Bounds.Width + "×" + curMon.Bounds.Height + "  ·  " + AnchorLabel(c) + "  ·  " + (demoData ? "演示帧率" : "实时");
            using (Font bf = UiDraw.Font(scale, 9.4f, false))
            {
                SizeF bsz = g.MeasureString(badge, bf);
                float bw = bsz.Width / scale + 18, bh = 22;
                RectangleF br = new RectangleF(content.X + 10, content.Bottom - 8 - bh, bw, bh);
                UiDraw.FillRound(g, R(br.X, br.Y, br.Width, br.Height), S(6), Color.FromArgb(190, 17, 17, 17));
                using (SolidBrush bb = new SolidBrush(Theme.Sub))
                    g.DrawString(badge, bf, bb, S(br.X + 9), S(br.Y + 4));
            }
        }

        List<string> GetSplitChoices(OsdPreviewLine pl)
        {
            List<string> res = new List<string>();
            if (pl == null || pl.MemberIds == null || pl.MemberIds.Count < 2) return res;
            for (int i = 1; i < pl.MemberIds.Count; i++)
            {
                string id = pl.MemberIds[i];
                if (!string.IsNullOrEmpty(id) && !res.Contains(id)) res.Add(id);
            }
            return res;
        }

        static string ShortMetricName(string id)
        {
            switch (id)
            {
                case "cpu_temp": return "温度";
                case "cpu_load": return "占用率";
                case "cpu_freq": return "频率";
                case "cpu_power": return "功耗";
                case "cpu_fan": return "风扇转速";
                case "cpu_volt": return "电压";
                case "gpu_temp": return "温度";
                case "gpu_hot": return "热点温度";
                case "gpu_load": return "占用率";
                case "gpu_freq": return "频率";
                case "gpu_power": return "功耗";
                case "gpu_fan": return "风扇转速";
                case "gpu_vram_pct": return "显存占用 %";
                case "gpu_vram": return "显存占用量";
                case "gpu_mem_temp": return "显存温度";
                case "gpu_mem_freq": return "显存频率";
                case "gpu_fan_pct": return "风扇 %";
            }
            return !string.IsNullOrEmpty(id) ? RowCatalog.DefaultTitle(id) : "";
        }

        List<string[]> RowActionsFor(int idx)
        {
            List<string[]> acts = new List<string[]>();
            if (idx < 0 || idx >= rows.Count) return acts;
            OsdPreviewLine pl = rows[idx];
            if (string.IsNullOrEmpty(pl.RowId)) return acts;
            acts.Add(new string[] { "delete", "删除" });
            acts.Add(new string[] { "above", "↑ 上方空行" });
            acts.Add(new string[] { "below", "↓ 下方空行" });
            if (RowCatalog.IsBlankId(pl.RowId)) acts.Add(new string[] { "add", "加入传感器…" });
            else if (GetSplitChoices(pl).Count > 0) acts.Add(new string[] { "split", "从此项分行…" });
            return acts;
        }

        void PaintRowActionBar(Graphics g, RectangleF sr, float bx, float bw)
        {
            actionRects = new RectangleF[0];
            actionKinds = new string[0];
            actionLabels = new string[0];
            actionBarRect = RectangleF.Empty;
            if (selectedRow < 0 || selectedRow >= rows.Count || selectedRow >= rowRects.Length) return;
            RectangleF sel = rowRects[selectedRow];
            if (sel.IsEmpty) return;
            List<string[]> acts = RowActionsFor(selectedRow);
            if (acts.Count == 0) return;
            using (Font f = UiDraw.Font(scale, 9.6f, false))
            {
                float btnH = 28f, pad = 8f, gap = 3f, barPad = 4f;
                float[] ws = new float[acts.Count];
                float barW = barPad * 2f;
                for (int i = 0; i < acts.Count; i++)
                {
                    float tw = g.MeasureString(acts[i][1], f).Width / scale;
                    ws[i] = Math.Max(38f, tw + pad * 2f);
                    barW += ws[i] + (i > 0 ? gap : 0f);
                }
                float px = bx + bw + 12f;
                if (px + barW > sr.Right - 6f) px = bx - barW - 12f;
                if (px < sr.X + 6f) px = Math.Max(sr.X + 6f, sr.Right - barW - 6f);
                float py = sel.Y + (sel.Height - btnH) / 2f;
                if (py < sr.Y + 4f) py = sr.Y + 4f;
                if (py + btnH > sr.Bottom - 4f) py = sr.Bottom - 4f - btnH;
                RectangleF bar = new RectangleF(px, py, barW, btnH);
                actionBarRect = bar;
                using (SolidBrush sh = new SolidBrush(Color.FromArgb(95, 0, 0, 0)))
                    UiDraw.FillRound(g, R(bar.X + 2f, bar.Y + 3f, bar.Width, bar.Height), S(7), sh.Color);
                UiDraw.FillRound(g, R(bar.X, bar.Y, bar.Width, bar.Height), S(7), Color.FromArgb(248, 25, 25, 25));
                UiDraw.DrawRound(g, R(bar.X, bar.Y, bar.Width, bar.Height), S(7), Color.FromArgb(135, 125, 125, 125), Math.Max(1f, scale));
                actionRects = new RectangleF[acts.Count];
                actionKinds = new string[acts.Count];
                actionLabels = new string[acts.Count];
                float cx = bar.X + barPad;
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                {
                    for (int i = 0; i < acts.Count; i++)
                    {
                        RectangleF br = new RectangleF(cx, bar.Y + barPad, ws[i], btnH - barPad * 2f);
                        actionRects[i] = br;
                        actionKinds[i] = acts[i][0];
                        actionLabels[i] = acts[i][1];
                        bool hot = hoverAction == i;
                        bool danger = acts[i][0] == "delete";
                        if (hot)
                            UiDraw.FillRound(g, R(br.X, br.Y, br.Width, br.Height), S(4), danger ? Color.FromArgb(85, 110, 52, 52) : Color.FromArgb(70, 78, 78, 78));
                        using (SolidBrush tb = new SolidBrush(danger ? (hot ? Color.FromArgb(255, 190, 190) : Color.FromArgb(235, 160, 160)) : (hot ? Color.FromArgb(255, 255, 255) : Theme.Text)))
                            g.DrawString(acts[i][1], f, tb, R(br.X, br.Y, br.Width, br.Height), sf);
                        cx += ws[i] + gap;
                    }
                }
            }
        }

        static bool IsCpuGroup(string id)
        {
            return id == "cpu" || id == "cpu_temp" || id == "cpu_load" || id == "cpu_power" || id == "cpu_fan" || id == "cpu_freq" || id == "cpu_volt";
        }

        static bool IsGpuGroup(string id)
        {
            return id == "gpu" || id == "gpu_extra" || id == "gpu_temp" || id == "gpu_hot" || id == "gpu_load" || id == "gpu_freq"
                || id == "gpu_power" || id == "gpu_fan" || id == "gpu_vram_pct" || id == "gpu_vram" || id == "gpu_mem_temp" || id == "gpu_mem_freq";
        }

        static string BlockToken(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            if (IsCpuGroup(id)) return "__CPU__";
            if (IsGpuGroup(id)) return "__GPU__";
            return id;
        }

        List<string> GetVisibleIds(Config c)
        {
            List<string> list = new List<string>();
            RowCatalog.Normalize(c);
            for (int i = 0; i < c.RowOrder.Length; i++)
            {
                string id = c.RowOrder[i];
                if (string.IsNullOrEmpty(id)) continue;
                if (RowCatalog.IsBlankId(id)) list.Add(id);
                else if (id == "fps1") { /* merged into FPS row */ }
                else if (RowCatalog.IsCustomId(id))
                {
                    int ci = RowCatalog.CustomIndex(c, id);
                    if (ci >= 0 && c.CustomRows[ci] != null && c.CustomRows[ci].Enabled) list.Add(id);
                }
                else if (RowCatalog.IsEnabled(c, id)) list.Add(id);
            }
            return list;
        }

        List<string> BuildBlockTokens(List<string> visible, Dictionary<string, List<string>> members)
        {
            List<string> tokens = new List<string>();
            for (int i = 0; i < visible.Count; i++)
            {
                string id = visible[i];
                string tok = BlockToken(id);
                if (tok == "__CPU__" || tok == "__GPU__")
                {
                    if (!members.ContainsKey(tok)) { members[tok] = new List<string>(); tokens.Add(tok); }
                    members[tok].Add(id);
                }
                else tokens.Add(tok);
            }
            return tokens;
        }

        bool CanReorderRow(string rowId)
        {
            if (string.IsNullOrEmpty(rowId)) return false;
            Config c = core.Cfg;
            List<string> vis = GetVisibleIds(c);
            Dictionary<string, List<string>> members = new Dictionary<string, List<string>>();
            List<string> tokens = BuildBlockTokens(vis, members);
            return tokens.Count > 1 && tokens.Contains(BlockToken(rowId));
        }

        /// <summary>Move the drag block relative to target block in RowOrder (CPU/GPU groups move as one unit).</summary>
        bool MovePreviewBlock(string dragRowId, string targetRowId)
        {
            if (string.IsNullOrEmpty(dragRowId) || string.IsNullOrEmpty(targetRowId)) return false;
            Config c = core.Cfg;
            List<string> vis = GetVisibleIds(c);
            Dictionary<string, List<string>> members = new Dictionary<string, List<string>>();
            List<string> tokens = BuildBlockTokens(vis, members);
            string dt = BlockToken(dragRowId), tt = BlockToken(targetRowId);
            if (dt == tt) return false;
            int di = tokens.IndexOf(dt), ti = tokens.IndexOf(tt);
            if (di < 0 || ti < 0) return false;
            tokens.RemoveAt(di);
            if (ti > tokens.Count) ti = tokens.Count;
            tokens.Insert(ti, dt);
            List<string> newVis = new List<string>();
            for (int i = 0; i < tokens.Count; i++)
            {
                string tok = tokens[i];
                if (members.ContainsKey(tok)) newVis.AddRange(members[tok]);
                else newVis.Add(tok);
            }
            HashSet<string> oldSet = new HashSet<string>(vis, StringComparer.Ordinal);
            List<string> order = new List<string>(c.RowOrder);
            List<int> slots = new List<int>();
            for (int i = 0; i < order.Count; i++) if (oldSet.Contains(order[i])) slots.Add(i);
            for (int k = 0; k < slots.Count && k < newVis.Count; k++) order[slots[k]] = newVis[k];
            c.RowOrder = order.ToArray();
            RowCatalog.Normalize(c);
            return true;
        }

        int RowIndexAt(float mx, float my)
        {
            if (rows == null || rows.Count == 0 || rowRects == null) return -1;
            int n = Math.Min(rows.Count, rowRects.Length);
            for (int i = 0; i < n; i++)
                if (!rowRects[i].IsEmpty && In(rowRects[i], mx, my)) return i;
            return -1;
        }

        int RowIndexFromY(float my)
        {
            if (rows == null || rows.Count == 0 || lastLineH <= 0) return -1;
            int idx = (int)Math.Floor((my - lastLineTop) / lastLineH);
            if (idx < 0) idx = 0;
            if (idx >= rows.Count) idx = rows.Count - 1;
            return idx;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            float mx = e.X / scale, my = e.Y / scale;
            if (pendingDragId != null && dragRowId == null && Math.Abs(my - dragStartY) >= 3f && CanReorderRow(pendingDragId))
            {
                dragActive = true;
                dragRowId = pendingDragId;
                Capture = true;
            }
            if (dragRowId != null)
            {
                if (!dragActive)
                {
                    if (Math.Abs(my - dragStartY) < 3f) return;
                    dragActive = true;
                }
                int didx = RowIndexFromY(my);
                if (didx >= 0 && didx < rows.Count)
                {
                    string targetId = rows[didx].RowId;
                    if (!string.IsNullOrEmpty(targetId) && BlockToken(targetId) != BlockToken(dragRowId))
                    {
                        if (MovePreviewBlock(dragRowId, targetId)) RefreshPreview();
                    }
                }
                Cursor = Cursors.SizeNS;
                Invalidate();
                return;
            }
            int ha = -1;
            for (int i = 0; i < actionRects.Length; i++)
                if (In(actionRects[i], mx, my)) { ha = i; break; }
            bool p = In(PinRect(), mx, my), cl = In(CloseRect(), mx, my), bk = In(BreakRect(), mx, my), bl = In(BlankRect(), mx, my), mo = In(MonitorRect(), mx, my);
            int hr = RowIndexAt(mx, my);
            bool del = ha < 0 && hr >= 0 && hr < deleteRects.Length && !deleteRects[hr].IsEmpty && In(deleteRects[hr], mx, my);
            bool canDrag = ha < 0 && hr >= 0 && !del && CanReorderRow(rows[hr].RowId);
            if (p != hoverPin || cl != hoverClose || bk != hoverBreak || bl != hoverBlank || mo != hoverMonitor || hr != hoverRow || del != hoverDelete || ha != hoverAction)
            {
                hoverPin = p; hoverClose = cl; hoverBreak = bk; hoverBlank = bl; hoverMonitor = mo; hoverRow = hr; hoverDelete = del; hoverAction = ha;
                Invalidate();
            }
            Cursor = (ha >= 0 || del || p || cl || bk || bl || mo) ? Cursors.Hand : (canDrag ? Cursors.SizeNS : Cursors.Default);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (dragRowId != null) return;
            if (hoverPin || hoverClose || hoverBreak || hoverBlank || hoverMonitor || hoverRow >= 0 || hoverDelete || hoverAction >= 0)
            {
                hoverPin = false; hoverClose = false; hoverBreak = false; hoverBlank = false; hoverMonitor = false; hoverRow = -1; hoverDelete = false; hoverAction = -1;
                Invalidate();
            }
        }

        void AddBlankRow()
        {
            Config c = core.Cfg;
            List<string> order = new List<string>(c.RowOrder);
            order.Add(RowCatalog.NewBlankId(c));
            c.RowOrder = order.ToArray();
            RowCatalog.Normalize(c);
            core.ApplyConfigFromPreview();
            RefreshPreview();
            Invalidate();
        }

        void AddOption(string id, ref bool changed)
        {
            if (string.IsNullOrEmpty(id)) return;
            Config c = core.Cfg;
            RowCatalog.Normalize(c);
            if (RowCatalog.IsBlankId(id))
            {
                List<string> order = new List<string>(c.RowOrder);
                order.Add(RowCatalog.NewBlankId(c));
                c.RowOrder = order.ToArray();
                changed = true;
            }
            else if (RowCatalog.IsCustomId(id))
            {
                int ci = RowCatalog.CustomIndex(c, id);
                if (ci >= 0 && c.CustomRows[ci] != null && !c.CustomRows[ci].Enabled) { c.CustomRows[ci].Enabled = true; changed = true; }
            }
            else if (RowCatalog.Find(id) != null)
            {
                if (!RowCatalog.IsEnabled(c, id)) { RowCatalog.SetEnabled(c, id, true); changed = true; }
            }
            RowCatalog.Normalize(c);
        }

        void DeleteRowId(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            Config c = core.Cfg;
            RowCatalog.Normalize(c);
            bool changed = false;
            if (RowCatalog.IsBlankId(id))
            {
                List<string> order = new List<string>(c.RowOrder);
                if (order.Remove(id)) changed = true;
                c.RowOrder = order.ToArray();
            }
            else if (RowCatalog.IsCustomId(id))
            {
                int ci = RowCatalog.CustomIndex(c, id);
                if (ci >= 0 && c.CustomRows[ci] != null && c.CustomRows[ci].Enabled) { c.CustomRows[ci].Enabled = false; changed = true; }
            }
            else if (IsCpuGroup(id))
            {
                string[] ids = new string[] { "cpu", "cpu_temp", "cpu_load", "cpu_power", "cpu_fan", "cpu_freq", "cpu_volt" };
                for (int i = 0; i < ids.Length; i++)
                    if (RowCatalog.IsEnabled(c, ids[i])) { RowCatalog.SetEnabled(c, ids[i], false); changed = true; }
            }
            else if (IsGpuGroup(id))
            {
                string[] ids = new string[] { "gpu", "gpu_extra", "gpu_temp", "gpu_hot", "gpu_load", "gpu_freq", "gpu_power", "gpu_fan", "gpu_vram_pct", "gpu_vram", "gpu_mem_temp", "gpu_mem_freq" };
                for (int i = 0; i < ids.Length; i++)
                    if (RowCatalog.IsEnabled(c, ids[i])) { RowCatalog.SetEnabled(c, ids[i], false); changed = true; }
            }
            else if (RowCatalog.Find(id) != null && RowCatalog.IsEnabled(c, id))
            {
                RowCatalog.SetEnabled(c, id, false);
                changed = true;
            }
            if (!changed) return;
            RowCatalog.Normalize(c);
            hoverRow = -1; hoverDelete = false;
            core.ApplyConfigFromPreview();
            RefreshPreview();
            Invalidate();
        }

        static void StyleMenuItem(ToolStripMenuItem mi)
        {
            mi.BackColor = Color.FromArgb(26, 26, 26);
            mi.ForeColor = Theme.Text;
        }

        void SelectRowById(string rowId, int fallbackIndex)
        {
            selectedRow = -1;
            if (!string.IsNullOrEmpty(rowId))
            {
                for (int i = 0; i < rows.Count; i++)
                    if (string.Equals(rows[i].RowId, rowId, StringComparison.Ordinal)) { selectedRow = i; break; }
            }
            if (selectedRow < 0 && fallbackIndex >= 0 && fallbackIndex < rows.Count) selectedRow = fallbackIndex;
            hoverAction = -1;
            Invalidate();
        }

        void InsertBlankRelative(int idx, bool after)
        {
            if (idx < 0 || idx >= rows.Count) return;
            string rowId = rows[idx].RowId;
            if (string.IsNullOrEmpty(rowId)) return;
            Config c = core.Cfg;
            RowCatalog.Normalize(c);
            List<string> order = new List<string>(c.RowOrder);
            int oi = order.IndexOf(rowId);
            if (oi < 0) return;
            string bid = RowCatalog.NewBlankId(c);
            int at = after ? oi + 1 : oi;
            if (at < 0) at = 0;
            if (at > order.Count) at = order.Count;
            order.Insert(at, bid);
            c.RowOrder = order.ToArray();
            RowCatalog.Normalize(c);
            core.ApplyConfigFromPreview();
            RefreshPreview();
            SelectRowById(bid, -1);
        }

        void AddBreakBefore(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            Config c = core.Cfg;
            RowCatalog.Normalize(c);
            List<string> list = new List<string>();
            if (c.CompactBreakBefore != null)
                for (int i = 0; i < c.CompactBreakBefore.Length; i++)
                {
                    string b = c.CompactBreakBefore[i];
                    if (!string.IsNullOrEmpty(b) && !list.Contains(b)) list.Add(b);
                }
            if (!list.Contains(id)) list.Add(id);
            c.CompactBreakBefore = list.ToArray();
            core.ApplyConfigFromPreview();
            RefreshPreview();
            Invalidate();
        }

        void ShowSplitMenu(int idx)
        {
            if (idx < 0 || idx >= rows.Count) return;
            List<string> choices = GetSplitChoices(rows[idx]);
            if (choices.Count == 0) return;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.BackColor = Color.FromArgb(22, 22, 22);
            menu.ForeColor = Theme.Text;
            menu.ShowImageMargin = false;
            menu.Font = UiDraw.Font(scale, 10.5f, false);
            for (int i = 0; i < choices.Count; i++)
            {
                string sid = choices[i];
                ToolStripMenuItem mi = new ToolStripMenuItem("从「" + ShortMetricName(sid) + "」开始另起一行");
                StyleMenuItem(mi);
                mi.Click += delegate { AddBreakBefore(sid); };
                menu.Items.Add(mi);
            }
            menu.Show(this, PointToClient(Cursor.Position));
        }

        void HandleRowAction(int idx, string kind)
        {
            if (idx < 0 || idx >= rows.Count) return;
            string rowId = rows[idx].RowId;
            if (kind == "delete")
            {
                selectedRow = -1;
                DeleteRowId(rowId);
                return;
            }
            if (kind == "above") { InsertBlankRelative(idx, false); return; }
            if (kind == "below") { InsertBlankRelative(idx, true); return; }
            if (kind == "add")
            {
                if (RowCatalog.IsBlankId(rowId)) ShowAddMenu(rowId);
                return;
            }
            if (kind == "split") { ShowSplitMenu(idx); return; }
        }

        void InsertOptionAtBlank(string id, string blankId, ref bool changed)
        {
            if (string.IsNullOrEmpty(id) || RowCatalog.IsBlankId(id)) return;
            Config c = core.Cfg;
            RowCatalog.Normalize(c);
            List<string> order = new List<string>(c.RowOrder);
            int bi = order.IndexOf(blankId);
            if (bi < 0) { AddOption(id, ref changed); return; }
            bool enable = false;
            if (RowCatalog.IsCustomId(id))
            {
                int ci = RowCatalog.CustomIndex(c, id);
                if (ci >= 0 && c.CustomRows[ci] != null && !c.CustomRows[ci].Enabled) { c.CustomRows[ci].Enabled = true; enable = true; }
            }
            else if (RowCatalog.Find(id) != null && !RowCatalog.IsEnabled(c, id))
            {
                RowCatalog.SetEnabled(c, id, true);
                enable = true;
            }
            if (!enable) return;
            order.RemoveAt(bi);
            int existing = order.IndexOf(id);
            if (existing >= 0) order.RemoveAt(existing);
            if (bi < 0) bi = 0;
            if (bi > order.Count) bi = order.Count;
            order.Insert(bi, id);
            c.RowOrder = order.ToArray();
            RowCatalog.Normalize(c);
            changed = true;
        }

        List<HwReading> PreviewReadings()
        {
            try
            {
                Snapshot s = core.CurrentSnapshot;
                if (s != null && s.Readings != null) return new List<HwReading>(s.Readings);
            }
            catch { }
            return new List<HwReading>();
        }

        static string CleanSensorName(string spec, int fallbackIndex)
        {
            string label = spec ?? "";
            int bar = label.LastIndexOf('|');
            if (bar >= 0 && bar + 1 < label.Length) label = label.Substring(bar + 1);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < label.Length && sb.Length < 12; i++)
            {
                char ch = label[i];
                if (ch >= 32 && ch <= 126) sb.Append(ch);
                else if (ch == '\u00B0') sb.Append('C');
            }
            string outS = sb.ToString().Trim();
            while (outS.IndexOf("  ", StringComparison.Ordinal) >= 0) outS = outS.Replace("  ", " ");
            if (outS.Length > 12) outS = outS.Substring(0, 12).Trim();
            if (outS.Length == 0) outS = "SENSOR" + (fallbackIndex + 1).ToString(CultureInfo.InvariantCulture);
            return outS;
        }

        void PickCustomSensorIntoBlank(string blankId)
        {
            if (string.IsNullOrEmpty(blankId)) return;
            using (SensorPickerForm dlg = new SensorPickerForm(scale, "加入 OSD 行 · 选择传感器", "", PreviewReadings))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(dlg.ResultSpec)) return;
                Config c = core.Cfg;
                RowCatalog.Normalize(c);
                CustomSensorRow row = new CustomSensorRow();
                row.Id = "p" + Guid.NewGuid().ToString("N").Substring(0, 6);
                row.Name = CleanSensorName(dlg.ResultSpec, c.CustomRows != null ? c.CustomRows.Length : 0);
                row.Sensor = dlg.ResultSpec;
                row.Unit = dlg.ResultUnit ?? "";
                row.Decimals = -1;
                row.Enabled = true;
                List<CustomSensorRow> list = new List<CustomSensorRow>(c.CustomRows ?? new CustomSensorRow[0]);
                list.Add(row);
                c.CustomRows = list.ToArray();
                string rid = RowCatalog.CustomRowId(row.Id);
                List<string> order = new List<string>(c.RowOrder);
                int bi = order.IndexOf(blankId);
                if (bi >= 0) order.RemoveAt(bi);
                else
                {
                    bi = order.IndexOf("graph");
                    if (bi < 0) bi = order.Count;
                }
                if (bi < 0) bi = 0;
                if (bi > order.Count) bi = order.Count;
                order.Insert(bi, rid);
                c.RowOrder = order.ToArray();
                RowCatalog.Normalize(c);
                core.ApplyConfigFromPreview();
                RefreshPreview();
                SelectRowById(rid, -1);
            }
        }

        void ShowAddMenu(string replaceBlankId = null)
        {
            Config c = core.Cfg;
            RowCatalog.Normalize(c);
            bool insertAtBlank = !string.IsNullOrEmpty(replaceBlankId);
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.BackColor = Color.FromArgb(22, 22, 22);
            menu.ForeColor = Theme.Text;
            menu.ShowImageMargin = false;
            menu.Font = UiDraw.Font(scale, 10.5f, false);
            Action<string> choose = delegate(string id)
            {
                bool ch = false;
                if (insertAtBlank) InsertOptionAtBlank(id, replaceBlankId, ref ch);
                else AddOption(id, ref ch);
                if (!ch) return;
                core.ApplyConfigFromPreview();
                RefreshPreview();
                if (insertAtBlank) SelectRowById(id, -1);
                Invalidate();
            };
            if (insertAtBlank)
            {
                ToolStripMenuItem pick = new ToolStripMenuItem("＋ 从 HWiNFO 选择传感器新建行…");
                StyleMenuItem(pick);
                pick.Click += delegate { PickCustomSensorIntoBlank(replaceBlankId); };
                menu.Items.Add(pick);
                menu.Items.Add(new ToolStripSeparator());
            }
            else
            {
                ToolStripMenuItem blank = new ToolStripMenuItem("空一行");
                StyleMenuItem(blank);
                blank.Click += delegate { choose(RowCatalog.NewBlankId(c)); };
                menu.Items.Add(blank);
                menu.Items.Add(new ToolStripSeparator());
            }

            bool anyOption = false;
            string[] groups = new string[] { "basic", "cpu", "gpu", "ram", "disk", "custom" };
            string[] groupNames = new string[] { "基础", "CPU", "GPU", "内存", "磁盘", "自定义" };
            for (int gi = 0; gi < groups.Length; gi++)
            {
                ToolStripMenuItem sub = new ToolStripMenuItem(groupNames[gi]);
                StyleMenuItem(sub);
                for (int i = 0; i < RowCatalog.All.Length; i++)
                {
                    RowDef d = RowCatalog.All[i];
                    if (d.Group != groups[gi]) continue;
                    if (RowCatalog.IsEnabled(c, d.Id)) continue;
                    string rid = d.Id;
                    ToolStripMenuItem mi = new ToolStripMenuItem(d.Title + "  —  " + d.Desc);
                    StyleMenuItem(mi);
                    mi.Click += delegate { choose(rid); };
                    sub.DropDownItems.Add(mi);
                    anyOption = true;
                }
                if (groups[gi] == "custom" && c.CustomRows != null)
                {
                    for (int i = 0; i < c.CustomRows.Length; i++)
                    {
                        CustomSensorRow cr = c.CustomRows[i];
                        if (cr == null || cr.Enabled) continue;
                        string rid = RowCatalog.CustomRowId(cr.Id);
                        ToolStripMenuItem mi = new ToolStripMenuItem("自定义行：" + (cr.Name ?? "CUSTOM"));
                        StyleMenuItem(mi);
                        mi.Click += delegate { choose(rid); };
                        sub.DropDownItems.Add(mi);
                        anyOption = true;
                    }
                }
                if (sub.DropDownItems.Count > 0) menu.Items.Add(sub);
            }
            if (!anyOption)
            {
                ToolStripMenuItem none = new ToolStripMenuItem("所有监控项均已显示");
                StyleMenuItem(none);
                none.Enabled = false;
                menu.Items.Add(none);
            }
            if (insertAtBlank) menu.Show(this, PointToClient(Cursor.Position));
            else
            {
                RectangleF br = BlankRect();
                menu.Show(this, new Point((int)S(br.X), (int)S(br.Bottom + 4)));
            }
        }

        void ShowMonitorMenu()
        {
            Config c = core.Cfg;
            Screen cur = DisplayUtil.Resolve(c.OsdMonitor);
            Screen[] all = DisplayUtil.All;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.BackColor = Color.FromArgb(22, 22, 22);
            menu.ForeColor = Theme.Text;
            menu.ShowImageMargin = false;
            menu.Font = UiDraw.Font(scale, 10.5f, false);
            for (int i = 0; i < all.Length; i++)
            {
                Screen s = all[i];
                bool sel = s.DeviceName == cur.DeviceName;
                ToolStripMenuItem mi = new ToolStripMenuItem((sel ? "● " : "○ ") + DisplayUtil.FullLabel(i));
                StyleMenuItem(mi);
                string dev = s.DeviceName;
                mi.Click += delegate
                {
                    c.OsdMonitor = dev;
                    try { core.ApplyConfigFromPanel(); } catch { }
                    RefreshPreview();
                    Invalidate();
                };
                menu.Items.Add(mi);
            }
            menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem note = new ToolStripMenuItem("选择后：桌面 OSD 与预览画面切到此显示器");
            StyleMenuItem(note);
            note.Enabled = false;
            menu.Items.Add(note);
            RectangleF mr = MonitorRect();
            menu.Show(this, new Point((int)S(mr.X), (int)S(mr.Bottom + 4)));
        }

        void OpenBreakDialog()
        {
            using (OsdBreakDialog dlg = new OsdBreakDialog(scale, core.Cfg.CompactBreakBefore))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    core.Cfg.CompactBreakBefore = dlg.ResultBreaks ?? new string[0];
                    core.ApplyConfigFromPanel();
                    RefreshPreview();
                }
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            float mx = e.X / scale, my = e.Y / scale;
            if (In(CloseRect(), mx, my)) { Close(); return; }
            if (In(PinRect(), mx, my)) { TopMost = !TopMost; Invalidate(); return; }
            if (In(MonitorRect(), mx, my)) { ShowMonitorMenu(); return; }
            if (In(BlankRect(), mx, my)) { ShowAddMenu(); return; }
            if (In(BreakRect(), mx, my)) { OpenBreakDialog(); return; }
            for (int ai = 0; ai < actionRects.Length; ai++)
            {
                if (!In(actionRects[ai], mx, my)) continue;
                int target = selectedRow;
                string kind = ai < actionKinds.Length ? actionKinds[ai] : "";
                HandleRowAction(target, kind);
                return;
            }
            int idx = RowIndexAt(mx, my);
            if (idx >= 0 && idx < rows.Count && idx < deleteRects.Length && !deleteRects[idx].IsEmpty && In(deleteRects[idx], mx, my))
            {
                selectedRow = -1;
                DeleteRowId(rows[idx].RowId);
                return;
            }
            if (idx >= 0 && idx < rows.Count && !string.IsNullOrEmpty(rows[idx].RowId))
            {
                selectedRow = idx;
                hoverRow = idx;
                hoverAction = -1;
                pendingDragId = rows[idx].RowId;
                dragStartY = my;
                dragActive = false;
                Capture = true;
                Invalidate();
                return;
            }
            if (selectedRow >= 0)
            {
                selectedRow = -1;
                hoverAction = -1;
                Invalidate();
            }
            if (my <= 44f && my >= 0f)
            {
                try { ReleaseCapture(); SendMessage(this.Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero); } catch { }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (pendingDragId == null && dragRowId == null) return;
            bool wasActive = dragActive;
            pendingDragId = null;
            dragRowId = null;
            dragActive = false;
            Capture = false;
            if (wasActive)
            {
                core.ApplyConfigFromPanel();
                RefreshPreview();
            }
            Cursor = Cursors.Default;
            Invalidate();
        }
    }
}