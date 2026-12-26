using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>What a submarine is told about its depth (<see cref="DiveOrder.Standing"/>).</summary>
    public enum DiveStanding : byte
    {
        /// <summary>Its crew decides: dives when it sees an enemy, looks round from periscope depth when it has been quiet, surfaces when nobody is there.</summary>
        Auto = 0,
        Surface = 1,
        Periscope = 2,
        Deep = 3,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-19010</c> (📄 docs/designs/undersea/DESIGN_Undersea_Warfare.md US-2, §10 F-2) — a submarine's ordered DEPTH, written by its brain alone (<c>SubmarineCrewNodes.DepthByThreat</c>; the
    /// <c>SetDepth</c> order sets <see cref="Standing"/>), read by the node that moves it (<see cref="NavalMotionModel"/>). The Brain group, replicated (<c>dtDiveOrder</c>). ⛔ Not a field of
    /// <c>NavigationIntent</c>: a new move would reset the depth.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [DataPolicy(DataPolicy.Default)]   // world state: recorded and saved — a standing order kept apart from NavigationIntent so a move does not reset it (its design, CE-19010) — K-11
    [ComponentId(GlobalComponentIds.DiveOrder)]
    public struct DiveOrder
    {
        /// <summary>The ordered depth (m): the hull's axis below where it lies surfaced; 0 = on the surface.</summary>
        public float DepthM;
        public DiveStanding Standing;
        /// <summary>1 = a quick dive (the steep angle).</summary>
        public byte Quick;
    }

    /// <summary>⭐ <c>CE-19010</c> — the depth rules every node shares. Pure reads, allocation-free.</summary>
    public static class Dives
    {
        /// <summary>The type's <c>Gen.Dive</c>, or null: not a submarine.</summary>
        public static DiveParamsDto? ParamsOf(ISimulationView view, Entity e)
            => view is EntityRepository repo && Locomotions.Of(repo, e) == LocomotionClass.Subsurface && Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, e, out var t)
                ? t.GetDescriptor<DiveParamsDto>() : null;

        /// <summary>How deep <paramref name="e"/> is now (m; 0 = surfaced), as the node that MOVES it measured and reported it (<see cref="HullFlooding.DepthM"/>, replicated). ⛔ Never worked out from the water level
        /// here: the brain asks too, and it reads no world geometry (R-2037).</summary>
        public static float DepthOf(EntityRepository repo, Entity e)
            => repo.IsComponentTypeRegistered<HullFlooding>() && repo.HasComponent<HullFlooding>(e) ? repo.GetComponentRO<HullFlooding>(e).DepthM : 0f;
    }
}
