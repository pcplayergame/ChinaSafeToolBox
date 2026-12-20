using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PlayFunFileCleanTool
{
    // 进程信息项
    public class ProcessItem
    {
        public int PID { get; set; }
        public string Name { get; set; }
        public long Memory { get; set; }     // 工作集字节数
        public bool IsChecked { get; set; }
        public bool Protected { get; set; }  // 是否系统保护进程

        public string DisplayText
        {
            get
            {
                string tag = Protected ? "[系统保护]" : "";
                return string.Format("{0} {1,-30} PID:{2,-8} 内存:{3}",
                    tag, Name, PID, FileItem.FormatSize(Memory));
            }
        }
    }

    // 内存清理：安全释放进程工作集 + 清空剪贴板，禁止结束进程
    public class MemoryCleanForm : ScalableForm
    {
        private List<ProcessItem> _items = new List<ProcessItem>();
        private CheckedListBox checkedList;
        private Label lblInfo;
        private GradientButton btnScan, btnRelease, btnClearClipboard, btnSelectAll, btnUnselectAll, btnBack;

        // 系统核心进程白名单：自动跳过，不能释放
        private static readonly HashSet<string> ProtectedProcesses =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "svchost", "explorer", "ntoskrnl", "system", "smss", "csrss",
                "wininit", "winlogon", "services", "lsass", "lsm", "dwm",
                "fontdrvhost", "sihost", "taskhostw", "ctfmon", "RuntimeBroker",
                "SearchIndexer", "SearchProtocolHost", "SearchFilterHost",
                "Memory Compression", "Registry", "fontdrvhost.exe",
                "nvcontainer", "nvdisplay.container", "nvvsvc", "nvvsvc64"
            };

        [DllImport("psapi.dll")]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        [DllImport("kernel32.dll")]
        private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, int dwMinSize, int dwMaxSize);

        public MemoryCleanForm()
        {
            this.Text = "内存清理 - 华夏铁卫工具箱";
            this.Size = new Size(720, 560);
            this.StartPosition = FormStartPosition.CenterScreen;
            try
            {
                var appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) this.Icon = appIcon;
            }
            catch { }

            lblInfo = new Label();
            lblInfo.ForeColor = Color.White;
            lblInfo.Font = new Font("微软雅黑", 10);
            lblInfo.Location = new Point(20, 15);
            lblInfo.Size = new Size(660, 25);
            lblInfo.Text = "点击\"扫描\"查看进程内存占用。本模块仅释放进程工作集，不会结束任何进程。";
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

            btnRelease = MakeButton("释放选中内存", 370, 465, Color.FromArgb(200, 70, 70), Color.FromArgb(130, 30, 30));
            btnRelease.Click += BtnRelease_Click;
            this.Controls.Add(btnRelease);

            btnClearClipboard = MakeButton("清空剪贴板", 490, 465, Color.FromArgb(230, 160, 40), Color.FromArgb(180, 110, 20));
            btnClearClipboard.Click += (s, e) =>
            {
                try
                {
                    Clipboard.Clear();
                    MessageBox.Show("剪贴板已清空。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("清空剪贴板失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            this.Controls.Add(btnClearClipboard);

            btnBack = MakeButton("返回", 600, 465, Color.FromArgb(90, 110, 150), Color.FromArgb(50, 60, 90));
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

        private bool IsProtected(string name)
        {
            if (string.IsNullOrEmpty(name)) return true;
            string n = name.ToLowerInvariant();
            if (ProtectedProcesses.Contains(n)) return true;
            // 系统关键进程前缀
            if (n.StartsWith("svchost") || n.StartsWith("system") ||
                n.StartsWith("smss") || n.StartsWith("csrss") || n.StartsWith("wininit") ||
                n.StartsWith("winlogon") || n.StartsWith("services") || n.StartsWith("lsass"))
                return true;
            return false;
        }

        private void BtnScan_Click(object sender, EventArgs e)
        {
            btnScan.Enabled = false;
            lblInfo.Text = "正在扫描进程，请稍候...";
            Application.DoEvents();

            _items = new List<ProcessItem>();
            try
            {
                var processes = Process.GetProcesses();
                foreach (var p in processes)
                {
                    try
                    {
                        string name = p.ProcessName;
                        bool protectedProc = IsProtected(name);
                        _items.Add(new ProcessItem
                        {
                            PID = p.Id,
                            Name = name,
                            Memory = p.WorkingSet64,
                            Protected = protectedProc
                        });
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("扫描进程失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            _items.Sort((a, b) => b.Memory.CompareTo(a.Memory));

            checkedList.Items.Clear();
            foreach (var item in _items)
            {
                checkedList.Items.Add(item.DisplayText, false);
            }

            long total = 0;
            foreach (var it in _items) total += it.Memory;
            lblInfo.Text = string.Format("扫描完成，共 {0} 个进程，占用内存合计 {1}。系统保护进程已自动跳过。",
                _items.Count, FileItem.FormatSize(total));
            btnScan.Enabled = true;
        }

        private void SetAllChecked(bool check)
        {
            for (int i = 0; i < checkedList.Items.Count; i++)
            {
                // 保护进程不可勾选
                if (i < _items.Count && _items[i].Protected) continue;
                checkedList.SetItemChecked(i, check);
            }
        }

        private void BtnRelease_Click(object sender, EventArgs e)
        {
            var selected = new List<ProcessItem>();
            for (int i = 0; i < checkedList.Items.Count; i++)
            {
                if (checkedList.GetItemChecked(i) && i < _items.Count)
                    selected.Add(_items[i]);
            }

            if (selected.Count == 0)
            {
                MessageBox.Show("请先勾选要释放内存的进程！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var dr = MessageBox.Show(
                string.Format("确认释放选中的 {0} 个进程的工作集吗？\n\n注意：此操作不会结束进程，仅将内存页换出到页面文件，\n可能导致相关程序短暂卡顿。", selected.Count),
                "确认释放", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (dr != DialogResult.Yes) return;

            int success = 0;
            int skipped = 0;
            var results = new List<string>();

            foreach (var item in selected)
            {
                if (item.Protected)
                {
                    skipped++;
                    results.Add("[系统保护-跳过] " + item.Name + " (PID:" + item.PID + ")");
                    continue;
                }

                try
                {
                    var p = Process.GetProcessById(item.PID);
                    // 先尝试 EmptyWorkingSet，失败则用 SetProcessWorkingSetSize
                    bool ok = EmptyWorkingSet(p.Handle);
                    if (!ok)
                    {
                        ok = SetProcessWorkingSetSize(p.Handle, -1, -1);
                    }
                    if (ok)
                    {
                        success++;
                        results.Add("[释放成功] " + item.Name + " (PID:" + item.PID + ")");
                    }
                    else
                    {
                        skipped++;
                        results.Add("[释放失败] " + item.Name + " (PID:" + item.PID + ")");
                    }
                }
                catch (Exception ex)
                {
                    skipped++;
                    results.Add("[释放失败] " + item.Name + " (PID:" + item.PID + ") - " + ex.Message);
                }
            }

            // 分类展示结果
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(string.Format("释放成功：{0} 个", success));
            sb.AppendLine(string.Format("跳过/失败：{0} 个", skipped));
            sb.AppendLine();
            foreach (var r in results)
                sb.AppendLine(r);

            MessageBox.Show(sb.ToString(), "内存释放结果", MessageBoxButtons.OK, MessageBoxIcon.Information);

            // 重新扫描更新内存占用
            BtnScan_Click(null, null);
        }
    }
}
