using System;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;

class Shot
{
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }

    static void Main(string[] args)
    {
        string key = args[0];
        string outFile = args[1];
        IntPtr hwnd = IntPtr.Zero;
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                if (p.MainWindowHandle == IntPtr.Zero) continue;
                if (p.ProcessName.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (p.MainWindowTitle ?? "").IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                { hwnd = p.MainWindowHandle; break; }
            }
            catch { }
        }
        if (hwnd == IntPtr.Zero) { Console.Write("nohwnd"); return; }
        ShowWindow(hwnd, 5);
        SetForegroundWindow(hwnd);
        System.Threading.Thread.Sleep(500);
        RECT r;
        GetWindowRect(hwnd, out r);
        int w = r.Right - r.Left, h = r.Bottom - r.Top;
        if (w <= 0 || h <= 0) { Console.Write("badrect"); return; }
        using (var bmp = new Bitmap(w, h))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                IntPtr hdc = g.GetHdc();
                PrintWindow(hwnd, hdc, 2);
                g.ReleaseHdc(hdc);
            }
            bmp.Save(outFile, System.Drawing.Imaging.ImageFormat.Png);
        }
        Console.Write(w + "x" + h);
    }
}
