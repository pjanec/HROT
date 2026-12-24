
namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-5094</c> (sparse terrain B3 ①) — the rails' view of a ONE-grid terrain's ground: <see cref="Grid"/> its grid (null = flat; ⛔ a terrain with insets THROWS
    /// — a rail on insets reads <see cref="TerrainWorld.Insets"/>), <see cref="Bare"/> its bare grid (the bake's cache excluded).
    /// </summary>
    internal static class TerrainTestGrid
    {
        public static TerrainHeightGrid? Grid(this TerrainWorld w) => w.OneGridOrFlat("a rail's one-grid read");
        public static TerrainHeightGrid? Bare(this TerrainWorld w) => w.OneGridOrFlat("a rail's one-grid read") is null ? null : w.Insets[0].SimHeight;
    }
}
