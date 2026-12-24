using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3829</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R5) — ONE piece of a slow vessel's hull to cut from the infantry mesh: a CONVEX footprint
    /// (engine XY, counter-clockwise or clockwise), between <see cref="MinZ"/> and <see cref="MaxZ"/>. A framed vessel gives one per wall piece (its template's shell, the openings left out);
    /// an unframed one gives its body box. <see cref="Hull"/> names the vessel on THIS node (a query boarding it opens its pieces).
    /// </summary>
    public readonly record struct HullCut(int Hull, Vector2[] Footprint, float MinZ, float MaxZ);

    /// <summary>⭐ CE-3829 — one carve's measurements (diagnostics, the §4 ① rail).</summary>
    public readonly record struct CarveStats(int TilesRebaked, int TilesCopied, long BakeMs, long AssembleMs, long TotalMs)
    {
        /// <summary>⭐ CE-3830 — the untouched tiles far from every change, shared with the previous mesh (not copied).</summary>
        public int TilesShared { get; init; }
        /// <summary>⭐ CE-3830 — bytes allocated by the touched tiles' bake, the mesh's assembly (copies + <c>AddTile</c>) and the provider (its maps and filters); every thread, approximate.</summary>
        public long BakeBytes { get; init; }
        /// <inheritdoc cref="BakeBytes"/>
        public long AssembleBytes { get; init; }
        /// <inheritdoc cref="BakeBytes"/>
        public long ProviderBytes { get; init; }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3829</c> (R5, §4 ① — copy-on-write at the MESH level) — makes a provider whose infantry layer has the hull cuts <c>cuts</c> where <c>basis</c> had <c>previous</c>: the touched tiles
    /// (every piece's box, old and new) re-baked, every other tile COPIED from <c>basis</c>'s mesh, every other layer shared. <c>basis</c> is never changed (R-218). Implemented by
    /// <c>RecastNavmeshFactory</c> (the seam that keeps DotRecast out of <c>Hrot.Core</c>, as <see cref="INavmeshFactory"/>). Called OFF the frame thread; the result is published on it.
    /// </summary>
    public interface INavmeshCarver
    {
        /// <summary>The carved provider, or null when <paramref name="basis"/> is not one this carver can cut (another backend, no infantry layer). Pieces outside the shore band are dropped.</summary>
        INavmeshProvider? Carve(INavmeshProvider basis, TerrainWorld world, IReadOnlyList<HullCut> cuts, IReadOnlyList<HullCut> previous, out CarveStats stats);

        /// <summary>The frame-thread half of publishing a carved provider (its under-fire cost builder); a no-op for any other provider.</summary>
        void Published(INavmeshProvider carved);
    }
}
