using Hrot.Training.Contracts;

namespace Hrot.Training.Rules;

public readonly record struct HeldLevel(int Level, DateTime? ProvenUtc);

/// <summary>§5.3 / RE-4 — the level held in an area. ⛔ Proficiency never grants a level.</summary>
public static class Levels
{
    /// <summary>
    /// The highest level with a counted rehearsal Go, or a <c>levelSet</c> / <c>release</c> event naming it, ignoring any grant made before a later
    /// <c>levelReset</c> of that level (a reset naming no level clears every level). Level 0 = none held.
    /// </summary>
    public static HeldLevel Held(string area, IEnumerable<AttemptRecord> attempts, IEnumerable<ProgressEventRecord> events)
    {
        var grants = new List<(int Level, DateTime Utc)>();
        foreach (var a in attempts)
            if (a.Area == area && Counted.IsCounted(a) && a.Outcome == Outcome.Go && string.Equals(a.Kind, "rehearsal", StringComparison.OrdinalIgnoreCase))
                grants.Add((a.Level, a.EndedUtc));
        var resets = new List<(int? Level, DateTime Utc)>();
        foreach (var e in events)
        {
            if (EventPayload.Str(e, "area") != area) continue;
            int? level = EventPayload.Int(e, "level");
            if ((e.Kind == "levelSet" || e.Kind == "release") && level is not null) grants.Add((level.Value, e.Utc));
            else if (e.Kind == "levelReset") resets.Add((level, e.Utc));
        }
        int best = 0; DateTime? proven = null;
        foreach (var g in grants)
        {
            if (resets.Any(r => r.Utc > g.Utc && (r.Level is null || r.Level == g.Level))) continue;
            if (g.Level > best) { best = g.Level; proven = g.Utc; }
            else if (g.Level == best && (proven is null || g.Utc > proven)) proven = g.Utc;
        }
        return new HeldLevel(best, proven);
    }
}
