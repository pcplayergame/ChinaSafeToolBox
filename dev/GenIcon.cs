using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

class GenIcon
{
    static void Main()
    {
        int[] sizes = { 16, 32, 48, 64, 128, 256 };
        var images = new System.Collections.Generic.List<byte[]>();

        foreach (int size in sizes)
        {
            using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                g.Clear(Color.Transparent);

                int pad = (int)(size * 0.06);
                int rectSize = size - pad * 2;
                int radius = (int)(rectSize * 0.22);

                // 紫色渐变圆角方块
                using (var path = RoundedRect(pad, pad, rectSize, rectSize, radius))
                using (var brush = new LinearGradientBrush(
                    new Rectangle(pad, pad, rectSize, rectSize),
                    Color.FromArgb(160, 80, 200),
                    Color.FromArgb(90, 40, 140),
                    LinearGradientMode.Vertical))
                {
                    g.FillPath(brush, path);
                }

                // 白色 "PF" 文字
                float fontSize = size * 0.42f;
                using (var font = new Font("Arial Bold", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    var text = "PF";
                    var sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    using (var tb = new SolidBrush(Color.White))
                    {
                        g.DrawString(text, font, tb, new RectangleF(0, 0, size, size), sf);
                    }
                }

                // 右下角蓝色圆形徽章 + "A"
                float badgeSize = size * 0.32f;
                float bx = size - badgeSize - pad * 0.5f;
                float by = size - badgeSize - pad * 0.5f;
                using (var badgeBrush = new SolidBrush(Color.FromArgb(40, 140, 230)))
                {
                    g.FillEllipse(badgeBrush, bx, by, badgeSize, badgeSize);
                }
                using (var badgeBorder = new Pen(Color.White, Math.Max(1, size * 0.02f)))
                {
                    g.DrawEllipse(badgeBorder, bx, by, badgeSize, badgeSize);
                }
                float afontSize = badgeSize * 0.6f;
                using (var afont = new Font("Arial Bold", afontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    var sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    using (var ab = new SolidBrush(Color.White))
                    {
                        g.DrawString("A", afont, ab, new RectangleF(bx, by, badgeSize, badgeSize), sf);
                    }
                }

                images.Add(EncodeBmpForIco(bmp));
            }
        }

        using (var fs = new FileStream("app.ico", FileMode.Create))
        using (var bw = new BinaryWriter(fs))
        {
            bw.Write((short)0);
            bw.Write((short)1);
            bw.Write((short)images.Count);
            int offset = 6 + 16 * images.Count;
            for (int i = 0; i < images.Count; i++)
            {
                int s = sizes[i];
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((short)1);
                bw.Write((short)32);
                bw.Write(images[i].Length);
                bw.Write(offset);
                offset += images[i].Length;
            }
            foreach (var img in images) bw.Write(img);
        }

        // 同时保存一张 PNG 供预览
        using (var preview = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(preview))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            int pad = 15;
            int rectSize = 256 - pad * 2;
            int radius = (int)(rectSize * 0.22);
            using (var path = RoundedRect(pad, pad, rectSize, rectSize, radius))
            using (var brush = new LinearGradientBrush(new Rectangle(pad, pad, rectSize, rectSize),
                Color.FromArgb(160, 80, 200), Color.FromArgb(90, 40, 140), LinearGradientMode.Vertical))
            {
                g.FillPath(brush, path);
            }
            using (var font = new Font("Arial Bold", 110, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                var sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                using (var tb = new SolidBrush(Color.White))
                    g.DrawString("PF", font, tb, new RectangleF(0, 0, 256, 256), sf);
            }
            float badgeSize = 256 * 0.32f;
            float bx = 256 - badgeSize - 7;
            float by = 256 - badgeSize - 7;
            using (var bb = new SolidBrush(Color.FromArgb(40, 140, 230)))
                g.FillEllipse(bb, bx, by, badgeSize, badgeSize);
            using (var bp = new Pen(Color.White, 2))
                g.DrawEllipse(bp, bx, by, badgeSize, badgeSize);
            using (var af = new Font("Arial Bold", badgeSize * 0.6f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                var sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                using (var ab = new SolidBrush(Color.White))
                    g.DrawString("A", af, ab, new RectangleF(bx, by, badgeSize, badgeSize), sf);
            }
            preview.Save("icon_preview.png", ImageFormat.Png);
        }

        Console.WriteLine("app.ico and icon_preview.png generated.");
    }

    static GraphicsPath RoundedRect(int x, int y, int w, int h, int r)
    {
        var path = new GraphicsPath();
        int d = r * 2;
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    static byte[] EncodeBmpForIco(Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        var rect = new Rectangle(0, 0, w, h);
        var bmpData = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int stride = bmpData.Stride;
        byte[] pixels = new byte[stride * h];
        Marshal.Copy(bmpData.Scan0, pixels, 0, pixels.Length);
        bmp.UnlockBits(bmpData);

        int xorStride = ((w * 4 + 3) / 4) * 4;
        byte[] xorMask = new byte[xorStride * h];
        for (int y = 0; y < h; y++)
        {
            int srcRow = y * stride;
            int dstRow = (h - 1 - y) * xorStride;
            for (int x = 0; x < w; x++)
            {
                int s = srcRow + x * 4, d = dstRow + x * 4;
                xorMask[d] = pixels[s]; xorMask[d + 1] = pixels[s + 1];
                xorMask[d + 2] = pixels[s + 2]; xorMask[d + 3] = pixels[s + 3];
            }
        }

        int andStride = ((w + 31) / 32) * 4;
        byte[] andMask = new byte[andStride * h];
        for (int y = 0; y < h; y++)
        {
            int srcRow = y * stride;
            int dstRow = (h - 1 - y) * andStride;
            for (int x = 0; x < w; x++)
            {
                if (pixels[srcRow + x * 4 + 3] == 0)
                {
                    andMask[dstRow + x / 8] |= (byte)(1 << (7 - x % 8));
                }
            }
        }

        byte[] header = new byte[40];
        BitConverter.GetBytes(40).CopyTo(header, 0);
        BitConverter.GetBytes(w).CopyTo(header, 4);
        BitConverter.GetBytes(h * 2).CopyTo(header, 8);
        BitConverter.GetBytes((short)1).CopyTo(header, 12);
        BitConverter.GetBytes((short)32).CopyTo(header, 14);

        byte[] result = new byte[40 + xorMask.Length + andMask.Length];
        header.CopyTo(result, 0);
        xorMask.CopyTo(result, 40);
        andMask.CopyTo(result, 40 + xorMask.Length);
        return result;
    }
}
