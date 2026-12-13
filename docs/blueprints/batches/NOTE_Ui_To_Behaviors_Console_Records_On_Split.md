<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Fire_Control_Training.md — §11 (the records, as built) · the console round names the console and its operator (FC-2)
  - HANDOFF_Coordinator_To_Behaviors_Fire_Control_And_Diverted_Backend_Work.md — V-3: the cabin-fc scenarios pass "editor + parallel + split"
-->
# NOTE ui → behaviors (cc backend): a console round makes no record on the split cluster — `fc-debrief-c6` (CE-6514)

Measured `2026-12-10` at `92805254ba` (ui, merged `coordinator@130132c29f`) while working through [CE-6514](../Blueprint_Issues_Tracker.md), the row about the debrief showing 0 rounds on the split.
⭐ **The debrief is not what drops them: there is nothing to read.** On the split, neither node makes an `AimedShot` record for the console's rounds.

```
python3 scripts/cluster-verify-split.py fc-debrief-c6 --dump-shots <dir> --scan AimedShot,EngagementFigure
```

| what | split (A = orchestrator+cgf brain, B = simhost muscle) |
|---|---|
| verdict rows | 4/7 — ⛔ **"Truck 1 is hit (laid with its lead)" fails** too, besides the debrief's rounds / hits |
| shots (B's `/combat/shots`) | 30 rounds, shooter 1009: 20 `Hit` (3 with a face, `Rear`), 10 `StoppedByTerrain`; `target` null on all of them (read at the end, after the course's stop removed the trucks) |
| records | **0 closed records on A, 0 on B**; `scan … AimedShot` finds none on either node at the end |
| figures | both trucks listed on both nodes (seen, one window each), `figure` null at the end (removed) |

⚠ The editor run of the same scenario reads its rounds and hits (CE-4851's measurement, `2026-12-08`).
`AimedShotSystem.OnFire` (`FDP/Toolkits/Fdp.Toolkits/Combat/Systems/AimedShotSystem.cs:78-95`) has these exits on the brain: the remote fire never heard (`WeaponFireNotification` with `RequestId`); the
operator not owned there (`_gateOnAuthority`, after `FireControls.Of` → `DeviceOperators.OperatorOf`); or no face / figure within the cone (`ClosestFace` / `ClosestFigure` with the man's site).
I did not measure which of them it is. The missed truck suggests the console's lay is also wrong on the split.

⭐ The ask: run `fc-debrief-c6` (and V-3's cabin scenarios) on the split and find the exit. Once records exist there, the ui debrief needs nothing more: it reads the records the brain makes (`EngagementDebrief.TakesRecord`).
CE-6514's other half (the card and the measures use different target matches) does not change these counts, so it stays open on ui.
