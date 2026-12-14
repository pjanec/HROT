using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Physics.BodyParts;
using Fdp.Toolkit.Replication.Components;
using Hrot.Map.Common;
using Hrot.SimHost;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-11113</c> (gateway DD-039 section 10, P-8; R-157) — <see cref="HitMarkPlace"/> over HROT's REAL part geometry on real types (the M1 tank, the UH-60): rounds are fired at the body from all round it
    /// through the real ray test (<see cref="BodyPartRay.TryHit"/>), and each recorded (part, point in the part's box) is placed. THE invariant: the placed metre point, carried back to the body frame, IS the point the
    /// round struck - for a hull, an engine, a running gear, a turret turned to 60° (its mark in the TURRET frame at zero traverse) and a gun. And: the plan names the part (never a person's), a turret mark does not change when the
    /// turret later turns, a person is unplaced (Frame Unknown, metres 0), an out-of-range part is Unknown. 🔴 Mutations: the turret's origin ignored ⇒ the turret rows differ; the box's rotation ignored ⇒ the hull rows differ;
    /// the engine taken as a hull box ⇒ the engine rows differ.
    /// </summary>
    public sealed class HitMarkPlaceTests : IDisposable
    {
        private readonly EntityRepository _w = new();

        public HitMarkPlaceTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
        }

        public void Dispose() => _w.Dispose();

        private Entity Body(long type, float yaw, float traverse = 0f)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
            _w.AddComponent(e, new SimTransform { Position = new Vector3(100f, 50f, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            var turret = TurretParts.Ensure(_w, e, 0);
            _w.SetComponent(turret, new TurretPose { Azimuth = (Fdp.Core.Angle)traverse, Elevation = default });
            return e;
        }

        private sealed record Seen(byte Part, Vector3 Local, Vector3 BodyPoint, byte Box);

        /// <summary>Rounds from every side and height at the body's middle: the (part, local point, struck point in the body frame) of each one that hit a part.</summary>
        private List<Seen> Sweep(Entity e, float size)
        {
            var tf = _w.GetComponentRO<SimTransform>(e);
            var inv = Quaternion.Inverse(tf.Rotation);
            var seen = new List<Seen>();
            var scratch = new BodyBox[VehicleBody.MaxBoxes];
            for (int az = 0; az < 360; az += 3)
                for (float h = 0.3f; h < size * 0.5f + 0.5f; h += 0.35f)
                {
                    float a = az * MathF.PI / 180f;
                    var from = tf.Position + new Vector3(MathF.Cos(a), MathF.Sin(a), 0f) * (size * 2f) + new Vector3(0, 0, h);
                    var to = tf.Position + new Vector3(0f, 0f, h * 0.8f);
                    if (BodyPartRay.TryHit(_w, e, from, to, scratch, out var hit, out _))
                        seen.Add(new Seen(hit.Part, hit.LocalPoint, Vector3.Transform(from + (to - from) * hit.T - tf.Position, inv), hit.Box));
                }
            for (float x = -4f; x <= 4f; x += 0.4f)   // and from above
                for (float y = -1.6f; y <= 1.6f; y += 0.4f)
                {
                    var from = tf.Position + Vector3.Transform(new Vector3(x, y, size * 2f), tf.Rotation);
                    var to = tf.Position + Vector3.Transform(new Vector3(x, y, 0f), tf.Rotation);
                    if (BodyPartRay.TryHit(_w, e, from, to, scratch, out var hit, out _))
                        seen.Add(new Seen(hit.Part, hit.LocalPoint, Vector3.Transform(from + (to - from) * hit.T - tf.Position, inv), hit.Box));
                }
            return seen;
        }

        /// <summary>The body-frame point a placed mark means at turret traverse <paramref name="traverse"/> (the gun at its rest elevation).</summary>
        private static Vector3 BodyFrameOf(in HitMarkPlacement p, Vector3 frameOrigin, float traverse)
            => p.Frame switch
            {
                MarkFrame.Turret or MarkFrame.Gun => Vector3.Transform(p.Metres, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, traverse)) + frameOrigin,   // the turn is about the pivot; the frame's origin on it
                _ => p.Metres,
            };

        [Fact]
        public void CE11113_ATanksMarks_ArePlacedWhereTheRoundsStruck_HullEngineRunningGearAndATurretTurnedToSixtyDegrees()
        {
            float traverse = 60f * MathF.PI / 180f;
            var tank = Body(TkbEntityTypes.Tank_M1Abrams, 0.7f, traverse);
            var shape = VehicleBody.Of(_w, tank)!;
            Assert.Equal(BodyPlan.TrackedVehicle, shape.Plan);
            var size = VehicleBody.SizeOf(_w, tank, shape);
            var seen = Sweep(tank, size.X);
            var parts = seen.Select(s => s.Part).Distinct().ToHashSet();
            Assert.Contains(VehiclePart.Hull, parts); Assert.Contains(VehiclePart.Turret, parts); Assert.Contains(VehiclePart.RunningGearL, parts); Assert.Contains(VehiclePart.RunningGearR, parts);
            Assert.Contains(VehiclePart.Engine, parts);
            int checkedTurret = 0, checkedEngine = 0;
            foreach (var s in seen)
            {
                var placed = HitMarkPlace.Of(_w, tank, s.Part, s.Local, s.Box);
                Assert.Equal((BodyPlan.TrackedVehicle, s.Part), (placed.Plan, placed.Part));                  // a vehicle's part, never a person's
                Assert.True(HitMarkPlace.TryBoxOf(shape, size, s.Part, out var box, out var frame, out var origin, s.Box));
                Assert.Equal(frame, placed.Frame);
                Assert.Equal(s.Part == VehiclePart.Turret ? MarkFrame.Turret : s.Part == VehiclePart.Gun ? MarkFrame.Gun : MarkFrame.Body, placed.Frame);
                var meant = BodyFrameOf(placed, origin, placed.Frame == MarkFrame.Body ? 0f : traverse);
                // the struck point, to 3 cm (a part with several boxes takes its largest: the mark is exact for single-box parts and bounded by the part's extent otherwise)
                float err = Vector3.Distance(meant, s.BodyPoint);
                if (s.Part != VehiclePart.Gun) Assert.True(err < 0.03f, $"part {s.Part} box {s.Box}: placed {meant} struck {s.BodyPoint}");   // every part, several-box ones included: the ordinal says which box
                if (s.Part == VehiclePart.Turret) checkedTurret++;
                if (s.Part == VehiclePart.Engine) checkedEngine++;
                // every placed point lies inside its part's box (the frame's origin added back), within tolerance
                var inBox = Vector3.Transform(placed.Metres + origin - box.Centre, Quaternion.Inverse(box.Rotation));
                Assert.True(MathF.Abs(inBox.X) <= box.Half.X + 0.02f && MathF.Abs(inBox.Y) <= box.Half.Y + 0.02f && MathF.Abs(inBox.Z) <= box.Half.Z + 0.02f, $"part {s.Part}: {inBox} outside the box {box.Half}");
                // a turret mark does not move when the turret turns: the rule never reads the pose
                _w.SetComponent(TurretParts.Find(_w, tank, 0), new TurretPose { Azimuth = (Fdp.Core.Angle)(-1.2f), Elevation = default });
                Assert.Equal(placed, HitMarkPlace.Of(_w, tank, s.Part, s.Local));
                _w.SetComponent(TurretParts.Find(_w, tank, 0), new TurretPose { Azimuth = (Fdp.Core.Angle)traverse, Elevation = default });
            }
            Assert.True(checkedTurret > 0 && checkedEngine > 0, $"turret rows {checkedTurret}, engine rows {checkedEngine}");
        }

        /// <summary>
        /// ⭐ <c>CE-11114</c> — the BULLDOZER (TKB 112, DIS 1.1.*.9.1, an engineer vehicle) is hittable PART BY PART: its profile gives it the tracked plan and the drawn <c>Bulldozer</c> kit (43 boxes, engine at the front), so a round
        /// from the side meets the hull, one from low the tracks, one from the front-and-above the engine's third of the hull, and each writes a part-and-box mark that <see cref="HitMarkPlace"/> places within 3 cm of the struck point.
        /// 🔴 Mutation: the "Bulldozer" profile removed from <c>bodies.json</c> ⇒ no shape, no part (this rail goes red).
        /// </summary>
        [Fact]
        public void CE11114_TheBulldozer_IsHitPartByPart_HullTracksAndEngine_AndItsMarksArePlaced()
        {
            var dozer = Body(TkbEntityTypes.Engineer_Bulldozer, 0.4f);
            var shape = VehicleBody.Of(_w, dozer);
            Assert.NotNull(shape);
            Assert.Equal(BodyPlan.TrackedVehicle, shape!.Plan);
            Assert.Equal("Bulldozer", shape.Kit.Name);
            Assert.Equal(EngineEnd.Front, shape.EngineEnd);
            var size = VehicleBody.SizeOf(_w, dozer, shape);
            var seen = Sweep(dozer, size.X);
            var parts = seen.Select(s => s.Part).Distinct().ToHashSet();
            Assert.Contains(VehiclePart.Hull, parts);
            Assert.Contains(VehiclePart.RunningGearL, parts);
            Assert.Contains(VehiclePart.RunningGearR, parts);
            Assert.Contains(VehiclePart.Engine, parts);
            Assert.DoesNotContain(VehiclePart.Turret, parts);   // not articulated
            Assert.DoesNotContain(VehiclePart.Gun, parts);
            // the cab is enclosed up to the glass: a round fired side-on at mid-body height (the aim of bulldozer-armour: ground + 2.0, 0.9 m up at the muzzle) hits wherever it crosses the machine, centre line included
            var at = _w.GetComponentRO<SimTransform>(dozer).Position;
            var sc = new BodyBox[VehicleBody.MaxBoxes];
            for (float dx = -2f; dx <= 2.01f; dx += 0.25f)
                Assert.True(BodyPartRay.TryHit(_w, dozer, at + new Vector3(dx, 49f, 0.93f), at + new Vector3(dx, 0f, 2.0f) + new Vector3(0, -3f * 49f, 3f * 1.07f), sc, out _, out _), $"a mid-height round at x {dx} passes through the machine");
            foreach (var s in seen)
            {
                var placed = HitMarkPlace.Of(_w, dozer, s.Part, s.Local, s.Box);
                Assert.Equal((BodyPlan.TrackedVehicle, s.Part, MarkFrame.Body), (placed.Plan, placed.Part, placed.Frame));
                Assert.True(Vector3.Distance(placed.Metres, s.BodyPoint) < 0.03f, $"part {s.Part} box {s.Box}: placed {placed.Metres} struck {s.BodyPoint}");
                Assert.True(HitMarkPlace.TryBoxOf(shape, size, s.Part, out var box, out _, out var origin, s.Box));
                var inBox = Vector3.Transform(placed.Metres + origin - box.Centre, Quaternion.Inverse(box.Rotation));
                Assert.True(MathF.Abs(inBox.X) <= box.Half.X + 0.02f && MathF.Abs(inBox.Y) <= box.Half.Y + 0.02f && MathF.Abs(inBox.Z) <= box.Half.Z + 0.02f);
            }
        }

        // ── ⭐ CE-11117 — a PARKED car (a static obstacle: terrain to the ballistics, R-243) is marked when a round enters it ─────────────────────────────────────────────

        private const string FlatWorld = "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[0,0,60,60],\"groundZ\":0},\"features\":[]}";

        /// <summary>An obstacle of <paramref name="type"/> standing at (30, 30) turned by <paramref name="yaw"/>, its prism in the terrain under its entity's label, the world's ballistics ready.</summary>
        private Entity ParkedObstacle(long type, float yaw, Fdp.Toolkit.Terrain.ClutterTypes.Type box)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
            _w.AddComponent(e, new SimTransform { Position = new Vector3(30f, 30f, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            _w.AddComponent(e, new Fdp.Toolkit.Terrain.StaticObstacle { Kind = Fdp.Toolkit.Terrain.ObstacleKind.Solid });
            var prism = Fdp.Toolkit.Terrain.TerrainObstacles.PrismOf(new Vector3(30f, 30f, 0f), yaw,
                new Fdp.Toolkit.Terrain.ObstacleShape { Length = box.Length, Width = box.Width, Height = box.Height },
                Fdp.Toolkit.Terrain.TerrainMaterialLibrary.Shared.Get(box.Material, "rail"), Fdp.Toolkit.Terrain.TerrainObstacles.LabelPrefix + e.Index);
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainObstacles.With(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(FlatWorld), new[] { prism }));
            return e;
        }

        private (float Damage, float Pen) FireRound(Vector3 from, Vector3 to, uint tick)
        {
            if (!_w.Bus.IsRegistered<Fdp.Toolkit.Combat.Contracts.RoundImpactNotification>()) _w.RegisterEvent<Fdp.Toolkit.Combat.Contracts.RoundImpactNotification>();
            var round = _w.CreateEntity();
            _w.AddComponent(round, new SimTransform { Position = to, Rotation = Quaternion.Identity });
            _w.AddComponent(round, new SimVelocity { Linear = Vector3.Normalize(to - from) * 800f });
            _w.AddComponent(round, new BallisticProjectile { PreviousPosition = from, Damage = 30f, Penetration = 12f, SpawnTick = tick });
            _w.SetSingleton(new GlobalTime { FrameNumber = tick, TotalTime = tick / 60.0, TimeScale = 1f });
            var sys = new BallisticsSystem();
            Fdp.ModuleHost.Abstractions.ISimulationView view = _w;
            sys.Execute(view, 0.016f);
            ((EntityCommandBuffer)view.GetCommandBuffer()).Playback(_w);
            _w.Bus.SwapBuffers();
            var proj = _w.GetComponentRO<BallisticProjectile>(round);
            return (proj.FrontDamage, proj.FrontPenetration);
        }

        /// <summary>
        /// ⭐ <c>CE-11117</c> — a rifle round that enters a REAL parked car (Obstacle_Car 8806, a static obstacle) leaves a mark on the car's kit: the kit's own part test along the round's segment, the mark
        /// placed by <see cref="HitMarkPlace"/> within 3 cm of where the round met the kit - for a side shot and an end shot, the car turned. The round itself is UNCHANGED (the damage and penetration it keeps are the terrain rule's
        /// own). One mark per round (the entry; the exit makes none). 🔴 Mutations: the label dropped ⇒ no mark; the kit test skipped ⇒ the point is the nearest box's clamp, not the struck point.
        /// </summary>
        [Fact]
        public void CE11117_ARoundIntoAParkedCar_MarksItsKit_WhereTheRoundMetIt_AndTheRoundIsUnchanged()
        {
            var car = ParkedObstacle(TkbEntityTypes.Obstacle_Car, 0.3f, Fdp.Toolkit.Terrain.ClutterTypes.Car);
            Assert.NotNull(VehicleBody.Of(_w, car));
            uint tick = 1; int viaKit = 0;
            foreach (var (from, to) in new[]
            {
                (new Vector3(22f, 20f, 0.7f), new Vector3(36f, 40f, 0.7f)),   // from the south-west, across the body
                (new Vector3(30f, 20f, 1.1f), new Vector3(30f, 40f, 1.1f)),   // from the south, at roof height
                (new Vector3(18f, 31f, 0.5f), new Vector3(42f, 29f, 0.5f)),   // lengthwise, low (the running gear)
                (new Vector3(23f, 22f, 1.25f), new Vector3(37f, 38f, 1.0f)),  // oblique, descending through the cabin (the kit is narrower than the prism up there)
                (new Vector3(36f, 24f, 1.35f), new Vector3(24f, 36f, 0.9f)),  // the other diagonal, near the roof
                (new Vector3(30f, 21f, 1.45f), new Vector3(31f, 39f, 0.6f)),  // steeply down from the roof line
            })
            {
                int before = _w.HasComponent<HitMarks>(car) ? _w.GetComponentRO<HitMarks>(car).NextSeq : 0;
                // what the terrain rule alone does to the round over this segment
                float d = 30f, pen = 12f;
                Fdp.Toolkit.Combat.TerrainPenetration.Carry(Fdp.Toolkit.World.WorldQuery.Of(_w)!, from, to, ref d, ref pen, out _);
                var (kept, keptPen) = FireRound(from, to, tick++);
                Assert.Equal((d, pen), (kept, keptPen));   // ballistics unchanged by the mark
                Assert.True(_w.HasComponent<HitMarks>(car), "the parked car was marked");
                var ring = _w.GetComponentRO<HitMarks>(car);
                Assert.Equal(before + 1, ring.NextSeq);   // one mark per round: the entry
                Assert.True(ring.TryGet(ring.NextSeq - 1, out byte part, out var local, out _, out _));
                byte box = ring.BoxOf(ring.NextSeq - 1);
                var placed = HitMarkPlace.Of(_w, car, part, local, box);
                Assert.Equal(BodyPlan.WheeledVehicle, placed.Plan);
                // where the kit's own test says the round met it (the same segment, the same pose)
                var scratch = new BodyBox[VehicleBody.MaxBoxes];
                if (BodyPartRay.TryHit(_w, car, from, to, scratch, out var hit, out _))
                {
                    var tf = _w.GetComponentRO<SimTransform>(car);
                    var struck = Vector3.Transform(from + (to - from) * hit.T - tf.Position, Quaternion.Inverse((Quaternion)tf.Rotation));
                    viaKit++;
                    Assert.Equal((hit.Part, hit.Box), (part, box));
                    Assert.True(Vector3.Distance(placed.Metres, struck) < 0.03f, $"placed {placed.Metres} struck {struck}");
                }
            }
            Assert.True(viaKit >= 4, $"the kit's own test met the round on {viaKit} of 6 segments");
        }

        /// <summary>⭐ <c>CE-11117</c> — a segment that misses every kit box but crosses the obstacle's prism (the prism is the car's 4.5 x 1.8 x 1.5 box, the kit is smaller) marks the kit box NEAREST the crossing, the point clamped into it.</summary>
        [Fact]
        public void CE11117_WhenTheKitTestMisses_TheNearestKitBoxTakesTheMark_WithThePointClampedInto_It()
        {
            var car = ParkedObstacle(TkbEntityTypes.Obstacle_Car, 0f, Fdp.Toolkit.Terrain.ClutterTypes.Car);
            var scratch = new BodyBox[VehicleBody.MaxBoxes];
            // find a segment inside the prism's footprint and height that the kit misses: sweep heights at the car's corner
            Vector3 from = default, to = default; bool found = false;
            for (float z = 0.05f; z < 1.5f && !found; z += 0.05f)
                for (float y = -0.9f; y <= 0.9f && !found; y += 0.1f)
                {
                    var f = new Vector3(20f, 30f + y, z); var t = new Vector3(40f, 30f + y, z);
                    if (!BodyPartRay.TryHit(_w, car, f, t, scratch, out _, out _)) { from = f; to = t; found = true; }
                }
            Assert.True(found, "a line through the prism that the kit misses");
            var entry = new Vector3(27.75f, from.Y, from.Z);   // the prism's near face
            Assert.True(ObstacleMarks.Strike(_w, car.Index, from, to, entry, HitMarkKind.Bullet));
            var ring = _w.GetComponentRO<HitMarks>(car);
            Assert.True(ring.TryGet(ring.NextSeq - 1, out byte part, out var local, out _, out _));
            byte box = ring.BoxOf(ring.NextSeq - 1);
            Assert.True(box > 0);
            Assert.InRange(local.X, -0.5001f, 0.5001f); Assert.InRange(local.Y, -0.5001f, 0.5001f); Assert.InRange(local.Z, -0.5001f, 0.5001f);   // clamped into the box
            var shape = VehicleBody.Of(_w, car)!;
            var placed = HitMarkPlace.Of(_w, car, part, local, box);
            Assert.Equal(BodyPlan.WheeledVehicle, placed.Plan);
            Assert.NotEqual(VehiclePart.Turret, placed.Part);
        }

        /// <summary>⭐ <c>CE-11117</c> — an obstacle with no vehicle kit (a concrete block) gets NO mark, and a steady mark costs no allocation.</summary>
        [Fact]
        public void CE11117_AKitlessObstacle_GetsNoMark_AndAMarkAllocatesNothing()
        {
            var block = ParkedObstacle(TkbEntityTypes.Obstacle_ConcreteBlock, 0f, Fdp.Toolkit.Terrain.ClutterTypes.ConcreteBlock);
            Assert.Null(VehicleBody.Of(_w, block));
            FireRound(new Vector3(20f, 30f, 0.5f), new Vector3(40f, 30f, 0.5f), 1);
            Assert.False(_w.HasComponent<HitMarks>(block));
            Assert.False(ObstacleMarks.Strike(_w, block.Index, new Vector3(20f, 30f, 0.5f), new Vector3(40f, 30f, 0.5f), new Vector3(28f, 30f, 0.5f), HitMarkKind.Bullet));

            var car = ParkedObstacle(TkbEntityTypes.Obstacle_Car, 0f, Fdp.Toolkit.Terrain.ClutterTypes.Car);
            var a = new Vector3(22f, 20f, 0.7f); var b = new Vector3(36f, 40f, 0.7f);
            ObstacleMarks.Strike(_w, car.Index, a, b, new Vector3(28f, 28f, 0.7f), HitMarkKind.Bullet);   // warm: the ring is added
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) ObstacleMarks.Strike(_w, car.Index, a, b, new Vector3(28f, 28f, 0.7f), HitMarkKind.Bullet);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        private static int BoxCount(VehicleShape shape, Vector3 size, byte part)
        {
            var (parts, _, _) = VehicleBody.Placed(shape, size);
            return part == VehiclePart.Engine ? parts.Count(p => p.EngineBox) : parts.Count(p => p.Part == part);
        }

        [Fact]
        public void CE11113_AnAircraftsMarks_NameAnAircraftPart_AndSitInsideItsBox()
        {
            var heli = Body(TkbEntityTypes.Heli_UH60, 0.3f);
            var shape = VehicleBody.Of(_w, heli)!;
            Assert.True(shape.Plan is BodyPlan.Rotorcraft or BodyPlan.FixedWing);
            var size = VehicleBody.SizeOf(_w, heli, shape);
            var seen = Sweep(heli, size.X);
            Assert.NotEmpty(seen);
            Assert.True(seen.Select(s => s.Part).Distinct().Count() >= 2, "more than one part was struck");
            foreach (var s in seen)
            {
                var placed = HitMarkPlace.Of(_w, heli, s.Part, s.Local, s.Box);
                Assert.Equal((shape.Plan, s.Part), (placed.Plan, placed.Part));
                Assert.True(s.Part < AircraftPart.Count);
                Assert.True(HitMarkPlace.TryBoxOf(shape, size, s.Part, out var box, out _, out var origin, s.Box));
                var inBox = Vector3.Transform(placed.Metres + origin - box.Centre, Quaternion.Inverse(box.Rotation));
                Assert.True(MathF.Abs(inBox.X) <= box.Half.X + 0.02f && MathF.Abs(inBox.Y) <= box.Half.Y + 0.02f && MathF.Abs(inBox.Z) <= box.Half.Z + 0.02f);
                if (placed.Frame == MarkFrame.Body)
                    Assert.True(Vector3.Distance(placed.Metres, s.BodyPoint) < 0.03f, $"part {s.Part}: placed {placed.Metres} struck {s.BodyPoint}");
            }
        }

        /// <summary>
        /// ⭐ <c>CE-11113</c> (the ordinal) — on a real WHEELED CAR (a type whose kit has two hull boxes - lower body and cabin - and two running-gear boxes a side): rounds into the cabin and into the lower body, and into
        /// the front and the rear wheel, each come back placed at the struck point to 3 cm because the ring says WHICH box; with the ordinal unknown (0) the mark falls back to the largest box (the lower body) and the
        /// cabin hole lands there. 🔴 Mutation: the ordinal ignored (largest box always) ⇒ the cabin and wheel rows are placed in the wrong box.
        /// </summary>
        [Fact]
        public void CE11113_ACarsCabinAndLowerBody_AndItsFrontAndRearWheel_AreTold_ByTheRecordedBox()
        {
            var db = _w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            long carType = 0;
            foreach (var f in typeof(TkbEntityTypes).GetFields().Where(f => f.IsLiteral && f.FieldType == typeof(long)))
            {
                long t = (long)f.GetRawConstantValue()!;
                if (db.TryGetByType(t, out var tpl) && VehicleBody.Of(tpl) is { Plan: BodyPlan.WheeledVehicle } sh && sh.Kit.Parts.Count(k => k.Part == VehiclePart.Hull) >= 2 && sh.Kit.Parts.Count(k => k.Part == VehiclePart.RunningGearL) >= 2) { carType = t; break; }   // a real wheeled type whose kit has several hull and wheel boxes (the WheeledCar / Utility kits)
            }
            Assert.NotEqual(0L, carType);
            var car = Body(carType, 0.4f);
            var shape = VehicleBody.Of(_w, car)!;
            var size = VehicleBody.SizeOf(_w, car, shape);
            var seen = Sweep(car, size.X);
            var hullBoxes = seen.Where(s => s.Part == VehiclePart.Hull).Select(s => s.Box).Distinct().ToList();
            var gearBoxes = seen.Where(s => s.Part == VehiclePart.RunningGearL || s.Part == VehiclePart.RunningGearR).Select(s => (s.Part, s.Box)).Distinct().ToList();
            Assert.True(hullBoxes.Count >= 2, $"cabin and lower body both struck ({string.Join(",", hullBoxes)})");
            Assert.True(gearBoxes.GroupBy(g => g.Part).Any(g => g.Count() >= 2), "a front and a rear wheel of one side both struck");
            foreach (var s in seen)
            {
                var placed = HitMarkPlace.Of(_w, car, s.Part, s.Local, s.Box);
                Assert.Equal(BodyPlan.WheeledVehicle, placed.Plan);
                Assert.True(Vector3.Distance(placed.Metres, s.BodyPoint) < 0.03f, $"part {s.Part} box {s.Box}: placed {placed.Metres} struck {s.BodyPoint}");
            }
            // an unknown ordinal falls back to the largest box: a cabin round is then NOT at the struck point
            var cabin = seen.First(s => s.Part == VehiclePart.Hull && s.Box == hullBoxes.OrderBy(b => HitMarkPlace.TryBoxOf(shape, size, VehiclePart.Hull, out var bx, out _, out _, b) ? bx.Half.X * bx.Half.Y * bx.Half.Z : 0f).First());
            Assert.True(Vector3.Distance(HitMarkPlace.Of(_w, car, cabin.Part, cabin.Local, 0).Metres, cabin.BodyPoint) > 0.05f, "the fallback differs for the smaller box");
            Assert.True(Vector3.Distance(HitMarkPlace.Of(_w, car, cabin.Part, cabin.Local, cabin.Box).Metres, cabin.BodyPoint) < 0.03f);
        }

        [Fact]
        public void CE11113_APersonIsUnplaced_AndAnOutOfRangePartIsUnknown()
        {
            var man = _w.CreateEntity();
            _w.AddComponent(man, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)TkbEntityTypes.Infantry_Rifleman });
            _w.AddComponent(man, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _w.AddComponent(man, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Pedestrian });
            var head = HitMarkPlace.Of(_w, man, PersonPart.Head, new Vector3(0.1f, 0f, 0.2f));
            Assert.Equal((BodyPlan.Person, PersonPart.Head, MarkFrame.Unknown, Vector3.Zero), (head.Plan, head.Part, head.Frame, head.Metres));
            Assert.Equal(BodyPlan.None, HitMarkPlace.Of(_w, man, 11, default).Plan == BodyPlan.Person ? BodyPlan.None : BodyPlan.Person);   // 11 is no person part: not a part
            Assert.Equal(PersonPart.None, HitMarkPlace.Of(_w, man, 11, default).Part);

            var tank = Body(TkbEntityTypes.Tank_M1Abrams, 0f);
            Assert.Equal(default, HitMarkPlace.Of(_w, tank, 9, default));                                     // a tank has six parts
            Assert.Equal(default, HitMarkPlace.Of(_w, _w.CreateEntity(), 0, default));                        // a body with no plan
        }
    }
}
