using System;
using System.Drawing;

class Probe
{
    static void Main(string[] args)
    {
        using (var bmp = new Bitmap(args[0]))
        {
            Console.WriteLine("size=" + bmp.Width + "x" + bmp.Height);
            int w = bmp.Width, h = bmp.Height;

            // 采样背景
            string[] pts = { "10,10", "10,200", "330,60", "330,210", "330,330", "650,10", "650,210", "650,410", "100,420", "330,415", "20,380", "640,140" };
            foreach (var p in pts)
            {
                var a = p.Split(',');
                Color c = bmp.GetPixel(int.Parse(a[0]), int.Parse(a[1]));
                Console.WriteLine("bg(" + p + ") = #" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"));
            }

            // 橙色区域包围盒（按钮/协议字）
            int minX = w, minY = h, maxX = -1, maxY = -1;
            long rs = 0, gs = 0, bs = 0; int n = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    if (c.R > 190 && c.G > 90 && c.G < 185 && c.B < 110 && (c.R - c.B) > 110)
                    {
                        if (x < minX) minX = x; if (y < minY) minY = y;
                        if (x > maxX) maxX = x; if (y > maxY) maxY = y;
                        rs += c.R; gs += c.G; bs += c.B; n++;
                    }
                }
            if (n > 0)
                Console.WriteLine("orange bbox=" + minX + "," + minY + "-" + maxX + "," + maxY + " avg=#" +
                    (rs / n).ToString("X2") + (gs / n).ToString("X2") + (bs / n).ToString("X2") + " px=" + n);

            // 每行亮像素数量，找出文字行
            for (int y = 0; y < h; y += 2)
            {
                int bright = 0, firstX = -1, lastX = -1;
                for (int x = 0; x < w; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    if (c.R > 175 && c.G > 175 && c.B > 175)
                    {
                        bright++;
                        if (firstX < 0) firstX = x;
                        lastX = x;
                    }
                }
                if (bright > 12)
                    Console.WriteLine("row y=" + y + " bright=" + bright + " x=" + firstX + "-" + lastX);
            }
        }
    }
}
