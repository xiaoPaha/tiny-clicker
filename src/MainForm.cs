using System;
using System.Drawing;
using System.Windows.Forms;

namespace TinyClicker
{
    internal sealed class MainForm : Form
    {
        private const int HotkeyToggleId = 0x5101;
        private const int HotkeyStopId = 0x5102;

        private readonly AppSettings _settings;
        private readonly ClickEngine _engine;
        private readonly ToolTip _tooltip;
        private readonly Timer _uiTimer;

        private readonly NumericUpDown _intervalInput;
        private readonly ComboBox _buttonInput;
        private readonly NumericUpDown _delayInput;
        private readonly NumericUpDown _countInput;
        private readonly RoundedButton _toggleButton;
        private readonly RoundedButton _stopButton;
        private readonly CheckBox _topMostCheck;
        private readonly CheckBox _randomIntervalCheck;
        private readonly Label _hintLabel;
        private readonly StatusCard _statusCard;
        private readonly Label _footerHotkeys;
        private readonly LinkLabel _hotkeySettingsLink;
        private readonly Panel _footer;

        private HotkeyGesture _toggleHotkey;
        private HotkeyGesture _stopHotkey;
        private bool _toggleHotkeyRegistered;
        private bool _stopHotkeyRegistered;
        private bool _hotkeysAttempted;
        private bool _lastActive;
        private bool _closing;
        private bool _faultDialogShown;

        private static int S(int value)
        {
            return Theme.ScaleValue(value);
        }

        private static Padding SP(int left, int top, int right, int bottom)
        {
            return new Padding(S(left), S(top), S(right), S(bottom));
        }

        internal MainForm()
        {
            Theme.InitializeDpi();

            _settings = AppSettings.Load();
            _toggleHotkey = _settings.ToggleHotkey;
            _stopHotkey = _settings.StopHotkey;
            _engine = new ClickEngine();
            _engine.PreflightCheck = TargetInspector.ValidateClickTarget;
            _tooltip = new ToolTip
            {
                AutoPopDelay = 9000,
                InitialDelay = 350,
                ReshowDelay = 100,
                ShowAlways = true
            };

            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Canvas;
            ClientSize = new Size(S(430), S(520));
            Font = Theme.Font(9f);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "轻点 · 鼠标连点器";
            DoubleBuffered = true;

            try
            {
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch (Exception)
            {
                // The embedded icon is a convenience; never block startup for it.
            }

            TableLayoutPanel root = new TableLayoutPanel
            {
                BackColor = Theme.Canvas,
                ColumnCount = 1,
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Padding = new Padding(0),
                RowCount = 3
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(88)));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, S(44)));

            root.Controls.Add(new HeaderPanel { Dock = DockStyle.Fill, Margin = new Padding(0) }, 0, 0);

            Panel body = new Panel
            {
                BackColor = Theme.Canvas,
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Padding = SP(22, 16, 22, 12)
            };
            root.Controls.Add(body, 0, 1);

            _footer = new Panel
            {
                BackColor = Theme.Canvas,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };
            root.Controls.Add(_footer, 0, 2);

            TableLayoutPanel layout = BuildFormLayout();
            body.Controls.Add(layout);

            _statusCard = new StatusCard(_tooltip)
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };
            layout.Controls.Add(_statusCard, 0, 0);
            layout.SetColumnSpan(_statusCard, 3);

            _intervalInput = new NumericUpDown
            {
                AccessibleName = "点击间隔，毫秒",
                Anchor = AnchorStyles.Left,
                BackColor = Theme.Surface,
                BorderStyle = BorderStyle.FixedSingle,
                Font = Theme.Font(10f),
                ForeColor = Theme.Ink,
                Increment = 10,
                Margin = SP(0, 6, 0, 0),
                Maximum = 600000M,
                Minimum = 1M,
                TextAlign = HorizontalAlignment.Left,
                ThousandsSeparator = true,
                Width = S(150),
                Value = _settings.IntervalMs
            };
            AddField(layout, 2, "点击间隔", _intervalInput, "毫秒");

            _buttonInput = new ComboBox
            {
                AccessibleName = "鼠标按键",
                Anchor = AnchorStyles.Left,
                BackColor = Theme.Surface,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = Theme.Font(10f),
                ForeColor = Theme.Ink,
                FormattingEnabled = true,
                Margin = SP(0, 5, 0, 0),
                Width = S(150)
            };
            _buttonInput.Items.AddRange(new object[] { "左键", "右键", "中键" });
            _buttonInput.SelectedIndex = (int)_settings.Button;
            AddField(layout, 3, "鼠标按键", _buttonInput, string.Empty);

            _delayInput = new NumericUpDown
            {
                AccessibleName = "启动延迟，秒",
                Anchor = AnchorStyles.Left,
                BackColor = Theme.Surface,
                BorderStyle = BorderStyle.FixedSingle,
                Font = Theme.Font(10f),
                ForeColor = Theme.Ink,
                Increment = 1,
                Margin = SP(0, 6, 0, 0),
                Maximum = 10M,
                Minimum = 0M,
                TextAlign = HorizontalAlignment.Left,
                Width = S(150),
                Value = _settings.DelaySeconds
            };
            AddField(layout, 4, "启动延迟", _delayInput, "秒");

            _countInput = new NumericUpDown
            {
                AccessibleName = "点击次数，0 表示无限",
                Anchor = AnchorStyles.Left,
                BackColor = Theme.Surface,
                BorderStyle = BorderStyle.FixedSingle,
                Font = Theme.Font(10f),
                ForeColor = Theme.Ink,
                Increment = 10,
                Margin = SP(0, 6, 0, 0),
                Maximum = 1000000000M,
                Minimum = 0M,
                TextAlign = HorizontalAlignment.Left,
                ThousandsSeparator = true,
                Width = S(150),
                Value = _settings.MaxClicks
            };
            AddField(layout, 5, "点击次数", _countInput, "次 · 0 为无限");

            _hintLabel = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                BackColor = Theme.Canvas,
                Dock = DockStyle.Fill,
                Font = Theme.Font(8.25f),
                ForeColor = Theme.Muted,
                Margin = SP(0, 2, 0, 2),
                Text = "连点位置 = 鼠标当前位置，启动后请移出本窗口。",
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            layout.Controls.Add(_hintLabel, 0, 6);
            layout.SetColumnSpan(_hintLabel, 3);

            _toggleButton = new RoundedButton
            {
                AccessibleName = "开始或停止连点",
                Dock = DockStyle.Fill,
                Font = Theme.Font(10f, FontStyle.Bold),
                Margin = new Padding(0),
                Text = string.Format("开始连点（{0}）", _toggleHotkey.DisplayName)
            };
            _toggleButton.UsePrimaryStyle();
            _toggleButton.Click += delegate { ToggleClicking(); };
            layout.Controls.Add(_toggleButton, 0, 8);
            layout.SetColumnSpan(_toggleButton, 3);

            TableLayoutPanel actionBar = new TableLayoutPanel
            {
                BackColor = Theme.Canvas,
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Padding = new Padding(0),
                RowCount = 1
            };
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52f));
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48f));
            actionBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _stopButton = new RoundedButton
            {
                AccessibleName = "强制停止",
                Anchor = AnchorStyles.Left,
                Enabled = false,
                Font = Theme.Font(8.75f),
                Margin = new Padding(0),
                Size = new Size(S(126), S(30)),
                Text = string.Format("停止（{0}）", _stopHotkey.DisplayName)
            };
            _stopButton.UseSecondaryStyle();
            _stopButton.Click += delegate { StopClicking(); };
            actionBar.Controls.Add(_stopButton, 0, 0);

            FlowLayoutPanel optionPanel = new FlowLayoutPanel
            {
                BackColor = Theme.Canvas,
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                Margin = new Padding(0),
                Padding = new Padding(0),
                WrapContents = false
            };

            _topMostCheck = new CheckBox
            {
                AutoSize = true,
                Checked = _settings.TopMost,
                Cursor = Cursors.Hand,
                Font = Theme.Font(8.25f),
                ForeColor = Theme.Muted,
                Margin = SP(8, 6, 0, 0),
                Text = "窗口置顶",
                UseVisualStyleBackColor = true
            };
            _topMostCheck.CheckedChanged += delegate { TopMost = _topMostCheck.Checked; };
            optionPanel.Controls.Add(_topMostCheck);

            _randomIntervalCheck = new CheckBox
            {
                AutoSize = true,
                Checked = _settings.RandomizeInterval,
                Cursor = Cursors.Hand,
                Font = Theme.Font(8.25f),
                ForeColor = Theme.Muted,
                Margin = SP(0, 6, 0, 0),
                Text = "随机间隔",
                UseVisualStyleBackColor = true
            };
            optionPanel.Controls.Add(_randomIntervalCheck);

            actionBar.Controls.Add(optionPanel, 1, 0);

            layout.Controls.Add(actionBar, 0, 10);
            layout.SetColumnSpan(actionBar, 3);

            _footerHotkeys = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                BackColor = Theme.Canvas,
                Font = Theme.Font(8.25f),
                ForeColor = Theme.Muted,
                Text = string.Format(
                    "{0}  开始 / 停止      {1}  强制停止",
                    _toggleHotkey.DisplayName,
                    _stopHotkey.DisplayName),
                UseMnemonic = false
            };
            _hotkeySettingsLink = new LinkLabel
            {
                AutoSize = true,
                BackColor = Theme.Canvas,
                Font = Theme.Font(8.25f),
                LinkBehavior = LinkBehavior.HoverUnderline,
                LinkColor = Theme.Primary,
                ActiveLinkColor = Theme.PrimaryPressed,
                VisitedLinkColor = Theme.Primary,
                TabStop = true,
                Text = "更改热键"
            };
            _hotkeySettingsLink.LinkClicked += delegate { OpenHotkeySettings(); };
            _footer.Controls.Add(_footerHotkeys);
            _footer.Controls.Add(_hotkeySettingsLink);
            _footer.Paint += FooterOnPaint;
            _footer.Resize += delegate
            {
                LayoutFooter();
                _footer.Invalidate();
            };
            LayoutFooter();

            TopMost = _settings.TopMost;
            Controls.Add(root);

            _tooltip.SetToolTip(
                _intervalInput,
                "每次点击之间的间隔。数值越小速度越快，1 ms 约等于每秒 1000 次。");
            _tooltip.SetToolTip(
                _buttonInput,
                "选择要模拟的鼠标按键。");
            _tooltip.SetToolTip(
                _delayInput,
                "开始后先等待几秒，方便你把鼠标移到目标位置。");
            _tooltip.SetToolTip(
                _countInput,
                "本次总共点击多少次；0 表示一直点击，直到手动停止。");
            _tooltip.SetToolTip(
                _toggleButton,
                _toggleHotkey.DisplayName + " 与这个按钮作用相同，在任意程序中都可以使用。");
            _tooltip.SetToolTip(
                _stopButton,
                "立即停止。" + _stopHotkey.DisplayName + " 是全局紧急停止热键。");
            _tooltip.SetToolTip(
                _topMostCheck,
                "让轻点窗口始终显示在其他窗口上方。");
            _tooltip.SetToolTip(
                _randomIntervalCheck,
                "开启后，每次点击间隔在设定值的 ±20% 内随机变化，" +
                "让节奏不那么机械。它不能绕过任何检测程序，也不保证规避检测。");
            _tooltip.SetToolTip(
                _hotkeySettingsLink,
                "修改全局的开始 / 停止和强制停止热键。");

            _uiTimer = new Timer { Interval = 60 };
            _uiTimer.Tick += delegate
            {
                RefreshUi();
                if (!_engine.IsActive)
                {
                    // Idle cost zero: the timer only exists while a run needs
                    // its countdown/progress refreshed.
                    _uiTimer.Stop();
                }
            };

            FormClosing += MainFormOnClosing;
            UpdateHotkeyTexts();
            RefreshUi();
        }

        private static TableLayoutPanel BuildFormLayout()
        {
            TableLayoutPanel layout = new TableLayoutPanel
            {
                BackColor = Theme.Canvas,
                ColumnCount = 3,
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Padding = new Padding(0),
                RowCount = 11
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(78)));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(158)));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            int[] heights = new int[]
            {
                82, 14, 36, 36, 36, 36, 24, 8, 44, 8, 30
            };
            for (int i = 0; i < heights.Length; i++)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(heights[i])));
            }

            return layout;
        }

        private void AddField(
            TableLayoutPanel layout,
            int row,
            string caption,
            Control input,
            string suffix)
        {
            Label label = new Label
            {
                AutoSize = false,
                BackColor = Theme.Canvas,
                Dock = DockStyle.Fill,
                Font = Theme.Font(9f),
                ForeColor = Theme.Body,
                Margin = new Padding(0),
                Text = caption,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            layout.Controls.Add(label, 0, row);

            input.Margin = input is ComboBox
                ? new Padding(0, S(5), 0, 0)
                : new Padding(0, S(6), 0, 0);
            layout.Controls.Add(input, 1, row);

            Label unit = new Label
            {
                AutoEllipsis = true,
                AutoSize = false,
                BackColor = Theme.Canvas,
                Dock = DockStyle.Fill,
                Font = Theme.Font(8.25f),
                ForeColor = Theme.Subtle,
                Margin = new Padding(S(9), 0, 0, 0),
                Text = suffix,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            layout.Controls.Add(unit, 2, row);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            RegisterHotkeys();
            _hotkeysAttempted = true;
            ApplyHotkeyHint();
            UpdateHotkeyTexts();
            ActiveControl = null;
            RefreshUi();
        }

        private void RegisterHotkeys()
        {
            _toggleHotkeyRegistered = NativeMethods.RegisterHotkey(
                Handle,
                HotkeyToggleId,
                _toggleHotkey.Win32Modifiers,
                (uint)_toggleHotkey.VirtualKey);
            _stopHotkeyRegistered = NativeMethods.RegisterHotkey(
                Handle,
                HotkeyStopId,
                _stopHotkey.Win32Modifiers,
                (uint)_stopHotkey.VirtualKey);
        }

        private void UnregisterHotkeys()
        {
            if (_toggleHotkeyRegistered)
            {
                NativeMethods.UnregisterHotkey(Handle, HotkeyToggleId);
                _toggleHotkeyRegistered = false;
            }

            if (_stopHotkeyRegistered)
            {
                NativeMethods.UnregisterHotkey(Handle, HotkeyStopId);
                _stopHotkeyRegistered = false;
            }
        }

        private void OpenHotkeySettings()
        {
            if (_closing)
            {
                return;
            }

            if (_engine.IsActive)
            {
                MessageBox.Show(
                    this,
                    "请先停止连点，再修改热键。",
                    "快捷键设置",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            UnregisterHotkeys();

            HotkeyGesture newToggle = _toggleHotkey;
            HotkeyGesture newStop = _stopHotkey;
            DialogResult result = DialogResult.Cancel;

            try
            {
                using (HotkeySettingsForm dialog = new HotkeySettingsForm(
                    _toggleHotkey,
                    _stopHotkey))
                {
                    result = dialog.ShowDialog(this);
                    if (result == DialogResult.OK)
                    {
                        newToggle = dialog.ToggleHotkey;
                        newStop = dialog.StopHotkey;
                    }
                }
            }
            catch (Exception ex)
            {
                if (!_toggleHotkeyRegistered && !_stopHotkeyRegistered)
                {
                    RegisterHotkeys();
                }

                MessageBox.Show(
                    this,
                    "打开快捷键设置失败：" + ex.Message,
                    "快捷键设置",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                ApplyHotkeyHint();
                UpdateHotkeyTexts();
                return;
            }

            if (result == DialogResult.OK)
            {
                ApplyNewHotkeys(newToggle, newStop);
            }
            else
            {
                RegisterHotkeys();
            }

            _hotkeysAttempted = true;
            ApplyHotkeyHint();
            UpdateHotkeyTexts();
            RefreshUi();
        }

        private void ApplyNewHotkeys(HotkeyGesture toggle, HotkeyGesture stop)
        {
            HotkeyGesture oldToggle = _toggleHotkey;
            HotkeyGesture oldStop = _stopHotkey;

            UnregisterHotkeys();
            _toggleHotkey = toggle;
            _stopHotkey = stop;
            RegisterHotkeys();

            if (_toggleHotkeyRegistered && _stopHotkeyRegistered)
            {
                SaveSettings();
                return;
            }

            UnregisterHotkeys();
            _toggleHotkey = oldToggle;
            _stopHotkey = oldStop;
            RegisterHotkeys();

            string message =
                "新快捷键无法注册，可能已被其他程序占用。\n\n" +
                "已恢复原来的热键。";
            if (!_toggleHotkeyRegistered || !_stopHotkeyRegistered)
            {
                message += "\n原来的热键也未能重新注册，请检查冲突或重启轻点。";
            }

            MessageBox.Show(
                this,
                message,
                "快捷键设置",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private void UpdateHotkeyTexts()
        {
            if (_toggleButton == null)
            {
                return;
            }

            UpdateToggleButtonCaption();
            _stopButton.Text = string.Format("停止（{0}）", _stopHotkey.DisplayName);
            _footerHotkeys.Text = string.Format(
                "{0}  开始 / 停止      {1}  强制停止",
                _toggleHotkey.DisplayName,
                _stopHotkey.DisplayName);

            _tooltip.SetToolTip(
                _toggleButton,
                _toggleHotkey.DisplayName + " 与这个按钮作用相同，在任意程序中都可以使用。");
            _tooltip.SetToolTip(
                _stopButton,
                "立即停止。" + _stopHotkey.DisplayName + " 是全局紧急停止热键。");
            LayoutFooter();
        }

        private void UpdateToggleButtonCaption()
        {
            _toggleButton.Text = string.Format(
                "{0}（{1}）",
                _lastActive ? "停止连点" : "开始连点",
                _toggleHotkey.DisplayName);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (!_closing)
                {
                    if (id == HotkeyToggleId)
                    {
                        ToggleClicking();
                        return;
                    }

                    if (id == HotkeyStopId)
                    {
                        StopClicking();
                        return;
                    }
                }
            }

            base.WndProc(ref m);
        }

        private void ToggleClicking()
        {
            if (_engine.IsActive)
            {
                StopClicking();
            }
            else
            {
                StartClicking();
            }
        }

        private void StartClicking()
        {
            if (_closing || _engine.IsActive)
            {
                return;
            }

            ClickOptions options = new ClickOptions
            {
                IntervalMs = Decimal.ToInt32(_intervalInput.Value),
                DelayMs = Decimal.ToInt32(_delayInput.Value) * 1000,
                MaxClicks = Decimal.ToInt32(_countInput.Value),
                Button = (ClickButton)_buttonInput.SelectedIndex,
                RandomizeInterval = _randomIntervalCheck.Checked
            };

            SaveSettings();
            _faultDialogShown = false;

            string error;
            if (!_engine.Start(options, out error))
            {
                MessageBox.Show(
                    this,
                    error,
                    "无法开始连点",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            _uiTimer.Start();
            RefreshUi();
        }

        private void StopClicking()
        {
            if (!_engine.IsActive)
            {
                return;
            }

            _engine.Stop();
            RefreshUi();
        }

        private void RefreshUi()
        {
            if (_closing)
            {
                return;
            }

            EngineState state = _engine.State;
            int count = _engine.ClickCount;
            bool active = state == EngineState.Waiting || state == EngineState.Running;

            if (active != _lastActive)
            {
                _lastActive = active;
                UpdateToggleButtonCaption();
                if (active)
                {
                    _toggleButton.UseDangerStyle();
                }
                else
                {
                    _toggleButton.UsePrimaryStyle();
                }
            }

            _stopButton.Enabled = active;

            string title;
            string detail;
            Color dot;
            switch (state)
            {
                case EngineState.Waiting:
                    title = "准备开始";
                    double seconds = Math.Max(0.1, _engine.DelayRemainingMs / 1000.0);
                    detail = string.Format("{0:0.0} 秒后开始，请移动鼠标", seconds);
                    dot = Theme.Warning;
                    break;

                case EngineState.Running:
                    title = "连点中";
                    detail = string.Format(
                        "{0} 停止 · {1} 强制停止",
                        _toggleHotkey.DisplayName,
                        _stopHotkey.DisplayName);
                    dot = Theme.Success;
                    break;

                case EngineState.Completed:
                    title = "已完成";
                    detail = string.Format("本次共点击 {0:N0} 次", count);
                    dot = Theme.Primary;
                    break;

                case EngineState.Stopped:
                    title = "已停止";
                    detail = count > 0
                        ? string.Format("已停止，本次点击 {0:N0} 次", count)
                        : "已停止，未发送点击";
                    dot = Theme.Subtle;
                    break;

                case EngineState.Faulted:
                    title = "已中断";
                    detail = string.IsNullOrEmpty(_engine.LastError)
                        ? "点击输入被系统拒绝。"
                        : _engine.LastError;
                    dot = Theme.Danger;
                    break;

                default:
                    title = "准备就绪";
                    detail = _hotkeysAttempted && !_toggleHotkeyRegistered
                        ? "热键不可用，请用按钮；先移到目标"
                        : string.Format(
                            "先把鼠标移到目标，再按 {0} 开始",
                            _toggleHotkey.DisplayName);
                    dot = Theme.Subtle;
                    break;
            }

            _statusCard.SetStatus(title, detail, dot, count);

            if (state == EngineState.Faulted && !_faultDialogShown)
            {
                _faultDialogShown = true;
                string message = string.IsNullOrEmpty(_engine.LastError)
                    ? detail
                    : _engine.LastError;

                BeginInvoke(new MethodInvoker(delegate
                {
                    if (!_closing)
                    {
                        MessageBox.Show(
                            this,
                            message,
                            "连点已停止",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                    }
                }));
            }
        }

        private void ApplyHotkeyHint()
        {
            if (!_hotkeysAttempted)
            {
                return;
            }

            if (_toggleHotkeyRegistered && _stopHotkeyRegistered)
            {
                _hintLabel.ForeColor = Theme.Muted;
                _hintLabel.Text = "连点位置 = 鼠标当前位置，启动后请移出本窗口。";
                _tooltip.SetToolTip(
                    _hintLabel,
                    "连点会发生在鼠标指针所在的位置，而不是当前激活的窗口。" +
                    "启动后请把鼠标移到需要点击的目标上。");
                return;
            }

            string toggleName = _toggleHotkey.DisplayName;
            string stopName = _stopHotkey.DisplayName;
            _hintLabel.ForeColor = Theme.Danger;
            if (!_toggleHotkeyRegistered && !_stopHotkeyRegistered)
            {
                _hintLabel.Text = string.Format(
                    "{0} / {1} 被占用；连点位置＝鼠标当前位置。",
                    toggleName,
                    stopName);
            }
            else if (!_toggleHotkeyRegistered)
            {
                _hintLabel.Text = string.Format(
                    "{0} 被占用，请用按钮；连点位置＝鼠标当前位置。",
                    toggleName);
            }
            else
            {
                _hintLabel.Text = string.Format(
                    "{0} 被占用；可按 {1} 停止；连点位置＝鼠标当前位置。",
                    stopName,
                    toggleName);
            }

            _tooltip.SetToolTip(
                _hintLabel,
                "热键可能被其他程序占用。连点会发生在鼠标指针所在的位置，" +
                "启动后请把鼠标移到目标上。");
        }

        private void SaveSettings()
        {
            _settings.IntervalMs = Decimal.ToInt32(_intervalInput.Value);
            _settings.Button = (ClickButton)_buttonInput.SelectedIndex;
            _settings.DelaySeconds = Decimal.ToInt32(_delayInput.Value);
            _settings.MaxClicks = Decimal.ToInt32(_countInput.Value);
            _settings.TopMost = _topMostCheck.Checked;
            _settings.RandomizeInterval = _randomIntervalCheck.Checked;
            _settings.ToggleHotkey = _toggleHotkey;
            _settings.StopHotkey = _stopHotkey;
            _settings.Save();
        }

        private void MainFormOnClosing(object sender, FormClosingEventArgs e)
        {
            _closing = true;
            _uiTimer.Stop();
            SaveSettings();
            UnregisterHotkeys();
            _engine.Dispose();
        }

        private void FooterOnPaint(object sender, PaintEventArgs e)
        {
            using (Pen line = new Pen(Theme.Border, 1f))
            {
                int margin = Theme.Scale(_footer, 22);
                e.Graphics.DrawLine(
                    line,
                    margin,
                    0,
                    Math.Max(margin, _footer.Width - margin),
                    0);
            }
        }

        private void LayoutFooter()
        {
            if (_footerHotkeys == null ||
                _hotkeySettingsLink == null ||
                _footer == null)
            {
                return;
            }

            int margin = Theme.Scale(_footer, 22);
            int linkY = Math.Max(
                0,
                (_footer.ClientSize.Height - _hotkeySettingsLink.Height) / 2);
            int linkX = Math.Max(
                margin,
                _footer.ClientSize.Width - margin - _hotkeySettingsLink.Width);
            _hotkeySettingsLink.Location = new Point(linkX, linkY);

            int hotkeyHeight = Math.Max(
                Theme.Scale(_footer, 18),
                _footerHotkeys.Font.Height + Theme.Scale(_footer, 2));
            int hotkeyWidth = Math.Max(
                Theme.Scale(_footer, 80),
                linkX - margin - Theme.Scale(_footer, 10));
            _footerHotkeys.Bounds = new Rectangle(
                margin,
                Math.Max(0, (_footer.ClientSize.Height - hotkeyHeight) / 2),
                hotkeyWidth,
                hotkeyHeight);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_uiTimer != null)
                {
                    _uiTimer.Stop();
                    _uiTimer.Dispose();
                }

                if (_tooltip != null)
                {
                    _tooltip.Dispose();
                }

                if (_engine != null)
                {
                    _engine.Dispose();
                }
            }

            base.Dispose(disposing);
        }
    }
}
