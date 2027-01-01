using CycloneDDS.Runtime;

namespace Hrot.Gameplay;   // ⭐ kept (CE-3943): the class moved assemblies, its name did not

/// <summary>
/// ⭐ DESIGN_Player_Join.md §9 (S1-a) — the gameplay wire of ONE node: a LAZY <see cref="DdsReader{T}"/> / <see cref="DdsWriter{T}"/> per topic over the
/// node's participant. ⛔ Nothing is created until first use, and the systems that use it are gated by the <c>gameplay.deploy-server</c> feature, so a node
/// with the pack composed and the feature OFF puts NO gameplay topic on the bus (the <c>TrafficMirrorSystem</c> precedent). A null participant (the
/// networkless editor) ⇒ every accessor returns null: a no-op. Main thread only.
/// </summary>
[Fdp.Core.NotState("the node's lazy gameplay transport endpoints (DDS readers / writers per topic)")]
public sealed class GameplayWire : IGameplayWire, IDisposable
{
    private readonly DdsParticipant? _participant;
    private DdsReader<DeployRequestTopic>? _requests;
    private DdsWriter<DeployStatusTopic>? _status;
    private DdsReader<PlayerSlotTopic>? _slotReader;
    private DdsWriter<PlayerSlotTopic>? _slotWriter;
    private DdsWriter<DeployOfferTopic>? _offers;
    // ⭐ the PLAYER's ends of the same topics (S1 part B)
    private DdsWriter<DeployRequestTopic>? _requestWriter;
    private DdsReader<DeployStatusTopic>? _statusReader;
    private DdsReader<DeployOfferTopic>? _offerReader;

    public GameplayWire(DdsParticipant? participant) => _participant = participant;

    // ⭐ S12-2 — the IGameplayWire view: thin adapters over the lazy DDS ends (an accessor still creates the end on first use, as before; cached so asking costs nothing)
    private DdsIn<DeployRequestTopic, DeployRequestMessage>? _inRequests;   private DdsOut<DeployStatusTopic, DeployStatusMessage>? _outStatus;   private DdsOut<DeployOfferTopic, DeployOfferMessage>? _outOffers;   private DdsOut<PlayerSlotTopic, PlayerSlotMessage>? _outSlot;
    private DdsOut<DeployRequestTopic, DeployRequestMessage>? _outRequest;  private DdsIn<DeployStatusTopic, DeployStatusMessage>? _inStatus;     private DdsIn<DeployOfferTopic, DeployOfferMessage>? _inOffers;     private DdsIn<PlayerSlotTopic, PlayerSlotMessage>? _inSlot;
    IGameplayIn<DeployRequestMessage>? IGameplayWire.Requests => Requests is { } r ? _inRequests ??= new DdsIn<DeployRequestTopic, DeployRequestMessage>(r, GameplayWireConvert.ToMessage) : null;
    IGameplayOut<DeployStatusMessage>? IGameplayWire.Status => Status is { } w ? _outStatus ??= new DdsOut<DeployStatusTopic, DeployStatusMessage>(w, GameplayWireConvert.ToTopic) : null;
    IGameplayOut<DeployOfferMessage>? IGameplayWire.Offers => Offers is { } w ? _outOffers ??= new DdsOut<DeployOfferTopic, DeployOfferMessage>(w, GameplayWireConvert.ToTopic) : null;
    IGameplayOut<PlayerSlotMessage>? IGameplayWire.SlotWriter => SlotWriter is { } w ? _outSlot ??= new DdsOut<PlayerSlotTopic, PlayerSlotMessage>(w, GameplayWireConvert.ToTopic) : null;
    IGameplayOut<DeployRequestMessage>? IGameplayWire.RequestWriter => RequestWriter is { } w ? _outRequest ??= new DdsOut<DeployRequestTopic, DeployRequestMessage>(w, GameplayWireConvert.ToTopic) : null;
    IGameplayIn<DeployStatusMessage>? IGameplayWire.StatusReader => StatusReader is { } r ? _inStatus ??= new DdsIn<DeployStatusTopic, DeployStatusMessage>(r, GameplayWireConvert.ToMessage) : null;
    IGameplayIn<DeployOfferMessage>? IGameplayWire.OfferReader => OfferReader is { } r ? _inOffers ??= new DdsIn<DeployOfferTopic, DeployOfferMessage>(r, GameplayWireConvert.ToMessage) : null;
    IGameplayIn<PlayerSlotMessage>? IGameplayWire.SlotReader => SlotReader is { } r ? _inSlot ??= new DdsIn<PlayerSlotTopic, PlayerSlotMessage>(r, GameplayWireConvert.ToMessage) : null;

    /// <summary>True when there is a participant to put topics on.</summary>
    public bool HasParticipant => _participant is not null;

    public DdsReader<DeployRequestTopic>? Requests => _participant is null ? null : _requests ??= new DdsReader<DeployRequestTopic>(_participant);
    public DdsWriter<DeployStatusTopic>? Status => _participant is null ? null : _status ??= new DdsWriter<DeployStatusTopic>(_participant);
    public DdsReader<PlayerSlotTopic>? SlotReader => _participant is null ? null : _slotReader ??= new DdsReader<PlayerSlotTopic>(_participant);
    public DdsWriter<PlayerSlotTopic>? SlotWriter => _participant is null ? null : _slotWriter ??= new DdsWriter<PlayerSlotTopic>(_participant);
    public DdsWriter<DeployOfferTopic>? Offers => _participant is null ? null : _offers ??= new DdsWriter<DeployOfferTopic>(_participant);

    /// <summary>The Player's request writer — created by the first request, so a Player that never deploys (no server) never has one.</summary>
    public DdsWriter<DeployRequestTopic>? RequestWriter => _participant is null ? null : _requestWriter ??= new DdsWriter<DeployRequestTopic>(_participant);
    public DdsReader<DeployStatusTopic>? StatusReader => _participant is null ? null : _statusReader ??= new DdsReader<DeployStatusTopic>(_participant);
    public DdsReader<DeployOfferTopic>? OfferReader => _participant is null ? null : _offerReader ??= new DdsReader<DeployOfferTopic>(_participant);

    // ⭐ The rail's evidence: what was actually created.
    public bool RequestWriterCreated => _requestWriter is not null;
    public bool StatusReaderCreated => _statusReader is not null;
    public bool OfferReaderCreated => _offerReader is not null;
    public bool RequestsCreated => _requests is not null;
    public bool StatusCreated => _status is not null;
    public bool SlotReaderCreated => _slotReader is not null;
    public bool SlotWriterCreated => _slotWriter is not null;
    public bool OffersCreated => _offers is not null;

    /// <summary>How many gameplay readers/writers exist (0 until first use).</summary>
    public int CreatedCount => (RequestsCreated ? 1 : 0) + (StatusCreated ? 1 : 0) + (SlotReaderCreated ? 1 : 0) + (SlotWriterCreated ? 1 : 0) + (OffersCreated ? 1 : 0)
        + (RequestWriterCreated ? 1 : 0) + (StatusReaderCreated ? 1 : 0) + (OfferReaderCreated ? 1 : 0);

    public void Dispose()
    {
        _requests?.Dispose(); _status?.Dispose(); _slotReader?.Dispose(); _slotWriter?.Dispose(); _offers?.Dispose();
        _requestWriter?.Dispose(); _statusReader?.Dispose(); _offerReader?.Dispose();
        _requestWriter = null; _statusReader = null; _offerReader = null;
        _requests = null; _status = null; _slotReader = null; _slotWriter = null; _offers = null;
        _inRequests = null; _outStatus = null; _outOffers = null; _outSlot = null; _outRequest = null; _inStatus = null; _inOffers = null; _inSlot = null;
    }
}

/// <summary>⭐ S12-2 — a DDS reader as an <see cref="IGameplayIn{T}"/>: a valid sample is alive; an instance that ended (disposed, or its writer gone) is a not-alive sample whose <c>Data</c> is the KEY, decoded with <c>DdsTypeSupport.FromNative</c> (the one shape the four read loops share).</summary>
internal delegate TTo WireConvert<TFrom, TTo>(in TFrom from);

/// <summary>⭐ CE-3943 — one DDS reading end as an engine end: each sample's topic is converted to its message (a field copy; the strings and lists are
/// handed over, not copied, so no allocation beyond what the DDS read already made).</summary>
internal sealed class DdsIn<TTopic, TMsg> : IGameplayIn<TMsg> where TTopic : struct
{
    private readonly DdsReader<TTopic> _reader;
    private readonly WireConvert<TTopic, TMsg> _convert;
    public DdsIn(DdsReader<TTopic> reader, WireConvert<TTopic, TMsg> convert) { _reader = reader; _convert = convert; }

    public int TakeInto(List<GameplaySample<TMsg>> into)
    {
        int before = into.Count;
        using var loan = _reader.Take();
        foreach (var s in loan)
        {
            if (s.IsValid) { var data = s.Data; into.Add(new GameplaySample<TMsg>(_convert(in data), true)); }
            else if (s.Info.InstanceState != DdsInstanceState.Alive) { var key = DdsTypeSupport.FromNative<TTopic>(s.NativePtr); into.Add(new GameplaySample<TMsg>(_convert(in key), false)); }
        }
        return into.Count - before;
    }
}

/// <summary>⭐ CE-3943 — one DDS writing end as an engine end: each message is converted to its topic, then written.</summary>
internal sealed class DdsOut<TTopic, TMsg> : IGameplayOut<TMsg> where TTopic : struct
{
    private readonly DdsWriter<TTopic> _writer;
    private readonly WireConvert<TMsg, TTopic> _convert;
    public DdsOut(DdsWriter<TTopic> writer, WireConvert<TMsg, TTopic> convert) { _writer = writer; _convert = convert; }
    public void Write(in TMsg value) => _writer.Write(_convert(in value));
    public void DisposeInstance(in TMsg key) => _writer.DisposeInstance(_convert(in key));
}
