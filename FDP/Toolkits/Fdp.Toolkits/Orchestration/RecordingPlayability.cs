using System;

namespace Fdp.Toolkit.Orchestration
{
    /// <summary>
    /// ⭐⭐ CE-3561 (docs/DESIGN_Recording_Storage.md §10) — <b>the ONE rule for "can this exercise be played?"</b>: it can when SOME node of the roster holds its recording (fact ③, the heartbeat's
    /// <c>LocalRecordings</c>) OR the NAS has any copy of it (fact ②, <see cref="ExerciseInventoryItem.NasState"/> is not <see cref="ArchiveNasState.None"/> — an incomplete archive can still be imported).
    /// It answers with the REASON in the master's own words (<see cref="NoRecordingReason"/>): the master refuses a replay by it (<c>ClusterMaster.ReplayHasNoRecording</c>), and every surface that lists recordings
    /// for replay greys a row by it — ⛔ no second phrasing. <paramref name="held"/> is tri-state because a STATION sees only its OWN node's holdings (the other nodes' heartbeats reach only the master): <c>true</c> = some
    /// node holds it, <c>false</c> = none does (only the master can say), <c>null</c> = not known here — then nothing is judged.
    /// </summary>
    public static class RecordingPlayability
    {
        /// <summary>The master's refusal text for an exercise nothing can show.</summary>
        public static string NoRecordingReason(Guid exerciseId)
            => $"no node holds a recording of exercise {exerciseId} and the NAS has no copy — its files were removed (retention keeps the newest recordings of a scratch folder) or deleted by hand";

        /// <summary>True when the facts at hand already make the exercise playable: a node holds it, or the NAS has any copy.</summary>
        public static bool KnownPlayable(ArchiveNasState nas, bool? held) => held == true || nas != ArchiveNasState.None;

        /// <summary>Why <paramref name="exerciseId"/> cannot be played (the master's words), or <see langword="null"/> when it can — or when it is not known to be unplayable (<paramref name="held"/> null).</summary>
        public static string? Reason(Guid exerciseId, ArchiveNasState nas, bool? held)
            => held == false && nas == ArchiveNasState.None ? NoRecordingReason(exerciseId) : null;
    }
}
