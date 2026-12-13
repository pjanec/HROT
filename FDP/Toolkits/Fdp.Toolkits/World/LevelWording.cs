using System.Collections.Generic;
using System.Globalization;

namespace Fdp.Toolkit.World
{
    /// <summary>
    /// ⭐ CE-4961 (LC-34, docs/UX/DESIGN_Map_Interaction.md "D16 in 3-D") — the ONE wording of a level, for people: <i>Ground · 1st / 2nd … floor above ground · Roof · Basement</i>,
    /// used by the placement hint (2-D and 3-D), the "moved to …" line at a man's marker and the Details <i>Level</i> row. ⛔ A second wording would drift.
    /// </summary>
    public static class LevelWording
    {
        /// <summary>The level's name: 0 = <c>Ground</c>; the top level above it = <c>Roof</c>; the others <c>1st floor above ground</c>; below the ground <c>Basement</c> / <c>2nd basement</c>.</summary>
        /// <param name="level">0 = the ground, +n above, −n below.</param>
        /// <param name="above">how many levels are stacked ABOVE the ground here (the top one is the roof).</param>
        public static string Name(int level, int above)
        {
            if (level == 0) return "Ground";
            if (level < 0) return level == -1 ? "Basement" : Ordinal(-level) + " basement";
            return level >= above ? "Roof" : Ordinal(level) + " floor above ground";
        }

        /// <summary>The hint's form: the name and, for a level above the ground, <c>(n of m)</c> — the n-th of the m levels above it ("1st floor above ground (1 of 3)").</summary>
        public static string Hint(int level, int above)
            => level > 0 && above > 0 ? Name(level, above) + " (" + level.ToString(CultureInfo.InvariantCulture) + " of " + above.ToString(CultureInfo.InvariantCulture) + ")" : Name(level, above);

        /// <summary>1st, 2nd, 3rd, 4th … 11th, 12th, 13th, 21st.</summary>
        public static string Ordinal(int n)
        {
            int last2 = n % 100, last = n % 10;
            string suffix = last2 is >= 11 and <= 13 ? "th" : last == 1 ? "st" : last == 2 ? "nd" : last == 3 ? "rd" : "th";
            return n.ToString(CultureInfo.InvariantCulture) + suffix;
        }

        /// <summary>One row of the Details <i>Level</i> list: a level and its height over the ground, top floor first (<see cref="Rows"/>).</summary>
        public readonly record struct Row(int Level, string Name, float HeightM);

        /// <summary>Every level stacked at (<paramref name="x"/>, <paramref name="y"/>), TOP FIRST, each with its name and its height over the ground surface; fewer than two levels ⇒ empty (no choice, no row).</summary>
        public static List<Row> Rows(IWorldQuery? world, float x, float y)
        {
            var rows = new List<Row>();
            if (world is null) return rows;
            var surfaces = world.SurfacesAt(x, y, out int ground);
            if (surfaces.Count < 2) return rows;
            int above = surfaces.Count - 1 - ground;
            for (int i = surfaces.Count - 1; i >= 0; i--)
            {
                int level = i - ground;
                rows.Add(new Row(level, Name(level, above), surfaces[i] - surfaces[ground]));
            }
            return rows;
        }
    }
}
