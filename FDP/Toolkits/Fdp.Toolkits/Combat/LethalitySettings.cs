using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ <c>CE-6016</c> (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13h LS-1…LS-7; City Battle §4b) — the scenario's LETHALITY SCALES, on the World Environment: authored in the scenario file
    /// (<c>header.world.LethalitySettings</c>), a scenario names no TKB (R-4018) so these are SCALES of what the TKB says. <b>A field ≤ 0 (or no component) means 1.0 — the TKB unchanged</b> (the
    /// <c>ResolutionPolicy</c> convention: a file holding one field is complete, a default-initialised struct changes nothing; "no armour" is a tiny positive scale).
    /// Unmanaged, recorded, saved; Brain group, replicated (<c>dtLethalitySettings</c>) so the muscle that resolves damage reads the same value as the brain that drains the battery. Read through
    /// <see cref="LethalityScales"/>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.LethalitySettings)]
    [DataPolicy(DataPolicy.Default)]
    public struct LethalitySettings
    {
        /// <summary>× every drone's <c>FlightParams.EnduranceSeconds</c> (0.03 ⇒ a 1200 s battery lasts 36 s of flight); ≤ 0 = 1.</summary>
        public float DroneEnduranceScale;
        /// <summary>× every armour thickness the hit model reads (mm); ≤ 0 = 1.</summary>
        public float ArmourScale;
    }

    /// <summary>⭐ CE-6016 — how the sites ask for the scales: the first <see cref="LethalitySettings"/> in the world (the World Environment's), a field ≤ 0 or none = 1. A cached query per world ⇒ 0 B.</summary>
    public static class LethalityScales
    {
        private sealed class Holder { public EntityQuery? Query; }

        [Fdp.Core.WorldDerived("a per-world query cache; no effect on outcome")]
        private static readonly ConditionalWeakTable<EntityRepository, Holder> s_cache = new();

        /// <summary>The factor the drone battery's endurance is multiplied by (1 = the TKB's).</summary>
        public static float Endurance(EntityRepository world) => Positive(Of(world).DroneEnduranceScale);

        /// <summary>The factor every armour thickness is multiplied by (1 = the TKB's).</summary>
        public static float Armour(EntityRepository world) => Positive(Of(world).ArmourScale);

        /// <summary>A scale: its value when above 0, else 1.</summary>
        public static float Positive(float scale) => scale > 0f ? scale : 1f;

        private static LethalitySettings Of(EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<LethalitySettings>()) return default;
            var holder = s_cache.GetValue(world, static _ => new Holder());
            holder.Query ??= world.Query().With<LethalitySettings>().Build();
            foreach (var e in holder.Query) return world.GetComponentRO<LethalitySettings>(e);
            return default;
        }
    }
}
