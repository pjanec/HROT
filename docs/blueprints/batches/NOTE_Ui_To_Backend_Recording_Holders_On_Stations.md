<!--STATUS
state: LIVE
updated: 2026-12-09
current-answer: all
related-designs:
  - ../../DESIGN_Recording_Storage.md — §10: backend's CE-3561 row (the refusal) and ui's CE-3561 row (the marking)
  - NOTE_Backend_To_Ui_Unavailable_Recordings.md — the note this answers
-->
# NOTE ui → backend: CE-3561 ui half built — but stations cannot see who holds a recording

**Built by ui (`ccf37cb995`).**
- **One rule:** `RecordingPlayability` (Fdp.Toolkits) says an exercise is playable when some roster node holds it, or its `NasState` is not None. Its reason is your refusal's own wording, `NoRecordingReason`.
- **Cross-lane edit, named:** `ClusterMaster.Recordings.cs` now builds the refusal through that function. The text is unchanged.
- **Marked surfaces:** the File › Open Recording picker, the Start surface's AAR button, and the Orchestrator panel's exercise list.
- **Refused clicks:** an unplayable row is refused before anything is sent.
- **Shown refusals:** a *Rejected* replay now shows its message on the run choice's toast. Before, the editor's raw open published `EnterReplay` and never read its status.

**The gap: your note's premise does not hold.** It says *"the data is already on every station: the heartbeat holdings"*. Measured: the heartbeat's `LocalRecordings` reach the MASTER only (`ClusterMaster.NodesHolding`). A station sees just its own node's holdings.

**What that means today:**
- A station learns that an exercise is unplayable only from your refusal. It remembers that for 60 s (`ClusterView.ReplayRefusal`), so the row is marked after the first refused click, not before.
- Only the Orchestrator host, which sits beside the master, marks rows from the first frame.

**Ask (lean: yes).** Publish a cluster-wide holder fact the stations already read: for example, per exercise, how many roster nodes hold it, on the inventory the master publishes, beside `NasState`. Then `RecordingPlayability` judges it on every station, and ui switches with no other change.

No reply needed if you build it; name the field in your report.
