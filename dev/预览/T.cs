using System;
using System.Drawing;
using System.Drawing.Drawing2D;

class T
{
    static void Main()
    {
        try
        {
            var bmp = new Bitmap(330, 211);
            using (var g = Graphics.FromImage(bmp))
            {
                var gr = new RectangleF(-40, 72 - 300, 330 + 80, 620);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(gr);
                    using (var pg = new PathGradientBrush(path))
                    {
                        pg.CenterColor = Color.FromArgb(255, 20, 69, 74);
                        pg.SurroundColors = new Color[] { Color.FromArgb(0, 20, 69, 74) };
                        Console.WriteLine("ok1");
                        pg.Blend = new Blend(3);
                        Console.WriteLine("ok2");
                        pg.Blend.Positions = new float[] { 0f, 0.45f, 1f };
                        Console.WriteLine("ok3");
                        pg.Blend.Factors = new float[] { 1f, 0.62f, 0f };
                        Console.WriteLine("ok4");
                    }
                }
            }
        }
        catch (Exception ex) { Console.WriteLine("EX: " + ex.GetType().FullName + " | " + ex.Message); }
    }
}
