using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Perception.Signatures;
using Xunit;

namespace Fdp.Toolkit.Perception.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3061</c> — heat builds while an entity runs or fires and cools when it stops (R-205,
    /// docs/DESIGN_Thermal_And_Acoustic_Sensing.md §5.2).
    /// </summary>
    public class ThermalHeatSystemTests
    {
        private static (EntityRepository w, Entity e) World()
        {
            var w = new EntityRepository();
            w.RegisterComponent<SimTransform>();
            w.RegisterComponent<ThermalState>();
            w.RegisterEvent<WeaponFireNotification>();
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            w.AddComponent(e, new ThermalState
            {
                BaseSignature = 0.3f, RunningHeatPerSecond = 0.5f, FiringHeatPerShot = 0.1f, CooldownPerSecond = 0.2f, ReferenceSpeed = 5f,
            });
            return (w, e);
        }

        // ── ⭐ CE-4658 (thermal drivers TD-S2; DESIGN_Thermal_Drivers.md §4e) — HeatSourceSystem: the replicated DECISION and its times, written on a change.
        //    (The CE-3061 integration rails — heat built by running / by each shot — retired with the integration: the heat is now computed by every reader.)

        private sealed class Driven
        {
            public readonly EntityRepository W = new();
            public HeatSourceSystem Sys = new();   // ⭐ CE-3565 — replaceable: a restore runs on with a FRESH system
            public double T;
            public readonly Entity E;

            public Driven(bool engine, bool crewed = false, HeatSource? authored = null)
            {
                W.RegisterComponent<SimTransform>();
                W.RegisterComponent<ThermalState>();
                W.RegisterComponent<HeatSource>();
                W.RegisterComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>();
                W.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
                W.RegisterEvent<Fdp.Toolkit.Terrain.GroundHeatMarkEvent>();
                W.RegisterComponent<global::CarKinem.Core.VehicleParams>();
                E = W.CreateEntity();
                W.AddComponent(E, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                var type = engine ? ThermalDefaults.For(Fdp.Toolkit.Tkb.Domain.LocomotionClass.Tracked)! : ThermalDefaults.For(Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian)!;
                W.AddComponent(E, new ThermalState
                {
                    BaseSignature = type.BaseSignature, RunningHeatPerSecond = type.RunningHeatPerSecond, CooldownPerSecond = type.CooldownPerSecond,
                    ReferenceSpeed = type.ReferenceSpeed, IdleHeat = type.IdleHeat, RunningHeat = type.RunningHeat, HasPowerPlant = type.HasPowerPlant,
                    PowerClass = (byte)type.PowerClass, HotEnd = (byte)type.HotEnd,
                });
                if (crewed) W.AddComponent(E, new Fdp.Toolkit.Behavior.Components.BehaviorState());
                if (engine) W.AddComponent(E, new global::CarKinem.Core.VehicleParams { Length = 6.9f, Width = 3.6f });   // the hull a ground mark takes its footprint from
                if (authored is { } a) W.AddComponent(E, a);
                W.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0 });
            }

            /// <summary>Steps <paramref name="seconds"/> at <paramref name="speed"/> m/s along +X, 0.1 s a frame.</summary>
            public void Run(double seconds, float speed)
            {
                for (int i = 0, n = (int)Math.Round(seconds / 0.1); i < n; i++)
                {
                    T += 0.1;
                    W.SetSingletonUnmanaged(new GlobalTime { TotalTime = T });
                    W.GetComponentRW<SimTransform>(E).Position += new Vector3(speed * 0.1f, 0f, 0f);
                    Sys.Execute(W, 0.1f);
                    W.Bus.SwapBuffers();
                }
            }

            public HeatSource Source => W.GetComponentRO<HeatSource>(E);
        }

        /// <summary>
        /// ⭐ A body: Standing from the start (times −∞, never moved), Moving at the edge it started, Standing again stamped at the moment it STOPPED (not when the
        /// debounce ended) — so a man who just ran reads warmer than one who stood (the calculator), and a minute's rest cools him back.
        /// 🔴 Red-proof: stamp the stop at the debounce's end ⇒ <c>MotionSince</c> is 1 s late ⇒ red.
        /// </summary>
        [Fact]
        public void CE4658_ABody_StandsMovesAndStands_StampedAtItsEdges()
        {
            var d = new Driven(engine: false);
            d.Run(1.0, 0f);
            Assert.Equal(HeatSourceState.Standing, d.Source.State);
            Assert.True(double.IsNegativeInfinity(d.Source.MotionSince.Seconds));

            d.Run(30.0, 3f);                                    // a 30 s run
            Assert.Equal(HeatSourceState.Moving, d.Source.State);
            Assert.Equal(1.1, d.Source.MotionSince.Seconds, 3);

            d.Run(2.0, 0f);
            Assert.Equal(HeatSourceState.Standing, d.Source.State);
            Assert.Equal(31.1, d.Source.MotionSince.Seconds, 3);   // when he stopped

            var type = d.W.GetComponentRO<ThermalState>(d.E);
            var stood = HeatSource.Of(HeatSourceState.Standing, (SimInstant)double.NegativeInfinity, (SimInstant)double.NegativeInfinity);
            Assert.True(ThermalDriversOps.Signature(in type, d.Source, 0f, d.T) > ThermalDriversOps.Signature(in type, stood, 0f, d.T) + 0.2f);
            Assert.Equal(ThermalDriversOps.Signature(in type, stood, 0f, d.T + 400), ThermalDriversOps.Signature(in type, d.Source, 0f, d.T + 400), 3);
        }

        /// <summary>
        /// ⭐ CE-3565 (R-3039 S1) — the system's memory is on the ENTITY (<see cref="HeatTrack"/>), so a fresh system — what every system is to a restored
        /// world — carries on exactly: a crewed engine that stopped 1 s ago still idles 3 s after it STOPPED, stamped then. 🔴 Before, the timers were in the
        /// system (<c>_tracks</c>): a fresh one saw the tank for the first time and the stop was never decided; a dry run's second Play found the abandoned
        /// future's track instead and started from where the first Play had got to.
        /// </summary>
        [Fact]
        public void CE3565_AFreshSystem_CarriesOnFromTheEntitysTrack()
        {
            var d = new Driven(engine: true, crewed: true);
            d.Run(1.0, 0f);
            d.Run(10.0, 8f);
            Assert.Equal(HeatSourceState.Running, d.Source.State);
            d.Run(1.0, 0f);                                          // stopped at 11.1, still Running (the debounce)
            Assert.Equal(HeatSourceState.Running, d.Source.State);

            d.Sys = new HeatSourceSystem();                          // the restored world's view: a system with no memory of its own
            d.Run(2.5, 0f);
            Assert.Equal(HeatSourceState.Idle, d.Source.State);
            Assert.Equal(11.1, d.Source.Since.Seconds, 3);           // stamped when it stopped — the track came with the entity
        }

        /// <summary>
        /// ⭐ An engine: a crewed one (a brain) starts Idle, runs while it drives, idles again 3 s after it stops — stamped when it stopped; a short pause in
        /// traffic keeps it Running (hysteresis). 🔴 Red-proof: no debounce ⇒ the 1 s pause flips it to Idle ⇒ red.
        /// </summary>
        [Fact]
        public void CE4658_ACrewedEngine_IdlesRunsAndIdles_AShortPauseKeepsItRunning()
        {
            var d = new Driven(engine: true, crewed: true);
            d.Run(1.0, 0f);
            Assert.Equal(HeatSourceState.Idle, d.Source.State);
            d.Run(10.0, 8f);
            Assert.Equal(HeatSourceState.Running, d.Source.State);
            double since = d.Source.Since.Seconds;
            d.Run(1.0, 0f);                                          // a pause in traffic
            d.Run(5.0, 8f);
            Assert.Equal(HeatSourceState.Running, d.Source.State);
            Assert.Equal(since, d.Source.Since.Seconds, 6);           // no new decision
            d.Run(5.0, 0f);
            Assert.Equal(HeatSourceState.Idle, d.Source.State);
            Assert.Equal(17.1, d.Source.Since.Seconds, 3);
        }

        /// <summary>
        /// ⭐ The rule is EDGE-triggered: a tank authored Off (parked, empty — or a crew on silent watch) stays Off while it stands, however long; it runs once it
        /// moves; and a destroyed one is Dead. 🔴 Red-proof: re-deciding from the crew every frame ⇒ the authored Off flips to Idle ⇒ red.
        /// </summary>
        [Fact]
        public void CE4658_AnAuthoredOff_HoldsUntilItMoves_AndADestroyedEngineIsDead()
        {
            var d = new Driven(engine: true, crewed: true, authored: HeatSource.Of(HeatSourceState.Off, SimInstant.Zero, SimInstant.Zero));
            d.Run(60.0, 0f);
            Assert.Equal(HeatSourceState.Off, d.Source.State);
            Assert.True(double.IsNegativeInfinity(d.Source.Since.Seconds));   // times reset at load: off "forever" = cold
            d.Run(2.0, 6f);
            Assert.Equal(HeatSourceState.Running, d.Source.State);
            d.W.AddComponent(d.E, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
            d.Run(0.2, 0f);
            Assert.Equal(HeatSourceState.Dead, d.Source.State);
        }

        /// <summary>
        /// ⭐ TD-14: a tank that idled 2 min and drives off hands its stand to terrain's writer — ONE event, its engine time, hot end rear, power class tank; a
        /// stand with the engine off leaves none. 🔴 Red-proof: drop the <c>LeaveStand</c> call ⇒ no event ⇒ red.
        /// </summary>
        [Fact]
        public void CE4658_LeavingAStandItIdledAt_HandsTerrainAWarmMark()
        {
            var d = new Driven(engine: true, crewed: true);
            d.Run(120.0, 0f);
            d.Run(0.1, 8f);                       // the step it leaves (published, then swapped readable)
            var marks = new System.Collections.Generic.List<Fdp.Toolkit.Terrain.GroundHeatMarkEvent>();
            foreach (ref readonly var m in d.W.ReadEvents<Fdp.Toolkit.Terrain.GroundHeatMarkEvent>()) marks.Add(m);
            Assert.Single(marks);
            var mark = marks[0].Mark;
            Assert.InRange(mark.EngineOnSeconds, 119f, 121f);
            Assert.Equal(Fdp.Toolkit.Terrain.HeatMarkEnd.Rear, mark.HotEnd);
            Assert.Equal(Fdp.Toolkit.Terrain.ThermalPowerClass.Tank, mark.PowerClass);

            var off = new Driven(engine: true, crewed: false);
            off.Run(120.0, 0f);
            off.Run(0.1, 8f);
            int n = 0;
            foreach (ref readonly var _ in off.W.ReadEvents<Fdp.Toolkit.Terrain.GroundHeatMarkEvent>()) n++;
            Assert.Equal(0, n);
        }

        /// <summary>⭐ 0 B in the steady state (CLAUDE.md hot path): a standing and a driving entity allocate nothing per frame once tracked.</summary>
        [Fact]
        public void CE4658_TheWriter_AllocatesNothingInTheSteadyState()
        {
            var d = new Driven(engine: true, crewed: true);
            d.Run(1.0, 0f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            d.Run(5.0, 0f);
            d.Run(5.0, 8f);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>
        /// ⭐ <c>CE-1358</c> (DESIGN_Weapon_Layers §5k) + ⭐⭐ <c>CE-11083</c> — a hot STATION weapon carried in a vehicle (a door gun on its helicopter) warms the vehicle
        /// for the thermal sensor, in CLOSED FORM from the station weapon's own <c>WeaponAmmo</c> burst record (<see cref="Fdp.Toolkit.Combat.BarrelHeat.At"/>, the rule a
        /// unit's own mounts use): the hottest counts, it cools by the rule, and nothing is written per frame (⛔ <c>ThermalHeatSystem</c>'s copy retired). 0 B.
        /// 🔴 Red-proof: <c>StationBarrelHeat</c> taking the FIRST passenger, not the hottest ⇒ 0.5 ⇒ red.
        /// </summary>
        [Fact]
        public void CE11083_AHotStationWeapon_WarmsItsVehicle_InClosedForm()
        {
            var (w, e) = World();
            w.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponAmmo>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            Entity Gun(float heat, double lastShot)
            {
                var g = w.CreateEntity();
                var ammo = Fdp.Toolkit.Combat.Components.WeaponAmmo.Empty();
                ammo.Count = 1;
                ammo.SetBurst(0, 10, lastShot - 1.0, lastShot, heat, 0.1f);   // cools 0.1 a second
                w.AddComponent(g, ammo);
                return g;
            }
            var other = Gun(0.5f, 10.0);
            var doorGun = Gun(0.9f, 10.0);
            var buf = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 2 };
            buf.Passengers[0] = other; buf.Passengers[1] = doorGun;
            w.AddComponent(e, buf);

            Assert.Equal(0.9f, ThermalDriversOps.StationBarrelHeat(w, e, 10.0), 3);            // the hottest
            Assert.Equal(0.6f, ThermalDriversOps.StationBarrelHeat(w, e, 13.0), 3);            // cooled by the rule (0.9 − 3 × 0.1)
            Assert.Equal(0f, ThermalDriversOps.StationBarrelHeat(w, e, 30.0), 3);              // cold
            Assert.Equal(0f, ThermalDriversOps.StationBarrelHeat(w, other, 10.0), 3);           // a gun carries none
            var t = w.GetComponentRO<ThermalState>(e);
            float barrel = ThermalDriversOps.StationBarrelHeat(w, e, 10.0);
            Assert.Equal(0.3f + 0.9f * 0.7f, ThermalDriversOps.Signature(in t, default, 0f, 0.0, barrel), 3);   // the barrel is hotter than the cold body
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) barrel = ThermalDriversOps.StationBarrelHeat(w, e, 10.0 + i * 0.01);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
