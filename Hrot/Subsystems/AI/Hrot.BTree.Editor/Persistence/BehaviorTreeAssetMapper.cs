using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fbt;
using Hrot.AiEditor.Persistence;
using Hrot.AiEditor.Persistence.BTree;
using Hrot.BTree.Editor.Model;
using Hrot.Editor.AiShared;
using Hrot.Editor.AiShared.Blackboard;

namespace Hrot.BTree.Editor.Persistence;

/// <summary>
/// Maps between the editor model (BehaviorTreeAsset) and the persisted DTO (BehaviorTreeAssetDto).
/// Design §3 D3: editor⇄DTO mapping both ways.
/// Design §5.2: persist topology+layout+sync+suppressions+blackboard; exclude runtime-only fields.
/// </summary>
public static class BehaviorTreeAssetMapper
{
    // ── Model → DTO ───────────────────────────────────────────────────────────

    /// <summary>Maps a BehaviorTreeAsset (editor model) to a BehaviorTreeAssetDto (persisted form).</summary>
    public static BehaviorTreeAssetDto ToDto(BehaviorTreeAsset asset)
    {
        var dto = new BehaviorTreeAssetDto
        {
            AssetId            = asset.AssetId,
            Name               = asset.Name,
            TargetNamespace    = asset.TargetNamespace,
            BlackboardTypeName = asset.BlackboardTypeName,
            ContextTypeName    = asset.ContextTypeName,
            Canvas = new CanvasDto
            {
                PanX = asset.CanvasPanOffset.X,
                PanY = asset.CanvasPanOffset.Y,
                Zoom = asset.CanvasZoomLevel,
            },
            // ⭐ CE-428 — the bound resolver asset.
            Resolver = asset.Resolver is { } r ? new BehaviorResolverRefDto { AssetId = r.AssetId, Name = r.Name, ShapeHash = r.ShapeHash } : null,
            ParamsDtoTypeId = asset.ParamsDtoTypeId,   // ⭐ CE-2133
            Classes = asset.Classes is { Count: > 0 } c ? new System.Collections.Generic.List<string>(c) : null,   // ⭐ CE-6558 — round-trips
            // ⭐ CE-2135 — the reserved Params' default lives on its editor entry while open; on disk it is this asset field.
            ParamsDefaultJson = Hrot.Editor.AiShared.Blackboard.ReservedParamsVariable.Find(asset.BlackboardVariables)?.DefaultValueJson
                                ?? asset.ParamsDefaultJson,
        };

        // Topology — nodes
        foreach (var node in asset.Nodes)
            dto.Nodes.Add(NodeToDto(node));

        // Topology — pills
        foreach (var pill in asset.Pills)
            dto.Pills.Add(PillToDto(pill));

        // Subtree sync bindings (§5.2)
        foreach (var kv in asset.GetAllSyncBindings())
        {
            var key = kv.Key.ToString();
            var bindings = new List<SubtreeSyncBindingDto>();
            foreach (var b in kv.Value)
            {
                bindings.Add(new SubtreeSyncBindingDto
                {
                    FieldName          = b.FieldName,
                    MasterVariableName = b.MasterVariableName,
                    SyncIn             = b.SyncIn,
                    SyncOut            = b.SyncOut,
                });
            }
            dto.SubtreeSyncBindings[key] = bindings;
        }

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

        // Suppressions (§5.2)
        foreach (var (varName, writerKey) in asset.GetConflictSuppressions())
        {
            dto.Suppressions.Conflict.Add(new ConflictSuppressionDto
            {
                VariableName = varName,
                WriterPairKey = writerKey,
            });
        }
        foreach (var varName in asset.GetUnusedSuppressions())
            dto.Suppressions.Unused.Add(varName);
        foreach (var varName in asset.GetConcurrentWritesAllowed())
            (dto.Suppressions.ConcurrentWritesAllowed ??= new()).Add(varName);

        // Blackboard block (§5.4)
        dto.Blackboard = BlackboardToDto(asset);

        return Hrot.AiEditor.Persistence.WorkingStateVariables.Mark(dto);   // ⭐ CE-3193 — working state, from the bindings
    }

    // ── DTO → Model ───────────────────────────────────────────────────────────

    /// <summary>
    /// Maps a BehaviorTreeAssetDto (persisted form) to a BehaviorTreeAsset (editor model).
    /// The returned asset has IsDirty=false, IsEditorOwned=true, and an empty Blob
    /// (blob is filled in when the assembly is reflected or a generator runs).
    /// </summary>
    public static BehaviorTreeAsset FromDto(BehaviorTreeAssetDto dto)
        => ToModel(dto, string.Empty, true);

    /// <summary>
    /// Maps a BehaviorTreeAssetDto to a BehaviorTreeAsset, setting SourceFilePath and
    /// IsEditorOwned explicitly.
    /// Design §3 D4 / PU-301: used by the JSON file-based contributor so the loaded
    /// model carries the correct SourceFilePath and ownership flag.
    /// </summary>
    public static BehaviorTreeAsset ToModel(
        BehaviorTreeAssetDto dto,
        string sourceFilePath,
        bool isEditorOwned)
    {
        // Blob is not persisted (runtime-only). Provide an empty placeholder.
        var emptyBlob = new BehaviorTreeBlob
        {
            TreeName        = dto.Name,
            Nodes           = Array.Empty<NodeDefinition>(),
            MethodNames     = Array.Empty<string>(),
            FloatParams     = Array.Empty<float>(),
            IntParams       = Array.Empty<int>(),
            SubtreeAssetIds = Array.Empty<string>(),
        };

        var asset = new BehaviorTreeAsset(
            dto.AssetId,
            dto.Name,
            sourceFilePath:       sourceFilePath,
            isEditorOwned:        isEditorOwned,
            dto.BlackboardTypeName,
            dto.ContextTypeName,
            emptyBlob,
            dto.TargetNamespace);

        if (dto.Resolver is { } rr) asset.Resolver = new BehaviorResolverRef(rr.AssetId, rr.Name, rr.ShapeHash);   // ⭐ CE-428/434
        asset.ParamsDtoTypeId = dto.ParamsDtoTypeId;   // ⭐ CE-2133
        asset.Classes = dto.Classes is { Count: > 0 } cls ? new System.Collections.Generic.List<string>(cls) : null;   // ⭐ CE-6558
        asset.ParamsDefaultJson = dto.ParamsDefaultJson;   // ⭐ CE-2135
        asset.CanvasPanOffset = new Vector2(dto.Canvas.PanX, dto.Canvas.PanY);
        asset.CanvasZoomLevel = dto.Canvas.Zoom;

        // Build nodes and pills
        var nodes = new List<BTreeEditorNode>();
        var pills = new List<BTreeEditorPill>();

        foreach (var nodeDto in dto.Nodes)
            nodes.Add(NodeFromDto(nodeDto));

        foreach (var pillDto in dto.Pills)
            pills.Add(PillFromDto(pillDto));

        // ReplaceAll wires up the lookup tables; use empty blob (no KernelBlobIndex valid)
        asset.ReplaceAll(nodes, pills, emptyBlob);

        // Subtree sync bindings
        var syncBindings = new Dictionary<Guid, IReadOnlyList<SubtreeSyncBinding>>();
        foreach (var kv in dto.SubtreeSyncBindings)
        {
            if (!Guid.TryParse(kv.Key, out var nodeId)) continue;
            var list = new List<SubtreeSyncBinding>();
            foreach (var b in kv.Value)
            {
                list.Add(new SubtreeSyncBinding(
                    b.FieldName,
                    b.MasterVariableName,
                    b.SyncIn,
                    b.SyncOut));
            }
            syncBindings[nodeId] = list.AsReadOnly();
        }
        asset.LoadSyncBindings(syncBindings);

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

        // Suppressions
        foreach (var s in dto.Suppressions.Conflict)
            asset.SetConflictSuppressed(s.VariableName, s.WriterPairKey, true);
        foreach (var varName in dto.Suppressions.Unused)
            asset.SetUnusedWarningSuppressed(varName, true);
        foreach (var varName in dto.Suppressions.ConcurrentWritesAllowed ?? new())
            asset.SetConcurrentWritesAllowed(varName, true);

        // Blackboard variables
        // Restore the editor-managed flag from the persisted block. Without this the
        // round-trip is lossy: BlackboardToDto writes Managed out, but loading never
        // set it back, so a Managed asset always opened as "not managed".
        asset.IsBlackboardEditorManaged = dto.Blackboard.Managed;
        var vars = BlackboardFromDto(dto.Blackboard);
        // ⭐ CE-2135 (B3a) — a named params DTO with no Input variable appears as the reserved Params entry.
        Hrot.Editor.AiShared.Blackboard.ReservedParamsVariable.AddTo(vars, dto.ParamsDtoTypeId, dto.ParamsDefaultJson,
            dto.Blackboard.Managed, dto.Resolver != null);
        if (vars.Count > 0)
            asset.SetBlackboardVariables(vars);

        // Clear dirty flag set by the mutations above
        asset.ClearDirty();

        return asset;
    }

    // ── Node mapping ──────────────────────────────────────────────────────────

    private static BTreeNodeDto NodeToDto(BTreeEditorNode node)
    {
        BTreeNodeDto dto = node.KernelType switch
        {
            NodeType.Root             => new BTreeRootNodeDto(),
            NodeType.Sequence         => new BTreeSequenceNodeDto(),
            NodeType.Selector         => new BTreeSelectorNodeDto(),
            NodeType.Parallel         => new BTreeParallelNodeDto(),
            NodeType.Inverter         => new BTreeInverterNodeDto(),
            NodeType.ForceSuccess     => new BTreeForceSuccessNodeDto(),
            NodeType.ForceFailure     => new BTreeForceFailureNodeDto(),
            NodeType.UntilSuccess     => new BTreeUntilSuccessNodeDto(),
            NodeType.UntilFailure     => new BTreeUntilFailureNodeDto(),
            NodeType.ObserverSelector => new BTreeObserverSelectorNodeDto(),
            NodeType.Service          => new BTreeServiceNodeDto(),
            NodeType.Observer         => new BTreeObserverNodeDto(),
            NodeType.Repeater         => new BTreeRepeaterNodeDto(),
            NodeType.Cooldown         => new BTreeCooldownNodeDto(),
            NodeType.Action           => new BTreeActionNodeDto(),
            NodeType.Condition        => new BTreeConditionNodeDto(),
            NodeType.Wait             => new BTreeWaitNodeDto(),
            NodeType.Subtree          => new BTreeSubtreeNodeDto(),
            _                         => new BTreeSequenceNodeDto(), // safe fallback
        };

        dto.VisualId      = node.VisualId;
        dto.DisplayLabel  = node.DisplayLabel;
        dto.ChildVisualIds.AddRange(node.ChildVisualIds);
        dto.EditorMetadata = new NodeEditorMetadataDto
        {
            X         = node.Position.X,
            Y         = node.Position.Y,
            Comment   = node.Comment,
            Collapsed = false,   // BTreeEditorNode has no Collapsed field — always false
            Color     = null,    // BTreeEditorNode has no Color field
            Waypoints = node.Waypoints.Count > 0
                ? node.Waypoints.Select(wp => new BTreeWaypointDto { X = wp.X, Y = wp.Y }).ToList()
                : null,
        };

        // Payloads
        if (dto is BTreeRepeaterNodeDto rep && node.KernelType == NodeType.Repeater)
        {
            // IntParam on pills is used for Repeater count in pill model;
            // for a standalone Repeater node there's no IntParam in BTreeEditorNode itself.
            // Leave null (no pill param on the node level).
        }
        if (dto is BTreeCooldownNodeDto cool && node.KernelType == NodeType.Cooldown)
        {
            // Similarly no FloatParam at node level (pill carries it).
        }
        // ⭐ CE-417 (slice 4a): one binding in the model too — a straight copy; DelegateShape sits on the node.
        if (dto is BTreeActionNodeDto actDto && node.Action != null)
        {
            actDto.Action        = BehaviorActionBindingMapping.ToDto(node.Action, keepWhenEmpty: true);
            actDto.DelegateShape = (BTreeDelegateShapeDto)node.DelegateShape;
        }
        if (dto is BTreeConditionNodeDto condDto && node.Condition != null)
        {
            condDto.Condition     = BehaviorActionBindingMapping.ToDto(node.Condition, keepWhenEmpty: true);
            condDto.DelegateShape = (BTreeDelegateShapeDto)node.DelegateShape;
        }
        if (dto is BTreeActionNodeDto sopDto && node.SopOrder is { } order)   // ⭐ CE-2079
        {
            sopDto.SopOrder = new SopOrderPayloadDto
            {
                Kind = order.Kind, BehaviorAssetId = order.BehaviorAssetId, BehaviorName = order.BehaviorName,
                ParamsVariable = order.ParamsVariable, Urgency = order.Urgency,
            };
        }
        if (dto is BTreeWaitNodeDto waitDto && node.Wait != null)
        {
            waitDto.Wait = new BTreeWaitPayloadDto { Duration = node.Wait.Duration };
        }
        if (dto is BTreeParallelNodeDto parDto) parDto.Policy = node.ParallelPolicy;   // ⭐ CE-2073
        if (dto is BTreeSubtreeNodeDto subtreeDto && node.Subtree != null)
        {
            subtreeDto.Subtree = new BTreeSubtreePayloadDto
            {
                SubtreeAssetId = node.Subtree.SubtreeAssetId,
                SubtreeName    = node.Subtree.SubtreeName,
                IsResolved     = node.Subtree.IsResolved,
                ParamsVariable = node.Subtree.ParamsVariable,   // ⭐ CE-431
            };
        }

        return dto;
    }

    private static BTreeEditorNode NodeFromDto(BTreeNodeDto dto)
    {
        var node = new BTreeEditorNode
        {
            VisualId     = dto.VisualId,
            KernelType   = DtoKindToNodeType(dto),
            DisplayLabel = dto.DisplayLabel,
            Position     = new Vector2(dto.EditorMetadata.X, dto.EditorMetadata.Y),
            Comment      = dto.EditorMetadata.Comment,
            // IsBreakpoint excluded (runtime/session-only)
            // KernelBlobIndex excluded (runtime-only, rehydrated after reload)
            KernelBlobIndex = -1,
        };
        node.ChildVisualIds.AddRange(dto.ChildVisualIds);
        if (dto.EditorMetadata.Waypoints != null)
        {
            foreach (var wp in dto.EditorMetadata.Waypoints)
                node.Waypoints.Add(new Vector2(wp.X, wp.Y));
        }

        if (dto is BTreeActionNodeDto actDto && actDto.Action != null)
        {
            node.Action        = BehaviorActionBindingMapping.FromDto(actDto.Action, keepWhenEmpty: true);
            node.DelegateShape = (BTreeActionDelegateShape)actDto.DelegateShape;
        }
        if (dto is BTreeConditionNodeDto condDto && condDto.Condition != null)
        {
            node.Condition     = BehaviorActionBindingMapping.FromDto(condDto.Condition, keepWhenEmpty: true);
            node.DelegateShape = (BTreeActionDelegateShape)condDto.DelegateShape;
        }
        if (dto is BTreeActionNodeDto { SopOrder: { } order })   // ⭐ CE-2079
        {
            node.SopOrder = new BTreeSopOrderPayload
            {
                Kind = order.Kind, BehaviorAssetId = order.BehaviorAssetId, BehaviorName = order.BehaviorName,
                ParamsVariable = order.ParamsVariable, Urgency = order.Urgency,
            };
        }
        if (dto is BTreeWaitNodeDto waitDto && waitDto.Wait != null)
        {
            node.Wait = new BTreeWaitPayload { Duration = waitDto.Wait.Duration };
        }
        if (dto is BTreeParallelNodeDto parDto) node.ParallelPolicy = parDto.Policy;   // ⭐ CE-2073
        if (dto is BTreeSubtreeNodeDto subtreeDto && subtreeDto.Subtree != null)
        {
            node.Subtree = new BTreeSubtreePayload
            {
                SubtreeAssetId = subtreeDto.Subtree.SubtreeAssetId,
                SubtreeName    = subtreeDto.Subtree.SubtreeName,
                IsResolved     = subtreeDto.Subtree.IsResolved,
                ParamsVariable = subtreeDto.Subtree.ParamsVariable,   // ⭐ CE-431
            };
        }

        return node;
    }

    private static NodeType DtoKindToNodeType(BTreeNodeDto dto) => dto switch
    {
        BTreeRootNodeDto             => NodeType.Root,
        BTreeSequenceNodeDto         => NodeType.Sequence,
        BTreeSelectorNodeDto         => NodeType.Selector,
        BTreeParallelNodeDto         => NodeType.Parallel,
        BTreeInverterNodeDto         => NodeType.Inverter,
        BTreeForceSuccessNodeDto     => NodeType.ForceSuccess,
        BTreeForceFailureNodeDto     => NodeType.ForceFailure,
        BTreeUntilSuccessNodeDto     => NodeType.UntilSuccess,
        BTreeUntilFailureNodeDto     => NodeType.UntilFailure,
        BTreeObserverSelectorNodeDto => NodeType.ObserverSelector,
        BTreeServiceNodeDto          => NodeType.Service,
        BTreeObserverNodeDto         => NodeType.Observer,
        BTreeRepeaterNodeDto         => NodeType.Repeater,
        BTreeCooldownNodeDto         => NodeType.Cooldown,
        BTreeActionNodeDto           => NodeType.Action,
        BTreeConditionNodeDto        => NodeType.Condition,
        BTreeWaitNodeDto             => NodeType.Wait,
        BTreeSubtreeNodeDto          => NodeType.Subtree,
        _                            => NodeType.Sequence,
    };

    // ── Pill mapping ──────────────────────────────────────────────────────────

    private static BTreePillDto PillToDto(BTreeEditorPill pill) => new()
    {
        VisualId         = pill.VisualId,
        HostNodeVisualId = pill.HostNodeVisualId,
        DecoratorType    = pill.DecoratorType.ToString(),
        IntParam         = pill.IntParam,
        FloatParam       = pill.FloatParam,
        Comment          = pill.Comment,
        StackIndex       = pill.StackIndex,
    };

    private static BTreeEditorPill PillFromDto(BTreePillDto dto)
    {
        Enum.TryParse<NodeType>(dto.DecoratorType, out var decoratorType);
        return new BTreeEditorPill
        {
            VisualId         = dto.VisualId,
            HostNodeVisualId = dto.HostNodeVisualId,
            DecoratorType    = decoratorType,
            IntParam         = dto.IntParam,
            FloatParam       = dto.FloatParam,
            Comment          = dto.Comment,
            StackIndex       = dto.StackIndex,
        };
    }

    // ── Blackboard mapping (§5.4) ─────────────────────────────────────────────

    private static BlackboardBlockDto BlackboardToDto(BehaviorTreeAsset asset)
    {
        var block = new BlackboardBlockDto
        {
            Managed     = asset.IsBlackboardEditorManaged,
            TypeName    = asset.BlackboardTypeName,
            HeavyDtoType = null,
        };

        foreach (var v in asset.BlackboardVariables)
        {
            if (v.IsReservedParams) continue;   // ⭐ CE-2135 — saved as ParamsDtoTypeId / ParamsDefaultJson, never as a variable
            var typeId = v.FieldType.FullName ?? v.FieldType.Name;
            block.Variables.Add(new BlackboardVariableDto
            {
                Name = v.Name,
                Type = new BlackboardTypeRefDto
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

    private static List<BlackboardVariableEntry> BlackboardFromDto(BlackboardBlockDto block)
    {
        var result = new List<BlackboardVariableEntry>();
        foreach (var v in block.Variables)
        {
            // Resolve CLR type from TypeId string. Fall back to object if unknown.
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
}
