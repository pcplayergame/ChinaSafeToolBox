using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace PlayFunFileCleanTool
{
    public class MainForm : ScalableForm
    {
        private CheckBox chkBackground;
        private CheckBox chkAutoStart;
        private Label lblStatus;
        private bool _backgroundMode;

        public MainForm(bool backgroundMode = false)
        {
            _backgroundMode = backgroundMode;
            this.Text = "华夏铁卫1.0 - 主菜单";
            this.Size = new Size(560, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(500, 560);
            try
            {
                var appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) this.Icon = appIcon;
            }
            catch { }

            // 初始化后台巡检与托盘
            BackgroundCleaner.Initialize(this);
            this.Resize += MainForm_Resize;
            this.FormClosing += MainForm_FormClosing;
            this.Load += MainForm_Load;

            // 顶部品牌区
            var pic = new PictureBox();
            pic.Location = new Point(28, 18);
            pic.Size = new Size(52, 52);
            pic.SizeMode = PictureBoxSizeMode.StretchImage;
            try
            {
                var appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) pic.Image = appIcon.ToBitmap();
            }
            catch { }
            pic.BackColor = Color.Transparent;
            this.Controls.Add(pic);

            var title = new Label();
            title.Text = "华夏铁卫1.0";
            title.ForeColor = Color.White;
            title.Font = new Font("微软雅黑", 17, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(92, 18);
            title.BackColor = Color.Transparent;
            this.Controls.Add(title);

            var slogan = new Label();
            slogan.Text = "追求美好品质";
            slogan.ForeColor = Color.FromArgb(196, 212, 240);
            slogan.Font = new Font("微软雅黑", 9);
            slogan.AutoSize = true;
            slogan.Location = new Point(95, 48);
            slogan.BackColor = Color.Transparent;
            this.Controls.Add(slogan);

            var divider = new Panel();
            divider.Location = new Point(28, 82);
            divider.Size = new Size(504, 1);
            divider.BackColor = Color.FromArgb(90, 120, 180);
            this.Controls.Add(divider);

            // 功能入口（磁贴）
            AddTile("文件清理", "选择类型，预览后再删除", "clean",
                    Color.FromArgb(64, 132, 235), Color.FromArgb(38, 86, 178), 96,
                    delegate { OpenChild(new CleanCenterForm()); });

            AddTile("内存清理", "查看并释放可回收的内存", "memory",
                    Color.FromArgb(126, 96, 220), Color.FromArgb(78, 56, 160), 180,
                    delegate { OpenChild(new MemoryCleanForm()); });

            AddTile("银狐病毒检测", "按进程名 + 自启动 / 占用判定", "virus",
                    Color.FromArgb(214, 72, 72), Color.FromArgb(150, 36, 36), 264,
                    delegate { OpenChild(new VirusCleanForm(CleanType.SilverFoxVirus)); });

            AddTile("待确认文件列表", "后台巡检发现、等你确认的文件", "pending",
                    Color.FromArgb(226, 158, 46), Color.FromArgb(176, 110, 20), 348,
                    delegate
                    {
                        var pending = new PendingForm();
                        this.Hide();
                        pending.ShowDialog();
                        this.Show();
                        UpdateStatusLabel();
                    });

            // 开关
            chkBackground = new CheckBox();
            chkBackground.Text = "  开启后台定时巡检（每 60 分钟汇总一次临时文件）";
            chkBackground.Font = new Font("微软雅黑", 9);
            chkBackground.ForeColor = Color.White;
            chkBackground.BackColor = Color.Transparent;
            chkBackground.Location = new Point(30, 440);
            chkBackground.Size = new Size(400, 24);
            chkBackground.Checked = BackgroundCleaner.Enabled;
            chkBackground.CheckedChanged += (s, e) =>
            {
                BackgroundCleaner.Enabled = chkBackground.Checked;
                UpdateStatusLabel();
            };
            this.Controls.Add(chkBackground);

            chkAutoStart = new CheckBox();
            chkAutoStart.Text = "  开机自动启动（进入后台托盘模式）";
            chkAutoStart.Font = new Font("微软雅黑", 9);
            chkAutoStart.ForeColor = Color.White;
            chkAutoStart.BackColor = Color.Transparent;
            chkAutoStart.Location = new Point(30, 466);
            chkAutoStart.Size = new Size(400, 24);
            chkAutoStart.Checked = BackgroundCleaner.IsAutoStartEnabled;
            chkAutoStart.CheckedChanged += (s, e) =>
            {
                BackgroundCleaner.SetAutoStart(chkAutoStart.Checked);
                UpdateStatusLabel();
            };
            this.Controls.Add(chkAutoStart);

            // 状态
            lblStatus = new Label();
            lblStatus.ForeColor = Color.FromArgb(196, 212, 240);
            lblStatus.Font = new Font("微软雅黑", 8.5f);
            lblStatus.Location = new Point(30, 494);
            lblStatus.Size = new Size(440, 20);
            lblStatus.BackColor = Color.Transparent;
            this.Controls.Add(lblStatus);
            UpdateStatusLabel();

            // 退出：默认留在后台
            var btnExit = new GradientButton();
            btnExit.Text = "退出（留在后台）";
            btnExit.Font = new Font("微软雅黑", 9);
            btnExit.Location = new Point(180, 520);
            btnExit.Size = new Size(200, 34);
            btnExit.ColorA = Color.FromArgb(92, 110, 146);
            btnExit.ColorB = Color.FromArgb(54, 66, 96);
            btnExit.ForeColor = Color.White;
            btnExit.Cursor = Cursors.Hand;
            btnExit.Click += (s, e) => ExitToTray();
            this.Controls.Add(btnExit);

            var tip = new Label();
            tip.Text = "彻底退出请右键托盘图标 → 退出程序";
            tip.ForeColor = Color.FromArgb(160, 176, 204);
            tip.Font = new Font("微软雅黑", 8);
            tip.AutoSize = false;
            tip.TextAlign = ContentAlignment.MiddleCenter;
            tip.Location = new Point(120, 558);
            tip.Size = new Size(320, 18);
            tip.BackColor = Color.Transparent;
            this.Controls.Add(tip);
        }

        private void AddTile(string text, string detail, string iconKind, Color a, Color b, int y, EventHandler onClick)
        {
            var tile = new TileButton();
            tile.Text = text;
            tile.Detail = detail;
            tile.Icon = IconFactory.Create(iconKind, a, b, 44);
            tile.Accent = a;
            tile.Location = new Point(28, y);
            tile.Size = new Size(504, 76);
            tile.Click += onClick;
            this.Controls.Add(tile);
        }

        private void OpenChild(Form form)
        {
            this.Hide();
            form.ShowDialog();
            this.Show();
            UpdateStatusLabel();
        }

        // 退出按钮：默认留在后台继续巡检
        private void ExitToTray()
        {
            if (!BackgroundCleaner.Enabled)
            {
                BackgroundCleaner.Enabled = true;
                chkBackground.Checked = true;
            }
            this.WindowState = FormWindowState.Minimized;
            BackgroundCleaner.HideToTray(this);
            this.ShowInTaskbar = false;
            UpdateStatusLabel();
        }

        // 背景图上加一层深色蒙版，保证文字与勾选项清晰
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var b = new SolidBrush(Color.FromArgb(130, 6, 14, 34)))
                e.Graphics.FillRectangle(b, ClientRectangle);
            using (var b = new SolidBrush(Color.FromArgb(90, 4, 10, 26)))
                e.Graphics.FillRectangle(b, new Rectangle(0, Height - 180, Width, 180));
        }

        private void UpdateStatusLabel()
        {
            int pending = PendingList.Count;
            lblStatus.Text = string.Format("待确认 {0} 项　巡检 {1}　自启 {2}　·　退出后仍在后台运行",
                pending,
                BackgroundCleaner.Enabled ? "开" : "关",
                BackgroundCleaner.IsAutoStartEnabled ? "开" : "关");
            BackgroundCleaner.RefreshMenuStates();
        }

        // 后台模式（开机自启入口）：加载后立即隐藏到托盘并开启后台巡检
        private void MainForm_Load(object sender, EventArgs e)
        {
            if (_backgroundMode)
            {
                BackgroundCleaner.Enabled = true;
                this.WindowState = FormWindowState.Minimized;
                this.Hide();
                BackgroundCleaner.HideToTray(this);
                this.ShowInTaskbar = false;
            }
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            // 最小化时：若后台巡检开启，隐藏到托盘
            if (this.WindowState == FormWindowState.Minimized && BackgroundCleaner.Enabled)
            {
                BackgroundCleaner.HideToTray(this);
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // 点右上角关闭：默认留在后台，而不是直接退出
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                ExitToTray();
                return;
            }
            BackgroundCleaner.ShowTray(false);
        }
    }
}
