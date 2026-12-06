using Hrot.Training.Contracts;

namespace Hrot.Training;

/// <summary>§23 SV-6: the phases of a check-in. Open → Playing → CheckedOut, Open → CheckedOut, Open → Refused; nothing leaves CheckedOut or Refused.</summary>
public enum CheckInPhase { Open, Playing, CheckedOut, Refused }

public sealed partial class TrainingService
{
    private sealed class CheckInRec
    {
        public required CheckInInfo Info; public CheckInPhase Phase; public required string TraineeKey; public required string TraineeName;
        public required string SessionToken; public long Seq; public DateTime ClosedUtc;
    }

    private sealed record Waiter(string Station, long AfterSeq, TaskCompletionSource<Result<CheckInInfo>> Tcs);
    private long _checkInSeq;   // the creation sequence: the long-poll cursor orders by it (a check-in id is random)

    private readonly List<CheckInRec> _checkIns = new();
    private readonly Dictionary<string, Result<CheckInInfo>> _byRequest = new();
    private readonly List<Waiter> _waiters = new();

    private static bool Live(CheckInRec c) => c.Phase is CheckInPhase.Open or CheckInPhase.Playing;

    private static bool CanMove(CheckInPhase from, CheckInPhase to) => (from, to) switch
    {
        (CheckInPhase.Open, CheckInPhase.Playing) => true,
        (CheckInPhase.Open, CheckInPhase.CheckedOut) => true,
        (CheckInPhase.Open, CheckInPhase.Refused) => true,
        (CheckInPhase.Playing, CheckInPhase.CheckedOut) => true,
        _ => false,
    };

    private static void Move(CheckInRec c, CheckInPhase to)
    {
        if (!CanMove(c.Phase, to)) throw new InvalidOperationException($"Illegal check-in transition {c.Phase} → {to}.");
        c.Phase = to;
        c.Info = c.Info with { State = to == CheckInPhase.Playing ? "playing" : to == CheckInPhase.Open ? "ready" : c.Info.State };
    }

    /// <summary>The id of the live check-in holding the replica, or null when nobody does (CE-4723's <c>replica(id).heldBy</c>).</summary>
    public string? ReplicaHolder(string replicaId)
    {
        lock (_gate)
        {
            Sweep();
            return _checkIns.FirstOrDefault(c => Live(c) && c.Info.Replicas.Any(x => x.Id == replicaId))?.Info.CheckIn;
        }
    }

    /// <summary>The phase of a check-in, or null when unknown (for rails and diagnostics).</summary>
    public CheckInPhase? PhaseOf(string checkIn)
    {
        lock (_gate) return _checkIns.FirstOrDefault(c => c.Info.CheckIn == checkIn)?.Phase;
    }

    /// <summary>Open → Playing when his session starts an attempt (called under the lock).</summary>
    private void MarkPlaying(SessionState s)
    {
        var c = _checkIns.FirstOrDefault(x => x.SessionToken == s.Token && x.Phase == CheckInPhase.Open);
        if (c is not null) Move(c, CheckInPhase.Playing);
    }

    // ───────────────────────────── check-in ─────────────────────────────

    public Result<CheckInInfo> CheckIn(CheckInRequest r)
    {
        List<Waiter>? wake = null; Result<CheckInInfo> answer;
        lock (_gate)
        {
            Sweep();
            if (_byRequest.TryGetValue(r.RequestId, out var again)) return again;   // E-27: the same answer, never a second check-in
            answer = Decide(r);
            if (answer.Ok)
            {
                _byRequest[r.RequestId] = answer;
                long seq = _checkIns.First(c => c.Info.CheckIn == answer.Value!.CheckIn).Seq;
                wake = _waiters.Where(w => w.Station == r.Station && w.AfterSeq < seq && !w.Tcs.Task.IsCompleted).ToList();   // every poll that has not seen it; none is "handed" it for good
            }
        }
        if (wake is not null) foreach (var w in wake) w.Tcs.TrySetResult(answer);
        return answer;
    }

    private Result<CheckInInfo> Decide(CheckInRequest r)
    {
        var st = _stations.Station(r.Station);
        if (st is null) return No<CheckInInfo>(RefusalCode.UnknownStation, $"Station '{r.Station}' is unknown.");
        if (!st.Active) return No<CheckInInfo>(RefusalCode.StationInactive, $"Station '{r.Station}' is out of service.");
        var t = ByMilitaryId(r.Trainee);
        if (CheckTrainee(t, r.Trainee) is { } bad) return No<CheckInInfo>(bad);
        if (r.Pin is not null && CheckPin(t!, r.Pin) is { } pin) return No<CheckInInfo>(pin);

        var open = _checkIns.FirstOrDefault(c => Live(c) && c.TraineeKey == t!.Key);
        if (open is not null)
            return open.Info.Station == r.Station ? Result<CheckInInfo>.Success(open.Info)
                : No<CheckInInfo>(RefusalCode.SessionElsewhere, $"{open.TraineeName} is already checked in at {open.Info.Station}.");
        var live = _sessions.Values.FirstOrDefault(x => x.TraineeKey == t!.Key);
        if (live is not null && live.Station != r.Station)
            return No<CheckInInfo>(RefusalCode.SessionElsewhere, $"You are already logged in at {live.Station} since {When(live.Created)}.");

        // a cabin: the position
        PositionInfo? position = null;
        if (st.Positions.Length > 0)
        {
            var def = r.Position is not null ? st.Positions.FirstOrDefault(p => p.Name == r.Position)
                    : r.Role is not null ? st.Positions.Where(p => p.VehicleSeat == r.Role).FirstOrDefault(p => !PositionHeld(r.Station, p.Name))
                    : st.Positions.FirstOrDefault(p => !PositionHeld(r.Station, p.Name));
            if (def is null)
            {
                if (r.Position is null && r.Role is null) return No<CheckInInfo>(RefusalCode.CabinFull, $"Every position of {r.Station} is taken.");
                if (r.Position is null) return No<CheckInInfo>(RefusalCode.CabinFull, $"No free {r.Role} position at {r.Station}.");
                return No<CheckInInfo>(RefusalCode.UnknownPosition, $"{r.Station} has no position '{r.Position}'.");
            }
            var holder = _checkIns.FirstOrDefault(c => Live(c) && c.Info.Station == r.Station && c.Info.Position?.Name == def.Name);
            if (holder is not null)
                return No<CheckInInfo>(RefusalCode.PositionTaken, $"The {def.Name} position of {r.Station} is taken by {holder.TraineeName} since {holder.Info.CheckedInUtc.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)}.");
            if (!def.Seen) return No<CheckInInfo>(RefusalCode.PositionHardwareNotSeen, $"The {def.Hardware} of {r.Station} is not connected.");
            position = new PositionInfo(def.Name, def.SeatStation, def.VehicleSeat, def.Hardware, def.Seen);
        }
        else if (r.Position is not null)
            return No<CheckInInfo>(RefusalCode.UnknownPosition, $"{r.Station} has no position '{r.Position}'.");

        // ⭐ CE-4735 (E-43 layer ③, user 2026-11-30 "per concrete device") — the check-in's params are keyed by REPLICA id (a cabin's by POSITION, E-56): never one blob for every device
        if (DeviceParamsLayers.ShapeProblem(r.Params, r.Replicas, position?.Name) is { } paramsWhy) return No<CheckInInfo>(RefusalCode.InvalidInput, paramsWhy);

        // ⭐ CE-4737 (stations §23 LK-1) — the links this check-in declares: pairs of its OWN replicas
        if (LinksProblem(r.Links, r.Replicas) is { } linksWhy) return No<CheckInInfo>(RefusalCode.InvalidInput, linksWhy);

        // ⭐ CE-2522 (stations §24 PK-1a) — the drone a station replica commands: SHAPE only (the service has no world; the deploy server answers every world question)
        if (ControlsProblem(r.Controls, r.Replicas) is { } controlsWhy) return No<CheckInInfo>(RefusalCode.InvalidInput, controlsWhy);

        // replicas: all checked before one is held (a refusal holds nothing)
        var infos = new List<ReplicaInfo>();
        foreach (string id in r.Replicas ?? Array.Empty<string>())
        {
            var rep = _stations.Replica(id);
            if (rep is null) return No<CheckInInfo>(RefusalCode.UnknownReplica, $"Replica '{id}' is unknown.");
            if (!rep.Active) return No<CheckInInfo>(RefusalCode.ReplicaInactive, $"Replica {id} is out of service.");
            var holder = _checkIns.FirstOrDefault(c => Live(c) && c.Info.Replicas.Any(x => x.Id == id));
            if (holder is not null)
                return No<CheckInInfo>(RefusalCode.ReplicaBusy, $"{rep.Kind} replica {id} is held by {holder.TraineeName} at {holder.Info.Station} since {holder.Info.CheckedInUtc.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)}.");
            // ⭐ CE-4730 (stations §23 RS-1 / RS-3, E-28) — a virtual replica is always seen; any other must have been heard by the station
            if (rep.NeedsHearing)
            {
                if (_sightings is null) return No<CheckInInfo>(RefusalCode.ReplicaNotSeen, $"{rep.Kind} replica {id} is not seen: this host has no replica sighting source.");
                if (!_sightings.Seen(r.Station, id)) return No<CheckInInfo>(RefusalCode.ReplicaNotSeen, $"{rep.Kind} replica {id} is not seen at {r.Station}: nothing has been heard from it.");
            }
            infos.Add(new ReplicaInfo(id, rep.Kind, rep.DeviceType, rep.Driver, rep.Calibration, DeviceParamsLayers.ForReplica(rep.Params, r.Params, id), true, Weapon: rep.Weapon > 0 ? rep.Weapon : null));   // ⭐ CE-3510 — and the weapon it stands for   // ⭐ CE-4735 — the replica's own ← the check-in's for it
        }

        // his session: the one he already has at this station, or a new one (no PIN at the station: E-7)
        var now = _clock.UtcNow;
        var session = live ?? new SessionState { Token = Id("s-"), TraineeKey = t!.Key, Station = r.Station, Created = now, LastUsed = now };
        session.LastUsed = now;
        _sessions[session.Token] = session;
        string ci = Id("ci-");
        session.CheckInId = ci;
        var info = new CheckInInfo(r.RequestId, ci, session.Token, r.Station, InfoOf(t!), infos.ToArray(), position, r.Mode, "ready", now, r.Links is { Length: > 0 } ? r.Links : null, r.Controls is { Length: > 0 } ? r.Controls : null);
        _checkIns.Add(new CheckInRec { Seq = ++_checkInSeq, Info = info, Phase = CheckInPhase.Open, TraineeKey = t!.Key, TraineeName = info.Trainee.DisplayName, SessionToken = session.Token });
        return Result<CheckInInfo>.Success(info);
    }

    /// <summary>⭐ CE-2522 PK-1a — null when every <paramref name="controls"/> entry names a replica of THIS request, once, with a drone id above 0; else the sentence naming it.</summary>
    internal static string? ControlsProblem(ControlPick[]? controls, string[]? replicas)
    {
        if (controls is null || controls.Length == 0) return null;
        var own = new HashSet<string>(replicas ?? Array.Empty<string>(), StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var c in controls)
        {
            if (c is null || string.IsNullOrEmpty(c.Replica)) return "controls: an entry names no replica.";
            if (!own.Contains(c.Replica)) return $"controls: '{c.Replica}' is not one of this check-in's replicas.";
            if (!seen.Add(c.Replica)) return $"controls: '{c.Replica}' is named twice.";
            if (c.Entity <= 0) return $"controls: '{c.Replica}' names drone {c.Entity}: a drone's network id is above 0.";
        }
        return null;
    }

    /// <summary>⭐ CE-4737 LK-1 / LK-3 — null when <paramref name="links"/> are pairs of two DIFFERENT replicas of <paramref name="replicas"/> (this request's), no pair twice, each replica in at most two; else the sentence naming the pair.</summary>
    private static string? LinksProblem(string[][]? links, string[]? replicas)
    {
        if (links is null || links.Length == 0) return null;
        var own = new HashSet<string>(replicas ?? Array.Empty<string>(), StringComparer.Ordinal);
        var count = new Dictionary<string, int>(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var link in links)
        {
            if (link is not { Length: 2 }) return $"links: a link is a PAIR of replica ids, not [{string.Join(", ", link ?? Array.Empty<string>())}].";
            string a = link[0], b = link[1], pair = $"[{a}, {b}]";
            if (string.Equals(a, b, StringComparison.Ordinal)) return $"links: {pair} links a replica to itself.";
            if (!own.Contains(a) || !own.Contains(b)) return $"links: {pair} names a replica that is not in this check-in's replicas.";
            if (!seen.Add(string.CompareOrdinal(a, b) < 0 ? a + "\0" + b : b + "\0" + a)) return $"links: {pair} is declared twice.";
            foreach (var id in link)
                if (count.TryGetValue(id, out int n) && n >= 2) return $"links: {pair} would give {id} a third link (a device has two link slots).";
                else count[id] = n + 1;
        }
        return null;
    }

    private bool PositionHeld(string station, string position) =>
        _checkIns.Any(c => Live(c) && c.Info.Station == station && c.Info.Position?.Name == position);

    public Task<Result<CheckInInfo>> WaitCheckIn(string station, string? after = null, CancellationToken ct = default)
    {
        lock (_gate)
        {
            Sweep();
            if (_stations.Station(station) is null) return Task.FromResult(No<CheckInInfo>(RefusalCode.UnknownStation, $"Station '{station}' is unknown."));
            long afterSeq = after is null ? 0 : _checkIns.FirstOrDefault(c => c.Info.CheckIn == after)?.Seq ?? 0;   // an unknown id = from the start
            var ready = _checkIns.FirstOrDefault(c => Live(c) && c.Info.Station == station && c.Seq > afterSeq);   // the list is in creation order: the OLDEST open one after the cursor
            if (ready is not null) return Task.FromResult(Result<CheckInInfo>.Success(ready.Info));

            var tcs = new TaskCompletionSource<Result<CheckInInfo>>(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiters.RemoveAll(w => w.Tcs.Task.IsCompleted);
            _waiters.Add(new Waiter(station, afterSeq, tcs));
            if (ct.CanBeCanceled) ct.Register(() => tcs.TrySetCanceled(ct));
            return tcs.Task;
        }
    }

    // ───────────────────────────── closing (replicas are freed HERE only, TST-15) ─────────────────────────────

    /// <summary>Closes the check-in: the replicas are free (they are held only by live check-ins), his session ends, and attempts he never recorded are written Aborted.</summary>
    private ClosedAttempt? Close(CheckInRec c, CheckInPhase to, string attemptReason)
    {
        Move(c, to);
        c.ClosedUtc = _clock.UtcNow;
        ClosedAttempt? closed = null;
        foreach (var a in _started.Values.Where(a => !a.Done && a.Session == c.SessionToken).ToList())
        {
            WriteClosed(a, Outcome.Aborted, attemptReason, c.ClosedUtc);
            closed ??= new ClosedAttempt(a.Id, Outcome.Aborted, attemptReason);
        }
        _sessions.Remove(c.SessionToken);
        return closed;
    }

    public Result<CheckOutResult> CheckOut(string checkIn, string reason)
    {
        lock (_gate)
        {
            Sweep();
            var c = _checkIns.FirstOrDefault(x => x.Info.CheckIn == checkIn);
            if (c is null) return No<CheckOutResult>(RefusalCode.NotCheckedIn, $"There is no check-in '{checkIn}'.");
            if (!Live(c)) return No<CheckOutResult>(RefusalCode.CheckedOut, $"{checkIn} is already closed.");
            var closed = Close(c, CheckInPhase.CheckedOut, "left the lane");
            return Result<CheckOutResult>.Success(new CheckOutResult(checkIn, c.ClosedUtc, c.Info.Replicas.Select(x => x.Id).ToArray(), closed));
        }
    }

    /// <summary>Open → Refused (the deploy server or an instructor turns a check-in down). Not on the contract; legal only from Open.</summary>
    public Result<bool> RefuseCheckIn(string checkIn, string reason)
    {
        lock (_gate)
        {
            Sweep();
            var c = _checkIns.FirstOrDefault(x => x.Info.CheckIn == checkIn);
            if (c is null) return No<bool>(RefusalCode.NotCheckedIn, $"There is no check-in '{checkIn}'.");
            if (!CanMove(c.Phase, CheckInPhase.Refused)) return No<bool>(RefusalCode.InvalidInput, $"A check-in that is {c.Phase} cannot be refused.");
            Close(c, CheckInPhase.Refused, "check-in refused");
            return Result<bool>.Success(true);
        }
    }

    public Result<CheckInInfo> ValidateCheckIn(string checkIn, string station)
    {
        lock (_gate)
        {
            Sweep();
            var c = _checkIns.FirstOrDefault(x => x.Info.CheckIn == checkIn);
            if (c is null) return No<CheckInInfo>(RefusalCode.NotCheckedIn, $"There is no check-in '{checkIn}'.");
            if (!Live(c)) return No<CheckInInfo>(RefusalCode.CheckedOut, $"{checkIn} has been closed.");
            if (c.Info.Station != station) return No<CheckInInfo>(RefusalCode.CheckInElsewhere, $"{checkIn} is checked in at {c.Info.Station}, not {station}.");
            return Result<CheckInInfo>.Success(c.Info);
        }
    }

    /// <summary>⭐ FS-G6 FR-4 — records replica <paramref name="replicaId"/> of the live check-in LOST or back (<see cref="ReplicaInfo.Lost"/>); idempotent.</summary>
    public Result<bool> ReportReplica(string checkIn, string replicaId, bool lost)
    {
        lock (_gate)
        {
            Sweep();
            var c = _checkIns.FirstOrDefault(x => x.Info.CheckIn == checkIn);
            if (c is null) return No<bool>(RefusalCode.NotCheckedIn, $"There is no check-in '{checkIn}'.");
            if (!Live(c)) return No<bool>(RefusalCode.CheckedOut, $"{checkIn} has been closed.");
            if (c.Info.Replicas.All(r => r.Id != replicaId)) return No<bool>(RefusalCode.UnknownReplica, $"{checkIn} does not hold replica '{replicaId}'.");
            c.Info = c.Info with { Replicas = c.Info.Replicas.Select(r => r.Id == replicaId ? r with { Lost = lost } : r).ToArray() };
            return Result<bool>.Success(true);
        }
    }

    /// <summary>Whether the live check-in holding the replica has it reported lost (CE-4727's cue <c>replica(id).lost</c>); null when nobody holds it.</summary>
    public bool? ReplicaLost(string replicaId)
    {
        lock (_gate)
        {
            Sweep();
            return _checkIns.FirstOrDefault(c => Live(c) && c.Info.Replicas.Any(x => x.Id == replicaId))?.Info.Replicas.First(x => x.Id == replicaId).Lost;
        }
    }

    public Result<bool> ReportDeparture(string checkIn, string reason)
    {
        lock (_gate)
        {
            Sweep();
            var c = _checkIns.FirstOrDefault(x => x.Info.CheckIn == checkIn);
            if (c is null) return No<bool>(RefusalCode.NotCheckedIn, $"There is no check-in '{checkIn}'.");
            if (Live(c)) Close(c, CheckInPhase.CheckedOut, "station lost");
            return Result<bool>.Success(true);   // idempotent
        }
    }
}
