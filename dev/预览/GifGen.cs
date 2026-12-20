using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// 生成「华夏铁卫」安装程序用的动画底图（深灰底 + 顶部青色光晕 + 缓慢流动的斜向微光）
// 逐像素解析式渲染，避免 PathGradientBrush 的色带与边界问题；8bpp 索引色 + 有序抖动
class GifGen
{
    static readonly Color Base = Color.FromArgb(0x24, 0x24, 0x24);
    static readonly Color Teal = Color.FromArgb(0x14, 0x45, 0x4A);
    static readonly Color TealHi = Color.FromArgb(0x1B, 0x54, 0x59);
    static readonly float[,] Bayer = new float[4, 4] { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };

    static void Main(string[] args)
    {
        string outFile = args[0];
        int w = args.Length > 1 ? int.Parse(args[1]) : 660;
        int h = args.Length > 2 ? int.Parse(args[2]) : 422;
        int frames = 48;

        Color[] palette = BuildPalette();

        ImageCodecInfo gifCodec = null;
        foreach (var c in ImageCodecInfo.GetImageEncoders())
            if (c.FormatID == ImageFormat.Gif.Guid) gifCodec = c;

        var ep = new EncoderParameters(1);
        Bitmap first = null;

        for (int f = 0; f < frames; f++)
        {
            float t = f / (float)frames;
            Bitmap src = RenderFrame(w, h, t);
            if (Environment.GetEnvironmentVariable("GIFDBG") == "1" && f == 24) src.Save("dbg_frame.png", ImageFormat.Png);
            Bitmap idx = ToIndexed(src, palette);
            src.Dispose();
            SetFrameDelay(idx, 8);

            if (f == 0)
            {
                ep.Param[0] = new EncoderParameter(Encoder.SaveFlag, (long)EncoderValue.MultiFrame);
                idx.Save(outFile, gifCodec, ep);
                first = idx;
            }
            else
            {
                ep.Param[0] = new EncoderParameter(Encoder.SaveFlag, (long)EncoderValue.FrameDimensionTime);
                first.SaveAdd(idx, ep);
                idx.Dispose();
            }
            Console.Write(".");
        }
        Console.WriteLine();
        first.Dispose();
        Console.WriteLine("生成 " + outFile + " " + new System.IO.FileInfo(outFile).Length + " B");
    }

    static Bitmap RenderFrame(int w, int h, float t)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        var rect = new Rectangle(0, 0, w, h);
        BitmapData bd = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        int stride = bd.Stride;
        byte[] buf = new byte[stride * h];

        float sx = w / 660f, sy = h / 422f;          // 以 660x422 为设计基准
        float ph = (float)Math.Sin(t * Math.PI * 2);
        float cx = 330f, cy = 70f + ph * 8f;
        float rx = 320f, ry = 235f;
        float breath = 1f + ph * 0.05f;
        float phase = t * 2f * (float)Math.PI;

        for (int y = 0; y < h; y++)
        {
            int row = y * stride;
            float vy = (y / sy - cy) / ry;
            for (int x = 0; x < w; x++)
            {
                float vx = (x / sx - cx) / rx;
                float d = (float)Math.Sqrt(vx * vx + vy * vy);
                float a = (float)Math.Exp(-Math.Pow(d, 1.7) * 2.2) * breath;
                if (a > 1f) a = 1f;

                // 斜向缓慢流动的微光（幅度很小，只做“活着”的感觉）
                float flow = (x / sx) * 0.55f + (y / sy) * 1.0f;
                float band1 = (float)Math.Exp(-Math.Pow((flow - (phase * 260f % 1500f) + 200f) / 150f, 2)) * 7f;
                float band2 = (float)Math.Exp(-Math.Pow((flow - ((phase + 3.14f) * 260f % 1500f) + 200f) / 180f, 2)) * 5f;
                float lift = band1 + band2;

                // 顶部极轻微的高光，贴近火绒顶部略亮于底色的观感
                float topLift = y < 70 * sy ? (1f - y / (70f * sy)) * 6f : 0f;

                float r = Base.R + (Teal.R - Base.R) * a;
                float g = Base.G + (Teal.G - Base.G) * a;
                float b = Base.B + (Teal.B - Base.B) * a;

                // 中心更亮一点（向 TealHi 过渡）
                if (a > 0.55f)
                {
                    float k = (a - 0.55f) / 0.45f * 0.5f;
                    r += (TealHi.R - Teal.R) * k;
                    g += (TealHi.G - Teal.G) * k;
                    b += (TealHi.B - Teal.B) * k;
                }

                r += lift + topLift; g += lift + topLift * 1.1f; b += lift + topLift * 1.2f;

                int o = row + x * 3;
                buf[o] = Clamp(b); buf[o + 1] = Clamp(g); buf[o + 2] = Clamp(r);
            }
        }

        Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
        bmp.UnlockBits(bd);
        return bmp;
    }

    static byte Clamp(float v)
    {
        int i = (int)v;
        if (i < 0) i = 0; if (i > 255) i = 255;
        return (byte)i;
    }

    static void SetFrameDelay(Image img, int centiseconds)
    {
        try
        {
            var pi = (PropertyItem)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(PropertyItem));
            var t = typeof(PropertyItem);
            SetField(t, pi, new string[] { "id", "_id" }, 0x5100);
            SetField(t, pi, new string[] { "type", "_type" }, (short)4);
            SetField(t, pi, new string[] { "len", "_len" }, 4);
            SetField(t, pi, new string[] { "value", "_value" }, BitConverter.GetBytes(centiseconds));
            img.SetPropertyItem(pi);
        }
        catch { }
    }

    static void SetField(Type t, object obj, string[] names, object v)
    {
        foreach (var n in names)
        {
            var fi = t.GetField(n, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (fi != null) { fi.SetValue(obj, v); return; }
        }
    }

    static Color[] BuildPalette()
    {
        var pal = new Color[256];
        for (int i = 0; i < 256; i++)
        {
            float k = i / 255f;
            if (k <= 0.85f)
            {
                float t = k / 0.85f;
                pal[i] = Color.FromArgb(
                    (int)(Base.R + (Teal.R - Base.R) * t),
                    (int)(Base.G + (Teal.G - Base.G) * t),
                    (int)(Base.B + (Teal.B - Base.B) * t));
            }
            else
            {
                float t = (k - 0.85f) / 0.15f;
                pal[i] = Color.FromArgb(
                    (int)(Teal.R + (TealHi.R + 6 - Teal.R) * t),
                    (int)(Teal.G + (TealHi.G + 8 - Teal.G) * t),
                    (int)(Teal.B + (TealHi.B + 8 - Teal.B) * t));
            }
        }
        return pal;
    }

    static Bitmap ToIndexed(Bitmap src, Color[] palette)
    {
        int w = src.Width, h = src.Height;
        var dst = new Bitmap(w, h, PixelFormat.Format8bppIndexed);
        ColorPalette cp = dst.Palette;
        for (int i = 0; i < 256; i++) cp.Entries[i] = palette[i];
        dst.Palette = cp;

        var rect = new Rectangle(0, 0, w, h);
        BitmapData sd = src.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        BitmapData dd = dst.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format8bppIndexed);
        int ss = sd.Stride, ds = dd.Stride;
        byte[] sbuf = new byte[ss * h];
        byte[] dbuf = new byte[ds * h];
        Marshal.Copy(sd.Scan0, sbuf, 0, sbuf.Length);

        float span = (Teal.G - Base.G);
        float span2 = Math.Max(1f, (TealHi.G + 8 - Teal.G));
        for (int y = 0; y < h; y++)
        {
            int srow = y * ss, drow = y * ds;
            for (int x = 0; x < w; x++)
            {
                int g = sbuf[srow + x * 3 + 1];
                float k;
                if (g <= Teal.G) k = (g - Base.G) / span * 0.85f;
                else k = 0.85f + (g - Teal.G) / span2 * 0.15f;
                if (k < 0f) k = 0f;
                if (k > 1f) k = 1f;
                float v = k * 255f;
                float d = (Bayer[y & 3, x & 3] / 16f - 0.47f) * 2.0f;
                int idx = (int)(v + d);
                if (idx < 0) idx = 0; if (idx > 255) idx = 255;
                dbuf[drow + x] = (byte)idx;
            }
        }

        Marshal.Copy(dbuf, 0, dd.Scan0, dbuf.Length);
        src.UnlockBits(sd);
        dst.UnlockBits(dd);
        return dst;
    }
}
