using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Perception.Signatures;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tests.Combat
{
    /// <summary>
    /// ⭐⭐ <c>CE-3901</c> (docs/designs/weapons/DESIGN_Flame_Weapons.md §9 W-1…W-6) — the WATER STREAM: one jet reader for flame and water (a water cannon is never read
    /// as a flame), the ballistic arc (reaches its aim inside v²/g, falls short beyond it, stopped by a wall), the landing as a douse event of flow × tick, a burning
    /// man put out in the splash — and a flame munition with a stream speed burning along the same arc.
    /// </summary>
    public sealed class WaterStreamTests : IDisposable
    {
        private const long Engine = 0x7A01, Water = 0x7A02, Flamer = 0x7A03, Fuel = 0x7A04, ArcFuel = 0x7A05, ArcFlamer = 0x7A06;
        private readonly EntityRepository _w = new();

        public WaterStreamTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<TkbIdentity>();
            _w.RegisterComponent<WeaponPosture>();
            _w.RegisterComponent<WeaponAmmo>();
            _w.RegisterComponent<EffectState>();
            _w.RegisterComponent<Health>();
            _w.RegisterEvent<FireDouseEvent>();
            _w.RegisterComponent<LiquidStream>();
            var db = new TkbDatabase();
            Type(db, Engine, WeaponCategory.WaterCannon, Water);
            Munition(db, Water, new WarheadDto { Kind = WarheadKind.Water, StreamSpeedMps = 20f, StreamFlowLps = 8f, SplashRadiusM = 1.5f });
            Type(db, Flamer, WeaponCategory.Flamethrower, Fuel);
            Munition(db, Fuel, new WarheadDto { Kind = WarheadKind.Incendiary, FlameRangeM = 40f, FlameHalfAngleDeg = 6f, FlameIntensity = 1f, BurnSeconds = 30f });
            Type(db, ArcFlamer, WeaponCategory.Flamethrower, ArcFuel);
            Munition(db, ArcFuel, new WarheadDto { Kind = WarheadKind.Incendiary, FlameRangeM = 40f, FlameHalfAngleDeg = 6f, FlameIntensity = 1f, BurnSeconds = 30f, StreamSpeedMps = 20f });
            _w.SetSingletonManaged<ITkbDatabase>(db);
            _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = 100.0, DeltaTime = 0.1f, TimeScale = 1f });
        }

        public void Dispose() => _w.Dispose();

        private static void Type(TkbDatabase db, long type, WeaponCategory c, long ammo)
        {
            var t = new TkbTemplate("t" + type, type);
            t.AddDescriptor(new WeaponSuiteDto { Mounts = { new WeaponMountDto { Category = c, AmmoGuid = (ulong)ammo, InitialAmmunition = 100 } } });
            db.Register(t);
        }

        private static void Munition(TkbDatabase db, long type, WarheadDto w)
        {
            var t = new TkbTemplate("m" + type, type);
            t.AddDescriptor(w);
            db.Register(t);
        }

        private Entity Unit(long type, long ammo, Vector3 at, Vector3 aim, double lastShot = 100.0)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)type });
            _w.AddComponent(e, new WeaponPosture { Kind = WeaponPostureKind.Aimed, Point = aim, ActiveMount = 0 });
            _w.AddComponent(e, new WeaponAmmo { Count = 1, Load0 = ammo, LastShotAt0 = lastShot, BurstStartedAt0 = lastShot - 1.0 });
            return e;
        }

        /// <summary>
        /// ⭐⭐ W-2 — ONE reader: a lit water cannon is a WATER stream (its speed, flow, splash; reach v²/g), never a flame — every flame reader (<c>TryGet</c>) skips it;
        /// a flamethrower is still a flame. 🔴 Red-proof: <c>TryGet</c> not narrowed to a flame ⇒ the hose reads as a flame jet.
        /// </summary>
        [Fact]
        public void CE3901_AWaterCannon_IsAWaterStream_NeverAFlame_AndAFlamethrowerIsStillAFlame()
        {
            var hose = Unit(Engine, Water, Vector3.Zero, new Vector3(20, 0, 0));
            Assert.True(FlameJets.TryGetStream(_w, hose, 100.1, out var jet));
            Assert.Equal(FlameJets.StreamKind.Water, jet.Kind);
            Assert.Equal((20f, 8f, 1.5f), (jet.StreamSpeedMps, jet.FlowLps, jet.SplashRadiusM));
            Assert.Equal(20f * 20f / StreamArc.Gravity, jet.RangeM, 3);
            Assert.False(FlameJets.TryGet(_w, hose, 100.1, out _));

            var flamer = Unit(Flamer, Fuel, Vector3.Zero, new Vector3(20, 0, 0));
            Assert.True(FlameJets.TryGet(_w, flamer, 100.1, out var flame));
            Assert.Equal(FlameJets.StreamKind.Flame, flame.Kind);
            Assert.False(flame.Arcs);
            Assert.True(WeaponCategory.WaterCannon.IsStream() && WeaponCategory.Flamethrower.IsStream() && !WeaponCategory.SmallArms.IsStream());
        }

        /// <summary>
        /// ⭐⭐ W-3 — the arc: thrown at 20 m/s it REACHES an aim 30 m away (its path ends there, under gravity), it falls SHORT of one 60 m away (beyond v²/g ≈ 41 m: the
        /// 45° arc lands ~41 m out), and a wall on the line stops it before the wall. 🔴 Red-proof: the high root of the ballistic equation ⇒ the 30 m arc's flight time
        /// and apex change (the low arc's apex stays under 6 m).
        /// </summary>
        [Fact]
        public void CE3901_TheArc_ReachesAnAimInsideItsReach_FallsShortBeyondIt_AndAWallStopsIt()
        {
            var o = new Vector3(0, 0, 1.5f);
            Assert.True(StreamArc.Launch(o, new Vector3(30, 0, 0), 20f, out var v, out float t));
            var end = StreamArc.Point(o, v, t);
            Assert.Equal(30f, end.X, 2);
            Assert.Equal(0f, end.Z, 2);
            float apex = o.Z + v.Z * v.Z / (2f * StreamArc.Gravity);
            Assert.True(apex < 6f, $"the LOW arc (apex {apex:0.0} m)");

            Assert.False(StreamArc.Launch(o, new Vector3(60, 0, 0), 20f, out var vFar, out float tFar));
            var free = new Open();
            var landed = StreamArc.Landing(o, vFar, tFar, ref free, out _);
            Assert.InRange(landed.X, 38f, 44f);                          // ~v²/g, never the 60 m aim

            var wall = new WallAt { X = 15f };
            var stopped = StreamArc.Landing(o, v, t, ref wall, out _);
            Assert.True(stopped.X < 15f && stopped.X > 10f, $"stopped short of the wall ({stopped.X:0.0})");
        }

        private struct Open : StreamArc.ILine { public bool Clear(Vector3 a, Vector3 b) => true; }
        private struct WallAt : StreamArc.ILine { public float X; public bool Clear(Vector3 a, Vector3 b) => !(a.X < X && b.X >= X); }

        /// <summary>
        /// ⭐⭐ W-5 / W-6 — the landing: ONE douse event where the stream comes down (the aim), its litres the flow × the tick, its radius the splash; a man burning in
        /// the splash is put out, one burning outside it is not. 🔴 Red-proof: the litres not scaled by the tick ⇒ 8 L in a 0.1 s tick, not 0.8.
        /// </summary>
        [Fact]
        public void CE3901_TheLanding_IsOneDouseOfFlowTimesTheTick_AndPutsOutABurningManInTheSplash()
        {
            Unit(Engine, Water, Vector3.Zero, new Vector3(20, 0, 0));
            var burning = Man(new Vector3(20.5f, 0, 0));
            var burningFar = Man(new Vector3(30f, 0, 0));
            var sys = new WaterJetSystem();
            new LiquidStreamSystem().Execute(_w, 0.1f);   // ⭐ CE-3909 — the owner traces the stream once; the douse reads it
            _w.Bus.SwapBuffers();
            sys.Execute(_w, 0.1f);
            _w.Bus.SwapBuffers();
            var e = Assert.Single(_w.ReadEvents<FireDouseEvent>().ToArray());
            Assert.Equal(0.8f, e.Litres, 4);
            Assert.Equal(1.5f, e.Radius);
            Assert.InRange(e.X, 17f, 20.5f);                             // where it comes down (no sight service: at the aim's last piece)
            Assert.True(_w.GetComponentRO<EffectState>(burning).BurningUntil.Seconds <= 100.0, "put out");
            Assert.True(_w.GetComponentRO<EffectState>(burningFar).BurningUntil.Seconds > 100.0, "out of the splash: burns on");
            Assert.Equal(1, sys.MenPutOut);
        }

        /// <summary>
        /// ⭐ <c>CE-3909</c> (§9.8) — the stream REPLAYS: a keyframe of a world with a lit <see cref="LiquidStream"/> restores it whole into a fresh world (recorded by bytes),
        /// and it is runtime state, never a scenario value. 🔴 Red-proof: <c>[DataPolicy(NoReplay)]</c> on the component ⇒ the restored world has none.
        /// </summary>
        [Fact]
        public void CE3909_TheStream_ReplaysWhole_FromAKeyframe()
        {
            var policy = System.Reflection.CustomAttributeExtensions.GetCustomAttribute<Fdp.Core.DataPolicyAttribute>(typeof(LiquidStream))!.Policy;
            Assert.True(policy.HasFlag(Fdp.Core.DataPolicy.NoScenario));
            using var src = new EntityRepository();
            src.RegisterComponent<LiquidStream>();
            var e = src.CreateEntity();
            var stream = new LiquidStream { Active = 1, Kind = 1, LandedOn = (byte)StreamLanding.Inside, Origin = new Fdp.Core.WorldPoint(1f, 2f, 3f), Velocity = new Vector3(4f, 0f, 2f),
                FlightSeconds = 0.6f, Landing = new Fdp.Core.WorldPoint(3.4f, 2f, 1f), Building = 2, Room = 5, FlowLps = 8f, SplashRadiusM = 1.5f, HalfAngleRad = 0.05f };
            src.AddComponent(e, stream);
            using var ms = new System.IO.MemoryStream();
            using (var bw = new System.IO.BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true)) new Fdp.Core.FlightRecorder.RecorderSystem().RecordKeyframe(src, bw, 10);
            using var live = new EntityRepository();
            live.RegisterComponent<LiquidStream>();
            ms.Position = 0;
            using (var br = new System.IO.BinaryReader(ms)) new Fdp.Core.FlightRecorder.PlaybackSystem().ApplyFrame(live, br, processEvents: false);
            int n = 0;
            foreach (var r in live.Query().With<LiquidStream>().Build()) { Assert.True(stream.SameAs(live.GetComponentRO<LiquidStream>(r))); n++; }
            Assert.Equal(1, n);
        }

        private Entity Man(Vector3 at)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new Health { Current = 100f, Max = 100f });
            _w.AddComponent(e, new EffectState { BurningUntil = (SimInstant)106.0 });
            return e;
        }

        /// <summary>
        /// ⭐ W-4 — the flame's v2: a flame munition with a stream speed is read as an ARC, and its tube holds a point under the arc that the straight cone (aimed at a
        /// point 30 m off on the ground, from 1.5 m up) also holds near the nozzle but not where the arc has risen above the cone. 🔴 Red-proof: <c>InTube</c> always
        /// false ⇒ the arc's own end is outside.
        /// </summary>
        [Fact]
        public void CE3901_AFlameWithAStreamSpeed_BurnsAlongTheArc()
        {
            var arc = Unit(ArcFlamer, ArcFuel, Vector3.Zero, new Vector3(30, 0, 0));
            Assert.True(FlameJets.TryGet(_w, arc, 100.1, out var jet));
            Assert.True(jet.Arcs);
            var o = new Vector3(0, 0, 1.5f);
            StreamArc.Launch(o, new Vector3(30, 0, 0), jet.StreamSpeedMps, out var v, out float t);
            var mid = StreamArc.Point(o, v, t * 0.5f);
            Assert.True(StreamArc.InTube(o, v, t, jet.HalfAngleRad, mid));
            Assert.True(StreamArc.InTube(o, v, t, jet.HalfAngleRad, new Vector3(30, 0, 0.5f)));   // at the end, a man's legs
            Assert.False(StreamArc.InTube(o, v, t, jet.HalfAngleRad, new Vector3(15, 0, -5f)));   // well under the arc
        }

        /// <summary>⭐ R-2084 — a steady tick of a lit hose costs no allocation.</summary>
        [Fact]
        public void CE3901_ASteadyHoseTick_AllocatesNothing()
        {
            var hose = Unit(Engine, Water, Vector3.Zero, new Vector3(20, 0, 0));
            var sys = new WaterJetSystem();
            var streams = new LiquidStreamSystem();
            for (int i = 0; i < 3; i++) { streams.Execute(_w, 0.1f); _w.Bus.SwapBuffers(); sys.Execute(_w, 0.1f); }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) { streams.Execute(_w, 0.1f); _w.Bus.SwapBuffers(); sys.Execute(_w, 0.1f); }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.True(sys.Landings >= 13);
        }
    }
}
