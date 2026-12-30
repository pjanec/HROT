<!--STATUS
state: LIVE
updated: 2026-12-29 (§6 an armoured hull keeps its armour's share of a contact's harm, CE-3917)
build-state: BUILT (2026-12-23; §5 the as-built)
current-answer: §7 the put-back never uses an old place (CE-18118) · §1 the rule table · §2 the diagrams · §3 tasks · §4 the scenarios · §5 AS BUILT
stale-below: nothing
related-designs:
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — §21.6g OWNS where the vehicles of an incident wait and stand (CE-13370)
  - ../../blueprints/Architect_Question_93_Sumo_Traffic_Node.md — §14 OWNS handing a vehicle to SUMO and back
  - ../city-life/DESIGN_Living_City_Everyday_Calls.md — §9 the traffic accident: OWNS the staged crash, the small incident and the closed lane
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.10a OWNS a MOVING BUILDING against a vehicle and a man (built: it stops; men pushed out or crushed); §7.10b is this design's seed — this design generalises its put-back to every ground vehicle
  - DESIGN_Checkpoint_And_Ramming.md — RM-1 OWNS a vehicle against a PERSON (VehicleImpactSystem: strike, run-over); RM-2 `RamTarget` is what drives a hull into another on purpose
  - ../../DESIGN_Vehicle_Breaching.md — OWNS a hull against a BARRIER (`contact-breach.json`, `ContactBreach`, the dozer's `BladeCut`); this design adds the vehicle columns to ITS table
  - ../vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — OWNS how a vehicle was destroyed (`DestructionKind`); this design adds `Crushed`
-->
# Vehicle against vehicle — stop, crush, push *(no physics engine)*

🔒 User `2026-12-23`: *"vehicles impenetrable … they should basically stop, as we are not using any advanced physics"* · *"if the vehicle is a tank … the other vehicle, a personal car or
something small … the tank would simply go over the small vehicle, making it flat … is not stopped, is not damaged"* · *"If the vehicle is bulldozer … ramming into some other vehicle which
is of lighter category … the small one should be moved out of the way"* · *"if that can be done using the rules you described, then it's approved"* · *"write a design first, break it
down to tracked items, create testing scenarios, and only then … implementing"*.

## INVENTORY *(`2026-12-23`)*

| query | found |
|---|---|
| grep `collision\|Collide\|crush\|ram` over `Fdp.Toolkits` | `VehicleImpactSystem` (a hull against a PERSON: strike, run-over ≥ 3.5 t), `ContactBreach` (a hull against a BARRIER), `RamOrder` / `RamTarget`, `BladeCut`; ⛔ nothing for a hull against a HULL |
| `HullClearance.StepBarrier` | reads the terrain only — ⛔ a vehicle that fails to steer round another drives THROUGH it |
| `contact-breach.json` rows | `bulldozer` (blade, DIS 1.1.*.3.22, tracked, ≥ 20 t) · `tank` (tracked, ≥ 40 t) · `ifv` (tracked, ≥ 15 t) · `ramming-car` · `panicked-animal` — ⭐ the ONE "who breaks what by contact" classification |
| `DestructionKind` (on `Health`, decided by the Health owner on the killing hit, replicated) | None · KnockedOut · BurntOut · Catastrophic |
| `FrameContacts` (CE-3610, §7.10a) | the put-back after every mover, the hull from the TKB (`EntityFootprint.HullDimensions`), SUMO cars passed over |
| the catalogue's masses | wheeled 0.2–2.4 t (motorcycle, pickup 2.1 t, HMMWV); every armoured / engineering hull ≥ 17.5 t (Bradley 27 t, T-72 41 t, D9 dozer 49 t, Abrams 61 t) |
| `search_graph` Class `.*([Cc]ollision\|[Cc]ollide\|[Oo]verlap\|[Pp]enetrat\|[Cc]rush).*` (`2026-12-23`, total 20, `has_more: false`) | `PhysicsCollider` (a bounding circle for RAY hits, `RaycastSolverSystem`), `ColliderIndex` / `ColliderOcclusion` (line of sight), `TerrainPenetration` (rounds), `CollisionSystem` (an FDP example only), editor name-collision guards — ⛔ nothing resolves a BODY against a body; Bepu (`Fdp.Toolkits.Spatial.Bepu`) indexes terrain only. ⚠ coverage could not be checked (`check_index_coverage` is not in the CLI) |

## 1. The rule — ONE table, the breaching table's rows

A contact is a hull that MOVED INTO another HROT vehicle's TKB hull this tick (never one already overlapping, never a SUMO car, never its own cargo). The MOVER's row in
`contact-breach.json` (the same row it breaks barriers by) decides, from two new columns:

| the mover's row | `crushVehicleMaxKg` | `pushVehicleMaxKg` | meets a vehicle of mass m | outcome |
|---|---|---|---|---|
| `tank`, `ifv` | 3 500 | — | wheeled, m ≤ 3.5 t | ⭐ **CRUSH**: the mover is NOT put back and NOT hurt; the car is destroyed (`DestructionKind.Crushed`, its crew killed by the existing rule) and left as a flat hulk that blocks nothing |
| `bulldozer` | — | 25 000 | m ≤ 25 t | ⭐ **PUSH**: the car is moved by the blade's displacement this tick, hurt by the closing speed once per contact; ⛔ when its new place meets anything (a wall, a vehicle, a building, a frame) the push stalls: BOTH are put back |
| any other (a car, a truck, a frame), or m over the limit | — | — | anything | **STOP**: the mover is put back; BOTH hurt once per contact by `FrameContacts.HarmFraction` (closing speed × the masses) × the struck face's `ArmourShare` (CE-3917, §6) |

⛔ What is NOT modelled (kinematic, never forces): a pushed car never turns or tips; one level of push (a pushed car meeting a car stalls the push); no piles. A crushed hulk is
FLAT: nothing meets it again. A destroyed vehicle of any other kind is a hulk that still stops whoever drives into it.

## 2. Diagrams

```mermaid
classDiagram
  class FrameContacts { <<existing, generalised: HullContacts>> HoldAgainstVehicles → the movers are every HROT hull that moved · PushOutBodies · Remember }
  class ContactRules { <<NEW, data>> crushVehicleMaxKg · pushVehicleMaxKg per contact-breach.json row }
  class ContactBreach { <<existing>> the row of a hull (RowOf) }
  class EntityFootprint { <<existing>> HullDimensions — the TKB's }
  class DestructionKinds { <<existing>> + Crushed (a lethal hit with HitEffect.Crush) }
  class HealthApplicationSystem { <<existing>> decides the kind on the killing hit }
  class EmbarkedStateSystem { <<existing>> kills the crew of a destroyed vehicle }
  FrameContacts ..> ContactRules : which outcome
  ContactRules ..> ContactBreach : the mover's row
  FrameContacts ..> EntityFootprint
  FrameContacts ..> HealthApplicationSystem : DamageAssessedEvent (egress to the owner)
  HealthApplicationSystem ..> DestructionKinds
```
*What it shows that prose hid: there is no new classification — the hull's breaching row already says it is a tank or a dozer; and no new damage path — a crushed car dies through
the same event a shell uses, its kind decided by its Health owner.*

```mermaid
sequenceDiagram
  participant M as the movers (CarKinematicsSystem, naval, TrackMotionSystem …)
  participant K as HullContacts (CarrySystem ⓪, the Muscle)
  participant H as Health owner (brain)
  M->>M: every hull moves
  K->>K: hull A moved INTO hull B (TKB boxes), B is HROT's, not A's cargo
  alt A crushes B (A's row, B wheeled ≤ crushVehicleMaxKg)
    K->>H: B: lethal, HitEffect.Crush — Destruction = Crushed, its crew killed
    K->>K: A keeps its place, B is flat from now on (met by nobody)
  else A pushes B (A's row, B ≤ pushVehicleMaxKg)
    K->>K: B moved by A's displacement, B's new hull meets anything? then A and B both put back (stall)
    K->>H: B hurt by the closing speed, once per contact
  else stop
    K->>K: A put back (it stops)
    K->>H: both hurt once per contact
  end
```

```mermaid
graph TD
  SP[SimHostCoreLogicPack - the Muscle: CarKinematicsSystem, naval, TrackMotionSystem] --> CS[CarrySystem - Interactions, every host; acts only on owned positions]
  CS --> HC[HullContacts ⓪ - before any rider is placed]
  HC --> EV[DamageAssessedEvent]
  EV --> EG[DamageAssessedEgressTranslator - every node]
  EG --> HA[HealthApplicationSystem on the Health owner]
```
*What it shows: the contact runs where the positions are owned (the Muscle) and the damage is applied where Health is owned (the brain) — the run-over's path, nothing new on the
wire.*

## 3. Tasks *(terrain's block)*

| id | task | success conditions |
|---|---|---|
| **CE-5077** | the scenarios FIRST (§4), committed red for the right reason | three scenarios load and fail only on their contact rows |
| **CE-5078** | VC-1 — `FrameContacts` generalised: the movers are every HROT hull (ground and water vehicles and frames), the obstacles every HROT vehicle; STOP is the default | ① a car driven into a parked truck stops at its bumper, both hurt; ② two cars meeting head-on both stop; ③ a SUMO car is passed through (unchanged); ④ 0 B per steady frame |
| **CE-5079** | VC-2 — the rule columns in `contact-breach.json` + CRUSH: `HitEffect.Crush`, `DestructionKind.Crushed`, a crushed hulk met by nobody | ① a tank rammed through a pickup keeps its speed and its health; the pickup is destroyed, `Crushed`, its crew killed; ② a car driven into the crushed hulk is not stopped by it; ③ a tank meeting a truck over 3.5 t stops |
| **CE-5080** | VC-3 — PUSH | ① a dozer rams a parked car: the car moves ahead of the blade, never inside it; ② the car pushed against a wall stalls the push: both stop; ③ the car is hurt, the dozer is not |
| **CE-5081** | VC-4 — a NOTE to unreal-ig: draw `DestructionKind.Crushed` flat (or a ground mark) | the note, the kind on the wire |

## 4. Feature scenarios *(bt-range, light; `scripts/scenario-regression.sh`)*

| scenario | what | rows (R realism, F feature) |
|---|---|---|
| **vv-tank-crushes-car** | a T-72 `RamTarget`s a parked pickup with a driver in it, at 6 m/s | F the pickup destroyed, `Health.Destruction` Crushed · F its driver killed · R the tank's health untouched · R the tank never stops before the far point (`still` cue) · F the tank reaches the far point |
| **vv-dozer-pushes-car** | a D9 `RamTarget`s a parked pickup in open ground | F the pickup moved ≥ 5 m north · R the pickup never inside the dozer's hull (centres never closer than their half lengths) · R the dozer's health untouched · F the pickup hurt |
| **vv-car-rams-truck** | a pickup `RamTarget`s a parked HMMWV-cabin truck | F both hurt · R the pickup never inside the truck (centres never closer than their half lengths) · R the pickup stops at the truck (`still` after the contact) |

## 5. AS BUILT *(terrain, `2026-12-23`)*

| piece | as built |
|---|---|
| the pass | `FrameContacts.HoldVehicles`, called by `CarrySystem` ⓪ right after the frames' hold, on every host, acting only where it owns the mover's position. A hull's "where it stood" is remembered after the carry (`Remember`), so a ride on a deck is never a move into anything |
| the rule | `FrameContacts.Decide(table, …)` — pure, the mover's row by `ContactBreachTable.For(tracked, mass, dis, ramming)`; mass from the TKB (`VehicleImpactSystem.MassOf`); ⛔ an unknown mass is never crushed or pushed |
| STOP | the mover's `SimTransform` put back, `SimVelocity` and `VehicleState.Speed` zeroed; both hurt once per contact (an ORDERED pair key: a head-on pair, decided by both movers, is hurt once) |
| CRUSH | a lethal `HitEffect.Crush` (appended = 7, rides `EntityHitDamage.EffectKind`); `HealthApplicationSystem` on the Health owner marks the killed VEHICLE `DestructionKind.Crushed` (appended = 4, rides `EntityDamage.Destruction`); `FrameContacts.Flat` ⇒ a crushed hulk is gathered by no contact again; HROT's 3-D view draws it at a quarter height (`VehicleLook.Flattened`, `EntityBodyLayer3D`); the IG: NOTE CE-5081 |
| PUSH | the pushed hull moved by the blade's displacement, and on (≤ 1 m) until clear of the blade; a stall (both stand) when its new front meets another hull, a wall (`SegmentBlocked` at 1 m) or a frame, or when another node owns its position |
| SUMO | ⛔ its own cars (`TrafficCar`) AND an HROT car while SUMO drives it (`FrameContacts.SumoDrives`: intent or kinematics in `Traffic` mode — the same test as `TrafficBodies.HandedToSumo`) are passed over: SUMO moves them and brakes them for the HROT bodies it is told of. 📐 Found by `va-dozer-breach-wall`: putting a SUMO-driven car back fought SUMO's positions and it never passed the cut |
| found while building | ⚠ a hull sent to a PLACE (`RamTarget` at a point) steers round a parked car — the avoidance gives way to vehicles; a tank crushes a car it RAMS (or one its driver runs into). Left as it is: steering round a car is realistic for an order to go somewhere |
| rails | `FrameContactTests`: `CE5079_TheRule_…` (crush / push / stop by row) · `CE5078_ACarDrivenIntoAnother_…` (put back, hurt once, a spawned overlap never freezes) — each red-proved |
| scenarios | `vv-tank-crushes-car` (the tank drives onto the pickup: centre 148, a stop holds it at about 144) · `vv-dozer-pushes-car` · `vv-car-rams-truck` — all pass; ⛔ each fails with the pass switched off |


## 6. An armoured hull keeps only its armour's share of a contact's harm *(backend, `2026-12-29`; CE-3917; build-state: BUILT)*

📌 Found by behaviors in `ua-hill-attack`: two T-72s driven through each other at ~9 m/s closing each lost 82 % of their health (2500 → 454) and the Hit fired their smoke.
⛔ The mass law alone gave a 41 t tank a car's share at the same closing speed.

| | rule |
|---|---|
| the share | `FrameContacts.ArmourShare(mm) = 1 / (1 + mm / 100)` — 0 mm (a car, a truck, a frame) keeps it all; 500 mm keeps 1/6 |
| which armour | the face the OTHER hull came from (`ArmorModel.FacingOf`, kinetic) — a nose-first bump meets the front, a T-bone the side |
| where | inside `FrameContacts.Hit`, so every hull-to-hull harm (the head-on stop, the dozer's push) takes it; a person struck by a vehicle (`VehicleImpactSystem`) is unchanged |
| rail | `FrameContactTests.CE3917_AnArmouredHull_KeepsOnlyItsArmoursShareOfAContactsHarm` (red-proved: the share removed ⇒ both equal) |

Rejected: a floor speed for armoured hulls — a step at one speed is not physical and would still let a fast ram cost 100 %; the struck face's armour scales
smoothly and reuses the one armour model.

## AS BUILT — CE-13364: who is hurt aboard *(drone, `2026-12-30`)*

⭐ A hull-to-hull contact now publishes `HitEffect.Collision` (it was `Kinetic`), and EVERYONE aboard loses the same SHARE of health as the hull (`EmbarkedStateSystem.CrashOccupants`). ⛔ Before,
the bullet's rule applied: one man, 30 % of the time, the hull's absolute points. 📐 At 6 m/s closing a driver was untouched or dead. The contact is also a sound of its own, `SoundSourceClass.Crash`,
heard 200 m. 📄 [Everyday Calls §9](../city-life/DESIGN_Living_City_Everyday_Calls.md).

## 7. The put-back never uses an old place *(aero, `2026-12-30`, CE-18118; build-state: BUILT)*

📐 `lc-showcase-square` and `ir-incident-medics`: an ambulance called in from the rendezvous jumped 425 m to the street by the hospital, and it and its neighbour died.

| | |
|---|---|
| cause | `FrameContacts` keeps every hull's place of the last tick, and passes over a hull SUMO drives (CE-5078). So the ambulance's kept place stayed where it had ENTERED the traffic. Called in, it was ours again, touched its neighbour, was "put back" there, and the 425 m of that one tick counted as the closing speed. ⛔ SUMO had no part in it |
| why not every call-in | it needs a neighbour it touches: `ir-dispatch` has none |
| fix | the kept place carries the tick it was kept in; an older one is not believed. The first tick after a gap has no contact, the next is ordinary. ⭐ It holds for any gap: a vehicle unloaded from an aircraft too |
| rail | `CE18118_ACarGivenBackByTheTraffic_IsNeverPutBackToWhereItEnteredIt` |
