using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace TinyClicker
{
    internal static class SelfTest
    {
        private static int _failures;

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length >= 2 &&
                string.Equals(args[0], "--target", StringComparison.OrdinalIgnoreCase))
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new ClickTargetForm(args[1]));
                return 0;
            }

            Console.WriteLine("TinyClicker self-test");
            Console.WriteLine("=====================");

            Run("settings round-trip", TestSettingsRoundTrip);
            Run("settings validation", TestSettingsValidation);
            Run("engine completes fixed count", TestEngineCompletes);
            Run("engine stops promptly", TestEngineStops);
            Run("engine reports input failure", TestEngineReportsFailure);
            Run("engine waits for start delay", TestEngineDelay);
            Run("engine preflight stops before clicking", TestEnginePreflight);
            Run("target guard rejects own window", TestSelfTargetGuard);
            Run("random interval stays in range", TestJitteredInterval);
            Run("hotkey rules and display", TestHotkeyRules);

            Console.WriteLine();
            if (_failures == 0)
            {
                Console.WriteLine("ALL TESTS PASSED");
                return 0;
            }

            Console.WriteLine("{0} TEST(S) FAILED", _failures);
            return 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS  " + name);
            }
            catch (Exception ex)
            {
                _failures++;
                Console.WriteLine("FAIL  " + name);
                Console.WriteLine("      " + ex.Message);
            }
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static bool WaitUntil(Func<bool> condition, int timeoutMs)
        {
            Stopwatch clock = Stopwatch.StartNew();
            while (clock.ElapsedMilliseconds < timeoutMs)
            {
                if (condition())
                {
                    return true;
                }

                Thread.Sleep(10);
            }

            return condition();
        }

        private static void TestSettingsRoundTrip()
        {
            string directory = Path.Combine(
                Path.GetTempPath(),
                "TinyClickerTests-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "settings.ini");

            try
            {
                AppSettings original = new AppSettings
                {
                    IntervalMs = 37,
                    Button = ClickButton.Middle,
                    MaxClicks = 1234,
                    DelaySeconds = 4,
                    TopMost = true,
                    RandomizeInterval = true,
                    ToggleHotkey = new HotkeyGesture(
                        Keys.F8,
                        HotkeyModifiers.Control | HotkeyModifiers.Alt),
                    StopHotkey = new HotkeyGesture(
                        Keys.F9,
                        HotkeyModifiers.Shift)
                };
                original.SaveTo(path);

                AppSettings loaded = AppSettings.LoadFrom(path);
                Check(loaded.IntervalMs == 37, "interval did not round-trip");
                Check(loaded.Button == ClickButton.Middle, "button did not round-trip");
                Check(loaded.MaxClicks == 1234, "click count did not round-trip");
                Check(loaded.DelaySeconds == 4, "delay did not round-trip");
                Check(loaded.TopMost, "topmost did not round-trip");
                Check(loaded.RandomizeInterval, "random interval did not round-trip");
                Check(
                    loaded.ToggleHotkey == original.ToggleHotkey,
                    "toggle hotkey did not round-trip");
                Check(
                    loaded.StopHotkey == original.StopHotkey,
                    "stop hotkey did not round-trip");
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private static void TestSettingsValidation()
        {
            string directory = Path.Combine(
                Path.GetTempPath(),
                "TinyClickerTests-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "settings.ini");

            try
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(
                    path,
                    "interval_ms=0\r\nbutton=bogus\r\nmax_clicks=-4\r\n" +
                    "delay_seconds=99\r\ntopmost=0\r\nrandom_interval=1\r\n" +
                    "toggle_key=65\r\ntoggle_modifiers=0\r\n" +
                    "stop_key=65\r\nstop_modifiers=0\r\n");

                AppSettings loaded = AppSettings.LoadFrom(path);
                Check(loaded.IntervalMs == 100, "invalid interval was not reset");
                Check(loaded.Button == ClickButton.Left, "invalid button was not reset");
                Check(loaded.MaxClicks == 0, "invalid click count was not reset");
                Check(loaded.DelaySeconds == 2, "invalid delay was not reset");
                Check(!loaded.TopMost, "topmost should be false");
                Check(loaded.RandomizeInterval, "random interval should stay enabled");
                Check(
                    loaded.ToggleHotkey == HotkeyGesture.DefaultToggle,
                    "invalid toggle hotkey was not reset");
                Check(
                    loaded.StopHotkey == HotkeyGesture.DefaultStop,
                    "invalid stop hotkey was not reset");
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private static void TestEngineCompletes()
        {
            int sent = 0;
            using (ClickEngine engine = new ClickEngine(
                delegate(ClickButton button)
                {
                    Interlocked.Increment(ref sent);
                    return true;
                }))
            {
                ClickOptions options = new ClickOptions
                {
                    IntervalMs = 8,
                    DelayMs = 0,
                    MaxClicks = 5,
                    Button = ClickButton.Left
                };

                string error;
                Check(engine.Start(options, out error), "start failed: " + error);
                Check(
                    WaitUntil(
                        delegate
                        {
                            return engine.State == EngineState.Completed;
                        },
                        3000),
                    "engine did not complete; state=" + engine.State);
                Check(engine.ClickCount == 5, "expected 5 clicks, got " + engine.ClickCount);
                Check(sent == 5, "sender expected 5 calls, got " + sent);
            }
        }

        private static void TestEngineStops()
        {
            int sent = 0;
            using (ClickEngine engine = new ClickEngine(
                delegate(ClickButton button)
                {
                    Interlocked.Increment(ref sent);
                    return true;
                }))
            {
                string error;
                Check(
                    engine.Start(
                        new ClickOptions
                        {
                            IntervalMs = 5,
                            DelayMs = 0,
                            MaxClicks = 0,
                            Button = ClickButton.Left
                        },
                        out error),
                    "start failed: " + error);

                Check(
                    WaitUntil(
                        delegate
                        {
                            return engine.ClickCount >= 4;
                        },
                        2000),
                    "engine did not produce enough clicks");

                engine.Stop();
                Check(
                    WaitUntil(
                        delegate
                        {
                            return !engine.IsActive;
                        },
                        2000),
                    "engine stayed active after stop");
                int frozen = engine.ClickCount;
                Thread.Sleep(120);
                Check(
                    engine.ClickCount == frozen,
                    "engine kept clicking after stop");
                Check(engine.State == EngineState.Stopped, "state should be Stopped");
            }
        }

        private static void TestEngineReportsFailure()
        {
            using (ClickEngine engine = new ClickEngine(
                delegate(ClickButton button)
                {
                    return false;
                }))
            {
                string error;
                Check(
                    engine.Start(
                        new ClickOptions
                        {
                            IntervalMs = 5,
                            DelayMs = 0,
                            MaxClicks = 0,
                            Button = ClickButton.Left
                        },
                        out error),
                    "start failed: " + error);

                Check(
                    WaitUntil(
                        delegate
                        {
                            return engine.State == EngineState.Faulted;
                        },
                        2000),
                    "engine did not fault");
                Check(
                    !string.IsNullOrEmpty(engine.LastError),
                    "fault did not expose an error message");
            }
        }

        private static void TestEngineDelay()
        {
            using (ClickEngine engine = new ClickEngine(
                delegate(ClickButton button)
                {
                    return true;
                }))
            {
                string error;
                Check(
                    engine.Start(
                        new ClickOptions
                        {
                            IntervalMs = 10,
                            DelayMs = 220,
                            MaxClicks = 1,
                            Button = ClickButton.Left
                        },
                        out error),
                    "start failed: " + error);

                Thread.Sleep(80);
                Check(
                    engine.State == EngineState.Waiting,
                    "engine should be waiting during delay");
                Check(
                    engine.ClickCount == 0,
                    "engine clicked before the delay elapsed");
                Check(
                    WaitUntil(
                        delegate
                        {
                            return engine.State == EngineState.Completed;
                        },
                        3000),
                    "delayed engine did not complete");
            }
        }

        private static void TestEnginePreflight()
        {
            int sent = 0;
            using (ClickEngine engine = new ClickEngine(
                delegate(ClickButton button)
                {
                    Interlocked.Increment(ref sent);
                    return true;
                }))
            {
                engine.PreflightCheck = delegate
                {
                    return "guard blocked this run";
                };

                string error;
                Check(
                    engine.Start(
                        new ClickOptions
                        {
                            IntervalMs = 5,
                            DelayMs = 80,
                            MaxClicks = 0,
                            Button = ClickButton.Left
                        },
                        out error),
                    "start failed: " + error);

                Check(
                    WaitUntil(
                        delegate
                        {
                            return engine.State == EngineState.Faulted;
                        },
                        3000),
                    "preflight did not stop the engine");
                Check(sent == 0, "preflight ran after a click was sent");
                Check(
                    engine.LastError == "guard blocked this run",
                    "preflight error was not exposed");
            }
        }

        private static void TestSelfTargetGuard()
        {
            using (Form ownWindow = new Form())
            {
                IntPtr handle = ownWindow.Handle;
                string reason = TargetInspector.ValidateWindow(handle);
                Check(
                    !string.IsNullOrEmpty(reason),
                    "own window should be rejected as a click target");
                Check(
                    TargetInspector.ValidateWindow(IntPtr.Zero) == null,
                    "an empty window should not be rejected");
            }
        }

        private static void TestJitteredInterval()
        {
            Random random = new Random(12345);
            bool changed = false;
            for (int i = 0; i < 200; i++)
            {
                int value = ClickEngine.JitteredInterval(100, random);
                Check(value >= 80 && value <= 120, "jitter left the ±20% range");
                if (value != 100)
                {
                    changed = true;
                }
            }

            Check(changed, "jitter never changed the interval");
            Check(
                ClickEngine.JitteredInterval(1, new Random(1)) == 1,
                "jitter must never produce a zero or negative interval");
        }

        private static void TestHotkeyRules()
        {
            HotkeyGesture gesture = new HotkeyGesture(
                Keys.F8,
                HotkeyModifiers.Control | HotkeyModifiers.Alt);
            Check(gesture.IsUsable, "Ctrl+Alt+F8 should be usable");
            Check(
                gesture.DisplayName == "Ctrl+Alt+F8",
                "hotkey display name was wrong: " + gesture.DisplayName);
            Check(
                HotkeyGesture.IsAllowedForGlobalUse(Keys.F8, HotkeyModifiers.None),
                "a bare function key should be allowed");
            Check(
                !HotkeyGesture.IsAllowedForGlobalUse(Keys.A, HotkeyModifiers.None),
                "a bare letter should be rejected");
            Check(
                !HotkeyGesture.IsAllowedForGlobalUse(Keys.A, HotkeyModifiers.Shift),
                "Shift+A should be rejected because it interferes with typing");
            Check(
                HotkeyGesture.IsAllowedForGlobalUse(Keys.A, HotkeyModifiers.Control),
                "Ctrl+A should be allowed");
        }
    }

    /// <summary>
    /// A simple topmost target for an optional end-to-end test. It writes the
    /// click count to disk so an external test process can verify the clicker
    /// without automating this window.
    /// </summary>
    internal sealed class ClickTargetForm : Form
    {
        private readonly string _logPath;
        private readonly System.Windows.Forms.Timer _closeTimer;
        private readonly Font _titleFont;
        private readonly Font _hintFont;
        private int _count;

        internal ClickTargetForm(string logPath)
        {
            _logPath = logPath;
            _titleFont = new Font("Microsoft YaHei UI", 20f, FontStyle.Bold);
            _hintFont = new Font("Microsoft YaHei UI", 9f);
            Text = "TinyClicker Input Target";
            TopMost = true;
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            BackColor = Color.FromArgb(241, 245, 249);
            DoubleBuffered = true;
            Font = new Font("Microsoft YaHei UI", 12f);

            _closeTimer = new System.Windows.Forms.Timer { Interval = 20000 };
            _closeTimer.Tick += delegate
            {
                _closeTimer.Stop();
                Close();
            };
            Shown += delegate
            {
                Activate();
                WriteLog("ready");
                _closeTimer.Start();
            };
            MouseDown += OnTargetMouseDown;
            Paint += OnTargetPaint;
        }

        private void OnTargetMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            _count++;
            WriteLog("count=" + _count + ";button=" + e.Button);
            Invalidate();
        }

        private void OnTargetPaint(object sender, PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            TextRenderer.DrawText(
                e.Graphics,
                "点击目标窗口",
                _titleFont,
                new Rectangle(0, 80, ClientSize.Width, 48),
                Color.FromArgb(15, 23, 42),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(
                e.Graphics,
                "已收到 " + _count + " 次点击",
                Font,
                new Rectangle(0, 150, ClientSize.Width, 40),
                Color.FromArgb(37, 99, 235),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(
                e.Graphics,
                "此窗口会在 20 秒后自动关闭",
                _hintFont,
                new Rectangle(0, 210, ClientSize.Width, 30),
                Color.FromArgb(100, 116, 139),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
        }

        private void WriteLog(string content)
        {
            try
            {
                string directory = Path.GetDirectoryName(_logPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(_logPath, content);
            }
            catch (Exception)
            {
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _closeTimer.Stop();
                _closeTimer.Dispose();
                _titleFont.Dispose();
                _hintFont.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
