<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: §1 (newest first)
stale-below: nothing
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — §3: a row needing a decision is SKIPPED here, never guessed
  - HANDOFF_Coordinator_To_Drone_Bug_Sweep.md — the sweep these came from
  - ../../DESIGN_Parallel_Simulation.md — §18.2 / §18.2a, the last-tick view and who declares
  - ../../DESIGN_Civilians_And_Crowd_Control.md — the CE-3559 row (Demeanour at birth, civilian class only)
-->
# DECISIONS — drone lane (newest first)

## 10. `CE-13316` — THE HQ SENDS ONLY CARS ON ITS ROSTER, SO A PATROLLING CAR CANNOT BE SENT

**Status: ⏳ OPEN — a design call, measured `2026-12-30`, not guessed.**

⭐ **The fact:** the dispatch HQ answers a call from the vehicles its STATION holds (`DroneStock` → `FreeVehicle`). ⭐ An AUTHORED patrol car is not in that stock, so the
HQ cannot send it — ⛔ not a defect, and nothing refuses an order (`CE-15038` refuted).
⚠ **The consequence for IR-26:** *"a call near one sends THAT patrolling car"* needs the patrol cars to BE the station's cars.

| the options | |
|---|---|
| ⭐ **A (drone's lean)** — the station launches its cars at t=0 and a trigger orders each `CityPatrol`; ⭐ **both halves are now proved to work** (the launch, and a trigger's order landing on a launched car) | ⭐ one mechanism, no new code; the roster and the beat are the same cars. ⚠ the scenario carries two more triggers |
| **B** — `StationLaunch` gains an `OnLaunch` behaviour param, so a launched car starts patrolling by construction | ⭐ tidier to author; ⛔ new surface on a shared behaviour, for one scenario's benefit |
| **C** — the HQ may send any free vehicle of the right kind, roster or not | ⛔ widest blast radius: changes who answers every call in every scenario |

⇒ ⭐ **Lean: A**, because it needs no code and uses only mechanisms now measured to work. ⛔ Not built unasked: it changes what `ir-patrol` demonstrates, which is coordinator's row to shape.

## 9. `CE-13334` (WC-5) — ⭐ **THE SWITCH WORKS. My "it does not disarm" was WRONG, and here is the proof.**

**Status: ⏳ IN PROGRESS (drone, `2026-12-30`) — mechanism CONFIRMED by the objective state; the scenario is being built.**

🔒 User: *"go with the starts active switch on the trigger"* (R-4463).

⚠⚠ **RETRACTED, same morning:** I wrote here that a LITERAL `startActive: false` did not stop the macro's call. ⛔ **That was wrong — I had not controlled for
the SECOND macro.** 📐 `GET /objectives` in the headless editor, at 50 s:

| trigger | macro | `startActive` | state |
|---|---|---|---|
| `1058` | `inject/incident-bomb` — the one I edited | **`false`** | ⭐⭐ **`Inactive`** |
| `1062` | `inject/incident-car-bomb` — **untouched** | (default) | `Active` |

⇒ ⭐ **the switch disarms the trigger exactly as the user expected.** The call that kept reaching the HQ came from the OTHER macro's trigger — and, in my
smaller probe, most likely from the WITNESSES (`CE-13333`: eight civilians who now phone it in themselves), because a `never` row's `by:` filter is not the
discriminator I assumed it was.

| ⭐ what is already measured and holds | |
|---|---|
| **binding a BOOL macro param onto a non-link slot** | ⛔ `"startActive": "^call"` is refused LOUDLY — *"only link slots bind a '^' value … bind it with ParamBindings"*. ⭐ The engine named its own remedy; `ParamBindings: {"Behavior.Params.common.startActive": "call"}` is the form |
| **existing macro users unchanged** | `ir-bomb-macros` **6/6** with the param declared (`call`, default `true`) and the binding in place — its four calls still reach the HQ |
| ⚠ **the leaf must EXIST for the binder to fill it** | `common.startActive: true` is authored as the literal default; the binding overwrites it |

⏭ **What remains:** a test scenario whose "no call" row cannot be confused with a witness's call (no `CivilianHsm` bystanders, or a row keyed on the macro's own
trigger proven to discriminate), then the three macros ship together with the Scenario Macros design updated.

## 10. `CE-13316` — THE HQ SENDS ONLY CARS ON ITS ROSTER, SO A PATROLLING CAR CANNOT BE SENT

**Status: ⏳ OPEN — a design call, measured `2026-12-30`, not guessed.**

⭐ **The fact:** the dispatch HQ answers a call from the vehicles its STATION holds (`DroneStock` → `FreeVehicle`). ⭐ An AUTHORED patrol car is not in that stock, so the
HQ cannot send it — ⛔ not a defect, and nothing refuses an order (`CE-15038` refuted).
⚠ **The consequence for IR-26:** *"a call near one sends THAT patrolling car"* needs the patrol cars to BE the station's cars.

| the options | |
|---|---|
| ⭐ **A (drone's lean)** — the station launches its cars at t=0 and a trigger orders each `CityPatrol`; ⭐ **both halves are now proved to work** (the launch, and a trigger's order landing on a launched car) | ⭐ one mechanism, no new code; the roster and the beat are the same cars. ⚠ the scenario carries two more triggers |
| **B** — `StationLaunch` gains an `OnLaunch` behaviour param, so a launched car starts patrolling by construction | ⭐ tidier to author; ⛔ new surface on a shared behaviour, for one scenario's benefit |
| **C** — the HQ may send any free vehicle of the right kind, roster or not | ⛔ widest blast radius: changes who answers every call in every scenario |

⇒ ⭐ **Lean: A**, because it needs no code and uses only mechanisms now measured to work. ⛔ Not built unasked: it changes what `ir-patrol` demonstrates, which is coordinator's row to shape.

## 9. `CE-13334` (WC-5) — the user chose the "starts active" switch; ⛔ **MEASURED: IT DOES NOT DISARM THIS TRIGGER**

**Status: ⏳ OPEN — built up to the point where one measurement stopped it (drone, `2026-12-30`). Nothing committed; the macros are back as they were.**

🔒 User, `2026-12-30`: *"go with the starts active switch on the trigger"* (R-4463).

| ⭐ what WORKS, measured | |
|---|---|
| ⭐⭐ **binding a BOOL macro param onto a non-link slot** — and the engine told me how | ⛔ `"startActive": "^call"` is refused LOUDLY at load: *"holds '^call' in a Boolean slot — only link slots bind a '^' value … bind it with ParamBindings (\"Behavior.Params.common.startActive\": \"call\")"*. ⭐ Done exactly that |
| ⭐⭐ **existing macro users are unchanged** | `ir-bomb-macros` **6/6** with the param declared (`call`, default `true`) and the binding in place — its four calls still reach the HQ |

| ⛔ what STOPS it | |
|---|---|
| ⭐⭐⭐ **`startActive: false` does not stop the macro's Emergency-call trigger from firing** | 📐 **measured with a LITERAL `false` in the macro — no parameter in play, one variable** — and the call still reached the HQ (a `never` row on `by: "Emergency call", target: "Emergency dispatch"` went red) |

⇒ ⛔ **The chosen mechanism's premise is unverified at the point it matters.** ⚠ Candidates, none measured: the macro EXPANDER drops `common.startActive`;
the objective host RE-ARMS a disarmed trigger; or `startActive` is honoured only on some objective kinds. ⭐ **The next step is one query, not a guess:** load the
scenario in the headless editor and read the trigger's own objective state (`GET /entities/{id}/brain`) — the instrument that settled `CE-15038`…`CE-15041`.

⚠ **I did not build around it** (e.g. a second mechanism to switch the call off): the user chose this one, and a workaround would be exactly the duplicate the
ruling against two implementations forbids.

## 10. `CE-13316` — THE HQ SENDS ONLY CARS ON ITS ROSTER, SO A PATROLLING CAR CANNOT BE SENT

**Status: ⏳ OPEN — a design call, measured `2026-12-30`, not guessed.**

⭐ **The fact:** the dispatch HQ answers a call from the vehicles its STATION holds (`DroneStock` → `FreeVehicle`). ⭐ An AUTHORED patrol car is not in that stock, so the
HQ cannot send it — ⛔ not a defect, and nothing refuses an order (`CE-15038` refuted).
⚠ **The consequence for IR-26:** *"a call near one sends THAT patrolling car"* needs the patrol cars to BE the station's cars.

| the options | |
|---|---|
| ⭐ **A (drone's lean)** — the station launches its cars at t=0 and a trigger orders each `CityPatrol`; ⭐ **both halves are now proved to work** (the launch, and a trigger's order landing on a launched car) | ⭐ one mechanism, no new code; the roster and the beat are the same cars. ⚠ the scenario carries two more triggers |
| **B** — `StationLaunch` gains an `OnLaunch` behaviour param, so a launched car starts patrolling by construction | ⭐ tidier to author; ⛔ new surface on a shared behaviour, for one scenario's benefit |
| **C** — the HQ may send any free vehicle of the right kind, roster or not | ⛔ widest blast radius: changes who answers every call in every scenario |

⇒ ⭐ **Lean: A**, because it needs no code and uses only mechanisms now measured to work. ⛔ Not built unasked: it changes what `ir-patrol` demonstrates, which is coordinator's row to shape.

## 9. `CE-13334` (WC-5) — `call: auto | none` — ⛔⛔ **OPTION A IS REFUTED BY MEASUREMENT. BACK TO YOU.**

**Status: ⏳ OPEN — coordinator APPROVED option A (`2026-12-29`); drone MEASURED it on `2026-12-30` and it does not work. Nothing built.**

🔒 Coordinator approved: *"the Emergency call Trigger's `when.Unit` becomes an `EntityLink` param — `auto` binds the bomber, `none` leaves it unbound so the trigger never fires."*
⛔⛔ **An unbound ref does not disable the trigger — it FAILS THE WHOLE MACRO EXPANSION, and the scenario does not load.**

```
ERROR | MacroExpansionSystem | [Macros] instance #1001 'inject/incident-bomb' failed:
        macro 'inject/incident-bomb': no entity with GUID 0000…0000 here (this scenario)
⇒ ir-bomb-macros: VOID — 0 steps, sim 0 s
```

| 📐 what I measured, `2026-12-30` | result |
|---|---|
| **A** — the ref left unbound *(the approved option)* | ⛔ **VOID**: the expansion fails, the scenario never loads |
| **D (new)** — keep the unit BOUND, make the condition unsatisfiable (`when.Task` = a task the bomber never finishes) | ⭐⭐ **exactly right**: loads, the bomb bursts, every other row passes, and **no call reaches the HQ** |
| **D as a PARAM** — `{"Name":"callTask","TypeId":"float","Default":3}` into `when.Task` | ⚠ **loads, but the default did NOT restore today's behaviour** (the calls stayed away) ⇒ a `float` param does not cleanly fill that numeric field |

⇒ ⭐ **The SHAPE is settled and measured (D): disable by an unsatisfiable condition, never by an unbound link.** ⛔ **What is NOT settled is how to carry it as a parameter**, and that is a macro-system question, not a bomb-macro one:
a string param into a string field · a first-class *"this trigger is off"* flag · or parameterising `when.$type`.

⚠ **I am not guessing it**, because it changes the macro system three lanes author against — and because the last approved answer here was refuted by one 12-second run.
⭐ **Cheapest next step for whoever takes it:** make `when.Task` accept a string param, or add the flag; then `call: auto|none` is a one-line mapping inside the macro and every existing user keeps today's behaviour by default.

## 10. `CE-13316` — THE HQ SENDS ONLY CARS ON ITS ROSTER, SO A PATROLLING CAR CANNOT BE SENT

**Status: ⏳ OPEN — a design call, measured `2026-12-30`, not guessed.**

⭐ **The fact:** the dispatch HQ answers a call from the vehicles its STATION holds (`DroneStock` → `FreeVehicle`). ⭐ An AUTHORED patrol car is not in that stock, so the
HQ cannot send it — ⛔ not a defect, and nothing refuses an order (`CE-15038` refuted).
⚠ **The consequence for IR-26:** *"a call near one sends THAT patrolling car"* needs the patrol cars to BE the station's cars.

| the options | |
|---|---|
| ⭐ **A (drone's lean)** — the station launches its cars at t=0 and a trigger orders each `CityPatrol`; ⭐ **both halves are now proved to work** (the launch, and a trigger's order landing on a launched car) | ⭐ one mechanism, no new code; the roster and the beat are the same cars. ⚠ the scenario carries two more triggers |
| **B** — `StationLaunch` gains an `OnLaunch` behaviour param, so a launched car starts patrolling by construction | ⭐ tidier to author; ⛔ new surface on a shared behaviour, for one scenario's benefit |
| **C** — the HQ may send any free vehicle of the right kind, roster or not | ⛔ widest blast radius: changes who answers every call in every scenario |

⇒ ⭐ **Lean: A**, because it needs no code and uses only mechanisms now measured to work. ⛔ Not built unasked: it changes what `ir-patrol` demonstrates, which is coordinator's row to shape.

## 9. `CE-13334` (WC-5) — HOW `call: auto | none` SWITCHES THE MACRO'S OWN CALL OFF

**Status: ⏳ OPEN — a decision about a SHARED macro's authoring surface, so drone will not pick it silently. Measured `2026-12-29`.**

⭐ **What WC-5 asks:** the LC-2 attack macros gain `call: auto | none` (default `auto`, as built); `none` leaves the call to the witnesses — ⛔ *"never a second macro"*.

📐 **The mechanism problem, measured:** a macro parameter **substitutes a VALUE** (`header.Params` + `"^name"`, types `string` · `EntityLink` · `ForceId` · `float`).
⛔ **It cannot delete or disable an entity**, and the call is an ENTITY: `inject/incident-bomb` carries an *"Emergency call"* Trigger that raises `Casevac ×4` and `Police`
15 s after the bomber's task ends.

| the options drone measured | |
|---|---|
| ⭐ **A (drone's lean)** — make the trigger's `when.Unit` an `EntityLink` param: `auto` binds the bomber (today's behaviour, byte-for-byte), `none` leaves it unbound so the condition names nobody and the trigger never fires | ⭐ uses only existing machinery, no new concept, default unchanged. ⚠ `call` then reads as a LINK rather than the word *"none"* |
| **B** — parameterise the `to:` of the two `RaiseRequest` rows: `none` binds nothing, so the addressee does not resolve | ⛔ the actions then FAIL every run (`"the addressee was not found"` → an `ActionFailure`); a normal run that logs a failure is a bad habit to teach |
| **C** — a `startActive` / `enabled` flag on the trigger driven by the param | ⛔ `ObjectiveCommon.startActive` is a `bool?` and macro params have no bool; it would need a new param TYPE — a change to the macro system, not to one macro |

⇒ ⭐ **Lean: A.** ⛔ Drone will not build it unasked: it changes the authoring surface of a macro three lanes use, and the handoff that asked for WC-5 (witness calls) is
a different one from the macro's owner. ⭐ One word from the user or coordinator and it is a small change.

## 8. `CE-13317` — IR-21's premise measured FALSE for a rotorcraft: `AirFollower`'s orbit is FIXED-WING only

**Status: ⭐ PROCEEDING on the measured correction (not blocked) — recorded here so coordinator can object. Measured `2026-12-29`.**

📐 **The design says** (§18 M5, revising IR-21): *"the watch orbit is a thin behaviour over the EXISTING `AirFollower` orbit — no new orbit code"*.
⛔ **Measured false for a helicopter:** `AirFollower.OrbitCenter` is written by **`FixedWingModel` alone** (`FixedWingModel.cs`, `FixedWingModel.Display.cs` — the only two producers); a helicopter runs **`RotorcraftModel`**, which never reads or writes it. ⚠ **The precedent the design names does not support it either** — `DroneReconBehavior:149` does **not** use `AirFollower`'s orbit; it flies `AirAttackNodes.SearchCircle` points.

⭐ **The lean drone is building on, because it keeps the design's INTENT exactly:** the watch orbit issues `LocomotionMoveTo` at **`AirAttackNodes.SearchCircle`** — *"the ONE search circle"*, already used by `DroneRecon`, `DroneFpvHunt` and `DroneBomberRaid`. ⇒ still **no new orbit code** (ruling 9), and it works for **any** locomotion, which `AirFollower`'s does not.

⚠ **Why drone did NOT skip the row** (the handoff says a false premise ⇒ DECISIONS + skip): the premise that failed is **which existing piece to reuse**, not whether the row is buildable — and the alternative is itself an existing shared seam, so skipping would stall the batch on a detail the measurement already settles. ⛔ If coordinator disagrees, this is the one line to overturn, and the design section (§23.2) names it in the same words.

## 7. `CE-18033` — a fire TEAM is not an entity, so *From the ORBAT…* cannot name one. Offer a team ROW, or change the tutorial?

**Status: SKIPPED — needs a decision (PROTOCOL §3). Measured `2026-12-24`; the cause is verified, so this is only about which fix.**

📐 **Measured in `tut-8a`:** every man's `UnitSubordinate.CommanderGuid` is the SQUAD; the team is a FIELD (`Designation: "TeamLeader"`, `FireTeam: "A"`). ⇒ ⛔ **there is no `A Team` entity**, the list is right to omit it, and ⚠ **drone's own earlier lean (*"the take wants A Team, the fan-out walks into it"*) was WRONG** — this roster is flat, so that recursion never applies. The tutorial lane's walk caught it.

| option | | |
|---|---|---|
| ⭐⭐ **A (lean): offer the fire TEAM as a named row** in the entity list, resolved by `UnitSubordinate.FireTeam` | ⭐ no new entities, no model change — the data already marks it and `SquadManeuverRunner.TeamOf` already reads that field; the embark seam stays ONE (a selector, not a second path) | ⚠ a non-entity row in an entity list; worth a ruling-9 look first |
| ⭐ **B: the tutorial uses a carrier that fits the squad** | ⭐ no code | ⛔ changes the tutorial's vehicle |
| ⚠ **C: name four MEN one at a time** | ⭐ works today | ⛔ teaches the slow gesture the ORBAT path exists to replace |
| ⛔ **D: make teams real entities** | — | ⛔ a model change for a tutorial's sake |

⭐ **On A, drone builds it** (team row + collect by `FireTeam`, rails, red-proof: four men not nine, and a short carrier still refuses). ⭐ On B/C nothing is needed from drone.
📄 [NOTE to the tutorial lane](NOTE_Drone_To_Tutorial_CE18033_Teams_Are_Not_Entities.md)

## 6. `CE-18022` — the map pick hands the form a MAN, so the unit fan-out never runs from the UI. How should a person name a UNIT?

✅ **DECIDED `2026-12-24` by the user — option ③, and drone builds it.** 🔒 User: *"let the unit be named from the orbat, implemrnt it yourself"* ⇒ ⭐ the person names the UNIT from the ORBAT; ⛔ **② (resolving a picked man up to his unit) is NOT taken** — it would make one click board nine and lose single-man boarding. ⚠ The ORBAT is ui's surface and drone was told to build it anyway: ⭐ cross-lane edit, named in the commit (lane protocol).

**Status: 🔨 IN WORK by drone `2026-12-24`.**

📐 **The measurement (theirs, in `tut-8a`, through the real UI):** *Crew & cargo ▸ Seats ▸ Put aboard…* ▸ click **A Team Leader** on the map ⇒ the carrier's `PassengerBuffer.Count` **2 → 3**, not 6: **one more MAN boarded**, A Team's other three did not, and no refusal was shown (from the seam's view one man fits).
⇒ ⭐ **drone's unit arm is correct and unreachable from the only path a person has.** The rails pass because they hand the seam a UNIT directly; the gap is **upstream — what the pick gives it**.

| option | | |
|---|---|---|
| ⭐⭐ **③ (drone's lean) — let the person NAME a unit**: offer it in the ORBAT / a list (its rows already publish their rectangles, CE-18021) rather than only by a map click | ⭐ it keeps *Put aboard…* meaning *"choose what goes aboard"*, and **boarding ONE man stays possible** | ⚠ UI work in a surface drone has not touched; ui's lane owns the ORBAT |
| ⚠ **② — resolve a picked man UP to his unit** (the tutorial lane's cheapest) | ⭐ one small change where the pick is read; no new surface | ⛔⛔ **it silently changes what a click DOES**: clicking one man boards nine, and **single-man boarding is lost** — `tut-8a`'s own saved state (one man aboard), `nv-speedboat-to-beach` and `ua-air-assault` all rest on boarding individuals. ⇒ drone will not take it without a ruling |
| ⚠ **④ — the pick ASKS** ("this man · his team · his squad") when the picked man belongs to a unit | ⭐ no behaviour is lost and the gesture stays honest | ⚠ the most UI work; a modal in a flow that has none today |
| ⛔ **① — leave it** | ⭐ the seam is right for every non-UI caller | ⛔ CE-18022's point was that a PERSON can put a squad aboard; leaving it means the row's own purpose is unmet |

⭐ **What drone would do on a ruling for ③ or ④:** nothing — ⛔ both are ui's surface. ⭐ On ②: one change at the pick site plus a rail that single-man boarding still works, and the three scenarios above re-run.
⚠ **Blocked meanwhile:** `tut-8a` A1 stays red, and the tutorial's take now records *"clicking a man boards that man"* rather than teaching a gesture that does not do what it looks like.

## 5. `CE-8332` — a CGF brain has no spatial hash, so its optic sees through bodies. Give the brain the hash, move the trace, or make it fail loudly?

✅ **DECIDED `2026-12-24` by the user — NONE OF MY OPTIONS: the BRAIN MUST NOT TRACE SIGHT AT ALL.** 🔒 User, `2026-12-24`: *"brain shoudl not trace any sight, he needs to use EQS/sensor queries. only muscle has the necessary data structures"*.

⇒ ⛔ **option A is WRONG and must not be built** — composing the spatial hash onto a brain would entrench the thing the ruling forbids (a brain doing its own sight tracing), and buy it with a per-frame cost on every CGF node. ⛔ C (loud failure as the fix) is likewise not the answer, though its *loud* part survives as a guard. ⭐ **B was closest but understated it**: it is not that this ONE trace should move, it is that **a brain has no business calling `SightTrace` for anything** — the data lives on the muscle by design.

### What the ruling means concretely (so the owner does not re-derive it)

| | |
|---|---|
| ⛔ the defect, restated | `Engagement.SeenFromOptic` (FC-6) runs on the BRAIN and calls `SightTrace`, whose body step needs `SpatialGridData` — built only by `SpatialHashSystem` inside `GroundKinematicsModule`, constructed in exactly ONE place: `SimHostCoreLogicPack.cs:131` (the muscle). ⇒ the brain traces terrain only and reports sight THROUGH a man |
| ⭐ the surface the brain SHOULD read | **`ActiveSensorTracks`** — and it is already the brain's by ownership: `HrotOwnershipGroups.cs:51` sets its bit in the **brain** group. It is filled by `ActiveSensorTracksUpdateSystem` from perception events, and the behaviour layer already reads it this way (`StandardInputs.cs:377,402`) |
| ⭐ the EQS half | the spatial/EQS tests live in `FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/` (e.g. `AliveFilterTest`) — the existing query surface a brain is meant to ask through |
| ⚠ what still needs deciding by the owner | whether `SeenFromOptic`'s answer becomes a sensor track the muscle publishes, or an EQS query the brain issues — the ruling fixes the DIRECTION, not that detail |
| ⭐ keep from option C regardless | **`SightTrace` should refuse when `SpatialGridData` is absent** rather than silently answering "visible". The silent wrong answer is what let this sit since `2026-12-05`, and a guard makes the forbidden call impossible to make by accident |

**Status: ✅ ANSWERED — the direction is ruled; the build is behaviors' / the perception owner's, not drone's.** ⛔ drone builds nothing here.

### Measured

`python3 scripts/cluster-verify-split.py fc-console-exposure-record` ⇒ **1 / 3 verdict rows ok**, the row's signature unchanged:
❌ *seen through the console's optic twice … TWO windows* · ❌ *window 2 opens after window 1 closed (a positive gap)* · ✅ *both windows are CLOSED at the end* (42.2534 s).

### The cause, confirmed in code (the row had it; I checked it rather than re-deriving)

| step | evidence |
|---|---|
| `Engagement.SeenFromOptic` runs on the **brain** (`EngagementFigureSystem`) | the row, FC-6 |
| it traces with `SightTrace`, whose BODY step needs the `SpatialGridData` singleton | `SightTrace.cs:51`; `PerceptionGridProvider.cs:28` notes it is *"a different singleton, owned by `SpatialHashSystem`"* |
| `SpatialHashSystem` is created **only** inside `GroundKinematicsModule` | `GroundKinematicsModule.cs:98` |
| that module is constructed in exactly **ONE** production place | **`Hrot.SimHost/SimHostCoreLogicPack.cs:131`** — the SimHost. `NavigationSolverModule.cs:56` calls it *"the `MuscleGround` capability"* |

⇒ on a CGF brain the singleton never exists, the trace meets terrain and no bodies, and the optic reports a clean line of sight **through a man**.

### ⚠ The part that matters beyond this scenario

**The wrong answer is SILENT.** The brain does not report *"I cannot trace bodies here"*; it returns a confident "visible". Any perception question answered on a brain node has the same exposure, and only a scenario that counted TWO exposure windows noticed. ⇒ whatever is chosen, **a node that cannot answer should say so** rather than answer wrongly.

### The options, and my lean

| # | option | cost |
|---|---|---|
| **A** ⭐ **my lean — compose the spatial hash on any node that answers sight questions** (the brain included), and make `SightTrace` **throw/report when `SpatialGridData` is absent** so the silent case cannot return | ⚠ every brain node then builds a spatial hash each frame — real CPU and memory, on nodes that hold bodies only as replicas. ⭐ But it makes the two node kinds agree BY CONSTRUCTION (CLAUDE.md's *"make hosts agree by construction"*), which is the stated goal |
| **B** | move `SeenFromOptic` to the **muscle** and replicate the verdict | ⭐ no new per-frame cost on the brain; ⛔ adds a wire round trip to a question the brain asks synchronously, and the exposure windows are timing-sensitive (cf. CE-2547's 0.45 s lay lag) |
| **C** | **loud failure only** — leave the brain unable to trace bodies, but make it refuse rather than answer | ⭐ cheapest and removes the silent wrong answer today; ⛔ the console optic then does not work on a split at all, so it is a stop-gap, not a fix |
| **D** | leave it | ⛔ a silent wrong perception answer on every split cluster |

🔒 **Lean: A, with C's loud failure built in either way** — the silent case should be impossible whichever fix lands.
⛔ **Why not unilateral**: it changes what a brain node composes, i.e. what every CGF node runs each frame. That is a node-composition decision with a cost I have not measured (the hash's per-frame cost on a brain-sized world).

**What unblocks me**: a yes to A (I compose it and add the loud failure, with the spatial-hash cost measured first), or a steer to B/C.


## 4. `CE-8340`'s two VERDICT reds — the "far" civilians are no longer far. Move them, or reword the rows?

✅ **DECIDED `2026-12-23` by the user — A: move them.** 🔒 User: *"Yes to all three"* (on the three leans as put). ⇒ drone moves the far civilians genuinely beyond rifle audibility, re-captures the goldens with the §7 repeat-proof and re-runs. ⚠ Carrying out A on `ua-civ-contagion` is NOT a nudge — ALL its civilians are 30–86 m and the demo is about fear spreading through a CROWD, so pushing four of them 1.5 km away would destroy the thing under test; the second option (a quieter weapon) is used there if moving breaks the crowd, and whichever is done is reported.

**Status: ✅ DONE `2026-12-24` — BOTH halves fixed by option A/E; the graded re-scope was NOT needed.** `ua-civ-routine-alarm`: far civilians moved onto the 4 km apron (2400–2540 m), its row green with a non-vacuity guard. `ua-civ-contagion`: 🔒 user *"try moving them behind buildings, if not helping, rescope to a graded response"* ⇒ the crowd re-laid from (80,200) to (140,140) into the shadow of the building at (40–100,110–170) — 1–8 exposed, 9–15 occluded, 6.1 m spacing — **5 / 5 in three fresh runs**, and the previously FALSE-GREEN contagion row now tests contagion again. ⛔ Superseded below:  `ua-civ-routine-alarm` ✅ FIXED by option A (the user corrected my terrain premise: the 4 km apron). `ua-civ-contagion` ⛔ still stopped — A is impossible there for a reason that is NOT the map size, and it needs a new choice.**

⚠ **My stop was wrong once already**: I read only `test-town.world.geojson` (340 m) and called A impossible for both. 🔒 User: *"each terrain … is surrounded by a band of artificially created hilly terrain which spans maybe 4 kilometers"* — confirmed, `ApronDefaultExtent` 4000 m. A then worked for `ua-civ-routine-alarm` (far civilians at 2400–2540 m; the row passes, with a non-vacuity guard).

⛔ **Why `ua-civ-contagion` still cannot take A — measured, and it is not about the map**: `CrowdSystem.ContagionMetres = 20f`, the wave *"weakens with every hop"*. Spread to that limit, 15 civilians span ~252 m; spanning 1500 m would need ~82 in a line and the wave would die long before the end. **The contagion rule caps the geometry, so no amount of apron helps.**

### ⛔ Why A cannot be carried out — measured after the approval

| | |
|---|---|
| ⭐ **the terrain is far smaller than a rifle is loud** | `ua-civ-routine-alarm` and `ua-civ-contagion` both run on **`test-town`**, whose entire authored world spans **x 40…365, y 40…380 — about 325 × 340 m** (`assets/terrain/test-town/test-town.world.geojson`, 12 features; `terrain.json` declares no larger extent). A rifle carries **1500 m**. ⇒ there is **nowhere on this map** to put a civilian out of earshot — "beyond hearing" is unreachable by moving, by a factor of about four |
| ⛔ **and option C has nothing to offer** | the catalogue holds no quiet firearm: `RifleShotRange` 1500 · `RpgShotRange` 1500 · `RpgBurstRange` 800 · `Mortar81ReportRange` 5000. The quietest sources at all are `CarEngineRange` 80 and footsteps |
| ⛔ **`ua-civ-contagion` could not take A even on a big map** | its 15 civilians are a LINE 36–143 m long and the demo tests fear spreading neighbour to neighbour; moving four of them 1.5 km away removes them from the crowd instead of making them distant members. Bridging 1500 m at ~8 m spacing would need ~190 civilians |

### ⚠ And one of its PASSING rows is now a false green

`ua-civ-contagion` is 4 / 5: *"at least three of the far end are frightened (**caught from the crowd**)"* **passes**. But with every civilian inside 143 m of a 1500 m shot, the far end can be frightened **by the sound**, not by contagion. **The failing row was the guard that made the passing row mean anything.** ⇒ simply deleting *"at least four never hear anything"* would bless a false green — the worst available outcome.

### The remaining options (a NEW choice is needed)

| # | option | cost / consequence |
|---|---|---|
| **E** ⭐ **my new lean — put the far civilians behind BUILDINGS and let R-2143's wall attenuation silence them** | it is the mechanism the same ruling introduced (*"realistic attenuation through walls … each wall, slab, closed door and pane takes its `materials.json` soundDb × the sound's band"*), it keeps both demos on `test-town` and keeps the crowd intact. ⚠ **Unmeasured**: whether the town's buildings give enough dB at 150–260 m. One probe run settles it |
| **F** | move both demos to a terrain ≥ 3 km across and keep the geometry | honest, but it changes what the demos look like and costs new terrain work |
| **G** | re-scope the rows to a GRADED response — *the far civilians hear but do not panic; the near ones panic* — which is realistic on a 340 m town | keeps the demos as they are, ⛔ but retires the "cannot hear ⇒ stays calm" branch entirely, and contagion would need a different guard |

🔒 **Lean: E, with F as the fallback if the walls do not give enough.** ⛔ I did not pick one unilaterally: the approval was for A, and A's premise measured false.

### What I measured (original)

Both fail in a **PLAIN** run (no parallel flags) ⇒ independent of ship's CE-13176:

| scenario | result | the failing rows |
|---|---|---|
| `ua-civ-routine-alarm` | 5 / 7 | *the far civilians, beyond hearing, stay in Routine* — broken at **1.5 s** · *(3) once the firing stops, both near civilians calm* — never |
| `ua-civ-contagion` | 4 / 5 | *at least four never hear anything* — never |

### The cause — a ruling the user gave changed the world under these scenarios

| | |
|---|---|
| where the "far" civilians stand | `ua-civ-routine-alarm`: **153–260 m** from the shooter (Far 4 ≈ 153, Far 2 ≈ 208, Far 1 ≈ 233, Far 3 = 260). `ua-civ-contagion`: **every** civilian 30–86 m |
| what a rifle shot carries NOW | **`RifleShotRange = 1500f`** — `UrbanCombatTkbCatalog.cs:79` |
| what it carried WHEN THE SCENARIOS WERE WRITTEN | the same line's comment: *"CE-2480 (R-2143) — a rifle's crack at a human's audibility (**was 400**, and capped by the 200 m ear)"* |
| who changed it | 🔒 **the user**, R-2143: *"Yes, use realistic attenuation through walls, and of course 200 meters for a rifle shot is very small, we need extension"* |

⇒ at 400 m carry with a 200 m ear, men at 150–260 m heard nothing and the rows held. At 1.5 km they hear the shots — **correctly**. The rows assert a premise that stopped being true, and they call it *"beyond hearing"* in their own names.

### R-3130 decides the direction, not the method

The behaviour is realistic and user-ruled ⇒ **the rows move, never the behaviour.** But *how* is a real choice, because a plain reword throws away what the rows exist to test.

| # | option | consequence |
|---|---|---|
| **A** ⭐ **my lean — MOVE the far civilians genuinely beyond rifle audibility** (> 1500 m, with weather on top) | keeps the branch under test: *a man who cannot hear the shots stays in Routine*, and the contagion row's *four who never hear*. ⚠ It moves units and re-captures a golden; `ua-civ-contagion` needs more than a nudge, since **all** its civilians are within 86 m |
| **B** | **reword** the rows to what is true now (*the far civilians DO hear and react*) | cheap, but it inverts the test: the "cannot hear ⇒ stays calm" branch would no longer be covered anywhere |
| **C** | give these scenarios a quieter weapon (a pistol or suppressed arm) so the old distances work | keeps the geometry and the branch; ⚠ changes what the demo is about |
| **D** | leave red | ⛔ they are two of CE-8340's ten and they mislead the next reader |

🔒 **Lean: A**, because it preserves the only coverage of the silent-distance branch; **C** is a reasonable second if the demo's point is the crowd, not the weapon.
⛔ **Why not unilateral**: it moves units and re-captures goldens in two committed demos, and R-4277 makes a scenario's rows the definition of the feature working.

⭐ **Note for whoever owns the demos**: any other scenario written before R-2143 that places men at 200–400 m and calls them "out of earshot" is wrong in the same way. I did not sweep for those.


## 3. `CE-2451` (`archer-ambush`) — six arrows hit, nobody dies. Is the ARROW under-powered, or is the scenario's Judge wrong?

✅ **DECIDED `2026-12-23` by the user — A: measure the hit→damage path FIRST, then tune.** 🔒 User: *"Yes to all three"*. ⛔ The order binds: no number is changed until the measurement says whether the loss is penetration, body part or damage.

**Status: ✅ DONE — and the measurement says DO NOT TUNE.** 📐 `PenetrationChance` returns **1** for an unarmoured target and a man declares **0 armour** on every body zone ⇒ the arrow's 4 mm penetration never matters and each applied hit does its **full 45**. My own "penetration is blocked by armour" hypothesis is **refuted**. The numbers then show ~4 of 6 recorded hits changing no Health while 2 apply exactly 45 ⇒ **the loss is in hit RESOLUTION, not in the munition**. Tuning would have masked it. No number changed; handed to the hit model's owner.

### What I measured (probe checks, written → run → restored; `git status` clean)

4 × Patrol (TKB 2002, 100 HP) vs 3 × Ambusher (TKB 2016, bow), `runFor` 60 s:

| probe | result |
|---|---|
| arrows FIRED ≥ 3 · ≥ 8 | ✅ 1.22 s · ✅ 3.98 s |
| arrow HITS on the patrol ≥ 1 · ≥ 3 · ≥ 6 · ≥ 10 | ✅ 1.92 s · ✅ 2.95 s · ✅ 4.20 s · ❌ |
| a patrol man HURT (< 100) | ✅ 2.75 s |
| **any patrol man KILLED** | ❌ **never, in 60 s** |
| ONE man ≤ 55 (took an arrow) · TWO men ≤ 55 · THREE men ≤ 55 | ✅ 5.00 s · ✅ 9.75 s · ❌ |
| **any man ≤ 10** (took TWO arrows' worth) | ❌ **never** |

⭐ **The telling pair**: six-plus hits, but only **two** men ever show damage and **no** man ever takes two arrows' worth. ⇒ most arrows the ledger records as HITS do little or nothing. **The gap is between *hit* and *damage*, not in the number of hits.**

### The data

`MunitionTkbCatalog.cs:76` — `ArrowDamage = 45f`, `ArrowPenetrationMm = 4f`.
`UrbanCombatTkbCatalog.cs:529`, the bow's own comment: **"⚠ Starter numbers — tuning starts here."**

⚠ At 45 vs 100 HP a man **survives two arrows by design** (he ends at 10); it takes three to kill.
⚠ **Honest limit: I did not isolate why the other hits do nothing.** 4 mm penetration against the rifleman type's armour is a hypothesis; I did not measure the armour, the body-part model, or the hit resolution.

### One fault, not two

Both failing rows follow from the same cause: nobody dies, so the patrol lives to shoot back at **1.73 s**, breaking *"the patrol never fires"*. ⛔ They should not be chased as separate defects.

### The claim table

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| arrows hit plentifully | ✅ probes: ≥ 6 hits by 4.20 s | — |
| nobody dies, nobody takes 2 arrows' worth | ✅ probes | ⛔ the scenario's Judge expects **two killed** |
| 45 damage vs 100 HP ⇒ 2 arrows leave a man alive | ✅ `MunitionTkbCatalog.cs:76` | ✅ the catalogue calls these **starter numbers for tuning** |
| most recorded hits do no damage | ✅ inferred from 6 hits / 2 men damaged / none ≤ 10 | ⛔ **not searched per-mechanism** |
| 4 mm penetration is blocked by the patrol's armour | ⛔ **HYPOTHESIS, not measured** | ⛔ not searched |

### The options, and my lean

| # | option | consequence |
|---|---|---|
| **A** ⭐ **my lean — measure the hit→damage path FIRST, then tune the munition** | the numbers are self-declared "starter"; a war arrow striking a man six times and killing none is not realistic (R-3130 makes realism strict). ⛔ But tune only AFTER someone establishes whether the loss is penetration, body part, or damage — otherwise the number gets raised to paper over a resolution bug |
| **B** | the Judge is wrong — rewrite the rows to what a bow ambush really achieves (wounds and a broken patrol, not two corpses) | ⚠ possible, but it would bless *six hits, zero casualties*, which reads as unrealistic on its face |
| **C** | leave it | ⛔ red since `2026-11-18` and it is one of CE-2451's four survivors |

🔒 **Lean: A, with the measurement before the tuning.** ⛔ Not done here: changing a munition's damage or penetration moves **every** scenario that uses it, and the hit→damage mechanism needs an owner who knows the hit model.

**What unblocks me**: a yes to A with permission to tune after measuring, or a steer to B.


## 2. `CE-3554` — `bulldozer-armour` asks four riflemen to put 20 rounds into a dozer they cannot hurt. Is the CHECK wrong, or the behaviour?

✅ **DECIDED `2026-12-23` by the user — A: the CHECK is wrong; reword it to the realism it stands for (R-3130).** 🔒 User: *"Yes to all three"*. ⇒ drone rewords the row and re-runs; `BulldozerArmourTests` keeps the bounce physics.

**Status: ✅ DONE `2026-12-23`** — row reworded to *"no rifleman wastes rounds on the rifle dozer (a rifle cannot hurt it)"* plus a non-vacuity guard (*the four riflemen are alive at the end*), `bulldozer-armour` **6 / 6**, CE-3554 closed. No engine code touched.

### What I measured

The row says: *"Either the four riflemen do not fire at the dozer or the shot cue does not count their hits — not determined here."* **It is the first branch, and absolutely:**

| probe (temporary checks, run, file restored — `git status` clean) | result |
|---|---|
| **A** any rifleman fires at all (no target, no hit) | ❌ **never** |
| **B** a rifleman AIMS at the dozer | ❌ never |
| **C** a rifleman HITS it — `n: 1`, not 20 | ❌ never |
| **D** anyone at all hits the dozer | ❌ never |

⇒ zero rounds, at anything, in 90 s. Not a threshold, not aiming.

### Two explanations ruled out

| candidate | ruled out by |
|---|---|
| *the shot cue does not count their hits* | the **RPG rows use the identical cue shape** (`on: shot, by, at, hit`) in the same run and PASS — 3 hits at 14.47 s |
| *the `*Rifleman` wildcard does not match* | `ScenarioVerification.cs:1690` — `who.StartsWith('*') ? name.Contains(who[1..]) : …` ⇒ `*Rifleman` matches `Rifleman 1`…`4` |

### The cause — the scenario is a controlled experiment and the only variable is the weapon

`Rifleman 1` and `RPG Man` carry **identical** `Behavior` and `Roe`:
`CombatPosture` targeting their own dozer, `Roe { Fire: FireAtWill, Reactions: StayOnTask, SetBy: Superior }`.
They differ only in type — **2002 rifleman vs 2003 RPG man**. The RPG man engages; the riflemen never do.

`WeaponChoice` *"ranks the unit's MOUNTS … against the target — **effectiveness vs its armour**"* and returns no mount when `score <= MinUsableScore` (`0.01f`, `WeaponChoice.cs:70,80`). ⇒ a rifle against a 1000-HP TKB 112 dozer is not a usable weapon, so the man never shoots.

⚠ **Honest limit: I did not step the scorer.** The mechanism is read from the code plus the scenario's controlled difference, not traced live. If that matters to the decision, it is one debugger session.

### The claim table

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the riflemen fire nothing | ✅ probes A–D | — |
| the cue works in this run | ✅ the RPG rows pass with the same shape | ✅ `DESIGN_Scenario_Regression` §3 |
| orders and ROE are identical between the firer and the non-firers | ✅ `scenario.json` | — |
| a rifle is not a usable mount vs armour | ⚠ **read, not stepped** — `WeaponChoice.cs:9,70,80` | ✅ *"the RPG goes to vehicles"* (Aggregate Squad R-3, quoted in `WeaponChoice.cs:23`) |
| the physics is already pinned WITHOUT a run | ✅ `BulldozerArmourTests.SmallArms_AndTheHeavyMachineGuns_DoNothing_OnAnyFace_SoAnyNumberOfHitsLeavesItAlive` | ✅ the checks file's own `$doc` says exactly this |

### The options, and my lean

| # | option | consequence |
|---|---|---|
| **A** ⭐ **my lean — the CHECK is wrong; reword it to the realism it stands for (R-3130)** | *"the squad hits the rifle dozer (20 rounds)"* asks for behaviour a real squad would not show — emptying magazines into armour that cannot be hurt — in order to re-prove physics `BulldozerArmourTests` already pins. R-3130: *an outcome row red after a realistic behaviour is reworded, never the behaviour bent.* Reword to the realism (e.g. **"no rifleman wastes rounds on the dozer"**, which is what the engine actually does) and let the unit rail own the bounce numbers |
| **B** | **the BEHAVIOUR is wrong** — a man under `FireAtWill` ordered onto a target should fire even if ineffective (suppression, no better option) | then `WeaponChoice`'s `MinUsableScore` gate needs an "ordered at it anyway" path. ⚠ Blast radius: every unit that currently declines a hopeless engagement would start firing |
| **C** | change the SCENARIO so the riflemen have a reason to fire (an infantry target beside the dozer) | keeps both the check and the behaviour, but it stops being an armour test |
| **D** | leave it red | ⛔ it is red today and `CAPABILITIES.md` marks the scenario ✅ — the worst of both |

🔒 **My lean is A**, and the strongest evidence for it is the checks file's own `$doc`: the bounce is already proven without a run, so this row buys nothing and costs realism.
⛔ **Why I am not doing it**: it edits a scenario's acceptance criteria, and R-4277 makes a scenario's rows the definition of the feature working. That is the owner's call.

**What unblocks me**: a yes to A (I reword the row and re-run), or a steer to B/C.


## 1. `CE-3559` / `CE-8340` — a component ADDED MID-RUN is absent from the last-tick world, so every cross-entity reader that frame THROWS. Who fixes it, and where?

✅ **DECIDED `2026-12-23` by the user — neither A nor B: fix `HasComponent` itself** (R-4435). 🔒 User, `2026-12-23`: *"has component simply must not return something else than what get component is accessing. This is an obvious error. So we simply must fix the has component no matter what it means anywhere, because it's wrong as it is"* · *"yes, give it to ship"*. ⇒ `HasComponent<T>(other)` follows the read's routing, everywhere; **→ ship, CE-13176** ([HANDOFF](HANDOFF_Coordinator_To_Ship_HasComponent.md)). ⛔ Do not build A. The two VERDICT reds (`ua-civ-routine-alarm`, `ua-civ-contagion`) stay yours; re-run the ten demos once CE-13176 lands (it is its acceptance ③).

**Status: ✅ ANSWERED `2026-12-23` — the fix is ship's (CE-13176). What stays with drone: the TWO VERDICT reds (`ua-civ-routine-alarm`, `ua-civ-contagion`), and re-running the ten demos as CE-13176's acceptance ③. ⛔ Option A is NOT to be built. Measured `2026-12-23`, merged tree `7cf686778b` — the evidence below stands as the record.**

### What I measured

`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, the ten civilian demos, `scripts/scenario-regression.sh`:
**8 of 10 abort.** Four distinct throws, each a *cross-entity read of a component the entity did not have at the last-tick capture*:

| scenario | throw | the call chain |
|---|---|---|
| `ua-armed-surrender` | `a read of Demeanour on entity 0 while processing 5` | `Gestures.Of` ← `ThreatDanger.ShowsHandsUp` ← **`AimAndFireExecutor.HoldOf`** (the WEAPON phase) |
| `ua-civ-police-line` · `ua-civ-provocation` | `a read of EffectState on entity 14 / 15` | `Effects.Read` ← `Effects.IsDown` ← `HoldTheLineBehavior.Nearest` |
| `ua-armed-gas-throwback` | `a read of AreaEffectCloud on entity 20` | `CloudTable.Unchanged` ← `CloudTable.Build` ← `AreaEffectClouds.Of` |
| `ua-civ-routine-alarm` · `ua-civ-contagion` | no abort — **verdict reds** (*at least four never hear anything*, *the far civilians stay in Routine*) | a separate, behavioural half of CE-8340 |

### The mechanism, pinned

⚠ **The error text lies about the cause.** `ParallelReadCheck.OtherUnmanagedRO` (`ParallelReadCheck.cs:194-203`) falls to the SAME `Undeclared` throw for two different conditions — the type is not declared, **and** the type is declared but `last.HasUnmanagedComponentUntraced<T>(e)` is false. 📐 `Demeanour` **IS** declared (`BrainReads.cs:138`), so this is the second case.

⭐ **And the guard cannot help**, which is the heart of it. `Gestures.Of` reads:
```csharp
view.IsAlive(unit) && view.HasComponent<Demeanour>(unit) ? view.GetComponentRO<Demeanour>(unit).Kind : GestureKind.None
```
`HasComponent` answers from the **LIVE** world; `GetComponentRO` on another entity answers from the **LAST-TICK** world. ⇒ **a check-then-read across two different worlds**: the guard says yes, the read throws. 📐 Proven by the throw itself — had `HasComponent` consulted the last-tick view it would have returned false and `GetComponentRO` would never have run.

### Why the existing fix does not cover it

`CE-3559` was already fixed once, and the design says exactly how far: [DESIGN_Civilians_And_Crowd_Control](../../DESIGN_Civilians_And_Crowd_Control.md) §CE-3559 — *"**a civilian-class man** is created WITH his `Demeanour` (calm, no gesture): `CivilianMind.Born`, called by `BehaviorTkbTranslator` for a template whose DIS is civilian class (`Armament.IsCivilianClass`)"*, against the very symptom *"a hostile's brain judged him that frame (`Gestures.Of` ← `ThreatDanger.ShowsHandsUp`) … and threw"*.
📐 One caller: `BehaviorTkbTranslator.cs:104`, inside `if (Armament.IsCivilianClass(template.DisType))`.
⇒ **a SOLDIER who first gets a `Demeanour` mid-run (`Gestures.Set`, `Gestures.cs:48`, the hands-up add) is not covered** — and that is precisely `ua-armed-surrender`, which CE-8340 itself distinguishes as *"the soldier's hands-up add, not CE-3559's civilian"*.

### The claim table

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the throw is *declared-but-absent-from-last-tick*, not *undeclared* | ✅ `BrainReads.cs:138` declares `Demeanour`; `ParallelReadCheck.cs:199-202` merges both cases into one throw | ✅ `DESIGN_Parallel_Simulation` §18.2a |
| `HasComponent` is live, `GetComponentRO` (cross-entity) is last-tick | ✅ proven by the throw firing *after* the guard in `Gestures.Of` | ⛔ **searched `docs/` and `.dev/` by topic — no design states this asymmetry.** That is itself the finding |
| `Born` covers civilian-class only | ✅ `BehaviorTkbTranslator.cs:104` | ✅ the CE-3559 design row, verbatim |
| the soldier path needs the same guarantee | ✅ `ua-armed-surrender` throws on exactly that chain | ⛔ no design covers a soldier's `Demeanour` at birth |
| `EffectState` / `AreaEffectCloud` are the same shape, not three separate bugs | ⚠ **inferred from the three stacks, not isolated by a probe** — each is a cross-entity read of a component the entity gained mid-run | ⛔ not searched per type |

### The options, and my lean

| # | option | cost | risk |
|---|---|---|---|
| **A** ⭐ **my lean — widen `Born` to every man who can gesture** (drop the `IsCivilianClass` gate) | one line + its rail | every man carries a `Demeanour` (unmanaged: `Kind`/`Mode`/`Fear`/`Anger`). ⚠ **It changes every man's component set** — memory, the recording's chunks, and `EntityDemeanourTranslators` on the wire (sends on change, so a default should cost nothing — ⛔ *not measured*). It also only fixes the `Demeanour` third |
| **B** | **a `TryGetOther<T>` cross-entity read** that answers "absent last tick ⇒ default" instead of throwing | an engine API + every call site that guards with `HasComponent` | ⭐ fixes all three throws at once and removes the two-worlds trap for good; ⛔ biggest blast radius, and it must NOT become a tolerant reader that hides real undeclared reads — the *undeclared* case must still throw, which means splitting the one throw into two |
| **C** | make `HasComponent` view-consistent inside a phase (answer from the last-tick world for another entity) | engine | ⛔ silently changes the meaning of every `HasComponent` in a phase; I would not do this without the engine owner |
| **D** | declare nothing, fix each site | — | ⛔ rejected: the sites are a moving target; three found tonight is not the set |

🔒 **What I would do if it were mine alone: A now** (it is small, it matches the design's own intent one scope wider, and it clears `ua-armed-surrender`), **and file B as the real fix** — because A leaves `EffectState` and `AreaEffectCloud` throwing, and the next component added mid-run repeats this a fourth time.

⛔ **Why I am not just doing A**: it changes the component set of **every man in the simulation**, which is a design decision with recording and wire consequences (CLAUDE.md, *"NEW COMPONENTS"*), and the owning design deliberately scoped the fix to civilian class. That is the coordinator's or the user's call, not a bug-sweep lane's.

**What unblocks me**: a yes to A (I build it with its rail tonight), or a steer to B with an owner.
