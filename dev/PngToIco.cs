using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

class PngToIco
{
    static void Main(string[] args)
    {
        string src = "icon.png";
        string dst = "app.ico";
        int[] sizes = { 16, 32, 48, 64, 128, 256 };

        using (var srcBmp = new Bitmap(src))
        {
            var images = new System.Collections.Generic.List<byte[]>();
            foreach (int size in sizes)
            {
                using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                        g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                        g.DrawImage(srcBmp, 0, 0, size, size);
                    }
                    images.Add(EncodeBmpForIco(bmp));
                }
            }

            using (var fs = new FileStream(dst, FileMode.Create))
            using (var bw = new BinaryWriter(fs))
            {
                bw.Write((short)0);
                bw.Write((short)1);
                bw.Write((short)images.Count);

                int offset = 6 + 16 * images.Count;
                for (int i = 0; i < images.Count; i++)
                {
                    int w = sizes[i];
                    int h = sizes[i];
                    bw.Write((byte)(w >= 256 ? 0 : w));
                    bw.Write((byte)(h >= 256 ? 0 : h));
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((short)1);
                    bw.Write((short)32);
                    bw.Write(images[i].Length);
                    bw.Write(offset);
                    offset += images[i].Length;
                }
                foreach (var img in images)
                {
                    bw.Write(img);
                }
            }
        }
        Console.WriteLine("ICO created: " + dst);
    }

    // 将 Bitmap 编码为 ICO 中的 BMP 格式（BITMAPINFOHEADER + XOR mask + AND mask）
    static byte[] EncodeBmpForIco(Bitmap bmp)
    {
        int w = bmp.Width;
        int h = bmp.Height;

        // 锁定位图数据
        var rect = new Rectangle(0, 0, w, h);
        var bmpData = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int stride = bmpData.Stride;
        byte[] pixels = new byte[stride * h];
        Marshal.Copy(bmpData.Scan0, pixels, 0, pixels.Length);
        bmp.UnlockBits(bmpData);

        // XOR mask: BGRA 像素数据，行按 4 字节对齐
        int xorStride = ((w * 4 + 3) / 4) * 4;
        byte[] xorMask = new byte[xorStride * h];
        for (int y = 0; y < h; y++)
        {
            int srcRow = y * stride;
            int dstRow = (h - 1 - y) * xorStride; // 自下而上
            for (int x = 0; x < w; x++)
            {
                int src = srcRow + x * 4;
                int dst = dstRow + x * 4;
                xorMask[dst] = pixels[src];         // B
                xorMask[dst + 1] = pixels[src + 1]; // G
                xorMask[dst + 2] = pixels[src + 2]; // R
                xorMask[dst + 3] = pixels[src + 3]; // A
            }
        }

        // AND mask: 1 位/像素，表示透明区域（alpha=0 的像素为 1）
        int andStride = ((w + 31) / 32) * 4;
        byte[] andMask = new byte[andStride * h];
        for (int y = 0; y < h; y++)
        {
            int srcRow = y * stride;
            int dstRow = (h - 1 - y) * andStride;
            for (int x = 0; x < w; x++)
            {
                byte a = pixels[srcRow + x * 4 + 3];
                if (a == 0)
                {
                    int byteIndex = dstRow + (x / 8);
                    int bitIndex = 7 - (x % 8);
                    andMask[byteIndex] |= (byte)(1 << bitIndex);
                }
            }
        }

        // BITMAPINFOHEADER (40 bytes)，biHeight 设为 2*h（包含 XOR 和 AND mask）
        byte[] header = new byte[40];
        BitConverter.GetBytes(40).CopyTo(header, 0);   // biSize
        BitConverter.GetBytes(w).CopyTo(header, 4);     // biWidth
        BitConverter.GetBytes(h * 2).CopyTo(header, 8); // biHeight (两倍)
        BitConverter.GetBytes((short)1).CopyTo(header, 12);  // biPlanes
        BitConverter.GetBytes((short)32).CopyTo(header, 14); // biBitCount
        // biCompression=0, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant 均为 0

        byte[] result = new byte[40 + xorMask.Length + andMask.Length];
        header.CopyTo(result, 0);
        xorMask.CopyTo(result, 40);
        andMask.CopyTo(result, 40 + xorMask.Length);
        return result;
    }
}
