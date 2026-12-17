namespace Hrot.Blueprints.Core.Assets;

public sealed class BlueprintAsset
{
    public Header Header { get; set; } = new();
    public Guid AssetId { get; set; }
    public string Name { get; set; } = "";
    public BlueprintDispatchKind Dispatch { get; set; }
    public BlackboardTierHint TierHint { get; set; } = BlackboardTierHint.Auto;
    public bool IsWorldSingleton { get; set; }

    /// <summary>⭐ <c>CE-6558</c> (docs/DESIGN_Orders_Params_Entity_Classes.md §14.7 D3) — the entity classes a blueprint BEHAVIOUR fits (names of
    /// <c>EntityClassTable</c>); emitted into its <c>BehaviorDefinition.Classes</c>. Absent ⇒ offered to every entity.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Classes { get; set; }

    // For AiPrimitive only:
    public AiPrimitiveDecl? Primitive { get; set; }

    /// <summary>
    /// ⭐⭐⭐ <c>CE-428</c> — present only on a <b>behaviour resolver asset</b> (<c>Q76</c> §12.10b, "shape ③"):
    /// a <see cref="BlueprintDispatchKind.Library"/> asset whose single <c>Construction</c> graph refines
    /// ONE behaviour's blackboard block. ⭐ Its Variables mirror the block's fields; the emitter injects
    /// <c>(in TAuthored authored, ref TBlock block, world, self, host)</c>. ⚠ Derived by the editor from
    /// the behaviour it names (<c>CE-434</c>) — never hand-maintained against the behaviour.
    /// <para>⚠ Written only when present: an optional, rare field — emitting <c>null</c> would rewrite all 61 shipped
    /// <c>.bp.json</c> files at their next canonicalisation for no information (measured).</para>
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ResolverSubjectDecl? ResolverSubject { get; set; }

    /// <summary>
    /// ⭐⭐ <c>CE-2135</c> P4 (R-2004; was <c>CE-2133</c> B1, R-276) — the asset's named params DTO (type id, <c>Type.FullName</c> spelling,
    /// no <c>global::</c>): what its JSON params deserialize into and <c>GET /behaviors</c> publishes. A blueprint DECLARES NO Parameters:
    /// the compiler makes them from the DTO's public fields (<see cref="Compiler.ParamsDtoFields"/>), so the JSON is the DTO's fields, FLAT.
    /// Named on a behaviour, an AiPrimitive or a resolver; declared Parameters beside it, or on any other kind, is <c>BP1689</c>.
    /// <c>null</c> = the legacy shape (declared Parameters, keyed by name) — retiring (the CE-2130 allow-list).
    /// 📄 <c>docs/DESIGN_Orders_Params_Entity_Classes.md</c> §13.10. Written only when present (the corpus stays byte-identical).
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? ParamsDtoTypeId { get; set; }

    /// <summary>
    /// ⭐ <c>CE-3194</c> (R-3001) — this asset's OVERRIDES of its params DTO's defaults: a JSON object of field → value. A field it does not
    /// name keeps the DTO's own default (its initialiser, <c>new T()</c>), so assets sharing one DTO can differ. Baked before the order's
    /// JSON. Written only when present. 📄 <c>docs/DESIGN_Orders_Params_Entity_Classes.md</c> §13.10a.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? ParamsDefaultJson { get; set; }

    /// <summary>⭐ <c>CE-2135</c> P4 (R-2004) — true on the compiler's own copy once <see cref="Compiler.ParamsDtoFields.Materialize"/> made the
    /// Parameters from the named DTO's fields; never set on an asset that was loaded or authored (never serialized).</summary>
    internal bool ParametersFromParamsDto { get; set; }

    /// <summary>
    /// ⭐⭐ <b>U-12 / D4 — THE STORE.</b> One list of tagged declarations. <c>Parameters</c>,
    /// <c>WorkingState</c> and <c>Variables</c> below are <b>windows onto it</b>, not storage.
    ///
    /// <para>
    /// ⚠ <b>Kept grouped in <see cref="DeclarationList.KindOrder"/></b> — Parameter, then WorkingState,
    /// then Variable — so each kind is ONE contiguous run. ⛔ That invariant is what lets the three
    /// properties be windows at all, and it is what keeps field order inside a kind independent of the
    /// order the JSON properties happen to arrive in.
    /// </para>
    ///
    /// <para>
    /// ⚠ <b>Internal, so the serializer cannot see it</b> — System.Text.Json does not bind non-public
    /// members. The v1 on-disk shape is written by the three windows below and by nothing else, which
    /// is the whole constraint of this task: ⭐ <b>the store moved, the bytes did not.</b> Writing v2
    /// is <c>U-10</c>'s wiring, not this.
    /// </para>
    /// </summary>
    internal List<BlueprintDeclaration> DeclarationStore { get; } = new();

    private readonly DeclarationView<ParameterDecl> _parameters;
    private readonly DeclarationView<VariableDecl>  _variables;

    public BlueprintAsset()
    {
        _parameters = new DeclarationView<ParameterDecl>(this, DeclarationKind.Parameter);
        _variables  = new DeclarationView<VariableDecl>(this, DeclarationKind.Variable);
    }

    /// <summary>
    /// ⭐ <b>A live window onto the store's <c>Parameter</c> run — the <c>Params</c> struct, offset 0.</b>
    /// ⛔ Not a snapshot: <c>asset.Parameters.Add(p)</c> writes to the store, because a projection that
    /// accepts a mutation and drops it is trap #5 wearing the model's name.
    /// ⚠ The setter <b>absorbs</b> rather than rebinds, so the same window object is returned for the
    /// life of the asset and reference identity across two reads is stable.
    /// </summary>
    public DeclarationView<ParameterDecl> Parameters
    {
        get => _parameters;
        set => _parameters.ReplaceWith(value);
    }

    public List<Guid>? ParameterOrder { get; set; }

    /// <summary>
    /// ⚠⚠ <b>Batch 86 — an ALIAS for <see cref="Variables"/>, and the SAME object.</b>
    ///
    /// <para>📌 <c>R-01</c>: one state run, two names for it. ⭐ <b>Kept, not deleted</b> — deleting the
    /// property is stage <c>D4</c>'s, and the <i>"no rush removals"</i> ruling applies.</para>
    ///
    /// <para>⛔⛔ <b>NEVER write <c>WorkingState.Concat(Variables)</c> — it yields every declaration
    /// TWICE.</b> ⭐ Batch 86 swept every such site to a single <c>Declarations.Of(Variable)</c>.</para>
    ///
    /// <para>⭐⭐ <b>The SETTER owns the run's LEADING segment</b>, because the deserializer drives both
    /// property setters *(v2 migrates DOWN to the three-list shape)* and a plain replace would let the
    /// second wipe the first — see <see cref="DeclarationView{T}.ReplaceSegment"/>.</para>
    /// </summary>
    public DeclarationView<VariableDecl> WorkingState
    {
        get => _variables;
        set => _leadingStateCount = _variables.ReplaceSegment(0, _leadingStateCount, value);
    }

    /// <summary>
    /// ⭐ How many of the state run's entries arrived under the <c>WorkingState</c> name. ⚠ Bookkeeping
    /// for the two setters ONLY — ⛔ it is not a kind, and nothing downstream may branch on it.
    /// </summary>
    private int _leadingStateCount;

    public List<Guid>? WorkingStateOrder { get; set; }

    // For Instance only:

    /// <summary>A live window onto the store's <c>Variable</c> run — the <c>State</c> struct, offset 16.</summary>
    public DeclarationView<VariableDecl> Variables
    {
        get => _variables;
        // ⭐ The TRAILING segment — everything after what came in under the WorkingState name.
        set => _variables.ReplaceSegment(
                   _leadingStateCount, Math.Max(0, _variables.Count - _leadingStateCount), value);
    }

    public List<Guid>? VariableOrder { get; set; }
    public List<EventDispatcherDecl> EventDispatchers { get; set; } = new();
    public List<CustomEventDecl> CustomEvents { get; set; } = new();

    /// <summary>
    /// ⭐⭐ <c>CE-2031</c> — the ONE resolution of a custom-event reference (<c>CallCustomEventNode.EventId</c>), in either
    /// accepted form: its GUID first, then an ordinal <see cref="CustomEventDecl.Name"/> (hand-authored assets). ⛔ The rule was
    /// written five times — <c>Stage5_Schedule.FindCustomEventIndex</c> (the authority), <c>Stage0_Rehydrate</c>,
    /// <c>NodePinSchema</c> (both "Mirrors…"), <c>BlueprintCommandSink</c>, <c>CallCustomEventNodeDrawer</c> (which skipped the
    /// name fallback for a GUID-shaped id) — and BP-69 was a projection honouring only one form.
    /// </summary>
    public CustomEventDecl? FindCustomEvent(string? eventId)
    {
        int i = IndexOfCustomEvent(eventId);
        return i < 0 ? null : CustomEvents[i];
    }

    /// <summary>The index of <see cref="FindCustomEvent"/>'s answer in <see cref="CustomEvents"/>, or -1.</summary>
    public int IndexOfCustomEvent(string? eventId)
    {
        if (string.IsNullOrWhiteSpace(eventId)) return -1;
        if (Guid.TryParse(eventId, out var guid))
            for (int i = 0; i < CustomEvents.Count; i++)
                if (CustomEvents[i].Id == guid) return i;
        for (int i = 0; i < CustomEvents.Count; i++)
            if (string.Equals(CustomEvents[i].Name, eventId, StringComparison.Ordinal)) return i;
        return -1;
    }
    public List<Guid> CallablePeers { get; set; } = new();

    // Common:
    public List<Graph> Graphs { get; set; } = new();
    public AssetMetadata EditorMetadata { get; set; } = new();

    /// <summary>
    /// <b>U-9 / D1 — the declarations as one tagged sequence. ⭐ U-12: now the STORE, not a projection.</b>
    ///
    /// <para>
    /// ⭐⭐ <b>The direction reversed at <c>U-12</c>, and the doc says so because the reversal is the
    /// point.</b> Under <c>U-9</c> the three lists were storage and this was a view over them; since
    /// the store flip <see cref="DeclarationStore"/> is the storage and the three are windows over it.
    /// ⚠ <b>Every caller sees the same behaviour either way</b> — which is precisely why <c>U-9</c>
    /// could be built inverse and paid for later.
    /// </para>
    ///
    /// <para>
    /// ⛔ <b>The tag must not reach JSON</b> — if it did, <c>U-10</c> would lose its own revert — so the
    /// property is <c>[JsonIgnore]</c>d and <c>PersistenceShapeTests.TheTagIsNotSerializable</c> asserts
    /// the attribute is still there. ⭐ Since the flip the store is <c>internal</c> as well, so the tag
    /// is now invisible to the serializer <b>twice over</b>: by attribute and by accessibility.
    /// </para>
    ///
    /// <para>
    /// ⚠ Allocates a thin view per access; it holds no state, so equality and identity live on the
    /// backing declarations rather than on the view.
    /// </para>
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public DeclarationList Declarations => new(this);
}

/// <summary>
/// Mirror of <c>Fdp.Toolkit.Blueprints.BlueprintDispatchKind</c>.
/// </summary>
/// ⭐ <c>Behavior</c> (<c>CE-446</c>, <c>Q77</c> §5.6): a behaviour implemented by a blueprint — the Instance body (full node
/// set, latent cursor) plus a status: its Tick returns <c>Success</c>/<c>Failure</c> to finish, <c>Running</c> otherwise.
public enum BlueprintDispatchKind { Library, AiPrimitive, Instance, Behavior }

/// <summary>
/// Authoring hint for which blackboard tier an Instance blueprint should use.
/// ⛔⛔ <b>APPEND new members, never insert</b> — this is serialised into <c>.bp.json</c> as
/// <c>TierHint</c>, so the ordinals reach assets on disk. ⭐ <c>Force256</c> is therefore LAST even
/// though 256 is the smallest tier (<c>O3b</c> / task <c>B4</c>, 2026-09-20).
/// </summary>
public enum BlackboardTierHint { Auto, Force1024, Force4096, Force16384, Force256 }

/// <summary>
/// ⭐⭐ <c>CE-428</c> — what a behaviour resolver asset refines: the behaviour (by registry NAME, <c>R-154</c>)
/// and the block type the injected <c>ref block</c> takes. 📄 <c>Q76</c> §12.20. ⭐ <c>CE-443</c>: the AUTHORED type is no
/// longer named here — it is the asset's own <c>Params</c>, from its declared Parameters (<c>DESIGN_Parameter_Model</c> §P.7).
/// </summary>
public sealed class ResolverSubjectDecl
{
    /// <summary>The behaviour this resolver serves — its registry name.</summary>
    public string BehaviorName { get; set; } = "";
    /// <summary>FQN of the behaviour's block (<c>{Asset}_Block</c>).</summary>
    public string BlockTypeId { get; set; } = "";
    /// <summary>
    /// Names of the declared Variables that live in the block's <c>St</c> half; every other Variable is a
    /// field of <c>In</c>. ⭐ The block's two halves, stated rather than inferred.
    /// </summary>
    public List<string> StateVariables { get; set; } = new();
}

public sealed class AiPrimitiveDecl
{
    public AiPrimitiveIntent Intent { get; set; }
    public List<AiPrimitiveHosting> Hostings { get; set; } = new();
}

public enum AiPrimitiveIntent { Action, Condition }

public enum AiPrimitiveHosting
{
    BTreeAction,
    BTreeCondition,
    HsmAction,
    HsmGuard,
    BlueprintCall,
}
