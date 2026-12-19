using System;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3593</c> (underground stage A; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §3, §4) — ONE storey's space where it reaches under the ground: its footprint between the floor and the ceiling.
    /// ⭐ INSIDE it the earth does not count (<see cref="TerrainWorld.InEarth"/>): sight, fire, a drone, a man and the navmesh see AIR there, though the ground lies above. Everywhere else under the ground is solid.
    /// ⛔ The height grid is never dug (R-3131): the ground over a buried room is untouched.
    /// </summary>
    public sealed class BuriedVolume
    {
        /// <summary>The storey's footprint in world coordinates.</summary>
        public Vector2[] Footprint { get; init; } = Array.Empty<Vector2>();
        /// <summary>The footprint's bounding box (set by <see cref="Make"/>).</summary>
        public Vector2 Min { get; init; }
        public Vector2 Max { get; init; }
        /// <summary>The storey's floor and its ceiling (the next floor, or the roof).</summary>
        public float FloorZ { get; init; }
        public float CeilingZ { get; init; }
        /// <summary>The index into <see cref="TerrainWorld.Buildings"/> of the building it belongs to.</summary>
        public int Building { get; init; }
        /// <summary>The building's label (a stable key across a merge).</summary>
        public string Label { get; init; } = "";
        /// <summary>The storey index (0 = the lowest).</summary>
        public int Storey { get; init; }

        public static BuriedVolume Make(Vector2[] footprint, float floorZ, float ceilingZ, int building, string label, int storey)
        {
            var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
            foreach (var p in footprint) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            return new BuriedVolume { Footprint = footprint, Min = min, Max = max, FloorZ = floorZ, CeilingZ = ceilingZ, Building = building, Label = label, Storey = storey };
        }

        /// <summary>Is <paramref name="p"/> inside the volume (its box, then its footprint)? No allocation.</summary>
        public bool Contains(Vector3 p)
        {
            if (p.Z < FloorZ || p.Z > CeilingZ || p.X < Min.X || p.X > Max.X || p.Y < Min.Y || p.Y > Max.Y) return false;
            return Inside2D(new Vector2(p.X, p.Y));
        }

        /// <summary>Even-odd test of <paramref name="q"/> against the footprint — allocation-free (an array, no enumerator).</summary>
        public bool Inside2D(Vector2 q)
        {
            var f = Footprint; bool inside = false;
            for (int i = 0, j = f.Length - 1; i < f.Length; j = i++)
                if ((f[i].Y > q.Y) != (f[j].Y > q.Y) && q.X < (f[j].X - f[i].X) * (q.Y - f[i].Y) / (f[j].Y - f[i].Y) + f[i].X) inside = !inside;
            return inside;
        }

        /// <summary>
        /// Appends to <paramref name="iv"/> (pairs start, end; <paramref name="n"/> floats used) the parts t ∈ [0, 1] of <paramref name="a"/>→<paramref name="b"/> that lie INSIDE the volume's prism
        /// (footprint × [floor, ceiling]). Allocation-free; an overflowing list drops the later pairs. Not merged with other volumes' (see <see cref="TerrainWorld"/>).
        /// </summary>
        public void InsideIntervals(Vector3 a, Vector3 b, Span<float> iv, ref int n)
        {
            float t0 = 0f, t1 = 1f;
            float dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z;
            if (!ClipSlab(a.X, dx, Min.X, Max.X, ref t0, ref t1) || !ClipSlab(a.Y, dy, Min.Y, Max.Y, ref t0, ref t1) || !ClipSlab(a.Z, dz, FloorZ, CeilingZ, ref t0, ref t1)) return;
            Span<float> cuts = stackalloc float[34];   // t0, up to 32 footprint crossings, t1
            int c = 0; cuts[c++] = t0;
            var f = Footprint;
            for (int i = 0, j = f.Length - 1; i < f.Length; j = i++)
            {
                float ex = f[i].X - f[j].X, ey = f[i].Y - f[j].Y;
                float den = dx * ey - dy * ex;
                if (MathF.Abs(den) < 1e-9f) continue;
                float t = ((f[j].X - a.X) * ey - (f[j].Y - a.Y) * ex) / den;
                float u = ((f[j].X - a.X) * dy - (f[j].Y - a.Y) * dx) / den;
                if (t > t0 && t < t1 && u >= 0f && u < 1f && c < 33) cuts[c++] = t;
            }
            cuts[c++] = t1;
            for (int i = 1; i < c; i++) { float v = cuts[i]; int k = i - 1; while (k >= 0 && cuts[k] > v) { cuts[k + 1] = cuts[k]; k--; } cuts[k + 1] = v; }
            for (int k = 0; k + 1 < c; k++)
            {
                if (cuts[k + 1] - cuts[k] < 1e-6f) continue;
                float m = (cuts[k] + cuts[k + 1]) * 0.5f;
                if (!Inside2D(new Vector2(a.X + dx * m, a.Y + dy * m))) continue;
                if (n >= 2 && iv[n - 1] >= cuts[k] - 1e-6f) { iv[n - 1] = cuts[k + 1]; continue; }   // joins the previous (touching) interval
                if (n + 2 <= iv.Length) { iv[n++] = cuts[k]; iv[n++] = cuts[k + 1]; }
            }
        }

        private static bool ClipSlab(float o, float d, float lo, float hi, ref float t0, ref float t1)
        {
            if (MathF.Abs(d) < 1e-9f) return o >= lo && o <= hi;
            float ta = (lo - o) / d, tb = (hi - o) / d;
            if (ta > tb) (ta, tb) = (tb, ta);
            t0 = MathF.Max(t0, ta); t1 = MathF.Min(t1, tb);
            return t0 <= t1;
        }
    }
}
