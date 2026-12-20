using System;
using System.IO;
using System.Windows.Forms;

namespace PlayFunFileCleanTool
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // 全局异常处理：UI 线程未捕获异常
            Application.ThreadException += (sender, e) =>
            {
                ShowError(e.Exception);
            };
            // 全局异常处理：非 UI 线程未捕获异常
            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            {
                ShowError(e.ExceptionObject as Exception);
            };

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                // 检测启动参数：-minimized 表示开机自启/后台模式，跳过启动画面
                bool minimized = false;
                string[] args = Environment.GetCommandLineArgs();
                foreach (var a in args)
                {
                    if (string.Equals(a, "-minimized", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase))
                    {
                        minimized = true;
                        break;
                    }
                }

                // 不再默认写入开机自启动：是否自启由用户在界面上自行勾选

                string exeName = Path.GetFileNameWithoutExtension(Application.ExecutablePath).ToLower();
                CleanType? directType = GetTypeByName(exeName);

                if (minimized)
                {
                    // 后台模式：跳过启动画面，MainForm 构造后立即隐藏并启托盘
                    var main = new MainForm(backgroundMode: true);
                    Application.Run(main);
                }
                else if (directType.HasValue)
                {
                    // 命令行快捷模式：跳过启动画面
                    var cleanForm = new CleanForm(directType.Value);
                    Application.Run(cleanForm);
                }
                else
                {
                    // 正常模式：显示启动画面后进入主界面
                    var splash = new SplashForm();
                    splash.ShowDialog();
                    Application.Run(new MainForm());
                }
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private static void ShowError(Exception ex)
        {
            if (ex == null) return;
            string msg = string.Format(
                "程序发生错误：\n\n类型: {0}\n消息: {1}\n\n堆栈:\n{2}",
                ex.GetType().FullName, ex.Message, ex.StackTrace);
            try
            {
                MessageBox.Show(msg, "华夏铁卫工具箱 - 错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
        }

        private static CleanType? GetTypeByName(string name)
        {
            switch (name)
            {
                case "usertempclean":      return CleanType.UserTemp;
                case "systentempclean":    return CleanType.SystemTemp;
                case "bigfileclean":       return CleanType.BigFile;
                case "systemupdateclean":  return CleanType.SystemUpdate;
                case "downloadfileclean":  return CleanType.Download;
                case "systemsaveopenfile": return CleanType.SystemOpenFile;
                case "recyclebinclean":    return CleanType.RecycleBin;
                case "browsercacheclean":  return CleanType.BrowserCache;
                case "logfileclean":       return CleanType.LogFiles;
                case "thumbnailcacheclean":return CleanType.ThumbnailCache;
                default: return null;
            }
        }
    }
}
