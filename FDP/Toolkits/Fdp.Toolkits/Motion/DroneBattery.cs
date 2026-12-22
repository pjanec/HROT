using System;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ SD-S2b (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13c D-108) — a drone's BATTERY: ONE state, the fraction left (1 full … 0 empty).
    /// Written by <see cref="DroneBatterySystem"/> only (the drone's brain node: the brain group, <c>HrotOwnershipGroups</c>), drained while it is AIRBORNE by
    /// <c>dt ÷ FlightParams.EnduranceSeconds</c> and frozen in pause (the system runs only on a frame that advances time — 🔒 user `2026-11-27`: <i>"drone battery
    /// must freeze"</i>). Read by the AI drones (<c>DroneReconBehavior</c>, <c>AirAttackNodes.Dive</c>: empty ⇒ down where it is) and, next, by the remote pilot
    /// and the ground station's OSD (SD-S2c / S2d). Added full at creation (<see cref="FlightTkbTranslator"/>, a drone type only — <see cref="DroneBatteries.IsBatteryDrone"/>);
    /// a scenario may author a lower start (it is saved, so the authored value survives a load). Unmanaged, recorded.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.DroneBattery)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-4772 — declared: world state, recorded and saved (the authored start survives a load; what it got by default)
    public struct DroneBattery
    {
        /// <summary>The charge left, 1 = full … 0 = empty.</summary>
        public float Remaining01;
    }

    /// <summary>⭐ SD-S2b (D-108) — the one rule of who has a battery, and how a reader asks it.</summary>
    public static class DroneBatteries
    {
        /// <summary>
        /// ⭐ The unmanned-aircraft rule: a DIS type in SISO's unmanned air category (1.2.*.50) — the FPV, recon and bomber quadcopters
        /// (<c>NedTkbCatalog.DefineFpvDrone / DefineReconDrone / DefineBomberDrone</c>). ⭐ ONE rule: the radar SAM's "is it unmanned" reads it too.
        /// </summary>
        public static bool IsUnmannedAir(in DISEntityType t) => t.Kind == DisCodes.Kind.Platform && t.Domain == DisCodes.Domain.Air && t.Category == DisCodes.AirCategory.Unmanned;

        /// <summary>A type that gets a <see cref="DroneBattery"/> at creation: an unmanned aircraft whose flight has an endurance (a helicopter's
        /// <c>EnduranceSeconds</c> is no battery anybody flies down on, so it gets none).</summary>
        public static bool IsBatteryDrone(in DISEntityType type, FlightParamsDto flight) => flight.EnduranceSeconds > 0f && IsUnmannedAir(type);

        /// <summary>⭐ <c>CE-13142</c> (Airfields §12a B1, §19: the drones' endurance EXTENDED to planes, no second one) — a PLANE's fuel is the same state: drained airborne by its type's endurance, filled again on the ground over its
        /// turnaround (<see cref="DroneBatterySystem.Drain"/>). It has no radio link, so it is not a <see cref="IsBatteryDrone"/>.</summary>
        public static bool IsFuelledPlane(FlightParamsDto flight, Fdp.Toolkit.Tkb.Domain.LocomotionClass loco) => flight.EnduranceSeconds > 0f && loco == Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing;

        /// <summary>Whether <paramref name="e"/> has a battery and it is empty. No battery ⇒ false (it never runs out).</summary>
        public static bool Empty(EntityRepository world, Entity e)
            => world.IsComponentTypeRegistered<DroneBattery>() && world.HasComponent<DroneBattery>(e) && world.GetComponentRO<DroneBattery>(e).Remaining01 <= 0f;

        /// <summary>The charge left (0 … 1); 1 for an entity with no battery.</summary>
        public static float Remaining(EntityRepository world, Entity e)
            => world.IsComponentTypeRegistered<DroneBattery>() && world.HasComponent<DroneBattery>(e) ? world.GetComponentRO<DroneBattery>(e).Remaining01 : 1f;
    }

    /// <summary>
    /// ⭐⭐ SD-S2b (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13c D-108) — the ONE writer of <see cref="DroneBattery"/>: each drone this node owns the
    /// battery of, while it is airborne (<see cref="FlightGround.OnTheGround"/> false), loses <c>dt ÷ FlightParams.EnduranceSeconds</c>, never below 0. A drone on
    /// the ground or already empty is left as it is. <see cref="TickPolicy.WhenTimeAdvances"/> ⇒ nothing drains in pause. Serial (a handful of drones, each writes
    /// only its own battery — no cross-entity read). ⛔⛔ Hot path (R-2084): the query is built once, a steady frame allocates nothing.
    /// Registered by the CGF pack (every brain host: the CGF node and the editor), before the brain tick reads it.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class DroneBatterySystem : IEcsModuleSystem
    {
        private readonly bool _gateOnAuthority;
        private EntityQuery? _drones;

        /// <param name="gateOnAuthority">Drain only the batteries this node owns — ⭐ CE-13077 (R-4, user: "move the battery to the muscle too") the MUSCLE group's owner, the motion node.</param>
        public DroneBatterySystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (deltaTime <= 0f || view is not EntityRepository repo || !repo.IsComponentTypeRegistered<DroneBattery>()) return;
            _drones ??= repo.Query().With<DroneBattery>().Build();   // ⭐ CE-13068 — a ground robot's battery too (no FlightParams: GroundDrain)
            foreach (var e in _drones) Drain(repo, e, deltaTime, _gateOnAuthority);
        }

        /// <summary>One drone's step (public for the rails): airborne ⇒ the charge falls by <paramref name="dt"/> ÷ its endurance.</summary>
        public static void Drain(EntityRepository repo, Entity e, float dt, bool gateOnAuthority = false)
        {
            if (gateOnAuthority && !repo.HasAuthority<DroneBattery>(e)) return;
            if (!repo.IsComponentTypeRegistered<FlightParams>() || !repo.HasComponent<FlightParams>(e)) { GroundDrain(repo, e, dt); return; }
            float endurance = repo.GetComponentRO<FlightParams>(e).EnduranceSeconds;
            if (endurance <= 0f) return;
            endurance *= Fdp.Toolkit.Combat.LethalityScales.Endurance(repo);   // ⭐ CE-6016 (devices §3.13h LS-3) — the scenario's scale, in the ONE writer
            float left = repo.GetComponentRO<DroneBattery>(e).Remaining01;
            bool down = FlightGround.OnTheGround(repo, e);
            if (down && left < 1f && Locomotions.Of(repo, e) == LocomotionClass.FixedWing)   // ⭐ CE-13142 — a plane on the ground is refuelled, empty to full over its turnaround
            {
                float turn = repo.GetComponentRO<FlightParams>(e).Turnaround;
                repo.SetComponent(e, new DroneBattery { Remaining01 = MathF.Min(1f, left + dt / MathF.Max(1f, turn)) });
                return;
            }
            if (left <= 0f || down) return;
            // ⭐ CE-2509 (drone §10.2, MD-3) — a fast drain acts HERE, in the battery's one writer: × the malfunction's severity — ⭐ CE-13077 (R-4) read from the airframe
            //   condition the brain derives from its rows (this runs on the MOTION node now, which never reads a malfunction row, marksmanship §26)
            float k = repo.IsComponentTypeRegistered<AirframeCondition>() && repo.HasComponent<AirframeCondition>(e) ? repo.GetComponentRO<AirframeCondition>(e).DrainFactor : 1f;
            if (k <= 0f) k = 1f;   // an older condition without the field
            repo.SetComponent(e, new DroneBattery { Remaining01 = MathF.Max(0f, left - dt * k / endurance) });
        }

        /// <summary>⭐ <c>CE-13068</c> (UG-4) — a ground robot's battery (<see cref="BatteryDto"/>): powered, it drains on TIME (its drive, its gun and its radio run
        /// whether it moves or not); a destroyed one is left as it is. ⚠ The type's endurance is read per step (a TKB lookup — a few robots).</summary>
        private static void GroundDrain(EntityRepository repo, Entity e, float dt)
        {
            float left = repo.GetComponentRO<DroneBattery>(e).Remaining01;
            if (left <= 0f || !Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, e, out var t) || t.GetDescriptor<BatteryDto>() is not { EnduranceSeconds: > 0f } b) return;
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(e)
                && repo.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(e).Current <= 0f) return;
            float endurance = b.EnduranceSeconds * Fdp.Toolkit.Combat.LethalityScales.Endurance(repo);
            repo.SetComponent(e, new DroneBattery { Remaining01 = MathF.Max(0f, left - dt / endurance) });
        }
    }
}
