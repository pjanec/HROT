using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Replication.Components;
using Hrot.Core.Mission;
using MissionTask = Hrot.Core.Mission.MissionTask;
using MissionPlan = Hrot.Core.Mission.MissionPlan;
using Hrot.UI.Common.Facades;
using Hrot.Editor.AiShared.Variables;
using ImGuiNET;
using NodeEditor.Core.Widgets;

namespace Hrot.Editor.AiShared.Shell;

/// <summary>
/// ⭐ P-7 / CE-4303 slice 7a (docs/UX/DESIGN_Mission_Plan_Editor.md §5.11, D8) — the <b>Orders</b> Details tab: the selected unit's plan as sentences
/// (<see cref="OrdersPlanModel"/>), the running task marked, and <i>Jump</i> / <i>Stop</i> through the ONE mission facade every host already passes
/// (<see cref="IMissionEditorService"/>). ⭐ On the shared Details bundle, so every host shows the same tab. ⭐ 7b: a draft per unit — reorder, remove, <i>+ Add task</i>
/// (Wait first, the unit's orders, its behaviours), the <i>then</i> presets and <i>give up after</i>, Apply = the whole plan with its base version. 7d: the three <c>MissionPanel</c> windows/views are retired — this tab is the only plan editor.
/// </summary>
public sealed class OrdersTab : IDetailsViewInstance
{
    private readonly Func<IMissionEditorService?> _missions;
    private readonly Func<EntityRepository?> _world;

    private readonly Func<Fdp.Presentation.Editing.IMapPickContext?>? _pick;
    private readonly Func<string, Type?>? _paramsTypeOf;

    /// <param name="pick">the host's map pick (a field's pick on the map); null ⇒ no pick.</param>
    /// <param name="paramsTypeOf">the host's behaviour → params type (its registry also knows blueprint behaviours); null ⇒ the declared contracts.</param>
    /// <param name="host">⭐ P-8 8b — the host's actions: the picker's <i>New rule…</i> asks <c>AddRuleAboutUnit</c> (the Rules gallery with this unit
    /// filled in, bound by the RulesBundle on every host); null ⇒ the entry is greyed.</param>
    public OrdersTab(Func<IMissionEditorService?> missions, Func<EntityRepository?> world,
                     Func<Fdp.Presentation.Editing.IMapPickContext?>? pick = null, Func<string, Type?>? paramsTypeOf = null, Func<Hrot.Common.Interactions.HostActions?>? host = null,
                     Func<NodeEditor.UI.Picker.PickerRegistry?>? pickers = null, Func<int>? openings = null)
    { _openings = openings; _missions = missions; _world = world; _pick = pick; _paramsTypeOf = paramsTypeOf; _host = host; _pickers = pickers; }

    // ⭐ CE-4359 — the host's picker registry: with one, <i>+ Add task</i> opens the TASK PICKER (the ONE PickerWindow); without (a rail, a lightweight host) the plain popup below stays.
    private readonly Func<NodeEditor.UI.Picker.PickerRegistry?>? _pickers;
    private volatile Hrot.Presentation.Orders.TaskPick? _picked;   // the picker answers by callback, later: taken on the next frame
    private (Entity Entity, EntityRepository World)? _pickFor;

    private readonly Func<Hrot.Common.Interactions.HostActions?>? _host;

    /// <summary>⭐ P-8 8b — the picker's <i>New rule…</i> can ask this host (it was handed the host's actions — the forwarding rail).</summary>
    public bool OffersNewRule => _host?.Invoke() != null;

    /// <summary>⭐ P-8 8b — the rules and phases the picker offers, read now from <paramref name="w"/> (rails; the draw reads them at most once a second).</summary>
    public IReadOnlyList<(int Net, string Title, int Phase)> RuleChoicesOf(EntityRepository w) { _choicesAt = long.MinValue; RefreshChoices(w); return _rules; }

    /// <summary>
    /// ⭐ 7b — a task's params type: an order's is its DTO from the ONE order registry (<c>OrderMenu</c>, the lookup G1 resolves its references
    /// by); a behaviour's the host's lookup (or the declared contracts). Null ⇒ the task has no fields.
    /// </summary>
    public Type? ParamsTypeOfTask(string? behaviourId)
    {
        if (string.IsNullOrEmpty(behaviourId)) return null;
        if (behaviourId.StartsWith("Order.", StringComparison.Ordinal))
            return Hrot.Common.Orders.OrderMenu.TryGetByName(behaviourId.Substring("Order.".Length), out var o) ? o.Dto : null;
        return _paramsTypeOf?.Invoke(behaviourId) ?? Hrot.Presentation.Behavior.BehaviorParamsForm.ParamsTypeOf(behaviourId, null);
    }

    private readonly StructEdit.Core.IComponentEditService _editService = Fdp.Presentation.Editing.ComponentEditServices.CreateBuilder().Build();
    private readonly Dictionary<Guid, Hrot.Presentation.Behavior.BehaviorParamsEditor> _forms = new();
    private readonly Dictionary<Guid, Fdp.Presentation.Editing.ConditionEditor> _conditions = new();
    /// <summary>⭐ P-7 7d — each task's own view of the shared pick context (<c>$.tasks[&lt;id&gt;]</c> and its <c>.then</c>), cached so a frame allocates nothing.
    /// ⛔ Unscoped, every task's form keyed its picks on the same <c>$.X</c> ⇒ a pick answered whichever task asked first (the retired panel scoped them).</summary>
    private readonly Dictionary<Guid, (Fdp.Presentation.Editing.IMapPickContext Inner, Fdp.Presentation.Editing.IMapPickContext Fields, Fdp.Presentation.Editing.IMapPickContext Then)> _scopes = new();
    private readonly HashSet<Guid> _advanced = new();

    /// <summary>The rows the last frame drew (a rail reads them).</summary>
    public IReadOnlyList<OrdersTaskRow> LastRows { get; private set; } = Array.Empty<OrdersTaskRow>();

    /// <summary>The rows for <paramref name="entity"/>, read now (headless).</summary>
    /// <summary>7b — a unit with no plan still gets the tab when it can be ordered (an order offered for its type) and the host has the facade.</summary>
    public bool CanTakeAPlan(Entity entity) => _missions() != null && WouldTakeAPlan(entity);

    /// <summary>⭐ B-11 A7 — the unit could be ordered (an order offered for its type), whether or not THIS host binds the facade: what lets the tab be GREYED
    /// ("not available on this station") on a host without one, instead of missing.</summary>
    public bool WouldTakeAPlan(Entity entity)
        => _world() is { } w && w.IsAlive(entity) && w.HasComponent<NetworkIdentity>(entity)
           && Hrot.Common.Actions.Actors.IsActor(w, entity)   // ⭐ CE-6592 — THE one actor test: a minefield / area / route / house / lift car takes no plan (its DIS type may still match an order's mask)
           && Hrot.Common.Orders.OrderMenu.OfferedFor(w.GetDisType(entity)).Count > 0;

    public IReadOnlyList<OrdersTaskRow> RowsFor(Entity entity)
    {
        if (_missions() is not { } svc || _world() is not { } w || !w.IsAlive(entity) || !w.HasComponent<NetworkIdentity>(entity)) return Array.Empty<OrdersTaskRow>();
        int net = w.GetComponentRO<NetworkIdentity>(entity).Value;
        var (plan, _) = svc.GetMissionSnapshot(net);
        MissionPlanQueue? queue = w.IsComponentTypeRegistered<MissionPlanQueue>() && w.HasComponent<MissionPlanQueue>(entity) ? w.GetComponentRO<MissionPlanQueue>(entity) : null;
        RefreshChoices(w);
        return OrdersPlanModel.RowsOf(plan, queue, Fdp.Toolkit.Scenario.LiveRefScope.Of(w), RuleWords);
    }

    // ── 7b: the draft the user edits (one per selected unit), applied as ONE plan with its base version ─────────────────────
    private int _draftNet;
    private Guid _draftGuid;   // ⭐ CE-6640
    private int _draftOpening;   // ⭐ CE-18091
    private readonly Func<int>? _openings;
    private MissionPlan? _draft;
    private long _baseVersion;
    private bool _dirty;
    private int _openNew = -1;   // the row to open on the next draw (CE-6592)
    private string? _status;

    /// <summary>The draft being edited (a rail reads and drives it), or null.</summary>
    public MissionPlan? Draft => _draft;
    public bool Dirty => _dirty;

    /// <summary>Starts (or keeps) the draft of <paramref name="net"/> from the service's snapshot.</summary>
    public MissionPlan EnsureDraft(int net) => EnsureDraft(net, Guid.Empty);

    /// <summary>
    /// ⭐ CE-6640 (found walking tutorial T24) — the draft belongs to ONE entity: its network id AND its GUID. ⛔ Keyed by the id alone, a draft outlived a
    /// scenario switch — ids restart at 1001 in every scenario, so the new scenario's #1007 (a Bradley) showed the old #1007's order (a rifleman's Move), and Apply
    /// would have sent it. <paramref name="guid"/> is the entity's <c>EntityGuid</c> (unique across scenarios); <see cref="Guid.Empty"/> = none known.
    /// </summary>
    /// <remarks>⭐ CE-18091 (tutorial T84) — and to ONE opening of the scenario (the host's count): the SAME scenario loaded again with its edits discarded has the same ids, GUIDs and even entity
    /// handles, so the old draft came back over the fresh plan and its Apply was a conflict. A Preview is no opening: a draft survives it.</remarks>
    public MissionPlan EnsureDraft(int net, Guid guid)
    {
        int opening = _openings?.Invoke() ?? 0;
        if (_draft != null && _draftNet == net && _draftGuid == guid && _draftOpening == opening) return _draft;
        if (_draftOpening != opening) Conflicted = false;
        _draftGuid = guid; _draftOpening = opening;
        var (plan, version) = _missions()?.GetMissionSnapshot(net) ?? (null, 0);
        _draft = plan is null ? new MissionPlan() : OrdersPlanEdits.Copy(plan);
        _draftNet = net; _baseVersion = version; _dirty = false; _status = null;
        return _draft;
    }

    private int _seenNet;
    private long _seenVersion;

    /// <summary>
    /// ⭐ CE-18041 (found walking tutorial T35) — an UNEDITED draft follows its unit's plan: when the plan's version moved (a <i>Paste plan</i>, another station, an undo) the draft is dropped and
    /// re-read. ⛔ An edited one is kept — its Apply answers the conflict (7c: Reload / Overwrite). 📐 Before: a right-click selects the unit, the tab read its empty plan, the paste landed, and
    /// the tab went on saying "No plan". Called each frame with the executor's own version: 0 B, and one re-read per change.
    /// </summary>
    public void FollowPlan(int net, long version)
    {
        if (_seenNet == net && _seenVersion == version) return;
        _seenNet = net; _seenVersion = version;
        if (_draft != null && _draftNet == net && !_dirty && _pending is null && !Conflicted && version != _baseVersion) _draft = null;
    }

    /// <summary>Marks the draft changed (a rail calls it after an edit it made).</summary>
    public void Touch() => _dirty = true;

    /// <summary>Applies the draft: the WHOLE plan with its base version through the one facade (D9); refused while a task cannot run.</summary>
    public string? Apply()
    {
        if (_draft is null || _missions() is not { } svc || _draftNet == 0) return "nothing to apply";
        if (OrdersPlanEdits.RefusalOf(_draft) is { } why) return _status = why;
        var sent = OrdersPlanEdits.Copy(_draft);
        _pending = svc.CommitMissionAsync(_draftNet, sent, _baseVersion);   // settled on the UI thread (PollCommit), never from a continuation
        _dirty = false;
        _status = "sent…";
        return null;
    }

    private System.Threading.Tasks.Task<Hrot.UI.Common.Models.MissionCommitResult>? _pending;

    /// <summary>Settles a finished commit: its result shown, the draft re-read from the snapshot (the new version). Called each frame by Draw.</summary>
    public void PollCommit()
    {
        if (_pending is not { IsCompleted: true } done) return;
        _pending = null;
        var r = done.IsCompletedSuccessfully ? done.Result : null;
        _status = r is null ? "the commit failed" : r.Success ? $"applied (version {r.NewVersion})" : $"not applied — {r.ErrorMessage}";
        Conflicted = r is { Success: false, Conflict: true };   // ⭐ 7c — the draft is KEPT: the user picks Reload or Overwrite
        if (r is { Success: true }) _draft = null;
    }

    /// <summary>⭐ P-7 7c (D9) — the last commit was refused because the plan changed since it was opened.</summary>
    public bool Conflicted { get; private set; }

    /// <summary>⭐ 7c — <i>Reload</i>: drops the draft; the tab re-reads the plan as it is now.</summary>
    public void Reload() { _draft = null; Conflicted = false; _status = null; }

    /// <summary>⭐ 7c — <i>Overwrite</i>: sends the draft again over the plan as it is NOW (its current version as the base).</summary>
    public string? Overwrite()
    {
        if (!Conflicted || _missions() is not { } svc) return "nothing to overwrite";
        _baseVersion = svc.GetMissionSnapshot(_draftNet).Version;
        Conflicted = false;
        return Apply();
    }

    /// <summary>⭐ CE-4958 (U-7, LC-30) — <i>Jump</i> restarts a running plan at a task: only while the exercise runs (Live, running or paused), never in Edit or a replay.</summary>
    internal static bool JumpOffered(VariableRunState mode) => mode is VariableRunState.Running or VariableRunState.Paused;

    public void Draw(DetailsContext context, string idScope)
    {
        ThenRects.Clear();   // ⭐ CE-18027 — rebuilt from the 'then' combos this frame actually draws
        ButtonRects.Clear();   // ⭐ CE-18035 — and the plan's buttons
        // ⭐ CE-18034 — measure the open task's own fields too, so a walk can give a Move its destination.
        Hrot.Presentation.Behavior.BehaviorParamsForm.CaptureLayout = true;
        Hrot.Presentation.Behavior.BehaviorParamsForm.ClearLastFieldRects();   // ⭐ CE-18041 — with no task open nothing redraws them: the last unit's fields stayed published
        if (context.Entities.Count != 1 || _world() is not { } w) return;
        var entity = context.Entities[0];
        if (!w.IsAlive(entity) || !w.HasComponent<NetworkIdentity>(entity)) return;
        int net = w.GetComponentRO<NetworkIdentity>(entity).Value;
        PollCommit();
        FollowPlan(net, Hrot.Common.Systems.MissionControlExecutionSystem.VersionOf(w, entity));
        var draft = EnsureDraft(net, w.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.EntityGuid>() && w.HasComponent<Fdp.Toolkit.Scenario.EntityGuid>(entity) ? w.GetComponentRO<Fdp.Toolkit.Scenario.EntityGuid>(entity).Value : Guid.Empty);   // ⭐ CE-6640
        _pickFor = (entity, w);
        if (_picked is { } picked) { _picked = null; AddPicked(draft, picked); }
        MissionPlanQueue? queue = w.IsComponentTypeRegistered<MissionPlanQueue>() && w.HasComponent<MissionPlanQueue>(entity) ? w.GetComponentRO<MissionPlanQueue>(entity) : null;
        // ⭐ CE-3403 — the rows (every task\'s sentence parses its conditions) and the list\'s summaries are rebuilt ONLY when the plan or the queue changed: a steady frame builds nothing (R-2084)
        var queueNow = _dirty ? null : queue;
        uint sig = PlanSignature(draft, queueNow);
        if (!ReferenceEquals(draft, _rowsFor) || sig != _rowsSig)
        {
            _rowsFor = draft; _rowsSig = sig;
            RefreshChoices(w);
            var built = LastRows = OrdersPlanModel.RowsOf(draft, queueNow, Fdp.Toolkit.Scenario.LiveRefScope.Of(w), RuleWords);   // ⭐ CE-15010 — the unit a task waits for by its name
            _summaries.Clear();
            int h = built.Count;
            for (int i = 0; i < built.Count; i++) { string line = built[i].Sentence + (built[i].Problem is { } pr ? "  ! " + pr : ""); _summaries.Add(line); h = Fdp.Core.StableHash.Combine(h, unchecked((int)Fdp.Core.StableHash.Fnv1a32(line)), 0); }
            _summariesHash = h;
        }
        var rows = LastRows;
        var svc = _missions();
        if (rows.Count == 0) ImGui.TextDisabled("No plan — this unit runs its standing behaviour.");
        // ⭐ CE-3494 (R-3117, DESIGN_Unit_Intent.md §5 D) — a plan AND an authored intent task: the plan owns the task slot, so the intent's task never
        //   starts (the ingress drops it). Say so, and offer to remove it — the one fix (R8: one source for the task).
        if (rows.Count > 0 && w.TryGetTable(typeof(UnitIntent), out _) && w.HasManagedComponent<UnitIntent>(entity)
            && ((Fdp.ModuleHost.Abstractions.ISimulationView)w).GetManagedComponentRO<UnitIntent>(entity) is { Behavior: { } intentTask } intent)
        {
            ImGui.TextColored(ColourOf(OrdersTaskState.Held), $"This unit's intent also sets a task ({intentTask.Name}) — the plan's first task replaces it; the intent's task never starts.");
            if (ImGui.SmallButton("Remove the intent task"))
            {
                var next = intent with { Behavior = null };
                if (next.Sop is null && next.Roe is null) w.RemoveComponent<UnitIntent>(entity);
                else w.SetManagedComponent(entity, next);
            }
        }
        // ⭐ CE-3395 — the plan\'s tasks are the kit\'s LIST block: one summary row per task (⋮⋮ drag · number · state glyph · the sentence · ⋮ menu), the task\'s fields / then / give-up open under the row; Add at the end opens the add menu.
        // The ops go to the EXISTING draft edits (OrdersPlanEdits.Move, draft.Tasks.RemoveAt, the add menu\'s NewWait / NewOrder / NewBehaviour).
        int hash = _summariesHash;
        ListBlock.Begin("tasks", _summaries, TaskOptions, hash);
        if (_openNew >= 0 && _openNew < rows.Count) { ListBlock.SetOpen(_openNew, true); _openNew = -1; }   // ⭐ CE-6592 — a task just added opens: its fields are what comes next
        for (int v = 0; v < ListBlock.VisibleCount; v++)
        {
            int i = ListBlock.VisibleIndex(v);
            if (i >= rows.Count) break;
            var r = rows[i];
            var task = draft.Tasks[i];
            bool open = ListBlock.ItemBegin(i, new IconGlyph(GlyphOf(r.State), ColourOf(r.State)));   // a dot in the task's state colour (⭐ CE-3494: an hourglass when held, a cross when faulted)
            if (r.Problem is { } why) { ImGui.TextColored(new System.Numerics.Vector4(1f, 0.55f, 0.2f, 1f), "⚠ " + why); }
            if (!_dirty && r.State is OrdersTaskState.Planned && svc != null && queue != null && JumpOffered(context.Mode))   // ⭐ CE-4958 (U-7): Jump moves a RUNNING plan — in Edit nothing runs
            {
                if (ImGui.SmallButton("Jump")) _ = svc.SendControlCommandAsync(net, eMissionCommandType.CMD_JUMP_TO_TASK, r.TaskId);
            }
            // ⭐⭐ CE-3494 (R-3115, DESIGN_Unit_Intent.md §5 D) — a HELD plan waits for the user: Resume plan restarts the held task (and ends the order
            //   that holds it); a FAULTED task offers Retry — the same jump to the current task.
            if (r.State is OrdersTaskState.Held)
            {
                // ⭐ CE-3494 (review F-20) — the order may have ENDED (it finished, or a clear): the plan stays held and the unit runs its SOP; say so
                bool orderRuns = w.IsComponentTypeRegistered<BehaviorState>() && w.HasComponent<BehaviorState>(entity)
                    && w.GetComponentRO<BehaviorState>(entity).Origin == BehaviorOrigin.Operator;
                ImGui.TextColored(ColourOf(OrdersTaskState.Held), orderRuns ? "Held by an operator's order" : "Held — the operator's order has ended; the unit runs its SOP");
                if (!_dirty && svc != null && queue != null)
                {
                    ImGui.SameLine();
                    if (ImGui.SmallButton("Resume plan")) _ = svc.SendControlCommandAsync(net, eMissionCommandType.CMD_JUMP_TO_TASK, r.TaskId);
                    if (ImGui.IsItemHovered()) ImGui.SetTooltip("Restart this task and end the order that holds the plan.");
                }
            }
            else if (r.State is OrdersTaskState.Halted)
            {
                ImGui.TextColored(ColourOf(OrdersTaskState.Failed), "Failed — the behaviour faulted");
                if (!_dirty && svc != null && queue != null)
                {
                    ImGui.SameLine();
                    if (ImGui.SmallButton("Retry")) _ = svc.SendControlCommandAsync(net, eMissionCommandType.CMD_JUMP_TO_TASK, r.TaskId);
                }
            }
            if (open)
            {
                if (DrawFields(task)) _dirty = true;
                if (DrawThen(task, entity, net)) _dirty = true;
                if (DrawGiveUp(task)) _dirty = true;
            }
            ListBlock.ItemEnd();
        }
        var taskOp = ListBlock.End();
        ApplyTaskOp(draft, taskOp);

        if (ImGui.BeginPopup("orders_add"))
        {
            _addMenu.Clear();   // ⭐ CE-4350 — what this popup lists (a rail reads it); only while the popup is open
            _addMenu.Add("Wait");
            if (ImGui.Selectable("Wait")) { draft.Tasks.Add(OrdersPlanEdits.NewWait()); _dirty = true; _openNew = draft.Tasks.Count - 1; }   // E9: Wait first
            ImGui.Separator();
            foreach (var o in Hrot.Common.Orders.OrderMenu.OfferedFor(w.GetDisType(entity)))
            {
                _addMenu.Add("Order." + o.Name);
                if (ImGui.Selectable(o.Name)) { draft.Tasks.Add(OrdersPlanEdits.NewOrder(o.Name)); _dirty = true; _openNew = draft.Tasks.Count - 1; }
            }
            if (svc != null)
            {
                var behaviours = svc.GetAvailableBehaviorChoices(net);   // ⭐ CE-4350 — only the behaviours that FIT this entity's class (BehaviorFit)
                if (behaviours.Count > 0) ImGui.Separator();
                for (int b = 0; b < behaviours.Count; b++)
                {
                    _addMenu.Add(behaviours[b].Name);
                    if (ImGui.Selectable(behaviours[b].Name)) { draft.Tasks.Add(OrdersPlanEdits.NewBehaviour(behaviours[b].Name)); _dirty = true; _openNew = draft.Tasks.Count - 1; }
                }
            }
            ImGui.EndPopup();
        }

        string? refusal = OrdersPlanEdits.RefusalOf(draft);
        ImGui.SameLine();
        ImGui.BeginDisabled(!_dirty || refusal != null || svc == null);
        if (ImGui.Button("Apply")) Apply();
        // ⭐⭐ CE-18035 — the plan is STAGED until Apply: `CommitMissionAsync` publishes the intent and only then does
        //   `MissionPlanQueue` gain the task. 📌 Measured: a Move authored and a destination picked left `TaskCount: 0`
        //   and saved NO plan — because nothing had pressed this. ⇒ publish it (and Revert), with whether it is ENABLED
        //   and any refusal, so a walk can press it or SAY WHY it cannot.
        ButtonRects.Add(("Apply", !(!_dirty || refusal != null || svc == null), refusal,
            ImGui.GetItemRectMin(), ImGui.GetItemRectMax()));
        ImGui.EndDisabled();
        if (refusal != null && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) ImGui.SetTooltip(refusal);
        ImGui.SameLine();
        ImGui.BeginDisabled(!_dirty);
        if (ImGui.Button("Revert")) _draft = null;
        ButtonRects.Add(("Revert", _dirty, null, ImGui.GetItemRectMin(), ImGui.GetItemRectMax()));
        ImGui.EndDisabled();
        if (svc != null && queue != null && !_dirty) { ImGui.SameLine(); if (ImGui.Button("Stop the plan")) _ = svc.SendControlCommandAsync(net, eMissionCommandType.CMD_ABORT_ALL, Guid.Empty); }
        if (Conflicted)
        {
            // ⭐ 7c (D9) — someone else changed this plan: keep mine over theirs, or take theirs
            ImGui.TextColored(new System.Numerics.Vector4(1f, 0.55f, 0.2f, 1f), "The plan was changed by someone else since you opened it.");
            if (ImGui.Button("Reload")) Reload();
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Discard your changes and show the plan as it is now.");
            ImGui.SameLine();
            if (ImGui.Button("Overwrite")) Overwrite();
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Apply your plan over theirs.");
        }
        else if (_status is { } st) ImGui.TextDisabled(st);
    }

    /// <summary>⭐ CE-4359 — opens the task picker for the unit being edited; false when the host has no picker registry (the plain popup opens instead).</summary>
    private bool OpenTaskPicker()
    {
        if (_pickers?.Invoke() is not { } registry || _pickFor is not { } at || _missions() is not { } svc) return false;
        return Hrot.Presentation.Orders.TaskPicker.OpenFor(registry, at.World, at.Entity, svc, pick => _picked = pick);   // ⭐ CE-4954 — the ONE entry (the Brain tab's Assign calls it too)
    }

    /// <summary>⭐ CE-4359 — the picked task joins the draft through the SAME edits the plain popup uses.</summary>
    internal void AddPicked(MissionPlan draft, Hrot.Presentation.Orders.TaskPick pick)
    {
        switch (pick.Kind)
        {
            case Hrot.Presentation.Orders.TaskPickKind.Wait: draft.Tasks.Add(OrdersPlanEdits.NewWait()); break;
            case Hrot.Presentation.Orders.TaskPickKind.Order: draft.Tasks.Add(OrdersPlanEdits.NewOrder(pick.Name)); break;
            default: draft.Tasks.Add(OrdersPlanEdits.NewBehaviour(pick.Name)); break;
        }
        _dirty = true;
        _openNew = draft.Tasks.Count - 1;
    }

    private readonly List<string> _addMenu = new();
    /// <summary>⭐ CE-4350 — the entries "+ Add task" listed the last time its popup was drawn: <c>Wait</c>, <c>Order.&lt;Name&gt;</c> per fitting order, then each fitting behaviour.</summary>
    public IReadOnlyList<string> LastAddMenu => _addMenu;

    private readonly List<string> _summaries = new();
    private MissionPlan? _rowsFor; private uint _rowsSig; private int _summariesHash;

    /// <summary>⭐ CE-3403 — a cheap content signature of the plan and its running state (task ids, behaviours, every trigger\'s type and params, each task\'s state): allocation-free; equal ⇒ the rows are the cached ones.</summary>
    private static uint PlanSignature(MissionPlan plan, MissionPlanQueue? queue)
    {
        uint h = Fdp.Core.StableHash.Add(2166136261u, plan.Tasks.Count);
        for (int i = 0; i < plan.Tasks.Count; i++)
        {
            var t = plan.Tasks[i];
            h = Fdp.Core.StableHash.Add(h, t.TaskId.GetHashCode());
            h = Fdp.Core.StableHash.Add(h, unchecked((int)Fdp.Core.StableHash.Fnv1a32(t.BehaviorId ?? "")));
            var triggers = t.Triggers;
            if (triggers != null)
                for (int k = 0; k < triggers.Count; k++)
                {
                    h = Fdp.Core.StableHash.Add(h, unchecked((int)Fdp.Core.StableHash.Fnv1a32(triggers[k].Type ?? "")));
                    h = Fdp.Core.StableHash.Add(h, unchecked((int)Fdp.Core.StableHash.Fnv1a32(triggers[k].Params ?? "")));
                }
            h = Fdp.Core.StableHash.Add(h, (int)OrdersPlanModel.StateOf(i, queue));
        }
        return h;
    }
    private static readonly ListOptions TaskOptions = new()
    {
        AddLabel = "Add task",
        Disabled = ListCmd.InsertAbove | ListCmd.InsertBelow | ListCmd.Duplicate | ListCmd.Copy | ListCmd.Paste | ListCmd.Reset,   // the edits the plan has: Move · Remove · Add
    };

    /// <summary>The list's op applied to the draft's EXISTING edits (a drag moves by single steps through <see cref="OrdersPlanEdits.Move"/>); <i>Add</i> opens the add menu.</summary>
    internal void ApplyTaskOp(MissionPlan draft, ListOp op)
    {
        switch (op.Kind)
        {
            case ListOpKind.Add: if (!OpenTaskPicker()) ImGui.OpenPopup("orders_add"); break;
            case ListOpKind.Delete when op.Index >= 0 && op.Index < draft.Tasks.Count: draft.Tasks.RemoveAt(op.Index); _dirty = true; break;
            case ListOpKind.MoveUp: OrdersPlanEdits.Move(draft, op.Index, -1); _dirty = true; break;
            case ListOpKind.MoveDown: OrdersPlanEdits.Move(draft, op.Index, +1); _dirty = true; break;
            case ListOpKind.Move:
            {
                int at = op.Index;
                while (at < op.Target) { OrdersPlanEdits.Move(draft, at, +1); at++; }
                while (at > op.Target) { OrdersPlanEdits.Move(draft, at, -1); at--; }
                _dirty = op.Index != op.Target || _dirty;
                break;
            }
        }
    }

    /// <summary>⭐ P-7 7d — the pick context scoped to one task (its fields, or its <i>then</i> condition); null when the host gives none.</summary>
    internal Fdp.Presentation.Editing.IMapPickContext? PickFor(Guid taskId, bool then)
    {
        if (_pick?.Invoke() is not { } inner) return null;
        if (!_scopes.TryGetValue(taskId, out var s) || !ReferenceEquals(s.Inner, inner))
        {
            var scope = "$.tasks[" + taskId.ToString("N") + "]";
            _scopes[taskId] = s = (inner, new Fdp.Presentation.Editing.ScopedMapPickContext(inner, scope), new Fdp.Presentation.Editing.ScopedMapPickContext(inner, scope + ".then"));
        }
        return then ? s.Then : s.Fields;
    }

    /// <summary>The task's own fields (an order's target / place, a behaviour's params) through the ONE params form; an edit rewrites its params JSON.</summary>
    private bool DrawFields(MissionTask task)
    {
        if (ParamsTypeOfTask(task.BehaviorId) is not { } type) return false;
        if (!_forms.TryGetValue(task.TaskId, out var form)) _forms[task.TaskId] = form = new Hrot.Presentation.Behavior.BehaviorParamsEditor(_editService);
        form.Sync(type, task.BehaviorParams);
        if (form.Session is not { } session) return false;
        Hrot.Presentation.Behavior.BehaviorParamsForm.DrawFields(session, PickFor(task.TaskId, then: false), "fields", unit: _pickFor is { } at && at.World.IsAlive(at.Entity) ? at.World.GetDisType(at.Entity) : null);
        if (form.Edited() is not { } json) return false;
        task.BehaviorParams = json;
        return true;
    }

    // ⭐ P-8 8b (§5.6, mission-plan-detail-visual.svg A) — the picker in the mockup's order: the plain presets, then a phase / a unit's task / a rule,
    //   then Advanced condition… and New rule…. A phase and a rule store the SAME condition (the trigger fired); which one shows is the target's phase.
    /// <summary>
    /// ⭐⭐ CE-18027 — each task's <i>then</i> combo as last drawn: the preset it reads and the rectangle a click lands on.
    /// <para>⭐ Rebuilt every frame by <c>Draw</c>; the Details panel publishes it so an agent can set a hand-over the way a person does.</para>
    /// </summary>
    public static readonly List<(string Preset, System.Numerics.Vector2 Min, System.Numerics.Vector2 Max)> ThenRects = new();

    /// <summary>
    /// ⭐⭐ CE-18035 — the plan's own buttons as last drawn: the label, whether it is ENABLED, the refusal shown on hover,
    /// and the rectangle. ⭐ Apply is what commits a staged plan, so a reader that cannot find it cannot author a plan at all.
    /// </summary>
    public static readonly List<(string Label, bool Enabled, string? Refusal, System.Numerics.Vector2 Min, System.Numerics.Vector2 Max)> ButtonRects = new();

    /// <summary>⭐ CE-6644 — the hover text of the <i>when a unit finishes a task</i> warning.</summary>
    internal const string WaitsForeverTip = "Waits until that unit's task ends. If the unit is lost first (killed, or its task never ends), this never fires — tick \"give up after\" to move on anyway.";

    /// <summary>⭐ CE-6644 — the row warns that it may wait forever: its <i>then</i> waits on another unit's task, and it has no give-up.</summary>
    internal static bool WarnsWaitsForever(MissionTask task)
        => OrdersPlanEdits.ThenOf(task).Preset == ThenPreset.UnitFinishesTask && !OrdersPlanEdits.GiveUpOf(task).HasValue;

    private enum ThenItem { WhenDone, After, UnderFire, StrengthBelow, PhaseBegins, UnitFinishesTask, RuleFires, Advanced, NewRule }
    private static readonly string[] ThenLabels = { "when done", "after", "when under fire", "when strength below", "when a phase begins", "when a unit finishes a task", "when a rule fires", "an advanced condition", "New rule..." };

    /// <summary>The rules (and phases) and the units with a plan the picker offers, read at most once a second (never per frame), with each rule's title / phase.</summary>
    private readonly List<(int Net, string Title, int Phase)> _rules = new();
    private readonly List<(int Net, string Name)> _planUnits = new();
    private long _choicesAt = long.MinValue;

    private void RefreshChoices(EntityRepository w)
    {
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        if (_choicesAt != long.MinValue && now - _choicesAt < System.Diagnostics.Stopwatch.Frequency) return;
        _choicesAt = now;
        _rules.Clear(); _planUnits.Clear();
        foreach (var r in Hrot.UI.Common.Rules.RulesReader.Read(w))
            if (r.Status.Role == Fdp.Toolkit.ScenarioRules.ObjectiveRole.Trigger) _rules.Add((r.NetworkId, r.Status.Title.ToString(), r.Status.Phase));
        _rules.Sort((a, b) => a.Phase != b.Phase ? (a.Phase == 0 ? 1 : b.Phase == 0 ? -1 : a.Phase.CompareTo(b.Phase)) : string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
        if (w.IsComponentTypeRegistered<MissionPlanQueue>())
            foreach (var e in w.Query().With<MissionPlanQueue>().With<NetworkIdentity>().Build())
            {
                int n = w.GetComponentRO<NetworkIdentity>(e).Value;
                string name = w.IsComponentTypeRegistered<Fdp.Core.EntityInfo>() && w.HasComponent<Fdp.Core.EntityInfo>(e)
                    ? w.GetComponentRO<Fdp.Core.EntityInfo>(e).Name.ToString() : $"#{n}";
                _planUnits.Add((n, name));
            }
        _planUnits.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>⭐ CE-13289 — a task row's words for a rule's firing: <i>Phase 1 begins</i> / <i>Contact fires</i>; null = not a known rule.</summary>
    private string? RuleWords(int net)
    {
        foreach (var r in _rules) if (r.Net == net) return r.Phase > 0 ? $"Phase {r.Phase} begins" : $"{r.Title} fires";
        return null;
    }

    /// <summary>⭐ CE-13289 — a phase as the picker names it: <i>Phase 1 Assault</i>; once when its title is just <i>Phase 1</i> (the gallery's default).</summary>
    internal static string PhaseName(int phase, string title)
    {
        string number = "Phase " + phase.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return title.Length == 0 || title == number ? number : title.StartsWith(number, StringComparison.Ordinal) ? title : number + " " + title;
    }

    private string RuleLabel(int net)
    {
        foreach (var r in _rules) if (r.Net == net) return r.Phase > 0 ? PhaseName(r.Phase, r.Title) : r.Title;
        return net > 0 ? $"rule #{net}" : "(pick one)";
    }

    private bool IsPhase(int net) { foreach (var r in _rules) if (r.Net == net) return r.Phase > 0; return false; }

    private Fdp.Toolkit.Replication.EntityLink LinkTo(EntityRepository w, int net) => Hrot.UI.Common.Rules.RuleGallery.LinkTo(net, Hrot.UI.Common.Rules.AuthoredRules.ScopeOf(w));

    private bool DrawThen(MissionTask task, Entity unit, int unitNet)
    {
        if (_world() is not { } w) return false;
        RefreshChoices(w);
        var (preset, number) = OrdersPlanEdits.ThenOf(task);
        if (preset == ThenPreset.Advanced) _advanced.Add(task.TaskId);
        bool advanced = _advanced.Contains(task.TaskId);
        var target = OrdersPlanEdits.TargetOf(task);
        int targetNet = target.Ref.NetworkId;
        ThenItem shown = advanced ? ThenItem.Advanced : preset switch
        {
            ThenPreset.After => ThenItem.After, ThenPreset.UnderFire => ThenItem.UnderFire, ThenPreset.StrengthBelow => ThenItem.StrengthBelow,
            ThenPreset.RuleFires => IsPhase(targetNet) ? ThenItem.PhaseBegins : ThenItem.RuleFires,
            ThenPreset.UnitFinishesTask => ThenItem.UnitFinishesTask,
            _ => ThenItem.WhenDone,
        };
        bool changed = false;
        ImGui.SetNextItemWidth(190);
        int sel = (int)shown;
        bool thenChanged = ImGui.Combo("then", ref sel, ThenLabels, ThenLabels.Length);
        // ⭐⭐ CE-18027 — WHERE the 'then' combo is, and what it currently reads. 📌 A task with no 'then' is where a plan STOPS
        //   (measured on T8a: the APC finished its route and sat at (652,318) for the whole run, CurrentTask 0/2), so this is the
        //   control that decides whether a plan runs at all — and nothing published it. ⛔ `/ui/imgui/activate` does not work on a
        //   combo (CE-18020), so a walker needs the rectangle to click.
        ThenRects.Add((ThenLabels[sel], ImGui.GetItemRectMin(), ImGui.GetItemRectMax()));
        if (thenChanged && sel != (int)shown)
        {
            var item = (ThenItem)sel;
            switch (item)
            {
                case ThenItem.Advanced:
                    _advanced.Add(task.TaskId);   // the condition editor opens on what the task says now (its preset's condition)
                    // ⭐ CE-13289 — a rule / unit not yet picked is no condition: the editor opens blank, not on "Custom: on one thing"
                    if (preset is ThenPreset.RuleFires or ThenPreset.UnitFinishesTask && OrdersPlanEdits.TargetOf(task).Ref.IsNone)
                    { OrdersPlanEdits.WithThen(task, (Fdp.Toolkit.ReplayBrowser.Search.SearchPredicateDto?)null); return true; }
                    return false;
                case ThenItem.NewRule:
                    _host?.Invoke()?.Request(Hrot.Common.Constants.GlobalActionIds.AddRuleAboutUnit, unit);   // the gallery about this unit; the then is unchanged
                    return false;
                case ThenItem.PhaseBegins or ThenItem.RuleFires:
                {
                    _advanced.Remove(task.TaskId);
                    int first = 0;
                    foreach (var r in _rules) if ((r.Phase > 0) == (item == ThenItem.PhaseBegins)) { first = r.Net; break; }
                    OrdersPlanEdits.WithThen(task, OrdersPlanEdits.ThenRuleFires(first > 0 ? LinkTo(w, first) : Fdp.Toolkit.Replication.EntityLink.None));
                    return true;
                }
                case ThenItem.UnitFinishesTask:
                {
                    _advanced.Remove(task.TaskId);
                    int first = 0;
                    foreach (var u in _planUnits) if (u.Net != unitNet) { first = u.Net; break; }
                    OrdersPlanEdits.WithThen(task, OrdersPlanEdits.ThenUnitFinishes(first > 0 ? LinkTo(w, first) : Fdp.Toolkit.Replication.EntityLink.None, 1));
                    return true;
                }
            }
            _advanced.Remove(task.TaskId);
            var p = item switch { ThenItem.After => ThenPreset.After, ThenItem.UnderFire => ThenPreset.UnderFire, ThenItem.StrengthBelow => ThenPreset.StrengthBelow, _ => ThenPreset.WhenDone };
            OrdersPlanEdits.WithThen(task, OrdersPlanEdits.Then(p, p == ThenPreset.After ? 300 : p == ThenPreset.StrengthBelow ? 0.5 : 0));
            changed = true;
            (preset, number) = OrdersPlanEdits.ThenOf(task);
            shown = item;
        }
        if (_advanced.Contains(task.TaskId))
        {
            // ⭐ Advanced condition… — the ONE condition editor, Mission context (E5: its WHO defaults to this unit)
            if (!_conditions.TryGetValue(task.TaskId, out var editor)) _conditions[task.TaskId] = editor = new Fdp.Presentation.Editing.ConditionEditor(Fdp.Toolkit.ReplayBrowser.Search.Conditions.ConditionContexts.Mission);
            Fdp.Toolkit.ReplayBrowser.Search.SearchPredicateDto? dto = OrdersPlanEdits.ConditionOf(task);
            if (editor.Draw("then_condition", ref dto, PickFor(task.TaskId, then: true))) { OrdersPlanEdits.WithThen(task, dto); return true; }
            return changed;
        }
        if (shown is ThenItem.PhaseBegins or ThenItem.RuleFires)
        {
            // which phase / rule (the mockup's ▸ submenu, as a second chooser beside the preset)
            bool phases = shown == ThenItem.PhaseBegins;
            ImGui.SameLine(); ImGui.SetNextItemWidth(200);
            if (ImGui.BeginCombo("##then-rule", RuleLabel(targetNet)))
            {
                foreach (var r in _rules)
                    if ((r.Phase > 0) == phases && ImGui.Selectable($"{(r.Phase > 0 ? PhaseName(r.Phase, r.Title) : r.Title)}##{r.Net}", r.Net == targetNet))
                    { OrdersPlanEdits.WithThen(task, OrdersPlanEdits.ThenRuleFires(LinkTo(w, r.Net))); changed = true; }
                ImGui.EndCombo();
            }
        }
        else if (shown == ThenItem.UnitFinishesTask)
        {
            ImGui.SameLine(); ImGui.SetNextItemWidth(160);
            string unitName = "(pick a unit)";
            foreach (var u in _planUnits) if (u.Net == targetNet) { unitName = u.Name; break; }
            if (ImGui.BeginCombo("##then-unit", unitName))
            {
                foreach (var u in _planUnits)
                    if (u.Net != unitNet && ImGui.Selectable($"{u.Name}##{u.Net}", u.Net == targetNet))
                    { OrdersPlanEdits.WithThen(task, OrdersPlanEdits.ThenUnitFinishes(LinkTo(w, u.Net), (int)Math.Max(1, number))); changed = true; }
                ImGui.EndCombo();
            }
            ImGui.SameLine(); ImGui.AlignTextToFramePadding(); ImGui.TextUnformatted("task"); ImGui.SameLine(); ImGui.SetNextItemWidth(60);
            int n = (int)Math.Max(1, number);
            if (ImGui.InputInt("##then-task", ref n, 1) && n >= 1 && n <= MissionPlanQueue.MaxTasks)
            { OrdersPlanEdits.WithThen(task, OrdersPlanEdits.ThenUnitFinishes(target, n)); changed = true; }
            // ⭐ CE-6644 (DESIGN_Mission_Plan_Editor §5.2) — a chain on another unit's task waits for that task to END: if the unit is lost first (a sapper killed by the charge
            //   he lays), it never fires. Said on the row while the task has no give-up (the way out); constant text, no allocation per frame.
            if (WarnsWaitsForever(task))
            {
                ImGui.SameLine(); ImGui.AlignTextToFramePadding();
                ImGui.TextColored(new System.Numerics.Vector4(0.95f, 0.75f, 0.2f, 1f), Fdp.Presentation.Fonts.IconsFontAwesome6.TriangleExclamation);
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(WaitsForeverTip);
            }
        }
        else if (preset == ThenPreset.After)
        {
            ImGui.SameLine(); ImGui.SetNextItemWidth(80);
            float min = (float)(number / 60.0);
            if (ImGui.DragFloat("min##then", ref min, 0.5f, 0f, 600f, "%.2f")) { OrdersPlanEdits.WithThen(task, OrdersPlanEdits.Then(ThenPreset.After, Math.Max(0, min) * 60.0)); changed = true; }
        }
        else if (preset == ThenPreset.StrengthBelow)
        {
            ImGui.SameLine(); ImGui.SetNextItemWidth(80);
            float pct = (float)(number * 100);
            if (ImGui.DragFloat("%##then", ref pct, 1f, 0f, 100f, "%.0f")) { OrdersPlanEdits.WithThen(task, OrdersPlanEdits.Then(ThenPreset.StrengthBelow, Math.Clamp(pct, 0, 100) / 100.0)); changed = true; }
        }
        return changed;
    }

    private static bool DrawGiveUp(MissionTask task)
    {
        double? giveUp = OrdersPlanEdits.GiveUpOf(task);
        bool on = giveUp.HasValue, changed = false;
        if (ImGui.Checkbox("give up after", ref on)) { OrdersPlanEdits.WithGiveUp(task, on ? 600 : null); changed = true; giveUp = OrdersPlanEdits.GiveUpOf(task); }
        if (giveUp is { } s)
        {
            ImGui.SameLine(); ImGui.SetNextItemWidth(80);
            float min = (float)(s / 60.0);
            if (ImGui.DragFloat("min##giveup", ref min, 0.5f, 0f, 600f, "%.2f")) { OrdersPlanEdits.WithGiveUp(task, Math.Max(0, min) * 60.0); changed = true; }
        }
        return changed;
    }

    /// <summary>⭐ CE-3494 (DESIGN_Unit_Intent.md §5 D) — the row's state glyph: a dot, an hourglass while HELD (waiting for the user), a cross when FAULTED.</summary>
    internal static string GlyphOf(OrdersTaskState s) => s switch
    {
        OrdersTaskState.Held   => "\uf252",   // hourglass
        OrdersTaskState.Halted => "\uf057",   // circle-xmark
        _                      => "\uf111",   // circle
    };

    internal static System.Numerics.Vector4 ColourOf(OrdersTaskState s) => s switch
    {
        OrdersTaskState.Running => new(0.35f, 0.75f, 1f, 1f),
        OrdersTaskState.Done    => new(0.4f, 0.85f, 0.4f, 1f),
        OrdersTaskState.Failed  => new(0.95f, 0.35f, 0.35f, 1f),
        OrdersTaskState.Halted  => new(1f, 0.7f, 0.2f, 1f),   // ⚠ U3 pins a faulted task amber (its red is the 'Failed' line under it)
        OrdersTaskState.Held    => new(0.95f, 0.75f, 0.2f, 1f),   // ⭐ CE-3494 — pending amber (C.PEND)
        _                       => new(0.7f, 0.7f, 0.7f, 1f),
    };

    public void Dispose() { }
}

/// <summary>⭐ P-7 / 7a — the descriptor: offered when ONE selected unit has a plan (rank 32, beside the Rule tab).</summary>
public static class OrdersTabDescriptor
{
    public const string Id = "details.orders";

    public static DetailsViewDescriptor For(Func<IMissionEditorService?> missions, Func<EntityRepository?> world,
                                            Func<Fdp.Presentation.Editing.IMapPickContext?>? pick = null, Func<string, Type?>? paramsTypeOf = null,
                                            Func<Hrot.Common.Interactions.HostActions?>? host = null,
                                            Func<NodeEditor.UI.Picker.PickerRegistry?>? pickers = null, Func<int>? openings = null)
    {
        ArgumentNullException.ThrowIfNull(missions);
        ArgumentNullException.ThrowIfNull(world);
        var instance = new OrdersTab(missions, world, pick, paramsTypeOf, host, pickers, openings);
        return new DetailsViewDescriptor(
            Id:        Id,
            Title:     "Orders",
            Rank:      32,
            AppliesTo: ctx => ctx.Entities.Count == 1 && (instance.RowsFor(ctx.Entities[0]).Count > 0 || instance.WouldTakeAPlan(ctx.Entities[0])),
            Create:    () => instance)
        {
            // ⭐ B-11 A7 (Editing UX §3.6 "order … a brain": Orders group = a side Controller; every mode, view-only on a recording) — declared, not coded
            Requires     = new[] { typeof(NetworkIdentity) },
            Availability = new Hrot.Common.Actions.ActionAvailability(Hrot.Common.Actions.ActionModes.Always, Level: Hrot.Common.Editing.EditingLevel.Controller),
            Bound        = () => missions() != null,   // ⭐ D2 — a host with no mission facade shows the tab greyed
        };
    }
}
