using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PerfHud
{
    /// <summary>v2.22: 报告库设置 —— 栏位数量（最多保留多少场对局）、保存时间（天）、按游戏开关「图像数据采集」。</summary>
    public class ReportLibraryDialog : Form
    {
        readonly float scale;
        readonly PerfHudCore core;
        NumericUpDown numMax, numDays;
        MiniToggle liveDrawTg;
        Panel gamePanel;
        TextBox txtAdd;
        readonly List<string> gameNames = new List<string>();
        readonly List<MiniToggle> gameToggles = new List<MiniToggle>();

        public ReportLibraryDialog(float scale, PerfHudCore core)
        {
            this.scale = scale;
            this.core = core;
            Text = "报告库设置";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            ClientSize = new Size(S(660), S(648));
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            Font = UiDraw.Font(scale, 12f, false);
            KeyPreview = true;
            Build();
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

        ModernButton AddBtn(Control parent, string text, float x, float y, float w, float h, EventHandler click, bool accent)
        {
            ModernButton b = new ModernButton(scale, text, accent);
            b.BgColor = Theme.Bg;
            b.Location = new Point(S(x), S(y));
            b.Size = new Size(S(w), S(h));
            b.Click += click;
            parent.Controls.Add(b);
            return b;
        }

        void Build()
        {
            Color cardBg = Theme.G(22);
            AddLbl(this, "报告库设置", 24, 12, 500, 30, Theme.Text, 17f, true, Theme.Bg);
            AddLbl(this, "栏位 · 保存时间 · 实时绘图 · 按游戏开关「图像数据采集」", 24, 40, 560, 20, Theme.Muted, 10.2f, false, Theme.Bg).BackColor = Color.Transparent;
            ModernButton close = AddBtn(this, "✕", 606, 12, 36, 30, delegate { DialogResult = DialogResult.Cancel; Close(); }, false);
            close.SetSmall(true);

            // ---- card 1: slots + retention ----
            Panel c1 = new Panel();
            c1.Location = new Point(S(24), S(74));
            c1.Size = new Size(S(612), S(154));
            c1.BackColor = cardBg;
            Controls.Add(c1);

            AddLbl(c1, "报告库栏位（最多保留场数）", 20, 12, 260, 22, Theme.Text, 11.4f, true, cardBg);
            AddLbl(c1, "场（10–1000，默认 150）", 164, 50, 130, 22, Theme.Dim, 9.8f, false, cardBg);
            numMax = new NumericUpDown();
            numMax.Minimum = 10; numMax.Maximum = 1000;
            numMax.Value = Math.Max(10, Math.Min(1000, core.Cfg.ReportMaxCount));
            numMax.Location = new Point(S(20), S(44));
            numMax.Size = new Size(S(136), S(30));
            numMax.BackColor = Theme.G(17);
            numMax.ForeColor = Theme.Text;
            numMax.BorderStyle = BorderStyle.FixedSingle;
            numMax.Font = UiDraw.Mono(scale, 13f, true);
            numMax.TextAlign = HorizontalAlignment.Center;
            c1.Controls.Add(numMax);

            AddLbl(c1, "保存时间（1–3650 天）", 330, 12, 240, 22, Theme.Text, 11.4f, true, cardBg);
            AddLbl(c1, "默认 90 = 3 个月", 474, 50, 130, 22, Theme.Dim, 9.8f, false, cardBg);
            numDays = new NumericUpDown();
            numDays.Minimum = 1; numDays.Maximum = 3650;
            numDays.Value = Math.Max(1, Math.Min(3650, core.Cfg.ReportRetentionDays));
            numDays.Location = new Point(S(330), S(44));
            numDays.Size = new Size(S(136), S(30));
            numDays.BackColor = Theme.G(17);
            numDays.ForeColor = Theme.Text;
            numDays.BorderStyle = BorderStyle.FixedSingle;
            numDays.Font = UiDraw.Mono(scale, 13f, true);
            numDays.TextAlign = HorizontalAlignment.Center;
            c1.Controls.Add(numDays);

            AddLbl(c1, "超出栏位数量、或超过保存时间的旧报告会在启动 / 每次对局结束 / 定时清理时自动删除（json + txt + csv + html 一并删除）。",
                20, 86, 580, 22, Theme.Muted, 9.4f, false, cardBg);
            AddLbl(c1, "对局中实时绘图（默认关闭；开启后边采样边构建/绘制报告，会增加性能开销）", 20, 116, 510, 24, Theme.Sub, 9.8f, false, cardBg);
            liveDrawTg = new MiniToggle(scale);
            liveDrawTg.Checked = core.Cfg.LiveReportDraw;
            liveDrawTg.Location = new Point(S(548), S(116));
            liveDrawTg.Size = new Size(S(46), S(22));
            c1.Controls.Add(liveDrawTg);

            // ---- card 2: per-game chart capture ----
            Panel c2 = new Panel();
            c2.Location = new Point(S(24), S(242));
            c2.Size = new Size(S(612), S(340));
            c2.BackColor = cardBg;
            Controls.Add(c2);

            AddLbl(c2, "图像数据采集（按游戏手动开关）", 20, 12, 360, 24, Theme.Text, 12.4f, true, cardBg);
            AddLbl(c2, "关闭 = 仅记录基础帧率统计（平均 / 最高 / 最低 / 1% Low / 0.1% Low）；不采集每秒硬件曲线、帧时间 CSV 与 HTML 图表。未列出的新游戏默认开启。",
                20, 36, 574, 20, Theme.Dim, 9.2f, false, cardBg);

            // collect known games: from reports + current live game + config overrides
            SortedSet<string> names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                List<SessionReport> reps = core.GetReportSessions(true);
                if (reps != null) for (int i = 0; i < reps.Count; i++) if (!string.IsNullOrEmpty(reps[i].GameName)) names.Add(NormalizeName(reps[i].GameName));
            }
            catch { }
            try { string cg = core.CurrentGameName; if (!string.IsNullOrEmpty(cg)) names.Add(NormalizeName(cg)); } catch { }
            try
            {
                if (core.Cfg.GameChartCapture != null)
                    foreach (string k in core.Cfg.GameChartCapture.Keys) if (!string.IsNullOrEmpty(k)) names.Add(NormalizeName(k));
            }
            catch { }

            gamePanel = new Panel();
            gamePanel.Location = new Point(S(20), S(62));
            gamePanel.Size = new Size(S(572), S(216));
            gamePanel.BackColor = Theme.G(17);
            gamePanel.AutoScroll = true;
            c2.Controls.Add(gamePanel);

            foreach (string n in names) AddGameRow(n);
            if (gameNames.Count == 0)
            {
                AddLbl(gamePanel, "还没有记录到任何游戏，可在下方手动输入 exe 名添加。", 14, 12, 520, 22, Theme.Dim, 10.4f, false, Theme.G(17));
            }

            txtAdd = new TextBox();
            txtAdd.Location = new Point(S(20), S(288));
            txtAdd.Size = new Size(S(330), S(30));
            txtAdd.BackColor = Theme.G(17);
            txtAdd.ForeColor = Theme.Text;
            txtAdd.BorderStyle = BorderStyle.FixedSingle;
            txtAdd.Font = UiDraw.Font(scale, 11f, false);
            txtAdd.KeyDown += delegate(object o, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; AddGameFromInput(); }
            };
            c2.Controls.Add(txtAdd);
            AddLbl(c2, "输入 exe 名后回车", 358, 294, 116, 20, Theme.Dim, 9.4f, false, cardBg);
            AddBtn(c2, "添加", 476, 284, 62, 34, delegate { AddGameFromInput(); }, false);

            // ---- bottom buttons ----
            AddBtn(this, "立即清理过期报告", 24, 596, 168, 38, delegate
            {
                int n = core.RunReportCleanup("manual");
                MessageBox.Show(FindFormSafe(), n > 0 ? ("已清理 " + n + " 份旧报告。") : "没有需要清理的旧报告。", "报告库清理", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }, false);
            AddBtn(this, "确定", 466, 596, 84, 38, delegate
            {
                core.Cfg.ReportMaxCount = (int)numMax.Value;
                core.Cfg.ReportRetentionDays = (int)numDays.Value;
                core.Cfg.LiveReportDraw = liveDrawTg.Checked;
                for (int i = 0; i < gameNames.Count; i++) core.SetChartCaptureFor(gameNames[i], gameToggles[i].Checked);
                DialogResult = DialogResult.OK;
                Close();
            }, true);
            AddBtn(this, "取消 (Esc)", 596, 560, 76, 38, delegate { DialogResult = DialogResult.Cancel; Close(); }, false);
        }

        Form FindFormSafe() { return FindForm(); }

        static string NormalizeName(string n)
        {
            n = (n ?? "").Trim();
            if (n.Length == 0) return n;
            if (n.IndexOf('.') < 0) n = n + ".exe";   // allow typing bare game name / exe name
            return n;
        }

        void AddGameRow(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            for (int i = 0; i < gameNames.Count; i++) if (string.Equals(gameNames[i], name, StringComparison.OrdinalIgnoreCase)) return;
            int idx = gameNames.Count;
            Color rowBg = (idx % 2 == 0) ? Theme.G(20) : Theme.G(17);
            int rowH = 34;
            Panel row = new Panel();
            row.Location = new Point(S(4), S(idx * rowH + 4));
            row.Size = new Size(S(544), S(rowH - 2));
            row.BackColor = rowBg;
            gamePanel.Controls.Add(row);
            AddLbl(row, name, 10, 6, 360, 22, Theme.Sub, 10.8f, false, rowBg);
            AddLbl(row, "采集图像数据", 406, 6, 84, 22, Theme.Muted, 9.4f, false, rowBg);
            MiniToggle tg = new MiniToggle(scale);
            tg.Location = new Point(S(492), S(6));
            tg.Size = new Size(S(46), S(22));
            tg.Checked = core.ChartCaptureFor(name);
            row.Controls.Add(tg);
            gameNames.Add(name);
            gameToggles.Add(tg);
            gamePanel.AutoScrollMinSize = new Size(0, S((idx + 1) * rowH + 8));
        }

        void AddGameFromInput()
        {
            string raw = txtAdd != null ? txtAdd.Text : "";
            if (string.IsNullOrWhiteSpace(raw)) return;
            string n = NormalizeName(raw);
            int before = gameNames.Count;
            AddGameRow(n);
            if (gameNames.Count > before)
            {
                // newly added game: default on (采集)
                gameToggles[gameToggles.Count - 1].Checked = true;
                txtAdd.Text = "";
                gamePanel.ScrollControlIntoView(gamePanel.Controls[gamePanel.Controls.Count - 1]);
            }
            else
            {
                txtAdd.Text = "";
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.Bg);
            UiDraw.DrawRound(g, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), S(10), Theme.G(61), Math.Max(1f, scale));
            UiDraw.DrawRound(g, new RectangleF(S(24), S(74), S(612), S(122)), S(8), Theme.G(47), Math.Max(1f, scale));
            UiDraw.DrawRound(g, new RectangleF(S(24), S(208), S(612), S(340)), S(8), Theme.G(47), Math.Max(1f, scale));
            UiDraw.DrawRound(g, new RectangleF(S(44), S(270), S(572), S(216)), S(6), Theme.G(42), Math.Max(1f, scale));
        }
    }
}
