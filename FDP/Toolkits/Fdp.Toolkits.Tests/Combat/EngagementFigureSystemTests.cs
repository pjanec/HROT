using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Perception;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Replication;
using Xunit;

namespace Fdp.Toolkits.Tests.Combat
{
    /// <summary>
    /// ⭐⭐ §24 EO-3…EO-5 (CE-4809; marksmanship design) — <see cref="EngagementFigureSystem"/>: a row (<see cref="EngagementFigure"/>) is created ONCE the first tick the lane's census meets a figure (name, site, <c>NoShoot</c>); the trainee SEES
    /// him ⇒ <c>FirstSeenAt</c> once (no sight model ⇒ from his first tick; sight ON ⇒ only a Visual track); he stops being a fighter ⇒ <c>DownAt</c> once; the row is on an entity of its own and SURVIVES <c>DestroyEntity</c> of the figure (the
    /// course's removal); a trainee's own men, the men of his own side, another lane's men and the dead get no row; a steady tick allocates nothing.
    /// 🔴 Red-proof (compiles): the <c>_known</c> guard dropped ⇒ a second row per figure on the next tick ⇒ the "created once" row reads 2 rows ⇒ red.
    /// </summary>
    public sealed class EngagementFigureSystemTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly EngagementFigureSystem _sys = new();
        private double _now;

        public EngagementFigureSystemTests()
        {
            _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<global::CarKinem.Core.VehicleParams>(); _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            _w.RegisterComponent<EngagementFigure>(); _w.RegisterComponent<Hrot.Common.TraineeOf>(); _w.RegisterComponent<EpisodeTag>(); _w.RegisterComponent<EntityInfo>(); _w.RegisterComponent<CivilianState>();
            _w.SetSingleton(new GlobalTime { TotalTime = 0d, DeltaTime = 1f / 60f });
        }

        public void Dispose() => _w.Dispose();

        private void Step(double dt = 0.1) { _now += dt; _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = (float)dt }); _sys.Execute(_w, (float)dt); }

        private Entity Man(Vector3 at, int site = 0, bool trainee = false, float health = 100f, string name = "", ForceId force = ForceId.Hostile)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Pedestrian });
            _w.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
            _w.AddComponent(e, new EntityInfo { Name = new FixedString64(name), ForceId = trainee ? ForceId.Friend : force });
            if (site != 0 && !trainee) _w.AddComponent(e, new EpisodeTag { SiteNetworkId = site });
            if (trainee) _w.AddComponent(e, new Hrot.Common.TraineeOf { Site = new EntityRef(site) });
            return e;
        }

        private int Rows() { int n = 0; foreach (var _ in _w.Query().With<EngagementFigure>().Build()) n++; return n; }

        private EngagementFigure? RowOf(Entity f)
        {
            foreach (var e in _w.Query().With<EngagementFigure>().Build())
                if (_w.GetComponentRO<EngagementFigure>(e).Figure == f) return _w.GetComponentRO<EngagementFigure>(e);
            return null;
        }

        [Fact]
        public void TheRowIsCreatedOnce_WithNameSiteAndNoShoot_ForTheLanesFiguresOnly_AndSeenFromTheFirstTickWithNoSightModel()
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true, name: "Trainee");
            var enemy = Man(new Vector3(30f, 0f, 0f), site: 7, name: "Enemy 1");
            var novak = Man(new Vector3(35f, 0f, 0f), site: 7, name: "Civilian Novak", force: ForceId.Neutral); _w.AddComponent(novak, new CivilianState());
            var other = Man(new Vector3(36f, 0f, 0f), site: 8, name: "Other lane"); var dead = Man(new Vector3(40f, 0f, 0f), site: 7, health: 0f, name: "Dead");
            var ally = Man(new Vector3(41f, 0f, 0f), site: 7, name: "Ally", force: ForceId.Friend);
            Step(); Step(); Step();
            Assert.Equal(2, Rows());                                              // his lane's enemy and the civilian — no trainee, no other lane, no dead man, no one of his own side; ONCE each over three ticks
            var r = RowOf(enemy)!.Value; var n = RowOf(novak)!.Value;
            Assert.Equal(("Enemy 1", 7, (byte)0), (r.Name.ToString(), r.Site, r.NoShoot));
            Assert.Equal(("Civilian Novak", 7, (byte)1), (n.Name.ToString(), n.Site, n.NoShoot));
            Assert.Equal(0.1, (double)r.FirstSeenAt);                             // no ActiveSensorTracks registered ⇒ seen from his first tick, and never moved
            Assert.False(r.Down);
            Assert.Null(RowOf(trainee)); Assert.Null(RowOf(other)); Assert.Null(RowOf(dead)); Assert.Null(RowOf(ally));
        }

        [Fact]
        public void TheRowSurvivesTheFiguresDestroy_AndIsNotMadeAgain()
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true);
            var f = Man(new Vector3(30f, 0f, 0f), site: 7, name: "Enemy 1");
            Step(); Step();
            _w.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(f).Current = 0f; Step();                                        // he falls
            double down = RowOf(f)!.Value.DownAt;
            Assert.True(RowOf(f)!.Value.Down);
            _w.DestroyEntity(f);                                                   // the course's removal
            for (int i = 0; i < 5; i++) Step();
            var row = RowOf(f);
            Assert.NotNull(row);                                                   // it outlived him …
            Assert.Equal(("Enemy 1", 7, down), (row!.Value.Name.ToString(), row.Value.Site, (double)row.Value.DownAt));   // … with his name, site and the time he fell, unmoved
            Assert.Equal(1, Rows());
        }

        [Fact]
        public void DownAt_IsStampedOnTheFirstTickHeIsNoLongerAFighter_AndOnce()
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true);
            var f = Man(new Vector3(30f, 0f, 0f), site: 7);
            Step(); Step();
            Assert.False(RowOf(f)!.Value.Down);                                    // up: none
            _w.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(f).Current = 0f; Step();
            double at = RowOf(f)!.Value.DownAt;
            Assert.True(RowOf(f)!.Value.Down);
            for (int i = 0; i < 10; i++) Step();
            Assert.Equal(at, (double)RowOf(f)!.Value.DownAt);                      // once
        }

        [Fact]
        public void WithTheSightModelOn_HeIsStampedWhenTheTraineeHoldsHimVisually_NotBefore_AndOnce()
        {
            _w.RegisterComponent<ActiveSensorTracks>();
            var trainee = Man(Vector3.Zero, site: 7, trainee: true);
            _w.AddComponent(trainee, new ActiveSensorTracks());
            var f = Man(new Vector3(30f, 0f, 0f), site: 7);
            for (int i = 0; i < 5; i++) Step();
            Assert.False(RowOf(f)!.Value.Seen);                                    // a row exists (met), but he is not seen: behind a wall / outside the scope
            ref var tracks = ref _w.GetComponentRW<ActiveSensorTracks>(trainee);
            unsafe { tracks.Count = 1; tracks.EntityIds[0] = (long)f.PackedValue; tracks.Modalities[0] = (byte)SensorModality.Acoustic; }
            Step();
            Assert.False(RowOf(f)!.Value.Seen);                                    // heard, not seen
            unsafe { tracks.Modalities[0] = (byte)SensorModality.Visual; }
            Step();
            double at = _now;
            Assert.Equal(at, (double)RowOf(f)!.Value.FirstSeenAt);                 // the tick his track turned Visual
            for (int i = 0; i < 10; i++) Step();
            Assert.Equal(at, (double)RowOf(f)!.Value.FirstSeenAt);                 // once
        }

        [Fact]
        public void TheRowIsStampedWithTheRunTheFigureWasMetIn_ASecondRunOnTheSameSiteGetsItsOwnRows()   // §25 BR-7
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true);
            var runA = new EpisodeId(Guid.NewGuid()); var runB = new EpisodeId(Guid.NewGuid());
            var a = Man(new Vector3(30f, 0f, 0f), site: 7, name: "A");
            _w.GetComponentRW<EpisodeTag>(a).EpisodeId = runA;
            Step(); Step();
            _w.DestroyEntity(a);                                                   // course A's stop
            var b = Man(new Vector3(31f, 0f, 0f), site: 7, name: "B");
            _w.GetComponentRW<EpisodeTag>(b).EpisodeId = runB;                     // course B on the same lane
            Step(); Step();
            Assert.Equal(2, Rows());                                               // A's row stayed, B got his own
            Assert.Equal(runA, RowOf(a)!.Value.Episode);
            Assert.Equal(runB, RowOf(b)!.Value.Episode);
        }

        /// <summary>
        /// A steady tick allocates nothing. ⚠ Measured with TWO back-to-back windows after the warm-up: a one-off (tiering when this runs beside the other rails: the first window read 2776 B once) must leave the later windows at 0 B, while a PERIODIC
        /// allocation (a list doubling, a cache refresh) would show in them too — so every window after the first is asserted 0 B.
        /// </summary>
        [Fact]
        public void AQuietTick_AllocatesNothing()
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true);
            for (int i = 0; i < 4; i++) Man(new Vector3(30f + i, 0f, 0f), site: 7);
            for (int i = 0; i < 300; i++) Step();                // every row made and stamped, and the JIT warm
            long w1 = Window(); long w2 = Window(); long w3 = Window();
            Assert.True(w2 == 0 && w3 == 0, $"windows of 1000 steady ticks allocated {w1} / {w2} / {w3} B (the first may carry a one-off; the later ones must be 0)");
        }

        /// <summary>⭐ CE-3799 — the steady-tick measurement, <see cref="AQuietTick_AllocatesNothing"/>'s form: THREE back-to-back windows on this thread; the first may carry a
        /// one-off (seen under the whole suite: a first window of 2 192 / 2 776 B, the next 0), the later two must be 0 B — a periodic allocation shows in them.</summary>
        private static void AssertSteadyWindowsAllocateNothing(Action window)
        {
            long a0 = GC.GetAllocatedBytesForCurrentThread(); window();
            long a1 = GC.GetAllocatedBytesForCurrentThread(); window();
            long a2 = GC.GetAllocatedBytesForCurrentThread(); window();
            long a3 = GC.GetAllocatedBytesForCurrentThread();
            Assert.True(a2 - a1 == 0 && a3 - a2 == 0, $"steady windows allocated {a1 - a0} / {a2 - a1} / {a3 - a2} B (the first may carry a one-off; the later ones must be 0)");
        }

        private long Window()
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) Step();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
    
        // ═══ ⭐⭐ FC-S1 (CE-4824; DESIGN_Fire_Control_Training §3 FC-4 / FC-8) — a vehicle's DownAt, and the tracking ring ═══

        private Entity Vehicle(Vector3 at, int site = 7, float height = 2.0f, string name = "Truck", ForceId force = ForceId.Hostile)
        {
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()) _w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            var v = _w.CreateEntity();
            _w.AddComponent(v, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(v, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Truck, Length = 6f, Width = 2.5f });
            _w.AddComponent(v, new Fdp.Toolkit.Combat.Components.Health { Current = 350f, Max = 350f });
            _w.AddComponent(v, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 3f, Height = height });
            _w.AddComponent(v, new EntityInfo { Name = new FixedString64(name), ForceId = force });
            _w.AddComponent(v, new EpisodeTag { SiteNetworkId = site });
            return v;
        }

        /// <summary>
        /// ⭐ FC-4 — a lane vehicle gets a ROW like a man, and its DownAt is the moment it is DISABLED (<c>CombatLife.IsDisabled</c>: a mobility kill under the type's <c>MobilityKill</c> fraction, or destroyed), stamped once; an undamaged parked
        /// one never reads down (the scenario authoring it does not make it "disabled"). Derived: 350 HP at fraction 0.6 ⇒ below 210 stops it; 100 HP is below, 300 is not. 🔴 Red-proof (compiles): <c>Engagement.IsDown</c> using <c>IsInTheFight</c> for a vehicle ⇒ a 100 HP truck never reads down ⇒ red.
        /// </summary>
        [Fact]
        public void FC4_AVehicleRow_IsMadeLikeAMans_AndItsDownAtIsWhenItIsDisabled_Once()
        {
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.MobilityKill>()) _w.RegisterComponent<Fdp.Toolkit.Combat.Components.MobilityKill>();
            var trainee = Man(Vector3.Zero, site: 7, trainee: true, name: "Trainee");
            var truck = Vehicle(new Vector3(30f, 0f, 0f), name: "Truck 1"); _w.AddComponent(truck, new Fdp.Toolkit.Combat.Components.MobilityKill { BelowFraction = 0.6f });
            var parked = Vehicle(new Vector3(30f, 8f, 0f), name: "Truck 2");
            Step(); Step();
            Assert.Equal(2, Rows());
            Assert.Equal(("Truck 1", 7, (byte)0), (RowOf(truck)!.Value.Name.ToString(), RowOf(truck)!.Value.Site, RowOf(truck)!.Value.NoShoot));
            Assert.False(RowOf(truck)!.Value.Down);
            _w.SetComponent(truck, new Fdp.Toolkit.Combat.Components.Health { Current = 300f, Max = 350f }); Step();
            Assert.False(RowOf(truck)!.Value.Down);                                               // 300 ≥ 210: still running
            _w.SetComponent(truck, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 350f, StateSince = 0.35 }); Step();
            Assert.True(RowOf(truck)!.Value.Down);
            Assert.Equal(0.35, (double)RowOf(truck)!.Value.DownAt, 6);                            // the time of the change (Health.StateSince), as a man's
            double at = RowOf(truck)!.Value.DownAt;
            for (int i = 0; i < 5; i++) Step();
            Assert.Equal(at, (double)RowOf(truck)!.Value.DownAt);                                 // once
            Assert.False(RowOf(parked)!.Value.Down);                                              // untouched
        }

        private Entity Console(Entity operatorMan, Vector3 at, byte trigger, Vector3 lay)
        {
            foreach (var _ in new[] { 0 })
            {
                if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
                if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PersonCarrier>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
                if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
                if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.FireControl>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.FireControl>();
            }
            if (!_w.HasComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>(operatorMan)) { _w.AddComponent(operatorMan, new Fdp.Toolkit.Behavior.Components.PersonCarrier()); _w.AddComponent(operatorMan, new Fdp.Toolkit.Behavior.Components.PassengerBuffer()); }
            var d = _w.CreateEntity();
            _w.AddComponent(d, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(d, new Fdp.Toolkit.Behavior.Devices.FireControl { Trigger = trigger, LayDir = lay });
            _w.AddComponent(d, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = operatorMan, Seat = 3 });
            _w.GetComponentRW<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(operatorMan).Passengers[3] = d;
            return d;
        }

        /// <summary>
        /// ⭐ FC-8 — the tracking ring: while the operated console's trigger is held, each 0.25 s (4 Hz) the angle between its laid direction and the nearest lane figure's plane centre (inside the 6° cone) is appended to THAT figure's row. Derived: the console at (0, 0, 1),
        /// the truck 30 m ahead, hull 2.0 m tall ⇒ its centre at (30, 0, 1) on the console's own height; a lay turned 0.02 rad about z from that line is exactly 0.02 rad = 20.0 mrad off ⇒ every sample reads 200 (0.1 mrad). 20 ticks of 0.1 s = 2 s ⇒ samples at 4 Hz = 8 (7 or 8: the window edge).
        /// A released trigger samples nothing; a lay outside the cone (0.2 rad = 11.5° &gt; 6°) samples nothing; the 65th sample overwrites the oldest. 🔴 Red-proof (compiles): the trigger test dropped ⇒ the released console is sampled ⇒ red.
        /// </summary>
        [Fact]
        public void FC8_TheTrackingRing_SamplesTheAngleAtFourHz_WhileTheTriggerIsHeld_OnAFigureInTheCone_AndKeepsTheLast64()
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true, name: "Trainee");
            var truck = Vehicle(new Vector3(30f, 0f, 0f), name: "Truck 1");
            var lay = new Vector3(MathF.Cos(0.02f), MathF.Sin(0.02f), 0f);
            var console = Console(trainee, new Vector3(0f, 0f, 1f), trigger: 0, lay);
            for (int i = 0; i < 10; i++) Step();
            Assert.Equal(0, RowOf(truck)!.Value.TrackCount);                                      // the trigger is not held: nothing
            _w.GetComponentRW<Fdp.Toolkit.Behavior.Devices.FireControl>(console).Trigger = 1;
            for (int i = 0; i < 20; i++) Step();                                                  // 2 s of 0.1 s ticks
            var row = RowOf(truck)!.Value;
            Assert.InRange(row.TrackCount, 7, 8);                                                 // 2 s at 4 Hz = 8 slots; the window's edge may cut one
            for (int i = 0; i < row.TrackCount; i++) Assert.InRange(row.TrackAt(i).Mrad10, 199, 201);   // 20.0 mrad
            Assert.True(row.TrackAt(1).At > row.TrackAt(0).At);                                   // oldest first, in time
            Assert.Equal(20.0f, row.MeanTrackMrad(), 1);
            int held = row.TrackCount;
            _w.GetComponentRW<Fdp.Toolkit.Behavior.Devices.FireControl>(console).LayDir = new Vector3(MathF.Cos(0.2f), MathF.Sin(0.2f), 0f);   // 11.5 degrees off: not tracking him
            for (int i = 0; i < 10; i++) Step();
            Assert.Equal(held, RowOf(truck)!.Value.TrackCount);
            var ring = new EngagementFigure();
            for (int i = 0; i < 70; i++) ring.AddTrack(i * 0.25, i);                              // sample i = i mrad
            Assert.Equal(64, ring.TrackCount); Assert.Equal(6 * 10, ring.TrackAt(0).Mrad10); Assert.Equal(69 * 10, ring.TrackAt(63).Mrad10);
        }

        /// <summary>⭐ FC-8 / HOT PATH — a steady tick with the trigger held and the sampler running allocates NOTHING (CE-3799: see <see cref="AssertSteadyWindowsAllocateNothing"/>).</summary>
        [Fact]
        public void FC8_TheSamplerAndTheRowWriter_AllocateNothing_InASteadyTick()
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true, name: "Trainee");
            var truck = Vehicle(new Vector3(30f, 0f, 0f), name: "Truck 1");
            Console(trainee, new Vector3(0f, 0f, 1f), trigger: 1, new Vector3(MathF.Cos(0.02f), MathF.Sin(0.02f), 0f));
            for (int i = 0; i < 300; i++) Step();                                                  // warm-up: the row, the queries, the buffers
            AssertSteadyWindowsAllocateNothing(() => { for (int i = 0; i < 400; i++) Step(); });
            Assert.Equal(64, RowOf(truck)!.Value.TrackCount);                                      // and it really ran: the ring is full
        }

        // ═══ ⭐⭐ CE-4828 (DESIGN_Fire_Control_Training §11.5) — the row's Kind and Path ═══

        private void MoveTo(Entity e, float x, float y) => _w.GetComponentRW<SimTransform>(e).Position = new Vector3(x, y, 0f);

        /// <summary>⭐ CE-4828 — <c>Kind</c> is decided once when the row is made: a lane vehicle 1, a man 0 (a civilian man too). 🔴 Red-proof (compiles): <c>Kind</c> always <c>KindMan</c> ⇒ the truck's row reads 0 ⇒ red.</summary>
        [Fact]
        public void CE4828_TheRowsKind_IsVehicleForATruck_AndManForAMan()
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true);
            var man = Man(new Vector3(30f, 0f, 0f), site: 7, name: "Enemy 1");
            var truck = Vehicle(new Vector3(30f, 8f, 0f), name: "Truck 1");
            Step(); Step();
            Assert.Equal((EngagementFigure.KindMan, EngagementFigure.KindVehicle), (RowOf(man)!.Value.Kind, RowOf(truck)!.Value.Kind));
            Assert.Equal((byte)0, EngagementFigure.KindMan); Assert.Equal((byte)1, EngagementFigure.KindVehicle);
        }

        /// <summary>
        /// ⭐ CE-4828 — the PATH: one sample when the row first sees the live figure; then one per ≥ 2 m of ground movement, at most 1 per second. Derived: a man moved 3 m every 1.2 s (ticks of 0.1 s) for 5 s ⇒ the first sample at t 0.1 (x 30), then at each move (t 1.2 / 2.4 / 3.6 / 4.8 ⇒ x 33 / 36 / 39 / 42) —
        /// 5 samples, each ≥ 1 s after the last; a man who moves 3 m EVERY tick (0.1 s) for 5 s is still held to 1 per second (≤ 6 samples, not 50); a parked man writes exactly 1 over 10 s.
        /// 🔴 Red-proof (compiles): the 1-per-second test dropped ⇒ the runner writes ~50 ⇒ red.
        /// </summary>
        [Fact]
        public void CE4828_ThePath_SamplesWhenFirstSeenAndPerTwoMetres_AtMostOnePerSecond_AndAParkedFigureWritesOne()
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true);
            var walker = Man(new Vector3(30f, 0f, 0f), site: 7, name: "Walker");
            var runner = Man(new Vector3(30f, 20f, 0f), site: 7, name: "Runner");
            var parked = Man(new Vector3(30f, 40f, 0f), site: 7, name: "Parked");
            float wx = 30f, rx = 30f;
            for (int i = 1; i <= 50; i++)
            {
                if (i % 12 == 0) { wx += 3f; MoveTo(walker, wx, 0f); }
                rx += 3f; MoveTo(runner, rx, 20f);
                Step();
            }
            var w = RowOf(walker)!.Value;
            Assert.Equal(5, w.PathCount);
            float[] xs = { 30f, 33f, 36f, 39f, 42f };
            for (int i = 0; i < 5; i++) { Assert.Equal((xs[i], 0f), (w.PathAt(i).X, w.PathAt(i).Y)); if (i > 0) Assert.True(w.PathAt(i).At - w.PathAt(i - 1).At >= 1f - 1e-4f, "at most one sample per second"); }
            var r = RowOf(runner)!.Value;
            Assert.InRange(r.PathCount, 2, 6);                                                   // 5 s ⇒ one per second, not one per tick
            Assert.Equal(20f, r.PathAt(r.PathCount - 1).Y);
            for (int i = 0; i < 50; i++) Step();
            Assert.Equal(1, RowOf(parked)!.Value.PathCount);                                     // parked: exactly one
            Assert.Equal((30f, 40f), (RowOf(parked)!.Value.PathAt(0).X, RowOf(parked)!.Value.PathAt(0).Y));
        }

        /// <summary>⭐ CE-4828 — the ring keeps the NEWEST 64, oldest first (as the tracking ring); <c>SetPath</c> rebuilds the same ring from what the wire carried (total ever taken + the retained ones).</summary>
        [Fact]
        public void CE4828_ThePathRing_KeepsTheNewest64OldestFirst_AndSetPathRebuildsIt()
        {
            var row = new EngagementFigure();
            for (int i = 0; i < 70; i++) row.AddPath(i, i * 10f, -i);
            Assert.Equal((70u, 64), (row.PathTotal, row.PathCount));
            Assert.Equal((6f, 60f, -6f), (row.PathAt(0).At, row.PathAt(0).X, row.PathAt(0).Y));      // 0…5 were overwritten
            Assert.Equal((69f, 690f, -69f), (row.PathAt(63).At, row.PathAt(63).X, row.PathAt(63).Y));
            var at = new float[64]; var x = new float[64]; var y = new float[64];
            for (int i = 0; i < 64; i++) { var p = row.PathAt(i); at[i] = p.At; x[i] = p.X; y[i] = p.Y; }
            var copy = new EngagementFigure(); copy.SetPath(row.PathTotal, at, x, y);
            Assert.Equal((row.PathTotal, row.PathCount), (copy.PathTotal, copy.PathCount));
            for (int i = 0; i < 64; i++) Assert.Equal((row.PathAt(i).At, row.PathAt(i).X, row.PathAt(i).Y), (copy.PathAt(i).At, copy.PathAt(i).X, copy.PathAt(i).Y));
        }

        /// <summary>⭐ CE-4828 — 0 B: with figures MOVING (a path sample written about once a second, the ring wrapping) a steady tick allocates nothing.</summary>
        [Fact]
        public void CE4828_APathWriter_AllocatesNothing_WithMovingFigures()
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true);
            var a = Man(new Vector3(30f, 0f, 0f), site: 7); var b = Man(new Vector3(30f, 10f, 0f), site: 7);
            float x = 30f;
            void Walk(int ticks) { for (int i = 0; i < ticks; i++) { x += 0.5f; MoveTo(a, x, 0f); MoveTo(b, x, 10f); Step(); } }
            Walk(300);                                                                          // rows made, JIT warm
            AssertSteadyWindowsAllocateNothing(() => Walk(1000));
            Assert.Equal(64, RowOf(a)!.Value.PathCount);                                        // it really wrote: the ring wrapped
        }

        // ═══ ⭐⭐ FC-6 (CE-4824; DESIGN_Fire_Control_Training §3 / §11.2 FC-Q6) — exposure windows: visible from the firing point = the optic's line, the firing vehicle's own hull ignored ═══

        private CarKinem.Spatial.SpatialHashGrid _grid;

        private void Grid()
        {
            _grid = CarKinem.Spatial.SpatialHashGrid.Create(100, 100, 20f, 1000, Fdp.Core.Collections.Allocator.Persistent, originX: -1000f, originY: -1000f);
            _grid.Clear();
            _w.SetSingleton(new CarKinem.Spatial.SpatialGridData { Grid = _grid });
        }

        private void Index(params Entity[] bodies)
        {
            _grid.Clear();
            foreach (var e in bodies) _grid.Add(e, new System.Numerics.Vector2(_w.GetComponentRO<SimTransform>(e).Position.X, _w.GetComponentRO<SimTransform>(e).Position.Y));
            _w.SetSingleton(new CarKinem.Spatial.SpatialGridData { Grid = _grid });
        }

        /// <summary>
        /// ⭐ FC-6 — the line from the console's optic to the figure's plane centre, with the firing vehicle's OWN hull ignored. Derived: the trainee sits in a 2.4 m tall hull (radius 3 m) at the origin carrying the console at his eye (1.7 m, inside the hull's height); a truck stands 40 m BEHIND the hull
        /// with nothing between: the line leaves through the hull's own circle ⇒ it is visible (a gun on a hull must not "not see" behind itself); with ANOTHER body 20 m behind, in the line, it is not. The windows follow: opens when visible (FirstSeenAt = its From), closes when the wall appears, a second opens
        /// when it goes — two windows; 🔴 Red-proof (compiles): the trace's source passed as <c>Entity.Null</c> (nothing ignored) ⇒ the hull blocks its own gun ⇒ no window ⇒ red.
        /// </summary>
        [Fact]
        public void FC6_AnOpticSeesBehindItsOwnHull_AnotherBodyBlocks_AndTheWindowsOpenAndClose()
        {
            Grid();
            try
            {
                var trainee = Man(Vector3.Zero, site: 7, trainee: true, name: "Trainee");
                var hull = Vehicle(Vector3.Zero, site: 0, height: 2.4f, name: "Own hull");
                var console = Console(trainee, Vector3.Zero, trigger: 0, Vector3.UnitX);
                _w.AddComponent(trainee, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = hull, Seat = 3 });
                var target = Vehicle(new Vector3(-40f, 0f, 0f), height: 2.4f, name: "Truck behind");
                var wall = Vehicle(new Vector3(-20f, 0f, 0f), site: 0, height: 2.4f, name: "Wall");
                var scratch = new System.Collections.Generic.List<Fdp.Toolkit.World.TraceCrossing>();
                Index(hull, target);
                Assert.True(Engagement.SeenFromOptic(_w, console, target, scratch));                  // behind its own hull, nothing else between: visible
                Index(hull, target, wall);
                Assert.False(Engagement.SeenFromOptic(_w, console, target, scratch));                 // a body in the line: not
                Index(hull, target);
                for (int i = 0; i < 3; i++) Step();
                var r1 = RowOf(target)!.Value;
                Assert.Equal(1, r1.ExposureCount); Assert.True(r1.ExposureOpen);
                Assert.Equal((double)r1.ExposureAt(0).From, (double)r1.FirstSeenAt);                   // FirstSeenAt = the first window's From
                Index(hull, target, wall); Step();
                var r2 = RowOf(target)!.Value;
                Assert.False(r2.ExposureOpen); Assert.Equal(1, r2.ExposureCount);
                Assert.Equal(_now, (double)r2.ExposureAt(0).To, 6);                                    // closed on the tick the wall came
                Index(hull, target); Step(); Step();
                var r3 = RowOf(target)!.Value;
                Assert.Equal(2, r3.ExposureCount); Assert.True(r3.ExposureOpen);                      // a second appearance: a second window
                Assert.Equal((double)r1.FirstSeenAt, (double)r3.FirstSeenAt);                          // FirstSeenAt never moves
            }
            finally { _grid.Dispose(); }
        }

        /// <summary>⭐ FC-6 — a row keeps at most 4 windows (the 5th appearance is not recorded, the 4th still closes); a figure that goes DOWN closes its open window and opens none; a figure removed with the course closes it too.</summary>
        [Fact]
        public void FC6_AtMostFourWindows_DownAndRemovalCloseTheOpenOne()
        {
            var row = new EngagementFigure();
            double t = 1d;
            for (int k = 0; k < 6; k++) { row.UpdateExposure(true, t); t += 1d; row.UpdateExposure(false, t); t += 1d; }
            Assert.Equal(4, row.ExposureCount);
            Assert.Equal((1d, 2d), ((double)row.ExposureAt(0).From, (double)row.ExposureAt(0).To));
            Assert.Equal((7d, 8d), ((double)row.ExposureAt(3).From, (double)row.ExposureAt(3).To));
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.MobilityKill>()) _w.RegisterComponent<Fdp.Toolkit.Combat.Components.MobilityKill>();
            var trainee = Man(Vector3.Zero, site: 7, trainee: true, name: "Trainee");
            var truck = Vehicle(new Vector3(30f, 0f, 0f), name: "Truck 1"); _w.AddComponent(truck, new Fdp.Toolkit.Combat.Components.MobilityKill { BelowFraction = 0.6f });
            var other = Vehicle(new Vector3(30f, 9f, 0f), name: "Truck 2");
            Step(); Step();                                                                         // no sight model: seen from the first tick ⇒ open
            Assert.True(RowOf(truck)!.Value.ExposureOpen && RowOf(other)!.Value.ExposureOpen);
            _w.SetComponent(truck, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 350f }); Step();   // disabled
            Assert.False(RowOf(truck)!.Value.ExposureOpen); Assert.Equal(1, RowOf(truck)!.Value.ExposureCount);
            for (int i = 0; i < 3; i++) Step();
            Assert.Equal(1, RowOf(truck)!.Value.ExposureCount);                                      // down: none opens again
            _w.DestroyEntity(other); Step();                                                         // removed with the course
            Assert.False(RowOf(other)!.Value.ExposureOpen);
        }

        // ═══ ⭐⭐ CE-4810 G4-2 (DESIGN_Marksmanship_Training §27) — the RIFLE feeds the tracking ring ═══

        /// <summary>A rifle device carried and OPERATED by <paramref name="operatorMan"/> (a person carrier), in <paramref name="mode"/>, its bore laid <paramref name="offYaw"/> rad off the line from where it IS to <paramref name="aimAt"/>.</summary>
        private Entity Rifle(Entity operatorMan, byte mode, Vector3 aimAt, float offYaw)
        {
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PersonCarrier>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.WeaponDeviceAim>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.WeaponDeviceAim>();
            if (!_w.HasComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>(operatorMan)) { _w.AddComponent(operatorMan, new Fdp.Toolkit.Behavior.Components.PersonCarrier()); _w.AddComponent(operatorMan, new Fdp.Toolkit.Behavior.Components.PassengerBuffer()); }
            var d = _w.CreateEntity();
            _w.AddComponent(d, new SimTransform { Position = _w.GetComponentRO<SimTransform>(operatorMan).Position, Rotation = Quaternion.Identity });
            _w.AddComponent(d, new Fdp.Toolkit.Behavior.Devices.WeaponDeviceAim { Mode = mode });
            _w.AddComponent(d, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = operatorMan, Seat = 3 });
            _w.GetComponentRW<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(operatorMan).Passengers[3] = d;
            Assert.True(Fdp.Toolkit.Behavior.Devices.DevicePoses.TryWorld(_w, d, out var at, out _));   // where the device IS (the carrier's eye)
            var line = Vector3.Normalize(aimAt - at);
            var bore = Vector3.Transform(line, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, offYaw));
            var axis = Vector3.Cross(Vector3.UnitX, bore); float ang = MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.UnitX, bore), -1f, 1f));
            _w.GetComponentRW<SimTransform>(d).Rotation = Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), ang);
            return d;
        }

        /// <summary>
        /// ⭐ G4-2 — the RIFLE source of the tracking ring: a rifle device a trainee operates, OFF SAFE, with its bore laid on a lane figure within the cone, samples 4 Hz into THAT figure's row — the same ring and pick as the console (one measure, ruling 9).
        /// Derived: the truck's plane centre is (30, 0, 1); the bore is turned 0.02 rad about z from the device-to-centre line ⇒ 20 mrad × cos(pitch of the line, ~1 m over 30 m ⇒ 0.9995) = 20.0 mrad (±0.1 for the 0.1 mrad quantum) in every sample;
        /// 2 s of 0.1 s ticks ⇒ 7–8 samples. SAFE samples nothing; a rifle nobody operates samples nothing; a bore 0.2 rad (11.5° &gt; the 6° cone) off samples nothing.
        /// 🔴 Red-proof (compiles): the <c>Mode == Safe</c> test dropped ⇒ the safe rifle is sampled ⇒ the first assertion reads 7–8 ⇒ red.
        /// </summary>
        [Fact]
        public void G42_TheRifleSource_SamplesOffSafe_LaidOnAFigure_NotOnSafe_NotUnoperated_NotOutsideTheCone()
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true, name: "Trainee");
            var truck = Vehicle(new Vector3(30f, 0f, 0f), name: "Truck 1");
            var rifle = Rifle(trainee, Fdp.Toolkit.Behavior.Devices.RifleModes.Safe, new Vector3(30f, 0f, 1f), 0.02f);
            for (int i = 0; i < 12; i++) Step();
            Assert.Equal(0, RowOf(truck)!.Value.TrackCount);                                       // on SAFE: nothing
            _w.GetComponentRW<Fdp.Toolkit.Behavior.Devices.WeaponDeviceAim>(rifle).Mode = Fdp.Toolkit.Behavior.Devices.RifleModes.Single;
            for (int i = 0; i < 20; i++) Step();
            var row = RowOf(truck)!.Value;
            Assert.InRange(row.TrackCount, 7, 8);                                                  // 2 s at 4 Hz
            for (int i = 0; i < row.TrackCount; i++) Assert.InRange(row.TrackAt(i).Mrad10, 199, 201);
            Assert.Equal(20.0f, row.MeanTrackMrad(), 1);
            int held = row.TrackCount;
            _w.GetComponentRW<Fdp.Toolkit.Behavior.Devices.WeaponDeviceAim>(rifle).Mode = Fdp.Toolkit.Behavior.Devices.RifleModes.Auto;   // AUTO samples too
            for (int i = 0; i < 10; i++) Step();
            Assert.True(RowOf(truck)!.Value.TrackCount > held);
            held = RowOf(truck)!.Value.TrackCount;
            _w.GetComponentRW<SimTransform>(rifle).Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.2f);   // 11.5 degrees off the truck: not tracking him
            for (int i = 0; i < 10; i++) Step();
            Assert.Equal(held, RowOf(truck)!.Value.TrackCount);
            // a rifle nobody operates (its man is no trainee): nothing
            var other = Man(Vector3.Zero, site: 7, name: "Not a trainee", force: ForceId.Friend);
            var idle = Rifle(other, Fdp.Toolkit.Behavior.Devices.RifleModes.Single, new Vector3(30f, 0f, 1f), 0.02f);
            _w.GetComponentRW<SimTransform>(rifle).Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.5f);   // the trainee's own one turned away
            held = RowOf(truck)!.Value.TrackCount;
            for (int i = 0; i < 10; i++) Step();
            Assert.Equal(held, RowOf(truck)!.Value.TrackCount);
        }

        /// <summary>⭐ G4-2 / HOT PATH — a steady tick with a rifle off Safe laid on a figure allocates NOTHING (CE-3799: see <see cref="AssertSteadyWindowsAllocateNothing"/>).</summary>
        [Fact]
        public void G42_TheRifleSource_AllocatesNothing_InASteadyTick()
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true, name: "Trainee");
            var truck = Vehicle(new Vector3(30f, 0f, 0f), name: "Truck 1");
            Rifle(trainee, Fdp.Toolkit.Behavior.Devices.RifleModes.Single, new Vector3(30f, 0f, 1f), 0.02f);
            for (int i = 0; i < 300; i++) Step();
            AssertSteadyWindowsAllocateNothing(() => { for (int i = 0; i < 400; i++) Step(); });
            Assert.Equal(64, RowOf(truck)!.Value.TrackCount);
        }

        // ═══ ⭐ CE-4810 G-4b (marksmanship §28 G4b-4) — MuzzleSweep ═══

        private MuzzleSweep? SweepOf(Entity man) => _w.HasComponent<MuzzleSweep>(man) ? _w.GetComponentRO<MuzzleSweep>(man) : null;

        private Vector3 TorsoOf(Entity f) { Assert.True(FigurePlane.TorsoCentre(_w, f, out var c)); return c; }

        private void Turn(Entity rifle, Entity at, float yaw)
        {
            Assert.True(Fdp.Toolkit.Behavior.Devices.DevicePoses.TryWorld(_w, rifle, out var origin, out _));
            var line = Vector3.Normalize(TorsoOf(at) - origin);
            var bore = Vector3.Transform(line, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw));
            var axis = Vector3.Cross(Vector3.UnitX, bore); float ang = MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.UnitX, bore), -1f, 1f));
            _w.GetComponentRW<SimTransform>(rifle).Rotation = Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), ang);
        }

        /// <summary>
        /// ⭐ G4b-4 — the trainee's bore line within 0.5 m of a FRIENDLY man's torso centre, within 50 m, ANY mode (SAFE too), adds the tick's dt to <c>MuzzleSweep.Seconds</c>; <c>Count</c> steps once per entry.
        /// Derived: a friend at 30 m, the bore turned 0.01 rad off his torso centre passes 30 x 0.01 = 0.30 m from it (inside 0.5), 0.03 rad passes 0.90 m (outside); 10 ticks of 0.1 s ⇒ Seconds 1.0 (+/- one tick); a second entry ⇒ Count 2.
        /// An ENEMY in the line, a friend beyond 50 m (60 m) and a friend off the line count nothing.
        /// 🔴 Red-proof (compiles): the <c>SameSide</c> test dropped ⇒ the enemy in the line counts ⇒ the enemy block reads &gt; 0 ⇒ red.
        /// </summary>
        [Fact]
        public void G4b_MuzzleSweep_CountsAFriendInTheLine_AnyMode_NotAnEnemy_NotBeyond50m_NotOutside0p5m()
        {
            _w.RegisterComponent<MuzzleSweep>();
            var trainee = Man(Vector3.Zero, site: 7, trainee: true, name: "Trainee");
            var friend = Man(new Vector3(30f, 0f, 0f), site: 7, name: "Friend", force: ForceId.Friend);
            var rifle = Rifle(trainee, Fdp.Toolkit.Behavior.Devices.RifleModes.Safe, TorsoOf(friend), 0.01f);   // SAFE: muzzle discipline does not depend on the selector
            for (int i = 0; i < 10; i++) Step();
            Assert.NotNull(SweepOf(trainee));
            Assert.InRange(SweepOf(trainee)!.Value.Seconds, 0.9f, 1.0001f);
            Assert.Equal(1, SweepOf(trainee)!.Value.Count);
            Assert.Equal(1, SweepOf(trainee)!.Value.Sweeping);
            Turn(rifle, friend, 0.03f);                                                                    // 0.9 m off: outside the radius
            for (int i = 0; i < 5; i++) Step();
            Assert.Equal(0, SweepOf(trainee)!.Value.Sweeping);
            float held = SweepOf(trainee)!.Value.Seconds;
            for (int i = 0; i < 5; i++) Step();
            Assert.Equal(held, SweepOf(trainee)!.Value.Seconds);
            Turn(rifle, friend, 0.01f);                                                                    // back on him: a second entry
            for (int i = 0; i < 5; i++) Step();
            Assert.Equal(2, SweepOf(trainee)!.Value.Count);
            Assert.InRange(SweepOf(trainee)!.Value.Seconds, held + 0.4f, held + 0.5001f);
            // an ENEMY in the line of a second trainee: nothing
            var t2 = Man(new Vector3(0f, 100f, 0f), site: 8, trainee: true, name: "Trainee 2");
            var foe = Man(new Vector3(30f, 100f, 0f), site: 8, name: "Foe", force: ForceId.Hostile);
            Rifle(t2, Fdp.Toolkit.Behavior.Devices.RifleModes.Single, TorsoOf(foe), 0.0f);
            for (int i = 0; i < 10; i++) Step();
            Assert.Equal((0f, 0), (SweepOf(t2)!.Value.Seconds, SweepOf(t2)!.Value.Count));   // it HAS the component (from his first tick with a rifle), zeroed
            // a friend beyond 50 m: nothing
            var t3 = Man(new Vector3(0f, 200f, 0f), site: 9, trainee: true, name: "Trainee 3");
            var far = Man(new Vector3(60f, 200f, 0f), site: 9, name: "Far friend", force: ForceId.Friend);
            Rifle(t3, Fdp.Toolkit.Behavior.Devices.RifleModes.Single, TorsoOf(far), 0.0f);
            for (int i = 0; i < 10; i++) Step();
            Assert.Equal((0f, 0), (SweepOf(t3)!.Value.Seconds, SweepOf(t3)!.Value.Count));
        }

        /// <summary>⭐ G4b-4 / HOT PATH — a steady tick with a sweeping bore (and the row writer) allocates NOTHING (CE-3799: see <see cref="AssertSteadyWindowsAllocateNothing"/>).</summary>
        [Fact]
        public void G4b_MuzzleSweep_AllocatesNothing_InASteadyTick()
        {
            _w.RegisterComponent<MuzzleSweep>();
            var trainee = Man(Vector3.Zero, site: 7, trainee: true, name: "Trainee");
            var friend = Man(new Vector3(30f, 0f, 0f), site: 7, name: "Friend", force: ForceId.Friend);
            Rifle(trainee, Fdp.Toolkit.Behavior.Devices.RifleModes.Single, TorsoOf(friend), 0.01f);
            for (int i = 0; i < 300; i++) Step();
            AssertSteadyWindowsAllocateNothing(() => { for (int i = 0; i < 400; i++) Step(); });
            Assert.True(SweepOf(trainee)!.Value.Seconds > 70f);   // and it really ran (about 800 x 0.1 s)
        }
    }
}
