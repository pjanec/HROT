using System.Collections.Generic;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Hrot.MuscleCharacter.Animation.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.Animation.Replication.Translators.Descriptors;

/// <summary>
/// Egress translator: publishes <see cref="StanceStatus"/> to DDS (Muscle -> Brain).
/// Dirty trigger: (Phase, CurrentStance, AckVersion).
/// TransitionProgress rides in the payload but does NOT drive the dirty trigger.
/// </summary>
internal sealed class StanceStatusEgressTranslator : INetworkTranslator
{

    /// <summary>⭐ <c>CE-2121</c> — NED's <c>dtStanceStatus</c> (105): the MuscleGround group's descriptor for <see cref="StanceStatus"/>
    /// (<c>NedOwnershipGroupBinding</c>); a rail pins the two equal.</summary>
    public const long DescriptorOrdinal = 105;

    private readonly IAnimDdsWriter<DdsStanceStatus> _writer;
    private readonly NetworkEntityMap _entityMap;
    [Fdp.Core.ProtocolCache("last-published value for egress change detection; empty republishes")]
    private readonly Dictionary<Entity, (StanceTransitionPhase, StanceId, uint, double, byte, byte)> _lastPublished = new();   // ⭐ CE-11014 — a new transition start republishes
    private int _worldEpoch;

    public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<DdsStanceStatus>();
    public TranslatorDirection Direction => TranslatorDirection.Egress;
    public long ReceivedSampleCount { get; private set; }
    public long SentSampleCount { get; private set; }
    internal long DirtyFalsePositiveCount { get; private set; }

    internal StanceStatusEgressTranslator(
        DdsParticipant participant, NetworkEntityMap entityMap)
        : this(new DdsLiveWriter<DdsStanceStatus>(participant), entityMap)
    {
    }

    internal StanceStatusEgressTranslator(
        IAnimDdsWriter<DdsStanceStatus> writer, NetworkEntityMap entityMap)
    {
        _writer = writer ?? throw new ArgumentNullException(nameof(writer));
        _entityMap = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
    }

    public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

    public void ScanAndPublish(ISimulationView view)
    {
        // ⭐ R-3039 S3 — a world replacement (a load, a restore): forget what was published, so every owner republishes (R-3041).
        if (WorldEpoch.Moved(view, ref _worldEpoch)) { _lastPublished.Clear(); }
        var query = view.Query()
            .With<StanceStatus>()
            .With<NetworkIdentity>()
            .Build();

        long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
        foreach (var entity in query)
        {
            // ⭐ CE-2121 — the GROUP that owns the report (MuscleGround), not the entity's primary owner (the CGF) — with the primary
            //   owner the body's stance never left SimHost. ⛔ SUPERSEDED: HasAuthority(entity).
            if (!view.HasAuthority(entity, packedKey)) continue;

            ref readonly var status = ref view.GetComponentRO<StanceStatus>(entity);

            // CRITICAL: TransitionProgress does NOT drive dirty trigger.
            if (_lastPublished.TryGetValue(entity, out var last)
                && last.Item1 == status.Phase
                && last.Item2 == status.CurrentStance
                && last.Item3 == status.AckVersion
                && last.Item4 == status.TransitionStartedAt.Seconds
                && last.Item5 == status.ProneBlocked   // ⭐ CE-3568 — a refused prone republishes
                && last.Item6 == status.Swimming)      // ⭐ CE-13095 — a man going into / out of his depth republishes
            {
                DirtyFalsePositiveCount++;
                continue;
            }

            ref readonly var netId = ref view.GetComponentRO<NetworkIdentity>(entity);

            _writer.Write(new DdsStanceStatus
            {
                EntityId = netId.Value,
                CurrentStance = (byte)status.CurrentStance,
                Phase = (byte)status.Phase,
                ProneBlocked = status.ProneBlocked,   // ⭐ CE-3568
                Swimming = status.Swimming,           // ⭐ CE-13095
                TransitionProgress = status.TransitionProgress,
                AckVersion = status.AckVersion,
                TransitionStartedAt = status.TransitionStartedAt.Seconds,   // ⭐ CE-11014
                FromStance = (byte)status.FromStance,
                TransitionSeconds = status.TransitionSeconds.Seconds,
            });
            SentSampleCount++;
            _lastPublished[entity] = (status.Phase, status.CurrentStance, status.AckVersion, status.TransitionStartedAt.Seconds, status.ProneBlocked, status.Swimming);
        }
    }
}
