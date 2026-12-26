using System;
using static System.FormattableString;   // ⭐ CE-4257 — Invariant(...): a number shown in the Details is never formatted in the user's culture
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Diagnostics.Contracts.Panels;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Perception.Components;
using Hrot.Editor.AiShared.Variables;
using ImGuiNET;

namespace Hrot.Editor.AiShared.Shell;

/// <summary>One action channel's "right now" (an <see cref="ActionStatus"/> row).</summary>
public sealed record BrainActionRow(string Channel, int ActionId, string Reason, bool IsHold, float Progress, float Needed);

/// <summary>One utility decision's last choice (<see cref="Fdp.Toolkit.Utility.UtilityDecisionLog"/> — on every brain unit, CE-1319 BV-61).</summary>
public sealed record BrainChoice(int DecisionId, long Winner, long PreviousWinner, float Margin, int Switches);

/// <summary>One HSM region's active state (CE-1261).</summary>
public sealed record BrainRegion(int Region, int StateIndex, string State);

/// <summary>One journal entry, decoded.</summary>
/// ⭐ <c>CE-1281</c> — <paramref name="Behaviour"/>: the behaviour the entry is about (a task, the SOP, an order, an HSM state's machine), the row
/// menu's "Open graph"; null when it names none (a move, a decision, a play).
public sealed record BrainChange(uint Seq, double At, string Kind, string Text, string? Behaviour = null);

/// <summary>⭐ <c>CE-1327</c> — one contact in the unit's memory (<see cref="TargetMemory"/>): who (an identified unit, or a heard "something"),
/// how it was sensed, where (sim metres), how far, how fresh, and how long since it was last perceived (null when the host has no tick
/// length).</summary>
public sealed record BrainContact(long Id, bool Heard, string How, Vector3 Position, float Distance, float Freshness, float? AgeSeconds,
    float Radius, Entity? Unit);

/// <summary>⭐ <c>CE-1282</c> — one member's current squad order, as the tab shows it: who, the behaviour that carries the order out (what
/// the "Open graph" link opens), where, and since when. Live only — the trace it is read from is transient, so a replay shows none.</summary>
public sealed record BrainMemberOrder(Entity Member, string Behaviour, byte Kind, Vector3 Point, bool Cover, double IssuedAt);

/// <summary>
/// ⭐⭐ <c>CE-1248</c> (R-1026, BV-1…BV-8) — what a unit is doing and why, from what the brain already records. ONE reader for the
/// Brain tab, its panel dump and <c>GET /entities/{id}/brain</c> (BV-8); it reads a world, so the replay sandbox works the same
/// (AV-6). 📄 docs/DESIGN_Entity_Brain_View.md.
/// </summary>
public sealed record BrainSnapshot(
    bool OnBrainNode,
    string Doing,
    string? Origin,
    string? Urgency,
    double? SinceSeconds,
    string? Paused,
    string? Sop,
    string? Roe,
    IReadOnlyList<BrainActionRow> RightNow,
    IReadOnlyList<BrainRegion> Regions,
    string? Squad,
    IReadOnlyList<BrainChoice> Choices,
    int Contacts,
    int HeardOnly,
    uint JournalSeq,
    bool JournalOn,
    IReadOnlyList<BrainChange> Changes,
    bool Traced = false,
    IReadOnlyList<BrainContact>? ContactList = null,
    IReadOnlyList<BrainMemberOrder>? MemberOrderList = null)
{
    /// <summary>⭐ <c>CE-1282</c> — the commander's members' current orders (empty when none, or in a replay).</summary>
    public IReadOnlyList<BrainMemberOrder> MemberOrders => MemberOrderList ?? Array.Empty<BrainMemberOrder>();

    /// <summary>⭐ <c>CE-1327</c> — every contact in the unit's memory, freshest first (empty without a memory).</summary>
    public IReadOnlyList<BrainContact> ContactRows => ContactList ?? Array.Empty<BrainContact>();

    /// <summary>The unit's brain, or <c>null</c> when it has none (no <see cref="BehaviorState"/>).</summary>
    public static BrainSnapshot? Read(ISimulationView view, Entity unit, Func<int, string?>? behaviorName = null,
        Func<int, BehaviorDefinition?>? definition = null)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (unit == Entity.Null || !view.IsAlive(unit) || !Has<BehaviorState>(view, unit)) return null;
        string Name(int hash) => hash == BehaviorIds.None ? "nothing" : behaviorName?.Invoke(hash) ?? $"#{hash}";

        ref readonly var b = ref view.GetComponentRO<BehaviorState>(unit);
        double now = view is EntityRepository r && r.HasSingleton<GlobalTime>() ? r.GetSingleton<GlobalTime>().TotalTime : 0d;
        bool running = b.ActiveBehaviorHash != BehaviorIds.None;

        string? paused = null;
        if (view is EntityRepository repo && repo.TryGetTable(typeof(PausedTask), out _) && repo.HasManagedComponent<PausedTask>(unit)
            && view.GetManagedComponentRO<PausedTask>(unit) is { } p)
            paused = $"{p.BehaviorName} ({p.Origin})";

        string? sop = null;
        if (Has<SopState>(view, unit) && view.GetComponentRO<SopState>(unit) is { SopHash: not BehaviorIds.None } s)
            sop = $"{Name(s.SopHash)} ({s.SopOrigin}){(s.SopFaulted != 0 ? " — faulted" : "")}";

        string? roe = null;
        if (Has<Roe>(view, unit))
        {
            ref readonly var e = ref view.GetComponentRO<Roe>(unit);
            roe = $"fire {e.Fire}, reactions {e.Reactions}, force {e.ForceLevel}, incendiary {e.Incendiary} (set by {e.SetBy})";
        }

        var rows = new List<BrainActionRow>(3);
        bool onBrainNode = Has<ActionStatus>(view, unit) || Has<BrainJournal>(view, unit);
        if (Has<ActionStatus>(view, unit))
        {
            ref readonly var a = ref view.GetComponentRO<ActionStatus>(unit);
            AddRow(rows, "Locomotion", a.Locomotion);
            AddRow(rows, "Weapon", a.Weapon);
            AddRow(rows, "Interaction", a.Interaction);
        }

        var choices = new List<BrainChoice>();
        if (Has<Fdp.Toolkit.Utility.UtilityDecisionLog>(view, unit))
        {
            ref readonly var log = ref view.GetComponentRO<Fdp.Toolkit.Utility.UtilityDecisionLog>(unit);
            for (int i = 0; i < Fdp.Toolkit.Utility.UtilityDecisionLog.MaxDecisions; i++)
            {
                var slot = log.Slots[i];
                if (slot.DecisionId == 0) continue;
                choices.Add(new BrainChoice(slot.DecisionId, slot.Winner, slot.PreviousWinner, slot.Margin, slot.SwitchCount));
            }
        }

        int contacts = 0, heard = 0;
        var contactList = new List<BrainContact>();
        if (Has<TargetMemory>(view, unit))
        {
            ref readonly var m = ref view.GetComponentRO<TargetMemory>(unit);
            for (int i = 0; i < m.Count; i++)
            {
                if (TargetMemory.IsAnonymous(in m, i)) heard++;
                else contacts++;
            }
            ContactsOf(view, unit, in m, contactList);
        }

        string? squad = null;
        // ⭐ CE-4047 — from the RECORDED headline (SquadDrillState), so the section shows in a replay at any scrubbed frame; the transient
        //   trace it is written beside is not recorded
        if (Has<Fdp.Toolkit.Squad.SquadDrillState>(view, unit) && view.GetComponentRO<Fdp.Toolkit.Squad.SquadDrillState>(unit) is { Active: 1 } d)
            squad = $"play {d.Kind}, phase {d.Phase}";
        var memberOrders = new List<BrainMemberOrder>();
        if (squad is not null && view is EntityRepository squadRepo)
            foreach (var o in Fdp.Toolkit.Squad.SquadDrillTrace.Of(squadRepo, unit).Orders)
            {
                if (o.Kind == 255 || !view.IsAlive(o.Member)) continue;
                string how = Has<BehaviorState>(view, o.Member) && view.GetComponentRO<BehaviorState>(o.Member).ActiveBehaviorHash is var h
                             && h != BehaviorIds.None ? Name(h) : "";
                memberOrders.Add(new BrainMemberOrder(o.Member, how, o.Kind, o.Point, o.Cover, o.IssuedAt));
            }

        var changes = new List<BrainChange>();
        uint seq = 0;
        bool journalOn = Has<BrainJournal>(view, unit);
        if (journalOn)
        {
            ref readonly var j = ref view.GetComponentRO<BrainJournal>(unit);
            seq = j.Seq;
            for (int i = j.Count - 1; i >= 0; i--)   // newest first
            {
                var e = j.At(i);
                changes.Add(new BrainChange(e.Seq, e.At, e.Kind.ToString(), BrainJournalText.Describe(in e, Name, definition),
                    BrainJournalText.BehaviourOf(in e) is var hash and not 0 ? Name(hash) : null));   // ⭐ CE-1281
            }
        }

        return new BrainSnapshot(
            onBrainNode,
            running ? Name(b.ActiveBehaviorHash) : "nothing",
            running ? b.Origin.ToString() : null,
            running && b.Urgency != ReactionUrgency.NotAReaction ? b.Urgency.ToString() : null,
            running && b.RunSince > 0 ? Math.Max(0d, now - b.RunSince) : null,
            paused, sop, roe, rows, BrainRegions.Of(view, unit, b.ActiveBehaviorHash, definition), squad, choices, contacts, heard, seq,
            journalOn, changes,
            // ⭐ CE-1319 (BV-61) — the graph's trace rings are observe-only; the tab says whether this unit's are on (in replay: were)
            Has<BTreeTraceWorkingMemory1024>(view, unit) || Has<HsmTraceWorkingMemory1024>(view, unit)
            || Has<Fdp.Toolkit.Utility.UtilityTraceWorkingMemory1024>(view, unit),
            contactList, memberOrders);
    }

    /// <summary>⭐ <c>CE-1327</c> — the memory's contacts as rows, freshest first.</summary>
    private static unsafe void ContactsOf(ISimulationView view, Entity unit, in TargetMemory m, List<BrainContact> into)
    {
        var self = Has<SimTransform>(view, unit) ? view.GetComponentRO<SimTransform>(unit).Position : Fdp.Core.WorldPoint.Zero;
        float dt = view is EntityRepository r && r.HasSingleton<GlobalTime>() ? r.GetSingleton<GlobalTime>().DeltaTime : 0f;
        uint tick = view.Tick;
        for (int i = 0; i < m.Count; i++)
        {
            bool heard = TargetMemory.IsAnonymous(in m, i);
            var pos = new Vector3(m.PositionsX[i], m.PositionsY[i], m.PositionsZ[i]);
            Entity? who = null;
            if (!heard)
            {
                var e = new Entity((ulong)m.EntityIds[i]);
                if (view.IsAlive(e)) who = e;
            }
            float? age = dt > 0f && tick >= m.LastSeenTick[i] ? (tick - m.LastSeenTick[i]) * dt : null;
            into.Add(new BrainContact(m.EntityIds[i], heard, HowOf(m.Modalities[i], heard, m.SourceClass[i]), pos, Vector3.Distance(self, pos),
                m.Freshness[i], age, m.Radius[i], who));
        }
        into.Sort((a, b) => b.Freshness.CompareTo(a.Freshness));
    }

    /// <summary>How a contact was sensed, in words ("seen", "heard: gunfire", "seen, thermal").</summary>
    public static string HowOf(byte modalities, bool heard, byte sourceClass)
    {
        var parts = new List<string>(3);
        var mod = (SensorModality)modalities;
        if (mod.HasFlag(SensorModality.Visual)) parts.Add("seen");
        if (mod.HasFlag(SensorModality.Thermal)) parts.Add("thermal");
        if (mod.HasFlag(SensorModality.Radar)) parts.Add("radar");
        if (heard || mod.HasFlag(SensorModality.Acoustic))
            parts.Add(sourceClass != 0 ? $"heard: {((Fdp.Toolkit.Tkb.Domain.SoundSourceClass)sourceClass).ToString().ToLowerInvariant()}" : "heard");
        return parts.Count == 0 ? "reported" : string.Join(", ", parts);
    }

    private static void AddRow(List<BrainActionRow> rows, string channel, in ActionStatusRow row)
    {
        if (row.ActionId == 0 && row.Reason == ActionReason.None) return;
        rows.Add(new BrainActionRow(channel, row.ActionId, ActionStatusOf.Label(row.Reason), ActionStatusOf.IsHold(row.Reason),
            row.Progress, row.Needed));
    }

    // ⚠ A host may never register a type — asking HasComponent of it would throw (the EntitySummary rule).
    internal static bool Has<T>(ISimulationView view, Entity entity) where T : unmanaged
        => (view is not EntityRepository repo || repo.IsComponentTypeRegistered<T>()) && view.HasComponent<T>(entity);

    private JsonArray MemberOrdersJson()
    {
        var a = new JsonArray();
        foreach (var o in MemberOrders)
            a.Add(new JsonObject { ["member"] = o.Member.Index, ["behaviour"] = o.Behaviour, ["kind"] = o.Kind, ["cover"] = o.Cover,
                                   ["issuedAt"] = Math.Round(o.IssuedAt, 2),
                                   ["point"] = new JsonArray(Math.Round(o.Point.X, 1), Math.Round(o.Point.Y, 1), Math.Round(o.Point.Z, 1)) });
        return a;
    }

    /// <summary>The snapshot as JSON — the panel dump and the debug API share it.</summary>
    public JsonObject ToJson()
    {
        var rows = new JsonArray();
        foreach (var r in RightNow)
            rows.Add(new JsonObject { ["channel"] = r.Channel, ["actionId"] = r.ActionId, ["reason"] = r.Reason, ["hold"] = r.IsHold,
                                      ["progress"] = r.Progress, ["needed"] = r.Needed });
        var regions = new JsonArray();
        foreach (var g in Regions) regions.Add(new JsonObject { ["region"] = g.Region, ["state"] = g.State, ["stateIndex"] = g.StateIndex });
        var choices = new JsonArray();
        foreach (var c in Choices)
            choices.Add(new JsonObject { ["decisionId"] = c.DecisionId, ["winner"] = c.Winner, ["previousWinner"] = c.PreviousWinner,
                                         ["margin"] = c.Margin, ["switches"] = c.Switches });
        var changes = new JsonArray();
        foreach (var c in Changes) changes.Add(ChangeJson(c));
        return new JsonObject
        {
            ["onBrainNode"] = OnBrainNode, ["doing"] = Doing, ["origin"] = Origin, ["urgency"] = Urgency, ["sinceSeconds"] = SinceSeconds,
            ["paused"] = Paused, ["sop"] = Sop, ["roe"] = Roe, ["rightNow"] = rows, ["regions"] = regions, ["squad"] = Squad,
            ["choices"] = choices, ["contacts"] = Contacts, ["heardOnly"] = HeardOnly, ["contactList"] = ContactsJson(), ["memberOrders"] = MemberOrdersJson(),
            ["journal"] = new JsonObject { ["on"] = JournalOn, ["seq"] = JournalSeq, ["changes"] = changes },
            ["traced"] = Traced,
        };
    }

    private JsonArray ContactsJson()
    {
        var list = new JsonArray();
        foreach (var c in ContactRows)
            list.Add(new JsonObject
            {
                ["id"] = c.Id, ["heard"] = c.Heard, ["how"] = c.How,
                ["position"] = new JsonArray(Math.Round(c.Position.X, 1), Math.Round(c.Position.Y, 1), Math.Round(c.Position.Z, 1)),
                ["distance"] = Math.Round(c.Distance, 1), ["freshness"] = Math.Round(c.Freshness, 3),
                ["ageSeconds"] = c.AgeSeconds is { } a ? Math.Round(a, 1) : null, ["radius"] = Math.Round(c.Radius, 1),
            });
        return list;
    }

    public static JsonObject ChangeJson(BrainChange c)
        => new() { ["seq"] = c.Seq, ["at"] = Math.Round(c.At, 2), ["kind"] = c.Kind, ["text"] = c.Text };
}

/// <summary>⭐ <c>CE-1249</c> — a journal entry in words (names resolved here, never stored — BV-9).</summary>
public static class BrainJournalText
{
    /// <summary>⭐ <c>CE-1281</c> — the behaviour (its name hash) an entry is about, or 0: a task's and the SOP's is A, an order's and an HSM
    /// state change's is B.</summary>
    public static int BehaviourOf(in BrainJournalEntry e) => e.Kind switch
    {
        BrainJournalKind.TaskStarted or BrainJournalKind.TaskPaused or BrainJournalKind.TaskResumed or BrainJournalKind.TaskEnded
            or BrainJournalKind.TaskCleared or BrainJournalKind.TaskRefused or BrainJournalKind.SopStarted or BrainJournalKind.SopEnded => e.A,
        BrainJournalKind.OrderIssued or BrainJournalKind.StateChanged => e.B,
        _ => 0,
    };

    public static string Describe(in BrainJournalEntry e, Func<int, string> name, Func<int, BehaviorDefinition?>? definition = null)
    {
        string origin = ((BehaviorOrigin)e.Origin).ToString();
        return e.Kind switch
        {
            BrainJournalKind.TaskStarted => $"started {name(e.A)} ({origin}"
                + (e.Urgency != 0 ? $", {(ReactionUrgency)e.Urgency}" : "") + ")"
                + (e.B != 0 ? $", replacing {name(e.B)}" : "")
                + (e.Cause != 0 ? $" after {(Fdp.Toolkit.Perception.Events.SensorChange)e.Cause}" : ""),
            BrainJournalKind.TaskPaused => $"paused {name(e.A)} for {name(e.B)}",
            BrainJournalKind.TaskResumed => $"resumed {name(e.A)}",
            BrainJournalKind.TaskEnded => $"{name(e.A)} ended: {(Fbt.NodeStatus)e.Urgency}"
                + (e.B != 0 ? $" (fault {(Fdp.Toolkit.Behavior.Events.BehaviorFaultCode)e.B})" : ""),
            BrainJournalKind.TaskCleared => $"{name(e.A)} cleared by {origin}",
            BrainJournalKind.TaskRefused => $"refused {name(e.A)} ({origin}): {(BrainRefusal)e.Cause}",
            BrainJournalKind.SopStarted => $"SOP {name(e.A)} set ({origin})",
            BrainJournalKind.SopEnded => $"SOP {name(e.A)} ended",
            BrainJournalKind.DecisionSwitched => $"decision {e.A}: option {e.Cause} → {e.B} (score {e.Point.X:0.##})",
            BrainJournalKind.MoveStarted => (e.Point == Vector3.Zero
                ? $"move action {e.A} started"
                : $"move action {e.A} to ({e.Point.X:0}, {e.Point.Y:0})")
                + (e.Cause != 0 ? $" ({(MoveSource)e.Cause})" : ""),
            BrainJournalKind.PlayStarted => $"play {e.A} started",
            BrainJournalKind.PlayPhase => $"play {e.A}: phase {e.B}",
            BrainJournalKind.PlayEnded => $"play {e.A} ended",
            BrainJournalKind.OrderIssued => $"ordered #{e.A}: {name(e.B)}",
            BrainJournalKind.Reparameterised => (e.Cause != 0 ? "edit refused" : "edited") + $" by {(Fdp.Toolkit.Behavior.Components.BehaviorOrigin)e.Origin}",   // ⭐ rules ②
            BrainJournalKind.RuleControl => $"{(Fdp.Toolkit.ScenarioRules.RuleRequest)e.A} by {(Fdp.Toolkit.ScenarioRules.RuleOrigin)e.Origin}" + (e.Cause != 0 ? " (refused)" : ""),   // ⭐ rules V-4
            BrainJournalKind.StateChanged => (e.A & 0xFFFF) == 0xFFFF   // from no state: the region was entered
                ? $"{name(e.B)} region {e.Origin}: entered {BrainRegions.StateName(definition, e.B, (ushort)((uint)e.A >> 16))}"
                : $"{name(e.B)} region {e.Origin}: {BrainRegions.StateName(definition, e.B, (ushort)(e.A & 0xFFFF))}"
                  + $" → {BrainRegions.StateName(definition, e.B, (ushort)((uint)e.A >> 16))}",
            _ => e.Kind.ToString(),
        };
    }
}

/// <summary>⭐ <c>CE-1261</c> (BV-32) — the active state of each HSM region of the unit's running machine (empty for a BTree / blueprint
/// unit, or where the definition is unknown), named from the behaviour's <c>HsmMetadata</c>.</summary>
public static class BrainRegions
{
    public static unsafe IReadOnlyList<BrainRegion> Of(ISimulationView view, Entity unit, int behavior, Func<int, BehaviorDefinition?>? definition)
    {
        if (definition?.Invoke(behavior) is not { HsmDefinition: not null } def || view is not EntityRepository repo)
            return Array.Empty<BrainRegion>();
        if (!RootHsmAccess.TryGetInstance(repo, unit, out byte* instance, out int size)) return Array.Empty<BrainRegion>();
        ushort* leaves = Fhsm.Kernel.HsmKernel.GetActiveLeafIds(instance, size, out int count);
        if (leaves == null) return Array.Empty<BrainRegion>();
        var list = new List<BrainRegion>(count);
        for (int r = 0; r < count; r++)
            list.Add(new BrainRegion(r, leaves[r], def.HsmMetadata?.GetStateName(leaves[r]) ?? $"state {leaves[r]}"));
        return list;
    }

    /// <summary>The name of state <paramref name="state"/> of behaviour <paramref name="behavior"/>, or its index.</summary>
    public static string StateName(Func<int, BehaviorDefinition?>? definition, int behavior, ushort state)
        => definition?.Invoke(behavior)?.HsmMetadata is { } m ? m.GetStateName(state) : $"state {state}";
}

public sealed record EntityBrainViewPanelViewModel(string PanelId, string PanelKind, bool HasTarget, int EntityIndex, JsonObject? Brain)
    : IPanelViewModel
{
    public JsonNode Dump() => new JsonObject
    {
        ["panelId"] = PanelId, ["panelKind"] = PanelKind, ["hasTarget"] = HasTarget, ["entityIndex"] = EntityIndex,
        ["brain"] = Brain?.DeepClone(),
    };
}

/// <summary>⭐ <c>CE-1254</c> (BV-21) — the behaviour a unit is running, as the editor knows it: its registered name (the catalog opens a
/// graph by it) and its tier. Pure. 📄 docs/DESIGN_Entity_Brain_View.md §9.</summary>
public sealed record RunningRef(int BehaviorId, string Name, string Tier);

public static class RunningBehaviourLocator
{
    public static RunningRef? Resolve(EntityRepository world, Entity unit, Func<int, string?> name, Func<int, BehaviorDefinition?>? definition)
    {
        if (!world.IsComponentTypeRegistered<BehaviorState>() || !world.HasComponent<BehaviorState>(unit)) return null;
        int id = world.GetComponentRO<BehaviorState>(unit).ActiveBehaviorHash;
        if (id == 0 || name(id) is not { Length: > 0 } n) return null;
        string tier = definition?.Invoke(id)?.BrainTier switch
        {
            Fdp.Toolkit.Behavior.BehaviorConstants.BrainTierHsm => "HSM",
            Fdp.Toolkit.Behavior.BehaviorConstants.BrainTierBTree => "BTree",
            Fdp.Toolkit.Behavior.BehaviorConstants.BrainTierBlueprint => "Blueprint",
            _ => "",
        };
        return new RunningRef(id, n, tier);
    }
}

/// <summary>⭐ <c>CE-1248</c> — the Brain tab (read-only; editing stays in the AI tab, BV-1).</summary>
public sealed class EntityBrainView : IDetailsViewInstance, Hrot.Editor.AiShared.Windows.IPublishesFieldRects
{
    private readonly Func<EntityRepository?> _world;
    private Fdp.Toolkit.Behavior.Components.UnitIntent? _nextFor;
    private string? _nextText;
    private string? _lostText;
    /// <summary>⭐ CE-3494 — the staged-edit warning the last frame drew (null = none): what a rail reads.</summary>
    public string? LastStagedWarning { get; private set; }
    /// <summary>⭐ CE-3494 (DESIGN_Unit_Intent.md §5 C) — any staged memory edit un-drained (the ONE staged set); null = the host has none.</summary>
    private readonly Func<bool>? _stagedPending;

    /// <summary>⭐ CE-3494 — the pending intent's task as a row text ("⏳ Attack — when time next advances"), cached per intent record; null = none.</summary>
    private string? NextOf(EntityRepository world, Entity unit)
    {
        if (!world.IsAlive(unit) || !world.TryGetTable(typeof(Fdp.Toolkit.Behavior.Components.UnitIntent), out _)
            || !world.HasManagedComponent<Fdp.Toolkit.Behavior.Components.UnitIntent>(unit)) return null;
        var intent = ((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<Fdp.Toolkit.Behavior.Components.UnitIntent>(unit);
        if (intent?.Behavior is null) return null;
        if (!ReferenceEquals(intent, _nextFor))
        {
            _nextFor = intent;
            // ⭐ CE-3494 §10 — a person's release is a pending Clear: the running task ends, the SOP picks next
            string what = intent.Behavior.Clear ? "Release" : intent.Behavior.Name;
            _nextText = "\u23F3 " + what + (intent.Behavior.Clear ? " — the running task ends when time next advances" : " — when time next advances");
            _lostText = intent.Behavior.Clear
                ? "\u26A0 When time advances, the running task ends — staged memory edits to it will be lost"
                : "\u26A0 When time advances, " + what + " starts — staged memory edits to the running behaviour will be lost";
        }
        return _nextText;
    }
    private readonly Func<int, string?> _behaviorName;
    private readonly Func<int, BehaviorDefinition?>? _definition;
    private readonly Func<BehaviorRegistry?>? _registry;
    private readonly Func<Fdp.Toolkit.Blueprints.BlueprintRegistry?>? _blueprints;

    /// <param name="registry">⭐ <c>CE-1315</c> — the behaviour registry the slot reader names slots through; without it the
    /// <i>Running behaviours</i> section is absent.</param>
    /// <param name="blueprints">⭐ <c>CE-1315</c> — the blueprint registry, so attached blueprints are listed with their variables.</param>
    public EntityBrainView(Func<EntityRepository?> world, Func<int, string?> behaviorName, Func<int, BehaviorDefinition?>? definition = null,
        Func<BehaviorRegistry?>? registry = null, Func<Fdp.Toolkit.Blueprints.BlueprintRegistry?>? blueprints = null,
        Func<DetailsViewRegistry?>? embeds = null, Func<bool>? stagedPending = null)
    {
        _stagedPending = stagedPending;
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _behaviorName = behaviorName ?? throw new ArgumentNullException(nameof(behaviorName));
        _definition = definition;
        _registry = registry;
        _blueprints = blueprints;
        _embeds = embeds;
    }

    // ── ⭐⭐ CE-1316 / CE-1314 (Brain View §12a BV-38, §12b BV-46, R-1036, R-1037) — THE TAB ABSORBS TWO VIEWS ─────────────────────────
    //   The AI tab's editing (task, SOP, ROE, instance params) and the Entity Blueprints panel (+ Add, Remove, Apply, Revert) are drawn
    //   HERE as sections, unchanged: the host hands their descriptors in as EMBEDS (they live in assemblies above this one, so the
    //   composition root is the only place that sees both ends — the same reference wall the blueprints view hit, BP-475).

    private readonly Func<DetailsViewRegistry?>? _embeds;
    private readonly Dictionary<string, IDetailsViewInstance> _embedInstances = new(StringComparer.Ordinal);

    /// <summary>The views this tab draws as its own sections (the host's composition; empty where it hands none).</summary>
    public IReadOnlyList<DetailsViewDescriptor> Embeds => _embeds?.Invoke()?.All ?? Array.Empty<DetailsViewDescriptor>();

    /// <summary>The section instance of embed <paramref name="id"/> (created on first use, one per tab).</summary>
    public IDetailsViewInstance EmbedInstance(string id)
    {
        if (_embedInstances.TryGetValue(id, out var v)) return v;
        var d = Embeds.First(x => x.Id == id);
        return _embedInstances[id] = d.Create();
    }

    private readonly List<Hrot.Editor.AiShared.Windows.IPublishesFieldRects> _drawnPublishers = new();
    private readonly List<Hrot.Editor.AiShared.Windows.DetailsFieldRect> _sectionRects = new();   // ⭐ CE-18043 — only the sections drawn this frame: a folded one publishes nothing

    /// <inheritdoc/>
    public void AddFieldRects(List<Hrot.Editor.AiShared.Windows.DetailsFieldRect> into)
    {
        into.AddRange(_sectionRects);
        for (int i = 0; i < _drawnPublishers.Count; i++) _drawnPublishers[i].AddFieldRects(into);
    }

    private readonly Dictionary<string, string> _sectionLabels = new(StringComparer.Ordinal);
    private string SectionLabel(DetailsViewDescriptor d) => _sectionLabels.TryGetValue(d.Id, out var l) ? l : _sectionLabels[d.Id] = "section: " + d.Title;

    private void DrawEmbeds(DetailsContext context, string idScope, bool replay)
    {
        foreach (var d in Embeds)
        {
            if (!d.AppliesTo(context)) continue;
            bool open = Section(d.Title, "embed." + d.Id);
            var a = ImGui.GetItemRectMin(); var z = ImGui.GetItemRectMax();   // ⭐ CE-18043 — the heading: it starts folded, so a walk clicks it first
            _sectionRects.Add(new(SectionLabel(d), a.X, a.Y, z.X, z.Y));
            if (!open) continue;
            if (replay) ImGui.BeginDisabled();   // BV-46: managing and assigning is disabled in the replay browser
            var section = EmbedInstance(d.Id);
            section.Draw(context, idScope + "/" + d.Id);
            if (section is Hrot.Editor.AiShared.Windows.IPublishesFieldRects p) _drawnPublishers.Add(p);
            if (replay) ImGui.EndDisabled();
        }
    }

    /// <summary>⭐ <c>CE-1315</c> — every behaviour running on <paramref name="unit"/> (task, SOP, paused task, attached blueprints),
    /// through <see cref="OccurrenceSlotCatalog"/>; empty without a registry.</summary>
    internal IReadOnlyList<RunningBehaviourView> Running(EntityRepository world, Entity unit)
        => _registry?.Invoke() is { } reg
            ? BrainRunningBehaviours.From(OccurrenceSlotCatalog.Read(world, unit, reg, _blueprints?.Invoke()))
            : Array.Empty<RunningBehaviourView>();

    private (EntityBrainViewPanelViewModel Vm, BrainSnapshot? Brain) BuildAndPublish(DetailsContext context, string idScope)
    {
        var panelId = $"{idScope}/{EntityBrainViewDescriptor.ViewId}";
        PanelSnapshot.DeclareInstrumented(panelId);
        bool hasTarget = context.Entities is { Count: 1 };
        var entity = hasTarget ? context.Entities[0] : Entity.Null;
        var brain = hasTarget && _world() is { } w ? BrainSnapshot.Read(w, entity, _behaviorName, _definition) : null;
        var vm = new EntityBrainViewPanelViewModel(panelId, EntityBrainViewDescriptor.ViewId, hasTarget, hasTarget ? entity.Index : -1,
            brain?.ToJson());
        if (PanelSnapshot.CaptureEnabled) PanelSnapshot.Register(vm);
        return (vm, brain);
    }

    internal EntityBrainViewPanelViewModel SimulateDraw(DetailsContext context, string idScope) => BuildAndPublish(context, idScope).Vm;

    public void Dispose()
    {
        foreach (var v in _embedInstances.Values) v.Dispose();
        _embedInstances.Clear();
    }

    public void Draw(DetailsContext context, string idScope)
    {
        _drawnPublishers.Clear();
        _sectionRects.Clear();
        var (_, b) = BuildAndPublish(context, idScope);
        if (b is null)
        {
            // ⭐ CE-1316 (BV-47) — a unit with no brain still has its blueprints here (the tab applies to every single entity)
            ImGui.TextDisabled("No brain on this unit.");
            DrawEmbeds(context, idScope, context.Mode == VariableRunState.Replay);
            return;
        }
        var unit = context.Entities[0];
        var world = _world();
        bool replay = context.Mode == VariableRunState.Replay;
        // ⭐ CE-1317 (BV-48) — drawing this tab IS debugging the unit: its traces are armed while any tab draws it (released ~1 s after)
        if (!replay && world is not null) Hrot.Common.Diagnostics.Gizmos.BrainObservation.Current?.Viewed(world, unit);
        if (!b.OnBrainNode)
            ImGui.TextColored(Amber, "This node does not run the unit's brain: only its task, SOP and ROE are known here.");

        // ⭐⭐ CE-1310 (BV-34, BV-64) — every section is a collapsing header with a STABLE id (the label may carry a count); which are
        //   open is ImGui's own memory, nothing forced
        // ⭐ CE-1327 — every list is a table: sizable columns, a line grid, alternating row background (the user's ask, 2026-10-25)
        if (Section("Doing", "doing") && BeginGrid("doing", ("", 0.25f), ("", 0.75f)))
        {
            GridRow("Task", b.Doing + (b.SinceSeconds is { } s ? $"  ({s:0} s)" : ""));
            // ⭐ CE-3494 (DESIGN_Unit_Intent.md §5 C) — what the unit does NEXT: its pending intent, applied when time advances (the intent
            //   section above edits it; this section only monitors). The text is built once per intent record, never per frame (R-2084).
            if (world is not null && NextOf(world, unit) is { } next)
            {
                GridRow("Next", next);
                // ⭐ CE-3494 (§5 C) — a new task restarts the behaviour: a staged edit to its memory would land on a run that is gone
                LastStagedWarning = _stagedPending?.Invoke() == true ? _lostText : null;
                if (LastStagedWarning is { } lost) GridRow("", lost);
            }
            if (b.Origin is { } o) GridRow("Ordered by", o + (b.Urgency is { } u ? $"  · {u}" : ""));
            if (b.Paused is { } p) GridRow("Paused", p);
            if (b.Sop is { } sop)
            {
                GridRow("SOP", sop);
                // ⭐ CE-1326 — jump to the SOP's graph, live on this unit
                if (world is not null && SopName(world, unit) is { } sopName) OpenGraphButton(world, unit, sopName, idScope, "sop");
            }
            foreach (var g in b.Regions) GridRow($"Region {g.Region}", g.State);
            if (b.Roe is { } roe) GridRow("ROE", roe);
            ImGui.EndTable();
        }

        if (b.RightNow.Count > 0 && Section("Right now", "now") && BeginGrid("now", ("Channel", 0.22f), ("Doing", 0.58f), ("Progress", 0.2f)))
        {
            foreach (var r in b.RightNow)
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn(); ImGui.TextUnformatted(r.Channel);
                ImGui.TableNextColumn(); if (r.IsHold) ImGui.TextColored(Amber, r.Reason); else ImGui.TextWrapped(r.Reason);
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(r.Needed > 0 ? Invariant($"{r.Progress:0.0} / {r.Needed:0.0}") : r.Progress > 0 ? Invariant($"{r.Progress:0.0}") : "");
            }
            ImGui.EndTable();
        }

        if (b.Squad is { } squad && Section("Squad", "squad"))
        {
            ImGui.TextWrapped(squad);
            DrawMemberOrders(world, b.MemberOrders, idScope);
        }

        if (Section("Why", "why"))
        {
            if (b.Choices.Count == 0) ImGui.TextDisabled("No utility decision has run on this unit.");
            // ⭐ CE-1325 (docs/DESIGN_Utility_Decision_View.md W5) — each decision by NAME, its winner in words; opened, the decision's settings
            //   and this unit's values (the same drawing as the graph's Decision tab). ⛔ SUPERSEDED: "Decision <id>: winner <number>".
            foreach (var c in b.Choices)
            {
                var sheet = Hrot.Editor.AiShared.Utility.UtilityDecisionSheet.Build(c.DecisionId);
                var live = sheet != null && world is not null ? sheet.WithLive(world, unit) : null;
                string winner = live == null ? $"{c.Winner}" : live.IsRanking
                    ? (live.Ranked.Count > 0 ? Invariant($"{PinLabelOf(world!, live.Ranked[0].Entity)}  {live.Ranked[0].Score:0.00}") : "-")
                    : live.WinnerName ?? "-";
                string label = Invariant($"{sheet?.Name ?? $"Decision {c.DecisionId}"}  ->  {winner}   margin {c.Margin:0.00}   {c.Switches} switches");
                if (live == null) { ImGui.TextWrapped(label); continue; }
                if (ImGui.TreeNodeEx($"{label}###why{c.DecisionId}", ImGuiTreeNodeFlags.SpanAvailWidth))
                {
                    Hrot.Editor.AiShared.Utility.UtilityDecisionWidget.Draw(live, idScope + "/why", header: false,
                        unitLabel: e => PinLabelOf(world!, e));
                    ImGui.TreePop();
                }
            }
            // ⭐ CE-1319 (BV-61) — the graph's step-by-step trace is kept only for an observed unit; say which, honestly, in replay too
            if (!b.Traced) ImGui.TextDisabled(TraceLine(context.Mode));
        }

        if (Section($"Knows ({b.Contacts} identified" + (b.HeardOnly > 0 ? $", {b.HeardOnly} heard only)" : ")"), "knows"))
        {
            // ⭐ U-24 / S5 (R-4157) — his memory lives on the node that runs his brain; on any other node say so instead of "no contacts"
            if (WhereMemoryIs(world, unit) is { } where) ImGui.TextDisabled(where);
            else DrawContacts(world, b.ContactRows);
        }

        // ⭐⭐ CE-1312 (BV-56…BV-58) — a COMMANDER's picture, his units' contacts, and his report / order histories (recorded: they replay)
        if (world is not null && BrainCommandView.Read(world, unit, _behaviorName, (float)NowOf(world)) is { } cmd)
            DrawCommand(world, unit, cmd, replay);

        if (Section($"Recent changes ({b.Changes.Count})", "changes"))
        {
            if (!b.JournalOn) ImGui.TextDisabled("Journal off on this host (or no brain here).");
            // ⭐ CE-1281 (Behaviour Debugging DBG-10) — a SHORT list that scrolls on its own (the header stays), and each row's right-click
            //   menu opens the graph of the behaviour it is about
            else if (b.Changes.Count > 0 && BeginGrid("changes", ChangesHeight(b.Changes.Count), ("Time", 0.14f), ("Kind", 0.2f), ("Change", 0.66f)))
            {
                for (int i = 0; i < b.Changes.Count; i++)
                {
                    var c = b.Changes[i];
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    ImGui.PushID(i);
                    ImGui.Selectable(Invariant($"{c.At:0.0} s"), false, ImGuiSelectableFlags.SpanAllColumns);
                    if (ImGui.BeginPopupContextItem("change"))
                    {
                        if (c.Behaviour is { } beh && world is not null && Hrot.Common.Diagnostics.Gizmos.UnitDebugController.Current is { OpenGraph: not null })
                        {
                            if (ImGui.MenuItem($"Open graph of {beh}")) OpenGraph(world, unit, beh, idScope);
                        }
                        else ImGui.TextDisabled(c.Behaviour is null ? "(names no behaviour)" : "(no graph on this host)");
                        if (ImGui.MenuItem("Copy")) ImGui.SetClipboardText(Invariant($"{c.At:0.0} s  {c.Kind}  {c.Text}"));
                        ImGui.EndPopup();
                    }
                    ImGui.PopID();
                    ImGui.TableNextColumn(); ImGui.TextUnformatted(c.Kind);
                    ImGui.TableNextColumn(); ImGui.TextWrapped(c.Text);
                }
                ImGui.EndTable();
            }
        }

        if (world is not null && _settings.For(world, unit) is { Count: > 0 } groups && Section("Settings", "settings"))
            DrawSettings(world, unit, groups, editable: !replay);

        if (world is not null && Running(world, unit) is { Count: > 0 } running && Section($"Running behaviours ({running.Count})", "running"))
            DrawRunning(running, name => OpenGraphButton(world, unit, name, idScope, "rb_" + name),
                AddToWatch is null ? null : (owner, behaviour, part, role, path) => WatchMenu(unit, owner, behaviour, part, role, path));

        DrawEmbeds(context, idScope, replay);

        if (world is not null && !replay && Section("Show on map", "map")) DrawShowOnMap(world, unit);

        if (Section("Debug", "debug")) DrawDebugControls(context, idScope);
    }

    private static double NowOf(EntityRepository w) => w.HasSingleton<GlobalTime>() ? w.GetSingleton<GlobalTime>().TotalTime : 0d;

    private static void DrawCommand(EntityRepository world, Entity unit, BrainCommandView cmd, bool replay)
    {
        if (cmd.HasPicture && Section("Command picture", "picture"))
        {
            MapPin(world, unit, Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.CommandPicture, replay);
            if (cmd.Picture.Count == 0) ImGui.TextDisabled("Nothing reported yet.");
            foreach (var row in cmd.Picture) ImGui.TextUnformatted(row);
        }
        if (Section($"My units' contacts ({cmd.Contacts.Count})", "contacts"))
        {
            MapPin(world, unit, Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.SquadContacts, replay);
            if (!cmd.HasContacts || cmd.Contacts.Count == 0)
                ImGui.TextDisabled("Empty: his units have no contacts of their own eyes (above the first level they have none); see Command picture.");
            foreach (var row in cmd.Contacts) ImGui.TextUnformatted(row);
        }
        if (Section($"Reports ({cmd.Reports.Count})", "reports"))
        {
            foreach (var row in cmd.Subordinates) ImGui.TextUnformatted(row);
            History("reports", cmd.Reports, "No report to or from him yet.");
        }
        if (Section($"Orders ({cmd.OrdersReceived.Count + cmd.OrdersSent.Count})", "orders"))
        {
            ImGui.TextDisabled("Received");
            History("received", cmd.OrdersReceived, "None from his superior.");
            ImGui.TextDisabled("Sent");
            History("sent", cmd.OrdersSent, "He has ordered nobody yet.");
        }
    }

    /// <summary>A history list: newest first, a fixed height that scrolls (the last 32 — a longer one is the Timeline, BV-59).</summary>
    private static void History(string id, IReadOnlyList<BrainHistoryRow> rows, string empty)
    {
        if (rows.Count == 0) { ImGui.TextDisabled("  " + empty); return; }
        float h = Math.Min(rows.Count, 8) * ImGui.GetTextLineHeightWithSpacing() + ImGui.GetStyle().WindowPadding.Y * 2f + 2f;
        if (ImGui.BeginChild("##hist." + id, new Vector2(0, h), ImGuiChildFlags.Borders))
            foreach (var r in rows)
            {
                ImGui.TextDisabled(Invariant($"{r.At,7:0.0}s"));
                ImGui.SameLine();
                ImGui.TextUnformatted(r.Text);
            }
        ImGui.EndChild();
    }

    /// <summary>⭐ CE-1312 — a list's own "on map" checkbox: that one family pinned on this commander (BV-37, BV-50).</summary>
    private static void MapPin(EntityRepository world, Entity unit, Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags family, bool replay)
    {
        if (replay) return;
        bool on = Hrot.Common.Diagnostics.Gizmos.GizmoPins.IsPinned(world, unit, family);
        if (ImGui.Checkbox("on map##pin." + family, ref on)) Hrot.Common.Diagnostics.Gizmos.GizmoPins.Set(world, unit, family, on);
    }

    /// <summary>⭐ <c>CE-1310</c> — a section's collapsing header: <paramref name="id"/> is the stable ImGui id, so a label carrying a count
    /// keeps its open state. ⛔ Nothing forced open (BV-64) — only a frame rail opens them, once, to photograph.</summary>
    private static bool Section(string label, string id)
    {
        if (ExpandForRail) ImGui.SetNextItemOpen(true, ImGuiCond.Once);
        string icon = SectionIconKey(id);
        bool open = NodeEditor.Core.Widgets.SectionHeader.Draw($"brain.{id}", label, icon);
        if (RecordSections) DrawnSections.Add((id, icon, ImGui.GetItemRectMin(), ImGui.GetItemRectMax()));
        return open;
    }

    /// <summary>⭐ U-7 (CE-4338, Colour Icons; UI Conventions §4 — CHEVRON · coloured ICON · LABEL) — the icon of what a section is ABOUT, from the ONE glyph map (<see cref="NodeEditor.Core.Widgets.Icons"/>): doing → play, right now → clock, squad → people, why → question,
    /// knows → eye, recent changes → history, settings → gear, running behaviours → bolt-on-play, show on map → pin, debug → bug, command picture → sitemap, contacts → magnifier, reports → file, orders → route; a blueprint section embedded by the host → the blueprint bolt.
    /// ⛔ It was the pink brain on every one (the tab's own icon). An unknown id keeps the brain — a section nobody mapped is still the tab's.</summary>
    public static string SectionIconKey(string id) => id switch
    {
        "doing" => "tab/do",
        "now" => "section/time",
        "squad" => "orbat/unit",
        "why" => "doc/condition",
        "knows" => "mode/preview",
        "changes" => "tab/history",
        "settings" => "tab/settings",
        "running" => "task/running",
        "map" => "form/map-pick",
        "debug" => "section/debug",
        "picture" => "orbat/command",
        "contacts" => "section/search",
        "reports" => "doc/other",
        "orders" => "tab/orders",
        _ when id.StartsWith("embed.", StringComparison.Ordinal) => "doc/blueprint",
        _ => "tab/brain",
    };

    /// <summary>⭐ U-7 rail seam — records each section header this view draws (id, its icon key, its rectangle) while <see cref="RecordSections"/> is on.</summary>
    internal static readonly List<(string Id, string IconKey, Vector2 Min, Vector2 Max)> DrawnSections = new();
    internal static bool RecordSections;

    private readonly BrainSettingRegistry _settings = BrainSettingRegistry.Default;

    /// <summary>⭐⭐ <c>CE-1311</c> (BV-41) — the settings as the user's GROUPS (never components): one slider per setting with the type's
    /// value beside it and a reset when an authored value is set. A write is local, on the node that runs the brain (R-1036).</summary>
    private static void DrawSettings(EntityRepository world, Entity unit,
        IReadOnlyList<(string Group, IReadOnlyList<(IBrainSettingProvider Provider, BrainSetting Setting)> Settings)> groups, bool editable)
    {
        // ⭐ CE-1327 — a table, so a long label can never run under its slider (the user saw them overlap): label · slider · type · reset
        if (!BeginGrid("settings", ("Setting", 0.3f), ("Value", 0.42f), ("Type", 0.14f), ("", 0.14f))) return;
        foreach (var (group, settings) in groups)
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextDisabled(group);
            foreach (var (provider, s) in settings)
            {
                ImGui.PushID(provider.Group + "/" + s.Key);
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.TextUnformatted("  " + s.Label);
                if (s.Tooltip is { } labelTip && ImGui.IsItemHovered()) ImGui.SetTooltip(labelTip);
                ImGui.TableNextColumn();
                float v = s.Value;
                ImGui.SetNextItemWidth(-1f);
                if (!editable) ImGui.BeginDisabled();
                string format = s.Presets is { Count: > 0 } presets ? $"%.2f  {Nearest(presets, v)}" : "%.2f";
                if (ImGui.SliderFloat("##v", ref v, s.Min, s.Max, format)) provider.Write(world, unit, s.Key, v);
                if (!editable) ImGui.EndDisabled();
                if (s.Tooltip is { } tip && ImGui.IsItemHovered()) ImGui.SetTooltip(tip);
                ImGui.TableNextColumn();
                ImGui.TextDisabled(Invariant($"type {s.TypeValue:0.00}"));
                ImGui.TableNextColumn();
                if (s.IsAuthored && editable)
                {
                    if (ImGui.SmallButton("reset")) provider.Reset(world, unit, s.Key);
                    if (ImGui.IsItemHovered()) ImGui.SetTooltip("Back to the type's value (clears the authored value).");
                }
                ImGui.PopID();
            }
        }
        ImGui.EndTable();
    }

    private static string Nearest(IReadOnlyList<(string Name, float Value)> presets, float v)
        => presets.OrderBy(p => MathF.Abs(p.Value - v)).First().Name;

    /// <summary>⭐⭐ <c>CE-1317</c> (BV-49, BV-50) — ONE map-gizmo family per checkbox, the brain-debug families only (⛔ no Path, the user's
    /// ruling); nothing is pinned by opening the tab, and no control pins them all.</summary>
    internal static readonly Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags[] MapFamilies =
        Fdp.Toolkit.Diagnostics.Gizmos.GizmoFamilies.All.Where(f => f != Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.Path).ToArray();

    private static void DrawShowOnMap(EntityRepository world, Entity unit)
    {
        for (int i = 0; i < MapFamilies.Length; i++)
        {
            var f = MapFamilies[i];
            bool on = Hrot.Common.Diagnostics.Gizmos.GizmoPins.IsPinned(world, unit, f);
            if (i > 0 && i % 4 != 0) ImGui.SameLine();
            if (ImGui.Checkbox(Fdp.Toolkit.Diagnostics.Gizmos.GizmoFamilies.Label(f) + "##map" + i, ref on))
                Hrot.Common.Diagnostics.Gizmos.GizmoPins.Set(world, unit, f, on);
        }
    }

    /// <summary>⭐ <c>CE-1319</c> (BV-61) — what the tab says when the unit's graph trace rings are absent.</summary>
    internal static string TraceLine(VariableRunState mode) => mode == VariableRunState.Replay
        ? "Graph trace: not traced during the recording (Observe all brain units while recording traces everyone)."
        : "Graph trace: armed while this tab shows the unit (it fills from the next decision).";

    /// <summary>A frame rail opens the nodes once to photograph them; the product never forces an open state (BV-64).</summary>
    internal static bool ExpandForRail;

    /// <summary>⭐ <c>CE-1315</c> (BV-42, BV-43) — one tree node per running behaviour; its parameters and variables are the inspector's
    /// own read-only dump (<see cref="Fdp.Presentation.Utils.ImGuiPropertyTree"/>: the registered renderers, fixed lists at their Count).
    /// ImGui remembers what is open (BV-64).</summary>
    /// <summary>⭐ <c>CE-1286</c> (Brain View §12t) — a dump row's right-click menu: the slot (owner, behaviour, part, params / variables) and the
    /// row's path (<c>$.A.B</c>). Null ⇒ no menu.</summary>
    internal delegate void DumpRowMenu(SlotOwnerKind owner, string behaviour, string? part, OccurrenceSlotCatalog.SlotFieldRole role, string path);

    /// <summary>⭐ <c>CE-1286</c> — pins a row into the Watch (the host's: the perspective registrar sets it where it builds the Watch).
    /// Null ⇒ this host has no Watch, and the dump offers no <i>Add to Watch</i>.</summary>
    public static Action<Hrot.Editor.AiShared.Variables.VariableRow>? AddToWatch { get; set; }

    private string? _watchNote;

    /// <summary>⭐ <c>CE-1286</c> — the dump row's <i>Add to Watch</i>: an <see cref="Hrot.Editor.AiShared.Variables.OccurrenceWatchRows"/> row,
    /// read through the slot reader and written through R-1041's one live write (C# behaviours included).</summary>
    private void WatchMenu(Entity unit, SlotOwnerKind owner, string behaviour, string? part, OccurrenceSlotCatalog.SlotFieldRole role, string path)
    {
        string field = path.StartsWith("$.", StringComparison.Ordinal) ? path[2..] : path;
        if (!ImGui.MenuItem("Add to Watch")) return;
        var row = Hrot.Editor.AiShared.Variables.OccurrenceWatchRows.Build(_world, unit, () => _registry?.Invoke(), () => _blueprints?.Invoke(),
            new Hrot.Editor.AiShared.Variables.OccurrenceWatchRows.Address(owner, behaviour, part, role), field, out var error);
        if (row is null) { _watchNote = $"cannot watch {field}: {error}"; return; }
        AddToWatch?.Invoke(row);
        _watchNote = $"{behaviour} · {field} is in the Watch";
    }

    private void DrawRunning(IReadOnlyList<RunningBehaviourView> running, Action<string>? openGraph = null, DumpRowMenu? rowMenu = null)
    {
        for (int i = 0; i < running.Count; i++)
        {
            var r = running[i];
            ImGui.PushID(i);
            if (ExpandForRail) ImGui.SetNextItemOpen(true, ImGuiCond.Once);
            bool open = ImGui.TreeNodeEx($"{r.OwnerLabel} · {r.Name}##rb", ImGuiTreeNodeFlags.AllowOverlap);
            openGraph?.Invoke(r.Name);   // ⭐ CE-1326 / CE-1327 — its graph, live on this unit, on the node's own line (open or closed)
            if (open)
            {
                DrawValues(r.Parameters, r.Variables, r.HiddenVariableMembers, rowMenu, r.Owner, r.Name, null);
                for (int p = 0; p < r.Parts.Count; p++)
                {
                    var part = r.Parts[p];
                    ImGui.PushID(p);
                    if (ExpandForRail) ImGui.SetNextItemOpen(true, ImGuiCond.Once);
                    if (ImGui.TreeNodeEx((part.IsHostedChild ? "hosted · " : "") + part.Label + "##part", ImGuiTreeNodeFlags.SpanAvailWidth))
                    {
                        DrawValues(part.Parameters, part.Variables, Array.Empty<string>(), rowMenu, r.Owner, r.Name, part.SlotLabel);
                        ImGui.TreePop();
                    }
                    ImGui.PopID();
                }
                ImGui.TreePop();
            }
            ImGui.PopID();
        }
    }

    private void DrawValues(object? parameters, object? variables, IReadOnlyCollection<string> hidden,
        DumpRowMenu? rowMenu = null, SlotOwnerKind owner = SlotOwnerKind.OwnerUnknown, string behaviour = "", string? part = null)
    {
        if (parameters is not null)
        {
            ImGui.TextDisabled("Parameters");
            ImGui.PushID("params");
            Fdp.Presentation.Utils.ImGuiPropertyTree.Render(parameters, null, null, out _,
                rowMenu is null ? null : path => rowMenu(owner, behaviour, part, OccurrenceSlotCatalog.SlotFieldRole.FieldParams, path));
            ImGui.PopID();
        }
        if (variables is not null)
        {
            ImGui.TextDisabled("Variables");
            ImGui.PushID("vars");
            Fdp.Presentation.Utils.ImGuiPropertyTree.Render(variables, null, m => !hidden.Contains(m.Name), out _,
                rowMenu is null ? null : path => rowMenu(owner, behaviour, part, OccurrenceSlotCatalog.SlotFieldRole.FieldVariables, path));
            ImGui.PopID();
        }
        if (_watchNote is { } note) ImGui.TextDisabled(note);
        if (parameters is null && variables is null) ImGui.TextDisabled("(no parameters or variables)");
    }

    private string? _breakNote;

    /// <summary>⭐ <c>CE-1257</c> / <c>CE-1258</c> — the debugging buttons (follow, open the running graph, break when it changes its mind),
    /// where the host composes the controller (the editor). ⭐ <c>CE-1317</c> — in the tab's <b>Debug</b> section.</summary>
    private void DrawDebugControls(DetailsContext context, string idScope)
    {
        if (Hrot.Common.Diagnostics.Gizmos.UnitDebugController.Current is not { } c || _world() is not { } w)
        {
            ImGui.TextDisabled("No debugger on this host.");
            return;
        }
        var unit = context.Entities[0];
        // ⭐ CE-1329 (Brain View §12r BV-71) — forget what is remembered for this unit (its Show on map ticks, its trace, the camera following
        //   it); the Settings menu resets the whole scenario
        if (Fdp.Toolkit.Behavior.Diagnostics.UnitDebugSettings.NetIdOf(w, unit) is var resetId and not 0
            && Fdp.Toolkit.Behavior.Diagnostics.UnitDebugSettings.Peek(w) is { } settings && (settings.Remembered.ContainsKey(resetId) || settings.Followed == resetId))
        {
            if (ImGui.Button("Reset this unit's debug settings"))
            {
                if (settings.Followed == resetId) Hrot.UI.Common.Map3D.ViewControl.Of(w)?.StopFollowing();
                settings.ResetUnit(resetId);
                _breakNote = "this unit's debug settings are forgotten";
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Unpins its map gizmos, turns off its remembered trace and stops the camera following it (remembered per scenario).");
        }
        // ⭐ CE-1283 (docs/DESIGN_Behaviour_Debugging.md DBG-2) — ONE global switch: every unit with a brain traced, remembered per scenario
        {
            var store = Fdp.Toolkit.Behavior.Diagnostics.UnitDebugSettings.Of(w);
            bool all = store.ObserveAll;
            if (ImGui.Checkbox("Observe all brain units", ref all)) store.SetObserveAll(all);
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Trace every unit with a brain (graph steps and decisions), not only the one this tab shows. Remembered per scenario.");
        }
        // ⛔ CE-1317 (BV-48) — the "Debug this unit" checkbox is gone: viewing the tab arms the traces, and the map families are
        //   pinned one by one in "Show on map"
        // ⭐ CE-1293 (docs/DESIGN_Unit_Camera.md UC-2) — watch him: the map's 3-D camera follows this unit (wheel: in to his eyes)
        if (Hrot.UI.Common.Map3D.ViewControl.Of(w) is { } view)
        {
            if (ImGui.Button("Follow"))
                _breakNote = view.FollowUnit(unit) ?? "the map camera follows it (W/A/S/D or Esc lets go)";
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("The map's 3-D camera follows this unit: the wheel goes in to his eyes, RMB orbits.");
        }
        // ⛔ CE-1327 — the "Open running behaviour" button is gone: every running behaviour (and the SOP) has its own "Open graph" in
        //   its section (CE-1326), with the same pinned / docked rule (CE-1318 BV-55). The user, 2026-10-25: "If we allow opening the
        //   behavior … we do not need any special open Running behavior button."
        if (c.ArmJournalBreak is { } arm)
        {
            if (ImGui.Button("Break when it changes its mind"))
                _breakNote = arm(w, unit) is { } id ? $"breakpoint {id} armed" : "no breakpoint manager on this host";
        }
        if (_breakNote is { } note) ImGui.TextDisabled(note);

        // ⭐ CE-1323 (Behaviour Debugging §9) — stop when THIS unit's running behaviour takes a step: a state entered / left, anything
        //   inside a state, a transition, an event, a tree node — set on this unit by default
        if (RunningBehaviourLocator.Resolve(w, unit, _behaviorName, _definition) is { } now)
        {
            ImGui.Separator();
            ImGui.PushID("stopwhen");
            BrainStopWhen.Draw(unit, now.Name, _definition?.Invoke(now.BehaviorId), e => PinLabelOf(w, e));
            ImGui.PopID();
        }
    }

    /// <summary>⭐ <c>CE-1326</c> — "Open graph" beside a behaviour (the SOP, a running behaviour): its graph, live on this unit — PINNED to him
    /// from a pinned tab, following the selection from the docked one (the "Open running behaviour" rule, CE-1318).</summary>
    private void OpenGraphButton(EntityRepository w, Entity unit, string behaviour, string idScope, string id)
    {
        if (Hrot.Common.Diagnostics.Gizmos.UnitDebugController.Current is not { OpenGraph: { } open } c) return;
        ImGui.SameLine();
        if (ImGui.SmallButton($"Open graph##{id}")) OpenGraph(w, unit, behaviour, idScope);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip($"Opens {behaviour}'s graph with this unit's live values.");
    }

    /// <summary>The click of every "Open graph" link (the SOP, a running behaviour, a member's order): opens <paramref name="behaviour"/>'s
    /// graph — pinned to <paramref name="unit"/> from a pinned tab. Internal so a rail drives the link without a mouse.</summary>
    internal bool OpenGraph(EntityRepository w, Entity unit, string behaviour, string idScope)
    {
        if (Hrot.Common.Diagnostics.Gizmos.UnitDebugController.Current is not { OpenGraph: { } open } c) return false;
        bool pinned = IsPinnedScope(idScope);
        bool ok = pinned && c.OpenGraphPinned is { } openPinned ? openPinned(behaviour, unit, PinLabelOf(w, unit)) : open(behaviour);
        _breakNote = ok ? $"opened {behaviour}" : $"{behaviour} has no graph in this editor";
        return ok;
    }

    /// <summary>The SOP the unit runs, by its registered name; null when none.</summary>
    private string? SopName(EntityRepository w, Entity unit)
        => w.IsComponentTypeRegistered<SopState>() && w.HasComponent<SopState>(unit) && w.GetComponentRO<SopState>(unit).SopHash is int h and not 0
            ? _behaviorName(h) : null;

    /// <summary>⭐ <c>CE-1318</c> — this tab is a PIN (its window id is <see cref="Hrot.Editor.AiShared.Windows.DetailsWindow.PinIdFor"/>'s), not the
    /// docked tab that follows the selection.</summary>
    internal static bool IsPinnedScope(string idScope) => idScope.StartsWith("details_pin_", StringComparison.Ordinal);

    /// <summary>How a pinned graph's tab names the unit: its network id, else its local handle.</summary>
    public static string PinLabelOf(EntityRepository world, Entity unit)
    {
        long net = world.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()
            ? Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(world, unit) : 0;
        return net != 0 ? $"#{net}" : $"#{unit.Index}";
    }

    private static readonly Vector4 Amber = new(1f, 0.75f, 0.2f, 1f);

    /// <summary>⭐ <c>CE-1327</c> — the tab's ONE list shape: sizable columns (their starting share of the width), a line grid, alternating row
    /// backgrounds. A column with an empty name draws no header row. Returns false when ImGui clips it (then no <c>EndTable</c>).</summary>
    /// <summary>⭐ <c>CE-1281</c> — the Recent changes list shows at most this many rows before it scrolls on its own.</summary>
    internal const int ChangesVisibleRows = 8;

    /// <summary>⭐ <c>CE-1281</c> — the list's height: its rows up to <see cref="ChangesVisibleRows"/> (plus the header), so a short list has no
    /// empty space and a long one scrolls inside the panel.</summary>
    internal static float ChangesHeight(int rows) => (Math.Min(rows, ChangesVisibleRows) + 1) * (ImGui.GetTextLineHeightWithSpacing() + 4f) + 4f;

    /// <summary>⭐ <c>CE-1281</c> — a grid of a fixed <paramref name="height"/> that scrolls on its own, its header row frozen.</summary>
    internal static bool BeginGrid(string id, float height, params (string Name, float Weight)[] columns)
    {
        const ImGuiTableFlags flags = ImGuiTableFlags.Resizable | ImGuiTableFlags.RowBg | ImGuiTableFlags.Borders | ImGuiTableFlags.SizingStretchProp
                                      | ImGuiTableFlags.ScrollY;
        if (!ImGui.BeginTable("##grid." + id, columns.Length, flags, new Vector2(0f, height))) return false;
        ImGui.TableSetupScrollFreeze(0, 1);
        foreach (var (name, weight) in columns) ImGui.TableSetupColumn(name, ImGuiTableColumnFlags.WidthStretch, weight);
        ImGui.TableHeadersRow();
        return true;
    }

    internal static bool BeginGrid(string id, params (string Name, float Weight)[] columns)
    {
        const ImGuiTableFlags flags = ImGuiTableFlags.Resizable | ImGuiTableFlags.RowBg | ImGuiTableFlags.Borders | ImGuiTableFlags.SizingStretchProp;
        if (!ImGui.BeginTable("##grid." + id, columns.Length, flags)) return false;
        foreach (var (name, weight) in columns) ImGui.TableSetupColumn(name, ImGuiTableColumnFlags.WidthStretch, weight);
        if (columns.Any(c => c.Name.Length > 0)) ImGui.TableHeadersRow();
        return true;
    }

    /// <summary>A label · value row of a two-column grid (the value wraps).</summary>
    private static void GridRow(string label, string value)
    {
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        ImGui.TextUnformatted(label);
        ImGui.TableNextColumn();
        ImGui.TextWrapped(value);
    }

    /// <summary>⭐ <c>CE-1327</c> — the host's camera jump: centre the map (2-D or 3-D) on a sim position. Null on a host with no map.</summary>
    public static Func<EntityRepository, Vector3, bool>? JumpCamera { get; set; }

    /// <summary>⭐ U-24 / S5 (R-4157) — the one line a node WITHOUT the unit's brain shows in place of his contacts (his <see cref="TargetMemory"/> is on the brain's node alone); null where the memory is here.</summary>
    internal static string? WhereMemoryIs(ISimulationView? view, Entity unit)
        => view is null || BrainSnapshot.Has<TargetMemory>(view, unit) ? null : "His memory is on the node that runs his brain - his contacts are shown there.";

    /// <summary>⭐ <c>CE-1327</c> — the unit's contacts, one row each: who, how it was sensed, how far, how long ago, how fresh, and a button
    /// that brings the map's camera to where he believes it is.</summary>
    private static void DrawContacts(EntityRepository? world, IReadOnlyList<BrainContact> contacts)
    {
        if (contacts.Count == 0) { ImGui.TextDisabled("No contacts in his memory."); return; }
        if (!BeginGrid("contacts", ("Contact", 0.26f), ("How", 0.24f), ("Dist", 0.12f), ("Ago", 0.12f), ("Fresh", 0.12f), ("", 0.14f))) return;
        for (int i = 0; i < contacts.Count; i++)
        {
            var c = contacts[i];
            ImGui.PushID(i);
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            string who = c.Unit is { } u && world is not null ? NameOf(world, u) : c.Heard ? $"something (±{c.Radius:0} m)" : "unknown";
            if (c.Heard) ImGui.TextColored(Amber, who); else ImGui.TextUnformatted(who);
            ImGui.TableNextColumn(); ImGui.TextUnformatted(c.How);
            ImGui.TableNextColumn(); ImGui.TextUnformatted($"{c.Distance:0} m");
            ImGui.TableNextColumn(); ImGui.TextUnformatted(c.AgeSeconds is { } a ? Invariant($"{a:0.0} s") : "-");
            ImGui.TableNextColumn(); ImGui.TextUnformatted(Invariant($"{c.Freshness:0.00}"));
            ImGui.TableNextColumn();
            if (JumpCamera is { } jump && world is not null)
            {
                if (ImGui.SmallButton("Camera")) jump(world, c.Position);
                if (ImGui.IsItemHovered())
                    ImGui.SetTooltip($"Bring the map's camera to where he believes it is ({c.Position.X:0}, {c.Position.Y:0}).");
            }
            ImGui.PopID();
        }
        ImGui.EndTable();
    }

    /// <summary>⭐ <c>CE-1282</c> — each member's order: who, what carries it out (with the same "Open graph" link the running behaviours use), where.</summary>
    private void DrawMemberOrders(EntityRepository? world, IReadOnlyList<BrainMemberOrder> orders, string idScope)
    {
        if (world is null || orders.Count == 0) return;
        for (int i = 0; i < orders.Count; i++)
        {
            var o = orders[i];
            ImGui.PushID(i);
            string what = o.Behaviour.Length > 0 ? o.Behaviour : $"order {o.Kind}";
            ImGui.TextUnformatted($"{NameOf(world, o.Member)}: {what} -> ({o.Point.X:0}, {o.Point.Y:0}){(o.Cover ? " cover" : "")}");
            if (o.Behaviour.Length > 0) OpenGraphButton(world, o.Member, o.Behaviour, idScope, "ord_" + i);
            ImGui.PopID();
        }
    }

    /// <summary>A unit as the tab names it: its name and network id ("Rifleman #1004"), else the id.</summary>
    private static string NameOf(EntityRepository world, Entity unit)
    {
        string id = PinLabelOf(world, unit);
        return world.IsComponentTypeRegistered<EntityInfo>() && world.HasComponent<EntityInfo>(unit)
               && world.GetComponentRO<EntityInfo>(unit).Name is { IsEmpty: false } n ? $"{n} {id}" : id;
    }
}

/// <summary>⭐ <c>CE-1248</c> (BV-1) — <c>details.brain</c>, one entity with a brain, every host. ⚠ Rank 34, not the designed 44: the
/// Summary card (35) is the default card on every host and 44 would have replaced it for every brain unit — the tab is offered, the AI
/// tab (45, editor) and Summary stay defaults.</summary>
public static class EntityBrainViewDescriptor
{
    public const string ViewId = "details.brain";
    public const int Rank = 34;

    /// <param name="embeds">⭐ CE-1316 / CE-1314 — the views this tab draws as sections (the AI tab's editing, the Entity Blueprints
    /// panel). ⭐ BV-47: with embeds the tab applies to EVERY single entity a section applies to — a unit with no brain keeps its
    /// blueprints here; without, only to one with a brain (as before).</param>
    public static DetailsViewDescriptor For(Func<EntityRepository?> world, Func<int, string?> behaviorName,
        Func<int, BehaviorDefinition?>? definition = null, Func<BehaviorRegistry?>? registry = null,
        Func<Fdp.Toolkit.Blueprints.BlueprintRegistry?>? blueprints = null, Func<DetailsViewRegistry?>? embeds = null,
        Func<bool>? stagedPending = null)
    {
        var withBrain = DetailsViewPredicates.OneEntityWithBrain(e => world() is { } w && BrainSnapshot.Has<BehaviorState>(w, e));
        return new(ViewId, "Brain", Rank,
               context => withBrain(context)
                          || (DetailsViewPredicates.ExactlyOneEntity(context) && embeds?.Invoke() is { } r && r.All.Any(d => d.AppliesTo(context))
                              && !(world() is { } dw && Hrot.Presentation.Forms.DoorEdits.IsDoor(dw, context.Entities[0]))),   // ⭐ CE-6641 — a terrain door has no brain and no blueprints
               () => new EntityBrainView(world, behaviorName, definition, registry, blueprints, embeds, stagedPending));
    }
}
