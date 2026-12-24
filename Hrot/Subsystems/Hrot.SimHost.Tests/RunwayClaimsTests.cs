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

        /// <summary>
        /// ⭐⭐⭐ <c>CE-14024</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §28) — A CLAIM ON A CARRIER'S DECK SURVIVES HER SAILING.
        /// 🔒 A runway's identity across this system is its two world endpoints within 5 m — a key sized for something that never moves. A claim is
        /// now kept FRAME-LOCAL and posed when read, so it is exact however long ago it was named and however far she has steamed.
        /// <para>⭐ This is precisely the case CE-14015's re-anchor PROVABLY CANNOT do (§27.2: a tolerant match has nothing to match 60 m on) —
        /// which is why the row was only partly fixed and this one exists.</para>
        /// 🔴 Red-proof: <c>WorldEnds</c>'s posing removed ⇒ the claim reads as another runway's and its holder is lost ⇒ red.
        /// </summary>
        [Fact]
        public void CE14024_AClaimOnACarriersDeck_SurvivesHerSailing()
        {
            string terrainFolder = System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            using var world = new EntityRepository();
            world.RegisterComponent<CoverClaim>();
            world.RegisterComponent<SimTransform>();
            world.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
            world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            world.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
            world.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld {
                BoundsMin = new(-500, -500), BoundsMax = new(6000, 6000),
                Prisms = System.Array.Empty<Fdp.Toolkit.Terrain.TerrainPrism>(),
                Runways = System.Array.Empty<Fdp.Toolkit.Terrain.TerrainRunway>(), SourceFolder = terrainFolder });

            var ship = world.CreateEntity();
            world.AddComponent(ship, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
            world.AddComponent(ship, new SimTransform { Position = new Vector3(5000f, 5000f, 0f), Rotation = Quaternion.Identity });

            // a plane names her deck while she lies at 5000, and claims it
            var plane = world.CreateEntity();
            var a0 = new Vector3(4840f, 5000f, 19.54f); var b0 = new Vector3(5150f, 5000f, 19.54f);
            Assert.True(Fdp.Toolkit.Motion.Airfields.Resolve(world, a0, b0, out var deck));
            Assert.False(deck!.Frame.IsNull, "her deck must know she is its frame");
            Fdp.Toolkit.Motion.Airfields.PoseOf(world, deck.Frame, out var pose0);
            world.AddComponent(plane, new CoverClaim {
                Use = ClaimUse.Landing, RunwaySince = (SimInstant)1.0, Since = (SimInstant)1.0, Until = (SimInstant)1000.0,
                RunwayFrame = deck.Frame,
                RunwayA = pose0.ToLocal(a0), RunwayB = pose0.ToLocal(b0), Peek = pose0.ToLocal(a0), Hide = pose0.ToLocal(a0) });

            // ⭐ she steams 60 m - twelve times the 5 m key, the case the re-anchor cannot recover
            world.GetComponentRW<SimTransform>(ship).Position = new Vector3(5060f, 5000f, 0f);
            var a1 = new Vector3(4900f, 5000f, 19.54f); var b1 = new Vector3(5210f, 5000f, 19.54f);   // her ends TODAY

            Assert.True(RunwayClaims.Holds(world, plane, a1, b1, 10.0), "her claim must still be ON her deck after she has sailed");
            Assert.True(RunwayClaims.Holder(world, a1, b1, 10.0, out var holder, out var end));
            Assert.Equal(plane, holder);
            Assert.Equal(4900f, end.X, 0);   // the named end rode her too

            // ⛔ and it is not mistaken for where she USED to be
            Assert.False(RunwayClaims.Holds(world, plane, a0, b0, 10.0), "her old position is not a runway she holds");
        }


        /// <summary>
        /// ⭐⭐⭐ <c>CE-14025</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §32) — A CARRIER-BASED AIRCRAFT'S HOME TRACKS HER.
        /// ⛔ <c>HomeRunway</c> is SAVED, so it may not name a frame (<c>Aboard</c>'s rule: a saved link reallocates) — it holds WORLD points, and
        /// re-anchoring a local COPY left the stored pair at the authored position for ever. ⇒ the moment she passed the 5 m key the match failed and
        /// her aircraft would have gone home to where she WAS. ⭐ Now the funnel writes the re-anchored pair back, every tick.
        /// 🔴 Red-proof: the write-back removed ⇒ the home does not follow her and the funnel loses her ⇒ red.
        /// </summary>
        [Fact]
        public void CE14025_ACarrierBasedAircraft_HasAHomeThatTracksHer()
        {
            string terrainFolder = System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            using var world = new EntityRepository();
            world.RegisterComponent<CoverClaim>();
            world.RegisterComponent<Fdp.Toolkit.Motion.HomeRunway>();
            world.RegisterComponent<SimTransform>();
            world.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
            world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            world.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
            world.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld {
                BoundsMin = new(-500, -500), BoundsMax = new(6000, 6000),
                Prisms = System.Array.Empty<Fdp.Toolkit.Terrain.TerrainPrism>(),
                Runways = System.Array.Empty<Fdp.Toolkit.Terrain.TerrainRunway>(), SourceFolder = terrainFolder });

            var ship = world.CreateEntity();
            world.AddComponent(ship, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
            world.AddComponent(ship, new SimTransform { Position = new Vector3(5000f, 5000f, 0f), Rotation = Quaternion.Identity });

            var plane = world.CreateEntity();
            RunwayClaimKey.Of(new Vector3(4840f, 5000f, 19.54f), new Vector3(5150f, 5000f, 19.54f), out var ha, out var hb);
            world.AddComponent(plane, new Fdp.Toolkit.Motion.HomeRunway { RunwayA = ha, RunwayB = hb });   // authored while she lay at 5000

            // ⭐ she steams 300 m the way she really does: a tick at a time, each step well inside the 5 m key
            for (int i = 0; i < 150; i++)
            {
                world.GetComponentRW<SimTransform>(ship).Position += new Vector3(2f, 0f, 0f);
                Assert.True(AirfieldUse.RunwayOf(world, plane, new Vector3(5000f, 5000f, 30f), out _, out _), $"her aircraft lost its home at step {i}");
            }
            var home = world.GetComponentRO<Fdp.Toolkit.Motion.HomeRunway>(plane);
            Assert.Equal(5140f, home.RunwayA.X, 0);   // 5300 - 160: it followed her the whole way
            Assert.Equal(5450f, home.RunwayB.X, 0);   // 5300 + 150
        }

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

        // ── CE-13141 (§14b) — the claim's writer: AirfieldUseSystem ──────────────────────────────────────────────────────────────────

        private static EntityRepository Field(out Entity[] planes, int count, float windFrom = 0f, float windMps = 0f)
        {
            var w = new EntityRepository();
            w.RegisterComponent<CoverClaim>(); w.RegisterComponent<SimTransform>(); w.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            w.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>(); w.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
            w.RegisterComponent<Fdp.Toolkit.Motion.HomeRunway>();
            w.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0 });
            if (windMps > 0f)
            {
                w.RegisterComponent<Fdp.Toolkit.Weather.WeatherConditions>(); w.RegisterComponent<Fdp.Toolkit.Weather.ScenarioClock>();
                var env = w.CreateEntity(); var c = Fdp.Toolkit.Weather.WeatherConditions.Standard;
                unsafe { c.WindCount = 1; c.WindAltitudeM[0] = -1000f; c.WindFromDeg[0] = windFrom; c.WindSpeedMps[0] = windMps; }
                w.AddComponent(env, new Fdp.Toolkit.Weather.ScenarioClock { StartUtcTicks = Fdp.Toolkit.Weather.ScenarioClock.DefaultStartUtc.Ticks }); w.AddComponent(env, c);
            }
            planes = new Entity[count];
            for (int i = 0; i < count; i++)
            {
                var p = planes[i] = w.CreateEntity();
                w.AddComponent(p, new SimTransform { Position = new Vector3(400f + 100f * i, -60f, 0f), Rotation = Quaternion.Identity });
                w.AddComponent(p, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing });
                w.AddComponent(p, new Fdp.Toolkit.Navigation.NavigationIntent());
                w.AddComponent(p, new Fdp.Toolkit.Navigation.NavigationStatus { Phase = Fdp.Toolkit.Navigation.NavigationPhase.Landed });
                w.AddComponent(p, new Fdp.Toolkit.Motion.HomeRunway { RunwayA = West, RunwayB = East });
            }
            return w;
        }

        private static void Order(EntityRepository w, Entity p)
            => w.SetComponent(p, new Fdp.Toolkit.Navigation.NavigationIntent { IntentId = 1, Mode = Fdp.Toolkit.Navigation.NavigationMode.DirectPoint, FinalDestination = new Vector3(8000, 0, 600) });

        private static Fdp.Toolkit.Navigation.NavigationIntent Intent(EntityRepository w, Entity p) => w.GetComponentRO<Fdp.Toolkit.Navigation.NavigationIntent>(p);

        /// <summary>Ticks the system each second up to <paramref name="t"/> (a claim lives 3 s past its last refresh; a real brain ticks far oftener).</summary>
        private static void Tick(EntityRepository w, AirfieldUseSystem s, double t)
        {
            double from = w.HasSingleton<GlobalTime>() ? w.GetSingleton<GlobalTime>().TotalTime : 0;
            for (double k = System.Math.Min(from + 1, t); ; k = System.Math.Min(k + 1, t))
            {
                w.SetSingletonUnmanaged(new GlobalTime { TotalTime = k });
                s.Execute(w, 1f);
                if (k >= t) break;
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13141</c> (§14b, AF-8, R-2) — two planes ordered off on ONE tick: both name the same end, exactly one is released (the lower index — the claims'
        /// total order); the other is released once the first's climb-out ends and its claim lapses. 🔴 Red-proof: ignore the holder (<c>Holds ⇒ true</c>) ⇒ both released.
        /// (Two passes matter once a LANDING claims on the same tick: <c>CE13141_OnOneTick_ALandingBeatsATakeOff_WhicheverTheLoopMeetsFirst</c>.)
        /// </summary>
        [Fact]
        public void CE13141_TwoPlanesOrderedOnOneTick_OneIsReleased_TheOtherWhenTheFirstHasClimbedOut()
        {
            using var w = Field(out var p, 2);
            var s = new AirfieldUseSystem();
            Order(w, p[1]); Order(w, p[0]);
            Tick(w, s, 1.0);
            Assert.Equal((Vector3)Intent(w, p[0]).RunwayEnd, (Vector3)Intent(w, p[1]).RunwayEnd);
            Assert.Equal(West, (Vector3)Intent(w, p[0]).RunwayEnd);   // calm: the nearer threshold
            Assert.True(Intent(w, p[0]).ReleaseHold);
            Assert.False(Intent(w, p[1]).ReleaseHold);
            // the first rolls and climbs out; the second still waits
            w.GetComponentRW<Fdp.Toolkit.Navigation.NavigationStatus>(p[0]).Phase = Fdp.Toolkit.Navigation.NavigationPhase.TakingOff;
            Tick(w, s, 20.0);
            Assert.True(Intent(w, p[0]).ReleaseHold);
            Assert.False(Intent(w, p[1]).ReleaseHold);
            // climb-out over: its claim lapses, its end is un-named, the second gets the runway
            w.GetComponentRW<Fdp.Toolkit.Navigation.NavigationStatus>(p[0]).Phase = Fdp.Toolkit.Navigation.NavigationPhase.Following;
            Tick(w, s, 40.0);
            Assert.Equal(default, (Vector3)Intent(w, p[0]).RunwayEnd);
            Assert.False(Intent(w, p[0]).ReleaseHold);
            Assert.True(Intent(w, p[1]).ReleaseHold);
        }

        /// <summary>
        /// ⭐ <c>CE-13141</c> (§12a C6, R-2) — no holder: the end into the wind (the motion node's own rule, <c>Airfields.IntoWind</c>); a holder there: its end, whatever
        /// the wind says. 🔴 Red-proof: ignore the holder's end ⇒ the second plane names East.
        /// </summary>
        [Fact]
        public void CE13141_TheEndIsIntoTheWind_UnlessSomeoneHoldsTheRunway()
        {
            using var w = Field(out var p, 2, windFrom: 90f, windMps: 8f);   // from the east: roll toward it, from West
            var s = new AirfieldUseSystem();
            Order(w, p[0]);
            Tick(w, s, 1.0);
            Assert.Equal(West, (Vector3)Intent(w, p[0]).RunwayEnd);
            using var w2 = Field(out var q, 2, windFrom: 270f, windMps: 8f);   // from the west: from East
            Order(w2, q[1]);
            Tick(w2, s = new AirfieldUseSystem(), 1.0);
            Assert.Equal(East, (Vector3)Intent(w2, q[1]).RunwayEnd);
            // a holder on East; the wind turns: a newcomer still follows the holder's end
            unsafe { foreach (var env in w2.Query().With<Fdp.Toolkit.Weather.WeatherConditions>().Build()) w2.GetComponentRW<Fdp.Toolkit.Weather.WeatherConditions>(env).WindFromDeg[0] = 90f; }
            Order(w2, q[0]);
            Tick(w2, s, 2.0);
            Assert.Equal(East, (Vector3)Intent(w2, q[0]).RunwayEnd);
            Assert.False(Intent(w2, q[0]).ReleaseHold);
        }

        private static void LandOrder(EntityRepository w, Entity p, Vector3 at)
        {
            w.GetComponentRW<SimTransform>(p).Position = at;
            w.SetComponent(p, new Fdp.Toolkit.Navigation.NavigationIntent { IntentId = 7, Mode = Fdp.Toolkit.Navigation.NavigationMode.Land, FinalDestination = new Vector3(400, -60, 0) });
            w.SetComponent(p, new Fdp.Toolkit.Navigation.NavigationStatus { Phase = Fdp.Toolkit.Navigation.NavigationPhase.Landing });
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13141</c> (AF-8) — a LANDING names its end at once and holds the runway only from <see cref="AirfieldUse.GateClaimMetres"/> out; it holds it until it
        /// has taxied off the strip; meanwhile a departer waits. 🔴 Red-proof: claim a landing from the order (no gate distance) ⇒ the departer is held at once.
        /// </summary>
        [Fact]
        public void CE13141_ALanding_HoldsTheRunwayFromTheGate_UntilItHasVacatedTheStrip()
        {
            using var w = Field(out var p, 2);
            var s = new AirfieldUseSystem();
            LandOrder(w, p[1], new Vector3(-12000, 0, 600));   // 12 km west: the end nearer to it is West
            Order(w, p[0]);
            Tick(w, s, 1.0);
            Assert.Equal(West, (Vector3)Intent(w, p[1]).RunwayEnd);
            Assert.False(Intent(w, p[1]).ReleaseHold);
            Assert.True(Intent(w, p[0]).ReleaseHold);   // the lander is far: the departer goes
            // the departer has climbed out; the lander is 5 km out: it claims and is cleared
            w.GetComponentRW<Fdp.Toolkit.Navigation.NavigationStatus>(p[0]).Phase = Fdp.Toolkit.Navigation.NavigationPhase.Following;
            w.GetComponentRW<SimTransform>(p[1]).Position = new Vector3(-5000, 0, 300);
            Tick(w, s, 2.0);
            Assert.True(Intent(w, p[1]).ReleaseHold);
            Assert.Equal(West, (Vector3)Intent(w, p[1]).RunwayEnd);   // ⛔ never moved once named
            // a second departer, ordered now, waits while the lander rolls out and taxies on the strip
            Order(w, p[0]); w.SetComponent(p[0], new Fdp.Toolkit.Navigation.NavigationStatus { Phase = Fdp.Toolkit.Navigation.NavigationPhase.Landed });
            w.GetComponentRW<SimTransform>(p[1]).Position = new Vector3(800, 5, 0);
            w.GetComponentRW<Fdp.Toolkit.Navigation.NavigationStatus>(p[1]).Phase = Fdp.Toolkit.Navigation.NavigationPhase.Taxiing;
            Tick(w, s, 5.0);
            Assert.False(Intent(w, p[0]).ReleaseHold);
            // off the strip: vacated, the departer goes, the lander's end is un-named
            w.GetComponentRW<SimTransform>(p[1]).Position = new Vector3(800, -45, 0);
            Tick(w, s, 6.0);
            Assert.True(Intent(w, p[0]).ReleaseHold);
            Assert.Equal(default, (Vector3)Intent(w, p[1]).RunwayEnd);
        }

        /// <summary>
        /// ⭐ <c>CE-13141</c> (AF-8) — claimed on ONE tick, the landing beats the take-off even when the departer is the lower index (met first by the loop): the release
        /// is decided only once every claim of the tick is written. 🔴 Red-proof: release in the claim pass (one pass) ⇒ the departer, met first, is released.
        /// </summary>
        [Fact]
        public void CE13141_OnOneTick_ALandingBeatsATakeOff_WhicheverTheLoopMeetsFirst()
        {
            using var w = Field(out var p, 2);
            var s = new AirfieldUseSystem();
            Order(w, p[0]);
            LandOrder(w, p[1], new Vector3(-5000, 0, 300));
            Tick(w, s, 1.0);
            Assert.False(Intent(w, p[0]).ReleaseHold);
            Assert.True(Intent(w, p[1]).ReleaseHold);
            Assert.Equal(West, (Vector3)Intent(w, p[0]).RunwayEnd);   // R-2: the departer follows the lander's end
        }

        /// <summary>⭐ <c>CE-13141</c> — a parked plane with no order, or one whose order is done, claims nothing and names no end. 🔴 Red-proof: drop the "done" test ⇒ a claim.</summary>
        [Fact]
        public void CE13141_NoOrder_OrAFinishedOne_ClaimsNothing()
        {
            using var w = Field(out var p, 1);
            var s = new AirfieldUseSystem();
            Tick(w, s, 1.0);
            Assert.False(w.HasComponent<CoverClaim>(p[0]) && w.GetComponentRO<CoverClaim>(p[0]).Until > 1.0);
            Order(w, p[0]);
            w.SetComponent(p[0], new Fdp.Toolkit.Navigation.NavigationStatus { IntentId = 1, Result = Fdp.Toolkit.Navigation.NavigationResult.FailedUnreachable, Phase = Fdp.Toolkit.Navigation.NavigationPhase.Landed });
            Tick(w, s, 2.0);
            Assert.Equal(default, (Vector3)Intent(w, p[0]).RunwayEnd);
            Assert.False(w.HasComponent<CoverClaim>(p[0]) && w.GetComponentRO<CoverClaim>(p[0]).Until > 2.0);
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
