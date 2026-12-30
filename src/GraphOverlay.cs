using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PerfHud
{
    /// <summary>Where the frame-time graph block sits inside the composed OSD (row/column grid units).</summary>
    public class OsdGraphLayout
    {
        public bool Found;
        public int RowIndex = -1;
        public int StartCol = 8;
        public int Rows;
        public int WidthCols = 64;
    }

    /// <summary>Snapshot of what the smooth in-game graph overlay should draw (filled by the monitor thread).</summary>
    public class GraphOverlayState
    {
        public bool Visible;
        public Rectangle Rect;
        public float[] SamplesMs = new float[0];
        public int Count;
        public float MaxMs = 50f;
        public Color LineColor = Color.FromArgb(200, 200, 200);
        public float Opacity = 1f;
    }

    /// <summary>Anti-aliased smooth frame-time curve renderer shared by the OSD preview window and the in-game overlay.</summary>
    public static class SmoothGraphRenderer
    {
        static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = radius * 2f;
            if (d < 1f) d = 1f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>Draws a dark translucent rounded panel with a smooth, anti-aliased frame-time curve and gradient fill.</summary>
        public static void Draw(Graphics g, RectangleF rect, float[] samplesMs, int count, float maxMs, Color lineColor, float opacity)
        {
            if (g == null || rect.Width < 6f || rect.Height < 4f) return;
            float op = opacity; if (op < 0.08f) op = 0.08f; if (op > 1f) op = 1f;
            SmoothingMode oldMode = g.SmoothingMode;
            PixelOffsetMode oldPix = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            try
            {
                float radius = Math.Min(4f, rect.Height * 0.16f);
                using (GraphicsPath panel = RoundRect(rect, radius))
                {
                    using (SolidBrush bg = new SolidBrush(Color.FromArgb((int)(224 * op), 5, 12, 21)))
                        g.FillPath(bg, panel);
                    using (Pen bd = new Pen(Color.FromArgb((int)(105 * op), 54, 98, 120), 1f))
                        g.DrawPath(bd, panel);
                }
                RectangleF plot = new RectangleF(rect.X + 4f, rect.Y + 3f, Math.Max(1f, rect.Width - 8f), Math.Max(1f, rect.Height - 6f));
                // faint horizontal grid at 25 / 50 / 75 %
                using (Pen gp = new Pen(Color.FromArgb((int)(26 * op), 130, 185, 205), 1f))
                {
                    for (int i = 1; i <= 3; i++)
                    {
                        float gy = plot.Y + plot.Height * i / 4f;
                        g.DrawLine(gp, plot.Left, gy, plot.Right, gy);
                    }
                }
                using (Pen bp = new Pen(Color.FromArgb((int)(52 * op), 130, 185, 205), 1f))
                    g.DrawLine(bp, plot.Left, plot.Bottom, plot.Right, plot.Bottom);

                if (samplesMs == null || count < 2) return;
                const int maxPoints = 1024;
                int start = count > maxPoints ? count - maxPoints : 0;
                int n = count - start;
                double vmax = 0;
                for (int i = start; i < count; i++)
                {
                    double v = samplesMs[i];
                    if (v > vmax) vmax = v;
                }
                if (maxMs < 5f) maxMs = 5f;
                double scale = Math.Max(5.0, Math.Min((double)maxMs, vmax > 0 ? vmax * 1.10 : maxMs));
                int ptCount = n;
                int cap = Math.Max(48, (int)Math.Ceiling(plot.Width * 1.35f));
                if (ptCount > cap) ptCount = cap;
                if (ptCount < 2) ptCount = n;
                PointF[] pts = new PointF[ptCount];
                for (int k = 0; k < ptCount; k++)
                {
                    double ms;
                    if (ptCount == n) ms = samplesMs[start + k];
                    else
                    {
                        int a = start + (int)Math.Floor(k * (double)n / ptCount);
                        int b = start + (int)Math.Floor((k + 1) * (double)n / ptCount);
                        if (b <= a) b = Math.Min(count, a + 1);
                        double sum = 0, peak = 0; int cnt = 0;
                        for (int j = a; j < b && j < count; j++) { double v = samplesMs[j]; sum += v; if (v > peak) peak = v; cnt++; }
                        ms = cnt > 0 ? (sum / cnt) * 0.55 + peak * 0.45 : 0;
                    }
                    double norm = ms / scale;
                    if (norm < 0) norm = 0; if (norm > 1.03) norm = 1.03;
                    float x = plot.Left + (ptCount <= 1 ? 0f : plot.Width * (float)k / (ptCount - 1));
                    float y = plot.Bottom - (float)norm * plot.Height;
                    if (y < plot.Top) y = plot.Top;
                    if (y > plot.Bottom) y = plot.Bottom;
                    pts[k] = new PointF(x, y);
                }
                Color baseCol = Color.FromArgb(255, lineColor.R, lineColor.G, lineColor.B);
                // gentle 3-tap smoothing (two passes) so isolated spikes read as rounded peaks instead of needles
                if (ptCount >= 5)
                {
                    float[] ys = new float[ptCount];
                    for (int pass = 0; pass < 2; pass++)
                    {
                        for (int k = 0; k < ptCount; k++) ys[k] = pts[k].Y;
                        for (int k = 1; k < ptCount - 1; k++)
                        {
                            float sy = ys[k - 1] * 0.25f + ys[k] * 0.5f + ys[k + 1] * 0.25f;
                            if (sy < plot.Top) sy = plot.Top;
                            if (sy > plot.Bottom) sy = plot.Bottom;
                            pts[k].Y = pts[k].Y * 0.35f + sy * 0.65f;
                        }
                    }
                }
                // gradient area fill under the curve
                using (GraphicsPath area = new GraphicsPath())
                {
                    area.AddLines(pts);
                    area.AddLine(pts[ptCount - 1].X, plot.Bottom, pts[0].X, plot.Bottom);
                    area.CloseFigure();
                    using (LinearGradientBrush lg = new LinearGradientBrush(
                        new RectangleF(plot.Left, plot.Top, plot.Width, plot.Height),
                        Color.FromArgb((int)(105 * op), baseCol),
                        Color.FromArgb((int)(10 * op), baseCol),
                        90f))
                        g.FillPath(lg, area);
                }
                // soft glow + crisp antialiased curve
                float stroke = Math.Max(1.5f, rect.Height / 78f);
                using (Pen glow = new Pen(Color.FromArgb((int)(55 * op), baseCol), stroke * 3.2f))
                {
                    glow.LineJoin = LineJoin.Round; glow.StartCap = LineCap.Round; glow.EndCap = LineCap.Round;
                    try { g.DrawCurve(glow, pts, 0.35f); } catch { g.DrawLines(glow, pts); }
                }
                using (Pen pen = new Pen(Color.FromArgb((int)(250 * op), baseCol), stroke))
                {
                    pen.LineJoin = LineJoin.Round; pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    try { g.DrawCurve(pen, pts, 0.35f); } catch { g.DrawLines(pen, pts); }
                }
                // current sample marker
                PointF last = pts[ptCount - 1];
                float dotR = Math.Max(1.6f, stroke * 1.15f);
                using (SolidBrush db = new SolidBrush(Color.FromArgb((int)(255 * op), 235, 255, 225)))
                    g.FillEllipse(db, last.X - dotR, last.Y - dotR, dotR * 2f, dotR * 2f);
            }
            finally
            {
                g.SmoothingMode = oldMode;
                g.PixelOffsetMode = oldPix;
            }
        }
    }

    /// <summary>Small click-through, non-activating per-pixel-alpha topmost window that paints the smooth graph above RTSS OSD.</summary>
    public class SmoothGraphOverlay : Form
    {
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr hObject);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint usage, out IntPtr bits, IntPtr hSection, uint offset);

        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)] struct BITMAPINFO { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant; }

        const int WS_EX_LAYERED = 0x00080000, WS_EX_TRANSPARENT = 0x00000020, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOOLWINDOW = 0x80;
        const int WM_MOUSEACTIVATE = 0x0021, MA_NOACTIVATE = 3;
        const uint ULW_ALPHA = 2;
        const uint SWP_NOACTIVATE = 0x0010, SWP_NOMOVE = 0x0002, SWP_NOSIZE = 0x0001;
        const int SW_SHOWNOACTIVATE = 4;
        bool shown;
        int lastW, lastH;
        Bitmap cachedBmp;
        byte[] cachedBytes;
        IntPtr memDc, hbmp, oldObj, bits;
        int cachedW, cachedH;

        void DisposeCached()
        {
            try { if (memDc != IntPtr.Zero && oldObj != IntPtr.Zero) SelectObject(memDc, oldObj); } catch { }
            try { if (hbmp != IntPtr.Zero) DeleteObject(hbmp); } catch { }
            try { if (memDc != IntPtr.Zero) DeleteDC(memDc); } catch { }
            try { if (cachedBmp != null) cachedBmp.Dispose(); } catch { }
            memDc = IntPtr.Zero; hbmp = IntPtr.Zero; oldObj = IntPtr.Zero; bits = IntPtr.Zero;
            cachedBmp = null; cachedBytes = null; cachedW = 0; cachedH = 0;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) DisposeCached();
            base.Dispose(disposing);
        }

        public SmoothGraphOverlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.Black;
            Text = "PerfHUD Graph";
            Size = new Size(1, 1);
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
                return cp;
            }
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOUSEACTIVATE) { m.Result = (IntPtr)MA_NOACTIVATE; return; }
            base.WndProc(ref m);
        }

        public void Render(Rectangle rect, float[] samples, int count, float maxMs, Color color, float opacity)
        {
            if (rect.Width < 6 || rect.Height < 4) { HideOverlay(); return; }
            if (!IsHandleCreated) CreateHandle();
            if (cachedW != rect.Width || cachedH != rect.Height || cachedBmp == null || memDc == IntPtr.Zero || hbmp == IntPtr.Zero)
            {
                DisposeCached();
                cachedW = rect.Width; cachedH = rect.Height;
                cachedBmp = new Bitmap(cachedW, cachedH, PixelFormat.Format32bppPArgb);
                cachedBytes = new byte[cachedW * 4 * cachedH];
                memDc = CreateCompatibleDC(IntPtr.Zero);
                BITMAPINFO bi = new BITMAPINFO();
                bi.biSize = Marshal.SizeOf(typeof(BITMAPINFO));
                bi.biWidth = cachedW; bi.biHeight = -cachedH;
                bi.biPlanes = 1; bi.biBitCount = 32; bi.biCompression = 0;
                hbmp = CreateDIBSection(memDc, ref bi, 0, out bits, IntPtr.Zero, 0);
                if (hbmp == IntPtr.Zero) { DisposeCached(); return; }
                oldObj = SelectObject(memDc, hbmp);
            }
            using (Graphics g = Graphics.FromImage(cachedBmp))
            {
                g.Clear(Color.Transparent);
                SmoothGraphRenderer.Draw(g, new RectangleF(0, 0, cachedW, cachedH), samples, count, maxMs, color, opacity);
            }
            BitmapData bd = cachedBmp.LockBits(new Rectangle(0, 0, cachedW, cachedH), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                int rowBytes = cachedW * 4;
                if (bd.Stride == rowBytes) Marshal.Copy(bd.Scan0, cachedBytes, 0, rowBytes * cachedH);
                else
                {
                    for (int y = 0; y < cachedH; y++)
                        Marshal.Copy(new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride), cachedBytes, y * rowBytes, rowBytes);
                }
            }
            finally { cachedBmp.UnlockBits(bd); }
            Marshal.Copy(cachedBytes, 0, bits, cachedBytes.Length);
            POINT dst; dst.X = rect.Left; dst.Y = rect.Top;
            POINT src; src.X = 0; src.Y = 0;
            SIZE sz; sz.cx = cachedW; sz.cy = cachedH;
            BLENDFUNCTION bf; bf.BlendOp = 0; bf.BlendFlags = 0; bf.SourceConstantAlpha = 255; bf.AlphaFormat = 1;
            UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref sz, memDc, ref src, 0, ref bf, ULW_ALPHA);
            if (!shown || lastW != rect.Width || lastH != rect.Height)
            {
                lastW = rect.Width; lastH = rect.Height;
                SetWindowPos(Handle, new IntPtr(-1), rect.Left, rect.Top, rect.Width, rect.Height, SWP_NOACTIVATE);
            }
            if (!shown)
            {
                ShowWindow(Handle, SW_SHOWNOACTIVATE);
                shown = true;
            }
        }

        public void HideOverlay()
        {
            if (IsHandleCreated) { try { ShowWindow(Handle, 0); } catch { } }
            shown = false;
        }
    }

    /// <summary>Win32 helpers for locating the foreground game's client area on screen.</summary>
    public static class GraphOverlayNative
    {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hWnd, ref POINT p);

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }

        /// <summary>Returns the foreground window's client rectangle in screen pixels if its process id matches.</summary>
        public static bool TryGetForegroundClient(int pid, out Rectangle client)
        {
            client = Rectangle.Empty;
            if (pid <= 0) return false;
            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero) return false;
            uint wpid;
            GetWindowThreadProcessId(h, out wpid);
            if ((int)wpid != pid) return false;
            RECT rc;
            if (!GetClientRect(h, out rc)) return false;
            int w = rc.Right - rc.Left, hh = rc.Bottom - rc.Top;
            if (w <= 0 || hh <= 0) return false;
            POINT org; org.X = 0; org.Y = 0;
            if (!ClientToScreen(h, ref org)) return false;
            client = new Rectangle(org.X, org.Y, w, hh);
            return true;
        }

        public static bool TryGetForegroundPid(out int pid)
        {
            pid = 0;
            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero) return false;
            uint wpid;
            GetWindowThreadProcessId(h, out wpid);
            pid = (int)wpid;
            return pid != 0;
        }
    }
}