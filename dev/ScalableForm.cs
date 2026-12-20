using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace PlayFunFileCleanTool
{
    // 控件初始信息
    internal class ControlInfo
    {
        public Control Control;
        public Rectangle Bounds;
        public float FontSize;
    }

    // 可缩放窗体基类：窗口大小变化时，所有控件（位置、大小、字体）按比例缩放
    public class ScalableForm : Form
    {
        private SizeF _initialSize;
        private List<ControlInfo> _controls = new List<ControlInfo>();
        private bool _initialized = false;
        private static Image _backgroundImage;

        static ScalableForm()
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (var stream = asm.GetManifestResourceStream("PlayFunFileCleanTool.background.png"))
                {
                    if (stream != null)
                        _backgroundImage = Image.FromStream(stream);
                }
            }
            catch { }
        }

        public ScalableForm()
        {
            if (_backgroundImage != null)
            {
                this.BackgroundImage = _backgroundImage;
                this.BackgroundImageLayout = ImageLayout.Stretch;
            }
            this.Load += ScalableForm_Load;
            this.Resize += ScalableForm_Resize;
        }

        private void ScalableForm_Load(object sender, EventArgs e)
        {
            _initialSize = new SizeF(this.ClientSize.Width, this.ClientSize.Height);
            _controls.Clear();
            RecordControls(this.Controls);
            _initialized = true;
        }

        // 递归记录所有控件的初始状态
        private void RecordControls(Control.ControlCollection coll)
        {
            foreach (Control c in coll)
            {
                var info = new ControlInfo
                {
                    Control = c,
                    Bounds = c.Bounds,
                    FontSize = c.Font.SizeInPoints
                };
                _controls.Add(info);
                if (c.HasChildren)
                    RecordControls(c.Controls);
            }
        }

        private void ScalableForm_Resize(object sender, EventArgs e)
        {
            if (!_initialized || _initialSize.Width <= 0 || _initialSize.Height <= 0)
                return;

            float scaleX = (float)this.ClientSize.Width / _initialSize.Width;
            float scaleY = (float)this.ClientSize.Height / _initialSize.Height;

            foreach (var info in _controls)
            {
                var c = info.Control;
                if (c == null || c.IsDisposed) continue;

                c.Left = (int)Math.Round(info.Bounds.X * scaleX);
                c.Top = (int)Math.Round(info.Bounds.Y * scaleY);
                c.Width = (int)Math.Round(info.Bounds.Width * scaleX);
                c.Height = (int)Math.Round(info.Bounds.Height * scaleY);

                // 字体大小按较小的缩放比例调整，避免文字变形
                float scale = Math.Min(scaleX, scaleY);
                try
                {
                    c.Font = new Font(c.Font.FontFamily, info.FontSize * scale, c.Font.Style);
                }
                catch { }
            }
        }
    }
}
