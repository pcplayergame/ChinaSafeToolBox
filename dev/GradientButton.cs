using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PlayFunFileCleanTool
{
    // 渐变按钮：支持线性渐变背景
    public class GradientButton : Button
    {
        public Color ColorA { get; set; }
        public Color ColorB { get; set; }
        public LinearGradientMode GradientMode { get; set; }

        public GradientButton()
        {
            ColorA = Color.FromArgb(60, 120, 200);
            ColorB = Color.FromArgb(30, 80, 160);
            GradientMode = LinearGradientMode.Vertical;
            this.FlatStyle = FlatStyle.Flat;
            this.FlatAppearance.BorderSize = 0;
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            var rect = this.ClientRectangle;
            // 矩形无效时跳过，避免 LinearGradientBrush 抛 ArgumentException
            if (rect.Width <= 0 || rect.Height <= 0)
            {
                base.OnPaint(pevent);
                return;
            }

            var g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            try
            {
                using (var brush = new LinearGradientBrush(rect, ColorA, ColorB, GradientMode))
                {
                    g.FillRectangle(brush, rect);
                }
            }
            catch { return; }

            // 鼠标悬停高光
            if (rect.Contains(this.PointToClient(Cursor.Position)) && this.Enabled)
            {
                using (var hover = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
                {
                    g.FillRectangle(hover, rect);
                }
            }

            // 边框
            using (var pen = new Pen(Color.FromArgb(100, 255, 255, 255)))
            {
                g.DrawRectangle(pen, 0, 0, this.Width - 1, this.Height - 1);
            }

            // 文字
            var sf = new StringFormat();
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;
            using (var tb = new SolidBrush(this.ForeColor))
            {
                g.DrawString(this.Text, this.Font, tb, rect, sf);
            }
        }
    }
}
