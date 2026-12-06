using System;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Systems;
using Xunit;

namespace Fdp.Toolkits.Tests.Combat
{
    /// <summary>
    /// ⭐ B-4 (CE-4802; docs/designs/training/DESIGN_Marksmanship_Training.md §17) — <see cref="TargetMechanismSystem"/>: a pop-up starts down; exposure i rises at <c>Rise[i]</c> sim seconds after the mechanism's first tick (Exposure counts, UpSince is stamped);
    /// a strike by any round brings it down (reason Hit) when <c>FallsWhenHit</c>; its <c>Hold[i]</c> brings it down (reason Timeout); the next exposure rises on its own time; a static mechanism is left alone; nothing while a replay is shown; no allocation per frame.
    /// </summary>
    public sealed class TargetMechanismSystemTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly TargetMechanismSystem _sys = new();
        private readonly Entity _t;
        private double _now;

        public TargetMechanismSystemTests()
        {
            _w.RegisterComponent<TargetMechanism>();
            _w.Bus.Register<DetonationNotification>();
            _w.SetSingleton(new GlobalTime { TotalTime = 0d, DeltaTime = 0.1f });
            _t = _w.CreateEntity();
            var m = new TargetMechanism { Kind = TargetMechanism.PopUp, FallsWhenHit = 1, Count = 2 };
            m.Rise[0] = 3f; m.Rise[1] = 10f; m.Hold[0] = 5f; m.Hold[1] = 5f;
            _w.AddComponent(_t, m);
        }

        public void Dispose() => _w.Dispose();

        private TargetMechanism M => _w.GetComponentRO<TargetMechanism>(_t);

        private void Step(double dt = 0.1d)
        {
            _now += dt;
            _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = (float)dt });
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, (float)dt);
        }

        private void RunTo(double t) { while (_now < t - 1e-9) Step(); }

        [Fact]
        public void StartsDown_RaisesAtRise_FallsWhenHit_ReasonHit_AndTheNextExposureRisesOnItsTime()
        {
            Step();                                   // the first tick takes the time origin
            Assert.Equal(1, M.Armed); Assert.Equal(0, M.Up);
            RunTo(2.9); Assert.Equal(0, M.Up);        // never up before its time
            RunTo(3.1); Assert.Equal(1, M.Up); Assert.Equal(1u, M.Exposure);
            Assert.InRange(M.UpSince, 3.0, 3.11);
            _w.Bus.Publish(new DetonationNotification { Target = _t });   // a round strikes it
            Step();
            Assert.Equal(0, M.Up); Assert.Equal(TargetMechanism.DownByHit, M.DownReason);
            RunTo(9.9); Assert.Equal(0, M.Up);
            RunTo(10.2); Assert.Equal(1, M.Up); Assert.Equal(2u, M.Exposure);   // the second exposure, on its own time
        }

        [Fact]
        public void TheHold_BringsItDown_Timeout_ThenTheSecondExposureRises_AndOnlyThenItStaysDown()
        {
            RunTo(7.9); Assert.Equal(1, M.Up);
            RunTo(8.1); Assert.Equal(0, M.Up); Assert.Equal(TargetMechanism.DownByTimeout, M.DownReason);
            RunTo(10.2); Assert.Equal(1, M.Up); Assert.Equal(2u, M.Exposure);
            RunTo(15.2); Assert.Equal(0, M.Up); Assert.Equal(TargetMechanism.DownByTimeout, M.DownReason);
            RunTo(30); Assert.Equal(0, M.Up); Assert.Equal(2u, M.Exposure);     // Count 2: no third
        }

        [Fact]
        public void AStrikeWhenFallsWhenHitIsOff_LeavesItUp_AStaticMechanismIsLeftAlone_AReplayIsLeftAlone()
        {
            ref var m = ref _w.GetComponentRW<TargetMechanism>(_t);
            m.FallsWhenHit = 0;
            RunTo(3.5);
            _w.Bus.Publish(new DetonationNotification { Target = _t });
            Step();
            Assert.Equal(1, M.Up);
            var stat = _w.CreateEntity();
            _w.AddComponent(stat, new TargetMechanism { Kind = TargetMechanism.Static, Count = 1 });
            RunTo(5);
            Assert.Equal(0, _w.GetComponentRO<TargetMechanism>(stat).Armed); Assert.Equal(0, _w.GetComponentRO<TargetMechanism>(stat).Up);
            Fdp.Toolkit.Replay.ReplayState.Enter(_w);
            RunTo(9);                                  // the hold ended at 8.0, but a replay is shown: the recording owns the world
            Assert.Equal(1, M.Up);
            Fdp.Toolkit.Replay.ReplayState.Leave(_w);
        }

        [Fact]
        public void AFrameWithNothingToDo_AllocatesNothing()
        {
            RunTo(4);                                  // up, waiting for its hold
            for (int i = 0; i < 5; i++) Step(0.01);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++) Step(0.001);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
