using System;
using NodeEditor.Core.Widgets;
using System.Collections.Generic;
using System.Linq;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Behavior.Systems;
using System.Runtime.CompilerServices;
using Hrot.Editor.AiShared.Inspector;
using Hrot.Presentation.Behavior;
using Hrot.Editor.AiShared.Shell;
using Hrot.Editor.AiShared.Variables;
using ImGuiNET;
using StructEdit.Core;

namespace Hrot.Editor.Scenario;

/// <summary>
/// ⭐ <c>CE-3043</c> — the AI section of the Scenario Details panel: the unit's TASK, SOP and ROE, each with one params form
/// (<see cref="BehaviorParamsForm"/>), applied through <see cref="EntityAiEditModel"/>. 📄 §7.6.
/// </summary>
public sealed class EntityAiDetailsView : IDetailsViewInstance, Hrot.Editor.AiShared.Windows.IPublishesFieldRects
{
    // ⭐ CE-18043 (tutorial T37) — where the three rules-of-engagement drop-downs are, by the label a person reads: nothing published them, so a walk could not set Return fire
    private readonly Hrot.Editor.AiShared.Windows.DetailsFieldRect[] _roeRects = new Hrot.Editor.AiShared.Windows.DetailsFieldRect[4];
    private int _roeCount;

    /// <inheritdoc/>
    public void AddFieldRects(List<Hrot.Editor.AiShared.Windows.DetailsFieldRect> into)
    {
        for (int i = 0; i < _roeCount; i++) into.Add(_roeRects[i]);
    }

    private void RecordRoe(int row)
    {
        var a = ImGui.GetItemRectMin(); var b = ImGui.GetItemRectMax();
        _roeRects[row] = new(RoeLabels[row], a.X, a.Y, b.X, b.Y);
        _roeCount = row + 1;
    }

    private readonly EntityAiEditModel _model;
    private readonly Func<IComponentEditService?> _editService;
    private readonly Func<Fdp.Presentation.Editing.IMapPickContext?> _picks;   // ⭐ CE-1023 — the editor's broker
    private readonly Func<EntityRepository?> _world;   // ⭐ CE-4210 P2 — the world whose resident header declares the params
    private Entity _entity = Entity.Null;
    private string _taskPick = "", _sopPick = "";
    private IEditSession? _taskForm, _sopForm;
    private Type? _taskType, _sopType;
    private readonly Dictionary<int, IEditSession> _instanceForms = new();   // CE-2086: one form per instance row
    private string _status = "";
    // ⭐ CE-4954 (LC-26) — the task row asks the ONE task picker (the Orders tab's), which answers by callback on a later frame
    private readonly Func<Hrot.UI.Common.Facades.IMissionEditorService?> _missions;
    private readonly Func<NodeEditor.UI.Picker.PickerRegistry?> _pickers;
    private volatile Hrot.Presentation.Orders.TaskPick? _taskPicked;
    /// <summary>⭐ CE-6645 — the unit the open task picker was opened FOR: a pick lands only on that unit's draft (it once landed on whichever unit was shown next).</summary>
    private Entity _taskPickedFor = Entity.Null;

    /// <param name="picks">⭐ CE-1023 — the map picks a param field of type <c>EntityRef</c> / <c>PickableGeoPoint</c> asks;
    /// ⛔ a host that holds a pick service must pass it (the silent-default rule); null ⇒ no Pick buttons.</param>
    public EntityAiDetailsView(EntityAiEditModel model, Func<IComponentEditService?> editService,
                               Func<Fdp.Presentation.Editing.IMapPickContext?>? picks = null,
                               Func<EntityRepository?>? world = null,
                               Func<Hrot.UI.Common.Facades.IMissionEditorService?>? missions = null,
                               Func<NodeEditor.UI.Picker.PickerRegistry?>? pickers = null)
    {
        _missions    = missions ?? (() => null);
        _pickers     = pickers ?? (() => null);
        _world       = world ?? (() => null);
        _model       = model ?? throw new ArgumentNullException(nameof(model));
        _editService = editService ?? throw new ArgumentNullException(nameof(editService));
        _picks       = picks ?? (() => null);
    }

    /// <summary>⭐ CE-1023 — the pick context of one row's form: the editor's broker, scoped to the row (null ⇒ none).</summary>
    public Fdp.Presentation.Editing.IMapPickContext? PicksFor(string scope)
        => _picks() is { } p ? new Fdp.Presentation.Editing.ScopedMapPickContext(p, scope) : null;

    /// <summary>⭐ CE-4210 P2 (MA-1, D) — the bind context of one params form of the selected entity: <c>ParamBindings</c> under <paramref name="prefix"/>
    /// (<c>"Behavior.Params"</c> for the task, <c>"Sop.Params"</c> for the SOP); null when this host has no world (⛔ the descriptor passes it — silent-default rule).</summary>
    public Fdp.Presentation.Editing.IParamBindContext? BindsFor(Entity entity, string prefix)
        => _world() is { } w && !entity.IsNull
            ? new Fdp.Presentation.Editing.EntityBindContext(new Fdp.Presentation.Adapters.RepositoryAdapter(w), entity, prefix,
                  () => Fdp.Presentation.Editing.HeaderParams.Of(w))
            : null;

    public EntityAiEditModel Model => _model;

    /// <summary>⭐ CE-6645 — the task the <i>What he does</i> row currently holds for the shown unit (its draft, before Apply); a rail reads it.</summary>
    public string TaskDraft => _taskPick;

    public void Draw(DetailsContext context, string idScope)
    {
        _roeCount = 0;
        if (context.Entities is not { Count: 1 }) { ImGui.TextDisabled("Select one unit."); return; }
        var entity = context.Entities[0];
        if (entity != _entity) { _entity = entity; _taskPick = _sopPick = ""; _taskPicked = null; _taskForm = _sopForm = null; _instanceForms.Clear(); _status = ""; }
        if (_model.Read(entity) is not { } now) { ImGui.TextDisabled("This entity has no brain."); return; }
        // ⭐ CE-3494 (R-3114) — LIVE (running or paused mid-run): the edit is an order that waits for time to advance; edit mode: the authored intent
        bool running = context.Mode is VariableRunState.Running or VariableRunState.Paused;

        ImGui.PushID(idScope + "/ai");
        // ⭐⭐ CE-3494 (R-3114, R10; DESIGN_Unit_Intent.md §5 A–C) — this section EDITS what the unit does NEXT (its intent); the Brain tab's other
        //   sections MONITOR what runs now. A pending edit shows amber until time advances and the ingress applies it.
        ImGui.TextUnformatted("Intent — what the unit does next");
        bool pending = _model.PendingIntent(entity) != null;
        if (pending) ImGui.TextColored(PendingColour, running ? "Pending — applies when time next advances." : "Starts when time first advances.");
        bool planDrives = !running && _model.DrivenByPlan(entity);
        // ── task ────────────────────────────────────────────────────────────────────────
        ImGui.Separator();
        ImGui.TextUnformatted("What he does");
        ImGui.TextUnformatted($"Runs: {now.Task ?? "(none)"}{(now.Task != null ? OriginWords(now.TaskOrigin, false) : "")}");
        if (now.PausedTask != null) ImGui.TextUnformatted($"Paused by a reaction: {now.PausedTask}");
        if (planDrives)
            // ⭐ CE-3494 (R8, R-3117) — edit mode: a unit with a mission plan takes its task from the plan; one source for the task
            ImGui.TextColored(InfoColour, "Driven by the mission plan — edit its first task on the Orders tab.");
        else
            Row("task", _model.TaskChoices(), ref _taskPick, ref _taskForm, ref _taskType, now.Task, now.TaskParams,
                apply: (name, json) => _model.ApplyTask(entity, name, json, running),
                clear: () => _model.ClearTask(entity, running),
                note: running && _model.DrivenByPlan(entity) ? "An order here HOLDS the unit's mission plan — resume it on the Orders tab." : null);

        // ── SOP ─────────────────────────────────────────────────────────────────────────
        ImGui.Separator();
        ImGui.TextUnformatted("Standing procedure (SOP)");
        ImGui.TextUnformatted($"Runs: {now.Sop ?? "(none)"}{(now.Sop != null ? OriginWords(now.SopOrigin, now.SopFaulted) : "")}");
        Row("sop", _model.SopChoices(), ref _sopPick, ref _sopForm, ref _sopType, now.Sop, now.SopParams,
            apply: (name, json) => _model.ApplySop(entity, name, json, running),
            clear: () => _model.ClearSop(entity, running),
            note: "Only procedures that never move or fire the unit are offered.");

        // ── ROE ─────────────────────────────────────────────────────────────────────────
        ImGui.Separator();
        ImGui.TextUnformatted("Rules of engagement");
        int fire = (int)now.Fire, reactions = (int)now.Reactions, force = (int)now.Force, incendiary = (int)now.Incendiary;
        bool changed = false, forceChanged = false, incendiaryChanged = false;
        if (FormGrid.Begin("ai.roe", RoeLabels))
        {
            FormGrid.Row("Fire");
            changed = ImGui.Combo("##fire", ref fire, "(unset)\0Hold fire\0Return fire\0Fire at will\0"); RecordRoe(0);
            FormGrid.Row("Reactions");
            changed |= ImGui.Combo("##reactions", ref reactions, "(unset)\0Stay on task\0React\0"); RecordRoe(1);
            // ⭐ CE-6633 — the force level: what weapons he may use at all (a checkpoint's ladder is capped by it)
            FormGrid.Row("Force");
            forceChanged = ImGui.Combo("##force", ref force, "(unset)\0Warn only\0Non-lethal\0Lethal\0"); RecordRoe(2);
            // ⭐ CE-18075 — may he use fire (a flamethrower, napalm); a civilian in the flame holds it whatever this says
            FormGrid.Row("Incendiary");
            incendiaryChanged = ImGui.Combo("##incendiary", ref incendiary, "(unset)\0Forbidden\0Allowed\0"); RecordRoe(3);
            FormGrid.End();
        }
        if (forceChanged)
            _status = _model.ApplyForceLevel(entity, (RoeForceLevel)force, running) ? "Force level set — applies when time advances." : "Force level not set.";
        if (incendiaryChanged)
            _status = _model.ApplyIncendiary(entity, (RoeIncendiary)incendiary, running) ? "Incendiary rule set — applies when time advances." : "Incendiary rule not set.";
        if (changed)
            _status = _model.ApplyRoe(entity, (RoeFire)fire, (RoeReactions)reactions, running) ? "ROE set — applies when time advances." : "ROE not set.";
        if (now.RoeSetBy != BehaviorOrigin.Unmarked) ImGui.TextDisabled($"Set by: {OriginWord(now.RoeSetBy)}");

        // ── instance blueprints (CE-2086, §7.6a) ────────────────────────────────────────
        var instances = _model.InstanceRows(entity);
        if (instances.Count > 0)
        {
            ImGui.Separator();
            ImGui.TextUnformatted("Instance blueprints");
            foreach (var row in instances) InstanceRowUi(entity, row, running);
            ImGui.TextDisabled("Attach / detach in the Blueprint perspective; running: Apply restarts the instance with these params.");
        }

        if (_status.Length > 0) ImGui.TextWrapped(_status);
        ImGui.TextDisabled(running ? "Live: an edit is your order — it applies when time next advances." : "Edit mode: the unit starts with this when time first advances.");
        ImGui.PopID();
    }

    /// <summary>⭐ CE-4954 (LC-26) — opens THE task picker for <paramref name="entity"/> (what the <i>Choose…</i> button does; a rail calls it too); false when the host has no picker or mission service.</summary>
    public bool ChooseTask(Entity entity)
        => _pickers() is { } registry && _missions() is { } svc && _world() is { } w && !entity.IsNull
           && Hrot.Presentation.Orders.TaskPicker.OpenFor(registry, w, entity, svc, p => { _taskPickedFor = entity; _taskPicked = p; });

    /// <summary>⭐ CE-4954 — who gave the order, in words an author reads; an unmarked origin says nothing (it is not information).</summary>
    private static string OriginWord(BehaviorOrigin o) => o switch
    {
        BehaviorOrigin.Operator => "you / the operator",
        BehaviorOrigin.Superior => "his commander (or the scenario)",
        BehaviorOrigin.Unmarked => "",
        _ => o.ToString(),
    };
    private static string OriginWords(BehaviorOrigin o, bool faulted)
    {
        string who = OriginWord(o);
        if (who.Length == 0 && !faulted) return "";
        return "  (" + (who.Length > 0 ? "set by " + who : "") + (faulted ? (who.Length > 0 ? ", " : "") + "FAULTED" : "") + ")";
    }

    private static readonly string[] RoeLabels = { "Fire", "Reactions", "Force", "Incendiary" };   // ⭐ CE-6633 — the force row; ⭐ CE-18075 — the incendiary row
    private static readonly System.Numerics.Vector4 PendingColour = new(0.95f, 0.75f, 0.2f, 1f);   // ⭐ CE-3494 — C.PEND
    private static readonly System.Numerics.Vector4 InfoColour = new(0.42f, 0.69f, 1f, 1f);        // ⭐ CE-3494 — C.INFO

    private void Row(string id, IReadOnlyList<string> choices, ref string pick, ref IEditSession? form, ref Type? formType,
                     string? current, string currentParams, Func<string, string, bool> apply, Func<bool> clear, string? note)
    {
        ImGui.PushID(id);
        if (pick.Length == 0 && current != null) pick = current;
        // ⭐ CE-3164 (R-268) — the shared folder-tree picker
        string? pickedBehaviour = null;
        // ⭐ CE-4954 (LC-26) — the TASK row asks the ONE task picker (fit-filtered, words, description, params — the Orders tab's); the SOP row stays the folder tree (an SOP is not a task)
        if (id == "task" && _pickers() is { } registry && _missions() is { } missionSvc && _world() is { } w && !_entity.IsNull)
        {
            // ⭐ CE-6645 — a pick confirmed for ANOTHER unit is dropped, never applied to this one's draft
            if (_taskPicked != null && _taskPickedFor != _entity) _taskPicked = null;
            else if (_taskPicked is { } tp)
            {
                _taskPicked = null;
                string? name = tp.Kind switch
                {
                    Hrot.Presentation.Orders.TaskPickKind.Behaviour => tp.Name,
                    Hrot.Presentation.Orders.TaskPickKind.Order => Hrot.Common.Orders.OrderMenu.Resolve(w.GetDisType(_entity), tp.Name) is { Outcome: Hrot.Core.Tkb.OrderResolution.Resolved } r ? r.Behaviour : null,
                    _ => null,   // Wait is a plan step, not a standing task
                };
                if (name != null) pickedBehaviour = name; else _status = "That is a plan step (Orders tab), not a task to assign here.";
            }
            if (FormGrid.Begin("ai.behaviour"))
            {
                FormGrid.Row("Task");
                ImGui.TextUnformatted(pick.Length == 0 ? "(none chosen)" : Hrot.Presentation.Orders.TaskNames.Words(pick));
                ImGui.SameLine();
                if (ImGui.Button("Choose…")) ChooseTask(_entity);
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("The same task list as the Orders tab: what fits this unit, in words.");
                FormGrid.End();
            }
        }
        else if (FormGrid.Begin("ai.behaviour"))
        {
            FormGrid.Row("Behaviour");
            if (Hrot.Presentation.Behavior.BehaviorPickerTree.Combo("##behaviour", pick.Length == 0 ? "(choose)" : pick,
                    _model.AsChoices(choices), pick, out var picked)) pickedBehaviour = picked;
            FormGrid.End();
        }
        if (pickedBehaviour != null) { pick = pickedBehaviour; form = null; }
        if (note != null) ImGui.TextDisabled(note);

        var type = pick.Length > 0 ? _model.ParamsTypeOf(pick) : null;
        if (type != null && (form == null || formType != type) && _editService() is { } svc)
        {
            form = BehaviorParamsForm.Open(svc, type, pick == current ? currentParams : "{}");
            formType = type;
        }
        if (type != null && form != null) BehaviorParamsForm.DrawFields(form, PicksFor("$." + id), "params",
            id == "sop" ? BindsFor(_entity, "Sop.Params") : id == "task" ? BindsFor(_entity, "Behavior.Params") : null,
            unit: _world() is { } uw && !_entity.IsNull && uw.IsAlive(_entity) ? uw.GetDisType(_entity) : null);

        if (ImGui.Button("Apply") && pick.Length > 0)
        {
            string json = type != null && form != null ? BehaviorParamsForm.CommitToJson(form, type) : "{}";
            _status = apply(pick, json) ? $"Applied {pick}." : $"Refused: {pick} (see the log — the gate, a channel-driving SOP, or bad params).";
            form = null;
        }
        ImGui.SameLine();
        if (ImGui.Button("Clear")) _status = clear() ? "Cleared." : "Clear refused (a higher rank set it).";
        ImGui.PopID();
    }

    /// <summary>⭐ <c>CE-2086</c> — one attached instance: its params in the ONE params form, committed through the model.</summary>
    private void InstanceRowUi(Entity entity, EntityAiEditModel.InstanceRow row, bool running)
    {
        ImGui.PushID("bp" + row.BlueprintId);
        ImGui.TextUnformatted(row.Name);
        if (row.ParamsType is { } type)
        {
            if (!_instanceForms.TryGetValue(row.BlueprintId, out var form) && _editService() is { } svc)
                _instanceForms[row.BlueprintId] = form = BehaviorParamsForm.Open(svc, type, row.ParamsJson);
            if (form != null) BehaviorParamsForm.DrawFields(form, PicksFor("$.bp" + row.BlueprintId));
            if (form != null && ImGui.Button("Apply"))
            {
                string json = BehaviorParamsForm.CommitToJson(form, type);
                _status = _model.ApplyInstanceParams(entity, row.BlueprintId, json, running)
                    ? $"Applied {row.Name}'s params." : $"Refused: {row.Name}'s params (see the log).";
                _instanceForms.Remove(row.BlueprintId);
            }
        }
        else ImGui.TextDisabled("(no parameters)");
        ImGui.PopID();
    }

    public void Dispose() { }
}

/// <summary>⭐ <c>CE-3043</c> — the AI section's descriptor (Scenario perspective).</summary>
public static class EntityAiDetailsViewDescriptor
{
    public const string ViewId = "details.ai";
    public const int Rank = 45;

    public static DetailsViewDescriptor For(Func<EntityRepository?> world, Func<BehaviorRegistry?> registry,
                                            Func<IComponentEditService?> editService,
                                            Func<Fdp.Toolkit.Blueprints.BlueprintRegistry?>? blueprints = null,
                                            Func<Fdp.Presentation.Editing.IMapPickContext?>? picks = null,
                                            Hrot.Presentation.Edits.EditHistory? history = null,
                                            Func<Hrot.UI.Common.Facades.IMissionEditorService?>? missions = null,   // ⭐ CE-4954 — the task picker's two inputs (both or the plain tree)
                                            Func<NodeEditor.UI.Picker.PickerRegistry?>? pickers = null)   // ⭐ CE-4219 ① — the editor's shared history
    {
        var instance = new EntityAiDetailsView(new EntityAiEditModel(world, registry, blueprints, history), editService, picks, world, missions, pickers);
        return new DetailsViewDescriptor(
            Id:        ViewId,
            Title:     "Assign: what he does, SOP, ROE",   // ⭐ CE-1314 — a section of the Brain tab now
            Rank:      Rank,
            AppliesTo: DetailsViewPredicates.OneEntityWithBrain(
                           e => world() is { } w && w.IsAlive(e) && w.HasComponent<BehaviorState>(e)),
            Create:    () => instance);
    }
}
