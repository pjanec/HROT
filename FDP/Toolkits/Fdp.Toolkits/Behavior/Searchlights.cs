using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-13411</c> (📄 docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md VA-3) — a SEARCHLIGHT is its crew's: they switch it on by night over what they watch and keep it on that. Which group it is comes
    /// from the type (<see cref="LightKind.Searchlight"/>); a type with none does nothing here. ⭐ Written by the vehicle's own brain on its own <see cref="VehicleLights"/> (the same owner as <c>LightRuleSystem</c>, which keeps
    /// the crew's switch and decides every other group), and only when something changes: the light rule is what adds the component. Allocation-free.
    /// </summary>
    public static class Searchlights
    {
        /// <summary>The aim is written again once it is this far off (rad): 1°.</summary>
        public const float StepRad = MathF.PI / 180f;

        /// <summary>Keeps the beam on <paramref name="target"/>, lit while it is dark and the crew shows lights (<see cref="LightDiscipline.Normal"/>).</summary>
        public static void PointAt(EntityRepository world, Entity vehicle, Vector3 target)
        {
            if (!TryGroup(world, vehicle, out uint bit) || !world.HasComponent<SimTransform>(vehicle)) return;
            ref readonly var now = ref world.GetComponentRO<VehicleLights>(vehicle);
            bool lit = now.Discipline == LightDiscipline.Normal && LightRuleSystem.Dark(world, vehicle);
            if (!lit) { Off(world, vehicle); return; }
            ref readonly var at = ref world.GetComponentRO<SimTransform>(vehicle);
            var d = Vector3.Transform(target - (Vector3)at.Position, Quaternion.Conjugate(at.Rotation));
            float az = MathF.Atan2(d.Y, d.X), el = MathF.Atan2(d.Z, MathF.Sqrt(d.X * d.X + d.Y * d.Y));
            bool on = (now.OnMask & bit) != 0;
            if (on && Off(az, now.SearchAz) < StepRad && Off(el, now.SearchEl) < StepRad) return;
            ref var w = ref world.GetComponentRW<VehicleLights>(vehicle);
            w.SearchAz = az; w.SearchEl = el;
            if (!on) { w.OnMask |= bit; w.Since = world.SimulationTime; }
        }

        /// <summary>Switches it off.</summary>
        public static void Off(EntityRepository world, Entity vehicle)
        {
            if (!TryGroup(world, vehicle, out uint bit) || (world.GetComponentRO<VehicleLights>(vehicle).OnMask & bit) == 0) return;
            ref var w = ref world.GetComponentRW<VehicleLights>(vehicle);
            w.OnMask &= ~bit; w.Since = world.SimulationTime;
        }

        /// <summary>The searchlight bits of <paramref name="was"/> the light rule leaves on: none when the lights are ordered off or it is day.</summary>
        public static uint Kept(EntityRepository world, Entity vehicle, LightDto[] lights, LightDiscipline discipline, uint was)
        {
            uint bits = was & BitsOf(lights);
            return bits != 0 && discipline == LightDiscipline.Normal && LightRuleSystem.Dark(world, vehicle) ? bits : 0u;
        }

        /// <summary>The type's searchlight groups, as a mask.</summary>
        public static uint BitsOf(LightDto[] lights)
        {
            uint bits = 0;
            for (int i = 0; i < lights.Length && i < 32; i++) if (lights[i].Kind == LightKind.Searchlight) bits |= 1u << i;
            return bits;
        }

        private static float Off(float a, float b)
        {
            float d = MathF.Abs(a - b);
            return d > MathF.PI ? 2f * MathF.PI - d : d;
        }

        private static bool TryGroup(EntityRepository world, Entity vehicle, out uint bit)
        {
            bit = 0;
            if (!world.IsComponentTypeRegistered<VehicleLights>() || !world.HasComponent<VehicleLights>(vehicle) || !world.IsComponentTypeRegistered<TkbIdentity>() || !world.HasComponent<TkbIdentity>(vehicle)
                || !world.HasSingletonManaged<ITkbDatabase>() || !world.GetSingletonManaged<ITkbDatabase>()!.TryGetByType(world.GetComponentRO<TkbIdentity>(vehicle).TkbType, out var type)) return false;
            return (bit = BitsOf(VehicleLightsCatalog.Of(type))) != 0;
        }
    }
}
