using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace PlayFunFileCleanTool
{
    // 待确认文件项：后台巡检发现的可疑文件，交由用户复核
    public class PendingItem
    {
        public string Path { get; set; }
        public long Size { get; set; }
        public string Source { get; set; }   // 来源目录描述
        public DateTime FoundTime { get; set; }
        public bool IsChecked { get; set; }

        public string DisplayText
        {
            get
            {
                return string.Format("[{0}] [{1:MM-dd HH:mm}] {2}",
                    FileItem.FormatSize(Size), FoundTime, Path);
            }
        }
    }

    // 待确认列表：持久化到本地文本文件，供后台巡检写入、用户界面读取
    public static class PendingList
    {
        private static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "华夏铁卫工具箱", "pending.txt");

        private static List<PendingItem> _items;

        public static int Count
        {
            get { return Items.Count; }
        }

        public static List<PendingItem> Items
        {
            get
            {
                if (_items == null) Load();
                return _items;
            }
        }

        private static void EnsureDir()
        {
            try
            {
                string dir = Path.GetDirectoryName(FilePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            }
            catch { }
        }

        public static void Load()
        {
            _items = new List<PendingItem>();
            try
            {
                if (!File.Exists(FilePath)) return;
                var lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var parts = line.Split('\t');
                    if (parts.Length < 4) continue;
                    long size;
                    long.TryParse(parts[1], out size);
                    DateTime dt;
                    DateTime.TryParse(parts[2], out dt);
                    _items.Add(new PendingItem
                    {
                        Path = parts[0],
                        Size = size,
                        FoundTime = dt,
                        Source = parts[3]
                    });
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                EnsureDir();
                var sb = new StringBuilder();
                foreach (var it in _items)
                {
                    sb.AppendLine(string.Format("{0}\t{1}\t{2:yyyy-MM-dd HH:mm:ss}\t{3}",
                        it.Path, it.Size, it.FoundTime, it.Source ?? ""));
                }
                File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        // 添加待确认项（去重）
        public static void Add(string path, long size, string source)
        {
            if (string.IsNullOrEmpty(path)) return;
            foreach (var it in Items)
            {
                if (string.Equals(it.Path, path, StringComparison.OrdinalIgnoreCase))
                    return; // 已存在，跳过
            }
            Items.Add(new PendingItem
            {
                Path = path,
                Size = size,
                Source = source,
                FoundTime = DateTime.Now
            });
            Save();
        }

        // 移除指定项
        public static void Remove(PendingItem item)
        {
            if (item == null) return;
            Items.RemoveAll(p => string.Equals(p.Path, item.Path, StringComparison.OrdinalIgnoreCase));
            Save();
        }

        // 批量移除
        public static void RemoveRange(IEnumerable<PendingItem> items)
        {
            if (items == null) return;
            foreach (var it in items)
            {
                Items.RemoveAll(p => string.Equals(p.Path, it.Path, StringComparison.OrdinalIgnoreCase));
            }
            Save();
        }

        public static void Clear()
        {
            _items = new List<PendingItem>();
            Save();
        }
    }
}
