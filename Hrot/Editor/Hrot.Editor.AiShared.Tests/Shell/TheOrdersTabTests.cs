using System;
using System.Collections.Generic;
using System.Linq;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.ReplayBrowser.Search;
using Hrot.Core.Mission;
using Hrot.Editor.AiShared.Shell;
using Xunit;
using MissionTrigger = Hrot.Core.Mission.MissionTrigger;

namespace Hrot.Editor.AiShared.Tests.Shell;

/// <summary>
/// ⭐ P-7 / CE-4303 slice 7a (docs/UX/DESIGN_Mission_Plan_Editor.md §5.11) — the Orders tab's rows: each task one sentence, the running task from the
/// queue. 🔴 Red-proved (compiling mutant): <c>StateOf</c> never answering Running ⇒ <c>P7a_TheQueueMarks…</c> red. ⚠ Dropping the legacy
/// <c>BehaviorFinished</c> translation is EQUIVALENT (no condition already reads <i>when done</i>, P-2) — the <c>TimerElapsed</c> row is the one that pins the translation.
/// </summary>
public sealed class TheOrdersTabTests
{
    private static MissionTask Task(string behaviour, params MissionTrigger[] triggers)
        => new() { TaskId = Guid.NewGuid(), BehaviorId = behaviour, Triggers = new List<MissionTrigger>(triggers) };

    private static MissionTrigger Then(SearchPredicateDto c) => new() { Type = MissionTriggerHelper.ThenType, Params = ConditionCache.ToJson(c) };

    /// <summary>⭐ CE-3494 (R-3115) — the current task of a HELD plan (an operator's order holds it) is <c>Held</c>; of a FAULTED one <c>Halted</c>.
    /// 🔴 Red-proof: StateOf mapping every halt to Halted ⇒ the first assertion.</summary>
    [Fact]
    public void CE3494_AHeldPlansCurrentTask_IsHeld_AFaultedOne_IsHalted()
    {
        var q = new MissionPlanQueue { TaskCount = 3, CurrentTask = 1, Halted = MissionPlanQueue.HaltedHeldByOrder };
        Assert.Equal(OrdersTaskState.Held, OrdersPlanModel.StateOf(1, q));
        Assert.Equal(OrdersTaskState.Done, OrdersPlanModel.StateOf(0, q));
        Assert.Equal(OrdersTaskState.Planned, OrdersPlanModel.StateOf(2, q));
        q.Halted = MissionPlanQueue.HaltedFaulted;
        Assert.Equal(OrdersTaskState.Halted, OrdersPlanModel.StateOf(1, q));
    }

    [Fact]
    public void P7a_EachTaskIsOneSentence_AnOrderByItsKind_AWaitUntil_NoConditionIsWhenDone()
    {
        var underFire = new InputAbovePredicateDto { Input = "UnderFire", Threshold = 0f };
        var plan = new MissionPlan { Tasks =
        {
            Task("Order.Move"),                                                       // no condition = when done (P-2)
            Task("Order.Hold", new MissionTrigger { Type = "BehaviorFinished" }),    // the legacy entry, translated
            Task("Patrol", new MissionTrigger { Type = "TimerElapsed", Params = "30" }),
            Task("", Then(underFire)),                                                // a Wait (E9)
            Task(""),                                                                 // a Wait with nothing to end it
        } };

        var rows = OrdersPlanModel.RowsOf(plan, null);

        Assert.Equal("Move, then when done", rows[0].Sentence);
        Assert.Equal("Hold, then when done", rows[1].Sentence);
        Assert.Equal("Patrol, then after 30 s", rows[2].Sentence);
        Assert.StartsWith("Wait — until ", rows[3].Sentence);
        Assert.Equal("Wait — until " + Fdp.Toolkit.ReplayBrowser.Search.Conditions.ConditionSentence.Summary(underFire), rows[3].Sentence);   // the ONE summary
        Assert.Null(rows[3].Problem);
        Assert.NotNull(rows[4].Problem);                                          // E9: a Wait needs a condition
        Assert.All(rows, r => Assert.Equal(OrdersTaskState.Planned, r.State));   // no queue ⇒ nothing runs yet
    }

    [Fact]
    public void P7a_TheQueueMarksDoneFailedRunningAndPlanned()
    {
        var plan = new MissionPlan { Tasks = { Task("Order.Move"), Task("Order.Attack"), Task("Order.Hold"), Task("Order.Move") } };
        var q = new MissionPlanQueue { TaskCount = 4, CurrentTask = 2 };
        q.Outcomes[0] = MissionPhaseOutcome.Done;
        q.Outcomes[1] = MissionPhaseOutcome.Failed;

        var rows = OrdersPlanModel.RowsOf(plan, q);
        Assert.Equal(new[] { OrdersTaskState.Done, OrdersTaskState.Failed, OrdersTaskState.Running, OrdersTaskState.Planned }, new[] { rows[0].State, rows[1].State, rows[2].State, rows[3].State });

        q.Halted = 1;
        Assert.Equal(OrdersTaskState.Halted, OrdersPlanModel.RowsOf(plan, q)[2].State);
    }

    [Fact]
    public void P7a_AGiveUpReadsAfterTheThen()
    {
        var t = Task("Order.Attack",
            new MissionTrigger { Type = "BehaviorFinished" },
            new MissionTrigger { Type = MissionTriggerHelper.GiveUpType, Params = ConditionCache.ToJson(new InputAbovePredicateDto { Input = "UnderFire", Threshold = 0.5f }) });
        Assert.StartsWith("Attack, then when done · give up ", OrdersPlanModel.SentenceOf(t));
    }

    /// <summary>
    /// ⭐ P-7 7d (U-3, docs/UX/DESIGN_Colour_Icons.md §3) — re-homed from the retired Mission panel's glyph rail: each task's STATE has its colour — running blue, done green,
    /// failed red, halted amber, planned grey — and no two states share one. 🔴 Red-proof (compiles): <c>ColourOf</c> answering the grey for <c>Done</c> ⇒ red.
    /// ⚠ The retired rail also read the glyph pixels of a real frame; the Orders tab draws the number in this colour (no glyph) and has no frame rail yet.
    /// </summary>
    [Fact]
    public void U3_EachTaskStateHasItsColour_RunningBlue_DoneGreen_FailedRed_HaltedAmber_PlannedGrey()
    {
        var running = OrdersTab.ColourOf(OrdersTaskState.Running); var done = OrdersTab.ColourOf(OrdersTaskState.Done);
        var failed = OrdersTab.ColourOf(OrdersTaskState.Failed); var halted = OrdersTab.ColourOf(OrdersTaskState.Halted); var planned = OrdersTab.ColourOf(OrdersTaskState.Planned);

        Assert.True(running.Z > running.X && running.Z > running.Y * 0.99f, "running is blue");
        Assert.True(done.Y > done.X && done.Y > done.Z, "done is green");
        Assert.True(failed.X > failed.Y && failed.X > failed.Z, "failed is red");
        Assert.True(halted.X > halted.Z && halted.Y > halted.Z, "halted is amber");
        Assert.True(planned.X == planned.Y && planned.Y == planned.Z, "planned is neutral grey");
        Assert.Equal(5, new[] { running, done, failed, halted, planned }.Distinct().Count());
    }
}

/// <summary>
/// ⭐ P-7 / CE-4303 slice 7b (Mission plan §5.6, D4, E9) — the edits: each <i>then</i> preset stored as ONE condition (the catalogue's facts, WHO = this
/// unit), <i>when done</i> writing nothing, <i>after N</i> the SAME condition the runtime translates <c>TimerElapsed</c> into, give up as the second entry,
/// reorder keeping ids, a Wait never applied empty, Apply = the whole plan with its base version. 🔴 Red-proof (compiles): the task-time fact's path
/// changed ⇒ the Translate-equality row ⇒ red; <c>RefusalOf</c> skipping the Wait check ⇒ the refusal row ⇒ red.
/// </summary>
public sealed class TheOrdersTabEditsTests(Xunit.Abstractions.ITestOutputHelper output)
{
    // the condition JSON names its component by type name — resolved through the registry, as a production world registers it
    static TheOrdersTabEditsTests() { using var w = new Fdp.Core.EntityRepository(); w.RegisterComponent<MissionPlanQueue>(); }

    [Fact]
    public void P7b_AfterNIsTheRuntimesOwnTranslation_WhenDoneWritesNothing()
    {
        var after = OrdersPlanEdits.Then(ThenPreset.After, 120)!;
        var runtime = Fdp.Toolkit.Behavior.Systems.PlanConditionCache.Translate(Fdp.Toolkit.Behavior.Components.MissionTrigger.TimerElapsed, 120);
        Assert.Equal(ConditionCache.ToJson(runtime), ConditionCache.ToJson(after));     // one condition, authored or translated

        var t = OrdersPlanEdits.NewOrder("Move");
        OrdersPlanEdits.WithThen(t, OrdersPlanEdits.Then(ThenPreset.After, 120));
        Assert.Single(t.Triggers);
        OrdersPlanEdits.WithThen(t, OrdersPlanEdits.Then(ThenPreset.WhenDone));
        Assert.Empty(t.Triggers);                                                         // P-2: nothing written for "when done"
        Assert.Equal("Move, then when done", OrdersPlanModel.SentenceOf(t));
    }

    [Theory]
    [InlineData(ThenPreset.After, 300)]
    [InlineData(ThenPreset.UnderFire, 0.5)]
    [InlineData(ThenPreset.StrengthBelow, 0.25)]
    public void P7b_EachPresetReadsBackAsItself_WithNoOnEntityWrapper(ThenPreset preset, double number)
    {
        var t = OrdersPlanEdits.WithThen(OrdersPlanEdits.NewOrder("Hold"), OrdersPlanEdits.Then(preset, number));
        Assert.Equal(MissionTriggerHelper.ThenType, t.Triggers[0].Type);
        Assert.DoesNotContain("OnEntity", t.Triggers[0].Params);                          // E5: it runs on the unit
        Assert.Equal((preset, number), OrdersPlanEdits.ThenOf(t));
        Assert.Equal(ThenPreset.After, OrdersPlanEdits.ThenOf(new MissionTask { Triggers = { new MissionTrigger { Type = "TimerElapsed", Params = "45" } } }).Preset);   // a legacy entry reads as its preset
    }

    [Fact]
    public void P7b_GiveUpIsTheSecondEntry_ReorderKeepsIds_AnEmptyWaitIsRefused()
    {
        var t = OrdersPlanEdits.WithGiveUp(OrdersPlanEdits.NewOrder("Attack"), 600);
        Assert.Equal(600, OrdersPlanEdits.GiveUpOf(t));
        Assert.Contains(" · give up ", OrdersPlanModel.SentenceOf(t));
        Assert.Null(OrdersPlanEdits.GiveUpOf(OrdersPlanEdits.WithGiveUp(t, null)));

        var wait = OrdersPlanEdits.NewWait();
        Assert.Equal(ThenPreset.After, OrdersPlanEdits.ThenOf(wait).Preset);              // E9: a new Wait is never empty
        var plan = new MissionPlan { Tasks = { OrdersPlanEdits.NewOrder("Move"), wait } };
        var ids = new[] { plan.Tasks[0].TaskId, plan.Tasks[1].TaskId };
        OrdersPlanEdits.Move(plan, 1, -1);
        Assert.Equal(new[] { ids[1], ids[0] }, new[] { plan.Tasks[0].TaskId, plan.Tasks[1].TaskId });
        Assert.Null(OrdersPlanEdits.RefusalOf(plan));

        OrdersPlanEdits.WithThen(wait, null);                                              // a Wait with nothing to end it
        Assert.Contains("a Wait needs a condition", OrdersPlanEdits.RefusalOf(plan));
    }

    private sealed class FakeMissions : Hrot.UI.Common.Facades.IMissionEditorService
    {
        public MissionPlan? Plan; public long Version = 7;
        public bool ConflictNext;   // ⭐ 7c — the next commit answers CONFLICT (the plan moved since it was opened)
        public readonly List<(int Net, MissionPlan Plan, long Base)> Commits = new();
        public IReadOnlyList<string> GetAvailableBehaviors(int entityId) => Array.Empty<string>();
        public readonly List<int> AskedAbout = new();
        public (MissionPlan? Plan, long Version) GetMissionSnapshot(int entityId) { AskedAbout.Add(entityId); return (Plan, Version); }
        public System.Threading.Tasks.Task<Hrot.UI.Common.Models.MissionCommitResult> CommitMissionAsync(int entityId, MissionPlan plan, long baseVersion)
        {
            Commits.Add((entityId, plan, baseVersion));
            if (ConflictNext) { ConflictNext = false; return System.Threading.Tasks.Task.FromResult(new Hrot.UI.Common.Models.MissionCommitResult(false, 0, "changed", Conflict: true)); }
            return System.Threading.Tasks.Task.FromResult(new Hrot.UI.Common.Models.MissionCommitResult(true, baseVersion + 1));
        }
        public System.Threading.Tasks.Task<Hrot.UI.Common.Models.MissionCommitResult> SendControlCommandAsync(int entityId, eMissionCommandType type, Guid taskId)
            => System.Threading.Tasks.Task.FromResult(new Hrot.UI.Common.Models.MissionCommitResult(true, Version));
    }

    private sealed class FixedSelection(params Fdp.Core.Entity[] e) : IEntitySelectionSource
    {
        public IReadOnlyList<Fdp.Core.Entity> Selected() => e;
    }

    /// <summary>⭐ L-14 / CE-4314 (LC-6) — <i>Copy plan</i> / <i>Paste plan</i>, through the host's actions: a paste on a unit inside the selection
    /// gives EACH selected unit its own copy (new task ids, all planned, the active one mapped), at its own base version; outside it, that unit alone.
    /// 🔴 Red-proof (compiles): <c>Paste</c> sending <c>Copy</c> (the same ids) instead of <c>CopyAsNew</c> ⇒ red.</summary>
    [Fact]
    public void L14_PastePlan_GivesEachSelectedUnitItsOwnCopy_NewTaskIds_AllPlanned()
    {
        using var world = new Fdp.Core.EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        Fdp.Core.Entity Unit(int net) { var e = world.CreateEntity(); world.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity(net)); return e; }
        var (a, b, c, d) = (Unit(1), Unit(2), Unit(3), Unit(4));

        var t1 = Guid.NewGuid(); var t2 = Guid.NewGuid();
        var svc = new FakeMissions { Plan = new MissionPlan { ActiveTaskId = t2, Tasks =
        {
            new MissionTask { TaskId = t1, BehaviorId = "Order.Move", State = eTaskState.TASK_DONE },
            new MissionTask { TaskId = t2, BehaviorId = "Patrol", State = eTaskState.TASK_ACTIVE, Triggers = { new MissionTrigger { Type = "TimerElapsed", Params = "30" } } },
        } } };
        var host = new Hrot.Common.Interactions.HostActions();
        var plans = new PlanClipboard(() => svc);
        Hrot.Editor.AiShared.Windows.EntityDetailsBundle.RegisterPlanClipboard(host, plans, new FixedSelection(b, c));
        Assert.True(host.Actions.TryGetHandler(Hrot.Common.Constants.GlobalActionIds.CopyPlan, out var copy));
        Assert.True(host.Actions.TryGetHandler(Hrot.Common.Constants.GlobalActionIds.PastePlan, out var paste));

        paste(world, b);
        Assert.Empty(svc.Commits);                                                         // nothing copied yet ⇒ nothing sent
        copy(world, a);
        Assert.Equal(2, plans.TaskCount);

        paste(world, c);                                                                   // c is in the selection ⇒ b AND c
        Assert.Equal(new[] { 2, 3 }, svc.Commits.ConvertAll(x => x.Net));
        Assert.All(svc.Commits, x => Assert.Equal(7L, x.Base));
        var sb = svc.Commits[0].Plan; var sc = svc.Commits[1].Plan;
        Assert.NotSame(sb, sc);
        Assert.All(new[] { sb, sc }, p =>
        {
            Assert.Equal(new[] { "Order.Move", "Patrol" }, p.Tasks.ConvertAll(t => t.BehaviorId));
            Assert.DoesNotContain(p.Tasks, t => t.TaskId == t1 || t.TaskId == t2);       // each its own task ids
            Assert.All(p.Tasks, t => Assert.Equal(eTaskState.TASK_PLANNED, t.State));
            Assert.Equal(p.Tasks[1].TaskId, p.ActiveTaskId);                               // the active task, mapped
            Assert.Equal("30", p.Tasks[1].Triggers[0].Params);
        });
        Assert.NotEqual(sb.Tasks[0].TaskId, sc.Tasks[0].TaskId);

        paste(world, d);                                                                   // d is not selected ⇒ d alone
        Assert.Equal(4, svc.Commits[^1].Net);
        Assert.Equal(3, svc.Commits.Count);
    }

    /// <summary>⭐ P-7 7c (D9) — a CONFLICT keeps the draft and offers the choice: <i>Overwrite</i> sends it again over the plan's CURRENT version;
    /// <i>Reload</i> drops it. 🔴 Red-proof (compiles): <c>Overwrite</c> keeping the stale base ⇒ the second commit's base is 7 ⇒ red.</summary>
    [Fact]
    public void P7c_AConflict_KeepsTheDraft_OverwriteResendsOverTheCurrentVersion_ReloadDropsIt()
    {
        var svc = new FakeMissions { Plan = new MissionPlan { Tasks = { new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Move" } } }, ConflictNext = true };
        var tab = new OrdersTab(() => svc, () => null);
        var draft = tab.EnsureDraft(42);
        draft.Tasks.Add(OrdersPlanEdits.NewWait()); tab.Touch();
        Assert.Null(tab.Apply());
        tab.PollCommit();
        Assert.True(tab.Conflicted);
        Assert.Same(draft, tab.Draft);                                                     // mine is kept

        svc.Version = 9;                                                                   // someone else committed meanwhile
        Assert.Null(tab.Overwrite());
        Assert.Equal(9L, svc.Commits[^1].Base);                                            // over the plan as it is NOW
        Assert.Equal(2, svc.Commits[^1].Plan.Tasks.Count);
        tab.PollCommit();
        Assert.False(tab.Conflicted);

        svc.ConflictNext = true;
        tab.EnsureDraft(42).Tasks.Add(OrdersPlanEdits.NewWait()); tab.Touch();
        tab.Apply(); tab.PollCommit();
        Assert.True(tab.Conflicted);
        tab.Reload();
        Assert.Null(tab.Draft);                                                            // theirs: re-read on the next frame
        Assert.False(tab.Conflicted);
    }

    /// <summary>⭐ CE-18041 (found walking tutorial T35) — an unedited draft follows the unit's plan (a Paste plan on the unit the tab already shows appears at once); an edited one is kept for its
    /// conflict; an unchanged version re-reads nothing. 🔴 Red-proof: <c>FollowPlan</c> not dropping the draft ⇒ the tab still says "No plan" ⇒ red.</summary>
    [Fact]
    public void CE18041_AnUneditedDraft_FollowsAPlanChangedElsewhere_AnEditedOneIsKept()
    {
        var svc = new FakeMissions { Plan = null, Version = 0 };
        var tab = new OrdersTab(() => svc, () => null);
        tab.FollowPlan(42, 0);
        Assert.Empty(tab.EnsureDraft(42).Tasks);                                             // shown while the unit has no plan
        svc.Plan = new MissionPlan { Tasks = { new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Convoy" } } }; svc.Version = 1;   // pasted
        tab.FollowPlan(42, 1);
        Assert.Single(tab.EnsureDraft(42).Tasks);
        int asked = svc.AskedAbout.Count;
        tab.FollowPlan(42, 1); tab.EnsureDraft(42);
        Assert.Equal(asked, svc.AskedAbout.Count);                                           // steady: no re-read
        var mine = tab.EnsureDraft(42); mine.Tasks.Add(OrdersPlanEdits.NewWait()); tab.Touch();
        svc.Version = 2; tab.FollowPlan(42, 2);
        Assert.Same(mine, tab.EnsureDraft(42));                                              // the user's edit is never thrown away
    }

    /// <summary>⭐ CE-6640 (found walking tutorial T24) — a draft belongs to one ENTITY, not one network id: ids restart in every scenario, so the next
    /// scenario's unit with the same id must not inherit the last one's unsent edit. 🔴 Red-proof (compiles): the GUID left out of the key ⇒ the same draft ⇒ red.</summary>
    [Fact]
    public void CE6640_ADraftDoesNotOutliveItsEntity_TheSameIdInTheNextScenarioStartsClean()
    {
        var svc = new FakeMissions { Plan = new MissionPlan() };
        var tab = new OrdersTab(() => svc, () => null);
        Guid rifleman = Guid.NewGuid(), bradley = Guid.NewGuid();
        var mine = tab.EnsureDraft(1007, rifleman);
        mine.Tasks.Add(OrdersPlanEdits.NewWait()); tab.Touch();
        Assert.Same(mine, tab.EnsureDraft(1007, rifleman));                                 // the same unit keeps its draft
        var next = tab.EnsureDraft(1007, bradley);                                          // another scenario: the same id, another unit
        Assert.NotSame(mine, next);
        Assert.Empty(next.Tasks);
        Assert.False(tab.Dirty);
    }

    /// <summary>⭐ CE-18091 (tutorial T84) — the same scenario loaded again: same id, same GUID, a new opening ⇒ the discarded draft is gone; without an opening it stays. 🔴 Red-proof: the count left out of the test.</summary>
    [Fact]
    public void CE18091_ADraftDoesNotSurviveItsScenarioBeingLoadedAgain()
    {
        var svc = new FakeMissions { Plan = new MissionPlan() };
        var history = new Hrot.Presentation.Edits.EditHistory();
        var tab = new OrdersTab(() => svc, () => null, openings: () => history.Clears);
        Guid guid = Guid.NewGuid();
        var mine = tab.EnsureDraft(1007, guid);
        mine.Tasks.Add(OrdersPlanEdits.NewWait()); tab.Touch();
        Assert.Same(mine, tab.EnsureDraft(1007, guid));
        history.MarkSaved();
        Assert.Same(mine, tab.EnsureDraft(1007, guid));
        history.Clear();
        Assert.Empty(tab.EnsureDraft(1007, guid).Tasks);
        Assert.False(tab.Dirty);
    }

    [Fact]
    public void P7b_ApplySendsTheWholePlanWithItsBaseVersion_AndRefusesAnEmptyWait()
    {
        var keep = Guid.NewGuid();
        var svc = new FakeMissions { Plan = new MissionPlan { Tasks = { new MissionTask { TaskId = keep, BehaviorId = "Order.Move" } } } };
        var tab = new OrdersTab(() => svc, () => null);
        var draft = tab.EnsureDraft(42);
        Assert.NotSame(svc.Plan, draft);                                                   // a copy: the snapshot is never edited in place
        draft.Tasks.Add(OrdersPlanEdits.NewWait()); tab.Touch();

        Assert.Null(tab.Apply());
        var (net, sent, @base) = Assert.Single(svc.Commits);
        Assert.Equal((42, 7L), (net, @base));
        Assert.Equal(2, sent.Tasks.Count);
        Assert.Equal(keep, sent.Tasks[0].TaskId);                                          // P-4: progress is carried by task id
        tab.PollCommit();
        Assert.Null(tab.Draft);                                                            // re-read from the new snapshot

        var d2 = tab.EnsureDraft(42);
        d2.Tasks.Add(OrdersPlanEdits.WithThen(OrdersPlanEdits.NewWait(), null)); tab.Touch();
        Assert.NotNull(tab.Apply());                                                       // refused: nothing sent
        Assert.Single(svc.Commits);
    }

    /// <summary>⭐ 7b rest — an order task's fields are its order DTO (the ONE order registry G1 resolves by); a behaviour's the host's lookup; a Wait none.
    /// An advanced condition reads back as itself. 🔴 Red-proof: <c>ParamsTypeOfTask</c> not special-casing orders ⇒ the Move row ⇒ red.</summary>
    [Fact]
    public void P7b_AnOrdersFieldsAreItsDto_AWaitHasNone_AnAdvancedConditionReadsBack()
    {
        var tab = new OrdersTab(() => null, () => null, paramsTypeOf: name => name == "Patrol" ? typeof(string) : null);
        Assert.True(Hrot.Common.Orders.OrderMenu.TryGetByName("Move", out var move));
        Assert.Equal(move.Dto, tab.ParamsTypeOfTask("Order.Move"));
        Assert.Equal(typeof(string), tab.ParamsTypeOfTask("Patrol"));           // the host's lookup is used (the silent-default rule)
        Assert.Null(tab.ParamsTypeOfTask(""));                                  // a Wait has no fields

        var advanced = new CompoundPredicateDto { Operator = LogicalOperator.Or, Conditions = { OrdersPlanEdits.Then(ThenPreset.UnderFire)!, OrdersPlanEdits.Then(ThenPreset.After, 60)! } };
        var t = OrdersPlanEdits.WithThen(OrdersPlanEdits.NewOrder("Hold"), advanced);
        Assert.Equal(ThenPreset.Advanced, OrdersPlanEdits.ThenOf(t).Preset);
        Assert.Equal(ConditionCache.ToJson(advanced), ConditionCache.ToJson(OrdersPlanEdits.ConditionOf(t)!));
    }

    // ── ⭐ W-1 / P-8 8b (Mission plan §5.5 M5 / M6, §5.6) — the picker's phase, rule and unit entries ─────────────────────────

    /// <summary>
    /// ⭐ <i>when Phase N begins</i> / <i>when a rule fires</i> store the ONE shape (the trigger fired — <c>PlanConditionCache.PhaseBegins</c>) and read back as
    /// <see cref="ThenPreset.RuleFires"/> with the trigger; <i>when &lt;unit&gt; finishes task N</i> stores <c>TaskFinished</c> and reads back with its number.
    /// 🔴 Red-proof: <c>TargetIn</c> dropped from <c>ThenOf</c> ⇒ both read as Advanced ⇒ red.
    /// </summary>
    [Fact]
    public void P8b_ARuleOrPhaseAndAUnitsTask_ReadBackAsThemselves_WithTheirTarget()
    {
        var trigger = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(77));
        var t = new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Hold" };
        OrdersPlanEdits.WithThen(t, OrdersPlanEdits.ThenRuleFires(trigger));
        Assert.Equal(ThenPreset.RuleFires, OrdersPlanEdits.ThenOf(t).Preset);
        Assert.Equal(77, OrdersPlanEdits.TargetOf(t).Ref.NetworkId);
        Assert.Equal(ConditionCache.ToJson(Fdp.Toolkit.Behavior.Systems.PlanConditionCache.PhaseBegins(trigger)), Assert.Single(t.Triggers).Params);   // the runtime's own preset

        var unit = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(42));
        OrdersPlanEdits.WithThen(t, OrdersPlanEdits.ThenUnitFinishes(unit, 3));
        Assert.Equal((ThenPreset.UnitFinishesTask, 3d), OrdersPlanEdits.ThenOf(t));
        Assert.Equal(42, OrdersPlanEdits.TargetOf(t).Ref.NetworkId);
        Assert.IsType<TaskFinishedPredicateDto>(ConditionCache.Parse(Assert.Single(t.Triggers).Params));
        Assert.Equal(1, ((TaskFinishedPredicateDto)OrdersPlanEdits.ThenUnitFinishes(unit, 0)).Task);   // a task number is 1-based
    }

    /// <summary>⭐ CE-15010 (found walking tutorial T55) — a task that waits for another unit says WHOSE task and WHICH: by the unit's name with a scope, by its number without. ⛔ Before,
    /// every such row read <i>"then A task finished"</i>. 🔴 Red-proof (compiles): <c>NamedTask</c> returning null ⇒ the old words ⇒ red.</summary>
    [Fact]
    public void CE15010_ATaskThatWaitsForAnotherUnit_SaysWhoseTaskAndWhich()
    {
        using var w = new Fdp.Core.EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        w.RegisterComponent<Fdp.Core.EntityInfo>();
        var boat = w.CreateEntity();
        w.AddComponent(boat, new Fdp.Toolkit.Replication.Components.NetworkIdentity(42));
        w.AddComponent(boat, new Fdp.Core.EntityInfo { Name = new Fdp.Core.FixedString64("Drone Boat") });
        var t = new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Hold" };
        OrdersPlanEdits.WithThen(t, OrdersPlanEdits.ThenUnitFinishes(new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(42)), 3));
        Assert.Equal("Hold, then #42 has finished task 3", OrdersPlanModel.SentenceOf(t));
        string named = OrdersPlanModel.SentenceOf(t, Fdp.Toolkit.Scenario.LiveRefScope.Of(w));
        Assert.Contains("Drone Boat", named);
        Assert.EndsWith("has finished task 3", named);
    }

    /// <summary>⭐ CE-13289 (found walking tutorial T113) — every preset reads in the picker's words, and the plain condition it stores never reads as a technical summary:
    /// ⛔ before, <i>"The task has run for 1 min"</i>, <i>"Input above"</i>, <i>"Compound[None](1): Input above"</i>, <i>"On one thing"</i>.
    /// 🔴 Red-proof (compiles): <c>ThenWords</c> answering the condition sentence for every preset ⇒ red; <c>ConditionSentence</c> projecting without <c>bareIsThisUnit</c> ⇒ red.</summary>
    [Fact]
    public void CE13289_EveryPreset_ReadsInThePickersWords_AndAnAdvancedUnitFactNeverReadsAsInputAbove()
    {
        static string Row(Fdp.Toolkit.ReplayBrowser.Search.SearchPredicateDto? then, double? giveUp = null, Func<int, string?>? rules = null, string behaviour = "Order.Hold")
        {
            var t = new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = behaviour };
            OrdersPlanEdits.WithThen(t, then);
            if (giveUp is { } g) OrdersPlanEdits.WithGiveUp(t, g);
            return OrdersPlanModel.SentenceOf(t, null, rules);
        }
        Assert.Equal("Hold, then after 1 min", Row(OrdersPlanEdits.Then(ThenPreset.After, 60)));
        Assert.Equal("Hold, then when under fire · give up after 30 s", Row(OrdersPlanEdits.Then(ThenPreset.UnderFire), 30));
        Assert.Equal("Hold, then when strength below 50 %", Row(OrdersPlanEdits.Then(ThenPreset.StrengthBelow, 0.5)));
        var phase = OrdersPlanEdits.ThenRuleFires(new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(7)));
        Assert.Equal("Hold, then when Phase 1 begins", Row(phase, rules: n => n == 7 ? "Phase 1 begins" : null));
        Assert.Equal("Hold, then when #7 fires", Row(phase));
        Assert.Equal("Hold, then when this unit's ammunition is below 30 %", Row(new Fdp.Toolkit.ReplayBrowser.Search.CompoundPredicateDto
        {
            Operator = Fdp.Toolkit.ReplayBrowser.Search.LogicalOperator.None,
            Conditions = { new InputAbovePredicateDto { Input = "AmmoFraction", Threshold = 0.3f } },
        }));
        Assert.Equal("Phase 1", OrdersTab.PhaseName(1, "Phase 1"));
        Assert.Equal("Phase 2: hold", OrdersTab.PhaseName(2, "Phase 2: hold"));
        Assert.Equal("Phase 1 Assault", OrdersTab.PhaseName(1, "Assault"));

        // a then that names nothing never fires: said on the row, so Apply refuses it
        var none = new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Hold" };
        OrdersPlanEdits.WithThen(none, OrdersPlanEdits.ThenRuleFires(Fdp.Toolkit.Replication.EntityLink.None));
        Assert.Equal("Hold, then when a rule fires (pick one)", OrdersPlanModel.SentenceOf(none));
        Assert.Contains("never fires", OrdersPlanModel.ProblemOf(none));
        var noUnit = new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Hold" };
        OrdersPlanEdits.WithThen(noUnit, OrdersPlanEdits.ThenUnitFinishes(Fdp.Toolkit.Replication.EntityLink.None, 1));
        Assert.Contains("never fires", OrdersPlanModel.ProblemOf(noUnit));
        Assert.Null(OrdersPlanModel.ProblemOf(new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Hold" }));
        Assert.Equal("Wait — until this unit is under fire", Row(OrdersPlanEdits.Then(ThenPreset.UnderFire), behaviour: ""));

        // E5: in a plan's condition editor the bare fact is a row about "this unit", written back unchanged — not a Custom row
        var bare = new InputAbovePredicateDto { Input = "AmmoFraction", Threshold = 0.3f };
        var (rows, _) = Fdp.Toolkit.ReplayBrowser.Search.Conditions.RowProjection.FromDto(bare, bareIsThisUnit: true);
        Assert.False(rows[0].IsCustom);
        Assert.Equal(Fdp.Toolkit.ReplayBrowser.Search.Conditions.SubjectKind.This, rows[0].Who.Kind);
        Assert.Equal(ConditionCache.ToJson(bare), ConditionCache.ToJson(Fdp.Toolkit.ReplayBrowser.Search.Conditions.RowProjection.ToDto(rows[0])));
        Assert.True(Fdp.Toolkit.ReplayBrowser.Search.Conditions.RowProjection.FromDto(bare).Rows[0].IsCustom);   // a rule's editor is unchanged
    }

    /// <summary>⭐ CE-6644 (DESIGN_Mission_Plan_Editor §5.2) — <i>when a unit finishes a task</i> waits for that task to END, so the row warns while it has no give-up (a sapper
    /// killed by the charge he lays never finishes it); a give-up silences it, and another <i>then</i> never warns. 🔴 Red-proof (compiles): the give-up test dropped ⇒ red.</summary>
    [Fact]
    public void CE6644_AChainOnAnotherUnitsTask_WarnsItMayWaitForever_UntilItHasAGiveUp()
    {
        var t = new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Hold" };
        OrdersPlanEdits.WithThen(t, OrdersPlanEdits.ThenUnitFinishes(new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(42)), 1));
        Assert.True(OrdersTab.WarnsWaitsForever(t));
        Assert.Contains("never fires", OrdersTab.WaitsForeverTip);
        OrdersPlanEdits.WithGiveUp(t, 600);
        Assert.False(OrdersTab.WarnsWaitsForever(t));
        var timer = new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Hold" };
        OrdersPlanEdits.WithThen(timer, OrdersPlanEdits.Then(ThenPreset.After, 60));
        Assert.False(OrdersTab.WarnsWaitsForever(timer));
    }

    /// <summary>⭐ The picker's rules: the phases first by number, then the other triggers by title — authored (Edit) rules too; objectives are not offered.</summary>
    [Fact]
    public void P8b_ThePickerOffersThePhasesFirst_ThenTheOtherTriggers_AuthoredToo()
    {
        using var w = new Fdp.Core.EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        w.RegisterManagedComponent<Fdp.Toolkit.Behavior.Components.BehaviorStartRecord>();
        void Rule(int id, string kind, string json)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity(id));
            w.SetManagedComponent(e, new Fdp.Toolkit.Behavior.Components.BehaviorStartRecord { BehaviorName = kind, JsonParams = json, InstanceId = 1 });
        }
        Rule(1, "Trigger", """{"common":{"title":"Assault","phase":2}}""");
        Rule(2, "Trigger", """{"common":{"title":"Brief Blue"}}""");
        Rule(3, "Trigger", """{"common":{"title":"Approach","phase":1}}""");
        Rule(4, "ReachArea", """{"common":{"title":"Reach the bridge"}}""");
        var tab = new OrdersTab(() => null, () => w);
        Assert.Equal(new[] { "Approach", "Assault", "Brief Blue" }, tab.RuleChoicesOf(w).Select(r => r.Title));
    }

    /// <summary>⭐ The silent-default rule — the bundle HAS the host's actions and passes them: the constructed tab offers <i>New rule…</i>. 🔴 Red-proof: the
    /// descriptor not forwarding <c>host</c> ⇒ red.</summary>
    [Fact]
    public void P8b_TheDescriptorForwardsTheHost_SoNewRuleCanAsk()
    {
        var host = new Hrot.Common.Interactions.HostActions();
        var tab = (OrdersTab)OrdersTabDescriptor.For(() => null, () => null, host: () => host).Create();
        Assert.True(tab.OffersNewRule);
        Assert.False(((OrdersTab)OrdersTabDescriptor.For(() => null, () => null).Create()).OffersNewRule);
    }

    // ── ⭐ P-7 7d — the OFFERING rules, re-homed from the retired Mission view's rails (TheScenarioMissionViewTests) onto the Orders tab ───────────────────────────

    private const ulong GroundUnitDis = (3UL << 56) | (1UL << 48) | (225UL << 32) | (1UL << 24);   // a unit with orders offered (DebugApiOrdersTests)
    private const ulong MunitionDis   = 2UL << 56;                                                    // no class of a munition has an order behaviour

    private static Fdp.Core.Entity Networked(Fdp.Core.EntityRepository w, int net, ulong dis)
    {
        var e = w.CreateEntity();
        w.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity(net));
        w.SetDisType(e, new Fdp.Core.DISEntityType { Value = dis });
        return e;
    }

    private static DetailsContext Ctx(params Fdp.Core.Entity[] e)
        => DetailsContextBuilder.Build(new Hrot.Editor.AiShared.Selection.EditorSelectionStore(), "Scenario", Hrot.Editor.AiShared.Variables.VariableRunState.Planning, new FixedSelection(e));

    private static DetailsViewRegistry Catalogue(Func<Hrot.UI.Common.Facades.IMissionEditorService?> svc, Fdp.Core.EntityRepository w)
    {
        var views = new DetailsViewRegistry { ComponentProbe = DetailsViewRegistry.ProbeFor(() => w) };   // ⭐ A7 — the tab declares Requires; the host's registry asks its world
        views.Add(OrdersTabDescriptor.For(svc, () => w));
        return views;
    }

    /// <summary>⭐⭐ THE GATE (was "only a brain-equipped entity offers Mission"): a unit that can be ordered — or already has a plan — OFFERS Orders; one that can neither does not.
    /// 🔴 Red-proof (compiles): <c>AppliesTo</c> answering true ⇒ the munition row ⇒ red.</summary>
    [Fact]
    public void P7d_OnlyAUnitThatCanBeOrderedOrHasAPlan_OffersTheOrdersTab()
    {
        using var w = new Fdp.Core.EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        var unit = Networked(w, 11, GroundUnitDis); var munition = Networked(w, 12, MunitionDis);
        var svc = new FakeMissions();
        var views = Catalogue(() => svc, w);

        Assert.Contains(OrdersTabDescriptor.Id, views.OfferSet(Ctx(unit)).Select(d => d.Id));
        Assert.DoesNotContain(OrdersTabDescriptor.Id, views.OfferSet(Ctx(munition)).Select(d => d.Id));

        svc.Plan = new MissionPlan { Tasks = { new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Patrol" } } };   // …but a munition WITH a plan shows it
        Assert.Contains(OrdersTabDescriptor.Id, views.OfferSet(Ctx(munition)).Select(d => d.Id));
    }

    /// <summary>⭐ CE-6592 ⑨ (ui; tutorial T12) — a MAP GRAPHIC (a minefield) does not offer Orders even when its DIS type matches an order's mask; with a plan it still shows it (as a munition does).
    /// 🔴 Red-proof (compiles): the <c>IsMapGraphic</c> clause dropped from <c>WouldTakeAPlan</c> ⇒ red.</summary>
    [Fact]
    public void CE6592_AMapGraphic_DoesNotOfferTheOrdersTab()
    {
        using var w = new Fdp.Core.EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(); w.RegisterComponent<Fdp.Toolkit.Perception.MapGraphic>();
        var field = Networked(w, 13, GroundUnitDis);
        w.AddComponent(field, new Fdp.Toolkit.Perception.MapGraphic());
        var unit = Networked(w, 11, GroundUnitDis);
        var views = Catalogue(() => new FakeMissions(), w);
        Assert.Contains(OrdersTabDescriptor.Id, views.OfferSet(Ctx(unit)).Select(d => d.Id));
        Assert.DoesNotContain(OrdersTabDescriptor.Id, views.OfferSet(Ctx(field)).Select(d => d.Id));
    }

    /// <summary>⛔⛔ The ENTITY half still binds — none and two both offer nothing (the tab edits ONE unit's plan; offering on a multi-selection would silently drop the rest).</summary>
    [Fact]
    public void P7d_NoEntityAndTwoEntities_OfferNothing()
    {
        using var w = new Fdp.Core.EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        var (a, b) = (Networked(w, 11, GroundUnitDis), Networked(w, 12, GroundUnitDis));
        var views = Catalogue(() => new FakeMissions(), w);

        Assert.Empty(views.OfferSet(Ctx()));
        Assert.Empty(views.OfferSet(Ctx(a, b)));
    }

    /// <summary>⭐⭐ No mission service ⇒ no offer — a host without the facade is not told it has orders (R-117: declining hands the answer to the shell's one grey line).</summary>
    [Fact]
    public void P7d_WithNoMissionServiceAtAll_ItNeverOffers()
    {
        using var w = new Fdp.Core.EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        var unit = Networked(w, 11, GroundUnitDis);

        Assert.Empty(Catalogue(() => null, w).OfferSet(Ctx(unit)));
    }

    /// <summary>⭐⭐ Rank: Orders outranks the raw Components tab and sits below Runtime (R-98: rank is the default pick only) — an entity with orders is a more specific fact than "it has components".</summary>
    [Fact]
    public void P7d_ItsRank_SitsBetweenComponentsAndRuntime()
    {
        int rank = OrdersTabDescriptor.For(() => null, () => null).Rank;
        Assert.True(rank > Hrot.Editor.Scenario.ScenarioComponentsViewDescriptor.Rank);
        Assert.True(rank < RuntimeDetailsViewDescriptor.Rank);
    }

    /// <summary>⭐⭐⭐ THE SEAM (was "the panel is pointed at the entity's NETWORK id"): the tab asks the service about <c>NetworkIdentity.Value</c>, never <c>Entity.Index</c> — the two coincide in
    /// single-entity scenarios and diverge everywhere else. 🔴 Red-proof (compiles): <c>RowsFor</c> passing <c>entity.Index</c> ⇒ red.</summary>
    [Fact]
    public void P7d_TheTabAsksTheServiceAboutTheSelectedUnitsNetworkId_NotItsIndex()
    {
        using var w = new Fdp.Core.EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        for (int i = 0; i < 3; i++) w.CreateEntity();   // push the unit's index away from its network id
        var unit = Networked(w, 4242, GroundUnitDis);
        var svc = new FakeMissions();
        var tab = new OrdersTab(() => svc, () => w);

        tab.RowsFor(unit);

        Assert.NotEqual(4242, unit.Index);
        Assert.Contains(4242, svc.AskedAbout);
        Assert.DoesNotContain(unit.Index, svc.AskedAbout);
    }

    /// <summary>⭐ P-7 7d — re-homed from <c>MissionPanelRegistryTests.CE1023_…</c>: a task whose behaviour has a params type gets THE form; one with no known type gets none (the raw JSON);
    /// a host's lookup wins over the declared contracts, and with no lookup the declared contracts answer (what a host with no registry can know).
    /// 🔴 Red-proof (compiles): <c>ParamsTypeOfTask</c> ignoring the host's lookup ⇒ the first row ⇒ red.</summary>
    [Fact]
    public void P7d_ATasksFormComesFromTheHostsLookup_AnUnknownBehaviourGetsNone_TheDefaultIsTheDeclaredContracts()
    {
        var tab = new OrdersTab(() => null, () => null, paramsTypeOf: name => name == "Mine" ? typeof(string) : null);
        Assert.Equal(typeof(string), tab.ParamsTypeOfTask("Mine"));
        Assert.Null(tab.ParamsTypeOfTask("NoSuchBehaviour"));

        var declared = Hrot.Map.Definitions.Behavior.ParamsDtoRegistry.Default.Behaviors;
        Assert.NotEmpty(declared);
        var plain = new OrdersTab(() => null, () => null);
        Assert.All(declared, d => Assert.Equal(d.ParamsType, plain.ParamsTypeOfTask(d.Name)));
    }

    /// <summary>⭐ P-7 7d (CE-4303; re-homes the retired <c>MissionPanelRegistryTests</c> P4 + CE-1059) — every task's form picks through the host's ONE broker, SCOPED to that
    /// task (a pick one task asked for is not another's), stable across frames (no allocation per frame), with the host's searchable entity LIST.
    /// 🔴 Red-proof (compiles): <c>PickFor</c> returning the unscoped context ⇒ task B consumes task A's pick ⇒ red.</summary>
    [Fact]
    public void P7d_EachTasksPickIsScopedToThatTask_TheEntityListReachesIt_TheScopeIsCached()
    {
        string[]? asked = null;
        var broker = new Hrot.Presentation.Facades.MapPickBroker(() => null) { EntityList = (presets, chosen) => { asked = presets; chosen(new[] { 42 }); return true; } };
        var tab = new OrdersTab(() => null, () => null, pick: () => broker);
        Guid a = Guid.NewGuid(), b = Guid.NewGuid();

        var pa = tab.PickFor(a, then: false)!;
        Assert.Same(pa, tab.PickFor(a, then: false));                                // cached: a frame builds nothing
        Assert.True(pa.CanListEntities);                                              // CE-1059 — the list reaches a task's form
        pa.RequestEntityListPick("$.TargetNetworkId", new[] { "units_ground" });
        Assert.Equal(new[] { "units_ground" }, asked);
        Assert.False(tab.PickFor(b, then: false)!.TryConsumeEntityPick("$.TargetNetworkId", out _));   // another task's field: not its pick
        Assert.False(tab.PickFor(a, then: true)!.TryConsumeEntityPick("$.TargetNetworkId", out _));    // nor the same task's then-condition
        Assert.True(pa.TryConsumeEntityPick("$.TargetNetworkId", out var picked));
        Assert.Equal(42L, picked.NetworkId);

        Assert.Null(new OrdersTab(() => null, () => null).PickFor(a, then: false));  // no host pick ⇒ no pick
    }

    /// <summary>⭐ CE-3395 — the tasks LIST's ops (kit ⋮ menu / drag) go to the draft's EXISTING edits: Move reorders by single steps, Delete removes, and both mark the plan dirty.</summary>
    [Fact]
    public void TheTaskListOps_MoveAndDelete_ActOnTheDraft()
    {
        var tab = new OrdersTab(() => null, () => null);
        var plan = new MissionPlan { Tasks = { new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Move" }, new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Attack" }, new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Hold" } } };
        tab.ApplyTaskOp(plan, new NodeEditor.Core.Widgets.ListOp(NodeEditor.Core.Widgets.ListOpKind.Move, 0, 2));
        Assert.Equal(new[] { "Order.Attack", "Order.Hold", "Order.Move" }, plan.Tasks.Select(t => t.BehaviorId).ToArray());
        tab.ApplyTaskOp(plan, new NodeEditor.Core.Widgets.ListOp(NodeEditor.Core.Widgets.ListOpKind.Delete, 1));
        Assert.Equal(new[] { "Order.Attack", "Order.Move" }, plan.Tasks.Select(t => t.BehaviorId).ToArray());
    }

    /// <summary>⭐ CE-3403 (Y-9; DESIGN_Struct_Editor §10.2 / §12 N-9) — the Orders tab in a REAL frame: its plan is the kit's list (one summary row per task, ⋮ per row, Add at the end) and a steady frame allocates nothing (R-2084; it had no frame harness, so it was
    /// unmeasured). Renders <c>orders-tab.png</c> under <c>HROT_RAIL_SHOTS</c>. 🔴 Red-proof (compiles): a per-frame string built in <c>Draw</c> ⇒ the byte assert fails.</summary>
    [SkippableFact]
    public void CE3403_TheOrdersTab_DrawsThePlanAsAList_AndASteadyFrameAllocatesNothing()
    {
        Skip.IfNot(Hrot.Editor.UiFrameRail.UiFrameHarness.IsAvailable(), Hrot.Editor.UiFrameRail.UiFrameHarness.UnavailableReason);
        using var world = new Fdp.Core.EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        world.RegisterComponent<MissionPlanQueue>();
        var unit = world.CreateEntity(); world.AddComponent(unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity(5));
        var svc = new FakeMissions { Plan = new MissionPlan { Tasks =
        {
            new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Move", State = eTaskState.TASK_DONE },
            new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Hold", State = eTaskState.TASK_ACTIVE, Triggers = { new MissionTrigger { Type = "TimerElapsed", Params = "30" } } },
            new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Move", State = eTaskState.TASK_PLANNED },
        } } };
        var tab = new OrdersTab(() => svc, () => world);
        var ctx = new DetailsContext(Hrot.Editor.AiShared.Selection.SelectionOrigin.Unknown, Array.Empty<Hrot.Editor.AiShared.Selection.IAssetSubSelection>(), new[] { unit }, null, "Scenario", Hrot.Editor.AiShared.Variables.VariableRunState.Planning);
        using var frame = Hrot.Editor.UiFrameRail.UiFrameHarness.Begin(700, 420);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        long bytes = -1;
        void Draw()
        {
            ImGuiNET.ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGuiNET.ImGui.SetNextWindowSize(new System.Numerics.Vector2(680, 400));
            ImGuiNET.ImGui.Begin("##orders", ImGuiNET.ImGuiWindowFlags.NoDecoration | ImGuiNET.ImGuiWindowFlags.NoMove | ImGuiNET.ImGuiWindowFlags.NoSavedSettings);
            long before = GC.GetAllocatedBytesForCurrentThread();
            tab.Draw(ctx, "o");
            bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            ImGuiNET.ImGui.End();
        }
        for (int k = 0; k < 3; k++) { frame.StepN(15, Draw); System.Threading.Thread.Sleep(220); }
        frame.StepN(5, Draw);
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "orders-tab.png"));
        long steady = Hrot.Editor.UiFrameRail.UiFrameHarness.LeastOfThreeWindows(() => { frame.Step(Draw); return bytes; });   // ⭐ CE-6678
        Assert.Equal(3, tab.LastRows.Count);
        Assert.True(NodeEditor.Core.Widgets.KitProbe.TryGet(NodeEditor.Core.Widgets.KitProbe.ListMenuButton, out _, out _), "the tasks are the kit list (a menu button per row)");
        Assert.True(steady == 0, $"a steady Orders tab allocates nothing ({steady} bytes)");
    }

    /// <summary>⭐ CE-3494 (DESIGN_Unit_Intent.md §5 D, §5b) — a HELD plan in a real frame: the current row reads Held with its Resume plan button.
    /// Renders <c>orders-held.png</c> under <c>HROT_RAIL_SHOTS</c> (the fidelity check against the mockup's panel D).</summary>
    [SkippableFact]
    public void CE3494_AHeldPlan_ShowsTheHeldRow_WithResumePlan()
    {
        Skip.IfNot(Hrot.Editor.UiFrameRail.UiFrameHarness.IsAvailable(), Hrot.Editor.UiFrameRail.UiFrameHarness.UnavailableReason);
        using var world = new Fdp.Core.EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        world.RegisterComponent<MissionPlanQueue>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>();
        var unit = world.CreateEntity(); world.AddComponent(unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity(5));
        world.AddComponent(unit, new Fdp.Toolkit.Behavior.Components.BehaviorState { Origin = Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Operator });
        world.AddComponent(unit, new MissionPlanQueue { TaskCount = 3, CurrentTask = 1, Halted = MissionPlanQueue.HaltedHeldByOrder });
        var svc = new FakeMissions { Plan = new MissionPlan { Tasks =
        {
            new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Move" },
            new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Hold" },
            new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Move" },
        } } };
        var tab = new OrdersTab(() => svc, () => world);
        var ctx = new DetailsContext(Hrot.Editor.AiShared.Selection.SelectionOrigin.Unknown, Array.Empty<Hrot.Editor.AiShared.Selection.IAssetSubSelection>(), new[] { unit }, null, "Scenario", Hrot.Editor.AiShared.Variables.VariableRunState.Paused);
        using var frame = Hrot.Editor.UiFrameRail.UiFrameHarness.Begin(700, 420);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        void Draw()
        {
            ImGuiNET.ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGuiNET.ImGui.SetNextWindowSize(new System.Numerics.Vector2(680, 400));
            ImGuiNET.ImGui.Begin("##orders", ImGuiNET.ImGuiWindowFlags.NoDecoration | ImGuiNET.ImGuiWindowFlags.NoMove | ImGuiNET.ImGuiWindowFlags.NoSavedSettings);
            tab.Draw(ctx, "o");
            ImGuiNET.ImGui.End();
        }
        for (int k = 0; k < 3; k++) { frame.StepN(15, Draw); System.Threading.Thread.Sleep(220); }
        frame.StepN(5, Draw);
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "orders-held.png"));
        Assert.Equal(OrdersTaskState.Held, tab.LastRows[1].State);
        Assert.Equal(OrdersTaskState.Done, tab.LastRows[0].State);
    }

    /// <summary>⭐ CE-4970 (LC-44, DESIGN_Scenario_Lifecycle_Review.md §2.11) — <i>Squad defend</i>'s <b>Search radius</b>, in the REAL Orders tab, the way a person
    /// does it: a number typed into <i>Position</i> (no Enter), then a click on Search radius and 8 typed ⇒ the draft task's JSON holds BOTH values. The click on the
    /// second field is the frame the first one commits — its edit rewrote the task's JSON, the form re-opened, and the click's activation was lost (keys went
    /// nowhere / back to the first field). <c>orders-squad-defend.png</c> under <c>HROT_RAIL_SHOTS</c>.</summary>
    [SkippableFact]
    public void CE4970_SquadDefend_SearchRadius_TakesAClickWhileAnotherFieldIsBeingTyped_InTheOrdersTab()
    {
        Skip.IfNot(Hrot.Editor.UiFrameRail.UiFrameHarness.IsAvailable(), Hrot.Editor.UiFrameRail.UiFrameHarness.UnavailableReason);
        using var world = new Fdp.Core.EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        world.RegisterComponent<MissionPlanQueue>();
        var unit = world.CreateEntity(); world.AddComponent(unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity(5));
        world.SetDisType(unit, new Fdp.Core.DISEntityType { Kind = 11, Domain = 1, Country = 0, Category = 1, Subcategory = 2 });   // an InfantrySquad (11.1.*.1.2)
        var svc = new FakeMissions { Plan = new MissionPlan { Tasks = { new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "SquadDefend" } } } };
        var broker = new Hrot.Presentation.Facades.MapPickBroker(() => null);   // the host's pick, as the editor gives it (the Position row has its pick buttons)
        var tab = new OrdersTab(() => svc, () => world, pick: () => broker);
        var ctx = new DetailsContext(Hrot.Editor.AiShared.Selection.SelectionOrigin.Unknown, Array.Empty<Hrot.Editor.AiShared.Selection.IAssetSubSelection>(), new[] { unit }, null, "Scenario", Hrot.Editor.AiShared.Variables.VariableRunState.Planning);
        using var frame = Hrot.Editor.UiFrameRail.UiFrameHarness.Begin(900, 600);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        static void Pos(ImGuiNET.ImGuiIOPtr io, float x, float y) { io.AddMousePosEvent(x, y); Raylib_cs.Raylib.SetMousePosition((int)Math.Round(x), (int)Math.Round(y)); }
        void Step(Action<ImGuiNET.ImGuiIOPtr>? input = null, int n = 1)
        {
            for (int i = 0; i < n; i++) frame.Step(() =>
            {
                input?.Invoke(ImGuiNET.ImGui.GetIO());
                ImGuiNET.ImGui.SetNextWindowPos(new System.Numerics.Vector2(0, 0)); ImGuiNET.ImGui.SetNextWindowSize(new System.Numerics.Vector2(880, 580));
                ImGuiNET.ImGui.Begin("##orders-ce4970", ImGuiNET.ImGuiWindowFlags.NoDecoration | ImGuiNET.ImGuiWindowFlags.NoMove | ImGuiNET.ImGuiWindowFlags.NoSavedSettings);
                tab.Draw(ctx, "o");
                ImGuiNET.ImGui.End();
            });
        }
        void Click(float x, float y)
        {
            Step(io => Pos(io, x, y), 2);
            Step(io => { Pos(io, x, y); io.AddMouseButtonEvent(0, true); });
            Step(io => { Pos(io, x, y); io.AddMouseButtonEvent(0, false); }, 2);
        }
        bool Typing() { bool w = false; Step(io => w = io.WantTextInput); return w; }
        Step(null, 6);
        Assert.True(NodeEditor.Core.Widgets.KitProbe.TryGet(NodeEditor.Core.Widgets.KitProbe.ListBody, out var bMin, out var bMax), "the task row");
        Click((bMin.X + bMax.X) * 0.5f, (bMin.Y + bMax.Y) * 0.5f);   // open the task's row
        Step(null, 3);
        // find the first two number rows under the row (Position's X, then Search radius) by clicking down the value column, Esc after each
        const float x = 580f;
        var rows = new System.Collections.Generic.List<float>();
        for (float y = bMax.Y + 4; y < 400 && rows.Count < 2; y += 4)
        {
            Click(x, y);
            bool t = Typing();
            Step(io => io.AddKeyEvent(ImGuiNET.ImGuiKey.Escape, true)); Step(io => io.AddKeyEvent(ImGuiNET.ImGuiKey.Escape, false), 2);
            if (t && (rows.Count == 0 || y - rows[^1] > 14f)) rows.Add(y + 4f);
        }
        Assert.Equal(2, rows.Count);
        string Json() => tab.Draft?.Tasks[0].BehaviorParams ?? "";
        Click(x, rows[0]);                                             // Position X: type 5, NO Enter
        Assert.True(Typing(), "Position takes the click");
        Step(io => io.AddInputCharacter('5')); Step(null);
        Click(x, rows[1]);                                             // then Search radius, while Position is still being typed
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } shots) frame.Screenshot(System.IO.Path.Combine(shots, "orders-squad-defend.png"));
        output.WriteLine($"after the second click: typing={Typing()} json={Json()}");
        Step(io => io.AddInputCharacter('8')); Step(null);
        Step(io => io.AddKeyEvent(ImGuiNET.ImGuiKey.Enter, true)); Step(io => io.AddKeyEvent(ImGuiNET.ImGuiKey.Enter, false), 3);
        output.WriteLine($"rows at {rows[0]} / {rows[1]}; json: {Json()}");
        Assert.Contains("\"SearchRadius\":8", Json());
        Assert.Contains("\"Position\":[5,", Json().Replace(" ", ""));
    }

    /// <summary>⭐ CE-4970 (LC-44) — the walk's own gesture: a squad's <i>Defend</i> ORDER (<c>Order.Defend</c>, the <c>DefendOrder</c> DTO — not the
    /// <c>SquadDefend</c> behaviour the rail above opens): its Search radius, 0 = the play's default, reads <i>default</i> in the real Orders tab.</summary>
    [SkippableFact]
    public void CE4970_TheDefendOrder_SearchRadiusZero_ReadsDefault_InTheOrdersTab()
    {
        Skip.IfNot(Hrot.Editor.UiFrameRail.UiFrameHarness.IsAvailable(), Hrot.Editor.UiFrameRail.UiFrameHarness.UnavailableReason);
        using var world = new Fdp.Core.EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        world.RegisterComponent<MissionPlanQueue>();
        var unit = world.CreateEntity(); world.AddComponent(unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity(5));
        world.SetDisType(unit, new Fdp.Core.DISEntityType { Kind = 11, Domain = 1, Country = 0, Category = 1, Subcategory = 2 });
        var task = new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Defend" };
        var svc = new FakeMissions { Plan = new MissionPlan { Tasks = { task } } };
        var broker = new Hrot.Presentation.Facades.MapPickBroker(() => null);   // as the editor gives it: the pick (and with it the unit's DIS for the form)
        var tab = new OrdersTab(() => svc, () => world, pick: () => broker);
        output.WriteLine($"params type: {tab.ParamsTypeOfTask(task.BehaviorId)?.AssemblyQualifiedName}");
        Assert.Equal(typeof(Hrot.AI.Behaviors.Orders.DefendOrder), tab.ParamsTypeOfTask(task.BehaviorId));
        var ctx = new DetailsContext(Hrot.Editor.AiShared.Selection.SelectionOrigin.Unknown, Array.Empty<Hrot.Editor.AiShared.Selection.IAssetSubSelection>(), new[] { unit }, null, "Scenario", Hrot.Editor.AiShared.Variables.VariableRunState.Planning);
        using var frame = Hrot.Editor.UiFrameRail.UiFrameHarness.Begin(900, 600);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        void Step(Action<ImGuiNET.ImGuiIOPtr>? input = null, int n = 1)
        {
            for (int i = 0; i < n; i++) frame.Step(() =>
            {
                input?.Invoke(ImGuiNET.ImGui.GetIO());
                ImGuiNET.ImGui.SetNextWindowPos(new System.Numerics.Vector2(0, 0)); ImGuiNET.ImGui.SetNextWindowSize(new System.Numerics.Vector2(880, 580));
                ImGuiNET.ImGui.Begin("##orders-ce4970-order", ImGuiNET.ImGuiWindowFlags.NoDecoration | ImGuiNET.ImGuiWindowFlags.NoMove | ImGuiNET.ImGuiWindowFlags.NoSavedSettings);
                tab.Draw(ctx, "o");
                ImGuiNET.ImGui.End();
            });
        }
        Step(null, 6);
        Assert.True(NodeEditor.Core.Widgets.KitProbe.TryGet(NodeEditor.Core.Widgets.KitProbe.ListBody, out var bMin, out var bMax), "the task row");
        float cx = (bMin.X + bMax.X) * 0.5f, cy = (bMin.Y + bMax.Y) * 0.5f;
        Step(io => io.AddMousePosEvent(cx, cy), 2); Step(io => { io.AddMousePosEvent(cx, cy); io.AddMouseButtonEvent(0, true); }); Step(io => { io.AddMousePosEvent(cx, cy); io.AddMouseButtonEvent(0, false); }, 4);
        var forms = (System.Collections.IDictionary)typeof(OrdersTab).GetField("_forms", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(tab)!;
        var session = ((Hrot.Presentation.Behavior.BehaviorParamsEditor)forms[task.TaskId]!).Session!;
        var drawer = Hrot.Presentation.Behavior.BehaviorParamsForm.DrawerFor(session)!;
        var radius = Fdp.Presentation.Editing.ComponentEditDrawer.FieldsOwner(session.Document.Root)!.Children.First(c => c.Name == "SearchRadius");
        output.WriteLine($"cell text '{drawer.CellTextOf(radius)}'");
        Assert.True(drawer.CellReadsDefault(radius), "Search radius 0 reads default, not a bare 0");
    }

    /// <summary>⭐ CE-4984 (T4, found live by the coordinator) — the person's path: a plan's <i>Defend</i> ORDER in the real Orders tab (the neutral
    /// <c>DefendOrder</c>, not a play DTO) offers <i>Pick sector on map</i> and its NoFire chooser is narrowed to drawn areas. 🔴 Red-proof: drop
    /// <c>[SectorFields]</c> from <c>DefendOrder</c> ⇒ no sector row ⇒ red.</summary>
    [SkippableFact]
    public void CE4984_TheDefendOrder_InTheOrdersTab_OffersPickSector_AndAnAreaOnlyNoFire()
    {
        Skip.IfNot(Hrot.Editor.UiFrameRail.UiFrameHarness.IsAvailable(), Hrot.Editor.UiFrameRail.UiFrameHarness.UnavailableReason);
        using var world = new Fdp.Core.EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        world.RegisterComponent<MissionPlanQueue>();
        var unit = world.CreateEntity(); world.AddComponent(unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity(5));
        world.SetDisType(unit, new Fdp.Core.DISEntityType { Kind = 11, Domain = 1, Country = 0, Category = 1, Subcategory = 2 });
        var task = new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Defend" };
        var svc = new FakeMissions { Plan = new MissionPlan { Tasks = { task } } };
        var broker = new Hrot.Presentation.Facades.MapPickBroker(() => null);
        var tab = new OrdersTab(() => svc, () => world, pick: () => broker);
        Assert.Equal(typeof(Hrot.AI.Behaviors.Orders.DefendOrder), tab.ParamsTypeOfTask(task.BehaviorId));
        var ctx = new DetailsContext(Hrot.Editor.AiShared.Selection.SelectionOrigin.Unknown, Array.Empty<Hrot.Editor.AiShared.Selection.IAssetSubSelection>(), new[] { unit }, null, "Scenario", Hrot.Editor.AiShared.Variables.VariableRunState.Planning);
        using var frame = Hrot.Editor.UiFrameRail.UiFrameHarness.Begin(900, 700);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        void Step(Action<ImGuiNET.ImGuiIOPtr>? input = null, int n = 1)
        {
            for (int i = 0; i < n; i++) frame.Step(() =>
            {
                input?.Invoke(ImGuiNET.ImGui.GetIO());
                ImGuiNET.ImGui.SetNextWindowPos(new System.Numerics.Vector2(0, 0)); ImGuiNET.ImGui.SetNextWindowSize(new System.Numerics.Vector2(880, 680));
                ImGuiNET.ImGui.Begin("##orders-ce4984", ImGuiNET.ImGuiWindowFlags.NoDecoration | ImGuiNET.ImGuiWindowFlags.NoMove | ImGuiNET.ImGuiWindowFlags.NoSavedSettings);
                tab.Draw(ctx, "o");
                ImGuiNET.ImGui.End();
            });
        }
        Step(null, 6);
        Assert.True(NodeEditor.Core.Widgets.KitProbe.TryGet(NodeEditor.Core.Widgets.KitProbe.ListBody, out var bMin, out var bMax), "the task row");
        float cx = (bMin.X + bMax.X) * 0.5f, cy = (bMin.Y + bMax.Y) * 0.5f;
        Step(io => io.AddMousePosEvent(cx, cy), 2); Step(io => { io.AddMousePosEvent(cx, cy); io.AddMouseButtonEvent(0, true); }); Step(io => { io.AddMousePosEvent(cx, cy); io.AddMouseButtonEvent(0, false); }, 4);
        var forms = (System.Collections.IDictionary)typeof(OrdersTab).GetField("_forms", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(tab)!;
        var session = ((Hrot.Presentation.Behavior.BehaviorParamsEditor)forms[task.TaskId]!).Session!;
        Assert.NotNull(Hrot.Presentation.Behavior.BehaviorParamsForm.SectorRowFor(session));   // the row the form draws "Pick sector on map" in
        var noFire = Fdp.Presentation.Editing.ComponentEditDrawer.FieldsOwner(session.Document.Root)!.Children.First(c => c.Name == "NoFire");
        var pick = Assert.Single(noFire.Metadata.CustomAttributes.OfType<Fdp.Toolkit.Behavior.Attributes.MapPickableEntityAttribute>());
        Assert.Equal(new[] { "tactical_graphics" }, pick.FilterPresets);
    }

    /// <summary>⭐ CE-4984 ② — the coordinator's wider worry, made a rail: the Orders tab edits a plan task as its NEUTRAL order DTO, so a form
    /// attribute that only a PLAY DTO carries never reaches the person. For every <c>[Order]</c> DTO and every play that fulfils it (R-8300):
    /// <c>[SectorFields]</c> on any play ⇒ on the neutral DTO; every picker attribute (<c>Fdp.Toolkit.Behavior.Attributes</c>) on a play's field
    /// ⇒ on the neutral field of the same name. 🔴 Red-proof: drop NoFire's <c>[MapPickableEntity]</c> from <c>DefendOrder</c> ⇒ red.</summary>
    [Fact]
    public void CE4984_EveryNeutralOrderDto_CarriesThePickerAttributes_OfThePlaysThatFulfilIt()
    {
        var plays = typeof(Hrot.AI.Behaviors.Orders.OrderKind).Assembly;   // loaded BEFORE the registry scans
        var registry = Hrot.Map.Definitions.Behavior.ParamsDtoRegistry.Default;
        var missing = new System.Collections.Generic.List<string>();
        int pairs = 0;
        foreach (var neutral in plays.GetTypes())
        {
            var order = System.Reflection.CustomAttributeExtensions.GetCustomAttribute<Hrot.Map.Definitions.Behavior.Orders.OrderAttribute>(neutral);
            if (order == null) continue;
            foreach (var play in registry.Behaviors.Where(b => registry.OrderNameOf(b.Name) == order.Name))
            {
                if (play.ParamsType is not { } dto || dto == neutral) continue;
                pairs++;
                if (dto.IsDefined(typeof(Hrot.Map.Definitions.Behavior.SectorFieldsAttribute), false) && !neutral.IsDefined(typeof(Hrot.Map.Definitions.Behavior.SectorFieldsAttribute), false))
                    missing.Add($"{neutral.Name}: [SectorFields] (on {dto.Name})");
                foreach (var pf in dto.GetFields())
                {
                    var nf = neutral.GetField(pf.Name);
                    if (nf == null) continue;
                    foreach (var a in pf.GetCustomAttributes(false))
                        if (a.GetType().Namespace == "Fdp.Toolkit.Behavior.Attributes" && !nf.IsDefined(a.GetType(), false))
                            missing.Add($"{neutral.Name}.{nf.Name}: [{a.GetType().Name}] (on {dto.Name})");
                }
            }
        }
        Assert.True(pairs >= 10, $"the walk finds the order / play pairs (not vacuous): {pairs}");
        Assert.True(missing.Count == 0, "a neutral order DTO lacks a form attribute its play carries:\n" + string.Join("\n", missing.Distinct()));
    }

    /// <summary>⭐ CE-4974 (walk 4, Y-1) — a SAVED plan re-opened in the Orders tab keeps its coordinate Position: drawn as its x / y / z, and an edit of
    /// ANOTHER field (Search radius) writes the Position back unchanged. The walk saw <c>0, 0, 0</c> and Apply stored <c>[0,0,0]</c>. 📐 Only <c>SquadDefend</c>
    /// broke: its DTO holds an array (<c>Posts</c>) ⇒ StructEdit deep-clones it through JSON with plain options, and <c>PointLinkJsonConverter</c> wrote the point
    /// in a form its own reader skips. 🔴 Red-proof (compiles): the converter writing through the options' <c>Vector3</c> writer again ⇒ the SquadDefend row reads 0.</summary>
    [SkippableTheory]
    [InlineData("SquadDefend", """{"Position": [635.400024, 69.9999771, 0], "SearchRadius": 8, "Speed": 2, "Left": 0, "Right": 0, "FallBackTo": [0, 0, 0], "Threat": [0, 0, 0], "InitiatedBy": 0, "ShootAndMoveSeconds": 0, "InPlace": false}""")]
    [InlineData("Order.Defend", """{"Position":[635.400024,69.9999771,0],"SearchRadius":8,"Speed":2,"ShootAndMoveSeconds":0,"Left":0,"Right":0,"FallBackTo":[0,0,0],"Threat":[0,0,0],"InPlace":false}""")]
    public void CE4974_AReopenedPlan_KeepsItsCoordinatePosition_WhenAnotherFieldIsEdited(string behaviorId, string saved)
    {
        Skip.IfNot(Hrot.Editor.UiFrameRail.UiFrameHarness.IsAvailable(), Hrot.Editor.UiFrameRail.UiFrameHarness.UnavailableReason);
        using var world = new Fdp.Core.EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        world.RegisterComponent<MissionPlanQueue>();
        var unit = world.CreateEntity(); world.AddComponent(unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity(5));
        world.SetDisType(unit, new Fdp.Core.DISEntityType { Kind = 11, Domain = 1, Country = 0, Category = 1, Subcategory = 2 });
        var task = new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = behaviorId, BehaviorParams = saved };
        var svc = new FakeMissions { Plan = new MissionPlan { Tasks = { task } } };
        var broker = new Hrot.Presentation.Facades.MapPickBroker(() => null);
        var tab = new OrdersTab(() => svc, () => world, pick: () => broker);
        var ctx = new DetailsContext(Hrot.Editor.AiShared.Selection.SelectionOrigin.Unknown, Array.Empty<Hrot.Editor.AiShared.Selection.IAssetSubSelection>(), new[] { unit }, null, "Scenario", Hrot.Editor.AiShared.Variables.VariableRunState.Planning);
        using var frame = Hrot.Editor.UiFrameRail.UiFrameHarness.Begin(900, 700);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        void Step(Action<ImGuiNET.ImGuiIOPtr>? input = null, int n = 1)
        {
            for (int i = 0; i < n; i++) frame.Step(() =>
            {
                input?.Invoke(ImGuiNET.ImGui.GetIO());
                ImGuiNET.ImGui.SetNextWindowPos(new System.Numerics.Vector2(0, 0)); ImGuiNET.ImGui.SetNextWindowSize(new System.Numerics.Vector2(880, 680));
                ImGuiNET.ImGui.Begin("##orders-ce4974", ImGuiNET.ImGuiWindowFlags.NoDecoration | ImGuiNET.ImGuiWindowFlags.NoMove | ImGuiNET.ImGuiWindowFlags.NoSavedSettings);
                tab.Draw(ctx, "o");
                ImGuiNET.ImGui.End();
            });
        }
        Step(null, 6);
        Assert.True(NodeEditor.Core.Widgets.KitProbe.TryGet(NodeEditor.Core.Widgets.KitProbe.ListBody, out var bMin, out var bMax), "the task row");
        float cx = (bMin.X + bMax.X) * 0.5f, cy = (bMin.Y + bMax.Y) * 0.5f;
        Step(io => io.AddMousePosEvent(cx, cy), 2); Step(io => { io.AddMousePosEvent(cx, cy); io.AddMouseButtonEvent(0, true); }); Step(io => { io.AddMousePosEvent(cx, cy); io.AddMouseButtonEvent(0, false); }, 4);
        var forms = (System.Collections.IDictionary)typeof(OrdersTab).GetField("_forms", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(tab)!;
        var session = ((Hrot.Presentation.Behavior.BehaviorParamsEditor)forms[task.TaskId]!).Session!;
        var fields = Fdp.Presentation.Editing.ComponentEditDrawer.FieldsOwner(session.Document.Root)!;
        var position = fields.Children.First(c => c.Name == "Position");
        output.WriteLine($"shown Position: {position.Binding?.GetBoxed()} · params now: {svc.Plan.Tasks[0].BehaviorParams}");
        Assert.Equal(635.4f, ((Fdp.Toolkit.Replication.PointLink)position.Binding!.GetBoxed()!).Local.X, 1);

        fields.Children.First(c => c.Name == "SearchRadius").Binding!.SetBoxed(12f);   // edit ANOTHER field
        Step(null, 3);
        string written = ((Hrot.Presentation.Behavior.BehaviorParamsEditor)forms[task.TaskId]!).Session is { } s2 ? Hrot.Presentation.Behavior.BehaviorParamsForm.CommitToJson(s2, tab.ParamsTypeOfTask(behaviorId)!) : "";
        output.WriteLine($"after the edit: {written}");
        Assert.Contains("635.4", written);
        Assert.Contains("\"SearchRadius\":12", written);
    }

    /// <summary>⭐ CE-4958 (U-7, LC-30) — <i>Jump</i> restarts a RUNNING plan: offered Live (running or paused), never in Edit or a replay.
    /// 🔴 Red-proof (compiles): <c>JumpOffered</c> returning true ⇒ the Edit row fails.</summary>
    [Fact]
    public void CE4958_Jump_IsOfferedOnlyWhileTheExerciseRuns()
    {
        Assert.True(OrdersTab.JumpOffered(Hrot.Editor.AiShared.Variables.VariableRunState.Running));
        Assert.True(OrdersTab.JumpOffered(Hrot.Editor.AiShared.Variables.VariableRunState.Paused));
        Assert.False(OrdersTab.JumpOffered(Hrot.Editor.AiShared.Variables.VariableRunState.Planning));
        Assert.False(OrdersTab.JumpOffered(Hrot.Editor.AiShared.Variables.VariableRunState.Replay));
    }

    /// <summary>⭐ CE-18035 (tutorial) — a plan is staged until <i>Apply</i>, so the tab says where <i>Apply</i> and <i>Revert</i> are, whether each can be pressed, and why not. 🔴 Red-proof (compiles): <c>Enabled</c>
    /// published as always true ⇒ the untouched plan's buttons read pressable ⇒ red.</summary>
    [SkippableFact]
    public void CE18035_ApplyAndRevert_ArePublished_WithWhetherTheyCanBePressed_AndWhyNot()
    {
        Skip.IfNot(Hrot.Editor.UiFrameRail.UiFrameHarness.IsAvailable(), Hrot.Editor.UiFrameRail.UiFrameHarness.UnavailableReason);
        using var world = new Fdp.Core.EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        world.RegisterComponent<MissionPlanQueue>();
        var unit = world.CreateEntity(); world.AddComponent(unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity(5));
        var svc = new FakeMissions { Plan = new MissionPlan { Tasks = { new MissionTask { TaskId = Guid.NewGuid(), BehaviorId = "Order.Move" } } } };
        var tab = new OrdersTab(() => svc, () => world);
        var ctx = new DetailsContext(Hrot.Editor.AiShared.Selection.SelectionOrigin.Unknown, Array.Empty<Hrot.Editor.AiShared.Selection.IAssetSubSelection>(), new[] { unit }, null, "Scenario", Hrot.Editor.AiShared.Variables.VariableRunState.Planning);
        using var frame = Hrot.Editor.UiFrameRail.UiFrameHarness.Begin(900, 600);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        (bool Apply, bool Revert, string? Why) Shown()
        {
            for (int i = 0; i < 2; i++) frame.Step(() => { ImGuiNET.ImGui.Begin("##ce18035"); tab.Draw(ctx, "o"); ImGuiNET.ImGui.End(); });
            var b = OrdersTab.ButtonRects;
            Assert.Equal(new[] { "Apply", "Revert" }, b.Select(x => x.Label));
            Assert.All(b, x => Assert.True(x.Max.X > x.Min.X && x.Max.Y > x.Min.Y));
            return (b[0].Enabled, b[1].Enabled, b[0].Refusal);
        }
        Assert.Equal((false, false, (string?)null), Shown());                  // nothing changed: nothing to press
        tab.Draft!.Tasks.Add(OrdersPlanEdits.NewWait()); tab.Touch();
        Assert.Equal((true, true, (string?)null), Shown());
        tab.Draft!.Tasks.Clear(); tab.Draft.Tasks.Add(new MissionTask { TaskId = Guid.NewGuid() }); tab.Touch();   // a Wait with no condition: refused, and it says why
        var (apply, revert, why) = Shown();
        Assert.False(apply); Assert.True(revert); Assert.False(string.IsNullOrEmpty(why));
    }
}
