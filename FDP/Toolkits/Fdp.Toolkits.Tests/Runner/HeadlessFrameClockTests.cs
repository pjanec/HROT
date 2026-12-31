using System.Diagnostics;
using System.Threading;
using Fdp.Toolkit.Runner;
using Xunit;

namespace Fdp.Toolkit.Tests.Runner
{
    /// <summary>⭐ CE-3940 — the headless loop's pacing: a REGULAR period, and a late frame is followed by normal frames, ⛔ never a catch-up burst
    /// (the user: "not 3 frames with Sleep 1 ms and then 2 frames with no sleep in between to catch the delay").</summary>
    public class HeadlessFrameClockTests
    {
        private static double Ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

        [Fact]
        public void CE3940_ThePeriodHolds_AndALateFrame_IsNotCaughtUpByABurst()
        {
            using var clock = new HeadlessFrameClock();
            clock.SetRate(50);   // 20 ms
            clock.WaitForNextFrame();
            long start = Stopwatch.GetTimestamp();
            for (int i = 0; i < 10; i++) clock.WaitForNextFrame();
            double mean = Ms(Stopwatch.GetTimestamp() - start) / 10;
            Assert.InRange(mean, 18.0, 24.0);

            Thread.Sleep(70);            // a frame that ran 3.5 periods late
            clock.WaitForNextFrame();    // returns at once: late
            for (int i = 0; i < 3; i++)
            {
                long t = Stopwatch.GetTimestamp();
                clock.WaitForNextFrame();
                Assert.True(Ms(Stopwatch.GetTimestamp() - t) > 15.0, $"frame {i} after the late one came at once — a catch-up burst");
            }
            Assert.True(clock.LateFrames >= 1);
        }

        [Fact]
        public void CE3940_NoRate_DoesNotWait()
        {
            using var clock = new HeadlessFrameClock();
            clock.SetRate(0);
            long t = Stopwatch.GetTimestamp();
            for (int i = 0; i < 100; i++) clock.WaitForNextFrame();
            Assert.True(Ms(Stopwatch.GetTimestamp() - t) < 50);
        }
    }
}
