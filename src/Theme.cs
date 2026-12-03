using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TinyClicker
{
    internal static class Theme
    {
        internal static readonly Color Canvas = Color.FromArgb(248, 250, 252);
        internal static readonly Color Surface = Color.White;
        internal static readonly Color Ink = Color.FromArgb(15, 23, 42);
        internal static readonly Color Body = Color.FromArgb(51, 65, 85);
        internal static readonly Color Muted = Color.FromArgb(100, 116, 139);
        internal static readonly Color Subtle = Color.FromArgb(148, 163, 184);
        internal static readonly Color Border = Color.FromArgb(226, 232, 240);
        internal static readonly Color Primary = Color.FromArgb(37, 99, 235);
        internal static readonly Color PrimaryHover = Color.FromArgb(29, 78, 216);
        internal static readonly Color PrimaryPressed = Color.FromArgb(30, 64, 175);
        internal static readonly Color Danger = Color.FromArgb(220, 38, 38);
        internal static readonly Color DangerHover = Color.FromArgb(185, 28, 28);
        internal static readonly Color DangerPressed = Color.FromArgb(153, 27, 27);
        internal static readonly Color Success = Color.FromArgb(16, 185, 129);
        internal static readonly Color Warning = Color.FromArgb(245, 158, 11);
        internal static readonly Color Header = Color.FromArgb(15, 23, 42);
        internal static readonly Color HeaderMuted = Color.FromArgb(148, 163, 184);

        private static readonly string ResolvedFontFamily = PickFontFamily();
        private static float _uiScale = 1f;

        /// <summary>
        /// The 1.0 design was laid out at 96 DPI. We scale the pixel dimensions
        /// ourselves because .NET Framework's runtime DPI autoscaling is not
        /// reliable for forms built entirely in code. Fonts, being point-based,
        /// already grow with the system DPI and must not be scaled again.
        /// </summary>
        internal static float UiScale
        {
            get { return _uiScale; }
        }

        internal static void InitializeDpi()
        {
            float dpi = 96f;
            try
            {
                using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
                {
                    dpi = graphics.DpiX;
                }
            }
            catch (Exception)
            {
                dpi = 96f;
            }

            if (dpi < 96f)
            {
                dpi = 96f;
            }

            _uiScale = (float)Math.Round(dpi / 96f, 3);
            if (_uiScale > 3f)
            {
                _uiScale = 3f;
            }
        }

        internal static Font Font(float points)
        {
            return Font(points, FontStyle.Regular);
        }

        internal static Font Font(float points, FontStyle style)
        {
            return new Font(ResolvedFontFamily, points, style, GraphicsUnit.Point);
        }

        internal static int Scale(Control control, int value)
        {
            return (int)Math.Round(value * _uiScale);
        }

        internal static float Scale(Control control, float value)
        {
            return (float)(value * _uiScale);
        }

        internal static int ScaleValue(int value)
        {
            return (int)Math.Round(value * _uiScale);
        }

        internal static Padding ScalePadding(Padding value)
        {
            return new Padding(
                ScaleValue(value.Left),
                ScaleValue(value.Top),
                ScaleValue(value.Right),
                ScaleValue(value.Bottom));
        }

        internal static GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return path;
            }

            float maxRadius = Math.Min(bounds.Width, bounds.Height) / 2f;
            radius = Math.Max(0f, Math.Min(radius, maxRadius));
            if (radius < 0.5f)
            {
                path.AddRectangle(bounds);
                path.CloseFigure();
                return path;
            }

            float diameter = radius * 2f;
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270f, 90f);
            path.AddArc(
                bounds.Right - diameter,
                bounds.Bottom - diameter,
                diameter,
                diameter,
                0f,
                90f);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        private static string PickFontFamily()
        {
            using (Font probe = new Font("Microsoft YaHei UI", 9f))
            {
                if (string.Equals(
                    probe.Name,
                    "Microsoft YaHei UI",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return "Microsoft YaHei UI";
                }
            }

            return "Segoe UI";
        }
    }
}
