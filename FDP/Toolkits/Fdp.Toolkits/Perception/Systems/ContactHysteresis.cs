using System;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Events;

namespace Fdp.Toolkit.Perception.Systems
{
    /// <summary>
    /// ⭐⭐ <b>The ONE acquired / lost rule</b> (docs/DESIGN_Sensors_And_Doctrine.md §5.4). A contact seen THIS tick becomes
    /// <see cref="SensorContactState.Acquired"/>; an acquired contact unseen for more than
    /// <see cref="TrackLostSeconds"/> (sim time) becomes <see cref="SensorContactState.Lost"/>.
    /// <para>⭐ Called by <c>SensorMemoryStage</c> for every perception sensor the EQS solver runs — vision included since
    /// <c>CE-3038</c>. Its second caller, the toolkit's own <c>SensorTrackDebounceSystem</c>, is retired (<c>CE-3052</c>).</para>
    /// </summary>
    public static class ContactHysteresis
    {
        /// <summary>⭐ <c>CE-2620</c> (user `2026-12-28`: <i>"of course we can never count steps when we actually need time"</i>) — sim seconds of
        /// silence after which an acquired contact is lost, and after which a new sighting starts a new run (AQ-5). The old 20 steps at 60 Hz:
        /// three periods of the 10 Hz solver, so a one-solve flicker at a window edge neither loses him nor restarts the dwell.
        /// ⛔ Was <c>TrackLostThresholdTicks = 20</c> steps: since the clock became the live step (CE-3292) a 10 Hz solve spans ~21 steps at
        /// ~200 steps/s ⇒ every sighting restarted the run, no dwell ever completed, and one missed solve lost a contact.</summary>
        public const float TrackLostSeconds = 20f / 60f;

        /// <summary>The step rate the TICK-ONLY overloads assume to turn a step into sim seconds (tests and tools that carry no time).
        /// ⛔ Production always passes the sim time.</summary>
        public const float NominalStepsPerSecond = 60f;

        /// <summary>A step as sim seconds at <see cref="NominalStepsPerSecond"/> (the tick-only overloads).</summary>
        public static float NominalTimeOf(uint tick) => tick / NominalStepsPerSecond;

        /// <summary>⭐ <c>CE-2620</c> — unseen since <paramref name="lastSeenAt"/> for longer than <see cref="TrackLostSeconds"/> at
        /// <paramref name="now"/>. Compared to the millisecond, as the dwell is (the times are floats).</summary>
        public static bool SilentTooLong(double now, float lastSeenAt) => now - lastSeenAt > TrackLostSeconds + 1e-3;

        /// <summary>
        /// Applies the rule to every slot of <paramref name="list"/> at <paramref name="tick"/> and writes each transition
        /// (target id, new status) into <paramref name="transitions"/>. Returns the number written; <paramref name="changed"/>
        /// is true when any slot changed.
        /// </summary>
        public static int Apply(ref SensorContactList list, uint tick,
                                Span<(long TargetId, SensorTrackStatus State)> transitions, out bool changed)
            => Apply(ref list, tick, transitions, out changed, NominalTimeOf(tick));

        /// <summary>
        /// ⭐ <c>CE-3260</c> (BR-7, DESIGN_Sensors_And_Doctrine §5.7 AQ-1) — the rule with the DWELL: a Pending / Lost contact seen now is
        /// acquired only once it has been seen without a break for its <see cref="SensorContactList.AcquireAfter"/> (from
        /// <see cref="SensorContactList.VisibleSince"/> to <paramref name="now"/>, sim seconds). 0 ⇒ the tick he is seen, as before.
        /// </summary>
        public static unsafe int Apply(ref SensorContactList list, uint tick,
                                       Span<(long TargetId, SensorTrackStatus State)> transitions, out bool changed, double now)
        {
            changed = false;
            int n = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var state = (SensorContactState)list.State[i];
                uint age = tick - list.LastSeenTick[i];

                if (state is SensorContactState.Pending or SensorContactState.Lost)
                {
                    if (age != 0) continue;
                    // ⭐ CE-3260 — not seen long enough yet. ⚠ VisibleSince is a FLOAT and now a double: 0.1 − 0.1f is a hair below 0, so a zero
                    //   dwell must pass outright and the rest compare to the millisecond (found by the rail: no contact was acquired at all)
                    if (list.AcquireAfter[i] > 0f && now - list.VisibleSince[i] < list.AcquireAfter[i] - 1e-3) continue;
                    list.State[i] = (byte)SensorContactState.Acquired;
                    changed = true;
                    if (n < transitions.Length) transitions[n++] = (list.EntityIds[i], SensorTrackStatus.Acquired);
                }
                else if (state == SensorContactState.Acquired && SilentTooLong(now, list.LastSeenAt[i]))   // ⭐ CE-2620 — time, not steps
                {
                    list.State[i] = (byte)SensorContactState.Lost;
                    changed = true;
                    if (n < transitions.Length) transitions[n++] = (list.EntityIds[i], SensorTrackStatus.Lost);
                }
            }
            return n;
        }
    }
}
