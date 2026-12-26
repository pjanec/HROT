using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Spatial.Tests.Eqs
{
    /// <summary>⭐ <c>CE-13134</c> (AF-17; DESIGN_Airfields_And_Runways §16b) — the runway and parking-spot queries: pairs in canonical order, nearest runway first, no spot near a building or a tree, a closed strip gone whole.</summary>
    public sealed class RunwayQueryTests
    {
        private static TerrainPrism Solid(float x, float y, float size, float top = 6f) => new()
        {
            Kind = TerrainPrismKind.Building, Footprint = new Vector2[] { new(x - size, y - size), new(x + size, y - size), new(x + size, y + size), new(x - size, y + size) },
            BaseZ = 0, TopZ = top, Triangles = new[] { 0, 1, 2, 0, 2, 3 }, Min = new(x - size, y - size), Max = new(x + size, y + size), Label = "s",
        };

        // runway "one" lies along y 0 from x 0 to 2000 (its pads south of it), "two" 3 km north
        private static readonly TerrainRunway One = new("one", new(0, 0, 0), new(2000, 0, 0), 45f), Two = new("two", new(0, 3000, 0), new(1600, 3000, 0), 45f);

        private static EntityRepository World(params TerrainPrism[] solids)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.SetSingletonManaged(new TerrainWorld { BoundsMin = new(-500, -500), BoundsMax = new(3000, 3500), Prisms = solids, Runways = new[] { One, Two } });
            return repo;
        }

        private static EqsResult[] Ask(EntityRepository repo, EqsQueryTemplate t, Vector3 from, float radius, Vector3? runway = null)
        {
            var self = repo.CreateEntity();
            repo.AddComponent(self, new SimTransform { Position = from, Rotation = Quaternion.Identity });
            var sensor = new EqsSensor { SearchRadius = radius, ContextSlot0 = self };
            if (runway is { } r) { sensor.ContextPoint1 = r; sensor.ContextPointMask = EqsSensor.Point1Bit; }
            var c = new EqsResult[t.MaxCandidates];
            int n = t.Generator.Generate(self, ref sensor, repo, c);
            foreach (var test in (t.FilterCheap ?? Array.Empty<IEqsTest>()).Concat(t.FilterExpensive ?? Array.Empty<IEqsTest>())) test.ExecuteBatch(self, ref sensor, repo, c.AsSpan(0, n));
            return c.Take(n).Where(x => x.EntityId != -1L).OrderByDescending(x => x.Score).Take(16).ToArray();
        }


        /// <summary>
        /// ⭐⭐⭐ <c>CE-14008</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §21, §3 SA-R5) — <c>FindRunways</c> ANSWERS A CARRIER'S DECK
        /// WHILE SHE SAILS, with no change of its own: the generator, the usable test and the pair reader all take a <c>TerrainRunway</c> and keep
        /// taking one. ⭐ Her strip comes from her layout (CE-14009), posed where she is now (§18.5/§20), and reaches the query through
        /// <c>EqsRunway.Table</c> = the terrain's runways ∪ this view's framed ones (§21).
        /// 🔴 Red-proof: <c>Table</c> put back to <c>world.Runways</c> ⇒ only the two land runways answer ⇒ red.
        /// </summary>
        [Fact]
        public void CE14008_FindRunways_AnswersACarriersDeck_WhileSheSails()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<DoorState>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.RegisterComponent<FramedBuilding>();
            // ⚠ SourceFolder is what makes FrameAssets resolve the SOURCE TREE's assets/buildings. Without it the shared root is
            //   ContentLayout.NasRoot — a STAGED copy a scenario run leaves behind, which shadows an edited template (CE-14022).
            string terrainFolder = System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            repo.SetSingletonManaged(new TerrainWorld { BoundsMin = new(-500, -500), BoundsMax = new(6000, 6000), Prisms = Array.Empty<TerrainPrism>(),
                                                       Runways = new[] { One, Two }, SourceFolder = terrainFolder });

            var ship = repo.CreateEntity();
            repo.AddComponent(ship, new FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
            repo.AddComponent(ship, new SimTransform { Position = new Vector3(5000f, 5000f, 0f), Rotation = Quaternion.Identity });

            // the asker stands by the ship, far from both land runways
            var table = EqsRunway.Table(repo);
            Assert.Equal(3, table!.Count);   // ⭐ §21 — the two land runways PLUS her deck, from one accessor

            var near = Ask(repo, FindRunways.Build(null!), new Vector3(5000f, 5000f, 20f), 2000f);
            Assert.True(EqsRunway.TryReadPair(near, 0, out var a, out var b), $"her deck must come back as a PAIR; answer had {near.Length} results");
            Assert.Equal(4840f, a.X, 0);                      // 5000 - 160
            Assert.Equal(5150f, b.X, 0);                      // 5000 + 150
            Assert.Equal(19.54f, a.Z, 1);                     // her flight deck
            Assert.Equal(310f, Vector3.Distance(a, b), 0);    // the pair's distance IS her length

            // ── she sails 600 m north; the answer follows her ────────────────────────────────────────
            repo.Tick();
            var st = repo.GetComponent<SimTransform>(ship);
            st.Position = new Vector3(5000f, 5600f, 0f);
            repo.SetComponent(ship, st);
            var later = Ask(repo, FindRunways.Build(null!), new Vector3(5000f, 5600f, 20f), 2000f);
            Assert.True(EqsRunway.TryReadPair(later, 0, out var a2, out _));
            Assert.Equal(5600f, a2.Y, 0);
            Assert.NotEqual(a.Y, a2.Y);

            // ⛔ and the land runways are still there for an asker on land
            var ashore = Ask(repo, FindRunways.Build(null!), new Vector3(100f, 0f, 0f), 2000f);
            Assert.True(EqsRunway.TryReadPair(ashore, 0, out var la, out _));
            Assert.Equal(One.A.X, la.X, 0);
        }


        /// <summary>
        /// ⭐⭐ <c>CE-14016</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §22) — A CLOSED DECK IS NOW CLOSED. <c>RunwayUsableTest</c> used
        /// to loop <c>world.Runways</c> — the TERRAIN's list — so a FRAMED runway was never examined at all and a blocked deck would still have been
        /// answered. It now loops the SAME table the generator answered from.
        /// 🔴 Red-proof: the loop put back to <c>world.Runways</c> ⇒ the blocked deck is answered ⇒ red.
        /// </summary>
        [Fact]
        public void CE14016_ASolidOnACarriersDeck_ClosesHerStrip()
        {
            string terrainFolder = System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");

            static EntityRepository Ship(string folder, params TerrainPrism[] solids)
            {
                var repo = new EntityRepository();
                repo.RegisterComponent<SimTransform>();
                repo.RegisterComponent<DoorState>();
                repo.RegisterManagedComponent<TerrainObjectKey>();
                repo.RegisterComponent<FramedBuilding>();
                repo.SetSingletonManaged(new TerrainWorld { BoundsMin = new(-500, -500), BoundsMax = new(6000, 6000), Prisms = solids,
                                                            Runways = Array.Empty<TerrainRunway>(), SourceFolder = folder });
                var ship = repo.CreateEntity();
                repo.AddComponent(ship, new FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
                repo.AddComponent(ship, new SimTransform { Position = new Vector3(5000f, 5000f, 0f), Rotation = Quaternion.Identity });
                return repo;
            }

            // ⭐ clear: her deck answers
            using (var clear = Ship(terrainFolder))
                Assert.True(EqsRunway.TryReadPair(Ask(clear, FindRunways.Build(null!), new Vector3(5000f, 5000f, 20f), 2000f), 0, out _, out _),
                            "a clear deck must answer");

            // ⛔ blocked: something solid stands on her strip, rising above it ⇒ she is no longer offered
            using (var blocked = Ship(terrainFolder, Solid(5000f, 5000f, 12f, top: 25f)))
                Assert.Empty(Ask(blocked, FindRunways.Build(null!), new Vector3(5000f, 5000f, 20f), 2000f));
        }


        /// <summary>
        /// ⭐⭐ <c>CE-14023</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §23) — A RUNWAY WITH NO SPOTS MAY NOT SWALLOW THE MATCH.
        /// <c>ParkingSpotsGenerator</c> Emit-then-BREAKs on the first threshold within <c>MatchDistance</c>, so a spotless runway sharing that
        /// point answered NOTHING and stopped the one with spots being considered.
        /// <para>⚠ Stated honestly: for a CARRIER this is LATENT, not live — <c>RunwaysWith</c> puts the terrain's runways FIRST, so a deck is
        /// never matched before a field. 📐 Measured: my first rail used a deck and stayed green with the guard removed, proving nothing. It is
        /// live for any SPOTLESS runway earlier in the table, which is what this rail uses and what the guard is for.</para>
        /// 🔴 Red-proof: the <c>SpotsPerPad == 0</c> guard removed ⇒ the spotted runway's spots are lost ⇒ red.
        /// </summary>
        [Fact]
        public void CE14023_ASpotlessRunway_DoesNotHideASpottedOnesSpots()
        {
            // a stub of a strip: PadRun = Length/2 = 20 m, under one SpotPitch, so it has NO spots - and it shares One's threshold
            var stub = new TerrainRunway("stub", One.A, new Vector3(One.A.X + 40f, One.A.Y, One.A.Z), 45f);
            Assert.Equal(0, stub.SpotsPerPad);   // the fixture itself, not the claim

            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.SetSingletonManaged(new TerrainWorld { BoundsMin = new(-500, -500), BoundsMax = new(3000, 3500),
                                                        Prisms = Array.Empty<TerrainPrism>(), Runways = new[] { stub, One } });

            var spots = Ask(repo, FindParkingSpots.Build(null!), new Vector3(One.A.X, One.A.Y, 0f), 3000f, runway: One.A);
            Assert.NotEmpty(spots);   // ⭐ One's spots still come back, though the stub matched first
        }


        /// <summary>
        /// ⭐⭐⭐ <c>CE-14015</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §27) — A HANDLE TO A SAILING DECK IS RE-ANCHORED ONTO HER
        /// CURRENT POSE. 🔒 A runway's identity across this system is its two world endpoints within 5 m, which is a key sized for something that
        /// never moves: a carrier leaves it in 0.63 s at 8 m/s. ⛔ Asking the EQS again does not cure it — every answer is a different point, so
        /// planes that asked a second apart would believe they are on different runways and both claim her.
        /// ⭐ What it buys: a handle re-read EVERY TICK is refreshed onto her current ends, in the caller's own order (a claim and a named end
        /// depend on that order), so every plane converges on the same posed object.
        /// <para>⛔⛔ AND WHAT IT DOES NOT: it is a TOLERANT MATCH, so it can only refresh a handle that is still within
        /// <see cref="TerrainRunway.MatchDistance"/> — 0.5 m at 30 kn and 30 Hz, fine; but a handle held across the 2 s EQS ask→answer gap is 16 m
        /// out and names NOTHING. 📐 This rail asserts BOTH, because the second half is the measured limit of the stopgap and the whole argument
        /// for the frame-relative form (§27.3) — my first version of it moved her 60 m and failed, which is how the limit was found.</para>
        /// 🔴 Red-proof: ReAnchor's write-back removed ⇒ the handle still reads 4840 ⇒ red.
        /// </summary>
        [Fact]
        public void CE14015_AHandleToASailingDeck_IsReAnchoredOntoHerCurrentPose()
        {
            string terrainFolder = System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<DoorState>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.RegisterComponent<FramedBuilding>();
            repo.SetSingletonManaged(new TerrainWorld { BoundsMin = new(-500, -500), BoundsMax = new(6000, 6000), Prisms = Array.Empty<TerrainPrism>(),
                                                        Runways = new[] { One }, SourceFolder = terrainFolder });
            var ship = repo.CreateEntity();
            repo.AddComponent(ship, new FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
            repo.AddComponent(ship, new SimTransform { Position = new Vector3(5000f, 5000f, 0f), Rotation = Quaternion.Identity });

            var t0 = EqsRunway.Table(repo);                        // she is posed where she lies
            Assert.Equal(2, t0!.Count);
            var a = new Vector3(4840f, 5000f, 19.54f);             // the handle a brain would have kept: her bow threshold
            var b = new Vector3(5150f, 5000f, 19.54f);

            // ⭐ ONE TICK on at 30 kn: 0.5 m, well inside the 5 m key
            repo.GetComponentRW<SimTransform>(ship).Position = new Vector3(5000.5f, 5000f, 0f);
            Assert.True(Fdp.Toolkit.Motion.Airfields.ReAnchor(repo, ref a, ref b), "a handle re-read every tick must still name her");
            Assert.Equal(4840.5f, a.X, 1);                         // today's ends, not yesterday's
            Assert.Equal(5150.5f, b.X, 1);
            Assert.True(a.X < b.X, "the caller's order is kept - its claim and its named end depend on it");

            // ⛔⛔ THE MEASURED LIMIT: a handle held across the 2 s ask→answer gap is 16 m out, and a TOLERANT MATCH cannot recover it.
            //    Only the frame-relative form (§27.3) can. This is asserted so nobody reads the stopgap as a cure.
            repo.GetComponentRW<SimTransform>(ship).Position = new Vector3(5060f, 5000f, 0f);
            Assert.False(Fdp.Toolkit.Motion.Airfields.ReAnchor(repo, ref a, ref b), "60 m on, the pair names NOTHING - the stopgap's limit");

            // ⛔ and a handle to nothing stays untouched, rather than snapping to the nearest runway
            var astray = new Vector3(100f, 4000f, 0f); var astray2 = new Vector3(400f, 4000f, 0f);
            Assert.False(Fdp.Toolkit.Motion.Airfields.ReAnchor(repo, ref astray, ref astray2));
            Assert.Equal(100f, astray.X, 0);
        }


        /// <summary>
        /// ⭐⭐⭐ <c>CE-14013</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §31) — A CARRIER OFFERS HER OWN PARKING SPOTS, AND THEY RIDE HER.
        /// ⛔ CE-14021 suppressed a framed runway's generic pads, because a land airfield's reach 65 m from the strip and a carrier's half-width is
        /// 42.3 m — they would have been in the sea. ⇒ a deck DECLARES its spots instead, and these are her only parking.
        /// ⭐ Every declared spot was MEASURED inside her real footprint with a 9 m margin before it was written into the asset — the check CE-14021
        /// exists to enforce.
        /// 🔴 Red-proof: Emit's deck branch removed ⇒ she answers nothing ⇒ red.
        /// </summary>
        [Fact]
        public void CE14013_ACarrier_OffersHerOwnParkingSpots_AndTheyRideHer()
        {
            string terrainFolder = System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<DoorState>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.RegisterComponent<FramedBuilding>();
            repo.SetSingletonManaged(new TerrainWorld { BoundsMin = new(-500, -500), BoundsMax = new(6000, 6000), Prisms = Array.Empty<TerrainPrism>(),
                                                        Runways = Array.Empty<TerrainRunway>(), SourceFolder = terrainFolder });
            var ship = repo.CreateEntity();
            repo.AddComponent(ship, new FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
            repo.AddComponent(ship, new SimTransform { Position = new Vector3(5000f, 5000f, 0f), Rotation = Quaternion.Identity });

            var table = EqsRunway.Table(repo);
            Assert.Equal(1, table!.Count);
            Assert.Equal(8, table[0].DeckSpots.Length);                 // what her template declares
            Assert.Equal(0, table[0].SpotsPerPad);                      // ⛔ and still NO generic pads (CE-14021)

            var spots = Ask(repo, FindParkingSpots.Build(null!), new Vector3(5000f, 5000f, 20f), 1000f, runway: new Vector3(4840f, 5000f, 19.54f));
            Assert.NotEmpty(spots);                                     // ⭐ she answers - before CE-14013 a deck had NO parking at all
            foreach (var r in spots)
            {
                Assert.True(MathF.Abs(r.PositionX - 5000f) <= 171f, "a spot must be ON her, not in the sea");
                Assert.True(MathF.Abs(r.PositionY - 5000f) <= 43f, "a spot must be ON her, not over her side");
            }
            float firstX = spots[0].PositionX;

            // ⭐ she steams 300 m: her spots come with her
            repo.GetComponentRW<SimTransform>(ship).Position = new Vector3(5300f, 5000f, 0f);
            var later = Ask(repo, FindParkingSpots.Build(null!), new Vector3(5300f, 5000f, 20f), 1000f, runway: new Vector3(5140f, 5000f, 19.54f));
            Assert.NotEmpty(later);
            Assert.Equal(firstX + 300f, later[0].PositionX, 0);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-14032</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §64) — THE FALSIFIABLE RAIL for the named candidate:
        /// <c>ReturnToBaseBehavior.Choose</c> points its <c>FindParkingSpots</c> child sensor ONCE (<c>ContextPoint1 = ws.RunwayA</c>, set only when the child
        /// does not exist) and NEVER re-points it, while the sibling <c>EqsTacticsNodes</c> calls <c>EqsChildSensor.Refresh</c> when its target moves.
        /// <para>⭐ Measured on the live case: the helicopter DOES follow her to her current position (its own handle is re-anchored per tick), yet it holds
        /// NO claim after 400 s. ⇒ the question is whether an ask anchored at her ORIGINAL threshold still finds her spots once she has sailed.</para>
        /// ⚠ This rail asserts the CLAIM, so a green means the candidate stands and a red KILLS it. Either way it is a measurement, not an opinion.
        /// </summary>
        [Fact]
        public void CE14032_AParkingAskAnchoredWhereSheWas_VersusWhereSheIs()
        {
            string terrainFolder = System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<DoorState>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.RegisterComponent<FramedBuilding>();
            repo.SetSingletonManaged(new TerrainWorld { BoundsMin = new(-500, -500), BoundsMax = new(6000, 6000), Prisms = Array.Empty<TerrainPrism>(),
                                                        Runways = Array.Empty<TerrainRunway>(), SourceFolder = terrainFolder });
            var ship = repo.CreateEntity();
            repo.AddComponent(ship, new FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
            repo.AddComponent(ship, new SimTransform { Position = new Vector3(5000f, 5000f, 0f), Rotation = Quaternion.Identity });

            var pointedAt = new Vector3(4840f, 5000f, 19.54f);          // her threshold WHEN the sensor was created

            repo.GetComponentRW<SimTransform>(ship).Position = new Vector3(5350f, 5000f, 0f);   // ⭐ she sails 350 m, as in ui's walk
            var overHer = new Vector3(5350f, 5000f, 60f);               // ⭐ and the helicopter FOLLOWS her (measured: DX4)

            // ⭐ the ask Choose actually makes: the ORIGINAL anchor, SearchRadius 500
            var stale = Ask(repo, FindParkingSpots.Build(null!), overHer, 500f, runway: pointedAt);
            // ⭐ the ask it would make if the sensor were RE-POINTED, as the sibling node does
            var fresh = Ask(repo, FindParkingSpots.Build(null!), overHer, 500f, runway: new Vector3(5190f, 5000f, 19.54f));

            Assert.True(fresh.Length > 0, "re-pointed at her CURRENT threshold she must offer her declared spots");
            Assert.True(stale.Length == 0,
                $"THE CLAIM: anchored where she WAS, her spots are out of reach. stale={stale.Length} fresh={fresh.Length}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-14033</c> — an AUTHORED strip (<c>TerrainRunway.Fit</c>, what the Terrain toolbar builds) against a CONSTRUCTED one of the same
        /// geometry: every field a departure depends on must agree.
        /// <para>📐 ui's runway is the two clicks **(2400, 1100)** then **(4400, 1100)**, 2 km, and the plane that never departs sits on its **B** (east)
        /// pad. A rail at that exact offset on a CONSTRUCTED strip departs fine (`CE14033_APlaneOnTheBEndPad_Departs`), so the difference must be in the
        /// AUTHORED strip itself — this names which field, if any.</para>
        /// ⚠ If every field agrees, the difference is NOT the runway object and the search moves to the terrain's pads (`TerrainFeature` Kind 17).
        /// </summary>
        [Fact]
        public void CE14033_AnAuthoredStrip_HasTheSameDepartureFieldsAsAConstructedOne()
        {
            var p = new Vector2(2400f, 1100f); var q = new Vector2(4400f, 1100f);
            var authored = Fdp.Toolkit.Terrain.TerrainRunway.Fit("authored", p, q, 45f, (x, y) => 100f);
            // ⭐ CE-14033 — and on SLOPING ground, which is what ui's `airfield` actually gives Fit: the STRUCTURE must still agree,
            //   only the end heights may differ (Fit takes them from the ground and clamps the gradient).
            var sloped = Fdp.Toolkit.Terrain.TerrainRunway.Fit("sloped", p, q, 45f, (x, y) => 100f + (x - 2400f) * 0.01f);
            Assert.Equal(authored.Length, sloped.Length, 0);
            Assert.Equal(authored.PadRun, sloped.PadRun, 3);
            Assert.Equal(authored.SpotsPerPad, sloped.SpotsPerPad);
            Assert.Equal(authored.TakeOffRunAvailable, sloped.TakeOffRunAvailable, 0);
            Assert.Equal(2400f, sloped.A.X, 1);
            Assert.Equal(4400f, sloped.B.X, 1);
            Assert.True(sloped.B.Z > sloped.A.Z, "a strip fitted to rising ground must rise");
            var built = new Fdp.Toolkit.Terrain.TerrainRunway("built", new Vector3(p, 100f), new Vector3(q, 100f), 45f);

            Assert.Equal(built.Length, authored.Length, 1);
            Assert.Equal(built.HalfWidth, authored.HalfWidth, 3);
            Assert.Equal(built.PadRun, authored.PadRun, 3);
            Assert.Equal(built.SpotsPerPad, authored.SpotsPerPad);
            Assert.Equal(built.TakeOffRunAvailable, authored.TakeOffRunAvailable, 1);
            Assert.Equal(built.LandingRunAvailable, authored.LandingRunAvailable, 1);
            // ⭐ and the END ORDER the two clicks set: A west, B east (Before keeps p before q when p.X < q.X)
            Assert.Equal(2400f, authored.A.X, 1);
            Assert.Equal(4400f, authored.B.X, 1);
            // ⭐ the spots a departure taxis from must sit in the same places
            for (int end = 0; end < 2; end++)
                for (int k = 0; k < built.SpotsPerPad; k++)
                    Assert.True(Vector3.Distance(built.Spot(end, k), authored.Spot(end, k)) < 0.5f,
                                $"spot {end}/{k}: built {built.Spot(end, k)} vs authored {authored.Spot(end, k)}");
        }

        [Fact]
        public void TheTemplateIds_AreTheCanonicalOnes()
        {
            Assert.Equal(EqsTemplateRegistry.BlueprintIdOf(Guid.Parse(FindRunways.AssetId)), FindRunways.BlueprintId);
            Assert.Equal(EqsTemplateRegistry.BlueprintIdOf(Guid.Parse(FindFightingPositionAtPoint.AssetId)), FindFightingPositionAtPoint.BlueprintId);   // ⭐ CE-6605
            Assert.Equal(EqsTemplateRegistry.BlueprintIdOf(Guid.Parse(FindParkingSpots.AssetId)), FindParkingSpots.BlueprintId);
        }

        /// <summary>Both thresholds of each runway, in canonical order, the nearest runway first; the length is the pair's distance. 🔴 Red-proof: emit B before A ⇒ red.</summary>
        [Fact]
        public void Runways_ComeAsPairs_NearestFirst()
        {
            using var repo = World();
            var a = Ask(repo, FindRunways.Build(null!), new(1900, 2500, 300), 20000f);
            Assert.Equal(4, a.Length);
            Assert.True(EqsRunway.TryReadPair(a, 0, out var p, out var q)); Assert.Equal((Two.A, Two.B), (p, q));
            Assert.True(EqsRunway.TryReadPair(a, 2, out p, out q)); Assert.Equal((One.A, One.B), (p, q));
            Assert.Equal(2000f, Vector3.Distance(p, q));
            Assert.False(EqsRunway.TryReadPair(a, 1, out _, out _));                                             // Two's far end and One's near end are not a runway
            Assert.False(EqsRunway.TryReadPair(new[] { a[0], a[3] }, 0, out _, out _));                          // nor are the halves of two runways left by a filter
            Assert.Equal(2, Ask(repo, FindRunways.Build(null!), new(1900, 2500, 300), 1000f).Length);             // One is out of reach
        }

        /// <summary>A house on the strip closes the runway: BOTH its thresholds go; the same house beside the strip, or a slab flush with it, closes nothing. 🔴 Red-proof: reject only the first match ⇒ red.</summary>
        [Fact]
        public void ASolidOnTheStrip_ClosesTheRunway()
        {
            using var closed = World(Solid(900, 15, 5));
            Assert.Equal(Two.A.Y, Assert.Single(Ask(closed, FindRunways.Build(null!), default, 20000f).Where(r => EqsRunway.Has(r, EqsRunway.First))).PositionY);
            Assert.Equal(2, Ask(closed, FindRunways.Build(null!), default, 20000f).Length);
            using var beside = World(Solid(900, 40, 5), Solid(900, 0, 5, top: 0.1f));
            Assert.Equal(4, Ask(beside, FindRunways.Build(null!), default, 20000f).Length);
        }

        /// <summary>The named runway's spots — first end's pad, then the second's — less those within 10 m of a building or a tree and the one another body stands on; the asker's own spot stays. 🔴 Red-proof: ClearMetres 0 ⇒ red.</summary>
        [Fact]
        public void Spots_AreTheNamedRunways_ClearOfSolidsAndBodies()
        {
            var shed = Solid(One.Spot(1, 2).X, One.Spot(1, 2).Y - 14f, 5);                                     // 9 m from that spot
            using var repo = World(shed);
            var all = Ask(repo, FindParkingSpots.Build(null!), One.Spot(0, 3), 500f, One.B);
            Assert.Equal(11, all.Length);
            Assert.DoesNotContain(all, s => s.PositionX == One.Spot(1, 2).X);
            Assert.Equal(6, all.Count(s => EqsRunway.Has(s, EqsRunway.SpotOfFirst)));
            Assert.Equal(One.Spot(0, 0).X, all[0].PositionX);
            Assert.All(all, s => Assert.False(OpenGroundTest.Cluttered(repo.GetSingletonManaged<TerrainWorld>()!, new(s.PositionX, s.PositionY), 8.9f)));
        }
    }
}
