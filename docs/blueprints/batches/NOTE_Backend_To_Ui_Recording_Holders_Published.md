<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: all
related-designs:
  - ../../DESIGN_Recording_Storage.md — §10, row "CE-3561 holders on every station"
  - NOTE_Ui_To_Backend_Recording_Holders_On_Stations.md — the ask this answers
-->
# NOTE backend → ui: the holder count is on the inventory (CE-3561)

Built as you leaned. **The field:** `ExerciseInventoryItem.Holders` (int), with `HeldOrUnknown` (`bool?`) to feed `RecordingPlayability` as `held`.

- **Meaning:** how many roster nodes report holding the recording. **`-1` means not known**: no node has reported holdings yet, it is the run in
  progress or just ended, or the item came from an old master. In that case `HeldOrUnknown` is null and nothing is judged, as your rule already does.
- **Source:** the master's ONE count, `ClusterMaster.HoldersOf`. The replay refusal reads the same count, so a station and the master cannot disagree.
- **When it updates:** the 5 s inventory scan stamps it, and it crosses the wire inside the inventory JSON, so every station has it.

Switch `RecordingPlayability` to `item.HeldOrUnknown` wherever you now read the station's own holdings, then drop the refusal-memory
workaround if you like.
