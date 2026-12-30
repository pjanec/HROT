using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using Fbt;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Presentation.Editing;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.ReplayBrowser.Search;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.ScenarioRules;
using Fdp.Toolkit.ScenarioRules.Actions;
using Hrot.Map.Definitions.Behavior;
using Hrot.Presentation.Behavior;
using Hrot.Presentation.Edits;
using Hrot.UI.Common.Rules;
using StructEdit.Core;
using Xunit;

namespace Hrot.Presentation.Tests.Rules;

/// <summary>A catalogue action no trigger step can run (its params hold an <c>Entity</c>, CE-4162): the picker must list it DISABLED with its reason.</summary>
public struct R5bRefusedParams { public Entity Who; }
public struct R5bNoState { }
public static class R5bActions
{
    [SharedAiAction]
    public static NodeStatus R5bRefused(ref R5bRefusedParams p, ref R5bNoState s, Entity self, EntityRepository world) => NodeStatus.Success;
}

/// <summary>
/// ⭐⭐ CE-4220 (rules view R5b; docs/DESIGN_Rules_View_UI.md §7 RE-4 · RE-7 live · RE-3 live) — the do list's edits and what they serialise to, the standard leaves (the step list, the <c>Type</c> field), LIVE Apply
/// (<c>RuleCommands.Edit</c>: complete params, origin Operator, pending while Acting, the refusal shown, a kind with no keeper read-only, never in the scenario's undo history) and the Live strip (matched by label).
/// </summary>
public sealed class RuleEditorR5bTests : IDisposable
{
    private readonly EntityRepository _world = new();
    private readonly EditHistory _history = new();
    private readonly List<RuleJournalEntry> _journal = new();
    private readonly List<(string Json, int Origin)> _written = new();
    private readonly List<bool> _liveValues = new();
    private int _writeSeq;

    private const string TriggerJson = """{"common":{"title":"Counter-attack","subject":{"NetworkId":900}},"cooldown":10,"do":[{"act":"Message","args":{"Text":"hello"}},{"act":"Message","args":{"Text":"second"}}]}""";

    public RuleEditorR5bTests()
    {
        _ = typeof(Hrot.AI.Behaviors.Brains.Objectives.ObjectiveStateKeepers).Assembly;   // the shipped actions (Message …) are in the catalogue's scan
        ActionCatalogue.Discover(typeof(R5bActions).Assembly);
        _world.RegisterComponent<NetworkIdentity>();
        _world.RegisterComponent<ObjectiveStatus>();
        _world.RegisterComponent<ObjectiveLinks>();
        _world.RegisterComponent<RuleLeaves>();
        _world.RegisterManagedComponent<BehaviorStartRecord>();
    }

    public void Dispose() => _world.Dispose();

    private Entity Rule(int id, string kind, string json, ObjectiveRole role = ObjectiveRole.Trigger, TriggerState trig = TriggerState.Armed, byte cur = 0, byte count = 0, string reason = "")
    {
        var e = _world.CreateEntity();
        _world.AddComponent(e, new NetworkIdentity(id));
        _world.SetManagedComponent(e, new BehaviorStartRecord { BehaviorName = kind, JsonParams = json, InstanceId = 1 });
        _world.AddComponent(e, new ObjectiveStatus { Role = role, State = ObjectiveState.Active, Title = new FixedString64("Counter-attack"), TriggerState = trig, StepCur = cur, StepCount = count, Reason = new FixedString64(reason) });
        _world.AddComponent(e, new ObjectiveLinks());
        return e;
    }

    private static string? EditRefusal(string kind) => kind == BehaviorNames.Trigger ? null : "not editable live, restart the rule";

    private RuleDetails Live(bool withLive = true)
    {
        var svc = new RuleEditorServices(() => ComponentEditServices.CreateBuilder().Build(), () => null, (_, _, _) => true, _history, _ => _journal.ToList(),
            Live: withLive ? new RuleLiveServices(EditRefusal, on => _liveValues.Add(on)) : null);
        var d = new RuleDetails(svc, () => _world, () => null, _ => { }, (_, _) => { });
        d.LiveWriter = Write;
        return d;
    }

    private Guid _request;
    private void Outcome(Fdp.Toolkit.Replication.Edits.EditStatus status, string? reason = null)
        => Fdp.Toolkit.Replication.Edits.EditOutcomeLog.Of(_world).Add(Fdp.Toolkit.Replication.Edits.EditOutcome.Create(_request, 20, status, reason, 1, 12d, fromNetwork: false));

    private Fdp.Toolkit.Replication.Patching.EntityWriteRoute Write(EntityRepository w, Entity e, string json, int origin, ref int last, out int seq, out Guid requestId)
    {
        seq = ++last; _written.Add((json, origin)); requestId = _request = Guid.NewGuid();
        return Fdp.Toolkit.Replication.Patching.EntityWriteRoute.Direct;
    }

    private RuleRow RowOf(int id) => RulesModel.Build(_world, new RulesOptions(), null, 10).Find(id)!;

    // ── the do list's edits → the JSON the runtime parses ─────────────────────────────────────────────────────────────

    /// <summary>
    /// RE-4: add / reorder / remove each build a NEW list, and the list serialises to exactly what <c>ActionList.Get</c> parses (order and acts) and <c>ActionList.Validate</c> accepts.
    /// ✅ Red-proof: <c>Moved</c> moving the step the wrong way ⇒ the parsed order differs ⇒ red.
    /// </summary>
    [Fact]
    public void TheDoList_AddReorderRemove_SerialiseToWhatTheRuntimeParses()
    {
        var message = ActionCatalogue.All.Single(a => a.ShortName == "Message");
        var list = new List<ActionStep> { new() { Act = "Message", Args = new JsonObject { ["Text"] = "one" } } };
        list = ActionListEdit.Added(list, message);                                                       // + Add step ⇒ a second Message with empty args
        list = ActionListEdit.WithArgs(list, 1, new JsonObject { ["Text"] = "two" });
        var wait = ActionCatalogue.All.First(a => a.Refusal == null && a.ShortName != "Message");
        list = ActionListEdit.Added(list, wait);
        Assert.Equal(new[] { "Message", "Message", ActionListEdit.ActName(wait) }, ActionList.Get(ActionStep.ToJson(list)).Select(s => s.Act));

        var moved = ActionListEdit.Moved(list, 2, -1);                                                    // the third up one
        Assert.Equal(new[] { "Message", ActionListEdit.ActName(wait), "Message" }, ActionList.Get(ActionStep.ToJson(moved)).Select(s => s.Act));
        Assert.Equal(new[] { "one", "two" }, ActionList.Get(ActionStep.ToJson(moved)).Where(s => s.Act == "Message").Select(s => (string)JsonNode.Parse(s.ArgsJson)!["Text"]!));   // the args travelled with their step
        Assert.Equal(list.Count, ActionListEdit.Moved(list, 0, -1).Count);                                // the ends do not move
        Assert.Equal("Message", ActionListEdit.Moved(list, 0, -1)[0].Act);

        var removed = ActionListEdit.Removed(moved, 1);
        Assert.Equal(new[] { "Message", "Message" }, ActionList.Get(ActionStep.ToJson(removed)).Select(s => s.Act));
        Assert.NotSame(list, removed);                                                                    // a new list each time (an ActionStep is immutable)
        Assert.Equal(3, list.Count);

        // a Message step with real args passes the runtime's own strict check
        var ok = new List<ActionStep> { new() { Act = "Message", Args = new JsonObject { ["Text"] = "hello" } } };
        Assert.Single(ActionList.Validate(ActionStep.ToJson(ok)));
    }

    /// <summary>RE-4: a step's args are a params document of the action's ParamsType: the form's JSON, laid over the original args, keeps a key the type does not know (a nested <c>params</c>) and reads back strictly.</summary>
    [Fact]
    public void AStepsArgs_RoundTripThroughItsParamsType_AndKeepAnUnknownKey()
    {
        var message = ActionCatalogue.All.Single(a => a.ShortName == "Message");
        var service = ComponentEditServices.CreateBuilder().Build();
        using var session = BehaviorParamsForm.Open(service, message.ParamsType, """{"Text":"hello","Seconds":7}""");
        string form = BehaviorParamsForm.CommitToJson(session, message.ParamsType);
        Assert.Contains("hello", form);
        var merged = ActionListEdit.MergeArgs(new JsonObject { ["Text"] = "old", ["Extra"] = 5 }, form);
        Assert.Equal("hello", (string?)merged["Text"]);
        Assert.Equal(5, (int?)merged["Extra"]);                                                           // never silently dropped
        Assert.Equal(7f, (float?)merged["Seconds"]);
        // the params type reads the serialised args back (the runtime's strict check, minus the unknown key)
        merged.Remove("Extra");
        ActionCatalogue.RunnerFor("Message").CheckArgs(merged.ToJsonString());
    }

    /// <summary>RE-4: the ONE picker lists the catalogue (ShortName, full name as the detail); an action a trigger step cannot run is listed DISABLED with the reason.</summary>
    [Fact]
    public void ThePickerRows_ListTheCatalogue_AndARefusedActionIsDisabledWithItsReason()
    {
        var rows = ActionListEdit.PickerEntries();
        Assert.Equal(ActionCatalogue.All.Count, rows.Count);
        var message = rows.Single(r => r.Name == "Message");
        Assert.True(message.IsEnabled);
        Assert.Contains("ScenarioVerbs.Message", message.Description);                                    // the full name is the detail
        var refused = rows.Single(r => r.Name == "R5bRefused");
        Assert.False(refused.IsEnabled);
        Assert.Contains("Entity field", refused.Description);                                             // …and says why
        Assert.Equal("rules.add-step", ActionListEdit.Request().ContextKey);
        Assert.Equal(rows.Count, ActionListEdit.Request().ItemsProvider().Count());
    }

    // ── the standard leaves ────────────────────────────────────────────────────────────────────────────────

    /// <summary>The standard services give the do list ONE leaf (a Custom node holding the whole list) and a `Type` field a Custom leaf — not a container drawn as "RuntimeType" with an empty combo. ✅ Red-proof: the `Type` registration dropped ⇒ red.</summary>
    [Fact]
    public void TheStandardServices_GiveTheDoListAndATypeFieldTheirLeaves()
    {
        var svc = ComponentEditServices.CreateBuilder().Build();
        EditNode? Find(EditNode n, string name) => n.Name == name ? n : n.Children.Select(c => Find(c, name)).FirstOrDefault(x => x != null);
        var dto = new TriggerParamsJsonDto { Do = new List<ActionStep> { new() { Act = "Message" } } };
        using (var s = svc.Open(dto, typeof(TriggerParamsJsonDto), null))
        {
            var d = Find(s.Document.Root, "Do")!;
            Assert.Equal((EditNodeKind.Custom, typeof(List<ActionStep>)), (d.Kind, d.ClrType));
            Assert.Empty(d.Children);                                                                      // one leaf, not a row per step
        }
        var pm = new PropertyMatchDto { ComponentType = typeof(ObjectiveStatus), PropertyPath = "State", Predicate = new NumericPredicateDto() };
        using (var s = svc.Open(pm, typeof(PropertyMatchDto), null))
            Assert.Equal(EditNodeKind.Custom, Find(s.Document.Root, "ComponentType")!.Kind);
    }

    // ── RE-7 live: Apply ───────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// A LIVE trigger is editable (its kind has a keeper) and Apply writes the COMPLETE params through <c>RuleCommands.Edit</c> as an Operator, pushes NOTHING to the scenario's undo history, and shows "sent" until the owner answers.
    /// ✅ Red-proof: the origin sent as Superior (not Operator) ⇒ red.
    /// </summary>
    [Fact]
    public void LiveApply_WritesTheCompleteParams_AsAnOperator_AndNeverTouchesTheScenariosUndo()
    {
        var e = Rule(20, "Trigger", TriggerJson);
        var d = Live(); var row = RowOf(20);
        d.Prepare(row, 10);
        Assert.True(d.Probe.Editable);
        string edited = TriggerJson.Replace("\"cooldown\":10", "\"cooldown\":25");
        d.StagePending(edited); d.Prepare(row, 10);
        Assert.True(d.Probe.Dirty);
        Assert.True(d.Apply(row));
        Assert.Equal((edited, (int)BehaviorOrigin.Operator), _written.Single());                          // complete JSON, origin Operator
        Assert.Equal(0, _history.Count);                                                                  // a live edit is this run only
        d.Prepare(row, 11);
        Assert.Equal("sent - waiting for the owner", d.Probe.LiveEdit);
    }

    /// <summary>A trigger that is ACTING holds the edit until its list ends: the editor shows "pending (acting)" from its own Seq until the journal says applied — then "applied — the rule's state is kept".</summary>
    [Fact]
    public void LiveApply_OnAnActingTrigger_IsPending_UntilTheJournalShowsApplied()
    {
        Rule(20, "Trigger", TriggerJson, trig: TriggerState.Acting, cur: 2, count: 3);
        var d = Live(); var row = RowOf(20);
        d.Prepare(row, 10); d.StagePending(TriggerJson.Replace("\"cooldown\":10", "\"cooldown\":25")); d.Prepare(row, 10);
        Assert.True(d.Apply(row));
        d.Prepare(row, 11);
        Assert.StartsWith("sent - waiting", d.Probe.LiveEdit);                                            // nothing heard yet
        Outcome(Fdp.Toolkit.Replication.Edits.EditStatus.Pending);
        d.Prepare(row, 12);
        Assert.StartsWith("pending (acting)", d.Probe.LiveEdit);                                          // the owner holds it until the do list ends
        Outcome(Fdp.Toolkit.Replication.Edits.EditStatus.Applied);
        d.Prepare(row, 13);
        Assert.StartsWith("applied", d.Probe.LiveEdit);
        Assert.Contains("this run only", d.Probe.LiveEdit);
    }

    /// <summary>
    /// ⭐ CE-2380 part 2 (RE-7, ⑤) — a refusal shows the owner's WHOLE reason (the status <c>Reason</c> is cut to 55 characters; the OUTCOME is not), read from the edit-outcome log by the request id; no outcome for 5 s ⇒ "the owner did not answer".
    /// ✅ Red-proof: the reason cut to 55 characters ⇒ the full-text assertion fails; the 5 s branch removed ⇒ the last one fails.
    /// </summary>
    [Fact]
    public void LiveApply_Refused_ShowsTheWholeReason_AndNoAnswerSaysSo()
    {
        var e = Rule(20, "Trigger", TriggerJson);
        var d = Live(); var row = RowOf(20);
        var clock = new DateTime(2026, 11, 4, 12, 0, 0, DateTimeKind.Utc); d.Now = () => clock;
        d.Prepare(row, 10); d.StagePending(TriggerJson.Replace("\"cooldown\":10", "\"cooldown\":-1")); d.Prepare(row, 10);
        Assert.True(d.Apply(row));
        Outcome(Fdp.Toolkit.Replication.Edits.EditStatus.Pending);
        d.Prepare(RowOf(20), 11);
        Assert.StartsWith("sent - the owner is judging", d.Probe.LiveEdit);
        string whole = "edit refused: do step 2 'Teleport': unknown action 'Teleport' (not in the catalogue) - cooldown must be >= 0 and a number, got -1";
        Outcome(Fdp.Toolkit.Replication.Edits.EditStatus.Refused, whole);
        d.Prepare(RowOf(20), 12);
        Assert.Equal("refused - " + whole, d.Probe.LiveEdit);                                             // > 55 characters, whole

        // no outcome at all: waits, then says the owner did not answer
        var d2 = Live(); d2.Now = () => clock;
        d2.Prepare(row, 10); d2.StagePending(TriggerJson.Replace("\"cooldown\":10", "\"cooldown\":25")); d2.Prepare(row, 10);
        Assert.True(d2.Apply(row));
        clock += RuleDetails.OwnerAnswerWait - TimeSpan.FromSeconds(1); d2.Prepare(RowOf(20), 11);
        Assert.StartsWith("sent - waiting", d2.Probe.LiveEdit);
        clock += TimeSpan.FromSeconds(2); d2.Prepare(RowOf(20), 12);
        Assert.Equal("the owner did not answer", d2.Probe.LiveEdit);
    }

    /// <summary>
    /// ⭐ CE-2380 part 2 (RV-5) — a refused Fire / Disarm / Re-arm / Reset says why in the owner's WHOLE words, read by the request id the control write returned; a Pending one says nothing yet; an Applied one reads done.
    /// ✅ Red-proof: the Refused branch of <c>PollControl</c> not copying <c>o.Reason</c> ⇒ red.
    /// </summary>
    [Fact]
    public void AControlRequest_ShowsTheOwnersWholeRefusal()
    {
        var window = new Hrot.Presentation.Windows.RulesWindow(() => _world, () => null, null, "t_ctl", "Scenario", System.Numerics.Vector4.One, _ => { }, _ => { }, now: () => 5d);
        _request = Guid.NewGuid();
        window.ExpectControl(_request, "Fire");
        Outcome(Fdp.Toolkit.Replication.Edits.EditStatus.Pending);
        window.PollControl();
        Assert.Null(window.Message);                                                                      // still judging: nothing to say
        string whole = "cannot fire: the trigger is Disarmed - re-arm it first, or it is waiting out its cooldown of 600 s";
        Outcome(Fdp.Toolkit.Replication.Edits.EditStatus.Refused, whole);
        window.PollControl();
        Assert.Equal("Fire: refused - " + whole, window.Message);
    }

    /// <summary>A kind the owner cannot re-parameterise (no state keeper) is READ-ONLY up front, with the owner's own wording; Apply writes nothing. A host with no live services keeps every running rule read-only.</summary>
    [Fact]
    public void ANonEditableKind_IsReadOnlyLive_WithTheReason_AndNothingIsWritten()
    {
        Rule(30, "NoHarm", """{"common":{"title":"No harm"}}""", ObjectiveRole.Objective);
        var d = Live(); var row = RowOf(30);
        d.Prepare(row, 10);
        Assert.False(d.Probe.Editable);
        Assert.Equal("not editable live, restart the rule", d.Probe.ReadOnlyReason);
        d.StagePending("""{"common":{"title":"x"}}""");
        Assert.False(d.Apply(row));
        Assert.Empty(_written);
        Rule(20, "Trigger", TriggerJson);
        Assert.Equal(RuleDetails.LiveReadOnly, Live(withLive: false).ReadOnlyReason(RowOf(20)));
    }

    // ── RE-3 live: the strip ────────────────────────────────────────────────────────────────────────────────

    /// <summary>The owner's <c>RuleLeaves</c> (431) are read, and laid over the form's own leaves BY LABEL (the label the owner stamped, from the same flattening): a matched leaf carries its value, an unmatched form leaf says "not sampled", a sampled leaf the form lacks is flagged.</summary>
    [Fact]
    public void TheLiveStrip_MatchesTheOwnersSamples_ToTheFormsLeaves_ByLabel()
    {
        var e = Rule(20, "Trigger", TriggerJson);
        var pm = new PropertyMatchDto { ComponentType = typeof(ObjectiveStatus), PropertyPath = "State", Operator = SearchOperator.Equals, Predicate = new NumericPredicateDto() };
        var when = new CompoundPredicateDto { Conditions = { pm, new ScenarioTimePredicateDto() } };
        string a = RuleLeafPlan.LabelOf(pm);                                                              // "ObjectiveStatus.State"
        _world.AddComponent(e, new RuleLeaves());
        ref var leaves = ref _world.GetComponentRW<RuleLeaves>(e);
        leaves.Count = 2;
        leaves.Leaves[0] = new RuleLeaf { Label = new FixedString32(a), Value = 1, Measured = 2f };
        leaves.Leaves[1] = new RuleLeaf { Label = new FixedString32("Count Gone"), Value = 0, Measured = 3f };   // the owner still runs a leaf the form no longer has

        var live = LiveLeafOverlay.Read(_world, e);
        Assert.Equal(new[] { a, "Count Gone" }, live.Select(l => l.Label));
        var rows = LiveLeafOverlay.Match(live, when);
        Assert.Equal(new[] { (a, true, true, true), ("ScenarioTime", false, false, true), ("Count Gone", true, false, false) },
                     rows.Select(r => (r.Label, r.Sampled, r.Holds, r.InForm)));
        Assert.Equal(2f, rows[0].Measured);
        Assert.Empty(LiveLeafOverlay.Read(_world, _world.CreateEntity()));                                // no component ⇒ nothing, not a throw
    }

    /// <summary>Found LIVE: the owner's label is a FixedString32, so an OnEntity leaf (the target's authored ref + the inner leaf) arrives CUT — the strip matches on the cut form; two leaves sharing it pair in order.</summary>
    [Fact]
    public void TheLiveStrip_MatchesALongLabelThatTheOwnerCut()
    {
        var pm = new PropertyMatchDto { ComponentType = typeof(ObjectiveStatus), PropertyPath = "AVeryLongPropertyPathThatCannotFit" };
        string full = RuleLeafPlan.LabelOf(pm);
        Assert.True(full.Length > 32);
        string cut = new FixedString32(full).ToString();
        Assert.True(cut.Length < full.Length);
        var when = new CompoundPredicateDto { Conditions = { pm, pm } };
        var rows = LiveLeafOverlay.Match(new[] { new LiveLeaf(cut, true, 1f), new LiveLeaf(cut, false, 2f) }, when);
        Assert.Equal(new[] { (true, 1f), (true, 2f) }, rows.Select(r => (r.Sampled && r.InForm, r.Measured)));
        Assert.Equal(new[] { full, full }, rows.Select(r => r.Label));                                    // the strip shows the full label
    }

    /// <summary>RuleLeafPlan's flattening is ONE function (compound descended, every other predicate a leaf, at most eight) shared by the owner's plan and this strip.</summary>
    [Fact]
    public void TheLeavesOf_AWhen_AreFlattenedThroughCompoundsOnly_AtMostEight()
    {
        var many = new CompoundPredicateDto();
        for (int i = 0; i < 10; i++) many.Conditions.Add(new ScenarioTimePredicateDto());
        var leaves = RuleLeafPlan.LeavesOf(new CompoundPredicateDto { Conditions = { many, new NumericPredicateDto() } }, out bool truncated);
        Assert.Equal(RuleLeafPlan.MaxLeaves, leaves.Count);
        Assert.True(truncated);
        Assert.Empty(RuleLeafPlan.LeavesOf(null, out _));
    }
    // ═══════════════════════ ⭐ CE-4307 (RX5, docs/UX/DESIGN_Rule_Editor_UX.md §2.4, rule-list-visual.svg) — actions as sentences; Order by order kind ═══════════════════════

    private static ActionStep Step(string act, string args) => new() { Act = act, Args = (JsonObject)JsonNode.Parse(args)! };

    /// <summary>⭐ CE-4307 — each catalogue verb reads as words (the ONE renderer the List line and the Do tab share): verb words are grammar, the rest content.
    /// ✅ Red-proof: the switch's <c>"Message"</c> arm removed ⇒ the step reads "Message" alone ⇒ red.</summary>
    [Fact]
    public void ADoStep_ReadsAsASentence_GrammarAndContentApart()
    {
        Assert.Equal("Message everyone: \"Phase 2\"", ActionSentence.Of(Step("Message", """{"Text":"Phase 2"}"""), null));
        Assert.Equal("Bring in red-qrf at @Drop", ActionSentence.Of(Step("InsertMacro", """{"macro":"forces/red-qrf","at":"@Drop"}"""), null));
        Assert.Equal("End the exercise — Friend wins", ActionSentence.Of(Step("EndExercise", """{"reason":"held","winner":"Friend"}"""), null));
        Assert.Equal("End the exercise — a draw", ActionSentence.Of(Step("EndExercise", """{"winner":"Draw"}"""), null));
        Assert.Equal("Raise a Casevac call ×4 to (nobody)", ActionSentence.Of(Step("RaiseRequest", """{"kind":"Casevac","count":4}"""), null));
        Assert.Equal("Take 1 from @Blue_tickets", ActionSentence.Of(Step("AddToCounter", """{"target":"@Blue_tickets","amount":-1}"""), null));
        Assert.Equal("Order @Alpha to (no order yet)", ActionSentence.Of(Step("Order", """{"target":"@Alpha"}"""), null));
        var segs = ActionSentence.Parts(Step("Message", """{"Text":"go"}"""), null);
        Assert.True(segs[0].Grammar); Assert.Equal("Message ", segs[0].Text);
        Assert.Contains(segs, x => !x.Grammar && x.Text == "\"go\"");
        Assert.Equal("Begin @Phase_2", ActionSentence.Of(Step("BeginPhase", """{"target":"@Phase_2"}"""), null));
        Assert.Equal("Unknown verb", ActionSentence.Of(Step("UnknownVerb", "{}"), null));   // an act the table does not know: its humanised name
    }

    /// <summary>⭐ CE-4307 — the List line carries each step's sentence after the arrow. ✅ Red-proof: <c>RuleSentence</c> back on <c>Humanize(act)</c> ⇒ red.</summary>
    [Fact]
    public void TheListLine_SaysWhatEachStepDoes()
    {
        const string json = """{"common":{"title":"Push"},"when":{"$type":"ScenarioTime","FromSeconds":60},"do":[{"act":"Message","args":{"Text":"Phase 2"}},{"act":"EndExercise","args":{"winner":"Hostile"}}]}""";
        var (text, incomplete) = RuleSentence.Of("Trigger", json, "Push", false, null);
        Assert.False(incomplete);
        Assert.EndsWith("→ Message everyone: \"Phase 2\", End the exercise — Hostile wins", text);
    }

    /// <summary>⭐ CE-4307 — an Order step is set by ORDER KIND (`Order.&lt;kind&gt;`, the receiver's class picks the behaviour); the other args stay; a behaviour name
    /// (Advanced) has no kind. ✅ Red-proof: <c>WithOrderKind</c> writing the bare kind ⇒ <c>OrderKindOf</c> null ⇒ red.</summary>
    [Fact]
    public void AnOrderStep_IsSetByOrderKind_AndReadsAsOne()
    {
        var kinds = Hrot.Common.Orders.OrderMenu.Orders;
        Assert.NotEmpty(kinds);
        string kind = kinds[0].Name;
        var list = new List<ActionStep> { Step("Order", """{"target":"@Alpha","behavior":"MoveToLocation","params":{"x":1}}""") };
        Assert.Null(ActionListEdit.OrderKindOf(list[0]));                                                       // a behaviour (Advanced): no kind
        var set = ActionListEdit.WithOrderKind(list, 0, kind);
        Assert.Equal(kind, ActionListEdit.OrderKindOf(set[0]));
        Assert.Equal("Order." + kind, (string)set[0].Args!["behavior"]!);
        Assert.Equal(1, (int)set[0].Args!["params"]!["x"]!);                                                     // the other args kept
        Assert.Equal("@Alpha", (string)set[0].Args!["target"]!);
        Assert.Equal($"Order @Alpha to {StructEdit.Core.Attributes.DisplayNames.Humanize(kind)}", ActionSentence.Of(set[0], null));
        Assert.True(ActionListEdit.IsOrder("Order")); Assert.False(ActionListEdit.IsOrder("Message"));
    }

    /// <summary>⭐ CE-6609 (ui; tutorial T13) — an Order step by order KIND carries the kind's own settings (where to move): the kind's settings type is the mission
    /// plan's (<c>OrderMenu</c> Dto), its JSON lands in the step's nested <c>params</c> (what the trigger lifts into the verb's <c>ArgsRef</c>), and changing the KIND
    /// drops the old kind's settings (an Advanced behaviour's carry over, as before). ✅ Red-proof (compiles): <c>WithOrderParams</c> writing under another key ⇒ red.</summary>
    [Fact]
    public void CE6609_AnOrderStepByKind_CarriesTheKindsOwnSettings_AndAnotherKindDropsThem()
    {
        _ = typeof(Hrot.AI.Behaviors.Brains.Objectives.ObjectiveStateKeepers).Assembly;
        var list = new List<ActionStep> { Step("Order", """{"target":"@Alpha"}""") };
        list = ActionListEdit.WithOrderKind(list, 0, "Move");
        var dto = ActionListEdit.OrderParamsTypeOf(list[0]);
        Assert.NotNull(dto);
        Assert.Equal(Hrot.Common.Orders.OrderMenu.Orders.Single(o => o.Name == "Move").Dto, dto);
        var service = ComponentEditServices.CreateBuilder().Build();
        using var session = BehaviorParamsForm.Open(service, dto!, """{"Location":[72,108,0]}""");
        list = ActionListEdit.WithOrderParams(list, 0, BehaviorParamsForm.CommitToJson(session, dto!));
        Assert.Equal(108.0, (double)list[0].Args!["params"]!["Location"]![1]!, 3);                 // the destination is in the step
        Assert.Equal("@Alpha", (string)list[0].Args!["target"]!);                                       // the step's own args kept
        Assert.Equal(108.0, (double)ActionListEdit.WithOrderKind(list, 0, "Move")[0].Args!["params"]!["Location"]![1]!, 3);   // the same kind keeps them
        // ⭐ CE-6612 — the step's own form writes ArgsRef -1 by default; beside "params" it is dropped, and the trigger's assignment lift accepts the step
        var merged = ActionListEdit.WithoutArgsRefBesideParams(ActionListEdit.MergeArgs(list[0].Args, """{"Target":"@Alpha","Behavior":"Order.Move","ArgsRef":-1}"""));
        Assert.DoesNotContain(merged, kv => string.Equals(kv.Key, "ArgsRef", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(list[0].Args!, kv => string.Equals(kv.Key, "ArgsRef", StringComparison.OrdinalIgnoreCase));
        var doJson = new JsonArray(new JsonObject { ["act"] = "Order", ["args"] = merged.DeepClone() }).ToJsonString();
        var (lifted, extras) = Fdp.Toolkit.ScenarioRules.Actions.ActionList.ExtractParams(doJson, 0);
        Assert.Single(extras);
        Assert.Contains("\"ArgsRef\":0", lifted);
        var other = Hrot.Common.Orders.OrderMenu.Orders.First(o => o.Name != "Move").Name;
        Assert.Null(ActionListEdit.WithOrderKind(list, 0, other)[0].Args!["params"]);                 // another kind: the Move settings do not carry over
    }

    /// <summary>⭐ CE-6637 (found walking tutorial T21) — a Bring-in step's <c>Macro</c> (<c>[MacroPathPicker]</c>) is drawn by the macro-path pick, not the plain
    /// FixedString64 text box; a chosen path writes the field, one too long for it writes nothing. 🔴 Red-proof (compiles): the rule not added ⇒ the type's own editor ⇒ red.</summary>
    [Fact]
    public void CE6637_ABringInStepsMacro_IsAPickOverTheMacroLibrary()
    {
        _ = typeof(Hrot.AI.Behaviors.Brains.Objectives.ObjectiveStateKeepers).Assembly;
        var service = ComponentEditServices.CreateBuilder().Build();
        var drawer = new ActionListFieldDrawer(service, new ActionListContext { MacroPaths = () => new[] { "forces/red-qrf" } });
        var entry = ActionListEdit.EntryOf("InsertMacro");
        Assert.NotNull(entry);
        using var session = BehaviorParamsForm.Open(service, entry!.ParamsType, "{}");
        var macro = session.Document.Root.Children.Single(c => c.Name == "Macro");
        Assert.True(drawer.Types.TryGetFor(macro, out var editor), $"{macro.ClrType} kind {macro.Kind} attrs [{string.Join(',', macro.Metadata.CustomAttributes.Select(x => x.GetType().Name))}]");
        Assert.IsType<MacroPathFieldDrawer>(((Fdp.Presentation.Editing.Types.IDrawerSource)editor).DrawerFor(macro));
        Assert.Equal("forces/red-qrf", MacroPathFieldDrawer.ValueOf("forces/red-qrf"));
        Assert.Null(MacroPathFieldDrawer.ValueOf(new string('x', 64)));
    }

    /// <summary>⭐ CE-15008 (found walking tutorial T55) — what the step form writes for ANY action is made of keys that action's own check knows: a computed property of the params
    /// type (<c>SetAmbienceParams.Positioned</c>) is left out. ⛔ Before: giving an ambience a place refused the step — <i>unknown property 'Positioned'</i>. 🔴 Red-proof (compiles):
    /// <c>FieldsOnly</c> returning its input ⇒ red.</summary>
    [Fact]
    public void CE15008_WhatTheStepFormWrites_HasOnlyKeysTheActionKnows_ForEveryAction()
    {
        _ = typeof(Hrot.AI.Behaviors.Brains.Objectives.ObjectiveStateKeepers).Assembly;
        var service = ComponentEditServices.CreateBuilder().Build();
        int computed = 0, swept = 0;
        foreach (var e in ActionCatalogue.All.Where(a => a.Refusal == null))
        {
            using var session = BehaviorParamsForm.Open(service, e.ParamsType, "{}");
            string raw;
            try { raw = BehaviorParamsForm.CommitToJson(session, e.ParamsType); }
            catch (System.Text.Json.JsonException) { continue; }   // an enum with no zero value: its EMPTY form says nothing until a kind is chosen
            swept++;
            string kept = ActionListEdit.FieldsOnly(raw, e.ParamsType);
            var known = e.ParamsType.GetFields().Select(f => f.Name.ToLowerInvariant()).ToHashSet();
            Assert.All((JsonNode.Parse(kept) as JsonObject)!, kv => Assert.Contains(kv.Key.ToLowerInvariant(), known));
            if (((JsonObject)JsonNode.Parse(raw)!).Count != ((JsonObject)JsonNode.Parse(kept)!).Count) computed++;
        }
        Assert.True(swept > 20, $"the sweep covered {swept} actions");
        Assert.True(computed > 0, "no action's params have a computed property any more: the sweep proves nothing");

        var ambience = ActionListEdit.EntryOf("SetAmbience")!;
        using var placed = BehaviorParamsForm.Open(service, ambience.ParamsType, """{"Kind":"alarm.airraid","Place":[1525,850,0],"Radius":900}""");
        var args = ActionListEdit.MergeArgs(null, ActionListEdit.FieldsOnly(BehaviorParamsForm.CommitToJson(placed, ambience.ParamsType), ambience.ParamsType));
        ActionCatalogue.RunnerFor("SetAmbience").CheckArgs(args.ToJsonString());   // what the scenario LOAD runs
        Assert.Contains("1525", args.ToJsonString());
    }

    /// <summary>⭐ CE-15009 (found walking tutorial T55) — a SetAmbience step's <c>Kind</c> is a pick over <c>AmbienceKinds.All</c>, not a text box. 🔴 Red-proof (compiles): the rule not
    /// added ⇒ the type's own editor ⇒ red.</summary>
    [Fact]
    public void CE15009_AnAmbienceStepsKind_IsAPickOverTheKnownKinds()
    {
        _ = typeof(Hrot.AI.Behaviors.Brains.Objectives.ObjectiveStateKeepers).Assembly;
        var service = ComponentEditServices.CreateBuilder().Build();
        var drawer = new ActionListFieldDrawer(service, new ActionListContext());
        using var session = BehaviorParamsForm.Open(service, ActionListEdit.EntryOf("SetAmbience")!.ParamsType, "{}");
        var kind = session.Document.Root.Children.Single(c => c.Name == "Kind");
        Assert.True(drawer.Types.TryGetFor(kind, out var editor));
        Assert.IsType<MacroPathFieldDrawer>(((Fdp.Presentation.Editing.Types.IDrawerSource)editor).DrawerFor(kind));
        Assert.All(Hrot.Core.Ambience.AmbienceKinds.All, k => Assert.Equal(k, MacroPathFieldDrawer.ValueOf(k)));
    }

    /// <summary>⭐ CE-18098 (tutorial T88) — an Order step WITH its settings, and a Bring-in with its macro's arguments, are fine: the nested <c>params</c> is what the load lifts out before its check.
    /// An action that takes none still refuses it. 🔴 Red-proof: <c>params</c> left in ⇒ "unknown property 'params'" ⇒ the rule cannot be applied.</summary>
    [Fact]
    public void CE18098_AStepWithNestedParams_CanBeApplied()
    {
        _ = typeof(Hrot.AI.Behaviors.Brains.Objectives.ObjectiveStateKeepers).Assembly;
        Assert.Null(ActionListFieldDrawer.ArgsProblemOf("Order", """{"Target":"@RedQRF","Behavior":"Order.Attack","params":{"Position":[150,170,0]}}"""));
        Assert.Null(ActionListFieldDrawer.ArgsProblemOf("InsertMacro", """{"Macro":"forces/red-qrf","At":[150,60,0],"params":{"side":"Hostile"}}"""));
        Assert.Contains("unknown property 'params'", ActionListFieldDrawer.ArgsProblemOf("EndExercise", """{"reason":"held","params":{}}"""));
        Assert.Contains("unknown property 'nonsense'", ActionListFieldDrawer.ArgsProblemOf("Order", """{"nonsense":1,"params":{}}"""));
    }

    /// <summary>⭐ CE-6638 (found walking tutorial T21) — a step whose args its action refuses (the check the scenario LOAD runs) says why under the row and blocks
    /// Apply (<see cref="ActionListFieldDrawer.StepsProblem"/>); a valid value clears it. ⛔ Before: <i>winner Friendly</i> was applied, saved, and the load refused the scenario.
    /// ✅ Red-proof (compiles): <c>ArgsProblemOf</c> returning null ⇒ red.</summary>
    [Fact]
    public void CE6638_AStepTheLoadWouldRefuse_SaysWhy_AndBlocksApply()
    {
        _ = typeof(Hrot.AI.Behaviors.Brains.Objectives.ObjectiveStateKeepers).Assembly;
        var drawer = new ActionListFieldDrawer(ComponentEditServices.CreateBuilder().Build(), new ActionListContext());
        drawer.SyncForTest(new List<ActionStep> { Step("EndExercise", """{"reason":"held","Winner":"Friendly"}""") });
        Assert.Contains("winner 'Friendly' is not one of Friend, Hostile, Draw", drawer.StepsProblem);
        Assert.StartsWith("step 1: ", drawer.StepsProblem);
        drawer.SyncForTest(new List<ActionStep> { Step("EndExercise", """{"reason":"held","Winner":"Friend"}""") });
        Assert.Null(drawer.StepsProblem);
    }

    /// <summary>⭐ CE-6609 — the Do tab's row opens the kind's settings form (hydrated from the step's <c>params</c>) beside the step's own; a behaviour step (Advanced)
    /// has none. ✅ Red-proof (compiles): no settings session opened ⇒ red.</summary>
    [Fact]
    public void CE6609_TheDoRow_OpensTheOrdersSettings_FromTheStepsParams()
    {
        _ = typeof(Hrot.AI.Behaviors.Brains.Objectives.ObjectiveStateKeepers).Assembly;
        var drawer = new ActionListFieldDrawer(ComponentEditServices.CreateBuilder().Build(), new ActionListContext());
        object value = new List<ActionStep> { Step("Order", """{"target":"@Alpha","behavior":"Order.Move","params":{"Location":[1,2,0]}}""") };
        drawer.SyncForTest((List<ActionStep>)value);
        var ps = drawer.OrderParamsOf(0);
        Assert.NotNull(ps);
        Assert.Contains("[1,2,0]", BehaviorParamsForm.CommitToJson(ps!, ActionListEdit.OrderParamsTypeOf(((List<ActionStep>)value)[0])!).Replace(" ", ""));
        Assert.Contains("@Alpha", drawer.SentenceOf(0));
        drawer.SyncForTest(new List<ActionStep> { Step("Order", """{"target":"@Alpha","behavior":"MoveToLocation"}""") });
        Assert.Null(drawer.OrderParamsOf(0));                                                            // a behaviour (Advanced): no kind settings
    }
}
