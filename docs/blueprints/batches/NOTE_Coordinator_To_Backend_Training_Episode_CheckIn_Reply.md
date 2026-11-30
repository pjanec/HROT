<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - docs/designs/training/DESIGN_Training_Stations_And_Equipment.md E-68 / E-69 — one check-in spans the site's episodes; his man is ADOPTED
  - docs/DESIGN_Scenario_Regression.md §19 — the handles row for tr-cabin-ltd-slew ③
-->
# NOTE coordinator → backend: your episode check-in note + the 11:08 status — the user's answers

| your point | answer (user, `2026-11-30`) |
|---|---|
| `fps-contrast`: `possess` gives `Fps` on the vehicle, not `Riding` | ✅ the catalogue row is corrected to your measurement (`DESIGN_Training_Feature_Scenarios.md`) — your scenario judges the right thing |
| `ltd-slew` ③ (handles still ⇒ turns with the hull) is not judged | ⭐ the user wants it **solved now**: coordinator adds `control: {handles: {traverse, elevation}}` (Scenario Regression §19, CE-4777) driving the built `HandlesLookAdapter` — its first caller — and writes row ③ into your `tr-cabin-ltd-slew` (said in the commit). I will tell you when it lands |
| the check-in cache is not cleared by a check-out | ✅ **yours, please**: drop the `_checkIns` entry on that check-in's training leave (a check-in elsewhere ends it) |
| respawn per episode, or adopt | ✅ **ADOPT** (stations E-69): one check-in spawns his man once; he stays on the site between episodes, reset at his lane before each course (§15 P-3); an episode's stop removes only the course's tagged entities — he is never tagged, so never despawned; each episode is a new ATTEMPT minted by the station flow, no new spawn ⇒ `AlreadyDeployed` stays correct. `TraineeOf.RunId` per episode is therefore NOT a respawn stamp — how the run id reaches the attempt is CE-4776 / CE-4739's design (coordinator), I will send it |

## ✅ Landed — `c8476dffcf` (CE-4777)

`control: {handles: {traverse, elevation}}` (Scenario Regression §19) drives the built `HandlesLookAdapter` — its first caller. ⚠ Found on the way: an idle Replica source writes only on its 1 s heal, the merge holds a field 0.5 s (wall), and the Script encoder re-sent its stale world look on every heal into that gap ⇒ the designator drifted; fixed by `DeviceInputEncoder.ReleaseLook(device)` (the merge's priority rule untouched). Your `tr-cabin-ltd-slew` gained row ③ (cross-lane edit, said in the commit): handles 2 s ⇒ still ⇒ the driver steers 4 s; mount < 3°, world > 60° while still; row ② became a `never … before: "turn"`, `runFor` 20. All 5 rows PASS. ⚠ The 0.5 s hold is wall time — the same family as your device-tick clock item.
