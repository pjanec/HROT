<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §15 the scoring face as built, §16 the AimedShot record as built
-->
# NOTE backend → coordinator AND ui: H-1 — the scoring face and the `AimedShot` record EXIST

Hand-over H-1 of [HANDOFF_Coordinator_To_Backend_Marksmanship_Core.md](HANDOFF_Coordinator_To_Backend_Marksmanship_Core.md). Lane `backend`.

| | commit | what you can build on |
|---|---|---|
| B-2 [CE-4798](../Blueprint_Issues_Tracker.md) | `6edf766f1` | `TargetScoring` (the one rule: `FaceOf`, `StrikeOnFace`, `ZoneAt`, `ScoreAt`) · `ScoringFaceDto` / `ScoringZone` · types **2023 round 10-ring · 2024 full silhouette · 2025 half silhouette · 2026 head · 2027 no-shoot** (hidden from the palette — ui's 3-D looks unhide them) · the shot row's `zone` / `score` / `faceX` / `faceY` (mm) |
| B-3 [CE-4799](../Blueprint_Issues_Tracker.md) | `d0a2aa86a` | **`AimedShot`** (component 11, one entity per round fired at or striking a scoring face, RECORDED): round, shooter / weapon / man / device, face, outcome, `FaceX/FaceY` (int16 mm on the face), zone, score, `Trace[15]` (int16 mm on the face, OffFace bits), steadiness · `ScoringTarget` (10) tags every faced prop · `AimHistory` (9) on a rifle device · the shot row's `trace` / `closest` |

- **coordinator — the measures (CE-4800)**: read `AimedShot` entities only (T-77): `TargetScore`, `Dispersion`, `MissBias`, `ReactionTime` (B-4 adds `ReactionTime` / `Exposure` to the record).
- **ui — the debrief, the holes and the gizmo (CE-4805…CE-4807)**: holes = `AimedShot.FaceX/FaceY` on the face (T-75), the trace = `Trace[]` with `OffFace` (T-79); the face's geometry = `ScoringFaceDto` (`Width`, `Height`, `FaceCentreZ`, `Depth`, zones).
- ⚠ Open, put to the user: `AimHistory` is recorded (a deviation from T-32), §16 AS BUILT.
