using Fdp.Toolkit.Combat;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;

namespace Fdp.Toolkit.Squad.Command
{
    /// <summary>One report this node saw (<see cref="SquadReportLog"/>).</summary>
    public sealed class SquadReportLogEntry
    {
        /// <summary>Running number on this node (1-based).</summary>
        public long Serial;
        /// <summary>When this node took it in (sim s).</summary>
        public SimInstant SeenAt;
        public Entity FromUnit;
        public Entity ToUnit;
        /// <summary>⭐ <c>CE-13499</c> — whom it is about (a radio line's unit), or Null.</summary>
        public Entity Subject;
        public CommandReport Report;
        /// <summary>0 = raised here; else the node it arrived from (BR-3).</summary>
        public NodeId OriginNodeId;
        /// <summary>What the inbox did: "folded", "stale" (a late older report dropped), or "not-owned-here".</summary>
        public string Verdict = "";
        /// <summary>⭐ CE-3518 — the log's revision when this entry was added (what the forward asks "since").</summary>
        internal long Rev;

        /// <summary>⭐ CE-3518 — a VALUE copy (the report is a struct, the strings immutable).</summary>
        internal SquadReportLogEntry CloneValue() => new()
        {
            Serial = Serial, SeenAt = SeenAt, FromUnit = FromUnit, ToUnit = ToUnit, Subject = Subject, Report = Report, OriginNodeId = OriginNodeId, Verdict = Verdict, Rev = Rev,
        };
    }

    /// <summary>
    /// ⭐ <c>CE-2295</c> CC-E (PC-11, revising CC-12) — the last <see cref="Capacity"/> reports a brain node's inbox SAW (folded or dropped,
    /// addressed to a commander here or not), the record <c>GET /squad/reports</c> serves. ⛔ Not <c>GET /events</c>: that ring holds 500
    /// events of every type and a fight's shots evict a report within seconds (Building Clearing §5a). The <c>ShotLog</c> precedent: one
    /// per world, created on first use, network ids resolved at read time. ⚠ Kept where the inbox runs (a brain node).
    /// </summary>
    public sealed class SquadReportLog
    {
        public const int Capacity = 256;
        private static readonly ConditionalWeakTable<EntityRepository, SquadReportLog> s_logs = new();
        private readonly SquadReportLogEntry?[] _ring = new SquadReportLogEntry?[Capacity];
        private long _next;

        /// <summary>The log of <paramref name="world"/>, created on first use.</summary>
        public static SquadReportLog For(EntityRepository world) => s_logs.GetValue(world, _ => new SquadReportLog());

        /// <summary>The log only if <paramref name="world"/> already has one (readers never create it).</summary>
        public static SquadReportLog? Peek(EntityRepository world) => s_logs.TryGetValue(world, out var log) ? log : null;

        /// <summary>How many reports were ever recorded here.</summary>
        public long Count => _next;

        public void Add(SquadReportLogEntry e)
        {
            e.Serial = ++_next;
            e.Rev = ++_rev;
            _ring[(int)((e.Serial - 1) % Capacity)] = e;
        }

        private long _rev;

        /// <summary>⭐ CE-3518 — bumped by <see cref="Add"/> and <see cref="Touch"/>. ⚠ <c>Verdict</c> is set by the inbox in the SAME pass that adds the entry
        /// (<c>StaffSystems</c>), before the forward's read after the node frame; a later change must call <see cref="Touch"/>.</summary>
        public long Revision => _rev;

        /// <summary>⭐ CE-3518 — marks <paramref name="e"/> changed after it was added, so the forward sends it again.</summary>
        public void Touch(SquadReportLogEntry e) => e.Rev = ++_rev;

        /// <summary>⭐ CE-3518 (§13.2a) — the entries added or touched after <paramref name="rev"/> as VALUE copies in Serial order; null when none (no allocation).</summary>
        public LogDelta<SquadReportLogEntry>? DeltaSince(long rev)
        {
            if (_rev == rev) return null;
            long first = Math.Max(1, _next - Capacity + 1);
            int n = 0;
            for (long s = first; s <= _next; s++) if (_ring[(int)((s - 1) % Capacity)] is { } e && e.Rev > rev) n++;
            var copies = new SquadReportLogEntry[n];
            int i = 0;
            for (long s = first; s <= _next; s++) if (_ring[(int)((s - 1) % Capacity)] is { } e && e.Rev > rev) copies[i++] = e.CloneValue();
            return new LogDelta<SquadReportLogEntry>(_rev, copies);
        }

        /// <summary>⭐ CE-3518 — the presentation world's side: upsert the delta's copies by Serial into THIS log's own ring.</summary>
        public void Merge(LogDelta<SquadReportLogEntry> delta)
        {
            foreach (var e in delta.Records)
            {
                if (e.Serial <= _next - Capacity) continue;
                int slot = (int)((e.Serial - 1) % Capacity);
                if (_ring[slot] is { } old && old.Serial > e.Serial) continue;
                _ring[slot] = e;
                if (e.Serial > _next) _next = e.Serial;
            }
            if (delta.UpTo > _rev) _rev = delta.UpTo;
        }

        /// <summary>The newest <paramref name="max"/> entries, newest first.</summary>
        public IEnumerable<SquadReportLogEntry> Recent(int max)
        {
            for (long s = _next, n = 0; s >= 1 && s > _next - Capacity && n < max; s--, n++)
                if (_ring[(int)((s - 1) % Capacity)] is { } e) yield return e;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2295</c> CC-E (CC-13…CC-15, R-2045) — faking a unit's reports and cutting its radio, for diagnostics and for exercising a
    /// superior's decisions. ONE service, used by the debug HTTP and by test rails alike.
    /// <list type="bullet">
    /// <item><see cref="Inject"/>: a report AS IF <c>unit</c>'s staff sent it — the same <see cref="SquadReportNotification"/> the staff
    /// publishes, so it enters BEFORE the wire (BR-3 carries it on), ages from its <c>ObservedAt</c>, and the superior's whole decision path
    /// runs as for a real one; marked <see cref="CommandReport.Synthetic"/> (CC-14: the inbox always takes it, the sender's next real report
    /// replaces it).</item>
    /// <item><see cref="Mute"/>: lost comms — the unit's staff sends nothing, CONTACT included (CC-15); its outbox keeps filling.</item>
    /// </list>
    /// </summary>
    public static class ReportInjection
    {
        /// <summary>Publish <paramref name="report"/> as <paramref name="unit"/>'s, to its direct superior; observed
        /// <paramref name="observedAgoSeconds"/> ago. <c>null</c> = sent; else why not.</summary>
        public static string? Inject(EntityRepository world, Entity unit, CommandReport report, float observedAgoSeconds = 0f)
        {
            if (!world.IsAlive(unit)) return "the unit does not exist";
            if (!world.IsComponentTypeRegistered<UnitSubordinate>() || !world.HasComponent<UnitSubordinate>(unit))
                return "the unit has no superior to report to (UnitSubordinate.Commander)";
            var superior = world.GetComponentRO<UnitSubordinate>(unit).Commander;
            if (superior.IsNull || !world.IsAlive(superior)) return "the unit's superior is gone";
            return InjectTo(world, unit, superior, report, observedAgoSeconds);
        }

        /// <summary>⭐ <c>CE-13314</c> (Urban Incident §21.3) — publish <paramref name="report"/> as <paramref name="from"/>'s to an explicit addressee
        /// <paramref name="to"/> (a call to an HQ by a sender with no superior). The ONE publisher: <see cref="Inject"/> ends here. <c>null</c> = sent; else why
        /// not.</summary>
        public static string? InjectTo(EntityRepository world, Entity from, Entity to, CommandReport report, float observedAgoSeconds = 0f, Entity subject = default)
        {
            if (!world.IsAlive(from)) return "the unit does not exist";
            if (!world.IsAlive(to)) return "the addressee does not exist";
            if (!world.Bus.IsRegisteredManaged<SquadReportNotification>()) return "this node carries no reports (SquadReportNotification unregistered)";
            SimInstant now = CommandPictureOps.Now(world);
            report.ObservedAt = now - System.Math.Max(0f, observedAgoSeconds);
            report.Synthetic = 1;
            report.Seq = 0;   // CC-14: the sender's counter lives on its brain node — a fake never guesses it
            world.Bus.PublishManaged(new SquadReportNotification { FromUnit = from, ToUnit = to, Report = report, SentAt = now, Subject = subject });
            return null;
        }

        /// <summary>Cut <paramref name="unit"/>'s radio for <paramref name="seconds"/> (0 = restore it now). Written into its outbox — on the
        /// unit's BRAIN node. <c>null</c> = done; else why not.</summary>
        public static string? Mute(EntityRepository world, Entity unit, float seconds)
        {
            if (!world.IsAlive(unit)) return "the unit does not exist";
            if (!world.IsComponentTypeRegistered<ReportOutbox>()) return "this node keeps no outboxes (not a brain node)";
            var mutedUntil = seconds > 0f ? CommandPictureOps.Now(world) + seconds : SimInstant.Zero;
            if (!world.HasComponent<ReportOutbox>(unit))
            {
                // N-11 (CE-4473) — added with its final value: inside the brains' parallel phase an add is deferred
                var fresh = new ReportOutbox();
                fresh.MutedUntil = mutedUntil;
                world.AddComponent(unit, fresh);
                return null;
            }
            world.GetComponentRW<ReportOutbox>(unit).MutedUntil = mutedUntil;
            return null;
        }
    }
}
