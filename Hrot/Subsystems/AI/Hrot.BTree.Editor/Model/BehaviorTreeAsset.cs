using System;
using System.Collections.Generic;
using System.Numerics;
using Fbt;
using Hrot.BTree.Editor.Debug;
using Hrot.Editor.AiShared;
using Hrot.Editor.AiShared.Blackboard;

namespace Hrot.BTree.Editor.Model;

// ── Payload types ─────────────────────────────────────────────────────────────

/// <summary>Describes which delegate overload an Action or Condition node uses.</summary>
public enum BTreeActionDelegateShape
{
    /// <summary>The plain shared C# node <c>(ref P, Entity, EntityRepository)</c>, bound to one variable (the name predates
    /// <c>CE-504</c>, which made the signature the shared one).</summary>
    Plain,

    // ⛔ CE-504 slice 4 — value 1 was FourParamFull (the whole-block kernel method). Retired as an asset-binding shape (C-3);
    //   the value is left unused rather than renumbering the others.

    /// <summary>
    /// Stateful three-parameter shape: the bound variable plus the node's own working memory.
    /// Explicit value 2 to match <c>BTreeDelegateShapeDto.Stateful</c>.
    /// ⭐ <c>CE-417</c> (Q75 §5.1b) named it — it used to exist only as a numeric cast.
    /// </summary>
    Stateful = 2,

    /// <summary>
    /// I2/I3/E2: a blueprint-authored AiPrimitive action composed as a host-BTree node. The host
    /// owns the Params layout (bin-packed into the blackboard at a baked offset, like
    /// Plain) plus a partition slot for the blueprint's WorkingState; the node
    /// dispatches to the blueprint's generated
    /// <c>TickCore(ref Params, ref WorkingState, Entity self, EntityRepository world, float time)</c>.
    /// Explicit value 3 to match BTreeDelegateShapeDto.AiPrimitiveTickCore (the persisted DTO enum).
    /// </summary>
    AiPrimitiveTickCore = 3,

    /// <summary>⭐ <c>CE-504</c> — the shared param-less C# node <c>(Entity, EntityRepository)</c>; binds no variable. Value 4 to
    /// match <c>BTreeDelegateShapeDto.NoParams</c>.</summary>
    NoParams = 4,
}

// ⭐⭐⭐ CE-417 (slice 4a) — BTreeActionPayload / BTreeConditionPayload are RETIRED: an Action or Condition node carries
//   ONE Hrot.Editor.AiShared.BehaviorActionBinding (the same record the HSM's eight sites use) and its DelegateShape
//   sits on the NODE (B-5). 📄 docs/blueprints/DESIGN_Behavior_Action_Binding.md §3, §5.4.

/// <summary>Payload for Wait leaf nodes.</summary>
public sealed class BTreeWaitPayload
{
    /// <summary>Duration in seconds; sourced from BehaviorTreeBlob.FloatParams.</summary>
    public float Duration;
}

/// <summary>Payload for Subtree leaf nodes.</summary>
public sealed class BTreeSubtreePayload
{
    /// <summary>Resolved asset GUID; may be Guid.Empty if unresolved.</summary>
    public Guid SubtreeAssetId;
    public string SubtreeName = string.Empty;
    /// <summary>False if the referenced asset is absent from the catalog.</summary>
    public bool IsResolved;
    /// <summary>⭐ <c>CE-431</c> — the host variable that seeds this site's child; <c>null</c> = unbound. Round-trips.</summary>
    public string? ParamsVariable;
}

/// <summary>
/// ⭐ <c>CE-2079</c> — an action node that is an SOP ORDER ("Do when idle" / "React"), not a method binding. Mirrors
/// <c>SopOrderPayloadDto</c>; 📄 <c>docs/DESIGN_Decision_Layer.md</c> §4.6.
/// </summary>
public sealed class BTreeSopOrderPayload
{
    public Hrot.AiEditor.Persistence.BTree.SopOrderKindDto Kind;
    public Guid BehaviorAssetId;
    public string BehaviorName = string.Empty;
    /// <summary>The host variable holding the behaviour's authored params; <c>null</c> = its defaults.</summary>
    public string? ParamsVariable;
    public Hrot.AiEditor.Persistence.BTree.SopUrgencyDto Urgency = Hrot.AiEditor.Persistence.BTree.SopUrgencyDto.Alert;
}

// ── BTreeEditorPill ───────────────────────────────────────────────────────────

/// <summary>
/// Represents a decorator wrapper collapsed into an attachment pill in the editor.
/// Corresponds to one decorator-type kernel node whose child is the decorated host node.
/// </summary>
public sealed class BTreeEditorPill
{
    /// <summary>Stable visual identity of this pill (minted or sourced from NodeDebugMetadata.VisualId).</summary>
    public Guid VisualId;
    /// <summary>Visual ID of the host node that this pill decorates.</summary>
    public Guid HostNodeVisualId;
    /// <summary>Decorator kind (Inverter, Repeater, Cooldown, …).</summary>
    public NodeType DecoratorType;
    /// <summary>Integer parameter (e.g. Repeater's count). Null when not applicable.</summary>
    public int? IntParam;
    /// <summary>Float parameter (e.g. Cooldown's duration). Null when not applicable.</summary>
    public float? FloatParam;
    public string? Comment;
    /// <summary>Zero-based ordering within the host node's pill stack (top = 0).</summary>
    public int StackIndex;
}

// ── BTreeEditorNode ───────────────────────────────────────────────────────────

/// <summary>
/// Editor-side representation of one node in a behavior tree.
/// Mutable; position / layout data are updated by the canvas.
/// </summary>
public sealed class BTreeEditorNode
{
    /// <summary>Primary editor identity; stable across reloads when sourced from NodeDebugMetadata.VisualId.</summary>
    public Guid VisualId;
    /// <summary>Runtime node type (Root, Sequence, Action, etc.).</summary>
    public NodeType KernelType;
    /// <summary>Index into BehaviorTreeBlob.Nodes[]; re-derived on every projection.</summary>
    public int KernelBlobIndex;
    /// <summary>Canvas position in graph-space units.</summary>
    public Vector2 Position;
    /// <summary>Human-readable label sourced from NodeDebugMetadata.Label.</summary>
    public string DisplayLabel = string.Empty;
    /// <summary>Editor-only comment sourced from NodeDebugMetadata.CustomComment.</summary>
    public string? Comment;
    /// <summary>Ordered child visual IDs (BTree composites are order-sensitive).</summary>
    public List<Guid> ChildVisualIds = new();

    // Per-node-type payloads (mutually exclusive; at most one is non-null).
    /// <summary>⭐ CE-417 — an Action node's binding (the method, its target field, its working state).</summary>
    public BehaviorActionBinding? Action;
    /// <summary>⭐ CE-417 — a Condition node's binding; the same record as <see cref="Action"/>.</summary>
    public BehaviorActionBinding? Condition;
    /// <summary>
    /// ⭐ CE-417 (B-5) — which delegate overload an Action or Condition node's method uses. A BTree interpreter arity, so it
    /// lives on the node, not in the host-neutral binding (Q75 §5.1b). Meaningless for other node types.
    /// </summary>
    public BTreeActionDelegateShape DelegateShape;
    public BTreeWaitPayload?      Wait;
    /// <summary>⭐ <c>CE-2073</c> — a Parallel node's completion policy (0 RequireAll, 1 RequireOne).</summary>
    public int ParallelPolicy;
    public BTreeSubtreePayload?   Subtree;
    /// <summary>⭐ <c>CE-2079</c> — set on an ACTION node that is an SOP order, instead of <see cref="Action"/>.</summary>
    public BTreeSopOrderPayload?  SopOrder;

    /// <summary>Session-local breakpoint flag; not persisted in the layout method.</summary>
    public bool IsBreakpoint;

    /// <summary>
    /// Waypoints for the edge from this node UP to its parent.
    /// Empty when no reroute points have been added. Persisted in the layout method.
    /// </summary>
    public List<Vector2> Waypoints { get; } = new();

    // ── Stable pin IDs derived from VisualId ─────────────────────────────────
    // Deterministically derived so they survive reload and are not persisted.
    // XOR with fixed constants avoids collisions when VisualId is the same Guid.
    //   OutputPinId: child's "up-link" (reversed-pin convention)
    //   InputPinId:  parent's "down-link" (receives children's output pins)

    private static Guid XorGuid(Guid g, ulong hi, ulong lo)
    {
        var bytes = g.ToByteArray();
        var hiBytes = BitConverter.GetBytes(hi);
        var loBytes = BitConverter.GetBytes(lo);
        for (int i = 0; i < 8; i++) bytes[i]     ^= hiBytes[i];
        for (int i = 0; i < 8; i++) bytes[i + 8] ^= loBytes[i];
        return new Guid(bytes);
    }

    // Session-local pin-id overrides. Set when a node is created via the canvas
    // drag-to-create flow, which pre-generates pin IDs (for stable Undo/Redo) and
    // forms the auto-wire link against them. Not persisted — on reload the derived
    // IDs are used and links are re-projected from ChildVisualIds, so this only
    // needs to be consistent within a session.
    private Guid? _outputPinIdOverride;
    private Guid? _inputPinIdOverride;

    /// <summary>
    /// Adopt externally-supplied pin IDs (from the canvas drag-create flow). A null
    /// argument leaves that pin on its derived ID. Lets <see cref="OutputPinId"/> /
    /// <see cref="InputPinId"/> match the IDs the canvas baked into the auto-wire link.
    /// </summary>
    public void SetExplicitPinIds(Guid? output, Guid? input)
    {
        if (output.HasValue) _outputPinIdOverride = output;
        if (input.HasValue)  _inputPinIdOverride  = input;
    }

    /// <summary>
    /// Stable output-pin ID for this node (child's upward exec link).
    /// Session override if one was supplied, else derived deterministically from
    /// <see cref="VisualId"/> — never null.
    /// </summary>
    public Guid OutputPinId => _outputPinIdOverride ?? XorGuid(VisualId, 0xBB_00_00_00_00_00_00_01UL, 0x00_00_00_00_00_00_00_02UL);

    /// <summary>
    /// Stable input-pin ID for this node (parent's downward exec link).
    /// Session override if one was supplied, else derived deterministically from
    /// <see cref="VisualId"/> — never null.
    /// </summary>
    public Guid InputPinId  => _inputPinIdOverride ?? XorGuid(VisualId, 0xBB_00_00_00_00_00_00_03UL, 0x00_00_00_00_00_00_00_04UL);

    /// <summary>Returns true when this node kind cannot have children in a BTree.</summary>
    public bool IsLeaf =>
        KernelType == NodeType.Action    ||
        KernelType == NodeType.Condition ||
        KernelType == NodeType.Wait      ||
        KernelType == NodeType.Subtree;

    /// <summary>Returns true when this node kind is a decorator wrapper.</summary>
    public bool IsDecorator =>
        KernelType == NodeType.Inverter     ||
        KernelType == NodeType.Repeater     ||
        KernelType == NodeType.Cooldown     ||
        KernelType == NodeType.ForceSuccess ||
        KernelType == NodeType.ForceFailure ||
        KernelType == NodeType.UntilSuccess ||
        KernelType == NodeType.UntilFailure;
}

// ── BehaviorTreeAsset ─────────────────────────────────────────────────────────

/// <summary>
/// Editor-side model of a BTree asset.
/// Implements <see cref="IEditableAsset"/> so it participates in the shared
/// AI editor selection store and asset browser.
/// </summary>
public sealed class BehaviorTreeAsset : IEditableAsset, IBlackboardManagedAsset, Hrot.Editor.AiShared.Blackboard.IParamsDtoAsset, IBTreeSyncableAsset, IStitchableAsset, IStatefulScopeAsset, ISubtreeHostingAsset
{
    // ⛔ S8b-2 (CE-2025): the CE-439 `InputsTypeId` / IBehaviorInputsContract is RETIRED — a host's pickers ask the ONE
    //   child-inputs lookup (Hrot.Editor.AiComposition.ChildInputTypes, over BehaviorRegistry), which answers for every tier.

    /// <summary>
    /// ⭐ <c>CE-428</c> — the bound blueprint RESOLVER asset (<c>Q76</c> §12.20), or <c>null</c>. ⚠ Must round-trip
    /// through <c>BehaviorTreeAssetMapper</c>: an editor save that dropped it would silently unbind the resolver.
    /// </summary>
    public BehaviorResolverRef? Resolver { get; set; }

    /// <summary>⭐ <c>CE-2133</c> — the behaviour's NAMED params DTO (type id), or <c>null</c> (derived). ⚠ Must round-trip through
    /// the mapper: an editor save that dropped it would silently change the behaviour's published contract.</summary>
    /// <summary>⭐ CE-6558 (docs/DESIGN_Orders_Params_Entity_Classes.md §14.7 D3) — the entity classes this behaviour fits; saved as the asset's
    /// <c>Classes</c> and emitted into its registration. Null ⇒ offered to every entity. Round-trips through the mapper so a save never drops it.</summary>
    public System.Collections.Generic.List<string>? Classes { get; set; }

    public string? ParamsDtoTypeId { get; set; }

    /// <summary>⭐ <c>CE-2135</c> — the reserved Params' default as last loaded; the open document edits it on the reserved
    /// variable entry (<c>ReservedParamsVariable</c>), and a save writes that back here.</summary>
    public string? ParamsDefaultJson { get; set; }

    private bool _isDirty;
    private readonly List<BTreeEditorNode> _nodes = new();
    private readonly List<BTreeEditorPill> _pills  = new();
    private readonly List<BlackboardVariableEntry> _blackboardVariables = new();
    private readonly Dictionary<string, List<BlackboardAliasBinding>> _aliases = new();
    private readonly Dictionary<Guid, List<SubtreeSyncBinding>> _syncBindings = new();
    // Sub-tree identity metadata per subtree-node visual ID. Populated by Inspector callbacks.
    private readonly Dictionary<Guid, (string SubtreeName, string SubDtoTypeName, string? SubDtoTypeNs)> _syncNodeMeta = new();
    private readonly HashSet<(string VariableName, string WriterPairKey)> _conflictSuppressions = new();
    private readonly HashSet<string> _unusedSuppressions = new();

    // ---- BT-S1-03: lookup tables ----
    private readonly Dictionary<Guid, int>              _visualIdToBlobIndex = new();
    private readonly Dictionary<Guid, BTreeEditorNode>  _visualIdToNode      = new();
    private readonly Dictionary<Guid, BTreeEditorPill>  _visualIdToPill      = new();

    // PU-302: debug session reference set by the JSON contributor so StitchKernelIndices
    // can re-wire symbolication without needing external injection at stitch time.
    private BTreeDebugSession? _debugSession;

    // ---- IEditableAsset ----
    public Guid AssetId { get; }
    public string Name { get; set; }
    public AssetKind Kind => AssetKind.BTree;
    public string SourceFilePath { get; }
    public bool IsDirty => _isDirty;
    public bool IsEditorOwned { get; }
    /// <summary>⭐ <c>CE-1252</c> — set by the catalog when it compiled this from a C# builder (read-only).</summary>
    public bool IsCodeBuilt { get; set; }
    /// <summary>⭐ <c>CE-1360</c> — the positions came from <c>BTreeAutoLayout</c> (no saved layout), so they may be laid out again — with the
    /// canvas's REAL font once a document opens it (<see cref="LaidOutWithFont"/>).</summary>
    public bool IsAutoLaidOut { get; set; }
    /// <summary>⭐ <c>CE-1360</c> — the auto layout has been redone with the canvas font's measured title widths.</summary>
    public bool LaidOutWithFont { get; set; }
    public event Action? Changed;

    // ---- Kernel data ----
    public string BlackboardTypeName { get; }
    public string ContextTypeName    { get; }
    /// <summary>
    /// Target C# namespace for the emitted file, e.g. "Hrot.AI.Behaviors.Trees".
    /// </summary>
    public string TargetNamespace    { get; set; }
    public BehaviorTreeBlob Blob { get; private set; }

    // ---- Editor collections (read-only views) ----
    public IReadOnlyList<BTreeEditorNode> Nodes => _nodes;
    public IReadOnlyList<BTreeEditorPill> Pills => _pills;

    // ---- IBlackboardManagedAsset ----
    public bool IsBlackboardEditorManaged { get; set; }
    public IReadOnlyList<BlackboardVariableEntry> BlackboardVariables => _blackboardVariables;

    /// <summary>Enables or disables editor-managed blackboard mode and marks the asset dirty.</summary>
    public void SetBlackboardEditorManaged(bool managed)
    {
        IsBlackboardEditorManaged = managed;
        MarkDirty();
    }

    /// <summary>Load-time health of the companion blackboard file. Defaults to Clean.</summary>
    public BlackboardLoadState LoadState { get; private set; }

    /// <summary>Diagnostic message when LoadState is non-Clean; null otherwise.</summary>
    public string? LoadDiagnosticMessage { get; private set; }

    /// <summary>Sets the load diagnostic. Called by the projector after parsing the companion file.</summary>
    internal void SetLoadDiagnostic(BlackboardLoadState state, string? message)
    {
        LoadState = state;
        LoadDiagnosticMessage = message;
    }

    /// <summary>Replaces the current variable list and fires Changed.
    /// Call this when the editor commits an updated set of variables.
    /// </summary>
    public void SetBlackboardVariables(IEnumerable<BlackboardVariableEntry> vars)
    {
        _blackboardVariables.Clear();
        _blackboardVariables.AddRange(vars);
        MarkDirty();
    }

    /// <summary>⭐ <c>CE-1061</c> — the default overrides as the open document holds them: the reserved entry's, else the asset field.</summary>
    public string? CurrentParamsDefaults
        => Hrot.Editor.AiShared.Blackboard.ReservedParamsVariable.Find(_blackboardVariables)?.DefaultValueJson ?? ParamsDefaultJson;

    /// <summary>⭐ <c>CE-1061</c> U5a/U5b (R-3001, §13.10c E3) — the params DTO and its default overrides, written together (the chooser,
    /// a default edit, every undo); see <see cref="Hrot.Editor.AiShared.Blackboard.IParamsDtoAsset.SetParams"/>. ⚠ Both the asset field
    /// and the reserved entry: the save falls back to the field, so clearing only the entry would resurrect the loaded value.</summary>
    public void SetParams(string? typeId, string? defaultsJson)
    {
        string? t = string.IsNullOrWhiteSpace(typeId) ? null : typeId;
        string? d = string.IsNullOrWhiteSpace(defaultsJson) ? null : defaultsJson;
        if (string.Equals(t, ParamsDtoTypeId, StringComparison.Ordinal) && string.Equals(d, CurrentParamsDefaults, StringComparison.Ordinal)) return;
        ParamsDtoTypeId   = t;
        ParamsDefaultJson = d;
        Hrot.Editor.AiShared.Blackboard.ReservedParamsVariable.Retarget(_blackboardVariables, t, d, IsBlackboardEditorManaged, Resolver != null);
        MarkDirty();
    }

    /// <summary>Appends a new variable at the end of the canonical order. Fires Changed.</summary>
    public void AddVariable(BlackboardVariableEntry entry)
    {
        _blackboardVariables.Add(entry);
        MarkDirty();
    }

    /// <summary>Removes the variable with the given name. No-op if not found. Fires Changed.</summary>
    public void RemoveVariable(string name)
    {
        int idx = _blackboardVariables.FindIndex(v => v.Name == name);
        if (idx < 0) return;
        _blackboardVariables.RemoveAt(idx);
        _aliases.Remove(name);
        MarkDirty();
    }

    /// <summary>
    /// Removes all variables whose names appear in <paramref name="names"/>.
    /// Fires Changed exactly once if any variables were removed; no-op (no Changed) when none match.
    /// </summary>
    public void RemoveVariables(IReadOnlyList<string> names)
    {
        if (names.Count == 0) return;
        bool removed = false;
        foreach (var name in names)
        {
            int idx = _blackboardVariables.FindIndex(v => v.Name == name);
            if (idx < 0) continue;
            _blackboardVariables.RemoveAt(idx);
            _aliases.Remove(name);
            removed = true;
        }
        if (removed) MarkDirty();
    }

    /// <summary>Replaces the comment on an existing variable. No-op if not found. Fires Changed.</summary>
    public void UpdateVariableComment(string name, string? comment)
    {
        if (IsCodeBuilt) return;   // ⭐ CE-1430 — a C#-built tree's variables are its block's fields: the code is the source (CE-1252)
        int idx = _blackboardVariables.FindIndex(v => v.Name == name);
        if (idx < 0) return;
        _blackboardVariables[idx] = _blackboardVariables[idx] with { Comment = comment };
        MarkDirty();
    }

    /// <summary>
    /// Sets (or clears) the authored default-value JSON for an existing variable (B-3).
    /// No-op if the variable is not found. Fires Changed (marks asset dirty).
    /// Passing <c>null</c> clears any previously authored default.
    /// </summary>
    public void UpdateVariableDefaultValueJson(string name, string? defaultValueJson)
    {
        if (IsCodeBuilt) return;   // ⭐ CE-1430 — its default is the block's constructor, in C# (CE-1252)
        int idx = _blackboardVariables.FindIndex(v => v.Name == name);
        if (idx < 0) return;
        _blackboardVariables[idx] = _blackboardVariables[idx] with { DefaultValueJson = defaultValueJson };
        MarkDirty();
    }


    /// <summary>Moves a variable from sourceIndex to destIndex in canonical order. Fires Changed.</summary>
    public void MoveVariable(int sourceIndex, int destIndex)
    {
        if (sourceIndex < 0 || sourceIndex >= _blackboardVariables.Count) return;
        if (destIndex   < 0 || destIndex   >= _blackboardVariables.Count) return;
        if (sourceIndex == destIndex) return;
        var entry = _blackboardVariables[sourceIndex];
        _blackboardVariables.RemoveAt(sourceIndex);
        _blackboardVariables.Insert(destIndex, entry);
        MarkDirty();
    }

    /// <summary>Renames a variable. No-op if not found. Fires Changed.</summary>
    public void RenameVariable(string oldName, string newName)
    {
        int idx = _blackboardVariables.FindIndex(v => v.Name == oldName);
        if (idx < 0) return;
        _blackboardVariables[idx] = _blackboardVariables[idx] with { Name = newName };
        if (_aliases.TryGetValue(oldName, out var list))
        {
            _aliases.Remove(oldName);
            _aliases[newName] = list;
        }
        // ⭐ CE-3182 — the bindings follow the rename (they dangled: BTREE0002 on the next build), a path keeping its field
        //   part (Params.walk → Cfg.walk); the working-state target too. HSM's RenameVariable does the same.
        foreach (var node in _nodes)
            foreach (var b in new[] { node.Action, node.Condition })
            {
                if (b is null) continue;
                b.ExpressionTargetField   = Hrot.AiEditor.Persistence.BindingPath.Retarget(b.ExpressionTargetField, oldName, newName);
                b.WorkingStateTargetField = Hrot.AiEditor.Persistence.BindingPath.Retarget(b.WorkingStateTargetField, oldName, newName);
            }
        MarkDirty();
    }

    /// <summary>Returns the count of action/condition nodes whose ExpressionTargetField targets variableName or a field of it
    /// (⭐ <c>CE-3182</c>, <see cref="Hrot.AiEditor.Persistence.BindingPath.Targets"/>).</summary>
    public int CountNodesReferencingVariable(string name)
    {
        int count = 0;
        foreach (var node in _nodes)
        {
            if (Hrot.AiEditor.Persistence.BindingPath.Targets(node.Action?.ExpressionTargetField, name)) count++;
            else if (Hrot.AiEditor.Persistence.BindingPath.Targets(node.Condition?.ExpressionTargetField, name)) count++;
        }
        return count;
    }

    /// <summary>Returns all alias bindings recorded against the named variable. Empty list if none.</summary>
    /// <summary>
    /// ⭐⭐⭐ <b><c>E4</c> — "does this asset maintain per-instance working state?"</b>
    ///
    /// <para>
    /// 📄 <c>DEBT-AIB-028</c>'s activation recipe names this method by name: <i>"a
    /// <c>BehaviorTreeAsset.HasAnyStatefulNode()</c> (any <c>Stateful</c> action) +
    /// HSM equivalent, wire <c>id => catalog.TryFind(id, out a) &amp;&amp; a.HasAnyStatefulNode()</c>
    /// through the production validator ctor."</i> ⛔ Not re-derived here — the recipe was already
    /// filed, and Batch 67's <c>W7c</c> boundary is what found it.
    /// </para>
    ///
    /// <para>
    /// ⚠ <b>TWO shapes count, not one.</b> The recipe names <c>Stateful</c>, but
    /// <c>AiPrimitiveTickCore</c> also carries a WorkingState — <c>BTreeBridgeEmitCore</c> emits a
    /// partition slot for <b>both</b> (<i>"both ride the partition-slot rail"</i>, I2/I3/E2). ⇒
    /// checking only the named one would call a composed blueprint action stateless and let two of
    /// them run concurrently unreported, which is the defect this predicate exists to prevent.
    /// </para>
    /// </summary>
    public bool HasAnyStatefulNode()
    {
        foreach (var node in _nodes)
        {
            var shape = node.Action is not null || node.Condition is not null ? node.DelegateShape : (BTreeActionDelegateShape?)null;   // CE-417: shape on the node
            if (shape is null) continue;
            if (shape == BTreeActionDelegateShape.Stateful
             || shape == BTreeActionDelegateShape.AiPrimitiveTickCore) return true;
        }
        return false;
    }

    /// <summary>
    /// ⭐ <b><c>E4</c> completion (Batch 69) — the SHARED (<c>Behavior</c>/<c>Entity</c>) scope keys
    /// this asset's stateful variables resolve to.</b> The BTree twin of
    /// <c>HsmAsset.GetSharedScopeKeys()</c>, using the SAME key algorithm.
    /// </summary>
    /// <remarks>
    /// ⚠ <b>Distinct from <see cref="HasAnyStatefulNode"/> here, unlike on HSM.</b> A BTree can be
    /// stateful through a node's DELEGATE SHAPE while declaring no shared blackboard variable at all —
    /// the two questions genuinely differ on this host, and collapsing them would answer the wrong one.
    /// </remarks>
    public IReadOnlyCollection<int> GetSharedScopeKeys()
    {
        HashSet<int>? keys = null;
        var working = WorkingStateVariableNames();
        foreach (var v in _blackboardVariables)
        {
            if (!working.Contains(v.Name)) continue;   // ⭐ CE-3193 — derived from the bindings, not an authored Role/Scope

            (keys ??= new HashSet<int>()).Add(
                Hrot.AiEditor.Persistence.Emit.BTreeBridgeEmitCore.ComputeStatefulSlotKey(
                    AssetId, Hrot.AiEditor.Persistence.WorkingStateScope.Behavior, Guid.Empty, v.Name));
        }
        return (IReadOnlyCollection<int>?)keys ?? Array.Empty<int>();
    }

    /// <inheritdoc/>
    public IReadOnlySet<string> WorkingStateVariableNames()
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var n in _nodes)
            foreach (var path in new[] { n.Action?.WorkingStateTargetField, n.Condition?.WorkingStateTargetField })
                if (Hrot.AiEditor.Persistence.BindingPath.Root(path) is { Length: > 0 } root) names.Add(root);
        return names;
    }

    /// <summary>
    /// ⭐⭐ <b><c>E5</c> item 7 — the forward asset edge: every sub-tree asset any NODE hosts.</b>
    /// 📄 <c>DESIGN_Occurrence_Scoped_Storage.md</c> §32.16.
    ///
    /// <para>⭐⭐ <b>This is the arm that can actually fire today.</b> Unlike the HSM side — where no
    /// authoring gesture writes <c>StateNode.SubtreeAssetId</c> yet — <c>BTreeSubtreePayload</c> is
    /// authored and persisted, and shipped assets carry it.</para>
    ///
    /// <para>⚠ <b>An UNRESOLVED subtree node contributes no edge</b> (<c>SubtreeAssetId</c> is
    /// <c>Guid.Empty</c>). ⛔ That is <c>UnresolvedSubtree</c>'s defect to report, not the cycle
    /// walk's — one authoring mistake must not produce two unrelated diagnostics.</para>
    /// </summary>
    public IReadOnlyCollection<Guid> GetHostedSubtreeAssetIds()
    {
        HashSet<Guid>? ids = null;
        foreach (var node in _nodes)
        {
            var id = node.Subtree?.SubtreeAssetId ?? Guid.Empty;
            if (id == Guid.Empty) continue;
            (ids ??= new HashSet<Guid>()).Add(id);
        }
        return (IReadOnlyCollection<Guid>?)ids ?? Array.Empty<Guid>();
    }

    public IReadOnlyList<BlackboardAliasBinding> GetAliasesFor(string variableName) =>
        _aliases.TryGetValue(variableName, out var list)
            ? list.AsReadOnly()
            : Array.Empty<BlackboardAliasBinding>();

    /// <summary>
    /// ⭐⭐⭐ <b>Batch 91 (<c>91b</c>) — the whole alias map, for the MAPPER.</b> ⛔ Deliberately shaped
    /// like <c>GetAllSyncBindings</c> above: 📌 the persistence design lists aliases and sync bindings
    /// in the same breath, and a different shape here would be a third mechanism for one idea.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<BlackboardAliasBinding>> GetAllAliases() =>
        _aliases.ToDictionary(
            kv => kv.Key,
            kv => (IReadOnlyList<BlackboardAliasBinding>)kv.Value.AsReadOnly());

    /// <summary>
    /// ⭐⭐ <b>Rehydrates the alias map on LOAD — the call that never existed.</b>
    /// 🔴 Measured Batch 91: the only writers to <c>_aliases</c> were rename, <c>AddAlias</c> and
    /// prune ⇒ <b>nothing on the load path touched them</b>, so every authored alias died with the
    /// editor session. ⚠ The DTO header even filed <c>_aliases</c> under <i>"runtime hydration"</i> —
    /// ⭐ a hydration that was never written.
    /// </summary>
    public void LoadAliases(IReadOnlyDictionary<string, IReadOnlyList<BlackboardAliasBinding>>? aliases)
    {
        _aliases.Clear();
        if (aliases is null) return;
        foreach (var kv in aliases)
            _aliases[kv.Key] = new List<BlackboardAliasBinding>(kv.Value);
    }


    /// <summary>Binds an unbound sub-tree requirement to a defined variable. Fires Changed.</summary>
    public void AddAlias(string variableName, BlackboardAliasBinding binding)
    {
        if (!_aliases.TryGetValue(variableName, out var list))
        {
            list = new List<BlackboardAliasBinding>();
            _aliases[variableName] = list;
        }
        // Prevent duplicate by (RequiringAssetId, RequiringElementId) pair.
        if (list.Exists(a => a.RequiringAssetId == binding.RequiringAssetId
                          && a.RequiringElementId == binding.RequiringElementId))
            return;
        list.Add(binding);
        MarkDirty();
    }

    /// <summary>
    /// Removes an alias binding from the named variable. No-op if not found. Fires Changed.
    /// </summary>
    public void RemoveAlias(string variableName, Guid requiringAssetId, Guid requiringElementId)
    {
        if (!_aliases.TryGetValue(variableName, out var list)) return;
        int idx = list.FindIndex(a => a.RequiringAssetId == requiringAssetId
                                   && a.RequiringElementId == requiringElementId);
        if (idx < 0) return;
        list.RemoveAt(idx);
        MarkDirty();
    }

    /// <summary>
    /// Removes alias bindings whose RequiringAssetId is not present in knownAssetIds.
    /// Fires Changed once if any bindings were removed.
    /// </summary>
    public void PruneStaleAliasBindings(IReadOnlyCollection<Guid> knownAssetIds)
    {
        bool removed = false;
        foreach (var varName in new List<string>(_aliases.Keys))
        {
            var list = _aliases[varName];
            int before = list.Count;
            list.RemoveAll(a => !knownAssetIds.Contains(a.RequiringAssetId));
            if (list.Count < before) removed = true;
            if (list.Count == 0) _aliases.Remove(varName);
        }
        if (removed) MarkDirty();
    }

    /// <summary>
    /// Returns the set of all distinct RequiringAssetId GUIDs currently referenced
    /// across all alias binding lists.
    /// </summary>
    public IReadOnlyCollection<Guid> GetKnownSubAssetIds()
    {
        var ids = new HashSet<Guid>();
        foreach (var list in _aliases.Values)
            foreach (var a in list)
                ids.Add(a.RequiringAssetId);
        return ids;
    }

    public bool IsConflictSuppressed(string variableName, string writerPairKey) =>
        _conflictSuppressions.Contains((variableName, writerPairKey));

    public void SetConflictSuppressed(string variableName, string writerPairKey, bool suppressed)
    {
        bool wasSuppressed = _conflictSuppressions.Contains((variableName, writerPairKey));
        if (wasSuppressed == suppressed) return;
        if (suppressed) _conflictSuppressions.Add((variableName, writerPairKey));
        else            _conflictSuppressions.Remove((variableName, writerPairKey));
        MarkDirty();
    }

    public bool IsUnusedWarningSuppressed(string variableName) =>
        _unusedSuppressions.Contains(variableName);

    // ── W7b (§9.4) — "Allow concurrent writes", PER VARIABLE ────────────────────
    //
    // ⛔⛔ A SEPARATE SET from _conflictSuppressions on purpose. §9.3's suppression is per
    // (variable, writer-PAIR) so that "a new aliasing relationship on the same variable would
    // surface a fresh diagnostic"; §9.4's allowance is per VARIABLE, so it covers pairs that do
    // not exist yet. ⇒ merging the two would silence future writers the designer never reviewed.
    private readonly HashSet<string> _concurrentWritesAllowed = new();

    public bool IsConcurrentWritesAllowed(string variableName) =>
        _concurrentWritesAllowed.Contains(variableName);

    public IEnumerable<string> GetConcurrentWritesAllowed() => _concurrentWritesAllowed;

    public void SetConcurrentWritesAllowed(string variableName, bool allowed)
    {
        bool was = _concurrentWritesAllowed.Contains(variableName);
        if (was == allowed) return;
        if (allowed) _concurrentWritesAllowed.Add(variableName);
        else         _concurrentWritesAllowed.Remove(variableName);
        MarkDirty();
    }

    public IEnumerable<(string VariableName, string WriterPairKey)> GetConflictSuppressions() => _conflictSuppressions;
    public IEnumerable<string> GetUnusedSuppressions() => _unusedSuppressions;

    public void SetUnusedWarningSuppressed(string variableName, bool suppressed)
    {
        bool wasSuppressed = _unusedSuppressions.Contains(variableName);
        if (wasSuppressed == suppressed) return;
        if (suppressed) _unusedSuppressions.Add(variableName);
        else            _unusedSuppressions.Remove(variableName);
        MarkDirty();
    }

    // ---- IBTreeSyncableAsset -----------------------------------------------

    /// <summary>
    /// Returns subtree info for the node with the given visual ID, or null when the node
    /// does not exist or is not a Subtree node.
    /// </summary>
    public SubtreeNodeInfo? GetSubtreeNodeInfo(Guid nodeVisualId)
    {
        var node = FindNode(nodeVisualId);
        if (node is null || node.KernelType != NodeType.Subtree) return null;
        var payload = node.Subtree;
        if (payload is null) return null;
        return new SubtreeNodeInfo(payload.IsResolved, payload.SubtreeAssetId);
    }

    /// <summary>Returns the sync bindings for the given Subtree node. Empty list when none exist.</summary>
    public IReadOnlyList<SubtreeSyncBinding> GetSyncBindings(Guid nodeVisualId) =>
        _syncBindings.TryGetValue(nodeVisualId, out var list)
            ? list.AsReadOnly()
            : Array.Empty<SubtreeSyncBinding>();

    /// <summary>
    /// Upserts a sync binding for the given Subtree node.
    /// An existing binding with the same FieldName is replaced. Fires Changed.
    /// </summary>
    public void SetSyncBinding(Guid nodeVisualId, SubtreeSyncBinding binding)
    {
        if (!_syncBindings.TryGetValue(nodeVisualId, out var list))
        {
            list = new List<SubtreeSyncBinding>();
            _syncBindings[nodeVisualId] = list;
        }
        int idx = list.FindIndex(b => b.FieldName == binding.FieldName);
        if (idx >= 0)
            list[idx] = binding;
        else
            list.Add(binding);
        MarkDirty();
    }

    /// <summary>
    /// Removes all sync bindings for the given Subtree node.
    /// No-op when none exist. Fires Changed only when bindings were actually removed.
    /// </summary>
    public void ClearSyncBindings(Guid nodeVisualId)
    {
        if (!_syncBindings.TryGetValue(nodeVisualId, out var list) || list.Count == 0) return;
        _syncBindings.Remove(nodeVisualId);
        MarkDirty();
    }

    /// <summary>
    /// Returns all blackboard variables whose display type name equals typeName
    /// (exact match, case-sensitive via BlackboardTypeHelper.GetDisplayName).
    /// </summary>
    public IReadOnlyList<BlackboardVariableEntry> GetVariablesOfType(string typeName)
    {
        var result = new List<BlackboardVariableEntry>();
        foreach (var v in _blackboardVariables)
        {
            if (BlackboardTypeHelper.GetDisplayName(v.FieldType) == typeName)
                result.Add(v);
        }
        return result;
    }

    /// <summary>Records sub-tree identity metadata for a Subtree node.</summary>
    public void RecordSubtreeNodeMeta(Guid nodeVisualId, string subTreeName, string subDtoTypeName, string? subDtoTypeNs)
        => _syncNodeMeta[nodeVisualId] = (subTreeName, subDtoTypeName, subDtoTypeNs);

    /// <summary>
    /// ⭐⭐⭐ <b><c>Q49</c> OPTION C — RECOMPUTE the sub-tree identity from the resolved callee.</b>
    /// 📄 <c>Architect_Question_49_Subtree_Sync_Identity_Survives_Reload.md</c>, approved by the user
    /// <c>2026-08-22</c>. Closes <c>BP-342</c> gap ① for the EDITOR arm.
    ///
    /// <para>⛔⛔ <b>The defect:</b> <see cref="_syncNodeMeta"/>'s only writer was a UI draw
    /// *(<c>InspectorWindow:194</c>)* ⇒ after a reload <see cref="GetApproachBSyncGroups"/> skipped every
    /// node and Approach-B emitted <b>nothing</b> until a designer re-opened the panel on each one.</para>
    ///
    /// <para>⭐⭐ <b>Why RECOMPUTE and not PERSIST</b> *(option A, rejected)*: <c>SubDtoTypeName</c>/<c>Ns</c>
    /// describe the <b>CALLEE</b>. Persisting them in the CALLER duplicates the subtree's own DTO type and
    /// can <b>drift</b> when the subtree changes — and it would redden
    /// <c>BTreeDtoRuntimeFieldExclusionTests</c>, which was <b>right</b> to keep derived data out of the
    /// DTO. ⇒ ⭐ nothing is persisted and the rail is untouched.</para>
    ///
    /// <para>⚠ <b>ORDERING — the one real constraint</b>, and it is why this is a METHOD rather than
    /// something the deserialiser does: the callee must already be LOADED. ⇒ ⛔ this cannot run inside
    /// this asset's own deserialisation; it runs once the catalog is populated, from the composition root
    /// that already holds the resolver.</para>
    ///
    /// <para>⭐ <b>Idempotent and additive</b> — it overwrites only what it can resolve. ⚠ A node whose
    /// subtree is MISSING is left ALONE rather than cleared: a designer's in-session identity must not be
    /// destroyed by a catalog that has not finished loading.</para>
    /// </summary>
    /// <param name="resolve">
    /// ⭐⭐ Answers <i>"what are this subtree asset's name and blackboard type?"</i> — in production
    /// <c>catalog.FindByAssetId(id)</c> *(see <c>PerspectiveWorkspaceRegistrar</c>)*.
    /// ⛔ <b>REQUIRED</b>: 📌 the silent-default rule — a caller that HAS the resolver must pass it, and a
    /// <c>null</c> arm here would silently restore exactly the do-nothing behaviour this fixes.
    /// </param>
    /// <returns>How many nodes had their identity recomputed — ⭐ the value a rail asserts.</returns>
    public int RecomputeSubtreeSyncIdentity(Func<Guid, (string Name, string BlackboardTypeName)?> resolve)
    {
        if (resolve is null) throw new ArgumentNullException(nameof(resolve));

        int recomputed = 0;
        foreach (var nodeId in _syncBindings.Keys)
        {
            var info = GetSubtreeNodeInfo(nodeId);
            if (info is null || info.SubtreeAssetId == Guid.Empty) continue;

            var sub = resolve(info.SubtreeAssetId);
            if (sub is null) continue;   // ⚠ missing callee: leave any in-session identity alone.

            var (name, dtoType, dtoNs) = Hrot.AiEditor.Persistence.Emit.SubtreeSyncIdentity.Derive(
                sub.Value.Name, sub.Value.BlackboardTypeName);
            RecordSubtreeNodeMeta(nodeId, name, dtoType, dtoNs);
            recomputed++;
        }
        return recomputed;
    }

    /// <summary>
    /// Returns Approach B sync groups: subtree nodes with at least one active sync binding
    /// whose sub-tree identity has been recorded via RecordSubtreeNodeMeta.
    /// </summary>
    public IReadOnlyList<ApproachBSyncGroup> GetApproachBSyncGroups()
    {
        var result = new List<ApproachBSyncGroup>();
        foreach (var kv in _syncBindings)
        {
            var nodeId = kv.Key;
            var bindings = kv.Value;
            // Only include if at least one binding has active sync direction.
            bool anyActive = bindings.Any(b =>
                (b.SyncIn || b.SyncOut) && b.MasterVariableName != null);
            if (!anyActive) continue;
            // Only include if identity metadata has been recorded.
            if (!_syncNodeMeta.TryGetValue(nodeId, out var meta)) continue;
            result.Add(new ApproachBSyncGroup(
                nodeId,
                meta.SubtreeName,
                meta.SubDtoTypeName,
                meta.SubDtoTypeNs,
                bindings.AsReadOnly()));
        }
        return result;
    }

    /// <summary>
    /// Exposes _syncBindings for the emitter (read-only view).
    /// </summary>
    public IReadOnlyDictionary<Guid, IReadOnlyList<SubtreeSyncBinding>> GetAllSyncBindings() =>
        _syncBindings.ToDictionary(
            kv => kv.Key,
            kv => (IReadOnlyList<SubtreeSyncBinding>)kv.Value.AsReadOnly());

    /// <summary>
    /// Called by BehaviorTreeAssetProjector after applying node layout.
    /// </summary>
    public void LoadSyncBindings(IReadOnlyDictionary<Guid, IReadOnlyList<SubtreeSyncBinding>>? bindings)
    {
        _syncBindings.Clear();
        if (bindings is null) return;
        foreach (var kv in bindings)
            _syncBindings[kv.Key] = new List<SubtreeSyncBinding>(kv.Value);
    }

    /// <summary>
    /// Returns auto-allocated blackboard variable entries for Approach B subtree nodes
    /// that are not covered by an Approach A alias.
    /// The caller adds these to the bin-packer's aggregated variable list.
    /// </summary>
    public IReadOnlyList<BlackboardVariableEntry> GetAutoAllocatedVariables()
    {
        var groups = GetApproachBSyncGroups();
        if (groups.Count == 0) return Array.Empty<BlackboardVariableEntry>();

        var result = new List<BlackboardVariableEntry>(groups.Count);
        foreach (var group in groups)
        {
            // Check if covered by Approach A: any master variable has an alias binding
            // whose RequiringElementId == group.NodeVisualId.
            bool coveredByA = _blackboardVariables.Any(v =>
                GetAliasesFor(v.Name).Any(a => a.RequiringElementId == group.NodeVisualId));
            if (coveredByA) continue;

            string fieldName = $"{group.SubtreeName}_{group.SubtreeDtoTypeName}";
            // Use object as a placeholder type -- the real type is known only at runtime.
            // DEBT: real type resolution requires catalog integration (deferred to a future batch).
            result.Add(new BlackboardVariableEntry(fieldName, typeof(object), Comment: null));
        }
        return result;
    }

    // ---- Canvas state ----
    public Vector2 CanvasPanOffset  { get; set; }
    public float   CanvasZoomLevel  { get; set; } = 1f;

    public BehaviorTreeAsset(
        Guid assetId,
        string name,
        string sourceFilePath,
        bool isEditorOwned,
        string blackboardTypeName,
        string contextTypeName,
        BehaviorTreeBlob blob,
        string targetNamespace = "")
    {
        AssetId              = assetId;
        Name                 = name;
        SourceFilePath       = sourceFilePath;
        IsEditorOwned        = isEditorOwned;
        BlackboardTypeName   = blackboardTypeName;
        ContextTypeName      = contextTypeName;
        Blob                 = blob;
        TargetNamespace      = targetNamespace;
    }

    /// <summary>
    /// Attaches a debug session so that <see cref="StitchKernelIndices"/> can re-wire
    /// symbolication without external injection at stitch time.
    /// Called by <see cref="BTree.Editor.Catalog.BTreeJsonAssetContributor"/> during load.
    /// </summary>
    internal void SetDebugSession(BTreeDebugSession? session)
        => _debugSession = session;

    // ---- IStitchableAsset ----

    /// <inheritdoc/>
    void IStitchableAsset.StitchRuntimeIndices(IEditableAsset? fresh)
        => StitchKernelIndices(fresh as BehaviorTreeAsset, _debugSession);

    // ---- Mutation helpers ----

    /// <summary>Marks the asset as dirty and fires the Changed event.</summary>
    public void MarkDirty()
    {
        _isDirty = true;
        Changed?.Invoke();
    }

    /// <summary>Clears the dirty flag after a successful save.</summary>
    public void ClearDirty() => _isDirty = false;

    // ---- BT-S1-03 lookups ----

    /// <summary>Returns the node with the given visual ID, or null if not found.</summary>
    public BTreeEditorNode? FindNode(Guid visualId) =>
        _visualIdToNode.TryGetValue(visualId, out var n) ? n : null;

    /// <summary>Returns the blob index for the given visual ID, or -1 if not found.</summary>
    public int FindBlobIndex(Guid visualId) =>
        _visualIdToBlobIndex.TryGetValue(visualId, out var i) ? i : -1;

    /// <summary>Returns the pill with the given visual ID, or null if not found.</summary>
    public BTreeEditorPill? FindPill(Guid visualId) =>
        _visualIdToPill.TryGetValue(visualId, out var p) ? p : null;

    // ---- Projection helpers (called by the projector; not public API) ----

    /// <summary>Replaces the full node+pill list and rebuilds all lookup tables.</summary>
    internal void ReplaceAll(
        List<BTreeEditorNode> nodes,
        List<BTreeEditorPill> pills,
        BehaviorTreeBlob newBlob)
    {
        Blob = newBlob;
        _nodes.Clear();
        _pills.Clear();
        _visualIdToBlobIndex.Clear();
        _visualIdToNode.Clear();
        _visualIdToPill.Clear();

        foreach (var node in nodes)
        {
            _nodes.Add(node);
            _visualIdToNode[node.VisualId] = node;
            if (node.KernelBlobIndex >= 0)
                _visualIdToBlobIndex[node.VisualId] = node.KernelBlobIndex;
        }
        foreach (var pill in pills)
        {
            _pills.Add(pill);
            _visualIdToPill[pill.VisualId] = pill;
        }
    }

    /// <summary>Adds a single node and updates lookup tables (used during authoring).</summary>
    internal void AddNode(BTreeEditorNode node)
    {
        _nodes.Add(node);
        _visualIdToNode[node.VisualId] = node;
        if (node.KernelBlobIndex >= 0)
            _visualIdToBlobIndex[node.VisualId] = node.KernelBlobIndex;
    }

    /// <summary>Adds a single pill and updates lookup tables.</summary>
    internal void AddPill(BTreeEditorPill pill)
    {
        _pills.Add(pill);
        _visualIdToPill[pill.VisualId] = pill;
    }

    /// <summary>Removes a node by visual ID. Returns false if not found.</summary>
    internal bool RemoveNode(Guid visualId)
    {
        if (!_visualIdToNode.TryGetValue(visualId, out var node)) return false;
        _nodes.Remove(node);
        _visualIdToNode.Remove(visualId);
        _visualIdToBlobIndex.Remove(visualId);
        return true;
    }

    /// <summary>Removes a pill by visual ID. Returns false if not found.</summary>
    internal bool RemovePill(Guid visualId)
    {
        if (!_visualIdToPill.TryGetValue(visualId, out var pill)) return false;
        _pills.Remove(pill);
        _visualIdToPill.Remove(visualId);
        return true;
    }

    // ── PU-302: Post-reload stitch ───────────────────────────────────────────

    /// <summary>
    /// Stitches runtime indices from a freshly assembly-projected asset (<paramref name="fresh"/>)
    /// onto this JSON-loaded editor model (design §6.6 / D13).
    /// <para>
    /// The JSON model is the authoritative source for topology and layout.
    /// For each editor node, the matching blob node is found in <paramref name="fresh"/> by
    /// <c>VisualId</c> via <see cref="NodeDebugMetadata.VisualId"/>, and its
    /// <c>KernelBlobIndex</c> is copied across.  The blob reference is updated to the
    /// recompiled blob from <paramref name="fresh"/>.
    /// </para>
    /// <para>
    /// Unmatched nodes (e.g. the assembly did not compile yet) are left visible with
    /// <c>KernelBlobIndex = -1</c> and a load diagnostic is set on the asset —
    /// the debug overlay is inert for those nodes until the blob catches up.
    /// </para>
    /// <para>
    /// <b>Must NOT call <see cref="MarkDirty"/> anywhere</b> — that would enqueue a stale
    /// emit/write until PU-602.
    /// </para>
    /// </summary>
    /// <param name="fresh">
    ///   The freshly assembly-projected <see cref="BehaviorTreeAsset"/>.
    ///   Must have the same <see cref="AssetId"/>.  May be null (compile failed) — in
    ///   that case all indices stay at sentinel and diagnostics are set.
    /// </param>
    /// <param name="debugSession">
    ///   Optional debug session to re-wire after index assignment.
    /// </param>
    public void StitchKernelIndices(BehaviorTreeAsset? fresh, BTreeDebugSession? debugSession = null)
    {
        if (fresh is null || fresh.AssetId != AssetId)
        {
            // Nothing to match against — reset all indices to sentinel and record diagnostic
            foreach (var node in _nodes)
                node.KernelBlobIndex = -1;
            _visualIdToBlobIndex.Clear();
            SetLoadDiagnostic(BlackboardLoadState.AssemblyFailed,
                "Assembly blob unavailable; runtime indices unset (debug overlay inert).");
            return;
        }

        // Build a map from VisualId string → blob index from the fresh blob's DebugMetadata
        var freshBlob = fresh.Blob;
        var visualIdToFreshIndex = new Dictionary<string, int>(
            freshBlob.DebugMetadata?.Length ?? 0,
            StringComparer.OrdinalIgnoreCase);

        if (freshBlob.DebugMetadata != null)
        {
            for (int i = 0; i < freshBlob.DebugMetadata.Length; i++)
            {
                var meta = freshBlob.DebugMetadata[i];
                if (!string.IsNullOrEmpty(meta.VisualId))
                    visualIdToFreshIndex[meta.VisualId] = i;
            }
        }

        bool anyUnmatched = false;
        foreach (var node in _nodes)
        {
            var visualIdStr = node.VisualId.ToString();
            if (visualIdToFreshIndex.TryGetValue(visualIdStr, out var idx))
            {
                node.KernelBlobIndex = idx;
                _visualIdToBlobIndex[node.VisualId] = idx;
            }
            else
            {
                node.KernelBlobIndex = -1;
                _visualIdToBlobIndex.Remove(node.VisualId);
                anyUnmatched = true;
            }
        }

        // Update the blob reference to the recompiled one
        Blob = freshBlob;

        if (anyUnmatched)
        {
            SetLoadDiagnostic(BlackboardLoadState.StructParseFailed,
                "One or more nodes have no blob match (compile incomplete); overlay partially inert.");
        }
        else
        {
            // Clear any stale diagnostic
            SetLoadDiagnostic(BlackboardLoadState.Clean, null);
        }

        // Re-wire the debug session so the overlay symbolication is up-to-date.
        debugSession?.SetDebugMetadata(freshBlob.DebugMetadata, AssetId);
        // Do NOT call MarkDirty — stitch is a reload-only operation (PU-602 constraint).
    }
}
