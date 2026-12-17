using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fhsm.Kernel.Data;
using Hrot.AiEditor.Persistence;
using Hrot.AiEditor.Persistence.Emit;
using Hrot.AiEditor.Persistence.Hsm;
using Hrot.Editor.AiShared;
using Hrot.Editor.AiShared.Blackboard;
using Hrot.Hsm.Editor.Model;

namespace Hrot.Hsm.Editor.Persistence;

/// <summary>
/// Maps between the editor model (HsmAsset) and the persisted DTO (HsmAssetDto).
/// Design §3 D3 / §5.2/§5.4: editor⇄DTO mapping both ways.
/// Runtime-only fields excluded: Blob/Metadata, FlatIndex, *PinId,
/// LoadDiagnosticMessage, IsDirty, Changed, IsBreakpoint.
/// </summary>
public static class HsmAssetMapper
{
    // ── Model → DTO ───────────────────────────────────────────────────────────

    /// <summary>Maps an HsmAsset (editor model) to an HsmAssetDto (persisted form).</summary>
    public static HsmAssetDto ToDto(HsmAsset asset)
    {
        var dto = new HsmAssetDto
        {
            AssetId            = asset.AssetId,
            Name               = asset.Name,
            TargetNamespace    = asset.TargetNamespace,
            BlackboardTypeName = asset.BlackboardTypeName,
            Canvas = new HsmCanvasDto
            {
                PanX = asset.CanvasPanOffset.X,
                PanY = asset.CanvasPanOffset.Y,
                Zoom = asset.CanvasZoomLevel,
            },
        };

        // Build event-id-to-name lookup for DeferredEventNames mapping
        var eventIdToName = new Dictionary<ushort, string>();
        foreach (var ev in asset.AllEvents)
            eventIdToName[ev.EventId] = ev.Name;

        // States (excluding synthetic RootState)
        foreach (var s in asset.AllStates)
        {
            var stateDto = new StateNodeDto
            {
                StableId       = s.StableId,
                Name           = s.Name,
                IsInitial      = s.IsInitial,
                IsHistory      = s.IsHistory,
                IsDeepHistory  = s.IsDeepHistory,
                IsParallel     = s.IsParallel,
                IsFinal        = s.IsFinal,
                // ⭐ CE-417 (slice 4a): the four slots are bindings in the model too — a straight copy.
                OnEntry        = BehaviorActionBindingMapping.ToDto(s.OnEntry),
                OnExit         = BehaviorActionBindingMapping.ToDto(s.OnExit),
                Activity       = BehaviorActionBindingMapping.ToDto(s.Activity),
                Timer          = BehaviorActionBindingMapping.ToDto(s.Timer),
                RegionIndex    = s.RegionIndex,
                SubtreeAssetId = s.SubtreeAssetId,   // DEBT-AIB-028(a)
                SubtreeName    = s.SubtreeName,      // E5 / Q36-B = A
                SubtreeParamsVariable = s.SubtreeParamsVariable,   // CE-439
                SopOrder       = CopySopOrder(s.SopOrder),          // CE-2083
                X              = s.Position.X,
                Y              = s.Position.Y,
                Comment        = s.Comment,
                IsCollapsed    = s.IsCollapsed,
                ColorOverride  = s.ColorOverride,
                ParentStableId = s.Parent?.Parent != null ? s.Parent?.StableId : null,
            };

            if (s.SizeOverride.HasValue)
            {
                stateDto.SizeOverrideX = s.SizeOverride.Value.X;
                stateDto.SizeOverrideY = s.SizeOverride.Value.Y;
            }

            // Deferred event names (preserve ordering from DeferredEventIds for round-trip stability)
            foreach (var deferredId in s.DeferredEventIds)
            {
                if (eventIdToName.TryGetValue(deferredId, out var evName))
                    stateDto.DeferredEventNames.Add(evName);
            }

            foreach (var child in s.Children)
                stateDto.ChildStableIds.Add(child.StableId);

            dto.States.Add(stateDto);
        }

        // Regions
        foreach (var r in asset.AllRegions)
        {
            dto.Regions.Add(new RegionNodeDto
            {
                StableId            = r.StableId,
                RegionIndex         = r.RegionIndex,
                Name                = r.Name,
                Priority            = r.Priority,
                InitialChildStableId = r.InitialChild?.StableId,
                // BP-299: ownership is written explicitly now. The owner is the state whose
                // RegionNodes contains this region -- the model already knows it; only the JSON did not.
                OwnerStableId        = OwnerOf(asset, r)?.StableId,
                PreferredSize       = r.PreferredSize,
                Comment             = r.Comment,
                ColorOverride       = r.ColorOverride,
            });
        }

        // Transitions
        foreach (var t in asset.AllTransitions)
        {
            var tDto = new TransitionNodeDto
            {
                VisualId              = t.VisualId,
                SourceStableId        = t.Source.StableId,
                TargetStableId        = t.Target.StableId,
                EventName             = t.EventName,
                // ⭐ CE-417: guard and action are bindings, each with its own field — a straight copy.
                Guard                 = BehaviorActionBindingMapping.ToDto(t.Guard),
                Action                = BehaviorActionBindingMapping.ToDto(t.Action),
                Priority              = t.Priority,
                Kind                  = (TransitionKindDto)t.Kind,
                SyncGroupId           = t.SyncGroupId,
                Comment               = t.Comment,
                IsPolled              = t.IsPolled,   // CE-381
            };
            foreach (var wp in t.Waypoints)
                tDto.Waypoints.Add(new WaypointDto { X = wp.X, Y = wp.Y });
            dto.Transitions.Add(tDto);
        }

        // Global transitions
        foreach (var g in asset.AllGlobalTransitions)
        {
            dto.GlobalTransitions.Add(new GlobalTransitionNodeDto
            {
                VisualId              = g.VisualId,
                TargetStableId        = g.Target.StableId,
                EventName             = g.EventName,
                Guard                 = BehaviorActionBindingMapping.ToDto(g.Guard),   // CE-417
                Action                = BehaviorActionBindingMapping.ToDto(g.Action),
                Priority              = g.Priority,
                Comment               = g.Comment,
            });
        }

        // Events (EventId included for emit-core byte-identity; re-assigned sequentially
        // by the Phase-2 generator once JSON becomes the source of truth).
        foreach (var ev in asset.AllEvents)
        {
            dto.Events.Add(new EventDefinitionDto
            {
                Name         = ev.Name,
                PayloadSize  = ev.PayloadSize,
                IsIndirect   = ev.IsIndirect,
                IsDeferrable = ev.IsDeferrable,
                EventId      = ev.EventId,
            });
        }

        // Suppressions (§5.2)
        foreach (var (varName, writerKey) in asset.GetConflictSuppressions())
            dto.Suppressions.Conflict.Add(new HsmConflictSuppressionDto { VariableName = varName, WriterPairKey = writerKey });
        foreach (var varName in asset.GetUnusedSuppressions())
            dto.Suppressions.Unused.Add(varName);
        foreach (var varName in asset.GetConcurrentWritesAllowed())
            (dto.Suppressions.ConcurrentWritesAllowed ??= new()).Add(varName);

        // ⭐⭐⭐ Batch 91 (91b) — Approach-A ALIASES (persistence design :132).
        //    🔴 These never persisted: the only writers to _aliases were rename, AddAlias and prune,
        //    and NOTHING on the load path touched them ⇒ every alias a designer authored was gone on
        //    reopen, with the badge, the type match and the cross-region refusal that guarded it.
        //    ⛔ Emitted ONLY when non-empty (the DTO field is nullable, WhenWritingNull) — no shipped
        //    asset can contain an alias, so the whole corpus stays byte-identical.
        foreach (var kv in asset.GetAllAliases())
        {
            if (kv.Value.Count == 0) continue;
            var list = new List<Hrot.AiEditor.Persistence.BlackboardAliasBindingDto>();
            foreach (var a in kv.Value)
            {
                list.Add(new Hrot.AiEditor.Persistence.BlackboardAliasBindingDto
                {
                    RequiringAssetId   = a.RequiringAssetId,
                    RequiringElementId = a.RequiringElementId,
                    RequiringAssetName = a.RequiringAssetName,
                    RequiredByPath     = a.RequiredByPath,
                    // ⭐ FullName, the same spelling every other persisted type id uses.
                    DtoTypeId          = a.DtoType?.FullName ?? string.Empty,
                });
            }
            (dto.Aliases ??= new())[kv.Key] = list;
        }

        // Blackboard (§5.4)
        dto.Blackboard = BlackboardToDto(asset);

        // ⭐ CE-503 — the bound resolver asset (the BTree's CE-428 field, now shared). ⚠ Must round-trip: an editor save that
        //   dropped it would silently unbind the resolver — the defect CE-428 found on the BTree mapper.
        dto.Resolver = asset.Resolver is { } resolver
            ? new Hrot.AiEditor.Persistence.BTree.BehaviorResolverRefDto { AssetId = resolver.AssetId, Name = resolver.Name, ShapeHash = resolver.ShapeHash }
            : null;
        dto.ParamsDtoTypeId = asset.ParamsDtoTypeId;   // ⭐ CE-2133 — must round-trip like the resolver
        dto.Classes = asset.Classes is { Count: > 0 } c ? new System.Collections.Generic.List<string>(c) : null;   // ⭐ CE-6558 — round-trips
        dto.ParamsDefaultJson = Hrot.Editor.AiShared.Blackboard.ReservedParamsVariable.Find(asset.BlackboardVariables)?.DefaultValueJson
                                ?? asset.ParamsDefaultJson;   // ⭐ CE-2135

        return Hrot.AiEditor.Persistence.WorkingStateVariables.Mark(dto);   // ⭐ CE-3193 — working state, from the bindings
    }

    // ── DTO → Model ───────────────────────────────────────────────────────────

    /// <summary>
    /// Maps an HsmAssetDto (persisted form) to an HsmAsset (editor model).
    /// The returned asset has empty Blob/Metadata (runtime-only; filled in after assembly load).
    /// </summary>
    public static HsmAsset FromDto(HsmAssetDto dto)
        => ToModel(dto, string.Empty, true);

    /// <summary>
    /// Maps an HsmAssetDto to an HsmAsset, setting SourceFilePath and IsEditorOwned explicitly.
    /// Design §3 D4 / PU-301: used by the JSON file-based contributor so the loaded model
    /// carries the correct SourceFilePath and ownership flag.
    /// </summary>
    public static HsmAsset ToModel(
        HsmAssetDto dto,
        string sourceFilePath,
        bool isEditorOwned)
    {
        // ⭐ Q84 C1/D1 — fold any old History pseudo-state into its parent's flag (history is a property of the
        //    composite being re-entered). The next Save writes the migrated shape.
        Hrot.AiEditor.Persistence.Hsm.HsmHistoryMigration.Apply(dto);

        // Build empty blob / metadata placeholders (runtime-only fields)
        var emptyBlob     = new HsmDefinitionBlob();
        var emptyMetadata = new MachineMetadata();

        // Build state nodes
        var stableIdToState = new Dictionary<Guid, StateNode>();
        var stateNodes = new List<StateNode>();
        var rootState = new StateNode("__root__") { StableId = Guid.NewGuid() };

        foreach (var sDto in dto.States)
        {
            var state = new StateNode(sDto.Name)
            {
                StableId      = sDto.StableId,
                IsInitial     = sDto.IsInitial,
                IsHistory     = sDto.IsHistory,
                IsDeepHistory = sDto.IsDeepHistory,
                IsParallel    = sDto.IsParallel,
                IsFinal       = sDto.IsFinal,
                OnEntry       = BehaviorActionBindingMapping.FromDto(sDto.OnEntry),    // CE-417
                OnExit        = BehaviorActionBindingMapping.FromDto(sDto.OnExit),
                Activity      = BehaviorActionBindingMapping.FromDto(sDto.Activity),
                Timer         = BehaviorActionBindingMapping.FromDto(sDto.Timer),
                RegionIndex   = sDto.RegionIndex,
                SubtreeAssetId = sDto.SubtreeAssetId,   // DEBT-AIB-028(a)
                SubtreeName    = sDto.SubtreeName,      // E5 / Q36-B = A
                SubtreeParamsVariable = sDto.SubtreeParamsVariable,   // CE-439
                SopOrder      = CopySopOrder(sDto.SopOrder),          // CE-2083
                Position      = new Vector2(sDto.X, sDto.Y),
                Comment       = sDto.Comment,
                IsCollapsed   = sDto.IsCollapsed,
                ColorOverride = sDto.ColorOverride,
                FlatIndex     = 0,   // runtime-only; will be filled after assembly reload
            };
            if (sDto.SizeOverrideX.HasValue && sDto.SizeOverrideY.HasValue)
                state.SizeOverride = new Vector2(sDto.SizeOverrideX.Value, sDto.SizeOverrideY.Value);

            stableIdToState[sDto.StableId] = state;
            stateNodes.Add(state);
        }

        // Wire parent→child relationships
        foreach (var sDto in dto.States)
        {
            if (!stableIdToState.TryGetValue(sDto.StableId, out var state)) continue;

            if (sDto.ParentStableId.HasValue &&
                stableIdToState.TryGetValue(sDto.ParentStableId.Value, out var parent))
            {
                state.Parent = parent;
                if (!parent.Children.Contains(state))
                    parent.Children.Add(state);
            }
            else
            {
                // Top-level state: parent is the synthetic root
                state.Parent = rootState;
                if (!rootState.Children.Contains(state))
                    rootState.Children.Add(state);
            }
        }

        // Build regions
        var regionNodes = new List<RegionNode>();
        var stableIdToRegion = new Dictionary<Guid, RegionNode>();
        foreach (var rDto in dto.Regions)
        {
            var region = new RegionNode(rDto.Name)
            {
                StableId      = rDto.StableId,
                RegionIndex   = rDto.RegionIndex,
                Priority      = rDto.Priority,
                PreferredSize = rDto.PreferredSize,
                Comment       = rDto.Comment,
                ColorOverride = rDto.ColorOverride,
            };
            if (rDto.InitialChildStableId.HasValue &&
                stableIdToState.TryGetValue(rDto.InitialChildStableId.Value, out var initChild))
                region.InitialChild = initChild;

            regionNodes.Add(region);
            stableIdToRegion[rDto.StableId] = region;
        }

        // Attach each region to its owning parallel state so those states expose
        // IContainerNodeModel.Regions (→ NodeEditor draws region dividers).
        //
        // ⭐⭐ BP-299: the OwnerStableId written by ToDto is authoritative; InitialChild.Parent is the
        //    FALLBACK for assets saved before that field existed (RHS-05's original derivation).
        // ⛔ The fallback is not merely legacy support: it is why a region with no initial child used
        //    to be orphaned, taking rules 8/8b down with it silently.
        foreach (var region in regionNodes)
        {
            StateNode? owner = null;
            var rDto = dto.Regions.FirstOrDefault(x => x.StableId == region.StableId);
            if (rDto?.OwnerStableId is Guid ownerId)
                stableIdToState.TryGetValue(ownerId, out owner);
            owner ??= region.InitialChild?.Parent;

            if (owner != null && !owner.RegionNodes.Contains(region))
                owner.RegionNodes.Add(region);
        }
        // Keep each owner's regions ordered by RegionIndex (divider layout depends on order).
        foreach (var s in stateNodes)
            if (s.RegionNodes.Count > 1)
                s.RegionNodes.Sort((a, b) => a.RegionIndex.CompareTo(b.RegionIndex));

        // Build transitions
        var transitions = new List<TransitionNode>();
        foreach (var tDto in dto.Transitions)
        {
            if (!stableIdToState.TryGetValue(tDto.SourceStableId, out var src)) continue;
            if (!stableIdToState.TryGetValue(tDto.TargetStableId, out var tgt)) continue;

            var t = new TransitionNode
            {
                VisualId              = tDto.VisualId,
                Source                = src,
                Target                = tgt,
                EventName             = tDto.EventName,
                Guard                 = BehaviorActionBindingMapping.FromDto(tDto.Guard),    // CE-417
                Action                = BehaviorActionBindingMapping.FromDto(tDto.Action),
                Priority              = tDto.Priority,
                Kind                  = (TransitionKind)tDto.Kind,
                SyncGroupId           = tDto.SyncGroupId,
                Comment               = tDto.Comment,
                IsPolled              = tDto.IsPolled,                // CE-381/CE-385
                FlatIndex             = 0,   // runtime-only
                EventId               = 0,   // runtime-only
            };
            foreach (var wp in tDto.Waypoints)
                t.Waypoints.Add(new Vector2(wp.X, wp.Y));
            transitions.Add(t);
            src.OutgoingTransitions.Add(t);
        }

        // Build global transitions
        var globalTransitions = new List<GlobalTransitionNode>();
        foreach (var gDto in dto.GlobalTransitions)
        {
            if (!stableIdToState.TryGetValue(gDto.TargetStableId, out var tgt)) continue;
            globalTransitions.Add(new GlobalTransitionNode
            {
                VisualId              = gDto.VisualId,
                Target                = tgt,
                EventName             = gDto.EventName,
                Guard                 = BehaviorActionBindingMapping.FromDto(gDto.Guard),    // CE-417
                Action                = BehaviorActionBindingMapping.FromDto(gDto.Action),
                Priority              = gDto.Priority,
                Comment               = gDto.Comment,
                FlatIndex             = 0,   // runtime-only
                EventId               = 0,   // runtime-only
            });
        }

        // Build events; EventId is stored in DTO for emit-core byte-identity.
        // For new assets created from JSON (PU-03+), IDs will be reassigned sequentially.
        var events = new List<EventDefinition>();
        // ⭐ CE-3040: the emitter's own assignment (HsmEventIds) — an engine-raised event's name wins its reserved id.
        var eventNameToId = new Dictionary<string, ushort>(StringComparer.Ordinal);
        var assigned = Hrot.AiEditor.Persistence.Emit.HsmEventIds.Assign(dto.Events.Select(e => (e.Name, e.EventId)));
        foreach (var eDto in dto.Events)
        {
            ushort id = assigned[eDto.Name];
            var ev = new EventDefinition(eDto.Name, id)
            {
                PayloadSize  = eDto.PayloadSize,
                IsIndirect   = eDto.IsIndirect,
                IsDeferrable = eDto.IsDeferrable,
            };
            events.Add(ev);
            eventNameToId[eDto.Name] = id;
        }

        // Restore DeferredEventIds from DeferredEventNames
        foreach (var sDto in dto.States)
        {
            if (sDto.DeferredEventNames.Count > 0 &&
                stableIdToState.TryGetValue(sDto.StableId, out var state))
            {
                foreach (var evName in sDto.DeferredEventNames)
                {
                    if (eventNameToId.TryGetValue(evName, out var id))
                        state.DeferredEventIds.Add(id);
                }
            }
        }

        var asset = new HsmAsset(
            dto.AssetId,
            dto.Name,
            sourceFilePath:    sourceFilePath,
            isEditorOwned:     isEditorOwned,
            dto.TargetNamespace,
            emptyBlob,
            emptyMetadata,
            rootState,
            stateNodes,
            transitions,
            globalTransitions,
            regionNodes,
            events);

        // Blackboard type name is set in constructor via SanitizeIdentifier(name);
        // override with persisted value if it differs.
        // (BlackboardTypeName has a setter)
        asset.BlackboardTypeName = dto.BlackboardTypeName;
        if (dto.Resolver is { } rr) asset.Resolver = new BehaviorResolverRef(rr.AssetId, rr.Name, rr.ShapeHash);   // ⭐ CE-503
        asset.ParamsDtoTypeId = dto.ParamsDtoTypeId;   // ⭐ CE-2133
        asset.Classes = dto.Classes is { Count: > 0 } cls ? new System.Collections.Generic.List<string>(cls) : null;   // ⭐ CE-6558
        asset.ParamsDefaultJson = dto.ParamsDefaultJson;   // ⭐ CE-2135

        asset.CanvasPanOffset = new Vector2(dto.Canvas.PanX, dto.Canvas.PanY);
        asset.CanvasZoomLevel = dto.Canvas.Zoom;

        // Suppressions
        foreach (var s in dto.Suppressions.Conflict)
            asset.SetConflictSuppressed(s.VariableName, s.WriterPairKey, true);

        // ⭐⭐⭐ Batch 91 (91b) — rehydrate the aliases. ⭐ ResolveClrType is the EXISTING resolver that
        //    already probes loaded assemblies for DTO structs living in behavior assemblies — ⛔ not a
        //    second one. ⚠ An unresolvable type yields typeof(object) rather than throwing: a behavior
        //    assembly can legitimately be absent, and the alias is still a real authored relationship.
        if (dto.Aliases is { Count: > 0 })
        {
            var aliases = new Dictionary<string, IReadOnlyList<Hrot.Editor.AiShared.Blackboard.BlackboardAliasBinding>>();
            foreach (var kv in dto.Aliases)
            {
                var list = new List<Hrot.Editor.AiShared.Blackboard.BlackboardAliasBinding>();
                foreach (var a in kv.Value)
                {
                    list.Add(new Hrot.Editor.AiShared.Blackboard.BlackboardAliasBinding(
                        a.RequiringAssetId,
                        a.RequiringElementId,
                        a.RequiringAssetName,
                        a.RequiredByPath,
                        ResolveClrType(a.DtoTypeId)));
                }
                aliases[kv.Key] = list.AsReadOnly();
            }
            asset.LoadAliases(aliases);
        }
        foreach (var varName in dto.Suppressions.Unused)
            asset.SetUnusedWarningSuppressed(varName, true);
        foreach (var varName in dto.Suppressions.ConcurrentWritesAllowed ?? new())
            asset.SetConcurrentWritesAllowed(varName, true);

        // Blackboard variables
        // Restore the editor-managed flag from the persisted block (mirrors the BTree
        // mapper). Without this the round-trip is lossy: the flag is written on save but
        // never read back, so a Managed asset always opened as "not managed".
        asset.IsBlackboardEditorManaged = dto.Blackboard.Managed;
        var vars = BlackboardFromDto(dto.Blackboard);
        // ⭐ CE-2135 (B3a) — a named params DTO with no Input variable appears as the reserved Params entry.
        Hrot.Editor.AiShared.Blackboard.ReservedParamsVariable.AddTo(vars, dto.ParamsDtoTypeId, dto.ParamsDefaultJson,
            dto.Blackboard.Managed, dto.Resolver != null);
        if (vars.Count > 0)
            asset.SetBlackboardVariables(vars);

        asset.ClearDirty();
        return asset;
    }

    // ── Blackboard mapping (§5.4) ─────────────────────────────────────────────

    /// <summary>
    /// ⭐ <c>BP-299</c>: the state that owns <paramref name="region"/> — the one whose
    /// <c>RegionNodes</c> contains it. ⚠ Asked of the MODEL rather than derived from the region's
    /// initial child, because the initial child is exactly what may be missing.
    /// </summary>
    private static StateNode? OwnerOf(HsmAsset asset, RegionNode region)
    {
        foreach (var s in asset.AllStates)
            if (s.RegionNodes.Contains(region)) return s;
        return null;
    }

    private static HsmBlackboardBlockDto BlackboardToDto(HsmAsset asset)
    {
        var block = new HsmBlackboardBlockDto
        {
            Managed      = asset.IsBlackboardEditorManaged,
            TypeName     = asset.BlackboardTypeName,
            HeavyDtoType = null,
        };

        foreach (var v in asset.BlackboardVariables)
        {
            if (v.IsReservedParams) continue;   // ⭐ CE-2135 — saved as ParamsDtoTypeId / ParamsDefaultJson, never as a variable
            var typeId = v.FieldType.FullName ?? v.FieldType.Name;
            block.Variables.Add(new HsmBlackboardVariableDto
            {
                Name = v.Name,
                Type = new HsmBlackboardTypeRefDto
                {
                    TypeId      = typeId,
                    IsArray     = false,
                    FixedLength = null,
                },
                DefaultValueJson = v.DefaultValueJson,
                Comment          = v.Comment,
                IsAutoManaged    = v.IsAutoManaged,
            });
        }

        return block;
    }

    private static List<BlackboardVariableEntry> BlackboardFromDto(HsmBlackboardBlockDto block)
    {
        var result = new List<BlackboardVariableEntry>();
        foreach (var v in block.Variables)
        {
            var clrType = ResolveClrType(v.Type.TypeId);
            result.Add(new BlackboardVariableEntry(
                v.Name, clrType, v.Comment,
                IsAutoManaged:    v.IsAutoManaged,
                DefaultValueJson: v.DefaultValueJson));
        }
        return result;
    }

    // ⭐ CE-439 — the shared rule (BlackboardTypeHelper.ResolveClrType); this mapper used to own a private copy.
    private static Type ResolveClrType(string typeId)
        => Hrot.Editor.AiShared.Blackboard.BlackboardTypeHelper.ResolveClrType(typeId);

    /// <summary>⭐ <c>CE-2083</c> — a state's SOP order, copied so the model and the DTO never share one instance.</summary>
    private static Hrot.AiEditor.Persistence.BTree.SopOrderPayloadDto? CopySopOrder(Hrot.AiEditor.Persistence.BTree.SopOrderPayloadDto? o)
        => o is null ? null : new Hrot.AiEditor.Persistence.BTree.SopOrderPayloadDto
        {
            Kind = o.Kind, BehaviorAssetId = o.BehaviorAssetId, BehaviorName = o.BehaviorName,
            ParamsVariable = o.ParamsVariable, Urgency = o.Urgency,
        };
}
