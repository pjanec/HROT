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

        private long Window()
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) Step();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
    }
}
