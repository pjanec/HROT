using System;

namespace Fdp.Toolkit.Replay
{
    /// <summary>
    /// ⭐ CE-3329 / CE-3907 — "has the clock come back to the live point after a review?", one rule for everyone who waits for it (the recorder, the device clock).
    /// 📌 Measured: the node puts its world back at its commit, but the MASTER moves the clock back to L a tick later — the first frame after the return carries L in the
    /// restored singleton and the review's clock after it. ⇒ the clock must STAND at L for <see cref="FramesAtLivePoint"/> frames (bounded: after
    /// <see cref="MaxFramesWaiting"/> frames the waiter goes on anyway).
    /// </summary>
    public struct LivePointGate
    {
        /// <summary>Consecutive frames the clock must stand at the live point.</summary>
        public const int FramesAtLivePoint = 3;

        /// <summary>How many frames a waiter waits for the clock to reach the live point before it goes on anyway.</summary>
        public const int MaxFramesWaiting = 600;

        private int _at, _waited;

        /// <summary>One frame at sim time <paramref name="totalTime"/>; true when the wait for <paramref name="liveSimSeconds"/> is over (the gate then re-arms).</summary>
        public bool Arrived(double totalTime, double liveSimSeconds)
        {
            _at = Math.Abs(totalTime - liveSimSeconds) <= 1e-6 ? _at + 1 : 0;
            if (_at < FramesAtLivePoint && ++_waited <= MaxFramesWaiting) return false;
            _at = _waited = 0;
            return true;
        }
    }
}
