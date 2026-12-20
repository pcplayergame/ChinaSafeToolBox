using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Runtime.InteropServices;

namespace PlayFunFileCleanTool
{
    public enum CleanType
    {
        UserTemp,
        SystemTemp,
        BigFile,
        SystemUpdate,
        Download,
        SystemOpenFile,
        RecycleBin,         // 回收站清空
        BrowserCache,       // 浏览器缓存
        LogFiles,           // 日志文件
        ThumbnailCache,     // 缩略图缓存
        MemoryClean,        // 内存清理
        SilverFoxVirus      // 银狐病毒检测（进程扫描）
    }

    public class FileItem
    {
        public string Path { get; set; }
        public long Size { get; set; }
        public bool IsChecked { get; set; }

        public string DisplayText
        {
            get { return string.Format("[{0}] {1}", FormatSize(Size), Path); }
        }

        public static string FormatSize(long bytes)
        {
            // 修复：负数或异常值视为 0，避免显示负值
            if (bytes < 0) bytes = 0;
            string[] units = { "B", "KB", "MB", "GB", "TB", "PB" };
            double size = bytes;
            int unit = 0;
            while (size >= 1024 && unit < units.Length - 1)
            {
                size /= 1024;
                unit++;
            }
            return string.Format("{0:0.##}{1}", size, units[unit]);
        }
    }

    public static class Cleaner
    {
        private const long BigFileThreshold = 100L * 1024 * 1024;

        // 安全累加：防止溢出。返回 true 表示累加成功，false 表示将溢出并已截断到 long.MaxValue。
        public static bool TrySum(IEnumerable<FileItem> items, out long total)
        {
            total = 0;
            bool overflow = false;
            foreach (var it in items)
            {
                if (it == null) continue;
                long s = it.Size;
                if (s < 0) s = 0; // 防御异常负值
                if (total > long.MaxValue - s)
                {
                    total = long.MaxValue;
                    overflow = true;
                }
                else
                {
                    total += s;
                }
            }
            return !overflow;
        }

        public static List<FileItem> Scan(CleanType type)
        {
            switch (type)
            {
                case CleanType.UserTemp:       return ScanDirectory(Path.GetTempPath(), false);
                case CleanType.SystemTemp:     return ScanDirectory(@"C:\Windows\Temp", false);
                case CleanType.BigFile:        return ScanBigFiles();
                case CleanType.SystemUpdate:   return ScanSystemUpdate();
                case CleanType.Download:       return ScanDownloads();
                case CleanType.SystemOpenFile: return ScanSystemOpenFiles();
                case CleanType.RecycleBin:     return ScanRecycleBin();
                case CleanType.BrowserCache:   return ScanBrowserCache();
                case CleanType.LogFiles:       return ScanLogFiles();
                case CleanType.ThumbnailCache: return ScanThumbnailCache();
                default: return new List<FileItem>();
            }
        }

        private static List<FileItem> ScanDirectory(string dir, bool recursive)
        {
            var result = new List<FileItem>();
            if (!Directory.Exists(dir)) return result;
            try
            {
                var files = recursive
                    ? Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories)
                    : Directory.GetFiles(dir, "*.*", SearchOption.TopDirectoryOnly);
                foreach (var f in files)
                {
                    try
                    {
                        var fi = new FileInfo(f);
                        result.Add(new FileItem { Path = f, Size = fi.Length, IsChecked = false });
                    }
                    catch { }
                }
            }
            catch { }
            return result;
        }

        private static List<FileItem> ScanBigFiles()
        {
            var result = new List<FileItem>();
            var roots = new List<string>();
            try { roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)); } catch { }
            try { roots.Add(@"C:\"); } catch { }

            foreach (var root in roots)
            {
                if (!Directory.Exists(root)) continue;
                FindBigFiles(root, result, 0);
            }
            return result;
        }

        private static void FindBigFiles(string dir, List<FileItem> result, int depth)
        {
            if (depth > 6) return;
            try
            {
                foreach (var f in Directory.GetFiles(dir))
                {
                    try
                    {
                        var fi = new FileInfo(f);
                        if (fi.Length >= BigFileThreshold)
                        {
                            result.Add(new FileItem { Path = f, Size = fi.Length, IsChecked = false });
                        }
                    }
                    catch { }
                }
                foreach (var d in Directory.GetDirectories(dir))
                {
                    var name = Path.GetFileName(d).ToLower();
                    if (name == "windows" || name == "$recycle.bin" ||
                        name == "system volume information" || name == "programdata" ||
                        name == "appdata")
                        continue;
                    FindBigFiles(d, result, depth + 1);
                }
            }
            catch { }
        }

        private static List<FileItem> ScanSystemUpdate()
        {
            var result = new List<FileItem>();
            string[] dirs =
            {
                @"C:\Windows\SoftwareDistribution\Download",
                @"C:\Windows\SoftwareDistribution\DataStore",
                @"C:\Windows\Installer"
            };
            foreach (var d in dirs)
            {
                result.AddRange(ScanDirectory(d, true));
            }
            return result;
        }

        private static List<FileItem> ScanDownloads()
        {
            string downloads = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + @"\Downloads";
            return ScanDirectory(downloads, true);
        }

        private static List<FileItem> ScanSystemOpenFiles()
        {
            var result = new List<FileItem>();
            string recent = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
            result.AddRange(ScanDirectory(recent, false));
            return result;
        }

        // 回收站：扫描所有驱动器的 $Recycle.Bin
        private static List<FileItem> ScanRecycleBin()
        {
            var result = new List<FileItem>();
            try
            {
                foreach (var drive in DriveInfo.GetDrives())
                {
                    if (drive.DriveType != DriveType.Fixed) continue;
                    string recycleDir = drive.RootDirectory.FullName + "$Recycle.Bin";
                    if (Directory.Exists(recycleDir))
                    {
                        result.AddRange(ScanDirectory(recycleDir, true));
                    }
                }
            }
            catch { }
            return result;
        }

        // 浏览器缓存：Chrome / Edge / Firefox
        private static List<FileItem> ScanBrowserCache()
        {
            var result = new List<FileItem>();
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            // Chrome
            string chrome = Path.Combine(local, @"Google\Chrome\User Data\Default\Cache");
            if (Directory.Exists(chrome)) result.AddRange(ScanDirectory(chrome, true));

            // Edge
            string edge = Path.Combine(local, @"Microsoft\Edge\User Data\Default\Cache");
            if (Directory.Exists(edge)) result.AddRange(ScanDirectory(edge, true));

            // Firefox (多个 profile)
            string firefoxBase = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Mozilla\Firefox\Profiles");
            if (Directory.Exists(firefoxBase))
            {
                foreach (var profile in Directory.GetDirectories(firefoxBase))
                {
                    string cache = Path.Combine(profile, "cache2");
                    if (Directory.Exists(cache)) result.AddRange(ScanDirectory(cache, true));
                }
            }

            return result;
        }

        // 日志文件：Windows 日志 + 应用日志
        // 自动跳过 SYSTEM 锁定的 etl 系统日志（waasmedic 等），避免删除失败/卡住
        private static List<FileItem> ScanLogFiles()
        {
            var result = new List<FileItem>();

            // Windows 日志
            string winLogs = @"C:\Windows\Logs";
            if (Directory.Exists(winLogs)) result.AddRange(ScanDirectory(winLogs, true));

            // CBS 日志
            string cbs = @"C:\Windows\Logs\CBS";
            if (Directory.Exists(cbs)) result.AddRange(ScanDirectory(cbs, true));

            // Prefetch
            string prefetch = @"C:\Windows\Prefetch";
            if (Directory.Exists(prefetch)) result.AddRange(ScanDirectory(prefetch, false));

            // 用户临时日志
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string appLogs = Path.Combine(userProfile, "AppData", "Local", "Microsoft", "Windows", "INetCache");
            if (Directory.Exists(appLogs)) result.AddRange(ScanDirectory(appLogs, true));

            // 过滤：跳过 SYSTEM 锁定的 .etl 事件跟踪日志（waasmedic、WindowsUpdate 等系统服务占用）
            var filtered = new List<FileItem>();
            foreach (var item in result)
            {
                if (IsSystemLockedEtl(item.Path)) continue;
                filtered.Add(item);
            }
            return filtered;
        }

        // 判断是否为 SYSTEM 锁定的 etl 系统日志（waasmedic、WindowsUpdate 等服务持续占用）
        private static bool IsSystemLockedEtl(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string ext = Path.GetExtension(path);
            if (!string.Equals(ext, ".etl", StringComparison.OrdinalIgnoreCase)) return false;

            string name = Path.GetFileName(path).ToLowerInvariant();
            // waasmedic、WindowsUpdate、DiagTrack 等系统服务的 etl 日志
            if (name.IndexOf("waasmedic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("windowsupdate", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("diagtrack", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("microsoft-windows", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            // 位于系统日志目录下的 etl 一律视为系统锁定
            string full = path.ToLowerInvariant();
            if (full.Contains(@"\windows\logs\") ||
                full.Contains(@"\windows\system32\winevt\") ||
                full.Contains(@"\windows\system32\logfiles\"))
                return true;

            return false;
        }

        // 缩略图缓存
        private static List<FileItem> ScanThumbnailCache()
        {
            var result = new List<FileItem>();
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            string thumbDir = Path.Combine(local, @"Microsoft\Windows\Explorer");
            if (Directory.Exists(thumbDir))
            {
                try
                {
                    foreach (var f in Directory.GetFiles(thumbDir, "thumbcache_*.db"))
                    {
                        try
                        {
                            var fi = new FileInfo(f);
                            result.Add(new FileItem { Path = f, Size = fi.Length, IsChecked = false });
                        }
                        catch { }
                    }
                    foreach (var f in Directory.GetFiles(thumbDir, "iconcache_*.db"))
                    {
                        try
                        {
                            var fi = new FileInfo(f);
                            result.Add(new FileItem { Path = f, Size = fi.Length, IsChecked = false });
                        }
                        catch { }
                    }
                }
                catch { }
            }
            return result;
        }

        // ===== 删除前安全校验 =====

        // 路径黑名单根目录：位于这些目录下的文件默认禁止删除。
        // 这是独立于所有者判断的双重保险，即使权限探测认为可删也一律拦截。
        private static readonly string[] BlacklistRoots = new string[]
        {
            @"C:\Windows",
            @"C:\Program Files",
            @"C:\Program Files (x86)",
        };

        // 黑名单例外（白名单）：工具本身就设计为清理这些安全子目录，
        // 例如系统临时目录、Windows 更新下载缓存（其中部分文件所有者可能是 SYSTEM）。
        private static readonly string[] AllowedCleanDirs = new string[]
        {
            @"C:\Windows\Temp",
            @"C:\Windows\SoftwareDistribution\Download",
            @"C:\Windows\SoftwareDistribution\DataStore",
            @"C:\Windows\Installer",
            @"C:\Windows\Logs",
            @"C:\Windows\Prefetch",
        };

        // 删除前校验结果
        public enum BlockReason
        {
            None,                 // 可以删除
            BlacklistedPath,      // 位于路径黑名单
            TrustedInstaller,     // TrustedInstaller 所有的核心系统文件
            NoDeletePermission,   // 无实际删除权限（如所有者为 SYSTEM 且未向管理员授权）
            InUse                 // 正被进程独占占用（如 waasmedic 日志）
        }

        // 规范化后的父子目录判断：路径末尾补齐分隔符边界，
        // 避免 C:\Windows 误匹配 C:\WindowsX 这类前缀碰撞。
        private static bool IsInDirectory(string fullPath, string dir)
        {
            string d = dir.TrimEnd('\\');
            return string.Equals(fullPath, d, StringComparison.OrdinalIgnoreCase)
                || fullPath.StartsWith(d + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateFileW(
            string lpFileName, uint dwDesiredAccess, uint dwShareMode,
            IntPtr lpSecurityAttributes, uint dwCreationDisposition,
            uint dwFlagsAndAttributes, IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        private const uint Win32Delete          = 0x00010000; // DELETE 访问位
        private const uint Win32ShareAll        = 0x00000007; // FILE_SHARE_READ|WRITE|DELETE
        private const uint Win32OpenExisting    = 3;
        private const uint Win32BackupSemantics = 0x02000000;
        private static readonly IntPtr InvalidHandleValue = new IntPtr(-1);

        // 以 DELETE 权限实际打开文件来探测：
        //   成功                                          → 确实可删（所有者是 SYSTEM 也以实际授权为准）
        //   ERROR_ACCESS_DENIED(5)                        → 无删除权限
        //   ERROR_SHARING_VIOLATION(32)/LOCK_VIOLATION(167) → 文件被进程占用（占用方未共享删除）
        private static BlockReason ProbeDeleteAccess(string path)
        {
            IntPtr h = CreateFileW(path, Win32Delete, Win32ShareAll, IntPtr.Zero,
                Win32OpenExisting, Win32BackupSemantics, IntPtr.Zero);
            if (h == InvalidHandleValue)
            {
                int err = Marshal.GetLastWin32Error();
                if (err == 5) return BlockReason.NoDeletePermission;
                if (err == 32 || err == 167) return BlockReason.InUse;
                return BlockReason.None; // 其它错误（如文件已不存在）交给实际删除处理
            }
            CloseHandle(h);
            return BlockReason.None;
        }

        // 删除前统一安全校验：普通删除与命令行删除共用，任何删除入口都无法绕过。
        public static BlockReason CheckFileSafety(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return BlockReason.None;

            string fullPath;
            try { fullPath = Path.GetFullPath(path); }
            catch { return BlockReason.BlacklistedPath; }

            // 1. 路径黑名单：位于受保护根目录、且不在允许清理的白名单子目录内 → 拒绝
            foreach (string root in BlacklistRoots)
            {
                if (!IsInDirectory(fullPath, root)) continue;
                bool allowed = false;
                foreach (string safeDir in AllowedCleanDirs)
                {
                    if (IsInDirectory(fullPath, safeDir)) { allowed = true; break; }
                }
                if (!allowed) return BlockReason.BlacklistedPath;
            }

            // 2. TrustedInstaller 所有的核心系统文件一律保护。
            //    注意：所有者为 SYSTEM 不在此列，SYSTEM 文件继续走第 4 步看实际权限。
            try
            {
                var owner = File.GetAccessControl(fullPath).GetOwner(typeof(NTAccount));
                if (owner != null &&
                    owner.Value.IndexOf("TrustedInstaller", StringComparison.OrdinalIgnoreCase) >= 0)
                    return BlockReason.TrustedInstaller;
            }
            catch { }

            // 3. 清除只读/系统/隐藏等属性，避免属性原因导致后续探测与删除误判
            try { File.SetAttributes(fullPath, FileAttributes.Normal); }
            catch { }

            // 4. 实测 DELETE 权限与占用状态（Edge 更新缓存等 SYSTEM 所有文件按此结果决定）
            return ProbeDeleteAccess(fullPath);
        }

        // 命令行模式下仍必须拦截的原因。
        // NoDeletePermission 可由 takeown + icacls 取得所有权后解决，因此放行；
        // 黑名单/TrustedInstaller 不允许提权绕过，被占用文件提权也删不掉，同样拦截。
        private static bool BlocksCommandLine(BlockReason reason)
        {
            return reason == BlockReason.BlacklistedPath
                || reason == BlockReason.TrustedInstaller
                || reason == BlockReason.InUse;
        }

        public static string BlockMessage(BlockReason reason, string path)
        {
            switch (reason)
            {
                case BlockReason.BlacklistedPath:
                    return "[黑名单-跳过] " + path + " (位于系统保护目录，默认禁止删除)";
                case BlockReason.TrustedInstaller:
                    return "[已保护-跳过] " + path + " (TrustedInstaller 核心系统文件)";
                case BlockReason.NoDeletePermission:
                    return "[无权限-跳过] " + path + " (当前用户无删除权限，文件可能为 SYSTEM 所有)";
                case BlockReason.InUse:
                    return "[占用-跳过] " + path + " (文件正被其他进程占用，请关闭相关程序/服务后重试)";
                default:
                    return null;
            }
        }

        private static void CountBlock(Dictionary<BlockReason, int> counts, BlockReason reason)
        {
            int n;
            counts[reason] = counts.TryGetValue(reason, out n) ? n + 1 : 1;
        }

        private static void EmitSkipSummary(Dictionary<BlockReason, int> counts, Action<string> onBlocked)
        {
            var labels = new List<KeyValuePair<BlockReason, string>>
            {
                new KeyValuePair<BlockReason, string>(BlockReason.BlacklistedPath, "路径黑名单"),
                new KeyValuePair<BlockReason, string>(BlockReason.TrustedInstaller, "TrustedInstaller 保护"),
                new KeyValuePair<BlockReason, string>(BlockReason.NoDeletePermission, "无删除权限"),
                new KeyValuePair<BlockReason, string>(BlockReason.InUse, "被进程占用"),
            };
            int total = 0;
            var parts = new List<string>();
            foreach (var kv in labels)
            {
                int n;
                if (counts.TryGetValue(kv.Key, out n) && n > 0)
                {
                    total += n;
                    parts.Add(kv.Value + " " + n + " 个");
                }
            }
            if (total > 0 && onBlocked != null)
                onBlocked(string.Format("安全检查共跳过 {0} 个文件（{1}）。", total, string.Join("、", parts)));
        }

        public static int DeleteSelected(List<FileItem> items, Action<string> onError = null, Action<string> onBlocked = null)
        {
            int deleted = 0;
            var blockedCounts = new Dictionary<BlockReason, int>();
            foreach (var item in items)
            {
                if (!item.IsChecked) continue;

                BlockReason reason;
                try
                {
                    reason = CheckFileSafety(item.Path);
                }
                catch (Exception ex)
                {
                    // 校验本身出错时保守处理：不删除，按错误上报
                    if (onError != null) onError(item.Path + ": 安全校验失败：" + ex.Message);
                    continue;
                }

                if (reason != BlockReason.None)
                {
                    CountBlock(blockedCounts, reason);
                    if (onBlocked != null) onBlocked(BlockMessage(reason, item.Path));
                    continue;
                }

                try
                {
                    if (File.Exists(item.Path))
                    {
                        File.Delete(item.Path);
                        deleted++;
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    if (onError != null)
                        onError(item.Path + ": 访问被拒绝（权限不足或文件受系统保护）：" + ex.Message);
                }
                catch (IOException ex)
                {
                    if (onError != null)
                        onError(item.Path + ": 文件正被占用或发生 I/O 错误：" + ex.Message);
                }
                catch (Exception ex)
                {
                    if (onError != null) onError(item.Path + ": " + ex.Message);
                }
            }
            EmitSkipSummary(blockedCounts, onBlocked);
            return deleted;
        }

        // i3 处理器卡顿阈值：文件数或总大小超过该值时建议用命令行删除
        public const int LargeFileCountThreshold = 800;       // 超过 800 个文件
        public const long LargeSizeThreshold = 1L * 1024 * 1024 * 1024; // 超过 1GB

        // 判断是否属于"过大/过多"的批次
        public static bool IsLargeBatch(List<FileItem> items)
        {
            if (items.Count > LargeFileCountThreshold) return true;
            long total = 0;
            foreach (var it in items)
            {
                if (it.IsChecked) total += it.Size;
                if (total > LargeSizeThreshold) return true;
            }
            return false;
        }

        // 使用命令行批量删除：takeown 获取所有权 → icacls 赋权 → del 删除
        // 通过临时 .bat 脚本一次性执行，避免 UI 线程阻塞
        public static int DeleteByCommandLine(List<FileItem> items, Action<string> onError = null, Action<string> onBlocked = null)
        {
            int count = 0;
            foreach (var it in items) if (it.IsChecked) count++;
            if (count == 0) return 0;

            // 删除前安全过滤：黑名单/TrustedInstaller/被占用一律拦截（提权也不能绕过/删除）；
            // 仅无删除权限的文件放行，由下方 takeown + icacls 取得所有权后强制删除。
            var safeItems = new List<FileItem>();
            var blockedCounts = new Dictionary<BlockReason, int>();
            foreach (var item in items)
            {
                if (!item.IsChecked) continue;

                BlockReason reason;
                try { reason = CheckFileSafety(item.Path); }
                catch { reason = BlockReason.BlacklistedPath; } // 校验异常时保守拦截

                if (BlocksCommandLine(reason))
                {
                    CountBlock(blockedCounts, reason);
                    if (onBlocked != null) onBlocked(BlockMessage(reason, item.Path));
                }
                else
                {
                    safeItems.Add(item);
                }
            }
            EmitSkipSummary(blockedCounts, onBlocked);
            if (safeItems.Count == 0) return 0;

            string batPath = Path.Combine(Path.GetTempPath(), "pf_clean_" + Guid.NewGuid().ToString("N") + ".bat");
            try
            {
                using (var sw = new StreamWriter(batPath, false, System.Text.Encoding.Default))
                {
                    sw.WriteLine("@echo off");
                    sw.WriteLine("chcp 65001 >nul");
                    foreach (var item in safeItems)
                    {
                        string p = item.Path;
                        // takeown 获取所有权，icacls 赋权，del 强制删除
                        sw.WriteLine("takeown /f \"" + p + "\" >nul 2>nul");
                        sw.WriteLine("icacls \"" + p + "\" /grant administrators:F >nul 2>nul");
                        sw.WriteLine("del /f /q \"" + p + "\" >nul 2>nul");
                    }
                    sw.WriteLine("del /f /q \"%~f0\""); // 自删除
                }

                var psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = "cmd.exe";
                psi.Arguments = "/c \"" + batPath + "\"";
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.Verb = "runas";
                using (var proc = System.Diagnostics.Process.Start(psi))
                {
                    proc.WaitForExit();
                }

                // 验证删除结果
                int deleted = 0;
                foreach (var item in safeItems)
                {
                    if (!File.Exists(item.Path)) deleted++;
                }
                return deleted;
            }
            catch (Exception ex)
            {
                if (onError != null) onError("命令行删除失败: " + ex.Message);
                return 0;
            }
        }
    }
}
