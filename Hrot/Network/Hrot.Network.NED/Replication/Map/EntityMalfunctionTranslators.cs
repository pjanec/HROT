using Hrot.NED.Descriptors;
using Hrot.Map.Common.Dds;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.Replication.Services;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐ CE-2505 (docs/designs/malfunctions/DESIGN_Malfunctions.md §3c, MF-1c) — an entity's malfunction registry (dtMalfunctions 260), published from the node owning its brain
    /// group, keyed by the entity, ON CHANGE (a row starts or ends: a few samples per run) — the CE-2502 on-change base. ⛔ The muscle never reads it (marksmanship §26).
    /// </summary>
    public sealed class EntityMalfunctionsEgressTranslator : DroneStateEgressTranslator<EntityMalfunctions, Malfunctions>
    {
        public EntityMalfunctionsEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityMalfunctions>(participant) : null) { }
        internal EntityMalfunctionsEgressTranslator(IDdsWriter<EntityMalfunctions>? writer)
            : base(writer, EDescriptorType.dtMalfunctions, GlobalComponentIds.Malfunctions, static k => new EntityMalfunctions { EntityId = (int)k }) { }
        protected override EntityMalfunctions ToSample(int netId, in Malfunctions c) => Sample(netId, in c);

        internal static EntityMalfunctions Sample(int netId, in Malfunctions c) => new()
        {
            EntityId = netId, NextRowId = c.NextRowId, Count = c.Count,
            R0 = Row(in c.Rows[0]), R1 = Row(in c.Rows[1]), R2 = Row(in c.Rows[2]), R3 = Row(in c.Rows[3]),
            R4 = Row(in c.Rows[4]), R5 = Row(in c.Rows[5]), R6 = Row(in c.Rows[6]), R7 = Row(in c.Rows[7]),
        };

        private static DdsMalfunctionRow Row(in MalfunctionRow r) => new()
        {
            Kind = r.Kind, RequestSeq = r.RequestSeq, RowId = r.RowId, State = (byte)r.State, EndedBy = (byte)r.EndedBy, Source = (byte)r.Source, Expected = (byte)r.Expected,
            Mistakes = r.Mistakes, Progress = r.Progress, Severity = r.Severity, WithinSeconds = r.WithinSeconds, StartedAt = r.StartedAt, EndsAt = r.EndsAt, EndedAt = r.EndedAt,
        };
    }
}

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>⭐ CE-2510 (drone §13.4, MF-4) — the reactions to an entity's malfunctions (dtMalfunctionReactions 262), from the node owning its brain group, on change.</summary>
    public sealed class EntityMalfunctionReactionsEgressTranslator : DroneStateEgressTranslator<EntityMalfunctionReactions, MalfunctionReactions>
    {
        public EntityMalfunctionReactionsEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityMalfunctionReactions>(participant) : null) { }
        internal EntityMalfunctionReactionsEgressTranslator(IDdsWriter<EntityMalfunctionReactions>? writer)
            : base(writer, EDescriptorType.dtMalfunctionReactions, GlobalComponentIds.MalfunctionReactions, static k => new EntityMalfunctionReactions { EntityId = (int)k }) { }
        protected override EntityMalfunctionReactions ToSample(int netId, in MalfunctionReactions c) => Sample(netId, in c);

        internal static EntityMalfunctionReactions Sample(int netId, in MalfunctionReactions c) => new()
        {
            EntityId = netId,
            R0 = Row(in c.Rows[0]), R1 = Row(in c.Rows[1]), R2 = Row(in c.Rows[2]), R3 = Row(in c.Rows[3]),
            R4 = Row(in c.Rows[4]), R5 = Row(in c.Rows[5]), R6 = Row(in c.Rows[6]), R7 = Row(in c.Rows[7]),
        };

        private static DdsMalfunctionReaction Row(in MalfunctionReaction r) => new()
        {
            RowId = r.RowId, Met = r.Met, Reserved = r.Reserved, Seconds = r.Seconds, ReactedAt = r.ReactedAt, Since = r.Since, AnchorSeq = r.AnchorSeq,
            AnchorX = r.AnchorX, AnchorY = r.AnchorY, Within = r.Within,
        };
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>⭐ CE-2510 — the reactions applied on every other node, whole.</summary>
    public sealed class EntityMalfunctionReactionsIngressTranslator : DroneStateIngressTranslator<EntityMalfunctionReactions, MalfunctionReactions>
    {
        public EntityMalfunctionReactionsIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtMalfunctionReactions) { }
        protected override int KeyOf(in EntityMalfunctionReactions s) => s.EntityId;
        protected override MalfunctionReactions FromSample(in EntityMalfunctionReactions s, in MalfunctionReactions current) => Component(in s);

        internal static MalfunctionReactions Component(in EntityMalfunctionReactions s)
        {
            var m = new MalfunctionReactions();
            m.Rows[0] = Row(in s.R0); m.Rows[1] = Row(in s.R1); m.Rows[2] = Row(in s.R2); m.Rows[3] = Row(in s.R3);
            m.Rows[4] = Row(in s.R4); m.Rows[5] = Row(in s.R5); m.Rows[6] = Row(in s.R6); m.Rows[7] = Row(in s.R7);
            return m;
        }

        private static MalfunctionReaction Row(in DdsMalfunctionReaction r) => new()
        {
            RowId = r.RowId, Met = r.Met, Reserved = r.Reserved, Seconds = r.Seconds, ReactedAt = r.ReactedAt, Since = r.Since, AnchorSeq = r.AnchorSeq,
            AnchorX = r.AnchorX, AnchorY = r.AnchorY, Within = r.Within,
        };
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>⭐ CE-2505 — the registry applied on every other node, whole (the owner's rows replace the copy's).</summary>
    public sealed class EntityMalfunctionsIngressTranslator : DroneStateIngressTranslator<EntityMalfunctions, Malfunctions>
    {
        public EntityMalfunctionsIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtMalfunctions) { }
        protected override int KeyOf(in EntityMalfunctions s) => s.EntityId;
        protected override Malfunctions FromSample(in EntityMalfunctions s, in Malfunctions current) => Component(in s);

        internal static Malfunctions Component(in EntityMalfunctions s)
        {
            var m = new Malfunctions { NextRowId = s.NextRowId, Count = s.Count };
            m.Rows[0] = Row(in s.R0); m.Rows[1] = Row(in s.R1); m.Rows[2] = Row(in s.R2); m.Rows[3] = Row(in s.R3);
            m.Rows[4] = Row(in s.R4); m.Rows[5] = Row(in s.R5); m.Rows[6] = Row(in s.R6); m.Rows[7] = Row(in s.R7);
            return m;
        }

        private static MalfunctionRow Row(in DdsMalfunctionRow r) => new()
        {
            Kind = r.Kind, RequestSeq = r.RequestSeq, RowId = r.RowId, State = (MalfunctionState)r.State, EndedBy = (MalfunctionExit)r.EndedBy, Source = (MalfunctionSource)r.Source,
            Expected = (MalfunctionExit)r.Expected, Mistakes = r.Mistakes, Progress = r.Progress, Severity = r.Severity, WithinSeconds = r.WithinSeconds, StartedAt = r.StartedAt, EndsAt = r.EndsAt, EndedAt = r.EndedAt,
        };
    }
}
