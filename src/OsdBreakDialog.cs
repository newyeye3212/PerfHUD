using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PerfHud
{
    /// <summary>Dialog to choose where compact CPU / GPU horizontal rows start a new line.</summary>
    public class OsdBreakDialog : Form
    {
        readonly float scale;
        readonly List<string> ids = new List<string>();
        readonly List<MiniToggle> toggles = new List<MiniToggle>();
        public string[] ResultBreaks = new string[0];

        static readonly string[] CpuIds = new string[] { "cpu_temp", "cpu_load", "cpu_freq", "cpu_power", "cpu_fan", "cpu_volt" };
        static readonly string[] CpuText = new string[] { "温度  (cpu_temp)", "占用率  (cpu_load)", "频率  (cpu_freq)", "功耗  (cpu_power)", "风扇转速  (cpu_fan)", "电压  (cpu_volt)" };
        static readonly string[] GpuIds = new string[] { "gpu_temp", "gpu_hot", "gpu_load", "gpu_freq", "gpu_power", "gpu_fan", "gpu_vram_pct", "gpu_vram", "gpu_mem_temp", "gpu_mem_freq", "gpu_fan_pct" };
        static readonly string[] GpuText = new string[] { "温度  (gpu_temp)", "热点温度  (gpu_hot)", "占用率  (gpu_load)", "频率  (gpu_freq)", "功耗  (gpu_power)", "风扇转速  (gpu_fan)", "显存占用 %  (gpu_vram_pct)", "显存占用量  (gpu_vram)", "显存温度  (gpu_mem_temp)", "显存频率  (gpu_mem_freq)", "风扇 %  (gpu_fan_pct)" };

        public OsdBreakDialog(float scale, string[] currentBreaks)
        {
            this.scale = scale;
            Text = "自定义分行";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            ClientSize = new Size(S(760), S(574));
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            Font = UiDraw.Font(scale, 12f, false);
            KeyPreview = true;
            HashSet<string> cur = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (currentBreaks != null) for (int i = 0; i < currentBreaks.Length; i++) if (!string.IsNullOrEmpty(currentBreaks[i])) cur.Add(currentBreaks[i]);
            Build(cur);
            KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); } };
        }

        int S(float v) { return (int)Math.Round(v * scale); }

        Label AddLbl(Control parent, string text, float x, float y, float w, float h, Color c, float px, bool bold, Color bg)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(S(x), S(y));
            l.Size = new Size(S(w), S(h));
            l.ForeColor = c;
            l.BackColor = bg;
            l.Font = UiDraw.Font(scale, px, bold);
            l.AutoEllipsis = true;
            l.UseMnemonic = false;
            parent.Controls.Add(l);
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

        void Build(HashSet<string> current)
        {
            Label title = AddLbl(this, "自定义分行（CPU / GPU 横排）", 24, 12, 640, 30, Theme.Text, 17f, true, Theme.Bg);
            Label sub = AddLbl(this, "勾选后，该项从新的一行开始显示（第一项永远在最上面，无需勾选）· 例如勾选“显存占用 %”即可把显卡拆成两行", 24, 40, 712, 20, Theme.Muted, 10.2f, false, Theme.Bg);
            sub.BackColor = Color.Transparent;
            ModernButton close = AddBtn("✕", 706, 12, 36, 30, delegate { DialogResult = DialogResult.Cancel; Close(); }, false);
            close.SetSmall(true);

            Color cardBg = Color.FromArgb(22, 22, 22);
            BuildColumn("CPU 横排", 24, 366, cardBg, CpuIds, CpuText, current, true);
            BuildColumn("GPU 横排", 398, 338, cardBg, GpuIds, GpuText, current, false);

            AddBtn("确定", 526, 522, 100, 38, delegate
            {
                List<string> res = new List<string>();
                for (int i = 0; i < ids.Count; i++) if (toggles[i].Checked) res.Add(ids[i]);
                ResultBreaks = res.ToArray();
                DialogResult = DialogResult.OK;
                Close();
            }, true);
            AddBtn("取消 (Esc)", 636, 522, 100, 38, delegate { DialogResult = DialogResult.Cancel; Close(); }, false);
        }

        void BuildColumn(string title, float x, float w, Color bg, string[] colIds, string[] colText, HashSet<string> current, bool firstCol)
        {
            Panel card = new Panel();
            card.Location = new Point(S(x), S(72));
            card.Size = new Size(S(w), S(436));
            card.BackColor = bg;
            Controls.Add(card);
            AddLbl(card, title, 16, 10, w - 32, 24, Theme.Text, 12.8f, true, bg);
            AddLbl(card, "勾选 = 从该项起另起一行", 16, 34, w - 32, 18, Theme.Dim, 9.6f, false, bg);
            int rowH = 34;
            for (int i = 0; i < colIds.Length; i++)
            {
                float y = 62 + i * rowH;
                AddLbl(card, colText[i], 16, y + 4, w - 86, 22, Theme.Sub, 11f, false, bg);
                MiniToggle tg = new MiniToggle(scale);
                tg.Location = new Point(S(w - 68), S(y + 5));
                tg.Size = new Size(S(48), S(22));
                tg.Checked = current.Contains(colIds[i]);
                card.Controls.Add(tg);
                ids.Add(colIds[i]);
                toggles.Add(tg);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.Bg);
            UiDraw.DrawRound(g, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), S(10), Color.FromArgb(61, 61, 61), Math.Max(1f, scale));
            // card borders
            UiDraw.DrawRound(g, new RectangleF(S(24), S(72), S(366), S(436)), S(8), Color.FromArgb(47, 47, 47), Math.Max(1f, scale));
            UiDraw.DrawRound(g, new RectangleF(S(398), S(72), S(338), S(436)), S(8), Color.FromArgb(47, 47, 47), Math.Max(1f, scale));
        }
    }
}