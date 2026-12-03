using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Squad.Command;

namespace Hrot.Common.Infrastructure;

/// <summary>
/// ⭐ CE-3518 (docs/DESIGN_Threaded_Simulation_Presentation.md §13.2a, LF-1) — the side-table LOGS the UI reads (the shot log, the detonation log, the
/// squad report log), forwarded from the sim's world S into the presentation's world A: ONE <see cref="StagedPresentation.AddReadout{T}"/> per log,
/// registered by <c>SharedApplicationBootstrapper.NewStagedPresentation</c> so every staged host gets them by construction. The read runs on the sim
/// thread after the node frame (a log whose revision did not move answers null — one long read, 0 B); the apply runs on A at the pull and merges the
/// delta's value copies into A's OWN log. ⛔ EditOutcomeLog / EditJournal are not forwarded (§13.2a).
/// </summary>
public static class ForwardedLogs
{
    public static void Register(StagedPresentation p)
    {
        p.AddReadout<LogDelta<ShotRecord>>(last => ReadShots(p.Sim, last), delta => ShotLog.For(p.World).Merge(delta));
        p.AddReadout<LogDelta<DetonationRecord>>(last => ReadDetonations(p.Sim, last), delta => DetonationLog.For(p.World).Merge(delta));
        p.AddReadout<LogDelta<SquadReportLogEntry>>(last => ReadReports(p.Sim, last), delta => SquadReportLog.For(p.World).Merge(delta));
    }

    // the sim thread's reads: a log that does not exist, or whose revision did not move, answers null (one long compared, nothing allocated)
    public static LogDelta<ShotRecord>? ReadShots(Fdp.Core.EntityRepository sim, LogDelta<ShotRecord>? last) => ShotLog.Peek(sim)?.DeltaSince(last?.UpTo ?? 0);
    public static LogDelta<DetonationRecord>? ReadDetonations(Fdp.Core.EntityRepository sim, LogDelta<DetonationRecord>? last) => DetonationLog.Peek(sim)?.DeltaSince(last?.UpTo ?? 0);
    public static LogDelta<SquadReportLogEntry>? ReadReports(Fdp.Core.EntityRepository sim, LogDelta<SquadReportLogEntry>? last) => SquadReportLog.Peek(sim)?.DeltaSince(last?.UpTo ?? 0);
}
