using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PerfHud
{
    /// <summary>Click-through, non-activating topmost desktop overlay that paints the OSD text block + smooth graph directly on the desktop.</summary>
    public class DesktopOsdOverlay : Form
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
        const int WS_EX_TOPMOST = 1;
        const uint SWP_NOACTIVATE = 0x0010;
        const int SW_SHOWNOACTIVATE = 4;

        bool shown;
        int lastX, lastY, lastW, lastH;
        Bitmap bmp;
        byte[] bytes;
        IntPtr memDc, hbmp, oldObj, bits;
        int bufW, bufH;
        Font renderFont;
        float renderCw;
        int renderPct = -1;

        void EnsureRenderFont(int pct)
        {
            if (renderFont != null && renderPct == pct) return;
            try { if (renderFont != null) renderFont.Dispose(); } catch { }
            renderPct = pct;
            float lh = 10.4f * pct / 100f;
            float fontPx = Math.Max(6f, lh * 0.94f);
            renderFont = new Font("Consolas", fontPx, FontStyle.Regular, GraphicsUnit.Pixel);
            using (Bitmap probe = new Bitmap(1, 1))
            using (Graphics pg = Graphics.FromImage(probe))
                renderCw = pg.MeasureString("MMMMMMMMMM", renderFont, 10000, StringFormat.GenericTypographic).Width / 10f;
            if (renderCw < 1f) renderCw = 6f * pct / 100f;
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

        public DesktopOsdOverlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.Black;
            Text = "PerfHUD Desktop OSD";
            Size = new Size(1, 1);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOUSEACTIVATE) { m.Result = new IntPtr(MA_NOACTIVATE); return; }
            base.WndProc(ref m);
        }

        void DisposeBuffer()
        {
            try { if (memDc != IntPtr.Zero && oldObj != IntPtr.Zero) SelectObject(memDc, oldObj); } catch { }
            try { if (hbmp != IntPtr.Zero) DeleteObject(hbmp); } catch { }
            try { if (memDc != IntPtr.Zero) DeleteDC(memDc); } catch { }
            try { if (bmp != null) bmp.Dispose(); } catch { }
            memDc = IntPtr.Zero; hbmp = IntPtr.Zero; oldObj = IntPtr.Zero; bits = IntPtr.Zero;
            bmp = null; bytes = null; bufW = 0; bufH = 0;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeBuffer();
                try { if (renderFont != null) renderFont.Dispose(); } catch { }
                renderFont = null; renderPct = -1;
            }
            base.Dispose(disposing);
        }

        static Color HexColor(string hex, Color fallback)
        {
            try
            {
                if (string.IsNullOrEmpty(hex)) return fallback;
                string h = hex.Trim().TrimStart('#');
                int v = int.Parse(h, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture);
                if (h.Length <= 6) return Color.FromArgb(255, (v >> 16) & 255, (v >> 8) & 255, v & 255);
                int a = (v >> 24) & 255;
                if (a <= 0) a = 1;
                return Color.FromArgb(a, (v >> 16) & 255, (v >> 8) & 255, v & 255);
            }
            catch { return fallback; }
        }

        static GraphicsPath Round(RectangleF r, float radius)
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

        /// <summary>Render and position the desktop OSD. rows is the same line list used by the preview window.</summary>
        public void Render(List<OsdPreviewLine> rows, float[] samples, int count, float maxMs,
            int graphRow, int graphRows, int graphCols, int pct, string anchor, int posX, int posY, float opacity, bool smoothGraph, string monitorDeviceName = "")
        {
            if (rows == null || rows.Count == 0) { HideOverlay(); return; }
            if (pct < 50) pct = 50; if (pct > 600) pct = 600;

            EnsureRenderFont(pct);
            Font font = renderFont;
            float cw = renderCw;
            float lh = 10.4f * pct / 100f;
            const float padX = 3f, padY = 2f;

            int maxCols = 8;
            for (int i = 0; i < rows.Count; i++)
            {
                int len = ((rows[i].Label ?? "").Length + (rows[i].Value ?? "").Length);
                if (len > maxCols) maxCols = len;
            }
            int winW = Math.Max(40, (int)Math.Ceiling(maxCols * cw + padX * 2f + 2f));
            int winH = Math.Max(18, (int)Math.Ceiling(rows.Count * lh + padY * 2f));

            Rectangle scr = DisplayUtil.Resolve(monitorDeviceName).Bounds;
            string a = (anchor ?? "TR").ToUpperInvariant();
            int sx, sy;
            if (a == "CUSTOM") { sx = posX; sy = posY; }
            else if (a == "TL") { sx = scr.Left + 2; sy = scr.Top + 2; }
            else if (a == "BL") { sx = scr.Left + 2; sy = scr.Bottom - winH - 2; }
            else if (a == "BR") { sx = scr.Right - winW - 2; sy = scr.Bottom - winH - 2; }
            else { sx = scr.Right - winW - 2; sy = scr.Top + 2; }
            sx = Math.Max(scr.Left, Math.Min(sx, scr.Right - winW));
            sy = Math.Max(scr.Top, Math.Min(sy, scr.Bottom - winH));

            if (!IsHandleCreated) CreateHandle();
            if (bufW != winW || bufH != winH || bmp == null || memDc == IntPtr.Zero || hbmp == IntPtr.Zero)
            {
                DisposeBuffer();
                bufW = winW; bufH = winH;
                bmp = new Bitmap(bufW, bufH, PixelFormat.Format32bppPArgb);
                bytes = new byte[bufW * 4 * bufH];
                memDc = CreateCompatibleDC(IntPtr.Zero);
                BITMAPINFO bi = new BITMAPINFO();
                bi.biSize = Marshal.SizeOf(typeof(BITMAPINFO));
                bi.biWidth = bufW; bi.biHeight = -bufH;
                bi.biPlanes = 1; bi.biBitCount = 32; bi.biCompression = 0;
                hbmp = CreateDIBSection(memDc, ref bi, 0, out bits, IntPtr.Zero, 0);
                if (hbmp == IntPtr.Zero) { DisposeBuffer(); return; }
                oldObj = SelectObject(memDc, hbmp);
            }

            // desktop wallpapers are often bright; keep a sensible legibility floor even if in-game opacity is set low
            float vis = Math.Max(opacity, 0.75f);
            int alpha = Math.Max(20, Math.Min(255, (int)Math.Round(255f * vis)));
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                // no backdrop box: only text + soft dark outline, transparent like the in-game RTSS OSD
                using (StringFormat tsf = StringFormat.GenericTypographic)
                {
                    int shadowA = (int)(alpha * 0.85f);
                    for (int i = 0; i < rows.Count; i++)
                    {
                        OsdPreviewLine pl = rows[i];
                        string label = pl.Label ?? "";
                        string value = pl.Value ?? "";
                        float ly = padY + i * lh;
                        Color lc = HexColor(pl.LabelColorHex, Color.FromArgb(180, 180, 180));
                        Color vc = HexColor(pl.ColorHex, Color.FromArgb(237, 237, 237));
                        // hex colors already carry the configured opacity in their alpha channel; desktop overlay uses the legibility floor instead
                        int ta = (int)(255f * vis);
                        lc = Color.FromArgb(ta, lc.R, lc.G, lc.B);
                        vc = Color.FromArgb(ta, vc.R, vc.G, vc.B);
                        bool isGraphRow = pl.RowId == "graph";
                        using (SolidBrush shb = new SolidBrush(Color.FromArgb(shadowA, 0, 0, 0)))
                        {
                            if (!pl.IsRaw && label.Length > 0)
                            {
                                g.DrawString(label, font, shb, padX + 1.2f, ly + 1.2f, tsf);
                                g.DrawString(label, font, shb, padX - 0.8f, ly, tsf);
                                g.DrawString(label, font, shb, padX + 1.2f, ly, tsf);
                                g.DrawString(label, font, shb, padX, ly + 1.4f, tsf);
                            }
                            if (value.Length > 0 && !isGraphRow)
                            {
                                float vx = pl.IsRaw ? padX : padX + label.Length * cw;
                                g.DrawString(value, font, shb, vx + 1.2f, ly + 1.2f, tsf);
                                g.DrawString(value, font, shb, vx - 0.8f, ly, tsf);
                                g.DrawString(value, font, shb, vx + 1.2f, ly, tsf);
                                g.DrawString(value, font, shb, vx, ly + 1.4f, tsf);
                            }
                        }
                        using (SolidBrush lb = new SolidBrush(lc))
                        using (SolidBrush vb = new SolidBrush(vc))
                        {
                            if (!pl.IsRaw && label.Length > 0)
                                g.DrawString(label, font, lb, padX, ly, tsf);
                            if (value.Length > 0 && !isGraphRow)
                            {
                                float vx = pl.IsRaw ? padX : padX + label.Length * cw;
                                g.DrawString(value, font, vb, vx, ly, tsf);
                            }
                        }
                    }
                }

                // smooth frame-time curve in the same block position as the in-game OSD
                if (smoothGraph && samples != null && count >= 2 && graphRow >= 0 && graphRows > 0)
                {
                    string firstLabel = graphRow < rows.Count ? (rows[graphRow].Label ?? "") : "";
                    float gx = padX + (firstLabel.Length + 1) * cw;
                    float gy = padY + graphRow * lh;
                    float gw = Math.Max(8, graphCols) * cw;
                    float gh = graphRows * lh;
                    Color gcol = HexColor(graphRow < rows.Count ? rows[graphRow].ColorHex : "9CF06E", Color.FromArgb(200, 200, 200));
                    float gop = Math.Max(0.08f, Math.Min(1f, vis));
                    SmoothGraphRenderer.Draw(g, new RectangleF(gx, gy, gw, gh), samples, count, Math.Max(5f, maxMs),
                        Color.FromArgb(255, gcol.R, gcol.G, gcol.B), gop);
                }
            }

            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, bufW, bufH), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                int rowBytes = bufW * 4;
                if (bd.Stride == rowBytes) Marshal.Copy(bd.Scan0, bytes, 0, rowBytes * bufH);
                else
                {
                    for (int y = 0; y < bufH; y++)
                        Marshal.Copy(new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride), bytes, y * rowBytes, rowBytes);
                }
            }
            finally { bmp.UnlockBits(bd); }
            Marshal.Copy(bytes, 0, bits, bytes.Length);

            POINT dst; dst.X = sx; dst.Y = sy;
            POINT src; src.X = 0; src.Y = 0;
            SIZE sz; sz.cx = bufW; sz.cy = bufH;
            BLENDFUNCTION bf; bf.BlendOp = 0; bf.BlendFlags = 0; bf.SourceConstantAlpha = 255; bf.AlphaFormat = 1;
            UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref sz, memDc, ref src, 0, ref bf, ULW_ALPHA);
            if (!shown || lastX != sx || lastY != sy || lastW != bufW || lastH != bufH)
            {
                lastX = sx; lastY = sy; lastW = bufW; lastH = bufH;
                SetWindowPos(Handle, new IntPtr(-1), sx, sy, bufW, bufH, SWP_NOACTIVATE);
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

    /// <summary>Detects a true fullscreen non-desktop foreground window so the desktop OSD yields to in-game / fullscreen video.</summary>
    public static class DesktopOverlayNative
    {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }

        public static bool IsForegroundFullscreen()
        {
            try
            {
                IntPtr h = GetForegroundWindow();
                if (h == IntPtr.Zero) return false;
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                if (pid == 0) return false;
                string pname = "";
                try { using (Process p = Process.GetProcessById((int)pid)) pname = p.ProcessName; } catch { }
                if (string.Equals(pname, "explorer", StringComparison.OrdinalIgnoreCase)) return false;
                if (pname.IndexOf("PerfHUD", StringComparison.OrdinalIgnoreCase) >= 0) return false;
                RECT rc;
                if (!GetWindowRect(h, out rc)) return false;
                int w = rc.Right - rc.Left, hh = rc.Bottom - rc.Top;
                Screen[] screens = DisplayUtil.All;
                for (int i = 0; i < screens.Length; i++)
                {
                    Rectangle scr = screens[i].Bounds;
                    if (w >= scr.Width && hh >= scr.Height && rc.Left <= scr.Left && rc.Top <= scr.Top && rc.Right >= scr.Right && rc.Bottom >= scr.Bottom)
                        return true;
                }
                return false;
            }
            catch { return false; }
        }
    }
}