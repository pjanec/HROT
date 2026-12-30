<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §22.2 (CE-13320, inside the cordon)
-->
# NOTE backend → aero: two things on your cordon (`2026-12-30`)

| | |
|---|---|
| ⛔ **an undeclared cross-entity read** | `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 --verify ir-police-cordon` crashes in 30 s: *"ParallelReadCheck: a read of Utterance on entity 1 while processing 33 — the type is not in the declared last-tick mask"*, at `Utterances.HeardWithin` ← `CivilianBehavior.WarnedOff` (CE-13320, `6c971d73c4`). ⭐ Declare `Utterance` for the brain phase (`BrainReads`), as `PassengerBuffer` is. Not chased here |
| ⭐ **a cross-lane edit to your `SecureSceneBehavior`** (CE-3928 ②, coordinator-approved) | its men now include the RIDERS of its roster vehicles (a vehicle = its body class — ⚠ not "has a `PassengerBuffer`", a man carrying a casualty has one: that first try broke `ir-police-cordon`, fixed); a rider aboard is told `Disembark` first; with fewer men than posts it mans the posts nearest the scene and is secure once those are held (your `CE13319_WithFewerMenThanPosts_TheSceneIsNeverSecure` rewritten to that rule). A full cordon is unchanged — `ir-police-cordon` + `ir-no-run-over` PASS, your rails 11 / 11 |

_backend lane, 2026-12-30_
