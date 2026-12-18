using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-11111</c> (docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4c-1 G-39; gateway DD-036 P-9; user <c>2026-12-13</c>: "for trenches the ground stays green but it should become soil-colored
    /// (brown or something) where dug") — how BARE the ground is at a point, 0 (untouched) … 255 (dug soil), from ONE rule that HROT's 3-D map colours by and the gateway sends beside its height patches:
    /// <list type="bullet">
    ///   <item>a <b>ditch</b> / foxhole (<see cref="GroundShapeMode.Ditch"/>) and a <b>lowered</b> ground area (<see cref="GroundShapeMode.Lower"/>): 255 inside the shape, and over its skirt (the banks and the spoil blended
    ///   back to the ground) the SAME smooth weight the height uses (<see cref="GroundShapes.Weight"/>) — so the soil is exactly as far as the ground was dug;</item>
    ///   <item>a <b>crater</b> (<see cref="Crater"/>): 255 in the bowl (inside its radius), fading linearly to 0 across its rim (to <see cref="Crater.OuterRadius"/>);</item>
    ///   <item>everything else (a level or raised area, a berm, untouched ground): 0.</item>
    /// </list>
    /// Overlapping diggings take the largest. Built once per world; a world with no digging has no mask and every answer is 0 at no cost.
    /// </summary>
    public sealed class GroundSoil
    {
        private readonly (GroundShape Shape, Vector2 Min, Vector2 Max, float Skirt)[] _shapes;
        private readonly CraterTable? _craters;
        private readonly Vector2 _lo = new(float.MaxValue), _hi = new(float.MinValue);

        private static readonly ConditionalWeakTable<TerrainWorld, GroundSoil?> Memo = new();

        private GroundSoil((GroundShape, Vector2, Vector2, float)[] shapes, CraterTable? craters)
        {
            _shapes = shapes; _craters = craters;
            foreach (var s in shapes) { _lo = Vector2.Min(_lo, s.Item2 - new Vector2(s.Item4)); _hi = Vector2.Max(_hi, s.Item3 + new Vector2(s.Item4)); }
        }

        /// <summary>The soil mask of <paramref name="world"/> (its ground shapes and its craters), or null when nothing is dug. Memoised per world.</summary>
        public static GroundSoil? Of(TerrainWorld world) => Memo.GetValue(world, w => Build(w.GroundShapes, w.HeightCraters));

        /// <summary>The mask of a set of shapes and craters (a rule rail builds it without a world); null when none digs.</summary>
        public static GroundSoil? Build(IReadOnlyList<GroundShape> shapes, CraterTable? craters)
        {
            var list = new List<(GroundShape, Vector2, Vector2, float)>();
            foreach (var s in shapes)
            {
                if (s.Mode != GroundShapeMode.Ditch && s.Mode != GroundShapeMode.Lower && s.Mode != GroundShapeMode.V) continue;
                var (min, max) = GroundShapes.Box(s.Polygon);
                float skirt = GroundShapes.SkirtOf(s);   // the height's own skirt rule
                list.Add((s, min, max, skirt));
            }
            if (list.Count == 0 && (craters == null || craters.Count == 0)) return null;
            return new GroundSoil(list.ToArray(), craters);
        }

        /// <summary>The soil at (<paramref name="x"/>, <paramref name="y"/>): 0 … 255.</summary>
        public byte At(float x, float y)
        {
            float best = 0f;
            if (x >= _lo.X && x <= _hi.X && y >= _lo.Y && y <= _hi.Y)
            {
                var p = new Vector2(x, y);
                foreach (var s in _shapes)
                {
                    if (x < s.Min.X - s.Skirt || x > s.Max.X + s.Skirt || y < s.Min.Y - s.Skirt || y > s.Max.Y + s.Skirt) continue;
                    best = MathF.Max(best, GroundShapes.WeightOf(in s.Shape, p, s.Skirt));
                    if (best >= 1f) return 255;
                }
            }
            if (_craters != null)
                for (int i = 0; i < _craters.Count; i++)
                {
                    var c = _craters[i];
                    float dx = x - c.Centre.X, dy = y - c.Centre.Y, o = c.OuterRadius;
                    if (dx * dx + dy * dy >= o * o) continue;
                    float r = MathF.Sqrt(dx * dx + dy * dy);
                    best = MathF.Max(best, r <= c.Radius ? 1f : 1f - (r - c.Radius) / (o - c.Radius));
                }
            return (byte)Math.Clamp((int)MathF.Round(best * 255f), 0, 255);
        }
    }
}
