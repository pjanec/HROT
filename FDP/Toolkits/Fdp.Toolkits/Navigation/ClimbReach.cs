using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐ <c>CE-13063</c> (ui; 📄 docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md §9 VT-12 / VT-15, R-4417) — THE rule of "a climb is in reach", read in the LINK's own frame: the man stands at the link's foot, no farther
    /// ALONG the trench than <see cref="AlongReachM"/> (half the link spacing + a margin, so every point of the boards has a link — ⛔ SUPERSEDES the 1 m circle, which left 0.5 m of every 2.5 m with none), no farther BACK from the
    /// foot than <see cref="ReachM"/>, and he faces / walks the way the link crosses (± <see cref="HalfAngleDeg"/>): toward the wall to climb out, toward the trench to go in — walking ALONG the lip never takes him down.
    /// The station's HUD asks it to say <i>Space: climb out</i>; ⭐ backend's walker (CE-13062) asks the SAME function — never a second rule. The links are cached per world (a world is immutable): 0 B steady.
    /// </summary>
    public static class ClimbReach
    {
        /// <summary>How far (m) BACK from the link's foot the man may be; how much higher / lower the far end must be; how far from his feet (m, vertically) he may be; how far off the crossing he may face (°).</summary>
        public const float ReachM = 1f, MinRiseM = 0.5f, FeetBandM = 1.2f, HalfAngleDeg = 60f;

        /// <summary>How far (m) along the trench from the link's foot he may be: half of <see cref="ClimbLinks.SpacingM"/> and a margin.</summary>
        public const float AlongReachM = ClimbLinks.SpacingM * 0.5f + 0.1f;

        /// <summary>How far (m) past the link's foot, toward its far end, he may already be (on the boards, against the wall; on the ground, on the lip).</summary>
        public const float PastReachM = 0.6f;

        private static readonly ConditionalWeakTable<TerrainWorld, List<JumpLinks.Link>> s_links = new();

        /// <summary>The climb links of <paramref name="world"/>, built once.</summary>
        public static List<JumpLinks.Link> LinksOf(TerrainWorld world) => s_links.GetValue(world, static w => ClimbLinks.For(w));

        /// <summary>
        /// The upward climb link in reach of a man at <paramref name="at"/> (Hrot space: x east, y north, z up) facing <paramref name="facing"/> (a horizontal direction); the nearest when several.
        /// </summary>
        public static bool TryFindUp(TerrainWorld world, Vector3 at, Vector2 facing, out JumpLinks.Link link) => TryFind(world, at, facing, up: true, out link);

        /// <summary>
        /// ⭐ <c>CE-13062</c> (backend; V-trench VT-13 — 🔒 user: <i>"going down is something automatic … So I would allow it"</i>) — the DOWNWARD climb link a man at <paramref name="at"/> walking
        /// <paramref name="heading"/> (a horizontal direction) is stepping onto — the mirror of <see cref="TryFindUp"/>, the same constants and the same links (one rule). The nearest when several.
        /// </summary>
        public static bool TryFindDown(TerrainWorld world, Vector3 at, Vector2 heading, out JumpLinks.Link link) => TryFind(world, at, heading, up: false, out link);

        private static bool TryFind(TerrainWorld world, Vector3 at, Vector2 facing, bool up, out JumpLinks.Link link)
        {
            link = default;
            float fl = facing.Length();
            if (fl < 1e-4f) return false;
            facing /= fl;
            var links = LinksOf(world);
            float best = float.MaxValue, cosMin = MathF.Cos(HalfAngleDeg * MathF.PI / 180f);
            bool found = false;
            for (int i = 0; i < links.Count; i++)   // index loop: the HUD asks every frame
            {
                var l = links[i];
                if (up ? l.Y1 < l.Y0 + MinRiseM : l.Y1 > l.Y0 - MinRiseM) continue;        // Recast: Y is up
                if (MathF.Abs(at.Z - l.Y0) > FeetBandM) continue;                          // he stands at its foot
                var across = new Vector2(l.X1 - l.X0, l.Z1 - l.Z0);                        // the way the link crosses: square to the trench
                float len = across.Length();
                if (len < 1e-4f) continue;
                across /= len;
                if (Vector2.Dot(across, facing) < cosMin) continue;                        // he faces it
                var rel = new Vector2(at.X - l.X0, at.Y - l.Z0);
                float past = Vector2.Dot(rel, across), along = MathF.Abs(rel.X * across.Y - rel.Y * across.X);
                if (past < -ReachM || past > PastReachM || along > AlongReachM) continue;
                float d2 = rel.LengthSquared();
                if (d2 >= best) continue;
                best = d2; link = l; found = true;
            }
            return found;
        }
    }
}
