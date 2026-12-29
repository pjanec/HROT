using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Perception.Signatures;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tests.Combat
{
    /// <summary>
    /// ⭐⭐ <c>CE-3906</c> (docs/designs/weapons/DESIGN_Flame_Weapons.md §10; user ruling R-3135) — A HOUSE BURNS ROOM BY ROOM, on the shipped bt-range's House A (house-2f,
    /// BRICK: two rooms below joined by the open hall door, the east one's stair up to the one room above): a brick room burns its contents; a burning room lights the
    /// room beyond an open door only once age × intensity reaches 60 s, the room up its stair at 30 s; a room already lit is never lit twice; a doused room spreads later.
    /// </summary>
    public sealed class RoomFireTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly TerrainWorld _t;
        private readonly int _house;
        private readonly BuildingLayout _l;
        private readonly int _west, _east, _up;
        private readonly FireSpreadSystem _spread = new();

        public RoomFireTests()
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            _t = TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "bt-range.world.geojson")), "bt-range", TerrainAssets.ForFolder(folder));
            _house = _t.Buildings.ToList().FindIndex(b => b.Label == "House A");
            _l = BuildingLayoutCache.Of(_t, _house);
            var o = _t.Buildings[_house].Position;
            _west = _l.RoomAt(o + new Vector2(2.5f, 4f), 0); _east = _l.RoomAt(o + new Vector2(7f, 4f), 0); _up = _l.RoomAt(o + new Vector2(2.5f, 4f), 1);
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<FireState>();
            _w.RegisterComponent<BuildingDamage>();
            _w.RegisterComponent<NetworkAuthority>();
            _w.RegisterEvent<GroundFireEvent>();
            _w.RegisterEvent<BuildingFireEvent>();
            _w.SetSingletonManaged(_t);
        }

        public void Dispose() => _w.Dispose();

        /// <summary>A building record holding the fire of <paramref name="room"/> lit at <paramref name="since"/> (in the record's frame, as the writer holds it).</summary>
        private Entity Burning(int room, double since, float intensity = 1f)
        {
            Assert.True(BuildingFires.TryOfRoom(_t, _house, _l, room, since, intensity, out var ev));
            var anchor = WallGroups.Anchor(_t, _house);
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = anchor, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new BuildingDamage { Building = _house });
            var f = new FireState();
            f.TryAppend(ev.Spot.Offset(-anchor));
            _w.AddComponent(e, f);
            return e;
        }

        private BuildingFireEvent[] Step(double t)
        {
            _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = t, DeltaTime = 0.1f, TimeScale = 1f });
            _w.Bus.SwapBuffers();
            _spread.Execute(_w, 0.1f);
            _w.Bus.SwapBuffers();
            return _w.ReadEvents<BuildingFireEvent>().ToArray();
        }

        private int RoomOfEvent(in BuildingFireEvent e) => BuildingFires.RoomOf(_l, new Vector3(e.X, e.Y, e.Z));

        /// <summary>
        /// ⭐⭐ W-11 — a BRICK house's room burns its assumed contents (900 s): the house is burnable, the spot is the room's centre a metre over its floor.
        /// </summary>
        [Fact]
        public void CE3906_ABrickRoom_BurnsItsContents()
        {
            Assert.True(_west >= 0 && _east >= 0 && _up >= 0);
            Assert.Contains(_house, BuildingFires.Burnable(_t));
            Assert.True(BuildingFires.TryOfRoom(_t, _house, _l, _west, 100.0, 1f, out var ev));
            Assert.Equal(BuildingFires.ContentsSeconds, ev.Seconds);
            Assert.Equal(_l.Rooms[_west].FloorZ + 1f, ev.Z, 3);
            Assert.Equal(_west, RoomOfEvent(in ev));
        }

        /// <summary>
        /// ⭐⭐ W-13 — through the OPEN hall door: the west room lights the east room only once age × intensity reaches 60 s (not at 50); the east room lights the room
        /// UPSTAIRS at 30 s. 🔴 Red-proof: the delay ignored ⇒ the east room at once; up and down swapped ⇒ the upper room only at 180 s.
        /// </summary>
        [Fact]
        public void CE3906_AFireCrossesAnOpenDoorAt60s_AndClimbsTheStairAt30s()
        {
            Burning(_west, 100.0);
            Assert.DoesNotContain(Step(150.0), e => RoomOfEvent(in e) == _east);
            Assert.Contains(Step(161.0), e => RoomOfEvent(in e) == _east);

            var up = new RoomFireTests();
            up.Burning(up._east, 100.0);
            Assert.DoesNotContain(up.Step(125.0), e => up.RoomOfEvent(in e) == up._up);
            Assert.Contains(up.Step(131.0), e => up.RoomOfEvent(in e) == up._up);
            up.Dispose();
        }

        /// <summary>A burst at <paramref name="at"/> of a warhead with <paramref name="reach"/>, through the area effect system; the rooms it asked alight.</summary>
        private BuildingFireEvent[] Burst(Vector3 at, float reach)
        {
            const long Charge = 6043;
            var db = new TkbDatabase();
            var round = new TkbTemplate("charge", Charge) { DisType = new DISEntityType { Kind = 2 } };
            round.AddDescriptor(new WarheadDto { Kind = WarheadKind.HighExplosive, BlastInjuryRadiusM = 1f, IgnitesWithinM = reach });
            db.Register(round);
            _w.SetSingletonManaged<ITkbDatabase>(db);
            _w.RegisterComponent<Health>();
            _w.RegisterEvent<DetonationNotification>();
            _w.RegisterEvent<DamageAssessedEvent>();
            _w.RegisterEvent<DoorCommandEvent>();
            _w.Bus.Publish(new DetonationNotification { HitX = at.X, HitY = at.Y, HitZ = at.Z, Ammo = Charge });
            _w.Bus.SwapBuffers();
            new AreaEffectSystem().Execute(_w, 0.016f);
            _w.Bus.SwapBuffers();
            return _w.ReadEvents<BuildingFireEvent>().ToArray();
        }

        /// <summary>
        /// ⭐⭐ CE-13311 (IR-6) — a burst 1 m off the east room's volume with a 2 m ignition reach lights THAT room and not the west room beyond it (nor the room
        /// upstairs); the same burst with no reach lights nothing. 🔴 Red-proof: the reach unread (ignition never called) ⇒ nothing lit; the room's distance ignored ⇒
        /// the far room lit too.
        /// </summary>
        [Fact]
        public void CE13311_ABurstLightsTheRoomWithinItsIgnitionReach_AndNotOneBeyond()
        {
            var east = _l.Rooms[_east];
            float maxX = MathF.Max(MathF.Max(east.C0.X, east.C1.X), MathF.Max(east.C2.X, east.C3.X));
            var at = new Vector3(maxX + 1f, east.Centre.Y, east.FloorZ + 0.5f);

            var lit = Burst(at, 2f).Select(e => RoomOfEvent(in e)).ToArray();
            Assert.Contains(_east, lit);
            Assert.DoesNotContain(_west, lit);
            Assert.DoesNotContain(_up, lit);
            Assert.True(BuildingFires.DistanceToRoom(_l, _l.Rooms[_west], at) > 2f);
        }

        /// <summary>⭐ CE-13311 — a warhead with no ignition reach lights nothing, however close.</summary>
        [Fact]
        public void CE13311_AWarheadWithNoIgnitionReach_LightsNothing()
            => Assert.Empty(Burst(new Vector3(_l.Rooms[_east].Centre, _l.Rooms[_east].FloorZ + 0.5f), 0f));

        /// <summary>⭐ CE-13311 — a huge reach lights every INDOOR room in it and never a non-burnable one (the roof level, outdoors).
        /// 🔴 Red-proof: the indoor test dropped ⇒ the roof counted.</summary>
        [Fact]
        public void CE13311_ANonBurnableRoom_IsNeverLit()
        {
            var at = new Vector3(_l.Rooms[_east].Centre, _l.Rooms[_east].FloorZ + 0.5f);
            Assert.Contains(_l.Rooms, r => !r.Indoors && BuildingFires.DistanceToRoom(_l, r, at) < 20f);   // something non-burnable IS in reach
            var lit = Burst(at, 20f);
            int indoors = 0;
            foreach (var r in _l.Rooms) if (r.Indoors) indoors++;
            Assert.Equal(indoors, lit.Count(e => e.Building == _house));
            Assert.All(lit, e => Assert.True(BuildingFires.TryOfRoom(_t, e.Building, BuildingLayoutCache.Of(_t, e.Building),
                BuildingFires.RoomOf(BuildingLayoutCache.Of(_t, e.Building), new Vector3(e.X, e.Y, e.Z)), 0, 1f, out _)));
        }

        /// <summary>
        /// ⭐ W-13 — a DOUSED room (intensity 0.25) crosses the same door four times as late: 60 s / 0.25 = 240 s. 🔴 Red-proof: the intensity left out ⇒ at 61 s.
        /// </summary>
        [Fact]
        public void CE3906_ADousedRoom_CrossesTheDoorLater()
        {
            Burning(_west, 100.0, intensity: 0.25f);
            Assert.DoesNotContain(Step(200.0), e => RoomOfEvent(in e) == _east);
            Assert.Contains(Step(341.0), e => RoomOfEvent(in e) == _east);
        }

        /// <summary>
        /// ⭐⭐ W-12 — the building writer holds ONE fire per room: two rooms ⇒ two spots on the record; the same room again ⇒ nothing; a burnt room is never relit.
        /// 🔴 Red-proof: the per-room test dropped ⇒ the same room takes a second spot.
        /// </summary>
        [Fact]
        public void CE3906_TheRecordHoldsOneFirePerRoom()
        {
            var e = Burning(_west, 100.0);
            var damage = new BuildingDamageSystem();
            _w.RegisterManagedComponent<TerrainObjectKey>();
            _w.RegisterEvent<BuildingDamageEvent>();
            void Light(int room, double t)
            {
                Assert.True(BuildingFires.TryOfRoom(_t, _house, _l, room, t, 1f, out var ev));
                _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = t, DeltaTime = 0.1f, TimeScale = 1f });
                _w.Bus.Publish(ev);
                _w.Bus.SwapBuffers();
                damage.Execute(_w, 0.1f);
                _w.Bus.SwapBuffers();
            }
            Light(_east, 120.0);
            Assert.Equal(2, _w.GetComponentRO<FireState>(e).Count);
            Light(_east, 130.0);
            Light(_west, 2000.0);   // the west room burnt out long ago: never relit
            Assert.Equal(2, _w.GetComponentRO<FireState>(e).Count);
        }

        /// <summary>
        /// ⭐⭐ W-15 — a flame aimed INTO the east room through its open back door (clear of the stair behind it) lights THAT room after 2 s (a brick house: its walls never burn). 🔴 Red-proof: the
        /// into-room path dropped ⇒ nothing lights.
        /// </summary>
        [Fact]
        public void CE3906_AFlameIntoARoom_ThroughItsDoor_LightsThatRoom()
        {
            const long Man = 0x6E31, Fuel = 0x6E32;
            _w.RegisterComponent<TkbIdentity>();
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponAmmo>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("m", Man);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Flamethrower, AmmoGuid = Fuel, InitialAmmunition = 100 } } });
            db.Register(t);
            var f = new Fdp.Interfaces.TkbTemplate("f", Fuel);
            f.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.Incendiary, FlameRangeM = 40f, FlameHalfAngleDeg = 6f, FlameIntensity = 1f, BurnSeconds = 60f, StreamSpeedMps = 19.8f });
            db.Register(f);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var o = _t.Buildings[_house].Position;
            var th = _w.CreateEntity();
            _w.AddComponent(th, new SimTransform { Position = new Vector3(o.X + 10.6f, o.Y + 18f, _t.Buildings[_house].BaseZ), Rotation = Quaternion.Identity });
            _w.AddComponent(th, new TkbIdentity { TkbType = (TkbTypeId)Man });
            _w.AddComponent(th, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, Point = new Vector3(o.X + 5.8f, o.Y + 3f, _t.Buildings[_house].BaseZ + 1.2f), ActiveMount = 0 });
            _w.AddComponent(th, new Fdp.Toolkit.Combat.Components.WeaponAmmo { Count = 1, Load0 = Fuel, LastShotAt0 = double.NegativeInfinity, BurstStartedAt0 = double.NegativeInfinity });
            _w.RegisterComponent<LiquidStream>();
            var flames = new StructureFlameSystem();
            var streams = new LiquidStreamSystem();
            int lit = -1;


            for (double now = 100.1; now < 103.0 && lit < 0; now += 0.1)
            {
                _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = now, DeltaTime = 0.1f, TimeScale = 1f });
                ref var a = ref _w.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponAmmo>(th);
                if (double.IsNegativeInfinity(a.BurstStartedAt0)) a.BurstStartedAt0 = now;
                a.LastShotAt0 = now;
                streams.Execute(_w, 0.1f);
                flames.Execute(_w, 0.1f);
                _w.Bus.SwapBuffers();
                foreach (var ev in _w.ReadEvents<BuildingFireEvent>().ToArray()) lit = RoomOfEvent(in ev);
            }
            Assert.Equal(_east, lit);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3909</c> (R-3136: <i>"it must be able to end up inside a room through a building window, door or a hole"</i>) — a hose stream aimed through the east room's
        /// WINDOW comes down INSIDE, the component naming the house and that room; the same hose aimed a metre and a half along at the SOLID wall is stopped OUTSIDE (Wall,
        /// the house, no room), its landing short of the wall. 🔴 Red-proof: the classification ignoring the footprint ⇒ the window stream reads Aim.
        /// </summary>
        [Fact]
        public void CE3909_AStreamThroughAWindow_LandsInsideTheRoom_TheSameAimAtASolidWall_IsStoppedOutside()
        {
            const long Hose = 0x6E41, Water = 0x6E42;
            _w.RegisterComponent<TkbIdentity>();
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponAmmo>();
            _w.RegisterComponent<LiquidStream>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("h", Hose);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.WaterCannon, AmmoGuid = Water, InitialAmmunition = 1000 } } });
            db.Register(t);
            var m = new Fdp.Interfaces.TkbTemplate("w", Water);
            m.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.Water, StreamSpeedMps = 20f, StreamFlowLps = 8f, SplashRadiusM = 1.5f });
            db.Register(m);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var o = _t.Buildings[_house].Position;
            float g = _t.Buildings[_house].BaseZ;
            Entity Hoseman(float aimY)
            {
                var e = _w.CreateEntity();
                _w.AddComponent(e, new SimTransform { Position = new Vector3(o.X + 18f, o.Y + 3.6f, g), Rotation = Quaternion.Identity });
                _w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)Hose });
                _w.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, Point = new Vector3(o.X + 7.5f, o.Y + aimY, g + 1.2f), ActiveMount = 0 });
                _w.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponAmmo { Count = 1, Load0 = Water, LastShotAt0 = 100.0, BurstStartedAt0 = 99.0 });
                return e;
            }
            var window = Hoseman(3.6f);   // the east window: y 3.0 … 4.2 along the east wall
            var wall = Hoseman(6.6f);
            _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = 100.1, DeltaTime = 0.1f, TimeScale = 1f });
            new LiquidStreamSystem().Execute(_w, 0.1f);
            var s = _w.GetComponentRO<LiquidStream>(window);
            Assert.True(s.IsActive && s.IsWater);
            Assert.Equal((byte)StreamLanding.Inside, s.LandedOn);
            Assert.Equal((_house, _east), (s.Building, s.Room));
            Assert.True(s.Landing.X < o.X + 10f, $"inside the east wall ({s.Landing.X - o.X:0.0} m along)");
            var w = _w.GetComponentRO<LiquidStream>(wall);
            Assert.True(w.LandedOn == (byte)StreamLanding.Wall, $"wall case: on {w.LandedOn} landing {w.Landing.X - o.X:0.00},{w.Landing.Y - o.Y:0.00},{w.Landing.Z - g:0.00} origin {w.Origin.X - o.X:0.00},{w.Origin.Z - g:0.00} flight {w.FlightSeconds:0.00} v {w.Velocity}");
            Assert.Equal((_house, -1), (w.Building, w.Room));
            Assert.InRange(w.Landing.X - o.X, 10f, 10.6f);   // at the wall's outer face, outside (the stopped piece bisected)
            Assert.True(MathF.Abs(s.At(s.FlightSeconds).X - s.Landing.X) < 0.01f, "the arc formula ends at the landing");
        }

        /// <summary>⭐ R-2084 — a steady step with a burning room and nothing left to light allocates nothing.</summary>
        [Fact]
        public void CE3906_ASteadyRoomStep_AllocatesNothing()
        {
            Burning(_up, 100.0);   // the room upstairs: its windows vent onto bare ground, its stair leads down (180 s)
            for (int i = 0; i < 3; i++) Tick(101.0 + i);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) Tick(110.0 + i);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        private void Tick(double t)
        {
            _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = t, DeltaTime = 0.1f, TimeScale = 1f });
            _w.Bus.SwapBuffers();
            _spread.Execute(_w, 0.1f);
        }
    }
}
