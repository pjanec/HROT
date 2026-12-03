using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Perception;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Replication;
using Xunit;

namespace Fdp.Toolkits.Tests.Combat
{
    /// <summary>
    /// ⭐⭐ E-2 (CE-4809; marksmanship §23 EE-1) — <see cref="FigureExposureSystem"/>: the lane's trainee SEES a figure ⇒ <see cref="FigureExposure"/> is stamped ONCE at that tick and never moved; with the sight model ON a figure the trainee does not hold
    /// stays unstamped (an enemy behind a wall is not exposed); with it OFF (no <c>ActiveSensorTracks</c>) the trainee sees him from the first tick; a figure of ANOTHER lane's site, a trainee man and a dead man are never stamped; a quiet tick (everything
    /// stamped) allocates nothing. 🔴 Red-proof (compiles): the <c>HasComponent&lt;FigureExposure&gt;</c> skip dropped ⇒ the stamp moves every tick ⇒ the once row reads a later time ⇒ red.
    /// </summary>
    public sealed class FigureExposureSystemTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly FigureExposureSystem _sys = new();
        private double _now;

        public FigureExposureSystemTests()
        {
            _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<global::CarKinem.Core.VehicleParams>(); _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            _w.RegisterComponent<FigureExposure>(); _w.RegisterComponent<Hrot.Common.TraineeOf>(); _w.RegisterComponent<EpisodeTag>();
            _w.SetSingleton(new GlobalTime { TotalTime = 0d, DeltaTime = 1f / 60f });
        }

        public void Dispose() => _w.Dispose();

        private void Step(double dt = 0.1) { _now += dt; _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = (float)dt }); _sys.Execute(_w, (float)dt); }

        private Entity Man(Vector3 at, int site = 0, bool trainee = false, float health = 100f)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Pedestrian });
            _w.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
            if (site != 0 && !trainee) _w.AddComponent(e, new EpisodeTag { SiteNetworkId = site });
            if (trainee) _w.AddComponent(e, new Hrot.Common.TraineeOf { Site = new EntityRef(site) });
            return e;
        }

        private double? Seen(Entity f) => _w.HasComponent<FigureExposure>(f) ? (double)_w.GetComponentRO<FigureExposure>(f).FirstSeenAt : null;

        [Fact]
        public unsafe void WithNoSightModel_TheTraineeSeesHimFromTheFirstTick_StampedOnce_AndNoOneElseIsStamped()
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true);
            var mine = Man(new Vector3(30f, 0f, 0f), site: 7); var other = Man(new Vector3(35f, 0f, 0f), site: 8); var dead = Man(new Vector3(40f, 0f, 0f), site: 7, health: 0f);
            Step();
            Assert.Equal(0.1, Seen(mine));                       // no ActiveSensorTracks registered ⇒ seen from his first tick
            Assert.Null(Seen(other)); Assert.Null(Seen(dead)); Assert.Null(Seen(trainee));   // another lane's man, a dead man, the trainee himself
            for (int i = 0; i < 20; i++) Step();
            Assert.Equal(0.1, Seen(mine));                       // ONCE: never moved
        }

        [Fact]
        public unsafe void WithTheSightModelOn_HeIsStampedWhenTheTraineeHoldsHimVisually_NotBefore_AndOnce()
        {
            _w.RegisterComponent<ActiveSensorTracks>();
            var trainee = Man(Vector3.Zero, site: 7, trainee: true);
            _w.AddComponent(trainee, new ActiveSensorTracks());
            var f = Man(new Vector3(30f, 0f, 0f), site: 7);
            for (int i = 0; i < 5; i++) Step();
            Assert.Null(Seen(f));                                // behind a wall: not exposed
            ref var tracks = ref _w.GetComponentRW<ActiveSensorTracks>(trainee);
            tracks.Count = 1; tracks.EntityIds[0] = (long)f.PackedValue; tracks.Modalities[0] = (byte)SensorModality.Acoustic;
            Step();
            Assert.Null(Seen(f));                                // heard, not seen: Visual is the modality
            tracks.Modalities[0] = (byte)SensorModality.Visual;
            Step();
            double at = _now;
            Assert.Equal(at, Seen(f));                           // the tick his track turned Visual
            for (int i = 0; i < 10; i++) Step();
            Assert.Equal(at, Seen(f));                           // once
        }

        [Fact]
        public void AQuietTick_AllocatesNothing()
        {
            var trainee = Man(Vector3.Zero, site: 7, trainee: true);
            for (int i = 0; i < 4; i++) Man(new Vector3(30f + i, 0f, 0f), site: 7);
            for (int i = 0; i < 30; i++) Step();                 // everything stamped
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) Step();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
