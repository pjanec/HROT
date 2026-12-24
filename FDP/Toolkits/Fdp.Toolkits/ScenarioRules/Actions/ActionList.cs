using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Text.Json.Nodes;
using Fbt;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;

namespace Fdp.Toolkit.ScenarioRules.Actions
{
    /// <summary>One step of a list: the action's name and its JSON args.</summary>
    public sealed record StepSpec(string Act, string ArgsJson);

    /// <summary>
    /// ⭐ SR-94 / SR-160 — a step of a trigger's <c>do</c> list AS A TYPED NODE of the params contract: <c>{ "act", "args", "bind"? }</c>.
    /// It is a <see cref="Fdp.Toolkit.Scenario.BindableNode"/>, so the ONE binder (<c>ParamBinder</c>) reaches it with no step-specific code: a
    /// <c>Bind</c> key is a property of the step or a dotted path into its args (<c>"args.text": "msg"</c>). The JSON form is the old one; a step's
    /// nested <c>"params"</c> stays INSIDE <c>args</c> (<see cref="ActionList.ExtractParams"/> lifts it at assignment). Immutable (init-only).
    /// </summary>
    public sealed class ActionStep : Fdp.Toolkit.Scenario.BindableNode
    {
        [System.Text.Json.Serialization.JsonPropertyName("act")] public string Act { get; init; } = "";
        [System.Text.Json.Serialization.JsonPropertyName("args")] [Fdp.Toolkit.Replication.ArgsTypedBy(typeof(ActionStepArgsType))] public JsonObject? Args { get; init; }

        /// <summary>The list as the JSON string the runtime keeps (<see cref="ActionList.Get"/> parses it): ONE serialisation, the params contract's own.</summary>
        public static string ToJson(System.Collections.Generic.IEnumerable<ActionStep>? steps)
            => steps == null ? "[]" : System.Text.Json.JsonSerializer.Serialize(steps, Fdp.Toolkit.Behavior.BehaviorParams.JsonOptions);
    }

    /// <summary>⭐ CE-4163 — a step list refused at assignment: names the step index and its action.</summary>
    public sealed class ActionListException : InvalidOperationException
    {
        public int Step { get; }
        public string? Act { get; }
        public ActionListException(int step, string? act, string message, Exception? inner = null)
            : base($"step {step}{(act == null ? "" : $" ('{act}')")}: {message}", inner) { Step = step; Act = act; }
    }

    /// <summary>
    /// ⭐ rules S2-d (SR-93, SR-97) — a step list: a JSON array of <c>{ "act": "...", "args": {...} }</c>, parsed ONCE per distinct JSON string
    /// (the strings are immutable record items of <see cref="ActionArgs"/>), and validated at ASSIGNMENT (CE-4163).
    /// </summary>
    public static class ActionList
    {
        private static readonly ConcurrentDictionary<string, StepSpec[]> Cache = new();

        /// <summary>The parsed steps (cached). ⛔ A malformed list throws <see cref="ActionListException"/> naming the step.</summary>
        public static StepSpec[] Get(string json) => Cache.GetOrAdd(json, Parse);

        private static StepSpec[] Parse(string json)
        {
            JsonNode? root;
            try { root = JsonNode.Parse(json); }
            catch (System.Text.Json.JsonException ex) { throw new ActionListException(0, null, "the list is not valid JSON: " + ex.Message, ex); }
            var arr = root as JsonArray ?? throw new ActionListException(0, null, "a step list must be a JSON array");
            var steps = new StepSpec[arr.Count];
            for (int i = 0; i < steps.Length; i++)
            {
                var o = arr[i] as JsonObject ?? throw new ActionListException(i, null, "a step must be an object { \"act\", \"args\" }");
                string act = o["act"] is JsonValue v && v.TryGetValue<string>(out var s) && !string.IsNullOrWhiteSpace(s)
                    ? s : throw new ActionListException(i, null, "a step needs a string 'act'");
                steps[i] = new StepSpec(act, o["args"]?.ToJsonString() ?? "{}");
            }
            return steps;
        }

        /// <summary>
        /// ⭐ rules S2 ⑨ (SR-97) — ASSIGNMENT-time lift of a step's nested <c>"params"</c> (any JSON object / string): it is taken OUT of the step's args and
        /// returned as an extra string for the caller's <see cref="ActionArgs.Items"/>, and the step's <c>ArgsRef</c> is seeded with that item's index
        /// (<paramref name="firstItem"/> + its position). Generic: any action whose params struct has an <c>int ArgsRef</c> gets it (<see cref="StepRunner.TakesArgsRef"/>);
        /// an action without one refuses <c>params</c> by name. A list with no <c>params</c> comes back UNCHANGED (same string instance — the parse cache keys on it).
        /// ⛔ Throws <see cref="ActionListException"/> naming the step.
        /// </summary>
        public static (string Json, string[] Extras) ExtractParams(string doJson, int firstItem)
        {
            JsonNode? root;
            try { root = JsonNode.Parse(doJson); }
            catch (System.Text.Json.JsonException ex) { throw new ActionListException(0, null, "the list is not valid JSON: " + ex.Message, ex); }
            var arr = root as JsonArray ?? throw new ActionListException(0, null, "a step list must be a JSON array");
            var extras = new System.Collections.Generic.List<string>();
            for (int i = 0; i < arr.Count; i++)
            {
                if (arr[i] is not JsonObject step || step["args"] is not JsonObject args) continue;
                string? key = args.Select(kv => kv.Key).FirstOrDefault(k => string.Equals(k, "params", StringComparison.OrdinalIgnoreCase));
                if (key == null) continue;
                string? act = step["act"] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
                if (act != null)
                {
                    StepRunner? runner = null;
                    try { runner = ActionCatalogue.RunnerFor(act); } catch (InvalidOperationException) { /* Validate names the unknown act */ }
                    if (runner != null && !runner.TakesArgsRef)
                        throw new ActionListException(i, act, $"'{act}' takes no nested \"params\" (its params have no int ArgsRef)");
                }
                string? refKey = args.Select(kv => kv.Key).FirstOrDefault(k => string.Equals(k, "ArgsRef", StringComparison.OrdinalIgnoreCase));
                // ⭐ CE-6612 (ui) — an ArgsRef of -1 is the params struct's own "none" (what a form writes by default): beside "params" it names nothing, so it is dropped,
                //   not a conflict (⛔ a scenario saved with one was REFUSED at load). A real item index (>= 0) beside "params" is still ambiguous ⇒ refused.
                if (refKey != null)
                {
                    if (args[refKey] is JsonValue rv && rv.TryGetValue<int>(out int r) && r < 0) args.Remove(refKey);
                    else throw new ActionListException(i, act, "a step gives either \"params\" or an ArgsRef, not both");
                }
                var value = args[key];
                string text = value is JsonValue jv && jv.TryGetValue<string>(out var str) ? str : value?.ToJsonString() ?? "{}";
                args.Remove(key);
                args["ArgsRef"] = firstItem + extras.Count;
                extras.Add(text);
            }
            return extras.Count == 0 ? (doJson, Array.Empty<string>()) : (arr.ToJsonString(), extras.ToArray());
        }

        /// <summary>
        /// ⭐ CE-4163 — checks a <c>do</c> list WITHOUT running anything: every step's action exists and can run as a step (no <c>Entity</c> param),
        /// and its args read STRICTLY into the action's params (an unknown property is an error). ⛔ Throws <see cref="ActionListException"/> naming the
        /// step index and act. Called when a trigger is ASSIGNED — never "at first use", when step 0 may already have run.
        /// </summary>
        public static StepSpec[] Validate(string doJson)
        {
            var steps = Get(doJson);
            for (int i = 0; i < steps.Length; i++)
            {
                StepRunner runner;
                try { runner = ActionCatalogue.RunnerFor(steps[i].Act); }
                catch (InvalidOperationException ex) { throw new ActionListException(i, steps[i].Act, ex.Message, ex); }
                try { runner.CheckArgs(steps[i].ArgsJson); }
                catch (Exception ex) when (ex is FormatException or System.Text.Json.JsonException or InvalidOperationException or NotSupportedException)
                { throw new ActionListException(i, steps[i].Act, ex.Message, ex); }
            }
            return steps;
        }
    }

    /// <summary>⭐ <c>RunActions</c>' own params: which list of the entity's <see cref="ActionArgs"/>, and the nesting depth (the step-slot salt).</summary>
    public struct RunActionsParams { public int ListRef; public int Depth; }

    /// <summary>⭐ <c>RunActions</c>' working state: the current step, and where it failed.</summary>
    public struct RunActionsState { public int Index; public int Failed; public int FailedStep; }

    /// <summary>
    /// ⭐ rules S2-d (SR-98) — the list runner AS a shared action, so any BTree / HSM / trigger runs "do these things in order" as one node.
    /// </summary>
    public static class ScenarioActions
    {
        /// <summary>
        /// Ticks the current step of <c>ActionArgs.Items[ListRef]</c>: Running → stay; Success → detach its slot, start the next step IN THE SAME
        /// TICK; all done → Success; Failure → detach, stop, stamp <see cref="ActionFailure.Step"/>. Step slots are keyed by <see cref="StepRunner.SlotKey"/>
        /// of <see cref="RunActionsParams.Depth"/> — a list run from inside a step uses depth + 1 and cannot collide (CE-4161).
        /// </summary>
        [SharedAiAction]
        public static NodeStatus RunActions(ref RunActionsParams p, ref RunActionsState s, Entity self, EntityRepository world)
        {
            if (s.Failed != 0) return NodeStatus.Failure;
            var items = ((ISimulationView)world).GetManagedComponentRO<ActionArgs>(self).Items;
            if ((uint)p.ListRef >= (uint)items.Count)
                throw new InvalidOperationException($"RunActions: ListRef {p.ListRef} is outside the entity's ActionArgs ({items.Count} items)");
            var steps = ActionList.Get(items[p.ListRef]);
            int slot = StepRunner.SlotKey(p.Depth);
            while (true)
            {
                if (s.Index >= steps.Length) return NodeStatus.Success;
                var step = steps[s.Index];
                var runner = ActionCatalogue.RunnerFor(step.Act);
                var st = runner.Tick(world, self, slot, step.ArgsJson);
                if (st == NodeStatus.Running) return NodeStatus.Running;
                runner.Detach(world, self, slot);
                if (st == NodeStatus.Success) { s.Index++; continue; }
                s.Failed = 1; s.FailedStep = s.Index;
                ActionFailure.Stamp(world, self, s.Index, step.Act);
                return NodeStatus.Failure;
            }
        }
    }

    /// <summary>⭐ CE-4769 (DESIGN_Scenario_Macros §18) — types a step's free <c>args</c> by its <c>act</c>: the catalogue's <see cref="ActionEntry.ParamsType"/>. An unknown or AMBIGUOUS act ⇒ null (the step's own validation names it).</summary>
    public sealed class ActionStepArgsType : Fdp.Toolkit.Replication.IArgsType
    {
        public System.Type? Of(System.Text.Json.Nodes.JsonObject owner) =>
            owner["act"] is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<string>(out var act) ? ForAct(act) : null;

        public System.Type? Of(object owner) => owner is ActionStep s ? ForAct(s.Act) : null;

        private static System.Type? ForAct(string? act)
        {
            if (string.IsNullOrEmpty(act)) return null;
            try { return ActionCatalogue.TryGet(act, out var e) ? e.ParamsType : null; }
            catch (System.InvalidOperationException) { return null; }   // an ambiguous short name
        }
    }
}