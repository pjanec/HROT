using Hrot.NED.Descriptors;
using Hrot.Map.Common.Dds;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Squad.Components;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐ <c>CE-13110</c> (naval §10.10) — publishes a stowed squad's ship (<see cref="StowedAboard"/>, dtStowedAboard 278) from the owner of that descriptor
    /// (the Brain group), on change: the shared state-translator pair the drone HQ link uses. ⚠ A removed component is not carried (CE-13111).
    /// </summary>
    public sealed class EntityStowedAboardEgressTranslator : DroneStateEgressTranslator<EntityStowedAboard, StowedAboard>
    {
        public EntityStowedAboardEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityStowedAboard>(participant) : null) { }
        internal EntityStowedAboardEgressTranslator(IDdsWriter<EntityStowedAboard>? writer)
            : base(writer, EDescriptorType.dtStowedAboard, GlobalComponentIds.StowedAboard, static k => new EntityStowedAboard { EntityId = (int)k }) { }
        protected override EntityStowedAboard ToSample(int netId, in StowedAboard c) => Sample(netId, in c);
        internal static EntityStowedAboard Sample(int netId, in StowedAboard c) => new() { EntityId = netId, ShipNetworkId = c.Ship.Ref.NetworkId };
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>⭐ <c>CE-13110</c> — applies a stowed squad's ship on every node that does not own its <c>dtStowedAboard</c>.</summary>
    public sealed class EntityStowedAboardIngressTranslator : DroneStateIngressTranslator<EntityStowedAboard, StowedAboard>
    {
        public EntityStowedAboardIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtStowedAboard) { }
        protected override int KeyOf(in EntityStowedAboard s) => s.EntityId;
        protected override StowedAboard FromSample(in EntityStowedAboard s, in StowedAboard current) => Component(in s);
        internal static StowedAboard Component(in EntityStowedAboard s) => new() { Ship = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(s.ShipNetworkId)) };
    }
}
