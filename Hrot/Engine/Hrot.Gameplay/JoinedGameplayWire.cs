namespace Hrot.Gameplay;

/// <summary>
/// ⭐ CE-4815 C-2b (§19a.6 CF-4 / RV-5) — a SERVER <see cref="IGameplayWire"/> over BOTH transports of one node: the cluster's DDS wire and the node's in-process <see cref="LocalGameplayHub"/> server end. A brain node that hosts
/// the deploy server AND a station of its own (self-training, controlled from the brain node) needs both: remote players reach it over DDS, its own <see cref="LocalSeat"/> reaches it through the hub — one server, one election, no
/// second transport path for the node's own seat. <see cref="Requests"/> and <see cref="SlotReader"/> read both; <see cref="Status"/>, <see cref="Offers"/> and <see cref="SlotWriter"/> write to both. The player ends are null (a server
/// has none). Either side may be absent (a node with no DDS participant has no DDS end): the joined end then is the other one alone.
/// </summary>
public sealed class JoinedGameplayWire : IGameplayWire
{
    private readonly IGameplayWire _dds, _local;

    public JoinedGameplayWire(IGameplayWire dds, IGameplayWire local)
    {
        _dds = dds ?? throw new ArgumentNullException(nameof(dds)); _local = local ?? throw new ArgumentNullException(nameof(local));
    }

    /// <summary>The DDS side (a rail reads what was created on it).</summary>
    public IGameplayWire Dds => _dds;
    /// <summary>The in-process hub side.</summary>
    public IGameplayWire Local => _local;

    // the ends are looked up per use (the DDS wire creates its ends lazily and only when a participant exists), then cached by JoinedIn / JoinedOut's own lazy fields
    private JoinedIn<DeployRequestMessage>? _rq; private JoinedOut<DeployStatusMessage>? _st; private JoinedOut<DeployOfferMessage>? _of; private JoinedOut<PlayerSlotMessage>? _sw; private JoinedIn<PlayerSlotMessage>? _sr;
    public IGameplayIn<DeployRequestMessage>? Requests => _rq ??= JoinedIn<DeployRequestMessage>.Of(_dds.Requests, _local.Requests);
    public IGameplayOut<DeployStatusMessage>? Status => _st ??= JoinedOut<DeployStatusMessage>.Of(_dds.Status, _local.Status);
    public IGameplayOut<DeployOfferMessage>? Offers => _of ??= JoinedOut<DeployOfferMessage>.Of(_dds.Offers, _local.Offers);
    public IGameplayOut<PlayerSlotMessage>? SlotWriter => _sw ??= JoinedOut<PlayerSlotMessage>.Of(_dds.SlotWriter, _local.SlotWriter);
    public IGameplayIn<PlayerSlotMessage>? SlotReader => _sr ??= JoinedIn<PlayerSlotMessage>.Of(_dds.SlotReader, _local.SlotReader);

    // the player's ends: none on a server
    public IGameplayOut<DeployRequestMessage>? RequestWriter => null;
    public IGameplayIn<DeployStatusMessage>? StatusReader => null;
    public IGameplayIn<DeployOfferMessage>? OfferReader => null;

    private sealed class JoinedIn<T> : IGameplayIn<T>
    {
        private readonly IGameplayIn<T>[] _ends;
        private JoinedIn(IGameplayIn<T>[] ends) => _ends = ends;
        public static JoinedIn<T>? Of(IGameplayIn<T>? a, IGameplayIn<T>? b)
            => a is null && b is null ? null : new JoinedIn<T>(a is null ? new[] { b! } : b is null ? new[] { a } : new[] { a, b });
        public int TakeInto(List<GameplaySample<T>> into) { int n = 0; for (int i = 0; i < _ends.Length; i++) n += _ends[i].TakeInto(into); return n; }
    }

    private sealed class JoinedOut<T> : IGameplayOut<T>
    {
        private readonly IGameplayOut<T>[] _ends;
        private JoinedOut(IGameplayOut<T>[] ends) => _ends = ends;
        public static JoinedOut<T>? Of(IGameplayOut<T>? a, IGameplayOut<T>? b)
            => a is null && b is null ? null : new JoinedOut<T>(a is null ? new[] { b! } : b is null ? new[] { a } : new[] { a, b });
        public void Write(in T value) { for (int i = 0; i < _ends.Length; i++) _ends[i].Write(in value); }
        public void DisposeInstance(in T key) { for (int i = 0; i < _ends.Length; i++) _ends[i].DisposeInstance(in key); }
    }
}
