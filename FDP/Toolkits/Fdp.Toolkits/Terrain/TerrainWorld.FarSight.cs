using System;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    public sealed partial class TerrainWorld
    {
        // ── ⭐⭐ CE-5100 (sparse terrain B9, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §15.2) — FAR SIGHT: the earth bulges under a long line, and the sea is its horizon ──

        /// <summary>The effective earth radius (m) sight and fire bend round — the radio / optical "4/3 earth".</summary>
        public const float EarthRadiusEffectiveM = 8_500_000f;

        /// <summary>From this ground length on, a line is traced over the curved earth: the bulge at its middle, L² / 8R, reaches 1 cm. A shorter line runs
        /// the flat trace, bit for bit.</summary>
        public const float FarSightM = 825f;

        /// <summary>A far line is traced as straight chords of at most this length: each lies within chord² / 8R = 4 mm of the curve.</summary>
        private const float ChordM = 500f;

        /// <summary>The step (m) the sea's surface and the untraced plane are asked at along a chord.</summary>
        private const float PlaneStepM = 25f;

        private static bool IsFar(Vector3 a, Vector3 b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            return dx * dx + dy * dy >= FarSightM * FarSightM;
        }

        /// <summary>
        /// The ground trace of a line at least <see cref="FarSightM"/> long. The earth's surface rises K·T(1−T) toward the middle of the line (K = L² / 2R,
        /// T along it), which is the same as the LINE sagging by that much: the line is cut into chords of the sagged curve and each chord runs the ONE flat
        /// trace (insets, seam, outer, craters, buried volumes — whatever the terrain holds). Two surfaces that trace does not hold are asked beside it:
        /// the SEA's surface (the ground there is the seabed, which never rises to a horizon) and, where no ground is traced (a flat terrain, off the grid,
        /// past the outer), a plane at the edge's height — the sea's level past an outer with a sea. An end under the ground stays the malformed query it
        /// was. No allocation.
        /// </summary>
        private bool GroundCrossesFar(Vector3 from, Vector3 to, DoorStates? doors, bool wholeCrest, out float tHit, out float crest)
        {
            tHit = 1f; crest = float.NegativeInfinity;
            if (InEarth(from, doors) || InEarth(to, doors)) return false;   // ⭐ CE-3593 — inside a buried volume is not under the ground
            float dx = to.X - from.X, dy = to.Y - from.Y;
            float length = MathF.Sqrt(dx * dx + dy * dy);
            float k = length * length / (2f * EarthRadiusEffectiveM);
            int chords = Math.Max(1, (int)MathF.Ceiling(length / ChordM));
            var water = TerrainWater.Of(this);
            float seaLevel = _outer?.SeaLevel ?? float.NaN;
            // nothing the two extra surfaces hold stands higher than this: a chord wholly above it is not walked for them
            float ceiling = MathF.Max(GroundZ, GroundZRange().Max);
            if (_outer is { } o) ceiling = MathF.Max(ceiling, o.Grid.MaxZ);
            if (float.IsFinite(seaLevel)) ceiling = MathF.Max(ceiling, seaLevel);   // past the outer the plane is the sea's level
            bool oneTracedRect = _outer != null || Insets.Count == 1;   // the traced ground is one rectangle: a chord with both ends in it never leaves it

            var pa = from; float ta = 0f;
            for (int i = 1; i <= chords; i++)
            {
                float tb = i == chords ? 1f : i / (float)chords;
                var pb = Vector3.Lerp(from, to, tb);
                pb.Z -= k * tb * (1f - tb);
                float at = float.PositiveInfinity, top = float.NegativeInfinity;   // the first crossing along this chord (0..1) and the surface's height there
                // the joint: a chord END under the traced ground is a crossing (the flat trace would call it a malformed query)
                if (i < chords && Traced(pb.X, pb.Y) && InEarth(pb, doors))
                {
                    float lo = 0f, hi = 1f;
                    for (int n = 0; n < 20; n++) { float mid = 0.5f * (lo + hi); if (InEarth(Vector3.Lerp(pa, pb, mid), doors)) hi = mid; else lo = mid; }
                    at = hi; var q = Vector3.Lerp(pa, pb, hi); top = GroundHeightAt(q.X, q.Y, doors);
                }
                else if (!wholeCrest)
                {
                    if (NearCrosses(pa, pb, doors)) return true;
                }
                else if (NearCrosses(pa, pb, doors, out float tp, out float cp)) { at = tp; top = cp; }

                // ⭐ the extra surfaces are walked only where they can matter (📐 gb-duel on coast: stepping every chord under the HILLS' height cost 7× the whole
                //   sight trace): the sea only when the chord dips below the highest sea level, the plane only when the chord can leave the traced ground
                float low = MathF.Min(pa.Z, pb.Z);
                bool sea = water.Any && low < water.SeaCeiling;
                bool plane = low <= ceiling && !(oneTracedRect && Traced(pa.X, pa.Y) && Traced(pb.X, pb.Y));
                if ((sea || plane) && PlaneCrosses(water, sea, seaLevel, from.Z, to.Z, pa, pb, out float sp, out float floor) && sp < at) { at = sp; top = floor; }
                if (at <= 1f)
                {
                    float t = ta + (tb - ta) * at;
                    tHit = t; crest = top + k * t * (1f - t);   // in the unsagged line's frame: the surface raised by the bulge there
                    return true;
                }
                pa = pb; ta = tb;
            }
            return false;
        }

        private bool NearCrosses(Vector3 a, Vector3 b, DoorStates? doors)
            => Buried.Count == 0 ? GroundCrossesCore(a, b, doors) : GroundCrossesBuried(a, b, doors, out _, out _, wholeCrest: false);

        private bool NearCrosses(Vector3 a, Vector3 b, DoorStates? doors, out float t, out float crest)
            => Buried.Count == 0 ? GroundCrossesCore(a, b, doors, out t, out crest) : GroundCrossesBuried(a, b, doors, out t, out crest, wholeCrest: true);

        /// <summary>Does the flat trace walk ground at (x, y)? — a grid, an inset, the seam or the outer (⛔ not past them: that is scenery).</summary>
        private bool Traced(float x, float y)
        {
            if (_outer is { } outer) return outer.Covers(x, y);
            var ins = Insets;
            for (int i = 0; i < ins.Count; i++)
            {
                var s = ins[i];
                if (s.Whole) { var g = s.Height; return x >= g.Origin.X && y >= g.Origin.Y && x <= g.Max.X && y <= g.Max.Y; }
                if (s.InRect(x, y)) return true;
            }
            return false;
        }

        /// <summary>The first point of the chord under the sea's surface, or under the edge plane where no ground is traced.</summary>
        private bool PlaneCrosses(TerrainWater water, bool seaPossible, float seaLevel, float fromZ, float toZ, Vector3 a, Vector3 b, out float at, out float floor)
        {
            at = 0f; floor = 0f;
            float dx = b.X - a.X, dy = b.Y - a.Y;
            int steps = Math.Max(1, (int)MathF.Ceiling(MathF.Sqrt(dx * dx + dy * dy) / PlaneStepM));
            for (int i = 1; i <= steps; i++)
            {
                float u = i / (float)steps;
                var p = Vector3.Lerp(a, b, u);
                bool traced = Traced(p.X, p.Y);
                if (seaPossible && p.Z < water.SeaCeiling && water.At(new Vector2(p.X, p.Y)) is { WaterKind: WaterBed.Sea } sea)
                {
                    float level = TerrainWater.LevelOf(this, sea);
                    // an end under the sea's surface (a diver, a submarine's point) is not looking across it: the sea hides nothing from that line
                    if (p.Z < level - TerrainHeightGrid.EndTolerance && fromZ >= level - TerrainHeightGrid.EndTolerance && toZ >= level - TerrainHeightGrid.EndTolerance)
                    { at = u; floor = level; return true; }
                }
                else if (!traced)
                {
                    float plane = PlaneAt(p.X, p.Y, seaLevel);
                    if (p.Z < plane - TerrainHeightGrid.EndTolerance) { at = u; floor = plane; return true; }
                }
            }
            return false;
        }

        private float PlaneAt(float x, float y, float seaLevel)
        {
            if (_outer is { } outer) return float.IsFinite(seaLevel) ? seaLevel : outer.Grid.Sample(x, y);   // Sample holds the edge's height outside
            var ins = Insets;
            if (ins.Count == 0) return GroundZ;
            TerrainInset near = ins[0]; float nd = float.MaxValue;
            for (int i = 0; i < ins.Count; i++) { float d = ins[i].DistanceTo(x, y); if (d < nd) { nd = d; near = ins[i]; } }
            return near.Height.Sample(x, y);
        }
    }
}
