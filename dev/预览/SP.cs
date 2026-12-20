using System;
using System.Drawing;

class SP
{
    static void Main(string[] a)
    {
        using (var b = new Bitmap(a[0]))
        {
            Console.WriteLine(b.Width + "x" + b.Height);
            for (int i = 1; i < a.Length; i++)
            {
                var p = a[i].Split(',');
                int x = int.Parse(p[0]), y = int.Parse(p[1]);
                var c = b.GetPixel(Math.Min(x, b.Width - 1), Math.Min(y, b.Height - 1));
                Console.WriteLine(x + "," + y + " = #" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"));
            }
            // 逐行/逐列平均亮度剖面（排除中间文字区）
            Console.WriteLine("-- 每20px列均值(取y=30..90) --");
            for (int x = 0; x < b.Width; x += 20)
            {
                long r = 0, gg = 0, bb = 0; int n = 0;
                for (int y = 30; y < 90; y++) { var c = b.GetPixel(x, y); r += c.R; gg += c.G; bb += c.B; n++; }
                Console.WriteLine("x=" + x + " #" + (r / n).ToString("X2") + (gg / n).ToString("X2") + (bb / n).ToString("X2"));
            }
            Console.WriteLine("-- 每20px行均值(取x=100..180) --");
            for (int y = 0; y < b.Height; y += 20)
            {
                long r = 0, gg = 0, bb = 0; int n = 0;
                for (int x = 100; x < 180; x++) { var c = b.GetPixel(x, y); r += c.R; gg += c.G; bb += c.B; n++; }
                Console.WriteLine("y=" + y + " #" + (r / n).ToString("X2") + (gg / n).ToString("X2") + (bb / n).ToString("X2"));
            }
        }
    }
}
