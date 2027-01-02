using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace PerfHudLauncher
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            string destOverride = null;
            bool autoInstall = false, testMode = false;
            foreach (string a in args)
            {
                if (a.StartsWith("--dest=", StringComparison.OrdinalIgnoreCase)) destOverride = a.Substring(7).Trim('"');
                else if (a.Equals("--auto-install", StringComparison.OrdinalIgnoreCase)) autoInstall = true;
                else if (a.Equals("--test", StringComparison.OrdinalIgnoreCase)) testMode = true;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LauncherForm(destOverride, autoInstall, testMode));
        }
    }

    internal class FlatBtn : Button
    {
        public Color HoverColor = Color.FromArgb(30, 64, 100);
        public Color BaseColor = Color.FromArgb(23, 43, 70);
        public Color AccentColor = Color.FromArgb(63, 200, 255);
        public bool Primary = false;
        bool hover = false;
        public FlatBtn()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 1;
            FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            BackColor = BaseColor;
            ForeColor = Color.FromArgb(226, 232, 240);
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = Primary ? (hover ? Color.FromArgb(90, 220, 255) : AccentColor) : (hover ? HoverColor : BaseColor);
            Color border = Primary ? AccentColor : Color.FromArgb(71, 85, 105);
            using (GraphicsPath path = Round(new Rectangle(0, 0, Width - 1, Height - 1), 8))
            using (SolidBrush b = new SolidBrush(bg))
            using (Pen p = new Pen(border, 1))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
            Color fg = Primary ? Color.FromArgb(8, 15, 26) : (Enabled ? ForeColor : Color.FromArgb(100, 116, 139));
            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), fg, flags);
            if (Focused) { using (Pen fp = new Pen(Color.FromArgb(160, 210, 255), 1)) g.DrawRectangle(fp, 2, 2, Width - 5, Height - 5); }
        }
        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    internal class LauncherForm : Form
    {
        readonly string srcDir;
        readonly bool testMode;
        string dest;
        string previousDest = "";
        Label lblInstall, lblPerf, lblHw, lblRtss, lblSensor, lblAuto;
        FlatBtn btnInstall, btnStart, btnStop, btnOpen, btnLog, btnUninstall, btnRefresh, btnBrowse;
        TextBox txtDest, txtLog;
        System.Windows.Forms.Timer timer;
        bool busy = false;

        public LauncherForm(string destOverride, bool autoInstall, bool testMode)
        {
            this.testMode = testMode;
            dest = !string.IsNullOrEmpty(destOverride) ? Path.GetFullPath(destOverride) : LoadSavedDest();
            srcDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            Text = "PerfHUD 安装 / 启动台";
            ClientSize = new Size(680, 574);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.FromArgb(15, 23, 42);
            ForeColor = Color.FromArgb(226, 232, 240);
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Label title = new Label();
            title.Text = "PerfHUD 启动台";
            title.Font = new Font("Microsoft YaHei UI", 17f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(63, 200, 255);
            title.Location = new Point(24, 16);
            title.Size = new Size(320, 38);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = "完整版 · 选择安装位置 / 一键部署 PerfHUD + HWiNFO + RTSS";
            sub.ForeColor = Color.FromArgb(148, 163, 184);
            sub.Location = new Point(26, 54);
            sub.Size = new Size(560, 22);
            Controls.Add(sub);

            Label lblDest = new Label();
            lblDest.Text = "安装位置";
            lblDest.ForeColor = Color.FromArgb(148, 163, 184);
            lblDest.Location = new Point(24, 86);
            lblDest.Size = new Size(72, 24);
            lblDest.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblDest);

            txtDest = new TextBox();
            txtDest.Text = dest;
            txtDest.Location = new Point(100, 83);
            txtDest.Size = new Size(466, 28);
            txtDest.BackColor = Color.FromArgb(9, 15, 28);
            txtDest.ForeColor = Color.FromArgb(226, 232, 240);
            txtDest.BorderStyle = BorderStyle.FixedSingle;
            txtDest.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
            txtDest.Leave += delegate { if (!busy && txtDest.Text != dest) SetDest(txtDest.Text); };
            Controls.Add(txtDest);

            btnBrowse = new FlatBtn(); btnBrowse.Text = "浏览...";
            btnBrowse.Location = new Point(576, 82); btnBrowse.Size = new Size(80, 30);
            btnBrowse.Click += delegate { BrowseDest(); };
            Controls.Add(btnBrowse);

            Panel status = new Panel();
            status.BackColor = Color.FromArgb(20, 32, 54);
            status.Location = new Point(24, 122);
            status.Size = new Size(632, 166);
            Controls.Add(status);

            int y = 12;
            lblInstall = AddRow(status, "安装状态", "检查中...", ref y);
            lblPerf = AddRow(status, "PerfHUD", "检查中...", ref y);
            lblHw = AddRow(status, "HWiNFO64", "检查中...", ref y);
            lblRtss = AddRow(status, "RTSS", "检查中...", ref y);
            lblSensor = AddRow(status, "传感器源", "—", ref y);
            lblAuto = AddRow(status, "开机自启", "检查中...", ref y);

            btnInstall = new FlatBtn(); btnInstall.Text = "安装 / 更新并启动"; btnInstall.Primary = true;
            btnInstall.Location = new Point(24, 300); btnInstall.Size = new Size(190, 40);
            btnInstall.Click += delegate { DoInstall(); };
            Controls.Add(btnInstall);

            btnStart = new FlatBtn(); btnStart.Text = "启动 PerfHUD";
            btnStart.Location = new Point(224, 300); btnStart.Size = new Size(140, 40);
            btnStart.Click += delegate { LaunchPerfHud(true); };
            Controls.Add(btnStart);

            btnStop = new FlatBtn(); btnStop.Text = "停止";
            btnStop.Location = new Point(374, 300); btnStop.Size = new Size(100, 40);
            btnStop.Click += delegate { StopPerfHud(); };
            Controls.Add(btnStop);

            btnOpen = new FlatBtn(); btnOpen.Text = "打开安装目录";
            btnOpen.Location = new Point(484, 300); btnOpen.Size = new Size(172, 40);
            btnOpen.Click += delegate { OpenFolder(); };
            Controls.Add(btnOpen);

            btnLog = new FlatBtn(); btnLog.Text = "查看日志";
            btnLog.Location = new Point(24, 348); btnLog.Size = new Size(120, 34);
            btnLog.Click += delegate { OpenLog(); };
            Controls.Add(btnLog);

            // v2.80: 删除运行日志
            FlatBtn btnDelLog = new FlatBtn(); btnDelLog.Text = "删除日志";
            btnDelLog.ForeColor = Color.FromArgb(248, 113, 113);
            btnDelLog.FlatAppearance.BorderColor = Color.FromArgb(127, 29, 29);
            btnDelLog.Location = new Point(274, 348); btnDelLog.Size = new Size(120, 34);
            btnDelLog.Click += delegate { DeleteLog(); };
            Controls.Add(btnDelLog);

            btnRefresh = new FlatBtn(); btnRefresh.Text = "刷新状态";
            btnRefresh.Location = new Point(154, 348); btnRefresh.Size = new Size(110, 34);
            btnRefresh.Click += delegate { RefreshStatus(); };
            Controls.Add(btnRefresh);

            btnUninstall = new FlatBtn(); btnUninstall.Text = "卸载";
            btnUninstall.ForeColor = Color.FromArgb(248, 113, 113);
            btnUninstall.FlatAppearance.BorderColor = Color.FromArgb(127, 29, 29);
            btnUninstall.Location = new Point(536, 348); btnUninstall.Size = new Size(120, 34);
            btnUninstall.Click += delegate { DoUninstall(); };
            Controls.Add(btnUninstall);

            txtLog = new TextBox();
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.BackColor = Color.FromArgb(9, 15, 28);
            txtLog.ForeColor = Color.FromArgb(180, 200, 220);
            txtLog.BorderStyle = BorderStyle.FixedSingle;
            txtLog.Font = new Font("Consolas", 9f);
            txtLog.Location = new Point(24, 394);
            txtLog.Size = new Size(632, 158);
            Controls.Add(txtLog);

            AppendLog("启动台已就绪。" + (srcDir.Equals(dest, StringComparison.OrdinalIgnoreCase) ? "（当前位于安装目录）" : "（当前位于分发包目录）"));

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 1200;
            timer.Tick += delegate { RefreshStatus(); };
            timer.Start();
            Shown += delegate
            {
                RefreshStatus();
                if (autoInstall) DoInstall();
            };
        }

        static Label AddRow(Panel p, string key, string val, ref int y)
        {
            Label k = new Label();
            k.Text = key;
            k.ForeColor = Color.FromArgb(148, 163, 184);
            k.Location = new Point(18, y);
            k.Size = new Size(96, 22);
            p.Controls.Add(k);
            Label v = new Label();
            v.Text = val;
            v.ForeColor = Color.FromArgb(226, 232, 240);
            v.Location = new Point(118, y);
            v.Size = new Size(496, 22);
            v.AutoEllipsis = true;
            p.Controls.Add(v);
            y += 26;
            return v;
        }

        void AppendLog(string s)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(AppendLog), s); return; }
            txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s + "\r\n");
        }

        void RefreshStatus()
        {
            if (busy) return;
            try
            {
                string phExe = Path.Combine(dest, "PerfHUD\\PerfHUD.exe");
                string hwExe = Path.Combine(dest, "HWiNFO\\HWiNFO64.exe");
                string rtExe = Path.Combine(dest, "RTSS\\RTSS.exe");
                bool installed = File.Exists(phExe) && File.Exists(hwExe) && File.Exists(rtExe);
                lblInstall.Text = installed ? "已安装 → " + dest : "未安装（点击左侧按钮一键安装到 " + dest + "）";
                lblInstall.ForeColor = installed ? Color.FromArgb(134, 239, 172) : Color.FromArgb(253, 224, 71);

                List<Process> phProcs = FindProcs("PerfHUD");
                bool phRun = phProcs.Count > 0;
                int phPid = phRun ? phProcs[0].Id : 0;
                DisposeAll(phProcs);
                if (phRun)
                {
                    lblPerf.Text = "运行中  PID " + phPid + (installed ? "（已从安装目录拉起）" : "（检测到其他位置的 PerfHUD 实例）");
                    lblPerf.ForeColor = Color.FromArgb(134, 239, 172);
                }
                else { lblPerf.Text = installed ? "未运行" : "未安装"; lblPerf.ForeColor = Color.FromArgb(148, 163, 184); }

                bool hwRun = AnyProc("HWiNFO64") || AnyProc("HWiNFO32");
                string ini = Path.Combine(dest, "HWiNFO\\HWiNFO64.INI");
                bool smOn = false, pollOk = false;
                if (File.Exists(ini))
                {
                    string t = SafeRead(ini);
                    smOn = Regex.IsMatch(t, "(?m)^SensorsSM=1\\s*$");
                    pollOk = Regex.IsMatch(t, "(?m)^SensorInterval=1000\\s*$");
                }
                if (installed)
                {
                    lblHw.Text = (hwRun ? "运行中" : "未运行") + " · 共享内存" + (smOn ? "已开" : "未开") + " · 轮询" + (pollOk ? "1s" : "未设");
                    lblHw.ForeColor = hwRun && smOn ? Color.FromArgb(134, 239, 172) : Color.FromArgb(253, 224, 71);
                }
                else { lblHw.Text = "—"; lblHw.ForeColor = Color.FromArgb(148, 163, 184); }

                bool rtRun = AnyProc("RTSS");
                lblRtss.Text = rtRun ? "运行中" : (installed ? "未运行（启动 PerfHUD 后会自动拉起）" : "—");
                lblRtss.ForeColor = rtRun ? Color.FromArgb(134, 239, 172) : Color.FromArgb(148, 163, 184);

                string logPath = Path.Combine(dest, "PerfHUD\\perfhud.log");
                string sensorText = "—";
                string rtssText = "";
                if (File.Exists(logPath))
                {
                    string tail = ReadTail(logPath, 12000);
                    Match m = Regex.Match(tail, @"sensor source: ([^\r\n]+)");
                    if (m.Success)
                    {
                        string s = m.Groups[1].Value.Trim();
                        int cp = s.IndexOf(')');
                        if (cp > 0 && cp < 60) s = s.Substring(0, cp + 1);
                        else if (s.Length > 48) s = s.Substring(0, 48) + "…";
                        sensorText = s;
                    }
                    rtssText = Regex.IsMatch(tail, @"RTSS connected") ? " · RTSS 已连接" : "";
                    if (Regex.IsMatch(tail, @"OSD shown")) rtssText += " · OSD 已显示";
                }
                lblSensor.Text = sensorText + rtssText;

                bool auto = false;
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                    {
                        object v = k == null ? null : k.GetValue("PerfHUD");
                        string sv = v == null ? "" : v.ToString().Trim('"');
                        auto = !string.IsNullOrEmpty(sv) && sv.Equals(phExe, StringComparison.OrdinalIgnoreCase);
                    }
                }
                catch { }
                lblAuto.Text = auto ? "已开启（登录后自动启动 PerfHUD，并拉起 HWiNFO / RTSS）" : "未开启";
                lblAuto.ForeColor = auto ? Color.FromArgb(134, 239, 172) : Color.FromArgb(253, 224, 71);

                btnStart.Enabled = installed && !phRun;
                btnStop.Enabled = phRun && installed;
            }
            catch { }
        }

        static List<Process> FindProcs(string name)
        {
            List<Process> list = new List<Process>();
            try { list.AddRange(Process.GetProcessesByName(name)); } catch { }
            return list;
        }

        static void DisposeAll(List<Process> list)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++) { try { list[i].Dispose(); } catch { } }
        }

        static bool AnyProc(string name)
        {
            List<Process> ps = FindProcs(name);
            bool any = ps.Count > 0;
            DisposeAll(ps);
            return any;
        }

        static string LoadSavedDest()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\PerfHUD", false))
                {
                    string s = k == null ? null : k.GetValue("InstallDir") as string;
                    if (!string.IsNullOrWhiteSpace(s)) return Path.GetFullPath(s);
                }
            }
            catch { }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PerfHUD");
        }

        static void SaveDest(string path)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\PerfHUD"))
                {
                    if (k != null) k.SetValue("InstallDir", path, RegistryValueKind.String);
                }
            }
            catch { }
        }

        void BrowseDest()
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "选择 PerfHUD 的安装位置（将在此部署 PerfHUD、HWiNFO64 和 RTSS）";
                fbd.ShowNewFolderButton = true;
                try { if (Directory.Exists(dest)) fbd.SelectedPath = dest; else fbd.SelectedPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); } catch { }
                if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                {
                    SetDest(fbd.SelectedPath);
                }
            }
        }

        bool SetDest(string path)
        {
            try
            {
                string full = Path.GetFullPath(path.Trim().Trim('"'));
                string srcFull = srcDir.TrimEnd('\\');
                string destFull = full.TrimEnd('\\');
                if (destFull.Equals(srcFull, StringComparison.OrdinalIgnoreCase))
                {
                    // installing in-place inside the extracted package folder is allowed
                }
                else if (destFull.StartsWith(srcFull + "\\", StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("安装位置不能选在安装包文件夹内部，请选择其他文件夹。", "PerfHUD 安装", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
                dest = full;
                if (txtDest != null) txtDest.Text = dest;
                RefreshStatus();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("安装路径无效：" + ex.Message, "PerfHUD 安装", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        static string ProcPath(Process p)
        {
            try { return p.MainModule.FileName; } catch { return ""; }
        }

        static string SafeRead(string path)
        {
            try { return File.ReadAllText(path); } catch { return ""; }
        }

        static string ReadTail(string path, int chars)
        {
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long len = fs.Length;
                    long start = Math.Max(0, len - chars);
                    fs.Seek(start, SeekOrigin.Begin);
                    byte[] buf = new byte[(int)(len - start)];
                    int read = 0;
                    while (read < buf.Length)
                    {
                        int n = fs.Read(buf, read, buf.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    return Encoding.UTF8.GetString(buf, 0, read);
                }
            }
            catch { return ""; }
        }

        static void AtomicWrite(string path, string text, Encoding enc)
        {
            string tmp = path + ".tmp";
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(tmp, text, enc);
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        static void SignalGracefulExit()
        {
            try
            {
                using (EventWaitHandle ev = EventWaitHandle.OpenExisting("Local\\PerfHUD_GracefulExit"))
                {
                    ev.Set();
                }
            }
            catch { }
        }

        static void StopOwnProcessGracefully(Process p, bool perfHud)
        {
            try
            {
                if (p.HasExited) return;
                if (perfHud)
                {
                    // v2.79: 优先请求 PerfHUD 自己优雅退出，让它保存最后一场对局；超时才强制结束
                    SignalGracefulExit();
                    if (p.WaitForExit(10000)) return;
                    try { p.CloseMainWindow(); } catch { }
                    if (p.WaitForExit(2000)) return;
                }
                else
                {
                    try { p.CloseMainWindow(); } catch { }
                    if (p.WaitForExit(2500)) return;
                }
                if (!p.HasExited) { p.Kill(); p.WaitForExit(1500); }
            }
            catch { }
        }

        void StopProcsUnderDest(string[] names)
        {
            string saved = !string.IsNullOrEmpty(previousDest) ? previousDest : LoadSavedDest();
            string[] roots = saved.Equals(dest, StringComparison.OrdinalIgnoreCase) ? new string[] { dest } : new string[] { dest, saved };
            foreach (string name in names)
            {
                List<Process> procs = FindProcs(name);
                foreach (Process p in procs)
                {
                    string path = ProcPath(p);
                    bool own = false;
                    if (string.Equals(name, "PerfHUD", StringComparison.OrdinalIgnoreCase)) own = true;
                    else if (!string.IsNullOrEmpty(path))
                    {
                        for (int r = 0; r < roots.Length; r++)
                            if (path.StartsWith(roots[r].TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) { own = true; break; }
                    }
                    if (!own) continue;
                    StopOwnProcessGracefully(p, string.Equals(name, "PerfHUD", StringComparison.OrdinalIgnoreCase));
                }
                DisposeAll(procs);
            }
        }

        void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string dir in Directory.GetDirectories(from))
            {
                string name = Path.GetFileName(dir);
                CopyTree(dir, Path.Combine(to, name));
            }
            foreach (string file in Directory.GetFiles(from))
            {
                string target = Path.Combine(to, Path.GetFileName(file));
                if (target.Equals(Application.ExecutablePath, StringComparison.OrdinalIgnoreCase)) continue;
                File.Copy(file, target, true);
            }
        }

        void DoInstall()
        {
            if (busy) return;
            previousDest = LoadSavedDest();
            if (txtDest != null && !SetDest(txtDest.Text)) { previousDest = ""; return; }
            SaveDest(dest);
            busy = true;
            try
            {
                btnInstall.Enabled = false;
                Application.DoEvents();
                AppendLog("开始安装 / 更新到：" + dest);
                bool sameDir = srcDir.Equals(dest, StringComparison.OrdinalIgnoreCase);
                if (!sameDir)
                {
                    StopProcsUnderDest(new string[] { "PerfHUD", "HWiNFO64", "HWiNFO32", "RTSS", "RTSSHooksLoader", "RTSSHooksLoader64" });
                    Thread.Sleep(350);
                    Directory.CreateDirectory(dest);
                    foreach (string dir in new string[] { "PerfHUD", "HWiNFO", "RTSS" })
                    {
                        string from = Path.Combine(srcDir, dir);
                        if (!Directory.Exists(from)) throw new Exception("安装包不完整，缺少目录: " + dir);
                        CopyTree(from, Path.Combine(dest, dir));
                    }
                    foreach (string doc in new string[] { "README_完整版.txt", "config.template.json", "uninstall.ps1", "卸载.cmd", "install.ps1", "安装.cmd" })
                    {
                        string f = Path.Combine(srcDir, doc);
                        if (File.Exists(f)) File.Copy(f, Path.Combine(dest, doc), true);
                    }
                    try { File.Copy(Application.ExecutablePath, Path.Combine(dest, Path.GetFileName(Application.ExecutablePath)), true); } catch { }
                    AppendLog("文件已复制：PerfHUD + HWiNFO + RTSS");
                }
                else { AppendLog("当前已在安装目录内，跳过文件复制。"); }

                string hwExe = Path.Combine(dest, "HWiNFO\\HWiNFO64.exe");
                string rtExe = Path.Combine(dest, "RTSS\\RTSS.exe");
                string phDir = Path.Combine(dest, "PerfHUD");
                EnsureConfig(phDir, hwExe, rtExe);
                AppendLog("config.json 已写入：自动拉起 HWiNFO / RTSS = 开启");

                EnsureHwinfoIni(Path.Combine(dest, "HWiNFO\\HWiNFO64.INI"));
                AppendLog("HWiNFO 已配置：仅传感器 / 共享内存 / 1s 轮询 / 最小化到托盘");

                EnsureRtssConfig(Path.Combine(dest, "RTSS\\Profiles\\Config"));
                AppendLog("RTSS 已配置：OSD 开启 / 启动最小化");

                if (!testMode)
                {
                    SetAutostart(Path.Combine(phDir, "PerfHUD.exe"));
                    CreateShortcut(Path.Combine(phDir, "PerfHUD.exe"));
                    AppendLog("开机自启已开启，桌面快捷方式已创建");
                }
                else AppendLog("测试模式：跳过写入开机自启和桌面快捷方式");

                RefreshStatus();
                LaunchPerfHud(false);
            }
            catch (Exception ex)
            {
                AppendLog("安装失败：" + ex.Message);
                MessageBox.Show("安装失败：\r\n" + ex.Message, "PerfHUD 启动台", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                busy = false;
                btnInstall.Enabled = true;
                RefreshStatus();
            }
        }

        void EnsureConfig(string phDir, string hwExe, string rtExe)
        {
            string cfgPath = Path.Combine(phDir, "config.json");
            string text = "";
            if (File.Exists(cfgPath))
            {
                text = SafeRead(cfgPath);
                if (text.Length > 10)
                {
                    try
                    {
                        // v2.79: 解析成对象后再修改并校验，避免正则拼接破坏旧配置 JSON
                        JavaScriptSerializer ser = new JavaScriptSerializer();
                        ser.MaxJsonLength = 1 << 22;
                        Dictionary<string, object> obj = ser.DeserializeObject(text) as Dictionary<string, object>;
                        if (obj != null)
                        {
                            obj["HWiNFOExe"] = hwExe;
                            obj["RtssExe"] = rtExe;
                            obj["AutoStartHWiNFO"] = true;
                            obj["AutoStartRtss"] = true;
                            string json = ser.Serialize(obj);
                            Dictionary<string, object> check = ser.DeserializeObject(json) as Dictionary<string, object>;
                            if (check != null && check.ContainsKey("HWiNFOExe") && check.ContainsKey("AutoStartRtss"))
                            {
                                AtomicWrite(cfgPath, json, new UTF8Encoding(false));
                                return;
                            }
                        }
                    }
                    catch
                    {
                        // 损坏的旧配置先备份，绝不静默丢弃
                        try
                        {
                            string bak = cfgPath + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".bak";
                            File.Copy(cfgPath, bak, true);
                        }
                        catch { }
                    }
                }
            }
            string tpl = Path.Combine(srcDir, "config.template.json");
            if (!File.Exists(tpl)) tpl = Path.Combine(dest, "config.template.json");
            text = File.ReadAllText(tpl);
            text = text.Replace("\"{{HW}}\"", JsonQuote(hwExe)).Replace("\"{{RTSS}}\"", JsonQuote(rtExe));
            AtomicWrite(cfgPath, text, new UTF8Encoding(false));
        }

        static string JsonQuote(string s)
        {
            return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        static string SetJsonString(string json, string key, string val)
        {
            string pat = "\"" + key + "\"\\s*:\\s*\"(?:[^\"\\\\]|\\\\.)*\"";
            string rep = "\"" + key + "\":" + JsonQuote(val);
            if (Regex.IsMatch(json, pat)) return Regex.Replace(json, pat, rep.Replace("$", "$$"));
            return json.TrimEnd().TrimEnd('}') + ",\"" + key + "\":" + JsonQuote(val) + "}";
        }

        static string SetJsonBool(string json, string key, bool val)
        {
            string pat = "\"" + key + "\"\\s*:\\s*(true|false)";
            string rep = "\"" + key + "\":" + (val ? "true" : "false");
            if (Regex.IsMatch(json, pat)) return Regex.Replace(json, pat, rep);
            return json.TrimEnd().TrimEnd('}') + ",\"" + key + "\":" + (val ? "true" : "false") + "}";
        }

        static void PatchIniSettings(string path, string defaultContent, string[] keys, string[] vals)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string text = File.Exists(path) ? SafeRead(path) : "";
            if (string.IsNullOrWhiteSpace(text)) text = defaultContent;
            List<string> lines = new List<string>(text.Replace("\r\n", "\n").Split('\n'));
            if (lines.Count > 0 && lines[lines.Count - 1] == "") lines.RemoveAt(lines.Count - 1);
            int secStart = -1, secEnd = lines.Count;
            for (int i = 0; i < lines.Count; i++)
            {
                string t = lines[i].Trim();
                if (t.StartsWith("[") && t.EndsWith("]"))
                {
                    if (secStart >= 0) { secEnd = i; break; }
                    if (string.Equals(t, "[Settings]", StringComparison.OrdinalIgnoreCase)) secStart = i;
                }
            }
            if (secStart < 0)
            {
                if (lines.Count > 0 && lines[lines.Count - 1].Trim().Length > 0) lines.Add("");
                lines.Add("[Settings]");
                secStart = lines.Count - 1; secEnd = lines.Count;
            }
            bool[] done = new bool[keys.Length];
            for (int i = secStart + 1; i < secEnd; i++)
            {
                string t = lines[i].Trim();
                int eq = t.IndexOf('=');
                if (eq <= 0) continue;
                string k = t.Substring(0, eq).Trim();
                for (int j = 0; j < keys.Length; j++)
                {
                    if (done[j] || !string.Equals(k, keys[j], StringComparison.OrdinalIgnoreCase)) continue;
                    lines[i] = keys[j] + "=" + vals[j];
                    done[j] = true;
                    break;
                }
            }
            int insertAt = secEnd;
            for (int j = 0; j < keys.Length; j++)
            {
                if (done[j]) continue;
                lines.Insert(insertAt++, keys[j] + "=" + vals[j]);
            }
            File.WriteAllText(path, string.Join("\r\n", lines.ToArray()) + "\r\n", Encoding.ASCII);
        }

        static void EnsureHwinfoIni(string iniPath)
        {
            string def = "[Settings]\r\n" +
                "Theme=1\r\n" +
                "AutoUpdateBetaDisable=1\r\n" +
                "AutoUpdate=0\r\n" +
                "SensorsFontFace=Segoe UI\r\n" +
                "SensorsFontHeight=17\r\n" +
                "SensorInterval=1000\r\n" +
                "SnapshotPolling=0\r\n" +
                "SensorsOnly=1\r\n" +
                "SensorsSM=1\r\n" +
                "OpenSystemSummary=0\r\n" +
                "OpenSensors=1\r\n" +
                "MinimalizeMainWnd=1\r\n" +
                "MinimalizeSensors=1\r\n" +
                "MinimalizeSensorsClose=1\r\n" +
                "ShowWelcomeAndProgress=0\r\n";
            PatchIniSettings(iniPath, def,
                new string[] { "SensorsOnly", "SensorsSM", "SensorInterval", "SnapshotPolling", "OpenSystemSummary", "OpenSensors", "MinimalizeMainWnd", "MinimalizeSensors", "MinimalizeSensorsClose", "ShowWelcomeAndProgress", "AutoUpdate", "AutoUpdateBetaDisable" },
                new string[] { "1", "1", "1000", "0", "0", "1", "1", "1", "1", "0", "0", "1" });
        }

        static void EnsureRtssConfig(string cfgPath)
        {
            string def = "[Settings]\r\n" +
                "Skin=default.usf\r\n" +
                "WindowX=1390\r\n" +
                "WindowY=312\r\n" +
                "FirstRun=0\r\n" +
                "StartMinimized=1\r\n" +
                "StartWithWindows=0\r\n" +
                "ShowTooltips=1\r\n" +
                "EnableEncoderServer=0\r\n" +
                "Enable64Bit=1\r\n" +
                "Use64BitEncoderServer=0\r\n" +
                "HidePreCreatedProfiles=1\r\n" +
                "UpdateCheckingPeriod=0\r\n";
            // v2.32: 保留已有 RTSS 设置，只强制本软件依赖的启动/首次运行键
            PatchIniSettings(cfgPath, def,
                new string[] { "FirstRun", "StartMinimized", "StartWithWindows" },
                new string[] { "0", "1", "0" });
        }

        void SetAutostart(string phExe)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
            {
                k.SetValue("PerfHUD", "\"" + phExe + "\"", RegistryValueKind.String);
            }
        }

        void CreateShortcut(string phExe)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return;
                object shell = Activator.CreateInstance(t);
                object lnk = t.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell,
                    new object[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "PerfHUD.lnk") });
                lnk.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, lnk, new object[] { phExe });
                lnk.GetType().InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, lnk, new object[] { Path.GetDirectoryName(phExe) });
                lnk.GetType().InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, lnk, new object[] { "PerfHUD 游戏性能监控" });
                lnk.GetType().InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, lnk, null);
            }
            catch { }
        }

        void LaunchPerfHud(bool interactive)
        {
            string phExe = Path.Combine(dest, "PerfHUD\\PerfHUD.exe");
            if (!File.Exists(phExe))
            {
                if (interactive) MessageBox.Show("尚未安装 PerfHUD，请先点击「安装 / 更新并启动」。", "PerfHUD 启动台", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (AnyProc("PerfHUD"))
            {
                if (interactive) AppendLog("PerfHUD 已在运行，无需重复启动。");
                return;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(phExe);
                psi.WorkingDirectory = Path.GetDirectoryName(phExe);
                psi.UseShellExecute = true;
                Process.Start(psi);
                AppendLog("已拉起 PerfHUD：" + phExe);
                Thread.Sleep(800);
                RefreshStatus();
            }
            catch (Exception ex) { AppendLog("启动 PerfHUD 失败：" + ex.Message); }
        }

        void StopPerfHud()
        {
            List<Process> procs = FindProcs("PerfHUD");
            foreach (Process p in procs)
                StopOwnProcessGracefully(p, true);
            DisposeAll(procs);
            AppendLog("已停止 PerfHUD（已先请求保存并优雅退出；HWiNFO / RTSS 保持运行）。");
            RefreshStatus();
        }

        void OpenFolder()
        {
            try
            {
                if (!Directory.Exists(dest)) { Directory.CreateDirectory(dest); }
                Process.Start("explorer.exe", "\"" + dest + "\"");
            }
            catch { }
        }

        void OpenLog()
        {
            string logPath = Path.Combine(dest, "PerfHUD\\perfhud.log");
            if (!File.Exists(logPath)) { MessageBox.Show("还没有运行日志，请先启动 PerfHUD。", "PerfHUD 启动台", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            try { Process.Start("notepad.exe", "\"" + logPath + "\""); } catch { }
        }

        void DeleteLog()
        {
            string logPath = Path.Combine(dest, "PerfHUD\\perfhud.log");
            if (!File.Exists(logPath)) { AppendLog("还没有运行日志可删除。"); return; }
            if (MessageBox.Show("确定删除 PerfHUD 运行日志吗？\r\n" + logPath, "删除日志",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                File.Delete(logPath);
                AppendLog("运行日志已删除：" + logPath);
            }
            catch (Exception ex)
            {
                AppendLog("删除日志失败：" + ex.Message);
                MessageBox.Show("删除日志失败：\r\n" + ex.Message, "PerfHUD 启动台", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void DoUninstall()
        {
            if (MessageBox.Show("确定卸载 PerfHUD 吗？\r\n会优雅停止安装目录下的 PerfHUD / HWiNFO / RTSS，并只删除 " + dest + " 下 PerfHUD、HWiNFO、RTSS 三个子目录及安装文件；目录里的其他文件不会删除。",
                "卸载确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            busy = true;
            try
            {
                StopProcsUnderDest(new string[] { "PerfHUD", "HWiNFO64", "RTSS", "RTSSHooksLoader", "RTSSHooksLoader64" });
                Thread.Sleep(500);
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                    {
                        if (k != null) k.DeleteValue("PerfHUD", false);
                    }
                }
                catch { }
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\PerfHUD", true))
                    {
                        if (k != null) k.DeleteValue("InstallDir", false);
                    }
                    Registry.CurrentUser.DeleteSubKeyTree(@"Software\PerfHUD", false);
                }
                catch { }
                string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "PerfHUD.lnk");
                try { if (File.Exists(lnk)) File.Delete(lnk); } catch { }
                // v2.79: 绝不递归删除整个安装目录，只删除 PerfHUD 自己部署的目录/文件，避免误删用户同目录其他文件
                if (Directory.Exists(dest) && !srcDir.Equals(dest, StringComparison.OrdinalIgnoreCase))
                {
                    foreach (string sub in new string[] { "PerfHUD", "HWiNFO", "RTSS" })
                    {
                        try
                        {
                            string sp = Path.Combine(dest, sub);
                            if (Directory.Exists(sp)) Directory.Delete(sp, true);
                        }
                        catch { }
                    }
                    foreach (string doc in new string[] { "README_完整版.txt", "config.template.json", "uninstall.ps1", "卸载.cmd", "install.ps1", "安装.cmd",
                        Path.GetFileName(Application.ExecutablePath), "PerfHUDLauncher.exe" })
                    {
                        try
                        {
                            string fp = Path.Combine(dest, doc);
                            if (File.Exists(fp)) File.Delete(fp);
                        }
                        catch { }
                    }
                    try
                    {
                        if (Directory.Exists(dest) && Directory.GetFileSystemEntries(dest).Length == 0) Directory.Delete(dest, false);
                    }
                    catch { }
                }
                AppendLog("卸载完成（仅删除 PerfHUD 相关文件，安装目录中的其他文件已保留）。");
            }
            catch (Exception ex) { AppendLog("卸载时出现问题：" + ex.Message); }
            finally { busy = false; RefreshStatus(); }
        }
    }
}
