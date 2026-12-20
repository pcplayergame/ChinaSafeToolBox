using System;
using System.Drawing;

class Probe2
{
    static void Main(string[] args)
    {
        using (var bmp = new Bitmap(args[0]))
        {
            int w = bmp.Width, h = bmp.Height;
            Console.WriteLine("size=" + w + "x" + h);
            Bbox(bmp, 0, 0, 60, 60, "logo");
            Bbox(bmp, 150, 180, 520, 300, "button");
            Bbox(bmp, 0, 370, w, h, "bottom");

            Console.WriteLine("-- 背景横向（y=60）--");
            for (int x = 0; x < w; x += 40) Console.WriteLine("  x=" + x + " " + Hex(bmp.GetPixel(x, 60)));
            Console.WriteLine("-- 背景纵向（x=330）--");
            for (int y = 0; y < h; y += 40) Console.WriteLine("  y=" + y + " " + Hex(bmp.GetPixel(330, y)));
            Console.WriteLine("-- 顶点亮度（x=330）--");
            for (int y = 40; y <= 140; y += 10) Console.WriteLine("  y=" + y + " " + Hex(bmp.GetPixel(330, y)));

            Console.WriteLine("-- 按钮内部取色 --");
            for (int y = 225; y <= 270; y += 6) Console.WriteLine("  y=" + y + " " + Hex(bmp.GetPixel(330, y)));

            Console.WriteLine("-- 文字取色 --");
            Console.WriteLine("  title " + Hex(bmp.GetPixel(300, 160)));
            Console.WriteLine("  sub   " + Hex(bmp.GetPixel(300, 210)));
        }
    }

    static string Hex(Color c) { return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }

    static void Bbox(Bitmap bmp, int x0, int y0, int x1, int y1, string tag)
    {
        int minX = 9999, minY = 9999, maxX = -1, maxY = -1;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                Color c = bmp.GetPixel(x, y);
                if (c.R > 185 && c.G > 85 && c.G < 190 && c.B < 120 && (c.R - c.B) > 90)
                {
                    if (x < minX) minX = x; if (y < minY) minY = y;
                    if (x > maxX) maxX = x; if (y > maxY) maxY = y;
                }
            }
        Console.WriteLine("orange[" + tag + "] = " + minX + "," + minY + " - " + maxX + "," + maxY +
            "  size=" + (maxX - minX + 1) + "x" + (maxY - minY + 1));
    }
}
