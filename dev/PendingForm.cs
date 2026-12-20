using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace PlayFunFileCleanTool
{
    // 待确认文件页面：展示后台巡检发现的可疑文件，用户手动确认删除或忽略
    public class PendingForm : ScalableForm
    {
        private List<PendingItem> _items = new List<PendingItem>();
        private CheckedListBox checkedList;
        private Label lblInfo;
        private GradientButton btnDelete, btnIgnore, btnSelectAll, btnUnselectAll, btnRefresh, btnBack;

        public PendingForm()
        {
            this.Text = "待确认文件列表 - 华夏铁卫工具箱";
            this.Size = new Size(760, 560);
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
            lblInfo.Size = new Size(700, 25);
            lblInfo.Text = "以下是后台巡检发现的可疑文件，请确认是否需要删除。";
            lblInfo.BackColor = Color.Transparent;
            this.Controls.Add(lblInfo);

            checkedList = new CheckedListBox();
            checkedList.Location = new Point(20, 50);
            checkedList.Size = new Size(700, 400);
            checkedList.BackColor = Color.FromArgb(30, 40, 70);
            checkedList.ForeColor = Color.White;
            checkedList.HorizontalScrollbar = true;
            this.Controls.Add(checkedList);

            btnSelectAll = MakeButton("全选", 20, 465, Color.FromArgb(90, 110, 150), Color.FromArgb(50, 60, 90));
            btnSelectAll.Click += (s, e) => SetAllChecked(true);
            this.Controls.Add(btnSelectAll);

            btnUnselectAll = MakeButton("全不选", 130, 465, Color.FromArgb(90, 110, 150), Color.FromArgb(50, 60, 90));
            btnUnselectAll.Click += (s, e) => SetAllChecked(false);
            this.Controls.Add(btnUnselectAll);

            btnRefresh = MakeButton("刷新", 240, 465, Color.FromArgb(60, 130, 220), Color.FromArgb(30, 70, 160));
            btnRefresh.Click += (s, e) => LoadItems();
            this.Controls.Add(btnRefresh);

            btnDelete = MakeButton("确认删除选中", 370, 465, Color.FromArgb(200, 70, 70), Color.FromArgb(130, 30, 30));
            btnDelete.Click += BtnDelete_Click;
            this.Controls.Add(btnDelete);

            btnIgnore = MakeButton("忽略选中", 490, 465, Color.FromArgb(90, 110, 150), Color.FromArgb(50, 60, 90));
            btnIgnore.Click += BtnIgnore_Click;
            this.Controls.Add(btnIgnore);

            btnBack = MakeButton("返回", 610, 465, Color.FromArgb(90, 110, 150), Color.FromArgb(50, 60, 90));
            btnBack.Click += (s, e) => this.Close();
            this.Controls.Add(btnBack);

            LoadItems();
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

        private void LoadItems()
        {
            _items = new List<PendingItem>(PendingList.Items);
            checkedList.Items.Clear();
            foreach (var item in _items)
            {
                checkedList.Items.Add(item.DisplayText, false);
            }
            long total;
            Cleaner.TrySum(_items.ConvertAll(f => new FileItem { Path = f.Path, Size = f.Size }), out total);
            lblInfo.Text = string.Format("共 {0} 个待确认文件，合计 {1}。",
                _items.Count, FileItem.FormatSize(total));
        }

        private void SetAllChecked(bool check)
        {
            for (int i = 0; i < checkedList.Items.Count; i++)
                checkedList.SetItemChecked(i, check);
        }

        private List<PendingItem> GetSelected()
        {
            var selected = new List<PendingItem>();
            for (int i = 0; i < checkedList.Items.Count; i++)
            {
                if (checkedList.GetItemChecked(i) && i < _items.Count)
                    selected.Add(_items[i]);
            }
            return selected;
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var selected = GetSelected();
            if (selected.Count == 0)
            {
                MessageBox.Show("请先勾选要删除的文件！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var dr = MessageBox.Show(
                string.Format("确认删除选中的 {0} 个文件吗？此操作不可恢复！", selected.Count),
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (dr != DialogResult.Yes) return;

            var errors = new List<string>();
            var blocked = new List<string>();
            int deleted = 0;

            foreach (var item in selected)
            {
                Cleaner.BlockReason reason;
                try { reason = Cleaner.CheckFileSafety(item.Path); }
                catch { reason = Cleaner.BlockReason.BlacklistedPath; }

                if (reason != Cleaner.BlockReason.None)
                {
                    blocked.Add(Cleaner.BlockMessage(reason, item.Path));
                    continue;
                }

                try
                {
                    if (File.Exists(item.Path))
                    {
                        File.Delete(item.Path);
                        deleted++;
                        PendingList.Remove(item);
                    }
                    else
                    {
                        PendingList.Remove(item); // 文件已不存在，移除记录
                    }
                }
                catch (Exception ex)
                {
                    errors.Add(item.Path + ": " + ex.Message);
                }
            }

            string msg = string.Format("已成功删除 {0} 个文件。", deleted);
            if (blocked.Count > 0)
                msg += "\n\n" + blocked.Count + " 个文件被跳过：\n" + string.Join("\n", blocked);
            if (errors.Count > 0)
                msg += "\n\n" + errors.Count + " 个文件删除失败。";
            MessageBox.Show(msg, "清理结果", MessageBoxButtons.OK, MessageBoxIcon.Information);

            LoadItems();
        }

        private void BtnIgnore_Click(object sender, EventArgs e)
        {
            var selected = GetSelected();
            if (selected.Count == 0)
            {
                MessageBox.Show("请先勾选要忽略的文件！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // 忽略 = 从待确认列表移除，不删除文件
            PendingList.RemoveRange(selected);
            MessageBox.Show(string.Format("已忽略 {0} 个文件（文件保留，仅从列表移除）。", selected.Count),
                "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadItems();
        }
    }
}
