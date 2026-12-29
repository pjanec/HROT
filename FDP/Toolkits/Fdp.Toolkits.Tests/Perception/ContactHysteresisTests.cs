using System;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Events;
using Fdp.Toolkit.Perception.Systems;
using Xunit;

namespace Fdp.Toolkit.Perception.Tests
{
    /// <summary>
    /// ⭐ The ONE acquired / lost rule (<see cref="ContactHysteresis"/>), on a sensor's own contact list — what the
    /// memory stage runs for every perception sensor. <c>CE-3052</c>: re-homed from the retired
    /// <c>SensorTrackDebounceSystem</c>, which was this rule's second caller.
    /// </summary>
    public class ContactHysteresisTests
    {
        private static (long Id, SensorTrackStatus State)[] Apply(ref SensorContactList list, uint tick)
        {
            Span<(long, SensorTrackStatus)> buf = stackalloc (long, SensorTrackStatus)[PerceptionConstants.MaxTrackedTargets];
            int n = ContactHysteresis.Apply(ref list, tick, buf, out _);
            return buf.Slice(0, n).ToArray();
        }

        /// <summary>Several contacts sighted in the same first tick are ALL acquired, once (the CE-3032 case).</summary>
        [Fact]
        public void SeveralSightingsInOneTick_AreAllAcquired_Once()
        {
            var list = new SensorContactList();
            foreach (long id in new long[] { 10, 20, 30 }) SensorContactList.UpdateSighting(ref list, id, 5);

            var first = Apply(ref list, 5);
            Assert.Equal(new long[] { 10, 20, 30 }, Array.ConvertAll(first, t => t.Id));
            Assert.All(first, t => Assert.Equal(SensorTrackStatus.Acquired, t.State));

            Assert.Empty(Apply(ref list, 6));   // held, not re-announced
        }

        /// <summary>An acquired contact unseen for MORE than the threshold is lost exactly once; seen again, re-acquired.</summary>
        [Fact]
        public void SilenceBeyondTheThreshold_LosesOnce_AndASightingReacquires()
        {
            var list = new SensorContactList();
            SensorContactList.UpdateSighting(ref list, 42, 100);
            Assert.Single(Apply(ref list, 100));

            uint edge = 100 + (uint)MathF.Round(ContactHysteresis.TrackLostSeconds * ContactHysteresis.NominalStepsPerSecond);   // the tick-only overloads: 60 steps/s
            Assert.Empty(Apply(ref list, edge));                        // exactly at the threshold: still held
            var lost = Assert.Single(Apply(ref list, edge + 1));
            Assert.Equal((42L, SensorTrackStatus.Lost), lost);
            Assert.Empty(Apply(ref list, edge + 2));                    // lost once, not every tick

            SensorContactList.UpdateSighting(ref list, 42, edge + 3);
            Assert.Equal((42L, SensorTrackStatus.Acquired), Assert.Single(Apply(ref list, edge + 3)));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2620</c> (user: <i>"of course we can never count steps when we actually need time"</i>) — the run's break and the loss are SIM TIME.
        /// 📐 <c>ua-hill-attack</c>, headless: ~200 steps/s, the 10 Hz solve ~21 steps apart; a 20-STEP break restarted the run at every sighting, so
        /// a 0.5 s dwell never completed (the M1 saw both T-72s 12 s and acquired none). Here: sightings 21 steps and 0.1 s apart ⇒ acquired at
        /// 0.5 s; then silent 0.3 s (60 steps) ⇒ still held; silent 0.4 s ⇒ lost. 🔴 Red-proof: the break counted in steps (&gt; 20) ⇒ never acquired.
        /// </summary>
        [Fact]
        public void CE2620_TheBreakAndTheLoss_AreSimTime_NeverAStepCount()
        {
            Span<(long, SensorTrackStatus)> buf = stackalloc (long, SensorTrackStatus)[PerceptionConstants.MaxTrackedTargets];
            var list = new SensorContactList();
            uint tick = 1000; double t = 10.0;
            int acquiredAt = -1;
            for (int k = 0; k <= 8; k++, tick += 21, t += 0.1)   // one 10 Hz solve, 21 steps apart
            {
                SensorContactList.UpdateSighting(ref list, 7, tick, (float)t, 0.5f);
                int n = ContactHysteresis.Apply(ref list, tick, buf, out _, t);
                if (n == 1 && acquiredAt < 0) { Assert.Equal((7L, SensorTrackStatus.Acquired), buf[0]); acquiredAt = k; }
            }
            Assert.Equal(5, acquiredAt);   // seen since 10.0 s ⇒ acquired at 10.5 s, the dwell — not restarted by 21-step gaps

            // the last sighting: tick - 21, t - 0.1. Silent 0.3 s over 60 steps (more than 20 steps, less than the lost time): still held
            uint last = tick - 21; double lastT = t - 0.1;
            Assert.Equal(0, ContactHysteresis.Apply(ref list, last + 60, buf, out _, lastT + 0.3));
            // silent 0.4 s over 3 steps (a slow host: few steps, much time): lost
            Assert.Equal(1, ContactHysteresis.Apply(ref list, last + 63, buf, out _, lastT + 0.4));
            Assert.Equal((7L, SensorTrackStatus.Lost), buf[0]);
        }

        /// <summary>
        /// ⭐ <c>CE-3260</c> (BR-7, §5.7 AQ-1) — the DWELL: a sighting that needs 2 s is not acquired before it has been seen for 2 s without a
        /// break; a sighting needing 0 is acquired at once (the rule above, unchanged).
        /// </summary>
        [Fact]
        public void CE3260_ASightingWithADwell_IsAcquiredOnlyAfterIt()
        {
            Span<(long, SensorTrackStatus)> buf = stackalloc (long, SensorTrackStatus)[PerceptionConstants.MaxTrackedTargets];
            var list = new SensorContactList();
            SensorContactList.UpdateSighting(ref list, 7, 10, 1.0f, 2f);
            SensorContactList.UpdateSighting(ref list, 8, 10, 1.0f, 0f);
            int n = ContactHysteresis.Apply(ref list, 10, buf, out _, 1.0);
            Assert.Equal((8L, SensorTrackStatus.Acquired), Assert.Single(buf.Slice(0, n).ToArray()));

            // ⭐ CE-2620 — seen on every 10 Hz solve (an unbroken run is sighting after sighting in sim TIME; ⛔ this rail once skipped from 1.0 s to
            //   2.9 s in ONE step, which only a step-counted break let pass)
            for (int k = 1; k <= 19; k++)   // 1.1 … 2.9 s: not yet
            {
                SensorContactList.UpdateSighting(ref list, 7, (uint)(10 + k), 1.0f + 0.1f * k, 2f);
                SensorContactList.UpdateSighting(ref list, 8, (uint)(10 + k), 1.0f + 0.1f * k, 0f);   // 8 stays in sight (unseen 1/3 s, he would be lost)
                Assert.Equal(0, ContactHysteresis.Apply(ref list, (uint)(10 + k), buf, out _, 1.0 + 0.1 * k));
            }
            SensorContactList.UpdateSighting(ref list, 7, 30, 3.0f, 2f);
            SensorContactList.UpdateSighting(ref list, 8, 30, 3.0f, 0f);
            n = ContactHysteresis.Apply(ref list, 30, buf, out _, 3.0);
            Assert.Equal((7L, SensorTrackStatus.Acquired), Assert.Single(buf.Slice(0, n).ToArray()));
        }

        /// <summary>
        /// ⭐ <c>CE-2526</c> — a FULL list makes room for a new sighting by freeing its stalest UNTRACKED slot (Lost, or Pending and out
        /// of sight); an Acquired slot is never evicted, and a list of 16 tracked contacts drops the newcomer.
        /// 🔴 There was no eviction: an FPV that flew over a crowd stayed blind to every later target (city-battle §12a).
        /// </summary>
        [Fact]
        public unsafe void CE2526_AFullList_FreesItsStalestUntrackedSlot_NeverAnAcquiredOne()
        {
            int max = PerceptionConstants.MaxTrackedTargets;
            var list = new SensorContactList();
            for (int i = 0; i < max; i++) SensorContactList.UpdateSighting(ref list, 100 + i, (uint)(10 + i));
            Apply(ref list, 9 + (uint)max);                          // only the last one was seen that tick ⇒ it alone is acquired
            Assert.Equal((byte)SensorContactState.Acquired, list.State[max - 1]);

            // all 16 still recent ⇒ the newcomer waits
            SensorContactList.UpdateSighting(ref list, 999, 10 + (uint)max);
            Assert.False(Holds(ref list, 999));

            // long after: the stalest untracked slot (id 100, seen at tick 10) gives way; the acquired one keeps its slot
            uint late = 200;
            Apply(ref list, late);                                   // the acquired one goes Lost first (unseen > threshold)
            list.State[max - 1] = (byte)SensorContactState.Acquired; // pin it acquired to prove an Acquired slot is never taken
            for (int k = 0; k < max; k++) SensorContactList.UpdateSighting(ref list, 500 + k, late);
            Assert.Equal(max, list.Count);
            Assert.True(Holds(ref list, 100 + max - 1), "an Acquired slot is never evicted");
            Assert.True(Holds(ref list, 500 + max - 2), "every untracked slot made room");
            Assert.False(Holds(ref list, 500 + max - 1), "no slot left once only the acquired one remains");
            Assert.False(Holds(ref list, 100));
        }

        private static unsafe bool Holds(ref SensorContactList list, long id)
        {
            for (int i = 0; i < list.Count; i++) if (list.EntityIds[i] == id) return true;
            return false;
        }
    }
}
