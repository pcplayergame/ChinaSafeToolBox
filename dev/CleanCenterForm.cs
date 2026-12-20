using System;
using System.Drawing;
using System.Windows.Forms;

namespace PlayFunFileCleanTool
{
    // 文件清理中心：主界面点“文件清理”进入，在这里选择清理类型
    public class CleanCenterForm : ScalableForm
    {
        public CleanCenterForm()
        {
            this.Text = "文件清理 - 华夏铁卫工具箱";
            this.Size = new Size(560, 720);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(480, 600);
            try
            {
                var appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) this.Icon = appIcon;
            }
            catch { }

            var title = new Label();
            title.Text = "文件清理";
            title.ForeColor = Color.White;
            title.Font = new Font("微软雅黑", 18, FontStyle.Bold);
            title.AutoSize = false;
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.Location = new Point(0, 14);
            title.Size = new Size(560, 34);
            title.BackColor = Color.Transparent;
            this.Controls.Add(title);

            var sub = new Label();
            sub.Text = "选择要清理的项目，进入后可预览清单再确认删除";
            sub.ForeColor = Color.FromArgb(200, 214, 240);
            sub.Font = new Font("微软雅黑", 9);
            sub.AutoSize = false;
            sub.TextAlign = ContentAlignment.MiddleCenter;
            sub.Location = new Point(0, 48);
            sub.Size = new Size(560, 22);
            sub.BackColor = Color.Transparent;
            this.Controls.Add(sub);

            var panel = new Panel();
            panel.Location = new Point(20, 78);
            panel.Size = new Size(520, 580);
            panel.BackColor = Color.Transparent;
            panel.AutoScroll = true;
            this.Controls.Add(panel);

            int y = 0;
            Add(panel, "用户临时文件", "当前用户的临时目录，可安全清空", CleanType.UserTemp, ref y);
            Add(panel, "系统临时文件", "Windows\\Temp 下的临时文件", CleanType.SystemTemp, ref y);
            Add(panel, "大文件清理", "扫描 100MB 以上的大文件", CleanType.BigFile, ref y);
            Add(panel, "系统更新补丁", "更新完成后残留的安装包缓存", CleanType.SystemUpdate, ref y);
            Add(panel, "下载文件", "下载目录里的文件清单", CleanType.Download, ref y);
            Add(panel, "系统保存的打开文件", "最近打开文档的痕迹记录", CleanType.SystemOpenFile, ref y);
            Add(panel, "回收站清空", "清空回收站里已删除的文件", CleanType.RecycleBin, ref y);
            Add(panel, "浏览器缓存", "各浏览器缓存目录", CleanType.BrowserCache, ref y);
            Add(panel, "日志文件", "系统和软件产生的日志", CleanType.LogFiles, ref y);
            Add(panel, "缩略图缓存", "图片预览缓存，删除后自动重建", CleanType.ThumbnailCache, ref y);

            var btnBack = new GradientButton();
            btnBack.Text = "返回";
            btnBack.Font = new Font("微软雅黑", 10);
            btnBack.Location = new Point(230, 668);
            btnBack.Size = new Size(100, 34);
            btnBack.ColorA = Color.FromArgb(90, 110, 150);
            btnBack.ColorB = Color.FromArgb(50, 60, 90);
            btnBack.ForeColor = Color.White;
            btnBack.Cursor = Cursors.Hand;
            btnBack.Click += (s, e) => this.Close();
            this.Controls.Add(btnBack);
        }

        private void Add(Panel host, string text, string detail, CleanType type, ref int y)
        {
            var tile = new TileButton();
            tile.Text = text;
            tile.Detail = detail;
            tile.Icon = IconFactory.Create("clean", Color.FromArgb(64, 132, 235), Color.FromArgb(38, 86, 178), 44);
            tile.Location = new Point(6, y);
            tile.Size = new Size(490, 60);
            tile.Accent = Color.FromArgb(64, 132, 235);
            tile.Click += (s, e) =>
            {
                var form = new CleanForm(type);
                this.Hide();
                form.ShowDialog();
                this.Show();
            };
            host.Controls.Add(tile);
            y += 66;
        }
    }
}
