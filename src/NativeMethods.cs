using System;
using System.Runtime.InteropServices;

namespace TinyClicker
{
    /// <summary>
    /// Thin Win32 layer: mouse injection, global hotkeys and a few helpers.
    /// No third-party packages and no screen capture.
    /// </summary>
    internal static class NativeMethods
    {
        internal const int WM_HOTKEY = 0x0312;
        internal const uint MOD_NOREPEAT = 0x4000;

        private const uint INPUT_MOUSE = 0;
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public MOUSEINPUT mi;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetCursorPos(out POINT point);

        [DllImport("user32.dll")]
        internal static extern IntPtr WindowFromPoint(POINT point);

        [DllImport("user32.dll")]
        internal static extern IntPtr GetAncestor(IntPtr handle, uint flags);

        [DllImport("user32.dll")]
        internal static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint uPeriod);

        [DllImport("kernel32.dll")]
        private static extern void SetLastError(uint dwErrCode);

        internal static void BeginHighResolutionTimers()
        {
            timeBeginPeriod(1);
        }

        internal static void EndHighResolutionTimers()
        {
            timeEndPeriod(1);
        }

        internal static bool RegisterHotkey(
            IntPtr handle,
            int id,
            uint modifiers,
            uint virtualKey)
        {
            return RegisterHotKey(
                handle,
                id,
                modifiers | MOD_NOREPEAT,
                virtualKey);
        }

        internal static bool UnregisterHotkey(IntPtr handle, int id)
        {
            return UnregisterHotKey(handle, id);
        }

        /// <summary>
        /// Sends a complete down/up pair at the current cursor position.
        /// Returns false when Windows blocks the injection (for example, the
        /// target window is elevated and this process is not).
        /// </summary>
        internal static bool SendClick(ClickButton button, out int win32Error)
        {
            uint down;
            uint up;
            switch (button)
            {
                case ClickButton.Right:
                    down = MOUSEEVENTF_RIGHTDOWN;
                    up = MOUSEEVENTF_RIGHTUP;
                    break;
                case ClickButton.Middle:
                    down = MOUSEEVENTF_MIDDLEDOWN;
                    up = MOUSEEVENTF_MIDDLEUP;
                    break;
                default:
                    down = MOUSEEVENTF_LEFTDOWN;
                    up = MOUSEEVENTF_LEFTUP;
                    break;
            }

            INPUT[] inputs = new INPUT[2];
            inputs[0].type = INPUT_MOUSE;
            inputs[0].mi.dwFlags = down;
            inputs[1].type = INPUT_MOUSE;
            inputs[1].mi.dwFlags = up;

            SetLastError(0);
            uint sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
            win32Error = Marshal.GetLastWin32Error();
            return sent == (uint)inputs.Length;
        }
    }
}
