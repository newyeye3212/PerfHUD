using System;
using System.Drawing;
using System.Windows.Forms;

namespace PerfHud
{
    /// <summary>v2.84: PerfHUD 深色风格弹窗，替代系统 MessageBox，避免白色系统弹窗和提示音。</summary>
    static class AppDialog
    {
        public static bool Confirm(IWin32Window owner, float scale, string title, string text, string okText, bool danger)
        {
            return Show(owner, scale, title, text, okText, true, danger);
        }

        public static void Info(IWin32Window owner, float scale, string title, string text)
        {
            Show(owner, scale, title, text, "知道了", false, false);
        }

        static bool Show(IWin32Window owner, float scale, string title, string text, string okText, bool ask, bool danger)
        {
            float s = scale > 0.1f ? scale : 1f;
            int W = (int)Math.Round(440 * s);
            int lineH = (int)Math.Round(23 * s);
            string[] rawLines = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int textH = 0;
            for (int i = 0; i < rawLines.Length; i++)
            {
                int approx = Math.Max(1, (rawLines[i].Length * (int)Math.Round(11 * s)) / Math.Max(1, W - (int)Math.Round(48 * s)));
                textH += approx * lineH;
            }
            int H = (int)Math.Round(96 * s) + Math.Max(lineH, textH) + (int)Math.Round(52 * s);
            bool result = false;
            using (Form f = new Form())
            {
                f.FormBorderStyle = FormBorderStyle.None;
                f.StartPosition = FormStartPosition.CenterParent;
                f.ShowInTaskbar = false;
                f.ShowIcon = false;
                f.BackColor = Theme.G(18);
                f.ForeColor = Theme.Text;
                f.KeyPreview = true;
                f.ClientSize = new Size(W, H);
                f.Padding = new Padding(0);
                f.Paint += delegate(object sender, PaintEventArgs e)
                {
                    using (Pen border = new Pen(Theme.G(58), Math.Max(1f, s)))
                        e.Graphics.DrawRectangle(border, 0, 0, f.Width - 1, f.Height - 1);
                    using (SolidBrush accent = new SolidBrush(danger ? Color.FromArgb(220, 92, 92) : Theme.Cyan))
                        e.Graphics.FillRectangle(accent, 0, 0, Math.Max(3, (int)Math.Round(4 * s)), f.Height);
                };
                Label lblTitle = new Label();
                lblTitle.Text = title ?? "";
                lblTitle.Font = UiDraw.Font(s, 13f, true);
                lblTitle.ForeColor = Theme.Text;
                lblTitle.BackColor = Color.Transparent;
                lblTitle.AutoSize = false;
                lblTitle.SetBounds((int)Math.Round(24 * s), (int)Math.Round(18 * s), W - (int)Math.Round(48 * s), (int)Math.Round(30 * s));
                Label lblMsg = new Label();
                lblMsg.Text = text ?? "";
                lblMsg.Font = UiDraw.Font(s, 10.5f, false);
                lblMsg.ForeColor = Theme.Sub;
                lblMsg.BackColor = Color.Transparent;
                lblMsg.AutoSize = false;
                lblMsg.SetBounds((int)Math.Round(24 * s), (int)Math.Round(54 * s), W - (int)Math.Round(48 * s), Math.Max(lineH, textH) + (int)Math.Round(8 * s));
                f.Controls.Add(lblTitle);
                f.Controls.Add(lblMsg);
                int bw = (int)Math.Round(92 * s), bh = (int)Math.Round(34 * s), gap = (int)Math.Round(10 * s);
                int bx = W - (int)Math.Round(24 * s) - bw;
                int by = H - (int)Math.Round(20 * s) - bh;
                Button ok = MakeBtn(okText ?? "确定", s, danger);
                ok.SetBounds(bx, by, bw, bh);
                ok.Click += delegate { result = true; f.Close(); };
                f.Controls.Add(ok);
                if (ask)
                {
                    Button cancel = MakeBtn("取消", s, false);
                    cancel.SetBounds(bx - bw - gap, by, bw, bh);
                    cancel.Click += delegate { result = false; f.Close(); };
                    f.Controls.Add(cancel);
                    f.ActiveControl = cancel;
                    f.KeyDown += delegate(object sender, KeyEventArgs e)
                    {
                        if (e.KeyCode == Keys.Escape) { result = false; f.Close(); e.Handled = true; e.SuppressKeyPress = true; }
                        else if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; }
                    };
                }
                else
                {
                    f.ActiveControl = ok;
                    f.KeyDown += delegate(object sender, KeyEventArgs e)
                    {
                        if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Enter) { result = true; f.Close(); e.Handled = true; e.SuppressKeyPress = true; }
                    };
                }
                f.Shown += delegate { try { cancelFocus(f, ask ? "cancel" : "ok"); } catch { } };
                f.ShowDialog(owner);
            }
            return result;
        }

        static void cancelFocus(Form f, string which)
        {
            for (int i = 0; i < f.Controls.Count; i++)
            {
                Button b = f.Controls[i] as Button;
                if (b == null) continue;
                if (which == "cancel" && b.Text == "取消") { b.Focus(); return; }
                if (which == "ok" && b.Text != "取消") { b.Focus(); return; }
            }
        }

        static Button MakeBtn(string text, float s, bool danger)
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
            else
            {
                b.BackColor = Theme.G(34);
                b.ForeColor = Theme.Text;
                b.FlatAppearance.BorderColor = Theme.G(75);
            }
            return b;
        }
    }
}
