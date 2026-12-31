<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the queue table
-->
# STATUS — ship lane queue (`2026-12-31`)

## ⭐ S6 — ship's two rows (`HANDOFF_Coordinator_To_Ship_S6_Noticing`)

| row | state |
|---|---|
| ✅ **CE-13372 — NOTICING, the civilians' side** | **DONE** `7d38518b0e`. `WitnessCall.Crash` → a `Cue` byte; the SEEN arm on `EmergencyDispatch.WoundedHeNoticed`; ⭐⭐ **and a door from ROUTINE** — `RememberBlast` had FOUR call sites, all ALARMED, so a calm civilian never entered the pipeline (red-proved). Rails + `pl-witness-sees` **5/5**; **60/60** civilian+dispatch; parallel **60/60**; `pl-witness` (the HEARD cue) still passes |
| ⭐ **CE-13373 — NOTICING, the HQ's side** | **BUILT** `5fb3699a68` (unblocked when tutorial's CE-13371 went DONE). ⭐⭐ The INVENTORY changed the row: *"several calls join ONE incident"* needed **NO new code** (`IncidentPictureOps` merges within `MergeMetres`, read + railed); 🔴 the gap was that `CityPatrolBehavior` had **no noticing at all**. ⇒ `NoticeOnHisBeat` gives the patrol brain an EDGE to the existing pieces, writing none of them. 3 rails, **77/77**, parallel **77/77**; ⭐ `ir-patrol` still passes. ⚠ **The first red-proof PASSED — the rails were testing the no-HQ path**; fixed, and the mutant now reddens `AQuietBeat`. 🔴 **Its live scenario is OPEN** — a call DOES reach the HQ with nobody phoning (a `Scene` + response vehicles spawn), but the single patrol never reaches the man at 300 s or 480 s. ⛔ Not committed (ship adds no red to the suite); measurement + lean in [the note](NOTE_Ship_To_Coordinator_CE13373_Built_Scenario_Open.md) |

## ⭐ The incident finish (`PLAN_Coordinator_Incident_Finish`)
| | |
|---|---|
| ✅ **CE-18117** — brake for a vehicle standing ahead | **DONE**, red-proved, and repaired after tutorial found it braked for standing MEN and measured the gap to the other's centre. **255/255** |
| 🔴 **`WreckAhead` out of the run** | **premise measured FALSE, reverted** — that branch does `Stop` **AND `Advance(ref s, Next(leg))`**: it ENDS THE LEG, which a speed cap cannot. Ship's lean: **A, leave it in**. ⏳ waiting on the coordinator's A/B |

## ✅ SMOKE after `CE-13372` (R-4443) — `artifacts/smoke-ce13372`, `2026-12-31 03:31`
**76 / 78 PASS**, wall ~50 min. ⭐ The two reds are **the SAME two as before the change, unchanged**: `bc-room-clear` 4/5 (no vehicles in it ⇒ not
ship's brake; reported) · `gw-fire-out` 2/4 (backend's window duel; they are measuring it). ⛔ **Nothing new went red** — every living-city scenario
passed, which is what ship's `CivilianBehavior` change put at risk.

## ⭐ Ship's own parked rows, taken once the S6 queue emptied (`2026-12-31`)

| row | state |
|---|---|
| ✅ **CE-16030** — a scenario round-trip restored ZERO entities, silently | **FIXED** `9626ac70c7`. 📐 Root cause was the TEST: the provider reads `<root>/scenarios/<id>`, the fixture wrote `<root>/<id>` ⇒ nothing found, `Commit` returned early, 0 of 3 restored. ⭐ The SILENCE was real and is fixed too — `PrepareAsync` now WARNS (still a no-op: a node may legitimately lack a scenario). **5/5**, project **13/13** |
| 🔑 **CE-16029** — a `NoPreview` component is dropped from every save | **FILED for a RULING** `98634269fa`, not built — its fix is a choice between two meanings of `NoPreview`. Lean: build the auto-serializer from the SAVEABLE set (`PositionGeodetic` declares *"recorded and saved"* and is dropped). ⛔ Total blast radius NOT measured, and said so |
| 🔑 **CE-16028** — the component-id policy for test fixtures | **open for the user** — a policy question, not a defect |
| ⛔ **CE-16038 / CE-16039** | **CLOSED `2026-12-30` by the user's decision.** ⚠ The hourly wake-up's stored prompt still lists them as parked — it is stale, the tracker is right |

## ⭐ The coordinator's STEER (`2026-12-31` 06:20) — three answers, and what ship did with them

| # | ruling | ship |
|---|---|---|
| 1 | `WreckAhead` → **A, leave it in** | ✅ nothing to do |
| 2 | CE-13373's scenario → **the patrol that noticed IS the incident's first police unit** (officers alighting is ui's CE-13387, building) | ⏳ **next** — ⚠ ship's run had the single patrol never reaching the man at 300 s **or** 480 s, so this needs a live probe against the adoption path, not another checks edit |
| 3 | CE-16029 → **ship's lean stands**, count pass first | ✅ **BUILT** `c2f3714f1c` — ⚠⚠ **and measured INERT**: of the **10** affected types none is a value type with fields, and `PositionGeodetic` is all PROPERTIES ⇒ a SECOND defect, not fixed here. [note](NOTE_Ship_To_Coordinator_CE16029_Built_But_Inert.md) |
| — | **CE-13389** (new): `SolidCollapseTests.CE11120_…(Stechovice)` red | ⏳ **not started** — bisect / fix / name the owner |

⚠ **Reported, not ship's:** `CE4360_EveryLeafNameUnderTheRealScenariosTree_IsUnique` is red — `rifle-bursts` exists under `demos/weapons-and-fires` **and** `showcases/stechovice`, both added `2026-12-16`.

## ✅ SMOKE (R-4443) — `artifacts/smoke-final2`, `2026-12-31` 09:0x: **77 / 78**
⭐ **Up from 76/78** — `gw-fire-out` now PASSES (backend's window duel fixed). 🔴 The one red: **`bc-room-clear` 3/5**, and the row that CHANGED is a SAFETY one —
*"no Blue round hits a Blue man"* passed in the earlier smoke and now fails at **t 28.4167 s**.
⛔ **Not ship's, by isolation:** ship reverted ONLY its `FdpAutoSerializer` union, rebuilt the ClusterRunner and re-ran ⇒ **identical failure, same row, same timestamp**
(change restored, tree clean). ⇒ reported to the coordinator with the evidence, **not taken** — nobody has a row for it.
📄 [note](NOTE_Ship_To_Coordinator_bc_room_clear_Blue_On_Blue.md)

## 🟡 IN PROGRESS — **CE-13394: men jam on a landing craft's bow ramp** *(claimed `dde504cc85`, handoff `a1a130dc20`)*

⭐ **Terrain measured the symptom:** `nv-landing-craft-jeep` — troopers 3 and 5 (side by side at the back, 0.6 m apart) walk ~10 m to the bow and end
**`FailedBlocked` at 25–27 s on the ramp's top, idle for good**; `nv-ferry-jeep-drives-off` — troopers 2–5 never arrive. ⛔ Not CE-5074; related to CE-15028, not it.

### 📐 Ship's opening INVENTORY (graph + grep — done, so the next run does not repeat it)
| query | result |
|---|---|
| `search_graph '{"name_pattern":".*(Ramp\|BowRamp\|DeckWalk).*","label":"Class"}'` | **2**, neither the bow ramp (`EntranceSteps.Ramp` is terrain import; the other is a DTO) ⇒ ⛔ the ramp is NOT a class of its own |
| `find.sh BowRamp --glob '*.cs'` | **nothing** ⇒ the name does not exist in code |
| ⭐⭐ `find.sh FailedBlocked --glob '*.cs'` | the symptom's producers. ⛔ Most are `CarKinem` (vehicles). ⭐ **The non-vehicle ones are the lead: `Navigation/DeckApproach.cs`** (the deck/ramp walk), `Motion/NavalMotion.cs`, the executors |
| ⭐ also worth reading | **`CarKinem/Systems/DoorPassageSystem.cs`** — men queueing through a passage too narrow for two abreast is the SAME shape the handoff describes; ⚠ whether the deck walk uses it is NOT yet measured |

### 📐 MEASURED `2026-12-31` 10:4x — the reproduction and three structural facts
| | |
|---|---|
| ✅ **REPRODUCED** | `scripts/scenario-regression.sh nv-landing-craft-jeep` ⇒ **`(F2) all five troopers reach (300, 740) within 6 m` FAILS**, while `(F1)` the HMMWV reaches its point at **t 26.75 s** and `(R1)/(R2)` pass. ⇒ the jeep gets off, the men do not |
| ⛔⛔ **`DeckApproach` is NOT the lead — ruled OUT** | its own header says *"A HULL'S PATH"*; its `FailedBlocked` is `CE-4697`, a **tank** held by `HullClearance`. ⚠ My earlier status named it; that was wrong and is corrected here |
| ⛔ **`RampLeg` is vehicles-only** (`CarKinematicsSystem`) | ⇒ for MEN a ramp is ordinary walkable surface; the jam is in the infantry path / avoidance, not a ramp mechanism |
| ⭐⭐ **`DeckNodes` holds for `HoldS` = 180 s when `Blocked`** (`DeckNodes.cs:254`, with `MayHold` / `MenInTheLane`) | ⚠ **but terrain measured the troopers failing at 25–27 s — far short of 180 s** ⇒ either that hold is NOT on the men's path, or something else ends the move first. **This is the discriminator to measure next** |
| ⭐ **the troopers carry NO authored `Behavior`** — only `Health` | ⇒ they are not driven by a brain of their own; find what moves them (a mission plan, or passenger disembark) before assuming `DeckNodes` runs for them |

⭐⭐ **CAUSE FOUND `2026-12-31` 11:5x — and it is ENGINE-WIDE:** the replan gate needs `intent.Flags` bit 0 `AllowReplan`; `LocomotionMoveTo.cs:142` never sets it and **nothing in production does** ⇒ `RequestReplan` can never fire for a man ⇒ blocked once = `FailedBlocked` for good (`ReplanCount: 0`). ⚠ The frustration watchdog and the door-passage replan are INERT for men. ⇒ **A/B decision with ship's lean is with the coordinator** ([note](NOTE_Ship_To_Coordinator_CE13394_No_Man_Ever_Replans.md)); ship holds rather than flip a flag that changes every man's move.

⛔ SUPERSEDED next step: run `nv-landing-craft-jeep` under the debug API (`HROT_DEBUG_API_PORT`) and read trooper 3's and 5's `/entities/{id}/brain` and `/journal` at ~25 s — which system reports `FailedBlocked`, and whether `MayHold` is ever consulted.
⛔ **Not done:** the cause, the fix, a rail, the parallel checks, the two scenarios' F2 rows.

## ⏸ Ship's EARLIER queue (all closed)
⭐ **Every row of the steer is CLOSED:** `WreckAhead` (A, nothing to do) · **CE-16029** BUILT and measured INERT · **CE-13373** DONE (`ir-patrol-finds` 4/4) ·
**CE-13389** FIXED. ⭐ Also closed tonight: **CE-13372**, **CE-16030**. ⏸ Waiting on a handoff.
⭐ Reported and not ship's: `bc-room-clear` 5/5→4/5 (not the brake — no vehicles in it) · `gw-fire-out` 4/4→2/4 (backend's window duel).
⛔ Not ship's: `CE-18116` / `CE-13369` / the showcase (tutorial) · `CE-18118` / `CE-13370` (aero) · closing `CE-13364` (drone) · ⛔⛔ submarines (no lane).
