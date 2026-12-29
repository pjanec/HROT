using System;
using System.Runtime.CompilerServices;
using System.Threading;
using Fdp.Core;
using Fdp.Toolkit.Replay;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐⭐ R-3120 DCP-4 / DCP-5 / DCP-6 (docs/designs/devices/DESIGN_Device_Clock_And_Pause.md) — THE DEVICE CLOCK: the clock of a device's INPUT timers (the
    /// merge's field hold, the signal window, the encoders' heal). <c>Now = TotalTime + PausedSum</c>: while time runs it moves with SIM time, at the sim rate;
    /// on a paused frame (<see cref="GlobalTime.DeltaTime"/> = 0) it moves by the paused step — the WALL delta since the last frame live (capped), or
    /// <see cref="FixedPauseStep"/> per paused frame in a verify run (⚠ measured: <see cref="GlobalTime.UnscaledDeltaTime"/> is 0 in a pause too — no wall
    /// delta exists in the world). Monotone over pause / resume. ⛔ Not for anything that SIMULATES (a battery, a duty cycle): that stays on sim time (R-4300).
    /// <para>⭐ CE-3907 — A REVIEW / REPLAY DOES NOT MOVE IT: while the world shows a recording (<see cref="ReplayState.IsActive"/>), and after a review until the
    /// sim time stands at the live point again (<see cref="ReplayState.ExpectReturn"/>), the clock HOLDS and then resumes from the held value — no backwards jump,
    /// so nothing stamped on it is forgotten. A load / seek is neither and still reports going backwards.</para>
    /// <para>⭐ ONE per world (<see cref="Of"/>, the <c>CommanderSeats</c> way), advanced ONLY by the device tick's pre-pass, first; read from any thread
    /// (<see cref="Now"/> is published once per frame). 0 B per frame.</para>
    /// </summary>
    public sealed class DeviceClock
    {
        /// <summary>The largest live paused step (s): a frame that stalled (a breakpoint, a load) does not jump the input timers.</summary>
        public const double MaxPausedStep = 0.25;

        private static readonly ConditionalWeakTable<EntityRepository, DeviceClock> s_of = new();
        private static readonly double TicksToSeconds = 1.0 / System.Diagnostics.Stopwatch.Frequency;

        /// <summary>The clock of <paramref name="world"/>, made on first use.</summary>
        public static DeviceClock Of(EntityRepository world) => s_of.GetValue(world, _ => new DeviceClock());

        private double _now, _pausedSum, _lastWall = double.NaN, _rate = 1.0;

        /// <summary>The device clock (s), as of the last <see cref="Advance"/>; any thread.</summary>
        public double Now => Volatile.Read(ref _now);

        /// <summary>⭐ DCP-6 — how many SIM seconds pass per wall second now: the sim rate while time runs (never below 1), 1 in a pause. A window meant in
        /// wall seconds (a remote source's heal) is <c>seconds × Rate</c> on this clock.</summary>
        public double Rate => Volatile.Read(ref _rate);

        /// <summary>⭐ DCP-5 — this clock's own paused step (s per paused frame, a rail's); null ⇒ <see cref="RunPausedStep"/>, else the wall (live).</summary>
        public double? FixedPauseStep { get; set; }

        private static double s_runPausedStep;   // 0 = none

        /// <summary>
        /// ⭐ DCP-5 — a VERIFY RUN's paused step for EVERY device clock of the process (s per paused frame), so <c>atPausedFrame: N</c> is a reproducible time on
        /// every world at once — the station's input world AND the node's, whose merge reads its own clock. ⛔ Was set per world (the input world only): with
        /// input entering the presentation world A, the node's merge fell back to the wall in a pause (📌 coordinator, `e1dede9f5`, measured on
        /// <c>tr-device-replica-drop</c>). Null ⇒ none (live). Set by the verify run at its start, cleared at its finish.
        /// </summary>
        public static double? RunPausedStep
        {
            get { double v = Volatile.Read(ref s_runPausedStep); return v > 0 ? v : null; }
            set => Volatile.Write(ref s_runPausedStep, value is > 0 ? value.Value : 0);
        }

        /// <summary>The wall clock (s) — a rail sets its own.</summary>
        public Func<double> Wall { get; set; } = () => System.Diagnostics.Stopwatch.GetTimestamp() * TicksToSeconds;

        private object? _owner;
        private bool _ran;                 // it has advanced at least once: there is a value to hold
        private int _returnsSeen;          // the review returns this clock is done with
        private LivePointGate _returnGate;
        private bool _ownerIsTick;

        /// <summary>
        /// One frame, by the clock's ONE advancer. True when the clock went BACKWARDS (a load, a seek to an earlier time): the caller re-bases what it stamped.
        /// ⭐ The advancer is the world's DEVICE TICK (<paramref name="deviceTick"/>: it always takes the clock over); a world with no device tick — the editor of a
        /// cluster run, whose devices tick on another node — is advanced by the first STATION host that asks (the verifier, a scripted station), once per frame.
        /// Any other caller is a no-op, so a frame never advances it twice. 📌 Measured: without this the editor's clock stood at 0 in a <c>--mode all</c> run
        /// and the fake replica's encoder never healed.
        /// </summary>
        public bool Advance(EntityRepository world, object owner, bool deviceTick = false)
        {
            if (deviceTick && !_ownerIsTick) { _owner = owner; _ownerIsTick = true; }
            else if (_owner == null) _owner = owner;
            if (!ReferenceEquals(_owner, owner)) return false;
            return Step(world);
        }

        /// <summary>⭐ A rail's one frame (no ownership).</summary>
        public bool Advance(EntityRepository world) => Step(world);

        private bool Step(EntityRepository world)
        {
            var t = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>() : default;
            double wall = Wall();
            if (Holds(world, in t)) { _lastWall = wall; return false; }   // ⭐ CE-3907 — a recording is shown / a review is coming back
            if (t.DeltaTime > 0f) _rate = Math.Max(1.0, t.TimeScale);
            else
            {
                double step = FixedPauseStep ?? RunPausedStep ?? (double.IsNaN(_lastWall) ? 0.0 : Math.Clamp(wall - _lastWall, 0.0, MaxPausedStep));
                _pausedSum += step;
                _rate = 1.0;
            }
            _lastWall = wall;
            double now = t.TotalTime + _pausedSum;
            bool back = now < _now - 1e-9;
            _ran = true;
            Volatile.Write(ref _now, now);
            return back;
        }

        private bool Holds(EntityRepository world, in GlobalTime t)
        {
            if (ReplayState.IsActive(world)) return true;
            if (!ReplayState.LastReturn(world, out int number, out double live) || number == _returnsSeen) return false;
            if (_ran && !_returnGate.Arrived(t.TotalTime, live)) return true;
            _returnsSeen = number;
            return false;
        }
    }
}
