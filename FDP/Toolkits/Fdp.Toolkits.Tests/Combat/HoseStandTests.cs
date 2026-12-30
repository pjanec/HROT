using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Tests.Combat
{
    /// <summary>⭐ <c>CE-2615</c> (DESIGN_Water_Jets_And_Firefighting §6.2 F-2) — where a firefighter can put his hose's water INTO a burning room from.</summary>
    public sealed class HoseStandTests : IDisposable
    {
        private readonly TerrainWorld _t;
        private readonly int _house;
        private readonly BuildingLayout _l;
        private readonly EntityRepository _w = new();

        public HoseStandTests()
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            _t = TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "bt-range.world.geojson")), "bt-range", TerrainAssets.ForFolder(folder));
            _house = _t.Buildings.ToList().FindIndex(b => b.Label == "House A");
            _l = BuildingLayoutCache.Of(_t, _house);
            _w.SetSingletonManaged(_t);
        }

        public void Dispose() => _w.Dispose();

        /// <summary>
        /// ⭐ <c>CE-2615</c> — the stream from in front of a ground-floor room's outside opening lands INSIDE that room; from a ring of points round the house some
        /// do and some do not (a blank wall stops the water. ⚠ CE-13350 / R-4460: water on the outside wall no longer douses NOTHING — it douses at <c>FireDousing.ExteriorShare</c> — but this rail is about the HAND LINE's stand, which still aims through an opening); a man INSIDE the house is
        /// never a stand (never inside a burning house); 55 m out the hose falls short (its reach is v²/g ≈ 41 m). 🔒 Red-proofs: the inside-the-room test replaced by "landed anywhere" ⇒ the
        /// blank-wall points pass ⇒ the "some do not" row fails; the in-the-house exclusion removed ⇒ the inside row fails.
        /// </summary>
        [Fact]
        public void CE2615_AHoseStand_PutsTheWaterIntoTheRoom_ThroughAnOpening_NeverFromInside()
        {
            Assert.True(_house >= 0, "the premise: bt-range has House A");
            var sight = EqsTerrainSight.Sight(_w, null);
            Assert.NotNull(sight);
            int room = -1; BuildingPortal door = default;
            for (int i = 0; i < _l.Portals.Count && room < 0; i++)
            {
                var p = _l.Portals[i];
                if (p.Kind == BuildingPortalKind.Stair) continue;
                int inner = p.RoomA == -1 ? p.RoomB : p.RoomB == -1 ? p.RoomA : -1;
                if (inner >= 0 && _l.Rooms[inner].Level == 0 && _l.Rooms[inner].Indoors) { room = inner; door = p; }
            }
            Assert.True(room >= 0, "the premise: a ground-floor room with an opening to the outside");
            var r = _l.Rooms[room];
            var aim = new Vector3(r.Centre.X, r.Centre.Y, r.FloorZ + 1f);
            var outward = new Vector2(door.Centre.X - r.Centre.X, door.Centre.Y - r.Centre.Y);
            outward = Vector2.Normalize(outward);
            var ground = _t.GroundHeightAt(door.Centre.X + outward.X * 5f, door.Centre.Y + outward.Y * 5f);
            var front = new Vector3(door.Centre.X + outward.X * 5f, door.Centre.Y + outward.Y * 5f, ground);
            Assert.True(StreamLandsInsideTest.Reaches(_t, sight, front, aim, _house, room, 1.05f, 20f), $"from 5 m in front of its opening ({front}) the water lands in the room");

            int yes = 0, no = 0;
            for (int k = 0; k < 36; k++)
            {
                float a = k * MathF.PI / 18f;
                var p = new Vector2(r.Centre.X + MathF.Cos(a) * 9f, r.Centre.Y + MathF.Sin(a) * 9f);
                if (BuildingLayoutCache.BuildingAt(_t, p, _t.GroundHeightAt(p.X, p.Y) + 1f) >= 0) continue;   // inside some house: not a ring point
                if (StreamLandsInsideTest.Reaches(_t, sight, new Vector3(p.X, p.Y, _t.GroundHeightAt(p.X, p.Y)), aim, _house, room, 1.05f, 20f)) yes++; else no++;
            }
            Assert.True(yes > 0 && no > 0, $"round the house some points put water in the room and some do not: {yes} do, {no} do not");

            var inside = new Vector3(r.Centre.X, r.Centre.Y, r.FloorZ);
            Assert.False(StreamLandsInsideTest.Reaches(_t, sight, inside, aim, _house, room, 1.05f, 20f), "a man inside the house is never a hose stand");
            var far = new Vector3(door.Centre.X + outward.X * 55f, door.Centre.Y + outward.Y * 55f, _t.GroundHeightAt(door.Centre.X + outward.X * 55f, door.Centre.Y + outward.Y * 55f));
            Assert.False(StreamLandsInsideTest.Reaches(_t, sight, far, aim, _house, room, 1.05f, 20f), "55 m out the hand line falls short (its 20 m/s reaches v²/g ≈ 41 m)");
        }

        /// <summary>
        /// ⭐ <c>CE-2615</c> — the stand filter keeps a point only with a MARGIN (<see cref="StreamLandsInsideTest.ReachesWithMargin"/>): the water must get in from the nozzle AND
        /// from the barrel reach ahead, each a little to either side. 📌 Measured on ff-one-fireman: one trace from the feet slipped through an opening's edge while the real
        /// stream, leaving the muzzle 0.6 m ahead, hit the wall beside it. ⇒ the centred front stand still passes; a sweep along the house finds single-trace passes the margin
        /// rejects; every margin pass is a single-trace pass. 🔒 Red-proof: the margin reduced to the one trace ⇒ the "rejects some edge passes" row fails.
        /// </summary>
        [Fact]
        public void CE2615_AHoseStand_NeedsAMargin_NotAPassOnTheOpeningsEdge()
        {
            var sight = EqsTerrainSight.Sight(_w, null);
            int room = -1; BuildingPortal door = default;
            for (int i = 0; i < _l.Portals.Count && room < 0; i++)
            {
                var p = _l.Portals[i];
                if (p.Kind == BuildingPortalKind.Stair) continue;
                int inner = p.RoomA == -1 ? p.RoomB : p.RoomB == -1 ? p.RoomA : -1;
                if (inner >= 0 && _l.Rooms[inner].Level == 0 && _l.Rooms[inner].Indoors) { room = inner; door = p; }
            }
            Assert.True(room >= 0, "the premise: a ground-floor room with an opening to the outside");
            var r = _l.Rooms[room];
            var aim = new Vector3(r.Centre.X, r.Centre.Y, r.FloorZ + 1f);
            var outward = Vector2.Normalize(new Vector2(door.Centre.X - r.Centre.X, door.Centre.Y - r.Centre.Y));
            var across = new Vector2(-outward.Y, outward.X);
            var c5 = new Vector2(door.Centre.X + outward.X * 5f, door.Centre.Y + outward.Y * 5f);
            Assert.True(StreamLandsInsideTest.ReachesWithMargin(_t, sight, new Vector3(c5.X, c5.Y, _t.GroundHeightAt(c5.X, c5.Y)), aim, _house, room, 1.05f, 20f),
                "from 5 m straight in front of the opening the water gets in with the margin");
            int edge = 0, both = 0;
            for (int d = 4; d <= 12; d += 2)
                for (int k = -40; k <= 40; k++)
                {
                    var p = new Vector2(door.Centre.X + outward.X * d + across.X * k * 0.1f, door.Centre.Y + outward.Y * d + across.Y * k * 0.1f);
                    var feet = new Vector3(p.X, p.Y, _t.GroundHeightAt(p.X, p.Y));
                    bool one = StreamLandsInsideTest.Reaches(_t, sight, feet, aim, _house, room, 1.05f, 20f);
                    bool margin = StreamLandsInsideTest.ReachesWithMargin(_t, sight, feet, aim, _house, room, 1.05f, 20f);
                    Assert.False(margin && !one, $"a margin pass is always a single-trace pass ({feet})");
                    if (one && !margin) edge++;
                    if (margin) both++;
                }
            Assert.True(edge > 0, $"the margin rejects some passes on the opening's edge: {edge} rejected, {both} kept");
            Assert.True(both > 0, $"and keeps the clear ones: {both}");
        }
    }
}
