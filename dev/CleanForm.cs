using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace PlayFunFileCleanTool
{
    public class CleanForm : ScalableForm
    {
        private CleanType _type;
        private List<FileItem> _items = new List<FileItem>();
        private CheckedListBox checkedList;
        private Label lblInfo;
        private GradientButton btnScan, btnDelete, btnSelectAll, btnUnselectAll, btnBack;
        private bool _previewOnly; // 仅预览模式（系统更新补丁、系统打开文件）

        public CleanForm(CleanType type)
        {
            _type = type;
            this.Text = GetTypeName() + " - 华夏铁卫工具箱";
            this.Size = new Size(720, 560);
            this.StartPosition = FormStartPosition.CenterScreen;
            try
            {
                var appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) this.Icon = appIcon;
            }
            catch { }

            // 系统更新补丁、系统保存的打开文件：仅预览，不允许删除
            _previewOnly = (_type == CleanType.SystemUpdate || _type == CleanType.SystemOpenFile);

            lblInfo = new Label();
            lblInfo.ForeColor = Color.White;
            lblInfo.Font = new Font("微软雅黑", 10);
            lblInfo.Location = new Point(20, 15);
            lblInfo.Size = new Size(660, 25);
            lblInfo.Text = _previewOnly
                ? "此模块为只读预览模式，仅展示扫描结果，不提供删除功能。"
                : "请点击\"扫描\"按钮，检测完成后勾选要删除的文件。";
            lblInfo.BackColor = Color.Transparent;
            this.Controls.Add(lblInfo);

            checkedList = new CheckedListBox();
            checkedList.Location = new Point(20, 50);
            checkedList.Size = new Size(660, 400);
            checkedList.BackColor = Color.FromArgb(30, 40, 70);
            checkedList.ForeColor = Color.White;
            checkedList.HorizontalScrollbar = true;
            this.Controls.Add(checkedList);

            btnScan = MakeButton("扫描", 20, 465, Color.FromArgb(60, 130, 220), Color.FromArgb(30, 70, 160));
            btnScan.Click += BtnScan_Click;
            this.Controls.Add(btnScan);

            btnSelectAll = MakeButton("全选", 130, 465, Color.FromArgb(90, 110, 150), Color.FromArgb(50, 60, 90));
            btnSelectAll.Click += (s, e) => SetAllChecked(true);
            this.Controls.Add(btnSelectAll);

            btnUnselectAll = MakeButton("全不选", 240, 465, Color.FromArgb(90, 110, 150), Color.FromArgb(50, 60, 90));
            btnUnselectAll.Click += (s, e) => SetAllChecked(false);
            this.Controls.Add(btnUnselectAll);

            btnDelete = MakeButton(_previewOnly ? "仅预览" : "删除选中", 370, 465,
                _previewOnly ? Color.FromArgb(120, 120, 120) : Color.FromArgb(200, 70, 70),
                _previewOnly ? Color.FromArgb(80, 80, 80) : Color.FromArgb(130, 30, 30));
            btnDelete.Enabled = !_previewOnly;
            btnDelete.Click += BtnDelete_Click;
            this.Controls.Add(btnDelete);

            btnBack = MakeButton("返回", 490, 465, Color.FromArgb(90, 110, 150), Color.FromArgb(50, 60, 90));
            btnBack.Click += (s, e) => this.Close();
            this.Controls.Add(btnBack);
        }

        private GradientButton MakeButton(string text, int x, int y, Color a, Color b)
        {
            var btn = new GradientButton();
            btn.Text = text;
            btn.Font = new Font("微软雅黑", 10);
            btn.Location = new Point(x, y);
            btn.Size = new Size(100, 35);
            btn.ColorA = a;
            btn.ColorB = b;
            btn.ForeColor = Color.White;
            btn.Cursor = Cursors.Hand;
            return btn;
        }

        private string GetTypeName()
        {
            switch (_type)
            {
                case CleanType.UserTemp: return "用户临时文件";
                case CleanType.SystemTemp: return "系统临时文件";
                case CleanType.BigFile: return "大文件清理";
                case CleanType.SystemUpdate: return "系统更新补丁";
                case CleanType.Download: return "下载文件";
                case CleanType.SystemOpenFile: return "系统保存的打开文件";
                case CleanType.RecycleBin: return "回收站清空";
                case CleanType.BrowserCache: return "浏览器缓存";
                case CleanType.LogFiles: return "日志文件";
                case CleanType.ThumbnailCache: return "缩略图缓存";
                default: return "未知";
            }
        }

        private void BtnScan_Click(object sender, EventArgs e)
        {
            btnScan.Enabled = false;
            lblInfo.Text = "正在扫描，请稍候...";
            Application.DoEvents();

            _items = Cleaner.Scan(_type);
            checkedList.Items.Clear();
            foreach (var item in _items)
            {
                checkedList.Items.Add(item.DisplayText, false);
            }

            long total;
            bool ok = Cleaner.TrySum(_items, out total);
            string sizeStr = FileItem.FormatSize(total);
            if (!ok) sizeStr += "（已溢出）";

            lblInfo.Text = string.Format("扫描完成，共 {0} 个文件，合计 {1}。", _items.Count, sizeStr)
                + (_previewOnly ? "（仅预览，不可删除）" : "请勾选要删除的文件。");

            // 下载文件：风险提示
            if (_type == CleanType.Download && _items.Count > 0)
            {
                MessageBox.Show(
                    "下载目录可能包含您主动下载的安装包、文档、压缩包等重要文件。\n\n" +
                    "请仔细确认勾选的文件是否确实不需要保留，\n" +
                    "特别是 .exe、.msi、.zip、.rar、.7z 等安装包/压缩包，\n" +
                    "删除后将无法恢复！",
                    "风险提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            btnScan.Enabled = true;
        }

        private void SetAllChecked(bool check)
        {
            for (int i = 0; i < checkedList.Items.Count; i++)
                checkedList.SetItemChecked(i, check);
        }

        // 将跳过项按原因分类汇总，避免大量日志刷屏
        private static string BuildBlockedSummary(List<string> blocked)
        {
            if (blocked.Count == 0) return null;
            var categories = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            string[] keys = { "黑名单", "已保护", "无权限", "占用" };
            foreach (var k in keys) categories[k] = new List<string>();
            categories["其他"] = new List<string>();

            foreach (var msg in blocked)
            {
                string cat = "其他";
                foreach (var k in keys)
                {
                    if (msg.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        cat = k;
                        break;
                    }
                }
                categories[cat].Add(msg);
            }

            var sb = new System.Text.StringBuilder();
            int total = 0;
            foreach (var kv in categories)
            {
                if (kv.Value.Count == 0) continue;
                total += kv.Value.Count;
                sb.AppendLine(string.Format("\n【{0}】 {1} 个：", kv.Key, kv.Value.Count));
                int show = Math.Min(kv.Value.Count, 5);
                for (int i = 0; i < show; i++)
                    sb.AppendLine("  " + kv.Value[i]);
                if (kv.Value.Count > show)
                    sb.AppendLine(string.Format("  …（其余 {0} 条已省略）", kv.Value.Count - show));
            }
            if (total == 0) return null;
            return string.Format("{0} 个文件被安全机制跳过：", total) + sb.ToString();
        }

        private static string JoinMessages(List<string> messages, int max = 15)
        {
            if (messages.Count <= max) return string.Join("\n", messages);
            return string.Join("\n", messages.GetRange(0, max))
                + string.Format("\n…（其余 {0} 条已省略）", messages.Count - max);
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (_previewOnly)
            {
                MessageBox.Show("此模块为只读预览模式，不提供删除功能。", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int selected = 0;
            for (int i = 0; i < checkedList.Items.Count; i++)
            {
                bool chk = checkedList.GetItemChecked(i);
                if (i < _items.Count) _items[i].IsChecked = chk;
                if (chk) selected++;
            }

            if (selected == 0)
            {
                MessageBox.Show("请先勾选要删除的文件！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var dr = MessageBox.Show(
                string.Format("确认删除选中的 {0} 个文件吗？此操作不可恢复！", selected),
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (dr != DialogResult.Yes) return;

            var errors = new List<string>();
            var blocked = new List<string>();
            int deleted = 0;

            bool useCmd = false;
            if (Cleaner.IsLargeBatch(_items))
            {
                long totalSize;
                Cleaner.TrySum(_items, out totalSize);
                var cmdDr = MessageBox.Show(
                    string.Format("选中文件体积过大/过多（{0} 个文件，合计 {1}），\n在较低配置处理器上可能导致程序长时间无响应。\n\n是否使用命令行模式批量删除？\n（将自动获取文件所有权后强制删除，速度更快；路径黑名单、TrustedInstaller 文件及被占用文件仍会跳过）",
                        selected, FileItem.FormatSize(totalSize)),
                    "文件过多/过大", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                useCmd = (cmdDr == DialogResult.Yes);
            }

            if (useCmd)
            {
                lblInfo.Text = "正在使用命令行批量删除，请稍候...";
                Application.DoEvents();
                deleted = Cleaner.DeleteByCommandLine(_items,
                    err => errors.Add(err), msg => blocked.Add(msg));
            }
            else
            {
                deleted = Cleaner.DeleteSelected(_items,
                    err => errors.Add(err), msg => blocked.Add(msg));
            }

            for (int i = checkedList.Items.Count - 1; i >= 0; i--)
            {
                if (i < _items.Count && _items[i].IsChecked)
                {
                    checkedList.Items.RemoveAt(i);
                    _items.RemoveAt(i);
                }
            }

            string resultMsg = string.Format("已成功删除 {0} 个文件。", deleted);
            string blockedSummary = BuildBlockedSummary(blocked);
            if (!string.IsNullOrEmpty(blockedSummary))
                resultMsg += "\n\n" + blockedSummary;
            if (errors.Count > 0)
            {
                resultMsg += string.Format("\n\n{0} 个文件删除失败：\n", errors.Count)
                    + JoinMessages(errors);
            }
            MessageBox.Show(resultMsg, "清理结果", MessageBoxButtons.OK, MessageBoxIcon.Information);

            // 回收站清空后：检测回收站状态，损坏时给出提示与修复命令
            if (_type == CleanType.RecycleBin)
            {
                CheckRecycleBinHealth();
            }

            long total;
            Cleaner.TrySum(_items, out total);
            lblInfo.Text = string.Format("剩余 {0} 个文件，合计 {1}。", _items.Count, FileItem.FormatSize(total));
        }

        // 回收站清空后检测回收站是否损坏
        private void CheckRecycleBinHealth()
        {
            try
            {
                bool corrupted = false;
                var drives = DriveInfo.GetDrives();
                foreach (var drive in drives)
                {
                    if (drive.DriveType != DriveType.Fixed) continue;
                    string recycleDir = Path.Combine(drive.RootDirectory.FullName, "$Recycle.Bin");
                    if (!Directory.Exists(recycleDir)) continue;
                    try
                    {
                        // 尝试枚举回收站内容，若异常则视为损坏
                        var entries = Directory.GetFileSystemEntries(recycleDir);
                        if (entries.Length == 0) continue;
                        // 非空但无法正常访问子项 → 可能损坏
                        try
                        {
                            foreach (var sub in Directory.GetDirectories(recycleDir))
                            {
                                Directory.GetFileSystemEntries(sub);
                            }
                        }
                        catch { corrupted = true; break; }
                    }
                    catch { corrupted = true; break; }
                }

                if (corrupted)
                {
                    MessageBox.Show(
                        "检测到回收站可能已损坏！\n\n" +
                        "建议按以下步骤修复：\n" +
                        "1. 以管理员身份打开命令提示符（CMD）\n" +
                        "2. 依次执行以下命令：\n\n" +
                        "   rd /s /q C:\\$Recycle.Bin\n" +
                        "   （对其他盘符同样执行，如 D:\\$Recycle.Bin）\n\n" +
                        "3. 重启资源管理器或重启电脑，系统将自动重建回收站。",
                        "回收站损坏提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch { }
        }
    }
}
