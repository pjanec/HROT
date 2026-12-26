using System.Numerics;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>⭐ <c>CE-5120</c> — the surface class grid fills a polygon by rows; the cells are those whose centre <see cref="PolygonMath.Contains"/> holds.</summary>
    public sealed class SurfaceClassGridTests
    {
        /// <summary>✅ Red-proof: every cell past the first crossing filled, parity ignored ⇒ the concave notch fills ⇒ red.</summary>
        [Fact]
        public void CE5120_TheRowFill_IsThePerCellContains_OnAConcavePolygon()
        {
            var poly = new Vector2[] { new(3, 2), new(402, 11), new(398, 300), new(250, 90), new(190, 310), new(150, 40), new(7, 287) };
            Vector2 min = new(float.MaxValue), max = new(float.MinValue);
            foreach (var p in poly) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            var world = new TerrainWorld { Surfaces = new[] { new TerrainSurface { Type = TerrainSurfaceType.Open, Polygon = poly, Min = min, Max = max } } };

            var grid = SurfaceClassGrid.Build(world, default)!;

            int inside = 0;
            for (int r = 0; r < grid.Rows; r++)
                for (int c = 0; c < grid.Columns; c++)
                {
                    // the grid's origin is min floored to the cell; min is (3, 2) ⇒ (0, 0)
                    var centre = new Vector2((c + 0.5f) * grid.CellSize, (r + 0.5f) * grid.CellSize);
                    bool expected = PolygonMath.Contains(poly, centre);
                    if (expected) inside++;
                    Assert.Equal(expected ? GroundClass.Field : GroundClass.Open, grid.ClassAt(centre.X, centre.Y));
                }
            Assert.True(inside > 500);
        }
    }
}
