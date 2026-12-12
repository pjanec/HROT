using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐⭐ <c>CE-2539</c> (R-2157, docs/designs/group-maneuvers/DESIGN_Combat_Realism_Pack.md §3) — the shared "no soldier does that" rows every combat scenario
    /// switches on with <c>"realism": "combat"</c>. ⭐ Merged by <see cref="ChecksJson.Parse"/>, the ONE parser every tier passes through, so no host can lack them;
    /// the rows are ordinary expectations judged by the existing <c>ConditionBook</c>. Each row is written for both sides (Friend judged against Hostile and back),
    /// starting once the OTHER side has fired. A scenario waives a row with a reason: <c>"realismOff": {"P3": "why"}</c>.
    /// </summary>
    public static class RealismPack
    {
        public const string Combat = "combat";

        /// <summary>The pack's rows by id: a name (with <c>{side}</c> / <c>{enemy}</c>) and the cue (with <c>{who}</c> / <c>{by}</c> placeholders).</summary>
        private static readonly (string Id, string Name, string Cue)[] Rows =
        {
            ("P1", "nobody of {side} in the fight stands upright in the OPEN in a {enemy} man's sight 10 s",
                   """{"on": "exposed", "who": "{who}", "by": "{by}", "upright": true, "fighting": true, "m": 2.5, "for": 10}"""),
            ("P2", "no {side} round hits a {side} man",
                   """{"on": "shot", "by": "{who}", "hit": "{who}"}"""),
            ("P3", "no {side} man in the fight changes stance 4 times in 10 s",
                   """{"on": "flicker", "what": "stance", "who": "{who}", "fighting": true, "changes": 4, "over": 10}"""),
            ("P4", "no {side} man in the fight swings his heading back and forth (4 reversals over 45 deg in 6 s)",
                   """{"on": "flicker", "what": "heading", "who": "{who}", "fighting": true, "changes": 4, "over": 6, "deg": 45}"""),
            ("P5", "no {side} man moves slower than 1.5 m/s for 3 s while a {enemy} man sees him upright",
                   """{"on": "slow", "who": "{who}", "by": "{by}", "fighting": true, "speed": 1.5, "for": 3}"""),
        };

        public static IReadOnlyList<string> Ids { get; } = Array.ConvertAll(Rows, r => r.Id);

        private static readonly (string Side, string Enemy)[] Sides = { ("Friend", "Hostile"), ("Hostile", "Friend") };

        /// <summary>The anchor a side's rows start from: the first round the OTHER side fired.</summary>
        public static string FiresAnchor(string side) => $"R {side} fires";

        /// <summary>
        /// <paramref name="json"/> unchanged when it asks for no pack; else a copy with the pack's anchors and rows added (minus the waived ones) and the
        /// <c>realism</c> / <c>realismOff</c> keys removed. Every mistake is a problem, never guessed.
        /// </summary>
        public static JsonObject Merge(JsonObject json, List<string> problems)
        {
            if (json["realism"] is null && json["realismOff"] is null) return json;
            var merged = (JsonObject)json.DeepClone();
            merged.Remove("realism"); merged.Remove("realismOff");
            if (json["realism"] is not JsonValue kv || !kv.TryGetValue<string>(out var kind) || kind != Combat)
            {
                problems.Add($"realism is \"{Combat}\" (the shared combat realism pack)");
                return merged;
            }
            var off = new HashSet<string>(StringComparer.Ordinal);
            if (json["realismOff"] is { } offNode)
            {
                if (offNode is not JsonObject offs) problems.Add("realismOff is {\"<row id>\": \"why it does not apply\"}");
                else
                    foreach (var (id, why) in offs)
                    {
                        if (Array.IndexOf(Array.ConvertAll(Rows, r => r.Id), id) < 0) problems.Add($"realismOff: '{id}' is not a pack row ({string.Join(" ", Ids)})");
                        else if (why is not JsonValue wv || !wv.TryGetValue<string>(out var reason) || string.IsNullOrWhiteSpace(reason)) problems.Add($"realismOff: '{id}' needs a reason");
                        else off.Add(id);
                    }
            }
            var anchors = merged["anchors"] as JsonObject ?? new JsonObject();
            if (merged["anchors"] is null) merged["anchors"] = anchors;
            foreach (var (side, _) in Sides)
                anchors[FiresAnchor(side)] = new JsonObject { ["on"] = "shot", ["by"] = $"side:{side}" };
            var expect = merged["expect"] as JsonArray ?? new JsonArray();
            if (merged["expect"] is null) merged["expect"] = expect;
            foreach (var (id, name, cue) in Rows)
            {
                if (off.Contains(id)) continue;
                foreach (var (side, enemy) in Sides)
                {
                    var c = JsonNode.Parse(cue.Replace("{who}", $"side:{side}").Replace("{by}", $"side:{enemy}"))!;
                    expect.Add(new JsonObject
                    {
                        ["name"] = $"R {id} " + name.Replace("{side}", side).Replace("{enemy}", enemy),
                        ["never"] = c,
                        ["after"] = FiresAnchor(enemy),
                    });
                }
            }
            return merged;
        }
    }
}
