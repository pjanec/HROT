<!--STATUS
state: LIVE
updated: 2026-12-22
build-state: BUILT 2026-12-22 (ship; as built in §11e / §11f) · APPROVED 2026-12-22 (FA-1…FA-12, revised by FA-13…FA-16 §10; CE-3756 → B, 12 seats); the review was stopped by safeguards
current-answer: ⭐ §11 how it is built (ship, 2026-12-22; §11e the rules, §11f what the scenarios found) · §10 the user's revisions (OVERRIDE §2–§9) · the whole file — §2 what exists and what is missing · §3 decisions · §4 classes · §5 sequences · §6 who runs what · §7 the boat duel · §8 scenarios (regression set) · §9 tasks
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Gangway.md — OWNS the narrow ramp at a ship's side: men from a quay onto a deck, to a place, a seat or a gun aboard (DESIGN, 2026-12-25)
  - DESIGN_Vehicles_With_Decks.md — OWNS a vehicle's deck / saloon (D-1…D-5), the merged shell (§5f, CE-3750), windows and holes (CE-3754 / CE-3755), seats at their places and stand / sit (CE-3758 / CE-3759), the planned bus scenarios this design extends
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 OWNS moving buildings: the frame, `Aboard`, the carry, walking inside and the per-template navmesh (§7.4b, `pathsAboard`)
  - DESIGN_Water_And_Boats.md — the boat types (§9a: the Swift's two gun stations), the naval motion (§9b), swimming (§9c)
  - DESIGN_Small_Boat_Raids.md — SR-10 / SR-11 (the firing pass, afloat under fire) and the Assault RHIB (SR-2) — the enemy boat here
  - ../../DESIGN_Peek_And_Fire.md — §10.7 cover; Moving Rooms §7.12 "cover inside a moving platform is a last resort" (on a boat at sea there is no other)
-->
# Fighting aboard — a moving bus and a gunboat's deck: board, ride, walk, man the guns, fire out, get hit, and a boat duel

🔒 **User, `2026-12-22`:** *"do we have some scenarios using those moving buildings? like a city bus with indoor building, with the walls/floor/roof and
windows merged with bus hull, and with doors, to demonstrate the soldiers can get on a bus and ride there and shoot from inside and get hit from outside
all that on a moving bus?"* · *"pls write a design for such a scenarios. i will also need similar scenario for people moving on board of a ship - like the
gun boat with two machine guns we already have as a model in unreal; i would like few soldiers to be moving on the ship (the ship having its own navmesh
so the people can navigate) - a pretty simple movable building that allows the people walking on the top board; pls find what is missing for that; being
able to take the gunner seats and fire from the board machine guns (2 independent ones) as well as walking on the board and firing their own weapons to an
enemy ship/speed boat with machine guns; also some boat maneuvering behavior for such a ship duel"*

## 1. INVENTORY *(queries run `2026-12-22`)*

| query | found |
|---|---|
| `ls assets/buildings` (frame templates) | `lcm-well` (attached to the LCM), `c130-hold` (the C-130), `frame-platform` (rails), **`bus-saloon`** and `box-truck-cargo` (drafted, attached to NOTHING — CE-3756 waits on the seat decision) · ⛔ **no Swift / gunboat deck** |
| grep `DeckLayoutDto` in the catalogue | only the C-130 (`NedTkbCatalog.cs:2145`) and the LCM (`:2519`) |
| the Swift (`NedTkbCatalog.cs:2428-2456`) | a carrier: seat 0 driver, seat 1 the tub gunner (standing, 3.82 m up), seat 2 the aft gunner (facing aft); seat 3 the tub's .50 station (operated by 1, yaw ±150° from the bow), seat 4 the aft .50 (operated by 2, 30°…330°) — ✅ **two independent gun stations, each its own gunner**; no troop seats, no deck |
| moving-building readers (Moving Rooms §7.1b) | ✅ sight and fire tested against each frame in its own axes; ✅ `Aboard` set by the rider's own step (§7.2b); ✅ the carry (§7.3a) |
| the navmesh per template (§7.4b) | ✅ BUILT: a template that opts in (`pathsAboard: true`) gets its own mesh; men only; paths re-posed each tick. ⏳ not yet proven end to end: a man WALKING a path while the frame turns |
| scenarios | ✅ `nv-well-firefight` PASS (men standing in a MOORED LCM fire out, the enemy fires in) · `nv-deck-ride` (standing men ride a moving LCM) · `nv-boat-under-fire` (hull hits count on the craft) · ⛔ **no bus scenario exists**; the planned ones (Vehicles_With_Decks §5: `bus-ride`, `bus-window-shot`, `bus-stand-and-sit`, `bus-under-fire`) are unbuilt |
| a seat taken from standing (CE-3759 stand / sit) | ⛔ planned (backend), not built |
| a man taking an empty gunner seat (grep `ReplaceGunner`, `ManTheGun`, `TakeOverStation`) | ⛔ none |
| a boat-against-boat fighting behaviour | ⛔ none (Small_Boat_Raids SR-10 / SR-11 are boat-against-SHORE, planned) |
| boat paths | ✅ terrain's CE-13126…CE-13130 (the `nav-*` scenarios pass) |
| an armed enemy boat | the Swift itself; the Assault RHIB (bow MG, CE-13118) planned, not built |

## 2. What exists and what is missing

| the user's need | today | missing |
|---|---|---|
| **bus**: the interior merged with the hull, windows, doors | the `bus-saloon` template drafted (floor 0.35 m, windows both sides, two kerb-side doors, every piece merged) | ⚠ attaching it to the bus (CE-3756) — **blocked on the seat decision** (DECISIONS_Backend CE-3756, lean A: capacity 12 → 32); windows (CE-3754), holes (CE-3755), doors as openings (CE-3757), seats at their places (CE-3758), stand / sit (CE-3759) |
| board, ride, fire out, get hit **while moving** | proven only on a MOORED craft (`nv-well-firefight`) | a scenario on a moving vehicle; the passengers' reaction (CE-3761, behaviors) |
| **gunboat**: soldiers walk the top deck, on its own navmesh | the deck rules and the per-template navmesh exist (frames, `Aboard`, `pathsAboard`) | ⛔ **a `swift-deck` template** + `DeckLayoutDto` on the Swift (the deck, side decks, the aft deck, the pilot house as a solid with a door, low gunwales; merged — the model draws them) |
| take the gunner seats, two independent MGs | ✅ the two stations exist, each operated by its seat | ⛔ **a man on deck taking an EMPTY gunner seat** (stand / sit CE-3759 for a gunner seat) + ⛔ **the behaviour** that sends him (the gunner is down, or "man the guns") |
| walk the deck and fire own weapons at an enemy boat | firing from a frame is proven (moored) | ⚠ measure: a rider's own aim while the deck moves (his world velocity is the boat's — the moving-shooter penalty should apply, as realistic); a moving boat as the target (lead) |
| a boat duel | boat motion and paths ✅ | ⛔ **a boat-versus-boat fighting behaviour** (§7) and an enemy armed boat (the RHIB, or a second Swift) |

## 3. Decisions *(✅ approved by the user `2026-12-22`)*

| # | decision | why | rejected |
|---|---|---|---|
| **FA-1** | the **bus** keeps its planned design (Vehicles_With_Decks D-1…D-5) — this design adds ONE scenario on a MOVING bus and its rows (§8 B5) | everything else is already designed | a second bus design |
| **FA-2** | ⭐ the bus waits on **CE-3756 decided A** (the seat list 12 → 32 — wire + recording, the F4 precedent) | backend's lean; a bus of standing soldiers is unrealistic; a second seat list breaks ruling 9 | B (12 seated, the rest stand) · C (two seat lists) |
| **FA-3** | a **`swift-deck` template** — ⭐ deliberately SIMPLE: the foredeck, two side decks, the aft deck as walkables; the pilot house a solid box with one door; gunwales 0.6 m; the tub reached only by its gunner seat (no ladder link); every piece merged (the IG's model draws it); `pathsAboard: true` | the user: "a pretty simple movable building that allows the people walking on the top board" | modelling the cabin interior · a ladder to the tub |
| **FA-4** | the Swift carries **up to 6 riders standing** (`Aboard`, no seats needed — CE-3748's riding rule) besides its crew of 3 | riders on a deck stand; no seat-capacity change | troop seats on a patrol boat |
| **FA-5** | ⭐ **taking a gun seat = CE-3759's "sit down" applied to a GUNNER seat whose occupant is gone**: a man aboard walks to the seat's place on the deck and takes it; the station's `OperatedBy` then works as today | one seat mechanism (ruling 9) | a special "gun takeover" teleport |
| **FA-6** | ⭐ **the behaviour `ManTheGuns`** (behaviors): a unit aboard a vehicle whose gunner seat is EMPTY (gunner down, or none at the start) sends its nearest able man to it; also an explicit order "man the guns" | the drill every crew has (the next man takes the gun) | only scripted seat assignments |
| **FA-7** | the **two MGs fight independently**: each gunner picks his own target inside his mount's arc (the existing per-station targeting); one target bearing ahead and one astern ⇒ each gun takes its own | the mounts' arcs already differ (§9a) | one fire controller for both |
| **FA-8** | **riders on deck fire their own weapons** as men in the open: their perception and fire are their own; their shots pay the moving-shooter penalty from the boat's speed; behind the gunwale crouched or prone they are covered (the deck is their only cover — Moving Rooms §7.12's last resort applies at sea by definition) | realism; no new fire rule | a "passenger fire" special case |
| **FA-9** | ⭐ **a boat duel behaviour** — §7 | doctrine of small-craft surface action | — |
| **FA-10** | the enemy boat: ⭐ **a second Swift** for v1 (it exists, two MGs), the Assault RHIB (CE-13118) when built | no wait on another type | waiting for the RHIB |
| **FA-11** | **a man hit or blown off the deck** goes into the water and SWIMS (NV-1, built) — no new rule | built | — |
| **FA-12** | the scenarios are written FIRST (R-4277), and the deck-walk scenario proves §7.4b's open item (a man walking a path while the frame turns) | the per-template navmesh's ⏳ | — |

## 4. Classes

```mermaid
classDiagram
  class Swift { <<existing type>> seats 0 driver, 1 and 2 gunners, stations 3 and 4 the MGs }
  class SwiftDeck { <<NEW template swift-deck>> decks, pilot house, gunwales, merged, pathsAboard }
  class DeckLayoutDto { <<existing>> attaches a template to a type }
  class FramedBuilding { <<existing>> the deck on the moving boat }
  class Aboard { <<existing>> riders on the deck }
  class FrameNavmesh { <<existing 7.4b>> the deck's own mesh }
  class SitDown { <<CE-3759 planned>> a free seat taken from standing }
  class ManTheGuns { <<NEW behaviour>> an empty gunner seat gets the nearest man }
  class StationTargeting { <<existing>> each gun station its own target in its arc }
  class BoatDuel { <<NEW behaviour>> range band, beam on, jink, disengage }
  class NavalMotionModel { <<existing>> + paths }
  class BusSaloon { <<drafted template>> attached by CE-3756 }
  class PassengerReaction { <<CE-3761 behaviors>> drop, break for the door, board through a door }
  Swift --> DeckLayoutDto
  DeckLayoutDto --> SwiftDeck
  Swift --> FramedBuilding
  FramedBuilding --> FrameNavmesh
  Aboard --> FramedBuilding
  ManTheGuns --> SitDown
  ManTheGuns --> FrameNavmesh : walks to the seat
  SitDown --> Swift : a gunner seat
  Swift --> StationTargeting
  BoatDuel --> NavalMotionModel
  BoatDuel ..> StationTargeting : keeps both arcs bearing
  BusSaloon ..> DeckLayoutDto : the bus type
  PassengerReaction --> Aboard
```

*What the picture shows that prose hid:* the gunboat needs one template, one seat step (already planned for the bus) and two behaviours; the guns, the
deck rules, the deck's navmesh, the hull hits and swimming all exist. The bus and the boat share every new piece except the duel.

## 5. Sequences

### 5a. A gunner falls, a man on deck takes the gun

```mermaid
sequenceDiagram
  participant G as aft gunner - seat 2
  participant U as the boat's unit - ManTheGuns
  participant M as a rider on deck
  participant N as the deck navmesh
  participant S as seat 2 - SitDown
  G-->>U: down - seat 2 empty
  U->>M: nearest able man - take the aft gun
  M->>N: path to seat 2's place, on the moving deck
  M->>S: sit down - a free gunner seat
  S-->>M: seated - he operates station 4
  M->>M: picks his own target in 30 to 330 deg
```

### 5b. The duel

```mermaid
sequenceDiagram
  participant A as Swift A - BoatDuel
  participant B as enemy boat
  participant G as A's two gunners
  participant R as A's riders on deck
  A->>A: enemy seen at 1400 m - close to the band 600 to 900 m
  A->>A: turn beam-on - both arcs bear
  G->>B: both guns fire, each its own target
  R->>B: rifles from the deck, crouched behind the gunwale
  B-->>A: rounds hit A
  A->>A: jink - change course and speed every 20 to 40 s
  A->>A: enemy disabled - close to 300 m to finish
  A->>A: or own damage high - turn away at full speed, aft gun covering
```

## 6. Who runs what

```mermaid
graph TD
  subgraph CGF["CGF brain node"]
    BD["BoatDuel - the boat's driver brain"]
    MG["ManTheGuns - the boat's unit"]
    GN["gunners: station targeting"]
    RD["riders: their own perception and fire"]
  end
  subgraph SIM["SimHost"]
    NM["NavalMotionModel + paths"]
    CR["the carry + the deck navmesh walk"]
    ST["seats and stations"]
  end
  BD --> NM
  MG --> CR
  MG --> ST
  GN --> ST
  RD --> CR
```

*Caption:* nothing new is scheduled — the two behaviours run in the existing brains; the deck walk, the seats and the boat's motion are the existing
SimHost systems.

## 7. The boat duel — how small craft fight each other *(FA-9; ⭐ lean, doctrine of small-craft surface action)*

| rule | what the boat does | why |
|---|---|---|
| **range band** | close to, and hold, the band where its guns are effective and the enemy's no better: for two .50-armed boats ~600–900 m | inside ~300 m everyone hits everyone; beyond ~1200 m a .50 from a moving boat hits nothing |
| **beam on** | steer so the enemy stays where BOTH mounts bear — for the Swift the beam (90° ± 60° off the bow: the tub ±150° from the bow, the aft gun 30°–330°); a type's arcs decide its own best bearing | bring every gun to bear (the "broadside") |
| **never stop, jink** | keep at least half speed; under fire change course 20–40° and speed every 20–40 s (seeded per boat) | a moving, turning boat is a hard target |
| **use the enemy's blind arc** | against a boat whose gun bears only forward (the RHIB's bow MG), stay on its quarter (abaft its beam) | its gun cannot bear there |
| **finish** | the enemy stopped or silent for 15 s ⇒ close to ~300 m and keep firing until it is destroyed or surrenders | — |
| **disengage** | own health < 40 % or both guns out of ammunition or unmanned ⇒ turn away at full speed, the aft gun covering, open the range past 1500 m | survive |
| **with riders** | riders crouch behind the gunwale; they fire when the boat is beam-on (the mounts' arcs, not the pilot house, between them and the enemy) | the deck is their only cover |

Muscle side: nothing new — the behaviour issues move points (the naval paths) and speeds; the turns, the speed limits and the hull's turning circle are
`NavalMotionModel`'s. ⚠ Outcome rows (who wins) are bands, never blocking (R-3130); the realism rows (never stopped under fire, beam-on share) are strict.

## 8. Scenarios — the regression set *(R = realism, strict; F = feature; O = outcome band; ⚠ = a cue to add — Moving Rooms CE-3612's frame cue among them)*

### 8a. The bus *(`scenarios/demos/vehicles/bus-*`; the four of Vehicles_With_Decks §5 + one)*

| # | scenario | pass conditions |
|---|---|---|
| B1 | `bus-ride` (planned) | 20 seated + 6 standing ride 1 km: F all `near` the bus at the end · R `never` a standing man more than 3 m from the bus |
| B2 | `bus-window-shot` (planned) | a rifleman fires at a parked bus: F a pane shattered (⚠ a pane cue) before 30 s |
| B3 | `bus-stand-and-sit` (planned) | 4 seated men stand, walk out of the door and away: F all `near` a point 10 m off before 60 s · R `never` through a wall (⚠ the frame-solid cue) |
| B4 | `bus-under-fire` (planned, behaviors' reaction rows) | the passengers react: drop to the floor, break for the door |
| **B5** | ⭐ **`bus-firefight-moving`** (NEW) — a Blue squad waits at a stop; the bus pulls in, the squad boards through the doors, the bus drives off at 10 m/s; a Red team ambushes from the roadside 150 m on | F every Blue man boards (`embark` / ⚠ `aboard`) before the bus leaves · R `never` a man passes a wall (only the doors) · F Blue men fire (`shot`) while the bus moves > 5 m/s · F a Red round hits the bus (its `Health` falls) while it moves · F a pane shattered · F a Blue man hit through a window (the round crossed a pane, not the hull) · R `never` a Blue man outside the bus while it moves · O the bus drives through or stops — a band |

### 8b. The gunboat *(`scenarios/demos/naval/gb-*`, the `coast` terrain)*

| # | scenario | pass conditions |
|---|---|---|
| **G1** | `gb-deck-walk` — a Swift at 8 m/s turning 90°; three riders walk from the foredeck to the aft deck | F all three `near` the aft-deck point in the frame (⚠ CE-3612's frame cue) before 40 s · R `never` off the deck (z under the deck or in the water) · R `never` through the pilot house |
| **G2** | `gb-man-the-guns` — a Swift with its two gunner seats EMPTY and four riders on deck, an enemy boat 800 m off | F both gunner seats occupied before 20 s · F station 3 and station 4 each fire (`shot` by each gun) before 40 s · R `never` a seat taken by a man who did not walk there (he is `near` the seat's place first) |
| **G3** | `gb-gunner-down` — the aft gunner is killed mid-fight | F the aft seat re-manned within 15 s · F the aft gun fires again |
| **G4** | `gb-two-guns-two-targets` — enemy boats ahead-left and astern-right | F the tub gun fires at the one ahead and the aft gun at the one astern (each `shot` toward its own target) — the guns independent |
| **G5** | `gb-deck-rifles` — a Swift at 8 m/s, four riders on deck, an enemy boat 500 m abeam | F the riders fire (`shot` by each) · R `never` a round from a rider into his own boat (the pilot house) · R riders crouched or prone while under fire |
| **G6** | `gb-duel` — two Swifts, one Blue, one Red, 2 km apart, both with riders | R `never` a boat stopped more than 10 s while under fire · F beam-on (both guns bearing) for ≥ 50 % of the time in the band · R `never` closer than 150 m unless the enemy is disabled · F the boat at < 40 % health turns away · O the winner and the time — a band over 5 seeds |
| **G7** | `gb-duel-vs-rhib` *(when CE-13118 exists)* — a Swift against an armed RHIB | F the Swift holds the RHIB's quarter (abaft its beam) ≥ 50 % of the time · the G6 realism rows |
| **G8** | `gb-man-overboard` — a rider is hit on the side deck | F he is in the water (`Swim`) · F he swims to the nearest bank or is recovered (later) |

## 9. Tasks *(filed when the user approves; ⭐ the scenarios FIRST)*

| id | what | done when | lean lane |
|---|---|---|---|
| T1 | ⭐ FIRST: the §8 scenarios (B5, G1–G8) and their cues (frame-relative `near`, `aboard`, a pane, the frame solid) | committed, red for the right reason | the lane that builds the behaviours below |
| T2 | the decision CE-3756 (A), then the bus attached (CE-3756), its windows (CE-3754), doors (CE-3757), seats (CE-3758), stand / sit (CE-3759) | B1–B3 pass | backend (planned there) — ⚠ busy |
| T3 | `swift-deck` template + `DeckLayoutDto` on the Swift (FA-3, FA-4) | G1 passes; the IG's layout shows the deck merged | the lane that built the LCM well's deck (backend) or terrain |
| T4 | FA-5: sit down on a free GUNNER seat (CE-3759 extended to gunner seats) | a rail: a man aboard takes an empty gunner seat; its station fires | with T2's CE-3759 |
| T5 | FA-6 `ManTheGuns` | G2, G3 pass | behaviors |
| T6 | FA-7 / FA-8: measure the independent targeting and the riders' fire from a moving deck (fix what the measurement shows) | G4, G5 pass | behaviors |
| T7 | FA-9 `BoatDuel` | G6 passes (G7 with the RHIB) | behaviors |
| T8 | the passengers' reaction (CE-3761) | B4, B5 pass | behaviors |

## 10. User revisions `2026-12-22` — ⭐ OVERRIDE §2–§9 where they differ

🔒 User: *"maybe we could let the guns onboard of the ship to stay controlled by the ship, no man control, as the uh60 helicopter can do now? a player
can take the gunner seat but not the soldier on the board."* · *"we do not need to raise the seat number, lets keep what we have … the bus does not need
to be visually fully occupied"* · *"the precision of the fire of a guy standing on a moving ship could be kept as for normal standing guy, no speed penalty
needed"*. ⚠ The independent review was stopped by the model's safeguards before it reported — none was folded in.

| # | revision | ⛔ replaces |
|---|---|---|
| **FA-13** | ⭐ **the guns stay the BOAT'S, as on the UH-60 today**: each gun's gunner is crew spawned in his seat with the boat (`StartWith`, `NedTkbCatalog.cs:2445-2451` — the door-gun pattern `:2988-3008`); his station fires through the existing station targeting; a gunner hit ⇒ that gun falls silent (`NeedsGunner`, WS-3). A PLAYER may possess a gunner seat (the existing station possession). ⛔ A rider on deck never takes a gun seat | FA-5, FA-6 (`ManTheGuns`), T4, T5; scenarios G2 and G3 |
| **FA-14** | **the seat list stays 12** (`PassengerBuffer.Capacity = 12`, `InteractionComponents.cs:20` — measured, not 16); the bus gets 12 seats (driver + 11) and the rest of a squad stands (`Aboard`); a bus need not be visually full | FA-2 (A, 12 → 32); DECISIONS_Backend CE-3756 → **B** |
| **FA-15** | **a rider on a moving deck shoots as a man standing still**: his accuracy penalty comes from his own motion RELATIVE TO THE DECK (walking on it), never from the boat's speed; ⚠ measure first whether today's rule reads his world velocity (then it must subtract the frame's) | FA-8's "pays the moving-shooter penalty from the boat's speed" |
| **FA-16** | **"beam-on" simplified**: with the Swift's arcs (the tub ±150° from the bow, the aft gun 30°–330°) both guns bear whenever the enemy is 30°–150° off either side of the bow — the rule is ⇒ *keep the enemy off the bow and off the stern* (never point straight at or away from it) | §7's "beam on" row (same intent, stated by the arcs) |

**Dispatched `2026-12-22` to the `ship` lane** (user) — CE-13146…CE-13149 + the bus rows CE-3754, CE-3756…CE-3759, CE-3761 ([HANDOFF](../../blueprints/batches/HANDOFF_Coordinator_To_Ship_Fighting_Aboard.md)). **What remains** (§9 re-cut): T1 the scenarios first (B5, G1, G4–G8; G2 / G3 dropped) · T2 the bus (CE-3756 with 12 seats, CE-3754, CE-3757, CE-3758, CE-3759) · T3 the `swift-deck` template · T6 measure the riders' fire (FA-15) and the two guns' independent targets (FA-7) · T7 `BoatDuel` · T8 the passengers' reaction (CE-3761).

## 11. How it is built — ship's design *(`2026-12-22`; BUILT, ✅ per item in §11e)*

**INVENTORY** *(graph index of `63d9df3d`, run after the build; `search_graph`, Class and Interface; the CLI cannot report index coverage)* — `.*(Embark|Cabin|Aboard|Openings).*`: the seams below, and `CabinOf` / `CabinViews` / `CabinVehicleBehavior`,
which are the training stations' cabins (which seat a trainee's screen stands for), not a room men walk in · `.*(Duel|BoatFight|NavalFight).*` 11: `BoatDuel` and `WindowDuel` (a man at a window), no second boat fight · `.*(RideGroups|Riding).*` 3: the one rule and its batch form ·
`.*(StandUp|SitDown).*` 2: this work's. No interface matches any of the four. Every seam below exists except the four boxes marked NEW.

### 11a. What the measurement said *(before any code)*

| premise | measured | consequence |
|---|---|---|
| FA-7 "each gunner picks his own target — the existing per-station targeting" | ⛔ **false.** `WeaponSystems.ControllerOf` gives every station weapon to the HOST (`WeaponSystems.cs:41-61`); one unit has one `WeaponChannel` ⇒ one target; and a Swift has no fighting behaviour at all: 📐 between two enemy boats at 400 m its guns fired **nothing** in 45 s | §11 G: the GUNNER controls his station |
| FA-15 "does today's rule read his world velocity?" | ✅ a man STANDING aboard is already still: `HitModel.IsMoving` reads his `SimVelocity` (`HitModel.cs:38`), which the walk writes from his own step only and the carry never touches (`CarrySystem.Place`). ⚠ a SEATED man gets the carrier's velocity (`CarrySystem.Write`) — the designed penalty of a firing seat (PF-2) | a rail, no code |
| FA-11 "a man hit goes into the water — built" | ⛔ **false.** Nothing moves a man who is hit (`VehicleImpactSystem`: "it moves nobody"; `HitShock` only knocks him down where he stands) | CE-16001: over the rail |
| §7.4b a path on a moving deck | ⚠ a path is planned from WORLD points on a snapshot; the boat moves between the order and the plan (8 m/s), and an order names a world point the boat leaves behind | §11 B: a destination IN the vehicle's frame |
| FA-10 the RHIB | ✅ built (CE-13118) ⇒ `gb-duel-vs-rhib` is in scope | — |

### 11b. Classes

```mermaid
classDiagram
  class MoveToLocationParamsJsonDto { <<existing>> target, speed, +on : EntityLink - NEW field }
  class NavigationIntent { <<existing, on the wire>> FinalDestination, RouteEntityId }
  class NavigationDestination { <<existing, the ONE resolver>> door side, +a framed vehicle }
  class PathfindingRequestEvent { <<existing>> +FrameId - Start and End are LOCAL when set }
  class SolveOnFrame { <<existing, PathfindingSolverSystem>> +a request in the frame }
  class EmbarkNodes { <<existing>> Embark, Disembark, +through a door }
  class StandUp { <<NEW behaviour>> }
  class SitDown { <<NEW behaviour>> }
  class Embarkation { <<existing, the one applier>> TryEmbark = sit, Disembark(ExitKind.StandUp) = stand }
  class VehicleOpenings { <<existing, replicated>> one state per door }
  class OpeningRequestEvent { <<existing>> +Opening, +from a man not aboard }
  class FrameDoors { <<existing>> +a template door that names an opening reads VehicleOpenings }
  class SeatPose { <<existing, the ONE seat formula>> +every seat of a layout vehicle at its place }
  class WindowDamage { <<existing>> +FrameId }
  class StationSeat { <<existing>> +GunnerFires }
  class ControllerOf { <<existing, WeaponSystems>> the gunner when GunnerFires }
  class FireFromSeat { <<existing behaviour>> +his station gun }
  class PassengerUnderFire { <<NEW behaviour>> floor, door, out }
  class BoatDuel { <<NEW behaviour>> }
  MoveToLocationParamsJsonDto --> NavigationIntent : RouteEntityId = the vehicle, point local
  NavigationIntent --> NavigationDestination
  NavigationIntent --> PathfindingRequestEvent
  PathfindingRequestEvent --> SolveOnFrame
  EmbarkNodes --> NavigationIntent : walks in the frame
  EmbarkNodes --> OpeningRequestEvent
  EmbarkNodes --> Embarkation
  StandUp --> Embarkation
  SitDown --> Embarkation
  OpeningRequestEvent --> VehicleOpenings
  FrameDoors --> VehicleOpenings
  StationSeat --> ControllerOf
  FireFromSeat --> ControllerOf
  PassengerUnderFire --> EmbarkNodes
  BoatDuel --> NavigationIntent
```
*What the picture shows that prose hid: boarding, leaving, standing up and breaking out all reduce to ONE new ability — a move whose goal is a place in a vehicle's
own frame. No second seat list, door state, pane table or gun controller appears.*

### 11c. Boarding a bus through its door

```mermaid
sequenceDiagram
  participant M as the man's brain - Embark
  participant O as VehicleOpenings - the bus' owner
  participant N as the walk - NavigationIntent in the frame
  participant F as FramePose - floors, walls, doors
  participant E as Embarkation - the bus' owner
  M->>N: to the outside of the nearest door (a place in the frame, 1 m out)
  M->>O: open that door
  O-->>F: progress 1 - the doorway is a gap
  M->>N: to the place just inside
  N->>F: step onto the floor - Aboard
  M->>N: along the aisle to a free seat
  M->>E: sit (EmbarkEntityCommand)
  alt a seat is free
    E-->>M: IsEmbarkedTag, at the seat's own place
  else full
    E-->>M: refused - he stays standing, aboard (CE-3738)
  end
```
*Leaving is the same picture upwards: stand (`ExitKind.StandUp`), to the door, open, one step out — then he is an ordinary man on the ground.*

### 11d. Who calls it each frame

```mermaid
graph TD
  subgraph CGF["brain node"]
    SOP["BasicInfantrySop rows"] --> FFS["FireFromSeat - a gunner's own station"]
    SOP --> PUF["PassengerUnderFire"]
    EN["Embark / Disembark / StandUp / SitDown"]
    BD["BoatDuel - the boat's brain"]
  end
  subgraph SIM["SimHost"]
    BR["NavigationIntentBridge, solver, CarKinematics"]
    ES["EmbarkationSystem - applies sit / stand"]
    VO["VehicleOpeningsSystem"]
    NV["NavalMotionSystem"]
    CS["CarrySystem"]
  end
  EN --> BR
  PUF --> EN
  EN --> ES
  EN --> VO
  FFS --> WD["WeaponDispatcher - muscle side of each gunner's channel"]
  BD --> NV
  NV --> CS
  BR --> CS
```
*Caption: no new system is scheduled — every NEW box is a behaviour in a brain that already ticks, or a branch inside a system that already runs.*

### 11e. The items

| # | rule | why (the rejected one) |
|---|---|---|
| ✅ **A** `swift-deck` (CE-13147) | deck 1.0 m over the water line (the seats' pelvis heights 1.93 standing / 1.52 seated put the feet there); foredeck, two side decks 1.1 m clear (📐 at 0.8 m the navmesh had no path past the house), aft deck; a pilot house x −1.1 … 5.0, 1.9 m wide, one shut door aft; under it the HOLD (keel to deck): without it a round at the hull under the deck met nothing, the boat's collider being off (C-2); gunwale 0.6 m, `hull-side`; every piece merged; `pathsAboard` | — |
| ✅ **B** the goal in a frame (CE-16000, = CE-3768 ①) | `MoveToLocation` gains `on`: the vehicle, `target` in its frame. On the wire: `RouteEntityId` = its network id, `FinalDestination` = the local point — ⛔ no new wire field (the door's precedent, Q94 C). The request carries the frame id and local ends, so the plan does not depend on where the boat is when the solver runs. An end outside the template's box (a step out of a door) is a straight leg | a world point re-sent as the boat moves: re-plans every tick, and lags by the solver's delay |
| ✅ **C** doors = openings (CE-3757) | a template door names its opening (`"opening": 1`); its state is read from `VehicleOpenings`; `FrameDoorSpawnSystem` makes no entity for it; anyone beside or in the vehicle may ask for a door; it never closes on a man in the doorway; it opens only while the vehicle stands | a `DoorState` entity beside the opening: two states for one door |
| ➕ **C2** (backend `2026-12-23`, CE-3811) a role-less door is no way in or out | only a cabin door whose vehicle opening serves a seat role is a way for a man (`VehicleCabins.DoorsOf(repo, vehicle, cabin)`): the C-130's para doors (CE-13159 — only the drop opens them) were walked to by the loadmaster, never opened, and the ramp never came down (`mb-c130-board`) | giving the para doors a role: everyone boarding or leaving would open a door a metre above the ground |
| ✅ **D** seats at their places (CE-3758) | the one seat formula places every seat of a layout vehicle; its occupants are seen and hit through the walls only — the 30 % roll and the "enclosed" flag retire for these vehicles | — |
| ✅ **E** windows (CE-3754) | `WindowDamage` gains `FrameId`, as `BuildingDamage` did (CE-3609, user DECIDED A) | — |
| ✅ **F** stand / sit (CE-3759) | stand = the existing disembark command with `ExitKind.StandUp`; sit = the existing embark command | two new commands on the wire |
| ✅ **G** the gunner works his own gun (CE-13148) | a station flagged `GunnerFires` is controlled by the man in its operating seat (while he is in the fight): his own eyes, memory and weapon channel ⇒ two guns, two targets, by construction. Set on the Swift's two mounts and the RHIB's. ⛔ Not the UH-60 or the pickup — their hosts' behaviours aim those guns | two weapon channels on the host · a host-side fire controller that splits targets |
| ✅ **H** over the rail (CE-16001) | a man KNOCKED DOWN by a hit while within 0.6 m of the edge of a deck over water, the gunwale there lower than his hips, goes over it: placed beside the hull, he swims (or floats, if badly hurt) | a physical ragdoll |
| ✅ **I** `BoatDuel` (CE-13149) | §7 + FA-16. The boat steers a course relative to the enemy's bearing: outside the band it closes at 50° off the bow (both guns bear), in the band it runs at 90° ± the jink, always at half speed or more | orbiting a fixed ring round the enemy (it moves). ⚠ The quarter of a boat that cannot fire astern is HELD only against one no faster than he is: an RHIB flat out (25 m/s, a Swift 13) that turns to fight is met beam-on |
| ✅ **J** passengers under fire (CE-3761) | an SOP row for a man in a layout vehicle: under fire he leaves the seat; the vehicle moving ⇒ he drops to the floor, or fires from a window if he has a target; standing ⇒ he goes out by the door away from the fire. As built: `PassengerUnderFire` until he is on his feet; in a DRIVING bus a man with a rifle then goes to `FireFromSeat` (row K) and only the unarmed stay on the floor | — |
| ✅ **K** a man on a deck fights over its side (CE-13148) | standing aboard he CROUCHES behind the side and fires over it (stands only where it is too high to see over), drops flat 1–3 s when rounds come close, then comes up for at least 3 s. The `FireFromSeat` reaction, extended ⭐ **CE-2612 (`2026-12-27`):** crouched and seeing nobody, he stands to look ONLY when the side in front of him (1.5 m along his facing) blocks his crouched eyes and not his standing ones (`FireFromSeatBehavior.SideAboveCrouchedEyes`) — ⛔ was "sees nobody for 2 s ⇒ the side is too high", which also fires when the enemy is simply beyond his reach: 📐 `tut-67-gunboat-fight`'s first form (riders, a duel at 400–500 m) had Rider 4 upright from 17.75 s under fire; with the side test, (R6) passes and `gb-deck-rifles` stays 7 / 7 | 📐 `gb-deck-rifles`: the fight-from-cover reaction laid three of four riders flat behind the 0.6 m gunwale; they saw nothing and never fired |

### 11f. What the scenarios found *(each was a defect no rail had; each has a rail now)*

| seen in | defect | rule now |
|---|---|---|
| `gb-deck-rifles` | the aft gun, of no stated height, hid the enemy from the riflemen beside it | a mounted gun is part of the vehicle to every man aboard (`Riding.IsFitting`); two men standing aboard still hide each other |
| `gb-two-guns-two-targets` | both gunners fought with the RIFLES on their backs, the .50s silent; the scenario passed (its rows named the gunner) | a gunner at his own station fires that station's gun while it works and is loaded (`WeaponSystems.StationGunOf`); the rows name the guns |
| `gb-duel` | past 500 m the gunners took the enemy from the boat's memory, aimed, and held "not seen" for the whole fight; the scenario passed | a gunner fires at what his boat's lookout sees now (`FireControlSight`); the duels demand the guns' fire within 60 s |
| `gb-man-overboard` | nobody led a man on a passing boat | CE-16002: his velocity through the world includes the vehicle's |
| `bus-stand-and-sit` | the second man in the queue waited for ever 0.7 m short of an open door | he steps through from wherever the line to the door is clear (`CabinNodes.ClearThrough`) |
| `bus-stand-and-sit`, `tut-83-the-bus`, `tut-83b-under-fire` *(drone `2026-12-27`, CE-15033)* | the first men out stopped 0.5–1 m from the door (a walk aboard ends the moment a man is outside) and jammed it: of eight, three got out, under fire too | once out he walks on to his own place clear of the door, 2.5–5 m out and up to 4 m aside (`CabinNodes.ClearSpot` / `StepClear`), before `Disembark` or `PassengerUnderFire` is done |
| `bus-under-fire` | men who had "arrived" at the door and were shoved off it never walked back | `WalkAboard` walks again when he is no longer there |
| `bus-firefight-moving` | eight men standing up opened both doors at 10 m/s | the doors of a cabin open only for who asks for them |
| `gb-duel` | 1 % of water in the hull took nearly all of a boat's speed: the flooding factor multiplied a speed that is fed back every tick | CE-16004: it caps the top speed ([Water_And_Boats §9f](DESIGN_Water_And_Boats.md), its rule as written) |
| `gb-duel` | the seated gunners of a sunk boat fought on from 15 m down; the winner went on fighting the wreck | CE-16005: a man whose seat is under water leaves it and swims; `BoatDuel` counts a sunk boat as gone |
| `bus-firefight-moving` | armed men lay on the floor of the moving bus and never fired | row J, as built |
| `gb-duel` *(backend `2026-12-25`, CE-3882; zones' handoff)* | (F2) Blue *below 40 % does not turn away* went red after zones' merge (bisected to `f719b07685` CE-5104 — `coast`'s new sea depths and islands changed the fight): Blue's ENGINE was shot out at 132.75 s, 40 s before it was badly hurt (171.75 s) — a boat with no way on cannot turn away · and a boat that had BROKEN OFF and met refused water took CE-16023's *straight at him* for one look (📐 Red at 55.65 s, ~1.5 s) | (F2) is judged only on a boat hurt while it can still move (anchor *badly hurt, still under way*: health < 280 AND `CanMove`) · broken off and blocked ⇒ `BoatDuel.Escape`: the break-off course (150°), straight away (180°), 130°, 110°, 90° off him, both sides, the first whose leg floats; CE-16023's line only when no water lies but toward him. 📐 Measured, NOT a defect: a broken-off Swift below 40 % FLOODS (CE-13096) and loses way — Red lay all but still from 96 s and sank at 190 s; turning in tight water its bow swept through Blue's bearing ~10 s (a turn, not a turn back) |

**Ids:** `CE-16000` the over-moving-frame destination (B) · `CE-16001` over the rail (H) · `CE-16002` the lead on a man standing aboard · `CE-16003` a paused vehicle climbs its own floor · `CE-16004` flooding caps the speed · `CE-16005` a man leaves a seat that is under water.
