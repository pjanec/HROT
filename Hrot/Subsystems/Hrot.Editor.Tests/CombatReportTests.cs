using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Terrain;
using Hrot.Editor.DebugApi;
using Xunit;

namespace Hrot.Editor.Tests
{
    /// <summary>
    /// ⭐ Tuning T-4 — <c>GET /combat/shots</c> reads the shot log the combat systems write; <c>GET /perception/los</c> explains the
    /// line of sight with the same strategy perception composes (📄 docs/DESIGN_Terrain_Combat_Tuning.md §4).
    /// </summary>
    public sealed class CombatReportTests
    {
        [Fact]
        public void Shots_ReadTheLog_NewestFirst_FilteredByShooter_WithNetworkIds()
        {
            using var world = new EntityRepository();
            var map = new NetworkEntityMap();
            var a = world.CreateEntity(); map.Register(1001, a);
            var b = world.CreateEntity(); map.Register(1002, b);
            Assert.Contains("no round has been fired", (string?)CombatReport.Shots(world, map, 20, null, null)["note"]);

            var log = ShotLog.For(world);
            log.Add(new ShotRecord { Shooter = a, Target = b, Bullet = new Entity(50, 1), Penetration = 5f, PenetrationSource = "Explicit: mount" });
            log.Add(new ShotRecord { Shooter = b, Target = a, Bullet = new Entity(51, 1) });
            var all = (JsonArray)CombatReport.Shots(world, map, 20, null, null)["shots"]!;
            Assert.Equal(2, all.Count);
            Assert.Equal(1002L, (long?)all[0]!["shooter"]);          // newest first
            var mine = (JsonArray)CombatReport.Shots(world, map, 20, 1001, null)["shots"]!;
            var shot = Assert.Single(mine)!;
            Assert.Equal(1002L, (long?)shot["target"]);
            Assert.Equal("InFlight", (string?)shot["outcome"]);
            Assert.Equal("Explicit: mount", (string?)shot["penetrationSource"]);
        }

        [Fact]
        public void Los_ExplainsTheWallThatHidesTheTarget_AndTheClearLine()
        {
            using var world = new EntityRepository();
            world.RegisterComponent<SimTransform>();
            world.RegisterComponent<PhysicsCollider>();
            world.RegisterManagedComponent<TerrainWorld>();
            world.SetSingletonManaged(TerrainWorldParser.Parse("""
            { "type": "FeatureCollection", "features": [
              { "type": "Feature", "properties": { "kind": "wall", "height": 3, "label": "W" }, "geometry": { "type": "LineString", "coordinates": [[10,-5],[10,5]] } } ] }
            """));
            var map = new NetworkEntityMap();
            Entity At(int id, float x, float y)
            {
                var e = world.CreateEntity();
                world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
                map.Register(id, e);
                return e;
            }
            At(1, 0, 0); At(2, 20, 0); At(3, 0, 20);

            var hidden = CombatReport.Los(world, map, 1, 2);
            Assert.False((bool)hidden["visible"]!);
            Assert.Contains("not seen", (string?)hidden["verdict"]);
            var firstPoint = hidden["points"]![0]!;
            Assert.Contains("terrain", (string?)firstPoint["verdict"]);
            Assert.Equal("W", (string?)firstPoint["crossed"]![0]!["label"]);
            Assert.Equal(1.7f, (float)hidden["eyeHeight"]!, 3);

            var clear = CombatReport.Los(world, map, 1, 3);
            Assert.True((bool)clear["visible"]!);
            Assert.Equal(3, ((JsonArray)clear["points"]!).Count);   // a standing soldier's three body points

            Assert.NotNull(CombatReport.Los(world, map, 1, 99)["error"]);
        }

        /// <summary>
        /// ⭐ B-2 (CE-4798, B2-6) — a hit on a SCORING FACE adds <c>zone</c>, <c>score</c>, <c>faceX</c>, <c>faceY</c> (mm) to the shot row beside the kept <c>ring</c>; a hit off the face has a null zone; the numbers are
        /// language-neutral (read under cs-CZ the JSON carries no decimal comma).
        /// </summary>
        [Fact]
        public void Shots_AHitOnAScoringFace_CarriesZoneScoreAndTheStrikeInMm_UnderCsCz()
        {
            var saved = (System.Globalization.CultureInfo.CurrentCulture, System.Globalization.CultureInfo.CurrentUICulture);
            try
            {
                var cz = new System.Globalization.CultureInfo("cs-CZ");
                System.Globalization.CultureInfo.CurrentCulture = cz; System.Globalization.CultureInfo.CurrentUICulture = cz;
                using var world = new EntityRepository();
                world.RegisterComponent<SimTransform>();
                world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
                var db = new Fdp.Toolkit.Tkb.TkbDatabase();
                var t = new Fdp.Interfaces.TkbTemplate("sil", 9700);
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto { Length = 0.3f, Width = 0.7f, Height = 1.7f });
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.ScoringFaceDto
                {
                    FaceCentreZ = 1.0f, Width = 0.5f, Height = 1.0f,
                    Zones = { new Fdp.Toolkit.Tkb.Domain.ScoringZoneDto { Name = "chest", Shape = Fdp.Toolkit.Tkb.Domain.ZoneShape.Circle, SizeX = 0.1f, Score = 10 } },
                });
                db.Register(t);
                world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
                var map = new NetworkEntityMap();
                var shooter = world.CreateEntity(); map.Register(1, shooter);
                var face = world.CreateEntity(); map.Register(2, face);
                world.AddComponent(face, new SimTransform { Position = new Vector3(50f, 5f, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, System.MathF.PI) });
                world.AddComponent(face, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)9700 });
                var log = ShotLog.For(world);
                var muzzle = new Vector3(10f, 5f, 1f); var aim = new Vector3(49.85f, 5f, 1f);
                var hit = log.Add(new ShotRecord { Shooter = shooter, Target = face, Bullet = new Entity(50, 1), Muzzle = muzzle, Aim = aim });
                var off = log.Add(new ShotRecord { Shooter = shooter, Target = face, Bullet = new Entity(51, 1), Muzzle = muzzle, Aim = aim });
                ShotLog.End(hit, ShotOutcome.Hit, 1, new Vector3(49.85f, 4.9625f, 1.0471f)); hit.HitEntity = face;   // 37.5 mm to the shooter's right (world -y... here +x_face = -y), 47.1 mm up
                ShotLog.End(off, ShotOutcome.Hit, 1, new Vector3(49.85f, 5.4f, 1.0f)); off.HitEntity = face;          // 40 cm to the left: off the 50 cm face's ... 0.4 > 0.25 ⇒ off
                var rows = (JsonArray)CombatReport.Shots(world, map, 20, null, null)["shots"]!;
                var offRow = rows[0]!; var hitRow = rows[1]!;                                                          // newest first
                Assert.Equal("chest", (string?)hitRow["zone"]); Assert.Equal(10, (int?)hitRow["score"]);
                Assert.Equal(37.5, hitRow["faceX"]!.GetValue<double>(), 1); Assert.Equal(47.1, hitRow["faceY"]!.GetValue<double>(), 1);
                Assert.Null(hitRow["ring"]);                                                                           // no archery shorthand: no ring
                Assert.Null((string?)offRow["zone"]); Assert.Null(offRow["score"]);
                Assert.Contains("\"faceX\":37.5", hitRow.ToJsonString());   // a dot, never a decimal comma
            }
            finally { System.Globalization.CultureInfo.CurrentCulture = saved.CurrentCulture; System.Globalization.CultureInfo.CurrentUICulture = saved.CurrentUICulture; }
        }

        /// <summary>
        /// ⭐ B-3 (CE-4799, B3-8) — when the round has an <c>AimedShot</c> record the row's zone / score / faceX / faceY come FROM it (ONE source) and it gains <c>trace</c> (the points filled) and, for a MISS, <c>closest</c> (the face's unit id);
        /// a hit has none. Read under cs-CZ the numbers are plain JSON numbers.
        /// </summary>
        [Fact]
        public void Shots_TheRowTakesItsFaceFieldsFromTheAimedShotRecord_AMissNamesItsClosestFace_UnderCsCz()
        {
            var saved = (System.Globalization.CultureInfo.CurrentCulture, System.Globalization.CultureInfo.CurrentUICulture);
            try
            {
                var cz = new System.Globalization.CultureInfo("cs-CZ");
                System.Globalization.CultureInfo.CurrentCulture = cz; System.Globalization.CultureInfo.CurrentUICulture = cz;
                using var world = new EntityRepository();
                world.RegisterComponent<SimTransform>(); world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(); world.RegisterComponent<AimedShot>();
                var db = new Fdp.Toolkit.Tkb.TkbDatabase();
                var t = new Fdp.Interfaces.TkbTemplate("sil", 9701);
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto { Length = 0.3f, Width = 0.7f, Height = 1.7f });
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.ScoringFaceDto
                {
                    FaceCentreZ = 1.0f, Width = 0.5f, Height = 1.0f,
                    Zones = { new Fdp.Toolkit.Tkb.Domain.ScoringZoneDto { Name = "chest", Shape = Fdp.Toolkit.Tkb.Domain.ZoneShape.Circle, SizeX = 0.1f, Score = 10 } },
                });
                db.Register(t);
                world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
                var map = new NetworkEntityMap();
                var shooter = world.CreateEntity(); map.Register(1, shooter);
                var face = world.CreateEntity(); map.Register(2, face);
                world.AddComponent(face, new SimTransform { Position = new Vector3(50f, 5f, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, System.MathF.PI) });
                world.AddComponent(face, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)9701 });
                var log = ShotLog.For(world);
                var hitRound = world.CreateEntity(); var missRound = world.CreateEntity();
                var hit = log.Add(new ShotRecord { Shooter = shooter, Target = face, Bullet = hitRound });
                var miss = log.Add(new ShotRecord { Shooter = shooter, Target = face, Bullet = missRound });
                ShotLog.End(hit, ShotOutcome.Hit, 1, new Vector3(49.85f, 4.99f, 1.01f)); hit.HitEntity = face;   // the B-2 computation would say x = 10 mm, y = 10 mm
                ShotLog.End(miss, ShotOutcome.StoppedByTerrain, 1, new Vector3(60f, 5f, 0f));
                var a = world.CreateEntity();   // the record says otherwise: chest, 10, at (37 mm, 21 mm), 15 points
                world.AddComponent(a, new AimedShot { Round = hitRound, Target = face, Outcome = AimedShotOutcome.Hit, Zone = 0, Score = 10, FaceX = 37, FaceY = 21, Points = 15, ShotIndex = 4 });
                var b = world.CreateEntity();
                world.AddComponent(b, new AimedShot { Round = missRound, Target = face, Outcome = AimedShotOutcome.Miss, Zone = -1, FaceX = 1000, FaceY = -5, Points = 15 });
                var rows = (JsonArray)CombatReport.Shots(world, map, 20, null, null)["shots"]!;
                var missRow = rows[0]!; var hitRow = rows[1]!;
                Assert.Equal("chest", (string?)hitRow["zone"]); Assert.Equal(10, (int?)hitRow["score"]); Assert.Equal(37d, hitRow["faceX"]!.GetValue<double>()); Assert.Equal(21d, hitRow["faceY"]!.GetValue<double>());
                Assert.Equal(15, (int?)hitRow["trace"]); Assert.Null(hitRow["closest"]); Assert.Equal(4, (int?)hitRow["shotIndex"]);   // ⭐ ui NOTE — the row names the start line's trace point
                Assert.Null(missRow["zone"]); Assert.Null(missRow["score"]); Assert.Equal(2L, (long?)missRow["closest"]); Assert.Equal(15, (int?)missRow["trace"]);
                Assert.Contains("\"faceX\":37", hitRow.ToJsonString());
            }
            finally { System.Globalization.CultureInfo.CurrentCulture = saved.CurrentCulture; System.Globalization.CultureInfo.CurrentUICulture = saved.CurrentUICulture; }
        }

        /// <summary>
        /// ⭐⭐ CE-3533 (§26 D-2) — on the split the record is the BRAIN's and the muscle holds a COPY with no round (a round has no network id), so the muscle's shot row finds it by the SHOT: the shooter, the
        /// request and the burst index. Measured before: every mk-positions stance row failed on the split (the rows had no record). 🔴 Red-proof (compiles): the <c>TryByShot</c> arm removed ⇒ the row has no stance ⇒ red.
        /// </summary>
        [Fact]
        public void CE3533_AShotRow_FindsTheBrainsCopy_ByTheShot_NotByTheRound()
        {
            using var world = new EntityRepository();
            world.RegisterComponent<SimTransform>(); world.RegisterComponent<AimedShot>();
            var map = new NetworkEntityMap();
            var shooter = world.CreateEntity(); map.Register(1, shooter);
            var log = ShotLog.For(world);
            var round = world.CreateEntity();
            var other = log.Add(new ShotRecord { Shooter = shooter, Bullet = world.CreateEntity(), RequestId = 41, BurstIndex = 0 });   // another shot of his: not this copy
            var row = log.Add(new ShotRecord { Shooter = shooter, Bullet = round, RequestId = 42, BurstIndex = 1 });
            ShotLog.End(other, ShotOutcome.StoppedByTerrain, 1, new Vector3(60f, 5f, 0f));
            ShotLog.End(row, ShotOutcome.StoppedByTerrain, 1, new Vector3(60f, 5f, 0f));
            var copy = world.CreateEntity();   // the brain's record, copied here: no Round
            world.AddComponent(copy, new AimedShot { Round = Entity.Null, Shooter = shooter, RequestId = 42, BurstIndex = 1, Outcome = AimedShotOutcome.Miss, Zone = -1, Stance = 2, Steadiness = 0.75f, Points = 9, ShotIndex = 6 });
            var rows = (JsonArray)CombatReport.Shots(world, map, 20, null, null)["shots"]!;
            var newest = rows[0]!; var older = rows[1]!;
            Assert.Equal((2, 0.75d, 9, 6), ((int?)newest["stance"], newest["steadiness"]!.GetValue<double>(), (int?)newest["trace"], (int?)newest["shotIndex"]));
            Assert.Null(older["stance"]);   // request 41 has no record
        }
    }
}
