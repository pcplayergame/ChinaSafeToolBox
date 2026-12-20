using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PlayFunFileCleanTool
{
    // 进程检测结果
    public class FoxProcItem
    {
        public int Pid;
        public string Name = "";          // 不含 .exe
        public string Path = "";
        public string Publisher = "";
        public bool AutoStart;
        public string AutoStartSource = "";
        public double CpuPercent;
        public long WorkingSet;
        public double MemPercentOfFree;
        public string Verdict = "";
        public int Level;                 // 2=病毒（自启/高占用） 1=病毒（仅名特征）
        public string Reason = "";
    }

    // 银狐病毒检测：按“进程名特征 + 自启动 / 资源占用”判定，只检测只提醒，处理必须由用户确认
    public class VirusCleanForm : ScalableForm
    {
        private List<FoxProcItem> _items = new List<FoxProcItem>();
        private ListView listView;
        private Label lblInfo;
        private GradientButton btnScan, btnKill, btnDelete, btnOpen, btnCopy, btnBack;

        [StructLayout(LayoutKind.Sequential)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll")]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        public VirusCleanForm(CleanType type)
        {
            this.Text = "银狐病毒检测（进程扫描） - 华夏铁卫工具箱";
            this.Size = new Size(1020, 620);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(900, 560);
            try
            {
                var appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) this.Icon = appIcon;
            }
            catch { }

            lblInfo = new Label();
            lblInfo.ForeColor = Color.White;
            lblInfo.Font = new Font("微软雅黑", 9);
            lblInfo.Location = new Point(20, 12);
            lblInfo.Size = new Size(960, 46);
            lblInfo.BackColor = Color.Transparent;
            lblInfo.Text = "检测规则：进程名为“纯数字”或“英文+数字混排”即判定为病毒；" +
                           "其中开机自启动的、以及占用 CPU / 剩余内存较高的，加重标记。\r\n" +
                           "本页只检测和提醒，结束进程、删除文件都需要你自己确认。";
            this.Controls.Add(lblInfo);

            listView = new ListView();
            listView.Location = new Point(20, 62);
            listView.Size = new Size(960, 440);
            listView.View = View.Details;
            listView.FullRowSelect = true;
            listView.GridLines = true;
            listView.HideSelection = false;
            listView.BackColor = Color.FromArgb(24, 32, 56);
            listView.ForeColor = Color.White;
            listView.Columns.Add("判定", 210);
            listView.Columns.Add("进程名", 130);
            listView.Columns.Add("PID", 60);
            listView.Columns.Add("CPU", 60);
            listView.Columns.Add("内存", 80);
            listView.Columns.Add("占剩余内存", 90);
            listView.Columns.Add("开机自启", 150);
            listView.Columns.Add("发布者", 130);
            listView.Columns.Add("完整路径", 360);
            this.Controls.Add(listView);

            btnScan = MakeButton("扫描进程", 20, 512, 200, Color.FromArgb(60, 130, 220), Color.FromArgb(30, 70, 160));
            btnScan.Click += BtnScan_Click;
            this.Controls.Add(btnScan);

            btnKill = MakeButton("结束进程(需确认)", 130, 512, 150, Color.FromArgb(200, 90, 60), Color.FromArgb(150, 50, 30));
            btnKill.Click += BtnKill_Click;
            this.Controls.Add(btnKill);

            btnDelete = MakeButton("删除文件(需确认)", 290, 512, 150, Color.FromArgb(200, 70, 70), Color.FromArgb(130, 30, 30));
            btnDelete.Click += BtnDelete_Click;
            this.Controls.Add(btnDelete);

            btnOpen = MakeButton("打开位置", 450, 512, 110, Color.FromArgb(90, 110, 150), Color.FromArgb(50, 60, 90));
            btnOpen.Click += BtnOpen_Click;
            this.Controls.Add(btnOpen);

            btnCopy = MakeButton("复制信息", 570, 512, 110, Color.FromArgb(90, 110, 150), Color.FromArgb(50, 60, 90));
            btnCopy.Click += BtnCopy_Click;
            this.Controls.Add(btnCopy);

            btnBack = MakeButton("返回", 890, 512, 90, Color.FromArgb(90, 110, 150), Color.FromArgb(50, 60, 90));
            btnBack.Click += (s, e) => this.Close();
            this.Controls.Add(btnBack);
        }

        private GradientButton MakeButton(string text, int x, int y, int w, Color a, Color b)
        {
            var btn = new GradientButton();
            btn.Text = text;
            btn.Font = new Font("微软雅黑", 9);
            btn.Location = new Point(x, y);
            btn.Size = new Size(w, 34);
            btn.ColorA = a;
            btn.ColorB = b;
            btn.ForeColor = Color.White;
            btn.Cursor = Cursors.Hand;
            return btn;
        }

        // ============ 判定规则 ============

        // 名特征：纯数字，或英文+数字混排（含至少一位数字）
        private static readonly Regex PureDigits = new Regex("^[0-9]+$", RegexOptions.Compiled);
        private static readonly Regex DigitsOrLetters = new Regex("^[A-Za-z0-9]+$", RegexOptions.Compiled);
        private static readonly Regex HasDigit = new Regex("[0-9]", RegexOptions.Compiled);

        private static bool MatchNameRule(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (PureDigits.IsMatch(name)) return true;
            return DigitsOrLetters.IsMatch(name) && HasDigit.IsMatch(name);
        }

        // 白名单：系统进程与常见软件，避免误判
        private static readonly HashSet<string> WhiteList = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "system", "idle", "registry", "memory compression", "smss", "csrss", "wininit", "winlogon",
            "services", "lsass", "svchost", "fontdrvhost", "dwm", "explorer", "ctfmon", "taskhostw",
            "sihost", "runtimebroker", "searchhost", "startmenuexperiencehost", "shellexperiencehost",
            "textinputhost", "conhost", "securityhealthservice", "mpdefendercoreservice", "msmpeng",
            "nissrv", "searchindexer", "wmiprvse", "dllhost", "spoolsv", "audiodg", "cmd", "powershell",
            "windowsterminal", "wt", "notepad", "regedit", "taskmgr", "mmc", "chrome", "msedge",
            "firefox", "iexplore", "qq", "wechat", "weixin", "tim", "dingtalk", "wxwork", "code",
            "devenv", "java", "javaw", "python", "pythonw", "node", "git", "bash", "wsl", "wslhost",
            "vmware", "vmwareauthd", "vmnat", "vmnetdhcp", "vmwaretray", "vmtoolsd", "gitbash",
            "huorong", "hrsword", "usysdiag", "avp", "kavfs", "avpui", "360tray", "360safe", "zhudongfangyu",
            "7zg", "7zfm", "winrar", "hxtw"
        };

        private bool IsWhiteListed(FoxProcItem it)
        {
            if (WhiteList.Contains(it.Name)) return true;
            string lower = (it.Path ?? "").ToLowerInvariant();
            if (lower.Contains(@"\windows\system32\") || lower.Contains(@"\windows\syswow64\"))
                return true;
            if (lower.Contains(@"\program files\microsoft") || lower.Contains(@"\windows\winsxs\"))
                return true;
            // 本程序自身的所有副本
            string self = Path.GetFileNameWithoutExtension(Application.ExecutablePath);
            if (string.Equals(it.Name, self, StringComparison.OrdinalIgnoreCase)) return true;
            if (lower.EndsWith("华夏铁卫工具箱.exe") || lower.EndsWith("playfunfilecleantool.exe"))
                return true;
            return false;
        }

        // ============ 开机自启集合 ============

        private static List<string> CollectAutoStartEntries()
        {
            var list = new List<string>();
            string[] runKeys = new string[]
            {
                @"Software\Microsoft\Windows\CurrentVersion\Run",
                @"Software\Microsoft\Windows\CurrentVersion\RunOnce",
                @"Software\Wow6432Node\Microsoft\Windows\CurrentVersion\Run"
            };
            RegistryKey[] roots = new RegistryKey[] { Registry.CurrentUser, Registry.LocalMachine };
            foreach (var root in roots)
            {
                foreach (var sk in runKeys)
                {
                    try
                    {
                        using (var k = root.OpenSubKey(sk))
                        {
                            if (k == null) continue;
                            foreach (var name in k.GetValueNames())
                            {
                                try
                                {
                                    var v = k.GetValue(name) as string;
                                    if (!string.IsNullOrEmpty(v)) list.Add(NormalizeEntry(v));
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }
                }
            }

            // 启动文件夹
            try
            {
                string[] folders = new string[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup)
                };
                foreach (var f in folders)
                {
                    if (string.IsNullOrEmpty(f) || !Directory.Exists(f)) continue;
                    foreach (var file in Directory.GetFiles(f))
                    {
                        if (file.ToLowerInvariant().EndsWith(".lnk"))
                        {
                            string target = ReadShortcutTarget(file);
                            list.Add(NormalizeEntry(string.IsNullOrEmpty(target) ? file : target));
                        }
                        else
                        {
                            list.Add(NormalizeEntry(file));
                        }
                    }
                }
            }
            catch { }

            // 自启服务
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services"))
                {
                    if (k != null)
                    {
                        foreach (var sub in k.GetSubKeyNames())
                        {
                            try
                            {
                                using (var s = k.OpenSubKey(sub))
                                {
                                    if (s == null) continue;
                                    object start = s.GetValue("Start");
                                    if (start == null || Convert.ToInt32(start) != 2) continue;
                                    var img = s.GetValue("ImagePath") as string;
                                    if (!string.IsNullOrEmpty(img)) list.Add(NormalizeEntry(img));
                                }
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }

            return list;
        }

        private static string NormalizeEntry(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string s = raw.Trim();
            try { s = Environment.ExpandEnvironmentVariables(s); } catch { }
            if (s.StartsWith("\""))
            {
                int end = s.IndexOf('"', 1);
                if (end > 0) s = s.Substring(1, end - 1);
            }
            else
            {
                int exe = s.ToLowerInvariant().IndexOf(".exe", StringComparison.Ordinal);
                if (exe > 0) s = s.Substring(0, exe + 4);
                else
                {
                    int sp = s.IndexOf(' ');
                    if (sp > 0) s = s.Substring(0, sp);
                }
            }
            return s.Trim();
        }

        private static string ReadShortcutTarget(string lnkPath)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return null;
                object shell = Activator.CreateInstance(t);
                object sc = t.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                object target = sc.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.GetProperty, null, sc, null);
                return target as string;
            }
            catch { return null; }
        }

        // ============ 扫描 ============

        private void BtnScan_Click(object sender, EventArgs e)
        {
            btnScan.Enabled = false;
            lblInfo.Text = "正在采样进程（约 1 秒，用于计算 CPU 占用）…";
            Application.DoEvents();

            try
            {
                _items = ScanProcesses();
            }
            catch (Exception ex)
            {
                MessageBox.Show("扫描失败：" + ex.Message, "银狐病毒检测", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            listView.BeginUpdate();
            listView.Items.Clear();
            foreach (var it in _items)
            {
                var row = new ListViewItem(it.Verdict);
                row.SubItems.Add(it.Name);
                row.SubItems.Add(it.Pid.ToString());
                row.SubItems.Add(it.CpuPercent.ToString("0.0") + "%");
                row.SubItems.Add(FileItem.FormatSize(it.WorkingSet));
                row.SubItems.Add(it.MemPercentOfFree.ToString("0.0") + "%");
                row.SubItems.Add(it.AutoStart ? ("是 " + it.AutoStartSource) : "否");
                row.SubItems.Add(it.Publisher);
                row.SubItems.Add(it.Path);
                row.Tag = it;
                row.ForeColor = it.Level >= 2 ? Color.FromArgb(255, 110, 110) : Color.FromArgb(255, 190, 110);
                listView.Items.Add(row);
            }
            listView.EndUpdate();

            lblInfo.Text = string.Format("扫描完成：按规则判定为病毒 {0} 个。点选某一行可结束进程或删除文件（都需确认）。",
                _items.Count);
            btnScan.Enabled = true;
        }

        private List<FoxProcItem> ScanProcesses()
        {
            var autoStart = CollectAutoStartEntries();
            var result = new List<FoxProcItem>();

            int cores = Environment.ProcessorCount;
            var procs = Process.GetProcesses();
            var first = new Dictionary<int, TimeSpan>();
            var handles = new Dictionary<int, Process>();

            foreach (var p in procs)
            {
                try
                {
                    first[p.Id] = p.TotalProcessorTime;
                    handles[p.Id] = p;
                }
                catch { try { p.Dispose(); } catch { } }
            }

            System.Threading.Thread.Sleep(800);

            MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
            mem.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            ulong freePhys = 0;
            try { if (GlobalMemoryStatusEx(mem)) freePhys = mem.ullAvailPhys; }
            catch { }

            string selfName = Path.GetFileNameWithoutExtension(Application.ExecutablePath);

            foreach (var kv in handles)
            {
                Process p = kv.Value;
                try
                {
                    var it = new FoxProcItem();
                    it.Pid = p.Id;
                    it.Name = p.ProcessName;

                    if (string.Equals(it.Name, selfName, StringComparison.OrdinalIgnoreCase)) continue;

                    try
                    {
                        double ms = (p.TotalProcessorTime - first[p.Id]).TotalMilliseconds;
                        it.CpuPercent = Math.Max(0, ms / (800.0 * cores) * 100.0);
                    }
                    catch { }

                    try { it.WorkingSet = p.WorkingSet64; } catch { }
                    if (freePhys > 0)
                        it.MemPercentOfFree = it.WorkingSet * 100.0 / freePhys;

                    try { it.Path = p.MainModule.FileName; } catch { it.Path = "（无法读取，需管理员权限）"; }

                    try
                    {
                        if (!string.IsNullOrEmpty(it.Path) && File.Exists(it.Path))
                        {
                            var vi = FileVersionInfo.GetVersionInfo(it.Path);
                            it.Publisher = string.IsNullOrEmpty(vi.CompanyName) ? "（无发布者信息）" : vi.CompanyName;
                        }
                    }
                    catch { it.Publisher = ""; }

                    // 开机自启判定
                    string lowerPath = (it.Path ?? "").ToLowerInvariant();
                    for (int i = 0; i < autoStart.Count; i++)
                    {
                        string e = autoStart[i];
                        if (string.IsNullOrEmpty(e)) continue;
                        e = e.ToLowerInvariant();
                        if (lowerPath.Length > 3 && (e == lowerPath || e.EndsWith("\\" + it.Name + ".exe") || lowerPath.EndsWith("\\" + e)))
                        {
                            it.AutoStart = true;
                            it.AutoStartSource = "启动项";
                            break;
                        }
                        if (lowerPath.Length > 3 && e.Contains(lowerPath))
                        {
                            it.AutoStart = true;
                            it.AutoStartSource = "启动项";
                            break;
                        }
                    }

                    if (!MatchNameRule(it.Name)) continue;      // 名特征不命中：不列入
                    if (IsWhiteListed(it)) continue;            // 白名单：不列入

                    bool highCpu = it.CpuPercent >= 20.0;
                    bool highMem = it.MemPercentOfFree >= 20.0 || it.WorkingSet >= 1024L * 1024 * 1024;

                    if (it.AutoStart && (highCpu || highMem))
                    {
                        it.Verdict = "病毒（自启+名特征+高占用）";
                        it.Level = 2;
                        it.Reason = "进程名为数字/英文数字混排，开机自启且占用资源高";
                    }
                    else if (it.AutoStart)
                    {
                        it.Verdict = "病毒（自启+名特征）";
                        it.Level = 2;
                        it.Reason = "进程名为数字/英文数字混排，且开机自启";
                    }
                    else if (highCpu || highMem)
                    {
                        it.Verdict = "病毒（名特征+高占用）";
                        it.Level = 2;
                        it.Reason = "进程名为数字/英文数字混排，且占用 CPU 或剩余内存较多";
                    }
                    else
                    {
                        it.Verdict = "病毒（名特征）";
                        it.Level = 1;
                        it.Reason = "进程名为纯数字或英文数字混排";
                    }

                    result.Add(it);
                }
                catch { }
            }

            foreach (var kv in handles)
            {
                try { kv.Value.Dispose(); } catch { }
            }

            result.Sort(delegate(FoxProcItem a, FoxProcItem b)
            {
                int c = b.Level.CompareTo(a.Level);
                if (c != 0) return c;
                return b.CpuPercent.CompareTo(a.CpuPercent);
            });
            return result;
        }

        // ============ 操作 ============

        private FoxProcItem Selected()
        {
            if (listView.SelectedItems.Count == 0) return null;
            return listView.SelectedItems[0].Tag as FoxProcItem;
        }

        private void BtnOpen_Click(object sender, EventArgs e)
        {
            var it = Selected();
            if (it == null) { MessageBox.Show("请先在列表中选中一项。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (string.IsNullOrEmpty(it.Path) || !File.Exists(it.Path))
            {
                MessageBox.Show("无法定位该进程的文件：" + it.Path, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try { Process.Start("explorer.exe", "/select,\"" + it.Path + "\""); }
            catch (Exception ex) { MessageBox.Show("打开失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        private void BtnCopy_Click(object sender, EventArgs e)
        {
            var it = Selected();
            if (it == null) { MessageBox.Show("请先在列表中选中一项。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var sb = new StringBuilder();
            sb.AppendLine("判定：" + it.Verdict);
            sb.AppendLine("原因：" + it.Reason);
            sb.AppendLine("进程名：" + it.Name);
            sb.AppendLine("PID：" + it.Pid);
            sb.AppendLine("CPU：" + it.CpuPercent.ToString("0.0") + "%");
            sb.AppendLine("内存：" + FileItem.FormatSize(it.WorkingSet) + "（占剩余内存 " + it.MemPercentOfFree.ToString("0.0") + "%）");
            sb.AppendLine("开机自启：" + (it.AutoStart ? "是" : "否"));
            sb.AppendLine("发布者：" + it.Publisher);
            sb.AppendLine("完整路径：" + it.Path);
            try { Clipboard.SetText(sb.ToString()); lblInfo.Text = "信息已复制到剪贴板。"; }
            catch { MessageBox.Show("复制失败。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        private void BtnKill_Click(object sender, EventArgs e)
        {
            var it = Selected();
            if (it == null) { MessageBox.Show("请先在列表中选中一项。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }

            string msg = string.Format(
                "即将结束以下进程：\r\n\r\n判定：{0}\r\n进程名：{1}（PID {2}）\r\n发布者：{3}\r\n路径：{4}\r\n\r\n" +
                "提醒：结束进程可能丢失该程序未保存的数据；如果误判，可能导致软件或系统异常。\r\n\r\n确认结束吗？",
                it.Verdict, it.Name, it.Pid, it.Publisher, it.Path);
            if (MessageBox.Show(msg, "结束进程确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                lblInfo.Text = "已取消，未对进程做任何操作。";
                return;
            }

            try
            {
                var p = Process.GetProcessById(it.Pid);
                p.Kill();
                lblInfo.Text = "已结束进程：" + it.Name + "（由用户确认）";
            }
            catch (Exception ex)
            {
                MessageBox.Show("结束失败：" + ex.Message + "\r\n可尝试用任务管理器（Ctrl+Shift+Esc）或重启后处理。",
                    "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var it = Selected();
            if (it == null) { MessageBox.Show("请先在列表中选中一项。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (string.IsNullOrEmpty(it.Path) || !File.Exists(it.Path))
            {
                MessageBox.Show("找不到该进程的文件（可能已被删除或被占用）。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string msg = string.Format(
                "即将删除以下文件：\r\n\r\n判定：{0}\r\n文件：{1}\r\n内存占用：{2}\r\n\r\n" +
                "提醒：删除前建议先结束该进程；文件直接删除不进回收站，删错只能重装软件恢复。\r\n\r\n确认删除吗？",
                it.Verdict, it.Path, FileItem.FormatSize(it.WorkingSet));
            if (MessageBox.Show(msg, "删除文件确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            try
            {
                var reason = Cleaner.CheckFileSafety(it.Path);
                if (reason != Cleaner.BlockReason.None)
                {
                    MessageBox.Show(Cleaner.BlockMessage(reason, it.Path), "已拦截", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                File.Delete(it.Path);
                lblInfo.Text = "已删除文件：" + it.Path;
            }
            catch (Exception ex)
            {
                MessageBox.Show("删除失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
