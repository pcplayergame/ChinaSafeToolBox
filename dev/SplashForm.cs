using System;
using System.Drawing;
using System.Windows.Forms;

namespace PlayFunFileCleanTool
{
    public class SplashForm : ScalableForm
    {
        private PictureBox picIcon;
        private Label lblAppName;
        private Label lblTitle;
        private Label lblStatus;
        private ProgressBar progressBar;
        private Timer timer;
        private int step = 0;

        public SplashForm()
        {
            this.Text = "华夏铁卫工具箱";
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(420, 220);
            this.BackColor = Color.FromArgb(30, 30, 50);
            this.TopMost = true;

            // 左上角图标 + 软件名称
            picIcon = new PictureBox();
            picIcon.Location = new Point(15, 12);
            picIcon.Size = new Size(28, 28);
            picIcon.SizeMode = PictureBoxSizeMode.StretchImage;
            try
            {
                var appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null)
                {
                    picIcon.Image = appIcon.ToBitmap();
                    this.Icon = appIcon;
                }
            }
            catch { }
            this.Controls.Add(picIcon);

            lblAppName = new Label();
            lblAppName.Text = "华夏铁卫工具箱";
            lblAppName.ForeColor = Color.White;
            lblAppName.Font = new Font("微软雅黑", 11, FontStyle.Bold);
            lblAppName.AutoSize = true;
            lblAppName.Location = new Point(50, 16);
            lblAppName.BackColor = Color.Transparent;
            this.Controls.Add(lblAppName);

            lblTitle = new Label();
            lblTitle.Text = "华夏铁卫工具箱";
            lblTitle.ForeColor = Color.White;
            lblTitle.Font = new Font("微软雅黑", 16, FontStyle.Bold);
            lblTitle.AutoSize = false;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            lblTitle.Location = new Point(0, 50);
            lblTitle.Size = new Size(420, 40);
            lblTitle.BackColor = Color.Transparent;
            this.Controls.Add(lblTitle);

            lblStatus = new Label();
            lblStatus.Text = "正在准备...";
            lblStatus.ForeColor = Color.LightGray;
            lblStatus.Font = new Font("微软雅黑", 10);
            lblStatus.AutoSize = false;
            lblStatus.TextAlign = ContentAlignment.MiddleCenter;
            lblStatus.Location = new Point(0, 120);
            lblStatus.Size = new Size(420, 25);
            lblStatus.BackColor = Color.Transparent;
            this.Controls.Add(lblStatus);

            progressBar = new ProgressBar();
            progressBar.Location = new Point(40, 160);
            progressBar.Size = new Size(340, 18);
            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.Maximum = 100;
            this.Controls.Add(progressBar);

            timer = new Timer();
            timer.Interval = 40;
            timer.Tick += Timer_Tick;
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            step += 2;
            progressBar.Value = Math.Min(step, 100);
            if (step >= 100)
            {
                timer.Stop();
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            timer.Start();
        }
    }
}
