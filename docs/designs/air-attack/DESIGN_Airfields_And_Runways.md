<!--STATUS
state: LIVE
updated: 2026-12-22
build-state: BUILDING — APPROVED 2026-12-22 (R-4430, R-4431); ⭐ the terrain / motion half (CE-13131…CE-13138, the `aero` lane) is BUILT: §16; the brains (CE-13139…13143), the editor (13144) and unreal (13145) are not
current-answer: ⭐⭐ §16 the AS-BUILT of the muscle half (OVERRIDES §3–§15 where it says so; the brain's interface is §16d) · §13 the runway a terrain feature + EQS (OVERRIDES AF-15 and §12a A12) · §19 going home · §18 OSM runways and a plane on bare ground · §14 the tasks · §15 the scenarios · §12 the review (12a folded; 12b R-1…R-5 approved) OVERRIDES §3–§9 · §3a the claim, replication and EQS rulings (OVERRIDE §4's conditions) · the whole file — §3 decisions · §4 the simple field (the user's question) · §5 classes · §6 sequences · §7 who runs what · §8 the scenario · §9 scenarios (first) · §10 work · §11 claim table
stale-below: nothing
known-rot: none
known-conflict: Air_Operations B9 ("planes do not land in v1 … runways and taxiing") and §6a's "a Ground waypoint … is flown over / ignored" — RETIRED for planes by AF-3 once built
related-designs:
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — medical and police helicopters returning to a station pad via ReturnToBase (§16, §18)
  - ../naval/DESIGN_Shipboard_Aviation.md — OWNS the framed runway: a runway that belongs to a FRAME (a carrier's deck) instead of the terrain, and the aircraft that lands on it
  - ../eqs-2/EQS_Design_v1.3_final.md — OWNS the query machinery (templates, flag bits §4.2, the shared answer) the runway queries plug into
  - ../modern-front/DESIGN_Drone_War_Behaviours.md — the drones' RETURN HOME and ENDURANCE, extended for planes (§12a B1)
  - DESIGN_Air_Operations.md — OWNS the aircraft route (§5: Ground waypoints, holds, ReleaseHold), the helicopter's take-off / landing in the motion model (§5b), FixedWingModel (§6a), the attack behaviours and the HQ's air assets
  - ../../DESIGN_Peek_And_Fire.md — §10.7 OWNS "first claim wins" (`CoverClaim`, the Since tie-break) — the rule the parking spot and the runway claim reuse
  - ../group-maneuvers/DESIGN_Command_Chain_Example.md — §8d the HQ's support requests answered by a free air asset
  - ../../DESIGN_Terrain_Import_UTM.md — the OSM import that can later bring `aeroway=runway`
  - ../structure-damage/DESIGN_Structure_Damage.md — OWNS what a strike does to a runway (a cratered runway is unusable: AF-11)
-->
# Airfields and runways — aircraft that take off, fly a task, return and land

🔒 **User, `2026-12-22`:** *"aircraft taking off and landing on a runway … a runway scenario where these maneuvers will be possible to demonstrate … the right
split between the brain and the muscle … aircraft can have a mission starting on the ground, it takes off, have some duties (attack somewhere, patrol
somewhere) and then it might return back to base, landing there. maybe HQ can coordinate that on the higher level, but landing and takeoff is something the
HQ likely does not need to control in detail - from their perspective it can be some simple instruction like a waypoint/request with 'on ground' flag"* ·
*"allow also for simplified single-runway field … without the need for a tower; they could park next to the runway at its end … the plane would be told what
runway it should be using in its takeoff and land instructions, and it picks a free parking spot next to the runway automatically by asking for it
(something like covers). would that work?"*

## 1. INVENTORY *(queries run `2026-12-22`)*

| query | found |
|---|---|
| grep `runway` (code, docs) | only a STRIKE TARGET KIND (`OrderDtos.cs:365`, `AirAttackBehaviors.cs:217`) and City Battle's "airfield" — a field point where the A-10 is parked and starts flying (`scripts/city_battle_scenario.py:189`) |
| Air_Operations §5 / §5b | ✅ a route waypoint `Kind = Ground` + holds; the HELICOPTER takes off and lands inside `RotorcraftModel` (TakingOff → Flying → Landing → Holding); the brain only releases a hold (`NavigationIntent.ReleaseHold`) |
| Air_Operations §6a, B9 | ⛔ `FixedWingModel` flies routes and circles the end; a Ground waypoint is flown over — *"v1: no runways"* |
| `NavigationPhase` (`NavigationComponents.cs:103-127`) | TakingOff 5 · Landing 6 · Landed 7 · Unloading 8 · Loading 9 — on the wire |
| `SupportAsset.StrikePlane` (`SupportCommandBehavior.cs:120, :430`) | ✅ the HQ tasks a free plane for FireSupport |
| `search_graph` `.*(Claim\|Reserv\|Occup).*` Class | `CoverClaim` (first claim wins, `CoverClaim.cs:17-32`) · `StationClaims` / `StationReservations` (possession) — no airfield claim |
| `TerrainFeature` kinds (`TerrainBlock.cs:39-48`) | House … Bridge, `Lane` 12 (a drawn road), `Ground` 13 … `Edit` 16 — no runway; authored as an entity + `EditablePolyline` |
| weather | ✅ wind in `WeatherConditions` / `WeatherField` |
| grep `ReturnToBase\|HomeBase\|Bingo` | ⛔ none |

## 2. The proven solution — how a fixed-wing aircraft uses a field

**Departure:** taxi to the runway's holding point, line up on the centreline, take-off roll to the rotation speed, lift off, climb straight ahead on the
runway heading to a safe height, then turn on course. **Arrival:** join the circuit (downwind, base, final) or fly a straight-in approach — an attack
aircraft often does; on final the aircraft is lined up on the extended centreline and descends on a ~3° glide path; flare, touch down in the first third,
brake, leave the runway, taxi to parking. **The wind** decides the runway end: take off and land INTO it. **An uncontrolled field** (no tower) works by a
simple common rule: one aircraft on the runway at a time, a landing aircraft has priority, everyone announces what he is doing and keeps clear of the
others; an aircraft that finds the runway blocked on final **goes around** and tries again. ⭐ **Adopted**, both the uncontrolled field (first) and,
later, the towered field with taxiways — the second is the first plus a controller. ⛔ Not adopted: instrument approaches, radio phraseology, fuel planning
beyond a time / ammunition limit.

## 3. Decisions *(⭐ coordinator leans, for the user)*

| # | decision | why | rejected |
|---|---|---|---|
| **AF-1** | **a RUNWAY is a terrain feature**: `TerrainFeature.Kind = Runway` + a 2-point `EditablePolyline` (threshold A → threshold B) + its width; the terrain levels and paves the strip; the two ENDS are named by their heading (*09* / *27*) | one placed-feature concept, drawn like a road lane; every node has it | an airfield entity type · a runway as a texture |
| **AF-2** | ⭐ **a runway ALONE is a usable field** (the user's simple field): no tower, no taxiways, no authored parking | user | requiring a full airfield model first |
| **AF-3** | **the instructions are route waypoints**, the existing vocabulary: a route that STARTS parked by a runway ⇒ take off from it; a **Ground** waypoint on a runway ⇒ land on it; the waypoint names the runway and, optionally, the END; ⛔ lifts B9 for planes | user: "a waypoint/request with 'on ground' flag"; the helicopter already works this way | new take-off / land orders beside the route |
| **AF-4** | **the end**: as given; else the one INTO the wind; no wind ⇒ the end that needs the shorter join from where the aircraft is (deterministic) | doctrine | always end A |
| **AF-5** | **the MUSCLE flies every manoeuvre** (`FixedWingModel`, on the SimHost): taxi, line-up, roll, rotate at Vr, climb-out on the runway heading to ~150 m before turning on course; arrival: a join to a final approach gate ~4 km out on the extended centreline, a 3° glide path, flare, touchdown, braking, vacate to the parking side, taxi to the given spot, stop (Landed); the numbers per type in `FlightParamsDto` (Vr, approach speed, glide angle, braking, taxi speed) | frame-by-frame motion, the same for every pilot — where the helicopter's landing already is | the brain steering an approach by waypoints (too coarse, a second copy of the helicopter's logic) |
| **AF-6** | the muscle's **go-around** is its own safety reflex: at ~30 m on final, a body on the runway ⇒ climb out on the heading, fly the circuit, re-approach; reported on `NavigationStatus` | a physical check on what is really on the strip | the brain judging every approach |
| **AF-7** | ⭐ **parking "like covers"**: generated, not authored — a row of spots beside each runway END (the side away from the strip, spaced by the type's wingspan); the BRAIN picks the nearest free spot of its landing end and **claims** it (first claim wins, the `CoverClaim` rule with its Since tie-break) and hands it to the muscle as the Ground waypoint's stop point; a spot found taken ⇒ the next | user: "picks a free parking spot … by asking for it (something like covers)" | authored parking for the simple field · the muscle choosing (it has no picture of other brains' claims) |
| **AF-8** | ⭐ **the runway without a tower — the uncontrolled-field rule, as a CLAIM**: an aircraft claims the runway from line-up until it is 500 m beyond the far end, or from the approach gate until it has vacated; ONE live claim per runway; a LANDING claim wins over a take-off claim; ties by the claim's Since. A departing aircraft HOLDS at its spot (the existing route hold) until the brain sees the runway free and releases it (`ReleaseHold`) | the doctrine of an uncontrolled field; the claim is the same mechanism as AF-7 | a mandatory tower behaviour in every scenario |
| **AF-9** | **the HQ is unchanged**: it gives a task (Strike, AirPlatformAttack, a patrol route); a PARKED plane is a free asset and takes off first; each aircraft has a **home runway** (the one it started at, or set in the scenario) | user: the HQ does not control take-off and landing | the HQ ordering departures |
| **AF-10** | **return to base** (brain, behaviors): when its task ends, its ordnance is spent, or a time limit passes, the aircraft writes a route ending in a Ground waypoint on its home runway (AF-3) with a claimed spot (AF-7) — a `ReturnToBase` task usable in a mission plan too | — | the HQ sending it home |
| **AF-11** | a runway CRATERED by a strike (Structure_Damage) is closed: no claim granted, an arriving aircraft diverts to another runway or circles | a runway is already a strike target kind | ignoring damage |
| **AF-12** | ⏭ **later, the same claims**: the full field — taxiways (a ground route network), authored parking, a TOWER behaviour on an airfield entity that grants the runway claims instead of first-claim-wins; the OSM `aeroway=runway` import; helicopters may use the runway's spots | the simple field is a strict subset | a second system for big airports |

## 3a. The claim, replication and EQS — ✅ user `2026-12-22` (R-4430)

🔒 User: *"ok"* (AF-1…AF-12, the flight manoeuvres to terrain) · *"id space is not full, there are holes."* · *"can same component as for the cover be used
for claiming parking spots and runway?"* · *"we still practically have just one brain node so replication is not mandatory for now - lets skip that part."*

| # | decision | ⛔ overrides |
|---|---|---|
| **AF-13** | ⭐ **ONE claim component — `CoverClaim`, extended** with `Use` (Cover · Parked · TakeOff · Landing) and `RunwaySince`: a plane's `Hide` = its parking spot, its `Peek` = the runway threshold it is using (= `Hide` when it uses none — the stance-peek trick); airfield claims carry a long `Until`; a LANDING claim beats a TAKE-OFF claim, then the older `RunwaySince`, then the lower entity index. A soldier's cover pick skipping a point within 1.5 m of a parked plane's spot is correct (the plane is there) | §4's "measure the id space; prefer extending CoverClaim" — the id space has holes (user), but one claim concept wins anyway (ruling 9) |
| **AF-14** | **no replication now** — every brain runs on ONE node, so brain-local claims see each other. ⏭ Later (a second brain node, or a player-flown plane using a field): replicate only the airfield claims (`Use` ≠ Cover), on change — the `DroneStock` precedent; cover claims stay local (they change every tick) | §4's first condition |
| **AF-15** | **no EQS** for the simple field: the runway is given, the end is a rule, the spots are ≤ 16 points from `RunwayGeometry` (nearest unclaimed). Reading the runway is reading a replicated scenario entity, not the terrain (R-4405 holds). ⏭ EQS is the tool for two later cases: a full field's spots chosen on several criteria (a spots generator + the existing tests, claims filtered after, as for cover) and an IMPROVISED airstrip search (straight, flat, clear — a new generator and tests) | — |

## 4. The simple field — ✅ it works *(⛔ its two conditions are SUPERSEDED by §3a AF-13 / AF-14)*

| the user's idea | ⭐ how it works | the condition |
|---|---|---|
| no tower | each aircraft claims the runway itself (AF-8); landing first; ties deterministic | ⚠ the claims are BRAIN-LOCAL (like `CoverClaim`, never replicated) — so all aircraft that share a runway must have their brains on one node. True for the CGF node today; a player-flown plane (its brain elsewhere) must see the claims ⇒ replicate them when manual flying uses a field |
| park next to the runway's end, no authored spots | spots generated from the runway's geometry at each end (AF-7) | the ground there must be flat enough — the terrain levels a pad at each end with the strip (AF-1) |
| told which runway | the runway (and optionally the end) is on the take-off and land waypoints (AF-3) | — |
| picks a free spot by asking, like covers | a query over the generated spots + first claim wins (AF-7) | ⚠ the claim needs a component id — the production id space was measured FULL on `2026-12-21` (Water_And_Boats §9b); measure first, and prefer extending `CoverClaim` to a general spot claim (one claim concept) over a new id |

## 5. Classes

```mermaid
classDiagram
  class TerrainFeature { <<existing>> + Kind Runway }
  class EditablePolyline { <<existing>> threshold A to B }
  class RunwayGeometry { <<NEW, shared>> ends, headings, gates, generated spots }
  class FixedWingModel { <<existing muscle>> + taxi, take-off, approach, landing, go-around }
  class FlightParamsDto { <<existing TKB>> + Vr, approach speed, glide, braking, taxi speed }
  class RoutePlan { <<existing>> Ground waypoint + runway and end }
  class NavigationIntent { <<existing>> ReleaseHold }
  class NavigationStatus { <<existing>> phases + GoAround }
  class SpotClaim { <<CoverClaim generalised>> spot or runway, Until, Since }
  class AirfieldUse { <<NEW brain steps>> pick end, claim runway, claim spot, release hold }
  class ReturnToBase { <<NEW task>> route home ending on the runway }
  class SupportCommand { <<existing HQ>> tasks a free plane }
  class AirfieldTower { <<LATER AF-12>> grants runway claims }
  TerrainFeature --> EditablePolyline
  RunwayGeometry ..> TerrainFeature : built from
  FixedWingModel --> RunwayGeometry
  FixedWingModel --> FlightParamsDto
  FixedWingModel --> RoutePlan
  FixedWingModel --> NavigationStatus
  AirfieldUse --> RunwayGeometry
  AirfieldUse --> SpotClaim
  AirfieldUse --> NavigationIntent
  ReturnToBase --> AirfieldUse
  ReturnToBase --> RoutePlan
  SupportCommand ..> ReturnToBase : after the task
  AirfieldTower ..> SpotClaim
```

*What the picture shows that prose hid:* the muscle never sees another aircraft's intentions — it reads only the runway's geometry, its own route and the
release bit; every coordination (which end, which spot, whose turn) is a claim between brains, the same mechanism soldiers use for cover. ⭐ One geometry
class (`RunwayGeometry`) is shared by both sides, so the brain's chosen spot and the muscle's taxi end agree by construction.

## 6. Sequences

### 6a. A sortie from the simple field

```mermaid
sequenceDiagram
  participant H as HQ - SupportCommand
  participant B as the plane's brain
  participant C as claims
  participant M as FixedWingModel - SimHost
  H->>B: Strike X - a free parked plane
  B->>B: runway end into the wind
  B->>C: claim the runway
  C-->>B: granted - no landing claim live
  B->>M: route from the spot - take-off, then to X
  M->>M: taxi, line up, roll, rotate, climb out
  M-->>B: TakingOff then Following
  B->>C: release the runway past 500 m
  B->>M: the attack - existing behaviours
  B->>B: task done - ReturnToBase
  B->>C: claim a free spot at the landing end
  B->>C: claim the runway at the approach gate
  B->>M: route ending Ground on the runway, stop at the spot
  M->>M: approach gate, 3 deg glide, flare, touchdown, brake
  M->>M: vacate, taxi to the spot, stop - Landed
  B->>C: release the runway, keep the spot
```

### 6b. Two aircraft, one runway, no tower

```mermaid
sequenceDiagram
  participant A as plane A - landing
  participant D as plane D - departing
  participant C as runway claim
  A->>C: claim - landing, at the gate
  D->>C: claim - take-off
  C-->>D: refused - a landing claim is live
  D->>D: hold at its spot
  A->>A: lands, vacates
  A->>C: release
  D->>C: claim again
  C-->>D: granted
  D->>D: release hold, line up, take off
```

## 7. Who runs what

```mermaid
graph TD
  subgraph CGF["CGF brain node"]
    HQ["SupportCommand - tasks a plane"]
    BR["the plane's brain: AirfieldUse, ReturnToBase, the attack"]
    CL["SpotClaim - brain-local, first claim wins"]
  end
  subgraph SIM["SimHost"]
    FW["FixedWingModel - taxi, take-off, landing, go-around"]
  end
  RG["RunwayGeometry - from the replicated runway feature, every node"]
  HQ --> BR
  BR --> CL
  BR --> FW
  FW --> RG
  BR --> RG
```

*Caption:* nothing new is scheduled: the brain steps run in the plane's existing brain, the procedures inside the existing motion model; the runway
reaches every node as a terrain feature does today.

## 8. In a scenario

| what | how |
|---|---|
| the runway | a terrain feature *Runway* drawn as a line (threshold to threshold) with its width — the editor's line tool, like a road lane |
| the aircraft | placed parked beside a runway end (or anywhere on the ground — its first route taxis it to the nearest end) — its home runway is that one, or set |
| what it does | ① an HQ (`SupportCommand`) with the plane in its roster: a FireSupport launches it, it returns by itself; ② or a mission plan on the plane: *Depart* (optional — any airborne task from the ground takes off first) → *Strike X* → *Patrol route* → *Return to base* |
| no tower, no spots, no airfield behaviour | ✅ none needed (AF-2, AF-7, AF-8) |

## 9. Scenarios — written FIRST *(`scenarios/demos/air/af-*`; R = realism, strict)*

| scenario | rows |
|---|---|
| `af-takeoff` | F airborne (`Airborne`) before the far threshold · R never on the ground off the strip / pad at > taxi speed · R lift-off at ≥ Vr · F on the runway heading until 150 m |
| `af-landing` | F touchdown inside the first third · F stopped before the far end · F stopped at a spot beside the landing end (`near` ≤ 5 m) · R never below the glide path by > 30 m on final |
| `af-sortie` | parked → take-off → strike a point → return → land → park: F the bomb's impact near X · F Landed at the home runway before T |
| `af-two-planes` | two planes depart and return on one runway: R never two aircraft on the strip at once · F different spots · F both Landed |
| `af-go-around` | a truck crosses the runway as the plane is on final: F a GoAround phase · F lands on the next approach · R never on the ground with the truck on the strip |
| `af-wind` | the same landing with the wind from the east, then the west: F the landing end flips |
| `af-hq-sortie` | an HQ's FireSupport launches a parked A-10: F it takes off, attacks, returns and parks with no plan authored on it |

## 10. Work *(approved; filed after the independent review)*

| lane | what |
|---|---|
| behaviors (+ coordinator rows) | ⭐ **FIRST** the §9 scenarios and their cues (red until built) |
| terrain | AF-1 the Runway feature (levelled, paved strip + end pads), `RunwayGeometry` (ends, headings, gates, generated spots) |
| ⭐ **terrain** (user `2026-12-22`; backend is busy) | AF-5 / AF-6 the fixed-wing procedures in `FixedWingModel`, `FlightParamsDto` additions, the A-10's numbers |
| behaviors | AF-7 / AF-8 / AF-13 the claims (`CoverClaim` + `Use`, `RunwaySince`), `AirfieldUse`, AF-9 / AF-10 `ReturnToBase`, a parked plane as a free asset, AF-11 a closed runway |
| ui | the Runway in the editor's feature palette; the take-off / land fields on a waypoint (runway, end) |

## 11. Claim table

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| take-off / landing live in the motion model, the brain only releases holds | ✅ `RotorcraftModel`, Air_Operations §5b | ✅ B7 |
| planes ignore Ground waypoints today | ✅ `FixedWingModelTests.B9_*` | ✅ B9 "v1: no runways" — runways were always the next step |
| the HQ tasks a free plane | ✅ `SupportCommandBehavior.cs:120, :430` | ✅ Command Chain §8d |
| "first claim wins" exists, deterministic under parallel brains | ✅ `CoverClaim.cs:17-32` (Since tie-break) | ✅ Peek_And_Fire §10.7 |
| claims are brain-local, never replicated | ✅ `CoverClaim.cs` remarks | ✅ Squad design §2 |
| no runway, airfield, or return-to-base exists | ⛔ grep + `search_graph` (claims) found none; coverage could not be checked | ⛔ searched `docs/`: runways only as strike targets |
| ⛔ assumed | that a runway can be a `TerrainFeature` kind without a new component (a kind byte + the polyline + width in `Pad`) — terrain measures it first | — |

## 12. Independent review `2026-12-22` — what changes *(read-only reviewer; spot-checked: `FixedWingModel.cs:37` (a down plane just stops), no `TerrainFeature` translator in `Hrot/Network`, `RouteSource.cs:19` (holds Unload / Pickup / Rope / Drop only), `RemotePilotBehavior.cs:175` (drones already return home))*

⭐ **These rows OVERRIDE §3–§9 where they differ.**

### 12a. Folded — corrections inside the approved idea

| # | finding | ⭐ the design now says |
|---|---|---|
| A1 | a plane on the ground cannot exist: `Airborne = 0` only on a crash, and a down plane is frozen (`FixedWingModel.cs:37`) | the rotorcraft rule (`RotorcraftModel` StaysDown / OnGear): `Airborne = 0` on its gear while parked, taxiing and rolling, 1 from lift-off; only a dead or gearless body is frozen. A rail |
| A5 | a long `Until` outlives a dead plane — a crash on final would block the runway | ⛔ no long `Until`: the claim keeps cover's short TTL and is REFRESHED every brain tick (the brain ticks while parked); a dead plane's claim lapses in 2 s. Row: shoot down the lander, the departer still leaves |
| A6 | a plane refused the runway at the gate cannot stop | a muscle ORBIT at the gate until released; the runway is claimed before the gate with room to enter the orbit |
| A7 | no hold kind for "wait for the runway" | `RouteHold.Clearance` appended (a wire enum, said so); ⛔ never reuse Unload |
| A8 | `DroneImpactSystem` skips every collision in TakingOff / Landing (a 4 km approach through hills) and a taxiing plane crashes at once | a `Taxiing` phase appended; the ground exemption narrowed to "on the strip or a pad, below 10 m"; a taxiing plane meets vehicles like a vehicle |
| A9 | the ground-avoidance reflex (`Steer3D.cs:156-160`) would pull up on a 3° approach | suppressed in the procedure stages, as the helicopter's landing does |
| A10 | taxi, roll and braking cannot go through the route compile (1.3 km corners) or the stall clamp | the procedures have their own geometry (from `RunwayGeometry`) and speed law, outside `AirPath`; the follower's stages gain them; a re-task mid-roll finishes the roll first |
| A12 | the runway never reaches the brain node (terrain features travel as a compiled overlay; the brain must not read terrain, R-4405) | ⭐ the RUNWAY ENTITY is replicated to every node (feature + line + width + the usable-spot mask terrain bakes); both sides build `RunwayGeometry` from that entity only |
| B1 | return-home and endurance exist for drones (`RemoteMode.ReturnHome`, `FlightParamsDto.EnduranceSeconds`) | ⭐ EXTEND them for planes (ruling 9) — ⛔ no second ReturnToBase / time limit |
| B2 | the home runway must be saved | an unmanaged, saved `HomeRunway` component (the id space has holes — user); after a load the brain re-claims the spot it stands on |
| B3 | `CoverClaim` gains fields | `Use` defaults to Cover (0) so the vehicle cover writer that overwrites the whole struct stays right; the layout change alters recorded bytes — old recordings named |
| B4 | the spot life is undefined | spots LATERAL to each end, a stated clearance from the edge (never under the approach or climb-out); the departure spot is released at lift-off; all full ⇒ the lander takes the other end's pad; a plane departing from the far end taxis on the runway under a runway claim |
| B5 | AF-8 says "claim from line-up", §6a "claim at the spot" | ⭐ claimed at the spot, BEFORE taxiing, held through line-up and climb-out |
| B6 | AF-11's cratered runway has no producer (Structure_Damage S4 not built) | AF-11 ⏸ blocked on S4 |
| B7 | helicopters unaddressed | v1: helicopters keep today's landing anywhere and do not use runway claims |
| B8 | §9 rows need cues that do not exist (glide error, touchdown point, lift-off speed, inside a rotated strip) | the motion model PUBLISHES them (`FlightLog`'s event precedent: lift-off, touchdown, go-around with speed and point); `af-sortie`'s timing row is an outcome band (R-3130) |
| C1 | demo terrains are 2 × 2 km at most — a strip plus a 4 km gate does not fit | the `af-*` terrain is sized for it (terrain lane: a field terrain ≥ 8 × 4 km, or the gate scaled per type) |
| C2 | a 1.2 km strip is not one flat Z | a graded strip (longitudinal gradient ≤ 1.5 %) |
| C3 | nothing checks the runway against the type | the editor warns: strip shorter than the type's take-off / landing run, an obstacle under the approach or climb-out |
| C4 | the type numbers are not given | per type in `FlightParamsDto`: Vr ≈ 1.15 × stall, approach ≈ 1.3 × stall (A-10: stall 60 ⇒ Vr 69, approach 78 m/s), glide 3°, take-off and landing runs |
| C5 | the obstacle after 30 m on final | below 30 m the plane lands and brakes; a collision is then a real outcome |
| C6 | gusty wind flips the end | a tailwind / calm threshold (≤ 3 m/s ⇒ keep the active end) and hysteresis; the end is fixed while any claim lives |
| D | build `RunwayGeometry` in the brain's serial pre-pass; picking allocation-free; a plane placed off a pad | as said; the editor places planes on a pad |

### 12b. ✅ The design-level points — APPROVED as leaned by the user `2026-12-22` (*"agreed"* ×4, *"approved"*)

| # | point | lean |
|---|---|---|
| **R-1** (A2, A11) | every attack is a POINT order, and brains have never created routes — "a route that starts parked" and "the brain writes a route home" do not fit | ⭐ the procedures live in the INTENT: any order to a parked plane starts the departure in the muscle (runway from `HomeRunway`, the end from the brain); going home is a `Land(runway, end, spot)` intent — no route entity. Authored routes keep the Ground-waypoint meaning for scenarios drawn by hand |
| **R-2** (A3) | a claim keyed by a POINT lets a lander on 09 and a departer on 27 meet head-on | ⭐ the claim names the RUNWAY (an id), and the runway's ACTIVE END is set by the first claimant and followed by every later one while any claim lives |
| **R-3** (A4) | "landing beats take-off" would pre-empt a take-off already rolling | ⭐ a take-off claim is COMMITTED from line-up (never pre-empted); a lander meeting it orbits at the gate; a release only one tick after the claim still wins (the cover tie pattern); rails at 1 / 4 / 8 threads |
| **R-4** (A13) | the HQ would task a plane that is landing, taxiing, or empty | ⭐ the field stages and going home are BUSY; a plane with no ordnance is not free; a TURNAROUND: rearmed after N s parked (N per type, ~10 min) |
| **R-5** (B) | a home runway blocked for good ⇒ an endless orbit | ⭐ after 5 min at the gate the plane DIVERTS to the nearest other runway, else reports and keeps orbiting until its endurance ends |

## 13. The runway stays a TERRAIN FEATURE; the brain finds runways and spots through EQS — ✅ user `2026-12-22` (R-4431)

🔒 User: *"Terrain features travel only as a built terrain layer, and the brain mustn't read terrain - correct, and brain usually uses EQS to find them.
Are we making runway an entity just because we do not want to ask the muscle from the brain? … runway need terrain work (leveling...) and best also
defining in the scenario as many other terrain features."* · *"Yes, Keep the runway a terrain feature and have the brain find runways and spots via EQS."*

⛔ **SUPERSEDES** AF-15 ("no EQS for the simple field") and §12a A12 ("the runway entity is replicated"); §5's `RunwayGeometry` is now SimHost-side
(terrain) only — the brain sees runways as EQS results.

| # | decision |
|---|---|
| **AF-16** | the runway is authored in the scenario like any terrain feature and COMPILED into the terrain overlay (Terrain_Authoring C-2 / C-3: every node loads it) — graded, paved, with its pads; the compiled terrain keeps a RUNWAY TABLE (both thresholds, width, length, pads) for the SimHost's code |
| **AF-17** | ⭐ the brain asks through EQS, solved on the SimHost (`EqsSolverSystem`, the Muscle): a **runway-ends generator** (each runway's two thresholds as a pair, with its length) and a **parking-spots generator** (the pads' spots that are flat and clear of buildings, trees and bodies, from the real terrain); a **runway-usable test** (closed when cratered, once Structure_Damage S4 exists). One-off queries at departure and at the start of the return — never per frame |
| **AF-18** | a runway is NAMED by its two threshold points (canonical order): the brain's claims key on them (two brains get the same points ⇒ the same key, R-2 of §12b), the land / depart intent carries them, the muscle matches them to its runway table (nearest within 5 m); the plane's saved `HomeRunway` holds them |
| **AF-19** | claims stay a brain-side filter AFTER the EQS answer, as for cover |
| **AF-20** | ⏭ later through the same seam: a runway created at run time as a terrain edit (engineers building a strip, like today's craters and dug holes); the improvised-airstrip search as one more generator |

## 14. The work — tasks with success conditions *(filed `2026-12-22`; ⭐ the scenarios of each lane FIRST)*

| id | lane | task | ✅ done when |
|---|---|---|---|
| **CE-13131** | ⭐ terrain | **FIRST — the motion scenarios** (§15 S1–S5) on the airfield terrain, red until built; the cues they need (§15 ⚠) | committed, each row's cue parses, red for the right reason |
| **CE-13132** | terrain | **the `airfield` test terrain**: ≥ 8 × 4 km, two runways (a second for the divert), one on sloping ground (grading), a building and trees near one pad (spot filtering), open approaches; a scenario wind setting | loads in the editor and a `--mode all` cluster; the runways' compiled table holds both |
| **CE-13133** | terrain | **AF-1 / AF-16 the runway feature**: `TerrainFeature` kind *Runway* (a drawn line + width) compiled into the overlay — a graded strip (longitudinal gradient ≤ 1.5 %), paved, lateral pads at both ends; the runway table on every node; scenario save / load round-trip | a rail: the strip's surface within the gradient and level across; the table identical on every node; save / load keeps it |
| **CE-13134** | terrain | **AF-17 the EQS seam**: the runway-ends generator, the parking-spots generator (flat, clear of buildings / trees / bodies, lateral with a clearance from the edge, deterministic order), the runway-usable test (a stub until S4); the encoding of a runway end in `EqsResult` (a pair of thresholds + its length) | rails: both thresholds of each runway returned in a fixed order; no spot within 10 m of a building or tree; the same answer on two nodes |
| **CE-13135** | terrain | **a plane ON THE GROUND** (§12a A1, A8): `Airborne = 0` on its gear (the rotorcraft rule), a down plane is frozen only when dead or gearless; `NavigationPhase.Taxiing` appended; `DroneImpactSystem` exempts the ground only on the strip or a pad below 10 m, and a taxiing plane meets vehicles | rails: a parked A-10 given an order moves; a taxiing plane stops for a truck; a plane flying an approach through a hill crashes |
| **CE-13136** | terrain | **the DEPARTURE** (AF-5, §12b R-1): any order to a parked plane taxis it (strip and pads only) to the active end, holds (`RouteHold.Clearance`, appended to the wire) until `ReleaseHold`, lines up, rolls, rotates at Vr (1.15 × stall), climbs on the heading to 150 m, then flies the order; GCAS off in the procedure; publishes a LIFT-OFF event (speed, point) | S1's rows pass |
| **CE-13137** | terrain | **the LANDING** (AF-5, AF-6, §12a A6, A9, C5): a `Land` intent (the two thresholds, the end, the spot) — join to the gate (~4 km, or scaled to the terrain), orbit at the gate while held, 3° glide, flare, touchdown in the first third, brake, vacate to the spot's side, taxi to the spot, park; a body on the strip above 30 m ⇒ GO-AROUND, below ⇒ land and brake; publishes TOUCHDOWN and GO-AROUND events | S2, S3 and S4's rows pass |
| **CE-13138** | terrain | **the type numbers** (§12a C4): `FlightParamsDto` + Vr, approach speed, glide angle, take-off and landing runs, braking, taxi speed, turnaround seconds; the A-10's values (stall 60 ⇒ Vr 69, approach 78 m/s) | a TKB rail; the editor reads the runs (CE-13144) |
| **CE-13139** | ⭐ behaviors | **FIRST — the brain scenarios** (§15 S6–S10), red until built | as CE-13131 |
| **CE-13140** | behaviors | ⭐ *as built `2026-12-22` (the rule): `CoverClaim.Use` / `RunwaySince` / `RunwayA,B` + `RunwayClaims` (`Hrot.AI.Behaviors/Brains/RunwayClaims.cs`) — older holds, same tick ⇒ landing, then the lower index; every force; active end = the holder's Peek; the writer comes with CE-13141* · **AF-13 the claim**: `CoverClaim` + `Use` (default Cover), `RunwaySince`, the runway key (AF-18); short TTL refreshed every brain tick; landing beats take-off, a take-off COMMITTED from line-up, the active end set by the first claimant, release one tick after the claim still wins | rails at 1 / 4 / 8 threads (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`); the cover rails unchanged; S7 passes |
| **CE-13141** | behaviors | **the plane's airfield use**: the EQS queries (AF-17), the end (into the wind; ≤ 3 m/s keeps the active end; hysteresis), the spot claim, `HomeRunway` (unmanaged, saved) and re-claiming the spot after a load; releases the hold when the runway claim wins | S6 passes; a save mid-sortie reloads with the plane re-claiming its spot |
| **CE-13142** | behaviors | **going home** (§12a B1, §12b R-5): the drones' return home and endurance EXTENDED to planes (⛔ no second copy); triggers: task done, ordnance spent, endurance; after 5 min held at the gate ⇒ divert to the nearest other runway | S9 passes; the drone return-home rails unchanged |
| **CE-13143** | behaviors | **the HQ** (§12b R-4): the field stages and going home are BUSY; a plane with no ordnance is not free; rearmed after its turnaround parked | S8 passes |
| **CE-13144** | ui | **the editor**: *Runway* in the terrain-feature palette (draw a line, set the width); a warning when the strip is shorter than a placed type's take-off or landing run, or an obstacle stands under the approach / climb-out; a plane placed on a pad; the `HomeRunway` field | a rail per warning; the runway drawn shows its pads |
| **CE-13145** | unreal-ig | the gear and taxi drawn from `Airborne` / the phases; the lift-off and touchdown sounds on those events | a NOTE back with the as-built |

⭐ **Order:** CE-13131 + CE-13139 (scenarios) → CE-13132, CE-13133, CE-13138 → CE-13134, CE-13135 → CE-13136, CE-13137 → CE-13140, CE-13141 →
CE-13142, CE-13143; CE-13144 / CE-13145 alongside once CE-13133 lands.

## 14b. CE-13141 — the plane's airfield use, designed *(behaviors `2026-12-22`; build-state: READY-TO-BUILD — the claim rule CE-13140 and `HomeRunway` already built)*

📐 **INVENTORY** (`2026-12-22`): ⚠ the graph predates aero's merge (no runway class found) — grep: `RunwayClaims` / `RunwayClaimKey` / `HomeRunway` (behaviors,
built) · `EqsRunway`, `FindRunways`, `FindParkingSpots`, `RunwayEndsGenerator`, `RunwayUsableTest`, `ParkingSpotsGenerator`, `SpotClearTest` (aero, EQS) ·
`NavigationIntent.RunwayEnd` / `.ReleaseHold`, `FieldProcedure`, `FieldStage`, `RunwayLog`, `Airfields` (aero, motion) · `WeatherConditions.WindFromDeg`
(the scenario's wind). ⛔ No end-into-the-wind rule exists anywhere (searched `Motion/`, `Spatial/Eqs/`); the motion node with no `RunwayEnd` picks its own.

```mermaid
classDiagram
  class AirfieldUseSystem { <<NEW, behaviors, CgfLogicPack, serial>> per fixed-wing plane: ask, pick the end, claim, write the intent }
  class AirfieldAsk { <<NEW, per plane EQS child sensor>> FindRunways from the plane / FindParkingSpots at the runway }
  class RunwayEndRule { <<NEW, pure>> into the wind, at most 3 m/s keeps the active end, hysteresis }
  class RunwayClaims { <<built CE-13140>> Holder · Holds · Beats }
  class CoverClaim { <<built>> Use · RunwaySince · RunwayA/B · Peek = the end }
  class HomeRunway { <<built>> RunwayA/B }
  class NavigationIntent { <<aero>> RunwayEnd · ReleaseHold }
  class FindRunways { <<aero, EQS>> runway pairs }
  class FindParkingSpots { <<aero, EQS>> free spots }
  AirfieldUseSystem --> AirfieldAsk : asks, reads once
  AirfieldUseSystem --> RunwayEndRule : the end
  AirfieldUseSystem --> RunwayClaims : who holds it
  AirfieldUseSystem --> CoverClaim : writes its OWN
  AirfieldUseSystem --> NavigationIntent : RunwayEnd + ReleaseHold on its OWN plane
  AirfieldUseSystem ..> HomeRunway : the runway, else the nearest answered
  AirfieldAsk ..> FindRunways
  AirfieldAsk ..> FindParkingSpots
```
*What the picture shows: ONE new system and one pure rule; everything it reads or writes already exists. The brain reads no terrain (R-4405): runways and
spots come from aero's EQS queries, the holder from last tick's claims.*

```mermaid
sequenceDiagram
  participant S as AirfieldUseSystem (plane P)
  participant E as EQS (FindRunways / FindParkingSpots)
  participant C as RunwayClaims (last tick's claims)
  participant N as NavigationIntent (P's own)
  participant M as motion node (FixedWingModel)
  S->>E: ask once (runways near P, or HomeRunway's)
  E-->>S: the runway's two thresholds
  S->>C: Holder(runway)? its active end
  S->>S: the end = holder's, else into the wind (RunwayEndRule)
  S->>N: RunwayEnd = the end (with the order)
  S->>S: CoverClaim Use TakeOff (or Landing), RunwaySince kept, Until = now + TTL
  M-->>N: phase AwaitingClearance (holds off the strip)
  S->>C: Holds(P)?
  S->>N: ReleaseHold = true
  M-->>S: TakingOff, then airborne past the far end - or Landed and vacated
  S->>S: the claim kept ONE tick more, then Until = 0 (released)
```

```mermaid
graph TD
  CGF["CgfLogicPack (the brain node)"] -->|registers, serial, after the order executors| AUS[AirfieldUseSystem]
  AUS -->|writes| NI["NavigationIntent (replicated, Brain to Muscle)"]
  NI -->|read each tick| FW["FixedWingModel (motion node)"]
  AUS -->|writes, brain-local| CC[CoverClaim]
  ED["the editor: Brain + Muscle in one world"] -.->|same pack| CGF
```
*Who calls it each frame: the CGF pack on the brain node — the editor and every split cluster alike; the motion node never reads a claim (AF-14).*

| rule | value | basis |
|---|---|---|
| which planes | a FIXED-WING body (its `Locomotion` class) that is parked, taxiing, holding, or has a `Land` intent | AF-9, R-1 |
| the runway | `HomeRunway` when set; else the nearest the EQS answers (the one it stands at); a `Land` order naming a threshold wins | AF-9, §16d |
| the end | the live holder's end while anyone holds the runway (R-2); else into the wind — the threshold the wind blows FROM the far end toward; wind ≤ 3 m/s keeps the last active end; a 20° band of hysteresis | §14 row, R-2 |
| the claim | `TakeOff` from the order until 500 m past the far end; `Landing` from the gate until vacated (AF-8); `Until = now + 3 s`, refreshed each brain tick; released one tick after it last won (R-3) | AF-8, R-3 |
| release | `ReleaseHold = RunwayClaims.Holds(P)` every tick (a level, as the route hold is) | §16d, Air Ops §9b |
| the spot | `FindParkingSpots` at the landing end, the nearest unclaimed; a `Parked` claim on it (`Hide` = the spot) — ⏳ second slice | AF-7 |
| ⛔ parallel | serial system; it writes only its own plane's claim and intent; reads last tick's claims (a total order, `RunwayClaims`) | the parallel rule |

🔨 **As built, step ② (`2026-12-22`, `AirfieldUse.cs`)** — deviations from the table above, each for a measured reason:
- **the claim lives until the climb-out ends** (the motion node's `TakingOff` phase, which covers the roll and the climb to 150 m), not "500 m past the far
  end" — the brain has the phase, not the strip's geometry. A go-around's climb (also `TakingOff`) starts no take-off claim.
- **no 20° / last-end hysteresis**: calm (≤ 3 m/s, the motion node's `CalmMps`) ⇒ the nearer threshold, as the motion node does. The holder's end still wins (R-2).
- **one wind rule**: `Airfields.IntoWind(world, a, b)` — the motion node's private `IntoWind` now calls it (cross-lane edit in aero's `FixedWingModel.Airfield.cs`).
- **two passes**: all claims, then all releases — so two planes ordered on one tick never both get the runway, whichever the loop meets first.
- **the end is un-named when the claim ends** (a later landing must not inherit a take-off end: the motion node's approach reads it and would wait for a release nobody gives).
- **the runway is learned while parked** (an EQS ask before any order): the motion node reads `RunwayEnd` once, at departure.
- **step ③ landing half** (same day): a `Land` order names its end AT ONCE (the motion node reads it once, when the approach starts) with the claim written
  but not live (`Use = Landing`, `Until = now`); it goes live within `GateClaimMetres` = gate + 2 km of the threshold (so it has won before the gate, where the motion
  node asks for the release once a circuit) and stays live until the plane taxies more than 25 m off the centreline, or parks. A named end is never moved.
  ⏳ Without a `HomeRunway` (or a cached runway within 3 km) a landing names nothing — the motion node picks, as before; the EQS ask from the order's
  destination is not built. ⏳ The spot claim (`FindParkingSpots`, `Parked`) is not built.
- Rails: `RunwayClaimsTests.CE13141_*` (Hrot.SimHost.Tests).

⏭ **Build order:** ① `RunwayEndRule` (pure, rails) → ② `AirfieldUseSystem` take-off half (ask, end, claim, intent, release) — S7 / S10 keep passing → ③ the landing half + the spot (FindParkingSpots, the `Parked` claim) → ④ a save mid-sortie reloads with the plane re-claiming its
spot (B2).

## 15. Feature test scenarios — the regression set *(`scenarios/demos/air/af-*`, the `airfield` terrain; R = realism, strict; F = feature; O = outcome band, never blocking (R-3130); ⚠ = a cue the scenario task adds)*

| # | scenario | setup | pass conditions |
|---|---|---|---|
| **S1** | `af-takeoff` | an A-10 parked on runway 1's west pad, ordered to a point 6 km east | F ⚠ a LIFT-OFF event before the far threshold · R lift-off speed ≥ Vr · R `never` on the ground off the strip / pads above taxi speed · F heading within 5° of the runway's until 150 m above it *(⚠ `2026-12-26`: read as the END of the climb-out stage. The check waited for 155 m, which a plane that levels at its 120 m cruise passes only when it circles at its point: it passed by a few seconds' timing, then not)* · F `near` the point before T |
| **S2** | `af-landing` | an A-10 airborne 8 km out, a `Land` on runway 1 | F ⚠ a TOUCHDOWN event inside the first third · R on final, `never` more than 30 m below the 3° path · F stopped before the far threshold · F parked: `field` Airborne == 0 and `near` a pad spot ≤ 5 m before T |
| **S3** | `af-go-around` | S2 with a truck driving onto the strip as the A-10 passes 200 m | F ⚠ a GO-AROUND event · F a TOUCHDOWN on the next approach · R `never` on the ground with the truck on the strip |
| **S4** | `af-wind` | S2 twice: the wind from the east, then the west (8 m/s) | F the touchdown end flips with the wind (the touchdown point near the east threshold in one run, the west in the other) |
| **S5** | `af-ground` | a parked A-10 ordered off while a truck crosses its taxi line | R `never` a collision with the truck · F lift-off before T |
| **S6** | `af-sortie` | a parked A-10 with a mission plan: Strike a point 5 km away → return to base | F the bomb's impact `near` the point · F TOUCHDOWN on its home runway · F parked on a pad · O back before T |
| **S7** | `af-two-planes` | two A-10s parked at one runway: one lands while the other is ordered off | R `never` two aircraft on the strip at once · F the lander touches down before the departer lines up, OR the departer is airborne before the lander passes the gate (a committed take-off) · F different spots |
| **S8** | `af-hq-sortie` | an HQ with a parked A-10; two FireSupport requests 2 min apart | F the first launches it (lift-off), it attacks, returns and parks · F the second is answered only after the turnaround (no lift-off before it) |
| **S9** | `af-divert` | the home runway blocked by a vehicle for good; a second runway 3 km away | F the A-10 holds at the gate, then diverts · F TOUCHDOWN on the second runway after ≥ 5 min of holding |
| **S10** | `af-shot-down` | a lander shot down on final while another plane waits to depart | F the departer lifts off within 10 s of the lander's destruction (the claim lapsed) |

## 16. AS-BUILT — the terrain and motion half *(`aero` lane, CE-13131…CE-13138)*

### 16a. The runway

```mermaid
classDiagram
  class TerrainFeature { <<existing>> + Kind Runway 17, Pad = width }
  class FeatureExpander { <<existing>> + Runway: 7 parts }
  class TerrainRunway { <<NEW>> A, B, Width, Spot(end,k), HeightAt, OnPaved, Matches }
  class TerrainWorld { <<existing>> + Runways, surface Paved }
  class GroundPatches { <<existing>> + mode Grade }
  class FindRunways { <<NEW EQS template>> pairs of thresholds }
  class FindParkingSpots { <<NEW EQS template>> clear spots of a runway }
  class EqsSolverSystem { <<existing>> + the share key holds the context point }
  TerrainFeature --> FeatureExpander : compiled into the overlay
  FeatureExpander ..> GroundPatches : strip and pads, one plane
  FeatureExpander ..> TerrainRunway : fits
  TerrainWorld "1" *-- "*" TerrainRunway
  FindRunways --> TerrainWorld
  FindParkingSpots --> TerrainWorld
  EqsSolverSystem --> FindRunways
  EqsSolverSystem --> FindParkingSpots
```

*What the picture shows that prose hid:* there is ONE runway object (`TerrainRunway`), built with the merged world; the grading, the paving, the queries and the plane all read it, so the spot a query answers is the spot a plane parks on.

| | as built |
|---|---|
| **the plane under it** | the strip AND both pads share one plane: level across, ≤ 1.5 % along, the least-squares line of the natural ground — no step to taxi over (⛔ deviates from "a graded strip + pads", which could step) |
| **the pads** | on the RIGHT of A→B (A = smaller X, then Y), 160 × 65 m at each threshold, 6 spots 25 m apart, 45 m from the strip's edge |
| **paving** | a surface type `Paved` (drives as a road, radiates as asphalt), ⛔ not a road: no traffic is routed over it |

### 16b. The queries

`FindRunways` answers PAIRS: both thresholds of a runway side by side in canonical order, nearest runway first; read them with `EqsRunway.TryReadPair`. A solid standing on the strip removes both. `FindParkingSpots` takes one threshold as its context point
and answers that runway's spots clear by 10 m of buildings and trees and with no body on them. ⭐ Found on the way: two askers with DIFFERENT context points shared one cached answer (`EqsSolverSystem`'s share key left the point out) — fixed for every query.

### 16c. The plane

```mermaid
stateDiagram-v2
  [*] --> Parked
  Parked --> Taxi : an order
  Taxi --> HoldShort : beside the strip
  HoldShort --> Taxi : released and the strip is free
  Taxi --> LineUp
  LineUp --> Roll : strip free, run long enough
  Roll --> LineUp : a body ahead, below 0.6 Vr
  Roll --> ClimbOut : Vr
  ClimbOut --> Flying : 150 m
  Flying --> Join : Land, or a route ending on the ground
  Join --> GateHold : not cleared
  Join --> Final : cleared
  GateHold --> Final : released, next time round
  Final --> GoAround : at 30 m, strip not free or a bad approach
  GoAround --> Join : 150 m
  Final --> Rollout : touchdown
  Rollout --> TaxiIn
  TaxiIn --> Parked : pivots to face the strip
  Join --> Flying : re-tasked
  GateHold --> Flying : re-tasked
  Final --> Flying : re-tasked above 30 m
```

```mermaid
sequenceDiagram
  participant B as Brain
  participant I as NavigationIntent
  participant M as FixedWingModel.OnField
  participant T as TerrainWorld.Runways
  participant S as NavigationStatus and RunwayLog
  B->>I: Land, RunwayEnd = a threshold, FinalDestination = a spot
  M->>T: the runway and end within 5 m of RunwayEnd
  M->>S: Landing while joining
  M->>S: AwaitingClearance at the gate
  B->>I: ReleaseHold (the claim won)
  M->>S: Landing, then Touchdowns + 1
  M->>S: Taxiing, then Arrived / Landed
```

```mermaid
graph TD
  AM[AirMotionModule - SimHost and editor muscle] --> AMS[AirMotionSystem - PostSimulation]
  AM --> DIS[DroneImpactSystem]
  AMS -->|each owned body, each frame| FW[FixedWingModel]
  FW --> OF[OnField - FixedWingModel.Airfield.cs]
  OF --> AF[Airfields - runway table, who is on the strip]
  DIS --> AF
  EQS[EqsSolverSystem - SimHost] --> Q[FindRunways, FindParkingSpots]
```

*What the pictures show that prose hid:* the muscle never needs the brain to be safe — "is the strip free" is asked by the plane itself before it enters and at 30 m on final; the brain's release only ADDS a reason to wait. Nothing here is a new system.

| decision | as built | ⛔ deviates from |
|---|---|---|
| events | **`RunwayLog`**, a recorded component on the plane (counts, speed and point of lift-offs, touchdowns; go-arounds) | §12a B8 "publishes events" — a field cue reads it directly, a replay keeps it, and no reader can miss it |
| the intent | mode `Land` = 10; **`RunwayEnd` = ONE threshold**, which names the runway and the end at once; `FinalDestination` = the spot; both on the wire | §14 "the two thresholds, the end, the spot" |
| nobody named a runway | the muscle takes the nearest one and the end into the wind (component > 3 m/s), else the end its pad or its shorter join gives; it waits for nobody's release | — |
| the join | the shortest arc–straight–arc at its turn radius to a gate 4 km out, so it arrives exactly on the line | "join to the gate" |
| braking | derived: approach² ÷ (2 × landing run) — not a second number to keep consistent | §12a C4's braking value |
| touching the ground | a plane never crashes on the strip or a pad below 10 m, and always elsewhere, in every phase; rolling above 15 m/s it is wrecked by a body it meets | §12a A8 (narrower) |
| refusals | a strip shorter than the take-off run, or than 300 m + the landing run ⇒ `FailedUnreachable`, warned once | §12a C3 (the editor's warning is CE-13144) |
| not modelled | crosswind, abort above 0.6 Vr, a bent wreck sliding on; a parking plane pivots on the spot | — |

### 16d. ⭐ What a brain does with it *(CE-13140…13142)*

| to | write |
|---|---|
| take off when given the runway | the task's own order + `RunwayEnd` = the threshold to roll from; `ReleaseHold` when the claim wins. The plane waits OFF the strip, phase `AwaitingClearance` |
| ⚠ when to name it | WITH the order: the plane reads `RunwayEnd` when it starts the departure or the approach. A later change crosses the wire, but only a new order makes a plane already under way use it |
| go home | mode `Land`, `RunwayEnd`, `FinalDestination` = the claimed spot, `ReleaseHold` when the claim wins. Not released ⇒ it circles at the gate, `AwaitingClearance` |
| know where it is | `NavigationStatus.Phase`: Taxiing · AwaitingClearance · TakingOff · Landing · Landed; `RunwayLog` (motion node) for what happened |
| divert | a new `Land` order naming another runway, any time above 30 m |

## 17. AS-BUILT — the editor half *(`ui` lane, CE-13144, `2026-12-22`)*

📄 Mockup: [`runway-editor.svg`](runway-editor.svg) (`scripts/gen-runway-editor-mockup.py`).

```mermaid
classDiagram
  class TerrainPickCatalog { <<existing>> + Earthworks Runway, a Line }
  class TerrainDrawOptions { <<existing>> + IsRunway, Height = width }
  class TerrainFeatureDetailsView { <<existing>> + Width, Length, Ends, warnings }
  class ScenarioProblems { <<existing>> + Runway, RunwayNotBuilt }
  class RunwayChecks { <<NEW, the one owner>> UsesRunway, PlacedPlanes, Check, Text, RunwayOf }
  class Airfields { <<existing>> + LongEnoughToTakeOff, LongEnoughToLand }
  class FixedWingModel { <<existing muscle>> }
  class RunwayParking { <<NEW>> Find(cursor) = the nearest free Spot }
  class EntityPlacementGizmo { <<existing>> + parkSnap }
  class ScenarioSpawnAdapter { <<existing>> hands a runway plane the snap }
  class HomeRunway { <<behaviors' CE-13141>> RunwayA, RunwayB }
  class HomeRunwayOps { <<NEW, the editor's one writer>> Of, Set, Find, Name }
  class HomeRunwayDetailsView { <<NEW>> the pick }
  HomeRunwayDetailsView --> HomeRunwayOps
  EntityPlacementGizmo --> HomeRunwayOps : born parked
  HomeRunwayOps --> HomeRunway
  TerrainPickCatalog --> TerrainDrawOptions
  TerrainFeatureDetailsView --> RunwayChecks
  ScenarioProblems --> RunwayChecks
  RunwayChecks --> Airfields
  FixedWingModel --> Airfields
  ScenarioSpawnAdapter --> EntityPlacementGizmo
  EntityPlacementGizmo --> RunwayParking
  RunwayParking --> TerrainRunway
```

*What the picture shows that prose hid:* the editor's "too short" warning and the muscle's refusal are ONE rule (`Airfields`), and the Details tab and the Problems window are two readers of ONE check.

| §14 done-when | as built | rail |
|---|---|---|
| *Runway* in the terrain-feature palette | Earthworks ▸ *Runway*: drawn as a line (its first and last points are the thresholds), the draw panel sets the width (the feature's `Pad`, no second field); not snapped to roads or walls | `TheRunwayAuthoringTests.CE13144_TheRunway_…`, `TerrainDrawPanelFrameRail.CE13144_…` |
| the drawn runway shows its pads | ✅ already: the compiled `paved` surfaces are drawn by the 2-D plan and the 3-D mesh — measured live, no outline added | — |
| a warning when the strip is shorter than a placed type's run | `TakeOffShort` (strip < take-off run) · `LandingShort` (strip < 300 m + landing run), one line per placed type, in the runway's Terrain tab and the Problems window | `RunwayChecksTests.CE13144_AStrip…` (red-proved), `TerrainFeatureDetailsViewTests.CE13144_…` |
| … or an obstacle under the approach / climb-out | **the surface:** from EACH threshold outward along the extended centreline, at the threshold's height, rising at tan(glide) (the shallowest placed plane's, 3° with none), strip width + a 10 % splay, out to 150 m high. Obstacles: solids (buildings, walls, lone trees, clutter) and woods (ground + canopy); the worst per end. ⚠ The bare ground is not checked | `RunwayChecksTests.CE13144_AnObstacle…` |
| — | a placed runway the terrain did not build (< 300 m or < 10 m wide) is listed too | `…_TheScenarioProblems_…` |
| a plane placed on a pad | within 60 m of a FREE spot (no body within 12 m) the ghost stands on it and the click parks it there, nose along the pad's end; Ctrl = free. Only a fixed-wing type with gear | `…CE13144_APlaneNearAPad_…`, `…TheAdapter_…` |
| the `HomeRunway` field | **Home runway** tab of Details for a fixed-wing type with gear (edit mode): a pick of the terrain's runways, named by the placed feature (`name · 09/27 (700 m)`), or *none (the one it starts at)* = the default component. A plane placed on a pad spot is BORN with that runway (a birth has no earlier choice; later picks are the author's). Written only by `HomeRunwayOps` (AF-18 canonical key, one undo step). ⛔ SUPERSEDES *"NOT built"* | `TheRunwayAuthoringTests.CE13144_TheHomeRunway_…` (red-proved: key as drawn; includes the save / load), `…APlaneNearAPad_…` (born with it, Ctrl: not), `TerrainFeatureDetailsViewTests.CE13144_APlanesHomeRunwayTab_…` (frame; red-proved) |
| ⭐ `2026-12-24` (ui, CE-6630, found walking tutorial T19) | the tab is offered for a **helicopter** too (`LocomotionClass.Rotorcraft` — *Return to base* fits it and fails with no home), and its pick lists the terrain's runways **plus the framed ones** — a carrier's flight deck, posed where she is (`HomeRunwayOps.Runways` = `FramePoses.RunwaysWith`, the list the air step and EQS read); `Find` takes the world for a deck home. Rail `TheRunwayAuthoringTests.CE6630_*` (both arms red-proved) |

⚠ **Found, not fixed:** an aircraft parked on the ground in the editor is drawn half sunk (its reference point is the centre of gravity, placed at the ground; the muscle lifts it onto its gear only when the sim runs) — true of the existing Shift-parked placement and of `af-takeoff`'s authored A-10 too.

## 18. AS-BUILT — runways from OSM, and a plane on bare ground *(`aero` lane, CE-13152, CE-4272, `2026-12-22`)*

```mermaid
graph TD
  OSM["OSM way aeroway=runway"] --> RR["RunwayRules NEW<br/>join split ways, width, cut to the area"]
  RR --> GF["ground/ground.geojson<br/>a GroundFeature, mode runway"]
  HAND["authored by hand"] --> GF
  GF --> TFW["TerrainFolderWriter<br/>hrot.features: kind Runway, pad = width"]
  TFW --> BF["BaseFeatures.Expand, on load"]
  SCN["a runway drawn in a scenario"] --> FE
  BF --> FE["FeatureExpander.Runway (§16a)<br/>strip, pads, paving"]
  FE --> TAB["TerrainWorld.Runways"]
```

*What it shows:* the terrain's own runway and a drawn one meet at ONE maker; nothing expanded is stored. *(Existing before: everything but `RunwayRules`; the same path already carried a terrain's trenches, CE-12022.)*

| rule | why |
|---|---|
| ways sharing an end node, within 5° of one direction, are one runway | a mapper splits it at a displaced threshold or a change of surface |
| width = OSM `width`; else 30 m for grass / earth / gravel, 45 m otherwise | the usual widths |
| left out: under 300 m inside the area, `surface=water`, a runway mapped only as an area | no strip a plane can use, or no centreline |
| ⚠ a cached extract fetched before this has no `aeroway` in it | the Overpass query did not ask for it: fetch the area again |

⭐ **CE-4272 — a plane standing still on its gear is PARKED on any ground**, not only beside a runway (§16c said "by a runway"): placed on a bare field an A-10 used to fly off its spawn point at once and crash into the ground it stood on. With no runway within reach it stays; an order to fly is refused once (`FailedUnreachable`). Rail `AGroundSpawnedPlane_StaysParkedAndWhole_WithNoRunwayAnywhere`.

## 19. GOING HOME — a plane's return, the divert, the turnaround *(`aero` lane, CE-13142, `2026-12-22`; build-state: BUILT — as-built §19a)*

📐 **INVENTORY** (grep; the graph was not indexed this session, so every "none" below is grep-only): `RemoteMode.ReturnHome` (a remote-piloted drone's stick mode: a straight line to a hover point), `DroneReconBehavior`'s home stage (a leg to the launch point) — neither lands on a runway · `DroneBattery` + `DroneBatterySystem` (the one endurance, muscle-owned) · `SopActions.DoWhenIdle` / `React` (the SOP rows) · `AirfieldUseSystem` (the runway claim, §14b) · `FindParkingSpots`, `FindRunways` · `MoveToExecutor.WriteIntent` (`NavigationBackend.FlyerIndoors` already picks another intent mode there). No brain code gives a `Land` order; nothing rearms an aircraft.

```mermaid
classDiagram
  class PlaneSop { <<NEW, default SOP of the fixed-wing types>> fuel or ordnance out - React · idle in the air - DoWhenIdle }
  class ReturnToBase { <<NEW behaviour>> spot · land · divert · turnaround }
  class AirfieldUse { <<existing, behaviors; cross-lane edits>> the home noted at take-off · a divert's runway wins · Hide = the spot }
  class CoverClaim { <<existing>> Use · RunwayA/B · Peek the end · Hide the spot }
  class HomeRunway { <<existing>> }
  class DroneBattery { <<existing, grows>> a plane's fuel too }
  class MoveToExecutor { <<existing, grows>> NavigationBackend.AirfieldLanding - mode Land }
  class FixedWingModel { <<existing>> §16c }
  PlaneSop --> ReturnToBase : starts
  ReturnToBase --> MoveToExecutor : one landing move
  ReturnToBase ..> HomeRunway
  ReturnToBase ..> CoverClaim : reads the spots others hold, writes its own on a divert
  ReturnToBase ..> DroneBattery : refuels at the end of the turnaround
  AirfieldUse --> CoverClaim
  AirfieldUse --> HomeRunway
  MoveToExecutor ..> FixedWingModel : NavigationIntent
```
*What it shows: one new behaviour and one SOP; the landing itself, the claim and the endurance are the existing ones, extended (ruling 9).*

```mermaid
sequenceDiagram
  participant S as PlaneSop
  participant R as ReturnToBase
  participant E as EQS
  participant A as AirfieldUse
  participant M as FixedWingModel
  S->>R: idle in the air with a home, or fuel / ordnance out
  R->>E: FindParkingSpots at the home runway
  E-->>R: spots - the first no other plane's claim holds
  R->>M: Land, FinalDestination = the spot
  A->>M: RunwayEnd, ReleaseHold - the claim (§14b)
  alt 5 min near the gate and still not down (R-5)
    R->>E: FindRunways
    R->>A: own claim names the nearest OTHER runway
    R->>M: a new Land order there
  end
  M-->>R: Arrived - parked
  R->>R: the turnaround (per type, 600 s): refuelled and rearmed, then done
```

```mermaid
graph TD
  TKB["the fixed-wing types' DefaultSop"] --> SOP["PlaneSop - the SOP tick, every 0.2 s"]
  SOP --> BR["the brain phase ticks ReturnToBase"]
  BR --> EX["the locomotion executors: Land intent"]
  EX --> AUS["AirfieldUseSystem - same tick, after them"]
  AUS --> MU["FixedWingModel on the motion node"]
```
*Who calls it each frame: the CGF pack's SOP and brain phases — the editor and every cluster alike. A plane with no home runway runs none of it: the rows are false.*

| decision | reason |
|---|---|
| the home is noted when a plane first claims a runway to take off, unless the scenario set one | AF-9: "the one it started at" |
| a spot is taken when another plane's `Landing` or `Parked` claim holds it (`Hide`); a body standing there is already out of the EQS answer | one component, no second claim |
| the 5 minutes count from first coming within the claim distance of the gate, whether it is held there or keeps going around | a blocked strip gives go-arounds, not a hold: S9 |
| no other runway ⇒ it keeps trying at home | R-5 |
| a plane's fuel is `DroneBattery`, by the type's `EnduranceSeconds`; it turns for home at 20 % | the drones' reserve |
| ⛔ rejected: a system that writes the plane's intent | it would fight whatever behaviour runs |

### 19a. AS-BUILT *(`2026-12-22`, CE-13142 and CE-13143)*

The three diagrams above are what was built. What the build added or changed:

| point | as built |
|---|---|
| who gets `PlaneSop` | the F-16, the MiG-29 and the A-10 (`NedTkbCatalog`). The C-130 has no flight model yet (CE-13159) |
| the spot | if the spot question is not answered in 10 s it lands with no spot named |
| the divert | not below 60 m above the runway (committed to the landing); the claim is written by the plane itself, and `AirfieldUse` keeps a live landing claim's runway instead of the home's |
| the turnaround | the fuel refills on the ground by `DroneBatterySystem` over the type's turnaround; the weapons are rearmed once, at its end |
| ⚠ what never diverts | a plane whose AUTHORED route ends on a runway flies its own landing, with no claim and no divert ⇒ it goes round for ever on a blocked strip. Found by the first `af-divert` run; **CE-14000**. The scenario's plane now goes home by its SOP; its check rows are unchanged |
| the HQ (CE-13143) | `SupportCommandBehavior`: a FireSupport goes to the helicopter, the drone team, the battery, then a **strike plane** (never for smoke). `PlaneReady` is false while `ReturnToBase` runs (the turnaround included), while it taxies, waits for clearance, takes off or lands, and with no ordnance left ⇒ the request waits |

Scenarios: S6 `af-sortie` 5/5 (bomb 84 s, touchdown 272 s, parked 373 s) · S9 `af-divert` 3/3 (runway 2 at 417 s). S8 `af-hq-sortie` is not passing yet. Rails: `ReturnToBaseTests`, `RunwayClaimsTests`, `CE13143_…`.

## 20. HELICOPTERS AT A FIELD *(`aero` lane, CE-13150, AF-12, `2026-12-22`; build-state: BUILT)*

📐 **INVENTORY** (grep; the graph was not indexed this session, so "none" is grep-only): `RotorcraftModel` — a move to a point ON THE GROUND already comes down and lands (CE-3778) · `FindParkingSpots` — clear spots of a named runway · `CoverClaim` with `ClaimUse.Parked` — declared by CE-13140, written by nobody · `ReturnToBase` (§19). ⇒ no motion code and no new behaviour: going home serves a helicopter too.

```mermaid
classDiagram
  class ReturnToBase { <<existing, grows>> spot · claim · land · turnaround }
  class CoverClaim { <<existing>> Use Parked · Hide the spot · Until · Since }
  class FindParkingSpots { <<existing EQS>> }
  class RotorcraftModel { <<existing>> a ground point is a landing }
  class RunwayClaims { <<existing>> TakeOff and Landing claims only }
  ReturnToBase --> FindParkingSpots
  ReturnToBase --> CoverClaim : a helicopter writes its own
  ReturnToBase ..> RotorcraftModel : one ordinary move
  RunwayClaims ..> CoverClaim : never sees a Parked one
```
*What it shows: the helicopter's claim is on the SPOT; the runway's queue does not know about it.*

```mermaid
sequenceDiagram
  participant H as helicopter - ReturnToBase
  participant E as EQS
  participant C as the claims of others
  participant M as RotorcraftModel
  H->>E: FindParkingSpots at the home runway
  E-->>H: clear spots
  H->>C: the first one nobody holds
  H->>H: Parked claim, refreshed each tick while it flies
  H->>M: move to 30 m over the spot
  M-->>H: there
  H->>M: move to the spot - straight down
  alt another chose the same spot in the same tick
    H->>H: a plane, the older claim, then the lower index keeps it - else choose again
  end
  M-->>H: Landed - turnaround
```

```mermaid
graph TD
  O["an order or a scenario: ReturnToBase + HomeRunway"] --> BR["the brain phase ticks it"]
  BR --> EX["the locomotion executors: MoveTo"]
  EX --> RM["RotorcraftModel on the motion node"]
  AUS["AirfieldUseSystem"] -. "fixed-wing only: never touches it" .-> RM
```
*Who calls it each frame: as §19. No helicopter type has it in its standing orders yet: it is given.*

| decision | reason |
|---|---|
| no spot free ⇒ it stays where it is and asks again | a helicopter has no runway to fall back on; it can hover |
| no divert | it does not wait for a strip |
| two moves: over the spot, then down on it | a point move goes to the point's height at once: sent to the ground from 2 km, both UH-60s skimmed into it at 70 m/s about a kilometre short (first run of `af-heli-park`) |
| a body with no flight model fails the order | the static UH-60 (400) has no `NavigationIntent`; the MoveTo executor threw and ended the program |
| the claim lapses once it is down | a body on a spot is already out of the EQS answer |
| ⛔ rejected: a second behaviour for helicopters | the same three steps (ruling 9) |

Scenario: `af-heli-park` — two UH-60s go home at the same moment, an A-10 on the first spot: each on its own free spot, never standing on the strip.

⭐ **Found walking tutorial T82** *(drone, `2026-12-27`)*: **CE-15031** — `Airfields.Ahead` looked 2 s ahead at a crossing body's own movement while the plane needs 4 s to stop from taxi speed, so a jet stopped with its nose
on a crossing jeep's track (7.6 m between centres); it now looks as far ahead in time as its reach at that speed (2–5 s). **CE-15029** — a plane put on a parking spot (any aircraft born *on the ground* or on a deck) stands on
its gear: `SpawnLevels.Apply` adds `FlightGround.RestHeightOf`. Keys: `tut-82-busy-airfield`, `tut-82b-shot-down`, `tut-82c-ground-traffic`.

## ⭐ CE-14033 — **ui's geometry is NOT the cause: it is the AUTHORED runway** *(aero, `2026-12-25`)*

### 1. The reproduction attempt, and what it rules out

⭐ `RunwayProcedureTests.CE14033_APlaneOnTheBEndPad_Departs` places a plane at **ui's exact snapped offset** — 12.5 m in from the **B** end, **67.5 m** off the
centreline, **facing back down the strip** — on this fixture's 2 km runway, and orders it away:

```
CE14033_APlaneOnTheBEndPad_Departs        ✅ PASS   (it taxis and lifts off)
AParkedPlane_TaxisAndTakesOff  ×3         ✅ PASS   (already covered Spot(1, 4))
```

| ⛔ ruled out | |
|---|---|
| **the END** | pad 1 was already covered and green |
| **the OFFSET** | ui's 12.5 / 67.5 m works here |
| **the HEADING** | facing back down the strip works here |

⇒ 🔒 **The difference is ui's AUTHORED runway** — a Terrain-toolbar strip on terrain `airfield` whose pads are `TerrainFeature` Kind 17 — **not where the
aeroplane stands on it.**

### 2. ⭐ What that points the next measurement at

⭐ Compare the AUTHORED runway's own fields against a constructed one: **`TakeOffRunAvailable`, `PadRun`, `SpotsPerPad`, the A/B order as the two clicks set it**
(ui clicked **(2400,1100) then (4400,1100)**, so **A is west and B is east** — and it is the **B**-end pad that fails).
⚠ `LocomotionChannel.Status = Failure` **at once**, with `FieldProcedure` never leaving stage None, says the refusal happens **before** the procedure starts —
⛔ and `Depart`'s `Refuse` never runs, so **nothing is logged**, which is its own small defect.

⛔ **No cause named.** ⭐ The rail stays as the control: whatever is wrong is in the authored strip, because the geometry alone departs.

### CE-14033 — the AUTHORED runway OBJECT is not the difference either *(aero, `2026-12-25`)*

⭐ `CE14033_AnAuthoredStrip_HasTheSameDepartureFieldsAsAConstructedOne` builds ui's strip **the authored way** (`TerrainRunway.Fit`, what the Terrain toolbar
uses) from their two clicks **(2400,1100) → (4400,1100)** and compares it with a constructed twin:

```
Length · HalfWidth · PadRun · SpotsPerPad · TakeOffRunAvailable · LandingRunAvailable   ✅ all equal
the end order the clicks set (A west 2400, B east 4400)                                 ✅
every Spot(end, k) within 0.5 m                                                          ✅
```

| ⛔ now ruled out | |
|---|---|
| the end · the offset · the heading | the earlier departure rail |
| **the authored runway OBJECT** | this one — `Fit` and the constructor agree on everything a departure reads |

⇒ ⭐ **What is left is OUTSIDE the `TerrainRunway`**: the terrain's own pads (`TerrainFeature` Kind 17) that ui's toolbar lays down, or the ground beneath the
strip on terrain `airfield`.

⭐ **The slope was the stated gap, and it is now closed**: the same rail fits a third strip to **rising ground** (1 in 100, as `airfield` gives it) and its
`Length`, `PadRun`, `SpotsPerPad`, `TakeOffRunAvailable` and end order all match the flat one, while `B.Z > A.Z` as it must. ⇒ 🔒 **the `TerrainRunway` is
identical whether it is constructed, fitted flat, or fitted to a slope** — the object is fully cleared.

## ⭐⭐ CE-14000 DEPENDS ON CE-14035 — **its lean would not fix its own symptom** *(aero, `2026-12-25`)*

### The two rows, read together

| row | what it says |
|---|---|
| **CE-14000** (aero, `2026-12-22`) | *a hand-drawn landing route never diverts*: a plane whose authored route ends on a runway flies **its own** landing, not `ReturnToBase`, so it claims nothing and never diverts. 📐 Evidence: *"`af-divert` first run: a truck on the strip ⇒ **it went around for 900 s**"*. ⭐ Lean: **hand a route's last leg to `ReturnToBase`** |
| **CE-14035** (ui, `2026-12-25`) | *a plane that goes around never diverts*, **even on `ReturnToBase`**: each go-around makes `Land` fail ⇒ the SOP restarts the behaviour ⇒ `GateSince` resets ⇒ the 300 s clock never elapses |

### 🔒 The dependency

⛔ **CE-14000's lean hands the landing to `ReturnToBase` — the very path CE-14035 shows does not divert when it goes around.** ⇒ **building CE-14000 first would
move the aeroplane onto a mechanism with the same symptom**, and its `DONE WHEN` — *"an authored landing route on a blocked strip lands on the other runway"* —
**could not be met**.

⭐⭐ **And the two were found independently**: CE-14000's *"went around for 900 s"* on a blocked strip and ui's *"`GoArounds` 2 → 3 → 5, never diverts"* are the
same behaviour seen from two different entry paths. ⇒ 🔒 **one underlying defect, sighted twice** — which raises the confidence that the go-around clock, not the
route handling, is the root.

### ⭐ What this changes

| | |
|---|---|
| ⭐ **order the work: `CE-14035` first** | its decision (does the clock survive a restart? — `DECISIONS_Aero` §2, lean **A**) must land before CE-14000's lean is worth building |
| ⭐ **and CE-14000's gate gets easier** | once a go-around keeps the clock, *"lands on the other runway"* becomes reachable — ⛔ before that it is not |
| ⚠ **unverified** | I have NOT re-run `af-divert` to confirm CE-14000's 900 s observation still holds; it is quoted from its own row |
