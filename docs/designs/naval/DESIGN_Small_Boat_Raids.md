<!--STATUS
state: LIVE
updated: 2026-12-23
build-state: READY-TO-BUILD (CE-13116, CE-13118…CE-13130; the scenarios FIRST — CE-13125, CE-13126); ⭐ boat navigation is TERRAIN's (CE-13126…CE-13130, CE-13107 — user 2026-12-22, CE-13117 split)
current-answer: the whole file — §2 the proven solution · §3 decisions SR-1…SR-12 · §4 classes · §5 sequences · §6 who runs what · §7 the gunboat's behaviours · §8 scenarios (written first) · §9 work · §10 claim table
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Harbour_Raid_And_Ship_Defence.md — OWNS the raid by sea DRONES on a harbour, and its guard (DESIGN, 2026-12-24)
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS the same raid put ashore from a submarine; attack boats without a crew (DESIGN, 2026-12-24)
  - ../vehicle-tactics/DESIGN_Road_Convoy.md — the column follow (C-4) that the river column reuses (§6, boats)
  - DESIGN_Fighting_Aboard.md — the boat-versus-BOAT duel (this design's SR-10 / SR-11 are boat-versus-shore)
  - DESIGN_Water_And_Boats.md — §10 OWNS the landing plan this design runs at raid scale (the ship's stock, waves, the landing table, `AmphibiousAssault`, §10.9 the review); §9b the as-built `NavalMotionModel` this design adds paths to; §9d over the side and wading
  - DESIGN_Vehicles_With_Decks.md — OWNS how a boat carries men (decks, seats, the ramp opening)
  - ../modern-front/DESIGN_Drone_War_Behaviours.md — §14.10 the stock and the created group (the pattern a ship's boats follow); DW-26 the drone HQ as a support asset (the pattern the gunboat follows)
  - ../group-maneuvers/DESIGN_Command_Chain_Example.md — §7b the plan on the top commander; §8d support requests (FireSupport) answered by `SupportCommand`
  - ../group-maneuvers/DESIGN_Platoon_Attack_Defend_Clear.md — `VehicleSupportByFire` (the support-by-fire behaviour the gunboat's overwatch extends)
  - ../../DESIGN_Terrain_Import_UTM.md — the OSM water bodies (sea, rivers, lakes) whose connected surface becomes the boats' route network
-->
# Small-boat raids from the sea and rivers — a small ship, a few boats with one squad each, a gunboat covering them

🔒 **User, `2026-12-22`:** *"I need this mainly in smaller scale, with smaller ship and up to a few speed boats, one soldier squad each. The main goal is a
set of smaller assault-from-sea scenarios, more like a special units operation than a large coordinate invasion (the large invasion should remain
architecturally possible). I will need also the speedboat with a machine gun that can cover the soldiers when landing and wading to the beach. i will need
the motion navigation for ships if not yet existing (sea, rivers, lakes, all those connectable). Also some behaviors for the gun boats to attack the land
from the sea/river - here no idea how stuff work, use your military experience."*

## 1. INVENTORY *(queries run `2026-12-22`)*

| query | found |
|---|---|
| grep `Naval` in navigation | ✅ the `Naval` navmesh LAYER is baked whenever the world has water (`RecastNavmeshFactory.cs:74-78, :221-224`, one draught class `NavalDraughtM = 1.0`) |
| Water_And_Boats §9b (as built) | ⛔ **no path**: a boat steers STRAIGHT at its point with a rudder-limited turn; out of depth ⇒ Aground. *"the Naval-layer path is the next slice"* |
| boat types (§9a, `NOTE_UnrealIg_To_Backend_Boat_Models`) | Swift (PCF): crew 3, **twin .50 in the tub + .50 aft**, gun stations on seats 1 / 2, no troops · CB90: 120 mm mortar turret, 2 crew, no troop seats · LCM: 11 troops, a ramp · Speedboat: civilian, driver + 4 seated, unarmed |
| grep `SupportByFire` / `Suppress` behaviours | `VehicleSupportByFire` (`VehicleFightFromCoverBehavior.cs:76-120`, classes Armor / WheeledUtility) · `SupportByFire` · `Suppress` · `SuppressAndManeuver` · `BoundingOverwatch` · `PlatoonSupportByFire` |
| `SupportAsset` (`SupportCommandBehavior.cs:19`) | AttackHelicopter · StrikePlane · Battery · GroundUnit · Engineers · DroneHq — `SupportCommand` answers a **FireSupport** request with the first free asset (`:95-135`) |
| friendly-fire safety | `AirAttackProfiles.Endangering` + `DangerClose` on an air attack order (`AirAttackBehaviors.cs:82, :1163`) |
| a ship type | ⛔ none (CE-13116 filed by the review) |

## 2. The proven solution — how a maritime raid is run *(special-operations boat units; riverine forces)*

A small team is carried by a **mother ship** (or launched from a shore base) to a **launch point** beyond sight of the coast; **insertion craft**
(rigid-hull inflatables, fast assault boats — each carries a team plus its own bow gun) run in fast and low, often at night; a **gunboat** (or the
craft's own guns) takes an **overwatch** station off the beach while the team lands — it fires only when the landing is opposed, and it **shifts
fire** off the landing point as the boats close; the team wades or steps ashore at the **beach landing site** and moves inland; the craft pull back
to a **holding area** offshore, on call for **fire support** and for **extraction**. On rivers the boats move in a column, the gunboat leading; an
ambush from the bank is met by **returning fire at once and driving through the kill zone** — a boat that stops in it dies. Fire from the water is
given from a **stand-off** beyond the defenders' short-range anti-tank weapons (~300 m) but inside the guns' effective range (~1000 m for a .50),
with the boat moving or repositioning so it is not a fixed target; against a target no stand-off point can see, the gunboat makes a **firing pass**
parallel to the shore.

⭐ **Adopted**, mapped onto HROT's pieces in §3. ⛔ **Not adopted (yet)**: swimmer scouts, night-vision rules beyond the existing perception, boat
casualty evacuation, currents.

## 3. Decisions *(✅ = the user's words; ⭐ = the coordinator's lean, user asked: "use your military experience")*

| # | decision | why | rejected |
|---|---|---|---|
| **SR-1** ✅ | **raid scale FIRST**: one small ship, 2–4 boats, ONE squad per boat; the top commander is a platoon (or a single squad); the SAME §10 machinery (stock, waves, landing table, `AmphibiousAssault`) — the large invasion is only more of it | user | a separate raid mechanism |
| **SR-2** ⭐ | a NEW armed insertion craft **"Assault RHIB"** (~~~11 m, ~25 m/s, draught ~0.6 m~~ — ⛔ superseded by CE-13178: 7.87 m, ~17 m/s, draught 0.4, §as-built table): coxswain + **bow MG gunner** (a 7.62 mm MG station on his seat — the Swift's gun-station pattern) + **9 troop seats** (one squad) | a real insertion craft carries a team AND its own gun; the speedboat seats 4, a squad is 9 | arming the civilian speedboat (4 seats — a squad in 3 boats) · the CB90 (no troop seats in our type, a mortar not an MG) |
| **SR-3** ✅ | the **gunboat** is the Swift (twin .50 + .50, built) — and any armed boat (the RHIB's bow gun) covers too | user: "the speedboat with a machine gun that can cover the soldiers" | a new gunboat type |
| **SR-4** ⭐ | the **small ship** (CE-13116): a ~60 m patrol / support vessel, draught ~3 m, a stock of 2–4 RHIBs, the launch point beside the hull | user: "smaller ship" | a landing ship |
| **SR-5** ✅ | **boat PATHS on water**: a boat's move plans on the `Naval` layer — ONE network over every water body that touches another (sea ↔ river mouth ↔ river ↔ lake) wherever the depth ≥ the draught — and the rudder steering follows the path's corners (the car pattern); the beaching leg leaves the layer for the last ~30 m | user: "sea, rivers, lakes, all those connectable"; the layer is already baked | a separate water graph · straight lines (today) | ⭐ **AS BUILT (terrain, `2026-12-22`, CE-13127/13129/13130/13107): 📄 [Water_And_Boats §9g](DESIGN_Water_And_Boats.md) — planned once per order on the motion node, followed by pure pursuit with speed by curvature; beaching is a move to a point ashore.**
| **SR-6** ⭐ | **two draught classes** baked: small craft (1.0 m, today's) and ship (4.0 m); a boat plans on the class its draught needs — ⭐ **AS BUILT (terrain, `2026-12-22`, CE-13128): small craft 1.5 m** (the Swift draws 1.25, the LCM 1.45 — on a 1 m layer they ran aground on their own path), ship 4.0 m; 📄 [Water_And_Boats §9g](DESIGN_Water_And_Boats.md) | a 3 m ship on a 1 m layer runs aground in a river | one layer per type |
| **SR-7** ⭐ | the gunboat is a **SUPPORT ASSET** (`SupportAsset.Gunboat`): `SupportCommand` answers a squad's **FireSupport** request with a free gunboat — the attack helicopter's route, with its danger-close check | troops ashore call for fire the way they do now | a radio net of its own |
| **SR-8** ⭐ | **overwatch from the water = `VehicleSupportByFire` extended to boats**: its station picked on the `Naval` layer (line of sight to the target area, 300–1000 m off it, the guns' arcs bearing), the boat holding there by slow repositioning and MOVING after it is fired on or every ~60 s | one support-by-fire behaviour (ruling 9) | a boat-only overwatch |
| **SR-9** ⭐ | **suppress the landing, then SHIFT fire**: while the transports run in the gunboat fires on known / suspected positions at the landing site; when a transport is within ~200 m of the beach it shifts to the flanks and depth; it never fires where a friendly is within the danger-close distance (`Endangering`) | the shift/lift control measure | firing until the men land (fratricide) |
| **SR-10** ⭐ | a **firing pass** (`GunRun`): against a target no stand-off station sees, run parallel to the shore past it at speed firing broadside, turn out, repeat from the other end | a moving boat is a hard target | sitting still close in |
| **SR-11** ⭐ | **afloat, under fire**: return fire at once; in a kill zone DRIVE THROUGH at full speed — ⛔ never stop; fire from ahead with the way blocked ⇒ turn away and break contact; a transport keeps its squad aboard (CE-13115) | river ambush doctrine | stopping to fight |
| **SR-12** ⭐ | **escort and holding**: in transit the gunboat leads a column on a river and takes the threat side at sea; after landing the transports pull back to a HOLDING point offshore and wait on call (extraction later) | — | boats waiting on the beach |

## 4. Classes

```mermaid
classDiagram
  class SmallShip { <<NEW type CE-13116>> stock of RHIBs, launch point }
  class AssaultRhib { <<NEW type CE-13118>> bow MG station, 9 troop seats }
  class Swift { <<existing type>> twin .50 and .50 stations }
  class NavalMotionModel { <<existing>> + follows a path CE-13117 }
  class NavalLayer { <<existing bake>> + ship draught class }
  class BoatPathPlanner { <<NEW in the move CE-13117>> path on the Naval layer }
  class SupportCommand { <<existing>> answers FireSupport }
  class SupportAsset { <<existing enum>> + Gunboat }
  class VehicleSupportByFire { <<existing>> + boats, a station on water }
  class LandingFires { <<NEW CE-13122>> suppress then shift }
  class GunRun { <<NEW CE-13123>> firing pass }
  class BoatContact { <<NEW CE-13124>> drive through, turn away, escort, hold }
  class ShipToShore { <<Water_And_Boats 10>> creates boats and men }
  class AmphibiousAssault { <<Water_And_Boats 10>> the landing table }
  class Endangering { <<existing>> danger close }
  SmallShip --> ShipToShore : runs
  ShipToShore ..> AssaultRhib : creates
  AssaultRhib --> NavalMotionModel
  Swift --> NavalMotionModel
  NavalMotionModel --> BoatPathPlanner
  BoatPathPlanner --> NavalLayer
  SupportCommand --> SupportAsset
  SupportAsset ..> Swift : Gunboat
  Swift --> VehicleSupportByFire
  Swift --> LandingFires
  Swift --> GunRun
  Swift --> BoatContact
  AssaultRhib --> BoatContact
  LandingFires --> Endangering
  AmphibiousAssault ..> SupportCommand : FireSupport for the landing
```

*What the picture shows that prose hid:* the raid adds two TYPES, one path planner and three small behaviours; the fire support itself is not new — the
gunboat enters the existing `SupportCommand` route as one more asset, and its overwatch is the existing support-by-fire behaviour on water.

## 5. Sequence — an opposed raid landing

```mermaid
sequenceDiagram
  participant P as Platoon - AmphibiousAssault
  participant S as Small ship - ShipToShore
  participant R as 2 RHIBs - BoatWave
  participant G as Gunboat - SupportCommand asset
  participant Q as the squads
  participant E as enemy MG at the beach
  P->>S: Lift - wave 1, two squads, lane 1
  S->>R: create 2 RHIBs with the squads aboard
  P->>G: FireSupport - the landing site
  G->>G: overwatch station 600 m off, guns bearing
  R->>R: run in on the path
  E-->>R: fires on the boats
  G->>E: suppress
  R->>R: return fire with the bow MG, keep going
  R->>G: 200 m from the beach
  G->>G: shift fire to the flanks and depth
  R->>R: beach - Unloading
  Q->>Q: out, wade, move to the beach exit
  R->>R: pull back to the holding point
  Q->>G: FireSupport - a position inland
  G->>E: engage, danger close checked
```

## 6. Who runs what

```mermaid
graph TD
  subgraph CGF["CGF brain node"]
    SC["SupportCommand - answers FireSupport"]
    GB["gunboat plays: support by fire, landing fires, gun run, contact"]
    TP["transport plays: BoatWave, contact"]
    AA["AmphibiousAssault, squads"]
  end
  subgraph SIM["SimHost"]
    NM["NavalMotionModel + path follow"]
    WS["weapon stations - the MGs"]
  end
  NAV["Naval layer - baked at load on every node"]
  AA --> SC
  SC --> GB
  GB --> NM
  GB --> WS
  TP --> NM
  NM --> NAV
```

*Caption:* nothing new is scheduled — the plays run in the existing runner on the CGF node, motion and guns on the SimHost; the path query reads the
layer every node already bakes.

## 7. The gunboat's behaviours in one table

| behaviour | when | what it does | ✅ checked by |
|---|---|---|---|
| overwatch (SR-8) | a FireSupport on an area / the landing site | station on water 300–1000 m off, guns bearing; fires on what it sees or is told; moves after being fired on or every ~60 s | it fires from water within 1000 m; never still > 90 s under fire |
| landing fires (SR-9) | the transports run in | suppresses the site, shifts at 200 m, never danger close | no round within the safety distance of a friendly |
| gun run (SR-10) | a target no station sees | a pass parallel to the shore at speed, broadside | it fires while moving > 8 m/s |
| contact afloat (SR-11) | fired on | returns fire ≤ 3 s; drives through; turns away when blocked | never stops in the kill zone |
| escort / holding (SR-12) | transit; after landing | leads a river column / threat side at sea; transports hold offshore | the column order; transports at the holding point |

## 7a. SR-7 / SR-8 as built — the gunboat answers a call for fire *(behaviors, `2026-12-23`; build-state: BUILT — `sr-call-for-fire` passes; CE-13120, CE-13121)*

⭐ INVENTORY *(queries run `2026-12-23`)*: `search_graph` `.*(Gunboat|Water|Naval|Shore).*` Class → 5, the one water answer is **`TerrainWater`** (CE-4695: "is this point under authored water?", no allocation) · `ls Spatial/Eqs` → 47 files, **no water test** · `SupportCommandBehavior.KindOf` → a boat with no mount of its own is `None` (a Swift's guns are separate weapon systems on stations) · `BoatDuelBehavior` (CE-13149) → the boat only STEERS, its gunners fire for themselves (`FireFromSeat`, CE-13148) · `StaffSystems` → a FireSupport is raised for an INDIRECT-FIRE element seen (the request chain of `uc-request-chain-dry`) · `ReturnToBaseBehavior` → the brain-side EQS pattern (`EqsChildSensor` with a context point).

```mermaid
classDiagram
  class SupportCommand { <<existing, grows>> KindOf - Gunboat · after the attack helicopter }
  class SupportAsset { <<existing enum>> + Gunboat 7 }
  class BoatSupportByFire { <<NEW behaviour, a boat>> station, hold, reposition }
  class FindGunboatStation { <<NEW EQS template>> rings round the target 300-1000 m }
  class OnWaterTest { <<NEW EQS test>> TerrainWater.Contains }
  class CheapLineOfSightTest { <<existing>> sees the target }
  class DistanceScoreTest { <<existing>> near the boat }
  class TerrainWater { <<existing>> }
  class MoveToLocation { <<existing>> the boat's navigation }
  class FireFromSeat { <<existing>> the gunners pick and fire }
  SupportCommand --> SupportAsset
  SupportCommand --> BoatSupportByFire : Assign
  BoatSupportByFire --> FindGunboatStation : child sensor
  FindGunboatStation --> OnWaterTest
  FindGunboatStation --> CheapLineOfSightTest
  FindGunboatStation --> DistanceScoreTest
  OnWaterTest --> TerrainWater
  BoatSupportByFire --> MoveToLocation
  BoatSupportByFire ..> FireFromSeat : the gunners, on what they see
```
*What it shows: the boat only places itself where its gunners can see the target; who fires and at what stays with the gunners, as in the duel.*

```mermaid
sequenceDiagram
  participant S as squad staff
  participant H as HQ - SupportCommand
  participant B as gunboat - BoatSupportByFire
  participant E as EQS
  participant G as gunners
  S->>H: REQUEST FireSupport at the mortar
  H->>H: no free attack helicopter - a free gunboat
  H->>B: Assign BoatSupportByFire {Target}
  B->>E: FindGunboatStation (target = point 1)
  E-->>B: water points that see it, nearest first
  B->>B: MoveToLocation to the station, then hold
  G->>G: see the target - fire
  B->>E: every 60 s, or fired on - a new station
```

| decision | reason |
|---|---|
| ⭐ a gunboat = a boat (`MotionDomain.Naval`) with a gun of its own or a WEAPON on one of its stations | the Swift's guns are separate weapon systems (CE-13148); ⛔ the mount test alone missed it |
| after the attack helicopter, before the drone HQ / the battery / the strike plane | direct fire, on call offshore; the helicopter answers first as today (no behaviour change for the scenarios that have one) |
| the station is the EQS's, never the terrain's (R-2037 / R-4405): a donut 300–1000 m round the target, kept on water, seeing the target, nearest the boat | SR-8's band; ⛔ the brain never asks the water polygons itself |
| at the station it HOLDS; it moves to a new station every 60 s, and at once when fired on | SR-8 ("not a fixed target"); realism row "never still > 90 s under fire" |
| the gunners fire on what they see (`FireFromSeat`); ⛔ no blind fire at a reported point in this slice | the duel's split (the boat steers, the gunners fire); a reported point no gunner sees is SR-10's firing pass |
| Success after the request's time on target (0 ⇒ 120 s) or when nothing is left to see; Failure with no station found | it returns to the HQ's free list |
| ⭐ `CE-2602` — `OnWaterTest` runs FIRST (cheap filters, before the sight test), keeps a point only where the water is at least `MinDepthMetres` (1.5 m — the Swift's 1.25 m draught and some) deep, and LIFTS the kept point to the water's SURFACE | 📐 terrain's cove review: the generator stands a candidate on the ground — the carved SEA BED — so the sight test after it looked from bed + an eye, often under water; and `TerrainWater.Contains` is true on a dry island inside a water area (depth 0). ⚠ The filters run in array order (`Phase` is only a cost hint), so the order in `FilterCheap` is what makes the sight test see from the surface |

## 7b. SR-9 — landing fires: suppress, then SHIFT *(behaviors, `2026-12-23`; build-state: BUILDING; CE-13122)*

⭐ INVENTORY *(queries run `2026-12-23`)*: `FireFromSeatBehavior.Pick` → every gunner target passes `EngagementAreas.Allows` (the man's / his commander's Allow) — ⚠ a boat's gunners have no commander, and the boat may not write them (the per-entity rule) · `EngagementArea.NoFire` → area ENTITIES only · `ShipToShore.Answer` (CE-13111) → the ship launches the wave, its group named `WaveName` · §7a `BoatSupportByFire` → the station, the hold.

```mermaid
classDiagram
  class ShipToShore { <<existing, grows>> Answer - a free gunboat covers the landing }
  class BoatSupportByFire { <<existing, grows>> Lane, Wave - shifts when a transport is near }
  class EngagementArea { <<existing - the one fire-control measure>> an Allow arc from the lane, 250 m out }
  class EngagementAreas { <<existing, grows>> a crewman with no commander takes his CARRIER's }
  class FireFromSeat { <<existing>> Pick - every target through EngagementAreas.Allows }
  class WaveGroup { <<existing>> the boats, its roster }
  ShipToShore --> BoatSupportByFire : Assign, with the lane and the wave
  BoatSupportByFire --> WaveGroup : reads its boats' places
  BoatSupportByFire --> EngagementArea : SetEngagementAreaEvent about ITSELF
  FireFromSeat ..> EngagementAreas : Allows
  EngagementAreas ..> EngagementArea : the man's, his commander's, else his carrier's
```
*What it shows: the shift is the boat's own sector, set the way every sector is set; its gunners honour it through the check every shot already passes. No new component.*

```mermaid
sequenceDiagram
  participant S as the ship - ShipToShore
  participant B as gunboat
  participant G as its gunners
  participant W as the wave's boats
  S->>W: the wave, to the lane
  S->>B: BoatSupportByFire {Target the landing site, Lane, Wave}
  B->>B: station on the water, hold
  G->>G: fire on what they see at the landing site
  W-->>B: a boat within 200 m of the beach
  B->>B: its own sector - fire only from 250 m round the lane outward
  G->>G: skip any target within 250 m of the lane - fire on the flanks and depth
```

| decision | reason |
|---|---|
| ⭐ the shift is the boat's OWN sector (`EngagementArea`, through its one writer: a `SetEngagementAreaEvent` about itself — an Allow arc from the lane, all round, from 250 m out); a crewman with no commander of his own takes his CARRIER's | ⛔ the boat writing its gunners' areas is a cross-entity write; ⛔ an area ENTITY per shift is a creation mid-tick. ⛔ SUPERSEDED the same night: a new `FireShift` component — component ids are nearly gone (after 501 only 504, 509, 510 below 512), and fire-control measures already have ONE implementation |
| shift when any boat of the wave is within 200 m of the lane; it never lifts in this slice | SR-9; the men are ashore from then on |
| the no-fire circle is 250 m round the lane | the beach and the first bound inland — the danger-close distance of a .50 with men on the ground |
| the ship orders its gunboat with the wave (a free one: `SupportAsset.Gunboat`, not busy) | the landing's own fires; ⛔ not a separate request |
| the station's target is the landing site 150 m inland of the lane | where the defenders of a beach stand |

⭐ **As built (`2026-12-23`):** `sr-raid-opposed` — the Swift is ordered at settle (0.25 s); the RHIBs run in fast enough that one is within 200 m of the beach
at 24 s, so the shift comes BEFORE the Swift's first round (24.15 s, on a depth gunner). ⇒ row F6 was reworded from "fires before the shift" (a timing
assumption) to "fires on a depth gunner while the RHIBs run in, before 300 s" (R-3130); R2 (no round at the beach sentry after the shift) is the realism row.
⭐ The wave's group needed `InertSop` (set at settle): with the infantry `ReactToContact` it pulled its boats back to the ship under fire.

## 7c. SR-12 — the boats HOLD offshore *(behaviors, `2026-12-23`; build-state: BUILT, first slice; CE-13124)*

| decision | reason |
|---|---|
| ⭐ an empty boat goes to the wave's HOLDING point — `ShipToShore.HoldingPoint`: 400 m back from the lane toward the ship's launch point, on the water it ran in over — and waits there (`BoatWave`'s `Home`) | SR-12: out of the beach fight, minutes from the beach for an extraction; ⛔ never waiting on the beach |
| a ship nearer than 400 + 60 m ⇒ the holding point is its launch point (the boats go back aboard, `ShipToShore.TryRecover`) | the stock return of W&B §10.9 R-6 stays for a close ship; it does not fire at a holding point far from the ship |
| ⭐ each boat its own spot there, on its own STRIP (§7e; ⛔ superseded `2026-12-27`: slot 0 on the point, then left, right, 15 m apart, `HoldingSpot`) | 📐 the probe (`2026-12-23`): both RHIBs parked on ONE point (300, 317) — two hulls in one place |
| ⭐ SR-11 contact afloat: `sr-river-ambush` PASSES on the existing machinery (the gunners return fire at 1.2 s; the move goes on — never still in the reach; the lagoon at 79 s) | ⚠ measured with an ambush that did not stop the boat; an EMPTY boat that is HIT still takes `BasicVehicleSop`'s "Hit → fight from cover" row (the push-through row needs troops aboard, CE-2307) — ⏳ a boat afloat should push through too: a row of its own when a run shows it stopping |
| ⭐ **BUILT `2026-12-23` — the river COLUMN (SR-12's transit half)**, the user approving the lean: the road convoy's follow serves boats (`PlatformConvoy` per boat, the gunboat rank 0) — the lead's trail and each follower's place, gap and speed from `ConvoyLeadSystem` / `ConvoyFollowSystem`, the boat steered there by `NavalMotionModel.Column`; a boat lead capped while its column stretches (📄 [Road Convoy §6](../vehicle-tactics/DESIGN_Road_Convoy.md)). ⛔ Not a boat-only follow. Cross-lane edits (toolkit CarKinem + Motion) | `sr-river-transit` PASS 6/6: the Swift in the lagoon 100 s, the speedboats 102 / 104 s, none in the channel first, none aground, never within 4 m. ⭐ the followers name the lead `"@swift"` (a `RefKey`) — resolved at the behaviour ingress since CE-2600 (`2026-12-23`; before it only the mission path resolved an order's links, and the followers had to carry the lead's network id) |
| ⏳ the extraction call | a later slice |

Rails: `ShipToShoreTests.CE13124_AWavesEmptyBoats_HoldOffshore_400mOffTheBeach_NotBackAboard`. Scenario: `sr-ship-raid-quiet` F5.

## 7d. SR-10 — the FIRING PASS *(behaviors, `2026-12-23`; build-state: BUILT — `sr-gun-run` passes; CE-13123)*

```mermaid
stateDiagram-v2
    Ask: 0 ask a station (FindGunboatStation, 300-1000 m)
    Go: 1 go there
    Hold: 2 hold, guns bearing
    AskPass: 3 ask the pass water (FindGunRunWater, 40-300 m)
    Pass: 4 run a leg at full speed
    TurnOut: turn out 20 m to seaward
    [*] --> Ask
    Ask --> Go: a station
    Ask --> AskPass: the FIRST ask finds none
    Go --> Hold
    Hold --> Ask: 60 s or hit
    AskPass --> Pass: A nearest the boat, B farthest from A (run >= 80 m)
    AskPass --> [*]: none - Failure (no water sees it)
    Pass --> TurnOut: an end reached (10 m, braking in)
    TurnOut --> Pass: then the other end
    Pass --> [*]: 4 legs failed in a row - Failure
```
*Caption:* what the picture shows that prose hid — the pass is a second branch of the SAME behaviour (`BoatSupportByFire`), entered only from the first ask; it never returns to station-keeping, and the run ends only on the behaviour's own time.

| decision | reason |
|---|---|
| ⭐ the pass lives in `BoatSupportByFire` (stages 3–4), not a new behaviour | the trigger IS the support-by-fire's own failed ask; ⛔ a second behaviour would duplicate its ask, time and shift (ruling 9) |
| ⭐ the water comes from the EQS (`FindGunRunWater`: rings 40–300 m round the target, on water, seeing it, nearest the boat first) | the brain never reads the water (R-2037); the same template shape as the station's |
| ⭐ the ends: A the answer nearest the boat, B the answer farthest from A (`PickPass`); the legs at full speed (0 = the boat's top) | the run spans the water that sees the target; ⚠ the EQS keeps 16 answers, nearest the boat first, so a long reach can give a short run |
| ⭐ at each end it BRAKES IN (10 m arrival — the hull's own braking) and TURNS OUT through a point 20 m off the end, square to the run, AWAY from the target (`LegTarget`), then runs back | 📐 `sr-gun-run`, first build (25 m arrival, straight back): it reached the cove's closed west end at 12 m/s, turned the short way — toward the beach — and ran aground at (1677, 801). The Swift (13 m/s, 12°/s, 1 m/s²) turns a ~60 m circle at full speed; a coxswain in confined water slows into the turn and turns away from the shore he fires at |
| a leg that fails (a turn-out point on land) is skipped; 4 failing in a row end the behaviour (Failure) | 📐 the first build re-issued the leg EVERY TICK once aground |
| its gunners fire for themselves as it passes (`FireFromSeat`) | as in the duel and at a station: the boat steers, the gunners fire |

Rails: `ShipToShoreTests.CE13123_AFiringPass_RunsFromTheWaterNearestTheBoat_ToTheFarEnd_NeverAShortRun`. Scenario: `sr-gun-run`.

## 7e. SR-13 — each boat of a wave has its own STRIP *(ship, `2026-12-27`; build-state: BUILT; CE-19052)*

```mermaid
sequenceDiagram
    participant W as BoatWave (the wave's group)
    participant A as RHIB 1 (lies right)
    participant B as RHIB 2 (lies left)
    W->>W: StripOf - rank the boats across the run-in, keep each strip in BoatWaveState.Strips
    W->>A: MoveToLocation - the lane + half a spacing
    W->>B: MoveToLocation - the lane - half a spacing
    A-->>W: beached, empty
    W->>A: MoveToLocation - the holding point + the SAME offset
    B-->>W: beached, empty
    W->>B: MoveToLocation - the holding point - the SAME offset
```
*Caption:* what the picture shows that prose hid — the strip is chosen ONCE, on the way in, and read again on the way back; nothing on the way back asks who else is alive.

| decision | reason |
|---|---|
| ⭐ one strip of water and beach per boat, `StripSpacingM` 25 m apart, centred on the lane | the proven way: landing craft run in line abreast, each in its own lane. 📐 With one beach point for all: the tracks closed in, the hulls touched at 24 s, and at 36 s RHIB 1 ran into the stern of RHIB 2 braking for the beach (~8 m/s); RHIB 2 lost 42 % of its health, flooded and sank 92 m short of the holding point |
| ⭐ the strips go to the boats in the ORDER they lie in across the run-in, ⛔ not by roster slot | by slot (centre, left, right) the tracks of three boats cross |
| ⭐ the strip is kept (`BoatWaveState.Strips`), ⛔ not worked out again for the way back | a boat lost on the beach would shift the others onto each other's strips |
| 25 m, not the launch's 15 m | room for a backed-off boat to turn. Aero's 15 m strips (`7e177509da`) were dropped because they still ended in a collision |
| ⭐ a boat weighs the water it displaces (`FrameContacts.DisplacementKg`: length × beam × draught × 0.5) | no boat type states a mass. 📐 Of two equal RHIBs the ramming one counted 20 t (a frame's default) and the other 1.5 t, so the one that was hit took 13 times the harm |
| ⏳ two small boats that DO meet still do not steer round each other (`OpenWaterSteer` is for ships, draught > 4 m) | not needed for a wave now; a row of its own when a scenario shows it |

Rails: `ShipToShoreTests.CE19052_AWavesBoats_RunInAndBack_EachOnItsOwnStrip_InTheOrderTheyLie` · `FrameContactTests.CE19052_ABoatWeighsTheWaterItDisplaces` · `CE5078_…` (equal hulls, equal harm). Scenarios: `sr-ship-raid-quiet`, `sr-raid-opposed`.

## 8. Scenarios — written FIRST *(scenarios/demos/naval/, the `coast` terrain; R = realism, strict; F = feature; outcomes as bands)*

| scenario | what | rows |
|---|---|---|
| `sr-river-transit` | 2 RHIBs + the gunboat from the sea up the river into a lake point | F each reaches the lake point before T · R never Aground · R never over land · F the gunboat leads (ahead of both) on the river |
| `sr-ship-raid-quiet` | the small ship launches 2 RHIBs; 2 squads land on an open beach and reach the beach exit | Water_And_Boats §10.6a rows 1–8 at raid scale (RHIBs, a platoon top commander) · F both RHIBs at the holding point after landing · ⭐ `2026-12-27` F2 judges each boat (both `Unloading` in one instant was a coincidence, R-3130) · R2 no RHIB is ever hurt (CE-19052) |
| `sr-raid-opposed` | the same against an MG team in a house above the beach; the gunboat covers | F the gunboat fires on the house while the RHIBs run in · R no gunboat round within danger close of a friendly · F it shifts (no round at the landing point) once a RHIB is within 200 m · F both squads past the exit · outcome band: the MG team suppressed / hit |
| `sr-call-for-fire` | a squad ashore meets a strongpoint and calls fire | F the gunboat fires on the strongpoint within 30 s of the request · R danger close |
| `sr-river-ambush` | a column ambushed from the river bank | F return fire within 3 s · R never stopped inside the kill zone · F all boats beyond it before T |
| `sr-gun-run` | a bunker hidden from every stand-off point | F the gunboat fires on it while moving > 8 m/s · F at least 2 passes |

## 9. Work

| id | lane | what | needs |
|---|---|---|---|
| ⭐ **CE-13125** | behaviors (+ coordinator rows) | **FIRST**: the six §8 scenarios and their checks — red until built | `coast` |
| ⭐ **CE-13126** | ⭐ **terrain** | the NAVIGATION scenarios first (`nav-sea-to-lake`, `nav-river-bends`, `nav-ship-too-deep`, `nav-around-island`, `nav-unreachable`, `nav-beach`) | `coast` |
| **CE-13127** | terrain | the water network is ONE (sea ↔ river ↔ lake), gaps fixed | CE-13092 |
| **CE-13128** | terrain | SR-6 the ship draught class | — |
| **CE-13129** | terrain | SR-5 a boat's move plans a path; no path ⇒ fails, reported | CE-13127 |
| **CE-13130** | terrain | `NavalMotionModel` follows the path | CE-13129 |
| **CE-13107** | terrain | beaching (moved from backend with the boat motion) | CE-13130 |
| **CE-13118** | backend | SR-2 the Assault RHIB type (bow MG station, 9 troop seats, DIS) | — |
| **CE-13116** | backend | SR-4 the small ship type (re-scoped from "a ship type") | — |
| **CE-13119** | unreal-ig | models for the Assault RHIB and the small ship | CE-13116, CE-13118 |
| **CE-13120** | behaviors | SR-7 `SupportAsset.Gunboat` answering FireSupport | — |
| **CE-13121** | behaviors | SR-8 `VehicleSupportByFire` for boats: a station on water, repositioning | CE-13117 |
| **CE-13122** | behaviors | SR-9 landing fires and the shift | CE-13121 |
| **CE-13123** | behaviors | SR-10 the firing pass — ✅ **BUILT `2026-12-23`** (§7d): `BoatSupportByFire`'s first ask finding no station turns to a pass on the water near the target that sees it (`FindGunRunWater`), braking into each end and turning out to seaward; the test ground is the `coast` COVE (terrain cross-lane edit, `NOTE_Behaviors_To_Terrain_Coast_Cove`). `sr-gun-run` PASS 5/5. Was ⛔ BLOCKED on a test ground (no spot on `coast` that only a close pass sees) | CE-13117, the cove |
| **CE-13124** | behaviors | SR-11 / SR-12 contact afloat, escort, holding | CE-13117, CE-13115 |

⭐ **Order for the raid path:** CE-13125 + CE-13126 (scenarios) → CE-13127…CE-13130 + CE-13107 (terrain: paths, beaching) + CE-13118 / CE-13116 (types) + CE-13115 (afloat ≠ on the ground) →
Water_And_Boats §10 at raid scale (CE-13107…CE-13112, a platoon top commander) → CE-13120…CE-13124. The company-scale landing (§10.6's LCM
scenarios) comes after.

## 9a. AS BUILT — CE-13118 / CE-13116, the two craft *(backend `2026-12-22`)*

| | |
|---|---|
| the Assault RHIB | **TKB 131**, DIS 1.3.225.18 (SISO Utility — ⚠ backend's pick: a patrol craft's category would give it the Swift's kit and zones), class `AssaultBoat`; **7.87 × 2.68, draught 0.4, top 2.08, 17 m/s, turn 35°/s** (CE-13178, the real US Navy 7 m RHIB of [unreal-ig's note](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Small_Boats.md), which also moves the seats and the MG mount; ⛔ SUPERSEDED: 11.0 × 3.4, draught 0.6, 25 m/s, 30°/s); GRP + tubes 2 mm, 300 health; seats: 0 coxswain · 1 bow gunner · 2 the bow MG station (±120°, worked by seat 1) · 3–11 nine troops — 12, the passenger buffer's width |
| ⭐ a new weapon | **TKB 628 `WeaponSystem_PintleMg`**, DIS 1.1.0.42.8: a CREWED 7.62 mm GPMG on a pintle (M240 class, NeedsOperator) — the RWS / robot MGs are uncrewed, so none fitted the SR-2 "gunner's seat" |
| the small ship | **TKB 132**, DIS 1.3.225.16 (SISO Auxiliary — ⚠ backend's pick), class `SmallShip`; 60 × 9.5, draught 3.0, 11 m/s, turn 4°/s; steel 10 mm, 6000 health; a bridge crew of two. Its RHIBs are a STOCK (CE-13109, behaviors' generic carrier stock), not seats |
| proof | `NedTkbBuilderCombatTests.CE13118_TheAssaultRhib_AndTheSmallShip_*` (red-proved: a troop seat dropped) |
| ⭐ CE-13108 — a boat created WITH its men (W&B §10.9 A3) | the boat's creation request carries a **`CarriedLoad(Men, SquadNetworkId)`** (`Hrot.Common.EntityCreation`, REQUEST-ONLY: `CreateEntityRequestSystem` takes it off the boat's components). Its men take the boat's FREE PASSENGER seats in seat order (`SeatPresets.LoadSeats`) and are spawned by the SAME seat-preset path as the type's crew (pre-allocated ids, `PresetSeatIntent`, the boat's side and owner), each with an `InitialUnitSubordinateIntent` naming the squad — resolved where the squad lives (`GenesisMaterializationSystem`, every tick: `UnitSubordinate` + the squad's roster). Men beyond the free seats are not created (a warning). Rail `CreateEntityRequestSystemTests.CE13108_*` (red-proved). ✅ the cluster proof (`2026-12-22`): `WeaponSystemsAcrossNodesTests.CE13108_*`, W&B §10.9 as built (⛔ SUPERSEDES 'no behaviour asks for it yet' — behaviors' `ShipToShore` does) |
| ⏳ | no visual family yet (the map draws them generic until CE-13119's models and ui's families); no body profile (hit whole) — a kit and zones come with the models |

## 9b. AS BUILT — CE-6579, the two craft in the 3-D map *(ui `2026-12-22`)*

| built | where |
|---|---|
| families `AssaultRhib` (class `AssaultBoat`, `1.3.*.18`) and `SmallShip` (class `SmallShip`, `1.3.*.16`); box kits of 13 and 15 named parts (≤ 16, so they can take damage parts later); their pictures in the entity atlas | `VisualFamily.cs` · `BoatKits.cs` · `Thumbnails/entities-2.jpg` |
| ⚠ not built: a sim body-parts table for either — rounds meet their hull box, not these parts | — |

## 10. Claim table

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| the water layer exists for boats | ✅ `RecastNavmeshFactory.cs:221-224` | ✅ NV-8 |
| boats do not path yet | ✅ Water_And_Boats §9b *"No path: a boat steers STRAIGHT"* | ✅ the same row: the next slice |
| connected water is one network | ⚠ follows if the bake covers every body as one surface — ⛔ not measured; CE-13117's rail proves it | ⛔ searched: no design states it |
| the Swift has two MG stations on gunner seats | ✅ §9a, `NedTkbBuilderCombatTests.CE13094_*` | ✅ the IG note |
| FireSupport is answered by the first free support asset | ✅ `SupportCommandBehavior.cs:95-135` | ✅ Command Chain §8d |
| a danger-close check exists | ✅ `AirAttackBehaviors.cs:1163` (`Endangering`) | ✅ Air Ops |
| support by fire for vehicles exists | ✅ `VehicleFightFromCoverBehavior.cs:76-120` | ✅ Platoon Attack |
| ⛔ assumed | that `VehicleSupportByFire`'s position pick can take a water point (it may pick by ground cover) — CE-13121 measures it first | — |
