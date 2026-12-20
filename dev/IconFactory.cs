using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PlayFunFileCleanTool
{
    // 图标工厂：全部用 GDI+ 画，不依赖外部图片
    public static class IconFactory
    {
        public static Bitmap Create(string kind, Color colorA, Color colorB, int size)
        {
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                var rect = new Rectangle(0, 0, size - 1, size - 1);
                using (var path = RoundRect(rect, size / 4))
                using (var brush = new LinearGradientBrush(rect, colorA, colorB, 55f))
                {
                    g.FillPath(brush, path);
                }

                float s = size;
                using (var pen = new Pen(Color.FromArgb(235, 255, 255, 255), Math.Max(1.6f, s * 0.055f)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;

                    if (kind == "clean")            // 文件清理：文件夹 + 星光
                    {
                        var p = new GraphicsPath();
                        p.AddLines(new PointF[]
                        {
                            new PointF(s*0.24f, s*0.40f),
                            new PointF(s*0.24f, s*0.32f),
                            new PointF(s*0.43f, s*0.32f),
                            new PointF(s*0.49f, s*0.38f),
                            new PointF(s*0.76f, s*0.38f),
                            new PointF(s*0.76f, s*0.40f)
                        });
                        g.DrawPath(pen, p);
                        g.DrawRectangle(pen, s*0.24f, s*0.40f, s*0.52f, s*0.28f);
                        g.DrawLine(pen, s*0.63f, s*0.20f, s*0.63f, s*0.28f);
                        g.DrawLine(pen, s*0.59f, s*0.24f, s*0.67f, s*0.24f);
                    }
                    else if (kind == "memory")      // 内存清理：芯片
                    {
                        g.DrawRectangle(pen, s*0.30f, s*0.30f, s*0.40f, s*0.40f);
                        for (int i = 0; i < 3; i++)
                        {
                            float y = s * (0.38f + i * 0.12f);
                            g.DrawLine(pen, s*0.18f, y, s*0.30f, y);
                            g.DrawLine(pen, s*0.70f, y, s*0.82f, y);
                        }
                        g.DrawLine(pen, s*0.46f, s*0.12f, s*0.46f, s*0.30f);
                        g.DrawLine(pen, s*0.54f, s*0.12f, s*0.54f, s*0.30f);
                        g.DrawLine(pen, s*0.46f, s*0.70f, s*0.46f, s*0.88f);
                        g.DrawLine(pen, s*0.54f, s*0.70f, s*0.54f, s*0.88f);
                    }
                    else if (kind == "virus")       // 病毒检测：盾牌 + 放大镜
                    {
                        var p = new GraphicsPath();
                        p.AddLines(new PointF[]
                        {
                            new PointF(s*0.50f, s*0.18f),
                            new PointF(s*0.76f, s*0.28f),
                            new PointF(s*0.76f, s*0.52f),
                            new PointF(s*0.50f, s*0.80f),
                            new PointF(s*0.24f, s*0.52f),
                            new PointF(s*0.24f, s*0.28f)
                        });
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                        g.DrawEllipse(pen, s*0.41f, s*0.38f, s*0.18f, s*0.18f);
                        g.DrawLine(pen, s*0.57f, s*0.54f, s*0.64f, s*0.62f);
                    }
                    else if (kind == "pending")     // 待确认：清单
                    {
                        g.DrawRectangle(pen, s*0.26f, s*0.22f, s*0.48f, s*0.56f);
                        for (int i = 0; i < 3; i++)
                        {
                            float y = s * (0.38f + i * 0.13f);
                            g.FillEllipse(Brushes.White, s*0.33f, y - s*0.02f, s*0.05f, s*0.05f);
                            g.DrawLine(pen, s*0.43f, y, s*0.66f, y);
                        }
                    }
                    else if (kind == "exit")        // 退出
                    {
                        g.DrawArc(pen, s*0.26f, s*0.26f, s*0.48f, s*0.48f, 60, 240);
                        g.DrawLine(pen, s*0.50f, s*0.22f, s*0.50f, s*0.50f);
                    }
                    else if (kind == "settings")    // 设置
                    {
                        g.DrawEllipse(pen, s*0.38f, s*0.38f, s*0.24f, s*0.24f);
                        for (int i = 0; i < 8; i++)
                        {
                            double a = Math.PI / 4 * i;
                            float x1 = (float)(s*0.50f + Math.Cos(a) * s*0.20f);
                            float y1 = (float)(s*0.50f + Math.Sin(a) * s*0.20f);
                            float x2 = (float)(s*0.50f + Math.Cos(a) * s*0.29f);
                            float y2 = (float)(s*0.50f + Math.Sin(a) * s*0.29f);
                            g.DrawLine(pen, x1, y1, x2, y2);
                        }
                    }
                }
            }
            return bmp;
        }

        public static GraphicsPath RoundRect(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            if (d <= 0) { path.AddRectangle(rect); return path; }
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // 图标磁贴按钮：图标 + 主标题 + 说明 + 右侧箭头
    public class TileButton : Control
    {
        private bool _hover;
        private Image _icon;
        public string Detail = "";
        public Color Accent = Color.FromArgb(70, 140, 255);

        public TileButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                     | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Height = 76;
        }

        public Image Icon
        {
            get { return _icon; }
            set { _icon = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = IconFactory.RoundRect(rect, 10))
            {
                using (var brush = new LinearGradientBrush(rect,
                    _hover ? Color.FromArgb(238, 245, 255) : Color.FromArgb(252, 253, 255),
                    _hover ? Color.FromArgb(214, 231, 255) : Color.FromArgb(238, 243, 252), 90f))
                {
                    g.FillPath(brush, path);
                }
                using (var pen = new Pen(_hover ? Accent : Color.FromArgb(208, 219, 236), 1.4f))
                {
                    g.DrawPath(pen, path);
                }
            }

            if (_icon != null)
                g.DrawImage(_icon, new Rectangle(14, (Height - 44) / 2, 44, 44));

            using (var f1 = new Font("微软雅黑", 11.5f, FontStyle.Bold))
            using (var f2 = new Font("微软雅黑", 8.5f))
            using (var b1 = new SolidBrush(Color.FromArgb(32, 45, 70)))
            using (var b2 = new SolidBrush(Color.FromArgb(120, 135, 160)))
            {
                g.DrawString(Text, f1, b1, 70, Height / 2f - 22);
                g.DrawString(Detail, f2, b2, 71, Height / 2f + 4);
            }

            // 右侧箭头
            using (var pen = new Pen(Color.FromArgb(150, 170, 200), 2f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float cx = Width - 22, cy = Height / 2f;
                g.DrawLine(pen, cx - 5, cy - 6, cx + 1, cy);
                g.DrawLine(pen, cx + 1, cy, cx - 5, cy + 6);
            }
        }
    }
}
