namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3620</c> (E2; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.4b) — the navmesh of a MOVING building's template, in the
    /// template's own coordinates: baked once per template, on the first ask, synchronously inside the asking (background) solver — so the path is the same every run.
    /// <see cref="For"/> answers null for a template with no walkable floor (the solver then plans the straight traced walk). Implemented in the Recast assembly (<c>RecastFrameNavmeshes</c>) — the toolkit cannot see Recast, the same split as
    /// the world's <see cref="INavmeshProvider"/>.
    /// </summary>
    public interface IFrameNavmeshes
    {
        /// <summary>The template's navmesh (frame coordinates), or null while it is baking / when it has no walkable floor.</summary>
        INavmeshProvider? For(Fdp.Toolkit.Terrain.FramePieces pieces);
    }
}
