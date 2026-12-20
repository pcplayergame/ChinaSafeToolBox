using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

class GenBackground
{
    static void Main()
    {
        int w = 800, h = 600;
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 深蓝渐变背景
            using (var bg = new LinearGradientBrush(
                new Rectangle(0, 0, w, h),
                Color.FromArgb(20, 30, 60),
                Color.FromArgb(40, 70, 130),
                LinearGradientMode.ForwardDiagonal))
            {
                g.FillRectangle(bg, 0, 0, w, h);
            }

            // 散景光晕
            var rand = new Random(42);
            for (int i = 0; i < 30; i++)
            {
                int cx = rand.Next(w);
                int cy = rand.Next(h);
                int r = rand.Next(20, 80);
                int alpha = rand.Next(15, 50);
                using (var glow = new RadialGradient(cx, cy, r, Color.FromArgb(alpha, 120, 180, 255), Color.Transparent))
                {
                    g.FillEllipse(glow.Brush, cx - r, cy - r, r * 2, r * 2);
                }
            }

            // 抽象蓝色花朵
            DrawFlower(g, 120, 140, 70, Color.FromArgb(180, 80, 160, 230), Color.FromArgb(120, 150, 200, 255));
            DrawFlower(g, 680, 120, 55, Color.FromArgb(160, 60, 140, 220), Color.FromArgb(100, 130, 190, 255));
            DrawFlower(g, 60, 480, 90, Color.FromArgb(200, 70, 150, 240), Color.FromArgb(140, 160, 210, 255));
            DrawFlower(g, 720, 460, 60, Color.FromArgb(170, 90, 170, 230), Color.FromArgb(110, 140, 200, 255));
            DrawFlower(g, 400, 300, 110, Color.FromArgb(150, 100, 180, 240), Color.FromArgb(90, 120, 180, 255));
            DrawFlower(g, 250, 500, 45, Color.FromArgb(190, 80, 170, 230), Color.FromArgb(130, 150, 200, 255));
            DrawFlower(g, 550, 80, 40, Color.FromArgb(160, 70, 160, 220), Color.FromArgb(100, 130, 190, 255));

            // 茎叶线条
            using (var pen = new Pen(Color.FromArgb(60, 80, 160, 220), 2))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawCurve(pen, new Point[] { new Point(120, 200), new Point(160, 350), new Point(140, 480) });
                g.DrawCurve(pen, new Point[] { new Point(680, 170), new Point(650, 310), new Point(680, 420) });
                g.DrawCurve(pen, new Point[] { new Point(60, 380), new Point(180, 350), new Point(300, 400) });
                g.DrawCurve(pen, new Point[] { new Point(720, 400), new Point(600, 380), new Point(500, 420) });
            }

            bmp.Save("background.png", ImageFormat.Png);
        }
        Console.WriteLine("background.png generated: " + new FileInfo("background.png").Length + " bytes");
    }

    // 绘制抽象花朵：中心圆 + 多片花瓣
    static void DrawFlower(Graphics g, int cx, int cy, int size, Color petalColor, Color centerColor)
    {
        int petals = 6;
        float petalLen = size * 0.9f;
        float petalWid = size * 0.35f;

        for (int i = 0; i < petals; i++)
        {
            double angle = (2 * Math.PI * i) / petals;
            float px = cx + (float)Math.Cos(angle) * petalLen * 0.5f;
            float py = cy + (float)Math.Sin(angle) * petalLen * 0.5f;

            using (var path = new GraphicsPath())
            {
                path.AddEllipse(px - petalLen / 2, py - petalWid / 2, petalLen, petalWid);
                using (var mx = new Matrix())
                {
                    mx.RotateAt((float)(angle * 180 / Math.PI), new PointF(px, py));
                    path.Transform(mx);
                }
                using (var brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = Color.FromArgb(200, 200, 230, 255);
                    brush.SurroundColors = new Color[] { petalColor };
                    g.FillPath(brush, path);
                }
            }
        }

        // 花心
        int cr = (int)(size * 0.28);
        using (var centerBrush = new RadialGradient(cx, cy, cr, centerColor, Color.FromArgb(60, 100, 160, 220)))
        {
            g.FillEllipse(centerBrush.Brush, cx - cr, cy - cr, cr * 2, cr * 2);
        }
    }
}

// 简易径向渐变
class RadialGradient : IDisposable
{
    public Brush Brush;
    private GraphicsPath _path;
    private PathGradientBrush _pgb;
    public RadialGradient(int cx, int cy, int r, Color center, Color edge)
    {
        _path = new GraphicsPath();
        _path.AddEllipse(cx - r, cy - r, r * 2, r * 2);
        _pgb = new PathGradientBrush(_path);
        _pgb.CenterColor = center;
        _pgb.SurroundColors = new Color[] { edge };
        Brush = _pgb;
    }
    public void Dispose()
    {
        if (_pgb != null) _pgb.Dispose();
        if (_path != null) _path.Dispose();
    }
}
