using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-6568</c> step 1 (NOTE_Backend_To_Ui_Underground_Details_And_Buried_Pick; design §5) — will the expander REFUSE these feature parts for too little earth over a buried storey?
    /// The rule is the parser's own (<see cref="TerrainBuildingExpander"/>'s buried volumes, asked over the base's relief): the parts are parsed ALONE into a scratch world, never a second
    /// copy of the rule. Null = they place. ⚠ A user action only (the Details view on a change, the live bake per changed feature) — it allocates.
    /// </summary>
    public static class BuriedRefusal
    {
        private const string Marker = ": refused — ";

        /// <summary>The refusal for <paramref name="parts"/> (one feature's expansion) on <paramref name="baseWorld"/>, or null when none of them is a buried building or all have their earth.</summary>
        public static string? Of(IReadOnlyList<JsonObject> parts, TerrainWorld baseWorld, TerrainAssets assets)
        {
            bool buried = false;
            foreach (var part in parts)
                if (part["properties"] is JsonObject p && p["buried"]?.GetValue<bool>() == true) { buried = true; break; }
            if (!buried) return null;
            try
            {
                TerrainWorldParser.Parse(OverlayExpansion.WorldDocument(baseWorld, parts).ToJsonString(), baseWorld.Name, assets, baseWorld.Height);
                return null;
            }
            catch (ArgumentException ex) when (ex.Message.Contains(Marker, StringComparison.Ordinal))
            {
                return ex.Message.Substring(ex.Message.IndexOf(Marker, StringComparison.Ordinal) + Marker.Length).TrimEnd('.');
            }
        }
    }
}
