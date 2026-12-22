using System;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-5070</c> (📄 docs/DESIGN_Terrain_OSM_Bridges.md §9 P-4) — the SHARED fallback for a bridge whose data names no piers (user <c>2026-12-22</c>: <i>"as a
    /// fallback some default should be assumed using a shared function (number of piers depending of the bridge length)"</i>), and a pier's default shape.
    /// The figures are the IG's look-only piers the user had already seen (DRAFT_Unreal_Image_Generator §U piers): spans of at most 40 m, a blade 60 % of the deck's
    /// width across and 1.4 m along, none within 10 m of an end, only where the underside clears the ground by 2.5 m.
    /// </summary>
    public static class PierDefaults
    {
        /// <summary>The longest span between two supports (m).</summary>
        public const float MaxSpanM = 40f;
        /// <summary>No default pier stands nearer an end than this (m) — the abutment carries the deck there.</summary>
        public const float EndClearM = 10f;
        /// <summary>A default pier only where the deck's underside clears the ground by this much (m).</summary>
        public const float MinClearanceM = 2.5f;
        /// <summary>The blade's size across the deck, as a fraction of the deck's width, and along it (m).</summary>
        public const float AcrossFraction = 0.6f, AlongM = 1.4f;
        /// <summary>The deck's underside below its top (m) — a pier's top.</summary>
        public const float UnderDeckM = 0.6f;
        /// <summary>A pier's foot sunk under the lowest ground of its footprint (m) — never a gap on a slope.</summary>
        public const float SinkM = 1f;

        /// <summary>The piers a span of <paramref name="lengthM"/> metres gets: as few as keep every span within <see cref="MaxSpanM"/> (0 up to 40 m, 1 up to 80 m …).</summary>
        public static int Count(float lengthM) => lengthM <= MaxSpanM ? 0 : (int)MathF.Ceiling(lengthM / MaxSpanM) - 1;
    }
}
