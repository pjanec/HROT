using System;
using System.Collections.Generic;

namespace Hrot.Orchestrator;

/// <summary>
/// ⭐ CE-4330 ③ fact ③ (docs/DESIGN_Recording_Storage.md §7.2) — which node holds which exercise: each node's heartbeat carries the exercise recordings in its OWN staging
/// (<c>NodeHeartbeatEvent.LocalRecordings</c>, <c>"&lt;exerciseGuid&gt;:&lt;totalBytes&gt;"</c> each); the master keeps the latest set per node id, so it knows who needs an import (and which nodes an archive can be asked of).
/// ⛔ The heartbeat is frequent: a beat whose list equals the last one costs one comparison and allocates nothing — the set is re-parsed only when the list CHANGED.
/// </summary>
public sealed partial class ClusterMaster
{
    private sealed class NodeHoldings
    {
        public List<string>? Raw;
        public readonly Dictionary<Guid, long> Bytes = new();
    }

    private readonly Dictionary<int, NodeHoldings> _holdings = new();

    /// <summary>Remembers the recordings node <paramref name="nodeId"/> reported on its heartbeat (null / empty = none).</summary>
    private void NoteLocalRecordings(int nodeId, List<string>? reported)
    {
        if (!_holdings.TryGetValue(nodeId, out var h))
        {
            if (reported == null || reported.Count == 0) return;   // nothing held, nothing known: no entry
            _holdings[nodeId] = h = new NodeHoldings();
        }
        int hn = h.Raw?.Count ?? 0, rn = reported?.Count ?? 0;
        bool same = hn == rn;
        for (int i = 0; same && i < rn; i++) same = string.Equals(h.Raw![i], reported![i], StringComparison.Ordinal);
        if (same) return;                                          // the common beat: nothing changed
        h.Raw = rn == 0 ? null : new List<string>(reported!);
        h.Bytes.Clear();
        for (int i = 0; i < rn; i++)
        {
            string entry = reported![i];
            int colon = entry.IndexOf(':');
            if (colon <= 0 || !Guid.TryParse(entry.AsSpan(0, colon), out var id)) continue;   // a malformed entry is skipped, not a throw
            long.TryParse(entry.AsSpan(colon + 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long bytes);
            h.Bytes[id] = bytes;
        }
    }

    /// <summary>
    /// The nodes that report holding exercise <paramref name="exerciseId"/> in their own staging, ascending by node id — only nodes still in the roster (a node that left holds nothing the master can ask of).
    /// A new list per call (the callers are the storage job's decisions, not a frame loop).
    /// </summary>
    public IReadOnlyList<Fdp.Core.NodeId> NodesHolding(Guid exerciseId)
    {
        var nodes = new List<Fdp.Core.NodeId>();
        foreach (var kv in _holdings)
            if (kv.Value.Bytes.ContainsKey(exerciseId) && _roster.ActiveNodes.ContainsKey(kv.Key)) nodes.Add((Fdp.Core.NodeId)kv.Key);
        nodes.Sort((a, b) => a.Value.CompareTo(b.Value));
        return nodes;
    }

    private readonly HashSet<Guid> _nasCopies = new();

    /// <summary>⭐ CE-3561 — remembers the exercises the inventory says the NAS has ANY copy of (complete or not): those can still be imported, so a replay of them is never refused here.</summary>
    private void NoteNasCopies(Fdp.Toolkit.Orchestration.AssetInventoryUpdateEvent inv)
    {
        _nasCopies.Clear();
        Add(inv.ArchivedExercises); Add(inv.UnarchivedLocalExercises); Add(inv.LocalExercises);
        void Add(Fdp.Toolkit.Orchestration.ExerciseInventoryItem[]? items)
        {
            if (items == null) return;
            for (int i = 0; i < items.Length; i++)
                if (items[i].NasState != Fdp.Toolkit.Orchestration.ArchiveNasState.None) _nasCopies.Add((Guid)items[i].ExerciseId);
        }
    }

    /// <summary>
    /// ⭐ CE-3561 — why a replay of <paramref name="exerciseId"/> cannot show anything, or null when it can (or the master cannot tell): NO node in the roster reports holding
    /// its recording (fact ③) and the NAS has no copy to import. ⛔ Before, it was accepted and every node "listened" (R-4012) over nothing — an empty world on a timeline
    /// of 0 s (unreal-ig, 2026-12-09: 119 of 139 listed exercises had been pruned). Not judged while no node reports holding anything (the facts are not in yet, or a
    /// host that reports none), nor for the run this cluster is on or has just ended (its folder may not have been scanned yet).
    /// </summary>
    internal string? ReplayHasNoRecording(Guid exerciseId)
    {
        if (Fdp.Toolkit.Orchestration.RecordingMounts.Of(exerciseId) != null) return null;   // ⭐ CE-13467 — opened by its path, outside every node's staging
        int holders = HoldersOf(exerciseId);
        if (holders < 0) return null;
        // ⭐ the ONE playability rule + the ONE wording (Fdp.Toolkits): every surface that greys a recording reads the same
        return Fdp.Toolkit.Orchestration.RecordingPlayability.Reason(exerciseId,
            _nasCopies.Contains(exerciseId) ? Fdp.Toolkit.Orchestration.ArchiveNasState.Incomplete : Fdp.Toolkit.Orchestration.ArchiveNasState.None, holders > 0);
    }

    /// <summary>
    /// ⭐ CE-3561 (ui's ask) — how many nodes of the roster report holding <paramref name="exerciseId"/>, or <b>-1 when the master cannot tell</b>: no node reports
    /// holding anything (the facts are not in yet, or a host that reports none), or it is the run this cluster is on or has just ended (its folder may not be
    /// scanned yet). The ONE count behind both the refusal above and the inventory's <c>ExerciseInventoryItem.Holders</c>, so a station and the master never
    /// judge a recording differently. Called by the 5 s inventory scan and a replay request, never per frame.
    /// </summary>
    public int HoldersOf(Guid exerciseId)
    {
        if (exerciseId == Guid.Empty || exerciseId == _activeExerciseId || exerciseId == _currentExerciseId) return -1;
        bool anyReported = false; int holders = 0;
        foreach (var kv in _holdings)
        {
            if (kv.Value.Bytes.Count == 0 || !_roster.ActiveNodes.ContainsKey(kv.Key)) continue;
            anyReported = true;
            if (kv.Value.Bytes.ContainsKey(exerciseId)) holders++;
        }
        return anyReported ? holders : -1;
    }

    /// <summary>⭐ CE-3561 ui half — <see cref="ReplayHasNoRecording"/> for a surface on THIS host (the Orchestrator's panel and run choice, which sit beside the master and so know every node's holdings): why a replay of
    /// <paramref name="exerciseId"/> would be refused, or null.</summary>
    public string? ReplayRefusalFor(Guid exerciseId) => ReplayHasNoRecording(exerciseId);

    /// <summary>The bytes node <paramref name="nodeId"/> reports for exercise <paramref name="exerciseId"/>, or null when it reports none.</summary>
    public long? HeldBytes(int nodeId, Guid exerciseId)
        => _holdings.TryGetValue(nodeId, out var h) && h.Bytes.TryGetValue(exerciseId, out var b) ? b : null;
}
