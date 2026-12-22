using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13140</c> (📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md AF-8 / AF-13 / AF-18, §12b R-2 / R-3) — the runway claim on
    /// <see cref="CoverClaim"/>: the older claim holds (a take-off from line-up is committed), a same-tick landing beats a take-off, then the lower index;
    /// the holder's end is the active end; a cover claim, an expired one or another runway's never counts; the holder is the same whatever order the
    /// claims were made in (the parallel rule: a total order over last tick's claims).
    /// </summary>
    public sealed class RunwayClaimsTests
    {
        private static readonly Vector3 West = new(0f, 0f, 0f), East = new(1500f, 0f, 0f), Other = new(0f, 3000f, 0f), OtherEnd = new(1500f, 3000f, 0f);

        private static CoverClaim Runway(ClaimUse use, double since, Vector3 end, Vector3 e1, Vector3 e2)
        {
            RunwayClaimKey.Of(e1, e2, out var a, out var b);
            return new CoverClaim { Use = use, RunwaySince = (SimInstant)since, Since = (SimInstant)since, Until = (SimInstant)1000.0, Hide = end, Peek = end, RunwayA = a, RunwayB = b };
        }

        private static EntityRepository World(out Entity[] e, params CoverClaim[] claims)
        {
            var w = new EntityRepository();
            w.RegisterComponent<CoverClaim>();
            e = new Entity[claims.Length];
            for (int i = 0; i < claims.Length; i++) { e[i] = w.CreateEntity(); w.AddComponent(e[i], claims[i]); }
            return w;
        }

        /// <summary>
        /// ⭐ <c>CE-13141</c> (Airfields §12a B2) — <c>HomeRunway</c> is SAVED: a scenario authors it and a reload keeps the plane's home runway (its two thresholds);
        /// a default one names none. 🔴 Red-proof: the component marked <c>NoScenario</c> ⇒ nothing in the reloaded world.
        /// </summary>
        [Fact]
        public void CE13141_TheScenarioKeepsThePlanesHomeRunway()
        {
            Fdp.Toolkit.Scenario.ScenarioSerializer serializer;
            System.Text.Json.Nodes.JsonObject dom;
            using (var repo = new EntityRepository())
            {
                repo.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>();
                repo.RegisterComponent<Fdp.Toolkit.Motion.HomeRunway>();
                var plane = repo.CreateEntity();
                repo.AddComponent(plane, new Fdp.Toolkit.Scenario.EntityGuid(new System.Guid(13141, 0, 0, new byte[8])));
                repo.AddComponent(plane, new Fdp.Toolkit.Motion.HomeRunway { RunwayA = West, RunwayB = East });
                serializer = new Fdp.Toolkit.Scenario.ScenarioSerializerBuilder("Test.Scenario").Build();
                dom = serializer.Serialize(repo, new Fdp.Toolkit.Scenario.ScenarioHeader("Test.Scenario"));
            }
            using var fresh = new EntityRepository();
            fresh.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>();
            fresh.RegisterComponent<Fdp.Toolkit.Motion.HomeRunway>();
            serializer.Deserialize(fresh, dom);
            Entity loaded = Entity.Null;
            foreach (var e in fresh.Query().With<Fdp.Toolkit.Motion.HomeRunway>().WithLifecycle(EntityLifecycle.All).Build()) loaded = e;
            Assert.False(loaded.IsNull);
            var home = fresh.GetComponentRO<Fdp.Toolkit.Motion.HomeRunway>(loaded);
            Assert.Equal((West, East), (home.RunwayA, home.RunwayB));
            Assert.True(home.IsSet);
            Assert.False(default(Fdp.Toolkit.Motion.HomeRunway).IsSet);
        }

        [Fact]
        public void CE13140_TheOlderClaimHolds_ATakeOffFromLineUpIsCommitted()
        {
            // a take-off claimed at 10 s (lined up), a landing at 12 s: the take-off keeps the runway (R-3); the lander's end follows it (R-2)
            using var w = World(out var e, Runway(ClaimUse.TakeOff, 10, West, West, East), Runway(ClaimUse.Landing, 12, East, East, West));
            Assert.True(RunwayClaims.Holder(w, East, West, 20, out var h, out var end));
            Assert.Equal(e[0], h);
            Assert.Equal(West, end);
            Assert.False(RunwayClaims.Holds(w, e[1], West, East, 20));
        }

        [Fact]
        public void CE13140_ClaimedOnOneTick_ALandingBeatsATakeOff_ThenTheLowerIndex()
        {
            using var w = World(out var e, Runway(ClaimUse.TakeOff, 10, West, West, East), Runway(ClaimUse.Landing, 10, West, West, East));
            Assert.True(RunwayClaims.Holds(w, e[1], West, East, 20));                     // same tick: the landing
            using var w2 = World(out var f, Runway(ClaimUse.Landing, 10, West, West, East), Runway(ClaimUse.Landing, 10, West, West, East));
            Assert.True(RunwayClaims.Holds(w2, f[0], West, East, 20));                    // two landings: the lower index
            var a = Runway(ClaimUse.TakeOff, 10, West, West, East); var b = Runway(ClaimUse.Landing, 10, West, West, East);
            Assert.NotEqual(RunwayClaims.Beats(in a, 1, in b, 2), RunwayClaims.Beats(in b, 2, in a, 1));   // a total order
        }

        [Fact]
        public void CE13140_ACoverClaim_AnExpiredOne_AndAnotherRunwayNeverCount()
        {
            var cover = Runway(ClaimUse.Cover, 1, West, West, East);
            var expired = Runway(ClaimUse.Landing, 2, West, West, East); expired.Until = (SimInstant)5.0;
            var other = Runway(ClaimUse.Landing, 3, Other, Other, OtherEnd);
            var mine = Runway(ClaimUse.TakeOff, 9, East, West, East);
            using var w = World(out var e, cover, expired, other, mine);
            Assert.True(RunwayClaims.Holder(w, West, East, 20, out var h, out var end));
            Assert.Equal(e[3], h);
            Assert.Equal(East, end);
            Assert.False(RunwayClaims.Holder(w, new Vector3(0f, 9000f, 0f), new Vector3(1500f, 9000f, 0f), 20, out _, out _));   // nobody on that one
        }

        [Fact]
        public void CE13140_TheHolder_DoesNotDependOnTheOrderTheClaimsWereMade()
        {
            var t = Runway(ClaimUse.TakeOff, 10, West, West, East);
            var l = Runway(ClaimUse.Landing, 10, East, West, East);
            var late = Runway(ClaimUse.Landing, 11, East, West, East);
            using var w1 = World(out var a, t, l, late);
            using var w2 = World(out var b, late, l, t);
            Assert.True(RunwayClaims.Holder(w1, West, East, 20, out var h1, out var end1));
            Assert.True(RunwayClaims.Holder(w2, West, East, 20, out var h2, out var end2));
            Assert.Equal(a[1], h1);                                                       // the same-tick landing
            Assert.Equal(b[1], h2);
            Assert.Equal(end1, end2);
        }
    }
}
