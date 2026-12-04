using System.Collections.Generic;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Scenario
{
    /// <summary>
    /// ⭐⭐ CE-3374 (📄 docs/DESIGN_Scenario_Macros.md §17.1) — the AUTHORED variant forms of one entity, kept so an EDIT load followed by a save does not lose
    /// them: <see cref="ScenarioVariants.Apply"/> strips <c>Presence</c>, turns <c>Positions</c> into a place and a one-of-N <c>MacroInstance.Macro</c> into a
    /// name — and, before it does, copies them here (ONE writer). <see cref="VariantFormsTranslator"/> writes them back as authored on a save.
    /// <para>⭐ <see cref="Variant"/> records which variant built the world: a world built with a variant ≠ 0 is NOT saveable (an entity whose Presence roll
    /// failed was never created) — <c>ScenarioSaveGate</c> reads it (the presets design's <c>CanSave</c>).</para>
    /// ⭐ Managed, IMMUTABLE (init-only), <c>NoReplay</c> (SR-165's rule — an authoring form: never recorded, never in a checkpoint).
    /// </summary>
    [ComponentId(GlobalComponentIds.VariantForms)]
    [DataPolicy(DataPolicy.NoReplay)]
    public sealed record VariantForms
    {
        /// <summary>The key <see cref="ScenarioVariants.Apply"/> puts on the entity JSON (consumed by the translator on load, never saved).</summary>
        public const string ComponentName = "VariantForms";

        /// <summary>The variant that built the world (0 = as authored).</summary>
        public int Variant { get; init; }
        /// <summary>The authored <c>Presence</c>, null when the entity had none.</summary>
        public double? Presence { get; init; }
        /// <summary>⭐ CE-11071 — the authored <c>PresenceWith</c> (the guid whose roll this entity shares), null when none.</summary>
        public string? PresenceWith { get; init; }
        /// <summary>The authored <c>Positions</c> list as JSON text, null when none.</summary>
        public string? PositionsJson { get; init; }
        /// <summary>Which entry of <see cref="PositionsJson"/> the variant chose (variant 0 ⇒ 0).</summary>
        public int PositionChosen { get; init; }
        /// <summary>The authored one-of-N <c>MacroInstance.Macro</c> list as JSON text, null when the macro was a plain name.</summary>
        public string? MacroChoicesJson { get; init; }
        /// <summary>Which entry of <see cref="MacroChoicesJson"/> the variant chose.</summary>
        public int MacroChosen { get; init; }
        /// <summary>⭐ CE-2511 (DESIGN_Scenario_Macros §17.2) — the authored <c>Pick</c> object as JSON (written back as is).</summary>
        public string? PickJson { get; init; }
        /// <summary>⭐ CE-2511 — the authored ranges: <c>[{"path": [...], "a", "b", "wrote"}]</c> — the SAVE loop puts each back where its value is still the one written.</summary>
        public string? BetweenJson { get; init; }

        /// <summary>The holder as the entity JSON carries it between <c>Apply</c> and the translator.</summary>
        public JsonObject ToJson()
        {
            var o = new JsonObject { [nameof(Variant)] = Variant };
            if (Presence is double p) o[nameof(Presence)] = p;
            if (PresenceWith != null) o[nameof(PresenceWith)] = PresenceWith;
            if (PositionsJson != null) { o[nameof(PositionsJson)] = PositionsJson; o[nameof(PositionChosen)] = PositionChosen; }
            if (MacroChoicesJson != null) { o[nameof(MacroChoicesJson)] = MacroChoicesJson; o[nameof(MacroChosen)] = MacroChosen; }
            if (PickJson != null) o[nameof(PickJson)] = PickJson;
            if (BetweenJson != null) o[nameof(BetweenJson)] = BetweenJson;
            return o;
        }

        /// <summary>Reads <see cref="ToJson"/>'s form.</summary>
        public static VariantForms FromJson(JsonObject o) => new()
        {
            Variant = Int(o, nameof(Variant)),
            Presence = o[nameof(Presence)] is JsonValue pv && pv.TryGetValue<double>(out var p) ? p : null,
            PresenceWith = Str(o, nameof(PresenceWith)),
            PositionsJson = Str(o, nameof(PositionsJson)),
            PositionChosen = Int(o, nameof(PositionChosen)),
            MacroChoicesJson = Str(o, nameof(MacroChoicesJson)),
            MacroChosen = Int(o, nameof(MacroChosen)),
            PickJson = Str(o, nameof(PickJson)),
            BetweenJson = Str(o, nameof(BetweenJson)),
        };

        /// <summary>
        /// ⭐ CE-2511 (§17.2) — the SAVE loop's step: each authored range goes back to its path in <paramref name="entityNode"/> as <c>{"$between": [a, b]}</c>, ⭐ only while
        /// the saved value is still the one the variant wrote (an edit replaced the range otherwise). ⛔ Never called for the dump — the checks read real numbers there.
        /// </summary>
        public void RestoreBetweens(JsonObject entityNode)
        {
            if (BetweenJson == null || JsonNode.Parse(BetweenJson) is not JsonArray list) return;
            foreach (var item in list)
            {
                if (item is not JsonObject r || r["path"] is not JsonArray path || path.Count == 0) continue;
                JsonNode? parent = entityNode;
                for (int i = 0; i < path.Count - 1 && parent != null; i++) parent = Step(parent, path[i]);
                if (parent == null) continue;
                var last = path[path.Count - 1];
                var current = Step(parent, last);
                if (!Num(current, out var now) || !Num(r["wrote"], out var wrote)) continue;
                if (System.Math.Abs(now - wrote) > 1e-6) continue;   // edited: the plain value stays
                var range = new JsonObject { [ScenarioVariants.BetweenKey] = new JsonArray(r["a"]!.DeepClone(), r["b"]!.DeepClone()) };
                if (parent is JsonObject po && last is JsonValue lk && lk.TryGetValue<string>(out var name)) po[FindKey(po, name)] = range;
                else if (parent is JsonArray pa && last is JsonValue li && li.TryGetValue<int>(out var idx) && idx < pa.Count) pa[idx] = range;
            }

            static JsonNode? Step(JsonNode node, JsonNode? key) => key switch
            {
                JsonValue k when node is JsonObject o && k.TryGetValue<string>(out var name) => o[FindKey(o, name)],
                JsonValue k when node is JsonArray a && k.TryGetValue<int>(out var i) && i >= 0 && i < a.Count => a[i],
                _ => null,
            };

            // ⚠ a number node may be an int or a double node: TryGetValue<double> on an int node is false — read its JSON text
            static bool Num(JsonNode? n, out double v)
            {
                v = 0;
                return n is JsonValue && double.TryParse(n.ToJsonString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v);
            }

            static string FindKey(JsonObject o, string name)
            {
                foreach (var (k, _) in o) if (string.Equals(k, name, System.StringComparison.OrdinalIgnoreCase)) return k;
                return name;
            }
        }

        private static int Int(JsonObject o, string k) => o[k] is JsonValue v && v.TryGetValue<int>(out var i) ? i : 0;
        private static string? Str(JsonObject o, string k) => o[k] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

        /// <summary>
        /// The authored one-of-N macro list with its CHOSEN entry replaced by <paramref name="currentMacro"/> (a <i>Change…</i> changes the chosen one);
        /// null when this entity had no list. Used by <c>MacroInstanceTranslator</c> — the ONE writer of the <c>MacroInstance</c> key.
        /// </summary>
        public JsonArray? MacroListWith(string currentMacro)
        {
            if (MacroChoicesJson == null || JsonNode.Parse(MacroChoicesJson) is not JsonArray list || list.Count == 0) return null;
            int i = MacroChosen >= 0 && MacroChosen < list.Count ? MacroChosen : 0;
            if (list[i] is JsonObject entry)
            {
                string key = "macro";
                foreach (var (k, _) in entry) if (string.Equals(k, "macro", System.StringComparison.OrdinalIgnoreCase)) key = k;
                entry[key] = currentMacro;
            }
            else list[i] = currentMacro;
            return list;
        }
    }

    /// <summary>
    /// ⭐ CE-3374 — loads <see cref="VariantForms"/> from the key <c>Apply</c> wrote, and SAVES the authored forms back: <c>Presence</c> as is; <c>Positions</c>
    /// with the CHOSEN entry's place replaced by the entity's current place (a move in Edit moves the chosen place — at variant 0, the first). The macro list
    /// is written by <see cref="MacroInstanceTranslator"/> (one writer of that key), which reads this component. ⛔ <c>VariantForms</c> itself is never saved.
    /// </summary>
    public sealed class VariantFormsTranslator : IEntityScenarioTranslator
    {
        public bool IsExtractionSafe => true;   // value data only

        public BitMask512 GetConsumedComponentsMask()
        {
            var mask = new BitMask512();
            int id = ComponentTypeRegistry.GetId(typeof(VariantForms));
            mask.SetBit(id >= 0 ? id : GlobalComponentIds.VariantForms);
            return mask;
        }

        public bool CanTranslate(EntityRepository repo, Entity entity) => repo.HasManagedComponent<VariantForms>(entity);

        public Dictionary<string, object> Extract(EntityRepository repo, Entity entity, IGuidResolver guidResolver)
        {
            var vf = ((ISimulationView)repo).GetManagedComponentRO<VariantForms>(entity);
            var output = new Dictionary<string, object>();
            if (vf.Presence is double p) output[ScenarioVariants.PresenceKey] = JsonValue.Create(p)!;
            if (vf.PresenceWith != null) output[ScenarioVariants.PresenceWithKey] = JsonValue.Create(vf.PresenceWith)!;   // ⭐ CE-11071
            if (vf.PickJson != null && JsonNode.Parse(vf.PickJson) is JsonObject pick) output[ScenarioVariants.PickKey] = pick;   // ⭐ CE-2511 — as authored
            if (vf.PositionsJson != null && JsonNode.Parse(vf.PositionsJson) is JsonArray places && places.Count > 0)
            {
                if (repo.IsComponentTypeRegistered<SimTransform>() && repo.HasComponent<SimTransform>(entity))
                {
                    var at = repo.GetComponent<SimTransform>(entity).Position;
                    var here = new JsonArray(at.X, at.Y, at.Z);
                    int i = vf.PositionChosen >= 0 && vf.PositionChosen < places.Count ? vf.PositionChosen : 0;
                    if (places[i] is JsonObject entry)
                    {
                        string key = "at";
                        foreach (var (k, _) in entry) if (string.Equals(k, "at", System.StringComparison.OrdinalIgnoreCase)) key = k;
                        entry[key] = here;
                    }
                    else places[i] = here;
                }
                output[ScenarioVariants.PositionsKey] = places;
            }
            return output;
        }

        public void Inject(EntityRepository repo, Entity entity, Dictionary<string, object> scenarioData, IGuidResolver guidResolver)
        {
            if (!scenarioData.TryGetValue(VariantForms.ComponentName, out var raw) || raw is not JsonObject obj) return;
            repo.RegisterManagedComponent<VariantForms>();   // idempotent — a staging repo may not have it yet
            repo.SetManagedComponent(entity, VariantForms.FromJson(obj));
        }

        public IEnumerable<string> GetOutputDomKeys() => new[] { VariantForms.ComponentName, ScenarioVariants.PresenceKey, ScenarioVariants.PositionsKey, ScenarioVariants.PickKey };
    }
}
