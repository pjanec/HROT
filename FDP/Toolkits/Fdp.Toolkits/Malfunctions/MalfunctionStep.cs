using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fdp.Core.Jobs;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Services;

namespace Fdp.Toolkit.Malfunctions
{
    /// <summary>
    /// ⭐ CE-2503 (DESIGN_Malfunctions.md §3, §3b; M-1, M-3, M-4) — the GENERIC step every malfunctioning entity takes in its OWN tick, before its logic: the requests committed
    /// above <see cref="MalfunctionControl.Done"/> are handled in order (Start: accepted by the type's <see cref="MalfunctionCatalog"/> or refused; End: the named row ends Repaired —
    /// always honoured), then every live row whose drawn duration ran out ends Passed. ⭐ It writes only its OWN entity; each verdict is reported by a serial FOLLOW-UP
    /// (<see cref="BatchContext.Later"/>) — the outcome log is not written from the phase. 0 B; a frame with nothing to do touches no component RW (so nothing is recorded).
    /// Called by the brain tick and the device tick (they share the routine), for the entities that carry the components.
    /// </summary>
    public static class MalfunctionStep
    {
        /// <summary>The verdict codes a follow-up turns into an outcome.</summary>
        public const int Applied = 0, RefusedNotListed = 1, RefusedFull = 2, RefusedNoSuchRow = 3, RefusedBadRequest = 4, RefusedBusy = 5;

        public static string Reason(int code, ushort rowId) => code switch
        {
            Applied => rowId != 0 ? $"applied: row #{rowId}" : "applied",
            RefusedNotListed => "not in this type's list (its Gen.Malfunctions)",
            RefusedFull => $"{Malfunctions.Capacity} active",
            RefusedNoSuchRow => "no such active malfunction",
            RefusedBusy => $"{MalfunctionControl.RingSize} requests already waiting",
            _ => "not a malfunction request",
        };

        /// <summary>Takes the step for <paramref name="self"/> at sim time <paramref name="now"/> — a no-op for an entity without the components.</summary>
        public static void Before(EntityRepository repo, Entity self, double now)
        {
            if (!repo.HasComponent<MalfunctionControl>(self) || !repo.HasComponent<Malfunctions>(self)) return;
            ref readonly var cro = ref repo.GetComponentRO<MalfunctionControl>(self);
            bool pending = cro.Seq != cro.Done;
            if (!pending && !AnyDue(in repo.GetComponentRO<Malfunctions>(self), now)) return;

            ref var m = ref repo.GetComponentRW<Malfunctions>(self);
            if (pending)
            {
                ref var c = ref repo.GetComponentRW<MalfunctionControl>(self);
                long type = repo.HasComponent<TkbIdentity>(self) ? repo.GetComponentRO<TkbIdentity>(self).TkbType.Value : 0;
                var catalog = MalfunctionCatalog.Of(repo);
                int from = Math.Max(c.Done + 1, c.Seq - MalfunctionControl.RingSize + 1);
                for (int seq = from; seq <= c.Seq; seq++)
                {
                    var req = c.Ring[seq % MalfunctionControl.RingSize];
                    ushort row = 0;
                    int code = req.Op switch
                    {
                        MalfunctionOp.Start => Start(ref m, catalog, type, in req, seq, now, out row),
                        MalfunctionOp.End => End(ref m, in req, now, out row),
                        _ => RefusedBadRequest,
                    };
                    Report(repo, self, seq, code, row);
                }
                c.Done = c.Seq;
            }
            Expire(ref m, now);
        }

        private static bool AnyDue(in Malfunctions m, double now)
        {
            for (int i = 0; i < Malfunctions.Capacity; i++)
            {
                var r = m.Rows[i];
                if (r.IsLive && r.EndsAt > 0 && now >= r.EndsAt) return true;
            }
            return false;
        }

        private static void Expire(ref Malfunctions m, double now)
        {
            for (int i = 0; i < Malfunctions.Capacity; i++)
            {
                ref var r = ref m.Rows[i];
                if (r.IsLive && r.EndsAt > 0 && now >= r.EndsAt) MalfunctionOps.EndRow(ref r, MalfunctionExit.Passed, now, r.Mistakes);
            }
        }

        private static int Start(ref Malfunctions m, MalfunctionCatalog catalog, long type, in MalfunctionRequest req, int seq, double now, out ushort rowId)
        {
            rowId = 0;
            if (req.Kind == 0 || !catalog.TryGet(type, req.Kind, out var s)) return RefusedNotListed;
            float severity = req.Severity > 0 ? Math.Clamp(req.Severity, s.SeverityMin, s.SeverityMax) : s.SeverityMax;
            float duration = req.DurationSeconds < 0 ? s.DurationMax
                           : req.DurationSeconds == 0 ? 0f
                           : s.DurationMax > 0 ? Math.Clamp(req.DurationSeconds, s.DurationMin, s.DurationMax) : req.DurationSeconds;   // a scenario narrows, never widens
            return MalfunctionOps.StartRow(ref m, req.Kind, (uint)seq, req.Source, req.Expected != MalfunctionExit.None ? req.Expected : s.Expected, severity,
                                           req.WithinSeconds > 0 ? req.WithinSeconds : s.WithinSeconds, now, duration > 0 ? now + duration : 0d, out rowId);
        }

        private static int End(ref Malfunctions m, in MalfunctionRequest req, double now, out ushort rowId)
        {
            rowId = req.RowId;
            int i = req.RowId != 0 ? MalfunctionOps.IndexOfRow(in m, req.RowId) : MalfunctionOps.IndexOfNewest(in m, req.Kind);
            if (i < 0 || !m.Rows[i].IsLive) return RefusedNoSuchRow;
            rowId = m.Rows[i].RowId;
            MalfunctionOps.EndRow(ref m.Rows[i], MalfunctionExit.Repaired, now, m.Rows[i].Mistakes);   // the instructor / a trigger ends it: ALWAYS honoured (M-4)
            return Applied;
        }

        /// <summary>The verdict, played serially: from the phase a follow-up, else at once.</summary>
        private static void Report(EntityRepository repo, Entity self, int seq, int code, ushort row)
        {
            long arg = (uint)seq | ((long)row << 32);
            if (ParallelReadCheck.Defers(repo)) ParallelReadCheck.CurrentBatch!.Later(VerdictAfterPhase.Instance, self, code, arg);
            else VerdictAfterPhase.Instance.Apply(repo, self, code, arg);
        }

        private sealed class VerdictAfterPhase : IPhaseFollowUp
        {
            public static readonly VerdictAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg)
            {
                int seq = (int)(uint)(arg & 0xFFFFFFFF);
                ushort row = (ushort)(arg >> 32);
                var id = MalfunctionRequestIds.Take(repo, e, seq);
                if (id == Guid.Empty) return;
                int node = EditOutcomes.LocalNodeOf(repo, e);
                EditOutcomes.Report(repo, id, NetworkIdResolver.RuntimeNetworkIdOf(repo, e), code == Applied ? EditStatus.Applied : EditStatus.Refused,
                    Reason(code, row), node >= 0 ? node : null);
            }
        }
    }

    /// <summary>
    /// ⭐ CE-2503 (§6, M-9 of the round-2 design kept) — what an entity's OWN logic does with its own rows: ask whether a kind is active, end a row Healed / Cleared, isolate it,
    /// count a mistake. ⭐ Only on the entity's own <see cref="Malfunctions"/>, in its own tick.
    /// </summary>
    public static class MalfunctionOps
    {
        /// <summary>Is <paramref name="kind"/> active (not isolated, not ended) on this registry?</summary>
        public static bool IsActive(in Malfunctions m, int kind)
        {
            for (int i = 0; i < Malfunctions.Capacity; i++) { var r = m.Rows[i]; if (r.Kind == kind && r.State == MalfunctionState.Active) return true; }
            return false;
        }

        /// <summary>Is <paramref name="kind"/> live — active or isolated (the function stays lost while isolated)?</summary>
        public static bool IsLive(in Malfunctions m, int kind)
        {
            for (int i = 0; i < Malfunctions.Capacity; i++) { var r = m.Rows[i]; if (r.Kind == kind && r.IsLive) return true; }
            return false;
        }

        /// <summary>The live row of <paramref name="kind"/> started last, or -1.</summary>
        public static int IndexOfNewest(in Malfunctions m, int kind)
        {
            int best = -1;
            double at = double.MinValue;
            for (int i = 0; i < Malfunctions.Capacity; i++)
            {
                var r = m.Rows[i];
                if (r.Kind == kind && r.IsLive && r.StartedAt >= at) { at = r.StartedAt; best = i; }
            }
            return best;
        }

        public static int IndexOfRow(in Malfunctions m, ushort rowId)
        {
            for (int i = 0; i < Malfunctions.Capacity; i++) if (m.Rows[i].RowId == rowId && m.Rows[i].Kind != 0) return i;
            return -1;
        }

        /// <summary>Ends the newest live row of <paramref name="kind"/> with <paramref name="how"/> (Healed / Cleared by the entity's logic); false when none is live.</summary>
        public static bool End(ref Malfunctions m, int kind, MalfunctionExit how, double now, byte mistakes = 0)
        {
            int i = IndexOfNewest(in m, kind);
            if (i < 0) return false;
            EndRow(ref m.Rows[i], how, now, mistakes);
            return true;
        }

        /// <summary>The entity's procedure contained it: the newest ACTIVE row of <paramref name="kind"/> becomes Isolated (the function stays lost).</summary>
        public static bool Isolate(ref Malfunctions m, int kind)
        {
            int i = IndexOfNewest(in m, kind);
            if (i < 0 || m.Rows[i].State != MalfunctionState.Active) return false;
            m.Rows[i].State = MalfunctionState.Isolated;
            return true;
        }

        /// <summary>Counts one wrong step of the entity's own drill on the newest live row of <paramref name="kind"/>.</summary>
        public static void Mistake(ref Malfunctions m, int kind)
        {
            int i = IndexOfNewest(in m, kind);
            if (i >= 0 && m.Rows[i].Mistakes < byte.MaxValue) m.Rows[i].Mistakes++;
        }

        /// <summary>
        /// ⭐ CE-4644 — the ONE place a row is created (the step's accepted Start and a device's own natural draw both call it): the next row id, a free slot (else the oldest ENDED row's),
        /// the fields, the count. Returns <see cref="MalfunctionStep.Applied"/> or <see cref="MalfunctionStep.RefusedFull"/> (every slot live); <paramref name="endsAt"/> 0 = no expiry. 0 B.
        /// </summary>
        public static int StartRow(ref Malfunctions m, int kind, uint requestSeq, MalfunctionSource source, MalfunctionExit expected, float severity, float withinSeconds,
                                   double now, double endsAt, out ushort rowId)
        {
            rowId = 0;
            int slot = -1, live = 0, oldestEnded = -1;
            double oldest = double.MaxValue;
            for (int i = 0; i < Malfunctions.Capacity; i++)
            {
                var r = m.Rows[i];
                if (r.IsLive) { live++; continue; }
                if (r.Kind == 0) { if (slot < 0) slot = i; continue; }
                if (r.EndedAt < oldest) { oldest = r.EndedAt; oldestEnded = i; }
            }
            if (live >= Malfunctions.Capacity) return MalfunctionStep.RefusedFull;
            if (slot < 0) slot = oldestEnded;   // full of ended rows: the oldest ended one goes (the measures tallied it when it ended; the recording keeps it)
            if (slot < 0) return MalfunctionStep.RefusedFull;

            if (m.NextRowId == 0) m.NextRowId = 1;
            rowId = m.NextRowId++;
            if (m.NextRowId == 0) m.NextRowId = 1;
            m.Rows[slot] = new MalfunctionRow
            {
                Kind = kind, RequestSeq = requestSeq, RowId = rowId, State = MalfunctionState.Active, Source = source, Expected = expected,
                Severity = severity, WithinSeconds = withinSeconds, StartedAt = now, EndsAt = endsAt,
            };
            int n = 0;
            for (int i = 0; i < Malfunctions.Capacity; i++) if (m.Rows[i].Kind != 0) n++;
            m.Count = (byte)n;
            return MalfunctionStep.Applied;
        }

        internal static void EndRow(ref MalfunctionRow r, MalfunctionExit how, double now, byte mistakes)
        {
            r.State = MalfunctionState.Ended;
            r.EndedBy = how;
            r.EndedAt = now;
            r.Mistakes = (byte)Math.Min(byte.MaxValue, r.Mistakes + mistakes);   // the drill's mistakes so far are kept; the ending adds its own
        }
    }

    /// <summary>
    /// ⭐ CE-2503 — the request id each committed Seq is answered under (the <c>RuleRequestIds</c> pattern, per Seq — up to <see cref="MalfunctionControl.RingSize"/> per entity
    /// wait at once). Written by the attribute handler, taken by the verdict follow-up — both serial. A restored world forgets them (its waiting requests are answered by nothing).
    /// </summary>
    public static class MalfunctionRequestIds
    {
        private sealed class Pending { public readonly Dictionary<(Entity, int), Guid> Map = new(); public int Epoch; }
        private static readonly ConditionalWeakTable<EntityRepository, Pending> PerWorld = new();

        public static void Set(EntityRepository repo, Entity entity, int seq, Guid id)
        {
            var p = PerWorld.GetValue(repo, static r => { var n = new Pending(); WorldEpoch.Moved(r, ref n.Epoch); return n; });
            lock (p) { if (WorldEpoch.Moved(repo, ref p.Epoch)) p.Map.Clear(); if (id != Guid.Empty) p.Map[(entity, seq)] = id; }
        }

        public static Guid Take(EntityRepository repo, Entity entity, int seq)
        {
            if (!PerWorld.TryGetValue(repo, out var p)) return Guid.Empty;
            lock (p) { if (WorldEpoch.Moved(repo, ref p.Epoch)) p.Map.Clear(); return p.Map.Remove((entity, seq), out var id) ? id : Guid.Empty; }
        }
    }
}
