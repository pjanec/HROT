using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Physics;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Physics.Systems;
using Xunit;

namespace Fdp.Toolkit.Combat.Tests
{
    /// <summary>
    /// ⭐ Tuning T-4 — the shot log (📄 docs/DESIGN_Terrain_Combat_Tuning.md §4): the systems that decide a round write its record,
    /// and a round that hits a unit in FRONT of a wall never lists the wall (its segment's crossings are held until the raycast
    /// resolves).
    /// </summary>
    public sealed class ShotLogTests : System.IDisposable
    {
        private readonly EntityRepository _world = new();

        public ShotLogTests()
        {
            _world.RegisterComponent<SimTransform>();
            _world.RegisterComponent<SimVelocity>();
            _world.RegisterComponent<BallisticProjectile>();
            _world.RegisterComponent<PhysicsCollider>();
            _world.RegisterEvent<RaycastRequestEvent>();
            _world.RegisterEvent<RaycastResultEvent>();
            _world.RegisterEvent<HitEvent>();
            _world.RegisterEvent<DetonationNotification>();
            _world.SetSingleton(new GlobalTime { FrameNumber = 0, TimeScale = 1f });
            _world.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
            { "type": "FeatureCollection", "features": [
              { "type": "Feature", "properties": { "kind": "wall", "height": 2, "thickness": 0.2, "material": "concrete", "label": "W" }, "geometry": { "type": "LineString", "coordinates": [[0,10],[10,10]] } } ] }
            """));
        }

        public void Dispose() => _world.Dispose();

        private (Entity Bullet, ShotRecord Shot) Fire(Vector3 from, Vector3 to)
        {
            var b = _world.CreateEntity();
            _world.AddComponent(b, new SimTransform { Position = to, Rotation = Quaternion.Identity });
            _world.AddComponent(b, new BallisticProjectile { PreviousPosition = from, Damage = 25f, Penetration = 5f });
            return (b, ShotLog.For(_world).Add(new ShotRecord { Bullet = b, Muzzle = from, Damage = 25f, Penetration = 5f }));
        }

        private void Ballistics()
        {
            new BallisticsSystem().Execute(_world, 0.016f);
            ((EntityCommandBuffer)((ISimulationView)_world).GetCommandBuffer()).Playback(_world);
            _world.Bus.SwapBuffers();
        }

        [Fact]
        public void TheRing_KeepsTheNewest256_NewestFirst_AndForgetsTheEvicted()
        {
            var log = ShotLog.For(_world);
            var first = log.Add(new ShotRecord { Bullet = new Entity(1, 1) });
            for (int i = 2; i <= 300; i++) log.Add(new ShotRecord { Bullet = new Entity(i, 1) });
            Assert.Equal(300, log.Count);
            var recent = log.Recent(1000);
            Assert.Equal(ShotLog.Capacity, recent.Count);
            Assert.Equal(299, recent[0].Seq);
            Assert.Null(log.Of(first.Bullet));
            Assert.Same(ShotLog.For(_world), log);
            Assert.Null(ShotLog.Peek(new EntityRepository()));   // readers never create one
        }

        [Fact]
        public void AStoppedRound_IsRecordedAsStoppedByTerrain_AtTheWall_WithTheCrossingThatStoppedIt_AfterTheGrace()
        {
            var (_, shot) = Fire(new Vector3(5, 0, 1.6f), new Vector3(5, 15, 1.6f));
            Ballistics();
            Assert.Equal(ShotOutcome.InFlight, shot.Outcome);     // ⚠ kept for the grace: a unit in front of the wall may still be struck
            _world.SetSingleton(new GlobalTime { FrameNumber = CombatConstants.StoppedRoundGraceTicks + 1, TimeScale = 1f });
            Ballistics();
            Assert.Equal(ShotOutcome.StoppedByTerrain, shot.Outcome);
            var c = Assert.Single(shot.Crossings);                 // carried from the muzzle to the wall
            Assert.Equal("concrete", c.Material);
            Assert.False(c.Passed);
            Assert.Equal(9.9f, shot.EndPoint!.Value.Y, 3);
        }

        /// <summary>⭐ The latency case: the round has ALREADY been stopped at the wall (and frozen) when the raycast of its last segment
        /// resolves with a unit in front of the wall — the unit is still struck, with the full round, and the wall is not listed.</summary>
        [Fact]
        public void ARoundThatHitsAUnitInFrontOfTheWall_IsAHit_WithTheFullRound_AndNeverListsTheWall()
        {
            var (bullet, shot) = Fire(new Vector3(5, 0, 1.6f), new Vector3(5, 15, 1.6f));
            Ballistics();
            Assert.NotEqual(0u, _world.GetComponent<BallisticProjectile>(bullet).StoppedTick);
            var unit = _world.CreateEntity();
            _world.Bus.Publish(new RaycastResultEvent { Hit = new RaycastHit
            {
                HasHit = 1, RayId = PhysicsConstants.PackBulletRayId(bullet.Index), HitEntity = unit,
                Start = new Vector3(5, 0, 1.6f), End = new Vector3(5, 9.9f, 1.6f), T = 0.5f,
            } });
            _world.Bus.SwapBuffers();
            new HitResolutionSystem().Execute(_world, 0.016f);
            Assert.Equal(ShotOutcome.Hit, shot.Outcome);
            Assert.Equal(unit, shot.HitEntity);
            Assert.Equal(25f, shot.ArrivingDamage);
            Assert.Equal(5f, shot.ArrivingPenetration);
            Assert.Empty(shot.Crossings);                         // the wall is beyond the unit
            _world.Bus.SwapBuffers();
            var det = Assert.Single(_world.Bus.Read<DetonationNotification>().ToArray());
            Assert.Equal(25f, det.Damage);
        }

        [Fact]
        public void ARoundThatOutlivesItsLifetime_IsExpired()
        {
            var (_, shot) = Fire(new Vector3(50, 0, 1.6f), new Vector3(50, 15, 1.6f));
            _world.SetSingleton(new GlobalTime { FrameNumber = CombatConstants.BulletLifetimeTicks + 1, TotalTime = (CombatConstants.BulletLifetimeTicks + 1) / (double)GuidedRound.TicksPerSecond, TimeScale = 1f });   // ⭐ CE-3539 — the lifetime is sim seconds
            Ballistics();
            Assert.Equal(ShotOutcome.Expired, shot.Outcome);
        }

        // ═══ ⭐ CE-3518 (DESIGN_Threaded_Simulation_Presentation §13.2a) — the log FORWARD: DeltaSince on the sim's log, Merge into the presentation world's own ═══

        private static ShotRecord NewShot(int bullet) => new() { Bullet = new Entity(bullet, 1), Damage = 25f };

        /// <summary>A shot added, then ENDED a tick later ⇒ the second delta carries it again and A's copy ends too; A's record is a copy, never the sim's
        /// object; a quiet step (nothing changed) reads null. 🔴 Red-proof: <c>End</c> not bumping the revision ⇒ the second delta is null and A's copy stays InFlight.</summary>
        [Fact]
        public void CE3518_AShotAddedThenEnded_IsForwardedTwice_AsACopy_AndAQuietStepForwardsNothing()
        {
            var sim = new ShotLog(); var ui = new ShotLog();
            var shot = sim.Add(NewShot(1));
            var d1 = sim.DeltaSince(0)!;
            Assert.Single(d1.Records);
            ui.Merge(d1);
            var onA = ui.At(0)!;
            Assert.NotSame(shot, onA);                                  // a copy, not the sim's object
            Assert.Equal(ShotOutcome.InFlight, onA.Outcome);
            Assert.Same(onA, ui.Of(shot.Bullet));                       // the by-bullet index follows

            Assert.Null(sim.DeltaSince(d1.UpTo));                       // a quiet step: nothing to send

            ShotLog.End(shot, ShotOutcome.Expired, 9, new Vector3(1, 2, 3));
            var d2 = sim.DeltaSince(d1.UpTo)!;                          // ended a tick later: sent again
            Assert.Single(d2.Records);
            ui.Merge(d2);
            Assert.Equal(ShotOutcome.Expired, ui.At(0)!.Outcome);
            Assert.Equal(9u, ui.At(0)!.EndTick);
            Assert.Equal(new Vector3(1, 2, 3), ui.At(0)!.EndPoint);
            Assert.Null(ui.Of(shot.Bullet));                            // ended ⇒ no longer in flight on A either
            Assert.Equal(sim.Count, ui.Count);
            Assert.NotSame(shot.Crossings, ui.At(0)!.Crossings);
        }

        [Fact]
        public void CE3518_TheForward_KeepsA_AsTheRingOfTheNewest256_AndNeverGoesBackwards()
        {
            var sim = new ShotLog(); var ui = new ShotLog();
            for (int i = 1; i <= 300; i++) sim.Add(NewShot(i));
            ui.Merge(sim.DeltaSince(0)!);
            Assert.Equal(300, ui.Count);
            Assert.Equal(ShotLog.Capacity, ui.Recent(1000).Count);
            Assert.Equal(299, ui.Recent(1)[0].Seq);
            Assert.Null(ui.At(43));                                      // evicted on the sim, so not on A
            Assert.NotNull(ui.At(44));
            var stale = new LogDelta<ShotRecord>(1, new[] { new ShotRecord { Seq = 10, Bullet = new Entity(77, 1) } });
            ui.Merge(stale);                                             // an older round never overwrites the ring
            Assert.Null(ui.At(10));
            Assert.Equal(299, ui.Recent(1)[0].Seq);
        }

        [Fact]
        public void CE3518_ADetonation_IsForwardedByValue_AndTheAddOnlyLogGoesQuietAfterwards()
        {
            var sim = new DetonationLog(); var ui = new DetonationLog();
            var rec = new DetonationRecord { Seq = sim.NextSeq(), Warhead = "HE", Burst = new Vector3(4, 5, 6) };
            rec.Effects.Add(new DetonationEffect(new Entity(3, 1), "Standing", 1, 2f, 1f, 1f, 0f, 1f, 1f, 0f, 1f, 1f, 2f, null));
            rec.DoorsBreached.Add("door 1");
            sim.Add(rec);
            var d = sim.DeltaSince(0)!;
            ui.Merge(d);
            var onA = ui.At(0)!;
            Assert.NotSame(rec, onA);
            Assert.Equal("HE", onA.Warhead);
            Assert.Single(onA.Effects);
            Assert.NotSame(rec.DoorsBreached, onA.DoorsBreached);
            Assert.Equal("door 1", Assert.Single(onA.DoorsBreached));
            Assert.Null(sim.DeltaSince(d.UpTo));
            Assert.Equal(sim.Count, ui.Count);
        }

        [Fact]
        public void CE3518_AReport_IsForwardedByValue_WithItsVerdict_AndATouchedOneIsSentAgain()
        {
            var sim = new Squad.Command.SquadReportLog(); var ui = new Squad.Command.SquadReportLog();
            var e = new Squad.Command.SquadReportLogEntry { FromUnit = new Entity(1, 1), ToUnit = new Entity(2, 1), Verdict = "not-owned-here" };
            sim.Add(e);
            e.Verdict = "folded";                                        // the inbox sets it in the same pass
            var d1 = sim.DeltaSince(0)!;
            ui.Merge(d1);
            var onA = Assert.Single(ui.Recent(10));
            Assert.NotSame(e, onA);
            Assert.Equal("folded", onA.Verdict);
            Assert.Equal(1, onA.Serial);
            Assert.Null(sim.DeltaSince(d1.UpTo));
            e.Verdict = "stale"; sim.Touch(e);
            ui.Merge(sim.DeltaSince(d1.UpTo)!);
            Assert.Equal("stale", Assert.Single(ui.Recent(10)).Verdict);   // replaced, not duplicated
        }
    }
}
