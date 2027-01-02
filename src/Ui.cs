using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PerfHud
{
    public static class Theme
    {
        // v2.68: 可切换界面风格（classic = 经典黑白 / thermal = Thermal HUD 深海军蓝）
        public static bool IsThermal;
        public static string StyleName = "classic";

        public static Color Bg, SideBg, ContentBg, Card, Card2, Field, Border;
        public static Color Text, Sub, Muted, Dim;
        public static Color Cyan, Violet, Green, Amber, Pink;

        // 风格化绘制用的语义色（经典黑白模式保持原有灰阶观感）
        public static Color CardTop, CardBottom, CardBorder, CardEdge;
        public static Color OptionOff, OptionOn, OptionHover, Outline, OutlineHover, OptionOnBorder;
        public static Color FieldFocus, SwitchOff, SideGlow, SideDivider, SideTop, SideBottom, HeaderLine, Ink;

        static readonly int[] GrayStops = new int[] { 0, 20, 45, 90, 150, 210, 255 };
        static readonly int[][] ThermalStops = new int[][]
        {
            new int[] { 3, 8, 16 },
            new int[] { 11, 23, 39 },
            new int[] { 27, 47, 72 },
            new int[] { 64, 92, 125 },
            new int[] { 126, 153, 185 },
            new int[] { 202, 218, 237 },
            new int[] { 250, 252, 255 }
        };

        /// <summary>把原有灰阶亮度映射到当前主题的色阶；经典模式完全保持 (v,v,v)。</summary>
        public static Color G(int v)
        {
            if (v < 0) v = 0; if (v > 255) v = 255;
            if (!IsThermal) return Color.FromArgb(v, v, v);
            for (int i = 0; i < GrayStops.Length - 1; i++)
            {
                int a = GrayStops[i], b = GrayStops[i + 1];
                if (v <= b)
                {
                    float t = (v - a) / (float)Math.Max(1, b - a);
                    int[] ca = ThermalStops[i], cb = ThermalStops[i + 1];
                    return Color.FromArgb(
                        (int)Math.Round(ca[0] + (cb[0] - ca[0]) * t),
                        (int)Math.Round(ca[1] + (cb[1] - ca[1]) * t),
                        (int)Math.Round(ca[2] + (cb[2] - ca[2]) * t));
                }
            }
            return Color.FromArgb(250, 252, 255);
        }

        public static Color AccentFor(string key, int fallbackIndex)
        {
            if (!IsThermal) return fallbackIndex == 0 ? Cyan : Violet;
            int h = 0;
            if (!string.IsNullOrEmpty(key))
                for (int i = 0; i < key.Length; i++) h = (h * 31 + key[i]) & 0x7fffffff;
            int pick = h % 3;
            return pick == 0 ? Amber : (pick == 1 ? Cyan : Violet);
        }

        public static void ApplyStyle(string style)
        {
            bool thermal = string.Equals((style ?? "").Trim(), "thermal", StringComparison.OrdinalIgnoreCase);
            IsThermal = thermal;
            StyleName = thermal ? "thermal" : "classic";
            if (!thermal)
            {
                Bg = Color.FromArgb(11, 11, 11);
                SideBg = Color.FromArgb(13, 13, 13);
                ContentBg = Color.FromArgb(15, 15, 15);
                Card = Color.FromArgb(22, 22, 22);
                Card2 = Color.FromArgb(18, 18, 18);
                Field = Color.FromArgb(16, 16, 16);
                Border = Color.FromArgb(43, 43, 43);
                Text = Color.FromArgb(237, 237, 237);
                Sub = Color.FromArgb(198, 198, 198);
                Muted = Color.FromArgb(151, 151, 151);
                Dim = Color.FromArgb(104, 104, 104);
                Cyan = Color.FromArgb(167, 167, 167);
                Violet = Color.FromArgb(146, 146, 146);
                Green = Color.FromArgb(175, 175, 175);
                Amber = Color.FromArgb(199, 199, 199);
                Pink = Color.FromArgb(163, 163, 163);
                CardTop = Color.FromArgb(26, 26, 26);
                CardBottom = Color.FromArgb(19, 19, 19);
                CardBorder = Color.FromArgb(43, 43, 43);
                CardEdge = Color.FromArgb(56, 56, 56);
                OptionOff = Color.FromArgb(18, 18, 18);
                OptionOn = Color.FromArgb(32, 32, 32);
                OptionHover = Color.FromArgb(31, 31, 31);
                Outline = Color.FromArgb(50, 50, 50);
                OutlineHover = Color.FromArgb(86, 86, 86);
                OptionOnBorder = Color.FromArgb(93, 93, 93);
                FieldFocus = Color.FromArgb(19, 19, 19);
                SwitchOff = Color.FromArgb(46, 46, 46);
                SideGlow = Color.FromArgb(99, 99, 99);
                SideDivider = Color.FromArgb(33, 33, 33);
                SideTop = Color.FromArgb(17, 17, 17);
                SideBottom = Color.FromArgb(11, 11, 11);
                HeaderLine = Color.FromArgb(36, 36, 36);
                Ink = Color.FromArgb(14, 14, 14);
            }
            else
            {
                Bg = Color.FromArgb(6, 12, 22);
                SideBg = Color.FromArgb(8, 16, 29);
                ContentBg = Color.FromArgb(7, 14, 25);
                Card = Color.FromArgb(18, 32, 51);
                Card2 = Color.FromArgb(13, 25, 42);
                Field = Color.FromArgb(10, 22, 38);
                Border = Color.FromArgb(33, 54, 80);
                Text = Color.FromArgb(244, 248, 255);
                Sub = Color.FromArgb(201, 216, 235);
                Muted = Color.FromArgb(143, 165, 191);
                Dim = Color.FromArgb(92, 115, 142);
                Cyan = Color.FromArgb(42, 214, 232);
                Violet = Color.FromArgb(154, 107, 255);
                Green = Color.FromArgb(68, 214, 160);
                Amber = Color.FromArgb(255, 170, 43);
                Pink = Color.FromArgb(240, 108, 216);
                CardTop = Color.FromArgb(24, 41, 63);
                CardBottom = Color.FromArgb(15, 28, 47);
                CardBorder = Color.FromArgb(36, 58, 86);
                CardEdge = Color.FromArgb(58, 92, 130);
                OptionOff = Color.FromArgb(14, 27, 45);
                OptionOn = Color.FromArgb(27, 47, 73);
                OptionHover = Color.FromArgb(22, 39, 61);
                Outline = Color.FromArgb(38, 62, 92);
                OutlineHover = Color.FromArgb(78, 116, 154);
                OptionOnBorder = Color.FromArgb(58, 112, 148);
                FieldFocus = Color.FromArgb(14, 31, 52);
                SwitchOff = Color.FromArgb(42, 64, 92);
                SideGlow = Color.FromArgb(42, 120, 160);
                SideDivider = Color.FromArgb(26, 44, 68);
                SideTop = Color.FromArgb(10, 20, 36);
                SideBottom = Color.FromArgb(6, 12, 22);
                HeaderLine = Color.FromArgb(27, 45, 68);
                Ink = Color.FromArgb(6, 16, 28);
            }
        }

        static Theme() { ApplyStyle("classic"); }
    }

    public static class UiDraw
    {
        public static GraphicsPath Round(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            // GDI+ throws ArgumentException ("参数无效") for negative/zero-sized rectangles
            if (r.Width <= 0.01f || r.Height <= 0.01f) return p;
            radius = Math.Max(0f, radius);
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color c)
        {
            if (r.Width <= 0.01f || r.Height <= 0.01f) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Round(r, radius))
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void FillRoundGradient(Graphics g, RectangleF r, float radius, Color c1, Color c2, float angle)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Round(r, radius))
            using (LinearGradientBrush b = new LinearGradientBrush(r, c1, c2, angle)) g.FillPath(b, p);
        }

        public static void DrawRound(Graphics g, RectangleF r, float radius, Color c, float width)
        {
            if (r.Width <= 0.01f || r.Height <= 0.01f || width <= 0f) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Round(r, radius))
            using (Pen pen = new Pen(c, width)) g.DrawPath(pen, p);
        }

        public static Font Font(float scale, float px, bool bold)
        {
            return new Font("Microsoft YaHei UI", px * scale, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }

        public static Font Mono(float scale, float px, bool bold)
        {
            return new Font("Consolas", px * scale, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }
    }

    public class ModernButton : Control
    {
        readonly float scale;
        readonly bool accent;
        bool hover, down;
        float hoverT;
        System.Windows.Forms.Timer anim;
        public Color BgColor = Theme.Card;

        static Color Mix(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f; if (t > 1f) t = 1f;
            return Color.FromArgb((int)Math.Round(a.A + (b.A - a.A) * t), (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t), (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public ModernButton(float scale, string text, bool accent)
        {
            this.scale = scale; this.accent = accent;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Text = text;
            Font = UiDraw.Font(scale, 12.5f, accent);
            Cursor = Cursors.Hand;
            TabStop = false;
            BackColor = Theme.Card;
            anim = new System.Windows.Forms.Timer();
            anim.Interval = 10; // v2.60: 15ms -> 10ms，悬停/按压动画更跟手
            anim.Tick += delegate
            {
                float target = hover ? 1f : 0f;
                float d = target - hoverT;
                if (Math.Abs(d) < 0.02f) { hoverT = target; anim.Stop(); Invalidate(); return; }
                hoverT += d * 0.30f;
                Invalidate();
            };
            MouseEnter += delegate { hover = true; if (!anim.Enabled) anim.Start(); Invalidate(); };
            MouseLeave += delegate { hover = false; down = false; if (!anim.Enabled) anim.Start(); Invalidate(); };
            MouseDown += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Invalidate(); } };
            MouseUp += delegate { down = false; Invalidate(); };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && anim != null) { try { anim.Stop(); anim.Dispose(); } catch { } anim = null; }
            base.Dispose(disposing);
        }

        public void SetSmall(bool small)
        {
            Font = UiDraw.Font(scale, 11.5f, false);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BgColor);
            RectangleF r = new RectangleF(1, 1, Width - 2, Height - 2);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (accent)
            {
                Color c1 = Mix(Theme.Cyan, Theme.G(186), hoverT);
                Color c2 = Mix(Theme.Violet, Theme.G(163), hoverT);
                if (down) { c1 = Mix(c1, Theme.G(141), 0.5f); c2 = Mix(c2, Theme.G(118), 0.5f); }
                UiDraw.FillRoundGradient(g, r, 9f * scale, c1, c2, 0f);
            }
            else
            {
                Color normal = Theme.G(30), hot = Theme.G(40);
                Color fill = down ? Theme.G(32) : Mix(normal, hot, hoverT);
                UiDraw.FillRound(g, r, 9f * scale, fill);
                UiDraw.DrawRound(g, r, 9f * scale, Mix(Theme.Border, Theme.G(92), hoverT), Math.Max(1f, scale));
            }
            Color tc = accent ? Theme.G(14) : Theme.Text;
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center; sf.FormatFlags = StringFormatFlags.NoWrap;
                using (SolidBrush b = new SolidBrush(tc))
                    g.DrawString(Text, Font, b, new RectangleF(0, 0, Width, Height), sf);
            }
        }
    }

    public class WinButton : Control
    {
        readonly float scale;
        readonly bool close;
        bool hover;
        public WinButton(float scale, bool close)
        {
            this.scale = scale; this.close = close;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            BackColor = Theme.ContentBg;
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; Invalidate(); };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.ContentBg);
            if (hover)
                UiDraw.FillRound(g, new RectangleF(1, 1, Width - 2, Height - 2), 8f * scale,
                    close ? Theme.G(66) : Theme.G(42));
            using (Pen p = new Pen(close ? (hover ? Theme.G(224) : Theme.Muted) : Theme.Muted, 1.5f * scale))
            {
                float cx = Width / 2f, cy = Height / 2f, d = 4.5f * scale;
                if (close)
                {
                    g.DrawLine(p, cx - d, cy - d, cx + d, cy + d);
                    g.DrawLine(p, cx + d, cy - d, cx - d, cy + d);
                }
                else g.DrawLine(p, cx - d, cy, cx + d, cy);
            }
        }
    }

    /// <summary>Thin invisible hit strip along the borderless panel edges; drag to resize (uniform zoom).</summary>
    public class ResizeGrip : Control
    {
        readonly float scale;
        readonly bool deco;
        bool hover;
        public ResizeGrip(float scale, bool deco)
        {
            this.scale = scale; this.deco = deco;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            TabStop = false;
            MouseEnter += delegate { if (deco) { hover = true; Invalidate(); } };
            MouseLeave += delegate { if (deco) { hover = false; Invalidate(); } };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            if (!deco) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(hover ? Theme.Cyan : Theme.Dim, Math.Max(1.2f, 1.3f * scale)))
            {
                float step = 3.2f * scale, len = 2.8f * scale;
                float x0 = Width - 2.5f * scale, y0 = Height - 2.5f * scale;
                for (int i = 0; i < 3; i++)
                {
                    float x = x0 - i * step, y = y0 - i * step;
                    g.DrawLine(p, x - len, y, x, y - len);
                }
            }
        }
    }

    public class NavButton : Control
    {
        readonly float scale;
        bool hover;
        float hoverT, selT;
        System.Windows.Forms.Timer anim;
        public bool Selected;
        public string Glyph = "";
        static Color Mix(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f; if (t > 1f) t = 1f;
            return Color.FromArgb((int)Math.Round(a.A + (b.A - a.A) * t), (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t), (int)Math.Round(a.B + (b.B - a.B) * t));
        }
        public NavButton(float scale, string glyph, string text)
        {
            this.scale = scale; Glyph = glyph; Text = text;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = UiDraw.Font(scale, 13.2f, false);
            Cursor = Cursors.Hand;
            BackColor = Theme.SideBg;
            anim = new System.Windows.Forms.Timer();
            anim.Interval = 10; // v2.60: 15ms -> 10ms，悬停/按压动画更跟手
            anim.Tick += delegate
            {
                float th = hover ? 1f : 0f, ts = Selected ? 1f : 0f;
                bool done = true;
                float dh = th - hoverT, ds = ts - selT;
                if (Math.Abs(dh) < 0.02f) hoverT = th; else { hoverT += dh * 0.32f; done = false; }
                if (Math.Abs(ds) < 0.02f) selT = ts; else { selT += ds * 0.32f; done = false; }
                if (done) anim.Stop();
                Invalidate();
            };
            MouseEnter += delegate { hover = true; if (!anim.Enabled) anim.Start(); Invalidate(); };
            MouseLeave += delegate { hover = false; if (!anim.Enabled) anim.Start(); Invalidate(); };
        }
        public void SetSelected(bool v)
        {
            Selected = v;
            if (IsHandleCreated && anim != null && !anim.Enabled) anim.Start();
            Invalidate();
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing && anim != null) { try { anim.Stop(); anim.Dispose(); } catch { } anim = null; }
            base.Dispose(disposing);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.SideBg);
            RectangleF r = new RectangleF(1, 1, Width - 2, Height - 2);
            float s = Math.Max(selT, hoverT * 0.55f);
            if (selT > 0.01f)
            {
                if (Theme.IsThermal)
                {
                    UiDraw.FillRoundGradient(g, r, 10f * scale, Mix(Theme.SideBg, Theme.OptionOn, selT), Mix(Theme.SideBg, Theme.Card2, selT), 0f);
                    UiDraw.DrawRound(g, r, 10f * scale, Mix(Theme.Border, Theme.OptionOnBorder, selT), Math.Max(1f, scale));
                }
                else
                {
                    UiDraw.FillRoundGradient(g, r, 10f * scale, Color.FromArgb((int)(20 * selT + 10 * (1 - selT)), 17, 31), Color.FromArgb((int)(26 * selT + 10 * (1 - selT)), 17, 31), 0f);
                    UiDraw.DrawRound(g, r, 10f * scale, Color.FromArgb((int)(35 * selT), 93, 118), 1f);
                }
                if (selT > 0.05f)
                {
                    using (GraphicsPath p = UiDraw.Round(r, 10f * scale)) g.SetClip(p);
                    using (LinearGradientBrush bg = new LinearGradientBrush(new RectangleF(0, 0, 4 * scale, Height), Color.FromArgb((int)(255 * selT), Theme.Cyan), Color.FromArgb((int)(255 * selT), Theme.Violet), 90f))
                        g.FillRectangle(bg, 0, 0, 3.2f * scale, Height);
                    g.ResetClip();
                }
            }
            else if (hoverT > 0.01f)
            {
                if (Theme.IsThermal) UiDraw.FillRound(g, r, 10f * scale, Mix(Theme.SideBg, Theme.OptionHover, hoverT));
                else UiDraw.FillRound(g, r, 10f * scale, Color.FromArgb((int)(16 * hoverT), 26, 43));
            }
            Color glyphCol = Mix(Theme.Dim, Mix(Theme.Sub, Theme.Cyan, selT), Math.Max(selT, hoverT));
            Color textCol = Mix(Theme.Muted, Mix(Theme.Sub, Theme.Text, selT), Math.Max(selT, hoverT));
            using (Font gf = UiDraw.Font(scale, 13f, true))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                using (SolidBrush gb = new SolidBrush(glyphCol))
                    g.DrawString(Glyph, gf, gb, new RectangleF(6 * scale, 0, 26 * scale, Height), sf);
                sf.Alignment = StringAlignment.Near;
                using (SolidBrush tb = new SolidBrush(textCol))
                    g.DrawString(Text, Font, tb, new RectangleF(38 * scale, 0, Width - 42 * scale, Height), sf);
            }
        }
    }

    public class OptionItem : Control
    {
        readonly float scale;
        string title, desc;
        bool hover;
        bool isChecked;
        bool hasBindChip, bindActive, hoverBind, downOnBind;
        string bindChipText = "传感器";
        RectangleF bindRect;
        public event EventHandler CheckedChanged;
        public event EventHandler BindClicked;
        public bool Checked
        {
            get { return isChecked; }
            set { if (isChecked == value) return; isChecked = value; Invalidate(); }
        }
        public void SetChecked(bool v) { isChecked = v; Invalidate(); }
        public void SetDesc(string d)
        {
            d = d ?? "";
            if (desc != d) { desc = d; Invalidate(); }
        }
        public void EnableBindChip(string text)
        {
            hasBindChip = true;
            if (!string.IsNullOrEmpty(text)) bindChipText = text;
            Invalidate();
        }
        public void SetBindState(bool active, string text)
        {
            if (!string.IsNullOrEmpty(text)) bindChipText = text;
            if (bindActive != active) { bindActive = active; }
            Invalidate();
        }

        public OptionItem(float scale, string title, string desc)
        {
            this.scale = scale; this.title = title ?? ""; this.desc = desc ?? "";
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Card;
            Font = UiDraw.Font(scale, 12.5f, false);
            Cursor = Cursors.Hand;
            TabStop = false;
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; hoverBind = false; Invalidate(); };
            MouseMove += delegate(object o, MouseEventArgs e)
            {
                bool hb = hasBindChip && bindRect.Contains(e.X, e.Y);
                if (hb != hoverBind) { hoverBind = hb; Cursor = Cursors.Hand; Invalidate(); }
            };
            MouseDown += delegate(object o, MouseEventArgs e)
            {
                downOnBind = e.Button == MouseButtons.Left && hasBindChip && bindRect.Contains(e.X, e.Y);
                if (downOnBind) Invalidate();
            };
            MouseUp += delegate(object o, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) { downOnBind = false; return; }
                bool wasBind = downOnBind;
                downOnBind = false;
                if (wasBind)
                {
                    EventHandler bh = BindClicked;
                    if (bh != null) bh(this, EventArgs.Empty);
                    Invalidate();
                    return;
                }
                if (ClientRectangle.Contains(e.Location))
                {
                    isChecked = !isChecked;
                    Invalidate();
                    EventHandler h = CheckedChanged;
                    if (h != null) h(this, EventArgs.Empty);
                }
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            Color fill = isChecked ? Theme.OptionOn : (hover ? Theme.OptionHover : Theme.OptionOff);
            UiDraw.FillRound(g, r, 10f * scale, fill);
            UiDraw.DrawRound(g, r, 10f * scale, isChecked ? Theme.OptionOnBorder : (hover ? Theme.OutlineHover : Theme.Border), Math.Max(1f, scale));
            float sw = 34 * scale, sh = 18 * scale;
            float sx = Width - sw - 10 * scale, sy = (Height - sh) / 2f;
            float rightReserve = hasBindChip ? 104f * scale : 52f * scale;
            float tw = Math.Max(40f * scale, Width - rightReserve);
            using (StringFormat sf = new StringFormat())
            {
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                using (SolidBrush tb = new SolidBrush(isChecked ? Theme.Text : Theme.Sub))
                using (Font f = UiDraw.Font(scale, 12.5f, isChecked))
                {
                    if (string.IsNullOrEmpty(desc))
                    {
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString(title, f, tb, new RectangleF(12 * scale, 0, tw - 12 * scale, Height), sf);
                    }
                    else
                    {
                        sf.LineAlignment = StringAlignment.Near;
                        g.DrawString(title, f, tb, new RectangleF(12 * scale, 5 * scale, tw - 12 * scale, 18 * scale), sf);
                        sf.LineAlignment = StringAlignment.Near;
                        using (SolidBrush db = new SolidBrush(bindActive && hasBindChip ? Theme.G(178) : Theme.Dim))
                        using (Font df = UiDraw.Font(scale, 10.2f, false))
                            g.DrawString(desc, df, db, new RectangleF(12 * scale, 23 * scale, tw - 12 * scale, 16 * scale), sf);
                    }
                }
            }
            if (hasBindChip)
            {
                float cw = 48 * scale, ch = 20 * scale;
                float cx = sx - cw - 5 * scale, cy = (Height - ch) / 2f;
                bindRect = new RectangleF(cx, cy, cw, ch);
                if (bindActive)
                {
                    UiDraw.FillRound(g, bindRect, 6f * scale, downOnBind ? Theme.G(109) : (hoverBind ? Theme.G(80) : Theme.G(62)));
                    UiDraw.DrawRound(g, bindRect, 6f * scale, Theme.G(142), Math.Max(1f, scale));
                }
                else
                {
                    UiDraw.FillRound(g, bindRect, 6f * scale, downOnBind ? Theme.G(44) : (hoverBind ? Theme.G(38) : Theme.G(23)));
                    UiDraw.DrawRound(g, bindRect, 6f * scale, hoverBind ? Theme.G(92) : Theme.G(50), Math.Max(1f, scale));
                }
                using (StringFormat sf = new StringFormat())
                using (SolidBrush b = new SolidBrush(bindActive ? Theme.G(226) : (hoverBind ? Theme.Text : Theme.Muted)))
                {
                    sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center; sf.FormatFlags = StringFormatFlags.NoWrap;
                    using (Font cf = UiDraw.Font(scale, 9.6f, bindActive))
                        g.DrawString(bindChipText, cf, b, bindRect, sf);
                }
            }
            else bindRect = RectangleF.Empty;
            // pill switch
            RectangleF pr = new RectangleF(sx, sy, sw, sh);
            if (isChecked) UiDraw.FillRoundGradient(g, pr, sh / 2f, Theme.Cyan, Theme.Violet, 0f);
            else UiDraw.FillRound(g, pr, sh / 2f, Theme.SwitchOff);
            float ks = sh - 4 * scale;
            float kx = isChecked ? (sx + sw - ks - 2 * scale) : (sx + 2 * scale);
            using (SolidBrush kb = new SolidBrush(isChecked ? Color.White : Theme.G(178)))
                g.FillEllipse(kb, kx, sy + 2 * scale, ks, ks);
        }
    }

    public class MiniToggle : Control
    {
        readonly float scale;
        bool hover;
        bool isChecked;
        public event EventHandler CheckedChanged;
        public bool Checked { get { return isChecked; } set { isChecked = value; Invalidate(); } }
        public MiniToggle(float scale)
        {
            this.scale = scale;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card; Cursor = Cursors.Hand;
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; Invalidate(); };
            Click += delegate
            {
                isChecked = !isChecked; Invalidate();
                EventHandler h = CheckedChanged; if (h != null) h(this, EventArgs.Empty);
            };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.Clear(Theme.Card); g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF pr = new RectangleF(1, 3 * scale, Width - 2, Height - 6 * scale);
            float rad = pr.Height / 2f;
            if (isChecked) UiDraw.FillRoundGradient(g, pr, rad, Theme.Cyan, Theme.Violet, 0f);
            else UiDraw.FillRound(g, pr, rad, hover ? Theme.G(60) : Theme.G(46));
            float ks = pr.Height - 4 * scale;
            float kx = isChecked ? (pr.Right - ks - 2 * scale) : (pr.X + 2 * scale);
            using (SolidBrush kb = new SolidBrush(isChecked ? Color.White : Theme.G(178)))
                g.FillEllipse(kb, kx, pr.Y + 2 * scale, ks, ks);
        }
    }

    public class GlassCard : Panel
    {
        readonly float scale;
        public GlassCard(float scale)
        {
            this.scale = scale;
            DoubleBuffered = true; ResizeRedraw = true;
            BackColor = Theme.ContentBg;
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.ContentBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(1, 1, Width - 2, Height - 2);
            UiDraw.FillRoundGradient(g, r, 14f * scale, Theme.CardTop, Theme.CardBottom, 90f);
            UiDraw.DrawRound(g, r, 14f * scale, Theme.CardBorder, Math.Max(1f, scale));
            using (Pen hi = new Pen(Theme.CardEdge, Math.Max(1f, scale)))
                g.DrawLine(hi, 18 * scale, 1, Width - 18 * scale, 1);
        }
    }

    public class SectionHeader : Control
    {
        readonly float scale;
        readonly string title, subtitle;
        public SectionHeader(float scale, string title, string subtitle)
        {
            this.scale = scale; this.title = title ?? ""; this.subtitle = subtitle ?? "";
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Theme.IsThermal)
            {
                Color acc = Theme.AccentFor(title, 0);
                UiDraw.FillRound(g, new RectangleF(0, 4 * scale, 4f * scale, Height - 10 * scale), 2f * scale, acc);
                using (Font f = UiDraw.Font(scale, 15f, true))
                using (SolidBrush b = new SolidBrush(acc))
                    g.DrawString(title, f, b, 12 * scale, 1);
            }
            else
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(new RectangleF(0, 4 * scale, 3.5f * scale, Height - 10 * scale), Theme.Cyan, Theme.Violet, 90f))
                    g.FillRectangle(bg, 0, 4 * scale, 3.5f * scale, Height - 10 * scale);
                using (Font f = UiDraw.Font(scale, 15f, true))
                using (SolidBrush b = new SolidBrush(Theme.Text))
                    g.DrawString(title, f, b, 12 * scale, 1);
            }
            if (!string.IsNullOrEmpty(subtitle))
            {
                using (Font f2 = UiDraw.Font(scale, 10.5f, false))
                using (SolidBrush b2 = new SolidBrush(Theme.Muted))
                    g.DrawString(subtitle, f2, b2, 12 * scale, 23 * scale);
            }
        }
    }

    public class LivePill : Control
    {
        readonly float scale;
        string text = "";
        Color dot = Theme.Muted;
        public LivePill(float scale)
        {
            this.scale = scale;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.ContentBg;
            Text = "";
        }
        public void Set(string t, Color c) { if (t != text || c != dot) { text = t; dot = c; Invalidate(); } }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.ContentBg);
            RectangleF r = new RectangleF(1, 1, Width - 2, Height - 2);
            UiDraw.FillRound(g, r, Height / 2f, Theme.G(21));
            UiDraw.DrawRound(g, r, Height / 2f, Theme.G(49), Math.Max(1f, scale));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush db = new SolidBrush(dot))
                g.FillEllipse(db, 12 * scale, Height / 2f - 4 * scale, 8 * scale, 8 * scale);
            using (Font f = UiDraw.Mono(scale, 11.2f, true))
            using (SolidBrush tb = new SolidBrush(dot == Theme.Muted ? Theme.Muted : Theme.Green))
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center; sf.Alignment = StringAlignment.Near; sf.FormatFlags = StringFormatFlags.NoWrap; sf.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(text, f, tb, new RectangleF(28 * scale, 0, Width - 34 * scale, Height), sf);
            }
        }
    }

    public class NoWheelComboBox : ComboBox
    {
        protected override void WndProc(ref Message m)
        {
            // Swallow WM_MOUSEWHEEL / WM_MOUSEHWHEEL so scrolling the panel never changes selection.
            if (m.Msg == 0x020A || m.Msg == 0x020E) return;
            base.WndProc(ref m);
        }
    }

    public class NoWheelNumeric : NumericUpDown
    {
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x020A || m.Msg == 0x020E) return;
            base.WndProc(ref m);
        }
    }

    /// <summary>Dark segmented selector (no dropdown / no mouse-wheel changes).</summary>
    public class ChoiceBar : Control
    {
        readonly float scale;
        readonly string[] options;
        int selected;
        int hover = -1;
        public event EventHandler SelectedIndexChanged;

        public ChoiceBar(float scale, string[] options)
        {
            this.scale = scale;
            this.options = options ?? new string[0];
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Card;
            Font = UiDraw.Font(scale, 11.5f, false);
            Cursor = Cursors.Hand;
            TabStop = false;
            MouseMove += delegate(object o, MouseEventArgs e)
            {
                int h = Hit(e.X);
                if (h != hover) { hover = h; Invalidate(); }
            };
            MouseLeave += delegate { if (hover != -1) { hover = -1; Invalidate(); } };
            MouseDown += delegate(object o, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                int idx = Hit(e.X);
                if (idx < 0) return;
                if (idx != selected)
                {
                    selected = idx; Invalidate();
                    EventHandler eh = SelectedIndexChanged;
                    if (eh != null) eh(this, EventArgs.Empty);
                }
            };
        }
        public int SelectedIndex
        {
            get { return selected; }
            set { int v = Math.Max(0, Math.Min(options.Length - 1, value)); if (selected != v) { selected = v; Invalidate(); } }
        }
        int Hit(int x)
        {
            if (options.Length == 0) return -1;
            float cw = Width / (float)options.Length;
            int idx = (int)(x / cw);
            return (idx >= 0 && idx < options.Length) ? idx : -1;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float gap = 3f * scale;
            float cw = (Width - gap * (options.Length - 1)) / Math.Max(1, options.Length);
            for (int i = 0; i < options.Length; i++)
            {
                RectangleF r = new RectangleF(i * (cw + gap) + 0.5f, 0.5f, cw - 1f, Height - 1f);
                bool sel = i == selected;
                if (sel) UiDraw.FillRoundGradient(g, r, 8f * scale, Theme.Cyan, Theme.Violet, 0f);
                else
                {
                    UiDraw.FillRound(g, r, 8f * scale, i == hover ? Theme.G(35) : Theme.Field);
                    UiDraw.DrawRound(g, r, 8f * scale, i == hover ? Theme.G(86) : Theme.Border, Math.Max(1f, scale));
                }
                using (StringFormat sf = new StringFormat())
                using (SolidBrush b = new SolidBrush(sel ? Theme.G(14) : (i == hover ? Theme.Text : Theme.Sub)))
                {
                    sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center; sf.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(options[i], sel ? UiDraw.Font(scale, 11.5f, true) : Font, b, r, sf);
                }
            }
        }
    }

    /// <summary>Dark numeric stepper with free typing, arrow keys and no mouse-wheel value changes.</summary>
    public class StepInput : Control
    {
        readonly float scale;
        decimal val, min, max, inc;
        int decimals;
        bool hover, editing, replaceOnType, hoverUp, hoverDown;
        string editText = "";
        public event EventHandler ValueChanged;

        public StepInput(float scale, decimal min, decimal max, decimal val, decimal inc, int decimals)
        {
            this.scale = scale; this.min = min; this.max = max; this.inc = inc; this.decimals = decimals;
            this.val = Clamp(val);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Card;
            Font = UiDraw.Mono(scale, 12.5f, true);
            Cursor = Cursors.Hand;
            TabStop = true;
            MouseMove += delegate(object o, MouseEventArgs e)
            {
                bool up = InUp(e.X, e.Y), dn = InDown(e.X, e.Y);
                if (hover == false || up != hoverUp || dn != hoverDown) { hover = true; hoverUp = up; hoverDown = dn; Invalidate(); }
            };
            MouseLeave += delegate { hover = false; hoverUp = false; hoverDown = false; Invalidate(); };
        }
        public decimal Value
        {
            get { return val; }
            set { decimal v = Clamp(value); if (v != val) { val = v; Invalidate(); } }
        }
        public void SetValueSilent(decimal v)
        {
            val = Clamp(v); editing = false; Invalidate();
        }
        decimal Clamp(decimal v) { return v < min ? min : (v > max ? max : v); }
        string FormatNow() { return val.ToString(decimals > 0 ? "F" + decimals : "F0", CultureInfo.InvariantCulture); }
        bool InUp(int x, int y) { return x >= Width - 22 * scale && y < Height / 2f; }
        bool InDown(int x, int y) { return x >= Width - 22 * scale && y >= Height / 2f; }
        void UserSet(decimal nv)
        {
            nv = Clamp(nv);
            if (nv == val) { Invalidate(); return; }
            val = nv; Invalidate();
            EventHandler h = ValueChanged;
            if (h != null) h(this, EventArgs.Empty);
        }
        void CommitEdit()
        {
            if (!editing) return;
            editing = false;
            decimal nv;
            if (decimal.TryParse(editText, NumberStyles.Number, CultureInfo.InvariantCulture, out nv)) UserSet(nv);
            else Invalidate();
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            // deliberately ignore the wheel: it must never change values
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled) return;
            if (!Focused) Focus();
            if (InUp(e.X, e.Y)) { editing = false; UserSet(val + inc); }
            else if (InDown(e.X, e.Y)) { editing = false; UserSet(val - inc); }
            else { editing = true; editText = FormatNow(); replaceOnType = true; Invalidate(); }
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); CommitEdit(); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { if (!Enabled) { editing = false; hover = false; } base.OnEnabledChanged(e); Invalidate(); }
        protected override bool IsInputKey(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            if (k == Keys.Up || k == Keys.Down || k == Keys.Left || k == Keys.Right) return true;
            return base.IsInputKey(keyData);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!Enabled) return;
            e.Handled = true;
            if (e.KeyCode == Keys.Up) { editing = false; UserSet(val + inc); return; }
            if (e.KeyCode == Keys.Down) { editing = false; UserSet(val - inc); return; }
            if (e.KeyCode == Keys.Enter) { CommitEdit(); return; }
            if (e.KeyCode == Keys.Escape) { editing = false; Invalidate(); return; }
            if (e.KeyCode == Keys.Back)
            {
                if (!editing) { editing = true; editText = ""; replaceOnType = false; }
                else if (editText.Length > 0) editText = editText.Substring(0, editText.Length - 1);
                Invalidate();
            }
        }
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (!Enabled) return;
            e.Handled = true;
            char c = e.KeyChar;
            if (!(char.IsDigit(c) || c == '.')) return;
            if (!editing) { editing = true; editText = ""; replaceOnType = false; }
            if (replaceOnType) { editText = ""; replaceOnType = false; }
            if (editText.Length < 9) editText += c;
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            bool foc = Focused && Enabled;
            UiDraw.FillRound(g, r, 8f * scale, Enabled ? Theme.Field : Theme.G(19));
            UiDraw.DrawRound(g, r, 8f * scale, foc ? Theme.Cyan : (hover && Enabled ? Theme.G(86) : Theme.G(50)),
                foc ? Math.Max(1.3f, scale * 1.3f) : Math.Max(1f, scale));
            string txt = editing ? (editText + "|") : (Enabled ? FormatNow() : "--");
            using (SolidBrush tb = new SolidBrush(Enabled ? (editing ? Theme.Cyan : Theme.Text) : Theme.Dim))
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center; sf.Alignment = StringAlignment.Near; sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(txt, Font, tb, new RectangleF(9 * scale, 0, Width - 30 * scale, Height), sf);
            }
            // up/down affordance
            float bx = Width - 15 * scale, by = Height / 2f;
            float tw = 4.2f * scale, th = 3.4f * scale;
            using (SolidBrush ub = new SolidBrush(!Enabled ? Theme.G(65) : (hoverUp ? Theme.Cyan : Theme.Muted)))
                g.FillPolygon(ub, new PointF[] { new PointF(bx - tw, by - 4 * scale), new PointF(bx + tw, by - 4 * scale), new PointF(bx, by - 4 * scale - th) });
            using (SolidBrush db = new SolidBrush(!Enabled ? Theme.G(65) : (hoverDown ? Theme.Cyan : Theme.Muted)))
                g.FillPolygon(db, new PointF[] { new PointF(bx - tw, by + 4 * scale), new PointF(bx + tw, by + 4 * scale), new PointF(bx, by + 4 * scale + th) });
        }
    }

    /// <summary>Small modern live-reading tile: caption + big mono value.</summary>
    public class StatTile : Control
    {
        readonly float scale;
        string caption;
        readonly Color accent;
        string value = "--";
        public StatTile(float scale, string caption, Color accent)
        {
            this.scale = scale; this.caption = caption; this.accent = accent;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
            Font = UiDraw.Mono(scale, 17f, true);
        }
        public void SetValue(string v)
        {
            v = v ?? "--";
            if (v != value) { value = v; Invalidate(); }
        }
        public void SetCaption(string c)
        {
            c = c ?? "";
            if (c != caption) { caption = c; Invalidate(); }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            bool th = Theme.IsThermal;
            UiDraw.FillRoundGradient(g, r, 10f * scale, th ? Theme.CardTop : Theme.G(23), th ? Theme.CardBottom : Theme.G(16), 90f);
            UiDraw.DrawRound(g, r, 10f * scale, th ? Theme.CardBorder : Theme.G(44), Math.Max(1f, scale));
            if (th)
            {
                // Thermal HUD：左侧彩色条 + 更醒目的大号读数
                UiDraw.FillRound(g, new RectangleF(11 * scale, 11 * scale, 3f * scale, Height - 22 * scale), 1.5f * scale, accent);
                using (Font cf = UiDraw.Font(scale, 10.2f, false))
                using (SolidBrush cb = new SolidBrush(Theme.Muted))
                    g.DrawString(caption, cf, cb, 21 * scale, 8 * scale);
                using (Font vf = UiDraw.Mono(scale, 21f, true))
                using (StringFormat sf = new StringFormat())
                using (SolidBrush vb = new SolidBrush(Theme.Text))
                {
                    sf.FormatFlags = StringFormatFlags.NoWrap; sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(value, vf, vb, new RectangleF(11 * scale, 27 * scale, Width - 20 * scale, Height - 33 * scale), sf);
                }
            }
            else
            {
                using (SolidBrush dot = new SolidBrush(accent))
                    g.FillEllipse(dot, 13 * scale, 15 * scale, 5 * scale, 5 * scale);
                using (Font cf = UiDraw.Font(scale, 10.5f, false))
                using (SolidBrush cb = new SolidBrush(Theme.Muted))
                    g.DrawString(caption, cf, cb, 23 * scale, 9 * scale);
                using (StringFormat sf = new StringFormat())
                using (SolidBrush vb = new SolidBrush(Theme.Text))
                {
                    sf.FormatFlags = StringFormatFlags.NoWrap; sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(value, Font, vb, new RectangleF(13 * scale, 34 * scale, Width - 24 * scale, Height - 38 * scale), sf);
                }
            }
        }
    }

    /// <summary>Rounded dark field that hosts a borderless TextBox.</summary>
    public class FieldHost : Panel
    {
        readonly float scale;
        readonly TextBox inner;
        bool foc;
        public FieldHost(float scale, TextBox inner)
        {
            this.scale = scale; this.inner = inner;
            DoubleBuffered = true; ResizeRedraw = true;
            BackColor = Theme.Card;
            Padding = new Padding((int)Math.Round(8 * scale), (int)Math.Round(5 * scale), (int)Math.Round(7 * scale), (int)Math.Round(3 * scale));
            inner.BorderStyle = BorderStyle.None;
            inner.BackColor = Theme.Field;
            inner.ForeColor = Theme.Text;
            inner.Dock = DockStyle.Fill;
            inner.Enter += delegate { foc = true; inner.BackColor = Theme.G(19); Invalidate(); };
            inner.Leave += delegate { foc = false; inner.BackColor = Theme.Field; Invalidate(); };
            Controls.Add(inner);
            Click += delegate { inner.Focus(); };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            UiDraw.FillRound(g, r, 7f * scale, foc ? Theme.G(19) : Theme.Field);
            UiDraw.DrawRound(g, r, 7f * scale, foc ? Theme.Cyan : Theme.G(50), foc ? Math.Max(1.2f, scale * 1.2f) : Math.Max(1f, scale));
        }
    }

    /// <summary>Focusable hotkey recorder: global hotkeys are suspended by PanelForm while focused so combos can be captured.</summary>
    public class HotkeyBox : Control
    {
        readonly float scale;
        string value = "";
        string oldValue = "";
        bool capturing, hover;
        public event EventHandler HotkeyChanged;
        public event EventHandler CaptureStarted;
        public event EventHandler CaptureEnded;

        public HotkeyBox(float scale)
        {
            this.scale = scale;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Card;
            Font = UiDraw.Mono(scale, 12.2f, true);
            Cursor = Cursors.Hand;
            TabStop = true;
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; Invalidate(); };
        }
        public void SetHotkey(string spec)
        {
            value = spec ?? ""; oldValue = value;
            Text = value;
            Invalidate();
        }
        public string GetHotkey() { return value ?? ""; }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (!Focused) Focus();
            if (!capturing) { capturing = true; Invalidate(); RaiseCaptureStarted(); }
        }
        void RaiseCaptureStarted() { EventHandler h = CaptureStarted; if (h != null) h(this, EventArgs.Empty); }
        void RaiseCaptureEnded() { EventHandler h = CaptureEnded; if (h != null) h(this, EventArgs.Empty); }
        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            oldValue = value;
            capturing = true;
            Invalidate();
            RaiseCaptureStarted();
        }
        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            capturing = false;
            Invalidate();
            RaiseCaptureEnded();
        }
        protected override bool IsInputKey(Keys keyData) { return true; }
        static string KeyToken(Keys k)
        {
            if (k >= Keys.F1 && k <= Keys.F24) return "F" + ((int)k - (int)Keys.F1 + 1).ToString(CultureInfo.InvariantCulture);
            if (k >= Keys.A && k <= Keys.Z) return k.ToString();
            if (k >= Keys.D0 && k <= Keys.D9) return ((char)('0' + ((int)k - (int)Keys.D0))).ToString();
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return ((char)('0' + ((int)k - (int)Keys.NumPad0))).ToString();
            if (k == Keys.PrintScreen) return "PrintScreen";
            if (k == Keys.Pause) return "Pause";
            if (k == Keys.Insert) return "Insert";
            if (k == Keys.Home) return "Home";
            if (k == Keys.End) return "End";
            if (k == Keys.PageUp) return "PageUp";
            if (k == Keys.PageDown) return "PageDown";
            if (k == Keys.Space) return "Space";
            return null;
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            if (!capturing) return;
            Keys k = e.KeyCode;
            if (k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu || k == Keys.LWin || k == Keys.RWin || k == Keys.LControlKey || k == Keys.RControlKey || k == Keys.LShiftKey || k == Keys.RShiftKey || k == Keys.LMenu || k == Keys.RMenu) return;
            if (k == Keys.Escape)
            {
                value = oldValue; Text = value; capturing = false; Invalidate();
                return;
            }
            if (k == Keys.Back || k == Keys.Delete) return;
            string token = KeyToken(k);
            if (token == null) return;
            bool ctrl = e.Control, alt = e.Alt, shift = e.Shift;
            bool win = (Control.ModifierKeys & Keys.LWin) != 0 || (Control.ModifierKeys & Keys.RWin) != 0;
            bool isF = k >= Keys.F1 && k <= Keys.F24;
            bool special = k == Keys.PrintScreen || k == Keys.Pause || k == Keys.Insert || k == Keys.Home || k == Keys.End || k == Keys.PageUp || k == Keys.PageDown || k == Keys.Space;
            if (!ctrl && !alt && !shift && !win && !isF && !special) return;
            List<string> parts = new List<string>();
            if (ctrl) parts.Add("Ctrl");
            if (alt) parts.Add("Alt");
            if (shift) parts.Add("Shift");
            if (win) parts.Add("Win");
            parts.Add(token);
            string spec = string.Join("+", parts.ToArray());
            uint mods, vk;
            if (!HotkeyParser.Parse(spec, out mods, out vk)) return;
            value = spec; oldValue = value; Text = value; capturing = false; Invalidate();
            EventHandler h = HotkeyChanged;
            if (h != null) h(this, EventArgs.Empty);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (Width < 2 || Height < 2) return;
            try
            {
                g.Clear(Theme.Card);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float w = Math.Max(2f, Width - 1f), h = Math.Max(2f, Height - 1f);
                RectangleF r = new RectangleF(0.5f, 0.5f, w, h);
                bool active = capturing || Focused;
                UiDraw.FillRound(g, r, Math.Max(1f, 8f * scale), active ? Theme.G(29) : (hover ? Theme.G(24) : Theme.Field));
                UiDraw.DrawRound(g, r, Math.Max(1f, 8f * scale), active ? Theme.Cyan : (hover ? Theme.G(86) : Theme.G(50)), active ? Math.Max(1.3f, scale * 1.3f) : Math.Max(1f, scale));
                string txt = capturing ? "按下组合键… (Esc 取消)" : value;
                Color tc = capturing ? Theme.Cyan : Theme.G(199);
                float fontPx = capturing ? 11.2f : 12.2f;
                using (Font f = capturing ? UiDraw.Font(scale, 11.2f, false) : UiDraw.Mono(scale, 12.2f, true))
                using (SolidBrush b = new SolidBrush(tc))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center; sf.FormatFlags = StringFormatFlags.NoWrap; sf.Trimming = StringTrimming.EllipsisCharacter;
                    float rw = Math.Max(1f, Width - 8f * scale);
                    float rh = Math.Max(1f, Height - 2f);
                    g.DrawString(txt ?? "", f, b, new RectangleF(Math.Max(1f, 4f * scale), 1f, rw, rh), sf);
                }
            }
            catch { try { g.Clear(Theme.Field); } catch { } }
        }
    }

    /// <summary>Simulated game screen preview: draws the OSD block at its real relative position/size and lets the user drag it.</summary>
    public class MonitorPreview : Control
    {
        readonly float scale;
        Config cfg;
        string[] lines = new string[0];
        int virtualW = 3840, virtualH = 2160;
        bool dragging, hovering;
        float dragDX, dragDY;
        public event Action<int, int> PositionChanged;

        public MonitorPreview(float scale)
        {
            this.scale = scale;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
            Cursor = Cursors.Hand;
        }

        public void SetState(Config c, string[] plainLines, int vw, int vh)
        {
            cfg = c;
            lines = plainLines != null ? plainLines : new string[0];
            if (vw > 100) virtualW = vw;
            if (vh > 100) virtualH = vh;
            Invalidate();
        }

        RectangleF ScreenRect()
        {
            float pad = 9f * scale;
            float aw = Math.Max(10f, Width - pad * 2f), ah = Math.Max(10f, Height - pad * 2f);
            float ar = virtualW / (float)virtualH;
            float sw = aw, sh = sw / ar;
            if (sh > ah) { sh = ah; sw = sh * ar; }
            return new RectangleF((Width - sw) / 2f, (Height - sh) / 2f, sw, sh);
        }

        void OsdScreenRect(out float ox, out float oy, out float ow, out float oh)
        {
            ow = 240; oh = 120;
            if (cfg != null)
            {
                int mx = 12;
                for (int i = 0; i < lines.Length; i++) if (lines[i] != null && lines[i].Length > mx) mx = lines[i].Length;
                int owI, ohI;
                OsdComposer.EstimatePixelSize(Math.Max(1, lines.Length), mx, cfg.OsdScalePct, out owI, out ohI);
                ow = owI; oh = ohI;
            }
            else { ow = 240; oh = 120; }
            string a = cfg != null ? (cfg.Anchor ?? "TR").ToUpperInvariant() : "TR";
            if (a == "TL") { ox = 1; oy = 2; }
            else if (a == "BL") { ox = 1; oy = virtualH - oh - 2; }
            else if (a == "BR") { ox = virtualW - ow - 2; oy = virtualH - oh - 2; }
            else if (a == "CUSTOM") { ox = cfg.PosX; oy = cfg.PosY; }
            else { ox = virtualW - ow - 2; oy = 2; }
            if (ox < 0) ox = 0;
            if (oy < 0) oy = 0;
            if (ox > virtualW - 20) ox = virtualW - 20;
            if (oy > virtualH - 20) oy = virtualH - 20;
        }

        RectangleF OsdControlRect()
        {
            float ox, oy, ow, oh;
            OsdScreenRect(out ox, out oy, out ow, out oh);
            RectangleF sr = ScreenRect();
            return new RectangleF(sr.X + ox * sr.Width / virtualW, sr.Y + oy * sr.Height / virtualH,
                Math.Max(4f, ow * sr.Width / virtualW), Math.Max(4f, oh * sr.Height / virtualH));
        }

        static Color RowValueColor(string line)
        {
            string s = (line ?? "").TrimStart();
            if (s.StartsWith("FPS") || s.StartsWith("1%L") || s.StartsWith("0.1%L") || s.StartsWith("FT")) return Theme.G(200);
            if (s.StartsWith("CPU") || s.StartsWith("CORES")) return Theme.G(199);
            if (s.StartsWith("GPU") || s.StartsWith("VRAM")) return Theme.G(162);
            if (s.StartsWith("RAM") || s.StartsWith("GAME")) return Theme.G(185);
            if (s.StartsWith("DISK")) return Theme.G(180);
            return Theme.G(237);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // monitor bezel
            RectangleF bezel = new RectangleF(1, 1, Width - 2, Height - 2);
            using (LinearGradientBrush bb = new LinearGradientBrush(bezel, Theme.G(30), Theme.G(14), 90f))
            using (GraphicsPath bp = UiDraw.Round(bezel, 12f * scale)) g.FillPath(bb, bp);
            UiDraw.DrawRound(g, bezel, 12f * scale, Theme.G(61), Math.Max(1f, scale));
            RectangleF sr = ScreenRect();
            using (GraphicsPath sp = UiDraw.Round(sr, 5f * scale))
            {
                g.SetClip(sp);
                using (LinearGradientBrush bg = new LinearGradientBrush(sr, Theme.G(49), Theme.G(20), 60f))
                    g.FillRectangle(bg, sr);
                // stylised game frame: horizon + diagonal light shafts
                using (SolidBrush hill = new SolidBrush(Theme.G(35)))
                {
                    PointF[] pts = new PointF[] {
                        new PointF(sr.Left, sr.Bottom), new PointF(sr.Left, sr.Bottom - sr.Height * 0.20f),
                        new PointF(sr.Left + sr.Width * 0.26f, sr.Bottom - sr.Height * 0.36f),
                        new PointF(sr.Left + sr.Width * 0.52f, sr.Bottom - sr.Height * 0.24f),
                        new PointF(sr.Left + sr.Width * 0.78f, sr.Bottom - sr.Height * 0.42f),
                        new PointF(sr.Right, sr.Bottom - sr.Height * 0.28f), new PointF(sr.Right, sr.Bottom) };
                    g.FillPolygon(hill, pts);
                }
                using (SolidBrush glow = new SolidBrush(Color.FromArgb(16, 179, 179, 179)))
                {
                    PointF[] gl = new PointF[] {
                        new PointF(sr.Left + sr.Width * 0.58f, sr.Top), new PointF(sr.Left + sr.Width * 0.72f, sr.Top),
                        new PointF(sr.Left + sr.Width * 0.40f, sr.Bottom), new PointF(sr.Left + sr.Width * 0.22f, sr.Bottom) };
                    g.FillPolygon(glow, gl);
                }
                // subtle grid
                using (Pen gp = new Pen(Color.FromArgb(12, 255, 255, 255), Math.Max(1f, scale)))
                {
                    for (int i = 1; i < 4; i++) g.DrawLine(gp, sr.Left, sr.Top + sr.Height * i / 4f, sr.Right, sr.Top + sr.Height * i / 4f);
                    for (int i = 1; i < 6; i++) g.DrawLine(gp, sr.Left + sr.Width * i / 6f, sr.Top, sr.Left + sr.Width * i / 6f, sr.Bottom);
                }
                // taskbar strip
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(120, 10, 10, 10)))
                    g.FillRectangle(tb, sr.Left, sr.Bottom - 6f * scale, sr.Width, 6f * scale);

                // OSD block
                float ox, oy, ow, oh;
                OsdScreenRect(out ox, out oy, out ow, out oh);
                float sx = sr.Width / virtualW, sy = sr.Height / virtualH;
                RectangleF box = new RectangleF(sr.X + ox * sx, sr.Y + oy * sy, Math.Max(4f, ow * sx), Math.Max(4f, oh * sy));
                if (box.Right > sr.Right) box.Width = Math.Max(4f, sr.Right - box.X);
                if (box.Bottom > sr.Bottom) box.Height = Math.Max(4f, sr.Bottom - box.Y);
                using (SolidBrush sh2 = new SolidBrush(Color.FromArgb(120, 8, 8, 8)))
                    g.FillRectangle(sh2, box);
                int n = lines.Length;
                if (n == 0)
                {
                    using (Font ef = UiDraw.Font(scale, 10.5f, false))
                    using (SolidBrush eb = new SolidBrush(Color.FromArgb(170, 207, 207, 207)))
                    using (StringFormat sf2 = new StringFormat())
                    {
                        sf2.Alignment = StringAlignment.Center; sf2.LineAlignment = StringAlignment.Center;
                        g.DrawString("未启用任何 OSD 行", ef, eb, box, sf2);
                    }
                }
                else
                {
                    int pct = cfg != null ? Math.Max(50, Math.Min(600, cfg.OsdScalePct)) : 200;
                    float lineH = 10.4f * pct / 100f * sy;
                    if (lineH < 1.2f) lineH = 1.2f;
                    int maxLen = 12;
                    for (int i = 0; i < lines.Length; i++) if (lines[i] != null && lines[i].Length > maxLen) maxLen = lines[i].Length;
                    float charW = Math.Max(0.35f, (box.Width - 3f * scale) / Math.Max(8, maxLen));
                    float barH = Math.Max(1f, lineH * 0.58f);
                    for (int i = 0; i < n; i++)
                    {
                        float ly = box.Y + 1.5f * scale + i * lineH;
                        if (ly > sr.Bottom || ly > box.Bottom) break;
                        string line = lines[i] ?? "";
                        int lblLen = Math.Min(7, line.Length);
                        using (SolidBrush lb = new SolidBrush(Color.FromArgb(220, 180, 180, 180)))
                            g.FillRectangle(lb, box.X + 1.5f * scale, ly, Math.Max(1f, lblLen * charW), barH);
                        int valLen = Math.Max(0, line.Length - 7);
                        if (valLen > 0)
                        {
                            using (SolidBrush vb = new SolidBrush(RowValueColor(line)))
                                g.FillRectangle(vb, box.X + 1.5f * scale + (lblLen + 1) * charW, ly, Math.Max(1f, valLen * charW), barH);
                        }
                    }
                }
                Color edge = dragging ? Color.FromArgb(255, 199, 199, 199) : (hovering ? Color.FromArgb(230, 199, 199, 199) : Color.FromArgb(150, 180, 180, 180));
                using (Pen ep = new Pen(edge, dragging ? 2f * scale : 1.2f * scale)) g.DrawRectangle(ep, box.X, box.Y, box.Width, box.Height);
                if (dragging || hovering)
                {
                    float hs = 4f * scale;
                    using (SolidBrush hb = new SolidBrush(edge))
                    {
                        g.FillRectangle(hb, box.X - hs / 2, box.Y - hs / 2, hs, hs);
                        g.FillRectangle(hb, box.Right - hs / 2, box.Y - hs / 2, hs, hs);
                        g.FillRectangle(hb, box.X - hs / 2, box.Bottom - hs / 2, hs, hs);
                        g.FillRectangle(hb, box.Right - hs / 2, box.Bottom - hs / 2, hs, hs);
                    }
                }
                g.ResetClip();
            }
            UiDraw.DrawRound(g, sr, 5f * scale, Theme.G(104), Math.Max(1f, scale));
            // simulated screen tag
            string tag = "模拟屏幕 " + virtualW + "×" + virtualH;
            using (Font tf = UiDraw.Font(scale, 9.2f, false))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(210, 222, 222, 222)))
            {
                SizeF sz = g.MeasureString(tag, tf);
                RectangleF tr = new RectangleF(sr.X + 4 * scale, sr.Y + 4 * scale, sz.Width + 8 * scale, sz.Height + 2 * scale);
                UiDraw.FillRound(g, tr, 4f * scale, Color.FromArgb(150, 11, 11, 11));
                g.DrawString(tag, tf, tb, tr.X + 4 * scale, tr.Y + 1 * scale);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (cfg == null) return;
            RectangleF sr = ScreenRect();
            RectangleF box = OsdControlRect();
            bool hv = box.Contains(e.Location);
            if (hv != hovering) { hovering = hv; Invalidate(); }
            if (dragging)
            {
                float vx = (e.X - sr.X) * virtualW / Math.Max(1f, sr.Width);
                float vy = (e.Y - sr.Y) * virtualH / Math.Max(1f, sr.Height);
                float ox, oy, ow, oh;
                OsdScreenRect(out ox, out oy, out ow, out oh);
                int nx = (int)Math.Round(vx - dragDX);
                int ny = (int)Math.Round(vy - dragDY);
                if (nx < 0) nx = 0;
                if (ny < 0) ny = 0;
                if (nx > virtualW - 40) nx = virtualW - 40;
                if (ny > virtualH - 30) ny = virtualH - 30;
                Action<int, int> h = PositionChanged;
                if (h != null) h(nx, ny);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || cfg == null) return;
            RectangleF box = OsdControlRect();
            RectangleF hit = RectangleF.Inflate(box, 4f * scale, 4f * scale);
            if (!hit.Contains(e.Location)) return;
            RectangleF sr = ScreenRect();
            float vx = (e.X - sr.X) * virtualW / Math.Max(1f, sr.Width);
            float vy = (e.Y - sr.Y) * virtualH / Math.Max(1f, sr.Height);
            float ox, oy, ow, oh;
            OsdScreenRect(out ox, out oy, out ow, out oh);
            dragDX = vx - ox;
            dragDY = vy - oy;
            dragging = true;
            Capture = true;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragging) { dragging = false; Capture = false; Invalidate(); }
        }
    }

    /// <summary>Modal HWiNFO sensor picker used to bind a built-in OSD row or a custom row to any shared-memory reading.</summary>
    public class SensorPickerForm : Form
    {
        readonly float scale;
        readonly Func<List<HwReading>> getReadings;
        readonly string rowTitle, currentSpec;
        TextBox txtSearch;
        ListBox lst;
        Label lblCount, lblCurrent;
        ModernButton btnUse, btnDefault, btnRefresh, btnClose;
        readonly List<PickerItem> items = new List<PickerItem>();
        public string ResultSpec = null;   // null = cancel, "" = restore default, otherwise "SensorName|Label"
        public string ResultUnit = "";

        class PickerItem
        {
            public HwReading R;
            public string CustomSpec;
            public string Spec { get { return CustomSpec ?? ((R.SensorName ?? "") + "|" + (R.Label ?? "")); } }
            public override string ToString()
            {
                string u = R.Unit ?? "";
                double av = Math.Abs(R.Value);
                string num = R.Value.ToString(av >= 100 ? "F0" : (av >= 10 ? "F1" : "F2"), CultureInfo.InvariantCulture);
                return (R.SensorName ?? "") + "   ·   " + (R.Label ?? "") + "   =   " + num + " " + u;
            }
        }

        public SensorPickerForm(float scale, string rowTitle, string currentSpec, Func<List<HwReading>> getReadings)
        {
            this.scale = scale;
            this.rowTitle = rowTitle ?? "";
            this.currentSpec = currentSpec ?? "";
            this.getReadings = getReadings;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            ClientSize = new Size(S(760), S(584));
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            Font = UiDraw.Font(scale, 12f, false);
            KeyPreview = true;
            Build();
            RebuildList();
        }

        int S(float v) { return (int)Math.Round(v * scale); }

        Label AddLbl(string text, float x, float y, float w, float h, Color c, float px, bool bold)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(S(x), S(y));
            l.Size = new Size(S(w), S(h));
            l.ForeColor = c;
            l.BackColor = Color.Transparent;
            l.Font = UiDraw.Font(scale, px, bold);
            l.AutoEllipsis = true;
            l.UseMnemonic = false;
            Controls.Add(l);
            return l;
        }

        ModernButton AddBtn(string text, float x, float y, float w, float h, EventHandler click, bool accent)
        {
            ModernButton b = new ModernButton(scale, text, accent);
            b.BgColor = Theme.Bg;
            b.Location = new Point(S(x), S(y));
            b.Size = new Size(S(w), S(h));
            b.Click += click;
            Controls.Add(b);
            return b;
        }

        void Build()
        {
            AddLbl("选择 HWiNFO 传感器", 24, 12, 640, 30, Theme.Text, 18f, true);
            AddLbl("为「" + rowTitle + "」绑定任意 HWiNFO 共享内存读数 · 双击列表项直接确认", 24, 42, 680, 20, Theme.Muted, 10.6f, false);
            btnClose = AddBtn("✕", 706, 12, 36, 30, delegate { DialogResult = DialogResult.Cancel; Close(); }, false);
            btnClose.SetSmall(true);

            txtSearch = new TextBox();
            txtSearch.Font = UiDraw.Font(scale, 12f, false);
            txtSearch.Text = "";
            FieldHost fh = new FieldHost(scale, txtSearch);
            fh.BackColor = Theme.Bg;
            fh.Location = new Point(S(24), S(74));
            fh.Size = new Size(S(560), S(34));
            Controls.Add(fh);
            txtSearch.TextChanged += delegate { RebuildList(); };
            btnRefresh = AddBtn("刷新", 594, 74, 70, 34, delegate { RebuildList(); }, false);
            btnRefresh.SetSmall(true);

            lblCount = AddLbl("", 24, 112, 500, 18, Theme.Muted, 10.4f, false);

            lst = new ListBox();
            lst.Location = new Point(S(24), S(134));
            lst.Size = new Size(S(712), S(320));
            lst.BackColor = Theme.G(15);
            lst.ForeColor = Theme.Sub;
            lst.BorderStyle = BorderStyle.None;
            lst.DrawMode = DrawMode.OwnerDrawFixed;
            lst.ItemHeight = S(40);
            lst.Font = UiDraw.Font(scale, 11.4f, false);
            lst.IntegralHeight = false;
            lst.DrawItem += Lst_DrawItem;
            lst.SelectedIndexChanged += delegate { UpdateCurrent(); };
            lst.DoubleClick += delegate { Confirm(); };
            Controls.Add(lst);

            lblCurrent = AddLbl("", 24, 462, 712, 26, Theme.Cyan, 11f, false);

            btnUse = AddBtn("使用此传感器", 24, 506, 196, 42, delegate { Confirm(); }, true);
            btnDefault = AddBtn("恢复默认映射", 230, 506, 162, 42, delegate { ResultSpec = ""; ResultUnit = ""; DialogResult = DialogResult.OK; Close(); }, false);
            AddBtn("取消 (Esc)", 602, 506, 134, 42, delegate { DialogResult = DialogResult.Cancel; Close(); }, false);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(Theme.G(58), Math.Max(1f, scale)))
                e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            else if (e.KeyCode == Keys.Enter) { Confirm(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                try { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); } catch { }
            }
        }
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        void RebuildList()
        {
            List<HwReading> all = null;
            try { all = getReadings != null ? getReadings() : null; } catch { all = null; }
            string q = txtSearch != null ? txtSearch.Text.Trim() : "";
            string[] tokens = q.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            lst.BeginUpdate();
            lst.Items.Clear();
            items.Clear();
            bool hasCalc = false;
            if (all != null)
            {
                HwReading vids;
                if (OsdComposer.ComputeVidsAverage(all, out vids))
                {
                    string cc = (vids.SensorName ?? "") + " " + (vids.Label ?? "") + " " + (vids.Unit ?? "");
                    bool cok = true;
                    for (int k = 0; k < tokens.Length; k++)
                        if (cc.IndexOf(tokens[k], StringComparison.OrdinalIgnoreCase) < 0) { cok = false; break; }
                    if (cok)
                    {
                        PickerItem ci = new PickerItem(); ci.R = vids; ci.CustomSpec = "@calc:vids_avg";
                        items.Add(ci); lst.Items.Add(ci); hasCalc = true;
                    }
                }
                for (int i = 0; i < all.Count; i++)
                {
                    HwReading r = all[i];
                    string combined = (r.SensorName ?? "") + " " + (r.Label ?? "") + " " + (r.Unit ?? "");
                    bool ok = true;
                    for (int k = 0; k < tokens.Length; k++)
                        if (combined.IndexOf(tokens[k], StringComparison.OrdinalIgnoreCase) < 0) { ok = false; break; }
                    if (!ok) continue;
                    PickerItem it = new PickerItem(); it.R = r;
                    items.Add(it);
                    lst.Items.Add(it);
                }
                lblCount.Text = "显示 " + items.Count + " 项（含 " + (hasCalc ? "1 个计算项" : "0 个计算项") + "） / 共 " + all.Count + " 项 HWiNFO 传感器  ·  可按名称 / 标签 / 单位筛选";
            }
            else lblCount.Text = "未检测到 HWiNFO 传感器（请确认 HWiNFO 已运行并开启共享内存）";
            lst.EndUpdate();
            int sel = -1;
            if (!string.IsNullOrEmpty(currentSpec))
            {
                for (int i = 0; i < items.Count; i++)
                    if (string.Equals(items[i].Spec, currentSpec, StringComparison.OrdinalIgnoreCase)) { sel = i; break; }
            }
            if (sel < 0 && items.Count > 0) sel = 0;
            if (sel >= 0) { lst.SelectedIndex = sel; lst.TopIndex = sel; }
            UpdateCurrent();
        }

        void UpdateCurrent()
        {
            PickerItem it = lst.SelectedItem as PickerItem;
            if (it == null)
            {
                lblCurrent.Text = "当前选择：无（选中一项后点击“使用此传感器”）";
                lblCurrent.ForeColor = Theme.Muted;
                return;
            }
            lblCurrent.Text = "当前选择：" + it.ToString();
            lblCurrent.ForeColor = Theme.Cyan;
        }

        void Lst_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lst.Items.Count) return;
            PickerItem it = (PickerItem)lst.Items[e.Index];
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush bg = new SolidBrush(sel ? Theme.G(49) : Theme.G(16)))
                e.Graphics.FillRectangle(bg, e.Bounds);
            using (Pen sep = new Pen(Theme.G(30), Math.Max(1f, scale)))
                e.Graphics.DrawLine(sep, e.Bounds.Left + S(8), e.Bounds.Bottom - 1, e.Bounds.Right - S(8), e.Bounds.Bottom - 1);
            using (StringFormat sf = new StringFormat())
            {
                sf.FormatFlags = StringFormatFlags.NoWrap; sf.Trimming = StringTrimming.EllipsisCharacter;
                using (SolidBrush sb = new SolidBrush(sel ? Theme.Cyan : Theme.Dim))
                using (Font sfont = UiDraw.Font(scale, 9.5f, false))
                    e.Graphics.DrawString(it.R.SensorName ?? "", sfont, sb, new RectangleF(e.Bounds.X + S(10), e.Bounds.Y + S(4), e.Bounds.Width - S(22), S(16)), sf);
                string u = it.R.Unit ?? "";
                double av = Math.Abs(it.R.Value);
                string num = it.R.Value.ToString(av >= 100 ? "F0" : (av >= 10 ? "F1" : "F2"), CultureInfo.InvariantCulture);
                string right = "= " + num + (u.Length > 0 ? " " + u : "");
                string left = it.R.Label ?? "";
                using (Font lf = UiDraw.Font(scale, 11.5f, sel))
                using (SolidBrush lb = new SolidBrush(sel ? Theme.Text : Theme.Sub))
                    e.Graphics.DrawString(left, lf, lb, new RectangleF(e.Bounds.X + S(10), e.Bounds.Y + S(20), e.Bounds.Width - S(140), S(18)), sf);
                using (StringFormat rf = new StringFormat())
                using (Font vf = UiDraw.Mono(scale, 11f, true))
                using (SolidBrush vb = new SolidBrush(sel ? Theme.G(200) : Theme.Muted))
                {
                    rf.Alignment = StringAlignment.Far; rf.LineAlignment = StringAlignment.Center; rf.FormatFlags = StringFormatFlags.NoWrap;
                    e.Graphics.DrawString(right, vf, vb, new RectangleF(e.Bounds.Right - S(122), e.Bounds.Y + S(14), S(114), e.Bounds.Height - S(16)), rf);
                }
            }
        }

        void Confirm()
        {
            PickerItem it = lst.SelectedItem as PickerItem;
            if (it == null) return;
            ResultSpec = it.Spec;
            ResultUnit = it.R.Unit ?? "";
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    /// <summary>v2.59: 双缓冲容器，减少切页滑动/状态刷新时的闪烁与重绘卡顿。</summary>
    public class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            UpdateStyles();
        }
    }

    public class PanelForm : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;
        const int WM_NCLBUTTONDOWN = 0xA1, HTCAPTION = 2;
        const int WM_SIZING = 0x0214, WM_EXITSIZEMOVE = 0x0232;
        const int WM_ENTERSIZEMOVE = 0x0231;

        class NavDef
        {
            public string Key, Glyph, Title, Subtitle;
            public NavDef(string key, string glyph, string title, string subtitle) { Key = key; Glyph = glyph; Title = title; Subtitle = subtitle; }
        }
        static readonly NavDef[] Navs = new NavDef[]
        {
            new NavDef("overview", "⌂", "概览与布局", "实时状态 · OSD 布局 · 拖动面板边缘或右下角可调整大小"),
            new NavDef("report", "◔", "性能报告", "对局记录、帧率与硬件曲线、性能图表"),
            new NavDef("clean", "⌫", "清理与净机", "内存释放 · 一键净机 · 自动记住该清理/不清理的进程"),
            new NavDef("basic", "◉", "基本", "帧率、Low 帧、时间、网络与主板 Vcore"),
            new NavDef("cpu", "▦", "CPU", "CPU 总览、每核心行与独立指标"),
            new NavDef("gpu", "◈", "GPU", "GPU 总览、显存与独立指标"),
            new NavDef("ram", "▤", "内存", "系统内存占用、温度与游戏进程内存"),
            new NavDef("disk", "▥", "硬盘", "硬盘温度、磁盘读写速度与占用率"),
            new NavDef("custom", "✦", "自定义传感器", "从 HWiNFO 任意传感器创建 OSD 行"),
            new NavDef("order", "≡", "顺序与名称", "自定义 OSD 行的显示顺序与名称"),
            new NavDef("shot", "⌘", "截图与快捷键", "截图格式与全局热键")
        };

        readonly PerfHudCore core;
        public bool AllowClose;
        float scale;
        readonly float dpiScale;
        float zoom = 1f;
        const float MinZoom = 0.75f;
        const float MaxZoomCap = 2.2f;
        bool sizeCheckQueued;
        readonly int W = 1120, H = 720, SideW = 208, HeaderH = 78;

        Panel contentHost;
        readonly Dictionary<string, Panel> pages = new Dictionary<string, Panel>();
        readonly Dictionary<string, NavButton> navBtns = new Dictionary<string, NavButton>();
        readonly Dictionary<string, OptionItem> optMap = new Dictionary<string, OptionItem>();
        string currentPage = "overview";
        Label pageTitle, pageSubtitle;
        LivePill headerPill;
        System.Windows.Forms.Timer timer;
        System.Windows.Forms.Timer pageAnim;
        Rectangle pageAnimBounds;
        int pageAnimOffset;
        long pageAnimStart;
        bool syncLock;

        // overview / layout
        OptionItem optOsd, optAutoHw, optDesktopOsd, optPreciseHw;
        ChoiceBar cboAnchor;
        StepInput numScale, numPosX, numPosY;
        ModernButton btnDrag;
        Label lblRtss, lblSource, lblGame, lblHkStatus, lblLiveBig, lblLiveSub, lblDragHint, lblPreview, lblPosPreview;
        MonitorPreview monitorPreview;
        bool previewSync;
        StatTile tileRamUsed, tileRamPct, tileRamTemp, tileRamProc;
        StatTile[] diskTempTiles = new StatTile[0];
        StatTile[] gpuLiveTiles = new StatTile[0];
        int lastSensorListCount = -2;
        static readonly string[] AnchorKeys = new string[] { "TR", "TL", "BR", "BL", "CUSTOM" };

        // sub-options (depend on combined rows)
        OptionItem optCoreClock, optCoreLoad, optCoreTemp;
        OptionItem optGpuHot, optGpuVram, optGpuFan, optGpuExtra;
                OptionItem optCompactHw;
        Label lblOsdColorSwatch;
        StepInput numOpacity;
        ModernButton btnOsdColorReset;
        TextBox txtCompactCpu, txtCompactGpu;
        TextBox txtOrderCpuName, txtOrderGpuName;
        Label lblBreakSummary;

        // hotkeys
        HotkeyBox hkOsd, hkShotOsd, hkShotClean, hkStats, hkMove;
        Label lblShotDetails, lblLastShot;
        TextBox txtShotDir;

        // performance report page
        PerformanceReportView reportView;
        OsdPreviewForm osdPreview;

        // clean / netji page (v2.39)
        ListView lvClean;
        Label lblCleanStatus;
        TextBox txtCleanLog;
        CheckBox chkCleanSvc;
        List<CleanProcRow> cleanRows = new List<CleanProcRow>();
        int cleanBusy;

        // custom sensor page
        TextBox txtSensorSearch;
        ListBox lstSensors;
        Panel customScroll;
        Label lblSensorCount, lblCustomEmpty;
        ModernButton btnRefreshSensors, btnAddSensor, btnAddCustom;
        readonly List<CustomRowEditor> customEditors = new List<CustomRowEditor>();
        class CustomRowEditor
        {
            public int Index;
            public TextBox TxtName, TxtSensor, TxtUnit, TxtDecimals;
            public MiniToggle Toggle;
            public Label LblPreview;
        }

        // order page
        Panel orderScroll;
        string dragOrderId;
        int dragOrderStartY;
        bool dragOrderActive;
        readonly List<OrderRowEditor> orderEditors = new List<OrderRowEditor>();
        class OrderRowEditor
        {
            public string Id;
            public TextBox TxtName;
        }

        public PanelForm(PerfHudCore core)
        {
            this.core = core;
            Theme.ApplyStyle(core.Cfg.UiStyle);
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpiScale = Math.Max(1f, g.DpiX / 96f);
            zoom = Math.Max(MinZoom, Math.Min(MaxZoomForScreen(), core.Cfg.UiZoomPct / 100f));
            scale = dpiScale * zoom;
            Text = "PerfHUD 游戏性能监控";
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            // v2.65: Windows 原生窗口风格（系统标题栏、最小化/关闭、边框缩放、任务栏图标、Aero 阴影）
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            if (Environment.GetEnvironmentVariable("PERFHUD_PANEL_OFFSCREEN") == "1")
            {
                StartPosition = FormStartPosition.Manual;
                Location = new Point(-5000, -5000);
                ShowInTaskbar = false;
            }
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            ClientSize = new Size(S(W), S(H));
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            Font = UiDraw.Font(scale, 12.5f, false);
            BuildUi();
            RowCatalog.Normalize(core.Cfg);
            SyncFromConfig();
            string startPage = Environment.GetEnvironmentVariable("PERFHUD_PANEL_PAGE");
            if (!string.IsNullOrEmpty(startPage) && pages.ContainsKey(startPage)) SwitchPage(startPage);
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 500; // v2.62: 800ms -> 500ms，面板实时 FPS/AVG/1% 与 OSD 同频（2Hz）刷新
            timer.Tick += delegate { RefreshStatus(); };
            // v2.32: timer only runs while panel is visible (started in OnVisibleChanged)
            pageAnim = new System.Windows.Forms.Timer();
            pageAnim.Interval = 10; // v2.59: 15ms -> 10ms，切页滑动更顺滑
            pageAnim.Tick += OnPageAnimTick;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // v2.65: Windows 10/11 原生深色标题栏，匹配 PerfHUD 黑白主题
            try
            {
                int v = 1;
                DwmSetWindowAttribute(Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref v, 4);
                DwmSetWindowAttribute(Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref v, 4);
            }
            catch { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (timer != null) { try { timer.Stop(); timer.Dispose(); } catch { } }
                if (pageAnim != null) { try { pageAnim.Stop(); pageAnim.Dispose(); } catch { } }
            }
            base.Dispose(disposing);
        }

        void StartPageSlide(int dir)
        {
            if (pageAnim == null || contentHost == null || contentHost.IsDisposed) return;
            try
            {
                if (pageAnim.Enabled) { pageAnim.Stop(); contentHost.Dock = DockStyle.Fill; }
                Rectangle b = contentHost.Bounds;
                if (b.Width < 80 || b.Height < 80) return;
                pageAnimBounds = b;
                pageAnimOffset = dir * Math.Max(12, S(26));
                pageAnimStart = DateTime.UtcNow.Ticks;
                contentHost.Dock = DockStyle.None;
                contentHost.Bounds = new Rectangle(b.X + pageAnimOffset, b.Y, b.Width, b.Height);
                pageAnim.Start();
            }
            catch { try { contentHost.Dock = DockStyle.Fill; } catch { } }
        }

        void OnPageAnimTick(object sender, EventArgs e)
        {
            if (contentHost == null || contentHost.IsDisposed) { pageAnim.Stop(); return; }
            double ms = (DateTime.UtcNow.Ticks - pageAnimStart) / (double)TimeSpan.TicksPerMillisecond;
            double u = ms / 220.0;
            if (u >= 1.0)
            {
                contentHost.Bounds = pageAnimBounds;
                contentHost.Dock = DockStyle.Fill;
                pageAnim.Stop();
                return;
            }
            double ease = 1.0 - Math.Pow(1.0 - u, 4.0);
            int off = (int)Math.Round(pageAnimOffset * (1.0 - ease));
            contentHost.Bounds = new Rectangle(pageAnimBounds.X + off, pageAnimBounds.Y, pageAnimBounds.Width, pageAnimBounds.Height);
        }

        int S(float v) { return (int)Math.Round(v * scale); }

        void HookDrag(Control c)
        {
            c.MouseDown += delegate(object o, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                try { ReleaseCapture(); SendMessage(this.Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero); } catch { }
            };
        }

        Label AddLabel(Control parent, string text, float x, float y, float w, float h, Color c, float px, bool bold)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(S(x), S(y));
            l.Size = new Size(S(w), S(h));
            l.ForeColor = c;
            l.BackColor = parent is GlassCard ? Color.Transparent : (parent is Panel ? parent.BackColor : Theme.ContentBg);
            l.Font = UiDraw.Font(scale, px, bold);
            l.AutoEllipsis = true;
            l.UseMnemonic = false;
            parent.Controls.Add(l);
            return l;
        }

        ModernButton AddButton(Control parent, string text, float x, float y, float w, float h, EventHandler click, bool accent)
        {
            ModernButton b = new ModernButton(scale, text, accent);
            b.Location = new Point(S(x), S(y));
            b.Size = new Size(S(w), S(h));
            b.Click += click;
            parent.Controls.Add(b);
            return b;
        }

        GlassCard AddCard(Panel page, float x, float y, float w, float h, string title, string subtitle)
        {
            GlassCard c = new GlassCard(scale);
            c.Location = new Point(S(x), S(y));
            c.Size = new Size(S(w), S(h));
            page.Controls.Add(c);
            SectionHeader sh = new SectionHeader(scale, title, subtitle);
            sh.Location = new Point(S(18), S(10));
            sh.Size = new Size(S(w - 36), S(40));
            c.Controls.Add(sh);
            return c;
        }

        OptionItem AddRowOption(Control card, string rowId, float x, float y, float w, float h)
        {
            OptionItem it = new OptionItem(scale, RowCatalog.DefaultTitle(rowId), RowCatalog.DefaultDesc(rowId));
            it.Location = new Point(S(x), S(y));
            it.Size = new Size(S(w), S(h));
            it.CheckedChanged += OnCfgChanged;
            if (RowCatalog.SupportsSensorBinding(rowId))
            {
                string rid = rowId;
                it.EnableBindChip("传感器");
                it.BindClicked += delegate { OpenRowSensorPicker(rid); };
            }
            card.Controls.Add(it);
            optMap[rowId] = it;
            return it;
        }

        List<HwReading> GetSensorReadings()
        {
            Snapshot s = core.CurrentSnapshot;
            if (s == null || s.Readings == null) return new List<HwReading>();
            return new List<HwReading>(s.Readings);
        }

        void OpenRowSensorPicker(string rowId)
        {
            string cur = "";
            Config c = core.Cfg;
            if (c.SensorBindings != null) c.SensorBindings.TryGetValue(rowId, out cur);
            using (SensorPickerForm dlg = new SensorPickerForm(scale, RowCatalog.DefaultTitle(rowId), cur ?? "", GetSensorReadings))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.ResultSpec != null)
                {
                    if (c.SensorBindings == null) c.SensorBindings = new Dictionary<string, string>();
                    if (dlg.ResultSpec.Length == 0) c.SensorBindings.Remove(rowId);
                    else c.SensorBindings[rowId] = dlg.ResultSpec;
                    RowCatalog.Normalize(c);
                    RefreshBindingPresentation(rowId);
                    core.ApplyConfigFromPanel();
                    RefreshStatus();
                }
            }
        }

        void OpenCustomRowSensorPicker(int idx)
        {
            Config c = core.Cfg;
            if (idx < 0 || idx >= c.CustomRows.Length) return;
            CustomSensorRow row = c.CustomRows[idx];
            using (SensorPickerForm dlg = new SensorPickerForm(scale, "自定义行 · " + (row.Name ?? ""), row.Sensor ?? "", GetSensorReadings))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.ResultSpec != null)
                {
                    row.Sensor = dlg.ResultSpec;
                    row.Unit = dlg.ResultUnit ?? "";
                    BuildCustomEditors();
                    core.ApplyConfigFromPanel();
                    RefreshStatus();
                }
            }
        }

        void RefreshBindingPresentation(string rowId)
        {
            OptionItem it;
            if (!optMap.TryGetValue(rowId, out it)) return;
            string spec = null;
            if (core.Cfg.SensorBindings != null) core.Cfg.SensorBindings.TryGetValue(rowId, out spec);
            if (!string.IsNullOrEmpty(spec))
            {
                string label = spec;
                if (string.Equals(spec, "@calc:vids_avg", StringComparison.OrdinalIgnoreCase)) label = "CPU VIDs 电压平均值";
                else
                {
                    int bar = spec.LastIndexOf('|');
                    if (bar >= 0 && bar + 1 < spec.Length) label = spec.Substring(bar + 1).Trim();
                }
                if (label.Length > 14) label = label.Substring(0, 13) + "…";
                it.SetDesc("已绑定: " + label);
                it.SetBindState(true, "已绑定");
            }
            else
            {
                it.SetDesc(RowCatalog.DefaultDesc(rowId));
                it.SetBindState(false, "传感器");
            }
        }

        void RefreshAllBindingPresentation()
        {
            foreach (string id in new List<string>(optMap.Keys))
            {
                if (RowCatalog.SupportsSensorBinding(id)) RefreshBindingPresentation(id);
            }
        }

        OptionItem AddRawOption(Control card, string title, string desc, float x, float y, float w, float h)
        {
            OptionItem it = new OptionItem(scale, title, desc);
            it.Location = new Point(S(x), S(y));
            it.Size = new Size(S(w), S(h));
            it.CheckedChanged += OnCfgChanged;
            card.Controls.Add(it);
            return it;
        }

        StepInput AddNum(Control parent, float x, float y, float w, float h, decimal min, decimal max, decimal val, decimal inc)
        {
            StepInput n = new StepInput(scale, min, max, val, inc, 0);
            n.Location = new Point(S(x), S(y));
            n.Size = new Size(S(w), S(h));
            n.ValueChanged += OnCfgChanged;
            parent.Controls.Add(n);
            return n;
        }

        HotkeyBox AddHotkey(Control parent, float x, float y, float w, float h)
        {
            HotkeyBox hk = new HotkeyBox(scale);
            hk.Location = new Point(S(x), S(y));
            hk.Size = new Size(S(w), S(h));
            hk.HotkeyChanged += OnCfgChanged;
            hk.CaptureStarted += delegate { core.SuspendHotkeysForCapture(); RefreshStatus(); };
            hk.CaptureEnded += delegate { core.ResumeHotkeysAfterCapture(); RefreshStatus(); };
            parent.Controls.Add(hk);
            return hk;
        }

        Panel MakePage(string key)
        {
            Panel p = new BufferedPanel();
            p.Dock = DockStyle.Fill;
            p.BackColor = Theme.ContentBg;
            p.Visible = false;
            contentHost.Controls.Add(p);
            pages[key] = p;
            return p;
        }

        void BuildUi()
        {
            // ---------- sidebar ----------
            Panel side = new BufferedPanel();
            side.Dock = DockStyle.Left;
            side.Width = S(SideW);
            side.BackColor = Theme.SideBg;
            side.Paint += delegate(object o, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Rectangle r = side.ClientRectangle;
                using (LinearGradientBrush bg = new LinearGradientBrush(r, Theme.SideTop, Theme.SideBottom, 90f))
                    g.FillRectangle(bg, r);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                // subtle top glow
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddEllipse(S(-60), S(-90), S(300), S(230));
                    using (PathGradientBrush pb = new PathGradientBrush(gp))
                    {
                        pb.CenterColor = Color.FromArgb(Theme.IsThermal ? 58 : 35, Theme.SideGlow);
                        pb.SurroundColors = new Color[] { Color.FromArgb(0, Theme.SideGlow) };
                        g.FillPath(pb, gp);
                    }
                }
                // logo block
                RectangleF lr = new RectangleF(S(18), S(20), S(38), S(38));
                UiDraw.FillRoundGradient(g, lr, S(11), Theme.Cyan, Theme.Violet, 45f);
                using (Font lf = UiDraw.Font(scale, 21f, true))
                using (SolidBrush lb = new SolidBrush(Theme.G(13)))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                    g.DrawString("P", lf, lb, lr, sf);
                }
                using (Font bf = UiDraw.Font(scale, 19f, true))
                using (SolidBrush bb = new SolidBrush(Theme.Text))
                    g.DrawString("PerfHUD", bf, bb, S(66), S(18));
                using (Font sf2 = UiDraw.Font(scale, 9.5f, false))
                using (SolidBrush sb = new SolidBrush(Theme.Dim))
                    g.DrawString("AI HARDWARE MONITOR", sf2, sb, S(67), S(44));
                // divider
                using (Pen p = new Pen(Theme.SideDivider, Math.Max(1f, scale)))
                    g.DrawLine(p, S(16), S(72), S(SideW - 16), S(72));
                // footer
                using (Font ff = UiDraw.Font(scale, 9.8f, false))
                using (SolidBrush fb = new SolidBrush(Theme.IsThermal ? Theme.Cyan : Theme.Dim))
                    g.DrawString(Theme.IsThermal ? "v3.16  ·  THERMAL HUD" : "v3.16  ·  HWiNFO + RTSS", ff, fb, S(20), S(H - 22));
            };
            HookDrag(side);
            Controls.Add(side);

            int navY = 84;
            for (int i = 0; i < Navs.Length; i++)
            {
                NavDef nd = Navs[i];
                NavButton nb = new NavButton(scale, nd.Glyph, nd.Title);
                nb.Location = new Point(S(14), S(navY));
                nb.Size = new Size(S(SideW - 28), S(36));
                string key = nd.Key;
                nb.Click += delegate { SwitchPage(key); };
                side.Controls.Add(nb);
                navBtns[key] = nb;
                navY += 40;
            }
            ModernButton sideRelease = new ModernButton(scale, "一键释放内存", false);
            sideRelease.BgColor = Theme.SideBg;
            sideRelease.Location = new Point(S(14), S(530));
            sideRelease.Size = new Size(S(SideW - 28), S(38));
            sideRelease.Click += delegate { core.ReleaseMemory(); };
            side.Controls.Add(sideRelease);
            ModernButton sidePreview = new ModernButton(scale, "◫  OSD 预览窗", false);
            sidePreview.BgColor = Theme.SideBg;
            sidePreview.Location = new Point(S(14), S(574));
            sidePreview.Size = new Size(S(SideW - 28), S(38));
            sidePreview.Click += delegate { OpenOsdPreview(); };
            side.Controls.Add(sidePreview);
            ModernButton sideApply = new ModernButton(scale, "应用并保存", true);
            sideApply.BgColor = Theme.SideBg;
            sideApply.Location = new Point(S(14), S(620));
            sideApply.Size = new Size(S(SideW - 28), S(40));
            sideApply.Click += delegate { SyncConfigFromUi(); core.ApplyConfigFromPanel(); RefreshStatus(); };
            side.Controls.Add(sideApply);

            // ---------- main area ----------
            Panel main = new BufferedPanel();
            main.Dock = DockStyle.Fill;
            main.BackColor = Theme.ContentBg;
            Controls.Add(main);
            main.BringToFront();

            // header
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = S(HeaderH);
            header.BackColor = Theme.ContentBg;
            header.Paint += delegate(object o, PaintEventArgs e)
            {
                using (Pen p = new Pen(Theme.HeaderLine, Math.Max(1f, scale)))
                    e.Graphics.DrawLine(p, 0, header.Height - 1, header.Width, header.Height - 1);
            };
            HookDrag(header);
            main.Controls.Add(header);
            int mainW = W - SideW;
            pageTitle = AddLabel(header, "", 24, 14, 440, 30, Theme.Text, 22f, true);
            pageSubtitle = AddLabel(header, "", 26, 46, 440, 20, Theme.Muted, 11.5f, false);
            HookDrag(pageTitle); HookDrag(pageSubtitle);

            headerPill = new LivePill(scale);
            headerPill.Location = new Point(S(mainW - 94 - 10 - 210), S(23));
            headerPill.Size = new Size(S(210), S(32));
            header.Controls.Add(headerPill);

            // v2.34: 顶部设置入口（开机自启 / 自动拉起 HWiNFO、RTSS / 桌面 OSD / 打开配置目录 / 关于）
            Label btnSettings = new Label();
            btnSettings.Text = "⚙ 设置";
            btnSettings.TextAlign = ContentAlignment.MiddleCenter;
            btnSettings.Location = new Point(S(mainW - 94), S(23));
            btnSettings.Size = new Size(S(78), S(32));
            btnSettings.BackColor = Theme.G(24);
            btnSettings.ForeColor = Theme.Text;
            btnSettings.Font = UiDraw.Font(scale, 10.5f, true);
            btnSettings.Cursor = Cursors.Hand;
            btnSettings.MouseEnter += delegate { btnSettings.BackColor = Theme.G(42); };
            btnSettings.MouseLeave += delegate { btnSettings.BackColor = Theme.G(24); };
            btnSettings.Click += delegate { OpenSettingsDialog(); };
            header.Controls.Add(btnSettings);
            HookDrag(headerPill);

            // v2.65: 系统标题栏已提供最小化/关闭按钮，这里不再绘制自定义 WinButton

            contentHost = new BufferedPanel();
            contentHost.Dock = DockStyle.Fill;
            contentHost.BackColor = Theme.ContentBg;
            main.Controls.Add(contentHost);
            contentHost.BringToFront();

            // pages
            BuildOverviewPage(MakePage("overview"));
            BuildReportPage(MakePage("report"));
            BuildBasicPage(MakePage("basic"));
            BuildCpuPage(MakePage("cpu"));
            BuildGpuPage(MakePage("gpu"));
            BuildRamPage(MakePage("ram"));
            BuildDiskPage(MakePage("disk"));
            BuildCustomPage(MakePage("custom"));
            BuildOrderPage(MakePage("order"));
            BuildShotPage(MakePage("shot"));
            BuildCleanPage(MakePage("clean"));
            SwitchPage("overview");
            // v2.65: Windows 原生窗口边框已提供缩放，不再创建无边框模式的自定义拖边热区
        }

        // ---------- borderless window resize (drag edges/corners, uniform zoom) ----------
        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int L, T, R, B; }

        float MaxZoomForScreen()
        {
            float m = MaxZoomCap;
            try
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                if (wa.Width > 0) m = Math.Min(m, wa.Width / (float)(W * dpiScale));
                if (wa.Height > 0) m = Math.Min(m, wa.Height / (float)(H * dpiScale));
            }
            catch { }
            if (m < MinZoom) m = MinZoom;
            return m;
        }

        void BuildResizeGrips()
        {
            int e = 5, c = 12;
            AddResizeGrip(0, 0, W, e, 12, Cursors.SizeNS, false);              // top
            AddResizeGrip(0, H - e, W, e, 15, Cursors.SizeNS, false);          // bottom
            AddResizeGrip(0, 0, e, H, 10, Cursors.SizeWE, false);              // left
            AddResizeGrip(W - e, 0, e, H, 11, Cursors.SizeWE, false);          // right
            AddResizeGrip(0, 0, c, c, 13, Cursors.SizeNWSE, false);            // top-left
            AddResizeGrip(W - c, 0, c, c, 14, Cursors.SizeNESW, false);        // top-right
            AddResizeGrip(0, H - c, c, c, 16, Cursors.SizeNESW, false);        // bottom-left
            AddResizeGrip(W - c, H - c, c, c, 17, Cursors.SizeNWSE, true);     // bottom-right (deco + dblclick reset)
        }

        void AddResizeGrip(float x, float y, float w, float h, int hit, Cursor cursor, bool deco)
        {
            ResizeGrip g = new ResizeGrip(scale, deco);
            g.Location = new Point(S(x), S(y));
            g.Size = new Size(Math.Max(1, S(w)), Math.Max(1, S(h)));
            g.Cursor = cursor;
            g.MouseDown += delegate(object o, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                if (deco && e.Clicks >= 2)
                {
                    try { BeginInvoke(new MethodInvoker(delegate { if (!IsDisposed) ResetUiZoom(); })); } catch { }
                    return;
                }
                try { ReleaseCapture(); SendMessage(this.Handle, WM_NCLBUTTONDOWN, (IntPtr)hit, IntPtr.Zero); } catch { }
            };
            Controls.Add(g);
            g.BringToFront();
        }

        protected override void WndProc(ref Message m)
        {
            // v2.65: 原生 Sizable 窗口交给系统处理边框/尺寸，不再用无边框模式的自定义 WM_SIZING 修正
            if (m.Msg == WM_EXITSIZEMOVE)
            {
                base.WndProc(ref m);
                QueueSizeSettle();
                return;
            }
            base.WndProc(ref m);
        }

        void AdjustSizingRect(int edge, IntPtr lParam)
        {
            RECT r = (RECT)Marshal.PtrToStructure(lParam, typeof(RECT));
            float mz = MaxZoomForScreen();
            int minW = (int)Math.Round(W * dpiScale * MinZoom);
            int maxW = (int)Math.Round(W * dpiScale * mz);
            if (maxW < minW) maxW = minW;
            float aspect = (float)H / W;
            int curW = Math.Max(1, (int)Math.Round(W * dpiScale * zoom));
            int curH = Math.Max(1, (int)Math.Round(H * dpiScale * zoom));
            int propW = r.R - r.L, propH = r.B - r.T;
            bool topEdge = edge == 3 || edge == 4 || edge == 5;       // TOP, TOPLEFT, TOPRIGHT
            bool leftEdge = edge == 1 || edge == 4 || edge == 7;      // LEFT, TOPLEFT, BOTTOMLEFT
            bool driveByHeight = (edge == 3 || edge == 6) || ((edge == 4 || edge == 5 || edge == 7 || edge == 8) && Math.Abs(propH - curH) > Math.Abs(propW - curW));
            int newW, newH;
            if (driveByHeight)
            {
                float minH = minW * aspect, maxH = maxW * aspect;
                float h = Math.Max(minH, Math.Min(maxH, (float)propH));
                newW = Math.Max(minW, Math.Min(maxW, (int)Math.Round(h / aspect)));
                newH = (int)Math.Round(newW * aspect);
            }
            else
            {
                newW = Math.Max(minW, Math.Min(maxW, propW));
                newH = (int)Math.Round(newW * aspect);
            }
            if (leftEdge) r.L = r.R - newW; else r.R = r.L + newW;
            if (topEdge) r.T = r.B - newH; else r.B = r.T + newH;
            Marshal.StructureToPtr(r, lParam, false);
        }

        void QueueSizeSettle()
        {
            if (sizeCheckQueued) return;
            sizeCheckQueued = true;
            try
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    sizeCheckQueued = false;
                    if (IsDisposed || Disposing) return;
                    try { SettleSizeAfterDrag(); } catch { }
                }));
            }
            catch { sizeCheckQueued = false; }
        }

        void SettleSizeAfterDrag()
        {
            int cw = ClientSize.Width;
            if (cw <= 0) return;
            float mz = MaxZoomForScreen();
            float z = cw / (float)(W * dpiScale);
            if (z < MinZoom) z = MinZoom;
            if (z > mz) z = mz;
            int pct = (int)Math.Round(z * 100f, MidpointRounding.AwayFromZero);
            int minPct = (int)Math.Ceiling(MinZoom * 100f);
            int maxPct = (int)Math.Floor(mz * 100f);
            if (maxPct < minPct) maxPct = minPct;
            if (pct < minPct) pct = minPct;
            if (pct > maxPct) pct = maxPct;
            float nz = pct / 100f;
            if (Math.Abs(nz - zoom) > 0.004f)
            {
                core.Cfg.UiZoomPct = pct;
                core.SaveConfig();
                RebuildUiForZoom(nz);
            }
            else
            {
                Size want = new Size(S(W), S(H));
                if (ClientSize != want) ClientSize = want;
            }
        }

        void ResetUiZoom()
        {
            if (Math.Abs(zoom - 1f) <= 0.004f) return;
            core.Cfg.UiZoomPct = 100;
            core.SaveConfig();
            RebuildUiForZoom(1f);
        }

        void RebuildUiForZoom(float nz)
        {
            string prevPage = currentPage;
            zoom = nz;
            scale = dpiScale * zoom;
            SuspendLayout();
            List<Control> old = new List<Control>();
            foreach (Control c in Controls) old.Add(c);
            Controls.Clear();
            for (int i = 0; i < old.Count; i++) { try { old[i].Dispose(); } catch { } }
            navBtns.Clear();
            pages.Clear();
            optMap.Clear();
            customEditors.Clear();
            orderEditors.Clear();
            reportView = null;
            contentHost = null;
            customScroll = null;
            orderScroll = null;
            ClientSize = new Size(S(W), S(H));
            Font = UiDraw.Font(scale, 12.5f, false);
            BuildUi();
            RowCatalog.Normalize(core.Cfg);
            SyncFromConfig();
            if (prevPage != "overview" && pages.ContainsKey(prevPage)) SwitchPage(prevPage);
            ResumeLayout(true);
            Invalidate(true);
        }

        void BuildOverviewPage(Panel p)
        {
            GlassCard c1 = AddCard(p, 20, 10, 874, 150, "运行状态", "HWiNFO 共享内存 + RTSS 共享内存 · 每 500ms 刷新");
            lblRtss = AddLabel(c1, "", 20, 52, 430, 22, Theme.Sub, 12.5f, false);
            lblSource = AddLabel(c1, "", 20, 76, 430, 22, Theme.Sub, 12.5f, false);
            lblGame = AddLabel(c1, "", 20, 100, 430, 22, Theme.Sub, 12.5f, false);
            lblHkStatus = AddLabel(c1, "", 20, 124, 430, 20, Theme.Muted, 11.2f, false);
            AddLabel(c1, "实时帧率", 474, 48, 120, 18, Theme.Muted, 11f, false);
            lblLiveBig = AddLabel(c1, "--", 470, 62, 150, 46, Theme.Green, 32f, true);
            lblLiveSub = AddLabel(c1, "", 636, 54, 214, 70, Theme.Muted, 11.2f, false);
            lblLiveSub.AutoEllipsis = false;

            // ---- left: layout controls ----
            GlassCard c2 = AddCard(p, 20, 168, 430, 330, "OSD 外观与布局", "位置、字号、屏幕拖动、桌面显示与 HWiNFO 自动启动");
            optOsd = AddRawOption(c2, "启用 OSD 叠加层", "在游戏画面与桌面上绘制 PerfHUD 监控信息", 16, 46, 398, 44);
            optDesktopOsd = AddRawOption(c2, "同时在桌面显示 OSD", "无游戏时桌面悬浮显示 · 置顶、鼠标穿透、不抢焦点", 16, 92, 398, 44);
            optDesktopOsd.CheckedChanged += delegate
            {
                if (syncLock) return;
                SyncConfigFromUi();
                core.ApplyConfigFromPanel();
            };
            AddLabel(c2, "位置", 16, 148, 34, 20, Theme.Sub, 12f, false);
            cboAnchor = new ChoiceBar(scale, new string[] { "右上", "左上", "右下", "左下", "自定义" });
            cboAnchor.Location = new Point(S(50), S(142));
            cboAnchor.Size = new Size(S(220), S(32));
            cboAnchor.SelectedIndexChanged += OnCfgChanged;
            c2.Controls.Add(cboAnchor);
            AddLabel(c2, "字号", 280, 148, 34, 20, Theme.Sub, 12f, false);
            numScale = AddNum(c2, 316, 142, 74, 32, 50, 600, 200, 5);
            AddLabel(c2, "%", 392, 148, 24, 20, Theme.Muted, 11f, false);

            AddLabel(c2, "X", 16, 184, 14, 20, Theme.Sub, 12f, false);
            numPosX = AddNum(c2, 32, 178, 76, 30, 0, 7680, 20, 10);
            AddLabel(c2, "Y", 116, 184, 14, 20, Theme.Sub, 12f, false);
            numPosY = AddNum(c2, 132, 178, 76, 30, 0, 4320, 752, 10);
            lblDragHint = AddLabel(c2, "也可直接拖右侧预览框定位", 214, 182, 196, 24, Theme.Muted, 10.6f, false);
            btnDrag = AddButton(c2, "屏幕拖动定位 (Ctrl+Alt+F7)", 16, 214, 210, 36, delegate { Hide(); core.BeginPositionDrag(); }, true);
            AddButton(c2, "应用并保存", 232, 214, 100, 36, delegate { SyncConfigFromUi(); core.ApplyConfigFromPanel(); RefreshStatus(); }, false);
            AddLabel(c2, "拖动顶部条移动；拖四边或四角缩放字号；右键取消", 16, 254, 398, 20, Theme.Dim, 10.5f, false);
            optPreciseHw = AddRawOption(c2, "精确读数（HWiNFO）", "开启：调用 HWiNFO 共享内存精确读数；关闭：结束 HWiNFO 并回退 LHM", 16, 278, 398, 46);

            // ---- right: simulated screen preview ----
            GlassCard c3 = AddCard(p, 464, 168, 430, 330, "屏幕位置预览", "模拟游戏画面上的 OSD 位置 · 可直接拖动 OSD 框");
            monitorPreview = new MonitorPreview(scale);
            monitorPreview.Location = new Point(S(15), S(52));
            monitorPreview.Size = new Size(S(400), S(225));
            monitorPreview.PositionChanged += delegate(int nx, int ny)
            {
                if (previewSync) return;
                Config pc = core.Cfg;
                pc.Anchor = "CUSTOM";
                pc.PosX = nx; pc.PosY = ny;
                previewSync = true;
                try
                {
                    cboAnchor.SelectedIndex = 4;
                    numPosX.SetValueSilent(Math.Max(0, Math.Min(7680, nx)));
                    numPosY.SetValueSilent(Math.Max(0, Math.Min(4320, ny)));
                }
                finally { previewSync = false; }
                core.ApplyConfigFromPanel();
                UpdatePosEnabled();
                UpdatePreviewUi();
                monitorPreview.Invalidate();
            };
            c3.Controls.Add(monitorPreview);
            lblPosPreview = AddLabel(c3, "", 16, 282, 398, 38, Theme.Muted, 10.5f, false);
            lblPosPreview.AutoEllipsis = false;

            // ---- bottom: live OSD lines + quick actions ----
            GlassCard c4 = AddCard(p, 20, 506, 874, 126, "实时 OSD 内容与快捷操作", "当前启用的 OSD 行预览 · 常用操作");
            AddButton(c4, "启动 HWiNFO", 16, 48, 132, 30, delegate { core.StartHwinfo(); }, false);
            AddButton(c4, "保存并重置统计", 156, 48, 144, 30, delegate { MessageWindow.SendControl(4); }, false);
            AddButton(c4, "隐藏到托盘", 308, 48, 114, 30, delegate { Hide(); }, false);
            AddButton(c4, "打开截图目录", 430, 48, 142, 30, delegate { core.OpenFolder(core.ResolveScreenshotDir()); }, false);
            AddButton(c4, "打开报告目录", 580, 48, 142, 30, delegate { core.OpenFolder(core.Resolve(core.Cfg.ReportDir)); }, false);
            lblPreview = new Label();
            lblPreview.Location = new Point(S(16), S(84));
            lblPreview.Size = new Size(S(840), S(36));
            lblPreview.BackColor = Theme.G(15);
            lblPreview.ForeColor = Theme.G(212);
            lblPreview.Font = UiDraw.Mono(scale, 10.2f, false);
            lblPreview.Padding = new Padding(S(8), S(2), S(6), S(2));
            lblPreview.Text = "启动游戏后将在这里实时预览 OSD 内容";
            lblPreview.UseMnemonic = false;
            c4.Controls.Add(lblPreview);
        }

        void BuildBasicPage(Panel p)
        {
            GlassCard c1 = AddCard(p, 20, 14, 874, 160, "帧率与帧时间", "FPS / Low 帧 / 帧时间曲线");
            AddRowOption(c1, "fps", 18, 52, 412, 46);
            AddRowOption(c1, "fps1", 444, 52, 412, 46);
            AddRowOption(c1, "fps01", 18, 102, 412, 46);
            AddRowOption(c1, "graph", 444, 102, 412, 46);

            GlassCard c2 = AddCard(p, 20, 182, 874, 160, "时间与网络", "时钟、运行时长与网络速率 · 新增项默认关闭");
            AddRowOption(c2, "clock", 18, 52, 412, 46);
            AddRowOption(c2, "uptime", 444, 52, 412, 46);
            AddRowOption(c2, "netdown", 18, 102, 412, 46);
            AddRowOption(c2, "netup", 444, 102, 412, 46);

            GlassCard c3 = AddCard(p, 20, 350, 874, 112, "主板电压", "主板 Vcore 传感器独立行 · 默认关闭 · 可手动绑定任意 HWiNFO 读数");
            AddRowOption(c3, "vcore", 18, 52, 412, 46);
            AddLabel(c3, "与 CPU 页的“CPU 电压”不同：这里默认读主板 Vcore。\r\n点击该行右侧“传感器”可改成任意 HWiNFO 读数。", 446, 52, 408, 44, Theme.Dim, 10.8f, false);

            GlassCard c4 = AddCard(p, 20, 470, 874, 144, "OSD 文字外观", "CPU / GPU 横排合并 · 自定义名称与分行 · 监控数字颜色 · 不透明度（实时作用于 OSD 与预览窗）");
            optCompactHw = AddRawOption(c4, "CPU / GPU 指标横排合并", "同类指标合并为一行横排，关闭则每项独立成行", 16, 48, 306, 42);
            AddLabel(c4, "数字颜色", 332, 56, 58, 20, Theme.Sub, 11.2f, false);
            lblOsdColorSwatch = new Label();
            lblOsdColorSwatch.Location = new Point(S(396), S(52));
            lblOsdColorSwatch.Size = new Size(S(28), S(26));
            lblOsdColorSwatch.TextAlign = ContentAlignment.MiddleCenter;
            lblOsdColorSwatch.Font = UiDraw.Font(scale, 10f, true);
            lblOsdColorSwatch.BackColor = Theme.Cyan;
            lblOsdColorSwatch.ForeColor = Theme.G(14);
            lblOsdColorSwatch.Text = "彩";
            c4.Controls.Add(lblOsdColorSwatch);
            AddButton(c4, "选色…", 430, 48, 64, 32, delegate { PickOsdColor(); }, false);
            btnOsdColorReset = AddButton(c4, "分组配色", 500, 48, 76, 32, delegate
            {
                core.Cfg.OsdValueColor = "";
                core.ApplyConfigFromPanel();
                SyncFromConfig();
            }, false);
            AddLabel(c4, "不透明度", 580, 56, 52, 20, Theme.Sub, 11.2f, false);
            numOpacity = AddNum(c4, 634, 48, 64, 32, 10, 100, 100, 10);
            AddLabel(c4, "%", 702, 56, 14, 20, Theme.Muted, 11f, false);
            AddLabel(c4, "100% = 不应用透明", 722, 58, 140, 20, Theme.Dim, 9.2f, false);

            // row 2: custom hardware names + line-break dialog
            AddLabel(c4, "CPU 名称", 16, 101, 62, 20, Theme.Sub, 11.2f, false);
            txtCompactCpu = MakeSmallTextBox(c4, 82, 92, 132, 32, "");
            txtCompactCpu.MaxLength = 12;
            AddLabel(c4, "GPU 名称", 228, 101, 62, 20, Theme.Sub, 11.2f, false);
            txtCompactGpu = MakeSmallTextBox(c4, 294, 92, 132, 32, "");
            txtCompactGpu.MaxLength = 12;
            AddButton(c4, "自定义分行…", 438, 92, 112, 32, delegate { OpenBreakDialog(); }, false);
            lblBreakSummary = AddLabel(c4, "", 562, 96, 298, 32, Theme.Dim, 9.6f, false);
            lblBreakSummary.AutoEllipsis = false;
            txtCompactCpu.TextChanged += delegate { if (syncLock) return; ApplyCompactNameFromUi(true, txtCompactCpu); };
            txtCompactGpu.TextChanged += delegate { if (syncLock) return; ApplyCompactNameFromUi(false, txtCompactGpu); };
        }

        void BuildCpuPage(Panel p)
        {
            GlassCard c1 = AddCard(p, 20, 14, 874, 112, "综合行", "自动去重：已在下方单独启用的指标，不会在总览行里重复显示");
            AddRowOption(c1, "cpu", 18, 52, 412, 46);
            AddLabel(c1, "每个独立指标右侧的“传感器”按钮，\r\n可把该行改为读取任意 HWiNFO 读数（例如把 CPU 电压改成其它电压传感器）。", 444, 54, 412, 42, Theme.Dim, 10.6f, false);

            GlassCard c2 = AddCard(p, 20, 140, 874, 218, "CPU 独立指标", "每个指标独立成行 · 新增项默认关闭 · 点击“传感器”可手动绑定");
            AddRowOption(c2, "cpu_temp", 18, 52, 412, 46);
            AddRowOption(c2, "cpu_load", 444, 52, 412, 46);
            AddRowOption(c2, "cpu_power", 18, 102, 412, 46);
            AddRowOption(c2, "cpu_fan", 444, 102, 412, 46);
            AddRowOption(c2, "cpu_freq", 18, 152, 412, 46);
            AddRowOption(c2, "cpu_volt", 444, 152, 412, 46);

            GlassCard c3 = AddCard(p, 20, 372, 874, 228, "每核心行", "每个物理核心独占一行 · 频率 / 占用 / 温度可分别开关");
            AddRowOption(c3, "cores", 18, 52, 412, 46);
            optCoreClock = AddRawOption(c3, "每核频率 (MHz)", "显示每个核心的精确频率", 444, 52, 412, 46);
            optCoreLoad = AddRawOption(c3, "每核占用 (%)", "显示每个物理核心的占用率", 18, 102, 412, 46);
            optCoreTemp = AddRawOption(c3, "每核温度 (°C)", "显示每个核心的温度", 444, 102, 412, 46);
            AddLabel(c3, "在“顺序与名称”中可把“每核心行”的名称改成自定义前缀（默认 CPU → CPU1…CPU16）。", 18, 164, 838, 22, Theme.Dim, 11f, false);
        }

        void BuildGpuPage(Panel p)
        {
            GlassCard c1 = AddCard(p, 20, 14, 874, 224, "GPU 总览行", "综合行自动去重：下方已单独启用的指标不会在总览行重复出现");
            AddRowOption(c1, "gpu", 18, 52, 412, 46);
            optGpuExtra = AddRawOption(c1, "GPU 扩展行", "显存频率 / 显存温度 / 风扇% · 重复项自动省略", 444, 52, 412, 46);
            optGpuHot = AddRawOption(c1, "总览行显示 GPU 热点", "Hot Spot / 结温 · 已启用独立行时自动省略", 18, 102, 412, 46);
            optGpuVram = AddRawOption(c1, "总览行显示显存占用", "已用 / 总量 GB · 已启用显存独立行时自动省略", 444, 102, 412, 46);
            optGpuFan = AddRawOption(c1, "总览行显示风扇转速", "RPM · 已启用风扇独立行时自动省略", 18, 152, 412, 46);

            GlassCard c2 = AddCard(p, 20, 254, 874, 312, "GPU 独立指标", "每个指标独立成行 · 新增项默认关闭 · 点击“传感器”可手动绑定");
            AddRowOption(c2, "gpu_temp", 18, 52, 412, 46);
            AddRowOption(c2, "gpu_hot", 444, 52, 412, 46);
            AddRowOption(c2, "gpu_load", 18, 102, 412, 46);
            AddRowOption(c2, "gpu_freq", 444, 102, 412, 46);
            AddRowOption(c2, "gpu_power", 18, 152, 412, 46);
            AddRowOption(c2, "gpu_fan", 444, 152, 412, 46);
            AddRowOption(c2, "gpu_vram_pct", 18, 202, 412, 46);
            AddRowOption(c2, "gpu_vram", 444, 202, 412, 46);
            AddRowOption(c2, "gpu_mem_temp", 18, 252, 412, 46);
            AddRowOption(c2, "gpu_mem_freq", 444, 252, 412, 46);

            p.AutoScroll = true;
            int gpuRows = 4, cols = 2;
            int gpuCount = gpuRows * cols;
            GlassCard c3 = AddCard(p, 20, 578, 874, 62 + gpuRows * 90, "实时显卡 · 多卡", "每张显卡独立显示：温度 · 占用 · 显存；无数据自动隐藏（OSD / 报告仍使用主显卡）");
            gpuLiveTiles = new StatTile[gpuCount];
            for (int i = 0; i < gpuCount; i++)
            {
                int col = i % cols, row = i / cols;
                StatTile t = AddTile(c3, "显卡", 18 + col * 426, 52 + row * 90, 416, 80, Theme.Green);
                t.Visible = false;
                gpuLiveTiles[i] = t;
            }
        }

        void BuildRamPage(Panel p)
        {
            GlassCard c1 = AddCard(p, 20, 14, 874, 210, "内存与游戏内存", "内存综合行、占用率、温度与当前游戏进程内存");
            AddRowOption(c1, "ram", 18, 52, 412, 46);
            AddRowOption(c1, "ram_pct", 444, 52, 412, 46);
            AddRowOption(c1, "ram_temp", 18, 102, 412, 46);
            AddRowOption(c1, "proc", 444, 102, 412, 46);
            AddLabel(c1, "内存温度来自 HWiNFO 的内存 / SPD 传感器（部分平台不支持，此时显示 --°C）。", 18, 164, 838, 22, Theme.Dim, 11f, false);

            GlassCard c2 = AddCard(p, 20, 240, 874, 160, "实时读数", "系统内存与当前游戏进程");
            tileRamUsed = AddTile(c2, "内存占用", 18, 52, 202, 84, Theme.Cyan);
            tileRamPct = AddTile(c2, "占用率", 230, 52, 202, 84, Theme.Violet);
            tileRamTemp = AddTile(c2, "内存温度", 442, 52, 202, 84, Theme.Amber);
            tileRamProc = AddTile(c2, "游戏进程内存", 654, 52, 202, 84, Theme.Green);
        }

        StatTile AddTile(GlassCard card, string caption, float x, float y, float w, float h, Color accent)
        {
            StatTile t = new StatTile(scale, caption, accent);
            t.Location = new Point(S(x), S(y));
            t.Size = new Size(S(w), S(h));
            card.Controls.Add(t);
            return t;
        }

        void BuildDiskPage(Panel p)
        {
            p.AutoScroll = true;
            GlassCard c1 = AddCard(p, 20, 14, 874, 146, "硬盘与磁盘性能", "HWiNFO 硬盘温度 · 支持多块硬盘逐盘显示");
            AddRowOption(c1, "disk_temp", 18, 52, 412, 46);
            AddLabel(c1, "仅显示硬盘温度：OSD 的“硬盘温度”取所有硬盘中的最高值，下方实时读数按每块硬盘分别显示。", 18, 108, 838, 22, Theme.Dim, 11f, false);

            int diskRows = 4, tileH = 84, rowStep = 94, cols = 4;
            int diskCount = diskRows * cols;
            GlassCard c2 = AddCard(p, 20, 170, 874, 62 + diskRows * rowStep, "实时读数 · 多硬盘温度", "每块带温度传感器的硬盘独立显示，无温度传感器的硬盘自动省略");
            diskTempTiles = new StatTile[diskCount];
            for (int i = 0; i < diskCount; i++)
            {
                int col = i % cols, row = i / cols;
                StatTile t = AddTile(c2, "硬盘温度", 18 + col * 212, 52 + row * rowStep, 202, tileH, Theme.Amber);
                t.Visible = false;
                diskTempTiles[i] = t;
            }
        }

        void BuildCustomPage(Panel p)
        {
            // left: HWiNFO sensor library
            GlassCard lib = AddCard(p, 20, 14, 404, 622, "HWiNFO 传感器库", "搜索并双击，或选中后点添加");
            txtSensorSearch = MakeSmallTextBox(lib, 16, 50, 288, 30, "");
            txtSensorSearch.Font = UiDraw.Font(scale, 12f, false);
            txtSensorSearch.TextChanged += delegate { RefreshSensorList(); };
            btnRefreshSensors = AddButton(lib, "刷新", 312, 50, 76, 30, delegate { RefreshSensorList(); }, false);
            lblSensorCount = AddLabel(lib, "", 16, 84, 372, 18, Theme.Muted, 10.5f, false);
            lstSensors = new ListBox();
            lstSensors.Location = new Point(S(10), S(106));
            lstSensors.Size = new Size(S(384), S(440));
            lstSensors.BackColor = Theme.G(15);
            lstSensors.ForeColor = Theme.Sub;
            lstSensors.BorderStyle = BorderStyle.None;
            lstSensors.DrawMode = DrawMode.OwnerDrawFixed;
            lstSensors.ItemHeight = S(26);
            lstSensors.Font = UiDraw.Font(scale, 11.3f, false);
            lstSensors.IntegralHeight = false;
            lstSensors.DrawItem += LstSensors_DrawItem;
            lstSensors.DoubleClick += delegate { AddSelectedSensor(); };
            lib.Controls.Add(lstSensors);
            btnAddSensor = AddButton(lib, "＋ 添加为自定义 OSD 行", 16, 560, 372, 40, delegate { AddSelectedSensor(); }, true);

            // right: custom rows
            GlassCard rows = AddCard(p, 438, 14, 456, 622, "我的自定义行", "名称 / 传感器 / 单位 / 小数位 · 支持排序");
            customScroll = new Panel();
            customScroll.Location = new Point(S(12), S(50));
            customScroll.Size = new Size(S(432), S(500));
            customScroll.BackColor = Theme.Card;
            customScroll.AutoScroll = true;
            rows.Controls.Add(customScroll);
            btnAddCustom = AddButton(rows, "＋ 新建空白自定义行", 16, 560, 424, 40, delegate { AddBlankCustomRow(); }, true);
            lblCustomEmpty = new Label();
            lblCustomEmpty.Text = "还没有自定义行\r\n\r\n在左侧搜索 HWiNFO 传感器并添加，\r\n或点击下方“新建空白自定义行”手动填写。";
            lblCustomEmpty.Location = new Point(S(8), S(120));
            lblCustomEmpty.Size = new Size(S(396), S(150));
            lblCustomEmpty.TextAlign = ContentAlignment.MiddleCenter;
            lblCustomEmpty.ForeColor = Theme.Dim;
            lblCustomEmpty.Font = UiDraw.Font(scale, 12f, false);
            lblCustomEmpty.BackColor = Theme.Card;
            customScroll.Controls.Add(lblCustomEmpty);
        }

        void BuildOrderPage(Panel p)
        {
            GlassCard card = AddCard(p, 20, 14, 874, 622, "显示顺序与名称", "拖动行调整顺序（或 ↑ ↓ 微调）· 列表只显示已启用的行 · 名称修改后立即写入 OSD");
            ModernButton btnAddBlank = AddButton(card, "＋ 空出一行", 448, 10, 136, 30, delegate
            {
                List<string> order = new List<string>(core.Cfg.RowOrder);
                order.Add(RowCatalog.NewBlankId(core.Cfg));
                core.Cfg.RowOrder = order.ToArray();
                RowCatalog.Normalize(core.Cfg);
                RebuildOrderRows();
                core.ApplyConfigFromPanel();
            }, false);
            btnAddBlank.SetSmall(true);
            btnAddBlank.BringToFront();
            ModernButton btnResetOrder = AddButton(card, "恢复默认顺序", 596, 10, 126, 30, delegate
            {
                core.Cfg.RowOrder = RowCatalog.DefaultOrder;
                RowCatalog.Normalize(core.Cfg);
                RebuildOrderRows();
                OnCfgChanged(null, EventArgs.Empty);
            }, false);
            btnResetOrder.SetSmall(true);
            btnResetOrder.BringToFront();
            ModernButton btnClearNames = AddButton(card, "清空自定义名称", 730, 10, 130, 30, delegate
            {
                core.Cfg.RowAliases.Clear();
                RebuildOrderRows();
                core.ApplyConfigFromPanel();
            }, false);
            btnClearNames.SetSmall(true);
            btnClearNames.BringToFront();
            // compact hardware row names, right on the order page
            AddLabel(card, "横排名称", 18, 64, 70, 22, Theme.Sub, 11.2f, true);
            AddLabel(card, "CPU", 94, 65, 32, 20, Theme.Muted, 10.6f, false);
            txtOrderCpuName = MakeSmallTextBox(card, 124, 58, 148, 32, "");
            txtOrderCpuName.MaxLength = 12;
            AddLabel(card, "GPU", 288, 65, 32, 20, Theme.Muted, 10.6f, false);
            txtOrderGpuName = MakeSmallTextBox(card, 318, 58, 148, 32, "");
            txtOrderGpuName.MaxLength = 12;
            AddLabel(card, "显示在横排行最前，如 9950X3D / 5090D；留空用默认名称", 482, 65, 360, 20, Theme.Dim, 9.8f, false);
            txtOrderCpuName.TextChanged += delegate { if (syncLock) return; ApplyCompactNameFromUi(true, txtOrderCpuName); };
            txtOrderGpuName.TextChanged += delegate { if (syncLock) return; ApplyCompactNameFromUi(false, txtOrderGpuName); };
            orderScroll = new Panel();
            orderScroll.Location = new Point(S(14), S(102));
            orderScroll.Size = new Size(S(846), S(504));
            orderScroll.BackColor = Theme.Card;
            orderScroll.AutoScroll = true;
            orderScroll.MouseMove += OrderScroll_MouseMove;
            orderScroll.MouseUp += OrderScroll_MouseUp;
            orderScroll.MouseCaptureChanged += delegate
            {
                if (!orderScroll.Capture && dragOrderId != null)
                {
                    dragOrderId = null; dragOrderActive = false;
                    orderScroll.Cursor = Cursors.Default;
                }
            };
            card.Controls.Add(orderScroll);
        }

        void BuildShotPage(Panel p)
        {
            GlassCard c1 = AddCard(p, 20, 14, 874, 244, "截图", "保存位置、格式、命名规则与全局截图快捷键");
            lblShotDetails = AddLabel(c1, "", 18, 52, 838, 34, Theme.Muted, 11.2f, false);
            lblShotDetails.AutoEllipsis = false;
            AddLabel(c1, "保存位置", 18, 100, 74, 22, Theme.Sub, 12f, false);
            txtShotDir = MakeSmallTextBox(c1, 96, 94, 590, 34, "");
            txtShotDir.Leave += delegate { ApplyShotDirFromUi(); };
            txtShotDir.KeyDown += delegate(object o, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; ApplyShotDirFromUi(); }
            };
            AddButton(c1, "浏览…", 696, 94, 80, 34, delegate { BrowseShotDir(); }, false);
            AddButton(c1, "打开目录", 784, 94, 72, 34, delegate { core.OpenFolder(core.ResolveScreenshotDir()); }, false);
            AddLabel(c1, "截图快捷键", 18, 150, 88, 22, Theme.Sub, 12f, false);
            hkShotOsd = AddHotkey(c1, 108, 142, 214, 36);
            AddLabel(c1, "点击后按 End / Home / Insert 等单键或组合键；Esc 取消。默认 End。", 336, 150, 520, 22, Theme.Dim, 11f, false);
            AddButton(c1, "截图 · 含 OSD", 18, 192, 168, 34, delegate { core.TakeShot(true); }, false);
            AddButton(c1, "截图 · 纯画面", 196, 192, 168, 34, delegate { core.TakeShot(false); }, false);
            AddButton(c1, "恢复默认目录", 374, 192, 140, 34, delegate { ResetShotDir(); }, false);

            GlassCard c2 = AddCard(p, 20, 272, 874, 118, "快捷键", "点击输入框后直接按下新组合键 · Esc 取消 · 录制时自动暂停全局热键");
            AddLabel(c2, "开关 OSD", 18, 64, 100, 22, Theme.Sub, 12f, false);
            hkOsd = AddHotkey(c2, 126, 54, 214, 36);
            AddLabel(c2, "全局开关 OSD 叠加层，默认 Ctrl+Alt+F9", 356, 64, 480, 22, Theme.Dim, 11f, false);

            GlassCard c3 = AddCard(p, 20, 404, 874, 156, "其他操作", "");
            AddButton(c3, "启动 HWiNFO", 18, 50, 146, 34, delegate { core.StartHwinfo(); }, false);
            AddButton(c3, "保存并重置统计", 174, 50, 160, 34, delegate { MessageWindow.SendControl(4); }, false);
            AddButton(c3, "隐藏到托盘", 344, 50, 132, 34, delegate { Hide(); }, false);
            AddButton(c3, "打开报告目录", 486, 50, 150, 34, delegate { core.OpenFolder(core.Resolve(core.Cfg.ReportDir)); }, false);
            lblLastShot = AddLabel(c3, "", 18, 98, 838, 44, Theme.Muted, 11.2f, false);
            lblLastShot.AutoEllipsis = false;
        }

        static string NormShotDir(string path)
        {
            try { return Path.GetFullPath(Environment.ExpandEnvironmentVariables((path ?? "").Trim().Trim('"'))).TrimEnd('\\', '/').ToLowerInvariant(); }
            catch { return (path ?? "").Trim().Trim('"').ToLowerInvariant(); }
        }

        void BrowseShotDir()
        {
            string cur = core.ResolveScreenshotDir();
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "选择截图保存位置";
                dlg.ShowNewFolderButton = true;
                try { if (Directory.Exists(cur)) dlg.SelectedPath = cur; } catch { }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (txtShotDir != null) txtShotDir.Text = dlg.SelectedPath;
                ApplyShotDirFromUi();
            }
        }

        void ApplyShotDirFromUi()
        {
            if (syncLock || txtShotDir == null) return;
            string raw = (txtShotDir.Text ?? "").Trim().Trim('"');
            if (raw.Length == 0) raw = "screenshots";
            string cur = core.ResolveShotSettings().Dir;
            bool same = string.Equals(NormShotDir(core.Resolve(raw)), NormShotDir(cur), StringComparison.Ordinal);
            if (same) { UpdateShotInfo(); return; }
            bool outer = syncLock;
            syncLock = true;
            try
            {
                core.Cfg.ScreenshotDir = raw;
                core.Cfg.ScreenshotUseAfterburner = false;
            }
            finally { syncLock = outer; }
            core.ApplyConfigFromPanel();
            UpdateShotInfo();
            RefreshStatus();
        }

        void ResetShotDir()
        {
            if (txtShotDir == null) return;
            txtShotDir.Text = "screenshots";
            core.Cfg.ScreenshotDir = "screenshots";
            core.Cfg.ScreenshotUseAfterburner = false;
            core.ApplyConfigFromPanel();
            UpdateShotInfo();
            RefreshStatus();
        }

        void BuildReportPage(Panel p)
        {
            reportView = new PerformanceReportView(scale, core);
            reportView.Location = new Point(S(19), S(10));
            reportView.Size = new Size(S(874), S(622));
            p.Controls.Add(reportView);
        }

        static bool IsPerfHudAutoStart()
        {
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (k == null) return false;
                    string v = k.GetValue("PerfHUD") as string;
                    return !string.IsNullOrEmpty(v) && v.IndexOf("PerfHUD", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch { return false; }
        }

        static void SetPerfHudAutoStart(bool on)
        {
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (k == null) return;
                    if (on) k.SetValue("PerfHUD", "\"" + Application.ExecutablePath + "\"", Microsoft.Win32.RegistryValueKind.String);
                    else k.DeleteValue("PerfHUD", false);
                }
            }
            catch { }
        }

        void OpenSettingsDialog()
        {
            using (Form dlg = new Form())
            {
                float s = scale > 0 ? scale : 1f;
                int W = (int)(520 * s), H = (int)(868 * s), M = (int)(24 * s), IW = W - 2 * M;
                using (Font fNorm = UiDraw.Font(s, 13.5f, false))
                using (Font fBold = UiDraw.Font(s, 13.5f, true))
                using (Font fTitle = UiDraw.Font(s, 17f, true))
                {
                    dlg.Text = "PerfHUD 设置";
                    dlg.StartPosition = FormStartPosition.CenterParent;
                    dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                    dlg.MaximizeBox = false; dlg.MinimizeBox = false;
                    dlg.ShowInTaskbar = false;
                    dlg.AutoScaleMode = AutoScaleMode.None;
                    dlg.BackColor = Theme.Bg;
                    dlg.ForeColor = Theme.Text;
                    dlg.Font = fNorm;
                    dlg.ClientSize = new Size(W, H);

                    Label title = new Label();
                    title.Text = "⚙ 设置";
                    title.Location = new Point(M, (int)(16 * s)); title.Size = new Size(IW, (int)(32 * s));
                    title.Font = fTitle; title.ForeColor = Theme.Text;
                    dlg.Controls.Add(title);
                    Label sub = new Label();
                    sub.Text = "可切换界面风格；保存后主界面会立即按新风格重建";
                    sub.Location = new Point(M, (int)(54 * s)); sub.Size = new Size(IW, (int)(24 * s));
                    sub.ForeColor = Theme.Muted; sub.Font = fNorm;
                    dlg.Controls.Add(sub);

                    // v2.68: 界面风格切换（Thermal HUD / 经典黑白）
                    Label lblStyle = new Label();
                    lblStyle.Text = "界面风格"; lblStyle.ForeColor = Theme.Text; lblStyle.Font = fBold;
                    lblStyle.Location = new Point(M, (int)(94 * s)); lblStyle.Size = new Size((int)(110 * s), (int)(26 * s));
                    dlg.Controls.Add(lblStyle);
                    ComboBox cmbStyle = new ComboBox();
                    cmbStyle.DropDownStyle = ComboBoxStyle.DropDownList;
                    cmbStyle.Font = fNorm;
                    string[] styleVals = new string[] { "thermal", "classic" };
                    string[] styleNames = new string[] { "Thermal HUD（深海军蓝 · 高亮卡片）", "经典黑白（黑 / 白 / 灰阶）" };
                    for (int i = 0; i < styleNames.Length; i++) cmbStyle.Items.Add(styleNames[i]);
                    cmbStyle.SelectedIndex = string.Equals(core.Cfg.UiStyle, "classic", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                    cmbStyle.Location = new Point(M + (int)(116 * s), (int)(92 * s));
                    cmbStyle.Size = new Size(IW - (int)(116 * s), (int)(28 * s));
                    dlg.Controls.Add(cmbStyle);

                    int y = (int)(140 * s);
                    CheckBox chkAuto = new CheckBox();
                    chkAuto.Text = "开机自动启动 PerfHUD"; chkAuto.Checked = IsPerfHudAutoStart();
                    chkAuto.Location = new Point(M, y); chkAuto.Size = new Size(IW, (int)(28 * s));
                    chkAuto.ForeColor = Theme.Text; chkAuto.Font = fNorm;
                    dlg.Controls.Add(chkAuto); y += (int)(38 * s);
                    CheckBox chkPrecise = new CheckBox();
                    chkPrecise.Text = "精确读数（开启调用 HWiNFO；关闭结束 HWiNFO 并回退 LHM）"; chkPrecise.Checked = core.Cfg.PreciseReadings;
                    chkPrecise.Location = new Point(M, y); chkPrecise.Size = new Size(IW, (int)(28 * s));
                    chkPrecise.ForeColor = Theme.Text; chkPrecise.Font = fNorm;
                    dlg.Controls.Add(chkPrecise); y += (int)(38 * s);
                    CheckBox chkHw = new CheckBox();
                    chkHw.Text = "启动时自动拉起 HWiNFO（仅传感器模式 + 共享内存）"; chkHw.Checked = core.Cfg.AutoStartHWiNFO;
                    chkHw.Location = new Point(M, y); chkHw.Size = new Size(IW, (int)(28 * s));
                    chkHw.ForeColor = Theme.Text; chkHw.Font = fNorm;
                    dlg.Controls.Add(chkHw); y += (int)(38 * s);
                    CheckBox chkRt = new CheckBox();
                    chkRt.Text = "启动时自动拉起 RTSS（OSD 显示）"; chkRt.Checked = core.Cfg.AutoStartRtss;
                    chkRt.Location = new Point(M, y); chkRt.Size = new Size(IW, (int)(28 * s));
                    chkRt.ForeColor = Theme.Text; chkRt.Font = fNorm;
                    dlg.Controls.Add(chkRt); y += (int)(38 * s);
                    CheckBox chkClose = new CheckBox();
                    chkClose.Text = "点击右上角 X 时隐藏到托盘（不勾选则直接退出 PerfHUD）"; chkClose.Checked = core.Cfg.CloseToTray;
                    chkClose.Location = new Point(M, y); chkClose.Size = new Size(IW, (int)(28 * s));
                    chkClose.ForeColor = Theme.Text; chkClose.Font = fNorm;
                    dlg.Controls.Add(chkClose); y += (int)(38 * s);
                    y += (int)(10 * s);

                    // v3.14: HWiNFO 读取频率（SensorInterval + PerfHUD 共享内存读取周期；SnapshotPolling 固定为 0）
                    Label lblHwPoll = new Label();
                    lblHwPoll.Text = "HWiNFO 读取频率"; lblHwPoll.ForeColor = Theme.Text; lblHwPoll.Font = fBold;
                    lblHwPoll.Location = new Point(M, y + (int)(4 * s)); lblHwPoll.Size = new Size((int)(130 * s), (int)(26 * s));
                    dlg.Controls.Add(lblHwPoll);
                    ComboBox cmbHwPoll = new ComboBox();
                    cmbHwPoll.DropDownStyle = ComboBoxStyle.DropDownList;
                    cmbHwPoll.Font = fNorm;
                    int[] hwPollVals = new int[] { 1000, 500, 250 };
                    string[] hwPollNames = new string[] { "1000 ms（1 Hz · 推荐，省 CPU）", "500 ms（2 Hz · 更灵敏）", "250 ms（4 Hz · 最跟手，占用最高）" };
                    for (int i = 0; i < hwPollNames.Length; i++) cmbHwPoll.Items.Add(hwPollNames[i]);
                    int hwPollSel = 0;
                    for (int i = 0; i < hwPollVals.Length; i++) if (hwPollVals[i] == core.Cfg.HwPollMs) hwPollSel = i;
                    cmbHwPoll.SelectedIndex = hwPollSel;
                    cmbHwPoll.Location = new Point(M + (int)(136 * s), y);
                    cmbHwPoll.Size = new Size(IW - (int)(136 * s), (int)(28 * s));
                    dlg.Controls.Add(cmbHwPoll);
                    Label lblHwPollHint = new Label();
                    lblHwPollHint.Text = "保持 SnapshotPolling=0，只把 HWiNFO64.INI 的 SensorInterval 和 PerfHUD 读取周期同步为所选值；保存后自动重启 HWiNFO 生效。\n更灵敏只加快 OSD/实时读数，会增加 HWiNFO 的 CPU 占用；性能报告仍按 1 秒采样，不受影响。";
                    lblHwPollHint.ForeColor = Theme.Muted; lblHwPollHint.Font = UiDraw.Font(s, 10.8f, false);
                    lblHwPollHint.Location = new Point(M, y + (int)(31 * s)); lblHwPollHint.Size = new Size(IW, (int)(54 * s));
                    lblHwPollHint.AutoEllipsis = false;
                    dlg.Controls.Add(lblHwPollHint);
                    y += (int)(88 * s);

                    // v2.38: 采样频率设置（监控循环轮询间隔）
                    Label lblPoll = new Label();
                    lblPoll.Text = "采样频率"; lblPoll.ForeColor = Theme.Text; lblPoll.Font = fBold;
                    lblPoll.Location = new Point(M, y + (int)(4 * s)); lblPoll.Size = new Size((int)(110 * s), (int)(26 * s));
                    dlg.Controls.Add(lblPoll);
                    ComboBox cmbPoll = new ComboBox();
                    cmbPoll.DropDownStyle = ComboBoxStyle.DropDownList;
                    cmbPoll.Font = fNorm;
                    int[] pollVals = new int[] { 50, 100, 200, 500 };
                    string[] pollNames = new string[] { "50 ms（20 Hz · 高刷新）", "100 ms（10 Hz · 默认）", "200 ms（5 Hz · 省资源）", "500 ms（2 Hz · 极省资源）" };
                    for (int i = 0; i < pollNames.Length; i++) cmbPoll.Items.Add(pollNames[i]);
                    int pollSel = 1, pollBest = int.MaxValue;
                    for (int i = 0; i < pollVals.Length; i++)
                    {
                        int d = Math.Abs(pollVals[i] - core.Cfg.PollMs);
                        if (d < pollBest) { pollBest = d; pollSel = i; }
                    }
                    cmbPoll.SelectedIndex = pollSel;
                    cmbPoll.Location = new Point(M + (int)(116 * s), y);
                    cmbPoll.Size = new Size(IW - (int)(116 * s), (int)(28 * s));
                    dlg.Controls.Add(cmbPoll);
                    Label lblPollHint = new Label();
                    lblPollHint.Text = "读取帧时间 / 传感器 / 刷新 OSD 的循环间隔；越高越跟手，CPU 占用略增，默认 100 ms。";
                    lblPollHint.ForeColor = Theme.Muted; lblPollHint.Font = UiDraw.Font(s, 11f, false);
                    lblPollHint.Location = new Point(M, y + (int)(32 * s)); lblPollHint.Size = new Size(IW, (int)(22 * s));
                    dlg.Controls.Add(lblPollHint);
                    y += (int)(64 * s);

                    // v2.63: 实时刷新频率与统计窗口设置
                    Label lblLiveRefresh = new Label();
                    lblLiveRefresh.Text = "实时刷新间隔"; lblLiveRefresh.ForeColor = Theme.Text; lblLiveRefresh.Font = fBold;
                    lblLiveRefresh.Location = new Point(M, y + (int)(4 * s)); lblLiveRefresh.Size = new Size((int)(140 * s), (int)(26 * s));
                    dlg.Controls.Add(lblLiveRefresh);
                    ComboBox cmbLiveRefresh = new ComboBox();
                    cmbLiveRefresh.DropDownStyle = ComboBoxStyle.DropDownList;
                    cmbLiveRefresh.Font = fNorm;
                    int[] refreshVals = new int[] { 250, 500, 1000 };
                    string[] refreshNames = new string[] { "250 ms（4 Hz · 更快）", "500 ms（2 Hz · 默认，与 FPS 同频）", "1000 ms（1 Hz · 省资源）" };
                    for (int i = 0; i < refreshNames.Length; i++) cmbLiveRefresh.Items.Add(refreshNames[i]);
                    int refSel = 1, refBest = int.MaxValue;
                    for (int i = 0; i < refreshVals.Length; i++)
                    {
                        int d = Math.Abs(refreshVals[i] - core.Cfg.LiveRefreshMs);
                        if (d < refBest) { refBest = d; refSel = i; }
                    }
                    cmbLiveRefresh.SelectedIndex = refSel;
                    cmbLiveRefresh.Location = new Point(M + (int)(146 * s), y);
                    cmbLiveRefresh.Size = new Size(IW - (int)(146 * s), (int)(28 * s));
                    dlg.Controls.Add(cmbLiveRefresh);
                    Label lblLiveRefreshHint = new Label();
                    lblLiveRefreshHint.Text = "实时 FPS / AVG / 1% Low / OSD 统一按这个间隔刷新。";
                    lblLiveRefreshHint.ForeColor = Theme.Muted; lblLiveRefreshHint.Font = UiDraw.Font(s, 11f, false);
                    lblLiveRefreshHint.Location = new Point(M, y + (int)(31 * s)); lblLiveRefreshHint.Size = new Size(IW, (int)(22 * s));
                    dlg.Controls.Add(lblLiveRefreshHint);
                    y += (int)(58 * s);

                    // v2.71: 性能报告曲线平滑（仅影响图表显示，不修改保存的原始采样）
                    Label lblChartSmooth = new Label();
                    lblChartSmooth.Text = "报告曲线平滑"; lblChartSmooth.ForeColor = Theme.Text; lblChartSmooth.Font = fBold;
                    lblChartSmooth.Location = new Point(M, y + (int)(4 * s)); lblChartSmooth.Size = new Size((int)(140 * s), (int)(26 * s));
                    dlg.Controls.Add(lblChartSmooth);
                    ComboBox cmbChartSmooth = new ComboBox();
                    cmbChartSmooth.DropDownStyle = ComboBoxStyle.DropDownList;
                    cmbChartSmooth.Font = fNorm;
                    // v2.74: FPS / 1% Low / 0.1% Low 统一平滑点数，默认关闭=原始采样
                    int[] smoothVals = new int[] { 0, 1, 2, 3 };
                    string[] smoothNames = new string[] { "关闭（原始采样）", "3 点平均（轻度）", "5 点平均（标准）", "7 点平均（较强）" };
                    for (int i = 0; i < smoothNames.Length; i++) cmbChartSmooth.Items.Add(smoothNames[i]);
                    int smoothSel = Math.Max(0, Math.Min(smoothVals.Length - 1, core.Cfg.ReportSmoothRadius));
                    cmbChartSmooth.SelectedIndex = smoothSel;
                    cmbChartSmooth.Location = new Point(M + (int)(146 * s), y);
                    cmbChartSmooth.Size = new Size(IW - (int)(146 * s), (int)(28 * s));
                    dlg.Controls.Add(cmbChartSmooth);
                    Label lblChartSmoothHint = new Label();
                    lblChartSmoothHint.Text = "FPS / 1% Low / 0.1% Low 统一使用每秒采样与同一平滑点数；默认关闭=原始采样。";
                    lblChartSmoothHint.ForeColor = Theme.Muted; lblChartSmoothHint.Font = UiDraw.Font(s, 11f, false);
                    lblChartSmoothHint.Location = new Point(M, y + (int)(31 * s)); lblChartSmoothHint.Size = new Size(IW, (int)(22 * s));
                    dlg.Controls.Add(lblChartSmoothHint);
                    y += (int)(60 * s);

                    Label lblWin = new Label();
                    lblWin.Text = "实时统计窗口（秒 / 仅影响实时读数，最终报告仍按全场统计）";
                    lblWin.ForeColor = Theme.Text; lblWin.Font = fBold;
                    lblWin.Location = new Point(M, y); lblWin.Size = new Size(IW, (int)(24 * s));
                    dlg.Controls.Add(lblWin);
                    y += (int)(28 * s);
                    string[] winNames = new string[] { "AVG / FT 平均窗口", "1% Low 统计窗口", "0.1% Low 统计窗口" };
                    int[] winVals = new int[] { Math.Max(1, Math.Min(15, core.Cfg.LiveAvgWindowMs / 1000)), Math.Max(5, Math.Min(180, core.Cfg.LiveLow1WindowMs / 1000)), Math.Max(5, Math.Min(300, core.Cfg.LiveLow01WindowMs / 1000)) };
                    int[] winMin = new int[] { 1, 5, 5 };
                    int[] winMax = new int[] { 15, 180, 300 };
                    NumericUpDown[] winNuds = new NumericUpDown[3];
                    for (int wi = 0; wi < 3; wi++)
                    {
                        Label wl = new Label();
                        wl.Text = winNames[wi]; wl.ForeColor = Theme.Sub; wl.Font = fNorm;
                        wl.Location = new Point(M, y + (int)(3 * s)); wl.Size = new Size((int)(180 * s), (int)(24 * s));
                        dlg.Controls.Add(wl);
                        NumericUpDown nud = new NumericUpDown();
                        nud.Font = fNorm; nud.Minimum = winMin[wi]; nud.Maximum = winMax[wi]; nud.Value = winVals[wi]; nud.DecimalPlaces = 0;
                        nud.Location = new Point(M + (int)(190 * s), y); nud.Size = new Size((int)(76 * s), (int)(26 * s));
                        dlg.Controls.Add(nud); winNuds[wi] = nud;
                        Label ws = new Label();
                        ws.Text = "秒"; ws.ForeColor = Theme.Muted; ws.Font = fNorm;
                        ws.Location = new Point(M + (int)(272 * s), y + (int)(3 * s)); ws.Size = new Size((int)(40 * s), (int)(24 * s));
                        dlg.Controls.Add(ws);
                        y += (int)(32 * s);
                    }
                    y += (int)(8 * s);

                    Button btnCfg = new Button();
                    btnCfg.Text = "打开配置目录"; btnCfg.Font = fNorm;
                    btnCfg.Location = new Point(M, y); btnCfg.Size = new Size(IW / 2 - (int)(8 * s), (int)(34 * s));
                    btnCfg.FlatStyle = FlatStyle.Flat; btnCfg.FlatAppearance.BorderColor = Theme.G(60);
                    btnCfg.BackColor = Theme.G(26); btnCfg.ForeColor = Theme.Sub;
                    btnCfg.Click += delegate { core.OpenFolder(AppDomain.CurrentDomain.BaseDirectory); };
                    dlg.Controls.Add(btnCfg);
                    Button btnAbout = new Button();
                    btnAbout.Text = "关于 PerfHUD"; btnAbout.Font = fNorm;
                    btnAbout.Location = new Point(M + IW / 2 + (int)(8 * s), y); btnAbout.Size = new Size(IW / 2 - (int)(8 * s), (int)(34 * s));
                    btnAbout.FlatStyle = FlatStyle.Flat; btnAbout.FlatAppearance.BorderColor = Theme.G(60);
                    btnAbout.BackColor = Theme.G(26); btnAbout.ForeColor = Theme.Sub;
                    btnAbout.Click += delegate { MessageBox.Show(dlg, "PerfHUD v3.16\n游戏性能监控 / OSD / 性能报告\nHWiNFO 共享内存 + RTSS 文本 OSD\n当前主题：" + (Theme.IsThermal ? "Thermal HUD" : "经典黑白"), "关于 PerfHUD", MessageBoxButtons.OK, MessageBoxIcon.Information); };
                    dlg.Controls.Add(btnAbout);

                    int by = H - M - (int)(36 * s);
                    int bwOk = (int)(112 * s), bwCancel = (int)(96 * s), gap = (int)(12 * s), bh = (int)(36 * s);
                    Button ok = new Button();
                    ok.Text = "保存设置"; ok.Font = fBold; ok.DialogResult = DialogResult.OK;
                    ok.Location = new Point(W - M - bwCancel - gap - bwOk, by); ok.Size = new Size(bwOk, bh);
                    ok.FlatStyle = FlatStyle.Flat; ok.FlatAppearance.BorderColor = Theme.G(210);
                    ok.BackColor = Theme.G(210); ok.ForeColor = Theme.G(12);
                    Button cancel = new Button();
                    cancel.Text = "取消"; cancel.Font = fNorm; cancel.DialogResult = DialogResult.Cancel;
                    cancel.Location = new Point(W - M - bwCancel, by); cancel.Size = new Size(bwCancel, bh);
                    cancel.FlatStyle = FlatStyle.Flat; cancel.FlatAppearance.BorderColor = Theme.G(60);
                    cancel.BackColor = Theme.G(26); cancel.ForeColor = Theme.Sub;
                    dlg.Controls.Add(ok); dlg.Controls.Add(cancel);
                    dlg.AcceptButton = ok; dlg.CancelButton = cancel;
                    if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;

                    string oldStyle = string.Equals(core.Cfg.UiStyle, "classic", StringComparison.OrdinalIgnoreCase) ? "classic" : "thermal";
                    SetPerfHudAutoStart(chkAuto.Checked);
                    core.Cfg.PreciseReadings = chkPrecise.Checked;
                    core.Cfg.HwPollMs = hwPollVals[Math.Max(0, cmbHwPoll.SelectedIndex)];
                    core.Cfg.AutoStartHWiNFO = chkHw.Checked;
                    core.Cfg.AutoStartRtss = chkRt.Checked;
                    core.Cfg.CloseToTray = chkClose.Checked;
                    core.Cfg.UiStyle = styleVals[Math.Max(0, cmbStyle.SelectedIndex)];
                    core.Cfg.PollMs = pollVals[Math.Max(0, cmbPoll.SelectedIndex)];
                    core.Cfg.LiveRefreshMs = refreshVals[Math.Max(0, cmbLiveRefresh.SelectedIndex)];
                    core.Cfg.ReportSmoothRadius = smoothVals[Math.Max(0, cmbChartSmooth.SelectedIndex)];
                    core.Cfg.LiveAvgWindowMs = (int)winNuds[0].Value * 1000;
                    core.Cfg.LiveLow1WindowMs = (int)winNuds[1].Value * 1000;
                    core.Cfg.LiveLow01WindowMs = (int)winNuds[2].Value * 1000;
                    try { core.SaveConfig(); } catch { }
                    try { core.ApplyConfigFromPanel(); } catch { }
                    if (reportView != null) reportView.Invalidate();
                    if (!string.Equals(oldStyle, core.Cfg.UiStyle, StringComparison.OrdinalIgnoreCase))
                    {
                        // 风格变化：应用新主题并重建主窗口（设置对话框在 using 结束时自动释放）
                        Theme.ApplyStyle(core.Cfg.UiStyle);
                        BeginInvoke(new Action(delegate { try { core.ReopenPanel(); } catch { } }));
                        return;
                    }
                    RefreshStatus();
                    Invalidate();
                }
            }
        }

        // ---------------- v2.39 clean / netji page ----------------
        void BuildCleanPage(Panel p)
        {
            GlassCard c1 = AddCard(p, 20, 10, 874, 410, "清理与净机", "一键净机 = 结束勾选进程 + 可选暂停服务 + 释放内存；勾选/取消会自动记住该清理 / 不该清理");
            AddButton(c1, "扫描进程", 16, 50, 90, 32, delegate { RefreshCleanList(); AddCleanLog("扫描完成：" + cleanRows.Count + " 个候选进程"); }, false);
            AddButton(c1, "一键净机", 114, 50, 110, 32, delegate { RunCleanAsync(true); }, true);
            AddButton(c1, "结束所选", 232, 50, 98, 32, delegate { RunCleanAsync(false); }, false);
            AddButton(c1, "一键释放内存", 338, 50, 122, 32, delegate { RunMemoryOnly(); }, false);
            AddButton(c1, "恢复服务", 468, 50, 108, 32, delegate { RunRestoreServices(); }, false);

            AddButton(c1, "记住所选=清理", 16, 88, 126, 30, delegate { RememberSelected("clean"); }, false);
            AddButton(c1, "记住所选=不清理", 150, 88, 136, 30, delegate { RememberSelected("keep"); }, false);
            AddButton(c1, "忘记所选", 294, 88, 96, 30, delegate { RememberSelected(""); }, false);

            chkCleanSvc = new CheckBox();
            chkCleanSvc.Text = "一键净机时同时暂停无用服务（13 项）";
            chkCleanSvc.AutoSize = false;
            chkCleanSvc.Location = new Point(S(406), S(91));
            chkCleanSvc.Size = new Size(S(440), S(26));
            chkCleanSvc.ForeColor = Theme.Sub;
            chkCleanSvc.BackColor = Color.Transparent;
            chkCleanSvc.Font = UiDraw.Font(scale, 10.8f, false);
            chkCleanSvc.FlatStyle = FlatStyle.Flat;
            chkCleanSvc.Checked = core.Cfg.CleanStopServices;
            chkCleanSvc.CheckedChanged += delegate { core.Cfg.CleanStopServices = chkCleanSvc.Checked; try { core.SaveConfig(); } catch { } };
            c1.Controls.Add(chkCleanSvc);

            Panel cleanHeader = new Panel();
            cleanHeader.Location = new Point(S(16), S(128));
            cleanHeader.Size = new Size(S(842), S(24));
            cleanHeader.BackColor = Theme.G(30);
            c1.Controls.Add(cleanHeader);
            string[] cleanCols = new string[] { "进程", "PID", "内存 MB", "状态 / 记忆", "窗口标题 / 路径提示" };
            int[] cleanColX = new int[] { 12, 162, 224, 306, 428 };
            int[] cleanColW = new int[] { 138, 50, 70, 110, 410 };
            for (int ci = 0; ci < cleanCols.Length; ci++)
            {
                Label ch = new Label();
                ch.Text = cleanCols[ci];
                ch.Location = new Point(S(cleanColX[ci]), S(3));
                ch.Size = new Size(S(cleanColW[ci]), S(19));
                ch.ForeColor = Theme.Sub;
                ch.BackColor = Color.Transparent;
                ch.Font = UiDraw.Font(scale, 10.5f, true);
                ch.UseMnemonic = false;
                cleanHeader.Controls.Add(ch);
            }

            lvClean = new ListView();
            lvClean.Location = new Point(S(16), S(152));
            lvClean.Size = new Size(S(842), S(196));
            lvClean.View = View.Details;
            lvClean.CheckBoxes = true;
            lvClean.FullRowSelect = true;
            lvClean.HideSelection = false;
            lvClean.MultiSelect = true;
            lvClean.HeaderStyle = ColumnHeaderStyle.None;
            lvClean.BackColor = Theme.G(14);
            lvClean.ForeColor = Theme.Text;
            lvClean.BorderStyle = BorderStyle.FixedSingle;
            lvClean.Font = UiDraw.Font(scale, 10.5f, false);
            lvClean.Columns.Add("进程", S(150));
            lvClean.Columns.Add("PID", S(62));
            lvClean.Columns.Add("内存 MB", S(82));
            lvClean.Columns.Add("状态 / 记忆", S(122));
            lvClean.Columns.Add("窗口标题 / 路径提示", S(420));
            lvClean.ShowItemToolTips = true;
            c1.Controls.Add(lvClean);
            lvClean.BringToFront();

            lblCleanStatus = AddLabel(c1, "", 18, 354, 838, 46, Theme.Muted, 11f, false);
            lblCleanStatus.AutoEllipsis = false;

            GlassCard c2 = AddCard(p, 20, 428, 874, 186, "净机日志与记忆规则", "勾选/取消后执行会记住规则；也可用“记住所选”直接指定（保存在 config.json 的 CleanRules）");
            txtCleanLog = new TextBox();
            txtCleanLog.Location = new Point(S(16), S(46));
            txtCleanLog.Size = new Size(S(842), S(126));
            txtCleanLog.Multiline = true;
            txtCleanLog.ReadOnly = true;
            txtCleanLog.ScrollBars = ScrollBars.Vertical;
            txtCleanLog.BackColor = Theme.G(13);
            txtCleanLog.ForeColor = Theme.Muted;
            txtCleanLog.BorderStyle = BorderStyle.FixedSingle;
            txtCleanLog.Font = UiDraw.Font(scale, 10.5f, false);
            c2.Controls.Add(txtCleanLog);
        }

        void UpdateCleanStatus()
        {
            if (lblCleanStatus == null) return;
            PcCleaner.EnsureRules(core.Cfg);
            int checkedN = 0, recN = 0;
            for (int i = 0; i < cleanRows.Count; i++) if (cleanRows[i].Recommended) recN++;
            if (lvClean != null) checkedN = lvClean.CheckedItems.Count;
            lblCleanStatus.Text = "候选 " + cleanRows.Count + " 个进程 · 推荐/记住清理 " + recN + " 个 · 已勾选 " + checkedN + " 个 · 上次扫描 " + DateTime.Now.ToString("HH:mm:ss")
                + "\r\n已记住规则：" + PcCleaner.RuleCount(core.Cfg, "clean") + " 个“清理” / " + PcCleaner.RuleCount(core.Cfg, "keep") + " 个“不清理” · 记住不清理的进程已从候选和内存释放中跳过";
        }

        void RefreshCleanList()
        {
            if (lvClean == null || lvClean.IsDisposed) return;
            PcCleaner.EnsureRules(core.Cfg);
            cleanRows = PcCleaner.Scan(core.Cfg, core.Target != null ? core.Target.Pid : 0);
            lvClean.BeginUpdate();
            try
            {
                lvClean.Items.Clear();
                for (int i = 0; i < cleanRows.Count; i++)
                {
                    CleanProcRow r = cleanRows[i];
                    ListViewItem it = new ListViewItem(r.Name);
                    it.SubItems.Add(r.Pid.ToString());
                    it.SubItems.Add(r.Mb.ToString());
                    string state = r.Recommended ? (r.Rule == "clean" ? "记住：清理" : "推荐") : "普通";
                    it.SubItems.Add(state);
                    it.SubItems.Add(string.IsNullOrEmpty(r.Title) ? "(无窗口)" : r.Title);
                    it.Tag = r;
                    it.ToolTipText = string.IsNullOrEmpty(r.Path) ? "(路径不可读)" : r.Path;
                    it.Checked = r.Recommended;
                    it.ForeColor = r.Recommended ? Theme.Text : Theme.Muted;
                    lvClean.Items.Add(it);
                }
            }
            finally { lvClean.EndUpdate(); }
            UpdateCleanStatus();
        }

        List<CleanProcRow> GetCheckedCleanRows(out HashSet<int> pids)
        {
            List<CleanProcRow> rows = new List<CleanProcRow>();
            pids = new HashSet<int>();
            if (lvClean == null) return rows;
            for (int i = 0; i < lvClean.CheckedItems.Count; i++)
            {
                CleanProcRow r = lvClean.CheckedItems[i].Tag as CleanProcRow;
                if (r == null || pids.Contains(r.Pid)) continue;
                rows.Add(r);
                pids.Add(r.Pid);
            }
            return rows;
        }

        void AddCleanLog(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            try { core.Log("clean: " + line.Replace("\r\n", " | ")); } catch { }
            if (txtCleanLog == null || txtCleanLog.IsDisposed) return;
            try
            {
                if (txtCleanLog.TextLength > 24000) txtCleanLog.Clear();
                string stamp = "[" + DateTime.Now.ToString("HH:mm:ss") + "] ";
                txtCleanLog.AppendText(stamp + line.Replace("\r\n", "\r\n" + new string(' ', stamp.Length)) + "\r\n");
                txtCleanLog.SelectionStart = txtCleanLog.TextLength;
                txtCleanLog.ScrollToCaret();
            }
            catch { }
        }

        void RememberSelected(string rule)
        {
            if (lvClean == null) return;
            int n = 0;
            for (int i = 0; i < lvClean.CheckedItems.Count; i++)
            {
                CleanProcRow r = lvClean.CheckedItems[i].Tag as CleanProcRow;
                if (r == null) continue;
                PcCleaner.SetRule(core.Cfg, r.Name, rule);
                n++;
            }
            if (n == 0) { AddCleanLog("请先勾选要记住的进程。"); return; }
            try { core.SaveConfig(); } catch { }
            RefreshCleanList();
            if (rule == "clean") AddCleanLog("已记住“清理”：" + n + " 个进程（以后一键净机会默认勾选）。");
            else if (rule == "keep") AddCleanLog("已记住“不清理”：" + n + " 个进程（以后一键净机/内存释放都会跳过，已从候选列表移出）。");
            else AddCleanLog("已忘记 " + n + " 个进程的记忆规则，恢复默认推荐。");
        }

        void RunCleanAsync(bool full)
        {
            if (System.Threading.Interlocked.Exchange(ref cleanBusy, 1) == 1) { AddCleanLog("正在执行清理，请稍候…"); return; }
            if (lvClean == null || (full && lvClean.Items.Count == 0)) RefreshCleanList();
            HashSet<int> pids;
            List<CleanProcRow> rows = GetCheckedCleanRows(out pids);
            if (!full && pids.Count == 0)
            {
                System.Threading.Interlocked.Exchange(ref cleanBusy, 0);
                AddCleanLog("没有勾选任何进程。");
                return;
            }
            PcCleaner.EnsureRules(core.Cfg);
            int lc, lk;
            PcCleaner.CommitLearning(core.Cfg, cleanRows, pids, out lc, out lk);
            try { core.SaveConfig(); } catch { }
            AddCleanLog("本轮已学习：" + (lc + lk > 0 ? "新增 清理=" + lc + "、不清理=" + lk : "勾选与记忆一致") + "；累计 清理=" + PcCleaner.RuleCount(core.Cfg, "clean") + "、不清理=" + PcCleaner.RuleCount(core.Cfg, "keep"));
            bool stopSvc = full && core.Cfg.CleanStopServices;
            int skipPid = core.Target != null ? core.Target.Pid : 0;
            Config cfg = core.Cfg;
            if (lblCleanStatus != null) lblCleanStatus.Text = full ? "正在执行一键净机…" : "正在结束所选进程…";
            System.Threading.Thread t = new System.Threading.Thread(delegate()
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                try
                {
                    sb.Append(PcCleaner.KillChecked(cfg, rows, pids));
                    if (full)
                    {
                        if (stopSvc) sb.Append(PcCleaner.StopServices());
                        sb.Append(MemoryRelease.Release(cfg, skipPid));
                    }
                }
                catch (Exception ex) { sb.AppendLine("清理异常：" + ex.Message); }
                string outText = sb.ToString();
                System.Threading.Interlocked.Exchange(ref cleanBusy, 0);
                try
                {
                    if (IsHandleCreated && !IsDisposed)
                        BeginInvoke((Action)delegate { AddCleanLog(outText); RefreshCleanList(); });
                }
                catch { }
            });
            t.IsBackground = true;
            t.Name = "PcCleaner";
            t.Start();
        }

        void RunMemoryOnly()
        {
            if (System.Threading.Interlocked.Exchange(ref cleanBusy, 1) == 1) { AddCleanLog("正在执行清理，请稍候…"); return; }
            Config cfg = core.Cfg;
            int skipPid = core.Target != null ? core.Target.Pid : 0;
            AddCleanLog("开始一键释放内存（跳过保护及已记住不清理的进程）…");
            System.Threading.Thread t = new System.Threading.Thread(delegate()
            {
                string msg;
                try { msg = MemoryRelease.Release(cfg, skipPid); }
                catch (Exception ex) { msg = "释放内存失败：" + ex.Message; }
                System.Threading.Interlocked.Exchange(ref cleanBusy, 0);
                try
                {
                    if (IsHandleCreated && !IsDisposed)
                        BeginInvoke((Action)delegate { AddCleanLog(msg); UpdateCleanStatus(); });
                }
                catch { }
            });
            t.IsBackground = true;
            t.Name = "MemoryReleasePage";
            t.Start();
        }

        void RunRestoreServices()
        {
            if (System.Threading.Interlocked.Exchange(ref cleanBusy, 1) == 1) { AddCleanLog("正在执行清理，请稍候…"); return; }
            AddCleanLog("开始恢复无用服务…");
            System.Threading.Thread t = new System.Threading.Thread(delegate()
            {
                string msg;
                try { msg = PcCleaner.StartServices(); }
                catch (Exception ex) { msg = "服务恢复失败：" + ex.Message; }
                System.Threading.Interlocked.Exchange(ref cleanBusy, 0);
                try
                {
                    if (IsHandleCreated && !IsDisposed)
                        BeginInvoke((Action)delegate { AddCleanLog(msg); });
                }
                catch { }
            });
            t.IsBackground = true;
            t.Name = "PcCleanerStartSvc";
            t.Start();
        }

        void SwitchPage(string key)
        {
            string oldKey = currentPage;
            bool animate = IsHandleCreated && oldKey != key && contentHost != null && contentHost.Width > 80;
            int oldIdx = 0, newIdx = 0;
            for (int i = 0; i < Navs.Length; i++)
            {
                if (Navs[i].Key == oldKey) oldIdx = i;
                if (Navs[i].Key == key) newIdx = i;
            }
            currentPage = key;
            foreach (KeyValuePair<string, Panel> kv in pages) kv.Value.Visible = (kv.Key == key);
            foreach (KeyValuePair<string, NavButton> kv in navBtns) kv.Value.SetSelected(kv.Key == key);
            for (int i = 0; i < Navs.Length; i++)
            {
                if (Navs[i].Key == key)
                {
                    pageTitle.Text = Navs[i].Title;
                    pageSubtitle.Text = Navs[i].Subtitle;
                    break;
                }
            }
            if (key == "order") RebuildOrderRows();
            else if (key == "custom") { RefreshSensorList(); UpdateCustomPreviews(); }
            else if (key == "overview") RefreshStatus();
            else if (key == "report" && reportView != null) { reportView.RefreshData(false); reportView.Focus(); } // v2.33: 优先用缓存，后台增量加载
            else if (key == "clean") RefreshCleanList();
            if (animate) StartPageSlide(newIdx >= oldIdx ? 1 : -1);
            Invalidate();
        }

        // ---------------- custom sensor page ----------------
        class SensorListItem
        {
            public HwReading R;
            public override string ToString()
            {
                string u = R.Unit ?? "";
                double av = Math.Abs(R.Value);
                string num = R.Value.ToString(av >= 100 ? "F0" : (av >= 10 ? "F1" : "F2"), CultureInfo.InvariantCulture);
                return R.SensorName + "  ·  " + R.Label + "  =  " + num + u;
            }
        }

        void RefreshSensorList()
        {
            if (lstSensors == null) return;
            Snapshot snap = core.CurrentSnapshot;
            List<HwReading> all = snap != null ? snap.Readings : null;
            if (all == null || all.Count == 0)
            {
                lstSensors.Items.Clear();
                lastSensorListCount = 0;
                lblSensorCount.Text = "未检测到 HWiNFO 传感器（确认 HWiNFO 正在运行并开启共享内存）";
                return;
            }
            string q = (txtSensorSearch != null ? txtSensorSearch.Text : "").Trim();
            string[] tokens = q.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            lstSensors.BeginUpdate();
            lstSensors.Items.Clear();
            int shown = 0;
            for (int i = 0; i < all.Count; i++)
            {
                HwReading r = all[i];
                string combined = (r.SensorName ?? "") + " " + (r.Label ?? "") + " " + (r.Unit ?? "");
                bool ok = true;
                for (int k = 0; k < tokens.Length; k++)
                    if (combined.IndexOf(tokens[k], StringComparison.OrdinalIgnoreCase) < 0) { ok = false; break; }
                if (!ok) continue;
                SensorListItem it = new SensorListItem();
                it.R = r;
                lstSensors.Items.Add(it);
                shown++;
                if (shown >= 1500) break;
            }
            lstSensors.EndUpdate();
            lastSensorListCount = all.Count;
            lblSensorCount.Text = "显示 " + shown + " / 共 " + all.Count + " 项 HWiNFO 传感器";
        }

        void LstSensors_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstSensors.Items.Count) return;
            SensorListItem it = (SensorListItem)lstSensors.Items[e.Index];
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush bg = new SolidBrush(sel ? Theme.G(53) : Theme.G(15)))
                e.Graphics.FillRectangle(bg, e.Bounds);
            string txt = it.ToString();
            using (SolidBrush tb = new SolidBrush(sel ? Theme.Text : Theme.Sub))
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center; sf.FormatFlags = StringFormatFlags.NoWrap; sf.Trimming = StringTrimming.EllipsisCharacter;
                e.Graphics.DrawString(txt, lstSensors.Font, tb, new RectangleF(e.Bounds.X + S(6), e.Bounds.Y, e.Bounds.Width - S(10), e.Bounds.Height), sf);
            }
        }

        static string AsciiName(string s, int maxLen)
        {
            if (string.IsNullOrEmpty(s)) return "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == ' ' || c == '_' || c == '-' || c == '.' || c == '%' || c == '/')
                {
                    sb.Append(c);
                }
                else if (c == '\u00B0') sb.Append("C");
                if (sb.Length >= maxLen) break;
            }
            string outS = sb.ToString().Trim();
            while (outS.IndexOf("  ", StringComparison.Ordinal) >= 0) outS = outS.Replace("  ", " ");
            return outS.Length > 12 ? outS.Substring(0, 12).Trim() : outS;
        }

        void AddSelectedSensor()
        {
            SensorListItem it = lstSensors != null ? lstSensors.SelectedItem as SensorListItem : null;
            if (it == null) return;
            HwReading r = it.R;
            Config c = core.Cfg;
            CustomSensorRow row = new CustomSensorRow();
            row.Id = "r" + Guid.NewGuid().ToString("N").Substring(0, 6);
            string nm = AsciiName(r.Label, 12);
            if (nm.Length == 0) nm = "SENSOR" + (c.CustomRows.Length + 1).ToString(CultureInfo.InvariantCulture);
            row.Name = nm;
            row.Sensor = (r.SensorName ?? "") + "|" + (r.Label ?? "");
            row.Unit = r.Unit ?? "";
            row.Decimals = -1;
            row.Enabled = true;
            List<CustomSensorRow> list = new List<CustomSensorRow>(c.CustomRows);
            list.Add(row);
            c.CustomRows = list.ToArray();
            List<string> order = new List<string>(c.RowOrder);
            string rid = RowCatalog.CustomRowId(row.Id);
            int graphIdx = order.IndexOf("graph");
            if (graphIdx >= 0) order.Insert(graphIdx, rid); else order.Add(rid);
            c.RowOrder = order.ToArray();
            RowCatalog.Normalize(c);
            BuildCustomEditors();
            core.ApplyConfigFromPanel();
            UpdateCustomPreviews();
            if (customScroll != null) customScroll.ScrollControlIntoView(customScroll.Controls.Count > 0 ? customScroll.Controls[customScroll.Controls.Count - 1] : null);
            RefreshStatus();
        }

        void AddBlankCustomRow()
        {
            Config c = core.Cfg;
            CustomSensorRow row = new CustomSensorRow();
            row.Id = "r" + Guid.NewGuid().ToString("N").Substring(0, 6);
            row.Name = "CUSTOM" + (c.CustomRows.Length + 1).ToString(CultureInfo.InvariantCulture);
            row.Sensor = "";
            row.Unit = "";
            row.Decimals = -1;
            row.Enabled = true;
            List<CustomSensorRow> list = new List<CustomSensorRow>(c.CustomRows);
            list.Add(row);
            c.CustomRows = list.ToArray();
            List<string> order = new List<string>(c.RowOrder);
            string rid = RowCatalog.CustomRowId(row.Id);
            int graphIdx = order.IndexOf("graph");
            if (graphIdx >= 0) order.Insert(graphIdx, rid); else order.Add(rid);
            c.RowOrder = order.ToArray();
            RowCatalog.Normalize(c);
            BuildCustomEditors();
            core.ApplyConfigFromPanel();
            UpdateCustomPreviews();
            if (customScroll != null && customScroll.Controls.Count > 0) customScroll.ScrollControlIntoView(customScroll.Controls[customScroll.Controls.Count - 1]);
        }

        TextBox MakeSmallTextBox(Control parent, float x, float y, float w, float h, string val)
        {
            TextBox t = new TextBox();
            t.Font = UiDraw.Font(scale, 11.5f, false);
            t.Text = val ?? "";
            FieldHost host = new FieldHost(scale, t);
            host.Location = new Point(S(x), S(y));
            host.Size = new Size(S(w), S(h));
            parent.Controls.Add(host);
            return t;
        }

        void BuildCustomEditors()
        {
            if (customScroll == null) return;
            bool outer = syncLock;
            syncLock = true;
            try
            {
                customScroll.SuspendLayout();
                customScroll.Controls.Clear();
                customEditors.Clear();
                customScroll.AutoScrollMinSize = new Size(0, 0);
                Config c = core.Cfg;
                RowCatalog.Normalize(c);
                if (c.CustomRows.Length == 0)
                {
                    lblCustomEmpty = new Label();
                    lblCustomEmpty.Text = "还没有自定义行\r\n\r\n在左侧搜索 HWiNFO 传感器并添加，\r\n或点击下方“新建空白自定义行”手动填写。";
                    lblCustomEmpty.Location = new Point(S(8), S(120));
                    lblCustomEmpty.Size = new Size(S(396), S(150));
                    lblCustomEmpty.TextAlign = ContentAlignment.MiddleCenter;
                    lblCustomEmpty.ForeColor = Theme.Dim;
                    lblCustomEmpty.Font = UiDraw.Font(scale, 12f, false);
                    lblCustomEmpty.BackColor = Theme.Card;
                    customScroll.Controls.Add(lblCustomEmpty);
                }
                else
                {
                    for (int i = 0; i < c.CustomRows.Length; i++)
                    {
                        int idx = i;
                        CustomSensorRow row = c.CustomRows[i];
                        Panel blk = new Panel();
                        blk.Location = new Point(S(4), S(4 + i * 112));
                        blk.Size = new Size(S(404), S(106));
                        blk.BackColor = Theme.Card;
                        customScroll.Controls.Add(blk);

                        AddLabel(blk, "自定义行 #" + (i + 1).ToString(CultureInfo.InvariantCulture), 4, 4, 96, 20, Theme.Muted, 10.5f, false);
                        MiniToggle tg = new MiniToggle(scale);
                        tg.Location = new Point(S(104), S(2));
                        tg.Size = new Size(S(42), S(22));
                        tg.Checked = row.Enabled;
                        blk.Controls.Add(tg);
                        AddLabel(blk, "启用", 150, 5, 40, 18, Theme.Sub, 10.5f, false);
                        AddButton(blk, "↑", 292, 0, 32, 24, delegate { MoveCustomRow(idx, -1); }, false).SetSmall(true);
                        AddButton(blk, "↓", 326, 0, 32, 24, delegate { MoveCustomRow(idx, 1); }, false).SetSmall(true);
                        AddButton(blk, "✕", 360, 0, 40, 24, delegate { DeleteCustomRow(idx); }, false).SetSmall(true);

                        AddLabel(blk, "显示名称", 4, 27, 84, 16, Theme.Dim, 10f, false);
                        AddLabel(blk, "传感器", 112, 27, 134, 16, Theme.Dim, 10f, false);
                        AddLabel(blk, "单位", 300, 27, 40, 16, Theme.Dim, 10f, false);
                        AddLabel(blk, "小数", 346, 27, 40, 16, Theme.Dim, 10f, false);

                        TextBox tn = MakeSmallTextBox(blk, 4, 43, 102, 28, row.Name);
                        TextBox ts = MakeSmallTextBox(blk, 112, 43, 138, 28, row.Sensor);
                        ModernButton bpick = AddButton(blk, "选", 252, 43, 42, 28, delegate { OpenCustomRowSensorPicker(idx); }, false);
                        bpick.SetSmall(true);
                        TextBox tu = MakeSmallTextBox(blk, 300, 43, 42, 28, row.Unit);
                        TextBox td = MakeSmallTextBox(blk, 346, 43, 54, 28, row.Decimals < 0 ? "" : row.Decimals.ToString(CultureInfo.InvariantCulture));
                        Label lp = AddLabel(blk, "", 4, 78, 396, 20, Theme.Cyan, 10.8f, false);

                        tn.TextChanged += delegate
                        {
                            if (syncLock) return;
                            row.Name = tn.Text.Trim();
                            core.ApplyConfigFromPanel();
                        };
                        ts.TextChanged += delegate
                        {
                            if (syncLock) return;
                            row.Sensor = ts.Text.Trim();
                            core.ApplyConfigFromPanel();
                            UpdateOneCustomPreview(idx);
                        };
                        tu.TextChanged += delegate
                        {
                            if (syncLock) return;
                            row.Unit = tu.Text.Trim();
                            core.ApplyConfigFromPanel();
                            UpdateOneCustomPreview(idx);
                        };
                        td.TextChanged += delegate
                        {
                            if (syncLock) return;
                            string t = td.Text.Trim();
                            int d = -1;
                            if (t.Length > 0) { if (!int.TryParse(t, out d)) d = -1; }
                            if (d < -1) d = -1;
                            if (d > 4) d = 4;
                            row.Decimals = d;
                            core.ApplyConfigFromPanel();
                            UpdateOneCustomPreview(idx);
                        };
                        tg.CheckedChanged += delegate
                        {
                            if (syncLock) return;
                            row.Enabled = tg.Checked;
                            OnCfgChanged(null, EventArgs.Empty);
                        };
                        CustomRowEditor ed = new CustomRowEditor();
                        ed.Index = idx; ed.TxtName = tn; ed.TxtSensor = ts; ed.TxtUnit = tu; ed.TxtDecimals = td; ed.Toggle = tg; ed.LblPreview = lp;
                        customEditors.Add(ed);
                    }
                    customScroll.AutoScrollMinSize = new Size(S(410), S(8 + c.CustomRows.Length * 112));
                }
                customScroll.ResumeLayout();
                UpdateCustomPreviews();
            }
            finally { syncLock = outer; }
        }

        void UpdateOneCustomPreview(int idx)
        {
            if (idx < 0 || idx >= customEditors.Count) return;
            CustomRowEditor ed = customEditors[idx];
            if (ed.Index < 0 || ed.Index >= core.Cfg.CustomRows.Length) return;
            Snapshot snap = core.CurrentSnapshot;
            ed.LblPreview.Text = "当前值: " + OsdComposer.FormatCustomValue(core.Cfg.CustomRows[ed.Index], snap);
        }

        void UpdateCustomPreviews()
        {
            for (int i = 0; i < customEditors.Count; i++) UpdateOneCustomPreview(i);
        }

        void MoveCustomRow(int idx, int dir)
        {
            Config c = core.Cfg;
            int j = idx + dir;
            if (j < 0 || j >= c.CustomRows.Length) return;
            CustomSensorRow tmp = c.CustomRows[idx];
            c.CustomRows[idx] = c.CustomRows[j];
            c.CustomRows[j] = tmp;
            string ida = RowCatalog.CustomRowId(c.CustomRows[idx].Id);
            string idb = RowCatalog.CustomRowId(c.CustomRows[j].Id);
            string[] ord = c.RowOrder;
            int pa = Array.IndexOf(ord, ida), pb = Array.IndexOf(ord, idb);
            if (pa >= 0 && pb >= 0) { string t = ord[pa]; ord[pa] = ord[pb]; ord[pb] = t; }
            RowCatalog.Normalize(c);
            BuildCustomEditors();
            core.ApplyConfigFromPanel();
        }

        void DeleteCustomRow(int idx)
        {
            Config c = core.Cfg;
            if (idx < 0 || idx >= c.CustomRows.Length) return;
            string id = RowCatalog.CustomRowId(c.CustomRows[idx].Id);
            List<CustomSensorRow> list = new List<CustomSensorRow>(c.CustomRows);
            list.RemoveAt(idx);
            c.CustomRows = list.ToArray();
            List<string> ord = new List<string>(c.RowOrder);
            ord.Remove(id);
            c.RowOrder = ord.ToArray();
            RowCatalog.Normalize(c);
            BuildCustomEditors();
            core.ApplyConfigFromPanel();
        }

        // ---------------- order page ----------------
        List<string> GetVisibleRowIds()
        {
            Config c = core.Cfg;
            RowCatalog.Normalize(c);
            List<string> vis = new List<string>();
            for (int i = 0; i < c.RowOrder.Length; i++)
            {
                string id = c.RowOrder[i];
                if (RowCatalog.IsBlankId(id))
                {
                    vis.Add(id);
                }
                else if (id == "fps1")
                {
                    // merged into the FPS row
                }
                else if (RowCatalog.IsCustomId(id))
                {
                    int ci = RowCatalog.CustomIndex(c, id);
                    if (ci >= 0 && c.CustomRows[ci] != null && c.CustomRows[ci].Enabled) vis.Add(id);
                }
                else if (RowCatalog.IsEnabled(c, id))
                {
                    if (id == "extras" && (c.ExtraSensors == null || c.ExtraSensors.Length == 0)) continue;
                    vis.Add(id);
                }
            }
            return vis;
        }

        void RebuildOrderRows()
        {
            if (orderScroll == null) return;
            bool outer = syncLock;
            syncLock = true;
            Point savedScroll = Point.Empty;
            try
            {
                orderScroll.SuspendLayout();
                savedScroll = orderScroll.AutoScrollPosition;
                orderScroll.Controls.Clear();
                orderEditors.Clear();
                orderScroll.AutoScrollMinSize = new Size(0, 0);
                List<string> ids = GetVisibleRowIds();
                if (ids.Count == 0)
                {
                    Label empty = new Label();
                    empty.Text = "当前没有启用任何 OSD 行。请先到左侧分类页勾选要显示的项目。";
                    empty.Location = new Point(S(10), S(20));
                    empty.Size = new Size(S(800), S(30));
                    empty.ForeColor = Theme.Dim;
                    empty.Font = UiDraw.Font(scale, 12f, false);
                    empty.BackColor = Theme.Card;
                    orderScroll.Controls.Add(empty);
                }
                int rowH = 38;
                for (int i = 0; i < ids.Count; i++)
                {
                    int idx = i;
                    string id = ids[i];
                    Panel blk = new Panel();
                    blk.Location = new Point(S(2), S(2 + i * (rowH + 3)));
                    blk.Size = new Size(S(808), S(rowH));
                    blk.BackColor = Theme.Card;
                    orderScroll.Controls.Add(blk);
                    bool custom = RowCatalog.IsCustomId(id);
                    bool blank = RowCatalog.IsBlankId(id);
                    string title;
                    string fieldVal;
                    string hint;
                    if (blank)
                    {
                        title = "空行";
                        fieldVal = "";
                        hint = "占一行 · 不显示文字";
                    }
                    else if (custom)
                    {
                        int ci = RowCatalog.CustomIndex(core.Cfg, id);
                        CustomSensorRow cr = ci >= 0 ? core.Cfg.CustomRows[ci] : null;
                        title = "自定义行";
                        fieldVal = cr != null ? cr.Name : "";
                        hint = cr != null ? cr.Sensor : "";
                    }
                    else if (id == "cores")
                    {
                        title = "每核心行（前缀名称）";
                        string ca;
                        fieldVal = (core.Cfg.RowAliases != null && core.Cfg.RowAliases.TryGetValue("cores", out ca) && !string.IsNullOrEmpty(ca)) ? ca : "CPU";
                        hint = "默认 CPU1-16";
                    }
                    else
                    {
                        title = RowCatalog.DefaultTitle(id);
                        fieldVal = RowCatalog.LabelOf(core.Cfg, id);
                        hint = "默认 " + RowCatalog.DefaultLabel(id);
                    }
                    Label lt = AddLabel(blk, "≡  " + title, 4, 9, 360, 20, Theme.Sub, 11.8f, false);
                    Label lh = AddLabel(blk, hint, 382, 10, 120, 18, Theme.Dim, 9.8f, false);
                    blk.Cursor = Cursors.SizeNS;
                    lt.Cursor = Cursors.SizeNS;
                    string dragId = id;
                    blk.MouseDown += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) BeginOrderDrag(dragId); };
                    lt.MouseDown += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) BeginOrderDrag(dragId); };
                    if (blank)
                    {
                        AddButton(blk, "删除", 600, 6, 104, 26, delegate { RemoveBlankRow(id); }, false).SetSmall(true);
                    }
                    else
                    {
                        TextBox tb = MakeSmallTextBox(blk, 500, 5, 214, 28, fieldVal);
                        if (custom)
                        {
                            int ci = RowCatalog.CustomIndex(core.Cfg, id);
                            tb.TextChanged += delegate
                            {
                                if (syncLock) return;
                                int cur = RowCatalog.CustomIndex(core.Cfg, id);
                                if (cur < 0) return;
                                core.Cfg.CustomRows[cur].Name = tb.Text.Trim();
                                core.ApplyConfigFromPanel();
                                BuildCustomEditors();
                            };
                        }
                        else
                        {
                            tb.TextChanged += delegate
                            {
                                if (syncLock) return;
                                string val = tb.Text.Trim();
                                if (id == "cores")
                                {
                                    if (string.IsNullOrEmpty(val) || val == "CPU") core.Cfg.RowAliases.Remove("cores");
                                    else core.Cfg.RowAliases["cores"] = val;
                                }
                                else if (string.IsNullOrEmpty(val))
                                {
                                    core.Cfg.RowAliases.Remove(id);
                                }
                                else core.Cfg.RowAliases[id] = val;
                                core.ApplyConfigFromPanel();
                            };
                        }
                        OrderRowEditor ed = new OrderRowEditor();
                        ed.Id = id; ed.TxtName = tb;
                        orderEditors.Add(ed);
                    }
                    AddButton(blk, "↑", 724, 6, 34, 26, delegate { MoveOrderRow(id, -1); }, false).SetSmall(true);
                    AddButton(blk, "↓", 762, 6, 34, 26, delegate { MoveOrderRow(id, 1); }, false).SetSmall(true);
                }
                orderScroll.AutoScrollMinSize = new Size(S(820), S(4 + ids.Count * (rowH + 3)));
            }
            finally
            {
                try { orderScroll.AutoScrollPosition = new Point(-savedScroll.X, -savedScroll.Y); } catch { }
                if (dragOrderId != null) { try { orderScroll.Capture = true; orderScroll.Cursor = Cursors.SizeNS; } catch { } }
                orderScroll.ResumeLayout();
                syncLock = outer;
            }
        }

        void RemoveBlankRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            List<string> order = new List<string>(core.Cfg.RowOrder);
            order.RemoveAll(delegate(string x) { return x == id; });
            core.Cfg.RowOrder = order.ToArray();
            RowCatalog.Normalize(core.Cfg);
            RebuildOrderRows();
            core.ApplyConfigFromPanel();
        }

        void MoveOrderRow(string id, int dir)
        {
            List<string> vis = GetVisibleRowIds();
            int pos = vis.IndexOf(id);
            int np = pos + dir;
            if (pos < 0 || np < 0 || np >= vis.Count) return;
            string other = vis[np];
            string[] ord = core.Cfg.RowOrder;
            int a = Array.IndexOf(ord, id), b = Array.IndexOf(ord, other);
            if (a < 0 || b < 0) return;
            string tmp = ord[a]; ord[a] = ord[b]; ord[b] = tmp;
            RowCatalog.Normalize(core.Cfg);
            RebuildOrderRows();
            core.ApplyConfigFromPanel();
        }

        void BeginOrderDrag(string id)
        {
            if (orderScroll == null || string.IsNullOrEmpty(id)) return;
            dragOrderId = id;
            dragOrderActive = false;
            dragOrderStartY = Cursor.Position.Y;
            orderScroll.Capture = true;
            orderScroll.Cursor = Cursors.SizeNS;
        }

        void OrderScroll_MouseMove(object sender, MouseEventArgs e)
        {
            if (dragOrderId == null || orderScroll == null) return;
            int savedY = Cursor.Position.Y;
            if (!dragOrderActive)
            {
                if (Math.Abs(savedY - dragOrderStartY) < 5) return;
                dragOrderActive = true;
            }
            Point cp = orderScroll.PointToClient(Cursor.Position);
            int contentY = cp.Y - orderScroll.AutoScrollPosition.Y;
            List<string> vis = GetVisibleRowIds();
            int cur = vis.IndexOf(dragOrderId);
            if (cur < 0) return;
            int step = 38 + 3;
            int target = (contentY - 2) / step;
            if (target < 0) target = 0;
            if (target > vis.Count - 1) target = vis.Count - 1;
            if (target == cur) return;
            MoveVisibleRowTo(dragOrderId, target);
        }

        void OrderScroll_MouseUp(object sender, MouseEventArgs e)
        {
            if (dragOrderId == null) return;
            bool wasActive = dragOrderActive;
            dragOrderId = null; dragOrderActive = false;
            if (orderScroll != null)
            {
                orderScroll.Capture = false;
                orderScroll.Cursor = Cursors.Default;
            }
            if (wasActive) { core.ApplyConfigFromPanel(); RefreshStatus(); }
        }

        void MoveVisibleRowTo(string id, int target)
        {
            List<string> oldVis = GetVisibleRowIds();
            int cur = oldVis.IndexOf(id);
            if (cur < 0) return;
            if (target < 0) target = 0;
            if (target > oldVis.Count - 1) target = oldVis.Count - 1;
            if (target == cur) return;
            List<string> newVis = new List<string>(oldVis);
            newVis.RemoveAt(cur);
            newVis.Insert(target, id);
            List<string> order = new List<string>(core.Cfg.RowOrder);
            List<int> slots = new List<int>();
            for (int i = 0; i < order.Count; i++) if (oldVis.Contains(order[i])) slots.Add(i);
            for (int k = 0; k < slots.Count && k < newVis.Count; k++) order[slots[k]] = newVis[k];
            core.Cfg.RowOrder = order.ToArray();
            RowCatalog.Normalize(core.Cfg);
            RebuildOrderRows();
            if (dragOrderId != null) { try { orderScroll.Capture = true; orderScroll.Cursor = Cursors.SizeNS; } catch { } }
            core.ApplyConfigFromPanel();
        }

        // ---------------- sync & apply ----------------
        void SyncConfigFromUi()
        {
            if (syncLock) return;
            syncLock = true;
            try
            {
                Config c = core.Cfg;
                RowCatalog.Normalize(c);
                foreach (KeyValuePair<string, OptionItem> kv in optMap) RowCatalog.SetEnabled(c, kv.Key, kv.Value.Checked);
                if (optOsd != null) c.OsdEnabled = optOsd.Checked;
                if (optDesktopOsd != null) c.DesktopOsd = optDesktopOsd.Checked;
                if (optPreciseHw != null) c.PreciseReadings = optPreciseHw.Checked;
                if (optAutoHw != null) c.AutoStartHWiNFO = optAutoHw.Checked;
                                if (optCoreClock != null) c.ShowCoreClock = optCoreClock.Checked;
                if (optCoreLoad != null) c.ShowCoreLoad = optCoreLoad.Checked;
                if (optCoreTemp != null) c.ShowCoreTemp = optCoreTemp.Checked;
                if (optGpuHot != null) c.ShowGpuHot = optGpuHot.Checked;
                if (optGpuVram != null) c.ShowGpuVram = optGpuVram.Checked;
                if (optGpuFan != null) c.ShowGpuFan = optGpuFan.Checked;
                if (optGpuExtra != null) c.ShowGpuExtra = optGpuExtra.Checked;
                if (optCompactHw != null) c.CompactHwRows = optCompactHw.Checked;
                if (numOpacity != null) c.OsdOpacityPct = Math.Max(10, Math.Min(100, (int)numOpacity.Value));
                if (txtCompactCpu != null) c.CompactCpuLabel = (txtCompactCpu.Text ?? "").Trim();
                if (txtCompactGpu != null) c.CompactGpuLabel = (txtCompactGpu.Text ?? "").Trim();
                if (txtOrderCpuName != null) c.CompactCpuLabel = (txtOrderCpuName.Text ?? "").Trim();
                if (txtOrderGpuName != null) c.CompactGpuLabel = (txtOrderGpuName.Text ?? "").Trim();
                if (cboAnchor != null)
                {
                    int idx = cboAnchor.SelectedIndex; if (idx < 0) idx = 0;
                    c.Anchor = AnchorKeys[idx];
                }
                if (numScale != null) c.OsdScalePct = (int)numScale.Value;
                if (numPosX != null) c.PosX = (int)numPosX.Value;
                if (numPosY != null) c.PosY = (int)numPosY.Value;
                if (hkOsd != null && !string.IsNullOrEmpty(hkOsd.GetHotkey())) c.HotkeyOsd = hkOsd.GetHotkey();
                if (hkShotOsd != null && !string.IsNullOrEmpty(hkShotOsd.GetHotkey())) c.HotkeyShotOsd = hkShotOsd.GetHotkey();
                if (hkShotClean != null && !string.IsNullOrEmpty(hkShotClean.GetHotkey())) c.HotkeyShotClean = hkShotClean.GetHotkey();
                if (hkStats != null && !string.IsNullOrEmpty(hkStats.GetHotkey())) c.HotkeyStats = hkStats.GetHotkey();
                if (hkMove != null && !string.IsNullOrEmpty(hkMove.GetHotkey())) c.HotkeyMove = hkMove.GetHotkey();
                if (txtShotDir != null)
                {
                    string raw = (txtShotDir.Text ?? "").Trim().Trim('"');
                    if (raw.Length == 0) raw = "screenshots";
                    string cur = core.ResolveShotSettings().Dir;
                    if (!string.Equals(NormShotDir(core.Resolve(raw)), NormShotDir(cur), StringComparison.Ordinal))
                    {
                        c.ScreenshotDir = raw;
                        c.ScreenshotUseAfterburner = false;
                    }
                }
                RowCatalog.Normalize(c);
                UpdatePosEnabled();
                UpdateShotInfo();
                UpdateDragButton();
            }
            finally { syncLock = false; }
        }

        static Color ParseHexColor(string hex, Color fallback)
        {
            try
            {
                if (string.IsNullOrEmpty(hex)) return fallback;
                string h = hex.Trim().TrimStart('#');
                if (h.Length == 8) h = h.Substring(2);
                if (h.Length != 6) return fallback;
                int v = int.Parse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                return Color.FromArgb((v >> 16) & 255, (v >> 8) & 255, v & 255);
            }
            catch { return fallback; }
        }

        void UpdateOsdAppearanceUi()
        {
            if (lblOsdColorSwatch == null) return;
            string hex = core.Cfg.OsdValueColor ?? "";
            string valid = null;
            try
            {
                string h = hex.Trim().TrimStart('#');
                if (h.Length == 6)
                {
                    int v = int.Parse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    valid = h.ToUpperInvariant();
                }
            }
            catch { valid = null; }
            if (valid != null)
            {
                lblOsdColorSwatch.BackColor = ParseHexColor(valid, Theme.Cyan);
                lblOsdColorSwatch.ForeColor = Color.White;
                lblOsdColorSwatch.Text = "";
            }
            else
            {
                lblOsdColorSwatch.BackColor = Theme.Cyan;
                lblOsdColorSwatch.ForeColor = Theme.G(14);
                lblOsdColorSwatch.Text = "彩";
            }
            if (btnOsdColorReset != null) btnOsdColorReset.Text = valid != null ? "分组配色" : "分组配色";
        }

        static string BreakTitle(string id)
        {
            switch (id)
            {
                case "cpu_temp": return "CPU 温度";
                case "cpu_load": return "CPU 占用";
                case "cpu_freq": return "CPU 频率";
                case "cpu_power": return "CPU 功耗";
                case "cpu_fan": return "CPU 风扇";
                case "cpu_volt": return "CPU 电压";
                case "gpu_temp": return "GPU 温度";
                case "gpu_hot": return "GPU 热点";
                case "gpu_load": return "GPU 占用";
                case "gpu_freq": return "GPU 频率";
                case "gpu_power": return "GPU 功耗";
                case "gpu_fan": return "GPU 风扇";
                case "gpu_vram_pct": return "显存占用%";
                case "gpu_vram": return "显存容量";
                case "gpu_mem_temp": return "显存温度";
                case "gpu_mem_freq": return "显存频率";
                case "gpu_fan_pct": return "风扇%";
            }
            return id;
        }

        void UpdateBreakSummary()
        {
            if (lblBreakSummary == null) return;
            string[] br = core.Cfg.CompactBreakBefore ?? new string[0];
            if (br.Length == 0)
            {
                lblBreakSummary.Text = "CPU 1 行 · GPU 1 行\r\n点左侧按钮可自定义换行位置";
                return;
            }
            List<string> names = new List<string>();
            for (int i = 0; i < br.Length; i++) if (!string.IsNullOrEmpty(br[i])) names.Add(BreakTitle(br[i]));
            if (names.Count == 0) { lblBreakSummary.Text = "CPU 1 行 · GPU 1 行"; return; }
            lblBreakSummary.Text = "新行从以下项目开始：" + string.Join("、", names.ToArray()) + "\r\n修改后立即写入 OSD 与预览窗";
        }

        void ApplyCompactNameFromUi(bool isCpu, TextBox src)
        {
            if (syncLock || src == null) return;
            string v = (src.Text ?? "").Trim();
            if (v.Length > 12) v = v.Substring(0, 12);
            if (isCpu) core.Cfg.CompactCpuLabel = v; else core.Cfg.CompactGpuLabel = v;
            bool outer = syncLock;
            syncLock = true;
            try
            {
                if (isCpu)
                {
                    if (txtCompactCpu != null && txtCompactCpu != src) txtCompactCpu.Text = v;
                    if (txtOrderCpuName != null && txtOrderCpuName != src) txtOrderCpuName.Text = v;
                }
                else
                {
                    if (txtCompactGpu != null && txtCompactGpu != src) txtCompactGpu.Text = v;
                    if (txtOrderGpuName != null && txtOrderGpuName != src) txtOrderGpuName.Text = v;
                }
            }
            finally { syncLock = outer; }
            core.ApplyConfigFromPanel();
        }

        void OpenBreakDialog()
        {
            using (OsdBreakDialog dlg = new OsdBreakDialog(scale, core.Cfg.CompactBreakBefore))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    core.Cfg.CompactBreakBefore = dlg.ResultBreaks ?? new string[0];
                    core.ApplyConfigFromPanel();
                    SyncFromConfig();
                    RefreshStatus();
                }
            }
        }

        void PickOsdColor()
        {
            using (ColorDialog dlg = new ColorDialog())
            {
                dlg.FullOpen = true;
                dlg.Color = ParseHexColor(core.Cfg.OsdValueColor, Theme.G(237));
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    core.Cfg.OsdValueColor = dlg.Color.R.ToString("X2") + dlg.Color.G.ToString("X2") + dlg.Color.B.ToString("X2");
                    core.ApplyConfigFromPanel();
                    SyncFromConfig();
                    RefreshStatus();
                }
            }
        }

        void UpdatePosEnabled()
        {
            if (cboAnchor == null) return;
            bool custom = cboAnchor.SelectedIndex == 4;
            numPosX.Enabled = custom;
            numPosY.Enabled = custom;
            if (lblDragHint != null) lblDragHint.ForeColor = custom ? Theme.G(159) : Theme.Dim;
        }

        void UpdateShotInfo()
        {
            if (lblShotDetails == null) return;
            ShotSettings ss = core.ResolveShotSettings();
            lblShotDetails.Text = "输出为 " + ss.FormatLabel + " · 质量 " + ss.Quality + " · " + ss.Dir + "\r\n命名格式 <游戏>_yyyy_MM_dd_HH_mm_ss_fff." + ss.Ext;
            if (txtShotDir != null && !txtShotDir.Focused) txtShotDir.Text = ss.Dir;
        }

        void UpdateDragButton()
        {
            if (btnDrag != null) btnDrag.Text = string.IsNullOrEmpty(core.Cfg.HotkeyMove) ? "屏幕拖动定位" : ("屏幕拖动定位 (" + core.Cfg.HotkeyMove + ")");
        }

        static string RateStr(double kbps)
        {
            if (double.IsNaN(kbps) || kbps < 0) return "--";
            if (kbps >= 1048576) return (kbps / 1048576.0).ToString("F2", CultureInfo.InvariantCulture) + " GB/s";
            if (kbps >= 1024) return (kbps / 1024.0).ToString("F1", CultureInfo.InvariantCulture) + " MB/s";
            return kbps.ToString("F0", CultureInfo.InvariantCulture) + " KB/s";
        }

        public void SyncFromConfig()
        {
            if (IsDisposed) return;
            bool outer = syncLock;
            syncLock = true;
            try
            {
                Config c = core.Cfg;
                RowCatalog.Normalize(c);
                foreach (KeyValuePair<string, OptionItem> kv in optMap) kv.Value.SetChecked(RowCatalog.IsEnabled(c, kv.Key));
                optOsd.SetChecked(c.OsdEnabled);
                if (optDesktopOsd != null) optDesktopOsd.SetChecked(c.DesktopOsd);
                if (optPreciseHw != null) optPreciseHw.SetChecked(c.PreciseReadings);
                if (optAutoHw != null) optAutoHw.SetChecked(c.AutoStartHWiNFO);
                                optCoreClock.SetChecked(c.ShowCoreClock);
                optCoreLoad.SetChecked(c.ShowCoreLoad);
                optCoreTemp.SetChecked(c.ShowCoreTemp);
                optGpuHot.SetChecked(c.ShowGpuHot);
                optGpuVram.SetChecked(c.ShowGpuVram);
                optGpuFan.SetChecked(c.ShowGpuFan);
                optGpuExtra.SetChecked(c.ShowGpuExtra);
                if (optCompactHw != null) optCompactHw.SetChecked(c.CompactHwRows);
                if (numOpacity != null) numOpacity.SetValueSilent(Math.Max(10, Math.Min(100, c.OsdOpacityPct)));
                if (txtCompactCpu != null) txtCompactCpu.Text = c.CompactCpuLabel ?? "";
                if (txtCompactGpu != null) txtCompactGpu.Text = c.CompactGpuLabel ?? "";
                if (txtOrderCpuName != null) txtOrderCpuName.Text = c.CompactCpuLabel ?? "";
                if (txtOrderGpuName != null) txtOrderGpuName.Text = c.CompactGpuLabel ?? "";
                UpdateOsdAppearanceUi();
                UpdateBreakSummary();
                string a = (c.Anchor ?? "TR").ToUpperInvariant();
                cboAnchor.SelectedIndex = Math.Max(0, Array.IndexOf(AnchorKeys, a));
                numPosX.SetValueSilent(Math.Max(0, Math.Min(7680, c.PosX)));
                numPosY.SetValueSilent(Math.Max(0, Math.Min(4320, c.PosY)));
                numScale.SetValueSilent(Math.Max(50, Math.Min(600, c.OsdScalePct)));
                hkOsd.SetHotkey(c.HotkeyOsd);
                if (hkShotOsd != null) hkShotOsd.SetHotkey(c.HotkeyShotOsd);
                if (hkShotClean != null) hkShotClean.SetHotkey(c.HotkeyShotClean);
                if (hkStats != null) hkStats.SetHotkey(c.HotkeyStats);
                if (hkMove != null) hkMove.SetHotkey(c.HotkeyMove);
                if (txtShotDir != null) txtShotDir.Text = core.ResolveShotSettings().Dir;
                UpdatePosEnabled();
                UpdateShotInfo();
                UpdateDragButton();
                RefreshAllBindingPresentation();
                BuildCustomEditors();
                if (currentPage == "order") RebuildOrderRows();
                RefreshStatus();
            }
            finally { syncLock = outer; }
        }

        void OpenOsdPreview()
        {
            if (osdPreview != null && !osdPreview.IsDisposed)
            {
                osdPreview.RefreshPreview();
                if (!osdPreview.Visible) osdPreview.Show();
                osdPreview.BringToFront();
                return;
            }
            osdPreview = new OsdPreviewForm(core);
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            int px = this.Right + S(14);
            if (px + osdPreview.Width > wa.Right) px = this.Left - osdPreview.Width - S(14);
            if (px < wa.Left) px = wa.Left;
            int py = this.Top;
            if (py + osdPreview.Height > wa.Bottom) py = Math.Max(wa.Top, wa.Bottom - osdPreview.Height);
            if (py < wa.Top) py = wa.Top;
            osdPreview.Location = new Point(px, py);
            osdPreview.Show();
            osdPreview.BringToFront();
        }

        void UpdatePreviewUi()
        {
            bool needMonitor = monitorPreview != null && monitorPreview.Visible;
            bool needFloat = osdPreview != null && !osdPreview.IsDisposed && osdPreview.Visible;
            if (!needMonitor && !needFloat) return; // v2.32: 页面不可见时不再重复合成 OSD 预览
            Config c = core.Cfg;
            RowCatalog.Normalize(c);
            if (needFloat) osdPreview.RefreshPreview();
            Snapshot snap = core.CurrentSnapshot;
            LiveView lv = core.Live;
            if (lv == null || lv.Frames == 0)
            {
                lv = new LiveView();
                lv.Frames = 1000;
                lv.InstantFps = 132; lv.AvgFps = 128; lv.Low1Fps = 86; lv.Low01Fps = 71;
                lv.AvgFtMs = 7.4; lv.ProcMemMb = 4096; lv.SessionSeconds = 3600;
            }
            List<string> plain = new List<string>();
            try { OsdComposer.ComposeRowsNew(c, snap, lv, new RollingWindow(), plain); }
            catch { plain.Clear(); }
            if (plain.Count == 0) plain.Add("PERFHUD ready");
            if (lblPreview != null && needMonitor)
            {
                int n = Math.Min(2, plain.Count);
                string pv = "";
                for (int i = 0; i < n; i++) pv += (i > 0 ? "\r\n" : "") + plain[i];
                if (plain.Count > n) pv += "    … 共 " + plain.Count + " 行";
                if (lblPreview.Text != pv) lblPreview.Text = pv;
            }
            int vw = core.TargetResX > 0 ? core.TargetResX : Screen.PrimaryScreen.Bounds.Width;
            int vh = core.TargetResY > 0 ? core.TargetResY : Screen.PrimaryScreen.Bounds.Height;
            if (monitorPreview != null && needMonitor) monitorPreview.SetState(c, plain.ToArray(), vw, vh);
            string an = (c.Anchor ?? "TR").ToUpperInvariant();
            string anchorName = an == "TL" ? "左上" : (an == "BL" ? "左下" : (an == "BR" ? "右下" : (an == "CUSTOM" ? "自定义" : "右上")));
            string pos = an == "CUSTOM"
                ? "左上角 (" + c.PosX + ", " + c.PosY + ")"
                : "锚点 " + anchorName + "（拖预览框会自动切到自定义）";
            if (lblPosPreview != null)
                lblPosPreview.Text = "模拟屏幕 " + vw + "×" + vh + " · 字号 " + c.OsdScalePct + "% · 共 " + plain.Count + " 行\r\n" + pos + " · 位置示意；实际外观请点左侧「OSD 预览窗」";
        }

        void OnCfgChanged(object sender, EventArgs e)
        {
            if (syncLock) return;
            SyncConfigFromUi();
            core.ApplyConfigFromPanel();
            RefreshStatus();
        }

        void RefreshStatus()
        {
            if (IsDisposed) return;
            if (timer != null)
            {
                int wantMs = Math.Max(250, Math.Min(1000, core.Cfg.LiveRefreshMs));
                if (timer.Interval != wantMs) timer.Interval = wantMs;
            }
            AppEntryInfo t = core.Target;
            LiveView lv = core.Live;
            string rtss = core.RtssStatus ?? "";
            string src = core.SourceStatus;
            bool live = t != null && lv != null && lv.Frames > 0;
            if (headerPill != null)
            {
                if (live) headerPill.Set("● LIVE  " + lv.InstantFps.ToString("F0", CultureInfo.InvariantCulture) + " FPS", Theme.Green);
                else headerPill.Set("● 待机 · 等待游戏画面", Theme.Muted);
            }
            if (lblRtss != null)
            {
                lblRtss.Text = "●  RTSS    " + rtss;
                lblRtss.ForeColor = rtss.StartsWith("已连接") ? Theme.Green : Theme.Amber;
                lblSource.Text = "◆  数据源  " + (string.IsNullOrEmpty(src) ? "读取中…" : src);
                lblSource.ForeColor = Theme.Sub;
                lblGame.Text = "▶  当前游戏  " + (t != null ? (core.GameName + "   " + core.TargetResX + "×" + core.TargetResY) : "未检测到（显示桌面或非游戏）");
                lblGame.ForeColor = t != null ? Theme.Text : Theme.Muted;
                lblHkStatus.Text = "⌨  热键    " + core.HotkeyStatus;
                if (live)
                {
                    lblLiveBig.Text = lv.InstantFps.ToString("F0", CultureInfo.InvariantCulture) + " FPS";
                    lblLiveBig.ForeColor = Theme.Green;
                    lblLiveSub.Text = "AVG " + lv.AvgFps.ToString("F1", CultureInfo.InvariantCulture) + "   1%L " + lv.Low1Fps.ToString("F1", CultureInfo.InvariantCulture)
                        + "\r\n0.1%L " + lv.Low01Fps.ToString("F1", CultureInfo.InvariantCulture) + "   FT " + lv.AvgFtMs.ToString("F2", CultureInfo.InvariantCulture) + " ms";
                }
                else
                {
                    lblLiveBig.Text = "-- FPS";
                    lblLiveBig.ForeColor = Theme.Dim;
                    lblLiveSub.Text = "进入游戏画面后\r\n显示 AVG / Low 帧 / 帧时间";
                }
                UpdatePreviewUi();
                // live tiles
                Snapshot sn = core.CurrentSnapshot;
                if (tileRamUsed != null && sn != null)
                {
                    tileRamUsed.SetValue(sn.RamTotalMb > 0 ? (sn.RamUsedMb / 1024.0).ToString("F1", CultureInfo.InvariantCulture) + "/" + (sn.RamTotalMb / 1024.0).ToString("F1", CultureInfo.InvariantCulture) + " GB" : "--");
                    tileRamPct.SetValue(!double.IsNaN(sn.RamPct) ? sn.RamPct.ToString("F0", CultureInfo.InvariantCulture) + " %" : "--");
                    tileRamTemp.SetValue(!double.IsNaN(sn.RamTemp) && sn.RamTemp > 0 ? sn.RamTemp.ToString("F1", CultureInfo.InvariantCulture) + " °C" : "-- °C");
                    tileRamProc.SetValue(lv != null && !double.IsNaN(lv.ProcMemMb) && lv.ProcMemMb > 0 ? (lv.ProcMemMb / 1024.0).ToString("F1", CultureInfo.InvariantCulture) + " GB" : "-- GB");
                    UpdateDeviceLiveTiles(sn);
                }
            }
            if ((currentPage == "disk" || currentPage == "gpu") && core.CurrentSnapshot != null) UpdateDeviceLiveTiles(core.CurrentSnapshot);
            if (lblShotDetails != null && currentPage == "shot") UpdateShotInfo();
            if (lblLastShot != null)
            {
                string shotLine = "";
                if (!string.IsNullOrEmpty(core.LastShot)) shotLine += "最近截图: " + core.LastShot;
                if (!string.IsNullOrEmpty(core.LastReport)) shotLine += (shotLine.Length > 0 ? "\r\n" : "") + "最近报告: " + core.LastReport;
                if (shotLine.Length == 0) shotLine = "暂无截图 / 报告记录";
                lblLastShot.Text = shotLine;
            }
            if (currentPage == "report" && reportView != null) reportView.TickFromPanel();
            if (currentPage == "custom")
            {
                Snapshot cs = core.CurrentSnapshot;
                int rc = cs != null ? cs.ReadingCount : 0;
                if (rc != lastSensorListCount) RefreshSensorList();
                UpdateCustomPreviews();
            }
        }

        void UpdateDeviceLiveTiles(Snapshot sn)
        {
            if (sn == null) return;
            if (diskTempTiles != null && diskTempTiles.Length > 0)
            {
                int n = sn.Disks != null ? sn.Disks.Count : 0;
                for (int i = 0; i < diskTempTiles.Length; i++)
                {
                    StatTile tile = diskTempTiles[i];
                    if (tile == null) continue;
                    if (n == 0)
                    {
                        if (i == 0)
                        {
                            tile.SetCaption("硬盘温度");
                            tile.SetValue("-- °C");
                            tile.Visible = true;
                        }
                        else tile.Visible = false;
                        continue;
                    }
                    if (i >= n) { tile.Visible = false; continue; }
                    DiskDeviceReading d = sn.Disks[i];
                    tile.SetCaption(d.ShortName);
                    tile.SetValue(!double.IsNaN(d.Temp) && d.Temp > 0 ? d.Temp.ToString("F1", CultureInfo.InvariantCulture) + " °C" : "-- °C");
                    tile.Visible = true;
                }
            }
            if (gpuLiveTiles != null && gpuLiveTiles.Length > 0)
            {
                int n = sn.Gpus != null ? sn.Gpus.Count : 0;
                for (int i = 0; i < gpuLiveTiles.Length; i++)
                {
                    StatTile tile = gpuLiveTiles[i];
                    if (tile == null) continue;
                    if (n == 0)
                    {
                        if (i == 0)
                        {
                            tile.SetCaption("未检测到显卡传感器");
                            tile.SetValue("--");
                            tile.Visible = true;
                        }
                        else tile.Visible = false;
                        continue;
                    }
                    if (i >= n) { tile.Visible = false; continue; }
                    GpuDeviceReading gd = sn.Gpus[i];
                    string temp = (!double.IsNaN(gd.Temp) && gd.Temp > 0) ? gd.Temp.ToString("F0", CultureInfo.InvariantCulture) + "°C" : "--";
                    double load = !double.IsNaN(gd.Load) ? gd.Load : gd.D3DLoad;
                    string loadText = !double.IsNaN(load) ? load.ToString("F0", CultureInfo.InvariantCulture) + "%" : "--";
                    string vram = "--";
                    if (!double.IsNaN(gd.VramUsedMb) && !double.IsNaN(gd.VramTotalMb) && gd.VramTotalMb > 0)
                        vram = (gd.VramUsedMb / 1024.0).ToString("F1", CultureInfo.InvariantCulture) + "/" + (gd.VramTotalMb / 1024.0).ToString("F1", CultureInfo.InvariantCulture) + "G";
                    else if (!double.IsNaN(gd.VramUsedMb))
                        vram = (gd.VramUsedMb / 1024.0).ToString("F1", CultureInfo.InvariantCulture) + "G";
                    tile.SetCaption(gd.Name);
                    tile.SetValue(temp + " · " + loadText + " · " + vram);
                    tile.Visible = true;
                }
            }
        }

        protected override bool ShowWithoutActivation { get { return false; } }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible)
            {
                try { if (timer != null) timer.Stop(); } catch { }
                core.ResumeHotkeysAfterCapture();
            }
            else
            {
                try { if (timer != null && !timer.Enabled) timer.Start(); } catch { }
                core.ResumeHotkeysAfterCapture(); RefreshStatus();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!AllowClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                if (core.Cfg.CloseToTray)
                {
                    // v2.59: 默认点 X 隐藏到托盘继续监控；设置里可改为直接退出
                    Hide();
                }
                else
                {
                    try { BeginInvoke(new Action(delegate { core.ExitThread(); })); }
                    catch { try { core.ExitThread(); } catch { } }
                }
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            core.ResumeHotkeysAfterCapture();
            try { timer.Stop(); timer.Dispose(); } catch { }
            base.OnFormClosed(e);
        }
    }
}















