using System;
using Fdp.Toolkit.CityLife;
using Xunit;

namespace Fdp.Toolkit.CityLife.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13446</c> <c>cd-pacing-rail</c> (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.3, §8.5) — the pure pacing core. 🔴 Red-proofs (compiling): the hour left out of the draw
    /// ⇒ ② the curve's hours draw alike · the cooldown's comparison flipped ⇒ ③ · the cap's bound off by one ⇒ ④.
    /// </summary>
    public class CityPacingTests
    {
        [Fact]
        public void CdPacing1_TheSameSeedPicksAndHour_GiveTheSameDraw_InAnyOrder()
        {
            var forward = new uint[50];
            for (uint p = 0; p < 50; p++) forward[p] = CityPacing.Draw(7u, p, 8);
            for (int p = 49; p >= 0; p--) Assert.Equal(forward[p], CityPacing.Draw(7u, (uint)p, 8));   // backwards: the same
            Assert.NotEqual(CityPacing.Draw(7u, 3u, 8), CityPacing.Draw(8u, 3u, 8));   // another seed
            Assert.NotEqual(CityPacing.Draw(7u, 3u, 8), CityPacing.Draw(7u, 3u, 9));   // another hour
            Assert.NotEqual(CityPacing.Draw(7u, 3u, 8), CityPacing.Draw(7u, 4u, 8));   // the next pick
            float u = CityPacing.Unit(7u, 3u, 8);
            Assert.InRange(u, 0f, 0.99999994f);
            ReadOnlySpan<float> w = stackalloc float[] { 0f, 1f, 3f };
            int picked = CityPacing.Pick(7u, 3u, 8, w);
            Assert.Equal(picked, CityPacing.Pick(7u, 3u, 8, w));
            Assert.NotEqual(0, picked);   // a zero weight is never picked
        }

        [Fact]
        public void CdPacing2_TheHourlyCurveScalesTheRate_AsAuthored()
        {
            var curve = HourlyCurve.Flat();
            curve[6] = 0.5f; curve[8] = 3f; curve[3] = 0f;
            Assert.Equal(60f, CityPacing.RateAt(60f, curve, 7));
            Assert.Equal(180f, CityPacing.RateAt(60f, curve, 8));
            Assert.Equal(30f, CityPacing.RateAt(60f, curve, 6));
            Assert.Equal(0f, CityPacing.RateAt(60f, curve, 3));
            // over many picks the rush hour gives three times the 07:00 count
            int Count(int hour)
            {
                int n = 0; double t = 0;
                for (uint p = 0; t < 3600.0; p++) { t = CityPacing.NextDue(t, 60f, curve, hour, 11u, p); if (t < 3600.0) n++; }
                return n;
            }
            int at7 = Count(7), at8 = Count(8);
            Assert.InRange(at8 / (double)at7, 2.4, 3.6);
            Assert.InRange(at7, 48, 72);
            Assert.Equal(0, Count(3));
            Assert.Equal(1f, HourlyCurve.Flat().At(-1));   // wrapped
        }

        [Fact]
        public void CdPacing3And4_ACooldownHoldsAKindOut_AndACapRefusesPastItsCount()
        {
            Assert.True(CityPacing.Cooled(100.0, -1.0, 60.0));    // never picked
            Assert.False(CityPacing.Cooled(100.0, 50.0, 60.0));   // 50 s of 60
            Assert.True(CityPacing.Cooled(110.0, 50.0, 60.0));
            Assert.True(CityPacing.UnderCap(2, 3));
            Assert.False(CityPacing.UnderCap(3, 3));
            Assert.False(CityPacing.UnderCap(0, 0));
        }

        [Fact]
        public void CdPacing5_ASteadyDraw_AllocatesNothing()
        {
            var curve = HourlyCurve.Flat();
            ReadOnlySpan<float> w = stackalloc float[] { 1f, 2f, 3f, 4f };
            double t = 0; int sum = 0;
            for (uint p = 0; p < 100; p++) { t = CityPacing.NextDue(t, 30f, curve, 8, 5u, p); sum += CityPacing.Pick(5u, p, 8, w); }   // warm
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (uint p = 0; p < 10_000; p++)
            {
                t = CityPacing.NextDue(t, 30f, curve, CityPacing.HourOf(638450000000000000L, 60, t), 5u, p);
                sum += CityPacing.Pick(5u, p, 8, w);
                if (CityPacing.Cooled(t, t - 10.0, 5.0) && CityPacing.UnderCap(sum & 3, 8)) sum++;
            }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.True(sum > 0);
        }

        [Fact]
        public void TheHourOfTheDay_ComesFromTheScenarioClock()
        {
            long midnight = new DateTime(2027, 1, 2, 0, 0, 0, DateTimeKind.Utc).Ticks;
            Assert.Equal(0, CityPacing.HourOf(midnight, 0, 0.0));
            Assert.Equal(7, CityPacing.HourOf(midnight, 0, 7 * 3600.0 + 40 * 60.0));
            Assert.Equal(8, CityPacing.HourOf(midnight, 60, 7 * 3600.0 + 40 * 60.0));   // shown at UTC+1
            Assert.Equal(23, CityPacing.HourOf(midnight, -60, 0.0));
        }

        /// <summary>
        /// ⭐ <c>CE-13446</c> (📄 DESIGN_City_Pattern_Of_Life.md §8.3 pl-rush-hour ⑥) — THE PLANNER DECIDES ON THE BRAIN ONLY: its trip table and pacing (the types below) are named nowhere
        /// but its own behaviour (the marker's brain) — no muscle system, component or wire type holds planner state. 🔴 Red-proof: a mention in any other source file ⇒ red.
        /// </summary>
        [Fact]
        public void CE13446_ThePlannersState_LivesOnTheBrainOnly()
        {
            string root = Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!;
            var offenders = new System.Collections.Generic.List<string>();
            foreach (var dir in new[] { "FDP", "Hrot" })
                foreach (var f in System.IO.Directory.EnumerateFiles(System.IO.Path.Combine(root, dir), "*.cs", System.IO.SearchOption.AllDirectories))
                {
                    if (f.Contains("/obj/") || f.Contains("/bin/") || f.Contains(".Tests/") || f.Contains("Tests.cs")) continue;
                    if (System.IO.Path.GetFileName(f) == "HouseholdPlannerBehavior.cs") continue;
                    if (System.Text.RegularExpressions.Regex.IsMatch(System.IO.File.ReadAllText(f), @"\b(HouseholdTripRows?|PlannerPacing|PlannerTable|HouseholdTripPhase)\b")) offenders.Add(f.Substring(root.Length));
                }
            Assert.True(offenders.Count == 0, "the household planner's state is named outside its brain behaviour: " + string.Join(", ", offenders));
        }
    }
}
