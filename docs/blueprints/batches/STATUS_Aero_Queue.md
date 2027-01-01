<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: ## NOW
stale-below: nothing
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — the loop this file serves (§1, §1a the hourly self-wake-up)
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — going home, the HQ, helicopters at a field
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §10 the canopies
-->
# STATUS — aero's queue

## NOW *(`2026-12-31`; [HANDOFF the gang war](HANDOFF_Coordinator_To_Aero_S6_Gang_War.md), started at 06:35 on coordinator@`b029b5ed5d`)*

| row | state |
|---|---|
| **CE-13391** E16 the gang war | ✅ police half DONE. ✅ ① defence of others (S6 §15.1). ✅ ② the armed response team (S6 §15.2, `s6-armed-response` 11 / 11). 💡 The gangs are PARKED (R-4473) |
| **CE-13396** E18 background crimes ([handoff](HANDOFF_Coordinator_To_Aero_S6_Background_Crimes.md), started 10:15 on coordinator@`03727db14f`) | ✅ DONE, smoke 77 of 78 |
| `uf-squad-under-fire` 4 / 5 (the steer's item 2) | ✅ 5 / 5: slow, not stuck; the run is longer. `bc-room-clear` is backend's (CE-13388) |
| **CE-18070** a fighter keeps his last combat steer after the fight (the user, 15:40) | ✅ DONE ([report](NOTE_Aero_To_Coordinator_After_The_Fight_And_Move_Height_Built.md)) |
| **CE-15016** an aircraft ignores a *Move* order's height (the user) | ✅ DONE |
| **CE-13410** the carjacking ([handoff](HANDOFF_Coordinator_To_Aero_Carjacking.md), started 18:35) | ✅ DONE ([report](NOTE_Aero_To_Coordinator_Carjacking_Built.md)) |
| **CE-13416** the arresting officer in front of the car ([handoff](HANDOFF_Coordinator_To_Aero_Traffic_Stop_Officer_From_Behind.md), started 21:35) | ✅ DONE ([report](NOTE_Aero_To_Coordinator_Traffic_Stop_Officer_Fixed.md)); smoke 77/78 |
| **CE-13419** the doors where people still appear beside a vehicle ([handoff](HANDOFF_Coordinator_To_Aero_Doors_Where_People_Still_Appear.md), started 23:40) | ✅ DONE ([report](NOTE_Aero_To_Coordinator_Doors_Where_People_Still_Appear_Built.md)); smoke 78/78 |
| **CE-13429** the city director's design ([handoff](HANDOFF_Coordinator_To_Aero_City_Director_Design.md), started 01:00) | ✅ DESIGNED ([note](NOTE_Aero_To_Coordinator_City_Director_Designed.md)) |
| **CE-13422** the armed showcases in the nice city ([handoff](HANDOFF_Coordinator_To_Aero_Armed_Showcases_Nice_City.md)) | 🟡 2 of 3 done; the third waits for the user's yes to a SumoSharp change, CE-19055 ([report](NOTE_Aero_To_Coordinator_Armed_Showcases_Built.md)); ⏸ otherwise idle — waiting for a handoff |
| the incident and stability FIRST ([steer](STEER_Coordinator_To_Aero_Incident_And_Stability_First.md), R-4473) | the order below follows it |
| **CE-13400** the showcases in the nice city ([handoff](HANDOFF_Coordinator_To_Aero_S6_Showcase_Nice_City.md)) | ✅ DONE ([report](NOTE_Aero_To_Coordinator_Nice_City_And_Searchlight_Built.md)) |
| **CE-13411** the police helicopter's searchlight ([handoff](HANDOFF_Coordinator_To_Aero_Helicopter_Searchlight.md)) | ✅ DONE |

## BEFORE *(`2026-12-31`; [HANDOFF weapon in view, street robbery](HANDOFF_Coordinator_To_Aero_S6_Weapon_In_View_And_Street_Robbery.md), started at 03:35 on coordinator@`f60e188d96`)*

| row | state |
|---|---|
| **CE-13382** a civilian rail fails by test order | ✅ FIXED, red-proved |
| **CE-13380** a weapon in view frightens | ✅ DONE, `s6-weapon-in-view` 15 / 15 ([report](NOTE_Aero_To_Coordinator_Weapon_In_View_Built.md)) |
| **CE-13381** the street robbery | ✅ DONE, `s6-street-robbery` 21 / 21 ([report](NOTE_Aero_To_Coordinator_Street_Robbery_Built.md)) |
| the smoke set once | ✅ 77 of 78 |

## BEFORE *(`2026-12-30`, overnight; [PLAN_Coordinator_Incident_Finish](PLAN_Coordinator_Incident_Finish.md) §2)*

| row | state |
|---|---|
| **CE-18118** the 425 m jump | ✅ DONE, rails red-proved |
| **CE-13370** each vehicle its own place | ✅ DONE, rails red-proved |
| **CE-13374** the window rescue by ladder ([handoff](HANDOFF_Coordinator_To_Aero_S6_The_Window_Rescue.md)) | ✅ DONE, `s6-window-rescue` 10 / 10, rails red-proved ([report](NOTE_Aero_To_Coordinator_Window_Rescue_Built.md)); smoke 76 of 78, 0 VOID, 44 min |
| the smoke set once (CE-18118, CE-13370) | ✅ 76 of 78; the reds are in the note |

Result, scenarios and what is left to others: [NOTE_Aero_To_Coordinator_Jump_And_Own_Places_Built](NOTE_Aero_To_Coordinator_Jump_And_Own_Places_Built.md).

Self-wake-up on (`aero self-wake-up`, hourly at :30; the user, `2026-12-30`). ⛔ No submarine work (the user).

---
⬇ everything below is older.

Self-wake-up: ✅ hourly at **:31**, `aero self-wake-up` (`trig_0118K5A3N32mQ7eBxFHrBmUa`), re-created `2026-12-23` at the user's ask ("create hourly wakeup for checking other lane status (as other lanes use)"). Merged: coordinator *(`0578899f`, `2026-12-23` 22:45)*, behaviors, ui, terrain.

**IN PROGRESS — Living City S4, the police cordon** *(`2026-12-29`; [handoff](HANDOFF_Coordinator_To_Aero_Living_City_S4_Cordon.md), scope FROZEN at `231320c30b`; started at coordinator `fb48bd364`)*. Merged `origin/coordinator` at `5da2650ad`. Self-wake-up **re-enabled at the user's ask** (`2026-12-29`), hourly at :31.

⭐ **CE-13319, the EQS half: BUILT.** `RoadCrossingsGenerator` + the `FindRoadCrossings` template (`FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/RoadCrossings.cs`) — where the road graph meets the cordon's outer ring, anchored on the SCENE (slot 1), nearest the self first, one point per road in. It is the ONE new mechanism of row 1; everything else §22.1 draws already exists (`HoldTheLineBehavior`, `CoveragePosts`, `IRoadClosureSource`). Rails `RoadCrossingsGeneratorTests.CE13319_*` **9/9**, plus the template's id in the shared `StarterTemplate_BlueprintIdIsTheHashOfItsAssetId` theory. As-built folded into [§22.1a](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md).

⭐⭐ **A mutation found a real defect the dedupe was HIDING.** Switching the separation off (expecting only the dual-carriageway rail to redden) reddened THREE: test-town answered **6** crossings for four roads. A sample landing EXACTLY on the ring emitted its crossing twice — **two posts on one road**, a realism defect. Fixed (inside is `gap <= 0` on both sides of the step) and pinned by `CE13319_ASampleLandingOnTheRing_IsOneCrossingNotTwo`, which runs with the dedupe **off** so the separation can never stand in for it again. 📌 The lesson for the next row: a feature with two guards must be mutated **one at a time**, or one masks the other's defect.

⚠ **Measured against the design, kept, and written into §22.1a:** the generator reads the `RoadNetworkHolder` and LEASES the blob rather than going through `RoadGraphIndex` (that index answers *"what meets at this node"*; a ring crossing is a SEGMENT question). ⛔ `DefencePosts` / `DefencePlan.Step` were examined and NOT extended — they are the squad defence's post table and staged planner (windows, roofs, frames, hunters, shoot-and-move); the cordon's rule is "one post per road in, facing out", so nothing is taken from them.

⭐⭐ **§22.1b DESIGNED — the commander→member seam, measured.** How a post is GIVEN and FACED was not in §22.1's diagrams and three measurements settled it: a commander assigns a named behaviour with **`AssignTacticalIntentEvent`** (`Origin = Superior`, a bus publish ⇒ parallel-safe by construction, precedent `HillAttackCommanderNodes.cs:155`); `HoldTheLine` carries **neither a post nor a facing** (`HoldTheLineParamsJsonDto` is Reach + Hold; the post is where he stood when it started) ⇒ **two assignments per man** — `MoveToLocation(crossing)` first, `HoldTheLine` on arrival; and the facing is a THIRD message on the existing sector seam, **`SetEngagementAreaEvent`** with `Origin = Superior` (`SquadManeuverRunner.Sector`, CE-2302), an arc round the OUTWARD bearing.

⛔⛔ **REJECTED, and it was my own first lean: posting the men with a squad play's `MemberOrderKind.Watch`.** It looked right — `MemberOrder` already carries `Point` + `Sector` and `SquadDefend` posts its men exactly so. 🔴 **The one fact that killed it: `EscalationLadder.Watch` has exactly ONE production caller, `HoldTheLineBehavior.cs:90`.** A `Watch`-posted policeman never warns anybody (the gate's ladder applies only once he is already FIRING) ⇒ a **silent cordon**, and *"a civilian walking in is warned and turns away"* is an expect row of `ir-police-cordon`. **§22.1's diagram was right and the shortcut was wrong.**

⭐⭐⭐ **`SecureSceneBehavior` BUILT** (`3fea577af`): asks `FindRoadCrossings` ONCE, fills a stretch of ring longer than the SOP's, sends a man to each post and tells him to HOLD it facing out once he ARRIVES (two assignments — `HoldTheLine` takes its post from where the man stands), reports secure only when EVERY post is held, and frees the post of a man who goes down. Cross-entity work is commands (`AssignTacticalIntentEvent`, `SetEngagementAreaEvent`), never writes. **Rails 8/8, each red-proved by its OWN compiling mutation** (the gap fill disabled · hold before the walk · secure from any post · the liveness check dropped · the publish removed).

⭐ **Three further measured deviations from §22.1, all argued in the design, none silent:** §22.1c the gap fill is GEOMETRIC, not `CoveragePosts` (whose only production driver is `DefencePlan`'s 16-ray survey fan, and whose question is "which posts SEE the area" — the cue here is about the RING); §22.1d the result is a small unmanaged component **`CordonState`** on the commander, because a blackboard is not in the entity dump so no `checks.json` row could judge "scene secure" (R-4277) and because behaviors' HQ will read THIS rather than a second copy; and the `[Behavior]` carries **no `Classes` list** — `SquadDefend`, the comparable commander behaviour, declares none, and a class filter would exclude the very units that run it. Component id **393**, measured free the same day by `ComponentIdCatalogueTests` (46 free in 0–495).

⭐ **GATE: `Hrot.SimHost.Tests` 1501 passed / 4 failed / 1 skipped — DELTA ZERO**, the same four named failures at base `b043a276a` in a clean worktree (`EntityCreationPackRails` ×2, `ShippedTreesAreCSharpTests(DangerCrossing)`, `UrbanCombatCatalogRails`). `wire-id-check`, `tracker-counts`, `mermaid-check` (33/33) all 0.

**IN PROGRESS — Living City S4's MEDICS** *(`2026-12-29`; [handoff](HANDOFF_Coordinator_To_Aero_Living_City_S4_Medics.md), scope FROZEN at `f311840e35`; started marker pushed)*. Rows **CE-13328** `TreatCasualty` + the squad medic · **CE-13329** `MedicalResponse` search → triage → treat (`ir-medics-treat`) · **CE-13330** stretcher to the ambulance (⏳ waits on drone's CE-15035).

⭐⭐ **CE-13328 DESIGNED** — [§20.1a](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md), diagrams in, `build-state: READY-TO-BUILD`. The inventory found the step genuinely missing (`CasualtyCareBehavior` covers, runs and carries — no treatment phase) and settled the one real question:

| ⛔ "Stabilised" has NO representation today | measured |
|---|---|
| an `InjuryState` value | ⛔ impossible: `InjuryState` is DERIVED from Health and never stored (`Injury.cs:17`) |
| removing `BleedOut` | ⛔ stops nothing: it is only the accumulator, re-added next frame (`BleedOutSystem.cs:42-46`) |
| calling `Revive` | ⛔ it sets Health = Max — it HEALS. ⚠ And it would empty row 3: a healed man walks, so nobody is left to stretcher |

⭐ **Decision: `EffectState.Stabilised`, an APPENDED byte** — the exact `BurningUntil` precedent (CE-4635): no new component, no new id, and it rides `dtEffectState` to every node. `BleedOutSystem` honours it in its existing chain, so a stabilised man is still Incapacitated and still needs a stretcher but no longer bleeds toward death. ⭐ Written through the HEALTH OWNER (a `$stabilise` patch beside `$revive`, RV-4) — ⛔ never a medic writing another man's component.

⭐⭐ **CE-13328 — THE TREATMENT STEP BUILT.** `EffectState.Stabilised` (appended, wire grown at the end, both translators) · `BleedOutSystem` honours it · the ONE body `CombatLife.Stabilise` beside `Revive` · the `$stabilise` patch intercepted beside `$revive` · `TreatCasualtyNodes.Treat` — walks to his side, faces him (`LookRequest.AtEntity`), `Crouched` + `Treating` for the treatment time, stabilises, clears the gesture, ⛔ passes the dead by. ⭐ The stabilise is a FOLLOW-UP (`BatchContext.Later`) because the casualty is another entity — the parallel rule, the `ReturnToBase` rearm precedent.

⭐ **Rails `TreatCasualtyTests` 6/6, four red-proved by their own compiling mutation:** the treatment time removed · **`Revive` in place of `Stabilise`** (⭐ which reddens the *"he still needs a stretcher"* row — heal ≠ stabilise is now machine-checked, not an opinion) · the `Stabilised` clause dropped from the bleed model · the dead no longer passed by. ⚠ A fifth attempt (`if (false)`) would not compile under warnings-as-errors and was redone as `< 0.0`.

⭐⭐ **MD-3 BUILT — and NOT by adding a phase.** My first reading was a `PhaseTreat` before `PhaseGo` in `CasualtyCareManeuver`'s transition table. ⭐ Measuring `CarryCasualtyBehavior` found a better home: it is a curated `Sequence(PickUp → Bring → PutDown)`, so **the treatment is the FIRST step of that sequence** — the man who carries is the man who treats, no new phase and no new `PhaseEventKind`, and every future carrier (CE-13329's civil medic included) gets it by construction. ⭐⭐ **Off by DEFAULT** (`TreatSeconds` 0 ⇒ Success at once): ⛔ a soldier dragging a man out of fire must not kneel ten seconds in the open — only the squad medic's own order asks, threaded `MemberOrder.TreatSeconds` → `SquadManeuverRunner.Carry`. ⭐ A body is still brought in: the step's Failure becomes Success, so the carry goes on and the medic simply does not kneel. Rails **7/7**.

⚠⚠ **GATE — ⛔ CORRECTION: that suite run was KILLED at its background time limit and never printed a summary.** It had reached ~6 min and shown **5 failing tests so far**; I reported them as "5 red" when the honest statement is *"5 seen, the run never finished, totals unknown"*. ⭐ Re-running to completion with a longer limit; the row below describes only what was examined. 📌 The same family as the `| head` and `| tail` traps already in this file: **a run that did not end is not a result.**

⚠ **The 5 seen, examined one by one — NONE of them mine:**

| red | measured |
|---|---|
| `BehaviourHostingSnapshotTests` | ⭐ the golden is **badly stale**: regenerating it moves **114 lines**, and only ONE is mine (`CarryCasualty` inputBytes 56 → 104, the expected growth). It is missing whole behaviours other lanes landed (`AirDrop`, `AirborneJump`, `AmphibiousAssault`). ⛔ **I reverted it rather than bless 113 lines of someone else's drift** — a regeneration must be deliberate and attributable (gate contract row 3) |
| `TheDescriptorMapIsWiredTests` | names `VehicleLights`, `DroneBattery`, `CargoRig`, `TrafficDemand` — none mine |
| `StrictNetworkSeparationTests` | names `Hrot.Gameplay.Deploy*` — none mine |
| `UrbanCombatCatalogRails` | confirmed pre-existing at base `b043a276a` earlier today |
| `NodeOpSlaveTranslatorTests` | a beat-counting timing rail, unrelated |

⭐⭐ **THE RIOT REDS ARE NOT MINE — measured, not argued.** [Tutorial's note](NOTE_Tutorial_To_Aero_RiotControl_Canaries_Red.md) attributed four red riot scenarios (including the `tut-84c` ANSWER KEY) to my `3fea577af` and offered to run the decisive test. ⭐ **I ran it instead**: a clean worktree at `3fea577af^` (= `b043a276a`), built from scratch — `ua-armed-gas-throwback` **FAILS there with their exact three rows**, the rioter already `Alarmed`/`Neutral` instead of `Riot`/`Hostile`. ⇒ the cause is at or before `b043a276a`; [answered](NOTE_Aero_To_Tutorial_RiotReds_Predate_3fea577af.md). ⚠ I also checked my own best suspect (dropping `Classes` from `SecureScene` ⇒ "fits every class") and killed it: `BehaviorRegistry.ClassesOf` has no RUNTIME reader, it serves authoring.

✅ **The `Secure` loop is CLOSED** — behaviors answered my note: no component on their side, the HQ reads the **ordinary report path**. One line built: `CommandNodes.ReportProgress(..., ProgressKind.ObjectiveSecure, scene)` the moment `Secure` rises (⛔ never every tick). Rails 17/17 across both classes.

✅ **CE-14040 double-check after merging backend:** they fixed the same snapshot allowlist independently (`cdfc2ba35f`, CE-3927). ⭐ Git merged both edits into **ONE line** carrying both attributions — measured `grep -c` = 1, ⛔ no second line, no second path (the steer's own warning).

⚠ **The full `Hrot.SimHost.Tests` run STALLED twice** (killed at its limit once, then hung 16 min with no output and one nonsensical summary of 232 tests in 35 s). ⇒ I still have **no trustworthy full-suite number** for this project and say so rather than quote a partial. The touched rail classes are green (17/17); the suite itself needs a look — likely a hanging test, worth its own row.

⭐⭐ **CE-13329 — TRIAGE BUILT as an EQS answer** (§21.6): `CasualtiesGenerator` + `FindCasualties`. *"The incapacitated first, then the wounded, nearest first"* is an ORDER over candidates, so the query answers it and ⛔ no brain-side sorting machine exists to drift from it. Left out, each for a reason a person would give: the DEAD (nothing to do), the already STABILISED (⭐ which is also what stops two medics looping on one man), anyone within 15 m of a FIRE (the scenario's own row), and a man who is Ok. ⭐ The order is ONE number — tier in the high bits, centimetres below — so a tier can never be outvoted by a distance. **Rails 6/6, two red-proved** (the tier dropped ⇒ the near wounded man wins; the Stabilised test dropped ⇒ a treated man is offered again).

📋 **`CE-14041` FILED** — `Hrot.SimHost.Tests` HANGS: two attempts, one killed at its limit, one that printed a summary not fitting the project (232 tests / 35 s against a completed run's 1506) and then wrote nothing for 16 min with the process alive. ⇒ ⛔ no lane can honestly fill gate row 1 for that project until it is fixed; the rail CLASSES still run in seconds.

✅ **CE-13329 — `MedicalResponse` WORKS: `ir-medics-treat` PASSES 8/8.** All four living casualties stabilised (Down 2 at 16.8 s, Down 1 at 29.5 s, Hurt 1 at 40.5 s, Hurt 2 at 54 s), the incapacitated before the wounded, the dead man passed by, nobody healed. Golden captured. ⭐ `ir-medics-treat` + `ir-police-cordon` + `ir-no-run-over` = **3 of 3 pass**; rails 7/7 and 19/19.

⛔⛔⛔ **WHY IT DID NOT WORK — AN ARMED MEDIC SAW THE CASUALTIES AS ENEMIES.** Found by RUNNING it (`--mode editor` over HTTP) and reading the medic's own components, after three theories died: I had authored the casualties `ForceId: Neutral` and the medics `Friend` with a military type ⇒ the medics' **`TargetMemory` held the casualties at threat score ≈ 499**, and a **`FightFromCover` reaction (hash 428755516) preempted `MedicalResponse` every few seconds** (measured switching at t 2.2 s, back at 5.3 s, preempted again at 16.7 s, back at 22.4 s). Each preemption ran the deactivator, which cleared the state ⇒ **the 6 s treatment clock restarted before it ever elapsed**. ⭐ The fix was one side for everyone, in the SCENARIO. ⚠ **The lesson: a casualty authored on another side is not a bystander to an armed man — he is a target, and the threat layer outranks the task layer.**

⛔ **Three theories disproved on the way, each by measurement, none of them the cause:** the one-empty-answer latch (CE-13319's shape — real, fixed, railed, and it changed nothing) · the solver snapshot's component mask (components are snapshotable by default; railed) · a zero search radius from unresolved params (the trace shows `search=100` throughout). ⚠ A fourth, *"stepping breaks it"*, was **my own instrument lying**: `POST /sim/step {"steps":300}` advanced 0.05 s, not 5 s — I reported that as a reproduction before checking it.

✅ **`CE-14042` DONE — CLAIMING.** `CasualtyClaim` (id 458), the `CoverClaim` pattern: the claim lives on the CLAIMER, so it is a **self-write** the parallel rule allows; the triage query hides a claimed man from the OTHER medics; my own claim never hides my own man; `ClaimSeconds` lapses it so a medic who never arrives reserves nobody. 📐 **Measured gain: the last casualty reached at 44.5 s instead of 54 s**, `ir-medics-treat` **9/9**, golden re-captured. Rails 9/9, red-proved.

⚠ **Claiming turned one row red, and that row was never realism (R-3130).** *"Down 1 (incapacitated) before Hurt 1 (wounded)"* — measured Hurt 1 at 30.5 s, Down 1 at 30.75 s. ⛔ Not a regression: once a medic has CLAIMED Down 1, the other medic rightly goes to the next UNCLAIMED man, and the worst man available to *him* may be wounded. ⭐ Reworded to what triage with two medics actually promises: **both incapacitated are stabilised before the LAST wounded man**. §21.7c.

⭐⭐ **CE-13330 DESIGNED (§21.8), READY-TO-BUILD — and the inventory says it is COMPOSITION, not invention.** Every piece exists: `CarryMode.Stretcher` + `PersonCarrier` (⭐ a stretcher already REFUSES a lone man), `CarryCasualtyBehavior` (PickUp → Bring → PutDown, treating first), `EmbarkEntityCommand` + `CarrierSeats` for loading him aboard, and `EmergencyRunBehavior` whose **`Working` leg is exactly where an ambulance waits while he is loaded**. ⭐⭐ **The piece I had expected to be missing — the rear doors — is the most fully built of all**: `VehicleOpeningsCatalog`/`VehicleOpeningsSystem` with `OpeningKind {Hatch, Door, Ramp, CargoDoor}`, and `EmbarkationSystem.HoldForRamp` already holds a boarding until the opening is open. ⛔ I had noted "no door mechanism" earlier in this session; that was wrong and is corrected in the design.

⭐ **The decisions the row owns, with leans in §21.8:** `Working` ends on the PASSENGER being aboard, never a timer · "the hospital" is the run's existing `Home` plus an unload, not a new concept · the casualty is the SAME triage answer, no second ranking.

✅ **CE-13330 DONE — `ir-triage-transport` PASSES 7/7**, golden captured. Measured run: the ambulance reaches its stand at **47.5 s**, the bearer takes the casualty off his feet at **22 s**, the casualty is **in the ambulance at 59 s**, it reaches the hospital at **96.25 s**, he is still aboard at the end. ⭐ The bearer is ordered by a **Trigger entity authored in the scenario** (CE-2618), never a `do` row.

⭐⭐ **Almost entirely COMPOSITION.** `StretcherToVehicle` (CE-13318) already takes, carries, seats and boards — its own doc says why it exists — `LoadCasualty` already seats a carried man, `VehicleOpenings*` already opens and holds the doors. ⭐ **The ONE thing built** is the ambulance's wait: `Working` advanced on its first tick though its comment said it holds, so an ambulance never waited for anybody. Rails 14/14, red-proved; a fire engine is untouched.

⚠⚠ **A grammar finding worth more than the row:** an **`embark` cue CANNOT name the vehicle** — `AnchorBook.EmbarkHolds` is only *"has `IsEmbarkedTag`"*, so it is TRUE the moment a bearer lifts the man onto his own back (a person carrier is an embark too). 📌 My first rows read *"loaded aboard the ambulance (t 22 s)"* while it was still ~100 m away, and **I nearly filed a teleport defect against `LoadCasualty`**. ⭐ The right cue is `close` naming the ambulance — and with it the realism row PASSES (59 s after 47.5 s): `LoadCasualty`'s reach check was correct all along.

⚠ **One row I could not write honestly on this map** — *"it never nears the hospital before the casualty is aboard"*: the ambulance's bay is 25 m from the hospital (`Home` is both), so it trips at t 0. ⛔ Rather than bend the geometry to suit a row, the wait is proved where it is exact — the unit rail.

⭐ **Gate: `ir-triage-transport` + `ir-medics-treat` + `ir-police-cordon` + `ir-no-run-over` = 4 of 4 pass.** Rails: SimHost 36/36 (EmergencyRun, TreatCasualty, SecureScene, ship's FireResponse), Toolkits 20/20 (Casualties, RoadCrossings).

✅ **CE-13320 DONE — the explicit warning, the last piece of the cordon row.** `CivilianMode.Dispersing` was declared and READ (`CrowdSystem.ShowsFear`) and ⛔ **never SET anywhere in production** — the civilian brain set all twelve other modes and not this one. Now: a cordon sentry (`HoldTheLine` with a new `Warn` flag, authored only by `SecureScene`) **SAYS** a spoken `Warning` when a civilian comes within 12 m of his post, and the onlooker **HEARS** it on his own side and walks straight away from him.

⭐⭐ **The shape that matters: both sides write only their OWN entity** — nobody reaches into a civilian and pushes him. That is what the parallel rule asks for, and it is also what makes it realistic: a man who does not hear the shout does not move. ⭐ Hearing is **shared** (`Utterances.HeardWithin`, beside `Of`/`Addressed`) because hearing a shout is not a civilian idea — a soldier or a rioter hears the same way. ⛔ `Warn = 0` leaves every other `HoldTheLine` user exactly as it was, and that is railed rather than asserted.

📌 **The rails caught a defect no scenario would have:** the sentry's cool-down blocked his FIRST shout, because `now - LastWarned` is 0 at sim time 0 — a sentry posted at the start of a run would have stood mute.

⭐ **Rails `CordonWarningTests` 4/4, three red-proved** (earshot, the `Warn` flag, the direction stamp). **`ir-police-cordon` 12/12** with two new REALISM rows — an onlooker near a post is warned off and disperses (t 24.25 s), and he ends further from the post than he started (t 180 s); golden re-captured. 📄 §22.3.

⭐⭐ **GATE: `ir-police-cordon` + `ir-medics-treat` + `ir-triage-transport` + `ir-no-run-over` = 4 of 4 pass.** SimHost rails 40/40 across CordonWarning, EmergencyRun, TreatCasualty, SecureScene and ship's FireResponse; Toolkits 20/20. tracker-counts, wire-id-check and rulings-check all 0; mermaid 55/55.

⭐⭐ **TWO NOTES ARRIVED FOR AERO** (`2026-12-29`, read at the 22:31 wake-up):

⭐ **ship → aero, the passenger cues** — directly useful, and it SHARPENED a row I had just committed. There is an **`aboard` cue that NAMES the vehicle** (`{"on":"aboard","who","of":"<vehicle>","how":"seated"}`), which is what I lacked when I fell back to a 3 m `close` cue in `ir-triage-transport` — ⚠ a bearer STANDING beside the ambulance would satisfy `close`, not `aboard`. ⭐ Rows and §21.8 updated. ⛔⛔ Ship also measured that **a man aboard a vehicle reads as GONE to an `exists` cue and has no `health`** — so a *"the casualty was delivered"* row written on `exists` is vacuous and green whatever the code does. ⏳ The re-run of `ir-triage-transport` with the sharper rows is held until the smoke finishes (one editor process at a time).

🐞 **ui → aero, `CE-6705`: a jet on a 50 m route flies into a hill.** Found walking tutorial T115. Measured, deterministic verify run on `air-range`: an F-16 at 220 m/s descends 942 → 859 → 819 m over 4 s and is at health 0 with no weapon and no blast — the ground. ⚠ The SAME scene survives a live variable-step preview (avoidance fires ~12 times, lowest 40 m), and `ac-gcas-ridge` — the same low crossing ordered as a direct POINT rather than a route — passes. ⇒ the margin is **step-size dependent as well as thin**, and the route path differs from the point path. ⏳ **Taken as the next row** once the smoke gate is in.

✅ **`ir-triage-transport` re-run with the `aboard` rows: 7/7**, seated in the ambulance at 59 s — the behaviour was right, the assertion is now precise.

⭐⭐ **`CE-6705` FIXED — the jet that flew into a hill, and it was an ASYMMETRY, not a weak GCAS.** The POINT branch had `PointOrderSafe` (a 10 s look-ahead along the ordered flight, handing GCAS the stick **pre-emptively**); the ROUTE branch had **nothing** and woke GCAS only once the RECOVERY was already marginal — too late at 220 m/s into rising ground, **by a margin that depends on `dt`**, which is exactly why ui's live variable-step run survived and the deterministic one did not, and why `ac-gcas-ridge` (the same crossing as a POINT) passes. ⇒ `RouteOrderSafe`, its twin, walking the PATH: the ground sampled UNDER the path and the height following the leg at the climb rate, so a ridge between two waypoints is seen while the nose still points at open sky. ⭐ Rails in the feature's own suite `FixedWingModelTests` **23/23**, the hill rail **red-proved by removing the look-ahead** (it flies into the hill — the code as it was), and a flat-ground twin stays green under that mutation so the look-ahead cannot cry wolf and make every low route unflyable. ⏳ Its own scenario (`ac-gcas-route-ridge`) still to add — R-4277 is not satisfied by rails alone.

⚠⚠ **A smoke failure I CAUSED, reported rather than buried:** `tr-nav-proficiency-fade` aborted (exit 134, 7 s) with **`HttpListenerException: Address already in use`** — the debug API port. ⛔ **That is my doing**: I ran `ir-triage-transport` alongside the smoke to satisfy the commit hook, reasoning that verdicts are sim-time based and contention costs only wall time. True of verdicts; ⛔ **I did not account for the PORT being a shared resource**, and R-4443 says the smoke runs one process at a time for exactly this reason. ⇒ that canary's verdict is VOID, not red, and it needs a clean re-run alone.

⭐⭐ **THE SMOKE HAND-BACK GATE: 74 / 76** (`scripts/scenario-regression.sh --smoke`, ~45 min). Both reds are now accounted for, neither by argument:

| red | verdict |
|---|---|
| `tr-nav-proficiency-fade` | ⭐ **VOID, and MINE procedurally** — `HttpListenerException: Address already in use` on the debug API port, because I ran a scenario alongside the smoke to satisfy the commit hook. ✅ **Re-run alone: PASSES.** ⇒ the gate is effectively **75 / 76** |
| `ua-rpg-window` | ⛔ **a real red, and NOT mine — BISECTED to the DRONE merge** `44c164f23` (their `f5f3ebabd`, CE-13333 / CE-15037). ✅ passes at `b043a276a`, at my CE-13329 and CE-14042, and at my SHIP merge `997d2c02e`; ⛔ fails from the drone merge onward. [Note sent](NOTE_Aero_To_Drone_UaRpgWindow_Red_From_Your_Merge.md) |

⚠ **On `ua-rpg-window` I proved WHOSE, not WHY, and the note says so.** My first mechanism was wrong and I did not send it: CE-13333's new *"from every state → `Calling`"* edge cannot reach the RPG Man, who is TkbType 2003 on `WindowDuel` with no `CivilianState`. ⭐ The candidate I left them is the **`[JsonIgnore]` moved between warhead properties** (CE-3926) — this scenario is about a rocket — but it is theirs to judge.

✅ **`ac-gcas-route-ridge` PASSES 3/3 — CE-6705 is now DONE, not code-done.** Ui's exact repro as a regression test (an F-16 on a 50 m route through air-range's hills), golden captured, registered in the air group beside `ac-gcas-ridge`. 🔴 **Red-proved at the pre-fix commit `38f5b7eb3`: the jet flies into the ground and DIES there.**

⚠⚠ **A nuance worth keeping, which only the two runs show:** `GcasCount >= 1` **passes on BOTH sides**, at t 9.5 s. ⛔ **Avoidance was never absent — it was LATE.** ⇒ the rows that discriminate are `MinAgl` and *still alive*; a row asking *"did GCAS fire?"* would have been **green on the broken build**. 📌 That is the same trap as the `exists` cue ship warned me about, in another dress.

⭐⭐ **NEW HANDOFF TAKEN — `CE-14043`, the carrier jet (unreal-ig, the user live in Unreal): FIXED.** *"The jet jumps to the air high above the carrier and flutters there."* ⭐ The IG was drawing exactly what HROT sent: a sample saying **z 19.54, climbing at ~100 m/s**.

📐 **Measured, not guessed — 341 frames, never varying:** `beforeZ=19.540 afterZ=21.290 dz=1.7500`. The aircraft was **anchored on her FLOOR** (`AboardMarking.Mark` took the ride anchor from the surface probe) while its own model seats it on its **GEAR** ⇒ `CarrySystem` put it down and `Rest` lifted it, every frame, and `StepVelocity` turned that fight into **1.75 m ÷ dt**. ⭐⭐ **That is why unreal-ig measured ~105 m/s and I measured 24–27**: the same 1.75 m over a different `dt` — not a flaky value, not two defects.

⭐ **Fix:** probe at the floor, **anchor where the body is** (`Mark(..., anchorAt:)`), defaulting to the probe so the car and person callers are untouched — for them the two points were always the same. Rails **121/121** across CarrySystem, FrameReader, TrackMotion and FixedWingModel.

⭐ **`nv-carrier-jet-launch` 4/4** with a new realism row, 🔴 **red-proved** (old anchor ⇒ fails at t 5.25 s, the moment it taxis). ⚠⚠ **The lesson: its three existing rows are about POSITION and all three stayed green through this defect, because the jet's z never moved.** It took a row about the VELOCITY — the same shape as the `exists` and `GcasCount` traps.

📋 **`CE-14044` FILED, not fixed:** the jet turns a full circle on the deck before its run. Left alone deliberately — a realism question about the taxi, and folding it in would have made the red-proof meaningless.

⏳ **Next:** idle — the S4 handoff's four rows, CE-14042 and CE-6705 are all done; `ua-rpg-window` is with drone. — the S4 handoff's three rows (CE-13319, CE-13329, CE-13330) and CE-13320 are all done.
