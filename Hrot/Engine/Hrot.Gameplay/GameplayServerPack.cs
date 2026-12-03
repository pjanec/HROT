using Hrot.Common.Infrastructure;

namespace Hrot.Gameplay;

/// <summary>
/// ⭐ Player Join D-2 / §7c (R-4115) — the gameplay SERVER as ONE node capability, composed by default on the Brain node (<c>CgfNodeBootstrapper</c>, beside
/// <c>TrafficPack.Mirroring()</c>) — not in the orchestrator (R-4102). It declares the feature <see cref="GameplayFeatures.DeployServerId"/> (ON) and adds, in the
/// Input phase, <see cref="DeployProcessorSystem"/> and the player-slot reader; both are gated by that feature, and the lazy <see cref="GameplayWire"/> creates a
/// topic only when one of them first runs — so a node with the feature OFF has no gameplay topic on the bus.
/// </summary>
public sealed class GameplayServerPack : INodeCapability
{
    /// <summary>The capability key.</summary>
    public const string CapabilityKey = "gameplay.server";

    private readonly Func<HrotNodeContext, DeployServerElection?>? _election;
    private readonly Func<Hrot.Common.EntityCreation.EntityCreation?>? _creation;
    private readonly bool _local, _joined;
    private readonly TrainingGate? _training;
    /// <summary>⭐ CE-4761 part 2 — the training gate this pack was built with (null = none: trainee requests are refused); a host rail asserts on it.</summary>
    public TrainingGate? Training => _training;

    /// <param name="creation">⭐ S2 — the node's entity-creation pack (the bootstrapper's <c>EntityCreation</c>, resolved LAZILY: it is built after the capabilities resolve), through which a role's man is spawned; null ⇒ role requests are refused.</param>
    /// <param name="election">Reads the cluster cache of the node being composed (null ⇒ no election: this node always serves). The host passes it because this assembly does not reference the NED network layer.</param>
    /// <param name="local">⭐ CE-11027 S12-4 (Q114 B) — true: the server speaks over the node's IN-PROCESS hub (<see cref="LocalGameplayHub.Of"/>, its server end) instead of DDS — the editor, which is networkless and serves alone (so no election).</param>
    /// <param name="joined">⭐ CE-4815 C-2b (CF-4 / RV-5) — true: the server speaks over BOTH the DDS wire and the node's in-process hub (<see cref="JoinedGameplayWire"/>): remote players over DDS, the node's own station seat through the hub — a brain node that hosts self-training. Mutually exclusive with <paramref name="local"/>.</param>
    /// <param name="training">⭐ CE-4732 — the training gate a trainee request is checked against (the host that owns a training service passes it); null ⇒ trainee requests are refused <c>NoCheckIn</c>.</param>
    public GameplayServerPack(Func<HrotNodeContext, DeployServerElection?>? election = null, Func<Hrot.Common.EntityCreation.EntityCreation?>? creation = null, bool local = false,
                              TrainingGate? training = null, bool joined = false)
    {
        if (local && joined) throw new ArgumentException("a pack is local (hub only) or joined (DDS + hub), not both");
        _joined = joined;
        _training = training;
        _election = election;
        _creation = creation;
        _local = local;
    }

    public string Key => CapabilityKey;

    public IReadOnlyList<string> Needs { get; } = Array.Empty<string>();

    public IReadOnlyList<FeatureDeclaration> Features { get; } = new[] { GameplayFeatures.DeployServer };

    /// <summary>The wire the server speaks over (null before <see cref="PopulateSystems"/>): the DDS wire, or the hub's server end.</summary>
    public IGameplayWire? WireEnd { get; private set; }

    /// <summary>The DDS wire (null before <see cref="PopulateSystems"/>, and on a local pack) — the rails read what was created.</summary>
    public GameplayWire? Wire => WireEnd as GameplayWire ?? (WireEnd as JoinedGameplayWire)?.Dds as GameplayWire;

    public DeployProcessorSystem? Processor { get; private set; }

    /// <summary>
    /// The composition proper, from the pieces a node context holds — ⭐ the one place the pack's systems are built, which a host rail can also drive without a whole node.
    /// </summary>
    public void Compose(CycloneDDS.Runtime.DdsParticipant? participant, Fdp.Toolkit.Replication.Services.NetworkEntityMap entityMap, int nodeId,
                        DeployServerElection? election, List<Fdp.ModuleHost.Abstractions.IEcsModuleSystem> input,
                        DeployProcessorSystem.RoleSpawner? spawner = null, Random? rng = null, DeployProcessorSystem.NetIdAllocator? allocateNetId = null)
        => Compose(new GameplayWire(participant), entityMap, nodeId, election, input, spawner, rng, allocateNetId);

    /// <summary>
    /// ⭐ CE-11027 S12-4 — the SAME composition over any <see cref="IGameplayWire"/> (the editor passes its hub's server end): ONE body, two entry points.
    /// <paramref name="rng"/> null ⇒ the processor seeds its spawn choice from the run seed (<c>DeployProcessorSystem.SeededFromRun</c>).
    /// </summary>
    public void Compose(IGameplayWire wire, Fdp.Toolkit.Replication.Services.NetworkEntityMap entityMap, int nodeId,
                        DeployServerElection? election, List<Fdp.ModuleHost.Abstractions.IEcsModuleSystem> input,
                        DeployProcessorSystem.RoleSpawner? spawner = null, Random? rng = null, DeployProcessorSystem.NetIdAllocator? allocateNetId = null)
    {
        if (WireEnd is not null) throw new InvalidOperationException("GameplayServerPack is composed once per node.");
        WireEnd = wire ?? throw new ArgumentNullException(nameof(wire));
        Processor = new DeployProcessorSystem(wire, entityMap, nodeId, election, spawner: spawner, rng: rng, training: _training, allocateNetId: allocateNetId);   // ⭐ CE-4732 — the host's training gate
        input.Add(Processor);
        input.Add(new ServerPlayerSlotReaderSystem(wire));
    }

    public void PopulateSystems(HrotNodeContext context,
                                List<Fdp.ModuleHost.Abstractions.IEcsModuleSystem> input,
                                List<Fdp.ModuleHost.Abstractions.IEcsModuleSystem> simulation,
                                List<Fdp.ModuleHost.Abstractions.IEcsModuleSystem> postSimulation)
    {
        // ⚠ A null context is the SHAPE probe several host rails make; every production host passes its context (TrafficPack's rule).
        if (context is null) return;
        // ⭐ CE-11027 S12-4 — a local pack (the editor) serves over the node's ONE hub, found by its world: the gateway's seats reach the same hub through LocalGameplayHub.Of.
        if (_joined) Compose(new JoinedGameplayWire(new GameplayWire(context.Participant), LocalGameplayHub.Of(context.World).ServerEnd()), context.EntityMap, context.NodeId.Value, _election?.Invoke(context), input, SpawnerOf(_creation), allocateNetId: AllocatorOf(_creation));
        else if (_local) Compose(LocalGameplayHub.Of(context.World).ServerEnd(), context.EntityMap, context.NodeId.Value, _election?.Invoke(context), input, SpawnerOf(_creation), allocateNetId: AllocatorOf(_creation));
        else Compose(context.Participant, context.EntityMap, context.NodeId.Value, _election?.Invoke(context), input, SpawnerOf(_creation), allocateNetId: AllocatorOf(_creation));
    }

    /// <summary>⭐ CE-4737 — the node's network-id allocator over the creation pack (0 until the pack is there): what a LINKED device's peer is named by before it is spawned.</summary>
    public static DeployProcessorSystem.NetIdAllocator? AllocatorOf(Func<Hrot.Common.EntityCreation.EntityCreation?>? creation)
        => creation is null ? null : () => creation()?.AllocateNetworkId() ?? 0;

    /// <summary>The spawner over the node's creation pack: one man, owned by THIS node (the Brain that runs the server), his network id
    /// PRE-ALLOCATED so the server knows him from the start (⭐ CE-4266 — the load phase's and traffic's way; nothing about the request stays on
    /// him); 0 when the pack is not there (yet).</summary>
    public static DeployProcessorSystem.RoleSpawner? SpawnerOf(Func<Hrot.Common.EntityCreation.EntityCreation?>? creation)
        => creation is null ? null : (tkb, at, comps, preAllocated) =>
        {
            var c = creation();
            if (c is null) return 0;
            int netId = preAllocated != 0 ? preAllocated : c.AllocateNetworkId();   // ⭐ CE-4737 — a linked device's id was allocated by the server, so its peer could name it
            var components = new List<object>(comps.Count + 1);
            for (int i = 0; i < comps.Count; i++) components.Add(comps[i]);
            components.Add(at);
            c.Publish(new Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest
            {
                RequestId             = Guid.NewGuid(),
                OwnerAppInstanceId    = c.NodeId,
                TkbType               = (Fdp.Core.TkbTypeId)(tkb),
                InitialComponents     = components,
                InitType              = Fdp.Toolkit.Replication.ReliableInitType.AllPeers,   // RequestEntityCreation's default
                PreAllocatedNetworkId = netId,
            });
            return netId;
        };
}
