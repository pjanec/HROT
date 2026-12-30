using Fdp.Core;

namespace Hrot.Traffic;

/// <summary>
/// ⭐ <c>CE-13298</c> (📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md §10) — one kind of road closure (a cordon, a scene, a scripted closure). ⛔ A source never
/// calls <see cref="TrafficRuntime.SetClosedEdges"/> (it REPLACES the set): the ONE writer, <see cref="BridgeClosureSystem"/>, asks every source and pushes the union
/// with the fallen bridges, the blockers and the walls.
/// </summary>
public interface IRoadClosureSource
{
    /// <summary>Changes whenever the source's answer changes; the writer compares it each frame (allocation-free) and recomputes when it moved.</summary>
    int Version { get; }

    /// <summary>Adds the SUMO edge ids this source closes now into <paramref name="into"/> (never removes; duplicates are dropped by the writer).
    /// <paramref name="net"/> is the node's parsed net and placement, null while it has none.</summary>
    void AddClosedEdges(EntityRepository repo, TrafficNetCache? net, List<string> into);
}
