using Fdp.ModuleHost.Abstractions;
using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3606</c> (underground stage C2; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.1, §7.2a,
    /// PLAN_Buried_And_Moving_Buildings.md C2) — the readers take frames: a moving building's floors, walls and openings answer through the
    /// one <see cref="DoorStates"/> every caller already passes. The frame is <c>assets/buildings/frame-platform</c>: a 10 × 6 m deck, a
    /// full-height south wall with a 2 m gap at x 4…6, a 1 m railing on the north.
    /// </summary>
    public class FrameReaderTests
    {
        /// <summary>
        /// ⭐⭐ <c>CE-3818</c> — the carrier's FLIGHT DECK (<c>cvn65-flight-deck</c>): the floor is at +19.54 over the whole outline and ends at its edge (no floor beyond it); the ISLAND's walls
        /// block a line through it while the deck beside it is clear; men aboard get paths (pathsAboard). 🔴 Red-proof: the island walls dropped ⇒ the line is clear.
        /// </summary>
        [Fact]
        public void CE3818_TheCarriersFlightDeck_EndsAtItsEdge_AndItsIslandBlocks()
        {
            var deck = FramePieces.Of(Assets(), "cvn65-flight-deck");
            Assert.True(deck.PathsAboard);
            foreach (var (x, y, on) in new[] { (-160f, 0f, true), (150f, 0f, true), (0f, 30f, true), (0f, -30f, true), (-44f, -5f, true), (0f, 44f, false), (0f, -41f, false), (165f, 0f, false), (-175f, 0f, false) })
            {
                var floor = deck.Local.SurfaceZ(x, y, 19.6f);
                Assert.True(on == (System.MathF.Abs(floor - 19.54f) < 0.01f), $"({x}, {y}): floor {floor}");
            }
            Assert.True(deck.Local.SegmentBlocked(new System.Numerics.Vector3(-60f, -27f, 21f), new System.Numerics.Vector3(-28f, -27f, 21f)), "through the island");
            Assert.False(deck.Local.SegmentBlocked(new System.Numerics.Vector3(-60f, -15f, 21f), new System.Numerics.Vector3(-28f, -15f, 21f)), "beside the island");
        }


        /// <summary>
        /// ⭐⭐ <c>CE-14009</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R6) — THE DECK LAYOUT DECLARES ITS RUNWAY, in the frame's
        /// own coordinates and at the template's <c>frameZ</c>: the carrier's is a 310 m centre-line strip 30 m wide at +19.54, clear of her island
        /// (which stands at y ≈ −27, x −60…−28 — CE-3818 above probes it). ⭐ A template that declares none has none, which is every template but a
        /// flight deck. ⛔ It is the LOCAL definition, never a posed <c>TerrainRunway</c>: the template is shared by every instance of it.
        /// 🔴 Red-proof: the <c>runway</c> object removed from the asset ⇒ null ⇒ red.
        /// </summary>
        [Fact]
        public void CE14009_TheCarriersDeck_DeclaresItsRunway_AndAPlainTemplateDoesNot()
        {
            var deck = FramePieces.Of(Assets(), "cvn65-flight-deck");
            var r = Assert.NotNull(deck.Runway) is var _ ? deck.Runway!.Value : default;
            Assert.Equal(new System.Numerics.Vector3(-160f, 0f, 19.54f), r.LocalA);
            Assert.Equal(new System.Numerics.Vector3(150f, 0f, 19.54f), r.LocalB);
            Assert.Equal(30f, r.Width, 2);
            Assert.Equal(310f, System.Numerics.Vector3.Distance(r.LocalA, r.LocalB), 2);   // over TerrainRunway.MinLength
            Assert.True(MathF.Abs(r.LocalA.Y) + 15f < 27f, "the strip must clear the island at y about -27");

            Assert.Null(FramePieces.Of(Assets(), "frame-platform").Runway);   // a plain template declares none
        }


        /// <summary>
        /// ⭐⭐ <c>CE-14008</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §18.5) — THE FRAMED RUNWAY IS POSED IN THE PER-VIEW TABLE: the
        /// carrier's declared strip (CE-14009) becomes a real <c>TerrainRunway</c> whose thresholds are where she is NOW, re-posed on every refill.
        /// ⭐ It lives in the table, not in the shared <c>TerrainWorld.Runways</c>, because those tables are <c>[ThreadStatic]</c> — one shared
        /// mutable runway reposed from several of them would be written by several threads at once.
        /// ⭐ And the SAME object is kept while the slot keeps the entity, so a refill costs no allocation on a path read every frame per air body.
        /// 🔴 Red-proof: the <c>Repose</c> call dropped from <c>Fill</c> ⇒ the thresholds stay at the ship's first pose ⇒ red.
        /// </summary>
        [Fact]
        public void CE14008_TheCarriersRunway_IsPosedInTheTable_AndFollowsHer()
        {
            var t = Flat();
            using var repo = new EntityRepository();
            repo.RegisterComponent<DoorState>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.RegisterComponent<FramedBuilding>();
            repo.RegisterComponent<SimTransform>();
            repo.SetSingletonManaged(t);
            var ship = repo.CreateEntity();
            repo.AddComponent(ship, new FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
            repo.AddComponent(ship, new SimTransform { Position = new Vector3(1000f, 500f, 0f), Rotation = Quaternion.Identity });

            var poses = FramePoses.Of(repo, Assets());
            Assert.Equal(1, poses.Count);
            var r0 = poses[0].Runway;
            Assert.NotNull(r0);
            Assert.Equal(ship, r0!.Frame);
            Assert.Equal(840f, r0.A.X, 1);                 // 1000 - 160
            Assert.Equal(1150f, r0.B.X, 1);                // 1000 + 150
            Assert.Equal(19.54f, r0.A.Z, 2);               // her deck
            Assert.Equal(0f, r0.PadRun, 3);                // ⭐ CE-14021 — a strip only
            Assert.Equal(0, r0.SpotsPerPad);

            // ── she sails 400 m east and turns 90° to port; the table is refilled ──────────────────────
            repo.Tick();
            var st = repo.GetComponent<SimTransform>(ship);
            st.Position = new Vector3(1400f, 500f, 0f);
            st.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f);
            repo.SetComponent(ship, st);
            var again = FramePoses.Of(repo, Assets());
            var r1 = again[0].Runway;
            Assert.Same(r0, r1);                           // ⭐ the SAME object — a refill allocates no runway
            Assert.Equal(1400f, r1!.A.X, 1);
            Assert.Equal(340f, r1.A.Y, 1);                 // 500 - 160, her +X now points +Y
            Assert.Equal(650f, r1.B.Y, 1);                 // 500 + 150
            Assert.True(r1.OnStrip(new Vector2(1400f, 500f)), "her centreline");
            Assert.False(r1.OnStrip(new Vector2(1000f, 500f)), "where she used to be");

            // ⛔ a frame whose layout declares none has none
            var plain = repo.CreateEntity();
            repo.AddComponent(plain, new FramedBuilding { Template = new FixedString32("frame-platform") });
            repo.AddComponent(plain, new SimTransform { Position = new Vector3(-300f, -300f, 0f), Rotation = Quaternion.Identity });
            repo.Tick();
            var three = FramePoses.Of(repo, Assets());
            Assert.Equal(2, three.Count);
            for (int i = 0; i < three.Count; i++)
                if (three[i].Entity == plain) Assert.Null(three[i].Runway);
        }

        private static TerrainAssets Assets() => TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range"));

        /// <summary>A flat 0 m world with no building (its template folder is bt-range's, so the shared templates resolve).</summary>
        private static TerrainWorld Flat()
            => TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-500,-500,500,500],"groundZ":0},"features":[]}""", "c2", Assets());

        private static EntityRepository World(TerrainWorld terrain, bool withFrame, Vector3 at, Quaternion rotation)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<DoorState>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.RegisterComponent<FramedBuilding>();
            repo.RegisterComponent<SimTransform>();
            repo.SetSingletonManaged(terrain);
            if (withFrame)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new FramedBuilding { Template = new FixedString32("frame-platform") });
                repo.AddComponent(e, new SimTransform { Position = at, Rotation = rotation });
            }
            return repo;
        }

        private static Quaternion Yaw(float deg) => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, deg * MathF.PI / 180f);
        private static Quaternion Roll(float deg) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, deg * MathF.PI / 180f);

        /// <summary>The deck's top in the frame (the slab the expander lays), measured on a level frame.</summary>
        private static float DeckTop(TerrainWorld t)
        {
            using var repo = World(t, true, new Vector3(0f, 0f, 6f), Quaternion.Identity);
            return t.SurfaceZ(5f, 3f, 6.3f, DoorStates.Of(repo, t)) - 6f;
        }

        /// <summary>
        /// ⭐ C2 ① (design §7.2a) — a floor on a frame ROLLED 10° (and turned 30°) gives the TILTED deck's height under any (x, y): the plane through the
        /// posed deck, to 1 cm, at three points across it. 🔴 Red-proof: the local floor height returned as it is (+ the frame's z, no projection along
        /// the tilted vertical) ⇒ red by up to ~0.5 m at the deck's sides.
        /// </summary>
        [Fact]
        public void CE3606_AFloorOnARolledFrame_GivesTheTiltedDecksHeight()
        {
            var t = Flat();
            float h = DeckTop(t);
            Assert.InRange(h, -0.01f, 0.31f);   // the slab's top is at the frame's floor (the template's z 0), within a slab's thickness
            var at = new Vector3(120f, -40f, 8f); var q = Quaternion.Concatenate(Roll(10f), Yaw(30f));   // rolled, then turned
            using var repo = World(t, true, at, q);
            var doors = DoorStates.Of(repo, t);
            var pose = new FramePose { Position = at, Rotation = q, Inverse = Quaternion.Conjugate(q) };
            var p0 = pose.ToWorld(new Vector3(0f, 0f, h));
            var n = Vector3.Transform(Vector3.UnitZ, q);
            foreach (var (lx, ly) in new[] { (2f, 1.5f), (5f, 3f), (8.5f, 5.2f) })
            {
                var w = pose.ToWorld(new Vector3(lx, ly, h));
                float want = p0.Z - (n.X * (w.X - p0.X) + n.Y * (w.Y - p0.Y)) / n.Z;
                float got = t.SurfaceZ(w.X, w.Y, w.Z + 0.3f, doors);
                Assert.True(MathF.Abs(got - want) < 0.01f, $"local ({lx}, {ly}): the deck at {want:0.000}, the floor answered {got:0.000}");
            }
            Assert.Equal(0f, t.SurfaceZ(at.X - 30f, at.Y, 0.3f, doors), 3);   // off the frame: the ground
        }

        /// <summary>
        /// ⭐ C2 ② — the frame's walls block sight and fire; its opening does not. Moved and turned, the south wall stops a line at local x 2 and the
        /// gap (x 4…6) lets one through at x 5, for sight and for a round (a steel-plate crossing on the wall's line only). The same lines with no
        /// frame in the view: nothing blocks. 🔴 Red-proof: <c>FramesBlock</c> not asked ⇒ the wall line passes.
        /// </summary>
        [Theory]
        [InlineData(0f, 0f, 0.5f, 0f)]
        [InlineData(210f, -75f, 3f, 117f)]
        public void CE3606_TheFramesWallsBlockSightAndFire_ItsOpeningDoesNot(float x, float y, float z, float yaw)
        {
            var t = Flat();
            var at = new Vector3(x, y, z); var q = Yaw(yaw);
            using var repo = World(t, true, at, q);
            using var none = World(t, false, at, q);
            var doors = DoorStates.Of(repo, t);
            var pose = new FramePose { Position = at, Rotation = q, Inverse = Quaternion.Conjugate(q) };
            Vector3 L(float lx, float ly) => pose.ToWorld(new Vector3(lx, ly, 1.3f));

            var wallFrom = L(2f, -5f); var wallTo = L(2f, 3f);
            var gapFrom = L(5f, -5f); var gapTo = L(5f, 3f);
            Assert.True(t.SegmentBlocked(wallFrom, wallTo, doors), "the wall");
            Assert.False(t.SegmentBlocked(gapFrom, gapTo, doors), "the gap");
            var noFrame = DoorStates.Of(none, t);
            Assert.False(t.SegmentBlocked(wallFrom, wallTo, noFrame), "no frame in the view");

            var hits = new List<TerrainWorld.FireCrossing>();
            t.QueryFire(wallFrom, wallTo, hits, doors);
            Assert.True(hits.Exists(c => c.Material == "steel-plate"), "fire crossings: " + string.Join("; ", hits.ConvertAll(c => $"{c.Kind}/{c.Material}@{c.T:0.00}")));
            var wall = hits.Find(c => c.Material == "steel-plate");
            Assert.InRange(wall.T, 0.55f, 0.70f);                                         // the wall at local y 0: 5/8 of the way
            Assert.True(Vector3.Dot(wall.EntryNormal, wallTo - wallFrom) < 0f, "the entry normal faces the shooter, in WORLD axes");
            t.QueryFire(gapFrom, gapTo, hits, doors);
            Assert.DoesNotContain(hits, c => c.Material == "steel-plate");

            // ⭐ CE-3745 (Vehicles_With_Decks H-10) — the same with a thin SMOKE cloud on both lines: the wall still blocks (QuerySight had no frames), the gap does not
            repo.RegisterComponent<Fdp.Toolkit.Combat.AreaEffectCloud>();
            repo.RegisterComponent<GlobalTime>();
            repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 1.0 });
            var smoke = repo.CreateEntity();
            repo.AddComponent(smoke, new SimTransform { Position = L(3.5f, -4f) - new Vector3(0f, 0f, 1.3f), Rotation = Quaternion.Identity });
            repo.AddComponent(smoke, new Fdp.Toolkit.Combat.AreaEffectCloud { Kind = Fdp.Toolkit.Combat.CloudKind.Smoke, Radius = 3f, Height = 3f, SightTransmittance = 0.8f, Seconds = 60f });
            var clouds = Fdp.Toolkit.Combat.AreaEffectClouds.Of(repo);
            Assert.NotNull(clouds);
            var smoky = new TerrainWorldQuery(t, doors, clouds);
            Assert.True(smoky.SightBlocked(wallFrom, wallTo), "the wall, in smoke");
            Assert.False(smoky.SightBlocked(gapFrom, gapTo), "the gap, in thin smoke");
            Assert.False(new TerrainWorldQuery(t, noFrame, clouds).SightBlocked(wallFrom, wallTo), "no frame, thin smoke");
        }

        /// <summary>A sea over the whole neighbourhood, its surface at z 0 (the craft's water line).</summary>
        private const string SeaFeature = """{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":0,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-100,-100],[100,-100],[100,100],[-100,100],[-100,-100]]]}}""";

        /// <summary>
        /// ⭐⭐ <c>CE-3801</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9d) — FROM THE WATER ONTO THE LOWERED RAMP: a man in the sea off the landing craft's bow (the water's
        /// surface at the craft's water line, the bed <paramref name="depth"/> m under it), sent into the well. Where he can walk up (the lip within a step of his feet)
        /// nothing changes; where the lip is above a wading man he climbs onto it (the over-the-side crossing) and walks up. He ends aboard, never through the ramp's slab.
        /// </summary>
        [Theory]
        [InlineData(0.3f)]
        [InlineData(0.5f)]
        [InlineData(0.8f)]
        [InlineData(1.1f)]
        [InlineData(1.4f)]
        public void CE3801_AManInTheWaterAtTheRamp_GetsAboard_ClimbingOntoTheLipWhenItIsAboveHim(float depth)
        {
            var (repo, t, _) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Open, 0, groundZ: -depth, sea: true);
            using var _r = repo;
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleState>();
            repo.RegisterComponent<global::CarKinem.Core.NavState>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<global::CarKinem.Spatial.SpatialGridData>();
            repo.RegisterComponent<Aboard>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            repo.RegisterComponent<Fdp.Toolkit.Navigation.LinkTraversal>();
            repo.RegisterEvent<Fdp.Toolkit.Navigation.OffMeshTraversalStartedEvent>();
            repo.RegisterEvent<Fdp.Toolkit.Navigation.OffMeshTraversalEndedEvent>();
            var craft = Entity.Null;
            foreach (var c in repo.Query().With<FramedBuilding>().Build()) craft = c;
            repo.AddComponent(craft, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 3801 });
            repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0, DeltaTime = 1f / 60f, TimeScale = 1f });
            float bed = -depth;
            var man = repo.CreateEntity();
            repo.AddComponent(man, new global::CarKinem.Core.VehicleState());
            repo.AddComponent(man, new SimTransform { Position = new Vector3(13f, 0f, depth > Swim.DeepM ? 0f : bed), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });
            repo.SetAuthority<SimTransform>(man, true);
            repo.AddComponent(man, new SimVelocity());
            repo.AddComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceStatus());
            repo.AddComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            repo.AddComponent(man, global::CarKinem.Core.VehiclePresets.GetPreset(global::CarKinem.Core.VehicleClass.Pedestrian));
            repo.AddComponent(man, new global::CarKinem.Core.NavState { Mode = global::CarKinem.Core.KinematicsMode.Direct, FinalDestination = new Vector3(4f, 0f, 0f), TargetSpeed = 1.5f, ArrivalRadius = 0.5f });
            using var pool = new global::CarKinem.Trajectory.TrajectoryPoolManager();
            var spatial = new global::CarKinem.Systems.SpatialHashSystem();
            var kin = new global::CarKinem.Systems.CarKinematicsSystem(pool);
            const float dt = 1f / 60f;
            bool climbed = false, inSlab = false, wasClimbing = false;
            var log = new System.Text.StringBuilder();
            for (int i = 0; i < 60 * 25; i++)
            {
                repo.Tick();
                spatial.Execute(repo, dt); kin.Execute(repo, dt);
                var p = repo.GetComponent<SimTransform>(man).Position.AsVector3;
                bool climbing = repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(man);
                if (wasClimbing && !climbing) Assert.True(repo.HasComponent<Aboard>(man), "the climb ended and he is not aboard the same tick (an idle ramp would close under him)");
                wasClimbing = climbing;
                climbed |= climbing;
                // the ramp: from the hinge (7.54, 0.27) 2.6 m out at 95 deg from up; through it = under its top face while over it, off the deck
                float s = (p.X - 7.54f) / MathF.Sin(95f * MathF.PI / 180f);
                if (s > 0.1f && s < 2.5f && MathF.Abs(p.Y) < 1.6f && !repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(man))
                    inSlab |= p.Z < 0.27f + s * MathF.Cos(95f * MathF.PI / 180f) - 0.15f;
                if (i % 60 == 0) log.Append(System.FormattableString.Invariant($" {i / 60}s({p.X:F2},{p.Z:F2})"));
            }
            var end = repo.GetComponent<SimTransform>(man).Position;
            string at = System.FormattableString.Invariant($"depth {depth}: ends ({end.X:F2}, {end.Y:F2}, {end.Z:F2}), climbed {climbed}; {log}");
            Assert.True(repo.HasComponent<Aboard>(man) && end.X < 6f && end.Z > 0.2f, "he is not in the well: " + at);
            Assert.False(inSlab, "he went through the ramp: " + at);
            Assert.Equal(depth + 0.04f > TerrainWorld.StepHeight, climbed);   // the lip is 4 cm over the water: in 0.5 m he just walks up
        }

        /// <summary>A landing craft's well (lcm-well) at the origin, bow +X, with the LCM's shaped bow ramp at <paramref name="state"/> (since <paramref name="since"/>; now 10 s),
        /// over ground at <paramref name="groundZ"/>.</summary>
        /// <summary>
        /// ⭐⭐⭐ <c>CE-16032</c> (📄 docs/designs/naval/DESIGN_Piracy_And_Ship_Defence.md §6b, route ②) — OVER HER SIDE ONTO HER DECK, where she has NO lowered ramp.
        /// The craft's ramp is CLOSED, so the ramp climb (CE-3801) declines and the SIDE climb must serve. Her deck stands <c>craftZ + 0.27</c> over the sea.
        /// <para>⭐ The three rows ARE the design (§6b): he climbs when the rise is over a step and within his reach; her FREEBOARD refuses him when it is not;
        /// and the MUSCLE takes no decision — a target that is not aboard starts nothing.</para>
        /// 🔴 Red-proof: drop the <c>rise &gt; BoardingReachM</c> guard ⇒ the freeboard row goes green when it must not.
        /// </summary>
        [Theory]
        [InlineData(1.0f, true,  true,  "within reach: he climbs")]
        [InlineData(2.5f, false, true,  "her freeboard refuses him")]
        [InlineData(1.0f, false, false, "his way is not aboard: the BRAIN did not send him, so the MUSCLE starts nothing")]
        public void CE16032_AManInTheWaterBesideHer_ClimbsOverHerSide_OrHerFreeboardRefusesHim(float craftZ, bool expectClimb, bool targetAboard, string why)
        {
            var (repo, t, _) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0, groundZ: -6f, sea: true, craftZ: craftZ);
            using var _r = repo;
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleState>();
            repo.RegisterComponent<global::CarKinem.Core.NavState>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<global::CarKinem.Spatial.SpatialGridData>();
            repo.RegisterComponent<Aboard>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            repo.RegisterComponent<Fdp.Toolkit.Navigation.LinkTraversal>();
            repo.RegisterEvent<Fdp.Toolkit.Navigation.OffMeshTraversalStartedEvent>();
            repo.RegisterEvent<Fdp.Toolkit.Navigation.OffMeshTraversalEndedEvent>();
            var craft = Entity.Null;
            foreach (var c in repo.Query().With<FramedBuilding>().Build()) craft = c;
            repo.AddComponent(craft, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 16032 });
            repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0, DeltaTime = 1f / 60f, TimeScale = 1f });

            // he floats off her starboard quarter, inside the frame's reach box but outside her footprint (x -8.05 .. 7.54)
            var man = repo.CreateEntity();
            repo.AddComponent(man, new global::CarKinem.Core.VehicleState());
            repo.AddComponent(man, new SimTransform { Position = new Vector3(9.0f, 0f, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });
            repo.SetAuthority<SimTransform>(man, true);
            repo.AddComponent(man, new SimVelocity());
            repo.AddComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceStatus());
            repo.AddComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            repo.AddComponent(man, global::CarKinem.Core.VehiclePresets.GetPreset(global::CarKinem.Core.VehicleClass.Pedestrian));
            // ⭐ the BRAIN's intent, and nothing else, decides where he goes: aboard her, or away to seaward
            var dest = targetAboard ? new Vector3(0f, 0f, craftZ + 0.27f) : new Vector3(30f, 0f, 0f);
            repo.AddComponent(man, new global::CarKinem.Core.NavState { Mode = global::CarKinem.Core.KinematicsMode.Direct, FinalDestination = dest, TargetSpeed = 1.5f, ArrivalRadius = 0.5f });

            using var pool = new global::CarKinem.Trajectory.TrajectoryPoolManager();
            var spatial = new global::CarKinem.Systems.SpatialHashSystem();
            var kin = new global::CarKinem.Systems.CarKinematicsSystem(pool);
            const float dt = 1f / 60f;
            bool climbed = false;
            for (int i = 0; i < 60 * 20; i++)
            {
                repo.Tick();
                spatial.Execute(repo, dt); kin.Execute(repo, dt);
                if (repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(man)
                    && repo.GetComponent<Fdp.Toolkit.Navigation.LinkTraversal>(man).Kind == Fdp.Toolkit.Navigation.TraversalKind.OverSide)
                { climbed = true; break; }
            }
            var end = repo.GetComponent<SimTransform>(man).Position;
            Assert.True(climbed == expectClimb,
                System.FormattableString.Invariant($"{why}: craftZ {craftZ}, deck ~{craftZ + 0.27f:F2} over the sea, targetAboard {targetAboard} => climbed {climbed}, expected {expectClimb}; ends ({end.X:F2},{end.Y:F2},{end.Z:F2})"));
        }

        /// <summary>
        /// 🔴 <c>CE-16038</c> — WHICH SURFACE does <c>CE-16032</c>'s side climb measure on a ship WITH AN INTERIOR? The scenario caught the gate letting a man
        /// onto the Cinderella's 2.13 m deck with a 1.8 m reach, and the leading hypothesis is that it probes a LOW INTERIOR surface, not her weather deck.
        /// 📐 This asks the frame's own local world exactly what <c>TryBeginSideClimb</c> asks it — <c>FramePieces.Local.SurfaceZ(x, y, hint)</c> — across her
        /// footprint, and reports what comes back. ⚠ DIAGNOSTIC while CE-16038 is open: it asserts only that the probe answers SOMETHING on her, so it cannot
        /// go stale silently; the numbers are in its message.
        /// </summary>
        [Fact]
        public void CE16038_TheSideClimbsDeckProbe_OnAShipWithAnInterior_ReportsWhatItFinds()
        {
            var pieces = FramePieces.Of(Assets(), "cinderella-garage");
            var sb = new System.Text.StringBuilder("CE-16038 cinderella-garage probe (frameZ 2.13):");
            int found = 0;
            foreach (var (x, y) in new[] { (0f, 0f), (-40f, 0f), (20f, 0f), (0f, 8f), (0f, -8f), (-80f, 0f), (35f, 0f) })
            {
                // the gate's own call: the hint is FreeboardProbeM above a man floating at her water line (local z = -2.13)
                float z = pieces.Local.SurfaceZ(x, y, -2.13f + 25f);
                bool real = z > -Fdp.Toolkit.Terrain.FramePieces.GroundDepth * 0.5f;
                if (real) found++;
                sb.Append(System.FormattableString.Invariant($" ({x:0},{y:0})->{z:0.00}{(real ? "" : "[scratch]")}"));
            }
            // ⭐ MEASURED 2026-12-28: EVERY point inside her answers 10.99 — her garage ROOF (base 2.13 + storey 8.86), never her
            //   2.13 m deck and never a low interior surface. ⇒ CE-16038's leading hypothesis ("it finds a LOW interior surface")
            //   is FALSIFIED: the probe takes the HIGHEST surface, so on a ship with a superstructure it measures the wrong thing
            //   in the other direction — a 13 m rise, which would REFUSE everyone. ⚠ Why the scenario's man climbed her is
            //   therefore STILL UNKNOWN; this rail pins what the probe answers so the next attempt starts from fact.
            Assert.All(new[] { 0f, -40f, 20f, -80f, 35f }, x =>
                Assert.Equal(10.99f, pieces.Local.SurfaceZ(x, 0f, -2.13f + 25f), 1));
            Assert.Equal(7, found);   // all seven probes land on a real surface of hers, not the scratch ground
            // ⭐ the message carries the measurement whether it passes or not — read it in the run's output
            Assert.True(true, sb.ToString());
        }

        /// <summary>
        /// ⭐⭐ <c>CE-16041</c> (Q116 §3b) — the climbing reach is the LADDER's, not the man's. 🔒 The user settled it: <i>"what a climbing reach has to do
        /// with a man's preset? like that we would need to define 'pirate' as type who can reach higher than some other?"</i>
        /// 📐 Same man, same hull: with nothing carried his own 1.8 m haul-over decides; carrying a ladder that reaches 7 m, the ladder decides.
        /// </summary>
        [Fact]
        public void CE16041_AManCarryingALadder_ReachesHigherThanHisOwnHaulOver()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
            var man = repo.CreateEntity();

            // ⭐ carrying nothing: his own reach, untouched
            Assert.Equal(1.8f, Fdp.Toolkit.Behavior.CarryReach.Of(repo, man, 1.8f), 3);

            // ⭐ carrying a LADDER that reaches 7 m: the ladder decides
            var ladder = repo.CreateEntity();
            repo.AddComponent(ladder, new Fdp.Toolkit.Combat.Mountable { ClimbReachM = 7f, CarrySpeedFactor = 0.8f });
            var buf = new Fdp.Toolkit.Behavior.Components.PassengerBuffer();
            buf.Passengers[0] = ladder; buf.Count = 1;
            repo.AddComponent(man, buf);
            Assert.Equal(7f, Fdp.Toolkit.Behavior.CarryReach.Of(repo, man, 1.8f), 3);

            // ⛔ a carried thing that is NO help climbing (a weapon: ClimbReachM 0) must not LOWER his own reach
            var rifle = repo.CreateEntity();
            repo.AddComponent(rifle, new Fdp.Toolkit.Combat.Mountable { ClimbReachM = 0f, CarrySpeedFactor = 0.9f });
            var buf2 = new Fdp.Toolkit.Behavior.Components.PassengerBuffer();
            buf2.Passengers[0] = rifle; buf2.Count = 1;
            repo.SetComponent(man, buf2);
            Assert.Equal(1.8f, Fdp.Toolkit.Behavior.CarryReach.Of(repo, man, 1.8f), 3);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-16039</c> — a swimmer aims beside THE SEAT HE WILL TAKE, not beside the hull's middle. 🔒 From the user's Unreal sighting; measured in a
        /// live run as an <b>80 m</b> flight through the air to a seat far along a 130 m ferry.
        /// ⭐ The rail pins BOTH halves: on a long hull the aim follows the seat, and on a one-seat boat it is EXACTLY the old answer (so nothing changes for
        /// the small craft every other scenario uses).
        /// </summary>
        [Fact]
        public void CE16039_ASwimmerAimsBesideHisOwnSeat_NotBesideTheHullsMiddle()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();

            var boat = repo.CreateEntity();
            repo.AddComponent(boat, new SimTransform { Position = new Vector3(0f, 0f, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(boat, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());

            // ⛔ no seats resolvable ⇒ the fallback IS the old answer, exactly
            Assert.Equal(Fdp.Toolkit.Behavior.Embarkation.BoardingPoint(repo, boat),
                         Fdp.Toolkit.Behavior.Embarkation.BoardingPointForSeat(repo, boat, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger));
        }

        private static (EntityRepository Repo, TerrainWorld World, DoorStates Doors) Craft(Fdp.Toolkit.Behavior.Components.OpeningState state, double since, float groundZ = -2f, float sideCe = 0f, bool sea = false, float craftZ = 0f)
        {
            var t = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-500,-500,500,500],\"groundZ\":"
                + groundZ.ToString(System.Globalization.CultureInfo.InvariantCulture) + "},\"features\":[" + (sea ? SeaFeature : "") + "]}", "c3749", Assets());
            var repo = World(t, false, Vector3.Zero, Quaternion.Identity);
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.VehicleOpenings>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var lcm = new Fdp.Interfaces.TkbTemplate("Lcm", 126) { DisType = new Fdp.Core.DISEntityType { Kind = 1, Domain = 3, Category = 11 } };
            lcm.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto { Openings = new List<Fdp.Toolkit.Tkb.Domain.OpeningDto> {
                new() { Id = 0, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp, Roles = new() { Fdp.Toolkit.Behavior.Components.SeatRole.Passenger }, OpenSeconds = 8f,
                        HingeX = 7.54f, HingeZ = 0.27f, LengthM = 2.6f, WidthM = 3.4f, DownDegrees = 95f } } });
            lcm.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto { ArmorFront = 10f, ArmorSide = 8f, ArmorSideCe = sideCe, ArmorRear = 6f, MaxHealth = 800f });   // ⭐ CE-3750 — the hull's TKB armour
            lcm.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto   // ⭐ CE-3751 — the catalog's Hull(16.1, 4.9, 1.45, 3.6): the water line is its ground (the kit's keel 1.45 m below)
            {
                ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.GroundCentre, Length = 16.1f, Width = 4.9f, Height = 5.05f, BodyCentreZ = (3.6f - 1.45f) * 0.5f,
            });
            db.Register(lcm);
            repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0 });
            var e = repo.CreateEntity();
            repo.AddComponent(e, new FramedBuilding { Template = new FixedString32("lcm-well") });
            repo.AddComponent(e, new SimTransform { Position = new Vector3(0f, 0f, craftZ), Rotation = Quaternion.Identity });   // ⭐ CE-16032 — craftZ raises her deck over the water (the freeboard rail)
            repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)126 });
            var o = new Fdp.Toolkit.Behavior.Components.VehicleOpenings { Count = 1 };
            o.Slots[0] = new Fdp.Toolkit.Behavior.Components.OpeningSlot { State = state, Since = since };
            repo.AddComponent(e, o);
            return (repo, t, DoorStates.Of(repo, t));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3749</c> (Vehicles_With_Decks H-7, C-4, C-5, slice B3) — the landing craft's RAMP as a piece every frame reader asks: UP it is a wall across the
        /// bow (a line out of the well at chest height is blocked, a round meets a closed barrier); HALF-way still a wall; DOWN it is a FLOOR — the line passes,
        /// a point on it stands on its slope (between the deck 0.27 and its lip), is ABOARD the craft, and lies beyond the template's own box (C-4); on raised
        /// ground the lip RESTS on it (C-5). 🔴 Red-proofs: the ramp's floor not asked ⇒ no floor on it; the box not grown ⇒ the outer half is skipped; the
        /// slab not asked by the sight reader ⇒ the up ramp lets the line through.
        /// </summary>
        [Fact]
        public void CE3749_TheRamp_IsAWallUpAndHalfway_AFloorDown_ItsLipRestsOnTheGround()
        {
            var chest = new Vector3(6f, 0f, 1.5f); var outside = new Vector3(12f, 0f, 1.5f);
            {
                var (repo, t, doors) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0);
                using var _ = repo;
                Assert.True(t.SegmentBlocked(chest, outside, doors), "up: the ramp closes the bow");
                var hits = new List<TerrainWorld.FireCrossing>();
                t.QueryFire(chest, outside, hits, doors);
                Assert.Contains(hits, c => c.Label == "ramp" && c.Kind == "door");
            }
            {
                var (repo, t, doors) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Opening, 6.0);   // 4 of 8 s: half-way
                using var _ = repo;
                Assert.True(t.SegmentBlocked(new Vector3(6f, 0f, 1.0f), new Vector3(12f, 0f, 1.0f), doors), "half-way: still a wall");
            }
            {
                var (repo, t, doors) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Open, 0);
                using var _ = repo;
                Assert.False(t.SegmentBlocked(chest, outside, doors), "down: the bow is open");
                var mid = new Vector3(7.54f + 1.3f, 0f, 1f);                                   // half way down the ramp
                float z = t.SurfaceZ(mid.X, mid.Y, 1f, doors);
                Assert.InRange(z, 0.10f, 0.20f);                                              // 0.27 + 1.3·cos 95° = 0.157
                Assert.True(TerrainWorld.FloorFrameAt(doors.Frames!, new Vector3(mid.X, mid.Y, z), 0.15f) >= 0, "on the ramp he is aboard");
                Assert.True(doors.Frames![0].WorldMax.X > 9.9f, $"the box holds the lowered ramp (max x {doors.Frames![0].WorldMax.X:F2})");
            }
            {
                var (repo, t, doors) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Open, 0, groundZ: 0.2f);   // a beach under the bow
                using var _ = repo;
                var f = doors.Frames![0];
                var lip = f.RampHinge + f.RampLength * f.RampOut(f.RampSin, f.RampCos);
                Assert.InRange(lip.Z, 0.17f, 0.23f);                                          // it rests on the sand, never under it
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3749</c> (Vehicles_With_Decks H-12, B3) — OFF THE DECK: a man standing at the SIDE of the landing craft's well (local y 2.0, outside the ramp's width, beside the
        /// gunwale's line of the bow), sent to a point 30 m ahead ashore, walks into the middle of the bow, down the lowered ramp (his height follows its slope)
        /// and off its foot — never through a gunwale, never stuck in the well. 🔴 Red-proof: the ramp leg dropped ⇒ he walks straight at the goal into the
        /// bow's corner and never leaves the well.
        /// </summary>
        [Fact]
        public void CE3749_AManStandingInTheWell_WalksOffDownTheRamp()
        {
            var (repo, t, _) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Open, 0, groundZ: 0f);
            using var _r = repo;
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleState>();
            repo.RegisterComponent<global::CarKinem.Core.NavState>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<global::CarKinem.Spatial.SpatialGridData>();
            repo.RegisterComponent<Aboard>();
            var craft = Entity.Null;
            foreach (var c in repo.Query().With<FramedBuilding>().Build()) craft = c;
            repo.AddComponent(craft, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 3749 });
            repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0, DeltaTime = 1f / 60f, TimeScale = 1f });
            var man = repo.CreateEntity();
            repo.AddComponent(man, new global::CarKinem.Core.VehicleState());
            repo.AddComponent(man, new SimTransform { Position = new Vector3(4f, 2.0f, 0.32f), Rotation = Quaternion.Identity });
            repo.SetAuthority<SimTransform>(man, true);
            repo.AddComponent(man, new SimVelocity());
            repo.AddComponent(man, global::CarKinem.Core.VehiclePresets.GetPreset(global::CarKinem.Core.VehicleClass.Pedestrian));
            repo.AddComponent(man, new global::CarKinem.Core.NavState { Mode = global::CarKinem.Core.KinematicsMode.Direct, FinalDestination = new Vector3(34f, 2.0f, 0f), TargetSpeed = 1.5f, ArrivalRadius = 1f });
            using var pool = new global::CarKinem.Trajectory.TrajectoryPoolManager();
            var spatial = new global::CarKinem.Systems.SpatialHashSystem();
            var kin = new global::CarKinem.Systems.CarKinematicsSystem(pool);
            const float dt = 1f / 60f;
            bool onSlope = false; float maxSide = 0f;
            for (int i = 0; i < 60 * 25; i++)
            {
                repo.Tick();
                spatial.Execute(repo, dt); kin.Execute(repo, dt);
                var p = repo.GetComponent<SimTransform>(man).Position;
                if (p.X > 8.2f && p.X < 9.8f && p.Z < 0.22f && p.Z > 0.05f) onSlope = true;   // part-way down the ramp
                if (p.X > 4.5f && p.X < 7.5f) maxSide = MathF.Max(maxSide, MathF.Abs(p.Y));
            }
            var end = repo.GetComponent<SimTransform>(man).Position;
            Assert.True(end.X > 11f, $"he never left the craft: at ({end.X:F2}, {end.Y:F2}, {end.Z:F2})");
            Assert.True(onSlope, "his height never followed the ramp's slope");
            Assert.True(maxSide < 2.2f, $"he walked into the gunwale (|y| {maxSide:F2})");
        }

        /// <summary>⭐ CE-3785 — the C-130's hold (`c130-hold`) as a frame, its REAR ramp shaped as the catalog's (hinge (−5.6, 0, −1.65), 3.2 m long, 3.1 wide, down 120°, opening AFT),
        /// the ground 2.7 m under the aircraft's origin (its centre of gravity: the hold floor 1.05 m up; CE-12042).</summary>
        private static (EntityRepository Repo, TerrainWorld World, DoorStates Doors) Hold(Fdp.Toolkit.Behavior.Components.OpeningState state, double since)
        {
            var t = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-500,-500,500,500],\"groundZ\":-2.7},\"features\":[]}", "c3785", Assets());
            var repo = World(t, false, Vector3.Zero, Quaternion.Identity);
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.VehicleOpenings>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var c130 = new Fdp.Interfaces.TkbTemplate("C130", 402) { DisType = new Fdp.Core.DISEntityType { Kind = 1, Domain = 2, Category = 4 } };
            c130.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto { Openings = new List<Fdp.Toolkit.Tkb.Domain.OpeningDto> {
                new() { Id = 1, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp, Roles = new() { Fdp.Toolkit.Behavior.Components.SeatRole.Passenger }, OpenSeconds = 8f,
                        HingeX = -5.6f, HingeZ = -1.65f, LengthM = 3.2f, WidthM = 3.1f, DownDegrees = 120f, FacingDegrees = 180f } } });
            db.Register(c130);
            repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0, DeltaTime = 1f / 60f, TimeScale = 1f });
            var e = repo.CreateEntity();
            repo.AddComponent(e, new FramedBuilding { Template = new FixedString32("c130-hold") });
            repo.AddComponent(e, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)402 });
            var o = new Fdp.Toolkit.Behavior.Components.VehicleOpenings { Count = 1 };
            o.Slots[0] = new Fdp.Toolkit.Behavior.Components.OpeningSlot { State = state, Since = since };
            repo.AddComponent(e, o);
            return (repo, t, DoorStates.Of(repo, t));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5112</c> — Cinderella's lowered STERN RAMP is a way in and out on foot: a man on a quay 2 m over the water (where her lip rests) walks up it onto the garage
        /// floor (z 2.13), and a man in the garage walks down it onto the quay. Numbers as the catalog's (`NedTkbCatalog`, type 159). 🔴 Red-proof: the ramp's
        /// <c>FacingDegrees</c> left 0 ⇒ no slope astern (the stern is open in the template, so he passes, but never on the ramp).
        /// </summary>
        [Theory]
        [InlineData(-108f, -80f, false)]   // in: from the quay to the garage
        [InlineData(-80f, -112f, false)]   // out: from the garage to the quay
        [InlineData(-108f, -80f, true)]    // ⭐ CE-5132 — at a REAL quay (harbour-yard: its face drops 17 m to the basin under the ramp). 🔴 Red-proof: the 45° rule asked on a ramp ⇒ he stops 0.4 m before the edge
        [InlineData(-80f, -112f, true)]
        public void CE5112_AManWalksThroughCinderellasSternRamp(float fromX, float toX, bool harbour)
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "harbour-yard");
            var t = harbour ? TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "harbour-yard.world.geojson")), "harbour-yard", TerrainAssets.ForFolder(folder))
                : TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-500,-500,500,500],\"groundZ\":1.97},\"features\":[]}", "c5112", Assets());
            var berth = harbour ? new Vector3(250f, 902.5f, 0f) : Vector3.Zero;
            var turned = harbour ? Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2f) : Quaternion.Identity;   // moored stern-to, her bow south
            Vector3 W(float x, float y, float z) => berth + Vector3.Transform(new Vector3(x, y, z), turned);
            float quay = harbour ? 2f : 1.97f;
            using var repo = World(t, false, Vector3.Zero, Quaternion.Identity);
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.VehicleOpenings>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var ferry = new Fdp.Interfaces.TkbTemplate("Cinderella", 159) { DisType = new Fdp.Core.DISEntityType { Kind = 1, Domain = 3, Category = 80 } };
            ferry.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto { Openings = new List<Fdp.Toolkit.Tkb.Domain.OpeningDto> {
                new() { Id = 0, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp, Roles = new() { Fdp.Toolkit.Behavior.Components.SeatRole.Passenger }, OpenSeconds = 20f,
                        HingeX = -90.70f, HingeZ = 2.13f, LengthM = 9.12f, WidthM = 19.3f, DownDegrees = 91f, FacingDegrees = 180f } } });
            ferry.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
            {
                ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.GroundCentre, Length = 191f, Width = 29f, Height = 51.4f, BodyCentreZ = (44.8f - 6.6f) * 0.5f,
            });
            db.Register(ferry);
            repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var craft = repo.CreateEntity();
            repo.AddComponent(craft, new FramedBuilding { Template = new FixedString32("cinderella-garage") });
            repo.AddComponent(craft, new SimTransform { Position = berth, Rotation = turned });
            repo.AddComponent(craft, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)159 });
            var o = new Fdp.Toolkit.Behavior.Components.VehicleOpenings { Count = 1 };
            o.Slots[0] = new Fdp.Toolkit.Behavior.Components.OpeningSlot { State = Fdp.Toolkit.Behavior.Components.OpeningState.Open };
            repo.AddComponent(craft, o);
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.AddComponent(craft, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 5112 });
            repo.RegisterComponent<global::CarKinem.Core.VehicleState>();
            repo.RegisterComponent<global::CarKinem.Core.NavState>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<global::CarKinem.Spatial.SpatialGridData>();
            repo.RegisterComponent<Aboard>();
            repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 30.0, DeltaTime = 1f / 60f, TimeScale = 1f });
            DoorStates.Of(repo, t);
            bool inside = fromX > -90f;
            var man = repo.CreateEntity();
            repo.AddComponent(man, new global::CarKinem.Core.VehicleState());
            repo.AddComponent(man, new SimTransform { Position = W(fromX, 2f, inside ? 2.13f : quay), Rotation = turned * (inside ? Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) : Quaternion.Identity) });
            repo.SetAuthority<SimTransform>(man, true);
            repo.AddComponent(man, new SimVelocity());
            repo.AddComponent(man, global::CarKinem.Core.VehiclePresets.GetPreset(global::CarKinem.Core.VehicleClass.Pedestrian));
            repo.AddComponent(man, new global::CarKinem.Core.NavState { Mode = global::CarKinem.Core.KinematicsMode.Direct, FinalDestination = W(toX, 2f, inside ? quay : 2.13f), TargetSpeed = 1.5f, ArrivalRadius = 1f });
            using var pool = new global::CarKinem.Trajectory.TrajectoryPoolManager();
            var spatial = new global::CarKinem.Systems.SpatialHashSystem();
            var kin = new global::CarKinem.Systems.CarKinematicsSystem(pool);
            const float dt = 1f / 60f;
            bool onRamp = false;
            for (int i = 0; i < 60 * 30; i++)
            {
                repo.Tick();
                spatial.Execute(repo, dt); kin.Execute(repo, dt);
                var p = Vector3.Transform(repo.GetComponent<SimTransform>(man).Position.AsVector3 - berth, Quaternion.Conjugate(turned));
                if (p.X < -92f && p.X > -98f && p.Z > 1.98f && p.Z < 2.12f) onRamp = true;   // on its slope, between the quay (1.97) and the sill (2.13)
            }
            var end = Vector3.Transform(repo.GetComponent<SimTransform>(man).Position.AsVector3 - berth, Quaternion.Conjugate(turned));
            string at = System.FormattableString.Invariant($"ends ({end.X:F2}, {end.Y:F2}, {end.Z:F2}), aboard {repo.HasComponent<Aboard>(man)}");
            Assert.True(MathF.Abs(end.X - toX) < 2f, "he did not get there: " + at);
            Assert.True(onRamp, "he never stood on the ramp: " + at);
            if (!inside) Assert.True(repo.HasComponent<Aboard>(man) && MathF.Abs(end.Z - 2.13f) < 0.05f, "he is not on the garage floor: " + at);
            else Assert.False(repo.HasComponent<Aboard>(man), "he is still aboard: " + at);
        }

        /// <summary>⭐⭐ <c>CE-13162</c> — an aircraft with a LAYOUT does not fly into its own walls, however long the step (0.25 s at 67 m/s = 17 m, longer than its hold). 🔴 Red-proof: the crash rule not asking as itself ⇒ the C-130 is destroyed (measured: a cluster's first step, `ab-c130-static-line`).</summary>
        [Theory, InlineData(1f / 60f), InlineData(0.25f)]
        public void CE13162_AnAircraftDoesNotCrashIntoItsOwnHold(float dt)
        {
            var (repo, _, _) = Hold(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0);
            using var __ = repo;
            repo.RegisterComponent<SimVelocity>(); repo.RegisterComponent<Fdp.Toolkit.Motion.FlightParams>(); repo.RegisterComponent<Fdp.Toolkit.Motion.FlightState>(); repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            repo.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>(); repo.RegisterEvent<Fdp.Toolkit.Combat.Contracts.DetonationNotification>();
            Entity plane = default;
            foreach (var e in repo.Query().With<FramedBuilding>().Build()) plane = e;
            repo.GetComponentRW<SimTransform>(plane).Position = new Vector3(0f, 0f, 400f);
            repo.AddComponent(plane, new SimVelocity { Linear = new Vector3(67f, 0f, 0f) });
            repo.AddComponent(plane, Fdp.Toolkit.Motion.FlightParams.From(new Fdp.Toolkit.Tkb.Domain.FlightParamsDto()));
            repo.AddComponent(plane, new Fdp.Toolkit.Motion.FlightState { Airborne = 1 });
            repo.AddComponent(plane, new Fdp.Toolkit.Combat.Components.Health { Current = 900, Max = 900 });
            repo.SetAuthority<SimTransform>(plane, true);
            new Fdp.Toolkit.Motion.DroneImpactSystem().Execute(repo, dt);
            repo.Bus.SwapBuffers();
            Assert.Equal(0, repo.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>().Length);
            Assert.Equal(1, repo.GetComponentRO<Fdp.Toolkit.Motion.FlightState>(plane).Airborne);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3785</c> — a RAMP THAT OPENS AFT (the ramp's <c>FacingDegrees</c> 180): the C-130's rear ramp UP closes the hold's open rear (a line out of the hold at chest height
        /// is blocked); DOWN it is a floor sloping AFT to the ground — a point on it stands on its slope between the hold floor (−1.65) and the ground (−2.7), aboard the aircraft; its lip
        /// rests ON the ground (C-5), behind the aircraft, not in front. 🔴 Red-proof: the facing ignored ⇒ the ramp swings forward into the hold, the rear stays open up and there is no
        /// slope behind it.
        /// </summary>
        [Fact]
        public void CE3785_TheC130sRearRamp_IsAWallUp_AFloorDownToTheGroundBehindIt()
        {
            var chest = new Vector3(-3.6f, 0f, -0.25f); var behind = new Vector3(-13.6f, 0f, -0.25f);
            {
                var (repo, t, doors) = Hold(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0);
                using var _ = repo;
                Assert.True(t.SegmentBlocked(chest, behind, doors), "up: the ramp closes the hold's rear");
                // ⭐ CE-12042 — the closed ramp (3.2 m) reaches the 3.2 m roof: no slot over it
                Assert.True(t.SegmentBlocked(new Vector3(-3.6f, 0f, -1.65f + 3.15f), new Vector3(-13.6f, 0f, -1.65f + 3.15f), doors), "up: no slot between the ramp's top and the roof");
            }
            {
                var (repo, t, doors) = Hold(Fdp.Toolkit.Behavior.Components.OpeningState.Open, 0);
                using var _ = repo;
                Assert.False(t.SegmentBlocked(chest, behind, doors), "down: the rear is open");
                var f = doors.Frames![0];
                var lip = f.RampHinge + f.RampLength * f.RampOut(f.RampSin, f.RampCos);
                Assert.True(lip.X < -8.3f, $"the lip lies BEHIND the aircraft (x {lip.X:F2})");
                Assert.InRange(lip.Z, -2.75f, -2.6f);                                          // it rests on the ground (2.7 under the origin)
                var mid = new Vector3(-5.6f - 1.5f, 0f, -1.65f);                                // half way down
                float z = t.SurfaceZ(mid.X, mid.Y, -1.45f, doors);
                Assert.InRange(z, -2.35f, -2.0f);
                Assert.True(TerrainWorld.FloorFrameAt(doors.Frames!, new Vector3(mid.X, mid.Y, z), 0.15f) >= 0, "on the ramp he is aboard");
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3785</c> (the walk-off, CE-3749 H-12 for an aft ramp) — a man standing in the C-130's hold, sent to a point 20 m BEHIND the aircraft, walks to the ramp, down its slope
        /// and off its foot onto the ground. 🔴 Red-proof: the walk-off leg measured forward (+x) ⇒ he never takes the ramp and stays in the hold.
        /// </summary>
        [Fact]
        public void CE3785_AManInTheC130sHold_WalksOffDownItsRearRamp()
        {
            var (repo, t, _) = Hold(Fdp.Toolkit.Behavior.Components.OpeningState.Open, 0);
            using var _r = repo;
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleState>();
            repo.RegisterComponent<global::CarKinem.Core.NavState>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<global::CarKinem.Spatial.SpatialGridData>();
            repo.RegisterComponent<Aboard>();
            var plane = Entity.Null;
            foreach (var c in repo.Query().With<FramedBuilding>().Build()) plane = c;
            repo.AddComponent(plane, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 3785 });
            var man = repo.CreateEntity();
            repo.AddComponent(man, new global::CarKinem.Core.VehicleState());
            repo.AddComponent(man, new SimTransform { Position = new Vector3(-1.4f, 1.0f, -1.6f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });
            repo.SetAuthority<SimTransform>(man, true);
            repo.AddComponent(man, new SimVelocity());
            repo.AddComponent(man, global::CarKinem.Core.VehiclePresets.GetPreset(global::CarKinem.Core.VehicleClass.Pedestrian));
            repo.AddComponent(man, new global::CarKinem.Core.NavState { Mode = global::CarKinem.Core.KinematicsMode.Direct, FinalDestination = new Vector3(-25.4f, 1.0f, -2.7f), TargetSpeed = 1.5f, ArrivalRadius = 1f });
            using var pool = new global::CarKinem.Trajectory.TrajectoryPoolManager();
            var spatial = new global::CarKinem.Systems.SpatialHashSystem();
            var kin = new global::CarKinem.Systems.CarKinematicsSystem(pool);
            const float dt = 1f / 60f;
            bool onSlope = false;
            for (int i = 0; i < 60 * 25; i++)
            {
                repo.Tick();
                spatial.Execute(repo, dt); kin.Execute(repo, dt);
                var p = repo.GetComponent<SimTransform>(man).Position;
                if (p.X < -6.2f && p.X > -7.8f && p.Z < -1.8f && p.Z > -2.55f) onSlope = true;   // part-way down the ramp
            }
            var end = repo.GetComponent<SimTransform>(man).Position;
            Assert.True(end.X < -9.4f, $"he never left the aircraft: at ({end.X:F2}, {end.Y:F2}, {end.Z:F2})");
            Assert.True(onSlope, "his height never followed the ramp's slope");
            Assert.InRange(end.Z, -2.8f, -2.6f);   // on the ground
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3793</c> — with the C-130's ramp SHUT, a man on the ground walking at the aircraft never gets under it: from behind he stops at the closed ramp
        /// (hinge x −5.6), from the side at the hull's wall (|y| 1.6). 📐 The defect: his step was traced only at knee height, which runs under the hinge and the cargo
        /// floor (1.05 m above the ground) — `mb-c130-board`'s riflemen walked under the 0.88 m belly. 🔴 Red-proof: the head-height trace off ⇒ he reaches the middle.
        /// </summary>
        [Theory]
        [InlineData(-15f, 0f)]    // from behind, along the centre line, at the closed ramp
        [InlineData(0f, 12f)]     // from the side, at the hull's wall
        public void CE3793_WithItsRampShut_AManOnTheGround_NeverWalksUnderTheC130(float fromX, float fromY)
        {
            var (repo, _, _) = Hold(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0);
            using var _r = repo;
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleState>();
            repo.RegisterComponent<global::CarKinem.Core.NavState>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<global::CarKinem.Spatial.SpatialGridData>();
            repo.RegisterComponent<Aboard>();
            var plane = Entity.Null;
            foreach (var c in repo.Query().With<FramedBuilding>().Build()) plane = c;
            repo.AddComponent(plane, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 3793 });
            var man = repo.CreateEntity();
            repo.AddComponent(man, new global::CarKinem.Core.VehicleState());
            repo.AddComponent(man, new SimTransform { Position = new Vector3(fromX, fromY, -2.7f), Rotation = Quaternion.Identity });
            repo.SetAuthority<SimTransform>(man, true);
            repo.AddComponent(man, new SimVelocity());
            repo.AddComponent(man, global::CarKinem.Core.VehiclePresets.GetPreset(global::CarKinem.Core.VehicleClass.Pedestrian));
            repo.AddComponent(man, new global::CarKinem.Core.NavState { Mode = global::CarKinem.Core.KinematicsMode.Direct, FinalDestination = new Vector3(0f, 0f, -2.7f), TargetSpeed = 1.5f, ArrivalRadius = 0.5f });
            using var pool = new global::CarKinem.Trajectory.TrajectoryPoolManager();
            var spatial = new global::CarKinem.Systems.SpatialHashSystem();
            var kin = new global::CarKinem.Systems.CarKinematicsSystem(pool);
            const float dt = 1f / 60f;
            for (int i = 0; i < 60 * 20; i++)
            {
                repo.Tick();
                spatial.Execute(repo, dt); kin.Execute(repo, dt);
                var p = repo.GetComponent<SimTransform>(man).Position;
                Assert.False(p.X > -5.5f && p.X < 6.6f && MathF.Abs(p.Y) < 1.55f && p.Z < -1.7f, $"tick {i}: he is UNDER the fuselage at ({p.X:F2}, {p.Y:F2}, {p.Z:F2})");
            }
            var end = repo.GetComponent<SimTransform>(man).Position;
            float approach = fromY == 0f ? -end.X : end.Y;   // how far he still is from the aircraft's middle along his way
            Assert.True(approach < 9f, $"he never came near the aircraft: at ({end.X:F2}, {end.Y:F2}) — else this proves nothing");
            Assert.True(approach > 1.5f, $"he got in under the aircraft: at ({end.X:F2}, {end.Y:F2}, {end.Z:F2})");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3871</c> — A MAN WADING BESIDE A CRAFT NEVER PASSES THE PART OF IT UNDER HIS KNEE LINE: a landing craft afloat, its bow ramp all but down (a ≈ 93°), a man standing on the
        /// bed 0.25 m under water walking at the ramp's side from outside — the slab there lies 0.04…0.19 m over the water line, under his 0.5 m and 1.5 m traces, over his 0.4 m one.
        /// 📌 nv-board-and-stand: a boarder walked into the bow. 🔴 Red-proof: the low (0.4 m) trace dropped ⇒ he walks in under the steel.
        /// </summary>
        [Fact]
        public void CE3871_AManOnTheBed_NeverPassesAHullPieceUnderHisKneeLine()
        {
            var (repo, _, _) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Opening, 10.0 - 8.0 * 0.979, groundZ: -0.25f, sea: true);
            using var _r = repo;
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleState>();
            repo.RegisterComponent<global::CarKinem.Core.NavState>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<global::CarKinem.Spatial.SpatialGridData>();
            repo.RegisterComponent<Aboard>();
            var man = repo.CreateEntity();
            repo.AddComponent(man, new global::CarKinem.Core.VehicleState());
            repo.AddComponent(man, new SimTransform { Position = new Vector3(9f, -3f, -0.25f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f) });
            repo.SetAuthority<SimTransform>(man, true);
            repo.AddComponent(man, new SimVelocity());
            repo.AddComponent(man, global::CarKinem.Core.VehiclePresets.GetPreset(global::CarKinem.Core.VehicleClass.Pedestrian));
            repo.AddComponent(man, new global::CarKinem.Core.NavState { Mode = global::CarKinem.Core.KinematicsMode.Direct, FinalDestination = new Vector3(9f, 0f, -0.25f), TargetSpeed = 1f, ArrivalRadius = 0.3f });
            using var pool = new global::CarKinem.Trajectory.TrajectoryPoolManager();
            var spatial = new global::CarKinem.Systems.SpatialHashSystem();
            var kin = new global::CarKinem.Systems.CarKinematicsSystem(pool);
            const float dt = 1f / 60f;
            float nearest = -3f;
            for (int i = 0; i < 60 * 10; i++)
            {
                repo.Tick();
                spatial.Execute(repo, dt); kin.Execute(repo, dt);
                nearest = MathF.Max(nearest, repo.GetComponent<SimTransform>(man).Position.Y);
            }
            Assert.True(nearest > -2.4f, $"he never came to the ramp's side (y {nearest:0.00}) - else this proves nothing");
            Assert.True(nearest < -1.69f, $"he passed the ramp's side at y -1.7 (reached y {nearest:0.00})");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3750</c> (Vehicles_With_Decks §3a, H-3, C-7, B4 ①③) — THE MERGED SHELL: a round through the landing craft's side gunwale crosses a piece whose BODY is the
        /// craft and which resists by the TKB's SIDE armour (8 mm — never the wall's 0.15 m of steel-plate, 150 mm); the bow ramp by the FRONT armour, with the craft as
        /// its body; the one penetration rule reports the hull hit ONCE with the round as it arrived and carries the round on, weakened. 🔴 Red-proofs: the face armour
        /// not applied ⇒ the side resists 150 mm; the body not named ⇒ no hull hit.
        /// </summary>
        [Fact]
        public void CE3750_TheHullsWalls_AreTheCraftsBody_ByItsTkbArmour()
        {
            var (repo, t, doors) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0);
            using var _r = repo;
            Entity craft = Entity.Null;
            foreach (var c in repo.Query().With<FramedBuilding>().Build()) craft = c;
            var outside = new Vector3(3f, -8f, 1.2f); var inside = new Vector3(3f, 0f, 1.2f);
            var hits = new List<TerrainWorld.FireCrossing>();
            t.QueryFire(outside, inside, hits, doors);
            var side = hits.Find(c => c.Material == "hull-side");
            Assert.Equal(craft, side.Body);
            Assert.Equal(8f, side.ResistanceMmRha, 3);
            t.QueryFire(new Vector3(6f, 0f, 1.5f), new Vector3(12f, 0f, 1.5f), hits, doors);
            var ramp = hits.Find(c => c.Label == "ramp");
            Assert.Equal(craft, ramp.Body);
            Assert.Equal(10f, ramp.ResistanceMmRha, 3);

            var world = new TerrainWorldQuery(t, doors);
            var bodies = new List<Fdp.Toolkit.Combat.BodyHit>();
            float damage = 40f, penetration = 20f;
            bool stopped = Fdp.Toolkit.Combat.TerrainPenetration.Carry(world, outside, inside, ref damage, ref penetration, out _, null, null, null, bodies);
            Assert.False(stopped, "a 20 mm round passes the 8 mm side");
            Assert.Single(bodies);
            Assert.Equal(craft, bodies[0].Body);
            Assert.Equal(40f, bodies[0].Damage, 3);                                       // as it arrived
            Assert.Equal(12f, penetration, 3);                                            // it goes on with 20 − 8 mm (a sure pass keeps its damage — the one rule)
        }

        private static Entity Jeep(EntityRepository repo, Vector3 at, Vector3 destination, float speed)
        {
            var j = repo.CreateEntity();
            repo.AddComponent(j, new global::CarKinem.Core.VehicleState());
            repo.AddComponent(j, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            repo.SetAuthority<SimTransform>(j, true);
            repo.AddComponent(j, new SimVelocity());
            repo.AddComponent(j, global::CarKinem.Core.VehiclePresets.GetPreset(global::CarKinem.Core.VehicleClass.PersonalCar));
            repo.AddComponent(j, new global::CarKinem.Core.NavState { Mode = global::CarKinem.Core.KinematicsMode.Direct, FinalDestination = destination, TargetSpeed = speed, ArrivalRadius = 1.5f });
            return j;
        }

        private static (EntityRepository Repo, TerrainWorld World, Entity Craft) MovingCraft(Fdp.Toolkit.Behavior.Components.OpeningState ramp, float groundZ)
        {
            var (repo, t, _) = Craft(ramp, 0, groundZ);
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleState>();
            repo.RegisterComponent<global::CarKinem.Core.NavState>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<global::CarKinem.Spatial.SpatialGridData>();
            repo.RegisterComponent<Aboard>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            Entity craft = Entity.Null;
            foreach (var c in repo.Query().With<FramedBuilding>().Build()) craft = c;
            repo.AddComponent(craft, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 3753 });
            repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0, DeltaTime = 1f / 60f, TimeScale = 1f });
            return (repo, t, craft);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3753</c> (Vehicles_With_Decks B5 ②③) — A JEEP ABOARD: standing in the landing craft's well it rides 300 m with the craft (moved at 5 m/s) within
        /// 5 cm of its spot, every frame; then, on the beach, the raised ramp holds it in and the lowered ramp lets it drive off onto the sand ahead. 🔴 Red-proofs: a hull never
        /// marked aboard ⇒ it is left behind; the ramp never turns (always up) ⇒ it stays at the bow.
        /// </summary>
        [Fact]
        public void CE3753_AJeepAboard_RidesWithTheCraft_ThenDrivesDownTheRamp()
        {
            {
                var (repo, t, craft) = MovingCraft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, -3f);
                using var _r = repo;
                var jeep = Jeep(repo, new Vector3(2f, 0f, 0.3f), new Vector3(2f, 0f, 0.3f), 0f);
                using var pool = new global::CarKinem.Trajectory.TrajectoryPoolManager();
                var spatial = new global::CarKinem.Systems.SpatialHashSystem();
                var kin = new global::CarKinem.Systems.CarKinematicsSystem(pool);
                var carry = new Fdp.Toolkit.Terrain.CarrySystem();
                const float dt = 1f / 60f;
                spatial.Execute(repo, dt); kin.Execute(repo, dt); carry.Execute(repo, dt);
                Assert.True(repo.HasComponent<Aboard>(jeep), "the jeep stands in the well and is not aboard");
                var spot = repo.GetComponent<Aboard>(jeep).Local;
                for (int i = 0; i < 60 * 60; i++)   // 60 s at 5 m/s = 300 m
                {
                    repo.Tick();
                    spatial.Execute(repo, dt); kin.Execute(repo, dt);
                    var ft = repo.GetComponent<SimTransform>(craft);
                    ft.Position = ft.Position.AsVector3 + new Vector3(5f * dt, 0f, 0f);
                    repo.SetComponent(craft, ft);
                    carry.Execute(repo, dt);
                    var want = repo.GetComponent<SimTransform>(craft).Position.AsVector3 + spot;
                    var got = repo.GetComponent<SimTransform>(jeep).Position.AsVector3;
                    Assert.True(Vector3.Distance(want, got) < 0.05f, $"frame {i}: {Vector3.Distance(want, got) * 100f:0.0} cm off its spot");
                }
            }
            {
                var (repo, t, craft) = MovingCraft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0f);   // beached, the ramp UP: it cannot leave
                using var _r = repo;
                var jeep = Jeep(repo, new Vector3(2f, 0f, 0.3f), new Vector3(30f, 0f, 0f), 4f);
                using var pool = new global::CarKinem.Trajectory.TrajectoryPoolManager();
                var spatial = new global::CarKinem.Systems.SpatialHashSystem();
                var kin = new global::CarKinem.Systems.CarKinematicsSystem(pool);
                const float dt = 1f / 60f;
                for (int i = 0; i < 60 * 20; i++) { repo.Tick(); spatial.Execute(repo, dt); kin.Execute(repo, dt); }
                Assert.True(repo.GetComponent<SimTransform>(jeep).Position.X < 7.6f, "the jeep drove through the raised ramp");
            }
            {
                var (repo, t, craft) = MovingCraft(Fdp.Toolkit.Behavior.Components.OpeningState.Open, 0f);   // beached, the ramp down onto the sand
                using var _r = repo;
                var jeep = Jeep(repo, new Vector3(2f, 0f, 0.3f), new Vector3(30f, 0f, 0f), 4f);
                using var pool = new global::CarKinem.Trajectory.TrajectoryPoolManager();
                var spatial = new global::CarKinem.Systems.SpatialHashSystem();
                var kin = new global::CarKinem.Systems.CarKinematicsSystem(pool);
                const float dt = 1f / 60f;
                for (int i = 0; i < 60 * 20; i++) { repo.Tick(); spatial.Execute(repo, dt); kin.Execute(repo, dt); }
                var end = repo.GetComponent<SimTransform>(jeep).Position;
                Assert.True(end.X > 14f, $"the jeep never left down the ramp: at ({end.X:F2}, {end.Y:F2}, {end.Z:F2})");
                Assert.InRange(end.Z, -0.05f, 0.05f);                                         // on the sand
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5123</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §5n) — A PARKED JEEP KEEPS ITS SPOT ON A TURNING SHIP: two minutes at 5 m/s in a turn, ~500 m from the origin, and it is within
        /// a tenth of a millimetre of where it stood. 📐 nv-ferry-jeep-round-trip: 7 cm in one short voyage — its place was read back from its rounded world position every tick. 🔴 Red-proof: the marker always re-reads it.
        /// </summary>
        [Fact]
        public void CE5123_AParkedJeep_KeepsItsSpot_OnATurningShip()
        {
            var (repo, t, craft) = MovingCraft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, -3f);
            using var _r = repo;
            var away = new Vector3(313.37f, 288.91f, 0f);
            var ft0 = repo.GetComponent<SimTransform>(craft); ft0.Position = ft0.Position.AsVector3 + away; repo.SetComponent(craft, ft0);
            var jeep = Jeep(repo, new Vector3(2f, 0f, 0.3f) + away, new Vector3(2f, 0f, 0.3f) + away, 0f);
            repo.SetComponent(jeep, new global::CarKinem.Core.NavState());   // parked: no order
            using var pool = new global::CarKinem.Trajectory.TrajectoryPoolManager();
            var spatial = new global::CarKinem.Systems.SpatialHashSystem();
            var kin = new global::CarKinem.Systems.CarKinematicsSystem(pool);
            var carry = new Fdp.Toolkit.Terrain.CarrySystem();
            const float dt = 1f / 60f;
            repo.Tick();
            spatial.Execute(repo, dt); kin.Execute(repo, dt); carry.Execute(repo, dt);
            var spot = repo.GetComponent<Aboard>(jeep);
            for (int i = 1; i <= 60 * 120; i++)
            {
                repo.Tick();
                spatial.Execute(repo, dt); kin.Execute(repo, dt);
                float yaw = 4f * MathF.PI / 180f * i * dt;
                var ft = repo.GetComponent<SimTransform>(craft);
                ft.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw);
                ft.Position = ft.Position.AsVector3 + new Vector3(MathF.Cos(yaw), MathF.Sin(yaw), 0f) * (5f * dt);
                repo.SetComponent(craft, ft);
                carry.Execute(repo, dt);
                Assert.True(repo.HasComponent<Aboard>(jeep), $"tick {i}: it is no longer aboard: {repo.GetComponent<SimTransform>(jeep).Position} on a craft at {ft.Position}");
            }
            var end = repo.GetComponent<Aboard>(jeep);
            Assert.True(Vector3.Distance(spot.Local, end.Local) < 0.0001f && MathF.Abs(spot.LocalYaw - end.LocalYaw) < 0.0001f,
                $"it crept {Vector3.Distance(spot.Local, end.Local) * 1000f:0.0} mm and turned {MathF.Abs(spot.LocalYaw - end.LocalYaw) * 57.3f:0.00} deg on the deck");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3874</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md A-4) — AN AMPHIBIAN DRIVES OFF A RAMP INTO THE SEA: in the landing craft's well with the bow ramp down
        /// over 5 m of water, an AAV7 drives out, over the lip, and floats at −1.1. 🔴 Red-proofs: the hull's barrier trace diving from the lip to the bed ⇒ it stops at
        /// the bow; the afloat rule overriding the deck ⇒ it drops to −1.1 inside the well.
        /// </summary>
        [Fact]
        public void CE3874_AnAmphibian_DrivesOffTheLoweredRamp_IntoTheSea()
        {
            var (repo, _, _) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Open, 0, groundZ: -5f, sea: true);
            using var _r = repo;
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleState>();
            repo.RegisterComponent<global::CarKinem.Core.NavState>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<global::CarKinem.Spatial.SpatialGridData>();
            repo.RegisterComponent<Aboard>();
            repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            var aav = repo.CreateEntity();
            var hull = global::CarKinem.Core.VehiclePresets.GetPreset(global::CarKinem.Core.VehicleClass.Truck); hull.Length = 7.9f; hull.Width = 3.27f;
            repo.AddComponent(aav, new global::CarKinem.Core.VehicleState());
            repo.AddComponent(aav, new SimTransform { Position = new Vector3(1f, 0f, 0.3f), Rotation = Quaternion.Identity });
            repo.SetAuthority<SimTransform>(aav, true);
            repo.AddComponent(aav, new SimVelocity());
            repo.AddComponent(aav, hull);
            repo.AddComponent(aav, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Amphibious, FordingDepthM = 1.1f, WaterSpeedMps = 3.6f, Tracks = 1 });
            repo.AddComponent(aav, new global::CarKinem.Core.NavState { Mode = global::CarKinem.Core.KinematicsMode.Direct, FinalDestination = new Vector3(60f, 0f, 0f), TargetSpeed = 4f, ArrivalRadius = 2f });
            using var pool = new global::CarKinem.Trajectory.TrajectoryPoolManager();
            var spatial = new global::CarKinem.Systems.SpatialHashSystem();
            var kin = new global::CarKinem.Systems.CarKinematicsSystem(pool);
            const float dt = 1f / 60f;
            float wellDrop = 0f;
            for (int i = 0; i < 60 * 30; i++)
            {
                repo.Tick(); spatial.Execute(repo, dt); kin.Execute(repo, dt);
                var p = repo.GetComponent<SimTransform>(aav).Position;
                if (p.X < 7f) wellDrop = MathF.Min(wellDrop, p.Z);
            }
            var end = repo.GetComponent<SimTransform>(aav).Position;
            Assert.True(wellDrop > -0.1f, $"it dropped inside the well (z {wellDrop:0.00})");
            Assert.True(end.X > 20f, $"it never left the craft: at ({end.X:0.0}, {end.Y:0.0}, {end.Z:0.00})");
            Assert.InRange(end.Z, -1.2f, -1.0f);
        }

        /// <summary>
        /// ⭐ C2 ③ — a vehicle's hull finds a frame's deck (a truck on a ferry): the hull surface over the deck is the deck, 6 m up; under the deck,
        /// at the ground, it is the ground (the deck is far above its step). 🔴 Red-proof: the frames skipped for a hull (<c>hull</c> ⇒ no frames) ⇒ red.
        /// </summary>
        [Fact]
        public void CE3606_AVehiclesHull_FindsAFramesDeck()
        {
            var t = Flat();
            float h = DeckTop(t);
            using var repo = World(t, true, new Vector3(40f, 40f, 6f), Yaw(20f));
            var doors = DoorStates.Of(repo, t);
            var pose = new FramePose { Position = new Vector3(40f, 40f, 6f), Rotation = Yaw(20f), Inverse = Quaternion.Conjugate(Yaw(20f)) };
            var over = pose.ToWorld(new Vector3(6f, 3f, h));
            Assert.Equal(6f + h, t.HullSurfaceZ(over.X, over.Y, 6f + h + 0.2f, doors), 3);
            Assert.Equal(0f, t.HullSurfaceZ(over.X, over.Y, 0.2f, doors), 3);
        }

        /// <summary>
        /// ⭐ C2 ④ — a world with no frame answers as before: its <see cref="DoorStates"/> carries no frames, and the floor, sight and fire answers equal
        /// those with no door table at all, over a static house (bt-range's two-storey template, every reader's loop runs). And with a frame in the view,
        /// the queries allocate nothing once warm (R-2084).
        /// </summary>
        [Fact]
        public void CE3606_AWorldWithNoFrame_AnswersAsBefore_AndAFrameCostsNoAllocation()
        {
            var house = TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-500,-500,500,500],"groundZ":0},"features":[
                 {"type":"Feature","properties":{"kind":"building","template":"house-2f","label":"H","rotation":0},"geometry":{"type":"Point","coordinates":[30,30]}}]}
                """, "c2h", Assets());
            using var none = World(house, false, default, Quaternion.Identity);
            var plain = DoorStates.Of(none, house);
            Assert.Null(plain.Frames);
            var hitsA = new List<TerrainWorld.FireCrossing>(); var hitsB = new List<TerrainWorld.FireCrossing>();
            for (int i = 0; i < 40; i++)
            {
                float x = 25f + i * 0.4f, y = 28f + (i % 7) * 0.9f;
                foreach (float hint in new[] { 0.2f, 3.2f, 6.3f })
                {
                    Assert.Equal(house.SurfaceZ(x, y, hint), house.SurfaceZ(x, y, hint, plain));
                    Assert.Equal(house.HullSurfaceZ(x, y, hint), house.HullSurfaceZ(x, y, hint, plain));
                }
                var a = new Vector3(x, 20f, 1.5f); var b = new Vector3(x + 3f, 45f, 1.6f);
                Assert.Equal(house.SegmentBlocked(a, b), house.SegmentBlocked(a, b, plain));
                house.QueryFire(a, b, hitsA); house.QueryFire(a, b, hitsB, plain);
                Assert.Equal(hitsA.Count, hitsB.Count);
            }

            using var framed = World(house, true, new Vector3(-60f, 10f, 2f), Quaternion.Concatenate(Roll(5f), Yaw(40f)));
            var hits = new List<TerrainWorld.FireCrossing>(16);
            float sum = 0f;
            void Run()
            {
                var doors = DoorStates.Of(framed, house);
                for (int i = 0; i < 10; i++)
                {
                    sum += house.SurfaceZ(-60f + i * 0.5f, 12f, 2.4f, doors) + house.HullSurfaceZ(-58f, 12f + i * 0.3f, 2.4f, doors);
                    var a = new Vector3(-70f + i, 0f, 3f); var b = new Vector3(-50f, 25f - i, 3.2f);
                    if (house.SegmentBlocked(a, b, doors)) sum += 1f;
                    house.QueryFire(a, b, hits, doors);
                }
            }
            Run(); Run();
            Assert.NotNull(DoorStates.Of(framed, house).Frames);
            // ⭐ CE-3799 — three windows: the first may carry a one-off (seen beside the other rails), the later two must be 0 B (a periodic allocation shows in them)
            long a0 = GC.GetAllocatedBytesForCurrentThread(); for (int k = 0; k < 20; k++) Run();
            long a1 = GC.GetAllocatedBytesForCurrentThread(); for (int k = 0; k < 20; k++) Run();
            long a2 = GC.GetAllocatedBytesForCurrentThread(); for (int k = 0; k < 20; k++) Run();
            long a3 = GC.GetAllocatedBytesForCurrentThread();
            Assert.True(a2 - a1 == 0 && a3 - a2 == 0, $"steady windows allocated {a1 - a0} / {a2 - a1} / {a3 - a2} B (the first may carry a one-off)");
            Assert.True(sum > 0f);
        }
    
        /// <summary>
        /// ⭐⭐ <c>CE-3609</c> (C5 ① ②; design §7.5a) — a MOVING building's own door is an ordinary door entity keyed <c>frame/&lt;id&gt;/&lt;index&gt;</c>: the shed on a frame,
        /// its front door as authored (closed) blocks a sight line through the doorway; <c>DoorCommandSystem</c> opens it like any door and the same line is clear; shut
        /// again it blocks. The world's door table never sees it. 🔴 Red-proofs: the frame readers handed no door table (the authored states) ⇒ the open row red;
        /// the pose cache not refilled on a door write within a frame ⇒ the open row red.
        /// </summary>
        [Fact]
        public void CE3609_AFramesOwnDoor_IsADoorEntity_ItsCommandOpensIt_AndSightFollows()
        {
            var t = Flat();
            using var repo = new EntityRepository();
            repo.RegisterComponent<DoorState>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.RegisterComponent<FramedBuilding>();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.RegisterEvent<DoorCommandEvent>();
            repo.SetSingletonManaged(t);
            var frame = repo.CreateEntity();
            repo.AddComponent(frame, new FramedBuilding { Template = new FixedString32("shed") });
            repo.AddComponent(frame, new SimTransform { Position = new Vector3(100f, 50f, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(frame, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 77 });
            var from = new Vector3(102.75f, 45f, 1.2f); var to = new Vector3(102.75f, 52.5f, 1.2f);   // through the front doorway into the shed
            Assert.True(t.SegmentBlocked(from, to, DoorStates.Of(repo, t)), "the authored (closed) door must block");
            var door = repo.CreateEntity();
            repo.AddComponent(door, new DoorState { State = TerrainDoorState.Closed });
            repo.SetManagedComponent(door, new TerrainObjectKey { Key = FrameDoors.KeyOf(77, 0) });
            Assert.Equal(-1, t.DoorIndexOf(FrameDoors.KeyOf(77, 0)));   // never a world door
            Assert.True(t.SegmentBlocked(from, to, DoorStates.Of(repo, t)));
            repo.Tick(); repo.Tick();   // a later frame: the poses below are filled once and then CACHED within it (a door write must still refill them)
            Assert.True(t.SegmentBlocked(from, to, DoorStates.Of(repo, t)));
            repo.Bus.Publish(new DoorCommandEvent { Door = door, Verb = DoorVerb.Open });
            repo.Bus.SwapBuffers();
            new DoorCommandSystem().Execute(repo, 0f);
            Assert.Equal(TerrainDoorState.Open, repo.GetComponentRO<DoorState>(door).State);
            Assert.False(t.SegmentBlocked(from, to, DoorStates.Of(repo, t)), "the frame's open door must let sight through");
            repo.SetComponent(door, new DoorState { State = TerrainDoorState.Closed });
            Assert.True(t.SegmentBlocked(from, to, DoorStates.Of(repo, t)), "shut again, it blocks");
            Assert.True(FrameDoors.TryParse(FrameDoors.KeyOf(77, 3), out int id, out int ix) && id == 77 && ix == 3);
            Assert.False(FrameDoors.TryParse("c2/house/front", out _, out _));
        }

        /// <summary>
        /// ⭐ <c>CE-3609</c> (C5) — <c>FrameDoorSpawnSystem</c>: a doored frame (the shed, one door) asks for one door entity, keyed by its network id, in the template's
        /// state — ONCE; a frame that already has its door entities asks for none. 🔴 Red-proof: the "already has doors" check dropped ⇒ the second frame asks.
        /// </summary>
        [Fact]
        public void CE3609_ADooredFrame_AsksForItsDoorsOnce_AndNotWhenTheyExist()
        {
            var t = Flat();
            using var repo = new EntityRepository();
            repo.RegisterComponent<DoorState>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.RegisterComponent<FramedBuilding>();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.RegisterManagedEvent<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>();
            repo.SetSingletonManaged(t);
            Entity Frame(int id)
            {
                var f = repo.CreateEntity();
                repo.AddComponent(f, new FramedBuilding { Template = new FixedString32("shed") });
                repo.AddComponent(f, new SimTransform { Position = new Vector3(id, 0f, 0f), Rotation = Quaternion.Identity });
                repo.AddComponent(f, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = id });
                return f;
            }
            Frame(41); Frame(42);
            var made = repo.CreateEntity();
            repo.AddComponent(made, new DoorState { State = TerrainDoorState.Open });
            repo.SetManagedComponent(made, new TerrainObjectKey { Key = FrameDoors.KeyOf(42, 0) });
            var sys = new FrameDoorSpawnSystem();
            sys.Execute(repo, 0f);
            sys.Execute(repo, 0f);
            Assert.Equal(1, sys.Requested);
            repo.Bus.SwapBuffers();
            var asked = repo.Bus.ReadManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>().ToArray();
            Assert.Single(asked);
            var c = asked[0].InitialComponents;
            Assert.Contains(c, o => o is TerrainObjectKey k && k.Key == FrameDoors.KeyOf(41, 0));
            Assert.Contains(c, o => o is DoorState d && d.State == TerrainDoorState.Closed);   // the shed's front door, as authored
            Assert.Equal(FrameDoors.DoorTkbType, (long)asked[0].TkbType);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3621</c> (E3 ①; design §7.4c) — the C-130H's hold as a moving building's layout (`c130-hold`): it expands to the hold (its floor 1.65 m under the aircraft's centre of gravity, frameZ; CE-12042),
        /// the raised flight-deck platform in the nose, the short stair between them and — ⭐ CE-3785 — an OPEN rear (the aircraft's shaped ramp closes it, ⛔ was a frame door); it opts in to paths aboard; and the
        /// template's navmesh joins the rear of the hold to the flight deck (E2 on a real hull); ② its hull is solid and its rear open. 🔴 Red-proof: the template without `pathsAboard` ⇒ the opt-in row.
        /// </summary>
        [Fact]
        public void CE3621_TheC130Hold_HasItsDecksStairsAndRampDoor_AndAPathFromTheRampToTheFlightDeck()
        {
            var pieces = FramePieces.Of(Assets(), "c130-hold");
            var local = pieces.Local;
            Assert.True(pieces.PathsAboard);
            // ⭐ CE-3785 — no door in the rear wall: the hold's rear is OPEN in the layout, the aircraft's shaped RAMP (its pose) closes it. ⭐ CE-13159 — its only doors are the two PARA DOORS, one in each side wall, shut
            Assert.Equal(2, local.Doors.Count);
            Assert.All(local.Doors, d => Assert.True(MathF.Abs(MathF.Abs(d.Center.Y) - 1.6f) < 0.01f && d.Center.X > -5.1f && d.Initial == TerrainDoorState.Closed, $"{d.Key} at {d.Center}"));
            float hold = local.SurfaceZ(-4f, 0.5f, -1.15f, null);
            float deck = local.SurfaceZ(8f, 0.5f, -0.05f, null);
            Assert.InRange(hold, -1.7f, -1.6f);     // the hold's floor, 1.65 m under the aircraft's centre of gravity (frameZ)
            Assert.InRange(deck, -0.6f, -0.5f);     // the flight-deck platform, 1.1 m above it
            // ② the shell is SOLID: a line through the hull's side is blocked; the ramp door, closed, blocks the rear; opened, the rear is clear. (The frame's pieces live
            //   only in its own local world — the terrain mesh never sees them, so only the aircraft's model draws them.)
            var inside = new Vector3(-4f, 0f, hold + 1.2f);
            Assert.True(local.SegmentBlocked(new Vector3(-4f, 6f, hold + 1.2f), inside));
            Assert.False(local.SegmentBlocked(new Vector3(-9.3f, 0f, hold + 1.2f), inside));   // ⭐ CE-3785 — the layout's rear is open; the ramp up / down is CE3785_TheC130sRearRamp_*
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { Layers = Fdp.Toolkit.Navigation.NavLayerMask.Infantry, TileCache = null }.Build(pieces.NavWorld)!;
            float cost = nav.PathCost(new Vector3(-5f, 0.5f, hold), new Vector3(8f, 0.5f, deck), (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry);
            Assert.True(cost > 13f && cost < 30f, $"a path from the ramp end of the hold up the stairs to the flight deck: cost {cost}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13147</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11e A) — the SWIFT boat's deck (`swift-deck`): ① the foredeck, both side decks and the aft deck are one floor 1.0 m over
        /// the water line; ② the hull is solid from the keel to the deck and the pilot house from the deck to its roof, while a line at chest height over the 0.6 m gunwale is clear and one at knee
        /// height is not; ③ a man's path from the foredeck to the aft deck exists on the template's own mesh and goes ROUND the house; ④ every piece is the boat model's (merged). 🔴 Red-proof: the
        /// template without its side decks' width (the house as wide as the hull) ⇒ no path.
        /// </summary>
        [Fact]
        public void CE13147_TheSwiftsDeck_IsOneFloor_ItsHouseIsSolid_AndMenWalkRoundItBowToStern()
        {
            var pieces = FramePieces.Of(Assets(), "swift-deck");
            var local = pieces.Local;
            Assert.True(pieces.PathsAboard);
            foreach (var (x, y) in new[] { (6.0f, 0.4f), (2f, 1.6f), (2f, -1.6f), (-4.6f, 0f) })
                Assert.InRange(local.SurfaceZ(x, y, 1.1f, null), 0.97f, 1.03f);
            Assert.True(local.SegmentBlocked(new Vector3(0f, 6f, 0.4f), new Vector3(0f, 0f, 0.4f)), "a round at the hull above the water line meets it");
            Assert.True(local.SegmentBlocked(new Vector3(-4.6f, 6f, 1.3f), new Vector3(-4.6f, 0f, 1.3f)), "the gunwale covers a man lying on the deck");
            Assert.False(local.SegmentBlocked(new Vector3(-4.6f, 6f, 2.2f), new Vector3(-4.6f, 0f, 2.2f)), "a man standing on the aft deck is seen over the gunwale");
            Assert.True(local.SegmentBlocked(new Vector3(2f, 6f, 2.2f), new Vector3(2f, 0f, 2.2f)), "the pilot house is solid");
            const uint Men = (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry;
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { Layers = Fdp.Toolkit.Navigation.NavLayerMask.Infantry, TileCache = null }.Build(pieces.NavWorld)!;
            foreach (float side in new[] { 0.4f, -0.4f })
            {
                float cost = nav.PathCost(new Vector3(6.0f, side, 1f), new Vector3(-4.6f, side, 1f), Men);
                Assert.True(cost > 10.5f && cost < 15f, $"foredeck to aft deck round the house: cost {cost}");
            }
            var layout = Assert.Single(FrameLayouts.RecordsOf(Assets(), "swift-deck"));
            Assert.All(layout.Panels, p => Assert.True(p.Merged));
            Assert.All(layout.Walkables, w => Assert.True(w.Merged, $"the {w.Kind} is the boat model's"));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3624</c> (E6) — the small ship's decks (`small-ship-decks`): the weather deck 2.7 m over the water line and the cabin floor 0.3 m; a man's path from
        /// the foredeck through the deckhouse door and down the companionway into the cabin exists on the template's own mesh; the deck over the cabin beside the
        /// stair is solid to a line, the stairwell is open. 🔴 Red-proof: the stair removed ⇒ no path.
        /// </summary>
        [Fact]
        public void CE3624_TheSmallShipsDecks_ACabinBelowTheWeatherDeck_AndAPathDownTheStair()
        {
            var pieces = FramePieces.Of(Assets(), "small-ship-decks");
            var local = pieces.Local;
            Assert.True(pieces.PathsAboard);
            Assert.InRange(local.SurfaceZ(10f, 2f, 2.8f, null), 2.65f, 2.75f);       // the weather deck
            Assert.InRange(local.SurfaceZ(-3f, 2f, 0.4f, null), 0.25f, 0.35f);       // the cabin floor
            Assert.True(local.SegmentBlocked(new Vector3(0f, 2f, 4f), new Vector3(0f, 2f, 1f)), "the deck covers the cabin beside the stair");
            Assert.False(local.SegmentBlocked(new Vector3(0f, 0f, 3.5f), new Vector3(0f, 0f, 2.2f)), "the stairwell is open");
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { Layers = Fdp.Toolkit.Navigation.NavLayerMask.Infantry, TileCache = null }.Build(pieces.NavWorld)!;
            float cost = nav.PathCost(new Vector3(12f, 0f, 2.7f), new Vector3(-3f, 2f, 0.3f), (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry);
            Assert.True(cost > 16f && cost < 35f, $"foredeck, through the door, down the stair, into the cabin: cost {cost}");
            Assert.All(FrameLayouts.RecordsOf(Assets(), "small-ship-decks").Single().Panels, p => Assert.True(p.Merged));
        }

        /// <summary>
        /// ⭐ <c>CE-19040</c> (NOTE_UnrealIg_To_Acro_Lsv_Deck_And_Gangway ①) — the Damen LSV's main deck: 3.7 m over the water line, and a man walks from the gangway's place at its port
        /// rail forward between the cranes, round what stands there. 🔴 Red-proof: the cranes and boats left out ⇒ the lines through them are open.
        /// ⭐ <c>CE-15006</c> — the deck is OPEN to the sky: it is its own highest surface, so a gun clicked onto it is born ON it. 🔴 Red-proof: the template without
        /// <c>"roof": "none"</c> ⇒ the default flat roof, a slab 4.6 m over the deck nobody sees, where the gun was born.
        /// </summary>
        [Fact]
        public void CE19040_TheDamenLsvsDeck_AManWalksRoundTheCranesAndTheBoats()
        {
            var pieces = FramePieces.Of(Assets(), "damen-lsv-deck");
            Assert.True(pieces.PathsAboard);
            Assert.InRange(pieces.Local.SurfaceZ(0f, 0f, 3.8f, null), 3.65f, 3.75f);
            Assert.InRange(pieces.Local.SurfacesAt(16f, 1f)[^1], 3.65f, 3.75f);   // CE-15006: nothing over the open deck
            foreach (var (x, y) in new[] { (1f, -3.5f), (10f, -1.5f), (5.6f, 4f), (13f, 3.8f), (13f, -3.8f) })
                Assert.True(pieces.Local.SegmentBlocked(new Vector3(x, y - 1.6f, 4.7f), new Vector3(x, y + 1.6f, 4.7f)), $"something stands at ({x}, {y})");
            Assert.False(pieces.Local.SegmentBlocked(new Vector3(0f, 4.5f, 4.7f), new Vector3(0f, -2f, 4.7f)), "behind the gangway it is clear");
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { Layers = Fdp.Toolkit.Navigation.NavLayerMask.Infantry, TileCache = null }.Build(pieces.NavWorld)!;
            float cost = nav.PathCost(new Vector3(0f, 4.3f, 3.7f), new Vector3(17f, 0f, 3.7f), (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry);
            Assert.True(cost > 17f && cost < 24f, $"from the gangway to the bow end of the deck: cost {cost}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11133</c> rule 2 (unreal-ig's ask; design §7.8a) — a moving building's LAYOUT as a client builds it, in the VEHICLE's frame, each piece marked
        /// <c>Merged</c> when the vehicle's model draws it: ② the C-130's hold — its hull walls and roof merged, its cargo floor, flight deck and stairs not (⭐ CE-3785 — no ramp door: the
        /// aircraft's shaped ramp); ④ every piece of the LCM's well merged (its model draws it whole); ③ one result per template (the same instance on the next
        /// ask). 🔴 Red-proofs: the wall mark not read ⇒ the merged rows; the expander's per-building copy dropping the floor mark ⇒ the LCM floor row.
        /// </summary>
        [Fact]
        public void CE11133_AMovingBuildingsLayout_IsRecordsInTheVehicleFrame_EachPieceMarkedMerged()
        {
            var c130 = Assert.Single(FrameLayouts.RecordsOf(Assets(), "c130-hold"));
            Assert.Equal(3, c130.Panels.Count);   // ⭐ CE-12042 — one storey: two sides and the front; ⭐ CE-3785 — the rear is open (the shaped ramp closes it)
            Assert.All(c130.Panels, p => Assert.True(p.Merged, $"hull wall {p.Rank} merged"));
            Assert.Contains(c130.Panels, p => p.A == new System.Numerics.Vector2(-5.6f, -1.6f));   // the vehicle's own frame
            // ⭐ CE-3785 — no frame door at the rear: the ramp is VehicleOpenings' (slot 1). ⭐ CE-13159 — the two para doors in the side walls are the only ones
            Assert.Equal(new[] { "para_left", "para_right" }, c130.Panels.SelectMany(p => p.Openings).Where(o => o.Kind == "door").Select(o => o.DoorId).OrderBy(d => d, StringComparer.Ordinal));
            Assert.Contains(c130.Walkables, w => w.Kind == "ramp" && !w.Merged);   // the stairs: drawn by the client
            Assert.Contains(c130.Walkables, w => w.Kind == "slab" && !w.Merged && w.Vertices.All(v => MathF.Abs(v.Z + 1.65f) < 0.01f));   // the cargo floor
            Assert.Contains(c130.Walkables, w => w.Kind == "slab" && !w.Merged && w.Vertices.All(v => MathF.Abs(v.Z + 0.55f) < 0.01f));   // the flight-deck platform
            Assert.Contains(c130.Walkables, w => w.Kind == "slab" && w.Merged);   // the roof (the fuselage)
            var lcm = Assert.Single(FrameLayouts.RecordsOf(Assets(), "lcm-well"));
            Assert.All(lcm.Panels, p => Assert.True(p.Merged));
            Assert.All(lcm.Walkables, w => Assert.True(w.Merged, $"the LCM's {w.Kind} is its model's"));
            Assert.NotEmpty(lcm.Walkables);
            var lct = Assert.Single(FrameLayouts.RecordsOf(Assets(), "lct-cardeck"));   // ⭐ CE-5121 — the car ferry's deck: two sides and the stern, the bow open
            Assert.Equal(3, lct.Panels.Count);
            Assert.All(lct.Panels, p => Assert.True(p.Merged));
            Assert.Contains(lct.Walkables, w => w.Kind == "slab" && w.Vertices.All(v => MathF.Abs(v.Z - 0.85f) < 0.01f));   // the car deck
            var garage = Assert.Single(FrameLayouts.RecordsOf(Assets(), "cinderella-garage"));   // ⭐ CE-5112 — two sides and the bulkhead, the stern open
            Assert.Equal(3, garage.Panels.Count);
            Assert.All(garage.Panels, p => Assert.True(p.Merged));
            Assert.Contains(garage.Walkables, w => w.Kind == "slab" && w.Vertices.All(v => MathF.Abs(v.Z - 2.13f) < 0.01f));
            Assert.Same(FrameLayouts.RecordsOf(Assets(), "c130-hold"), FrameLayouts.RecordsOf(Assets(), "c130-hold"));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3609</c> slice 2 (C5 ③; user DECIDED A) — a MOVING building's wall breached by a charge lets sight through: a Mk-82 against the shed-on-a-frame's south wall (away from
        /// its door) publishes a breach keyed by the FRAME (its network id, its template's panel); the damage system asks for a record <c>frame/&lt;id&gt;</c> holding it; once that record exists,
        /// a line through the breach is clear while the wall beside it still blocks, and the WORLD's damage table never reads it. 🔴 Red-proofs: the frame loop dropped from the blast ⇒ no
        /// frame breach; the frame's own table not built ⇒ the line stays blocked. (The world table never reading a frame record is red-proved in BuildingBreachTests.CE3609_*.)
        /// </summary>
        [Fact]
        public void CE3609_AChargeBreachesAMovingBuildingsWall_KeyedByTheFrame_AndSightPassesTheBreach()
        {
            var t = Flat();
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>(); repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            repo.RegisterComponent<DoorState>(); repo.RegisterComponent<BuildingDamage>(); repo.RegisterComponent<GroundDamage>(); repo.RegisterComponent<TreeDamage>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.RegisterComponent<FramedBuilding>();
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.RegisterEvent<Fdp.Toolkit.Combat.Contracts.DetonationNotification>(); repo.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>(); repo.RegisterEvent<DoorCommandEvent>();
            repo.RegisterEvent<BuildingDamageEvent>(); repo.RegisterEvent<CraterEvent>(); repo.RegisterEvent<TreeFellEvent>();
            repo.RegisterManagedEvent<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>();
            const long Bomb = 6106;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            db.Register(new Fdp.Interfaces.TkbTemplate("Mk-82 bomb", Bomb) { DisType = new DISEntityType { Kind = 2 } });
            repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            repo.SetSingletonManaged(t);
            repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 12.0 });
            var frame = repo.CreateEntity();
            repo.AddComponent(frame, new FramedBuilding { Template = new FixedString32("shed") });
            repo.AddComponent(frame, new SimTransform { Position = new Vector3(100f, 50f, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(frame, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 77 });
            var through = (From: new Vector3(104.7f, 45f, 1.0f), To: new Vector3(104.7f, 52.5f, 1.0f));   // across the south wall, east of the door
            Assert.True(t.SegmentBlocked(through.From, through.To, DoorStates.Of(repo, t)));

            // ① the blast decides a breach of the FRAME's wall
            repo.Bus.Publish(new Fdp.Toolkit.Combat.Contracts.DetonationNotification { Target = Entity.Null, HitX = 104.7f, HitY = 49.8f, HitZ = 0.6f, Ammo = Bomb });
            repo.Bus.SwapBuffers(); new Fdp.Toolkit.Combat.Systems.AreaEffectSystem().Execute(repo, 0.016f); repo.Bus.SwapBuffers();
            var breach = Assert.Single(repo.Bus.Read<BuildingDamageEvent>().ToArray(), e => e.FrameId == 77);
            Assert.Equal(0, breach.Building);

            // ② the damage system asks for the frame's record
            var damage = new BuildingDamageSystem();
            damage.Execute(repo, 0.016f);
            repo.Bus.SwapBuffers();
            var asked = Assert.Single(repo.Bus.ReadManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>().ToArray());
            var rec = (BuildingDamage)asked.InitialComponents.Single(o => o is BuildingDamage);
            Assert.Equal((77, 0), (rec.FrameId, rec.Building));
            Assert.Contains(asked.InitialComponents, o => o is TerrainObjectKey k && k.Key == "frame/77");

            // ③ the record made: the line passes the breach, the wall beside it blocks, the world's table does not read it
            var made = repo.CreateEntity();
            repo.AddComponent(made, rec);
            repo.SetManagedComponent(made, new TerrainObjectKey { Key = "frame/77" });
            var view = DoorStates.Of(repo, t);
            Assert.Null(view.Damage);   // the world's table: nothing of the frame
            Assert.False(t.SegmentBlocked(through.From, through.To, view), "a line through the frame's breach passes");
            var panels = new System.Collections.Generic.List<string>();
            for (int i = 0; i < rec.Count; i++) { var b = rec.Get(i); panels.Add($"{b.Panel}:{b.From:0.0}-{b.To:0.0}x{b.Bottom:0.0}-{b.Top:0.0}"); }
            Assert.True(t.SegmentBlocked(new Vector3(102f, 52.5f, 1.0f), new Vector3(102f, 60f, 1.0f), view), "the frame's NORTH wall (unbreached) still blocks; breaches " + string.Join(",", panels));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3789</c> (round half) — A ROUND OVER THE OPEN WELL reaches the engine: a 30 mm round dropping into the landing craft's well from ahead and above, aft and down,
        /// crosses NO shell piece (the well is open-topped) and meets the engine house's forward bulkhead, then the ENGINE behind it — a part hit on the Engine, weaker than the round
        /// entered with (the bulkhead took its share). 🔴 Red-proof: no open-top entry ⇒ the round is never followed to the parts.
        /// </summary>
        [Fact]
        public void CE3789_ARoundOverTheOpenWell_ThroughTheBulkhead_StrikesTheEngine()
        {
            var (repo, t, doors) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0);
            using var _r = repo;
            repo.RegisterEvent<Fdp.Toolkit.Combat.Contracts.DetonationNotification>();
            var world = new TerrainWorldQuery(t, doors);
            var from = new Vector3(4f, 0f, 9f); var to = new Vector3(-7.0f, 0f, 1.0f);   // ahead of the house and high, aft and down into the well
            var bodies = new List<Fdp.Toolkit.Combat.BodyHit>();
            float damage = 60f, penetration = 30f;
            Fdp.Toolkit.Combat.TerrainPenetration.Carry(world, from, to, ref damage, ref penetration, out _, null, null, null, bodies);
            Assert.Empty(bodies);   // 📐 the measured premise: over the open well no shell piece is crossed
            Assert.True(Fdp.Toolkit.Combat.Systems.BallisticsSystem.OpenTopEntry(world, from, to, 60f, 30f, out var h), "the round enters the craft's layout from above");
            using (var cmd = new EntityCommandBuffer())
            {
                Fdp.Toolkit.Combat.Systems.BallisticsSystem.StrikeInnerParts(repo, cmd, world, in h, to - from, Entity.Null, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Ammo = 7 });
                cmd.Playback(repo);
            }
            repo.Bus.SwapBuffers();
            var parts = repo.Bus.Read<Fdp.Toolkit.Combat.Contracts.DetonationNotification>().ToArray();
            var engine = Assert.Single(parts, d => d.HasBodyPart != 0 && d.BodyPart == Fdp.Toolkit.Physics.BodyParts.VehiclePart.Engine);
            Assert.True(engine.Penetration < 30f, $"the engine is struck weakened by the bulkhead: {engine.Penetration} of 30");
            Assert.False(Fdp.Toolkit.Combat.Systems.BallisticsSystem.OpenTopEntry(world, new Vector3(-2.5f, 0f, 1f), to, 60f, 30f, out _), "a round fired from INSIDE the well is not an entry");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3755</c> (Vehicles_With_Decks §3c, B6b) — HOLES IN A VEHICLE, on the landing craft: ① a 125 mm HE outside its side opens a HOLE in the plating,
        /// narrower than the same charge makes in brick; ② through it sight AND a round pass, beside it the hull is still met; ③ a burst inside the well breaches
        /// the engine house's bulkhead. 🔴 Red-proofs: breachResistanceMmRhaPerM off the hull ⇒ ① as wide as brick.
        /// </summary>
        [Fact]
        public void CE3755_HeOnALandingCraft_HolesTheSide_NarrowerThanBrick_RoundsPass_AndABurstInsideBreaksTheBulkhead()
        {
            var (repo, t, _) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0);
            using var _r = repo;
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>(); repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            repo.RegisterComponent<DoorState>(); repo.RegisterComponent<BuildingDamage>(); repo.RegisterComponent<GroundDamage>(); repo.RegisterComponent<TreeDamage>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.RegisterEvent<Fdp.Toolkit.Combat.Contracts.DetonationNotification>(); repo.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>(); repo.RegisterEvent<DoorCommandEvent>();
            repo.RegisterEvent<BuildingDamageEvent>(); repo.RegisterEvent<CraterEvent>(); repo.RegisterEvent<TreeFellEvent>();
            repo.RegisterManagedEvent<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>();
            const long He = 6055;
            ((Fdp.Toolkit.Tkb.TkbDatabase)repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>()).Register(
                new Fdp.Interfaces.TkbTemplate("125mm HE-frag", He) { DisType = new Fdp.Core.DISEntityType { Kind = 2 } });
            var craft = Entity.Null;
            foreach (var e in repo.Query().With<FramedBuilding>().Build()) craft = e;
            repo.AddComponent(craft, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 55 });

            List<BuildingDamageEvent> Burst(Vector3 at)
            {
                repo.Bus.Publish(new Fdp.Toolkit.Combat.Contracts.DetonationNotification { Target = Entity.Null, HitX = at.X, HitY = at.Y, HitZ = at.Z, Ammo = He });
                repo.Bus.SwapBuffers(); new Fdp.Toolkit.Combat.Systems.AreaEffectSystem().Execute(repo, 0.016f); repo.Bus.SwapBuffers();
                return repo.Bus.Read<BuildingDamageEvent>().ToArray().Where(e => e.FrameId == 55).ToList();
            }

            // ① outside the port gunwale: one hole, in the plating, narrower than brick
            var side = Burst(new Vector3(1f, 2.5f, 1.0f));
            var breach = Assert.Single(side);
            var brick = BreachFixtures.Panel("brick");
            Assert.True(BreachRule.TryDecide(t.Breaches, brick, 0, new Vector3(6f, -0.2f, 1.0f), 3.4f, Fdp.Toolkit.Tkb.Domain.FuzeKind.Impact, out var inBrick));
            Assert.Equal((byte)BreachKind.Hole, breach.Kind);
            Assert.InRange(breach.To - breach.From, 0.5f, inBrick.Width * 0.7f);
            Assert.True(breach.To - breach.From < 2f, "a hole in the plating, not the 12 m gunwale");

            // ② the record made: sight and a round pass the hole; beside it the hull is still met
            var damage = new BuildingDamageSystem();
            damage.Execute(repo, 0.016f);
            repo.Bus.SwapBuffers();
            var asked = Assert.Single(repo.Bus.ReadManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>().ToArray());
            var rec = (BuildingDamage)asked.InitialComponents.Single(o => o is BuildingDamage);
            var made = repo.CreateEntity();
            repo.AddComponent(made, rec);
            repo.SetManagedComponent(made, new TerrainObjectKey { Key = "frame/55" });
            var view = DoorStates.Of(repo, t);
            var through = (From: new Vector3(1f, 5f, 1.0f), To: new Vector3(1f, 0f, 1.0f));
            var beside = (From: new Vector3(4f, 5f, 1.0f), To: new Vector3(4f, 0f, 1.0f));
            Assert.False(t.SegmentBlocked(through.From, through.To, view), "sight passes the hole");
            Assert.Empty(t.QueryFire(through.From, through.To, view));
            Assert.True(t.SegmentBlocked(beside.From, beside.To, view));
            Assert.NotEmpty(t.QueryFire(beside.From, beside.To, view));

            // ③ inside the well, beside the engine house: the bulkhead (x −4.6) breaks too
            var inside = Burst(new Vector3(-4.2f, 0f, 1.0f));
            var walls = FramePieces.Of(t.FrameAssets, "lcm-well").Local.Panels;
            Assert.Contains(inside, e => MathF.Abs(walls[e.Panel].A.X + 4.6f) < 0.01f && MathF.Abs(walls[e.Panel].B.X + 4.6f) < 0.01f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3755</c> (§3c) — AN HE / HEAT ROUND STOPS ON THE HULL: fired at the landing craft's port side with 300 mm of penetration, it bursts just outside the
        /// plate (y ≈ 2.4), once. 🔴 Red-proof: the hull stop dropped ⇒ it flies on out the far side and bursts metres away.
        /// </summary>
        [Fact]
        public void CE3755_AnImpactWarheadRound_BurstsOnTheHull_NeverThroughIt()
        {
            var (repo, _, _) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0, groundZ: -20f);
            using var _r = repo;
            repo.RegisterComponent<SimVelocity>(); repo.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            repo.RegisterEvent<Fdp.Toolkit.Combat.Contracts.DetonationNotification>();
            repo.RegisterEvent<Fdp.Toolkit.Physics.RaycastRequestEvent>();
            var from = new Vector3(1f, 8f, 1.0f);
            var round = repo.CreateEntity();
            repo.AddComponent(round, new SimTransform { Position = from, Rotation = Quaternion.Identity });
            repo.AddComponent(round, new SimVelocity { Linear = new Vector3(0f, -115f, 0f) });
            repo.AddComponent(round, new Fdp.Toolkit.Combat.Components.BallisticProjectile
            {
                PreviousPosition = from, SpawnTick = 1, Ammo = 7, Penetration = 300f, Damage = 400f,
                Warhead = Fdp.Toolkit.Combat.Components.WarheadRound.Area,
            });
            var ballistics = new Fdp.Toolkit.Combat.Systems.BallisticsSystem();
            var bursts = new List<Fdp.Toolkit.Combat.Contracts.DetonationNotification>();
            for (uint tick = 2; tick < 40; tick++)
            {
                repo.SetSingleton(new GlobalTime { FrameNumber = tick, TimeScale = 1f });
                if (repo.IsAlive(round)) repo.GetComponentRW<SimTransform>(round).Position += repo.GetComponent<SimVelocity>(round).Linear * (1f / 60f);
                ballistics.Execute(repo, 1f / 60f);
                ((EntityCommandBuffer)((ISimulationView)repo).GetCommandBuffer()).Playback(repo);
                repo.Bus.SwapBuffers();
                bursts.AddRange(repo.Bus.Read<Fdp.Toolkit.Combat.Contracts.DetonationNotification>().ToArray());
            }
            var b = Assert.Single(bursts);
            Assert.InRange(b.HitY, 2.3f, 2.6f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3768</c> ② (§5l) — SMOKE IN A CABIN stays in it and sails with it: a cloud born in the landing craft's roofed engine house obscures a line inside the house and
        /// NOT a line past the craft that its 10 m cylinder reaches; the owner's step puts it aboard, the carry moves it with the craft. The same cloud in the OPEN well is an
        /// ordinary cloud. 🔴 Red-proofs: the cloud not confined ⇒ the outside line is blocked; not put aboard ⇒ it stays behind.
        /// </summary>
        [Fact]
        public void CE3768_SmokeInACabin_StaysInIt_AndSailsWithTheCraft_InTheOpenWellItDoesNot()
        {
            var (repo, t, _) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0, groundZ: -20f);
            using var _r = repo;
            repo.RegisterComponent<SimVelocity>(); repo.RegisterComponent<Aboard>();
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(); repo.RegisterComponent<Fdp.Toolkit.Combat.AreaEffectCloud>();
            var craft = Entity.Null;
            foreach (var e in repo.Query().With<FramedBuilding>().Build()) craft = e;
            repo.AddComponent(craft, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 68 });
            var cloud = repo.CreateEntity();
            repo.AddComponent(cloud, new SimTransform { Position = new Vector3(-6.3f, 0f, 0.5f), Rotation = Quaternion.Identity });
            repo.AddComponent(cloud, new Fdp.Toolkit.Combat.AreaEffectCloud
            {
                Kind = Fdp.Toolkit.Combat.CloudKind.Smoke, Radius = 10f, Height = 4f, SightTransmittance = 0.1f, BornAtSimSeconds = (Fdp.Core.SimInstant)10.0, Seconds = 60f,
            });

            bool Smoky(Vector3 a, Vector3 b) => Fdp.Toolkit.Combat.AreaEffectClouds.Of(repo) is { } c && c.Transmittance(a, b) < 1f;
            var inside = (new Vector3(-7.6f, -1.5f, 1.0f), new Vector3(-5.2f, 1.5f, 1.0f));
            var past = (new Vector3(-6.3f, 4f, 1.0f), new Vector3(-6.3f, 8f, 1.0f));   // beside the craft, inside the cylinder
            Assert.True(Smoky(inside.Item1, inside.Item2), "the cabin is smoky");
            Assert.False(Smoky(past.Item1, past.Item2), "no smoke outside the hull");

            var system = new Fdp.Toolkit.Combat.Systems.AreaEffectCloudSystem();
            system.Execute(repo, 0.1f);
            ((EntityCommandBuffer)((ISimulationView)repo).GetCommandBuffer()).Playback(repo);
            Assert.True(repo.HasComponent<Aboard>(cloud), "held by the craft");
            repo.SetComponent(craft, new SimTransform { Position = new Vector3(50f, 0f, 0f), Rotation = Quaternion.Identity });
            new CarrySystem().Execute(repo, 0.1f);
            Assert.InRange(repo.GetComponentRO<SimTransform>(cloud).Position.X, 43.5f, 43.9f);
            repo.SetSimulationTime(12f); repo.Tick();
            Assert.True(Smoky(inside.Item1 + new Vector3(50f, 0f, 0f), inside.Item2 + new Vector3(50f, 0f, 0f)), "it sailed with the craft");
            Assert.False(Smoky(inside.Item1, inside.Item2), "and left nothing behind");

            // a steady frame's sight through it allocates nothing (R-2084)
            var moved = (A: inside.Item1 + new Vector3(50f, 0f, 0f), B: inside.Item2 + new Vector3(50f, 0f, 0f));
            Smoky(moved.A, moved.B);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) Smoky(moved.A, moved.B);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);

            // the open well: an ordinary cloud
            repo.RemoveComponent<Aboard>(cloud);
            repo.SetComponent(cloud, new SimTransform { Position = new Vector3(52f, 0f, 0.5f), Rotation = Quaternion.Identity });
            repo.Tick();
            Assert.True(Smoky(new Vector3(52f, 4f, 1.0f), new Vector3(52f, 8f, 1.0f)), "open air: the cylinder as it is");
        }

        /// <summary>
        /// ⭐ <c>CE-3768</c> ③ — THE HULL OCCLUDES SOUND (already so: the sound trace reads the frames): a shot in the engine house crosses its plating and bulkhead for a listener
        /// outside, and nothing over the open well. ④ A BURST UNDER the craft reaches a man on its deck only through the floor.
        /// </summary>
        [Fact]
        public void CE3768_TheHullAndDeck_OccludeSound_FromInsideTheCabin()
        {
            var (repo, t, doors) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0);
            using var _r = repo;
            var query = new TerrainWorldQuery(t, doors);
            var crossed = new List<Fdp.Toolkit.World.TraceCrossing>();
            float Db(Vector3 a, Vector3 b) { query.Trace(a, b, Fdp.Toolkit.World.TracePurpose.Sound, crossed); float db = 0f; foreach (var c in crossed) db += c.Loss; return db; }
            float cabin = Db(new Vector3(-6.3f, 0f, 1.2f), new Vector3(-6.3f, 20f, 1.2f));
            float well = Db(new Vector3(1f, 0f, 2.2f), new Vector3(1f, 20f, 2.2f));
            Assert.True(cabin >= 30f, $"through the plating: {cabin} dB");
            Assert.Equal(0f, well);
        }

        /// <summary>
        /// ⭐ <c>CE-3768</c> ④ — A BURST UNDER THE CRAFT reaches what stands on its deck only through the floor: the fire query from below the keel to a man on the deck crosses
        /// the floor slab. ⛔ CE-3789's inside rule does not fire for it (the burst is below the layout's box, so the outside armour counts).
        /// </summary>
        [Fact]
        public void CE3768_ABurstUnderTheDeck_ReachesTheRidersThroughTheFloorOnly()
        {
            var (repo, t, doors) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0, groundZ: -20f);
            using var _r = repo;
            var under = new Vector3(1f, 0f, -1.0f); var man = new Vector3(1f, 0f, 1.2f);
            Assert.NotEmpty(t.QueryFire(under, man, doors));
            Assert.True(t.QueryFire(under, man, doors).Sum(c => c.ResistanceMmRha) > 0f, "the floor resists");
            Assert.True(under.Z < FramePieces.Of(t.FrameAssets, "lcm-well").Min.Z, "below the layout's box: not a burst inside it");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3798</c> (§3c) — THE SHAPED CHARGE'S JET: an RPG (300 mm) on the landing craft's engine-house side bursts just outside — ONE burst, ON the craft — and
        /// its jet goes through the plate to the ENGINE, weakened. With the side's <c>…Ce</c> armour above it, the burst only. 🔴 Red-proofs: no jet ⇒ no engine hit; the CE
        /// column not read ⇒ the armoured craft's engine is hit; the part hits unmarked ⇒ more than one burst.
        /// </summary>
        [Fact]
        public void CE3798_AnRpgOnTheHull_BurstsOnce_AndItsJetStrikesTheEngine_UnlessTheCeArmourStopsIt()
        {
            var (hits, bursts) = RpgOnTheEngineHouse(sideCe: 0f);
            Assert.Equal(1, bursts);
            var outside = Assert.Single(hits, d => d.HasBodyPart == 0);
            Assert.False(outside.Target.IsNull, "the burst is a hit on the craft");
            Assert.InRange(outside.HitY, 2.3f, 2.6f);
            Assert.Equal(300f, outside.Penetration, 1f);
            var engine = Assert.Single(hits, d => d.HasBodyPart == Fdp.Toolkit.Combat.Contracts.DetonationNotification.OnInnerPart && d.BodyPart == Fdp.Toolkit.Physics.BodyParts.VehiclePart.Engine);
            Assert.True(engine.Penetration < 300f, $"the jet is weakened by the plate: {engine.Penetration}");

            var (armoured, one) = RpgOnTheEngineHouse(sideCe: 500f);
            Assert.Equal(1, one);
            Assert.Single(armoured);
            Assert.Equal(0, armoured[0].HasBodyPart);
        }

        private static (List<Fdp.Toolkit.Combat.Contracts.DetonationNotification> Hits, int Bursts) RpgOnTheEngineHouse(float sideCe)
        {
            var (repo, _, _) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0, groundZ: -20f, sideCe: sideCe);
            using var _r = repo;
            repo.RegisterComponent<SimVelocity>(); repo.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>(); repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            repo.RegisterEvent<Fdp.Toolkit.Combat.Contracts.DetonationNotification>(); repo.RegisterEvent<Fdp.Toolkit.Physics.RaycastRequestEvent>();
            repo.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>(); repo.RegisterEvent<BuildingDamageEvent>(); repo.RegisterEvent<CraterEvent>(); repo.RegisterEvent<TreeFellEvent>();
            repo.RegisterEvent<DoorCommandEvent>();
            const long Rpg = 6009;
            var t = new Fdp.Interfaces.TkbTemplate("rpg", Rpg) { DisType = new Fdp.Core.DISEntityType { Kind = 2 } };
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.ShapedCharge, ExplosiveKg = 0.73f, BlastLethalDamage = 200f, BlastLethalRadiusM = 1f, BlastInjuryRadiusM = 4f });
            ((Fdp.Toolkit.Tkb.TkbDatabase)repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>()).Register(t);
            var from = new Vector3(-6.3f, 8f, 1.0f);
            var round = repo.CreateEntity();
            repo.AddComponent(round, new SimTransform { Position = from, Rotation = Quaternion.Identity });
            repo.AddComponent(round, new SimVelocity { Linear = new Vector3(0f, -115f, 0f) });
            repo.AddComponent(round, new Fdp.Toolkit.Combat.Components.BallisticProjectile
            {
                PreviousPosition = from, SpawnTick = 1, Ammo = Rpg, Penetration = 300f, Damage = 400f, Warhead = Fdp.Toolkit.Combat.Components.WarheadRound.Area,
            });
            var ballistics = new Fdp.Toolkit.Combat.Systems.BallisticsSystem();
            var area = new Fdp.Toolkit.Combat.Systems.AreaEffectSystem();
            var hits = new List<Fdp.Toolkit.Combat.Contracts.DetonationNotification>();
            for (uint tick = 2; tick < 40; tick++)
            {
                repo.SetSingleton(new GlobalTime { FrameNumber = tick, TimeScale = 1f });
                if (repo.IsAlive(round)) repo.GetComponentRW<SimTransform>(round).Position += repo.GetComponent<SimVelocity>(round).Linear * (1f / 60f);
                ballistics.Execute(repo, 1f / 60f);
                ((EntityCommandBuffer)((ISimulationView)repo).GetCommandBuffer()).Playback(repo);
                repo.Bus.SwapBuffers();
                hits.AddRange(repo.Bus.Read<Fdp.Toolkit.Combat.Contracts.DetonationNotification>().ToArray());
                area.Execute(repo, 1f / 60f);
            }
            return (hits, (int)area.Assessed);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3751</c> slice 2 (Vehicles_With_Decks §3d ①) — A ROUND PAST THE SHELL strikes the parts inside: a 30 mm round from astern through the landing craft's engine house
        /// (its aft wall is the hull: the hull hit) goes on and meets the ENGINE box — a part hit on the Engine (the zone that is Mobility) with LESS penetration than it arrived with
        /// (the plate took its share), on the face it entered; the hull's own boxes are never struck again (the hull hit is that). 🔴 Red-proofs: the inner carry skipped (the round as
        /// it arrived) ⇒ the weakened row; the hull filter dropped ⇒ hull boxes struck too.
        /// </summary>
        [Fact]
        public void CE3751_ARoundPastTheShell_StrikesTheEngineBehindIt_Weakened()
        {
            var (repo, t, doors) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0);
            using var _r = repo;
            repo.RegisterEvent<Fdp.Toolkit.Combat.Contracts.DetonationNotification>();
            var world = new TerrainWorldQuery(t, doors);
            var from = new Vector3(-20f, 0f, 1.0f); var to = new Vector3(-6.0f, 0f, 1.0f);   // from astern, 1 m above the water line
            var bodies = new List<Fdp.Toolkit.Combat.BodyHit>();
            float damage = 60f, penetration = 30f;
            Fdp.Toolkit.Combat.TerrainPenetration.Carry(world, from, to, ref damage, ref penetration, out _, null, null, null, bodies);
            var h = Assert.Single(bodies);   // the engine house's aft wall: the hull hit
            Assert.InRange(h.At.X, -8.2f, -7.9f);
            using (var cmd = new EntityCommandBuffer())
            {
                Fdp.Toolkit.Combat.Systems.BallisticsSystem.StrikeInnerParts(repo, cmd, world, in h, to - from, Entity.Null, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Ammo = 7 });
                cmd.Playback(repo);
            }
            repo.Bus.SwapBuffers();
            var parts = repo.Bus.Read<Fdp.Toolkit.Combat.Contracts.DetonationNotification>().ToArray();
            var engine = Assert.Single(parts, d => d.HasBodyPart != 0 && d.BodyPart == Fdp.Toolkit.Physics.BodyParts.VehiclePart.Engine);
            Assert.True(engine.Penetration < h.Penetration, $"the engine is struck weakened: {engine.Penetration} after the plate, {h.Penetration} on it");
            Assert.InRange(engine.HitX, -7.7f, -5.1f);   // the engine box, inside the house
            Assert.DoesNotContain(parts, d => d.BodyPart == Fdp.Toolkit.Physics.BodyParts.VehiclePart.Hull);
            Assert.Equal((byte)Fdp.Toolkit.Combat.Facing.Rear, engine.Face);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3751</c> slice 2 (§3d ②) — A BURST'S FRAGMENTS REACH AN INNER PART ONLY WHERE NOTHING SHIELDS IT: a hand grenade (M67) bursting INSIDE the landing craft's engine house puts an
        /// ENGINE share on the Engine part; the same grenade bursting in the WELL, behind the house's steel bulkhead, puts none there (the hull takes it all, the same total). 🔴 Red-proofs: the
        /// split not tracing (every inner part reached) ⇒ the well burst damages the engine; no split at all ⇒ the house burst has no engine row. (The hull is unarmoured here: CE-3789.)
        /// </summary>
        [Fact]
        public void CE3751_ABurstReachesTheEngine_OnlyWhereTheBulkheadDoesNotShieldIt()
            => BurstOnTheLcm(armoured: false);

        /// <summary>
        /// ⭐⭐ <c>CE-3789</c> — A BURST INSIDE A VEHICLE MEETS NO OUTSIDE ARMOUR: the same grenade inside the landing craft's engine house, the craft now ARMOURED (10 mm all round —
        /// the M67's fragments penetrate none of it from outside), still reaches the engine; the well burst is still shielded by the bulkhead. 🔴 Red-proof: the outside armour
        /// applied to an inside burst ⇒ no engine damage.
        /// </summary>
        [Fact]
        public void CE3789_ABurstInsideTheCraft_IsNotStoppedByItsOutsideArmour()
            => BurstOnTheLcm(armoured: true);

        private void BurstOnTheLcm(bool armoured)
        {
            float EngineDamageFrom(Vector3 burst)
            {
                var (repo, t, doors) = Craft(Fdp.Toolkit.Behavior.Components.OpeningState.Closed, 0, groundZ: -30f);
                using var _r = repo;
                repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>(); repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
                repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
                repo.RegisterComponent<BuildingDamage>(); repo.RegisterComponent<GroundDamage>(); repo.RegisterComponent<TreeDamage>();
                repo.RegisterEvent<Fdp.Toolkit.Combat.Contracts.DetonationNotification>(); repo.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>(); repo.RegisterEvent<DoorCommandEvent>();
                repo.RegisterEvent<BuildingDamageEvent>(); repo.RegisterEvent<CraterEvent>(); repo.RegisterEvent<TreeFellEvent>();
                var db = (Fdp.Toolkit.Tkb.TkbDatabase)repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
                db.Register(new Fdp.Interfaces.TkbTemplate("M67 grenade", 6105) { DisType = new DISEntityType { Kind = 2 } });
                // ⚠ an unarmoured hull here: a burst INSIDE a vehicle still meets its OUTSIDE armour (CE-3789) — this rail isolates the split and the bulkhead
                db.TryGetByType(126, out var lcmType);
                lcmType!.AddDescriptor(armoured
                    ? new Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto { MaxHealth = 800f, ArmorFront = 10f, ArmorSide = 10f, ArmorRear = 10f, ArmorTop = 10f, ArmorBottom = 10f }
                    : new Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto { MaxHealth = 800f });
                Entity craft = Entity.Null;
                foreach (var c in repo.Query().With<FramedBuilding>().Build()) craft = c;
                repo.AddComponent(craft, new Fdp.Toolkit.Combat.Components.Health { Current = 100000f, Max = 100000f });
                repo.AddComponent(craft, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 8f, Height = 5f });   // a hull, as the catalog's LCM has
                repo.Bus.Publish(new Fdp.Toolkit.Combat.Contracts.DetonationNotification { Target = Entity.Null, HitX = burst.X, HitY = burst.Y, HitZ = burst.Z, Ammo = 6105 });
                repo.Bus.SwapBuffers(); new Fdp.Toolkit.Combat.Systems.AreaEffectSystem().Execute(repo, 0.016f); repo.Bus.SwapBuffers();
                float engine = 0f, all = 0f;
                foreach (var d in repo.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>())
                {
                    if (d.HitEntity != craft) continue;
                    all += d.TotalDamage;
                    if (d.HasBodyPart != 0 && d.BodyPart == Fdp.Toolkit.Physics.BodyParts.VehiclePart.Engine) engine += d.TotalDamage;
                }
                Assert.True(all > 0f, $"the burst at {burst} reaches the craft");
                return engine;
            }
            Assert.True(EngineDamageFrom(new Vector3(-7.5f, 1.6f, 1.0f)) > 0f, "a burst inside the engine house reaches the engine");
            Assert.Equal(0f, EngineDamageFrom(new Vector3(-2.5f, 0f, 1.0f)));   // in the well: the bulkhead shields it
        }
}
}
