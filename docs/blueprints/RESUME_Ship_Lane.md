<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §1 — START HERE. The live row and its exact next step. Everything below §1 is context you only need if §1's step is blocked
stale-below: §5 is HISTORY (finished rows, kept for their lessons) — do not read it to find what to do next
known-rot: none
known-conflict: none
related-designs:
  - ../designs/naval/DESIGN_Vehicles_With_Decks.md — the OWNING design for CE-13394; its last four sections are this row's evidence, two of them CORRECTIONS of ship's own claims
  - batches/STEER_Coordinator_To_Ship_CE13394_Ruling_B_Withdrawn.md — the live instruction; ruling B is WITHDRAWN
  - batches/NOTE_Ship_To_Coordinator_CE13394_Abreast_At_The_Lip.md — what the coordinator has been told
  - ../RUNBOOK_Replay_Analysis_Over_Http.md — the method that produced the finding (R-4475); use it before instrumenting anything
  - batches/STATUS_Ship_Queue.md — the queue; rewrite it at every push
-->
# RESUME — the **ship** lane *(branch `ship`)*

## 1. ⭐⭐⭐ START HERE — the queue is empty *(`2027-01-02` 16:00; last closed CE-13487 / CE-13490)*

**Idle, waiting for a handoff.** State: [STATUS_Ship_Queue](batches/STATUS_Ship_Queue.md). Look for `HANDOFF_* / STEER_* / NOTE_Coordinator_To_Ship_*` on `origin/coordinator`.

| closed last | where it is described |
|---|---|
| CE-16047 people walk round a vehicle that stands, and a landed aircraft | [Motion Domains §5n](../designs/motion-models/DESIGN_Motion_Domains.md) |
| CE-13447 through the doors, never beside the vehicle; the `pops` check | [Vehicle Appearance §6h.3](../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md) |
| CE-13421 the APC's rear · CE-13403 the patrol showcase · CE-16044 / 46 / 48 / 49 | [report](batches/NOTE_Ship_To_Coordinator_Patrol_Showcase_And_Apc_Ramps.md) |

⚠ Known and left: a man boarding from more than 2.5 m from his door, or half in when the vehicle is driven off, is in his seat at once (§6h.3, as built).

⭐ Habits that cost time here: check `git status` for `UU` BEFORE `git add -A` in a merge · never rebuild `Hrot.ClusterRunner` while a scenario runs from its bin (use a second worktree) · a red is "old" only after the same scenario ran on the commit before.

## 2. ⛔⛔⛔ TWO RETRACTED CLAIMS OF SHIP'S — **never quote them**
| # | ship asserted | the truth |
|---|---|---|
| 1 | *"no production file knows both `DoorState` and `VehicleOpenings`"* | 🔴 **FALSE.** `FrameDoors.cs` holds both; **three** production files under `Terrain/` do. ⚠ A `grep -rln` piped into another `grep -ln` was read as an absence — **an absence in a pattern is not an absence in the repo** |
| 2 | *"the ramp is a door; `DoorPassageSystem` blocks them"* | 🔴 **FALSE** (see the table above). ⚠ Reached from *"`FailBlocked` has two callers, one is the door system"* — **an explanation that FIT, never checked.** The coordinator's ruling B rested on claim 1 |

⭐ **`CE-3757` already bridges the two** in `FrameDoors.StatesOf` (*"a door that IS the vehicle's opening has no door entity: its state is the vehicle's"*) — ⛔ so anything that "publishes a ramp as a door" would be a SECOND answer beside it.

## 5. ⛔ HISTORY — finished rows, kept for their lessons

### The CE-13394 probe and the queue of `2026-12-31` (finished)

#### was §1 — the live row

🔒 **`CE-13394` — men jam on a landing craft's bow ramp.** Row is **`🟡 BUILDING (ship)`**; ⛔ **NO CODE IS WRITTEN.** Cause is NARROWED, not found.

### ⭐⭐ The ONE next step
> **Measure the walkable width at `y ≈ 697.5` against the infantry agent radius**, and whether the two stalled men are each other's avoidance partner.

⭐ That is the only load-bearing unknown. Everything else on this row is either measured or ruled out.

### 📐 What the recording already proved *(frame 7450 of `nv-landing-craft-jeep`, just before the failure)*
| trooper | position | progress | speed |
|---|---|---|---|
| T1 | `(301.9, 711.5, +0.4)` | 11.2 | 0.91 ✅ |
| T2 | `(302.0, 698.8, **−0.3**)` | 12.3 | 1.77 ✅ |
| 🔴 **T3** | `(301.3, **697.5**, **+0.3**)` | 11.3 | **0.00** |
| T4 | `(301.9, 699.4, **−0.3**)` | 11.5 | 1.79 ✅ |
| 🔴 **T5** | `(300.7, **697.5**, **+0.3**)` | 9.7 | **0.03** |

⇒ 🔒 **everyone who gets away has DESCENDED to `z ≈ −0.3`; both stalled men are still at `z +0.3`, same y, 0.6 m apart — ABREAST AT THE LIP.**
⭐ He fails at **frame 7492** (t 38.4 s); progress runs **6735 → ~6933** then stops — ~9 s standing still before the hard failure.

### ⛔⛔ RULED OUT BY MEASUREMENT — **do not re-walk these; each cost a probe**
| ruled out | the measurement that killed it |
|---|---|
| the **door path** / ramp-as-a-door | the stuck trooper has **NO `DoorPassage` component** ⇒ `DoorPassageSystem` never engaged him |
| the **deck / ramp walk** opt-in (`DeckApproach`, `RampLeg`) | `DeckApproach`'s own header says it is A HULL'S PATH; `RampLeg` is vehicles only |
| the **`AllowReplan` flag alone** (arm A) | built and probed atomically ⇒ `F2` stayed red, `0 of 2`. ⚠ The flag IS dead in production (`Flags: 2`, bit 0 unset) — a real defect, just not THIS one |
| the **start height** | 4 troopers raised z 0.32 → 1.2 ⇒ `0 of 1` |

### ⚠ The mechanism is NOT measured
⭐ A navmesh edge too narrow · two agent radii · an avoidance deadlock — **all three fit the snapshot equally.** ⛔ Do not write any of them into a design or a commit as the cause.

### 📄 The live instruction
[`STEER_Coordinator_To_Ship_CE13394_Ruling_B_Withdrawn.md`](batches/STEER_Coordinator_To_Ship_CE13394_Ruling_B_Withdrawn.md) — ⛔ **ruling B (publish the ramp as a `DoorState`) is WITHDRAWN.**
⭐ The coordinator asks for: the recording first (done) → the width measurement (next) → the fix where the cause is, with a rail. ⭐ If the cause lands in another lane's open rows (`scripts/who-has.sh`), **tell the coordinator before building.**

#### was §3: ⭐ How to run the probe that is next
```bash
HROT_DEBUG_API_PORT=8173 dotnet Hrot/Runner/Hrot.ClusterRunner/bin/Debug/net8.0/Hrot.ClusterRunner.dll --mode editor --headless &
P=8173; j(){ curl -s --noproxy '*' -m 60 -H 'Content-Type: application/json' "$@"; echo; }
j -X POST localhost:$P/scenario/load/live -d '{"name":"nv-landing-craft-jeep","waitForReady":true}'   # ⭐ "name", NOT "scenario"; this path RECORDS
j -X POST localhost:$P/sim/play -d '{}'            # let it run ~90 s
j localhost:$P/exercises                            # ⇒ exerciseId
j -X POST localhost:$P/exercises/keep -d '{"exerciseId":"<id>"}'
j -X POST localhost:$P/replay -d '{"exerciseId":"<id>","atSeconds":0,"waitForReady":true}'
j -X POST localhost:$P/replay/search -d '{"condition":{"$type":"PropertyMatch","ComponentType":"NavigationStatus","PropertyPath":"Result","Operator":"Changed"},"networkId":1006,"limit":10}'
j -X POST localhost:$P/replay/seek -d '{"frame":7450}'
j localhost:$P/entities/1006
```
| ⚠ traps hit, all real | |
|---|---|
| ⛔ `/preview/enter` + `/sim/play` **does NOT record** — `/exercises` stays empty. ⭐ Only `POST /scenario/load/live` records |
| ⛔ `/scenario/load/live` takes **`name`**, not `scenario` |
| ⛔ the search condition needs the **`$type` grammar** (`PropertyMatch` / `BehaviorParam`), not `{"field":…,"equals":…}` |
| ⚠ the frustration counters read **zero at the failing frame** — the code zeroes them right after `FailBlocked`; read an earlier frame |
| ⭐ troopers are network ids **1001, 1003, 1004, 1005, 1006** (T1…T5) |

#### was §4: ⭐ The queue behind it
| row | |
|---|---|
| **CE-13403** — ship's showcase | `HANDOFF_Coordinator_To_Ship_S6_Showcase_Nice_City.md` |
| **CE-13324 / CE-13325** — EmergencyRun, the way home | the S4 batch; scenarios `ir-priority-run`, `ir-staging` on `living-town` |
| **CE-16029** second defect | `PositionGeodetic` is all properties, so the serializer takes only fields from value types — ⭐ **only if it breaks a scenario**, else leave it recorded |

⭐ **PARKED** *(take only when the queue is empty)*: **CE-16038** (the freeboard gate let a man onto a 2.13 m deck; ship's hypothesis was measured and FALSIFIED, cause unknown) · **CE-16039** (the 16 m / 80 m flight to a seat far along a long hull; two fixes tried and BOTH reverted — next measure WHY: water polygon, swim navmesh, or `TryInterceptAim`) · **CE-16028/29/30** (open for the user).

| row | the lesson |
|---|---|
| **CE-13372** (a civilian who SEES someone down calls it in) | ⭐ the fixture lied before the code did — `InjuryThresholds` are **per man**; three production changes were chased before the fixture was checked |
| **CE-13373** (a policeman notices on his beat) | ⛔ the first red-proof **PASSED** — with no HQ in the fixture, `Call` returned false either way. ⭐ A red-proof that passes is a broken rail, not a green |
| **CE-16030** (a scenario round-trip restored zero entities) | ⭐ the fixture wrote to `<root>/<id>`; the provider reads `<root>/scenarios/<id>` |
| **CE-16029** (a `NoPreview` component dropped from every save) | ⭐ BUILT and **measured INERT** — no production type benefits today (the candidates are records). ⚠ Three wrong counts (34 → 26 → **10**) are recorded so nobody quotes an early one |
| **CE-13389** (`SolidCollapseTests` red) | ⭐ `Stechovice` is not a committed terrain; guarded |
| ⭐ **`bc-room-clear` blue-on-blue** | NOT ship's — isolated by reverting only ship's change and getting an identical failure. Reported, with the coordinator |
