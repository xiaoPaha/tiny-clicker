using System;
using System.Text;
using System.Windows.Forms;

namespace TinyClicker
{
    [Flags]
    internal enum HotkeyModifiers
    {
        None = 0,
        Alt = 1,
        Control = 2,
        Shift = 4,
        Windows = 8
    }

    /// <summary>
    /// A keyboard hotkey. The numeric modifier values intentionally match the
    /// Win32 MOD_ALT / MOD_CONTROL / MOD_SHIFT / MOD_WIN constants.
    /// </summary>
    internal struct HotkeyGesture : IEquatable<HotkeyGesture>
    {
        private readonly int _virtualKey;
        private readonly HotkeyModifiers _modifiers;

        internal HotkeyGesture(Keys key, HotkeyModifiers modifiers)
            : this((int)key, modifiers)
        {
        }

        internal HotkeyGesture(int virtualKey, HotkeyModifiers modifiers)
        {
            _virtualKey = virtualKey;
            _modifiers = modifiers;
        }

        internal int VirtualKey
        {
            get { return _virtualKey; }
        }

        internal Keys Key
        {
            get { return (Keys)_virtualKey; }
        }

        internal HotkeyModifiers Modifiers
        {
            get { return _modifiers; }
        }

        internal uint Win32Modifiers
        {
            get { return (uint)_modifiers; }
        }

        internal bool IsUsable
        {
            get
            {
                if (_virtualKey <= 0 || _virtualKey > 0xFE)
                {
                    return false;
                }

                if ((_modifiers & ~(HotkeyModifiers.Alt |
                                    HotkeyModifiers.Control |
                                    HotkeyModifiers.Shift |
                                    HotkeyModifiers.Windows)) != 0)
                {
                    return false;
                }

                Keys key = (Keys)_virtualKey;
                if (key == Keys.None ||
                    key == Keys.ControlKey ||
                    key == Keys.ShiftKey ||
                    key == Keys.Menu ||
                    key == Keys.LWin ||
                    key == Keys.RWin ||
                    key == Keys.LButton ||
                    key == Keys.RButton ||
                    key == Keys.MButton ||
                    key == Keys.XButton1 ||
                    key == Keys.XButton2)
                {
                    return false;
                }

                return true;
            }
        }

        internal string DisplayName
        {
            get
            {
                StringBuilder text = new StringBuilder();
                if ((_modifiers & HotkeyModifiers.Control) != 0)
                {
                    text.Append("Ctrl+");
                }

                if ((_modifiers & HotkeyModifiers.Alt) != 0)
                {
                    text.Append("Alt+");
                }

                if ((_modifiers & HotkeyModifiers.Shift) != 0)
                {
                    text.Append("Shift+");
                }

                if ((_modifiers & HotkeyModifiers.Windows) != 0)
                {
                    text.Append("Win+");
                }

                text.Append(KeyName(Key));
                return text.ToString();
            }
        }

        internal static HotkeyGesture DefaultToggle
        {
            get { return new HotkeyGesture(Keys.F6, HotkeyModifiers.None); }
        }

        internal static HotkeyGesture DefaultStop
        {
            get { return new HotkeyGesture(Keys.F7, HotkeyModifiers.None); }
        }

        internal static bool IsAlphaNumeric(Keys key)
        {
            return (key >= Keys.A && key <= Keys.Z) ||
                   (key >= Keys.D0 && key <= Keys.D9) ||
                   (key >= Keys.NumPad0 && key <= Keys.NumPad9);
        }

        /// <summary>
        /// Returns true for combinations that are safe to register globally.
        /// A bare letter would swallow normal typing, so unmodified keys are
        /// limited to F1-F24; letters and digits additionally need Ctrl or Alt.
        /// </summary>
        internal static bool IsAllowedForGlobalUse(Keys key, HotkeyModifiers modifiers)
        {
            HotkeyGesture gesture = new HotkeyGesture(key, modifiers);
            if (!gesture.IsUsable)
            {
                return false;
            }

            if (modifiers == HotkeyModifiers.None)
            {
                return key >= Keys.F1 && key <= Keys.F24;
            }

            if (IsAlphaNumeric(key) &&
                (modifiers & (HotkeyModifiers.Control | HotkeyModifiers.Alt)) == 0)
            {
                return false;
            }

            return true;
        }

        internal static string KeyName(Keys key)
        {
            switch (key)
            {
                case Keys.D0: return "0";
                case Keys.D1: return "1";
                case Keys.D2: return "2";
                case Keys.D3: return "3";
                case Keys.D4: return "4";
                case Keys.D5: return "5";
                case Keys.D6: return "6";
                case Keys.D7: return "7";
                case Keys.D8: return "8";
                case Keys.D9: return "9";
                case Keys.NumPad0: return "Num0";
                case Keys.NumPad1: return "Num1";
                case Keys.NumPad2: return "Num2";
                case Keys.NumPad3: return "Num3";
                case Keys.NumPad4: return "Num4";
                case Keys.NumPad5: return "Num5";
                case Keys.NumPad6: return "Num6";
                case Keys.NumPad7: return "Num7";
                case Keys.NumPad8: return "Num8";
                case Keys.NumPad9: return "Num9";
                case Keys.Return: return "Enter";
                case Keys.Escape: return "Esc";
                case Keys.Back: return "Backspace";
                case Keys.Prior: return "PageUp";
                case Keys.Next: return "PageDown";
                case Keys.Capital: return "CapsLock";
                case Keys.NumLock: return "NumLock";
                case Keys.Scroll: return "ScrollLock";
                case Keys.Snapshot: return "PrintScreen";
                case Keys.OemSemicolon: return ";";
                case Keys.Oemplus: return "+";
                case Keys.Oemcomma: return ",";
                case Keys.OemMinus: return "-";
                case Keys.OemPeriod: return ".";
                case Keys.OemQuestion: return "/";
                case Keys.Oemtilde: return "`";
                case Keys.OemOpenBrackets: return "[";
                case Keys.OemPipe: return "\\";
                case Keys.OemCloseBrackets: return "]";
                case Keys.OemQuotes: return "'";
                default: return key.ToString();
            }
        }

        public bool Equals(HotkeyGesture other)
        {
            return _virtualKey == other._virtualKey &&
                   _modifiers == other._modifiers;
        }

        public override bool Equals(object obj)
        {
            return obj is HotkeyGesture && Equals((HotkeyGesture)obj);
        }

        public override int GetHashCode()
        {
            return (_virtualKey * 397) ^ (int)_modifiers;
        }

        public override string ToString()
        {
            return DisplayName;
        }

        public static bool operator ==(HotkeyGesture left, HotkeyGesture right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(HotkeyGesture left, HotkeyGesture right)
        {
            return !left.Equals(right);
        }
    }
}
