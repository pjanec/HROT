using System;
using System.Collections.Generic;
using Fdp.Core;

namespace Fdp.Toolkit.NetworkSpawning.Events;

/// <summary>
/// ⭐⭐⭐ THE entity-creation REQUEST — the one intent every author and the wire share (<c>CE-3228</c>, docs/DESIGN_Entity_Creation_Unification.md §3.4d).
/// A local author PUBLISHES it on the FDP bus (<c>repo.Bus.PublishManaged(request)</c>); a request from another node arrives on the wire tier
/// as the same type. <c>CreateEntityRequestSystem</c> routes it (<see cref="OwnerAppInstanceId"/>: 0 = the system picks — the default processor,
/// then the role-group grants; ≥ 1 = that node), allocates the id, ACKs, grants and orders the spawn.
/// <para>🔒 User, <c>2026-10-17</c>: <i>"whoever wants to create an entity simply puts a request in the form of FDP bus event, and some system
/// will create the entity based on that."</i> Moved here from <c>Hrot.Core.Network</c> (unchanged) so FDP code can publish it.</para>
/// <para>⛔ <see cref="DataPolicy.NoReplay"/>: an intent is never replayed — the entity it made replays through its components.</para>
/// </summary>
[DataPolicy(DataPolicy.NoReplay)]
public sealed class EntityCreationRequest
{
    /// <summary>Unique request identifier used for two-phase ACK tracking.</summary>
    public Guid RequestId { get; init; }

    /// <summary>AppInstanceId of the requesting node (0 = broadcast).</summary>
    public int OwnerAppInstanceId { get; init; }

    /// <summary>TKB entity type code extracted from the EntityMaster descriptor.</summary>
    public TkbTypeId TkbType { get; init; }

    /// <summary>Packed DIS entity type discriminator.</summary>
    public ulong DisType { get; init; }

    /// <summary>
    /// JSON attribute overrides forwarded verbatim from the wire message.
    /// Processed by <c>JsonAttributeCompiler</c> inside <c>CreateEntityRequestSystem</c>.
    /// </summary>
    public string? InitialAttributesJson { get; init; }

    /// <summary>
    /// Optional pre-converted ECS component instances extracted from the wire
    /// <c>InitialDescriptors</c> by the protocol adapter layer.  These are applied
    /// alongside <see cref="InitialAttributesJson"/> when the entity is spawned.
    /// Examples: <c>EditablePolyline</c> from <c>dtMapVisualOverlay</c>,
    /// <c>RoutePlan</c> from <c>dtMapRoute</c>.
    /// </summary>
    public List<object>? InitialComponents { get => _initialComponents; init => _initialComponents = value; }
    private List<object>? _initialComponents;

    /// <summary>⭐ N-9 (CE-4471) — this request with OTHER initial components: a member-wise copy, never a change of this one. A request held by a
    /// managed component (a macro's parked children) is shared by every shallow copy of that component (a snapshot, the presentation world),
    /// so a caller that must change a parked request's components builds a new one through here. ⭐ The ONE copy of the request's fields.</summary>
    public EntityCreationRequest WithInitialComponents(List<object>? components)
    {
        var copy = (EntityCreationRequest)MemberwiseClone();
        copy._initialComponents = components;
        return copy;
    }

    /// <summary>
    /// When non-zero, <c>Hrot.Common.Systems.CreateEntityRequestSystem</c> uses
    /// this value directly as the entity's network ID and skips
    /// <c>INetworkIdAllocator.AllocateId()</c>. Set by <c>StagingEntityExtractor</c> during scenario load, and by any
    /// author that fixes its id (a traffic conversion, terrain objects, a test hook). ⛔ It does NOT say "scenario load" —
    /// that is <see cref="IsScenarioLoad"/> (<c>CE-3324</c>).
    /// </summary>
    public int PreAllocatedNetworkId { get; init; } = 0;

    /// <summary>
    /// Optional per-child component overrides keyed by
    /// <see cref="Fdp.Interfaces.ChildBlueprintDefinition.InstanceId"/>.
    /// Each entry supplies a pre-allocated network ID for the child and a list
    /// of additional ECS components to merge into its initial component set.
    /// When <c>null</c>, all children use the normal <c>AllocateId()</c> path.
    /// </summary>
    public IReadOnlyDictionary<int, (int PreAllocatedId, IReadOnlyList<object> Components)>?
        ChildComponentOverrides { get; init; } = null;

    /// <summary>
    /// ⭐⭐ <c>CE-143</c> — <b>whether the creator WAITS for peers to ACK before the entity goes
    /// <c>Active</c>.</b>
    ///
    /// <para>📌 <c>CreateEntityRequestSystem</c> hardcoded <c>ReliableInitType.AllPeers</c> at BOTH its
    /// publish sites, and this request carried no way to say otherwise. ⇒ an IG tactical drawing created
    /// through a self-targeted request was held in <c>Constructing</c> until every expected peer
    /// returned a <c>ConstructionAck</c> — pointless latency for a single-owner presentation entity,
    /// and a stall if a peer is absent or slow.</para>
    ///
    /// <para>⛔ <b>This is a SEPARATE axis from <see cref="OwnerAppInstanceId"/>, and they must not be
    /// conflated</b> (<c>Architect_Question_65</c> §5.5): the owner decides <i>who runs genesis</i>;
    /// this decides <i>whether the creator waits</i>. *"I own this"* does not imply *"nobody needs to
    /// ACK it"* — a node can locally own something genuinely simulated.</para>
    ///
    /// <para>⭐ <b>Defaults to <see cref="ReliableInitType.AllPeers"/>, which is exactly what the two
    /// hardcoded sites did</b>, so every existing caller behaves identically — acceptance ⑥'s
    /// byte-identical default holds.</para>
    /// </summary>
    public Fdp.Toolkit.Replication.ReliableInitType InitType { get; init; }
        = Fdp.Toolkit.Replication.ReliableInitType.AllPeers;

    /// <summary>
    /// ⭐ <c>CE-515</c> ③ — the creator's reliable-init abort timeout (<c>CE-292</c>), carried to the spawn order
    /// beside <see cref="InitType"/>. <c>null</c> ⇒ the gateway default, which is what every caller got before.
    /// ⚠ Applies where the CREATOR spawns: it is not on the wire request, so a request forwarded to another node
    /// uses that node's default.
    /// </summary>
    public TimeSpan? ReliableInitTimeout { get; init; }

    /// <summary>
    /// ⭐⭐⭐ <b><c>D2</c> — whether this entity is a THROWAWAY that must never reach a saved scenario.</b>
    ///
    /// <para>🔒 <b>The ruling (user, <c>2026-09-02</c>, <c>R-140</c>):</b> a passive node such as an IG
    /// creates only temporary entities — <i>"if IG crashes, its entities are gone, but no one cares, they
    /// were temporary anyway"</i>. 📄 <c>docs/DESIGN_Node_Roles_And_Policies.md</c> §5, §7.3.</para>
    ///
    /// <para>📐 <b>Why the flag is needed even though IG never saves.</b> IG genuinely does not answer the
    /// cluster-wide save — it registers no <c>SerializeLocal</c> handler. ⛔ But an entity it creates
    /// <b>replicates into every peer's world</b>, including the nodes that DO save, and
    /// <c>ScenarioSerializer.CollectSaveableEntities</c> writes every live entity except those bearing
    /// <see cref="Fdp.Toolkit.Scenario.ScenarioIgnoreTag"/>. ⇒ without this, an operator's sketch is
    /// saved by CGF — indistinguishable in the file from a real unit, since ownership is stripped at save
    /// time.</para>
    ///
    /// <para>⭐⭐ <b>The mechanism already existed and had ZERO production writers.</b>
    /// <c>ScenarioIgnoreTag</c> is a per-<i>entity</i> filter (unlike <c>DataPolicy.NoScenario</c>, which is
    /// per component <i>type</i>) and is itself <c>NoScenario</c>, so it never round-trips. This flag is only
    /// the CARRIER that lets it be stamped; no save-side machinery changes.</para>
    ///
    /// <para>⛔ <b>Why the REQUEST carries it rather than the receiver deriving it from the owner's
    /// role:</b> once the originating node disconnects, a receiver can no longer resolve that role and the
    /// sketch would <b>silently become permanent</b>. The author knows; the roster may not. Every receiver
    /// therefore derives the tag locally at spawn, so nothing depends on the tag replicating or on the
    /// author still being alive.</para>
    ///
    /// <para>⭐ <b>Defaults to <c>false</c></b> — every existing caller, and every scenario load, behaves
    /// identically. This is a SEPARATE axis from both <see cref="OwnerAppInstanceId"/> and
    /// <see cref="InitType"/>: owning something does not make it temporary, and a temporary entity may
    /// still legitimately want peers to ACK it.</para>
    /// </summary>
    public bool IsTransient { get; init; }

    /// <summary>
    /// ⭐ <c>CE-3324</c> — this request comes from a SCENARIO LOAD (<c>StagingEntityExtractor</c>, the one translator that means
    /// it): the scenario file already holds the template's subordinates as entities of their own, so
    /// <c>CreateEntityRequestSystem</c> spawns a child blueprint only where <see cref="ChildComponentOverrides"/> names it.
    /// <para>⛔ It used to be INFERRED from <see cref="PreAllocatedNetworkId"/> <c>!= 0</c> — and since <c>CE-4024</c> an author's
    /// fixed id crosses the wire, so a runtime request with a fixed id for a type with child blueprints was born without them.
    /// It travels as a bit of the wire request's <c>Flags</c>, like <see cref="IsTransient"/>.</para>
    /// </summary>
    public bool IsScenarioLoad { get; init; }

    /// <summary>
    /// ⭐ <c>CE-4953</c> (DESIGN_Add_Entity_Picker §2k) — the placement asks for a composite WITH ITS MEN: <c>CreateEntityRequestSystem</c>
    /// spawns one man per composition slot (role and fire team attached, laid out around the unit) when the template has a
    /// <c>TkbCompositionDef</c> and no child blueprints, and the request is not a scenario load (the file already holds the men).
    /// Travels as bit 2 of the wire request's <c>Flags</c>, like <see cref="IsScenarioLoad"/>. Default <c>false</c> ⇒ every caller is unchanged.
    /// </summary>
    public bool WithMembers { get; init; }

    /// <summary>
    /// ⭐ <c>CE-1017</c> S2 — the birth-height request (level 0 = ground, +n / −n; on or above the level). <c>null</c> ⇒
    /// <c>Absolute</c>: the sent Z stands, as for every existing caller. Copied by <c>CreateEntityRequestSystem</c> into the
    /// <c>SpawnEntityCommand</c> of the parent AND each TKB child; resolved by <c>NetworkSpawningSystem</c>.
    /// Crosses the wire as <c>CreateEntityRequest.SpawnHeightMode</c> / <c>SpawnLevel</c>.
    /// 📄 docs/DESIGN_Add_Entity_Picker.md §2e.
    /// </summary>
    public Fdp.Toolkit.NetworkSpawning.SpawnHeight? SpawnHeight { get; init; }
}
