using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace ParticleOnTextCursor
{
    public static class TrayIconHelper
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        public static Icon CreateTrayIcon(bool enabled)
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                Color bg = enabled ? Color.FromArgb(255, 24, 28, 42) : Color.FromArgb(255, 58, 60, 68);
                Color border = enabled ? Color.FromArgb(255, 0, 210, 255) : Color.FromArgb(255, 130, 135, 145);

                using (SolidBrush bgBrush = new SolidBrush(bg))
                using (Pen borderPen = new Pen(border, 2f))
                {
                    g.FillEllipse(bgBrush, 2, 2, 28, 28);
                    g.DrawEllipse(borderPen, 2, 2, 28, 28);
                }

                // 4-point spark star in center
                PointF[] star = new PointF[]
                {
                    new PointF(16, 6),
                    new PointF(19, 13),
                    new PointF(26, 16),
                    new PointF(19, 19),
                    new PointF(16, 26),
                    new PointF(13, 19),
                    new PointF(6, 16),
                    new PointF(13, 13)
                };

                Color starColor = enabled ? Color.FromArgb(255, 255, 215, 64) : Color.FromArgb(255, 165, 170, 180);
                using (SolidBrush starBrush = new SolidBrush(starColor))
                {
                    g.FillPolygon(starBrush, star);
                }

                if (enabled)
                {
                    using (SolidBrush dot1 = new SolidBrush(Color.FromArgb(255, 0, 229, 255)))
                    using (SolidBrush dot2 = new SolidBrush(Color.FromArgb(255, 255, 46, 147)))
                    {
                        g.FillEllipse(dot1, 7, 7, 4, 4);
                        g.FillEllipse(dot2, 22, 8, 3, 3);
                        g.FillEllipse(dot2, 8, 22, 3, 3);
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }
    }
}
