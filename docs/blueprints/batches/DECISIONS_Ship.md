<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 — the open decision
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16b, the FireResponse play this blocks a scenario for
  - HANDOFF_Coordinator_To_Ship_Living_City_S4_Fire_Response.md — the dispatch
-->
# DECISIONS — ship lane

## 1. ✅ RESOLVED `2026-12-29` by `CE-13349` — ~~`ir-fire-rescue` cannot be staged~~ *(kept: the measurement is the reason the device exists)*

⭐ **`CE-13332`'s CODE IS BUILT AND RAIL-PROVED** (`FireResponseTests`, 3 rails, 2 of 3 red under compiling mutants). ⛔ **Only its SCENARIO is blocked**,
and the block is in the content, not in the feature.

### What was measured

| # | measurement | consequence |
|---|---|---|
| ① | **`FireState` is `[DataPolicy(NoScenario)]`** (`HeatSource.cs:92`) | ⛔ a fire can **never** be authored in a scenario — it must be LIT by something |
| ② | **Exactly one thing lights a room:** a warhead with `IgnitesWithinM > 0` (`AreaEffectSystem.cs:80`), and the only one is the **8 kg explosive charge** (`MunitionTkbCatalog.cs:169`, `ChargeIgnitesWithinM = 10`) | ⛔ there is no gentler ignition source in the catalogue |
| ③ | **That charge kills the man it is meant to trap** — measured FOUR ways on `ir-blast-fire` / `ir-fire-rescue`: 2.8 m and 16 m on the ground, and **upstairs at z 4**, at both 15 hp and **100 hp**. Dead every time | ⛔ and **the dead are not casualties**, so there is nobody to rescue |

⇒ 🔒 **A LIVING casualty beside a scenario-started fire is not stageable today.** ⚠ The three rows that need one (*"a crew goes in before Working"*,
*"carried out by firefighters"*, *"no medic enters the danger"*) therefore cannot be written against a real run — ⛔ not because the play is wrong, but
because the scenario cannot make the situation.

### ⭐ My lean — **a small incendiary in the catalogue**, not an engine change

⭐ Add a munition/charge variant with the **same `IgnitesWithinM`** and a **tiny blast injury radius** — a molotov or a smouldering source. ⭐ It is
**catalogue content**, not engine work, and it makes every future fire-rescue scenario possible, not just this one.
⛔ **Rejected:** authoring `FireState` (its `NoScenario` policy is deliberate — a fire is derived state, and `CE-16029` already records what a
non-saveable component does when a scenario tries to carry one) · ⛔ placing the man outside the blast (he is then outside the fire's 15 m danger too,
so there is no rescue to make) · ⛔ a Trigger that wounds him after the burst (he is already dead by then).

⚠ **Whose:** the catalogue is **backend's**. ⛔ Adding it here would be outside this batch's frozen scope. ⇒ **Noted for the coordinator to route.**

### What I did instead, rather than wait

⭐ `ir-blast-fire` carries the **response** half and **passes 9 / 9** (backend's six rows untouched) — the commander runs the play, the engine is **not**
set to work before the house is alight, and **is** once it is. ⭐ `ir-fire-rescue` is committed with its rows as the specification they are, and is
**expected red until a fire source exists**; its description says so in its own words.

## 2. ✅ RESOLVED `2026-12-30` — ~~`CE-13348`'s scenario is not green~~ · **`ir-hospital-admission` is 5 / 5.** ⭐ The blocker was the OBSERVABLE, and a real defect it hid: the admission was hospitalising the ambulance's CREW. 📄 See the report. *(the account below is kept — it is how the cue traps were found)*

⭐ **Built and proved:** `HospitalAdmissionTests` **6 / 6**, three compiling mutations **3 / 6 red**, parallel checks clean. ⭐ Both carrier paths, the
full-hospital case and the dead case are rail-proved. ⛔ **`ir-hospital-admission` is NOT green** — committed expected-red with its reason.

### ⭐⭐ The finding worth more than the row — **`exists` and `health` DO NOT SEE A PASSENGER**

📐 Measured, and it made two of my rows **vacuous green**:

| row | what it did | why |
|---|---|---|
| *"he leaves the scene entirely"* (`never exists`) | ✅ **passed even with NO hospital in the scenario at all** | a man aboard a vehicle is not an `exists` unit |
| *"he is still alive as it drives"* (`health is alive`) | ⛔ **failed while he was perfectly well** | the `health` cue does not find a passenger either |
| *"aboard"* | ✅ the only cue that sees him | — |

⇒ 🔒 **An admission's honest observable is `aboard` → NOT `aboard`.** ⚠ This will bite **aero** (`ir-triage-transport`) and **drone** (the air ambulance):
their rows end with a casualty aboard too. ⭐ **Noted to both.**

### ⚠ What is still unknown

⛔ With the honest row in place, the casualty is **still aboard at the end** — so the ambulance does not appear to reach its Home leg's goal in this
scenario. ⭐ **Next measurement** (one run): report the run's leg at the end, or assert the ambulance's own arrival near the hospital, to tell *"it never
arrived"* from *"it arrived and the admission did not fire"*. ⛔ I did not guess between those two.

### ⭐ What I fixed on the way, and kept

📐 A hospital is a STATION, so it already carries a `DroneStock` — **its ambulances** (slot 0 held 4). The first build only seeded beds when the entity
had **no** stock, so the bed keys were never in it and `TryTake` could never succeed. ⭐ The beds are now **seeded into the stock it has**, beside the
vehicles, under negative keys — which is the user's model: one stock per station, two kinds of resource, different keys.

## 3. 🟡 `CE-13332` / `CE-13349` — **the incendiary WORKS; one row of `ir-fire-rescue` is still red** *(`2026-12-29`)*

⭐⭐ **`CE-13349` did what it was built for**, and §1's blocker is gone: 📐 the room is **alight at t 3.25 s** and **the man 6.5 m away LIVES** — both impossible
with the 8 kg charge, which killed him at every placement measured.

| `ir-fire-rescue` | |
|---|---|
| ✅ the man SURVIVES the burst | ⭐ the fixture is honest at last |
| ✅ the room he is in is alight | ⭐ the incendiary's whole purpose |
| ✅ the fire commander runs the one shared `FireResponse` | |
| ✅ **the engine is NOT set to work while he is in the fire** | ⭐⭐ **`FR-2`'s core realism row** — and it only passes because `CasualtyInDanger` genuinely FINDS him |
| ⛔ a FIREFIGHTER is sent in to carry him out | 🔴 **the one still red** |

### ⚠ Where the last row stands — measured, not guessed

⭐ The play **does** find the casualty (the engine is held back, which only happens on that branch). ⭐ The order goes out through `CommandOrders.Assign`,
the same seam `FirefightBehavior:131` uses for `Disembark`. ⛔ The crewman does not take it up.

| ruled OUT by measurement | |
|---|---|
| his CLASS | ⭐ he is `Infantry_Rifleman` (200), and `CarryCasualty` allows `Infantry` |
| the ORDER JSON | ⛔ **was** wrong — I hand-wrote `"casualty": <int>` where the field is an `EntityLink`. ⭐ Now serialised from the real DTO exactly as `SquadManeuverRunner:793` does it. ⚠ **Fixing it did not turn the row green**, so it was necessary and not sufficient |

⇒ ⭐ **The next measurement, for whoever takes it:** whether a man needs more than a `UnitRoster` entry to accept a commander's order — a command
relationship the scenario does not author. ⛔ I did not guess at it.

## 4. 🔴 `CE-13350` — the house does NOT go out, and **my change is not the reason** *(`2026-12-30`)*

⭐ Nine of `ir-blast-fire`'s ten rows pass, the engine included (*"once it IS alight, the engine is set to work"*, t 5 s). ⛔ The tenth — **the house goes
out**, which is what `R-4460` is actually for — fails.

### ⭐⭐ The measurement that matters: it is NOT the half strength

| run | the house at 380 s of 420 s |
|---|---|
| `ExteriorShare = 0.5` (as built) | ⛔ **still burning** |
| ⭐⭐ `ExteriorShare = 1.0` (**probe**, full strength, reverted) | ⛔ **still burning** |

⇒ 🔒 **Doubling every drop of water changes nothing**, so the factor `CE-13350` ① introduced is not the limiter. ⛔ Tuning it would be chasing the wrong
number. ⚠ The design's own arithmetic predicts *a few minutes* (≈ 300 L a room, the monitor 30 L/s), so the gap is large, not marginal.

### ⭐⭐⭐ MEASURED NEXT (`2026-12-30`): **THE WATER PATH WORKS.** The feature's own canaries pass

| the water path's own scenarios (T-1 — run BEFORE writing any new rail) | |
|---|---|
| `fw-fire-engine-monitor` | ✅ **PASS**, including ⭐⭐ *"the monitor puts the hosed house out WITHIN SECONDS of catching"* and *"the engine spends water"* |
| `fw-hose-douses-house` | ✅ **PASS** |

⇒ 🔒 **A monitor demonstrably puts a house out in seconds.** ⛔ So the dousing law, the monitor's water and `FireDouseSystem` are all fine, and
`CE-13350` ① did not break them. ⇒ ⭐⭐ **the failure is SITUATIONAL to `ir-blast-fire`: the engine is ORDERED to fight (its row is green at t 5 s) and
then does not get into a position from which its water lands.**

### ⭐ The refined lean, and what would settle it

⭐ **Lean: the engine never reaches a stand it can douse from** — either the stand is outside the monitor's reach (⚠ **the reach constraint PLAN SP-3
names and I deliberately did not build**, see its as-built note), or **it never arrives at all**. ⚠ The second has a NAMED existing suspect:
**`CE-2633`** *(a priority drive to an off-road point stalls at the road's end — backend's, open, which the coordinator marks critical path for this
programme)*. ⛔ I did not measure which.

⭐ **What settles it in one run:** report the engine's POSITION and its distance to the fire at the end of `ir-blast-fire` — *"it is 8 m away and not
dousing"* and *"it is still in its bay"* are different defects with different owners.

### ⛔ SUPERSEDED lean (`2026-12-29`), kept because it was wrong in a useful way

⭐ ~~**My lean: the engine's water never reaches the burning spots at all**~~ — the engine has the ORDER (the row proves it) but nothing proves a
`FireDouseEvent` ever lands on a spot. ⇒ ⭐ **The next measurement is one rail on the water path**: does the monitor publish `FireDouseEvent`s, and does
`FireDouseSystem` cool anything? That separates *"it never fires"* from *"it fires and misses"* — ⛔ I did not guess between them.

⚠ Candidates, untested: the stand is out of the monitor's reach (⇒ the reach filter PLAN SP-3 names and I deliberately did not build — see its as-built
note); the monitor's turret never bears; the crews never reach their rooms; or the spread outruns any dousing.

⭐ The row is kept in `ir-blast-fire` as the SPECIFICATION, expected red. ⛔ The other nine, backend's six included, are green.

## 4a. ⭐⭐⭐ `CE-13350` — **THE ENGINE NEVER SPENDS A DROP.** Five causes eliminated by measurement *(`2026-12-30`)*

⭐ Each row below is a measured fact, not a lean. ⛔ The last one is the defect.

| # | measured | verdict |
|---|---|---|
| ① | the fire commander runs `FireResponse` (t 0.25 s), the engine is **set to work** (t 5 s) | ✅ the ORDER lands |
| ② | the engine **ends within 60 m of the fire** — inside the monitor's ≈ 60 m reach | ✅ ⛔ **rules out `CE-2633`** (never arrived) **and the reach filter** SP-3 names |
| ③ | `Roe = FireAtWill` + `TargetMemory` copied from `fw-fire-engine-monitor`'s own engine | ⛔ **no change** — rules out the ROE |
| ④ | `ExteriorShare` probed to **1.0** (full strength) | ⛔ **no change** — rules out `CE-13350` ① and any tuning of it |
| ⑤ | the water path itself: `fw-fire-engine-monitor` ✅, *"the monitor puts the hosed house out WITHIN SECONDS"*, *"the engine spends water"* | ✅ the dousing law, the monitor and `FireDouseSystem` all work |
| ⑥ | 🔴 **`WeaponAmmo.Ammo0` never falls** in `ir-blast-fire` — `fw`'s own water-spend row, asked of my engine | ⛔⛔ **IT NEVER FIRES THE MONITOR** |

### ⭐⭐ The one difference left, and it is MINE

⭐ In `fw-fire-engine-monitor` the engine carries **`Behavior: FireAtPoint`** directly. In `ir-blast-fire` a commander orders it **`Firefight`**, which should
reach the same `FireAtPointNodes.FireAtPoint`. ⇒ 🔒 **the suspect is `FirefightBehavior`'s monitor branch not reaching its fire code under an ORDERED
`Firefight`** — note it returns `Success` and RELEASES the monitor when `PrioritySpot` finds no spot, which looks identical to "done" from outside.

⚠ **That is `CE-13331`'s wiring (mine), not `CE-13350`'s dousing.** ⭐ **Next measurement:** assert `PrioritySpot` finds a spot for the engine's own
`p.Target` / `SearchMetres` — a unit rail, seconds, ⛔ not another 9-minute scenario run.

## 5. ⭐ `CE-16039` — **explained, and the fix needs the USER: which gate owns a man 16 m out?** *(`2026-12-30`)*

⭐ **The cause is settled** (📄 [DESIGN_Piracy_And_Ship_Defence](../../designs/naval/DESIGN_Piracy_And_Ship_Defence.md) §CE-16039): two routes to a deck
race, and their gates are **opposite** — the walking climb needs him **within 0.6 m**, the seated one fires when he is **beyond 1.0 m** and is not
reach-gated. ⇒ a swimmer coming in from 16 m always gets the seated route and is flown to his seat.

### ✅⭐⭐⭐ DECIDED BY THE USER `2026-12-30`, **AND BUILT** (user: *"So are you going to fix it?"*) — side-distance, water vessels only

| as built | |
|---|---|
| ⭐ **`Embarkation.SideDistance(repo, vehicle, at, out metres)`** | the nearest point of her **frame box, clamped in HER frame** (so her heading counts; ⛔ a world AABB would not), in the XY plane. ⭐ Returns **false** for anything that is not a water vessel with a frame ⇒ the caller keeps the old centre test, untouched |
| ⭐ **`EmbarkNodes.Embark`** | `far = SideDistance(...) ? side > BoardingSlack : Distance(at, centre) > range` ⇒ ⭐ **water vessels are judged by their SIDE, everything else exactly as before** |
| ✅ **regression** | `pc-side-climb` **4 / 4** — my own acceptance condition (*"it changes nothing where nothing is wrong"*) holds |
| ⛔⛔ **NOT YET PROVEN TO FIX THE SYMPTOM** | ⚠ a live probe of `pc-side-climb` shows the last crossing is `From [250,988] → To [234,989.2]` — **vessel → water, a DISEMBARK** — and the man ends **16 m away still tagged `IsEmbarkedTag`**. ⇒ that scenario cannot show the boarding approach, and its *"ends up ABOARD her"* row is satisfied by a TAG that does not match his position |
| ⭐ **the measurement that would settle it** | probe the BOARDING crossing's `From`/`To` (not the end state) on a swimmer approaching from well off her side — i.e. a fixture whose run ENDS while he is aboard, not after he has left |

> 🔒 **User, verbatim:** *"When swimming, even the seat route should make the swimmer first go to the side of the ship, then climb up to the board and
> only then the seated flow ramp (if there is no walkable surface) should fly him to his seat."* · *"yes, record to do it side-distance, water vessels
> only, do not build yet."*

| the change, as decided | |
|---|---|
| ⭐⭐⭐ **`EmbarkNodes.Embark`'s "am I close enough?" test becomes SIDE-DISTANCE** — the nearest point on her hull — ⛔ not `Distance(me, her CENTRE) > BoardingRange` as today | 📐 `BoardingRange = HullRadius + DismountClearance 1.5 + BoardingSlack 1.0`, a **circle round her middle**: on a long hull it swallows the water off her side, so the brain never swims him in. 📌 The live numbers say it: *to-origin 4.98 m* (inside) while *to-seat 16.17 m* |
| ⭐⭐ **WATER VESSELS ONLY** | ⛔ land vehicles keep today's centre test untouched |
| ⭐ **then the sequence the user asked for falls out** | ① he SWIMS to her side (`LocomotionMoveTo` + `BoardingWaterMask` already swim) → ② the reach-gated climb takes him over (`TryBeginSideClimb`) → ③ the seated hop runs ONLY where there is no walkable deck |
| ⛔⛔ **why NOT a single point** — the `2026-12-28` attempt that "stopped boarding entirely" | 📐 it gated on `BoardingPoint`, ONE spot amidships; a swimmer at her bow can never reach it. ⇒ 🔒 **a circle round her centre is too LOOSE, one point too STRICT — her SIDE is the answer** |
| ⚠ **the frame box is the existing representation of her extent** | `TryBeginSideClimb` already uses `BoxHolds` per frame ⇒ nearest-point-on-box needs no new geometry (ruling 9) |
| ⚠ **proof when it is built** | `pc-side-climb` (a walkable-deck ferry — TKB 158 is `Ship_CarFerryLct`, despite the scenario's name) + a ladder case for a high freeboard. ⛔ Blast radius is every man boarding every vessel, incl. other lanes' ferry/carrier scenarios |

### ⛔ SUPERSEDED — my lean before the user decided



| | |
|---|---|
| ⭐ **the change** | a man whose target is aboard a vessel with a walkable deck swims to her **side** (into the walking climb's 0.6 m), then climbs and WALKS to his seat. ⇒ the seated route's job shrinks to vessels with **no** walkable deck, where there is nowhere to walk |
| ⭐ **why this one** | it is what a real boarder does; it needs **no new crossing** (`TryBeginSideClimb` already lands men walking); and it explains both reverted `2026-12-28` fixes — they re-aimed the crossing instead of changing which route runs |
| ⚠ **the blast radius, and why this is YOUR call** | it changes how **every** man boards **every** vessel, including the ferry and carrier scenarios other lanes own. ⛔ Not a thing to build unattended |
| ⭐ **the cheap alternative, if you want it smaller** | leave the routes alone and only CAP the seated crossing's length — ⚠ cosmetic: he would still be seated by teleport, just over a shorter hop |

⚠ **Not yet done:** a live log of both gates at the deciding tick. ⭐ The route that fires was measured `2026-12-28`; the WHY above is read from the two
conditions and their constants.

## 6. ⛔⛔ `CE-16039` clause ②→③ (*"climb up to the board, THEN the seat"*) — **I BUILT IT FOUR WAYS AND NONE CHANGED THE BEHAVIOUR. Reverted.** *(`2026-12-30`)*

⭐ The user asked for the walk to the seat. ⛔ **I could not deliver it, and I am not leaving speculative behaviour code in a shared branch to look busy.**

| what I tried | measured result |
|---|---|
| ① aim his approach at her **deck** so the muscle's climb fires | ⛔ crossing unchanged: `From [250,988] → To [234,989.2]` |
| ② drop `byGangway` from the *"he stands aboard → take his seat"* branch | ⛔ unchanged |
| ③ **hold the embark** while he is in the water beside a walkable-deck vessel, and `WalkAboard` to her deck instead | ⛔ unchanged — ⭐ but a probe showed the branch DOES fire: `water=True standsIn=False walks=1,2,3 side=True sd=0.98 deck=True` |
| ④ tighten the side gate so he stops INSIDE the climb's `StartReachM` 0.6 m (he was parking at **0.97 m**, 0.37 m too far) | ⛔ he swims one step closer and **still** becomes a seated passenger and flies to the seat |

### ⭐ What IS established, and what is left

| | |
|---|---|
| ✅ **kept** | `Embarkation.SideDistance` + the `EmbarkNodes` side gate — the user's DECIDED change, narrow, regression-free (`pc-side-climb` 4/4) |
| ⛔ **reverted** | ①②③ — four lines of hypothesis each, none with a measured effect. ⚠ They change how EVERY man boards EVERY vessel; unproven is not shippable |
| ⭐⭐ **the measured chain, for whoever takes it next** | the hold-branch fires · he reaches 0.96–0.98 m · tightening to 0.3 m did NOT make `TryBeginSideClimb` fire ⇒ 🔒 **proximity is NOT the only thing it wants** — its other conditions (`deck < NoDeck` — *"the BRAIN did not send him aboard"* — and the `rise`/`reach` pair) are where the next measurement belongs |
| ⚠ **and the fixture cannot see any of it** | `pc-side-climb`'s rows pass in all five variants, because *"ends up ABOARD her"* reads the TAG. ⭐ **A row on the crossing's own `To` is the first thing to build** — ⛔ without it this row cannot be worked on honestly |

### ⭐⭐ `2026-12-30` — **and the row I promised cannot be written: the CROSSING IS NOT OBSERVABLE from the checks grammar**

⭐ I said *"a row on the crossing's own `To` is the first thing to build"*. 📐 Measured: `{"on":"field","who":…,"path":"LinkTraversal.To.X","op":"<","value":240}`
is **ACCEPTED by the grammar gate** (it is not refused) and then **FAILS** — while a live probe at the same moment shows `To = [234, 989.2, 0.85]`,
which satisfies it. ⇒ 🔒 **the `field` cue does not resolve a path into a TRANSIENT component** (the crossing lives ~3 s), so it reads as absent and the
row is red whatever the simulation does. ⛔ **That is a fifth vacuous-row shape, and the worst kind: it fails rather than passes, so it would be chased
as a defect.**

| ⇒ what this means for `CE-16039` | |
|---|---|
| ⛔ **it cannot be scenario-proved today** | every row available reads the EMBARK TAG or a POSITION, and both are satisfied by the defect |
| ⭐⭐ **so the next attempt starts with a RAIL, not a scenario** | a unit rail that calls the boarding path and asserts WHERE `StartOverSide` aims — ⭐ that is directly testable, needs no cue, and would have caught all four of my failed attempts in seconds instead of ~20 minutes a run |
| ⚠ **do not take another swing at the behaviour first** | 📌 four attempts, four scenario runs, zero signal — because the fixture could not see the thing being changed |

## ✅ `CE-16039` / `CE-16038` — **DECIDED `2026-12-30` by the user: the water route is swim-to-the-side then the seat crossing; the deck walk is PARKED**

> 🔒 **User, verbatim:** *"regarding the boarding from the water to the seat. i lean to the following: 1. swim to the side, then use the existing seat
> crossing which flies the map like on an invisible ramp directly to his seat. 2. Park the deck walk as a later polish for big ships with walkable
> decks. In real life, boarding from the water is mostly small boats, where the hop is short and looks fine."*

| | |
|---|---|
| ⭐⭐ **①, the accepted route, IS ALREADY BUILT** | `Embarkation.SideDistance` (`Embarkation.cs:631`) measures to the HULL, not the centre, and `EmbarkNodes.cs:193` gates the approach on it ⇒ he swims to the SIDE; the existing seat crossing then carries him to his seat. ⇒ **nothing to build; the row closes** |
| ⭐ **②, the deck walk, is PARKED — not abandoned** | the climb-then-walk clause (`CE-16039` ②→③) was attempted four times and reverted every time; the user's reasoning retires the need: boarding from the water is small boats, where the hop is short and reads fine. ⭐ It returns as polish **for big ships with walkable decks** |
| ⚠ **what this means for `CE-16038`** | the freeboard question (a man onto a 2.13 m deck) is part of the same parked polish — ⛔ it is NOT a live defect to chase |

⭐ **The honest note:** I spent four attempts on ②→③ and reported each failure. The decision that retired it took one sentence of the user's domain
knowledge — ⚠ a reminder to surface a *"is this worth doing at all?"* question earlier, instead of trying harder.

## 🔴 `CE-13359` — **the realism row is RED on the DECK GUNNER: the order's gait reaches ONE of its moves, not all of them** *(ship, `2026-12-30`)*

⭐ The row the user asked for (`usv-harbour-attack` `(R1)`) **works and found a case the live probe missed.** 📐 Measured:

| | |
|---|---|
| ⭐ **West / East Gunner** | ✅ Standing throughout; the row passes for them |
| 🔴 **Deck Gunner** | ⛔ flickers ⇒ `(R1)` FAILS at t 58.75 s |
| 📐 **his journal** | `t 59.42 move action 1 to (1525,822) **(Embark)**` — the ordered dash, carrying the authored `Upright` · then `t 86.39 move action **11** to (1525,816)` and `t 91.22 move action 11 to (1537,813)` — **no source tag, and not the order's gait** · `t 115.98 SetUpWeapon ended: Success` |

⇒ ⭐⭐ **The gait rides the EMBARK move only.** The order makes other moves and they take the default `Tactical`, so the reflex keeps them and he bounds.
⚠ **That is a gap in the design as built, not a one-off** — 🔒 the user's words were *"the order itself contains the parameters of how it should be executed"*,
which means EVERY move the order makes, until its objective is reached.

| ⛔ what I could NOT name, and did not guess | |
|---|---|
| **who issues action 11** | ⛔ `WeaponSystemNodes.DeployWeapon` issues NO move at all; the deck walk (`DeckNodes.cs:254`) and the cabin moves (`CabinNodes.cs:79,143`) all pass `source: MoveSource.Embark`, which would print `(Embark)` — these do not. **Unidentified; the next step is to find it, not to patch around it** |

⭐ **(F7) "the missile boat turns away after the strike" fails at the base too** — pre-existing, not from this change (measured: same FAIL with the row stashed).

### 📐 `CE-13359` — **the Deck Gunner's run-drop-run is REAL, and my `WalkAboard` fix was WRONG (reverted)** *(ship, `2026-12-30`)*

| what I found | |
|---|---|
| ⭐ **who issues the untagged move — ANSWERED** | only `LocomotionMoveTo.Issue` ever calls `NoteMoveSource`, so an untagged journal line is a move that did NOT go through `Issue`. The Deck Gunner's is **`LocomotionMoveTo.WalkAboard`** (`CE-16000`), reached from `EmbarkNodes.cs:169` — *"on her deck … a gun on it is walked to over the deck"* (`CE-19039`). It writes the channel directly, bumps `ActionInstanceId` and notes no source |
| ⛔⛔ **and fixing THAT did not fix the behaviour** | I gave `WalkAboard` the order's gait and had an upright order release the reflex. 📐 Re-measured live with a freshly built runner: he STILL cycles `Crouched/Moving → Prone/Down → Crouched/Moving` through the dash. ⇒ **reverted** — an unproven edit to shared code is exactly what four reverts today were about |
| ⭐⭐ **so the defect is REAL and UNFIXED for him**, while the two quay gunners ARE fixed (Standing throughout, gun reached in 43 s instead of 75) | ⇒ the row stays 🔴 RED and honest. ⛔ Narrowing its `who` to the gunners that pass would be gaming it |
| ⭐ **what the row's RED actually proves** | `UnderFireMove` is PRESENT on him with `Gait: 0` (`Tactical`) ⇒ **something still stamps him with a kept gait during the order**, and it is not the Embark move (gait `Upright`, measured: reflex ABSENT at first) nor the deck walk (never stamps at all). ⭐ THAT is the next thing to find |
| ⚠ **a cue trap worth keeping** | `flicker`'s `over` is a **TRAILING** window, so `after: 62` still saw the t 58.5 missile drop. The row is anchored at **70**. ⭐ And a man at his post who drops as a missile lands is **CORRECT** — the realism claim is only about the man RUNNING TO HIS WEAPON |

### 📐 `CE-13359` — **the real cause found and PARTLY fixed; the row stays RED, and here is exactly why** *(ship, `2026-12-30`)*

| ⭐ the cause, and it is a genuine bug | |
|---|---|
| **`UnderFireMoveSystem.cs:183`** | the branch fires for THREE different things — *"arrived, failed, **another action**"* — and `CE-6595`'s bound-on-arrival fired for all of them ⇒ ⛔ **a man whose move was SUPERSEDED was bounded as if he had arrived** |
| **why it hit the Deck Gunner and not the quay** | his gun is ON the ship, so `SetUpWeapon` hands him to a DECK WALK (`WalkAboard`, `ActionIdMoveAboard` — `EmbarkNodes.cs:169` / `CE-19039`). The reflex let the move go and then dropped him anyway, over and over. ⛔ **No gait on the order could ever have reached it** — the drop came AFTER the release |
| ⭐ **the fix** | `bool arrived = ch.ActiveAction == ActionIdMoveTo && ch.Status == Success;` — which is what `CE-6595`'s own words already said (*"down ON ARRIVAL"*, *"a 13 m formation move ENDED"*) |
| ✅ **measured** | deep in the dash: **before** `Prone/Down ↔ Crouched/Moving` cycling · **after** 16 of 16 samples `Crouched`, `Moving`, **no `Prone` at all**. Rails `UnderFire\|Bound\|Embark` **121/121** on a freshly built TEST project |

| 🔴 **and it is NOT the whole fix — the row still fails** | |
|---|---|
| 📐 **the tell** | the row fails at **exactly its anchor**, every time: anchored 62 ⇒ FAIL t 62 · 70 ⇒ t 70 · 75 ⇒ t 75. ⇒ ⭐⭐ **`after` does not restrict what the cue SEES, only when it is JUDGED**: `flicker`'s track accumulates from the start of the run, so at the anchor its trailing `over` window already holds earlier changes |
| ⇒ **what that proves** | there ARE stance changes in t 65–75, i.e. **he still flickers EARLY in the dash**. ⭐ My probe that showed him steady was at t ≈ 130 — late. ⇒ **the fix cures the late dash, not the early one** |
| ⛔ **what I did NOT do** | push the anchor further until it went green. That would be tuning the test to the defect |

⭐ **Next:** measure t 60–90 directly and find what drops him there; it is a different site from the bound-on-arrival.
⚠ **Also worth knowing:** `(F7) the missile boat turns away` is RED at the base — pre-existing, so this scenario does not gate green either way.

### 📐 `CE-13359` — **the early flicker MEASURED: the reflex is on his EMBARK move, so the authored `Upright` did not reach it** *(ship, `2026-12-30`)*

📐 Sampled every 2 s through the Deck Gunner's dash (`act` = the locomotion channel's `ActiveAction`):

```
Standing   reflex=-        act=0  inst=0  st=Failure      <- before the order
Prone      reflex=Down     act=1  inst=1  st=Running      <- act 1 = ActionIdMoveTo: THE EMBARK MOVE
Crouched   reflex=Moving   act=1  inst=1  st=Running         and THE REFLEX IS ON IT, cycling
Prone      reflex=Down     act=1  inst=1  st=Running
Crouched   reflex=Moving   act=11 inst=2  st=Running      <- act 11 = the deck walk: STEADY (the CE-6595 fix)
Crouched   reflex=Moving   act=11 inst=3  st=Running
```

| ⭐ what it proves | |
|---|---|
| ⭐⭐⭐ **the reflex HAS his Embark move** | `Stamp` only creates `UnderFireMove` for a gait it KEEPS ⇒ **his Embark move was issued `Tactical`, not the authored `Upright`** — unlike the quay gunners, whose reflex measured ABSENT on the same move |
| ⭐⭐ **the deck-walk half is genuinely fixed** | `act 11` is steady Crouched/Moving the whole way ⇒ the bound-on-arrival fix holds |
| ⛔ **so the remaining bug is: the order's gait reaches the quay gunners' Embark move and NOT his** | ⭐ the difference is his PATH — he is already aboard the ship (`EmbarkNodes` `byGangway && StandsIn == ship`, `CE-19039`), the quay gunners are not. ⚠ `TakeSeatFromDeck` (`:248`) rebuilds a fresh `EmbarkParams { VehicleEntity, MaxBoardingRange, Role }` — **carrying no gait** — which is the first place to look |
| ⛔ **NOT yet measured** | which call actually issues his `act 1`, and with what gait. ⭐ The decisive probe is a log of `EmbarkNodeParams.Gait` at `EmbarkNodes.cs:224` for him |

### ✅ `CE-13359` — **COMPLETE: the gangway walk was the missing half, and it was the user's SECOND report all along** *(ship, `2026-12-30`)*

📐 **The last measurement that found it:** his early dash ran on `act 1` = `ActionIdMoveTo`, source `Embark`, **with the reflex ON it**. `EmbarkNodes` has
exactly ONE `Issue` (`:224`, which carries the gait) but calls `DeckNodes` **nine** times ⇒ the move came from **`DeckNodes.GoAboard`** — *going aboard by the
GANGWAY* — which took no gait and so issued `Tactical`, which the reflex keeps.

⇒ 🔒 **That is the user's second report** — *"the guy was running on the board of a ship from the land using the gangway"* — **the same site**. One parameter
serves both cases.

| the three defects, all measured, all fixed | |
|---|---|
| ⭐ **the order's gait did not exist** | `SetUpWeaponParamsJsonDto.Gait` + `EmbarkParamsJsonDto.Gait`; `MoveGait` moved beside `SeatRole` so `Hrot.Core` can see it |
| ⭐ **`CE-6595` bounded a SUPERSEDED move as if it had ARRIVED** | `bool arrived = ActiveAction == MoveTo && Status == Success` — what its own words said |
| ⭐ **the gangway walk took no gait** | `DeckNodes.GoAboard(..., gait)` and `Stand`'s own `p.Gait` |

| ✅ proof | |
|---|---|
| **Deck Gunner, early dash** | before `Prone/Down ↔ Crouched/Moving` cycling · **after `Standing`, reflex ABSENT**, `act 1` → `act 11` → his gun |
| **quay gunners** | Standing throughout; gun reached **t 43 s instead of 75 s** |
| **the row** | ✅ **`(R4)` PASSES** |
| **rails** | `UnderFire\|Bound\|Embark\|Deck` **129/129**; parallel (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) **89/89** |
| ⚠ **the scenario still FAILS overall** | on `(F7) the missile boat turns away` — **pre-existing**, measured red at the base before any of this |

## 📐 `CE-13365` — **CAUSE NAMED: a man who goes OVER THE RAIL is never unseated, so the "aboard" tag survives** *(ship, `2026-12-30`; coordinator steer)*

| | |
|---|---|
| ⭐⭐ **the owner of the tag** | `EmbarkedStateSystem` — its own words: *"listed and not tagged ⇒ `Board`; **tagged and no longer listed by its vehicle ⇒ `Leave`**"*, and only `Embarkation.Leave` (`:855`) removes `IsEmbarkedTag` |
| 🔴 **the cause** | `CarrySystem.cs:251-255` (`CE-16001`, over the rail) does: `repo.RemoveComponent<Aboard>(e); Embarkation.StartOverSide(repo, e, pos, sea);` ⇒ ⛔ it drops the frame-riding component **but never unseats him from the vehicle**. He is still LISTED, so `EmbarkedStateSystem`'s rule never fires and the tag rides with him into the water |
| ⇒ **why `pc-side-climb`'s row is a false PASS** | its *"ends up ABOARD her"* row reads that TAG, which is true of a man 16 m away in the sea |

| ⛔ the fix is NOT a one-liner, and here is the decision it needs | |
|---|---|
| ⚠ **`Embarkation.Disembark` also MOVES him** (`StepOut` ⇒ *"beside the hull"*) and `Leave` writes his position too (`Leave(repo, p, StandAt(...))`) — ⛔ both would fight the over-side crossing, which is already carrying him from the rail into the sea | ⇒ 🔒 **the question is who owns his position while a crossing is playing** |
| ⭐ **my lean** | unseat him from the vehicle's list at the rail and let `EmbarkedStateSystem` do the rest — ⭐ its designed job, no second path (ruling 9) — **but `Leave` must not move a man whose `LinkTraversal` is in flight**: the crossing owns his position until it ends. ⚠ That is a real change to `Leave`, so it gets a rail that red-proves on the old behaviour |
| ⛔ **not built** — I named the cause (the steer's row 1) and stopped at the point where it needs that decision rather than guessing it at the end of a long run | |

### ⚖ `CE-13365` — **the decision is BUILT and red-proved; the scenario shows the fix is PARTIAL** *(ship, `2026-12-30`)*

> 🔒 **User, `2026-12-30`:** *"agreed, the crossing owns his position - build it"*

| ✅ built, and proved | |
|---|---|
| **`Embarkation.Leave`** | while a `LinkTraversal` is in flight it declines the MOVE only — the tag, the capabilities and the turrets are still released, which is the whole point of calling it |
| **`CarrySystem`, over the rail** | now calls `Embarkation.Disembark` as well, so he is UNSEATED: `EmbarkedStateSystem`'s rule (*"tagged and no longer listed ⇒ Leave"*) can finally fire |
| **the rail** | `FrameContactTests.CE13365_AManMidCrossing_IsNotMovedByLeave_ButStillStopsBeingAboard` — ⭐ **RED-PROVED**: with the guard mutated to `false` it FAILS, with it PASSES. Suite **103/103** |

| 🔴 and the scenario says it is NOT the whole fix | |
|---|---|
| ⭐ **a new row pins the tag to his POSITION** — `(C2)`: at the end he is within 6 m of her (`close`, `from`, `m`, `atEnd`) — which is exactly what the steer asked for: *"the aboard row reads a fact that matches his position"* | |
| 🔴 **it FAILS** while the `aboard` row PASSES ⇒ **the false pass is real and still there**: he ends tagged aboard and NOT near her (the steer measured 16 m) | |
| ⇒ **what that means** | my change clears the tag on the **over-the-rail** path (`CarrySystem`, `GoesOverTheRail`). ⛔ `pc-side-climb`'s disembark does NOT go that way — **another route leaves a man untagged-but-listed, or listed-but-away**, and it is unmeasured |
| ⭐ **next** | find which path ends his ride in that scenario — the `crossing` cue (`CE-13366`) can now show the disembark crossing itself, which is the handle the earlier measurement lacked |

⚠ **The `(C2)` row is committed RED on purpose** (R-3130): it states a true realism fact and fails on today's behaviour. ⛔ Removing it would restore the false pass.
⭐ **Cue trap #7, now in `DESIGN_Scenario_Regression` §26's family:** a `close` cue takes **`from`**, not `of` — the gate names it precisely.

### 📐 `CE-13365` — **the remaining half has a NAMED cause: he leaves her by a NAVMESH SHORE LINK, which no `Embarkation` call touches** *(ship, `2026-12-30`)*

📐 **Probed live at t 168 s on `pc-side-climb`** (the run with the approved fix in):

| | |
|---|---|
| **Swimmer Low** | `[234, 989.2, 0.9]` — ⛔ **`IsEmbarkedTag` STILL ON**, `Aboard` gone, no `LinkTraversal` in flight |
| **Low Craft** | `[250, 992, 0]` ⇒ **16.2 m apart** — the steer's 16 m, reproduced exactly |
| ⭐ **and his position IS the crossing's `To`** from the steer's reading (`[234, 989.2]`) | ⇒ the disembark crossing **ran and finished**, and left the tag behind |

| ⭐ the cause, by elimination and by code | |
|---|---|
| `Embarkation.StartOverSide` has **exactly two callers** | `CarrySystem:161` — the BOARDING crossing (water → seat, `CE-16040`) · `CarrySystem:254` — over the rail, **which this change already unseats** |
| ⇒ **neither started this one** | ⭐ an `OverSide` traversal also comes from the NAVMESH: `DotRecastNavmeshProvider.cs:638` — *"a shore link: up out of the water / down into it, the OverSide crossing"* (`CE-3826`), and `ShoreLinks.cs:11` describes exactly this climb |
| 🔒 **so he walks off her by a shore link, and no `Embarkation` code runs at all** — nothing unseats him, so `EmbarkedStateSystem` never sees *"no longer listed"* and the tag rides with him | |

| ⭐ where the fix belongs — a design call, stated not guessed | |
|---|---|
| ⭐ **my lean**: when a crossing ENDS and the man is tagged to a vehicle he is no longer on, unseat him there — one place, every link kind (board, shore, ladder, lift), rather than a second rule per caller (ruling 9) | ⚠ the end-of-crossing step is `CarrySystem`'s (`CE-3737`, *"at its end it is removed and he sits"*) — so the check costs nothing extra |
| ⛔ **not built**: it changes what every crossing means for the tag, and the approved decision covered the rail, not this | ⭐ the `(C2)` row stays RED and now fails for a cause with a name |

## 🔑 `CE-16029` — **a `[DataPolicy(NoPreview)]` component is silently dropped from every scenario save** *(ship, `2026-12-31`; needs a ruling)*

⭐ **Filed as a DECISION, not built**, because the row's own measurement says the fix is a choice between two meanings — ⛔ ship will not pick it silently.

### 📐 The mechanism (measured `2026-12-25`, re-checked `2026-12-31`)
`ScenarioSerializer.Serialize` chooses what to write from **`repo.GetSaveableMask()`**, then asks `FdpAutoSerializer.TryExtract`, which answers from
`_entries` — and **`FdpAutoSerializer.Build()` fills `_entries` from the SNAPSHOT/CLONE set, not the saveable set.** ⇒ a component that is `NoPreview`
and has no `SnapshotViaClone` has **no entry**, `TryExtract` returns null, and the save drops it **without a word**.

| the claim | code | design |
|---|---|---|
| the two sets are crossed | ✅ the row's measurement, `ScenarioSerializer` / `FdpAutoSerializer.Build` | ✅ `CE-3299 D7` |
| ⭐ **a real production component is affected** | ✅ **`PositionGeodetic.cs:11-12`** — `[DataPolicy(NoPreview)]`, **no `SnapshotViaClone`**, and its own comment says *"world state, **recorded and saved**, kept out of the background snapshot"* ⇒ **the code contradicts the declaration** | ✅ same |
| ⛔ **how many components in total are affected** | ⛔ **NOT measured by ship** — a file-level grep (34 hits) conflates tests and unrelated uses. ⚠ Say so rather than imply a count | ⛔ — |

### ⭐⭐ Ship's lean: **make `FdpAutoSerializer.Build()` walk the SAVEABLE set**
⭐ Because **`NoPreview`'s declared meaning is "saved, just not previewed"** — `PositionGeodetic`'s own comment says exactly that. ⇒ the serializer is
wrong, not the declaration; the alternative (redefining `NoPreview` to mean "not saved either") would **silently change what every existing
declaration means**, and `PositionGeodetic` would then be wrong on purpose.
⚠ **What would change the lean:** if the snapshot set is deliberately the narrower one for a reason not in the row — then the fix is to rename the
policy so the declaration stops lying.
⚠ **Blast radius unmeasured** (see the table): the ruling should come with a count, which ship can produce in one pass if asked.

### ✅ One open question in `CE-16029`'s row is now ANSWERED
Its last bullet said this *"does NOT explain `CE-16024` §4b (`ScenarioSaveLoadTests`) — `SimTransform`/`SimVelocity` are both `Default`, so that one is
still unexplained."* ⭐ **It is explained: `CE-16030`, fixed `2026-12-31` — the fixture wrote to `<root>/<id>` while the provider reads
`<root>/scenarios/<id>`.** ⇒ ⛔ the two were never the same defect.

## 🔑 `CE-13394` — **turn the BOUNDED retry back on for a man's move?** *(ship, `2026-12-31`; needs a ruling)*

⭐ **The whole chain is measured** (📄 [design](../../designs/naval/DESIGN_Vehicles_With_Decks.md)): a trooper gets `MoveToLocation (Superior)`, it ends **Failure**
at the first block (`CgfNodes` — *"CE-3458 — fails up, never re-issues itself"*), he falls to **`Idle` for good**, and the navigation layer cannot save him because
its **bounded** retry (`DefaultMaxReplans`, `ReplanTimeBudget`) is gated on `AllowReplan` — **a flag nothing in production sets**.

| | |
|---|---|
| ⭐⭐ **A — set `AllowReplan` on a man's move** (`LocomotionMoveTo`) | **ship's lean, and now an argument, not a preference:** `CE-3458` deliberately removed the UNBOUNDED brain-level retry; the bounded one beneath it was meant to cover the gap and was never switched on. ⛔ It cannot restore CE-3458's every-tick loop — the bound lives in the navigation layer |
| **B — the deck/ramp sites only** | ⛔ **MEASURED AND INSUFFICIENT**: built (`a48ef4fb43`), both `F2` rows still red, `ReplanCount` still **0** ⇒ these men never go through those sites |
| 🔴 **blast radius of A** | **every man's move in the game**, and it revives the frustration watchdog + the door-passage replan for infantry |

### ⛔⛔ MEASURED `2026-12-31` — **ARM A DOES NOT FIX THIS ROW EITHER. Ship's lean is REFUTED.**
📐 The probe (set `allowReplan = true` as the default, build, run both scenarios, revert — one script, tree clean afterwards): **`0 of 2` pass**, both `F2` rows
still red. ⇒ 🔒 **turning the bounded retry on does NOT get the troopers off the craft.**

| ⇒ what that means | |
|---|---|
| ⛔ **the A/B question is MOOT for CE-13394** | neither arm fixes it; the row needs a different cause |
| ⭐ **A may still be right ON ITS OWN MERITS** — the frustration watchdog and the door-passage replan are genuinely inert for infantry without it | ⚠ but that is a separate argument, no longer justified by this row, and ship is **not** pressing it |
| ⭐⭐ **the next hypothesis, unmeasured** | the men report **`FailedBlocked`**, not `FailedUnreachable` ⇒ something *is* in their way rather than the path not existing. ⭐ The next probe should ask **WHAT blocks them** at `(300.x, 697.54)` — the craft's own hull, each other, or the ramp's collision |

⭐ **Ship's honest position: the cause chain is measured and correct — `MoveToLocation` fails up, nobody re-issues, the bounded retry is off — but NONE of that is
sufficient to explain why they cannot get off.** ⛔ Something else blocks them, and ship has not found it.

## 🔑 `CE-13394` — **the seam: how does a man's door path learn a VEHICLE ramp's state?** *(ship, `2026-12-31`; needs a ruling)*

🔒 **CAUSE FOUND AND COMPLETE** (📄 [design](../../designs/naval/DESIGN_Vehicles_With_Decks.md)): the bow ramp is a **DOOR** to a man's navigation, but its open/shut
state lives in **`VehicleOpenings`**, and **`DoorPassageSystem` reads `DoorState` / `FrameDoors`** and falls back to **`def.Initial`** when no door entity exists
(`:126-127`). 📐 **`DoorPassageSystem` never reads `VehicleOpenings`, and NO production file knows both types** — only three test files do.
⇒ the men see the ramp's initial state for ever ⇒ `CannotPass` → `CanReplan` false → `FailBlocked` with no reason. ⭐ The jeep is fine: vehicles cross by `DeckApproach`.

| option | ⭐ ship's lean | risk |
|---|---|---|
| **A — `DoorPassageSystem` asks the opening's owner when the door is a vehicle's** | — | 🔴 touches **the door path EVERY man uses**, including every building door |
| ⭐⭐ **B — `VehicleOpeningsSystem` publishes the ramp as a `DoorState` the one door path already reads** | ⭐ **LEAN**: additive, ⛔ changes nothing for existing doors, and it makes the vehicle ramp honour the seam that already exists instead of teaching the door path a second source | the ramp gains a `DoorState` entity — ⚠ it must be ONE state, not a mirrored copy, or it is ruling 9 all over again |
| ⛔ **C — mirror `VehicleOpenings` into `DoorState` each tick** | ⛔ **rejected**: two owners for one fact, exactly what ruling 9 forbids | — |

⚠ **What would change the lean:** if a vehicle ramp must answer to its owner for permission (a locked ramp, a crew that refuses), **A** is the honest shape and **B**
cannot express it. ⛔ Ship has not measured whether any such case exists.
⏳ **After the ruling:** the build, a rail red-proving a man crossing a DOWN ramp, the parallel checks, and both scenarios' `F2` rows.
