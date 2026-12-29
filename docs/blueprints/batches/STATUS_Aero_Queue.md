<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the queue below, in order; the first row not ✅ and not ⏸ is the one IN PROGRESS
stale-below: nothing
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — the loop this file serves (§1, §1a the hourly self-wake-up)
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — going home, the HQ, helicopters at a field
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §10 the canopies
-->
# STATUS — aero's queue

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

⏳ **Next:** the CE-13320 remainder (the explicit warning ⇒ `CivilianMode.Dispersing`, whose driver belongs on the civilian side), then `--smoke` before handing back

⚠ **`rulings-check` exits 1 on `R-18000`** — a TUTORIAL-lane ruling whose quote moved in their own `STATUS_Tutorial_Queue.md`, which arrived with their merge. ⛔ Not mine and not chased (a red older than my change is noted to its lane); 903/904 otherwise verify.

⏳ **Then:** CE-13329 `MedicalResponse` (search → triage → treat) and `ir-medics-treat`.

⛔ **HISTORY:** build CE-13328 (the appended byte, `CombatLife.Stabilise`, the `$stabilise` patch, the `TreatCasualty` node, and `CasualtyCare` treating before it carries), rails red-proved; then CE-13329 and `ir-medics-treat`.

⛔ **HISTORY — the cordon batch (CE-13319 / CE-13320 / CE-14040), DONE:**

✅✅ **CE-13319 DONE — `ir-police-cordon` 10/10 PASS, golden captured.** A constable stands on every road into the cordon (6 s · 28.5 s · 29 s · 39.25 s), the plan is the four roads plus four fills, every post is held and the scene is secure at 40 s. Rails `RoadCrossingsGeneratorTests` 11/11 · `SecureSceneBehaviorTests` 10/10, each red-proved by its own compiling mutation.

⭐⭐ **`CE-14040` CLOSED by coordinator's [STEER](STEER_Coordinator_To_Aero_CE14040_The_Snapshot_Allowlist.md) — and MY OWN INFERENCE ABOUT IT WAS WRONG.** The EQS solver reads a **SoD snapshot that copies only an ALLOWLIST of singletons** (`EntityRepository.Sync.cs`): `ICoverProvider` is on it, the road graph was not — **which is the whole reason cover answered from that view and the roads did not**. One line fixes it (`SyncSingletonById(source, GlobalComponentIds.RoadNetworkHolder)`), taken here as a named cross-lane edit into `Fdp.Core`, railed on a real snapshot and red-proved by deleting the line.

| ⚠ what I got wrong, and the lesson | |
|---|---|
| I read *"cover works from this view, my read does not"* as evidence about the **two reads**, and moved the generator to `ZoneEnvironmentData` | the real difference was a **LIST neither read could see**. ⭐ **A difference between two callers is not evidence about the callers.** The holder was right all along — it is the background reader's, and its lease survives a terrain republish mid-solve (CE-3128); `ZoneEnvironmentData` must NOT be synced (it is the in-world copy, `NodeLocal`). The read is back on the holder and the superseded rail is marked |
| the scenario also caught a crash my rails could not | a new system must declare `[TickMode]` (CE-3293 / R-3036) — `CordonRefreshSystem` aborted the whole run until it did. ⭐ The engine's own error named the fix exactly |

⏳ **CE-13320 — the SUMO half BUILT.** `CordonClosureSource` + `CordonRefreshSystem` in `Hrot.Traffic`, composed in `TrafficPack` (⭐ the writer's source array was EMPTY before this — `BridgeClosureSystem` stays the one writer, CE-13298). Every edge entering a live cordon's outer ring is closed; it reads `CordonState`, so the closure never talks to the behaviour and the two cannot drift. Rails `CordonClosesTheRoadsInTests` **4/4 on the SHIPPED `living-town` net** (176 edges), red-proved by closing every edge instead. ⚠ Honest note: of three mutations attempted, one proves (the ring test); the version mutation would not compile and the radius guard is belt-and-braces, so it does not redden.
⭐ **`CordonState` moved to `Hrot.Core`** — three layers read it (traffic, behaviors' HQ, a scenario) and `Hrot.Traffic` cannot see the behaviours assembly. One producer, many readers, home at the lowest layer that serves them.

✅ **`ir-no-run-over` 11/11 PASS, golden captured** — all eight edges into the cordon closed at 0.25 s, a control edge outside stays open, no SUMO car inside the inner ring over 120 s. ⭐ **A SUMO walker inside the ring now becomes OUR civilian keeping his network id**, because the cordon is an INCIDENT for `TrafficPanicSystem` — the very path a shot or a blast uses (§22.2a). ⛔ No second converter, no second civilian machine, no new mechanism at all: one loop over the live `CordonState`s added to the frame's incidents.

⚠ **Two scenario-authoring traps paid for in VOID runs, both now in the scenario's `$doc`:** a checks file that names a unit the scenario does not AUTHOR is VOID, not failed — SUMO cars appear at run time, so they must be declared under `later` (`"SUMO traffic"`, the traffic tutorial's own form); and a scenario needs a `TrafficDemand` entity (TKB 8850) or there is no SUMO at all and the closure has nothing to close.

⏳ **Still to build on CE-13320:** the explicit warning ⇒ `CivilianMode.Dispersing`. 📐 Measured: the mode EXISTS (`CivilianState.cs:27`) and `CrowdSystem.cs:94` READS it, but ⛔ **nothing in production ever SETS it** — a mode designed in and never driven. ⭐ `CivilianState.SetMode` is a SELF-write, so a cordon may not push a civilian into it (the parallel rule): the driver belongs on the civilian's own side, reading the cordon he stands in.
📬 **Queued:** [NOTE from tutorial](NOTE_Tutorial_To_Aero_T89_Drone_Does_Not_Climb_Back.md) — `rs-transit-react`: the recon drone ducks for a radar and never climbs back. Their lead: the duck may be a one-way response with nothing to restore the cruise height. Not blocking them.

⛔ **HISTORY of this batch:** the `ir-police-cordon` scenario is authored (eight constables, the junction of `living-town`, the whole story on the entities — ⛔ no `do` row, CE-2618) and RUNNING. Then CE-13320.

⛔ **HISTORY of this batch's earlier steps:** build `SecureSceneBehavior` to §22.1b (ask once · `CoveragePosts` fills a gap wider than the SOP's · two assignments + the outward arc per man · `scene secure` only once EVERY post is held), then the `ir-police-cordon` scenario. Then CE-13320.

⭐ **FULL-SUITE GATE, measured properly (rule 8 row 4): `Fdp.Toolkits.Tests` 22 failed / 6963 passed / 2 skipped of 6987 (9 m 27 s) — DELTA ZERO.** The five red classes (`S0IdTypesRail`, `S0ComponentTypesRail`, `S0AuthoredTypesRail`, `S0Walker`, `NavalLayer`) were run ISOLATED on both sides — my tree **14**, the base `5da2650ad` in a clean worktree **16** — and the per-case sets are **identical except two `NavalLayerTests` theory cases that fail only at the BASE**. ⇒ **nothing fails on my tree that does not fail at base**; `S0ComponentTypesRail` is already filed as `CE-13278` (registry rails red on coordinator). ⚠ 8 of the 22 do not reproduce in isolation — suite-order flakes, the phenomenon this lane recorded before.

⚠ **Two gate-reading mistakes of my own, both already in this lane's notes as a family:** the first full-suite run was piped through `head -30`, which closed the stream before the summary (so it reported nothing and `$?` was head's); and my first name-extraction regex stopped at `(`, silently dropping every THEORY case — which is exactly what made 16 vs 14 look unexplained. ⇒ **compare per CASE, with the arguments, or a theory's reds vanish from the comparison.**

⚠ **Previously:** the first full-suite run was piped through `head -30`, which closed the stream before the summary — so it reported nothing and `$?` was head's. Same family as the `| tail` trap already in this file. The re-run is unpiped, to a file.

⛔ **HISTORY — shipboard aviation** *(`2026-12-23` 22:5x UTC; user: "Both fixed wing aircraft and helis should be able to land and takeoff from a ship. How to approach that?")*. Design written and pushed: [DESIGN_Shipboard_Aviation](../../designs/naval/DESIGN_Shipboard_Aviation.md) — measured, diagram-first, 3 mermaid blocks parse, reciprocal links added to Vehicles With Decks / Open Sea Navigation / Airfields And Runways. Rows filed **CE-14004…CE-14013** in four slices (A the helicopter rides the deck — closes **CE-3819** · B the framed runway · C the fixed wing · D the deck as a working place). ✅ **All three decisions ANSWERED by the user `2026-12-23` (R-14001)**: both kinds land and launch from a ship · the short deck is a SIMPLIFICATION — the length rule, written up in the design's §9 (the runway supplies the run AVAILABLE and an assist; `Airfields.LongEnoughToTakeOff/ToLand` compare against that instead of the physical length — a two-token change reaching every caller) · `aero` owns the framed runway and all shipboard motion. ⭐ **The EQS question answered and measured (design §10, user: "how can the runway EQS queries find out there is vehicle carried runway, will it work?")**: YES, and with no new machinery — `FrameCover` (CE-3627) already answers EQS from a MOVING frame and is railed on a sailing ship, and `EqsRunway.Table` reads the runway list live from the solving node's own world, on the muscle, which owns the frame poses. ⛔ But FOUR places identify a runway by its WORLD POSITION and a sailing runway breaks all four — filed **CE-14014…CE-14017**; ① and ② are defects of the existing terrain code that a deck merely exposes. The fix is one move, the one `FrameCover` already made: a framed runway is identified by its FRAME (`EqsRunway.Result`'s `EntityId` is free — it is 0 today), and a framed answer is re-posed from the frame's CURRENT transform. ⭐ Free finding: `SpotClearTest`'s body check already works on a deck, so a parked helicopter already takes its spot — half of CE-14013. ⭐ **CE-14005 MEASURED AND BUILT** (design §11): the claim was NARROWER than SA-R2 assumed — an airframe its own model LANDED on a deck was always fine (`Airborne == 0` answers first); the defect is the PLACED case only, which is exactly CE-3819's and exactly what `nv-carrier-deck` does. Fix is ONE line — `FlightGround.OnTheGround` asks `SurfaceZ` instead of `GroundHeightAt`; no plumbing needed, the query it already held carries the frame poses. Rail `FlightGroundTests.CE14005_*` 2/2 green, red-proved (the line reverted ⇒ only the new rail reddens). ⚠ Stated behaviour change: a flyer resting on a ROOF is now on-the-ground too. ⏳ The touched project's whole suite is running. ⭐ **CE-14004 BUILT** (design §12): it was **FIVE sites, not three** — and the one the design missed is the worst: the TAKE-OFF climb measured hover height from the SEA, i.e. BELOW the deck the helicopter stood on, so it never climbed at all. Rail `RotorcraftModelTests.CE14004_*` on the REAL `cvn65-flight-deck`, 34/34 green with the rotorcraft + FlightGround suites, **three red-proofs** (take-off, landing-detect, resting pose) each reddening only CE-14004. Two fixture lessons kept in §12.3: a test flyer with no TKB template can never take off again (`StaysDown` treats it as a wreck — use the existing `Heli()` helper), and the 10 × 6 m `frame-platform` is smaller than a helicopter so its tail wheel hangs into the sea (correct behaviour, wrong fixture — and a real cue for slice D's deck spotting). ✅ **Full-suite delta: ZERO** — `Fdp.Toolkits.Tests` 42 failed / 6502 passed / 2 skipped of 6546 (7 m 56 s), and all 42 confirmed pre-existing against base `9c10debc` by reverting the three production files, rebuilding and re-running the eleven failing classes (design §12.4a). ⚠ One name differed and nearly became a false "mine": the base list came from an ISOLATED run and the after list from the FULL suite — `MissionDirectorSystemTests.MissionDirector_DoesNotAdvance_*` passes ALONE under both, so it is a suite-order flake. ⚠ `ThreatEvaluationParallelRailTests.P1_*` is a caller of `FlightGround.OnTheGround` and was the one to check hardest: red at the base too, green alone. ⭐⭐⭐ **CE-14006 BUILT — and CE-3819 is CLOSED** (design §14): a parked helicopter now rides a sailing carrier, within **1 cm** of her deck spot every frame for 2 s at 8 m/s. `AboardMarking.Mark` is the walker's marker **lifted out and SHARED, not copied** (ruling 9), called from `AirMotionSystem.Step` — ONE place, so slice C's fixed wing needs no marker work — and inside the `TerrainWorld.Asker` scope the step already opens, so a carrier never boards its own deck, for free. `CarrySystem` untouched, exactly as SA-R3 predicted. ⭐ §13's body-geometry probe proved UNNECESSARY: CE-14004's surface reader already gives the point the body rests on — the earlier row of a slice removed work from the later one. Gates: rail 1/1, red-proved (marker removed ⇒ red), **114/114** across every frame / carry / flight suite (the walker path is unharmed by sharing the marker — the risk this row carried). ⭐⭐⭐ **CE-14007 BUILT — SLICE A IS COMPLETE** (design §15). A carrier can now: hold an airframe that is ON THE GROUND to all 8 `FlightGround` callers and is no longer an air contact (CE-14005) · be landed on and climbed from (CE-14004) · CARRY a parked aircraft (CE-14006, closes **CE-3819**) · release its holds so passengers get out (CE-14007). Gates: rail + red-proof each row; `SquadManeuverTests` **499/500**, and the one red (`ST0_TheStochasticReaders_Allocate_ZeroBytes`, an ALLOCATION rail — exactly what my change could have caused) proved pre-existing by reverting `AirHolds.cs` and re-running: **498/500 at base, `ST0` still red**. ⚠ `Hrot.SimHost.Tests` had never been restored on this VM either — the third stale-binary trap is once per PROJECT per fresh VM, not once per VM. ⭐⭐⭐ **SCENARIO `nv-carrier-heli-ride` 5/5 PASS** — and it found **CE-14018**, a defect four rows of green rails could not see (design §16). A carried helicopter OSCILLATED off its deck: the marker asked `FlightGround.OnTheGround`, whose stillness clause is against the WORLD (0.5 m/s), and a helicopter carried by a 4 m/s ship IS moving at 4 m/s ⇒ un-marked → not carried → falls behind → slows → re-marked. Measured LIVE over the debug API: carrier x 1316.1, helicopter x 1323.8, their 40 m offset down to 7.7 m. ⛔ A velocity-RELATIVE test also fails (`Hover` zeroes a parked body's velocity every frame). ⭐ Fix: **stillness to BEGIN, proximity to STAY**. Rail strengthened IN PLACE (T-1 ③): the ship now carries a real `SimVelocity` and `Aboard` is asserted on every one of the 120 frames. Suites 59/59. ⚠ Two process lessons in §16.5: a green rail + a red scenario is the NORMAL state of a new feature here; and the cluster BOOTS PAUSED — my first live probe read a world at `simTime 0` and was worthless. ⭐⭐⭐ **ALL THREE SLICE-A SCENARIOS PASS** (design §17): `nv-carrier-heli-ride` 5/5 · `nv-carrier-heli-land` 4/4 · `nv-carrier-heli-launch` 4/4. The launch one first failed and found **CE-14020**: a GROUND move (`MoveToLocation`) ordered on an AIRCRAFT discards its height and flies it into the SEA — measured live, the helicopter left the deck, descended to z 0 and reported ARRIVED there; `AirPlatformMove` climbs correctly (0 → 36 → 85 → 116.9 m). ⇒ slice A is DONE and PROVEN in the product: three scenarios, two defects (CE-14018, CE-14020) and one asset bug (CE-14019) that the rails could not see. ⏭ **Slice B opened, measured, not yet built.** ⛔ **CE-14014 / CE-14015 SKIPPED to [DECISIONS_Aero](DECISIONS_Aero.md) §1 with a lean** — my own §10.4 fix was WRONG (`EqsResult.EntityId` is NOT free: `AliveFilterTest`/`FactionFilterTest` resolve it to an entity, and the struct is pinned at 32 bytes with its last padding spent). ⭐ **CE-14008 designed (§18)**: `Airfields.Table` is called INSIDE the motion step, every frame per air body, so a posed `TerrainRunway` per call is forbidden (R-2084) — the lean is ONE instance per framed runway, RE-POSED once a tick in the serial pre-pass that already builds `FramePoses`, keeping SA-R5's "consumers unchanged" promise AND zero steady-state allocation. ⚠ CE-14014 / CE-14016 / CE-14017 cannot be red-proved until a POSED runway exists, so CE-14008 comes first. ⭐ **CE-14008 first piece BUILT (§18.4)**: `TerrainRunway` gains a framed constructor and `Repose(in FramePose)` writing only `A`/`B`/`Along`/`PadSide` — `Length`/`PadRun`/`SpotsPerPad`/`Width` are invariant under a rigid frame, so every derived member (`At`, `OnStrip`, `Spot`, `Heading`…) is correct again with no further work, which keeps SA-R5's "consumers unchanged" promise literal. §18.3's prerequisite was measured FIRST: nothing sim-side stores a `TerrainRunway` across ticks. Rail red-proved; **36/36** across the four runway suites. ⚠ A stale binary nearly reported it green — the rail's first build FAILED and `--no-build` ran the previous dll printing "Passed! 7". ⛔ **§18.2's WIRING plan was measured WRONG and is corrected in §18.5 — the wiring is NOT built.** There is no serial pre-pass: `FramePoses.Of` is lazy and cached **per view PER THREAD** (`[ThreadStatic]`, `SlotsPerThread = 4`), refilled only when a stamp moves. ⇒ a framed `TerrainRunway` in the shared `TerrainWorld.Runways`, reposed from a per-thread table, would be written by several threads at once — a data race. ⭐ Revised lean: the POSED instance lives in the per-view table (created and reposed in `Fill`), one per table, and `Airfields.Table`/`EqsRunway.Table` answer terrain ∪ that table's, the combined list built in `Fill` so the hot path still allocates nothing. ⚠ The piece already pushed is safe precisely because nothing calls `Repose` yet. ⛔ **CE-14009 STOPPED BEFORE CODING by a measurement — CE-14021 filed (§18.6).** Writing `"runway": {...}` into the deck template was two lines away; one check of the footprint against `PadDepth` showed it would ship an asset whose derived parking is **40 m off the ship's side**: the deck is 330 × 85 m (half-width 42.3 m), `TerrainRunway`'s pads are land-sized (`PadDepth 65`, `SpotOffset 45`) and lie on the −Y side — over the water, and through the island at y ≈ −27. ⭐ Lean: a framed runway declares a STRIP only, pads forced to zero; deck parking is CE-14013's. ⚠ The PARKING half of CE-14015/CE-14017 is meaningless on a deck until then; the RUNWAY half is unaffected. ⭐ **CE-14021 BUILT (§18.6a)** — it was not a human-level call (a runway offering parking in the sea is a defect, not a judgement), so it was built rather than left waiting: the framed constructor forces `PadRun = 0` / `SpotsPerPad = 0`, so `FindParkingSpots` answers nothing for a framed runway BY CONSTRUCTION; the strip is untouched and nothing ashore moves (railed both ways). 37/37, red-proved. ⭐ **This unblocks CE-14009.** ⭐ **CE-14009 BUILT (§19)** — `FramePieces.Runway` parsed from the template's optional `runway`, in `PathsAboard`'s opt-in shape: no new asset kind, descriptor or wire value. The carrier declares a 310 m centre-line strip, 30 m wide at +19.54, clear of her island at y ≈ −27; the parse holds it to the SAME `MinLength`/`MinWidth` as a field; every other template gets null (railed). 48/48, red-proved. ⭐ **The POSING PASS is BUILT (§20)** — `FramePose.Runway`, made and re-posed inside `FramePoses.Fill`, **in the per-view per-thread table** (§18.5's correction: those tables are `[ThreadStatic]`, so a shared mutable runway would be written by several threads at once). The SAME object is kept while the slot keeps the entity, so **a refill allocates no runway** — pinned by `Assert.Same` across a move, which is what the hot path needs. Rail: she sails 400 m and turns 90°, the thresholds follow, her old centreline leaves the strip; 69/69, red-proved. ⭐⭐⭐ **CE-14008 COMPLETE (§21): a CARRIER IS NOW A RUNWAY THE EQS FINDS.** `FindRunways` answers her deck while she sails and **the EQS did not change** — her deck comes back as a PAIR like any runway (the pair's distance = her 310 m length), the answer follows her 600 m north, an asker ashore still gets the land runways. `RunwaysWith` returns the terrain's own list UNCHANGED when no deck is in view (the hot path costs nothing) and builds the combined list once per fill otherwise. Red-proved; **98/98** twice. ⚠ One run of those 98 showed a single failure I could NOT NAME — my grep discarded it, the same mistake as the earlier `tail`; two further runs were 0/98, so it is unidentified, not dismissed. ⛔ **CE-14022 filed**: a STAGED `data/shared` copy of a building template shadows the tracked one (that is why the rail first failed — the deck declared no runway through the NAS root). ⭐ **CE-14016 BUILT (§22.1)**: `RunwayUsableTest` looped `world.Runways`, so a FRAMED runway was never examined and a blocked deck would still have been offered; it now loops the same table the generator answered from. Rail: a clear deck answers, a solid on her strip empties the answer. **99/99**, red-proved. ⚠ Remaining there: `Usable` scans the TERRAIN's prisms, so a carrier's own ISLAND (a frame piece) still closes nothing — harmless for the shipped centre-line strip, named in §22.1. ⚠⚠ **CE-14014 DOWNGRADED, measured**: the generator and the usable test read the SAME posed object in the SAME solve, so the exact-equality match holds by construction — it is LATENT, not live (§22.2). ⇒ **DECISIONS_Aero §1 is now about CE-14015 alone**, which strengthens the lean for A and removes most of the case for B/C. ⭐ **CE-14017 CLOSED AS MOOT, no code** (§23.1): a deck can never produce a parking candidate (`Emit` loops `k < SpotsPerPad`, which CE-14021 forces to 0), so `Steep` never sees one — the same argument retires CE-14015's PARKING half. The row was dissolved by an earlier row. ⭐ **CE-14023 BUILT** (§23.2): reading that generator found a hole CE-14021 itself opened — a spotless runway `Emit`-then-`break`s and hides a spotted one's spots. ⚠ LATENT for a carrier (terrain runways come first in the table). 🔴 **My first rail used a deck and stayed GREEN with the guard removed — it proved nothing**; rewritten with a spotless TERRAIN stub, red-proved properly. **100/100**. ⭐⭐ **SLICE C STARTED — CE-14012, THE LENGTH RULE, BUILT (§24)**. No decision was needed: R-14001 already approved it. `TakeOffRunAvailable`/`LandingRunAvailable` are the run a strip MAKES AVAILABLE — ashore simply its `Length` (nothing on land changes by construction); the carrier declares 1800 m each. The two acceptance rules compare against those: her 310 m steel now ACCEPTS a jet needing 1500 m and still REFUSES a transport needing 2400 m, with no wire, hook or catapult simulated. 81/81, red-proved. ⭐ **Find that shrinks CE-14010** (§24.1): `Flight.cs:52` already derives `RollAccel = Vr²/(2·TakeOffRun)`, so taking the RUNWAY's available run makes the catapult acceleration fall out of the existing formula — to be MEASURED first, not assumed. ⭐ Merged backend (216 commits — mostly cross-lane merges carrying my own work back). ⚠ **ONE CONFLICT, resolved with care**: backend's side of the ID-blocks table carried **three STALE duplicate `aero` rows** (`CE-14018`, `CE-14021`, `CE-14022`) from successive merges of this lane, beside a NEWER `drone` row. ⛔ "Keep both sides" would have corrupted the table, so: my current aero row (`CE-14024`) + their newer drone row (`CE-15004`), the three stale aero copies and the older drone row dropped. `tracker-counts --check` OK (4805 rows); **135/135** across all eight of my suites after the merge. ⭐ **CE-14010 MEASURED to two sites, NOT built (§25)** — and §9.3's sign was INVERTED: `RollAccel = Vr²/(2·run)` means a LARGER run gives a SMALLER acceleration, so feeding the catapult's 1800 m in would make a jet accelerate more GENTLY and roll off the bow at taxi speed. 🔒 Correct: the ACCEPTANCE rule uses the run AVAILABLE (CE-14012, built); the PHYSICS uses the PHYSICAL distance. The two sites are `FixedWingModel.Airfield.cs:250` (the roll's acceleration) and `:207` (`left < p.TakeOffRun * 1.05f`, which on a 310 m deck is ALWAYS true ⇒ a jet would taxi back and forth for ever and never roll). ⛔ **Deliberately not built**: this is the fixed-wing motion model, a wrong acceleration is sim-critical AND subtle (it looks like flight), the rail needs the heaviest fixture in the programme, and the session has run ~12 h. ⇒ the next session starts from two named lines and a corrected sign. ⚠ **CE-14011 MEASURED and NOT built (§26): it is HALF-BLOCKED by `DECISIONS_Aero` §1.** The motion node has the `TerrainRunway` and could read `r.Frame`, but the BRAIN callers hold only thresholds from an EQS answer — which does not say whose frame they are — and it is the brain that NAMES the end through the claim. ⇒ the motion half alone would change nothing for a carrier, so building it would look like progress and deliver none. ⭐⭐ **That decision is therefore no longer bookkeeping: a carrier cannot launch into her own deck wind until an EQS answer can say whose deck a threshold is.** The lean is unchanged (A, the asker's side) and A covers it.

Also open and mine to raise: CE-14000 an authored landing route never diverts · CE-14001 cluster sampling · CE-14002 air defence on a cluster · CE-14003 a run that rarely does not repeat.

| # | from | item | state |
|---|---|---|---|
| 1 | [Aircraft follow-ups](HANDOFF_Coordinator_To_Aero_Aircraft_Followups.md) | CE-13142 — planes go home, and divert after 5 min | ✅ **DONE** — [as-built §19a](../../designs/air-attack/DESIGN_Airfields_And_Runways.md). S6 `af-sortie` 5/5, S9 `af-divert` 3/3, red-proofs 4/4, 12 of 13 plane scenarios pass (`ac-sam-dodge` is CE-3784, red before). ⚠ `ac-winchester` and `ua-air-strike` pass but differ from their goldens; `ac-winchester` differs the same way without this work |
| 2 | same | CE-13143 — the HQ | ✅ **DONE** — S8 `af-hq-sortie` 13/13 |
| 3 | same | CE-13150 — helicopters at a field | ✅ **DONE** — `af-heli-park` 7/7 |
| 4 | same | red-proofs and a cluster run for CE-13151 / CE-13152 / CE-4272 | ✅ red-proofs done (CE-4272, CE-13152; CE-13151's rail not re-proved); cluster run done: the ejection works; the jet is hit in 2 of 4 runs (CE-14002) |
| 5 | [Canopy routes](HANDOFF_Coordinator_To_Aero_Canopy_Routes.md) | CE-13153 — the canopy scenarios S1–S7, FIRST | ✅ **DONE** — S1–S7 pass. ⚠ the stack is 45 m above and 30 m beside, not AB-5's 15 / 30: ruled as built (R-14000) |
| 6 | same | CE-13154 the canopy flies a route · CE-13155 the landing pattern · CE-13156 HALO *(⛔ CE-13158 withdrawn into CE-13163, [STEER](STEER_Coordinator_To_Aero_Behaviors_CE13158_Absorbed.md))* | ✅ **DONE** |
| 7 | [Heavy drop](HANDOFF_Coordinator_To_Aero_Heavy_Drop.md) (R-4433; scope frozen at `5e5890461b`) | CE-13160 — `ab-c130-heavy-drop-raid`, FIRST | ✅ **DONE** — passes every row, drop to house |
| 8 | same | CE-13159 — the C-130 flies, seats, anchors, a brain | ✅ **DONE** (para doors provisional) |
| 9 | same | CE-13161 — the cargo descent and `CargoRig` (ui's CE-13166 waits for it) | ✅ **DONE** |
| 10 | same | CE-13162 — the HMMWVs in the hold, `ReleaseCargo` | ✅ **DONE** |
| 11 | same | CE-13163, the plane and the dispatcher — `AirDrop` over the manifest | ✅ **DONE** |


---

## `2026-12-24` — CE-14014 + CE-14015 built (user approved option A), and the stopgap's limit measured

⭐ **CE-14014**: `RunwayUsableTest.IsEndOf` matches within 5 m, not by exact float equality. ⚠ No red-proof — latent by construction; I wrote a rail,
saw it would pass either way, deleted it.
⭐ **CE-14015 PARTLY**: `Airfields.ReAnchor` refreshes a handle onto the deck's current pose, from the ONE funnel (`AirfieldUse.RunwayOf`) + the parking ask.
🔒 Asking more often is NOT the cure and makes it worse — the world position IS the system-wide identity (`RunwayClaims.On`).
⛔⛔ **MEASURED LIMIT (my own rail failed first):** a tolerant match cannot recover a handle held across the 2 s ask→answer gap (16 m vs a 5 m key).
⇒ the cure is frame-relative (`{Frame, Local}`, like `Aboard`) — filed **CE-14024**, and CE-14013 will want the same handle.
✅ 525/525 brain suites · 154/154 mine · ReAnchor red-proved.
⭐ **Tracker corrected**: CE-14004 / CE-14005 / CE-14008 were built on `2026-12-23` but left ticked-OPEN — a bookkeeping miss of mine, caught by the user's question.
⏭ Next: CE-14024 (frame-relative handle) with CE-14013 (deck spotting), or CE-14010 (the deck-relative roll, measured to two lines in §25).

## `2026-12-24` — CE-14024 slice 1 built (the frame-local claim)

⭐ A claim on a carrier's deck is kept FRAME-LOCAL and posed when read, so it survives her sailing 60 m — the case the re-anchor provably cannot (§27.2).
`AirfieldUse.RunwayOf` still hands back WORLD, so not one caller changed. 🔴 `EntityRef` was wrong here (a NETWORK id; `CoverClaim` is not replicated) —
an instrumented probe caught it resolving to null; a plain `Entity` is correct. Red-proved; 526/526 brain + 136/136 mine.
⚠ `design-digest.py --check` fails at the BASE commit too (233 docs without STATUS, 53 without INVENTORY) — pre-existing; this design is in neither list.
⏭ Slice 2 (`ReturnToBaseState`), then slice 3 (CE-14013 deck spotting).

## `2026-12-24` — CE-14013 deck spotting BUILT (slice 3); CE-14024 slices 1-2 done

⭐ A carrier offers her own parking at last: she DECLARES 8 spots beside her strip (CE-14021 had left her with none), posed in place, emitted, and CE-14023's
guards now ask `HasSpots` so a deck is not skipped. ⭐ Each spot MEASURED inside her real footprint with a 9 m margin — my first guesses were in the sea.
🔴 The first red-proof was INVALID: an `if (false)` mutation broke the build and the STALE BINARY printed PASS. Caught only because the command prints the build's
error count. Redone with a compiling mutation: 1 failed / 0 passed. ✅ 137/137 mine + 526/526 brain.
⏭ **OWED: the scenario** (R-4277) — an aircraft flies home to a sailing carrier and parks. It is also slice 2's missing end-to-end proof (§30) and is now UNBLOCKED.

## ⏭ NEXT, and it is the only thing owed: the scenario `nv-carrier-plane-recovers` (R-4277)

⭐ **Its expect rows are written UPFRONT in [§33](../../designs/naval/DESIGN_Shipboard_Aviation.md)** — 2 realism rows (strict) and 4 feature rows, with the
traps this programme has already paid for (⛔ never `MoveToLocation` on an aircraft — CE-14020 flew one into the sea; the cluster boots PAUSED; a run has
deleted a committed preview — CE-14019; prove the MOORED case first, SA-R10).
⭐ It is the R-4277 proof for CE-14013 + CE-14024 slices 1-3 + CE-14025 together, and slice 2's missing end-to-end proof.
⚠ Everything built so far is proven by RAILS, not by the product running — and the last defect (CE-14025, carrier basing silently broken) was found by writing
TOWARD this scenario, which is the argument for finishing it.

## `2026-12-24` — ⭐⭐⭐ THE SCENARIO PASSES, and it found a defect every rail missed

✅ **`nv-carrier-plane-recovers` 4/4**: a UH-60 flies home to a STOPPED carrier (SA-R10's easy case first), finds her, lands on one of her DECLARED
spots measured IN HER FRAME, and is ABOARD her. It is the R-4277 proof for CE-14013 + CE-14024 slices 1-3 + CE-14025.
🔴 **It went RED on its first run** and found **CE-14026**: `Parked` gated on a 1 m ground clearance, but an airframe rides on its GEAR — measured in
the run, a UH-60 rests 1.1-2.1 m above her deck ⇒ `Aboard` was never marked ⇒ **an aircraft standing on a carrier did not ride her**. Every rail was green.
⭐ Narrowed by PROBE rows bisecting the final position (the scenario equivalent of instrumenting) — position first, then gear height.
⚠ Filed with the measurement, not fixed at the end of a long session: **CE-14027** (`OnTheGround` still uses 1 m, so a parked aircraft still reads as an
AIR CONTACT) and **CE-14028** (two clearances for one question: `AirHolds` gives a rotorcraft 1.5 m).
⏭ Next: CE-14027 + CE-14028, then the SAILING version `nv-carrier-plane-recovers-underway` (SA-R10 says the stopped one first, and it now passes).

## `2026-12-24` — CE-14027 confirmed, and the one-line fix REFUTED before it was written

⭐ CE-14027 is REAL, but not for the reason I filed it: `OnTheGround`'s FIRST arm (`Airborne == 0`) answers for a LANDED aircraft, so the scenario's is fine.
I had skipped a branch — the CE-147 shape. ⭐ It bites the arm that IS reached: a PLACED airframe (`Airborne = 1`, CE-3819) falls through to the height test and
rests on its GEAR at 1.75 m where the clearance is 1 m ⇒ **its own side's air defence can be cued at a helicopter parked on a carrier**. CE-14005's rail passes
only because it places the airframe at agl 0.
🔴 **And the obvious fix is wrong**: `LocomotionClass.Rotorcraft` is 'a helicopter, A QUADCOPTER' — one class for both — so giving that arm 5 m would make a drone
hovering still at 4 m read as ON THE GROUND and blind air defence to hovering drones. A worse defect, as a one-line change.
⇒ CE-14027 stays OPEN with the measurement; **CE-14028 WITHDRAWN** the same day — a constant cannot answer this; the airframe's own gear height can.
⏭ Next: CE-14027 properly (gear height from `BodyGeometry`), then the SAILING scenario.

## `2026-12-24` — CE-14027 BUILT, and CE-14026's constant corrected by it

⭐ `BodyGeometry.RestingHeight` already existed and answers per TYPE (0 without gear contacts). Both gates now use `GroundClearanceM + RestHeightOf(e)`:
a PLACED UH-60 on its 1.75 m gear is ON THE GROUND (no longer an air contact its own side can be cued at), and a quadcopter keeps the tight clearance
BY CONSTRUCTION. ⭐ `GearClearanceM` DELETED — the flat 5 m I shipped two hours earlier would have marked a drone hovering still 4 m over a deck as ABOARD.
🔴 **The drone half of the rail did NOT bite at first — the THIRD rail this session that proved nothing**: 4 m above a DECK, `SurfaceZ` answers the ground
beneath her, so the drone was excluded by the surface, not the clearance. Moved over open ground, it bit. ⇒ a rail is finished when a mutation of THE LINE
IT IS ABOUT turns it red, not when it is green.
✅ 179/179 rails · `nv-carrier-plane-recovers` 4/4.
⏭ Next: the SAILING scenario `nv-carrier-plane-recovers-underway` (SA-R10's moored case now passes), then CE-14010 (§25, measured to two lines).

## `2026-12-24` — ⭐⭐⭐ THE SAILING RECOVERY PASSES: the user's original question is answered by the PRODUCT

✅ **`nv-carrier-plane-recovers-underway` 5/5** — a UH-60 flies home to a carrier UNDER WAY at 4 m/s, recovers onto a deck that has moved several hundred
metres since its home was authored, lands on one of her DECLARED spots measured IN HER FRAME, and rides her. 🔒 The user asked on `2026-12-23`: *"can an
aircraft ever land on the carrier which is a moving vehicle carrying a 'portable' runway?"* — it can, and the product shows it.
⭐ **F3 (she has steamed ≥150 m) is the load-bearing row**: without it the scenario could pass against a moored ship.
⭐ It passed FIRST TIME, which is SA-R10 paying off rather than luck: the MOORED case had already found and fixed CE-14026, so by the time the deck moved the
only thing left to test was the movement.
⏭ Next: CE-14010 (the deck-relative roll, measured to two lines in §25) and CE-14011 (blocked on `DECISIONS_Aero` §1) — the FIXED-WING half; the rotary half is done.

## `2026-12-24` — ⭐⭐⭐ CE-14010 BUILT: a jet launches from 310 m of steel

✅ **`nv-carrier-jet-launch` 3/3** — an A-10 needing 950 m ashore launches from her 310 m deck, climbs away, and NEVER touches the water (the realism row:
a jet rolling off her bow below flying speed goes into the sea).
🔴 **The scenario corrected the design TWICE more**, after §25 had already caught the inverted sign by measuring: `min(run, length) × 1.05` is SELF-DEFEATING
on a deck (325 m can never be left once it lines up 20 m in ⇒ it taxied for ever and never rolled), and reaching Vr at the END of the deck leaves NO margin
(it went into the sea at t 30 s) ⇒ `CatapultShare = 0.6`.
⚠ This is the row I deferred at hour 12 as "sim-critical and subtle". It was — and what made it safe was not more care in reading but a scenario whose realism
row is `never touches the water`.
✅ 156/156 rails; the LAND take-off is untouched (the assisted branch fires only when a strip declares more run than it has).
⏭ Remaining: CE-14011 (wind over deck), half-blocked on `DECISIONS_Aero` §1.

## `2026-12-24` — CE-14020 reframed; the lane is otherwise IDLE

⭐ **CE-14020 is an AUTHORING trap, not an order-path defect** (§39). `DESIGN_Air_Operations.md` §7 rules that a Move ORDER resolves to `AirPlatformMove`
(R-278) and §981-984 records this very defect being fixed once before; the routing exists in code (`Fulfils = OrderKind.Move` with `Classes`). My scenario
named a BEHAVIOUR directly and bypassed it — so my original row wording was wrong. The fix is a LOUD FAILURE in the ground-move node when given an aircraft,
NOT routing; not built here because that guard sits in a behaviour used by everything that walks or drives.

### ⏸ IDLE — waiting for a handoff or a decision

**Shipboard aviation is COMPLETE and proven in the product** (rotary: launch · land · park · ride · recover, moored and under way; fixed wing: launch from the
deck, with the length rule refusing what she cannot operate). Four scenarios green: `nv-carrier-plane-recovers`, `-underway`, `nv-carrier-jet-launch`, plus the
earlier three.
**Open and waiting on the user:** `DECISIONS_Aero` §1 (the runway EQS identity — now only about a SAVED home naming a ship), which half-blocks **CE-14011**
(wind over deck).
**Open, unblocked, deliberately not started:** CE-14019 (a scenario run deletes a committed terrain preview), CE-14020 (above), CE-14022 (a staged template
shadows an edited one) — all filed with their measurements.

## `2026-12-24` — CE-14029: the overhead hold FIXED and proven; the approach still flies it into the sea

✅ **Fixed and proven (§42):** a ship is not an obstacle on her own flight deck. `Airfields.Busy` skipped a body only if it was HIGH above the strip or RODE
WITH the asker, and a carrier fails both on her own deck ⇒ her deck read as permanently BUSY and a returning jet held overhead for 500 s. The asymmetry that
hid it: ON her deck the aircraft DOES ride with her, so TAKE-OFF cleared normally. Land runways untouched by construction; 165/165.
🔴 **Still red (§43):** it now descends — but INTO THE SEA at t 219 s, never touching her deck. A sharpened probe (`Z > 10`) proved the end state is water;
my earlier `Z < 30` could not tell her deck from the sea, so "descends to deck height" was my rail's looseness, not a fact.
⛔ **My braking hypothesis was wrong and is REVERTED**: the arrestor-wire mirror of CE-14010 left the water contact at the SAME frame ⇒ it never reaches her
deck to roll out. That rollout gap is real for later, recorded, but it is not this row.
⭐ **Next: the trajectory**, not a third hypothesis — x/z over t 150–230 through the debug HTTP API, which an `atEnd` probe cannot give.

## `2026-12-24` — CE-14029: the trajectory, watched live — it flies a 5.5 km LAND CIRCUIT around a 310 m deck

⭐ The third move, as committed: watch it fly, over the debug HTTP API with the orders issued by hand.
📐 The pattern reaches **x ≈ −4230**, 5.5 km west of a ship at x 1250, for a strip 310 m long. The phase is `Landing` throughout — it never cruised to the
ordered point 4 km east — and the descent is a constant −4.1 m/s from 245 m, about 3°, so the glide itself looks right.
⇒ **The problem is the CIRCUIT**, not the flare, the rollout or a height reference — the three things I guessed, two of which §43 already killed.
⚠ Measured no further: the trace does not show which term sizes the pattern, and I am not guessing a fourth time. The next step is `PlanJoin`'s radius.
⭐ **Two API gotchas worth keeping**: `POST /scenario/load/live` does NOT replay a scenario's `do` rows (they are the regression harness's — issue them with
`POST /entities/{id}/order`), and a `POST` with no body answers **411 Length Required** (send `-d '{}'`).

## `2026-12-24` — ⚠ CORRECTION: my own order confounded the trajectory trace

🔴 §44 read the live trace as "it circles, descends part-way and goes round again". **The second lap was MINE**: at dt 86 I issued `ReturnToBase`
mid-approach, and the aircraft had been descending steadily and CONVERGING on her from dt 62.9. The "goes round again" was the recovery from my own order.
⇒ **"the problem is the circuit" is NOT established.** This is the same shape this lane has now recorded four times for rails — asserting the outcome without
checking what produced it — done here to a live trace.
✅ **Uncontaminated and standing:** the pattern's far turn is 5.5 km west of her for a 310 m strip · the phase is `Landing` from the first sample · the
descent is ≈3° and converging · `radius = p.TurnRadius` sizes the pattern (read at `:159`). The regression evidence also stands on its own: water at t 219.
⭐ **Next, stated so it cannot be confounded again:** order the launch and send NOTHING; watch to touchdown or to the water.

## `2026-12-24` — CE-14029 REFRAMED by a clean run: a fixed wing CAN recover onto her; the APPROACH dips into the water

⭐⭐ **Launch order only, nothing after:** taxi on her deck → roll her 310 m → **airborne past her bow** → flies the move → `Completed` → enters `Landing`
**unprompted** (its HomeRunway is her deck) → **DOWN ON HER DECK at t 269.9, z 19.54, air=0.**
🔒 So a fixed wing CAN launch from a 310 m deck and recover onto it, and it needs no order to come home.
⚠ **The limit of that reading, stated:** I have NO samples between dt 132 and t 269.9 — a `head -60` closed my watcher's pipe — so I cannot say that run did
not also dip. The regression breaks `z < 1` at t 219–227 every time.
⛔ Removing the scenario's `ReturnToBase` at 90 s did NOT change the verdict (219 → 227). It was a real interruption (§45) but not the cause.
⇒ **CE-14029 is now "the approach dips into the water", not "it never lands."** Next: sample the approach CONTINUOUSLY from t 150 to touchdown — never
through a pipe that can close.

## `2026-12-24` — 🔴 CE-14029 MEASURED EXACTLY: the FLARE is land-sized

⭐ Sampled continuously to a file (launch order only). Her deck is **x 1090 → 1400 at z 19.54**:
`t=215.3 x=1051 z=37.3 vs=-4.1` → `t=216.9 x=1174 z=30.9` (over her deck, **11.3 m above it**) → `t=218.5 x=1297 z=25.0 vs=-2.6` (**flare begins**) →
`t=220.1 x=1419 z=22.5 vs=-0.9` (**past her bow, still 2.9 m up**) → `t=221.7 x=1537 z=-11.37 air=0` (**DOWN IN THE WATER, 137 m past her**).
✅ The glide is RIGHT: a constant −4.1 m/s ≈ 3°, dead on her centreline to the decimetre.
🔴 **The FLARE is land-sized**: it bleeds −4.1 → −2.6 → −0.9 over a distance needing 300 m+ to settle, and her whole deck from the threshold IS 310 m.
⇒ **An aircraft must be flown ONTO a deck, not flared over it.** Not the circuit, not a height reference, not the rollout, not the Busy gate — the four I guessed.
⚠ One earlier run in the same configuration DID end on her deck (§46), so the outcome VARIES; a fix must land it on her EVERY time.

## `2026-12-24` — ✅ CE-14029: the LANDING is fixed — a jet is flown ONTO her deck and lands on her

⭐ `AimOn(r)`: ashore the glide aims `AimM` (300 m) past the threshold; on an ASSISTED strip a quarter of her deck. ⛔ 300 m on a 310 m deck aimed 10 m short
of her bow. And there is **NO FLARE on a deck** — it is flown onto, not floated over.
🔴 **Proven by the TRACE, not the suite:** before — down at x 1537, z −11.37, **137 m past her bow in the water**; after — down at **x 1149, z 19.54, ON HER
DECK**, 59 m past her threshold, and **MIN z never below deck height**. ✅ 165/165 land rails.
⚠⚠ **The scenario verdict barely moved (227 → 225.5)** and on that alone I would have reverted a CORRECT fix, exactly as §43 reverted the braking one.
⇒ **a scenario's pass/fail is not the only evidence: when a fix targets a measured quantity, measure THAT quantity.**
⛔ **Still open:** the regression breaks at t 225.5, AFTER the t 216.8 touchdown ⇒ it lands on her, then something puts it in the water. Suspect: the TAXI-IN
to a parking spot on a 310 m deck. Next: sample PAST touchdown (the sampler currently stops at `air=0`).

## `2026-12-24` — 🔴 CE-14029's remainder MEASURED: it lands on her, then TAXIS OFF HER PORT SIDE

⭐ The live sampler failed three times on startup friction, so the question went to the regression's own `atEnd` probes — one run, no API.
**End state:** x is INSIDE her 1090→1400 deck (not past her bow, not astern) · **y < 175** while her hull spans y 177.7→262.3 · z in the sea.
⇒ **It lands on her deck, rolls out, and the TAXI-IN drives it off her PORT SIDE into the water** — the suspect §48.2 named, now measured. It fits every
row: F3 (put down) passes, F1 (aboard her) fails, and the realism row breaks at t 225.5, nine seconds after the t 216.8 touchdown.
⚠ **Suspect, not yet measured:** `TaxiIn` routes via the runway's lane (`HalfWidth + LaneOffset` = 32.5 m, still on her) but a land PAD reaches 65 m and a
generic spot 45 m — both over her side. ⭐ Next is a **READ** of `TaxiIn`'s legs against a framed runway, not another run.
⭐ Two lessons this row paid for twice: **when the instrument keeps failing, change the instrument**; and **probe the end state in three axes** — z alone said
"in the water" and I guessed twice, x+y+z together said "alongside her, off the port side", which is the answer.

## `2026-12-24` — ✅ CE-14029: A JET PARKS ON HER DECK (3 of 4 rows green)

⭐ Two fixes, both straight from the §49 measurement:
1. **the rollout's spot picker** — for a framed runway `OnPad` is false everywhere (CE-14021 removed her pads), so it fell through to `r.Spot(end, 0)`, the
   LAND pad at `SpotOffset` **45 m** off her centreline, and the retry loop `i < 2 * SpotsPerPad` was `i < 0` and never ran ⇒ y = 220 − 45 = **175**, and her
   hull ends at **177.7**. The measured end was y < 175 — an exact match. Now a deck picks from `r.DeckSpots`.
2. **`Rest`'s height** — `f.Ground` unless `OnPaved`, and her spots sit 26 m off the centreline, outside her 30 m strip ⇒ it rested on the **SEA**. Now
   `f.Surface`, the CE-14004 accessor added for exactly this.
✅ **F1 aboard her · F2 on one of her DECLARED spots IN HER FRAME · F3 · end z on her deck — all now PASS** (all were failing). 193/193 rails.
🔴 **One transient left:** R1 at t 225.75, ~9 s after touchdown, after which it recovers and parks correctly. ⚠ The obvious cause (the `SurfaceZ` hint) was
tried and **reverted** — same frame, unproven. Needs the trace between t 216 and t 226.

## `2026-12-24` — ✅✅ CE-14029 CLOSED: THE FULL CARRIER ROUND TRIP IS GREEN

```
PASS (F1) back aboard the carrier · PASS (F2) on one of her DECLARED spots, IN HER FRAME · PASS (F3) model put it down
PASS (R1) NEVER touches the water · PASS (R2) stops ON her deck, not past her bow or astern
```
🔒 **Born on her deck → launches off her bow → flies its mission → recovers onto her UNPROMPTED → stops on her deck → parks on her declared spot.**
⭐ The last defect, from a full-rate trace: touchdown x 1140.9 z 19.54 → rolled out to x 1401.1 (her bow is 1400) → x 1409.7 z −23.25. **260 m of rollout on
259 m of deck.** Fixed with `BrakingOn`, her arrestor wire — **the change I built and REVERTED at §43**, where the revert was RIGHT because the aircraft was
still landing 137 m past her bow and nothing could prove it. ⇒ **a fix can be unprovable until an earlier one lands.**
⭐ Five fixes on this row; four were invisible to every rail and **none** was found by reading code. The trace found every one.

## `2026-12-24` — 🔴 CE-14030: a REGRESSION I introduced — an aircraft recovering onto a ship STOPS HER

⚠ Found by re-running the carrier suite after CE-14029 — exactly why R-4277 says to run it.
✅ `nv-carrier-jet-round-trip` · ✅ `nv-carrier-plane-recovers` (moored) · ✅ `nv-carrier-heli-ride` (**she sails 250 m** with a helicopter parked aboard)
🔴 `nv-carrier-plane-recovers-underway`: every AIRCRAFT row passes — it recovers onto her and parks on a declared spot — but **F3 fails: she never steams.**
Probes: her x is not even > 1260 from a start of 1250.
⛔ NOT "framed ships cannot move" (the green control proves otherwise) · NOT an exception (clean log, full 10801 steps) · NOT the scenario (order intact).
⇒ **The green control and the red case differ by ONE thing: the aircraft is running `ReturnToBase` onto her.**
⭐ Suspects, all mine and all per-tick: **CE-14024 slice 2** (`RunwayOf` every tick → `DoorStates.Of` → a `FramePoses` build in the brain phase) · **CE-14025**
(a `GetComponentRW` write to `HomeRunway` every tick) · **CE-14008** (`Repose` mutates the shared posed runway).
⛔ Filed, not fixed: too long a session to start a new per-tick frame-table investigation, and four of my last five hypotheses on the neighbouring row were
wrong. The next session gets a tight bisect target instead: three named commits, a green control and a red case differing by one behaviour.

## `2026-12-24` — ✅ CE-14030 RESOLVED: it was NEVER my regression

🔒 Her ordered goal was **x 2100**. Terrain/backend's **CE-5092** open-water grid for `coast` is **40 × 40 cells of 50 m = 2000 m**, and a ship of ≥ 100 m now
plans an open-water route that must end AT its goal or there is no route. ⇒ a **310 m** carrier ordered **100 m beyond the grid** never moves.
⭐ Goal **2100 → 1900** ⇒ `nv-carrier-plane-recovers-underway` is **5/5**, nothing else changed.

⛔ **I had filed it as "a regression I introduced" and named three suspects, all mine, all wrong.** The bisects — CE-14024 slice 2 off, CE-14025 off, CE-14026 off
(that one flipped F1 red, proving the switch worked) — each left her still stopped. ⇒ three eliminations bought more than three hypotheses, because each was a fact
whichever way it came out. The answer came from **reading the commit range**, which was full of other lanes' work including a ship-movement rewrite.
⭐ **The habits:** "I changed things and something broke" is a hypothesis, not a diagnosis · on a lane that merges others, read the range before blaming your own diff ·
a green CONTROL (`nv-carrier-heli-ride`, goal inside the grid) is worth more than a suspect list.
📌 **CE-14031 filed to terrain/backend**: the route refusal is SILENT in a scenario log, so it presents as "the ship ignores her order".

### The carrier suite, all green
`nv-carrier-heli-ride` · `nv-carrier-heli-land` · `nv-carrier-heli-launch` · `nv-carrier-plane-recovers` · `nv-carrier-plane-recovers-underway` · `nv-carrier-jet-launch` · `nv-carrier-jet-round-trip`

## `2026-12-24` — ⚠ CE-14019 corrected: "reproduced" was too strong

✅ The observation is real — twice, `git status` showed the committed `assets/terrain/coast/preview.jpg` deleted, restored with `git checkout --`.
⛔ The trigger I named ("a scenario run deletes it") is **not supported**. Four probes today, all negative:
① `scenario-regression.sh nv-carrier-heli-land` (coast) · ② the same with `assets/terrain/coast/` READ-ONLY — survives, the run still PASSES, nothing complains ·
③ hand-driven `--mode all` + `POST /scenario/load/live` + kill · ④ the same + `POST /scenario/save` (ok:true).
⇒ downgraded to **observed twice, trigger unknown**, with the four negatives recorded so nobody repeats them.
🔒 **The lesson, for the second time today:** "it happened while I was doing X" is not "X does it". I wrote a mechanism into a tracker row from a correlation —
exactly as I wrote "a regression I introduced" into CE-14030 — and both were corrected by the cheapest experiment: **try to make it happen on purpose.**
⭐ A row claiming a TRIGGER names the command that reproduces it; if you cannot write that command, the row says *observed*, not *reproduced*.

## `2026-12-24` — ⭐ CE-14020: INVENTORY done, TWO fixes killed before building

⭐ The seam: **`Hrot.Core/Tkb/BehaviorFit.cs`** (`Fits`/`FitsAnyClass`/`ClassesOf`) with **ONE production adopter** (`ScenarioMissionService.cs:150`, the editor's offer
list); `DebugApiService.Orders.cs:123-127` checks a behaviour name **EXISTS** and never that it **FITS**.
⛔ **(a) refuse a misfit at the order path — DEAD:** `MoveToLocation` **declares `AirPlatform`** (`CgfNodes.cs:713`) ⇒ `Fits` returns true, the check is inert.
⛔ **(b) drop `AirPlatform` from its Classes — DEAD:** deliberate and golden-backed (`DESIGN_Orders_Params_Entity_Classes.md:2761` *"the golden showed them vanish without
it"*; :2778 the 7 aircraft types keep it) ⇒ it would revert a measured decision. **R-129 caught this one before any code moved.**
⇒ ⭐ **LEAN (c):** resolve by class **at the attach** to `AirPlatformMove` — which is what `R-273` / `AQ90 A1` already say an ORDER does (*the receiver picks*); the
by-name path is the single place that bypasses it. Keeps all 124 rows working; a refusal would break the aircraft ones.
⛔ Not built — blast radius **124 `MoveToLocation` rows across 60 scenarios**; gates on the naval + air suites and a re-read (never a blind regenerate) of
`TheOfferedBehavioursFitTheEntityTests`'s golden.

## `2026-12-24` — ✅ DECISION §1 answered by the user: **"Leave as built"**

⇒ a saved `HomeRunway` may name a ship and nothing special is done about it (option A, my lean). The home is re-anchored every tick against her live pose, so the saved
value is a hint and never a stale truth — which is why it found her across a full 7 km sortie.
⇒ **`CE-14011` (wind over deck) is UNBLOCKED** and is the next row.

## `2026-12-24` — ✅ CE-14011 BUILT: wind over the deck

🔒 **The apparent wind over a deck is the true wind minus her own velocity.** Steaming into the wind lengthens the vector, which is what a carrier turning into
the wind buys her aircraft. Ashore (frame null) the arithmetic is bit-for-bit unchanged.
⭐ **The half-block had already dissolved**: `CE-14024`'s `Airfields.Resolve` finds the live runway *and its Frame* from exactly the two endpoints a brain caller
holds. No signature change, no new plumbing. ⚠ Nobody re-checked the blocker when the thing that dissolved it was built — it was found by reading the row against
today's code.
⭐⭐ **Two entry points, one rule** (`IntoWindOver`): the motion node gets a `TerrainRunway` overload because it already held `r` and asks every frame (R-2084);
the brain keeps the endpoint overload.
**Gates:** 195/195 land rails · 12/12 claim rails · 0 build errors · `nv-carrier-jet-launch` PASS · `nv-carrier-heli-launch` PASS · red-proof: drop the
`SimVelocity` term ⇒ the carrier rail RED, the ashore rail still green.
⚠ **A stale binary printed `Failed: 0, Passed: 21` with 12 build errors** (the weather's fixed-size buffers need `unsafe`). Printing the error count beside the
test count is what caught it.

## `2026-12-24` — ⛔ CE-14032: four hypotheses dead, guessing STOPPED

⭐ Answered two lanes' notes, fixed CE-14019 (a terrain re-import deletes the committed preview) and built CE-14011 (wind over the deck).
⛔ **On CE-14032 I was wrong four times in one day** — my re-anchor, ui's spot query, my 'fixed wing goes home via the motion model' (`HomeRunway` is in NEITHER
motion model) and my 'it has no brain' (the GREEN scenario's helo has none either and lands fine). Each was written as a hypothesis and killed cheaply; **no code
was changed on any of them**, but one wrong NOTE reached ui and was corrected.
⭐ **Next session: a COMPARISON table, not a fifth hypothesis** — both scenarios on the same clock (t 10/30/60/120/200) for `hasBrain`, `Aboard`, `phase`, position.
The one measured difference standing: the red helo is **Aboard at spawn** (parked on her deck); the green one starts airborne.

## `2026-12-24` (late) — CE-14032: the comparison table landed; the JET row is still VOID

✅ **The table convicted my own feature test**: `nv-carrier-plane-recovers-underway`'s helo starts airborne 200 m out, lands at t 31 while she has barely moved, and
sits — **no sortie, no return, no brain**. ⇒ it tests *"an aircraft lands on a deck"*, not *"recovers onto a ship under way"*. ui's original sentence was right and my
correction of it was wrong; both are fixed in their note.
⛔ **The jet row — the one case that demonstrably returns — did NOT measure**: `t` stayed 0.0, the sim never advanced, the run is void. Four failures on my
hand-rolled probe tonight (HTTP 409, wrong entity key, wrong order params, dead sim).
⭐ **Next session, do it the cheap way**: put the question in the SCENARIO (`expect` + `after`/`never`), which the harness runs correctly and proves it RAN
(`steps`, `simEnd`); reach for `GET /entities/{id}/brain` only for the one column a scenario cannot express.
⛔ **Nothing about the jet may be asserted from tonight's runs.**

## `2026-12-24` (late) — ✅ CE-14032 answered through the harness, and §59's kill was invalid

⭐ The same `expect` row in both scenarios — *has a RUNNING BEHAVIOUR at the end* — answers it in **one** run: **jet ✅** (recovers onto her), **helo ⛔** (never
comes home). ⭐ Four hand-rolled probes had failed at this; the harness did it first time, exactly as §60.5 prescribed.
⚠ **It rehabilitates §58 and convicts §59**: I had killed "it has no brain" because the green `-underway` helo has none either — but that one **never returns at
all**, it only lands off its initial intent, so I compared against a scenario that does not do the thing in question.
⭐ **The shape (a correlation over three cases, NOT a proven mechanism): recovers ⇔ has a running behaviour.**
🔒 **Next: why does the jet get one and the helicopter not?** The helicopter carries a `Behavior` key in its scenario entity and the jet does not, so the obvious
reading is backwards — look there first.

## `2026-12-24` (late) — ⭐ CE-14032: TWO defects separated, ui's reproduced, and §59's kills revived

⭐ ui pointed out their walk already exists as `scenarios/tutorials/tut-19-the-carrier` with the return as a PLAN step. Copied to
**`nv-carrier-heli-plan-authored-return`** (their key untouched), run to t 420: **ReturnToBase IS running at the end**, and it is **still airborne, never aboard**.
🔒 **Two different defects**: aero's API-ordered case has **no behaviour at all** and sits; ui's **runs `ReturnToBase` for 420 s and never lands**. Everything aero
measured tonight was on its own one.
⚠⚠ **§59's kills are revived**: it buried the re-anchor and the spot-query hypotheses because *the brain never runs* — but in ui's case it does, so both are
**candidates again (not conclusions)**. The kill used evidence from the wrong case.
⭐ **Next**: ui's case with the brain trace armed, or `expect` rows on the runway handle — which reaches its failure first, the runway lookup or the spot pick?

## `2026-12-24` (late) — ⭐⭐ CE-14032: the candidate is NAMED — the parking sensor is never re-pointed

🔒 `ReturnToBaseBehavior.Choose` creates its `FindParkingSpots` child sensor **only when it does not exist**, with `ContextPoint1 = ws.RunwayA` frozen at that
moment — `ContextPoint1` appears **exactly once in the file**, no repoint, no `Refresh`. ⭐ The sibling `EqsTacticsNodes` has the proper pattern
(`repoint = Moved(...)` ⇒ `EqsChildSensor.Refresh`): **the seam exists and is under-adopted.**
⭐ It fits every measurement — the aircraft follows her (its own handle IS re-anchored per tick) while the SENSOR searches where she was; at radius 500 after a
~350 m move her deck spots fall past the edge ⇒ no spot ⇒ no claim ⇒ ui's "asks again forever".
⛔⛔ **NOT PROVED. It is a code reading, and five accounts on this row were wrong today, each feeling this solid. NO CODE until a rail red-proves it** — the rail,
the fix and the gate are all named in §64.

## `2026-12-24` (late) — ⚠ CE-14032: the repoint is real, red-proved, and does NOT fix the row

✅ The rail passes: anchored where she WAS after a 350 m sail her declared spots are out of reach (0); re-pointed at her current threshold she offers them — the
anchor is the only difference. `Choose` now re-points via `EqsChildSensor.Refresh`, the sibling node's own pattern.
🔴 **The scenario did not move**: the identical table comes back (DX1 no claim, F1/F2 red). ⇒ **a real defect fixed, NOT ui's.** The code is kept (red-proved in
isolation, adopts an existing pattern) but **does not close the row**.
⭐ **Next, and no new hypothesis first**: ① is `Choose` entered at all (brain trace)? ② does the repoint fire? ③ **does the sensor ever ANSWER
(`EqsCognitiveBuffer.IsReady`)?** ⚠ ③ has never been checked and would present exactly as ui described — *"it asks again forever."*

## `2026-12-24` (late) — ⛔⛔ CE-14032: TWO INSTRUMENTS DISAGREE; §61 and §62 are in doubt

In the same scenario at t 200 the harness probe *"it HAS a running behaviour"* **PASSES** while the API says **`hasBrain: false, No BehaviorState`** and
`CoverClaim` is **null**. The helo's position (1249.3, 885.6, 137.3) matches ui's walk exactly, so the run is faithful — **the readings disagree.**
⚠ **§61** (the jet/helo brain split) rested entirely on that probe shape; if an `on:field` `!=` row passes vacuously against a MISSING component, the jet's PASS is
vacuous too, and **§62** (two different defects) was built on §61. ⚠ But the two helos gave DIFFERENT verdicts on the same row, so it is not uniformly vacuous.
⭐ **Next, before any further conclusion**: ① read `ScenarioVerification` for the ABSENT-component semantics ② re-read §61/§62 ③ check whether `/brain` and the
harness read the same world.
⛔ **Until ①, nothing in §61/§62 may be quoted — and ui already holds §62's "two defects".**

## `2026-12-24` (close) — the repoint's REGRESSION GATE, and where the lane stands

⭐ The CE-14032 repoint touches SHARED behaviour code (`ReturnToBaseBehavior`), so the carrier suite was re-run after it:
`nv-carrier-jet-round-trip` **PASS** · `nv-carrier-plane-recovers-underway` **PASS** (plus 195/195 land rails and 12/12 claim rails earlier in the day).

### What this session shipped
| | |
|---|---|
| ✅ **CE-14011** wind over the deck | built, red-proved, both launch scenarios green |
| ✅ **CE-14019** a terrain re-import deleted the committed `preview.jpg` | diagnosed (mechanism + correlation) and fixed; importer suite 123/123 |
| ✅ **CE-14030** "a regression I introduced" | resolved — it was never mine (another lane's open-water grid edge) |
| ⭐ **CE-14020** | inventory done, **two fixes killed before building** (one inert, one would have reverted a golden-backed decision) |
| ⭐ **CE-14032** | ui's defect reproduced by machine, separated from aero's, narrowed to "runs `ReturnToBase`, never claims"; one real sub-defect (the never-re-pointed sensor) found, red-proved and fixed — ⛔ **and it does not close the row** |
| ✅ notes answered | **tutorial** (their red is unjudgeable until the terrain is warm) · **ui** (three notes, including two corrections of my own claims) |

### 🔒 The one standing instruction for whoever picks this up
⭐⭐⭐ **Where the harness and the HTTP API disagree, believe the HARNESS** (§67). Its comparison semantics are read and sound, it proves its run ran, and on this
row it agreed with a human watching the product while the API did not. ⛔ Every wrong turn I took today that cost more than one run came from trusting a
hand-rolled probe over it.

## `2026-12-24` (late) — ⭐⭐ CE-14032: the LOOP found — `Choose` destroys its sensor before it can answer

⭐ `DX1` was `atEnd` only, so **DX5** now asks at ANY moment: **in 420 s it never holds a claim once.** With `ReturnToBase` running throughout, the failure is
inside `Choose`, and the code says what it is: `Ensure` creates the child ⇒ a **10 s** grace ⇒ **`Destroy` runs whether or not it answered** ⇒ no spot ⇒ clock
reset ⇒ next tick recreates it. **An answer slower than 10 s is destroyed before it readies, for ever** — ui's words exactly.
⭐⭐ **It explains the repoint's null result**: the sensor is recreated each cycle, so its anchor is always current and a repoint can have no effect. That is a
prediction confirmed by a measurement already taken.
⚠ Still a code reading — the child is brain-local (`networkId 0`), so the API cannot read it. Cheap proof: a rail driving the loop, or `AskSeconds` raised in a
**scratch** build. ⛔ **Do not fix by raising `AskSeconds`** — that hides a slow sensor; keep it alive until it answers.

## `2026-12-24` (late) — ⛔ CE-14032: §68 falsified by its own experiment; (a) the sensor never answers

⭐ The scratch test §68 prescribed (AskSeconds **10 → 300**, never committed, reverted) still gives **DX5 FAIL — it never claims**. With a 300 s grace inside a
420 s run `Choose` cannot reach its `Destroy` for 300 s ⇒ **the destroy-before-answer timing is NOT the cause.**
⭐ **Left, and narrower: (a) the parking sensor NEVER ANSWERS** (`Choose` waits on an `IsReady` that never comes — ui's "no free spot" in a stronger form) ·
(b) it answers and every spot is rejected · (c) `Choose` is not the stuck node.
⚠⚠ **And a caution on my own rail**: it calls `Generate` DIRECTLY, so it proves the TEMPLATE answers for a moved deck, **not that the live pipeline ever solves a
brain-local child sensor for an aircraft** — exactly what (a) doubts.
⭐⭐ **Eight accounts falsified; the last three each died within ONE run of being named.** Nothing has been built on any of them.

## `2026-12-24` (late) — ✅ CE-14032: the CONTROL — the pipeline works ashore, the defect is DECK-specific

⭐ `ReturnToBaseTests` **12/12**, and **`af-heli-park` PASSES**: two helicopters land on free spots at a LAND airfield (t 67–68 s) through the identical
`Choose` ⇒ `EqsChildSensor` ⇒ `FindParkingSpots` path.
⇒ ⛔ **"the sensor never answers" is dead** — the brain-local child sensor pipeline works. ⚠ Nor is it the template: my rail drives `Generate` and both filter
passes against a moved deck and gets her spots.
⇒ 🔒 **Same behaviour, same node, same template — a DECK fails where a FIELD succeeds.** Exactly three differences remain: the runway is FRAMED, the ship MOVES,
the spots are `DeckSpots` not generated pads.
⭐ **Next (no ninth hypothesis): run `af-heli-park` and the deck scenario with the SAME probes and diff the tables.**
⚠⚠ **The lesson: `af-heli-park` existed the whole time.** T-1 says find and run a feature's own rails FIRST; it would have given this control before the first
hypothesis, instead of after eight.

## `2026-12-25` — ⭐⭐⭐ CE-14032: THE SPLIT — moored she lands, under way she does not

⭐ `nv-carrier-heli-return-she-is-MOORED` (same plan-authored return, her plan emptied): **F1 back aboard ✅ · F2 put down ✅ · DX6 she did not move ✅.**
⇒ ① **the difference is HER MOTION** — framed and `DeckSpots` are both present here and it lands fine, so of the three differences only her motion survives.
⇒ ② ⛔⛔ **the CLAIM was never the point**: `DX5` fails in the SUCCESS case too ⇒ a claim is **not required to land**. *"It never claims"*, chased for six
sections, was **a red herring I introduced**.
⚠ This revives §57 (her motion), which §63 dismissed because the helo *follows* her — true, but **following her is not landing on her**.
⭐ **Next, one variable wide**: vary her SPEED (she sails at 4 m/s). A threshold is a mechanism's fingerprint.
⭐⭐ **The first clean split of the whole chase came from REMOVING a variable, not adding an account.**

## `2026-12-25` — ⭐⭐ CE-14032: the SWEEP — no threshold, the fault is BINARY

Moored (0 m/s) it lands; at **1, 2 and 4 m/s** it never does, and `DX7` confirms she really moved each time.
⇒ 🔒 **"she moves AT ALL", not "she moves too fast"** — at 1 m/s, slower than the helicopter's own `LandingMps` of 2.5, it still never lands.
⭐⭐ **That rules out the entire *"the deck slides out from under the descent"* family**, which is exactly what I was about to reach for. A binary fault looks
like a velocity-gated branch, a value captured while she was still (⚠ not the sensor anchor — already built and shown to change nothing), or **a test comparing a
point in HER frame with one in the WORLD frame** — equal at her origin, divergent the moment she moves. ⛔ None named as the cause.
⭐ **Next: move her and put her BACK** before the helicopter commits. Lands ⇒ the fault is her displacement from a captured pose; still fails ⇒ it is the act of
having moved.

## `2026-12-25` — ⚠ CE-14032: the next experiment is designed but I could not author it; asked of ui

⛔ Two attempts, both invalid: a non-hex `taskId` (VOID, 0 steps), then a copied `Then` trigger that still did not sequence the third task — she moves out and
never returns, which is just the §71 case again. 🔒 **The blocker is mine: I cannot hand-author a mission plan.**
⭐ **Asked of ui**, who authored `tut-19` through the editor — a minute in the Orders tab. It settles: **lands ⇒ her DISPLACEMENT from a captured pose · still
fails ⇒ the ACT of having moved.**
✅ **Standing findings unaffected**: moored she lands · no threshold (1/2/4 m/s all fail) ⇒ binary · **a claim is NOT required to land** · the pipeline works ashore.

## `2026-12-25` — ✅ CE-14031 closed by terrain · 🐞 CE-14033 filed from ui's T15 walk

✅ **CE-14031 CLOSED by terrain (`CE-5107`)**: a refused open-water route now writes ONE `WARN` per order naming the hull, the goal, the grid's extent and the
reason, with a red-proved rail. The rule is unchanged — only the silence is fixed, which is what aero asked for.
🐞 **CE-14033 filed** from ui's NOTE (found walking T15): **a plane parked on a runway's B-end pad never departs.** Their A/B moved only the `SimTransform`:
west pad ⇒ lifts off; east pad, where the snap puts it ⇒ never moves, `LocomotionChannel.Status = Failure` at once and nothing logged.
⚠ **Not simply "the far end"** — `AParkedPlane_TaxisAndTakesOff` already covers pad 1 and passes ⇒ the difference is ui's authored geometry.
⭐ **First step: a rail with ui's exact numbers.** Reproduces ⇒ a fast loop; does not ⇒ it is the authored `TerrainFeature` pad, not the end.

## `2026-12-25` — ⭐ CE-14033: ui's geometry is NOT the cause; it is the AUTHORED runway

⭐ `CE14033_APlaneOnTheBEndPad_Departs` places a plane at **ui's exact snapped offset** (12.5 m in from the B end, 67.5 m off the centreline, facing back down
the strip) on a constructed 2 km runway ⇒ **it taxis and lifts off**. The 3 existing `AParkedPlane_TaxisAndTakesOff` cases stay green.
⇒ ⛔ **end, offset and heading are all ruled out** ⇒ 🔒 **the difference is ui's AUTHORED runway** (Terrain toolbar, pads = `TerrainFeature` Kind 17).
⭐ **Next**: compare the authored strip's own fields against a constructed one — `TakeOffRunAvailable`, `PadRun`, `SpotsPerPad`, the A/B order the clicks set.
⚠ Also noted: `Depart`'s `Refuse` never runs, so **nothing is logged** — a small defect of its own.

## `2026-12-25` — ⚠ CE-14033 blocked by infrastructure; CE-14034 filed

⭐ **CE-14033 narrowed** (previous entry): ui's geometry is NOT the cause — a rail at their exact snapped offset departs fine, so it is the AUTHORED runway.
⛔ **The next measurement is blocked**: `tut-15-the-sortie` would be the real case, and it cannot be run here. First VOID (the `airfield` re-import vs the
harness's 30 s no-progress kill); then, with the terrain warmed out of band, the run **went silent and never produced a report** (log ends mid-line, 31 minutes
of nothing). ⚠ Not diagnosed — recorded as observed.
🐞 **CE-14034 filed** (cross-lane note to all lanes): a terrain re-import silently voids every scenario on that terrain, and **an importer-revision bump triggers
it for everyone**, not just a fresh VM. It has already cost three lanes. Asks: an importing load should not count as "no progress", and **a void run should say it
is void**.
⭐ **Aero's own next step that is NOT blocked**: compare the authored runway's fields (`TakeOffRunAvailable`, `PadRun`, `SpotsPerPad`, A/B order) against a
constructed one — reachable from a rail without the harness.

## `2026-12-25` — ⭐ CE-14033: the authored runway OBJECT is not the difference either

⭐ A rail builds ui's strip the AUTHORED way (`TerrainRunway.Fit`) from their two clicks and compares it with a constructed twin: **every field a departure reads
is equal** — length, width, `PadRun`, `SpotsPerPad`, both run-availables, the end order (A west, B east) and every spot within 0.5 m.
⇒ ⛔ **ruled out: the end · the offset · the heading · the runway object.** ⭐ What is left is OUTSIDE the `TerrainRunway` — the terrain's own pads
(`TerrainFeature` Kind 17) or the ground beneath the strip.
⚠ **Scope stated: the rail is on FLAT ground.** `Fit` derives both ends' z from the ground and clamps the slope, so a SLOPED authored strip is not covered — and
that is the next variable.

## `2026-12-25` — ⭐ CE-14033: the slope gap closed; the runway object is FULLY cleared

⭐ The same rail fits a third strip to **rising ground** (1 in 100, as `airfield` gives it): `Length`, `PadRun`, `SpotsPerPad`, `TakeOffRunAvailable` and the end
order all match the flat one, with `B.Z > A.Z` as it must. ⇒ 🔒 **the `TerrainRunway` is identical constructed, fitted flat, or fitted to a slope.**
⛔ **Ruled out in full: the end · the offset · the heading · the runway object (flat and sloped).**
⭐ What remains is **outside** it — the terrain's own pads (`TerrainFeature` Kind 17) or the ground — and that **needs the harness**, which `CE-14034` currently
blocks for terrain `airfield`. ⇒ CE-14033 is **parked behind CE-14034**, with everything a rail can settle already settled.
⚠ Lane check: nothing new addressed to aero (the `DECISIONS_Aero` diff is aero's own "Leave as built" propagating back through behaviors).

## `2026-12-25` — ⭐⭐ CE-14020 re-measured: the blast radius is ONE row, and the premise is in question

📐 Resolving every `MoveToLocation` do-row's `who` to its TKB type: **119 rows — 118 ground/ship, 1 AIRCRAFT**, and that one is aero's own `nv-carrier-heli-land`.
⇒ ⛔ my *"124 rows across 60 scenarios"* counted every USE of the behaviour, not the uses a fix would CHANGE. **The over-count had been deterring the work.**
⚠⚠ **And that scenario PASSES** — a helicopter given `MoveToLocation` lands on the carrier ⇒ *"an aircraft given a ground move flies into the sea"* is not what
happens every time, though the row says so.
⭐ **Next, before building: find a case where it DOES fail.** The fix would reroute exactly one row, so that scenario is the whole gate — cheap, not frightening.

## `2026-12-25` — 🐞 CE-14035 filed from ui's second T15 note: a go-around resets the divert clock

📐 ui measured: `GoArounds` 2 → 3 → 5, and at t 1374 `Since` 1244.8 · `GateSince` 1246.4 · `Diverting` 0 · `Diverts` 0 — **it never diverts**.
⭐ Their mechanism: a go-around fails the landing move ⇒ `Land` returns `Failure` ⇒ the SOP restarts `ReturnToBase` with fresh state ⇒ `GateSince` resets ⇒ the
300 s divert clock never elapses while a circuit takes less than that. `af-divert` is green because its truck sits on the CENTRELINE from t 0, so the approach is
never granted and the plane holds at the gate with the clock running.
⛔ **Not established** (ui is explicit): which check grants an approach with a body **12 m off the centreline**, and whether a go-around is MEANT to count toward
the 5 minutes — ⚠ §12b R-5 says *"near the gate for 5 min and still not down"*, and a go-around is exactly "not down". That reads like a DESIGN question, not
only a bug.
⭐ Next: ui's proposed feature test (`af-divert` with the truck 12 m off the centreline). ⚠ `af-divert` is on terrain `airfield` ⇒ **CE-14034 may block running it
here**; the rail-level question (does `Land`'s `Failure` have to discard the clock?) is reachable without the harness.

## `2026-12-25` — CE-14035 has a DESIGN question inside it ⇒ recorded in `DECISIONS_Aero` §2 with a lean

🔒 The divert clock lives in `ReturnToBase`'s own working state, **which the SOP is entitled to discard on a restart** — so making it survive a go-around means
moving it to a per-entity component. That is a structural choice, not a one-liner, so it is a decision.
⭐ **Lean A — the clock SURVIVES**: §12b R-5 already says *"near the gate for 5 min and still not down"* and **a go-around is exactly "not down"**; and a strike
aircraft flying circuits for ever with a usable runway 1.3 km away fails the realism bar (R-3130).
⚠ Also noted: the rail suite **cannot naturally reproduce this**, because it holds `ReturnToBaseState` itself — the reset comes from OUTSIDE the behaviour.
⛔ Not guessed, not waited on. CE-14035 stays open with the lean recorded.

## `2026-12-25` — ⭐⭐ CE-14000 is GATED ON CE-14035 (found by reading the two rows together)

🔒 CE-14000's lean is *hand the authored landing to `ReturnToBase`* — **the very path CE-14035 shows does not divert when it goes around.** Building it first
would move the aeroplane onto a mechanism with the same symptom, and its `DONE WHEN` (*lands on the other runway*) could not be met.
⭐⭐ **And the two were found independently**: CE-14000's *"af-divert: a truck on the strip ⇒ it went around for 900 s"* and ui's *"GoArounds 2 → 3 → 5, never
diverts"* are the same behaviour from different entry paths ⇒ **one defect, sighted twice**, pointing at the go-around clock rather than the route handling.
⇒ ⭐ **Order: CE-14035 first** (decision in `DECISIONS_Aero` §2, lean A), then CE-14000 — whose gate then becomes reachable.
⚠ Unverified: `af-divert`'s 900 s observation is quoted from CE-14000's row, not re-run.

## `2026-12-25` — ⭐⭐ CE-14035: ui's mechanism CONFIRMED in the SOP tree; a fourth option found

📐 `PlaneSop`'s second row is `InTheAirWithAHome` + **`DoWhenIdle(ReturnToBase)`** — **that is the restart**. A go-around fails the landing move ⇒ `Land`
returns `Failure` ⇒ the behaviour ends ⇒ the aircraft is idle ⇒ this row starts it again with fresh state ⇒ `GateSince` resets. ⭐ Exactly ui's journal line.
⇒ **their account is now CONFIRMED by reading, not analysis.**
⭐ **And it adds option D**: have `ReturnToBase` return `Running` through a go-around instead of `Failure` — then the behaviour never ends, `DoWhenIdle` never
restarts it, and **the clock survives with no new state at all**. A go-around is part of landing, not a failure of the behaviour.
⛔ **What I do NOT know, and it decides A vs D**: *why* `Land` returns `Failure` on a go-around. ⚠ Not guessing — recorded as the first question for whoever
takes the row.

## `2026-12-25` — ✅ CE-14035: the decisive question is ANSWERED; the lean is now **D**

📐 `Land` line 213 is `if (status == NodeStatus.Failure) return NodeStatus.Failure;` — **a generic pass-through of the landing move's status**, with no
go-around branch, no comment, nothing. ⇒ 🔒 **the behaviour ending on a go-around is a SIDE EFFECT, not a design choice**, which is exactly what A-vs-D hung on.
⭐ **Lean D, refined**: when the landing move fails AND the aircraft is airborne with a fresh go-around, re-enter the approach and return `Running`, keeping
`GateSince` ⇒ the behaviour never ends, `DoWhenIdle` never restarts it, **the clock survives and no new state is added**. ⛔ Every other failure still fails —
D must not blanket-swallow `Failure`.
⭐ Why D over A: A moves the clock into a component to survive an ending that should not happen; **D removes the spurious ending instead** (one implementation
per concept).
⚠ Still a lean. What would change it: a reason the behaviour SHOULD end on a go-around so a higher SOP row takes over — ⛔ I searched `PlaneSop`; its only other
row is the fuel/ordnance one, which fires on its own condition anyway.

---

# ⭐⭐⭐ WHERE THE AERO LANE STANDS — read this first *(`2026-12-25`, consolidated)*

⚠ The dated sections above are an append-only log and are long. **This is the state.**

## Every open aero row, and what it is waiting for

| row | state | waiting on |
|---|---|---|
| **CE-14035** a go-around resets the divert clock | ⭐ **worked up to the build boundary**: mechanism CONFIRMED in `PlaneSop` (`DoWhenIdle` is the restart), the design question ANSWERED from source (`Land`'s `Failure` is a generic pass-through, not a go-around decision), lean **D** with a concrete shape, and the one thing that would overturn it searched for and not found | 🔒 **a nod** — D changes how EVERY aircraft's landing failures behave |
| **CE-14000** an authored landing route never diverts | gated: its lean hands the landing to `ReturnToBase`, the very path CE-14035 breaks | **CE-14035** |
| **CE-14032** a helo never comes home to a carrier that moved | narrowed to ONE variable (moored she lands, under way she never does — at any speed); the deciding experiment is designed | **ui** — it needs an editor-authored plan variant I could not author |
| **CE-14033** a plane on a B-end pad never departs | end, offset, heading and the runway object (flat AND sloped) all ruled out by rails ⇒ it is the terrain's pads or the ground | **CE-14034** — the real case is on terrain `airfield` |
| **CE-14034** a terrain re-import voids every scenario on that terrain | filed to the harness/terrain owners with the mechanism and a workaround | **not aero's to fix** — but it blocks CE-14033 and CE-14035's feature test |
| **CE-14020** a ground move on an aircraft | blast radius re-measured: **ONE row, aero's own, and it PASSES** ⇒ the premise itself is in doubt | **a case where it actually fails** |
| **CE-14001 · CE-14002 · CE-14003** cluster sampling · air defence on a cluster · a run that rarely does not repeat | ⭐ **untouched — the lane's only unblocked work** | nothing |

## 🔒 The one sentence

⭐ **Everything aero has touched is worked up as far as it can go without either a decision, another lane, or the harness; the only unblocked work left is the
three untouched cluster rows.**

## `2026-12-25` — ✅ CE-14032: DISPLACEMENT RULED OUT; it is the ACT of her moving

⭐ The measurement I had named as mine: a **scratch** build with `MatchDistance` **5 → 600 m** (120×, bigger than her whole 350 m sail; reverted). **She still
does not land** (F1 ⛔ F2 ⛔) ⇒ **a key that cannot be stale does not help** — the stale-handle family is finished.
⚠⚠ **And the loose key made it worse**: `DX4` (the helo follows her), green every earlier run, **fails** at 600 m — it matches the wrong runway. **Raising the
key is actively harmful**, which is worth knowing because it was the obvious "fix".
⇒ 🔒 **What remains is what the no-threshold sweep predicted: the ACT of her moving.** Ruled out now: the sensor anchor · the brain's absence · the claim · the
runway object · end/offset/heading · **displacement**.
⭐ **The shape to look for**: a velocity-gated branch, or a comparison exact only while she is still (her frame vs the world frame). ⛔ A shape, not a cause.

## `2026-12-25` — CE-14032: first search for the shape came up empty, and that narrows it

⛔ `RotorcraftModel`, `AirMotionSystem`, `AirHolds`: **every velocity read is the AIRCRAFT'S OWN** (hold, gust, touchdown) — **nothing in the landing path reads
the SHIP's velocity** ⇒ the velocity-gated branch is not in the rotorcraft's motion model.
⚠ **And one measured fact says where to look**: under way it **follows her** and never descends ⇒ **the failure is the FOLLOW → DESCEND transition**, not the
descent. ⭐ Next search starts there, knowing it is **not** speed-dependent and **not** the handle.
⛔ Not guessed further.

## `2026-12-25` — ⭐⭐⭐ CE-14032: THERE IS A THRESHOLD; my own §72 is overturned

📐 **At 0.1 m/s she LANDS** (F1 ✅ F2 ✅, and she really moved). At 1, 2 and 4 m/s she does not. ⇒ **the threshold is between 0.1 and 1 m/s.**
⛔ **§72 said "no threshold ⇒ binary" and used it to rule out the whole chase family. That is WITHDRAWN.** My error: three samples **all above the threshold**,
read as "no threshold anywhere". **Three points on one side of a boundary say nothing about where it is.**
⭐ The lead was a code read: §75.4 narrowed it to the follow→descend transition, whose gate is `status == Success` on the move to the hover point ⇒ **the
helicopter must ARRIVE, and a hold on a moving point lags it.** 0.1 m/s landing and 1 m/s not is exactly that shape.
⭐ **Fix shape**: the arrival test for a landing on a moving deck should be **frame-relative**, not a world point it can never catch.
⛔ **Not built** — where the test lives and whether the lag exceeds its radius are unmeasured. ⚠ §72 looked this solid too: **next is a trace, not a patch.**

## `2026-12-25` — ⭐⭐ CE-14032: the number — a **1.5 m** arrival radius against a moving deck

🔒 `SpotRadiusM = 1.5f`. `Choose` issues the move to the hover point (30 m above the spot) with that radius, and `Land` will not start the descent until it
reports `Success` ⇒ **the helicopter must hold within 1.5 m of a point sliding away at the deck's speed.**
📐 At **1 m/s** a hold's steady-state lag exceeds 1.5 m ⇒ never arrives, follows for ever. At **0.1 m/s** it does not ⇒ it lands. **That is exactly where the
measured threshold sits.** ⚠ The lag is read, not measured.
⭐ **The fix is this design's own §27.3**: hold it FRAME-RELATIVE, as `Aboard` does — *"am I within 1.5 m of the spot IN HER FRAME?"*, where her motion cancels.
⛔ **Not widening the radius** — that trades one magic number for another and fails again at a higher speed.

## `2026-12-25` — ⛔ CE-14032: the lag is STILL unmeasured; both probe sets were mine to get wrong

⛔ The `LAG` and `OVER` probes are worthless: the passes report **`t 0 s`** ⇒ they fired at SPAWN, with the helicopter parked on her deck, because I omitted
`atEnd` and they are "ever" probes. They measure the spawn, not the hover. The `LAG` set is wrong too — it never passed even at spawn, where the geometry says
it should have.
🔒 **So §76.5's account (a 1.5 m radius against a moving deck) stays READ, not measured** — unchanged.
⚠⚠ **Two consecutive measurements invalidated by my own probe design is the signal to stop**, the same pattern as the four failed probes earlier. ⭐ Next
session: write the probe with `atEnd`, verify its geometry against a moment whose answer is known, and only then trust it.

## `2026-12-26` — ✅✅ CE-14032 SOLVED: a helicopter comes home to a carrier under way

📐 A live trace showed it never chased the deck at all: it had **lost its home**, which stayed where she had lain. Behind that, three more: a spot fixed in the world, braking that
trails a moving point, and (CE-14037) a helicopter destroyed as it lifted off a deck under way. All four are fixed. 📄 [§77](../../designs/naval/DESIGN_Shipboard_Aviation.md)

## `2026-12-29` — TOOK Living City S4's police cordon (coordinator, R-4456); the chase proof is PARKED COMPLETE

⭐ **Started** at coordinator `fb48bd364` (rule 1b marker pushed). Rows **CE-13319** (`SecureScene`) and **CE-13320** (inside the cordon).

| the handoff asked | |
|---|---|
| *"finish or park [the chase red proof] by your own judgement and say which"* | ✅ **PARKED COMPLETE**: `ar-speedboat-chase` is a finished red proof — four distance/speed combinations, and `DX1` rules out perception (the pursuer SEES her at 4.75 s and still never comes) ⇒ the gap is the behaviour, and the pursuit item (`DESIGN_Fast_Craft_Racing_And_Pursuit` R2) has its evidence. ⛔ Nothing left to run on it |

### ⭐ Row 1's flagged measurement, done before any design

🔒 The handoff: *"⚠ Measure first whether `FormationType.Ring` exists (§3.3 assumed it)"*.
📐 **It does NOT.** `FormationEnums.cs:6` — `Column, Wedge, Line, Custom`, and ⛔ **it is a `CarKinem` (VEHICLE) formation**, so it was never the mechanism for
infantry posts. ⇒ ⭐ **the handoff's own fallback stands: posts come from the road-crossings query and need no formation.** §3.3's assumption is recorded false.

### ⚠ Carried in, from behaviors' note (not mine to fix in this batch, but NOT forgotten)

| | |
|---|---|
| ⭐ **CE-2618 found a real defect in my showcase work**: my `do` orders played only under `--verify`, so **in Unreal nothing moved** — the scenarios passed while being inert when watched. ⭐ Behaviors converted them to Triggers and added a rail that fails any new scenario doing the same | 🔒 **a lesson for me**: green rows did not mean the scene worked |
| ⚠ **open asks**: `ar-speedboat-duel` — *"the ships do not move… I would expect the ship to manoeuvre"*; `ar-airshow-over-the-bay` — turns SNAP, no coloured smoke, no figures (my committed red) | ⛔ not in this batch's scope; ⭐ listed here so they are not lost |
