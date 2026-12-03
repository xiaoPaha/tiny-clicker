using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TinyClicker
{
    /// <summary>A clickable field that records the next key combination.</summary>
    internal sealed class HotkeyCaptureControl : Control
    {
        private HotkeyGesture _gesture;

        internal HotkeyCaptureControl()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true);

            BackColor = Theme.Surface;
            Cursor = Cursors.Hand;
            Font = Theme.Font(10.5f);
            ForeColor = Theme.Ink;
            TabStop = true;
        }

        internal event EventHandler GestureChanged;
        internal event Action<string> GestureRejected;

        internal HotkeyGesture Gesture
        {
            get { return _gesture; }
        }

        internal void SetGesture(HotkeyGesture gesture)
        {
            _gesture = gesture;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Parent != null ? Parent.BackColor : Theme.Surface);

            float scale = Theme.UiScale;
            RectangleF bounds = new RectangleF(
                1f,
                1f,
                Math.Max(0f, Width - 2f),
                Math.Max(0f, Height - 2f));

            Color fill = Focused ? Color.FromArgb(239, 246, 255) : Theme.Surface;
            Color border = Focused ? Theme.Primary : Theme.Border;
            using (GraphicsPath path = Theme.RoundedRect(bounds, 8f * scale))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(border, 1.4f))
            {
                graphics.FillPath(brush, path);
                graphics.DrawPath(pen, path);
            }

            Rectangle textBounds = new Rectangle(
                Theme.ScaleValue(12),
                0,
                Math.Max(0, Width - Theme.ScaleValue(24)),
                Height);
            TextRenderer.DrawText(
                graphics,
                _gesture.DisplayName,
                Font,
                textBounds,
                ForeColor,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix |
                TextFormatFlags.NoPadding);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Tab || e.KeyCode == Keys.Escape)
            {
                base.OnKeyDown(e);
                return;
            }

            HotkeyModifiers modifiers = CurrentModifiers();
            if (e.KeyCode == Keys.Enter && modifiers == HotkeyModifiers.None)
            {
                base.OnKeyDown(e);
                return;
            }

            if (IsModifierKey(e.KeyCode))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                base.OnKeyDown(e);
                return;
            }

            HotkeyGesture candidate = new HotkeyGesture(e.KeyCode, modifiers);
            if (!candidate.IsUsable)
            {
                Reject("这个按键不能用作全局热键。");
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            if (!HotkeyGesture.IsAllowedForGlobalUse(candidate.Key, candidate.Modifiers))
            {
                if (modifiers == HotkeyModifiers.None)
                {
                    Reject("单个按键只支持 F1～F24；其他按键请配合 Ctrl、Alt 或 Shift。");
                }
                else if (HotkeyGesture.IsAlphaNumeric(candidate.Key) &&
                         (modifiers & (HotkeyModifiers.Control |
                                       HotkeyModifiers.Alt)) == 0)
                {
                    Reject("字母和数字需要配合 Ctrl 或 Alt。");
                }
                else
                {
                    Reject("这个组合键不能用作全局热键。");
                }

                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            _gesture = candidate;
            Invalidate();
            e.Handled = true;
            e.SuppressKeyPress = true;

            EventHandler changed = GestureChanged;
            if (changed != null)
            {
                changed(this, EventArgs.Empty);
            }
        }

        private void Reject(string message)
        {
            System.Media.SystemSounds.Beep.Play();
            Action<string> rejected = GestureRejected;
            if (rejected != null)
            {
                rejected(message);
            }
        }

        private static HotkeyModifiers CurrentModifiers()
        {
            HotkeyModifiers modifiers = HotkeyModifiers.None;
            Keys state = Control.ModifierKeys;
            if ((state & Keys.Control) != 0)
            {
                modifiers |= HotkeyModifiers.Control;
            }

            if ((state & Keys.Alt) != 0)
            {
                modifiers |= HotkeyModifiers.Alt;
            }

            if ((state & Keys.Shift) != 0)
            {
                modifiers |= HotkeyModifiers.Shift;
            }

            return modifiers;
        }

        private static bool IsModifierKey(Keys key)
        {
            return key == Keys.ControlKey ||
                   key == Keys.ShiftKey ||
                   key == Keys.Menu ||
                   key == Keys.LWin ||
                   key == Keys.RWin;
        }
    }

    internal sealed class HotkeySettingsForm : Form
    {
        private const string DefaultHint =
            "保存后立即生效；如果新快捷键已被其他程序占用，会自动恢复原来的热键。";

        private readonly HotkeyCaptureControl _toggleBox;
        private readonly HotkeyCaptureControl _stopBox;
        private readonly Label _errorLabel;
        private readonly RoundedButton _saveButton;
        private readonly RoundedButton _cancelButton;
        private readonly LinkLabel _resetLink;

        internal HotkeySettingsForm(HotkeyGesture toggle, HotkeyGesture stop)
        {
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Surface;
            ClientSize = new Size(S(470), S(360));
            Font = Theme.Font(9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "快捷键设置";

            Label title = new Label
            {
                AutoSize = true,
                Font = Theme.Font(14f, FontStyle.Bold),
                ForeColor = Theme.Ink,
                Location = new Point(S(24), S(18)),
                Text = "快捷键设置",
                UseMnemonic = false
            };
            Controls.Add(title);

            Label subtitle = new Label
            {
                AutoSize = false,
                ForeColor = Theme.Muted,
                Font = Theme.Font(8.5f),
                Location = new Point(S(24), S(52)),
                Size = new Size(S(422), S(36)),
                Text = "点击输入框后直接按下新的组合键。支持 Ctrl / Alt / Shift；" +
                       "单独按键请使用 F1～F24。",
                UseMnemonic = false
            };
            Controls.Add(subtitle);

            Label toggleCaption = new Label
            {
                AutoSize = true,
                ForeColor = Theme.Body,
                Font = Theme.Font(9f),
                Location = new Point(S(24), S(98)),
                Text = "开始 / 停止热键",
                UseMnemonic = false
            };
            Controls.Add(toggleCaption);

            _toggleBox = new HotkeyCaptureControl
            {
                Bounds = new Rectangle(S(24), S(121), S(422), S(38)),
                AccessibleName = "开始或停止连点热键",
                TabIndex = 0
            };
            _toggleBox.SetGesture(toggle);
            Controls.Add(_toggleBox);

            Label stopCaption = new Label
            {
                AutoSize = true,
                ForeColor = Theme.Body,
                Font = Theme.Font(9f),
                Location = new Point(S(24), S(170)),
                Text = "强制停止热键",
                UseMnemonic = false
            };
            Controls.Add(stopCaption);

            _stopBox = new HotkeyCaptureControl
            {
                Bounds = new Rectangle(S(24), S(193), S(422), S(38)),
                AccessibleName = "强制停止连点热键",
                TabIndex = 1
            };
            _stopBox.SetGesture(stop);
            Controls.Add(_stopBox);

            _errorLabel = new Label
            {
                AutoEllipsis = false,
                AutoSize = false,
                Font = Theme.Font(8.25f),
                ForeColor = Theme.Muted,
                Location = new Point(S(24), S(240)),
                Size = new Size(S(422), S(34)),
                Text = DefaultHint,
                TextAlign = ContentAlignment.TopLeft,
                UseMnemonic = false
            };
            Controls.Add(_errorLabel);

            _resetLink = new LinkLabel
            {
                AutoSize = true,
                Font = Theme.Font(8.5f),
                LinkBehavior = LinkBehavior.HoverUnderline,
                LinkColor = Theme.Primary,
                ActiveLinkColor = Theme.PrimaryPressed,
                VisitedLinkColor = Theme.Primary,
                Location = new Point(S(24), S(306)),
                Text = "恢复默认 F6 / F7",
                TabIndex = 2,
                TabStop = true
            };
            _resetLink.LinkClicked += delegate { ResetToDefaults(); };
            Controls.Add(_resetLink);

            _saveButton = new RoundedButton
            {
                Location = new Point(S(470 - 24 - 108), S(294)),
                Size = new Size(S(108), S(38)),
                Font = Theme.Font(9.5f, FontStyle.Bold),
                TabIndex = 3,
                Text = "保存"
            };
            _saveButton.UsePrimaryStyle();
            _saveButton.Click += SaveClicked;
            Controls.Add(_saveButton);

            _cancelButton = new RoundedButton
            {
                DialogResult = DialogResult.Cancel,
                Location = new Point(S(470 - 24 - 108 - 10 - 88), S(294)),
                Size = new Size(S(88), S(38)),
                Font = Theme.Font(9.5f),
                TabIndex = 4,
                Text = "取消"
            };
            _cancelButton.UseSecondaryStyle();
            Controls.Add(_cancelButton);

            AcceptButton = _saveButton;
            CancelButton = _cancelButton;

            _toggleBox.GestureChanged += delegate { ClearError(); };
            _stopBox.GestureChanged += delegate { ClearError(); };
            _toggleBox.GestureRejected += ShowError;
            _stopBox.GestureRejected += ShowError;

            Shown += delegate { _toggleBox.Focus(); };
        }

        internal HotkeyGesture ToggleHotkey { get; private set; }

        internal HotkeyGesture StopHotkey { get; private set; }

        private void ResetToDefaults()
        {
            _toggleBox.SetGesture(HotkeyGesture.DefaultToggle);
            _stopBox.SetGesture(HotkeyGesture.DefaultStop);
            ClearError();
            _toggleBox.Focus();
        }

        private void SaveClicked(object sender, EventArgs e)
        {
            HotkeyGesture toggle = _toggleBox.Gesture;
            HotkeyGesture stop = _stopBox.Gesture;

            if (!HotkeyGesture.IsAllowedForGlobalUse(toggle.Key, toggle.Modifiers))
            {
                ShowError("开始 / 停止热键无效，请重新设置。");
                _toggleBox.Focus();
                return;
            }

            if (!HotkeyGesture.IsAllowedForGlobalUse(stop.Key, stop.Modifiers))
            {
                ShowError("强制停止热键无效，请重新设置。");
                _stopBox.Focus();
                return;
            }

            if (toggle == stop)
            {
                ShowError("两个热键不能相同，请换一个组合。");
                _stopBox.Focus();
                return;
            }

            ToggleHotkey = toggle;
            StopHotkey = stop;
            DialogResult = DialogResult.OK;
        }

        private void ShowError(string message)
        {
            _errorLabel.ForeColor = Theme.Danger;
            _errorLabel.Text = message;
        }

        private void ClearError()
        {
            _errorLabel.ForeColor = Theme.Muted;
            if (_errorLabel.Text != DefaultHint)
            {
                _errorLabel.Text = DefaultHint;
            }
        }

        private static int S(int value)
        {
            return Theme.ScaleValue(value);
        }
    }
}
