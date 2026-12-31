using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace Fdp.Toolkit.Runner
{
    /// <summary>
    /// ⭐ <c>CE-3940</c> — the headless frame loop's pacing: a REGULAR tick period (the user, `2026-12-31`: *"keep regular tick period for smooth
    /// simulation (avoiding irregular frames) — not 3 frames with Sleep 1 ms and then 2 frames with no sleep in between to catch the delay"*).
    /// <list type="bullet">
    /// <item>⭐ each frame ends at a fixed DEADLINE (start + k × period); a frame that ran late moves the deadline to now — ⛔ never a burst of
    /// back-to-back frames to catch up (a late frame is absorbed by the live run's dynamic step).</item>
    /// <item>⭐ the wait is passive and precise: a high-resolution waitable timer on Windows (0.5 ms, Windows 10 1803+; else the 1 ms system timer
    /// requested for the process), <see cref="Thread.Sleep(int)"/> elsewhere, each stopped ~0.3 ms early and the rest spun (≈2 % of one core at 60 Hz).</item>
    /// <item>⭐ on Windows the process opts out of power throttling (EcoQoS) and of the background timer-resolution clamp: headless is the normal
    /// production case, not a background job.</item>
    /// </list>
    /// </summary>
    public sealed class HeadlessFrameClock : IDisposable
    {
        private static readonly long SpinTicks = Stopwatch.Frequency * 3 / 10_000;   // the last 0.3 ms is spun
        private long _deadline;
        private IntPtr _timer;
        private bool _timerPeriod;

        /// <summary>The frame period in Stopwatch ticks (0 = no cap: <see cref="WaitForNextFrame"/> returns at once).</summary>
        public long PeriodTicks { get; private set; }

        /// <summary>Frames that started late (a deadline already passed) — the pacing could not hold the period.</summary>
        public long LateFrames { get; private set; }

        public HeadlessFrameClock()
        {
            if (!OperatingSystem.IsWindows()) return;
            Windows.DisablePowerThrottling();
            _timer = Windows.CreateHighResolutionTimer();
            if (_timer == IntPtr.Zero) _timerPeriod = Windows.TimeBeginPeriod1();   // older Windows: the 1 ms system timer
        }

        /// <summary>Sets the rate (frames per second; 0 = none) — read before every wait, so <c>Run to …</c> can lift it.</summary>
        public void SetRate(int hz)
        {
            long period = hz > 0 ? Stopwatch.Frequency / hz : 0;
            if (period == PeriodTicks) return;
            PeriodTicks = period;
            _deadline = 0;   // restart the schedule
        }

        /// <summary>Waits until the next frame's deadline (call at the END of a frame).</summary>
        public void WaitForNextFrame()
        {
            if (PeriodTicks <= 0) return;
            long now = Stopwatch.GetTimestamp();
            _deadline = _deadline == 0 ? now + PeriodTicks : _deadline + PeriodTicks;
            if (_deadline <= now)
            {
                // late: ⛔ no catch-up burst — the next frame starts now and the schedule restarts from it
                LateFrames++;
                _deadline = now;
                return;
            }
            long sleep = _deadline - now - SpinTicks;
            if (sleep > 0)
            {
                if (_timer != IntPtr.Zero) Windows.Wait(_timer, sleep);
                else Thread.Sleep(TimeSpan.FromTicks(sleep * TimeSpan.TicksPerSecond / Stopwatch.Frequency));
            }
            while (Stopwatch.GetTimestamp() < _deadline) Thread.SpinWait(20);
        }

        public void Dispose()
        {
            if (!OperatingSystem.IsWindows()) return;
            if (_timer != IntPtr.Zero) { Windows.CloseHandle(_timer); _timer = IntPtr.Zero; }
            if (_timerPeriod) { Windows.TimeEndPeriod1(); _timerPeriod = false; }
        }

        private static class Windows
        {
            private const uint CREATE_WAITABLE_TIMER_HIGH_RESOLUTION = 0x00000002;
            private const uint TIMER_ALL_ACCESS = 0x1F0003;
            private const int ProcessPowerThrottling = 4;
            private const uint PROCESS_POWER_THROTTLING_EXECUTION_SPEED = 0x1;
            private const uint PROCESS_POWER_THROTTLING_IGNORE_TIMER_RESOLUTION = 0x4;

            [StructLayout(LayoutKind.Sequential)]
            private struct PowerThrottlingState { public uint Version, ControlMask, StateMask; }

            [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
            private static extern IntPtr CreateWaitableTimerExW(IntPtr attributes, string? name, uint flags, uint access);
            [DllImport("kernel32.dll", SetLastError = true)]
            private static extern bool SetWaitableTimer(IntPtr timer, ref long dueTime, int period, IntPtr completion, IntPtr arg, bool resume);
            [DllImport("kernel32.dll", SetLastError = true)]
            private static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);
            [DllImport("kernel32.dll", SetLastError = true)]
            internal static extern bool CloseHandle(IntPtr handle);
            [DllImport("kernel32.dll")]
            private static extern IntPtr GetCurrentProcess();
            [DllImport("kernel32.dll", SetLastError = true)]
            private static extern bool SetProcessInformation(IntPtr process, int infoClass, ref PowerThrottlingState info, uint size);
            [DllImport("winmm.dll")]
            private static extern uint timeBeginPeriod(uint period);
            [DllImport("winmm.dll")]
            private static extern uint timeEndPeriod(uint period);

            internal static IntPtr CreateHighResolutionTimer()
            {
                try { return CreateWaitableTimerExW(IntPtr.Zero, null, CREATE_WAITABLE_TIMER_HIGH_RESOLUTION, TIMER_ALL_ACCESS); }
                catch { return IntPtr.Zero; }
            }

            /// <summary>A relative wait of <paramref name="stopwatchTicks"/> on the timer (due time in 100 ns units, negative = relative).</summary>
            internal static void Wait(IntPtr timer, long stopwatchTicks)
            {
                long due = -(stopwatchTicks * 10_000_000 / Stopwatch.Frequency);
                if (due >= 0) return;
                if (SetWaitableTimer(timer, ref due, 0, IntPtr.Zero, IntPtr.Zero, false)) WaitForSingleObject(timer, 0xFFFFFFFF);
            }

            /// <summary>Opt out of EcoQoS (execution speed) and of the timer-resolution clamp Windows applies to background processes.</summary>
            internal static void DisablePowerThrottling()
            {
                try
                {
                    var state = new PowerThrottlingState
                    {
                        Version = 1,
                        ControlMask = PROCESS_POWER_THROTTLING_EXECUTION_SPEED | PROCESS_POWER_THROTTLING_IGNORE_TIMER_RESOLUTION,
                        StateMask = 0,   // the controlled behaviours OFF
                    };
                    SetProcessInformation(GetCurrentProcess(), ProcessPowerThrottling, ref state, (uint)Marshal.SizeOf<PowerThrottlingState>());
                }
                catch { /* an older Windows without the call: nothing to opt out of */ }
            }

            internal static bool TimeBeginPeriod1() { try { return timeBeginPeriod(1) == 0; } catch { return false; } }
            internal static void TimeEndPeriod1() { try { timeEndPeriod(1); } catch { } }
        }
    }
}
