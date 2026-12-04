using System;
using Fdp.Core;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;

namespace Fdp.Toolkit.Malfunctions
{
    /// <summary>
    /// ⭐⭐ CE-2503 (DESIGN_Malfunctions.md §3, M-2) — THE one way to ask an entity for a malfunction at run time: the <c>RuleCommands</c> twin. A trigger's verb, the instructor's
    /// Details tab and the debug API all end here. The request goes through the EXISTING attribute path (<see cref="EditRequests"/>: applied here when this node owns the entity,
    /// a change-request to the owner elsewhere); the owner's <see cref="MalfunctionControl"/> commits it into its ring (the <c>Seq</c> field, written LAST, commits — the owner
    /// numbers it itself, so a sender on any node needs no counter); the entity's <see cref="MalfunctionStep"/> decides and the verdict (Applied / Refused + reason) is read by
    /// <see cref="EditTicket.RequestId"/> in <c>EditOutcomeLog</c>.
    /// </summary>
    public static class MalfunctionCommands
    {
        /// <summary>
        /// Asks <paramref name="target"/> to start <paramref name="kind"/>. <paramref name="severity"/> ≤ 0 = the type's maximum; <paramref name="durationSeconds"/> &lt; 0 = the type's
        /// (its maximum), 0 = until something ends it; <paramref name="expected"/> None = the type's; <paramref name="withinSeconds"/> ≤ 0 = the type's. The type's ranges clamp it.
        /// </summary>
        public static EditTicket Start(EntityRepository world, Entity target, string kind, float severity = -1f, float durationSeconds = -1f,
                                       MalfunctionExit expected = MalfunctionExit.None, float withinSeconds = -1f, MalfunctionSource source = MalfunctionSource.Api)
            => Write(world, target, MalfunctionOp.Start, MalfunctionKinds.HashOf(kind), 0, severity, durationSeconds, expected, withinSeconds, source);

        /// <summary>Asks <paramref name="target"/> to end a malfunction — row <paramref name="rowId"/>, or (0) the newest live row of <paramref name="kind"/>. Ends it <c>Repaired</c>; always honoured.</summary>
        public static EditTicket End(EntityRepository world, Entity target, ushort rowId, string? kind = null, MalfunctionSource source = MalfunctionSource.Api)
            => Write(world, target, MalfunctionOp.End, kind is { Length: > 0 } ? MalfunctionKinds.HashOf(kind) : 0, rowId, 0f, 0f, MalfunctionExit.None, 0f, source);

        private static EditTicket Write(EntityRepository world, Entity target, MalfunctionOp op, int kind, ushort rowId, float severity, float duration,
                                        MalfunctionExit expected, float within, MalfunctionSource source)
            => EditRequests.Write(world, target, new[]
            {
                EntityAttributeChange.Double(AttributeIds.MalfunctionOp, (int)op),
                EntityAttributeChange.Double(AttributeIds.MalfunctionKind, kind),
                EntityAttributeChange.Double(AttributeIds.MalfunctionRowId, rowId),
                EntityAttributeChange.Double(AttributeIds.MalfunctionSeverity, severity),
                EntityAttributeChange.Double(AttributeIds.MalfunctionDuration, duration),
                EntityAttributeChange.Double(AttributeIds.MalfunctionExpected, (int)expected),
                EntityAttributeChange.Double(AttributeIds.MalfunctionWithin, within),
                EntityAttributeChange.Double(AttributeIds.MalfunctionSource, (int)source),
                EntityAttributeChange.Double(AttributeIds.MalfunctionSeq, 1),   // ⭐ LAST: commits the fields above on the owner
            });

        /// <summary>
        /// The owner's commit (the <c>Malfunction.Seq</c> attribute, from both the binary installer and the JSON path): the staged fields become the next request in the ring,
        /// numbered by the owner. A full ring refuses at once. Returns the Seq given, or 0 when refused.
        /// </summary>
        public static int Commit(ref MalfunctionControl c)
        {
            if (c.Pending >= MalfunctionControl.RingSize) return 0;
            int seq = c.Seq + 1;
            c.Ring[seq % MalfunctionControl.RingSize] = new MalfunctionRequest
            {
                Seq = seq, Op = c.StageOp, Kind = c.StageKind, RowId = c.StageRowId, Source = c.StageSource, Expected = c.StageExpected,
                Severity = c.StageSeverity, DurationSeconds = c.StageDuration, WithinSeconds = c.StageWithin,
            };
            c.Seq = seq;
            return seq;
        }
    }
}
