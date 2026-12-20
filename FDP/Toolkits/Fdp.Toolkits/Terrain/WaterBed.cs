using System;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-13092</c> (NV-6, 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3a) — THE bed profile of a water body: how deep it is at a distance from
    /// its shore. ONE rule for the importer that carves it into the ground heights and for anything that has to predict it (a scenario's own water,
    /// the editor). <c>depth(d) = min(maxDepth, slope × d)</c> — a bank falls at its slope and the middle is flat at the deepest depth.
    /// 🔒 User, <c>2026-12-20</c>: <i>"the modeling the bed of the sea or the lake or the river would be the right step"</i>.
    /// </summary>
    public static class WaterBed
    {
        /// <summary>The kinds a water body is (<c>water</c> in the world file; the input set's <c>kind</c>).</summary>
        public const string River = "river", Lake = "lake", Pond = "pond", Sea = "sea";

        /// <summary>
        /// A kind's default deepest depth (m) and bank slope (depth per metre from the shore): a river 1 : 3 to 3 m, a lake 1 : 8 to 8 m, a pond 1 : 3 to
        /// 1.5 m, the sea 1 : 40 (a beach) to 30 m; an unknown kind is a river.
        /// </summary>
        public static (float MaxDepth, float Slope) Defaults(string? kind) => kind switch
        {
            Lake => (8f, 1f / 8f),
            Pond => (1.5f, 1f / 3f),
            Sea => (30f, 1f / 40f),
            _ => (3f, 1f / 3f),
        };

        /// <summary>The depth (m, ≥ 0) <paramref name="distanceToShore"/> metres in from the shore; an authored <paramref name="maxDepth"/> /
        /// <paramref name="slope"/> (NaN ⇒ the kind's default) wins.</summary>
        public static float DepthAt(string? kind, float maxDepth, float slope, float distanceToShore)
        {
            var (dMax, dSlope) = Defaults(kind);
            float max = float.IsFinite(maxDepth) && maxDepth >= 0f ? maxDepth : dMax;
            float k = float.IsFinite(slope) && slope > 0f ? slope : dSlope;
            return MathF.Min(max, k * MathF.Max(0f, distanceToShore));
        }

        /// <summary>A water body's kind: <paramref name="water"/> when it is one, else the first word of <paramref name="label"/> (<c>"river 3"</c>, the
        /// importer's older files), else null.</summary>
        public static string? KindOf(string? water, string? label)
        {
            if (Known(water)) return water;
            if (label == null) return null;
            int space = label.IndexOf(' ');
            string first = space < 0 ? label : label.Substring(0, space);
            return Known(first) ? first : null;
        }

        private static bool Known(string? k) => k is River or Lake or Pond or Sea;
    }
}
