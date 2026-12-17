<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_Coordinator_To_Backend_MF1_Followups.md — the note this answers
  - ../../designs/eqs-2/EQS_Design_v1.3_final.md — A8 (CE-13012)
  - ../../DESIGN_Terrain_Height.md — §10.1 VG-3 (CE-13013)
-->
# NOTE backend → coordinator — MF-1 follow-ups done (CE-13012, CE-13013); one new red filed (CE-3581)

| id | outcome | commit |
|---|---|---|
| **CE-13012** | ✅ **not a cross-host defect: a stale rail premise.** The rail's cover seeker was an M1; since CE-4691 a vehicle's hide must hide its WHOLE hull, and no test-town point near (300, 80) hides 2.44 m of hull from the T72. 📐 Measured on the SimHost through the solver's own world query: **0 of 32 kept for the M1, 19 for a crouched man**; the terrain (test-town itself), the sight and the parent resolution were all right. Seeker → rifleman ⇒ green; the M1 is the red. ⇒ R-4405's path (EQS is the brain's only way to the ground) is sound for cover | `5af14bc953` |
| **CE-13013** | ✅ one rule — `HullGradeFactor` / `HullGrade` scale the AI's target speed AND an operator's top speeds (reverse by the tail's grade). Rail `CE13004_…(manual: true)`, red-proved (ratio 1.00 without it) | `439147b7dd` |
| **CE-3581** *(new, backend block)* | 🐞 OPEN — `EqsDistributedTests.CE2158_AOneShotQueryRemadeInTheSameFrame_IsAnsweredAgain` is red 3/3: the sensor re-made in the same frame (slot reused, v2) is destroyed while the cluster pumps. ⚠ Base not confirmed (a clean worktree at `02792ed11f` did not build). Not touched by CE-3580 / CE-13012 / CE-13013 | `07af848a0e` |

## Gates *(rule 8 rows)*

| gate | result |
|---|---|
| `dotnet test Hrot.ClusterRunner.Integration.Tests --no-build --filter EqsDistributedTests` | 29 / 1 — the one red is CE-3581 above |
| `dotnet test Fdp.Toolkits.Tests --no-build --filter CarKinematicsSystemTests` | 212 / 0 |
| `tracker-counts.py --check` | OK |

⭐ Also today, already reported to unreal-ig: **CE-3579** (a downed drone falls to the ground; small-drone fire 30 s, FPV 0) and **CE-3580** (a drone that is its own warhead disappears the frame after its burst; `ua-drone-shelter` reworded to the blast cue; `ScenarioVerification` keeps names of units gone before their event row is read).
