using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PlayFunFileCleanTool
{
    // 后台定时巡检清理器 + 托盘菜单 + 开机自启动
    public static class BackgroundCleaner
    {
        private static System.Threading.Timer _timer;
        private static bool _enabled = false;
        private static NotifyIcon _trayIcon;
        private static ContextMenuStrip _trayMenu;
        private static Form _ownerForm;
        private static ToolStripMenuItem _menuBackgroundItem;
        private static ToolStripMenuItem _menuAutoStartItem;
        private static readonly object _lock = new object();

        public const int IntervalMinutes = 60;
        public const string RunKeyName = "HuaXiaTieWei";
        public const string LegacyRunKeyName = "PlayFunFileCleanTool";

        // ============ 开机自启动 ============

        public static bool IsAutoStartEnabled
        {
            get
            {
                try
                {
                    using (var key = Registry.CurrentUser.OpenSubKey(
                        @"Software\Microsoft\Windows\CurrentVersion\Run", false))
                    {
                        if (key == null) return false;
                        object val = key.GetValue(RunKeyName);
                        if (val == null) val = key.GetValue(LegacyRunKeyName); // 兼容旧版值名
                        if (val == null) return false;
                        // 规范化：去引号、去 -minimized 参数后比较路径
                        string raw = val.ToString().Trim();
                        return MatchCurrentExe(raw);
                    }
                }
                catch { return false; }
            }
        }

        public static void SetAutoStart(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null)
                    {
                        MessageBox.Show("注册表写入失败，可能被安全软件拦截或策略限制。",
                            "开机自启动", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (enable)
                    {
                        string exePath = GetExePath();
                        // 统一格式：带引号 + -minimized 参数，启动后直接进托盘
                        string value = "\"" + exePath + "\" -minimized";
                        key.SetValue(RunKeyName, value, RegistryValueKind.String);
                        // 清掉旧版遗留的值，避免出现两条自启
                        if (key.GetValue(LegacyRunKeyName) != null)
                            key.DeleteValue(LegacyRunKeyName, false);
                    }
                    else
                    {
                        if (key.GetValue(RunKeyName) != null)
                            key.DeleteValue(RunKeyName, false);
                        if (key.GetValue(LegacyRunKeyName) != null)
                            key.DeleteValue(LegacyRunKeyName, false);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("设置开机自启动失败：" + ex.Message,
                    "开机自启动", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 获取当前 exe 的真实路径（含扩展名），优先用 MainModule.FileName 避免 Assembly.Location 异常
        private static string GetExePath()
        {
            try
            {
                var proc = Process.GetCurrentProcess();
                string path = proc.MainModule.FileName;
                if (!string.IsNullOrEmpty(path)) return path;
            }
            catch { }
            return Application.ExecutablePath;
        }

        // 规范化比较：去引号、去参数后，不区分大小写比较路径
        private static bool MatchCurrentExe(string regValue)
        {
            if (string.IsNullOrEmpty(regValue)) return false;
            string exePath = GetExePath().TrimEnd('\\', '/');

            // 去掉首尾引号
            string v = regValue.Trim();
            if (v.StartsWith("\""))
            {
                int end = v.IndexOf('"', 1);
                if (end > 0) v = v.Substring(1, end - 1);
                else v = v.Substring(1).Trim();
            }
            else
            {
                // 无引号时取第一个空格前的部分
                int sp = v.IndexOf(' ');
                if (sp > 0) v = v.Substring(0, sp);
            }

            return string.Equals(v.TrimEnd('\\', '/'), exePath,
                StringComparison.OrdinalIgnoreCase);
        }

        // ============ 后台巡检开关 ============

        public static bool Enabled
        {
            get { return _enabled; }
            set
            {
                if (_enabled == value) return;
                _enabled = value;
                if (value) Start();
                else Stop();
                RefreshMenuStates();
            }
        }

        // ============ 初始化 & 托盘 ============

        public static void Initialize(Form owner)
        {
            _ownerForm = owner;
            EnsureTrayIcon();
            RefreshMenuStates();
        }

        private static void EnsureTrayIcon()
        {
            if (_trayIcon != null) return;
            try
            {
                _trayIcon = new NotifyIcon();
                _trayIcon.Text = "华夏铁卫工具箱";
                try
                {
                    var appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                    if (appIcon != null) _trayIcon.Icon = appIcon;
                }
                catch { }
                _trayIcon.Visible = false;

                _trayMenu = new ContextMenuStrip();

                // 打开主界面
                var showItem = new ToolStripMenuItem("打开主界面");
                showItem.Click += (s, e) => ShowMainForm();
                _trayMenu.Items.Add(showItem);

                // 立即巡检
                var inspectNow = new ToolStripMenuItem("立即巡检一次");
                inspectNow.Click += (s, e) =>
                {
                    try
                    {
                        RunInspection();
                        if (_trayIcon != null && _trayIcon.Visible)
                            _trayIcon.ShowBalloonTip(3000, "华夏铁卫工具箱", "手动巡检已完成。", ToolTipIcon.Info);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("巡检失败：" + ex.Message, "错误",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                _trayMenu.Items.Add(inspectNow);

                // 打开待确认列表
                var pendingItem = new ToolStripMenuItem("打开待确认文件列表");
                pendingItem.Click += (s, e) =>
                {
                    var pending = new PendingForm();
                    pending.ShowDialog();
                };
                _trayMenu.Items.Add(pendingItem);

                _trayMenu.Items.Add(new ToolStripSeparator());

                // 后台巡检开关（勾选）
                _menuBackgroundItem = new ToolStripMenuItem("后台定时巡检");
                _menuBackgroundItem.CheckOnClick = true;
                _menuBackgroundItem.CheckedChanged += (s, e) =>
                {
                    if (_menuBackgroundItem.Checked != _enabled)
                        Enabled = _menuBackgroundItem.Checked;
                };
                _trayMenu.Items.Add(_menuBackgroundItem);

                // 开机自启动（勾选）
                _menuAutoStartItem = new ToolStripMenuItem("开机自动启动");
                _menuAutoStartItem.CheckOnClick = true;
                _menuAutoStartItem.CheckedChanged += (s, e) =>
                {
                    SetAutoStart(_menuAutoStartItem.Checked);
                };
                _trayMenu.Items.Add(_menuAutoStartItem);

                _trayMenu.Items.Add(new ToolStripSeparator());

                // 退出
                var exitItem = new ToolStripMenuItem("退出");
                exitItem.Click += (s, e) => Application.Exit();
                _trayMenu.Items.Add(exitItem);

                _trayIcon.ContextMenuStrip = _trayMenu;

                _trayIcon.DoubleClick += (s, e) => ShowMainForm();
            }
            catch { }
        }

        // 同步托盘菜单勾选状态到真实系统状态
        public static void RefreshMenuStates()
        {
            try
            {
                if (_menuBackgroundItem != null)
                    _menuBackgroundItem.Checked = _enabled;
                if (_menuAutoStartItem != null)
                    _menuAutoStartItem.Checked = IsAutoStartEnabled;
            }
            catch { }
        }

        private static void ShowMainForm()
        {
            if (_ownerForm == null)
            {
                // 托盘独立运行模式下没有主窗体引用，创建一个
                var main = new MainForm();
                Application.Run(main);
                return;
            }
            _ownerForm.Show();
            _ownerForm.WindowState = FormWindowState.Normal;
            _ownerForm.BringToFront();
            _ownerForm.Activate();
        }

        // 程序启动参数 -minimized 时直接进托盘模式（开机自启入口）
        public static void RunMinimized()
        {
            EnsureTrayIcon();
            RefreshMenuStates();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = true;
                _trayIcon.ShowBalloonTip(3000, "华夏铁卫工具箱",
                    "程序已在后台启动，右键托盘图标管理。", ToolTipIcon.Info);
            }
        }

        // 主窗体最小化时隐藏到托盘
        public static void HideToTray(Form owner)
        {
            if (_trayIcon == null) EnsureTrayIcon();
            RefreshMenuStates();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = true;
                owner.Hide();
                if (_enabled)
                    _trayIcon.ShowBalloonTip(3000, "华夏铁卫工具箱",
                        "已最小化到托盘，后台巡检运行中。", ToolTipIcon.Info);
            }
        }

        public static void ShowTray(bool visible)
        {
            if (_trayIcon != null) _trayIcon.Visible = visible;
        }

        // ============ 后台定时任务 ============

        private static void Start()
        {
            if (_timer != null) return;
            // 首次立即巡检一次，之后每 60 分钟
            _timer = new System.Threading.Timer(TimerCallback, null, TimeSpan.Zero,
                TimeSpan.FromMinutes(IntervalMinutes));
        }

        private static void Stop()
        {
            if (_timer != null)
            {
                _timer.Dispose();
                _timer = null;
            }
        }

        private static void TimerCallback(object state)
        {
            lock (_lock)
            {
                try { RunInspection(); }
                catch { }
            }
        }

        // 临时文件扩展名白名单
        private static readonly HashSet<string> SafeTempExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".tmp", ".temp", ".log", ".bak", ".cache", ".old", ".chk",
            ".dmp", ".etl", ".tmp.log", ".crash", ".dat", ".txt"
        };

        private static bool IsSafeTempFile(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string name = Path.GetFileName(path);
            if (string.IsNullOrEmpty(name)) return false;

            if (name.StartsWith("~$", StringComparison.OrdinalIgnoreCase)) return true;
            string noExt = Path.GetFileNameWithoutExtension(name);
            if (!string.IsNullOrEmpty(noExt))
            {
                long n;
                if (long.TryParse(noExt, out n)) return true;
                Guid g;
                if (Guid.TryParse(noExt, out g)) return true;
            }
            string ext = Path.GetExtension(name);
            if (SafeTempExtensions.Contains(ext)) return true;
            return false;
        }

        public static void RunInspection()
        {
            int cleaned = 0;
            int pending = 0;

            string[] dirs = new string[] { Path.GetTempPath(), @"C:\Windows\Temp" };

            foreach (var dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                string[] files;
                try { files = Directory.GetFiles(dir, "*.*", SearchOption.TopDirectoryOnly); }
                catch { continue; }

                foreach (var f in files)
                {
                    long size = 0;
                    try { size = new FileInfo(f).Length; } catch { }

                    if (IsSafeTempFile(f))
                    {
                        Cleaner.BlockReason reason;
                        try { reason = Cleaner.CheckFileSafety(f); }
                        catch { reason = Cleaner.BlockReason.BlacklistedPath; }

                        if (reason == Cleaner.BlockReason.None)
                        {
                            try
                            {
                                if (File.Exists(f)) { File.Delete(f); cleaned++; }
                            }
                            catch { }
                        }
                    }
                    else
                    {
                        PendingList.Add(f, size, dir);
                        pending++;
                    }
                }
            }

            string msg = pending > 0
                ? string.Format("铁卫巡检完成，发现 {0} 个待确认文件，请打开软件复核", pending)
                : string.Format("铁卫巡检完成，已自动清理 {0} 个临时文件", cleaned);
            ShowNotification(msg);
        }

        private static void ShowNotification(string message)
        {
            if (_ownerForm != null && !_ownerForm.IsDisposed)
            {
                try
                {
                    _ownerForm.BeginInvoke((Action)(() =>
                    {
                        if (_trayIcon != null && _trayIcon.Visible)
                            _trayIcon.ShowBalloonTip(5000, "铁卫巡检", message, ToolTipIcon.Info);
                        else if (message.IndexOf("待确认") >= 0)
                            MessageBox.Show(message, "铁卫巡检",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }));
                }
                catch { }
            }
            else if (_trayIcon != null && _trayIcon.Visible)
            {
                _trayIcon.ShowBalloonTip(5000, "铁卫巡检", message, ToolTipIcon.Info);
            }
        }
    }
}
