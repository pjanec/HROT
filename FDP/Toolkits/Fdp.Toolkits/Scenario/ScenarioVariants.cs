using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Fdp.Core;

namespace Fdp.Toolkit.Scenario
{
    /// <summary>
    /// ⭐⭐ Macros S3b B2 (📄 docs/DESIGN_Scenario_Macros.md §17, SR-101) — RUN VARIANTS: the scenario-level random choices, decided by ONE integer
    /// chosen at start (the run's <c>variant</c>) and nothing else, so the same variant is the identical run (replay, restore, "Tuesday's variant") and
    /// a new variant a different exercise from the same file.
    /// <list type="bullet">
    ///   <item>⭐ the variant travels as the reserved scenario arg <see cref="ArgName"/> — the route every node's load already reads, recorded with the
    ///     run (<c>RecordingMetadata.ScenarioArgs</c>); ⛔ never a declared param.</item>
    ///   <item><c>"Presence": 0.6</c> on an entity (a unit, a prop, a macro instance) — kept when its roll is below it.</item>
    ///   <item><c>"MacroInstance": {"Macro": ["forces/RedQRF", {"macro": "forces/RedArmour", "weight": 2}]}</c> — ONE of N, weighted.</item>
    ///   <item>⭐ SR-101 ④ (showcase scenarios, <c>2026-11-02</c>) — <c>"Positions": [[x, y, z], {"at": [x, y, z], "heading": 90, "weight": 2}]</c> on an
    ///     entity (a unit, a marker, a macro instance — whose children follow it, the expander relocates them) — it STANDS at ONE of N places, weighted;
    ///     <c>heading</c> (compass °) turns it too, else its authored rotation is kept.</item>
    ///   <item>⭐ variant 0 is AS AUTHORED: every entity present, the FIRST choice — what the editor shows.</item>
    ///   <item>⭐ each roll is <see cref="Roll"/>(variant, salt, the entity's key): the salt is the instance GUID inside a macro (two instances of one
    ///     macro roll apart), <see cref="Guid.Empty"/> for the scenario — ⛔ never an index, so the choice survives a reordered file.</item>
    /// </list>
    /// Applied by <see cref="ScenarioParams.Prepare"/>, the ONE routine a load and the macro expander both call. ⛔ Behaviour-level randomness is
    /// untouched (the user's ruling: <c>SimRng</c> stays the same every run).
    /// </summary>
    public static class ScenarioVariants
    {
        /// <summary>The reserved scenario arg that carries the run's variant.</summary>
        public const string ArgName = "$variant";
        /// <summary>The entity-level key of an optional entity's chance (0..1).</summary>
        public const string PresenceKey = "Presence";
        /// <summary>
        /// ⭐ <c>CE-11071</c> (DESIGN_Breachable_Obstacle_Walls.md §9c) — the entity-level key naming ANOTHER entity (its guid) whose presence roll this one SHARES: with the same
        /// <c>Presence</c>, the two stand or fall together in every variant (a roadblock's feature walls with the roadblock's macro instance). Absent ⇒ the entity rolls under its own key.
        /// </summary>
        public const string PresenceWithKey = "PresenceWith";
        /// <summary>⭐ SR-101 ④ — the entity-level key of a one-of-N place (<see cref="PositionsOf"/>).</summary>
        public const string PositionsKey = "Positions";
        /// <summary>⭐ CE-2511 (DESIGN_Scenario_Macros §17.2) — the entity-level key of a group member: <c>{"group", "count", "weight"}</c> — of the group's present members,
        /// <c>count</c> are kept (variant 0: all, as authored).</summary>
        public const string PickKey = "Pick";
        /// <summary>⭐ CE-2511 (§17.2) — <c>{"$between": [a, b]}</c> in place of any number in an entity's JSON: <c>a</c> at variant 0, else a draw in [a, b].</summary>
        public const string BetweenKey = "$between";

        /// <summary>The run's variant in <paramref name="argsJson"/> (0 = as authored, also when absent or unreadable).</summary>
        public static int VariantOf(string? argsJson)
        {
            if (string.IsNullOrWhiteSpace(argsJson)) return 0;
            try
            {
                if (JsonNode.Parse(argsJson) is JsonObject o)
                    foreach (var (k, v) in o)
                        if (string.Equals(k, ArgName, StringComparison.Ordinal) && v is JsonValue jv)
                        {
                            if (jv.TryGetValue<int>(out int i)) return i;
                            if (jv.TryGetValue<string>(out var s) && int.TryParse(s, out i)) return i;
                        }
            }
            catch (System.Text.Json.JsonException) { }
            return 0;
        }

        /// <summary>⭐ AQ108 D24 — the args NAME a variant (an explicit <c>0</c> = as authored counts; absent / unreadable does not).</summary>
        public static bool HasVariant(string? argsJson)
        {
            if (string.IsNullOrWhiteSpace(argsJson)) return false;
            try { return JsonNode.Parse(argsJson) is JsonObject o && o.ContainsKey(ArgName); }
            catch (System.Text.Json.JsonException) { return false; }
        }

        /// <summary>⭐⭐ AQ108 D24 (✅ user: <i>"default random, no interaction"</i>) — a LIVE run's default variant: when the args name none, a
        /// non-zero variant is DRAWN and written into them as <see cref="ArgName"/>, so it is recorded with the run
        /// (<c>RecordingMetadata.ScenarioArgs</c>) and can be shown; args that name one (a number, <c>0</c> included) are returned unchanged.
        /// ⚠ Unreadable args are returned unchanged (the load reports them). <paramref name="draw"/> is for rails; default 1..9999.</summary>
        public static string? WithDefaultVariant(string? argsJson, Func<int>? draw = null)
        {
            if (HasVariant(argsJson)) return argsJson;
            JsonObject o;
            if (string.IsNullOrWhiteSpace(argsJson)) o = new JsonObject();
            else
            {
                try { if (JsonNode.Parse(argsJson) is JsonObject p) o = p; else return argsJson; }
                catch (System.Text.Json.JsonException) { return argsJson; }
            }
            int v = draw?.Invoke() ?? Random.Shared.Next(1, 10000);
            o[ArgName] = v == 0 ? 1 : v;
            return o.ToJsonString();
        }

        /// <summary>A uniform [0, 1) draw that depends ONLY on its inputs (stable across processes — <see cref="StableHash"/>).</summary>
        public static double Roll(int variant, Guid salt, string key, string what)
            => StableHash.Fnv1a32($"{variant}|{salt:N}|{key}|{what}") / 4294967296.0;

        /// <summary>⭐ CE-4326 (P1) — does an entity with authored <paramref name="presence"/> (0..1) exist in <paramref name="variant"/>? Variant 0 ⇒ always. The ONE presence
        /// decision: the load's JSON writer (<see cref="Apply"/>) and a Preview's world writer (<see cref="PresetInPlace"/>) both ask it.</summary>
        public static bool IsPresent(int variant, Guid salt, string key, double presence)
            => variant == 0 || Roll(variant, salt, key, "presence") < presence;

        /// <summary>The macro names an instance's <c>Macro</c> value offers (one string, or a list of strings / <c>{macro, weight}</c>).</summary>
        public static List<(string Macro, double Weight)> ChoicesOf(JsonNode? macro)
        {
            var list = new List<(string, double)>();
            switch (macro)
            {
                case JsonValue v when v.TryGetValue<string>(out var s):
                    if (!string.IsNullOrWhiteSpace(s)) list.Add((s, 1));
                    break;
                case JsonArray a:
                    foreach (var item in a)
                    {
                        if (item is JsonValue iv && iv.TryGetValue<string>(out var name)) { if (!string.IsNullOrWhiteSpace(name)) list.Add((name, 1)); }
                        else if (item is JsonObject io)
                        {
                            string? m = null; double w = 1;
                            foreach (var (k, val) in io)
                            {
                                if (k.Equals("macro", StringComparison.OrdinalIgnoreCase) && val is JsonValue mv && mv.TryGetValue<string>(out var ms)) m = ms;
                                else if (k.Equals("weight", StringComparison.OrdinalIgnoreCase) && val is JsonValue wv && wv.TryGetValue<double>(out var wd)) w = wd;
                            }
                            if (!string.IsNullOrWhiteSpace(m)) list.Add((m!, w));
                        }
                    }
                    break;
            }
            return list;
        }

        /// <summary>⭐ SR-101 ④ — the places a <see cref="PositionsKey"/> value offers: each <c>[x, y, z]</c> (z optional) or
        /// <c>{"at": [x, y, z], "heading": compass °, "weight": w}</c>. <c>null</c> when an item is malformed.</summary>
        public static List<(double[] At, double? Heading, double Weight)>? PositionsOf(JsonNode? value)
        {
            if (value is not JsonArray a) return null;
            var list = new List<(double[], double?, double)>();
            foreach (var item in a)
            {
                double[]? at = null; double? heading = null; double w = 1;
                if (item is JsonArray) at = Point(item);
                else if (item is JsonObject o)
                    foreach (var (k, v) in o)
                    {
                        if (k.Equals("at", StringComparison.OrdinalIgnoreCase)) at = Point(v);
                        else if (k.Equals("heading", StringComparison.OrdinalIgnoreCase) && v is JsonValue hv && hv.TryGetValue<double>(out var h)) heading = h;
                        else if (k.Equals("weight", StringComparison.OrdinalIgnoreCase) && v is JsonValue wv && wv.TryGetValue<double>(out var wd)) w = wd;
                    }
                if (at == null) return null;
                list.Add((at, heading, w));
            }
            return list;

            static double[]? Point(JsonNode? n)
            {
                if (n is not JsonArray p || p.Count < 2 || p.Count > 3) return null;
                var r = new double[3];
                for (int i = 0; i < p.Count; i++)
                    if (p[i] is JsonValue v && v.TryGetValue<double>(out var d)) r[i] = d; else return null;
                return r;
            }
        }

        /// <summary>
        /// Applies the variant to the file's entities IN PLACE: an entity whose <see cref="PresenceKey"/> roll fails is removed, every
        /// <see cref="PresenceKey"/> is stripped, every <see cref="PositionsKey"/> becomes the chosen place in its <c>SimTransform</c>, and every
        /// one-of-N <c>MacroInstance.Macro</c> becomes its chosen name. ⛔ Throws
        /// <see cref="ScenarioParams.ArgsRefused"/> (naming <paramref name="here"/>) on a malformed presence or an empty choice list.
        /// </summary>
        public static void Apply(JsonObject dom, int variant, Guid salt, string here)
        {
            if ((dom["entities"] ?? dom["Entities"]) is not JsonObject entities) return;
            var absent = new List<string>();
            var dropped = PickPrePass(entities, variant, salt, here);   // ⭐ CE-2511 — which group members stay (decided before anything is stripped)
            foreach (var (key, node) in entities)
            {
                if (node is not JsonObject entity) continue;
                // ⭐ CE-3374 (§17.1) — the AUTHORED forms, copied BEFORE they are stripped (the ONE writer of VariantForms); a save writes them back
                double? presence = null; string? presenceWith = null; string? positionsJson = null; int positionChosen = 0; string? macroJson = null; int macroChosen = 0;
                string? pw = ComponentJsonPath.FindKey(entity, PresenceWithKey);
                if (pw != null)
                {
                    presenceWith = entity[pw] is JsonValue wv && wv.TryGetValue<string>(out var ws) && Guid.TryParse(ws, out _) ? ws
                        : throw new ScenarioParams.ArgsRefused($"{here}: entity {key}'s PresenceWith must be an entity guid");
                    entity.Remove(pw);
                }
                string? pk = ComponentJsonPath.FindKey(entity, PresenceKey);
                if (pk == null && presenceWith != null) throw new ScenarioParams.ArgsRefused($"{here}: entity {key} has PresenceWith but no Presence");
                if (pk != null)
                {
                    double p = entity[pk] is JsonValue pv && pv.TryGetValue<double>(out var pd) ? pd
                             : throw new ScenarioParams.ArgsRefused($"{here}: entity {key}'s Presence must be a number 0..1");
                    if (p < 0 || p > 1) throw new ScenarioParams.ArgsRefused($"{here}: entity {key}'s Presence {p} is not within 0..1");
                    entity.Remove(pk);
                    presence = p;
                    if (!IsPresent(variant, salt, presenceWith ?? key, p)) { absent.Add(key); continue; }   // ⭐ CE-11071 — rolled under the shared key when one is named
                }
                string? pickJson = null;
                if (ComponentJsonPath.FindKey(entity, PickKey) is { } pickKey)
                {
                    pickJson = entity[pickKey]!.ToJsonString();
                    entity.Remove(pickKey);
                }
                string? betweenJson = Betweens(entity, variant, salt, key, here);   // ⭐ CE-2511 — every {"$between": [a, b]} becomes its number (⛔ a malformed one is refused even on a dropped member)
                if (pickJson != null && dropped.Contains(key)) { absent.Add(key); continue; }
                string? posKey = ComponentJsonPath.FindKey(entity, PositionsKey);
                if (posKey != null)
                {
                    var places = PositionsOf(entity[posKey]);
                    if (places == null || places.Count == 0)
                        throw new ScenarioParams.ArgsRefused($"{here}: entity {key}'s Positions must be a non-empty list of [x, y, z] or {{\"at\": [x, y, z], \"heading\", \"weight\"}}");
                    positionsJson = entity[posKey]!.ToJsonString();
                    entity.Remove(posKey);
                    positionChosen = Pick(places.ConvertAll(p => p.Weight), variant, salt, key, "position");
                    var place = places[positionChosen];
                    string tk = ComponentJsonPath.FindKey(entity, "SimTransform") ?? "SimTransform";
                    if (entity[tk] is not JsonObject t) entity[tk] = t = new JsonObject { ["Rotation"] = new JsonArray(0, 0, 0, 1) };
                    t[ComponentJsonPath.FindKey(t, "Position") ?? "Position"] = new JsonArray(place.At[0], place.At[1], place.At[2]);
                    if (place.Heading is double h)
                    {
                        var q = WorldRotation.HeadingDegToQuaternion((float)h);
                        t[ComponentJsonPath.FindKey(t, "Rotation") ?? "Rotation"] = new JsonArray(q.X, q.Y, q.Z, q.W);
                    }
                }
                string? mk = ComponentJsonPath.FindKey(entity, MacroInstance.ComponentName);
                if (mk != null && entity[mk] is JsonObject mi && ComponentJsonPath.FindKey(mi, "Macro") is { } macroKey && mi[macroKey] is JsonArray)
                {
                    var choices = ChoicesOf(mi[macroKey]);
                    if (choices.Count == 0) throw new ScenarioParams.ArgsRefused($"{here}: entity {key}'s macro choice list is empty");
                    macroJson = mi[macroKey]!.ToJsonString();
                    var weights = new List<double>(choices.Count);
                    foreach (var c in choices) weights.Add(c.Weight);
                    macroChosen = Pick(weights, variant, salt, key, "macro");
                    mi[macroKey] = choices[macroChosen].Macro;
                }
                if (presence != null || positionsJson != null || macroJson != null || pickJson != null || betweenJson != null)
                    entity[VariantForms.ComponentName] = new VariantForms
                    {
                        Variant = variant, Presence = presence, PresenceWith = presenceWith, PositionsJson = positionsJson, PositionChosen = positionChosen,
                        MacroChoicesJson = macroJson, MacroChosen = macroChosen, PickJson = pickJson, BetweenJson = betweenJson,
                    }.ToJson();
            }
            foreach (var key in absent) entities.Remove(key);
        }

        /// <summary><c>true</c> when the file uses a variant construct (so a load with no params and no args still has to prepare it).</summary>
        public static bool Uses(JsonObject dom)
        {
            if ((dom["entities"] ?? dom["Entities"]) is not JsonObject entities) return false;
            foreach (var (_, node) in entities)
                if (node is JsonObject e && (ComponentJsonPath.FindKey(e, PresenceKey) != null || ComponentJsonPath.FindKey(e, PositionsKey) != null
                    || ComponentJsonPath.FindKey(e, PickKey) != null || HasBetween(e)   // ⭐ CE-2511 — a file whose ONLY variant content is a Pick group or a range is prepared too
                    || (ComponentJsonPath.FindKey(e, MacroInstance.ComponentName) is { } mk && e[mk] is JsonObject mi && ComponentJsonPath.FindKey(mi, "Macro") is { } k && mi[k] is JsonArray)))
                    return true;
            return false;
        }

        // ── ⭐ CE-2511 (DESIGN_Scenario_Macros §17.2) — Pick groups and $between ────────────────────────────────────────────────────────────────

        /// <summary>One member's Pick: its group, the group's count, its weight. ⛔ Throws <see cref="ScenarioParams.ArgsRefused"/> on a malformed one.</summary>
        public static (string Group, int Count, double Weight) PickOf(JsonNode? node, string key, string here)
        {
            if (node is not JsonObject o) throw new ScenarioParams.ArgsRefused($"{here}: entity {key}'s Pick must be {{\"group\", \"count\", \"weight\"}}");
            string? g = null; int c = -1; double w = 1;
            foreach (var (k, v) in o)
            {
                if (k.Equals("group", StringComparison.OrdinalIgnoreCase) && v is JsonValue gv && gv.TryGetValue<string>(out var gs)) g = gs;
                else if (k.Equals("count", StringComparison.OrdinalIgnoreCase) && v is JsonValue cv && cv.TryGetValue<int>(out var ci)) c = ci;
                else if (k.Equals("weight", StringComparison.OrdinalIgnoreCase) && v is JsonValue wv && wv.TryGetValue<double>(out var wd)) w = wd;
            }
            if (string.IsNullOrWhiteSpace(g) || c < 0 || w < 0) throw new ScenarioParams.ArgsRefused($"{here}: entity {key}'s Pick needs a group, a count ≥ 0 and a weight ≥ 0");
            return (g!, c, w);
        }

        /// <summary>
        /// ⭐ The ONE Pick decision: of <paramref name="members"/> (each its file key and weight), the keys KEPT — variant 0 ⇒ all (as authored, SR-101); otherwise the
        /// <paramref name="count"/> best scores, each member's from its OWN key (Efraimidis–Spirakis: <c>−ln u / w</c>, <c>u = Roll(…, "pick")</c>) ⇒ order-free.
        /// The load (<see cref="Apply"/>) and a Preview (<c>PresetInPlace</c>) both ask it.
        /// </summary>
        public static HashSet<string> PickChosen(IReadOnlyList<(string Key, double Weight)> members, int count, int variant, Guid salt)
        {
            var kept = new HashSet<string>(StringComparer.Ordinal);
            if (variant == 0 || count >= members.Count) { foreach (var m in members) kept.Add(m.Key); return kept; }
            var scored = new List<(double Score, string Key)>(members.Count);
            foreach (var (k, w) in members)
            {
                double u = Math.Max(Roll(variant, salt, k, "pick"), 1e-12);
                scored.Add((w > 0 ? -Math.Log(u) / w : double.PositiveInfinity, k));
            }
            scored.Sort((a, b) => a.Score != b.Score ? a.Score.CompareTo(b.Score) : string.CompareOrdinal(a.Key, b.Key));
            for (int i = 0; i < count; i++) kept.Add(scored[i].Key);
            return kept;
        }

        /// <summary>The members to DROP: groups formed by the PRESENT entities (a failed Presence is out of the pool), each decided by <see cref="PickChosen"/>.</summary>
        private static HashSet<string> PickPrePass(JsonObject entities, int variant, Guid salt, string here)
        {
            var dropped = new HashSet<string>(StringComparer.Ordinal);
            var groups = new Dictionary<string, (int Count, List<(string, double)> Members)>(StringComparer.Ordinal);
            foreach (var (key, node) in entities)
            {
                if (node is not JsonObject e || ComponentJsonPath.FindKey(e, PickKey) is not { } pk) continue;
                if (ComponentJsonPath.FindKey(e, PresenceKey) is { } prk && e[prk] is JsonValue pv && pv.TryGetValue<double>(out var p))
                {
                    string with = ComponentJsonPath.FindKey(e, PresenceWithKey) is { } wk && e[wk] is JsonValue wv && wv.TryGetValue<string>(out var ws) ? ws : key;
                    if (!IsPresent(variant, salt, with, p)) continue;
                }
                var (g, c, w) = PickOf(e[pk], key, here);
                if (!groups.TryGetValue(g, out var grp)) groups[g] = grp = (c, new List<(string, double)>());
                else if (grp.Count != c) throw new ScenarioParams.ArgsRefused($"{here}: Pick group '{g}' names two counts ({grp.Count} and {c})");
                grp.Members.Add((key, w));
            }
            foreach (var (_, (count, members)) in groups)
            {
                var kept = PickChosen(members, count, variant, salt);
                foreach (var (k, _) in members) if (!kept.Contains(k)) dropped.Add(k);
            }
            return dropped;
        }

        /// <summary>The number a range gives: <paramref name="a"/> at variant 0, else a draw in [a, b] keyed by its PATH; whole bounds ⇒ a whole number.</summary>
        public static double BetweenValue(double a, double b, int variant, Guid salt, string key, string path)
        {
            if (variant == 0 || b <= a) return a;
            double r = Roll(variant, salt, key, "between:" + path);
            if (Math.Floor(a) == a && Math.Floor(b) == b) return Math.Min(b, a + Math.Floor(r * (b - a + 1)));
            return a + r * (b - a);
        }

        private static bool IsBetween(JsonNode? n, out double a, out double b)
        {
            a = b = 0;
            if (n is not JsonObject o || o.Count != 1 || o[BetweenKey] is not JsonArray r || r.Count != 2) return false;
            return r[0] is JsonValue av && av.TryGetValue<double>(out a) && r[1] is JsonValue bv && bv.TryGetValue<double>(out b);
        }

        /// <summary>
        /// ⭐ CE-2511 — a VALIDATION copy of <paramref name="node"/> in which every range reads as its lower bound (what variant 0 makes of it): a check that runs on the
        /// authored file before the variant step (the load's behaviour-params check) judges a range as the number it will be. ⛔ Never what the load builds from.
        /// </summary>
        public static JsonNode? WithLowerBounds(JsonNode? node)
        {
            if (node == null || !HasBetween(node)) return node;
            var copy = node.DeepClone();
            Lower(copy);
            return copy;

            static void Lower(JsonNode n)
            {
                if (n is JsonObject o)
                {
                    var names = new List<string>();
                    foreach (var (k, _) in o) names.Add(k);
                    foreach (var k in names)
                        if (IsBetween(o[k], out double a, out _)) o[k] = Number(a); else if (o[k] is { } c) Lower(c);
                }
                else if (n is JsonArray arr)
                    for (int i = 0; i < arr.Count; i++)
                        if (IsBetween(arr[i], out double a, out _)) arr[i] = Number(a); else if (arr[i] is { } c) Lower(c);
            }
        }

        private static bool HasBetween(JsonNode? n)
        {
            switch (n)
            {
                case JsonObject o:
                    if (o.ContainsKey(BetweenKey)) return true;
                    foreach (var (_, v) in o) if (HasBetween(v)) return true;
                    return false;
                case JsonArray a:
                    foreach (var v in a) if (HasBetween(v)) return true;
                    return false;
                default: return false;
            }
        }

        /// <summary>Replaces every range in <paramref name="entity"/> by its number; returns the authored ranges (<c>[{"path": [...], "a", "b", "wrote"}]</c>) or null.
        /// ⛔ A malformed <c>$between</c> (not two numbers, b &lt; a) is refused.</summary>
        private static string? Betweens(JsonObject entity, int variant, Guid salt, string key, string here)
        {
            if (!HasBetween(entity)) return null;
            var found = new JsonArray();
            Walk(entity, new List<JsonNode>());
            return found.Count == 0 ? null : found.ToJsonString();

            void Walk(JsonNode node, List<JsonNode> path)
            {
                if (node is JsonObject o)
                {
                    var names = new List<string>();
                    foreach (var (k, _) in o) names.Add(k);
                    foreach (var k in names)
                    {
                        if (k == VariantForms.ComponentName) continue;
                        var child = o[k];
                        path.Add(JsonValue.Create(k)!);
                        if (Range(child, out double v)) o[k] = Number(v); else if (child != null) Walk(child, path);
                        path.RemoveAt(path.Count - 1);
                    }
                }
                else if (node is JsonArray arr)
                    for (int i = 0; i < arr.Count; i++)
                    {
                        path.Add(JsonValue.Create(i)!);
                        if (Range(arr[i], out double v)) arr[i] = Number(v); else if (arr[i] != null) Walk(arr[i]!, path);
                        path.RemoveAt(path.Count - 1);
                    }

                bool Range(JsonNode? n, out double value)
                {
                    value = 0;
                    if (n is not JsonObject ro || !ro.ContainsKey(BetweenKey)) return false;
                    if (!IsBetween(ro, out double a, out double b) || b < a)
                        throw new ScenarioParams.ArgsRefused($"{here}: entity {key}: $between must be [a, b] with two numbers, a ≤ b");
                    var pathCopy = new JsonArray();
                    foreach (var p in path) pathCopy.Add(p.DeepClone());
                    value = BetweenValue(a, b, variant, salt, key, pathCopy.ToJsonString());
                    found.Add(new JsonObject { ["path"] = pathCopy, ["a"] = a, ["b"] = b, ["wrote"] = value });
                    return true;
                }
            }
        }

        private static JsonNode Number(double v) => Math.Floor(v) == v && Math.Abs(v) < int.MaxValue ? JsonValue.Create((int)v)! : JsonValue.Create(v)!;

        /// <summary>Variant 0 ⇒ the first; otherwise a weighted pick by <see cref="Roll"/>.</summary>
        public static string Choose(IReadOnlyList<(string Macro, double Weight)> choices, int variant, Guid salt, string key)
        {
            var weights = new List<double>(choices.Count);
            foreach (var c in choices) weights.Add(c.Weight);
            return choices[Pick(weights, variant, salt, key, "macro")].Macro;
        }

        /// <summary>The index of a weighted one-of-N pick — variant 0 ⇒ the first; <paramref name="what"/> keeps two choices on one entity apart.</summary>
        public static int Pick(IReadOnlyList<double> weights, int variant, Guid salt, string key, string what)
        {
            if (variant == 0 || weights.Count == 1) return 0;
            double total = 0; foreach (var w in weights) total += Math.Max(0, w);
            if (total <= 0) return 0;
            double r = Roll(variant, salt, key, what) * total;
            for (int i = 0; i < weights.Count; i++) { r -= Math.Max(0, weights[i]); if (r < 0) return i; }
            return weights.Count - 1;
        }

    }
}
