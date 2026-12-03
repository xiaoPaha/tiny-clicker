using System;
using System.Diagnostics;
using System.Threading;

namespace TinyClicker
{
    internal enum ClickButton
    {
        Left = 0,
        Right = 1,
        Middle = 2
    }

    internal enum EngineState
    {
        Idle = 0,
        Waiting = 1,
        Running = 2,
        Stopped = 3,
        Completed = 4,
        Faulted = 5
    }

    internal sealed class ClickOptions
    {
        public int IntervalMs = 100;
        public int DelayMs = 0;
        public int MaxClicks = 0;
        public ClickButton Button = ClickButton.Left;
        public bool RandomizeInterval;

        public ClickOptions()
        {
            RandomizeInterval = false;
        }

        internal string Validate()
        {
            if (IntervalMs < 1 || IntervalMs > 600000)
            {
                return "点击间隔必须在 1 到 600000 毫秒之间。";
            }

            if (DelayMs < 0 || DelayMs > 600000)
            {
                return "启动延迟必须在 0 到 600000 毫秒之间。";
            }

            if (MaxClicks < 0 || MaxClicks > 1000000000)
            {
                return "点击次数必须在 0 到 1000000000 之间（0 表示无限）。";
            }

            return null;
        }
    }

    /// <summary>
    /// Runs clicks on a background thread. The UI only polls the thread-safe
    /// properties below, so closing the window can never leave clicks running.
    /// </summary>
    internal sealed class ClickEngine : IDisposable
    {
        private readonly object _gate = new object();
        private readonly Func<ClickButton, bool> _sender;

        private Thread _worker;
        private bool _disposed;
        private int _state = (int)EngineState.Idle;
        private int _stopRequested;
        private int _count;
        private int _delayRemainingMs;
        private int _intervalMs;
        private int _delayMs;
        private int _maxClicks;
        private int _lastWin32Error;
        private bool _randomizeInterval;
        private ClickButton _button;
        private volatile string _lastError;

        internal ClickEngine()
        {
            _sender = SendWithNativeInput;
        }

        /// <summary>Used by the test harness to avoid touching the real mouse.</summary>
        internal ClickEngine(Func<ClickButton, bool> sender)
        {
            if (sender == null)
            {
                throw new ArgumentNullException("sender");
            }

            _sender = sender;
        }

        internal EngineState State
        {
            get { return (EngineState)Volatile.Read(ref _state); }
        }

        internal bool IsActive
        {
            get
            {
                EngineState state = State;
                return state == EngineState.Waiting || state == EngineState.Running;
            }
        }

        internal int ClickCount
        {
            get { return Volatile.Read(ref _count); }
        }

        internal int DelayRemainingMs
        {
            get { return Volatile.Read(ref _delayRemainingMs); }
        }

        internal string LastError
        {
            get { return _lastError; }
        }

        /// <summary>
        /// Optional final check that runs after the start delay and before the
        /// first click. Returning a non-empty string aborts the run and shows
        /// that message to the user.
        /// </summary>
        internal Func<string> PreflightCheck { get; set; }

        internal bool Start(ClickOptions options, out string error)
        {
            if (options == null)
            {
                error = "缺少点击参数。";
                return false;
            }

            error = options.Validate();
            if (error != null)
            {
                return false;
            }

            lock (_gate)
            {
                if (_disposed)
                {
                    error = "连点器已经关闭。";
                    return false;
                }

                if (_worker != null && _worker.IsAlive)
                {
                    error = "连点器正在运行。";
                    return false;
                }

                _intervalMs = options.IntervalMs;
                _delayMs = options.DelayMs;
                _maxClicks = options.MaxClicks;
                _button = options.Button;
                _randomizeInterval = options.RandomizeInterval;
                _lastError = null;
                _lastWin32Error = 0;
                _count = 0;
                _delayRemainingMs = options.DelayMs;
                Interlocked.Exchange(ref _stopRequested, 0);
                Interlocked.Exchange(
                    ref _state,
                    (int)(options.DelayMs > 0 ? EngineState.Waiting : EngineState.Running));

                _worker = new Thread(Run);
                _worker.IsBackground = true;
                _worker.Name = "TinyClicker input loop";
                try
                {
                    _worker.Start();
                }
                catch (Exception ex)
                {
                    Interlocked.Exchange(ref _state, (int)EngineState.Faulted);
                    _lastError = "无法启动点击线程：" + ex.Message;
                    error = _lastError;
                    _worker = null;
                    return false;
                }
            }

            return true;
        }

        internal void Stop()
        {
            Interlocked.Exchange(ref _stopRequested, 1);
        }

        private bool SendWithNativeInput(ClickButton button)
        {
            int win32Error;
            bool sent = NativeMethods.SendClick(button, out win32Error);
            _lastWin32Error = win32Error;
            return sent;
        }

        private bool ShouldStop
        {
            get { return Volatile.Read(ref _stopRequested) != 0; }
        }

        private void Run()
        {
            NativeMethods.BeginHighResolutionTimers();
            try
            {
                if (!WaitStartDelay())
                {
                    Finish(EngineState.Stopped);
                    return;
                }

                string preflightError = RunPreflightCheck();
                if (!string.IsNullOrEmpty(preflightError))
                {
                    _lastError = preflightError;
                    Finish(EngineState.Faulted);
                    return;
                }

                Interlocked.Exchange(ref _state, (int)EngineState.Running);
                Stopwatch clock = Stopwatch.StartNew();
                long nextClickAt = 0;
                Random random = new Random();

                while (!ShouldStop)
                {
                    bool sent;
                    try
                    {
                        sent = _sender(_button);
                    }
                    catch (Exception ex)
                    {
                        _lastError = "发送点击时发生异常：" + ex.Message;
                        Finish(EngineState.Faulted);
                        return;
                    }

                    if (!sent)
                    {
                        _lastError = BuildInputError();
                        Finish(EngineState.Faulted);
                        return;
                    }

                    int count = Interlocked.Increment(ref _count);
                    if (_maxClicks > 0 && count >= _maxClicks)
                    {
                        Finish(EngineState.Completed);
                        return;
                    }

                    nextClickAt += _randomizeInterval
                        ? JitteredInterval(_intervalMs, random)
                        : _intervalMs;
                    while (!ShouldStop)
                    {
                        long remaining = nextClickAt - clock.ElapsedMilliseconds;
                        if (remaining <= 0)
                        {
                            break;
                        }

                        Thread.Sleep((int)Math.Min(remaining, 20L));
                    }

                    // If the machine was asleep or stalled for more than a second,
                    // do not fire a burst to "catch up" missed clicks.
                    if (clock.ElapsedMilliseconds - nextClickAt > 1000)
                    {
                        nextClickAt = clock.ElapsedMilliseconds;
                    }
                }

                Finish(EngineState.Stopped);
            }
            catch (Exception ex)
            {
                _lastError = "点击循环意外停止：" + ex.Message;
                Finish(EngineState.Faulted);
            }
            finally
            {
                NativeMethods.EndHighResolutionTimers();
            }
        }

        private bool WaitStartDelay()
        {
            if (_delayMs <= 0)
            {
                Volatile.Write(ref _delayRemainingMs, 0);
                return !ShouldStop;
            }

            Stopwatch delayClock = Stopwatch.StartNew();
            while (!ShouldStop)
            {
                long remaining = _delayMs - delayClock.ElapsedMilliseconds;
                if (remaining <= 0)
                {
                    break;
                }

                Volatile.Write(ref _delayRemainingMs, (int)remaining);
                Thread.Sleep((int)Math.Min(remaining, 50L));
            }

            Volatile.Write(ref _delayRemainingMs, 0);
            return !ShouldStop;
        }

        private string RunPreflightCheck()
        {
            Func<string> check = PreflightCheck;
            if (check == null)
            {
                return null;
            }

            try
            {
                return check();
            }
            catch (Exception ex)
            {
                return "检查点击目标时发生错误：" + ex.Message;
            }
        }

        /// <summary>Randomizes a delay by ±20%, never below 1 ms.</summary>
        internal static int JitteredInterval(int baseInterval, Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException("random");
            }

            double factor = 0.8 + random.NextDouble() * 0.4;
            int result = (int)Math.Round(baseInterval * factor);
            return Math.Max(1, result);
        }

        private string BuildInputError()
        {
            if (_lastWin32Error == 5)
            {
                return "系统拒绝了点击：目标窗口可能以管理员身份运行，请尝试以管理员身份运行轻点。";
            }

            if (_lastWin32Error != 0)
            {
                return string.Format(
                    "系统拒绝了模拟点击（错误码 {0}），请检查目标窗口权限。",
                    _lastWin32Error);
            }

            return "Windows 未接受模拟点击，请检查目标窗口权限。";
        }

        private void Finish(EngineState finalState)
        {
            Interlocked.Exchange(ref _state, (int)finalState);
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
            }

            Stop();
            Thread worker;
            lock (_gate)
            {
                worker = _worker;
            }

            if (worker != null)
            {
                try
                {
                    worker.Join(2000);
                }
                catch (ThreadStateException)
                {
                    // The thread has not started or has already exited; nothing to join.
                }
            }
        }
    }
}
