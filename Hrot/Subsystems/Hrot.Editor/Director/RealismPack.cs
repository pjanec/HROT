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

        public const string Walking = "walking";

        /// <summary>
        /// ⭐⭐ <c>CE-13468</c> (DESIGN_Combat_Realism_Pack §4a; the user watching the Living City live: <i>"overall the civilian movement is looking quite bad and
        /// unbelievable"</i>) — the "nobody walks like that" rows a scenario switches on with <c>"realism": "walking", "walkers": "&lt;who&gt;"</c>: a walker goes where
        /// he faces, standing is standing, no snap round while walking, a standing turn at a human rate. Judged from the first second on (the placing settles).
        /// </summary>
        private static readonly (string Id, string Name, string Cue)[] WalkRows =
        {
            ("W1", "no walker moves more than 120 deg off his heading for 1 s (he walks where he faces)",
                   """{"on": "flicker", "what": "backward", "who": "{who}", "speed": 0.3, "deg": 120, "for": 1}"""),
            ("W2", "nobody FREE to stand creeps: under 0.3 m/s for 2 s is standing, velocity 0 (a crush may shuffle)",
                   """{"on": "flicker", "what": "creep", "who": "{who}", "speed": 0.3, "for": 2, "free": true}"""),
            ("W3", "no walker's heading changes more than 90 deg within 0.5 s",
                   """{"on": "flicker", "what": "snap", "who": "{who}", "speed": 0.3, "deg": 90, "over": 0.5}"""),
            ("W4", "a standing turn is at most 180 deg per second",
                   """{"on": "flicker", "what": "spin", "who": "{who}", "speed": 0.3, "deg": 180}"""),
        };

        public static IReadOnlyList<string> WalkIds { get; } = Array.ConvertAll(WalkRows, r => r.Id);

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
            merged.Remove("realism"); merged.Remove("realismOff"); merged.Remove("walkers");
            if (json["realism"] is JsonValue wk && wk.TryGetValue<string>(out var walking) && walking == Walking) return MergeWalking(json, merged, problems);
            if (json["walkers"] is not null) problems.Add($"walkers belongs to \"realism\": \"{Walking}\"");
            if (json["realism"] is not JsonValue kv || !kv.TryGetValue<string>(out var kind) || kind != Combat)
            {
                problems.Add($"realism is \"{Combat}\" (the shared combat realism pack) or \"{Walking}\" (the walking rows)");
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
        /// <summary>⭐ <c>CE-13468</c> — the walking pack's rows for <c>walkers</c>, minus the waived ones (<c>realismOff</c>, a reason each).</summary>
        private static JsonObject MergeWalking(JsonObject json, JsonObject merged, List<string> problems)
        {
            if (json["walkers"] is not JsonValue wv || !wv.TryGetValue<string>(out var who) || string.IsNullOrWhiteSpace(who))
            {
                problems.Add($"realism \"{Walking}\" needs walkers (who is judged: a name, *part, type:<id> or side:<Force>)");
                return merged;
            }
            var off = new HashSet<string>(StringComparer.Ordinal);
            if (json["realismOff"] is { } offNode)
            {
                if (offNode is not JsonObject offs) problems.Add("realismOff is {\"<row id>\": \"why it does not apply\"}");
                else
                    foreach (var (id, why) in offs)
                    {
                        if (Array.IndexOf(Array.ConvertAll(WalkRows, r => r.Id), id) < 0) problems.Add($"realismOff: '{id}' is not a walking row ({string.Join(" ", WalkIds)})");
                        else if (why is not JsonValue rv || !rv.TryGetValue<string>(out var reason) || string.IsNullOrWhiteSpace(reason)) problems.Add($"realismOff: '{id}' needs a reason");
                        else off.Add(id);
                    }
            }
            var expect = merged["expect"] as JsonArray ?? new JsonArray();
            if (merged["expect"] is null) merged["expect"] = expect;
            foreach (var (id, name, cue) in WalkRows)
            {
                if (off.Contains(id)) continue;
                expect.Add(new JsonObject
                {
                    ["name"] = $"R {id} REALISM: " + name,
                    ["never"] = WithWho(cue, who),
                    ["after"] = 1,
                });
            }
            return merged;
        }

        private static JsonNode WithWho(string cue, string who)
        {
            var node = (JsonObject)JsonNode.Parse(cue)!;
            node["who"] = who;
            return node;
        }
    }
}
