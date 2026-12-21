using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13077</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §13.9b; user: "the whole radio signal strength is nothing for the brain … calculated and filled by
    /// the muscle") — a drone's RADIO, modelled on the node that moves it (<see cref="RadioLinkSystem"/> → <see cref="RadioLink"/>): the range from its station (the ONE station rule,
    /// <see cref="DroneHqs.StationOf"/>), less a share per WALL between them, a tenth behind the GROUND, jammed in an enemy bubble, lost on its own radio fault (from its airframe
    /// condition — the muscle never reads a malfunction row); a FIBRE drone keeps its signal through walls. ⭐ Supersedes CE-13027's brain <c>DroneLinkSystem</c> rails (moved here).
    /// </summary>
    public sealed class RadioLinkSystemTests : IDisposable
    {
        private readonly EntityRepository _w = new();

        public RadioLinkSystemTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<Health>();
            _w.RegisterComponent<RadioLink>();
            _w.RegisterComponent<DroneBattery>();
            _w.RegisterComponent<DroneHqLink>();
            _w.RegisterComponent<AirframeCondition>();
            _w.RegisterComponent<FibreOpticShare>();
            _w.RegisterComponent<TkbIdentity>();   // ⭐ CE-13083 — the control model is TKB data
            _w.RegisterComponent<EntityInfo>();
        }

        public void Dispose() => _w.Dispose();

        private Entity Post(Vector3 at, float health = 800f)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at });
            _w.AddComponent(e, new NetworkIdentity { Value = 7000 + e.Index });
            _w.AddComponent(e, new Health { Current = health, Max = 800f });
            return e;
        }

        private Entity Drone(Vector3 at, Entity hq)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at });
            _w.AddComponent(e, new DroneBattery { Remaining01 = 1f });
            if (!hq.IsNull) _w.AddComponent(e, new DroneHqLink { Hq = new EntityLink(new EntityRef(_w.GetComponentRO<NetworkIdentity>(hq).Value)) });
            _w.SetAuthority<SimTransform>(e, true);   // this node moves it: it models its radio
            return e;
        }

        private void RadioOnly() { var s = _w.CreateEntity(); _w.AddComponent(s, new FibreOpticShare { Share = 0f }); }   // every drone radio-guided (absent ⇒ all fibre)

        private void Tick() { ControlledBy.PrepareFrame(_w); new RadioLinkSystem().Execute(_w, 1f / 60f); }

        private RadioLink R(Entity e) => _w.GetComponentRO<RadioLink>(e);

        /// <summary>⭐ (CE-13027's rail, now the motion node's) — near its post: full; beyond the type's range (3 000 m default): lost; the post destroyed: lost; a drone no HQ names
        /// and no device flies: lost (no station).</summary>
        [Fact]
        public void CE13077_TheRadio_RunsToItsPost_LostBeyondRangeOrWhenThePostIsDestroyed()
        {
            var post = Post(new Vector3(0f, 0f, 2f));
            var near = Drone(new Vector3(500f, 0f, 60f), post);
            var far = Drone(new Vector3(3500f, 0f, 60f), post);
            var loose = Drone(new Vector3(10f, 0f, 60f), Entity.Null);
            Tick();
            Assert.Equal((1f, (byte)0), (R(near).Quality, R(near).Lost));
            Assert.Equal((byte)1, R(far).Lost);
            Assert.Equal((byte)1, R(loose).Lost);
            _w.SetComponent(post, new Health { Current = 0f, Max = 800f });
            Tick();
            Assert.Equal((byte)1, R(near).Lost);
        }

        /// <summary>⭐ An HQ named but not on this node yet is unknown, not gone: nothing is written. 🔴 Red-proof: drop <c>HqUnresolved</c> ⇒ written lost.</summary>
        [Fact]
        public void CE13077_AnHqNotArrivedYet_WritesNoRadio()
        {
            var drone = Drone(new Vector3(10f, 0f, 60f), Entity.Null);
            _w.AddComponent(drone, new DroneHqLink { Hq = new EntityLink(new EntityRef(9999)) });
            Tick();
            Assert.False(_w.HasComponent<RadioLink>(drone));
        }

        // a house at (100, 100): 6 × 10 m, its outer walls and two inner walls across it (y 3 and y 6) — from the post to the south, a drone in the north room is behind
        // THREE walls, one in the south room behind ONE
        private void House()
        {
            _w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,200,200],"groundZ":0},"features":[
                  {"type":"Feature","properties":{"kind":"building","label":"H","building":{
                     "footprint":[[0,0],[6,0],[6,10],[0,10]],
                     "storeys":[{"height":3,"walls":[
                          {"from":[0,0],"to":[6,0]},{"from":[6,0],"to":[6,10]},{"from":[6,10],"to":[0,10]},{"from":[0,10],"to":[0,0]},
                          {"from":[0,3],"to":[6,3]},{"from":[0,6],"to":[6,6]}]}]}},
                   "geometry":{"type":"Point","coordinates":[100,100]}}]}
                """, "house"));
        }

        /// <summary>
        /// ⭐ DW-17 — WALLS: behind one wall a radio drone keeps 1 − <see cref="RadioLinks.WallLoss"/>; behind three it is LOST (the handoff's "one wall, three walls ⇒ lost"); a FIBRE
        /// drone behind the same three walls keeps its full signal. 🔴 Red-proof: the wall count dropped ⇒ the north drone still links ⇒ red.
        /// </summary>
        [Fact]
        public void CE13077_Walls_TakeTheRadioAway_ThreeAndItIsLost_AFibreDroneKeepsIt()
        {
            House();
            var post = Post(new Vector3(103f, 60f, 0f));
            var south = Drone(new Vector3(103f, 101.5f, 1.5f), post);
            var north = Drone(new Vector3(103f, 108f, 1.5f), post);
            var s = _w.CreateEntity(); _w.AddComponent(s, new FibreOpticShare { Share = 0f });
            Tick();
            Assert.Equal((byte)1, R(south).Walls);
            Assert.Equal(1f - RadioLinks.WallLoss, R(south).Quality, 3);
            Assert.Equal((byte)0, R(south).Lost);
            Assert.Equal((byte)3, R(north).Walls);
            Assert.Equal((byte)1, R(north).Lost);

            _w.SetComponent(s, new FibreOpticShare { Share = 1f });   // every drone on a fibre
            Tick();
            Assert.Equal((1f, (byte)0), (R(north).Quality, R(north).Lost));
        }

        /// <summary>⭐ The TERRAIN PROFILE: a ridge between a drone and its post leaves a tenth of the signal (diffraction). 🔴 Red-proof: the ground test dropped ⇒ full ⇒ red.</summary>
        [Fact]
        public void CE13077_ARidgeBetween_LeavesATenth()
        {
            const int n = 101;
            var h = new float[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) h[y * n + x] = MathF.Abs(x - 50) < 5 ? 30f : 0f;   // a 30 m ridge along x = 45…55
            _w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _w.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld { Name = "ridge", BoundsMin = Vector2.Zero, BoundsMax = new Vector2(100f),
                                                                       Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(Vector2.Zero, 1f, n, n, h) });
            RadioOnly();
            var post = Post(new Vector3(20f, 50f, 0f));
            var behind = Drone(new Vector3(80f, 50f, 10f), post);
            var clear = Drone(new Vector3(30f, 50f, 10f), post);
            Tick();
            Assert.Equal((byte)1, R(behind).TerrainBlocked);
            Assert.Equal(RadioLinks.TerrainShare, R(behind).Quality, 3);
            Assert.Equal((1f, (byte)0), (R(clear).Quality, R(clear).TerrainBlocked));
        }

        /// <summary>⭐ Its OWN radio fault reaches the model through the airframe condition (the brain's malfunction → <see cref="AirframeCondition.RadioFault"/>): lost though in range;
        /// a GPS loss shows as no satellites. 🔴 Red-proof: the fault not read ⇒ linked ⇒ red.</summary>
        [Fact]
        public void CE13077_ItsOwnRadioFault_FromTheAirframeCondition_LosesTheLink()
        {
            var post = Post(new Vector3(0f, 0f, 2f));
            var d = Drone(new Vector3(100f, 0f, 60f), post);
            _w.AddComponent(d, new AirframeCondition { ThrustFactor = 1f, DrainFactor = 1f, RadioFault = 1, GpsLost = 1 });
            Tick();
            Assert.Equal((byte)1, R(d).Lost);
            Assert.Equal((byte)0, R(d).GpsSats);
        }

        [Fact]
        public void CE13077_ASteadyFrame_AllocatesNothing()
        {
            House();
            RadioOnly();
            var post = Post(new Vector3(103f, 60f, 0f));
            for (int i = 0; i < 8; i++) Drone(new Vector3(100f + i, 101.5f + i, 1.5f), post);
            var sys = new RadioLinkSystem();
            ControlledBy.PrepareFrame(_w); sys.Execute(_w, 1f / 60f); sys.Execute(_w, 1f / 60f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) sys.Execute(_w, 1f / 60f);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    
        // ── ⭐ CE-13083 (Drone_War §14.3 DW-23 / DW-24) — the control model's link source ──────────────────────────────────────────────────────────────

        private const long SatPost = 91001, RelayPost = 91002, RelayTruck = 91003, Jammer = 91004, SatJammer = 91005, SwarmDrone = 91006;

        private void Types()
        {
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            void T<D>(long id, D d) where D : notnull { var t = new Fdp.Interfaces.TkbTemplate("t" + id, id); t.AddDescriptor(d); db.Register(t); }   // typed: a descriptor is keyed by its type
            T(SatPost, new Fdp.Toolkit.Tkb.Domain.DroneControlDto { Mode = Fdp.Toolkit.Tkb.Domain.DroneControlMode.Supervised, LinkSource = Fdp.Toolkit.Tkb.Domain.DroneLinkSource.Satellite, Seats = 0 });
            T(RelayPost, new Fdp.Toolkit.Tkb.Domain.DroneControlDto { LinkSource = Fdp.Toolkit.Tkb.Domain.DroneLinkSource.Relay });
            T(RelayTruck, new Fdp.Toolkit.Tkb.Domain.RadioRelayDto { RangeM = 5000f });
            T(Jammer, new Fdp.Toolkit.Tkb.Domain.JammerDto { RadiusM = 400f });
            T(SatJammer, new Fdp.Toolkit.Tkb.Domain.JammerDto { RadiusM = 400f, Satcom = true });
            T(SwarmDrone, new Fdp.Toolkit.Tkb.Domain.DroneControlDto { Mode = Fdp.Toolkit.Tkb.Domain.DroneControlMode.Autonomous, OnLinkLost = Fdp.Toolkit.Tkb.Domain.DroneLinkLossPolicy.Continue });
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        }

        private Entity Typed(Entity e, long type, ForceId force = ForceId.Friend)
        {
            _w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)type });
            _w.AddComponent(e, new EntityInfo { ForceId = force });
            return e;
        }

        private Entity Thing(Vector3 at, long type, ForceId force)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at });
            return Typed(e, type, force);
        }

        /// <summary>⭐ DW-23 — the control model is the HQ type's, else the drone type's, else piloted from the HQ. 🔴 Red-proof: the HQ not asked ⇒ the satellite post's drone
        /// reads the default ⇒ red.</summary>
        [Fact]
        public void CE13083_TheControlModel_IsTheHqs_ElseTheDrones_ElsePiloted()
        {
            Types();
            var sat = Typed(Post(Vector3.Zero), SatPost);
            var plain = Post(new Vector3(50f, 0f, 0f));
            var a = Typed(Drone(new Vector3(0f, 0f, 50f), sat), SwarmDrone);
            var b = Typed(Drone(new Vector3(0f, 0f, 50f), plain), SwarmDrone);
            var c = Drone(new Vector3(0f, 0f, 50f), plain);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.DroneControlMode.Supervised, DroneControls.Of(_w, a).Mode);    // the HQ's wins
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.DroneControlMode.Autonomous, DroneControls.Of(_w, b).Mode);    // its own
            Assert.Same(Fdp.Toolkit.Tkb.Domain.DroneControlDto.Default, DroneControls.Of(_w, c));
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.DroneLinkSource.Hq, DroneControls.Of(_w, c).LinkSource);
        }

        /// <summary>
        /// ⭐⭐ DW-24 — a SATELLITE link: full 50 km out and behind the ground, an ordinary jammer cannot cut it, a satcom jammer does; and a radio drone in a satcom jammer's
        /// bubble keeps its link. 🔴 Red-proof: the satellite branch dropped (the range rule) ⇒ 50 km out is lost ⇒ red.
        /// </summary>
        [Fact]
        public void CE13083_ASatelliteLink_ReachesEverywhere_AndOnlyASatcomJammerCutsIt()
        {
            Types();
            RadioOnly();
            var post = Typed(Post(Vector3.Zero), SatPost);
            var far = Typed(Drone(new Vector3(50_000f, 0f, 80f), post), SwarmDrone, ForceId.Friend);
            Tick();
            Assert.Equal((1f, (byte)0, (byte)0), (R(far).Quality, R(far).Lost, R(far).Jammed));
            Thing(new Vector3(50_000f, 100f, 0f), Jammer, ForceId.Hostile);
            Tick();
            Assert.Equal((byte)0, R(far).Lost);   // an ordinary jammer: not its kind
            Thing(new Vector3(50_000f, -100f, 0f), SatJammer, ForceId.Hostile);
            Tick();
            Assert.Equal(((byte)1, (byte)1), (R(far).Jammed, R(far).Lost));
            // a radio drone (piloted from a plain post) in only the satcom bubble keeps its link
            var plain = Post(new Vector3(60_000f, 0f, 0f));
            var radio = Drone(new Vector3(60_000f, -1_000f, 80f), plain);
            Thing(new Vector3(60_000f, -1_000f, 0f), SatJammer, ForceId.Hostile);
            Tick();
            Assert.Equal((byte)0, R(radio).Lost);
        }

        /// <summary>
        /// ⭐ DW-24 — a RELAY: 6 km from its post (beyond its 3 km range) a relay-linked drone is lost; a relay of its side 1 km away gives it a full link; an ENEMY relay does
        /// not. 🔴 Red-proof: the relay never asked ⇒ still lost ⇒ red.
        /// </summary>
        [Fact]
        public void CE13083_ARelayOfItsSide_ExtendsTheLink()
        {
            Types();
            RadioOnly();
            var post = Typed(Post(Vector3.Zero), RelayPost);
            var drone = Typed(Drone(new Vector3(6_000f, 0f, 60f), post), SwarmDrone, ForceId.Friend);
            Tick();
            Assert.Equal((byte)1, R(drone).Lost);
            var enemy = Thing(new Vector3(5_000f, 0f, 0f), RelayTruck, ForceId.Hostile);
            Tick();
            Assert.Equal((byte)1, R(drone).Lost);
            Thing(new Vector3(5_000f, 10f, 0f), RelayTruck, ForceId.Friend);
            Tick();
            Assert.Equal((1f, (byte)0), (R(drone).Quality, R(drone).Lost));
            // ⛔ R-2084 — the relay path allocates nothing on a steady frame
            var sys = new RadioLinkSystem();
            sys.Execute(_w, 1f / 60f); sys.Execute(_w, 1f / 60f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) sys.Execute(_w, 1f / 60f);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
