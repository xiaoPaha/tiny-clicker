using System;
using System.Runtime.InteropServices;

namespace TinyClicker
{
    /// <summary>
    /// Checks the window under the cursor just before the first click. This
    /// turns the two most common "it only clicks its own window" mistakes into
    /// a clear, early error instead of a stream of useless clicks:
    ///
    /// 1. The pointer is still over the clicker window after the start delay.
    /// 2. The target runs elevated, so Windows UIPI blocks this non-elevated
    ///    process from injecting input into it.
    /// </summary>
    internal static class TargetInspector
    {
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint TOKEN_QUERY = 0x0008;
        private const int TokenElevationClass = 20;
        private const uint GA_ROOT = 2;

        private const string SelfMessage =
            "鼠标还停在轻点窗口上。请先把鼠标移到目标窗口，再按 F6 开始。";

        private const string ElevationMessage =
            "目标窗口以管理员身份运行。请右键轻点，选择“以管理员身份运行”后再试。";

        private static readonly int OwnProcessId = GetCurrentProcessId();
        private static bool? _ownElevated;

        internal static string ValidateClickTarget()
        {
            NativeMethods.POINT point;
            if (!NativeMethods.GetCursorPos(out point))
            {
                return null;
            }

            IntPtr window = NativeMethods.WindowFromPoint(point);
            if (window == IntPtr.Zero)
            {
                return null;
            }

            IntPtr root = NativeMethods.GetAncestor(window, GA_ROOT);
            if (root == IntPtr.Zero)
            {
                root = window;
            }

            return ValidateWindow(root);
        }

        internal static string ValidateWindow(IntPtr window)
        {
            if (window == IntPtr.Zero)
            {
                return null;
            }

            uint processId;
            NativeMethods.GetWindowThreadProcessId(window, out processId);
            if (processId == 0)
            {
                return null;
            }

            if (processId == (uint)OwnProcessId)
            {
                return SelfMessage;
            }

            if (!OwnProcessIsElevated() && TargetProcessIsElevated(processId))
            {
                return ElevationMessage;
            }

            return null;
        }

        private static bool OwnProcessIsElevated()
        {
            if (!_ownElevated.HasValue)
            {
                bool known;
                _ownElevated = QueryElevation(GetCurrentProcess(), out known) && known;
            }

            return _ownElevated.Value;
        }

        private static bool TargetProcessIsElevated(uint processId)
        {
            IntPtr process = OpenProcess(
                PROCESS_QUERY_LIMITED_INFORMATION,
                false,
                processId);
            if (process == IntPtr.Zero)
            {
                // Protected or otherwise unqueryable process. Do not block the
                // click based on a guess; SendInput will report its own error.
                return false;
            }

            try
            {
                bool known;
                return QueryElevation(process, out known) && known;
            }
            finally
            {
                CloseHandle(process);
            }
        }

        private static bool QueryElevation(IntPtr process, out bool known)
        {
            known = false;
            IntPtr token;
            if (!OpenProcessToken(process, TOKEN_QUERY, out token))
            {
                return false;
            }

            try
            {
                TOKEN_ELEVATION elevation = new TOKEN_ELEVATION();
                int size = Marshal.SizeOf(typeof(TOKEN_ELEVATION));
                int returned;
                if (!GetTokenInformation(
                    token,
                    TokenElevationClass,
                    ref elevation,
                    size,
                    out returned))
                {
                    return false;
                }

                known = true;
                return elevation.TokenIsElevated != 0;
            }
            finally
            {
                CloseHandle(token);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TOKEN_ELEVATION
        {
            public int TokenIsElevated;
        }

        [DllImport("kernel32.dll")]
        private static extern int GetCurrentProcessId();

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(
            uint desiredAccess,
            [MarshalAs(UnmanagedType.Bool)] bool inheritHandle,
            uint processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("advapi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool OpenProcessToken(
            IntPtr processHandle,
            uint desiredAccess,
            out IntPtr tokenHandle);

        [DllImport("advapi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetTokenInformation(
            IntPtr tokenHandle,
            int tokenInformationClass,
            ref TOKEN_ELEVATION tokenInformation,
            int tokenInformationLength,
            out int returnLength);
    }
}
