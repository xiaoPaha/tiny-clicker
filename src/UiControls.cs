using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace TinyClicker
{
    /// <summary>A flat, rounded button that keeps native keyboard behaviour.</summary>
    internal sealed class RoundedButton : Button
    {
        private bool _hovered;
        private bool _pressed;

        internal Color NormalColor { get; set; }
        internal Color HoverColor { get; set; }
        internal Color PressedColor { get; set; }
        internal Color TextColor { get; set; }
        internal Color BorderColor { get; set; }
        internal int BorderWidth { get; set; }
        internal int CornerRadius { get; set; }

        internal RoundedButton()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            BackColor = Theme.Canvas;
            Cursor = Cursors.Hand;
            TabStop = true;

            NormalColor = Theme.Primary;
            HoverColor = Theme.PrimaryHover;
            PressedColor = Theme.PrimaryPressed;
            TextColor = Color.White;
            BorderColor = Color.Transparent;
            BorderWidth = 0;
            CornerRadius = 10;
        }

        internal void UsePrimaryStyle()
        {
            NormalColor = Theme.Primary;
            HoverColor = Theme.PrimaryHover;
            PressedColor = Theme.PrimaryPressed;
            TextColor = Color.White;
            BorderColor = Color.Transparent;
            BorderWidth = 0;
            Invalidate();
        }

        internal void UseDangerStyle()
        {
            NormalColor = Theme.Danger;
            HoverColor = Theme.DangerHover;
            PressedColor = Theme.DangerPressed;
            TextColor = Color.White;
            BorderColor = Color.Transparent;
            BorderWidth = 0;
            Invalidate();
        }

        internal void UseSecondaryStyle()
        {
            NormalColor = Theme.Surface;
            HoverColor = Color.FromArgb(241, 245, 249);
            PressedColor = Theme.Border;
            TextColor = Theme.Body;
            BorderColor = Color.FromArgb(203, 213, 225);
            BorderWidth = 1;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color parentColor = Parent != null ? Parent.BackColor : Theme.Canvas;
            if (parentColor.A == 0)
            {
                parentColor = Theme.Canvas;
            }

            graphics.Clear(parentColor);

            float scale = Theme.UiScale;
            float borderWidth = BorderWidth * scale;
            float inset = borderWidth > 0 ? borderWidth / 2f : 0f;
            RectangleF borderRect = new RectangleF(
                inset,
                inset,
                Math.Max(0f, Width - inset * 2f),
                Math.Max(0f, Height - inset * 2f));

            Color fillColor;
            Color textColor;
            Color outlineColor;
            if (!Enabled)
            {
                fillColor = Color.FromArgb(241, 245, 249);
                textColor = Theme.Subtle;
                outlineColor = Theme.Border;
            }
            else if (_pressed)
            {
                fillColor = PressedColor;
                textColor = TextColor;
                outlineColor = BorderColor;
            }
            else if (_hovered)
            {
                fillColor = HoverColor;
                textColor = TextColor;
                outlineColor = BorderColor;
            }
            else
            {
                fillColor = NormalColor;
                textColor = TextColor;
                outlineColor = BorderColor;
            }

            using (GraphicsPath path = Theme.RoundedRect(borderRect, CornerRadius * scale))
            using (SolidBrush fill = new SolidBrush(fillColor))
            {
                graphics.FillPath(fill, path);
                if (BorderWidth > 0 && outlineColor.A > 0)
                {
                    using (Pen border = new Pen(outlineColor, borderWidth))
                    {
                        graphics.DrawPath(border, path);
                    }
                }
            }

            TextRenderer.DrawText(
                graphics,
                Text,
                Font,
                ClientRectangle,
                textColor,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix |
                TextFormatFlags.NoPadding);

            if (Focused && ShowFocusCues)
            {
                Rectangle focus = new Rectangle(
                    Theme.Scale(this, 5),
                    Theme.Scale(this, 5),
                    Math.Max(0, Width - Theme.Scale(this, 10)),
                    Math.Max(0, Height - Theme.Scale(this, 10)));
                ControlPaint.DrawFocusRectangle(graphics, focus);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }

            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            _pressed = false;
            _hovered = false;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            _pressed = false;
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnKeyDown(KeyEventArgs kevent)
        {
            if (kevent.KeyCode == Keys.Space || kevent.KeyCode == Keys.Enter)
            {
                _pressed = true;
                Invalidate();
            }

            base.OnKeyDown(kevent);
        }

        protected override void OnKeyUp(KeyEventArgs kevent)
        {
            _pressed = false;
            Invalidate();
            base.OnKeyUp(kevent);
        }
    }

    /// <summary>The dark banner: a lightning mark, title and an accent line.</summary>
    internal sealed class HeaderPanel : Panel
    {
        private readonly Font _titleFont;
        private readonly Font _subtitleFont;
        private readonly Font _versionFont;

        internal HeaderPanel()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Theme.Header;
            _titleFont = Theme.Font(15.5f, FontStyle.Bold);
            _subtitleFont = Theme.Font(8.25f);
            _versionFont = Theme.Font(8f);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Theme.Header);

            float scale = Theme.UiScale;
            RectangleF logo = new RectangleF(22f * scale, 24f * scale, 40f * scale, 40f * scale);

            using (SolidBrush glow = new SolidBrush(Color.FromArgb(26, 59, 130, 246)))
            {
                graphics.FillEllipse(
                    glow,
                    8f * scale,
                    10f * scale,
                    68f * scale,
                    68f * scale);
            }

            using (GraphicsPath logoPath = Theme.RoundedRect(logo, 12f * scale))
            using (LinearGradientBrush logoBrush = new LinearGradientBrush(
                logo,
                Color.FromArgb(59, 130, 246),
                Color.FromArgb(6, 182, 212),
                45f))
            {
                graphics.FillPath(logoBrush, logoPath);
            }

            PointF[] bolt = new PointF[]
            {
                new PointF(logo.X + logo.Width * 0.55f, logo.Y + logo.Height * 0.15f),
                new PointF(logo.X + logo.Width * 0.24f, logo.Y + logo.Height * 0.56f),
                new PointF(logo.X + logo.Width * 0.46f, logo.Y + logo.Height * 0.56f),
                new PointF(logo.X + logo.Width * 0.39f, logo.Y + logo.Height * 0.86f),
                new PointF(logo.X + logo.Width * 0.76f, logo.Y + logo.Height * 0.43f),
                new PointF(logo.X + logo.Width * 0.53f, logo.Y + logo.Height * 0.43f)
            };
            using (SolidBrush boltBrush = new SolidBrush(Color.White))
            {
                graphics.FillPolygon(boltBrush, bolt);
            }

            TextRenderer.DrawText(
                graphics,
                "轻点鼠标连点器",
                _titleFont,
                new Point((int)Math.Round(78f * scale), (int)Math.Round(17f * scale)),
                Color.White,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

            TextRenderer.DrawText(
                graphics,
                "零依赖 · 纯本地运行 · 全局热键",
                _subtitleFont,
                new Point((int)Math.Round(78f * scale), (int)Math.Round(49f * scale)),
                Theme.HeaderMuted,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

            Rectangle versionBounds = new Rectangle(
                0,
                (int)Math.Round(26f * scale),
                Width - Theme.Scale(this, 22),
                Theme.Scale(this, 18));
            TextRenderer.DrawText(
                graphics,
                "v1.2.1",
                _versionFont,
                versionBounds,
                Color.FromArgb(113, 113, 122),
                TextFormatFlags.Right |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix |
                TextFormatFlags.SingleLine);

            int accentHeight = Math.Max(2, Theme.Scale(this, 2));
            using (LinearGradientBrush accent = new LinearGradientBrush(
                new Rectangle(0, Height - accentHeight, Math.Max(1, Width), accentHeight),
                Theme.Primary,
                Color.FromArgb(6, 182, 212),
                LinearGradientMode.Horizontal))
            {
                graphics.FillRectangle(
                    accent,
                    0,
                    Height - accentHeight,
                    Width,
                    accentHeight);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _subtitleFont.Dispose();
                _versionFont.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>The white status card with a live dot and a large click counter.</summary>
    internal sealed class StatusCard : Panel
    {
        private readonly ToolTip _tooltip;
        private readonly Label _titleLabel;
        private readonly Label _detailLabel;
        private readonly Label _countLabel;
        private readonly Label _countCaption;
        private readonly Font _titleFont;
        private readonly Font _detailFont;
        private readonly Font _countFont;
        private readonly Font _captionFont;

        private string _title = string.Empty;
        private string _detail = string.Empty;
        private int _count = -1;
        private Color _dotColor = Theme.Subtle;

        internal StatusCard(ToolTip tooltip)
        {
            _tooltip = tooltip;

            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Theme.Canvas;

            _titleFont = Theme.Font(11f, FontStyle.Bold);
            _detailFont = Theme.Font(8.25f);
            _countFont = Theme.Font(20f, FontStyle.Bold);
            _captionFont = Theme.Font(7.5f);

            _titleLabel = new Label
            {
                AutoSize = false,
                BackColor = Theme.Surface,
                ForeColor = Theme.Ink,
                Font = _titleFont,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            _detailLabel = new Label
            {
                AutoSize = false,
                BackColor = Theme.Surface,
                ForeColor = Theme.Muted,
                Font = _detailFont,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                UseMnemonic = false
            };

            _countLabel = new Label
            {
                AutoSize = false,
                BackColor = Theme.Surface,
                ForeColor = Theme.Ink,
                Font = _countFont,
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = true,
                UseMnemonic = false,
                Text = "0"
            };

            _countCaption = new Label
            {
                AutoSize = false,
                BackColor = Theme.Surface,
                ForeColor = Theme.Subtle,
                Font = _captionFont,
                TextAlign = ContentAlignment.MiddleRight,
                UseMnemonic = false,
                Text = "累计点击"
            };

            Controls.Add(_titleLabel);
            Controls.Add(_detailLabel);
            Controls.Add(_countLabel);
            Controls.Add(_countCaption);
            LayoutChildren();
        }

        internal void SetStatus(string title, string detail, Color dotColor, int count)
        {
            bool changed =
                !string.Equals(_title, title, StringComparison.Ordinal) ||
                !string.Equals(_detail, detail, StringComparison.Ordinal) ||
                _count != count ||
                _dotColor != dotColor;

            _title = title;
            _detail = detail;
            _dotColor = dotColor;
            _count = count;

            if (!changed)
            {
                return;
            }

            _titleLabel.Text = title;
            _detailLabel.Text = detail;
            _countLabel.Text = count.ToString("N0", CultureInfo.CurrentCulture);
            if (_tooltip != null)
            {
                _tooltip.SetToolTip(_detailLabel, detail);
            }

            Invalidate();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            LayoutChildren();
            base.OnResize(eventargs);
        }

        private void LayoutChildren()
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }

            float scale = Theme.UiScale;
            int dividerX = Width - (int)Math.Round(150f * scale);
            int leftX = (int)Math.Round(40f * scale);
            int leftWidth = Math.Max(40, dividerX - leftX - (int)Math.Round(10f * scale));

            _titleLabel.Bounds = new Rectangle(
                leftX,
                (int)Math.Round(13f * scale),
                leftWidth,
                (int)Math.Round(25f * scale));
            _detailLabel.Bounds = new Rectangle(
                leftX,
                (int)Math.Round(39f * scale),
                leftWidth,
                (int)Math.Round(21f * scale));

            int countWidth = (int)Math.Round(120f * scale);
            int countX = Width - (int)Math.Round(136f * scale);
            _countLabel.Bounds = new Rectangle(
                countX,
                (int)Math.Round(6f * scale),
                countWidth,
                (int)Math.Round(38f * scale));
            _countCaption.Bounds = new Rectangle(
                countX,
                (int)Math.Round(45f * scale),
                countWidth,
                (int)Math.Round(18f * scale));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Parent != null ? Parent.BackColor : Theme.Canvas);

            float scale = Theme.UiScale;
            RectangleF card = new RectangleF(
                0.5f,
                0.5f,
                Math.Max(0f, Width - 1f),
                Math.Max(0f, Height - 1f));

            using (GraphicsPath path = Theme.RoundedRect(card, 12f * scale))
            using (SolidBrush fill = new SolidBrush(Theme.Surface))
            using (Pen border = new Pen(Theme.Border, 1f))
            {
                graphics.FillPath(fill, path);
                graphics.DrawPath(border, path);
            }

            int dividerX = Width - (int)Math.Round(150f * scale);
            using (Pen divider = new Pen(Theme.Border, 1f))
            {
                graphics.DrawLine(
                    divider,
                    dividerX,
                    (int)Math.Round(18f * scale),
                    dividerX,
                    Height - (int)Math.Round(18f * scale));
            }

            float dotSize = 10f * scale;
            float dotX = 21f * scale;
            float dotY = (float)Math.Round(21f * scale);
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(32, _dotColor)))
            {
                graphics.FillEllipse(
                    halo,
                    dotX - 4f * scale,
                    dotY - 4f * scale,
                    dotSize + 8f * scale,
                    dotSize + 8f * scale);
            }

            using (SolidBrush dot = new SolidBrush(_dotColor))
            {
                graphics.FillEllipse(dot, dotX, dotY, dotSize, dotSize);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _detailFont.Dispose();
                _countFont.Dispose();
                _captionFont.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
