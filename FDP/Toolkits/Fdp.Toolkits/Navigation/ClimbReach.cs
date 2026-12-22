using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐ <c>CE-13063</c> (ui; 📄 docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md §9 VT-12 / VT-15, R-4417) — THE rule of "a climb OUT is in reach": the man's feet are within <see cref="ReachM"/> of the START of an upward climb link
    /// (<see cref="ClimbLinks"/>, from the trench's boards to the ground beside it), the link's ground end is higher, and it lies about AHEAD of him (± <see cref="HalfAngleDeg"/> of his facing). The station's HUD asks it to say
    /// <i>Space: climb out</i>; ⭐ backend's walker (CE-13062, VT-12) asks the SAME function when Space arrives — never a second rule. The links are cached per world (a world is immutable): 0 B steady.
    /// </summary>
    public static class ClimbReach
    {
        /// <summary>How near (m) the link's start must be, how much higher (m) its ground end, how far from his feet (m, vertically) he may be, and how far off his facing (°).</summary>
        public const float ReachM = 1f, MinRiseM = 0.5f, FeetBandM = 1.2f, HalfAngleDeg = 60f;

        private static readonly ConditionalWeakTable<TerrainWorld, List<JumpLinks.Link>> s_links = new();

        /// <summary>The climb links of <paramref name="world"/>, built once.</summary>
        public static List<JumpLinks.Link> LinksOf(TerrainWorld world) => s_links.GetValue(world, static w => ClimbLinks.For(w));

        /// <summary>
        /// The upward climb link in reach of a man at <paramref name="at"/> (Hrot space: x east, y north, z up) facing <paramref name="facing"/> (a horizontal direction); the nearest when several.
        /// </summary>
        public static bool TryFindUp(TerrainWorld world, Vector3 at, Vector2 facing, out JumpLinks.Link link)
        {
            link = default;
            var links = LinksOf(world);
            float best = ReachM * ReachM, cosMin = MathF.Cos(HalfAngleDeg * MathF.PI / 180f);
            float fl = facing.Length();
            if (fl < 1e-4f) return false;
            facing /= fl;
            bool found = false;
            for (int i = 0; i < links.Count; i++)   // index loop: the HUD asks every frame
            {
                var l = links[i];
                if (l.Y1 < l.Y0 + MinRiseM || MathF.Abs(at.Z - l.Y0) > FeetBandM) continue;   // an upward link only (Recast: Y is up), and he stands at its foot
                float dx = l.X0 - at.X, dy = l.Z0 - at.Y, d2 = dx * dx + dy * dy;
                if (d2 > best) continue;
                var toEnd = new Vector2(l.X1 - at.X, l.Z1 - at.Y);
                float el = toEnd.Length();
                if (el > 1e-4f && Vector2.Dot(toEnd / el, facing) < cosMin) continue;   // about ahead of him
                best = d2; link = l; found = true;
            }
            return found;
        }

        /// <summary>
        /// ⭐ <c>CE-13062</c> (backend; V-trench VT-13 — 🔒 user: <i>"going down is something automatic … So I would allow it"</i>) — the DOWNWARD climb link a man at <paramref name="at"/> walking
        /// <paramref name="heading"/> (a horizontal direction) is stepping onto: its foot (on the ground at the lip) within <see cref="ReachM"/>, its far end lower, and it lies about AHEAD of
        /// his step (± <see cref="HalfAngleDeg"/>) — the mirror of <see cref="TryFindUp"/>, the same constants and the same links (one rule). The nearest when several.
        /// </summary>
        public static bool TryFindDown(TerrainWorld world, Vector3 at, Vector2 heading, out JumpLinks.Link link)
        {
            link = default;
            var links = LinksOf(world);
            float best = ReachM * ReachM, cosMin = MathF.Cos(HalfAngleDeg * MathF.PI / 180f);
            float hl = heading.Length();
            if (hl < 1e-4f) return false;
            heading /= hl;
            bool found = false;
            for (int i = 0; i < links.Count; i++)
            {
                var l = links[i];
                if (l.Y1 > l.Y0 - MinRiseM || MathF.Abs(at.Z - l.Y0) > FeetBandM) continue;   // a downward link only, and he stands at its foot (on the ground)
                float dx = l.X0 - at.X, dy = l.Z0 - at.Y, d2 = dx * dx + dy * dy;
                if (d2 > best) continue;
                var toEnd = new Vector2(l.X1 - at.X, l.Z1 - at.Y);
                float el = toEnd.Length();
                if (el > 1e-4f && Vector2.Dot(toEnd / el, heading) < cosMin) continue;   // his step goes toward it
                best = d2; link = l; found = true;
            }
            return found;
        }
    }
}
