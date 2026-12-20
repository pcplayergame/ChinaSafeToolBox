using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace HuaXiaTieWeiSetup
{
    // 语言切换（对应火绒右上角的地球按钮）
    internal static class L
    {
        public static string Id = "zh";
        public static bool IsEn { get { return Id == "en"; } }
        public static string T(string zh, string en) { return IsEn ? en : zh; }

        public static readonly string[] PromoZh = new string[] {
            "轻巧不卡机　只检查不擅动　清理之前必确认",
            "异常窗口、可疑启动项，一眼看清来源与路径",
            "普通窗口提醒，不遮任务栏、不锁屏、不接管输入",
            "先测试再发布，出问题随时能退出、能恢复"
        };
        public static readonly string[] PromoEn = new string[] {
            "Light on resources. Inspect only. Always confirm first.",
            "See the source and path of odd windows and startup items.",
            "Plain top-most notice windows. No lock screen, no input hooks.",
            "Tested before release. Easy to quit and easy to roll back."
        };

        public static string Promo(int i)
        {
            var arr = IsEn ? PromoEn : PromoZh;
            return arr[((i % arr.Length) + arr.Length) % arr.Length];
        }
    }

    internal static class Info
    {
        public const string Product = "华夏铁卫1.0";
        public const string Slogan = "追求美好品质";
        public const string Version = "1.0.0";
        public const string ExeName = "华夏铁卫工具箱.exe";
        public const string CertName = "PCGame签名.cer";
        public const string UninstallName = "卸载华夏铁卫1.0.exe";
        public const string DefaultDir = @"C:\Users\Public\AppData\PlayFun\ChinaSafe\1.0";
        public const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\华夏铁卫1.0";

        public static byte[] Resource(string endsWith)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            string[] names = asm.GetManifestResourceNames();
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i].EndsWith(endsWith, StringComparison.OrdinalIgnoreCase))
                {
                    using (Stream s = asm.GetManifestResourceStream(names[i]))
                    {
                        if (s == null) return null;
                        var ms = new MemoryStream();
                        s.CopyTo(ms);
                        return ms.ToArray();
                    }
                }
            }
            return null;
        }
    }

    internal static class Ui
    {
        public static readonly Color Base0 = Color.FromArgb(16, 20, 22);
        public static readonly Color Base1 = Color.FromArgb(26, 34, 34);
        public static readonly Color Accent = Color.FromArgb(255, 138, 26);
        public static readonly Color AccentHi = Color.FromArgb(255, 162, 62);
        public static readonly Color TextMain = Color.FromArgb(240, 242, 244);
        public static readonly Color TextSub = Color.FromArgb(150, 160, 165);
        public static readonly Color TextDim = Color.FromArgb(112, 122, 127);

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = Math.Max(1, radius * 2);
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool uninstall = args.Length > 0 && args[0].Equals("/uninstall", StringComparison.OrdinalIgnoreCase);
            bool shot = args.Length > 0 && args[0].Equals("/shot", StringComparison.OrdinalIgnoreCase);
            bool shotUn = args.Length > 0 && args[0].Equals("/shotuninstall", StringComparison.OrdinalIgnoreCase);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (shot || shotUn)
            {
                for (int i = 2; i < args.Length; i++) if (args[i] == "en") L.Id = "en";
                HxForm f = shotUn ? (HxForm)new UninstallForm() : (HxForm)new InstallForm();
                if (args.Length > 2 && args[2] == "expand") { var i = f as InstallForm; if (i != null) i.Expand(true); }
                if (args.Length > 2 && args[2] == "agree") { var i = f as InstallForm; if (i != null) i.SetAgree(true); }
                for (int i = 2; i < args.Length; i++) if (args[i] == "lang") f.OpenLang();
                if (args.Length > 2 && (args[2] == "installing" || args[2] == "done")) f.JumpStage(args[2]);
                f.Show();
                Application.DoEvents();
                System.Threading.Thread.Sleep(700);
                Application.DoEvents();
                string file = args.Length > 1 ? args[1] : "shot.png";
                using (var bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(file, System.Drawing.Imaging.ImageFormat.Png);
                }
                f.Close();
                Environment.Exit(0);
                return;
            }

            if (uninstall) { Application.Run(new UninstallForm()); return; }

            var f1 = new InstallForm();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "expand") f1.Expand(true);
                if (args[i] == "agree") f1.SetAgree(true);
            }
            Application.Run(f1);
        }
    }

    #region 火绒风格公共窗口

    internal class HxForm : Form
    {
        protected System.Windows.Forms.Timer anim;
        protected float clock;
        protected Image logo;
        protected Image logoSmall;

        protected Rectangle RectClose = new Rectangle(0, 0, 36, 30);
        protected Rectangle RectMin = new Rectangle(0, 0, 36, 30);
        protected bool hoverClose;
        protected bool hoverMin;
        protected Rectangle RectLang = new Rectangle(0, 0, 56, 46);
        protected bool hoverLang;
        protected bool langOpen;
        protected Rectangle rLangZh, rLangEn;
        protected int promo;
        protected float promoT;

        // 动画背景（多帧 GIF，循环播放）
        protected Image bgImage;
        private FrameDimension bgDim;
        private int bgFrames;
        private int bgIndex;
        private float bgAccum;
        protected Point dragOffset;
        protected bool dragging;

        public HxForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            BackColor = Ui.Base0;
            Font = new Font("微软雅黑", 9f);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);

            try { logo = Icon.ExtractAssociatedIcon(Application.ExecutablePath).ToBitmap(); }
            catch { }
            try { logoSmall = new Bitmap(logo, new Size(24, 24)); }
            catch { }

            anim = new System.Windows.Forms.Timer();
            anim.Interval = 30;
            anim.Tick += delegate { clock += 0.032f; OnFrame(); };
            anim.Start();

            // 载入内嵌的动画底图
            try
            {
                byte[] gif = Info.Resource("bg.gif");
                if (gif != null)
                {
                    var ms = new MemoryStream(gif);
                    bgImage = Image.FromStream(ms);
                    bgDim = new FrameDimension(bgImage.FrameDimensionsList[0]);
                    bgFrames = bgImage.GetFrameCount(bgDim);
                    if (bgFrames <= 1) { bgFrames = 1; }
                    bgImage.SelectActiveFrame(bgDim, 0);
                }
            }
            catch { bgImage = null; }
        }

        protected virtual void OnFrame()
        {
            // 宣传语轮播（4 秒一换）
            promoT += 0.032f;
            if (promoT >= 4f) { promoT = 0; promo++; }

            // GIF 逐帧推进（80ms 一帧）
            if (bgImage != null && bgFrames > 1)
            {
                bgAccum += 0.032f;
                if (bgAccum >= 0.08f)
                {
                    bgAccum = 0;
                    bgIndex = (bgIndex + 1) % bgFrames;
                    try { bgImage.SelectActiveFrame(bgDim, bgIndex); } catch { }
                }
            }
            Invalidate();
        }

        // 背景：优先用内嵌动画 GIF（火绒 6.0 那种深灰底 + 顶部青色光晕），没有则回落到手绘渐变
        protected virtual void DrawBackdrop(Graphics g)
        {
            var rect = ClientRectangle;
            if (bgImage != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.DrawImage(bgImage, rect);
                return;
            }

            var rect2 = ClientRectangle;
            using (var b = new LinearGradientBrush(rect2, Ui.Base0, Ui.Base1, 115f))
                g.FillRectangle(b, rect2);

            // 顶部主体区稍亮
            using (var b = new LinearGradientBrush(new Rectangle(0, 0, Width, Height),
                Color.FromArgb(24, 40, 44), Color.FromArgb(0, 0, 0, 0), 90f))
            {
                var blend = new ColorBlend(3);
                blend.Colors = new Color[] { Color.FromArgb(28, 46, 50), Color.FromArgb(10, 16, 18), Color.FromArgb(0, 0, 0, 0) };
                blend.Positions = new float[] { 0f, 0.55f, 1f };
                b.InterpolationColors = blend;
                g.FillRectangle(b, rect);
            }

            // 斜向流光（受窗口裁剪）
            GraphicsState st0 = g.Save();
            g.SetClip(rect);
            for (int i = 0; i < 3; i++)
            {
                float x = (clock * 42f + i * (Width / 2.2f)) % (Width + 340f) - 240f;
                GraphicsState st = g.Save();
                g.TranslateTransform(x, -60);
                g.RotateTransform(16f);
                var band = new Rectangle(0, 0, 130, Height + 260);
                using (var b = new LinearGradientBrush(band,
                    Color.FromArgb(0, 255, 255, 255), Color.FromArgb(i == 1 ? 16 : 9, 255, 255, 255), 0f))
                {
                    var blend = new ColorBlend(3);
                    blend.Colors = new Color[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb(i == 1 ? 16 : 9, 255, 255, 255), Color.FromArgb(0, 255, 255, 255) };
                    blend.Positions = new float[] { 0f, 0.5f, 1f };
                    b.InterpolationColors = blend;
                    g.FillRectangle(b, band);
                }
                g.Restore(st);
            }
            g.Restore(st0);

            // 四周压暗
            using (var path = new GraphicsPath())
            {
                path.AddRectangle(new Rectangle(-120, -120, Width + 240, Height + 240));
                using (var pg = new PathGradientBrush(path))
                {
                    pg.CenterPoint = new PointF(Width / 2f, Height / 2f);
                    pg.CenterColor = Color.FromArgb(0, 0, 0, 0);
                    pg.SurroundColors = new Color[] { Color.FromArgb(150, 0, 0, 0) };
                    g.FillRectangle(pg, ClientRectangle);
                }
            }
        }

        protected void DrawTopBar(Graphics g, string brand)
        {
            // 左上：小标志 + 产品名（对应火绒左上角 "火绒安全"）
            if (logoSmall != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(logoSmall, new Rectangle(19, 13, 19, 19));
            }
            using (var f = new Font("微软雅黑", 10f, FontStyle.Bold))
            using (var b = new SolidBrush(Color.FromArgb(238, 240, 240)))
                g.DrawString(brand, f, b, 46, 12);

            // 右上：语言切换（地球） / 最小化 / 关闭（与火绒一致的细线按钮）
            RectClose = new Rectangle(Width - 56, 0, 56, 46);
            RectMin = new Rectangle(Width - 112, 0, 56, 46);
            RectLang = new Rectangle(Width - 168, 0, 56, 46);

            if (hoverLang || langOpen)
                using (var b = new SolidBrush(Color.FromArgb(46, 255, 255, 255)))
                    g.FillRectangle(b, RectLang);
            DrawGlobe(g, new Rectangle(RectLang.X + 20, 13, 17, 17));

            if (hoverMin)
                using (var b = new SolidBrush(Color.FromArgb(46, 255, 255, 255)))
                    g.FillRectangle(b, RectMin);
            using (var pen = new Pen(Color.FromArgb(190, 214, 220, 220), 1.3f))
                g.DrawLine(pen, RectMin.X + 21, 22, RectMin.X + 31, 22);

            if (hoverClose)
                using (var b = new SolidBrush(Color.FromArgb(210, 200, 54, 48)))
                    g.FillRectangle(b, RectClose);
            using (var pen = new Pen(Color.FromArgb(200, 214, 220, 220), 1.3f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                int cx = RectClose.X + 21, cy = 22;
                g.DrawLine(pen, cx, cy - 5, cx + 10, cy + 5);
                g.DrawLine(pen, cx + 10, cy - 5, cx, cy + 5);
            }
        }

        // 截图辅助：打开语言下拉 / 直接跳到某阶段
        internal void OpenLang() { langOpen = true; }
        internal virtual void JumpStage(string name) { }

        // 地球图标（语言切换）
        protected void DrawGlobe(Graphics g, Rectangle r)
        {
            Color c = Color.FromArgb(langOpen ? 235 : 190, 214, 220, 220);
            using (var pen = new Pen(c, 1.2f))
            {
                g.DrawEllipse(pen, r);
                // 经线
                g.DrawEllipse(pen, new Rectangle(r.X + 4, r.Y, r.Width - 8, r.Height));
                g.DrawLine(pen, r.X + r.Width / 2, r.Y, r.X + r.Width / 2, r.Bottom);
                // 纬线
                g.DrawLine(pen, r.X + 1, r.Y + r.Height / 2, r.Right - 1, r.Y + r.Height / 2);
            }
        }

        // 语言下拉面板（简体中文 / English）
        protected void DrawLangPopup(Graphics g)
        {
            if (!langOpen) return;
            int w = 116, h = 60;
            rLangZh = new Rectangle(RectLang.X + 4, 46, w, 30);
            rLangEn = new Rectangle(RectLang.X + 4, 76, w, 30);
            var panel = new Rectangle(RectLang.X + 4, 46, w, h);
            using (var path = Ui.Round(panel, 3))
            using (var b = new SolidBrush(Color.FromArgb(246, 32, 38, 40)))
                g.FillPath(b, path);
            using (var path = Ui.Round(panel, 3))
            using (var pen = new Pen(Color.FromArgb(46, 255, 255, 255), 1f))
                g.DrawPath(pen, path);

            using (var f = new Font("微软雅黑", 9f))
            {
                DrawLangRow(g, rLangZh, "简体中文", L.Id == "zh", f);
                DrawLangRow(g, rLangEn, "English", L.Id == "en", f);
            }
        }

        private void DrawLangRow(Graphics g, Rectangle r, string text, bool current, Font f)
        {
            bool hot = r.Contains(PointToClient(MousePosition));
            if (hot)
                using (var b = new SolidBrush(Color.FromArgb(36, 255, 255, 255)))
                    g.FillRectangle(b, r);
            using (var b = new SolidBrush(current ? Color.FromArgb(255, 168, 74) : Color.FromArgb(224, 230, 230)))
                g.DrawString(text, f, b, r.X + 26, r.Y + 6);
            if (current)
            {
                using (var pen = new Pen(Ui.Accent, 1.8f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, r.X + 11, r.Y + 15, r.X + 14, r.Y + 19);
                    g.DrawLine(pen, r.X + 14, r.Y + 19, r.X + 20, r.Y + 10);
                }
            }
        }

        // 返回 true 表示这次点击已被语言控件吃掉
        protected bool HandleLangClick(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return false;
            if (RectLang.Contains(e.Location))
            {
                langOpen = !langOpen;
                Invalidate();
                return true;
            }
            if (langOpen)
            {
                if (rLangZh.Contains(e.Location)) { L.Id = "zh"; langOpen = false; Invalidate(); return true; }
                if (rLangEn.Contains(e.Location)) { L.Id = "en"; langOpen = false; Invalidate(); return true; }
                if (!rLangZh.Contains(e.Location) && !rLangEn.Contains(e.Location))
                {
                    langOpen = false;
                    Invalidate();
                }
            }
            return false;
        }

        // 橙色主按钮（火绒的“极速安装”同款）
        protected void DrawAccentButton(Graphics g, Rectangle r, string text, bool hover, bool enabled, float fontSize)
        {
            Color top = enabled ? (hover ? Color.FromArgb(255, 168, 74) : Ui.Accent) : Color.FromArgb(118, 196, 122, 26);
            Color bottom = enabled ? (hover ? Color.FromArgb(246, 124, 20) : Color.FromArgb(240, 122, 16)) : Color.FromArgb(104, 172, 100, 18);
            if (enabled && hover)
            {
                // 悬停微光
                var glow = new Rectangle(r.X - 4, r.Y - 4, r.Width + 8, r.Height + 8);
                using (var path = Ui.Round(glow, 6))
                using (var b = new PathGradientBrush(path))
                {
                    b.CenterColor = Color.FromArgb(60, 255, 150, 40);
                    b.SurroundColors = new Color[] { Color.FromArgb(0, 255, 150, 40) };
                    g.FillPath(b, path);
                }
            }
            using (var path = Ui.Round(r, 3))
            using (var b = new LinearGradientBrush(r, top, bottom, 90f))
                g.FillPath(b, path);

            using (var f = new Font("微软雅黑", fontSize, FontStyle.Bold))
            using (var b = new SolidBrush(enabled ? Color.White : Color.FromArgb(170, 172, 170)))
            {
                var fmt = new StringFormat();
                fmt.Alignment = StringAlignment.Center;
                fmt.LineAlignment = StringAlignment.Center;
                g.DrawString(text, f, b, r, fmt);
            }
        }

        // 细描边按钮（次要操作）
        protected void DrawLineButton(Graphics g, Rectangle r, string text, bool hover)
        {
            using (var path = Ui.Round(r, 3))
            using (var b = new SolidBrush(Color.FromArgb(hover ? 70 : 34, 255, 255, 255)))
                g.FillPath(b, path);
            using (var path = Ui.Round(r, 3))
            using (var pen = new Pen(Color.FromArgb(hover ? 150 : 80, 200, 208, 214), 1f))
                g.DrawPath(pen, path);
            using (var f = new Font("微软雅黑", 9f))
            using (var b = new SolidBrush(Color.FromArgb(hover ? 245 : 205, 212, 216, 220)))
            {
                var fmt = new StringFormat();
                fmt.Alignment = StringAlignment.Center;
                fmt.LineAlignment = StringAlignment.Center;
                g.DrawString(text, f, b, r, fmt);
            }
        }

        // 火绒式进度条：细长、直角、橙色填充
        protected void DrawBar(Graphics g, Rectangle r, float value, string percentText)
        {
            using (var b = new SolidBrush(Color.FromArgb(30, 255, 255, 255)))
                g.FillRectangle(b, r);
            using (var pen = new Pen(Color.FromArgb(52, 255, 255, 255), 1f))
                g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);

            int w = (int)((r.Width - 2) * Math.Max(0f, Math.Min(1f, value)));
            if (w > 1)
            {
                var fill = new Rectangle(r.X + 1, r.Y + 1, w, r.Height - 2);
                using (var b = new LinearGradientBrush(new Rectangle(fill.X, fill.Y, Math.Max(w, 3), fill.Height),
                    Ui.AccentHi, Ui.Accent, 0f))
                    g.FillRectangle(b, fill);
                // 流动高光
                float sx = (clock * 90f) % (w + 60) - 30;
                var hi = new Rectangle(fill.X + (int)sx, fill.Y, 28, fill.Height);
                using (var b = new LinearGradientBrush(new Rectangle(hi.X, hi.Y, Math.Max(hi.Width, 3), hi.Height),
                    Color.FromArgb(0, 255, 255, 255), Color.FromArgb(90, 255, 255, 255), 0f))
                {
                    var blend = new ColorBlend(3);
                    blend.Colors = new Color[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb(110, 255, 255, 255), Color.FromArgb(0, 255, 255, 255) };
                    blend.Positions = new float[] { 0f, 0.5f, 1f };
                    b.InterpolationColors = blend;
                    GraphicsState st = g.Save();
                    g.SetClip(fill);
                    g.FillRectangle(b, hi);
                    g.Restore(st);
                }
            }

            if (percentText != null)
            {
                using (var f = new Font("微软雅黑", 8.5f))
                using (var b = new SolidBrush(Ui.TextSub))
                {
                    var fmt = new StringFormat();
                    fmt.Alignment = StringAlignment.Far;
                    g.DrawString(percentText, f, b, new RectangleF(r.X, r.Bottom + 8, r.Width, 20), fmt);
                }
            }
        }

        protected void DrawFoot(Graphics g)
        {
            using (var f = new Font("微软雅黑", 7.5f))
            using (var b = new SolidBrush(Ui.TextDim))
                g.DrawString("PC Player Game　·　华夏铁卫 " + Info.Version, f, b, 20, Height - 22);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y < 40 && !RectClose.Contains(e.Location))
            {
                dragging = true;
                dragOffset = e.Location;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging)
            {
                Point p = PointToScreen(e.Location);
                Location = new Point(p.X - dragOffset.X, p.Y - dragOffset.Y);
            }
            bool hc = RectClose.Contains(e.Location);
            bool hm = RectMin.Contains(e.Location);
            bool hl = RectLang.Contains(e.Location);
            if (hc != hoverClose || hm != hoverMin || hl != hoverLang) { hoverClose = hc; hoverMin = hm; hoverLang = hl; Invalidate(); }
            Cursor = (hc || hm || hl) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
            if (e.Button == MouseButtons.Left && RectClose.Contains(e.Location))
                Close();
            if (e.Button == MouseButtons.Left && RectMin.Contains(e.Location))
                WindowState = FormWindowState.Minimized;
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }
    }

    #endregion

    #region 安装

    internal class InstallForm : HxForm
    {
        private enum Stage { Welcome, Installing, Done }

        private Stage stage = Stage.Welcome;
        private bool agree;
        private bool expanded;
        private bool hoverAgree, hoverInstall, hoverBrowse, hoverToggle, hoverFinish, hoverLic;
        private string targetDir = Info.DefaultDir;
        private Rectangle rAgree, rInstall, rBrowse, rToggle, rFinish, rLic, rDirBox;
        private float progress, shown;
        private string status = "";
        private volatile bool busy;
        private string errorText = "";
        private float doneAnim;

        public InstallForm()
        {
            Text = Info.Product + " 安装程序";
            ClientSize = new Size(660, 422);
            FormBorderStyle = FormBorderStyle.None;
        }

        internal void Expand(bool on) { expanded = on; Invalidate(); }
        internal void SetAgree(bool on) { agree = on; Invalidate(); }

        protected override void OnFrame()
        {
            if (shown < progress) shown += Math.Min(0.02f, progress - shown);
            if (stage == Stage.Done && doneAnim < 1f) doneAnim += 0.05f;
            base.OnFrame();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            DrawBackdrop(g);
            DrawTopBar(g, "华夏铁卫");

            int cx = Width / 2;

            if (stage == Stage.Welcome)
            {
                using (var f = new Font("微软雅黑", 20f, FontStyle.Bold))
                using (var b = new SolidBrush(Color.FromArgb(242, 246, 246)))
                {
                    var fmt = new StringFormat();
                    fmt.Alignment = StringAlignment.Center;
                    g.DrawString(Info.Product, f, b, new RectangleF(0, 140, Width, 40), fmt);
                }
                using (var f = new Font("微软雅黑", 11.5f))
                using (var b = new SolidBrush(Color.FromArgb(200, 210, 210)))
                {
                    var fmt = new StringFormat();
                    fmt.Alignment = StringAlignment.Center;
                    g.DrawString(L.T(Info.Slogan, "For a better experience"), f, b, new RectangleF(0, 194, Width, 26), fmt);
                }

                // 安装页宣传语（火绒那种一句话卖点）
                using (var f = new Font("微软雅黑", 8f))
                using (var b = new SolidBrush(Color.FromArgb(150, 170, 172)))
                {
                    var fmt = new StringFormat();
                    fmt.Alignment = StringAlignment.Center;
                    g.DrawString(L.Promo(promo), f, b, new RectangleF(0, 224, Width, 18), fmt);
                }

                rInstall = new Rectangle(cx - 60, 250, 120, 32);
                DrawAccentButton(g, rInstall, busy ? L.T("安装中…", "Installing…") : L.T("极速安装", "Quick Install"), hoverInstall, agree && !busy, 9.5f);

                if (!agree)
                {
                    using (var f = new Font("微软雅黑", 7.5f))
                    using (var b = new SolidBrush(Color.FromArgb(110, 158, 166, 166)))
                    {
                        var fmt = new StringFormat();
                        fmt.Alignment = StringAlignment.Center;
                        g.DrawString(L.T("勾选下方许可协议后即可安装", "Please accept the agreement below to continue"), f, b, new RectangleF(0, 288, Width, 18), fmt);
                    }
                }

                if (expanded)
                {
                    using (var f = new Font("微软雅黑", 8f))
                    using (var b = new SolidBrush(Color.FromArgb(160, 176, 182, 182)))
                        g.DrawString(L.T("安装位置", "Install to"), f, b, 60, 314);

                    rDirBox = new Rectangle(60, 332, 468, 26);
                    using (var path = Ui.Round(rDirBox, 2))
                    using (var b = new SolidBrush(Color.FromArgb(34, 255, 255, 255)))
                        g.FillPath(b, path);
                    using (var path = Ui.Round(rDirBox, 2))
                    using (var pen = new Pen(Color.FromArgb(64, 255, 255, 255), 1f))
                        g.DrawPath(pen, path);
                    using (var f = new Font("微软雅黑", 8f))
                    using (var b = new SolidBrush(Color.FromArgb(216, 222, 222)))
                        g.DrawString(Tail(targetDir, 52), f, b, rDirBox.X + 9, rDirBox.Y + 6);

                    rBrowse = new Rectangle(536, 332, 64, 26);
                    DrawAccentButton(g, rBrowse, L.T("浏览", "Browse"), hoverBrowse, true, 8.5f);
                }

                // 底部：协议勾选（左） + 安装目录（右）
                rAgree = new Rectangle(34, 382, 15, 15);
                using (var path = Ui.Round(rAgree, 2))
                {
                    using (var b = new SolidBrush(agree ? Ui.Accent : Color.FromArgb(20, 255, 255, 255)))
                        g.FillPath(b, path);
                    using (var pen = new Pen(Color.FromArgb(agree ? 0 : 120, 170, 180, 180), 1.1f))
                        g.DrawPath(pen, path);
                }
                if (agree)
                {
                    using (var pen = new Pen(Color.White, 1.7f))
                    {
                        pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                        g.DrawLine(pen, rAgree.X + 3, rAgree.Y + 7, rAgree.X + 5, rAgree.Y + 10);
                        g.DrawLine(pen, rAgree.X + 5, rAgree.Y + 10, rAgree.X + 10, rAgree.Y + 4);
                    }
                }

                int lx = rAgree.Right + 7;
                string sLead = L.T("我已阅读并接受 ", "I have read and accept the "), sLic = L.T("许可协议", "License"), sAnd = L.T(" 及 ", " and "), sPriv = L.T("隐私政策", "Privacy Policy");
                using (var f8 = new Font("微软雅黑", 8.5f))
                {
                    float w1 = g.MeasureString(sLead, f8).Width;
                    float w2 = g.MeasureString(sLic, f8).Width;
                    float w3 = g.MeasureString(sAnd, f8).Width;
                    float w4 = g.MeasureString(sPriv, f8).Width;

                    using (var b = new SolidBrush(agree ? Color.FromArgb(230, 234, 234) : Color.FromArgb(190, 198, 198)))
                        g.DrawString(sLead, f8, b, lx, rAgree.Y - 1);
                    using (var b = new SolidBrush(Ui.Accent))
                        g.DrawString(sLic, f8, b, lx + w1, rAgree.Y - 1);
                    using (var b = new SolidBrush(agree ? Color.FromArgb(230, 234, 234) : Color.FromArgb(190, 198, 198)))
                        g.DrawString(sAnd, f8, b, lx + w1 + w2, rAgree.Y - 1);
                    using (var b = new SolidBrush(Ui.Accent))
                        g.DrawString(sPriv, f8, b, lx + w1 + w2 + w3, rAgree.Y - 1);

                    rLic = new Rectangle(lx, rAgree.Y - 2, (int)(w1 + w2 + w3 + w4), 18);
                }

                string tog = expanded ? L.T("安装目录 ︿", "Install dir ︿") : L.T("安装目录 ﹀", "Install dir ﹀");
                using (var f8 = new Font("微软雅黑", 8.5f))
                using (var b = new SolidBrush(hoverToggle ? Color.FromArgb(238, 242, 242) : Color.FromArgb(170, 180, 180)))
                {
                    SizeF sz = g.MeasureString(tog, f8);
                    rToggle = new Rectangle(624 - (int)sz.Width, 379, (int)sz.Width + 2, 20);
                    g.DrawString(tog, f8, b, rToggle.X, rToggle.Y);
                }

                if (errorText.Length > 0)
                {
                    using (var f = new Font("微软雅黑", 8f))
                    using (var b = new SolidBrush(Color.FromArgb(255, 116, 100)))
                    {
                        var fmt = new StringFormat();
                        fmt.Alignment = StringAlignment.Center;
                        g.DrawString(errorText, f, b, new RectangleF(0, 296, Width, 18), fmt);
                    }
                }
            }
            else if (stage == Stage.Installing)
            {
                using (var f = new Font("微软雅黑", 18f, FontStyle.Bold))
                using (var b = new SolidBrush(Ui.Accent))
                {
                    var fmt = new StringFormat();
                    fmt.Alignment = StringAlignment.Center;
                    g.DrawString(L.T("正在安装", "Installing"), f, b, new RectangleF(0, 146, Width, 34), fmt);
                }
                using (var f = new Font("微软雅黑", 9.5f))
                using (var b = new SolidBrush(Color.FromArgb(196, 206, 206)))
                {
                    var fmt = new StringFormat();
                    fmt.Alignment = StringAlignment.Center;
                    g.DrawString(L.T("正在把华夏铁卫安装到你的电脑，请稍候…", "Installing to your PC, please wait…"), f, b, new RectangleF(0, 186, Width, 22), fmt);
                }

                DrawBar(g, new Rectangle(cx - 180, 232, 360, 6), shown, L.T("正在安装 ", "Installing ") + (int)(shown * 100) + "%");

                // 安装过程中的宣传语（轮播）
                using (var f = new Font("微软雅黑", 8.5f))
                using (var b = new SolidBrush(Color.FromArgb(176, 190, 192)))
                {
                    var fmt = new StringFormat();
                    fmt.Alignment = StringAlignment.Center;
                    g.DrawString(L.Promo(promo), f, b, new RectangleF(0, 260, Width, 20), fmt);
                }

                using (var f = new Font("微软雅黑", 8f))
                using (var b = new SolidBrush(Color.FromArgb(150, 162, 162)))
                {
                    var fmt = new StringFormat();
                    fmt.Alignment = StringAlignment.Center;
                    g.DrawString(status + "　·　" + Tail(targetDir, 40), f, b, new RectangleF(0, 292, Width, 20), fmt);
                }
            }
            else
            {
                float k = Math.Min(1f, doneAnim);
                var circle = new Rectangle(cx - 22, 132, 44, 44);
                using (var b = new SolidBrush(Color.FromArgb((int)(235 * k), 74, 186, 112)))
                    g.FillEllipse(b, circle);
                using (var pen = new Pen(Color.FromArgb((int)(255 * k), 255, 255, 255), 2.6f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, circle.X + 11, circle.Y + 23, circle.X + 18, circle.Y + 30);
                    g.DrawLine(pen, circle.X + 18, circle.Y + 30, circle.X + 33, circle.Y + 13);
                }

                using (var f = new Font("微软雅黑", 17f, FontStyle.Bold))
                using (var b = new SolidBrush(Color.FromArgb(242, 246, 246)))
                {
                    var fmt = new StringFormat();
                    fmt.Alignment = StringAlignment.Center;
                    g.DrawString(L.T("安装完成", "Install complete"), f, b, new RectangleF(0, 188, Width, 34), fmt);
                }
                using (var f = new Font("微软雅黑", 9f))
                using (var b = new SolidBrush(Color.FromArgb(190, 200, 200)))
                {
                    var fmt = new StringFormat();
                    fmt.Alignment = StringAlignment.Center;
                    g.DrawString(L.T("桌面和开始菜单都有入口，退出后仍会在后台巡检。", "Shortcuts on Desktop and Start Menu. It keeps patroling in background after exit."), f, b, new RectangleF(0, 226, Width, 20), fmt);
                }

                rFinish = new Rectangle(cx - 60, 262, 120, 32);
                DrawAccentButton(g, rFinish, L.T("立即体验", "Launch now"), hoverFinish, true, 9.5f);
            }

            DrawLangPopup(g);
        }

        private static string Tail(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.Length <= max) return s;
            return "…" + s.Substring(s.Length - max);
        }

        internal override void JumpStage(string name)
        {
            if (name == "installing") { stage = Stage.Installing; progress = 0.62f; shown = 0.62f; status = "正在写入文件"; }
            if (name == "done") { stage = Stage.Done; doneAnim = 1f; }
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool a = rAgree.Contains(e.Location) || rLic.Contains(e.Location), i = rInstall.Contains(e.Location),
                 br = rBrowse.Contains(e.Location), tg = rToggle.Contains(e.Location),
                 fi = rFinish.Contains(e.Location);
            if (a != hoverAgree || i != hoverInstall || br != hoverBrowse || tg != hoverToggle || fi != hoverFinish)
            {
                hoverAgree = a; hoverInstall = i; hoverBrowse = br; hoverToggle = tg; hoverFinish = fi;
                Invalidate();
            }
            if (a || i || br || tg || fi) Cursor = Cursors.Hand;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (HandleLangClick(e)) return;
            if (stage == Stage.Welcome)
            {
                if (rAgree.Contains(e.Location)) { agree = !agree; Invalidate(); return; }
                if (rToggle.Contains(e.Location)) { expanded = !expanded; Invalidate(); return; }
                if (expanded && rBrowse.Contains(e.Location)) { PickDir(); return; }
                if (rLic.Contains(e.Location))
                {
                    MessageBox.Show(this,
                        "本软件只检查、只提醒，不会擅自结束进程或删除文件。\r\n" +
                        "安装过程会导入随包签名证书到“受信任的根证书”和“受信任的发布者”，该步骤不可跳过。\r\n" +
                        "软件不收集账号、密码和个人文件。",
                        "许可协议与隐私政策", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (rInstall.Contains(e.Location) && agree && !busy) { StartInstall(); return; }
            }
            else if (stage == Stage.Done)
            {
                if (rFinish.Contains(e.Location)) { Launch(); return; }
            }
        }

        private void PickDir()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "选择安装位置";
                dlg.ShowNewFolderButton = true;
                try { dlg.SelectedPath = targetDir; } catch { }
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    targetDir = dlg.SelectedPath;
                    Invalidate();
                }
            }
        }

        private void StartInstall()
        {
            busy = true;
            stage = Stage.Installing;
            progress = 0.02f;
            shown = 0.02f;
            status = "正在解压文件…";
            errorText = "";
            Invalidate();

            Thread th = new Thread(delegate()
            {
                try
                {
                    DoInstall();
                }
                catch (Exception ex)
                {
                    errorText = "安装失败：" + ex.Message;
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            busy = false;
                            stage = Stage.Welcome;
                            Invalidate();
                        });
                    }
                    catch { }
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        private void Step(float p, string text)
        {
            progress = p;
            status = text;
        }

        private void DoInstall()
        {
            if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);
            Step(0.1f, "正在写入主程序…");

            byte[] exe = Info.Resource(Info.ExeName);
            if (exe == null) throw new Exception("安装包内缺少主程序");
            string exePath = Path.Combine(targetDir, Info.ExeName);
            File.WriteAllBytes(exePath, exe);

            byte[] readme = Info.Resource("使用说明.txt");
            if (readme != null) File.WriteAllBytes(Path.Combine(targetDir, "使用说明.txt"), readme);

            Step(0.3f, "正在准备卸载程序…");
            string uninstaller = Path.Combine(targetDir, Info.UninstallName);
            File.Copy(Application.ExecutablePath, uninstaller, true);

            Step(0.45f, "正在创建快捷方式…");
            string lnkStart = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Info.Product + ".lnk");
            string lnkDesk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Info.Product + ".lnk");
            MakeShortcut(lnkStart, exePath, targetDir);
            MakeShortcut(lnkDesk, exePath, targetDir);

            Step(0.6f, "正在注册卸载信息…");
            try
            {
                using (var k = Registry.LocalMachine.CreateSubKey(Info.UninstallKey))
                {
                    k.SetValue("DisplayName", Info.Product);
                    k.SetValue("DisplayVersion", Info.Version);
                    k.SetValue("Publisher", "PC Player Game");
                    k.SetValue("DisplayIcon", exePath);
                    k.SetValue("InstallLocation", targetDir);
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    k.SetValue("UninstallString", "\"" + uninstaller + "\" /uninstall");
                }
            }
            catch { }

            Step(0.72f, "正在导入证书（必选）…");
            byte[] cer = Info.Resource(Info.CertName);
            if (cer == null) throw new Exception("安装包内缺少证书");
            string cerPath = Path.Combine(targetDir, Info.CertName);
            File.WriteAllBytes(cerPath, cer);

            bool ok = false;
            string last = "";
            for (int i = 0; i < 3 && !ok; i++)
            {
                ok = Run("certutil.exe", "-addstore -f Root \"" + cerPath + "\"", out last)
                     & Run("certutil.exe", "-addstore -f TrustedPublisher \"" + cerPath + "\"", out last);
                if (!ok) Thread.Sleep(400);
            }
            if (!ok)
            {
                throw new Exception("证书导入失败（不可跳过）：" + last + "\r\n请允许管理员权限后重试。");
            }

            Step(0.9f, "正在收尾…");
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\HuaXiaTieWei"))
                {
                    if (k != null)
                    {
                        k.SetValue("InstallDir", targetDir);
                        k.SetValue("InstallTime", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    }
                }
            }
            catch { }

            Step(1f, "安装完成");
            Thread.Sleep(350);
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    busy = false;
                    stage = Stage.Done;
                    doneAnim = 0f;
                    Invalidate();
                });
            }
            catch { }
        }

        private static void MakeShortcut(string lnk, string target, string workDir)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(t);
                object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                Type st = sc.GetType();
                st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
                st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workDir });
                st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { target + ",0" });
                st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { Info.Product });
                st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
            }
            catch { }
        }

        private static bool Run(string exe, string args, out string message)
        {
            message = "";
            try
            {
                var psi = new ProcessStartInfo(exe, args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardError = true;
                psi.RedirectStandardOutput = true;
                using (var p = Process.Start(psi))
                {
                    message = p.StandardError.ReadToEnd();
                    p.StandardOutput.ReadToEnd();
                    p.WaitForExit(8000);
                    return p.ExitCode == 0;
                }
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        private void Launch()
        {
            try { Process.Start(Path.Combine(targetDir, Info.ExeName)); }
            catch { }
            Close();
        }
    }

    #endregion

    #region 卸载

    internal class UninstallForm : HxForm
    {
        private enum Stage { Confirm, Removing, Done }

        private Stage stage = Stage.Confirm;
        private Rectangle rYes, rNo, rFinish;
        private bool hoverYes, hoverNo, hoverFinish;
        private float progress, shown;
        private string status = "";
        private float iconScale = 1f;
        private float iconAlpha = 1f;
        private string dir = Info.DefaultDir;

        public UninstallForm()
        {
            Text = "卸载 " + Info.Product;
            ClientSize = new Size(618, 340);
            dir = ReadInstallDir();
        }

        private static string ReadInstallDir()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\HuaXiaTieWei"))
                {
                    if (k != null)
                    {
                        var v = k.GetValue("InstallDir") as string;
                        if (!string.IsNullOrEmpty(v) && Directory.Exists(v)) return v;
                    }
                }
            }
            catch { }
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(Info.UninstallKey))
                {
                    if (k != null)
                    {
                        var v = k.GetValue("InstallLocation") as string;
                        if (!string.IsNullOrEmpty(v) && Directory.Exists(v)) return v;
                    }
                }
            }
            catch { }
            return Info.DefaultDir;
        }

        protected override void OnFrame()
        {
            if (shown < progress) shown += Math.Min(0.02f, progress - shown);
            if (stage == Stage.Done && iconScale > 0f)
            {
                iconScale -= 0.03f;
                iconAlpha -= 0.035f;
                if (iconScale < 0f) iconScale = 0f;
                if (iconAlpha < 0f) iconAlpha = 0f;
            }
            base.OnFrame();
        }

        // 火绒卸载界面的回收箱插画
        private void DrawBin(Graphics g, Point center, float scale, float alpha)
        {
            if (scale <= 0.01f || alpha <= 0.01f) return;
            GraphicsState st = g.Save();
            g.TranslateTransform(center.X, center.Y);
            g.ScaleTransform(scale, scale);

            int a = (int)(alpha * 255);

            // 光晕
            var glow = new Rectangle(-96, -96, 192, 192);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(glow);
                using (var pg = new PathGradientBrush(path))
                {
                    int pa = (int)(alpha * (46 + 14 * Math.Sin(clock * 2)));
                    pg.CenterColor = Color.FromArgb(pa, 255, 168, 60);
                    pg.SurroundColors = new Color[] { Color.FromArgb(0, 255, 168, 60) };
                    g.FillEllipse(pg, glow);
                }
            }

            // 箱盖
            using (var b = new LinearGradientBrush(new Rectangle(-42, -56, 84, 10), Color.FromArgb(a, 255, 206, 128), Color.FromArgb(a, 214, 138, 46), 90f))
                g.FillRectangle(b, -42, -56, 84, 8);
            using (var b = new SolidBrush(Color.FromArgb(a, 240, 178, 84)))
                g.FillRectangle(b, -10, -62, 20, 7);

            // 桶身（上宽下窄）
            var body = new PointF[] { new PointF(-36, -46), new PointF(36, -46), new PointF(29, 44), new PointF(-29, 44) };
            using (var b = new LinearGradientBrush(new Rectangle(-36, -46, 72, 90),
                Color.FromArgb((int)(a * 0.82), 255, 250, 232), Color.FromArgb((int)(a * 0.40), 255, 232, 182), 90f))
                g.FillPolygon(b, body);
            using (var pen = new Pen(Color.FromArgb(a, 250, 196, 112), 2.2f))
                g.DrawPolygon(pen, body);

            // 回收标志（三箭头）
            using (var pen = new Pen(Color.FromArgb(a, 255, 158, 40), 6f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                float rot = clock * 24f;
                for (int i = 0; i < 3; i++)
                {
                    g.DrawArc(pen, -24, -16, 48, 48, rot + i * 120 + 8, 74);
                    double ang = (rot + i * 120 + 84) * Math.PI / 180.0;
                    float px = (float)(Math.Cos(ang) * 24), py = (float)(Math.Sin(ang) * 24) + 8;
                    using (var b = new SolidBrush(Color.FromArgb(a, 255, 158, 40)))
                    {
                        var tri = new PointF[] {
                            new PointF(px + 8, py - 2),
                            new PointF(px - 7, py - 4),
                            new PointF(px + 1, py + 9) };
                        g.FillPolygon(b, tri);
                    }
                }
            }

            g.Restore(st);
        }

        // 卸载页背景：火绒官方卸载页的深海军蓝渐变
        protected override void DrawBackdrop(Graphics g)
        {
            var rect = new Rectangle(0, 0, Width, Height);
            using (var b = new LinearGradientBrush(rect, Color.FromArgb(0x3C, 0x4B, 0x5D), Color.FromArgb(0x21, 0x2C, 0x38), 40f))
                g.FillRectangle(b, rect);
            var halo = new Rectangle(-200, -260, 720, 660);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(halo);
                using (var pg = new PathGradientBrush(path))
                {
                    pg.CenterColor = Color.FromArgb(34, 150, 180, 200);
                    pg.SurroundColors = new Color[] { Color.FromArgb(0, 150, 180, 200) };
                    g.FillEllipse(pg, halo);
                }
            }
        }

        private void DrawWhiteButton(Graphics g, Rectangle r, string text, bool hover)
        {
            using (var path = Ui.Round(r, 3))
            using (var b = new SolidBrush(hover ? Color.White : Color.FromArgb(246, 246, 246)))
                g.FillPath(b, path);
            using (var f = new Font("微软雅黑", 10f, FontStyle.Bold))
            using (var b = new SolidBrush(Color.FromArgb(214, 96, 30)))
            {
                var fmt = new StringFormat();
                fmt.Alignment = StringAlignment.Center;
                fmt.LineAlignment = StringAlignment.Center;
                g.DrawString(text, f, b, r, fmt);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            DrawBackdrop(g);

            // 左侧发光回收箱（图标缩小淡出动画保留）
            DrawBin(g, new Point(150, 168), Math.Max(0f, iconScale) * 1.5f, Math.Max(0f, iconAlpha));

            int x = 272;
            using (var f = new Font("微软雅黑", 18f, FontStyle.Bold))
            using (var b = new SolidBrush(Color.FromArgb(245, 248, 248)))
                g.DrawString(Info.Product, f, b, x, 78);
            using (var f = new Font("微软雅黑", 8.5f))
            using (var b = new SolidBrush(Color.FromArgb(196, 206, 212)))
                g.DrawString(L.T("全面的电脑安全防护", "All-round PC protection"), f, b, x + 2, 116);
            DrawTopBar(g, "华夏铁卫");

            if (stage == Stage.Confirm)
            {
                using (var f = new Font("微软雅黑", 9f))
                using (var b = new SolidBrush(Color.FromArgb(214, 222, 226)))
                {
                    g.DrawString(L.T("亲爱的小伙伴：", "Dear user,"), f, b, x, 150);
                    g.DrawString(L.T("很遗憾没能符合你的要求。", "Sorry we did not meet your expectations."), f, b, x, 174);
                    g.DrawString(L.T("卸载后电脑将失去后台巡检与风险提醒。", "You will lose background patrol and risk notices."), f, b, x, 198);
                }
                using (var f = new Font("微软雅黑", 8f))
                using (var b = new SolidBrush(Color.FromArgb(158, 172, 180)))
                    g.DrawString(L.T("卸载位置：", "Location: ") + Tail(dir, 40), f, b, x, 226);

                rYes = new Rectangle(x, 252, 128, 34);
                DrawAccentButton(g, rYes, L.T("狠心卸载", "Uninstall"), hoverYes, true, 9.5f);
                rNo = new Rectangle(x + 144, 252, 108, 34);
                DrawWhiteButton(g, rNo, L.T("继续保护", "Keep it"), hoverNo);
            }
            else if (stage == Stage.Removing)
            {
                using (var f = new Font("微软雅黑", 16f, FontStyle.Bold))
                using (var b = new SolidBrush(Color.FromArgb(255, 176, 66)))
                    g.DrawString(L.T("正在卸载", "Uninstalling"), f, b, x, 146);
                using (var f = new Font("微软雅黑", 8.5f))
                using (var b = new SolidBrush(Color.FromArgb(196, 206, 212)))
                    g.DrawString(L.T("卸载后计算机将会失去我们的安全防护", "This PC will lose our protection after removal"), f, b, x + 1, 184);

                DrawBar(g, new Rectangle(x, 218, 300, 6), shown, L.T("已卸载 ", "Removed ") + (int)(shown * 100) + "%");

                using (var f = new Font("微软雅黑", 8f))
                using (var b = new SolidBrush(Color.FromArgb(158, 172, 180)))
                    g.DrawString(status, f, b, x, 252);
            }
            else
            {
                using (var f = new Font("微软雅黑", 12f, FontStyle.Bold))
                using (var b = new SolidBrush(Color.FromArgb(255, 176, 66)))
                    g.DrawString(L.T("卸载完成", "Uninstall complete"), f, b, x, 146);
                using (var f = new Font("微软雅黑", 8.5f))
                using (var b = new SolidBrush(Color.FromArgb(196, 206, 212)))
                {
                    g.DrawString(L.T("后台巡检与开机自启已移除。", "Background patrol and auto-start removed."), f, b, x + 1, 176);
                    g.DrawString(L.T("如果哪天需要，欢迎再装回来。", "You are welcome back anytime."), f, b, x + 1, 196);
                }

                rFinish = new Rectangle(x, 226, 128, 32);
                DrawWhiteButton(g, rFinish, L.T("后会有期", "See you"), hoverFinish);
            }
        }

        private static string Tail(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.Length <= max) return s;
            return "…" + s.Substring(s.Length - max);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool y = rYes.Contains(e.Location), n = rNo.Contains(e.Location), fi = rFinish.Contains(e.Location);
            if (y != hoverYes || n != hoverNo || fi != hoverFinish)
            {
                hoverYes = y; hoverNo = n; hoverFinish = fi;
                Invalidate();
            }
            if (y || n || fi) Cursor = Cursors.Hand;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (HandleLangClick(e)) return;
            if (stage == Stage.Confirm)
            {
                if (rNo.Contains(e.Location)) { Close(); return; }
                if (rYes.Contains(e.Location)) { StartRemove(); return; }
            }
            else if (stage == Stage.Done)
            {
                if (rFinish.Contains(e.Location)) { Close(); return; }
            }
        }

        private void StartRemove()
        {
            stage = Stage.Removing;
            progress = 0.02f; shown = 0.02f;
            status = "正在结束正在运行的程序…";
            Invalidate();

            Thread th = new Thread(delegate()
            {
                try
                {
                    DoRemove();
                }
                catch (Exception)
                {
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            stage = Stage.Done;
                            iconScale = 1f; iconAlpha = 1f;
                            Invalidate();
                        });
                    }
                    catch { }
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        private void DoRemove()
        {
            try
            {
                foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Info.ExeName)))
                {
                    try { p.Kill(); } catch { }
                }
            }
            catch { }

            progress = 0.25f; status = "正在删除快捷方式…";
            try
            {
                string lnkStart = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Info.Product + ".lnk");
                string lnkDesk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Info.Product + ".lnk");
                if (File.Exists(lnkStart)) File.Delete(lnkStart);
                if (File.Exists(lnkDesk)) File.Delete(lnkDesk);
            }
            catch { }

            progress = 0.5f; status = "正在移除开机自启与注册表项…";
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (k != null)
                    {
                        if (k.GetValue("HuaXiaTieWei") != null) k.DeleteValue("HuaXiaTieWei", false);
                        if (k.GetValue("PlayFunFileCleanTool") != null) k.DeleteValue("PlayFunFileCleanTool", false);
                    }
                }
            }
            catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\HuaXiaTieWei", false); } catch { }
            try { Registry.LocalMachine.DeleteSubKeyTree(Info.UninstallKey, false); } catch { }

            progress = 0.75f; status = "正在删除文件…";
            try
            {
                foreach (var f in Directory.GetFiles(dir))
                {
                    try
                    {
                        if (string.Equals(Path.GetFileName(f), Info.UninstallName, StringComparison.OrdinalIgnoreCase)) continue;
                        File.Delete(f);
                    }
                    catch { }
                }
                foreach (var d in Directory.GetDirectories(dir))
                {
                    try { Directory.Delete(d, true); } catch { }
                }
            }
            catch { }

            progress = 1f; status = "卸载完成";
            Thread.Sleep(400);

            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    stage = Stage.Done;
                    iconScale = 1f;
                    iconAlpha = 1f;
                });
            }
            catch { }

            try { Process.Start("cmd.exe", "/c timeout /t 3 >nul & rmdir /s /q \"" + dir + "\""); }
            catch { }
        }
    }

    #endregion
}
