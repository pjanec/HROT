<!--STATUS
state: LIVE
updated: 2027-01-01 (§6h.1 the boarding numbers in the TKB, CE-13418) · 2026-12-31 (§6b the searchlight, CE-13411) · 2026-12-15 (§6f CE-2575: a fight may hold the crew's smoke, behaviors) · 2026-11-19
build-state: READY-TO-BUILD — ✅ APPROVED by the user `2026-11-18` ("approved, fold both into the design", R-4296): VA-1…VA-12, LK-1…LK-7, with §3a (partial damage, how expressed) and LK-7 (effect categories + the DIS munition type); ids fixed at dispatch — `2026-11-18`: components 290 `VehicleOpenings` · 291 `VehicleLights`; descriptors 243 · 244 (`HANDOFF_Coordinator_To_Backend_Vehicle_Appearance.md`)
current-answer: §1 inventory · §2 the proven solution · §3 decisions · §3a partial damage, how expressed · §4 components and TKB · §5 UML · §6 slices · §6a hatches, doors, ramps as built (VA-S2) · §6b lights as built (VA-S3) · §6c partial damage and the kill kind as built (VA-S1) · §6d rotors and engines as built (VA-S4) · §6e smoke dischargers as built (VA-S5) · §6f pop smoke as built (behaviors) · §7 the shared look library (CE-4671) · §7a effect categories · §7b LK-S1 as built (Hrot.Look, EffectRules) · §7d CE-4670 our 3-D map draws openings + lights, the station's H / U (ui, as built)
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - ../motion-models/DESIGN_Motion_Domains.md — §5n: a walker goes round ANY vehicle that stands (CE-16047); takes over §6h.2's way round when built
  - ../motion-models/DESIGN_Link_Traversal.md — OWNS the timed crossing (`LinkTraversal`, its kinds and paths) that getting in and out of a vehicle is (§6h)
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — a Beacon light kind and a siren bit on VehicleLights for emergency vehicles
  - ../naval/DESIGN_Gangway.md — a ship's gangway as one more opening (a side ramp)
  - ../air-show/DESIGN_Air_Show.md — OWNS the air show: aerobatic figures on a route waypoint, a display team in slots, coloured smoke (proposed, `2026-12-24`)
  - ../vehicle-tactics/DESIGN_Vehicle_Collisions.md — adds DestructionKind.Crushed (a car a tank drove over: drawn flat)
  - ../sensor-view/DESIGN_Sensor_View.md — the sensor views show the lit lamps (seen, never lighting)
  - ../weapons/DESIGN_Flame_Weapons.md — the flame jet (one new EffectVisualDto kind) and burning ground through §7a's effect rules
  - ../../DESIGN_Scenario_Rules.md — the trigger verbs (SR-74's action list) that HeadOut / SetVehicleLights join
  - ../thermal/DESIGN_Thermal_Drivers.md — OWNS `HeatSource` (engine Off / Idle / Running / Dead + Since) and `FireState` (fire spots, ignition, burn damage, the wreck's flames) — this design READS both for rotors, engine sound and burning parts, and adds nothing beside them
  - ../hit-location/DESIGN_Body_Parts_And_Hit_Location.md — OWNS `PartDamage` (per-part levels for vehicles and aircraft, HL-6), the part ids, the zones (HL-12 class templates) and the DERIVED mobility / firepower kill (S2-8, S2b-6) — this design only exposes them as a visible state
  - ../../DESIGN_Operations_Behaviour_Catalogue.md — §10.1 D1 OWNS R-263 (mobility kill · firepower kill · destroyed)
  - ../../DESIGN_Visual_Effects.md — OWNS W3 (`WreckSpawnSystem`, a per-display burn) that the thermal design re-bases on `FireState`; our 3D map draws THIS design's state
  - ../../DESIGN_Entity_Interactions.md — §7.4 OWNS embarkation, the seats and the boarding arbiter (the `PassengerBuffer` owner) that the openings follow
  - ../IG/DRAFT_Unreal_Image_Generator.md — an external renderer is the first outside consumer (U-2 "the minimal entity snapshot")
  - ../../reference/NED_DDS_Protocol.md — the wire as outsiders see it; "appearance bits" listed as NOT carried — VA-11 fills that for the gateway
  - ../weather/DESIGN_Weather_And_Time.md — the light curve (R-3017) the light rule reads
-->

# DESIGN — RENDERER-FACING VEHICLE STATE: lights, hatches and doors, rotors, partial damage (CE-4670)

🔒 Request (`2026-11-18`, another lane for the user): an external renderer reading HROT over DDS through a gateway must show vehicles convincingly —
lights, hatches / doors / ramps, rotors and engines, partial damage, smoke launchers, wreck flames. *Simulation state, not presentation;
recorded; replicated; generic and renderer-agnostic; per-type data in the TKB with ids a renderer maps to its model parts; HROT's own 3D map
consumes the same state.* Lights, hatches and partial damage matter most.

## 1. INVENTORY *(measured `2026-11-18`; grep over `FDP/` and `Hrot/` for `struct .*(Light|Hatch|Door|Ramp|Rotor|Engine|PartDamage|VehicleState|FlightState|Seat|Smoke|Wreck|Effect|TurretPose|WeaponSystem)`, `Headlight|Blackout|Searchlight`, `Rpm`, `Mobility|Firepower`; the design corpus for hatch / ramp / rotor / kill kinds. ⚠ graph search returned document sections only for these names, so the list rests on grep; index coverage cannot be checked through the CLI)*

| piece | where | what it gives a renderer | verdict |
|---|---|---|---|
| `PartDamage` | `Physics/BodyParts/BodyPartComponents.cs:17` | a level 0–255 per part, written by the Health owner, replicated (`dtPartDamage`) — ⭐ vehicles AND aircraft | ✅ partial damage EXISTS |
| vehicle part ids | `BodyParts.cs` — Hull 0 · Turret 1 · Gun 2 · RunningGearL 3 · RunningGearR 4 · Engine 5; aircraft Fuselage · Cockpit · Wing · Engine · Tail · Turret · Gun · Stores | fixed ids, the same on every node and the wire | ✅ the ids a renderer maps |
| mobility / firepower kill | `WoundEffect.Mobility` / `Firepower` (`BodyZonesDto.cs:17-20`) DERIVED from `PartDamage` (`Wounds`); applied in `CombatLife.ApplyHitCapabilities` (S2-8); `MobilityKill` (a type's health-fraction rule) | ✅ derived, never stored — every node agrees |
| `HitMarks` | `BodyPartComponents.cs:70` | where rounds struck, per part, part-local | ✅ |
| `TurretPose`, `WeaponSystemState` (incl. `Destroyed`) | existing, replicated | turret and weapon pose / status | ✅ |
| `HeatSource` (thermal, approved, CE-4657/4658) | `DESIGN_Thermal_Drivers.md` §3e | engine Off · Idle · Running · Dead + `Since` | ✅ the engine half of "rotors and engines" |
| `FireState` (thermal, approved, CE-4660) | §3c | fire SPOTS in the vehicle's frame; the wreck burn becomes simulation state | ✅ "burning" per part and the wreck's flames |
| `FlightState` | `Motion/Flight.cs:62` | airborne, vertical speed | ✅ |
| `AreaEffectCloud` (`CloudKind.Smoke`) | `Combat/AreaEffectClouds.cs:35` | a smoke cloud: radius, height, transmittance, lifetime, replicated (`EntityAreaEffectCloud`); IR-blocking flag (CE-4662) | ✅ the smoke a launcher would make |
| `CarrierSeats` (`ExposedMask` = seats that ride exposed — a TYPE fact) · `PassengerBuffer` | `InteractionComponents.cs:147`, `Embarkation.cs` | who sits where; the boarding arbiter is the `PassengerBuffer` owner (`Embarkation.cs:53-55`) | ⚠ no RUNTIME hatch / ramp state |
| `DoorState` / `EntityDoorState` | buildings | a building's doors | ⛔ buildings only |
| `WreckSpawnSystem` | `Hrot.Presentation/Effects/EffectSystems.cs` (W3) | flames + smoke decided per display | ⛔ presentation — re-based on `FireState` by CE-4660 |
| lights | — | grep `Headlight|Blackout|Searchlight|NavLight|LightDiscipline` ⇒ **nothing** | ⛔ missing |
| hatches, doors, ramps (vehicle) | — | nothing beside the seat list | ⛔ missing |
| rotor rpm / engine start-stop | — | grep `Rpm` ⇒ nothing; `HeatSource` gives the state and its time | ⚠ derivable (VA-5) |
| kill KIND (catastrophic vs knocked out vs burnt out) | — | `Health` 0 + `PartDamage` + `FireState`; a turret blown off is not stated | ⛔ one byte missing (VA-7) |
| smoke LAUNCHERS (dischargers) | — | grep `SmokeLauncher|Discharger` ⇒ nothing | ⛔ missing (VA-9) |

⇒ ⭐ **Half of the request is already state.** Partial damage, kills, the engine and fire are built or approved; what is missing is **lights,
openings, the kill kind, smoke launchers — and ONE reader every renderer shares** so nobody re-derives "damaged" or "rotor speed" differently.

## 2. The proven solution, and what we take

| practice | what it is | ⭐ we |
|---|---|---|
| **DIS Entity State appearance / RPR-FOM `PhysicalEntity`** | bit fields for lights (head, tail, brake, blackout, interior, landing, nav, anti-collision, searchlight), hatch (closed / popped / open), ramp, smoke / flaming, damage (none / slight / moderate / destroyed), power plant | ⭐ ADOPT the vocabulary — the gateway maps 1:1 (VA-11); ⛔ not the encoding (our parts and lights are per-type lists with ids, richer than DIS bits) |
| **game-engine vehicle rigs** | a model names its light sockets, doors and damage sets; the simulation drives them by id | ⭐ ADOPT: TKB ids per type, the renderer maps id → its socket |
| **our thermal drivers rule (TD-1)** | a state + the time it began, written on change; every reader computes "now" (a ramp half-open, a rotor spinning up) | ⭐ ADOPT — so an animation's progress is computed, never streamed |

## 3. Decisions — leans for the user

| # | question | ⭐ lean | why |
|---|---|---|---|
| **VA-1** | the shape | ⭐ semantic STATES + `Since`, written on change, recorded and replicated; animation progress is DERIVED (`Since` + the TKB's open / spin-up seconds) | the thermal rule; a late joiner sees a ramp mid-opening right |
| **VA-2** | one reader | ⭐ ONE static reader `VehicleLook` (Fdp.Toolkits): per-part visible state, kill kind, rotor speed, effective lights (brake from deceleration), opening progress — our 3D map, the gateway and any renderer call it | one truth; ⛔ no renderer re-derives "damaged" its own way |
| **VA-3** | lights | ⭐ NEW `VehicleLights`: an on-mask over the type's light GROUPS + a `Discipline` (Normal · Convoy · Blackout · Off) + `Since` + a searchlight azimuth / elevation. Written by the vehicle's BRAIN (the crew decides): the rule = discipline (SOP / ROE / an order) × darkness (the weather light curve, R-3017) × engine state (`HeatSource`) × airborne (nav, anti-collision, landing near the ground); a possessed vehicle by the station's switches (a command to the owner). ⛔ brake lights are NOT stored — derived from deceleration | lights are a crew decision; light discipline is the military point (a blacked-out convoy) |
| **VA-4** | hatches, doors, ramps | ⭐ NEW `VehicleOpenings`: per opening of the type (≤ 8) a state (Closed · Opening · Open · Closing; a hatch also `CrewExposed`) + `Since`. Written by the BOARDING ARBITER (the `PassengerBuffer` owner, `Embarkation.cs:53`) — embark / dismount OPENS the ramp or doors and closes them after; a crew member's "head out" (observing, an order, the SOP) is a request to that owner; doors-off helicopters are TYPE data (no opening) | one writer that already owns who boards; the opening follows what the simulation does |
| **VA-5** | rotors, propellers, engines | ⭐ NOTHING NEW: `HeatSource` (engine state + `Since`) + `FlightState` + the TKB's spin-up / spin-down seconds ⇒ `VehicleLook.RotorSpeed(now)` 0..1 (ground idle vs flight from airborne) and starting / stopping from `Since` | ruling 9 — the engine state is already approved; a speed field would be per-frame noise |
| **VA-6** | partial damage | ⭐ NOTHING NEW for the parts: `PartDamage` (exists, per part, replicated) → `VehicleLook.PartState` = Intact · Damaged · Destroyed by the zone's thresholds (HL-12 class templates), Burning when a `FireState` spot covers the part; the kills stay DERIVED (`Wounds` — mobility / firepower, R-263) | the request's own words: *"if the damage model already computes this internally, expose it"* — it does |
| **VA-7** | the kill KIND | ⭐ append ONE byte to `Health` / `EntityDamage`: `Destruction` = None · KnockedOut (crew dead, hull intact) · BurntOut · Catastrophic (an ammunition / fuel explosion — the turret thrown); decided ONCE by the Health owner at destruction from the killing hit's part and the type's TKB (ammo / fuel stowage) | the one fact a renderer cannot derive and that changes the model completely; beside the thermal `Health.StateSince` |
| **VA-8** | the TKB | ⭐ `Gen.Lights` { groups: id, kind (Head · Tail · Brake · Interior · Convoy · Searchlight · Nav · AntiCollision · Landing), a socket name } and `Gen.Openings` { id, kind (Hatch · Door · Ramp · CargoDoor), the seat(s) it serves, open seconds, a socket name }; parts already have ids (body plans, zones); ⭐ defined ONCE PER CLASS (an MBT, an APC, a truck, a car, a helicopter, a jet) and overridden per type only where needed — HL-12's rule | a renderer maps `socket` / id → its model; classes keep the TKB small |
| **VA-9** | smoke launchers | ⭐ a weapon-mount kind `SmokeDischarger` (a salvo pattern in the TKB) whose round makes the EXISTING `AreaEffectCloud` (Smoke, IR-blocking by type); the "pop smoke when threatened" decision is a behaviour (behaviors) | the cloud, its replication and its IR flag already exist |
| **VA-10** | wreck flames and smoke | ⭐ NOTHING NEW: the thermal `FireState` (CE-4660) makes the wreck's fire simulation state; smoke after the flames = the spot's end + the type's smoulder seconds (`VehicleLook`) | already approved and dispatched |
| **VA-11** | the gateway | the DIS appearance mapping joins the thermal TD-11 table in the protocol reference: lights → the light bits, openings → hatch / ramp, `PartState` + `Destruction` → the damage state, `FireState` → flaming / smoking, `HeatSource` → power plant | an outside product needs it written down |
| **VA-12** | the wire | ⭐ two descriptors (`VehicleLights`, `VehicleOpenings`) with the wire's OWN types and enums (R-4295); their translators in the vehicle subsystem's bridge, handed to the node by the host; `EntityDamage` gains `Destruction` (APPENDED, R-169) | the network layer stays separate from HROT internals |

⭐ **Component ids — there is room** *(re-measured `2026-11-18`, user: "the components ID space cannot be full … just look for it")*: production
requires an explicit `[ComponentId]` (`FdpConfig.cs:106-118`), so the used set is exactly the constants of the classes `[ComponentId(…)]`
references (`GlobalComponentIds`, `HrotComponentIds`, the `*ComponentIds` classes, `NavFakeIds`) plus literal ids, on every lane branch:
**≈ 112 of 512 are free** (e.g. 86–108, 171–199, 228–254, 290–299, 319–329, 500–511). ⛔ The earlier "space 0–511 is FULL" note
(`GlobalComponentIds.cs` R-10000) counted the constants of EVERY `*Ids` class — behaviour, panel, request and tool ids too — an overcount.
VA-3 / VA-4 take two at dispatch.

## 3a. Partial damage — how it is expressed *(VA-6 / VA-7 in full; approved `2026-11-18`)*

| layer | what | where |
|---|---|---|
| **stored** (replicated, recorded) | `PartDamage { Plan, Levels[16] }` — one byte per part, 0 untouched … 255 destroyed; vehicle ids Hull 0 · Turret 1 · Gun 2 · RunningGearL 3 · RunningGearR 4 · Engine 5; aircraft Fuselage · Cockpit · Wing · Engine · Tail · Turret · Gun · Stores; written by the Health owner when a hit lands on a part (the hit model finds the part); `Health` stays the overall pool | existing (HL-6) |
| **stored, new** | `Health.Destruction` — None · KnockedOut · BurntOut · Catastrophic, decided ONCE at destruction | VA-7 |
| **derived, every node** | each part belongs to a ZONE whose threshold is TKB data (per class, overridden per type — HL-12); running gear / engine over it ⇒ MOBILITY kill (`CanMove` off), turret / gun ⇒ FIREPOWER kill (`CanShoot` off) | existing (S2-8, R-263) |
| **derived for renderers** (`VehicleLook.PartState`) | **Intact** (0) · **Damaged** (> 0, under the zone's destroy threshold) · **Destroyed** (at / over it) · **Burning** (a `FireState` spot covers the part) | new, pure |
| **DIS** (gateway, VA-11) | overall damage (none / slight / moderate / destroyed) from `Health` + `Destruction`; the mobility-kill and firepower-kill flags from the derived kills; smoking / flaming from `FireState` | per-part detail goes beyond DIS: a direct reader of our wire maps part ids to its model parts |

## 4. Components and TKB

| component | on | fields (unmanaged; times `SimInstant`) | size | written by | replicated / recorded / saved |
|---|---|---|---|---|---|
| **`VehicleLights`** *(new)* | a vehicle or aircraft whose type has `Gen.Lights` | `OnMask` (bit per group id) · `Discipline` · `Since` · `SearchAz` · `SearchEl` | ≈ 20 B | the vehicle's Brain (the light rule; a station's switches by command) | a descriptor · recorded · the authored `Discipline` saved |
| **`VehicleOpenings`** *(new)* | a vehicle whose type has `Gen.Openings` | `Count` + per opening (≤ 8): `State` · `Since` | ≈ 72 B | the `PassengerBuffer` owner (embark / dismount; a crew head-out request) | a descriptor · recorded · not saved (a scenario starts closed unless authored) |
| `Health` / `EntityDamage` *(existing, gains a field)* | anything with Health | `Destruction` (None · KnockedOut · BurntOut · Catastrophic) | + 1 B | the Health owner, once, at destruction | the existing descriptor (APPENDED) |
| `PartDamage`, `HeatSource`, `FireState`, `FlightState`, `TurretPose`, `AreaEffectCloud` | *(existing / approved)* | — | — | — | read by `VehicleLook` |

| TKB (type data, never sent at runtime) | |
|---|---|
| `Gen.Lights` (new) | groups: `Id` · `Kind` · `Socket` — per class, overridden per type |
| `Gen.Openings` (new) | openings: `Id` · `Kind` · `Seats` · `OpenSeconds` · `Socket` — per class, overridden per type |
| `Gen.PowerPlant` (thermal's `HasPowerPlant` / `PowerClass`) gains | `SpinUpSeconds` · `SpinDownSeconds` (rotors, engines) |
| combat platform gains | `AmmoStowage` / `FuelStowage` parts (what makes a kill Catastrophic / BurntOut) · `SmoulderSeconds` |
| weapon mount gains | `SmokeDischarger` kind + its salvo pattern |

## 5. UML

```mermaid
classDiagram
  class VehicleLights {
    <<new, Brain-owned, replicated>>
    OnMask Discipline Since SearchAz SearchEl
  }
  class VehicleOpenings {
    <<new, boarding-arbiter-owned, replicated>>
    Count State Since
  }
  class Health {
    <<existing, gains Destruction>>
  }
  class PartDamage {
    <<existing, per part, replicated>>
  }
  class HeatSource {
    <<thermal, approved>>
  }
  class FireState {
    <<thermal, approved, spots>>
  }
  class FlightState {
    <<existing>>
  }
  class AreaEffectCloud {
    <<existing, smoke>>
  }
  class VehicleLook {
    <<new, the ONE reader, static, 0 B>>
    PartState(part) Destruction() RotorSpeed(now)
    Lights(now) OpeningProgress(id, now) Smoking(now)
  }
  class LightRule {
    <<new, on the Brain>>
  }
  class Embarkation {
    <<existing, the boarding arbiter>>
  }
  class Map3D {
    <<existing, our 3D map>>
  }
  class Gateway {
    <<external, DIS / renderer>>
  }
  LightRule --> VehicleLights : discipline x darkness x engine
  Embarkation --> VehicleOpenings : embark, dismount, head out
  VehicleLook ..> VehicleLights
  VehicleLook ..> VehicleOpenings
  VehicleLook ..> PartDamage
  VehicleLook ..> Health
  VehicleLook ..> HeatSource
  VehicleLook ..> FireState
  VehicleLook ..> FlightState
  Map3D ..> VehicleLook
  Gateway ..> VehicleLook
  Gateway ..> AreaEffectCloud
```
*What it shows that prose hid: only TWO components are new; everything a renderer needs about damage, engines, rotors and fire comes from state
that already exists or is approved, through ONE reader — our 3D map and an outside renderer cannot disagree.*

```mermaid
sequenceDiagram
  participant B as Brain (crew)
  participant O as boarding arbiter
  participant N as every node
  participant R as a renderer
  B->>N: VehicleLights Blackout since 1200 s (night, convoy SOP)
  O->>N: VehicleOpenings ramp Opening since 1300 s (dismount ordered)
  Note over N,R: ramp progress = (now - 1300) / OpenSeconds - computed by VehicleLook
  O->>N: ramp Closed since 1320 s (last man out)
  N->>N: a hit - PartDamage RunningGearL 255 (Health owner)
  Note over N,R: VehicleLook - left track Destroyed, mobility kill (derived)
  N->>N: destroyed - Health 0, Destruction Catastrophic, FireState spot at the hull
  Note over N,R: turret thrown, burning until the spot ends, then smouldering
```
*What it shows: a renderer receives a handful of samples per event and computes every animation's progress itself.*

```mermaid
graph TD
  BR[Brain - CGF] --> LR[LightRule]
  LR --> VL[VehicleLights]
  OWN[PassengerBuffer owner] --> EMB[Embarkation]
  EMB --> VO[VehicleOpenings]
  HO[Health owner] --> PD[PartDamage + Health.Destruction]
  MUS[node that moves it] --> HS[HeatSource - thermal]
  HO --> FS[FireState - thermal]
  VL --> PACK[descriptors - every node]
  VO --> PACK
  PD --> PACK
  HS --> PACK
  FS --> PACK
  PACK --> LOOK[VehicleLook - the one reader]
  LOOK --> M3D[our 3D map]
  LOOK --> GW[gateway - external renderer]
  W3[WreckSpawnSystem - per display] -.retires via CE-4660.-> M3D
  linkStyle 15 stroke:#c33,stroke-dasharray: 5 5
```
*What it shows: who writes each piece and where; the red edge is the per-display wreck burn the thermal work retires.*

## 6. Slices — what to build first *(lean; ids and lanes at dispatch)*

| order | slice | builds | done when (R-4277) |
|---|---|---|---|
| 1 | **VA-S1 partial damage exposed** | `VehicleLook.PartState` / `Destruction`, `Health.Destruction` decided at destruction, the TKB stowage parts; our 3D map draws a damaged / destroyed part and a thrown turret from it | a scenario: an MBT hit on the left track shows that part Destroyed + mobility kill on every node; an ammo hit kills Catastrophic |
| 2 | **VA-S2 hatches, doors, ramps** | `Gen.Openings` per class, `VehicleOpenings` written by the boarding arbiter, the head-out request; our 3D map draws them | a scenario: an IFV dismount opens the ramp, the squad leaves, it closes; a late joiner sees the right state |
| 3 | **VA-S3 lights** | `Gen.Lights` per class, `VehicleLights` + the light rule (discipline, darkness, engine, airborne), the station switches | a scenario: a convoy at night drives blacked out under its SOP, with headlights under Normal; a helicopter's anti-collision light on while running |
| 4 | **VA-S4 rotors and engines** | `VehicleLook.RotorSpeed` from `HeatSource` + `FlightState` + spin-up seconds (after thermal CE-4658) | a helicopter on the ground spins up before take-off, down after shutdown |
| 5 | **VA-S5 smoke launchers** | the `SmokeDischarger` mount + its salvo; the "pop smoke" behaviour (behaviors) | a tank under ATGM threat fires its smoke; the clouds block sight and IR |
| 6 | **VA-S6 the gateway mapping** | VA-11's rows in the protocol reference | the table |

## 6a. As built — hatches, doors and ramps *(VA-S2, CE-4670, backend, `2026-11-18`)*

```mermaid
sequenceDiagram
  participant E as Embarkation (any path: embark, dismount, eject, re-carry)
  participant W as VehicleOpeningsSystem (the passenger list's owner)
  participant C as VehicleOpeningsCatalog (class template by DIS + Gen.Openings)
  participant N as dtVehicleOpenings 243 (every node, a late joiner too)
  participant R as a renderer
  E->>E: PassengerBuffer seat 3 changes hands
  W->>W: seat changed? (a per-vehicle snapshot, first sight: none)
  W->>C: openings serving that seat's ROLE
  W-->>N: ramp Opening since now (once)
  Note over W: idle for open seconds + 2 s hold
  W-->>N: ramp Closing since now
  N-->>R: VehicleOpenings.Progress(state, since, openSeconds, now)
```
*What the picture shows that prose hid:* nothing calls the opening writer — it WATCHES the passenger list, so a new boarding path needs no wiring; and a
renderer computes the animation from two samples per dismount.

| piece | as built |
|---|---|
| **`VehicleOpenings`** (component 290, NoScenario) | `Count` + ≤ 8 × (`OpeningState` Closed · Opening · Open · Closing, `Since`); `Progress(state, since, openSeconds, now)` — the ONE progress rule every reader calls (ui's `VehicleLook.OpeningProgress` delegates to it when LK-S1 lands) |
| **the class templates** | ⛔ deviation from "`Gen.Openings` per class": the class template rides on the EXISTING body profiles of `bodies.json` (matched by DIS class — the one class match, ruling 9): MBT / SP artillery 3 hatches · AFV (APC / IFV) a rear ramp + 3 hatches · wheeled utility 2 doors + a cargo door · car 3 doors · helicopter cockpit + cabin door · jets / attack helicopter a canopy · cargo plane a ramp + crew door. `Gen.Openings` (`VehicleOpeningsDto`) is the type's SPARSE override by id (replace · `Remove` · add) — HL-12's rule. `VehicleOpeningsCatalog.Of(template)`, cached per type, in id order = slot order |
| an opening serves seat ROLES | ⛔ deviation from "seats": a class template cannot know a type's seat INDICES, so an opening names `SeatRole`s; a seat's role comes from `CarrierSeats.Roles` |
| **`VehicleOpeningsSystem`** (`Interactions` capability, last) | on the passenger list's owner (`Embarkation.OwnsVehicle`): a seat whose occupant changed opens every opening serving its role (Opening since now, once — a second man out keeps it); idle `OpenSeconds` + `HoldSeconds` (2 s) ⇒ Closing. First sight / a reload / a replay: nothing. The component is ADDED on first sight, all closed (D-31). 0 B per steady frame |
| the wire | `EntityVehicleOpenings` + `DdsOpening` (the wire's own byte for the state, R-4295), `dtVehicleOpenings` 243, Brain group (with `PassengerBuffer`); translators beside the thermal ones in `Hrot.Network.NED` — ⛔ deviation from VA-12's "the vehicle subsystem's bridge": the component lives in `Fdp.Toolkits`, which NED already references (no subsystem internals crossed) |
| rails | `VehicleOpeningsTests` (the class template + an override; a dismount opens the ramp once and closes it; only the arbiter writes; 0 B; the progress rule) · `EntityVehicleOpeningsTranslatorTests` (ids; byte for byte to a late joiner; the owner keeps its own) |
| scenario | `uc-convoy-hit` + 3 rows: the carrier's ramp opens as the squad dismounts, is closing by the end, the driver's hatch never opens |
| ⭐ **head out** *(`2026-11-18`)* | `OpeningRequestEvent` { Vehicle · Man · `OpeningVerb` HeadOut / HeadIn } (event 5018), asked by `VehicleRequests.HeadOut`; carried to the arbiter by the interaction transport as kind **15 `OpeningRequest`** (owner test `Embarkation.OwnsVehicle`); `VehicleOpeningsSystem.ApplyRequests` opens the HATCHES serving the man's seat role and marks them `OpeningSlot.CrewExposed` (in what was padding — the slot stays 16 B); the idle close skips an exposed hatch; head in closes it; his seat changing hands clears the mark. A passenger (ramp, no hatch) or a man not aboard: nothing. The wire: `DdsOpening.CrewExposed` APPENDED (R-169) |
| ⭐ **the reader** *(`2026-11-18`)* | `VehicleLook.OpeningProgress(world, v, id, now)` (Hrot.Look) — by the opening's TKB id, delegating to `VehicleOpenings.Progress` with the type's open seconds |
| rails *(head out)* | `VehicleOpeningsTests.CE4670_ACrewmansHeadOut_HoldsHisHatchOpen_UntilHeGoesIn` · `InteractionTransportTests.CE4670_AHeadOutAndALightSwitch_CrossAsTheirUnionCases_ToTheVehiclesOwners` · the `CrewExposed` byte in `EntityVehicleOpeningsTranslatorTests` · `VehicleLookTests.CE4670_AnOpeningsProgress_IsReadByItsId` |
| ⭐ **a trigger can ask** *(`2026-11-18`)* | the scenario verbs `HeadOut` { target = the VEHICLE, `role` (Commander by default — a preset crewman has no authored id), `out` } and `SetVehicleLights` { target, `discipline` } (`Hrot.AI.Behaviors/Brains/Objectives/Verbs/VehicleVerbs.cs`, behaviors' file — cross-lane); the seat is read in the serial follow-up (`RuleAfterPhase`). Scenario **`va-crew-switches`** |
| ⭐ **who asks — as built `2026-11-19` (behaviors, D-10 A, user-approved)** | the vehicle's SOP (`BasicVehicleSop`) runs a side step every tick before its rows (`VehicleCrewNodes.HatchByThreat`, inverted so it never wins the selector): the man in the **Commander** seat is asked OUT while the vehicle is calm, IN on a hit / near miss / first threat / new contact within 30 s, OUT again after 30 s quiet — one `VehicleRequests.HeadOut` per change (an event: parallel-safe). ⚠ every crewed vehicle with a commander now opens its commander's hatches while calm. Rails `VehicleCrewNodesTests.CE4670_D10A_*` (red-proved) |
| ⏳ not built | an observation behaviour of its own ·  opening BEFORE a man arrives (it opens on the boarding itself) · our 3D map drawing them and the exposed crewman (ui, with LK-S1) · reopening while Closing restarts from 0 |

## 6b. As built — lights *(VA-S3, CE-4670, backend, `2026-11-18`)*

```mermaid
graph TD
  W[weather RelativeLight - CE-3229 curve] --> LR[LightRuleSystem - the lights owner, Brain group]
  H[HeatSource Idle or Running] --> LR
  D[VehicleLights.Discipline - authored, saved] --> LR
  C[VehicleLightsCatalog - class groups by DIS + Gen.Lights] --> LR
  LR -->|OnMask + Since, on change| VL[VehicleLights 291]
  VL -->|dtVehicleLights 244| N[every node, a late joiner too]
  SOP[SOP / ROE / order] -.->|not wired yet| D
  ST[a station's switch - LightsRequestEvent, kind 16] -->|sets, mask at once| LR
```
*What the picture shows that prose hid:* the discipline is an INPUT the rule never writes — today it is authored; the dashed edge (an SOP or an
order setting it) is the open half.

| piece | as built |
|---|---|
| **`VehicleLights`** (component 291, DataPolicy Default — saved) | `OnMask` (bit i = the type's light group i) · `Discipline` (Normal · Convoy · Blackout · Off) · `Since` (the mask's last change) · `SearchAz` / `SearchEl` |
| the class templates | `lights` on the same body profiles as the openings: road vehicles head · tail · brake · convoy; a car interior instead of convoy; helicopter nav · anti-collision · landing · searchlight; jets / cargo nav · anti-collision · landing. `Gen.Lights` the sparse override; `VehicleLightsCatalog` merges with the SAME `MergeById` as the openings (one copy) |
| **`LightRuleSystem`** (`Interactions` capability, on the `dtVehicleLights` owner) | every 0.5 s: `MaskOf(lights, discipline, dark, engine)` — head + tail when dark (relative light < 0.3) under Normal, the convoy marker under Convoy, an aircraft's nav + anti-collision whenever its engine runs (day too); nothing blacked out / off / engine off; writes only on a change (`Since` = then); the component ADDED on first sight (D-31). 0 B steady |
| the wire | `EntityVehicleLights` (blittable, compared whole — the `EntityHeatSource` shape), the wire's own byte for the discipline (R-4295), `dtVehicleLights` 244, Brain group; `LightRuleSystem.DescriptorOrdinal` pinned to it by a rail |
| rails | `VehicleLightsTests` (the rule over discipline × darkness × engine; owner-only, on change, an authored Blackout holds, 0 B) · `EntityVehicleLightsTranslatorTests`-in-`EntityVehicleOpeningsTranslatorTests` (byte for byte to a late joiner) |
| scenario | `scenarios/demos/platoons-and-vehicles/va-lights-night` — two crewed T-72s idling at 00:30: the Normal one lit (head + tail, `OnMask` 3), the authored Blackout one never |
| ⭐ **a station's switch** *(`2026-11-18`)* | `LightsRequestEvent` { Vehicle · Actor · `LightDiscipline` } (event 5019), asked by `VehicleRequests.SwitchLights`; carried to the lights owner as interaction kind **16 `LightsRequest`** (owner test `LightRuleSystem.OwnsLights`); `LightRuleSystem.ApplyRequests` sets the discipline and the mask by the rule AT ONCE (not at the next 0.5 s step). ⛔ deviation from "the station's switches" as per-group switches: a switch sets the DISCIPLINE — the one input the rule reads — so the rule stays the one writer of the mask and an operator cannot light what the discipline forbids |
| ⭐ **authoring** *(CE-6639, ui, `2026-12-26`)* | the attribute `Lights.Discipline` (518) and a Unit-tab *Lights* choice (Normal · Convoy · Blackout) on a type with light groups; the owner adds `VehicleLights` when the rule has not judged the vehicle yet (the rule sets the mask on its next step). ⛔ The station's `LightsRequestEvent` is not used for authoring: it needs a running world |
| ⭐ **brake lights** *(`2026-11-18`)* | `VehicleLook.Lights(world, v, now, BrakeLights?)` — the stored mask + every `Brake` group while braking, under Normal only. ⛔ deviation from "a pure reader": the wire carries VELOCITY, not acceleration (`WorldPos`), so one sample cannot show a deceleration — each renderer owns ONE `BrakeLights` tracker (speed from `SimVelocity`, else the replica's `NetworkVelocity`; ≥ 0.8 m/s² over ≥ 0.25 s lights them, held 0.5 s; a seek back restarts it). 0 B steady |
| rails *(switch, brakes)* | `VehicleLightsTests.CE4670_AStationsSwitch_SetsTheDiscipline_AndTheMaskFollowsAtOnce` · the transport rail above · `VehicleLookTests.CE4670_BrakeLights_AreDerivedFromDeceleration` / `_OnAReplica_ReadTheReceivedVelocity` / `CE4670_TheOpeningAndLightReaders_AllocateNothing` |
| scenario *(switch)* | `va-crew-switches`: at 5 s a trigger blacks the lit T-72 out (OnMask 3 → 0), at 10 s switches the other to Convoy (OnMask 8) |
| ⭐ **the discipline — as built `2026-11-19` (behaviors, D-10 B, user-approved)** | the STANDING discipline is the vehicle's authored `VehicleLights.Discipline` (Normal unless the scenario sets it; ⚠ deviation: D-10 said "an SOP parameter" — an SOP takes no params (CE-2132), so the per-unit default is the authored component; a trigger or an operator changing it changes the standing one). `MoveOrder` / `ConvoyOrder` gain `Lights` (`OrderLights`: Unset · Normal · Convoy · Blackout · Off); while such an order runs the vehicle SOP's second side step (`VehicleCrewNodes.LightsByOrder`) asks for it, and the standing one when it ends — one `SwitchLights` per change; the order's JSON is read once per task instance (its `BehaviorStartRecord`), never per frame. Rails `VehicleCrewNodesTests.CE4670_D10B_*` (red-proved) |
| ⭐ **the searchlight** *(CE-13411, aero, `2026-12-31`)* | the crew's switch, not the rule's: `Searchlights.PointAt(world, vehicle, target)` / `Off` (Fdp.Toolkits, called by the vehicle's own brain) lights every `Searchlight` group while it is dark (`LightRuleSystem.Dark`, the rule's own darkness) and the discipline is Normal, and keeps `SearchAz` / `SearchEl` (hull frame, azimuth to the left, elevation up) within 1° of the target; written only when it changes, 0 B. `LightRuleSystem` keeps the crew's bit (`Searchlights.Kept`) and drops it by day, blacked out or off. First user: `WatchOrbitBehavior` — a POLICE machine lights its scene from 700 m in, off on the way home or when given another task; the news machine (same lamp in its class) does not. ⚠ A man it follows: no helicopter behaviour follows a man yet — such a behaviour calls the same `PointAt` with his position. Rail `VehicleLightsTests.CE13411_TheCrewsSearchlight_ByNight_OnWhatTheyWatch`; scenario `demos/living-city/ir-searchlight` |
| ⏳ not built |  the station's UI (ui) · interior lights · landing lights near the ground — filed as `CE-3475` |

## 6c. As built — partial damage and the kill kind *(VA-S1, CE-4670, backend, `2026-11-18`)*

```mermaid
classDiagram
  class HealthApplicationSystem {
    <<existing, the Health owner>>
    on the hit that kills: Destruction = DestructionKinds.Decide
  }
  class DestructionKinds {
    <<new, the ONE rule, pure>>
    Decide(body, hasPart, part)
  }
  class ResolvedBody {
    <<existing, gains>>
    AmmoStowageMask FuelStowageMask SmoulderSeconds
  }
  class Health {
    <<existing, gains Destruction byte>>
  }
  class HealthStateSinceSystem {
    <<existing>>
    clears Destruction when it lives again
  }
  class VehicleLook {
    <<new, Hrot.Look, 0 B>>
    PartState(part) PartState(part, centre, now)
    Destruction() TurretThrown() Burning(now) Smoking(now)
  }
  class VehicleDamageDraw {
    <<new, our 3D map - ui file, cross-lane>>
    DestroyedMask BitOf ThrownTransform
  }
  class EntityDamage {
    <<wire, gains Destruction byte>>
  }
  HealthApplicationSystem --> DestructionKinds
  DestructionKinds ..> ResolvedBody : bodies.json class + platform override
  HealthApplicationSystem --> Health
  HealthStateSinceSystem --> Health
  Health --> EntityDamage : egress, ingress
  VehicleLook ..> Health
  VehicleLook ..> ResolvedBody : zone thresholds, smoulder
  VehicleDamageDraw ..> VehicleLook
```
*What it shows that prose hid: ONE decision site (the Health owner, on the killing hit) and ONE reader; the map and a gateway call the same reader.*

| as built | why / deviation |
|---|---|
| ⭐ the kill kind: killing hit's part in the type's **ammunition** stowage ⇒ Catastrophic · **fuel** ⇒ BurntOut · any other part, or a blast with no part ⇒ KnockedOut · a person ⇒ None; decided once (a hit on the wreck never changes it); cleared by `HealthStateSinceSystem` when it lives again | ⭐ the stowage rides on the `bodies.json` class profiles (`ammoStowage`, `fuelStowage`, `smoulderSeconds` — Tank: ammunition turret, fuel engine, 1800 s; AFV: turret / hull + engine; wheeled: engine; aircraft: stores / wing), overridden per type on `Combat.PlatformDef` (`AmmoStowage`, `FuelStowage`, `SmoulderSeconds`; the NED catalogue's `SimCombatDefBuilder` passes them through) — HL-12's rule, the same profile match as the zones. 📌 First override: the **T-72** keeps its ammunition in the hull carousel under the turret (hull + turret) — 📐 measured in `va-tank-kill-kinds`: the M1's round lands on the T-72's HULL, which under the class rule was only a KnockedOut |
| ⭐ `PartState` = Intact · Damaged · Destroyed by the part's ZONE threshold (the same number that makes the mobility / firepower kill); the hull (no effect) is Destroyed only at 255 | — |
| ⚠ **deviation — Burning per part needs the renderer's part centre** (`PartState(part, centre, now)`, the vehicle's frame): the simulation keeps no part geometry it could send. `Burning(now)` answers for the whole vehicle | §3a said "a FireState spot covers the part" — true only where the part's position is known, which is the renderer |
| ⭐ `Smoking(now)`: dead, no burning spot, within the type's smoulder seconds after its last spot went out (never lit: after its time of death) | VA-10 |
| ⭐ the wire: `EntityDamage.Destruction` APPENDED (R-169), the wire's own byte (R-4295), copied by egress / ingress; an unknown value decodes to None | VA-12 |
| ⚠ our map (`EntityBodyLayer3D`, ui's file — cross-lane, NOTE to ui): a kit part maps to a simulation part by ROLE (turret, gun), a running-gear part (track, wheels — Hull role) by being low on one side; a destroyed part draws wreck-dark; a Catastrophic wreck draws its turret and gun thrown beside the hull | kit parts carry no simulation part id; the thrown pose is a starter for ui to tune |

Rails: `BodyPartDamageTests.CE4670_*` (2), `HealthStateSinceSystemTests.CE4670_*`, `VehicleLookTests` (4, 0 B), `EntityDamageEgressTranslatorTests.CE4670_*` (late joiner),
`EntityDamageTranslatorTests.CE4670_*`, `VehicleDamageDrawTests` (3). Scenario: `scenarios/demos/platoons-and-vehicles/va-tank-kill-kinds`.

## 6d. As built — rotors and engines *(VA-S4, CE-4670, backend, `2026-11-19`)*

```mermaid
stateDiagram-v2
  [*] --> Off
  Off --> Idle: crew aboard (Since only) - 0 to idle
  Idle --> Running: moves off (Since = MotionSince) - idle to full
  Running --> Idle: stops, crewed (Since = MotionSince) - full to idle
  Running --> Off: stops, empty (Since = MotionSince) - full to 0
  Idle --> Off: crew out (Since only) - idle to 0
  Running --> Dead: killed - full to 0
```
*What the picture shows that prose hid:* the speed's STARTING point is not replicated, but each edge leaves a different pair of times — a stop writes
`Since = MotionSince`, a crew change writes `Since` alone — so the reader knows which edge it is on from the two replicated times.

| piece | as built |
|---|---|
| **`VehicleLook.RotorSpeed(world, v, now)`** (Hrot.Look) | 0..1: Running → 1 · Idle → `IdleSpeed` 0.6 · Off / Dead → 0, at full scale per the type's spin-up / spin-down seconds, from the state the edge left (the diagram); a state held from the scenario's start (`Since` ≤ 0) is at its target at once (a parked helicopter never runs down at load). ⛔ NO new component, nothing sent (VA-5). 0 B |
| **`VehicleLook.EngineLevel`** | the same value — the engine sound follows the engine (one rule) |
| the type data | `ThermalSignatureDto` (thermal's power plant, §4 "`Gen.PowerPlant` gains") + `SpinUpSeconds` · `SpinDownSeconds` (APPENDED); class defaults in `ThermalDefaults` — ground engines 2 s / 3 s, aircraft 20 s / 30 s (starter values) |
| ⛔ deviation | the design read `FlightState` for "ground idle vs flight": `FlightState` is NOT replicated, so a replica could not match the owner — the engine state (Idle = stopped, Running = moving) carries it instead. ⚠ An uncrewed hull driven off from Off reads as from idle |
| rails | `VehicleLookTests.CE4670_ARotorsSpeed_RunsUpAndDown_FromTheEngineStateAndItsTime` (red-proved twice: no time ⇒ red; no stop/crew distinction ⇒ red) · `_IsTheSameOnAReplica_AtEverySample` · `CE4670_TheRotorReader_AllocatesNothing` |
| scenario | `ua-air-assault` + 2 rows: the UH-60's engine Running while it flies, Idle once landed and stopped |

## 6e. As built — smoke dischargers *(VA-S5, CE-4670, backend, `2026-11-19`)*

```mermaid
sequenceDiagram
  participant B as a behaviour / a station - FireAtPoint at the threat
  participant X as FireAtPointExecutor.ShootAtPoint
  participant F as FireProcessingSystem - the one spawn
  participant A as AreaEffectSystem
  participant C as AreaEffectCloud - every node
  B->>X: mount = Countermeasures.MountOfKind(SmokeDischarger), point = the threat
  Note over X: self-protection: no ROE / force-level hold
  X->>F: WeaponFireIntent (one)
  Note over F: aim pulled in to the fan's centre (Range out, the bearing to the threat)
  F->>F: Pellets rounds, round i on its own low arc to DischargerPoint(i)
  F-->>A: each grenade's time fuze bursts - DetonationNotification
  A->>C: AreaEffectClouds.Request - a Smoke cloud, BlocksInfrared
```
*What the picture shows that prose hid:* nothing new between the intent and the cloud — the discharger is the shotgun's "N rounds from one intent" with a
FAN instead of a random pattern, and the round's burst is the smoke grenade's existing path to the cloud.

| piece | as built |
|---|---|
| **`WeaponCategory.SmokeDischarger`** (15, appended) | a mount, not a component: `Pellets` = grenades per salvo · `PelletSpreadMils` = the FAN's width · `Range` = how far out they burst · `InitialAmmunition` = salvos. ⛔ deviation from "a salvo pattern in the TKB" as new fields: the pellet fields ARE that pattern (ruling 9) |
| **`WeaponCategories.IsSelfProtection`** | ⭐ the ONE "is this mount a weapon?" test (dispenser or dischargers) — the eight hand-written `== Countermeasure` checks (armed, lethal, ammo choice, air defence, air combat, barrel heat, the role line, the held-weapon marking) now call it; a discharger is never chosen to fire at anything |
| **the salvo** (`FireProcessingSystem`) | the aim pulled in to the fan's centre (a far threat is never refused as out of reach); round i to `DischargerPoint(i)` — the bearing to the asked point ± its share of the fan, `Range` out, on the ground the vehicle stands on — by `ArcLaunch` (low); no dispersion draw (the same fan on every node); never spent by `Range` (it is where they burst) |
| **holds** (`ShootAtPoint`) | a self-protection mount is not held by hold-fire or the force level (popping smoke is no engagement); a stunned or restrained crew still cannot |
| **the round** | `TkbVehicleSmokeGrenade` 6068: a screening smoke (radius 10 m, 6 m high, 60 s), **blocks infrared** (CE-4662), indirect, a 1.5 s time fuze |
| the types | M1 Abrams 12 tubes × 2 salvos · M2 Bradley 8 × 2 · T-72 8 × 1 — each its LAST mount (no existing mount index moved) |
| finding it | `Countermeasures.MountOfKind(world, unit, WeaponCategory.SmokeDischarger, …)` — the dispenser's walk, generalised (one copy) |
| rails | `FireProcessingSystemTests.CE4670_SmokeDischargers_FireAFanOfGrenades_TowardsTheThreat_ThirtyMetresOut` (red-proved: no fan ⇒ red; the range limit kept ⇒ red); the touched suites 144 / 0 |
| ⏳ not built | ~~WHO fires it~~ ✅ §6f (behaviors) · the turret's own discharger bank turning with the turret (the fan is centred on the bearing asked, whatever the turret) · our 3D map drawing the tubes firing (ui) |

## 6f. As built — "pop smoke": WHO fires the dischargers *(VA-S5 behaviour half, CE-4670, behaviors, `2026-11-19`)*

```mermaid
sequenceDiagram
  participant F as FireProcessingSystem - the launch
  participant W as MissileWarningSensingSystem - the brain
  participant S as BasicVehicleSop - side step SmokeByThreat
  participant X as FireAtPointExecutor.ShootAtPoint
  participant C as VehicleFightFromCover - the row
  F-->>W: MissileWarningEvent - guided round at an aircraft OR a ground vehicle
  W->>W: MissileWarning (From, bearing) + SensorChange.MissileWarning
  S->>S: a fresh launch (3 s), or a fresh hit towards the top known threat
  S->>X: ONE salvo, mount = MountOfKind(SmokeDischarger), point = the launcher
  Note over S: then nothing for 30 s - never the weapon channel, the gun fires on
  S->>C: the row "launch at me" reacts (urgency Hit)
  C->>C: Engaging / Watching withdraw on the launch - back into the hide
```
*What the picture shows that prose hid:* the trigger already existed for aircraft (the launch warning, CE-2189) and the move out of sight already
existed (the exposure cycle's withdraw on a heard launch or a hit) — the new pieces are one gate widened and one side step; the in-flight
command missile then loses the tank by the existing rule (`GuidedRoundSystem`: a gunner's sight line through a cloud ⇒ `Lost`).

| piece | as built |
|---|---|
| the trigger | ⭐ `FireProcessingSystem`'s launch warning now warns a ground VEHICLE as well as an aircraft (`Locomotions.IsVehicle`; cross-lane, said) — its crew sees a guided launch. ⛔ An unguided RPG warns nobody (its flight is too short for smoke to matter; the survived hit covers it) |
| **`VehicleCrewNodes.SmokeByThreat`** (`CrewSmokeParams`) | the SOP's third side step (inverted, never a row): a launch fresher than 3 s and not yet answered ⇒ the salvo at `MissileWarning.From`; else a fresh hit ⇒ at the top known threat's remembered point (none known ⇒ nothing). One salvo per threat, `SmokeCooldownSeconds` (30) between salvos; no dischargers or none left ⇒ nothing. Shot through `ShootAtPoint` (a self-protection mount: hold-fire and the force level never hold it) — ⛔ never `FireAtPoint`, which takes the weapon channel from the gun |
| the move | `BasicVehicleSop`'s new row *"launch at me → VehicleFightFromCover"* (urgency Hit); the cycle's `Engaging` and `Watching` withdraw on a launch at me since the exposure began (`LaunchedAtMe`, beside `LaunchHeard`) |
| rails | `VehicleCrewNodesTests.CE4670_PopSmoke_*` (red-proved: the cool-down removed ⇒ red; the freshness removed ⇒ red) |
| scenario | ✅ `va-pop-smoke` 6/6 — a Bradley's TOW at an M1 in the open (11.37 s); the salvo 0.07 s later; the tank (hit, 1000 HP left) backs out of sight behind the block by 15.5 s and is never hit again. 📌 Measured: the first TOW still hits — at 170 m it arrives before the screen blooms (1.5 s fuze); the smoke denies the NEXT shot. ⛔ **`2026-11-26` (CE-4698): a survived-HIT salvo by a hull with no hide (`StandAndFight`, `ua-tank-ammo`'s open desert) blinds the hull itself — its sight to the threat stays blocked by its own cloud past 48 s, one round fired in the run; the salvo is only useful to a hull that can back out of sight** ✅ **BUILT `2026-11-26` (CE-4698, backend): `VehicleFightFromCover` mirrors `FiringPositionMemory.NoHide` while it STANDS AND FIGHTS; `SmokeByThreat` answers a survived HIT only when it is 0 (a launch at it always smokes). Rail `VehicleCrewNodesTests.CE4698_*`; `ua-tank-ammo` 7/7 (with the turret gate, Weapon Layers §5e)** |

⭐⭐ **CE-2575 (`2026-12-15`, behaviors, R-2174) — a FIGHT may HOLD the crew's smoke.** `FiringPositionMemory.HoldSmoke`, set from the fight's own `VehicleFightFromCoverParams.HoldSmoke` while it runs and cleared when it ends; `SmokeByThreat` honours it first (no salvo for a launch or a hit). The hill attack's hull-down run sets it: its cover is the crest it reverses behind (sight breaks in about a second), and a screen over the crest only blinds the platoon's next pair. 🔒 User: *"the hill attack behavior sets a no-smoke flag which is honored by the usual smoke-firing reflex"*. Rail `VehicleCrewNodesTests.CE2575_*` (red-proved).

## 6g. The emergency beacon and siren *(backend, `2026-12-29`; CE-13297; build-state: BUILT `2026-12-29` — R-4453, PLAN_Living_City §6.5 D-20 / D-21; Urban Incident §3.5, IR-10)*

```mermaid
classDiagram
  class VehicleLights { <<existing component, topic 244>> OnMask · Discipline · Since · SearchAz · SearchEl · +Emergency byte APPENDED (bit 0 beacon, bit 1 siren, bit 2 crew beacon switch, bit 3 crew siren switch CE-3936) }
  class LightKind { <<enum>> ... Landing = 8 · +EmergencyBeacon = 9 }
  class LightDto { socket light_emergency for EmergencyBeacon }
  class LightsRequestEvent { <<existing request, extended>> vehicle · discipline · +Beacon Keep/On/Off }
  class SoundSources { <<map audio>> a Siren loop while bit 1 is set }
  class LightRuleSystem { <<the ONE writer>> beacon = switched on OR driving InTrafficPriority · siren = beacon AND moving with priority }
  class EmergencyServiceDto { <<CE-13296>> only these types carry a beacon }
  LightsRequestEvent ..> LightRuleSystem : to the dtVehicleLights owner
  SoundSources ..> VehicleLights : reads the siren bit
  LightRuleSystem --> VehicleLights : writes on a change
  LightRuleSystem ..> EmergencyServiceDto
  LightDto --> LightKind
```
*What the picture shows: the beacon is one more light group and one appended byte on the existing lights topic; the switch is the same request the
lights switch uses, so `LightRuleSystem` stays the only writer.*

| | rule |
|---|---|
| wire | `Emergency` (byte) APPENDED at the end of `VehicleLights` — nothing reordered; the IDL regenerated; `wire-id-check.py --ref origin/<lane>` for every lane |
| beacon | on while the vehicle is switched on (bit 2, the request; engine off too) OR has an unfinished move with `RoadUse.InTrafficPriority` · ⭐ `CE-3918` (`2026-12-29`): a traffic leg that ends short (or no traffic at all) goes on as our own path WITH the priority road use kept, so the beacon and siren stay on (⛔ SUPERSEDED: the drive-on stepped priority down to `StronglyPrefer` and both went dark) |
| siren | on while it has such a priority move AND moves faster than 0.5 m/s; once sounding it KEEPS down to 0.2 m/s (hysteresis — a creep in a jam does not wail on-off); a car that STOPS mid-drive (pulling out of its bay, a red light, the jam) keeps it for up to 8 s (`SirenQuietAfterSeconds`; the owner's `VehicleLights.SirenHeldSince`, ⛔ not on the wire) — standing longer is being stuck: beacon only; an ARRIVED car (its drive done) is silent at once. 📐 Measured on `lc-showcase-square` over HTTP: the ambulance paused 5 s at its bay exit and went 15 → 13 → 15 before the hold; stopped, stuck or on scene: beacon only. ⛔ SUPERSEDED `2027-01-01` (CE-3936): one threshold for on and off — stop-and-go in the jam toggled it |
| ⭐⭐ **CE-3936 (`2027-01-01`) — the ONE writer, kept** | a behaviour that puts the beacon on (a crew RESPONDING) writes the crew's SWITCHES — bit 2 beacon and bit 3 siren: the siren then sounds whenever it moves, a priority move or not (the police car to its stand drives StronglyPrefer), and it is lit and silent while it stands; a crew's manual beacon (bit 2 alone) stays silent — `EmergencyRunBehavior.SetBeacon`, used by the emergency runs and the traffic stop — ⛔ never bits 0 / 1, which the rule recomputes every frame. 📐 Before: `SetBeacon` wrote bits 0 + 1 itself, the rule wiped them the next frame on a car that was not priority-driving ⇒ 3 → 0 → 3 every frame (222 / min in `s6-traffic-stop`; ~2 400 beacon / siren changes in 20 min in `lc-showcase-square`, seen live by the user). Rail `CE3936_ASwitchedBeacon_StaysLitWhileStanding_AndTheSirenHoldsThroughACrawl` |
| blackout | `Discipline` Blackout / Off: neither lit nor sounding; the switch is kept |
| types | only a type carrying `Gen.EmergencyService`; it gets light group id 9 `EmergencyBeacon` (socket `light_emergency`) beside its class's groups |
| request | `LightsRequestEvent.Beacon` (Keep · On · Off; not Keep ⇒ the discipline is ignored) — the existing interaction kind 16 with one appended byte; `VehicleRequests.SwitchBeacon` |
| sound | `SoundSynth.Siren` (sound type 7396, a generated two-tone placeholder, heard to 600 m), a loop of its own beside the engine in `SoundSources`; a model / file replaces it |
| DIS | ⚠ the mapping lives in the gateway (pjanec/SimNetGateway): two rows added to `docs/reference/NED_DDS_Protocol.md`'s lights table + a NOTE for the gateway; the S1 proof reads the HROT field (D-21) |
| ⛔ | `light_beacon` stays the aircraft anti-collision socket |

⏳ **Proof:** rails `CE13297_*` (the rule, the translator byte, the request, the siren loop). The `lc-beacon` scenario is not built: its terrain `living-town` is on
`coordinator` / `terrain`, not yet on `backend`, and it also needs an operator way to switch the beacon and a check that reads the byte.

## 6h. Getting in and out through a DOOR *(CE-13409, drone, `2026-12-31`; [handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Drone_Vehicle_Doors_And_Boarding.md); build-state: BUILT `2026-12-31` — steps 0, 1 and 2; ⭐ CE-13418 the lab's numbers for EVERY vehicle are in the TKB, and the HMMWV, the VAB and the Puma joined: §6h.1, which overrides the numbers here)*

🔒 User, `2026-12-31`: *"Unreal now has animation for entering the car … The same for exiting"* · *"cooperation between the character and the vehicle, so that the vehicle can open the doors"* ·
*"the trenches were tuned to work pretty well. Be careful about changing it"*. The motion contract with the IG is [agreed](../../blueprints/batches/NOTE_Coordinator_To_Ship_Car_Doors_Contract_Agreed.md).

**INVENTORY** *(codebase-memory `search_graph` `.*(VehicleOpening|OpeningRequest|LinkTraversal|TraversalKind|SeatPose|EmbarkExecutor|BoardingPoint).*` (277 with the scenarios' saved ones), then grep; coverage cannot be checked through the CLI)*:

| question | measured | where |
|---|---|---|
| a man carried into a seat over time | ⭐ **exists**: seated at once, then `CarrySystem.SeatOne` carries him along a `LinkTraversal` whose far end follows the seat (over a boat's side, CE-3737) | `Terrain/CarrySystem.cs` |
| ... and out of one | the same crossing begun at the dismount (`Embarkation.StartOverSide`), played by the walker's step | `Embarkation.Disembark` |
| a man held until the way is open | `EmbarkationSystem.HoldForRamp`: the command is carried to the next frame | CE-3746 |
| who opens a door | `VehicleOpeningsSystem`, watching the seats (§6a): opens AFTER the seat changed, for the seat's ROLE, all doors of that role | §6a |
| where he walks to | `Embarkation.BoardingPoint`: beside the hull's right side, whatever his seat; the range is a circle round the centre | `EmbarkNodes.Embark` |
| the wire | `dtLinkTraversal` sends a crossing once at its start (kind, ends, start, length) | CE-3725 |

```mermaid
classDiagram
  direction LR
  class OpeningDto { <<existing, + data>> Name · Seats · Style · PointX / PointY · ExitPointX / ExitPointY · Hinge · + In · + Out }
  class BoardingClipDto { <<NEW, CE-13418>> Seconds · Opens, Shuts at and over · Moves · Turns · Headings · Of(style, out) }
  OpeningDto --> "2" BoardingClipDto
  BoardingDoors ..> BoardingClipDto : ClipOf(door, out)
  class VehicleOpeningsCatalog { <<existing>> ServingMask by SEAT · + DoorServing(vehicle, seat) · + DoorPoint(vehicle, door) }
  class LinkTraversal { <<existing, + fields>> Kind · From · To · Elapsed · Duration · + OpeningIdPlus1 · + Side · + Vehicle (wire: VehicleId, CE-13433) · + Moves, Turns, Yaw }
  class TraversalKind { <<existing, appended>> EnterVehicle 9 · ExitVehicle 10 }
  class LinkTraversals { <<existing>> At(): + ONE arm of its own for 9 and 10, the lab clip · the trench arm untouched }
  class BoardingDoors { <<NEW static>> TryEnter · TryExit · PointFor(man, vehicle) · Busy(vehicle, seat) · StillGettingIn · InDoorwayOf(man, vehicle) }
  class CarrySystem { <<existing>> SeatOne: a man just seated through a door crosses to the seat }
  class Embarkation { <<existing>> Disembark: seat to door point, a crossing · BoardingPointFor(man) = his seat's door }
  class EmbarkationSystem { <<existing>> + a door another man is using: he waits his turn }
  class VehicleOpeningsSystem { <<existing>> the leaf timed inside the crossing }
  class EmbarkExecutor { <<existing>> Running until he SITS }
  class CarKinematicsSystem { <<existing>> a car stands while a man is getting in or out }
  BoardingDoors ..> VehicleOpeningsCatalog
  BoardingDoors ..> LinkTraversal : begins
  LinkTraversal --> TraversalKind
  LinkTraversals ..> LinkTraversal
  CarrySystem ..> BoardingDoors
  Embarkation ..> BoardingDoors
  EmbarkationSystem ..> BoardingDoors
  VehicleOpeningsCatalog --> OpeningDto
  class VehicleImpactSystem { <<existing>> never strikes a man in its own doorway }
  VehicleImpactSystem ..> BoardingDoors
  EmbarkExecutor ..> LinkTraversal
  CarKinematicsSystem ..> BoardingDoors
```
*What it shows: no new system and no new component. Getting in is the boat's boarding with a door where the boat has a rail.*

```mermaid
sequenceDiagram
  participant M as the man (EmbarkNodes, EmbarkExecutor)
  participant O as EmbarkationSystem (the vehicle's owner)
  participant D as VehicleOpeningsSystem (the same owner)
  participant C as CarrySystem (his position's owner)
  participant W as the wire (164 crossing, 243 openings)
  M->>M: walks to HIS seat's door point
  M->>O: EmbarkEntityCommand
  O->>O: is somebody using that door? then next frame again
  O->>O: TryEmbark: the seat is his, he is listed
  O->>D: the seat changed hands
  D-->>W: the leaf Opening at 1.13 s, Closing at 3.63 s
  C->>C: just seated, away from his seat: EnterVehicle, door point to seat, 5.47 s
  C-->>W: kind 9, ends, start, length, the opening and its side
  C->>C: at its end he sits, hidden as before
  M->>M: Embark is Running until then, then Success
  Note over M,C: getting out: the seat empties at once, ExitVehicle carries him seat to door point in 5.80 s, then he may walk
```

```mermaid
graph TD
  subgraph SimHost
    CS[CarrySystem: every seated man, end of PostSimulation]
    CK[CarKinematicsSystem: the walker's step plays the way OUT; a car stands while a man gets in]
  end
  subgraph "Interactions capability, every node, on what it owns"
    ES[EmbarkationSystem] --> VO[VehicleOpeningsSystem]
  end
  NB[EmbarkNodes, Arrest, CarryNodes: the brain's node] -. commands .-> ES
  ES -. the list .-> CS
```
*Caption: the leaf is timed on the vehicle's owner and the man moves on his position's owner; both start from the same seat change, a frame apart on a cluster.*

| id | decision | rejected: the one fact against it |
|---|---|---|
| **DB-1** | only a door with a POINT and a seat with a PLACE is crossed — the six ground types of the lab and the three civil helicopters (427, 428, 429: cockpit doors and a side door each side, only while on the ground); every other type boards as before | all vehicles at once: a wide blast radius while stability comes first (R-4473) |
| **DB-2** | ⛔ no new request verb: the arbiter sees the seat change, which now happens at the START of the crossing, so the door does open before he sits | a verb asked before the seat is his: a second path beside the one that needs no wiring (§6a) |
| **DB-3** | one man at a time through a door | two crossings in one doorway: they pass through each other |
| **DB-4** | the car does not drive while a man is getting in **or out**; a car already moving (0.5 m/s) puts him in his seat, or on the ground, at once; ⭐ and its own hull never strikes or crushes a man in its doorway (`BoardingDoors.InDoorwayOf`, the vehicle named on his `LinkTraversal`, not on the wire). 📐 Measured on `ir-incident-medics`: two medics stepping out while their 5 t ambulance still rolled at 0.4 m/s were killed under it by the run-over rule | letting it drive: he slides along beside it for 5 s ⭐ `CE-13448`: the same where SUMO drives it (its top speed is 0 while somebody is in a door), and those aboard are moved with a car SUMO takes into its lane: 📐 `lc-beacon`, a policeman left behind for one tick "got in" again for 5.5 s while the car drove off |
| **DB-5** | he is SEEN and can be hit while he crosses; hidden from the moment he sits | hidden from the start: a man vanishes at the kerb |
| **DB-6** | the opening and its side ride on `LinkTraversal` and its topic, appended | the embark action's state: it is brain-local, and a prisoner or a casualty has none |
| **DB-7** | a man who is carried, down, or lifted in (a casualty, a stretcher) does not cross: he is loaded as before, the rear doors held open. ⭐ A man who is DOWN gets a seat in the BACK, never the one beside the driver, and his bearer walks to THAT seat's door (`CarryNodes.LoadCasualty`): an ambulance's rear | a stretcher case stepping in |
| **DB-8** | *(step 2)* the crossing plays the IG's MEASURED clip: he stands at the door until it is open, moves into the seat, sits while he pulls it shut; and out the same way back. Its own arm of `LinkTraversals.At` (⛔ the trench `Climb` untouched) | a straight line over the whole time: he slid through a closed door |

### 6h.1 The lab's numbers in the TKB, for every vehicle *(CE-13418, drone, `2027-01-01`; build-state: BUILT; [handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Drone_Boarding_Numbers_Into_The_Tkb.md))*

🔒 User: *"All the door vehicle/entry/exit point and timing data should go to the tkb."* Source: [unreal-ig's all-vehicles note](../../blueprints/batches/NOTE_UnrealIg_To_Coordinator_Boarding_Lab_All_Vehicles.md).

📐 **The lab's door points are one offset from the seated man's hips per style** (all seven doors agree to the centimetre), so a door is built from its SEAT (`VehicleDoors`, the ONE builder both built-in catalogues use):

| style | boards from (forward, out) | got out at | faces: in → out | in | out |
|---|---|---|---|---|---|
| Sit, StepUp | +0.29, +1.78 m | +0.39, +1.80 | −101° → +84° | 5.47 s | 5.80 s |
| Climb | +0.14, +0.88 | +0.16, +0.89 | −82° → +85° | 4.37 s | 6.00 s |

Each door carries its two clips (`OpeningDto.In` / `Out`, a `BoardingClipDto`): the length, when and how fast the leaf opens and shuts, when he moves, when he turns, the two headings. A door that states none has its style's.

| id | decision | rejected: the one fact against it |
|---|---|---|
| **DB-9** | the clip is DATA on the door; the crossing copies what it needs when it begins (shares and headings, not on the wire: a replica's place and heading are its transform) | a style byte on the crossing and a table in code: two owners of one number |
| **DB-10** | a leaf swings at the clip's pace: `OpeningSlot.Seconds`, in the slot's padding, appended to topic 243; 0 = the type's `OpenSeconds` | the type's one `OpenSeconds`: the two ways differ (0.6 and 1.04 s in; 1.2 s out) |
| **DB-11** | a CUFFED man opens nothing: his escort holds HIS door open (`HoldLoadingDoors` with a seat), and it shuts behind him although it was held | held until the car drives: the prisoner rides to the gate with the door open |
| **DB-12** | door ids are the IG kits': front left 0, right 1, rear left 2, right 3 (the ambulance: rear leaves 0, 1, cab 2, 3) | HROT's 1 to 4: every renderer renumbers |
| **DB-13** | a land vehicle with a ramp and no deck (`BoardingDoors.RampOf`: the Puma) is boarded from the ramp's foot once it is down; out, men stand beside the foot as from a landing craft | a walkable deck: nobody walks about in it, and the IG carries him from the foot to his seat |
| **DB-14** | the man in the HMMWV's roof ring climbs in as before | a door clip that ends with him SEATED, though he stands |

📐 **A man may start his clip up to 0.8 m from the door's point** (`AtDoorM`). 0.5 m was tried: three men who all wanted the seat beside the driver jammed at its door for 12 s. ⏳ The cause is that each walks to the seat free NOW, so men told together walk to one door.
⏳ Estimates until the lab measures them: every door in a vehicle's BACK (the ambulance's, the VAB's), the Defender's and the Ural's back seats, the news van, the helicopters.

### 6h.2 A squad goes in and out of an APC at its rear *(CE-13421, ship, `2027-01-01`; build-state: BUILT; [handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Ship_Apc_Rear_Ramps_And_Doors.md))*

**INVENTORY** *(`search_graph` Class `.*(Detour|RoundHull|HullClear|Parked|WaterSteer|ObstacleBake|WalkRound|Boarding|VehicleOpenings|Embarkation).*`: 35 results, the one detour round a hull for a man is `OpenWaterSteer` (`LaneDetour` is a traffic car's); then grep over `RampOf`, `WaitsForRamp`, `HoldForRamp`, `PointFor`; coverage cannot be checked through the CLI)*: the ramp comes down before anyone goes in (DB-13) or out (CE-3746), and goes up by itself behind the last: ⛔ no second ramp rule. 📐 Two things were missing, measured live with six men in front of a Puma: they walked to its ramp THROUGH it, and all six were set down behind it in one instant.

```mermaid
sequenceDiagram
  participant M as man (Embark)
  participant B as BoardingDoors
  participant W as NextRound (the shortest way round)
  participant A as arbiter (EmbarkationSystem)
  M->>B: RoundHull(his door or ramp)
  B->>W: one box, the vehicle he boards
  W-->>M: the corner to go round by, or straight
  M->>A: EmbarkEntityCommand at the ramp's foot
  A->>A: ramp down? the last man 0.9 s ago?
  A-->>M: seated, or the command again next frame
```
*What the picture shows: where he walks is his own step; whose turn it is on the ramp is the arbiter's, in and out alike.*

| id | decision | rejected: the one fact against it |
|---|---|---|
| **DB-15** | he goes round the vehicle HE boards by the SHORTEST way past its corners (1 m off the hull), and straight on as soon as his line clears it. ⭐ Each step shortens that way and lengthens the other, so he keeps to it with nothing remembered. ⛔ SUPERSEDED, the same day: the swimmers' `OpenWaterSteer`, which picks a side by bearing and keeps it by the mover's state; asked afresh beside the hull it named two corners in turn, and a medic 6 cm off an ambulance never boarded ([drone's note](../../blueprints/batches/NOTE_Drone_To_Coordinator_CE13421_Two_Corners_In_Turn.md)) | avoidance in the general walker: it knows a vehicle's middle only, and changing it touches every scenario (R-4473) |
| **DB-16** | one man every 0.9 s over the ramp of a vehicle with no deck (`RampPaceSeconds`) | a crossing with a clip as through a door: DB-13 leaves the picture from the foot to the seat to the IG |
| **DB-17** | nothing turns the APC's rear away from the threat | no design asks for it (searched `docs/` and `.dev/`) |

⭐ Scenario `hv-squad-rear-ramp` (27 rows, small range): a Puma and a VAB. ⭐ CE-16047: the way round is now every walker's own, for any vehicle that stands ([Motion Domains §5n](../motion-models/DESIGN_Motion_Domains.md)); `BoardingDoors.RoundHull` is gone.

### 6h.3 Nobody appears beside a vehicle that has doors *(CE-13447, ship, `2027-01-01`; build-state: BUILT; [handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Ship_Dismount_Through_Doors.md))*

🔒 User: *"make sure this feature works instead of the usual teleporting of the guys from inside the car next to the car"*.

**INVENTORY** *(grep over `TryExit`, `TryEnter`, `StandAt`, `EjectAll`, `DisembarkEntityCommand`, `EjectPassengersCommand`, `ExitKind`, every hit opened; the types by `search_graph` in §6h.2's inventory; coverage cannot be checked through the CLI)*: one arbiter (`EmbarkationSystem`), one way out (`Embarkation.Disembark`), one follower on the node that moves the man (`EmbarkedStateSystem`). ⛔ No third path. They set a man down at once when:

| # | when | where | now |
|---|---|---|---|
| T1 | the vehicle rolls at 0.5 m/s or more | `BoardingDoors.TryExit` / `TryEnter`, `Drives` | beside the hull, or in the seat, at once |
| T2 | his seat is in no door's list, or has no place (the HMMWV's gunner, seat 3) | `BoardingDoors.Of` | the same |
| T3 | "everyone out" with ONE man aboard who cannot walk | `OutByTheDoors` gives up for all | all set down in a column |
| T4 | over a ramp with no deck (the Puma) | `Embarkation.Disembark` `overRamp`; `TryEnter` knows doors only | at the foot, or in the seat, at once |
| T5 | a man who is down, carried, or a load | `Walks` | ⭐ right as it is: others lift him (DB-7) |
| T6 | a type with no doors at all | DB-1 | ⭐ right as it is |
| — | a wall or another hull at the door's point | nobody looks | he steps into it |

```mermaid
classDiagram
  class EmbarkationSystem { <<exists>> +Execute ; -OutByTheDoors : each man for himself  CHANGED }
  class Embarkation { <<exists>> +Disembark : ramp crossing  CHANGED }
  class EmbarkedStateSystem { <<exists>> follower on the moving node  CHANGED }
  class BoardingDoors { <<exists>> +Of CHANGED ; +TryExit ; +TryEnter ; +DoorFor(man, seat) NEW ; +WaitsForStop NEW ; +Crosses NEW }
  class SeatPops { <<NEW>> +Note(world) who popped }
  class LinkTraversal { <<exists>> kinds 9 and 10 ; OpeningIdPlus1 ; Side }
  EmbarkationSystem --> BoardingDoors : may he go now?
  Embarkation --> BoardingDoors : his crossing
  EmbarkedStateSystem --> BoardingDoors : the same crossing
  BoardingDoors --> LinkTraversal : door or ramp
```
*What the picture shows: one answer to "which way does he take", asked by all three.*

```mermaid
sequenceDiagram
  participant M as order (get out)
  participant A as EmbarkationSystem
  participant B as BoardingDoors
  participant L as the man
  M->>A: DisembarkEntityCommand
  A->>B: DoorFor(his seat): his door, else the nearest free one, or his ramp
  alt it rolls, or a hull stands in every door
    A-->>M: no, and why. He asks again himself while his order lasts
  else the doorway is in use
    A->>A: held, asked again next frame
  else
    A->>L: crossing 10 from his seat to that door's point (or the ramp's foot)
  end
```
*What the picture shows: what used to set him down now makes him wait.*

```mermaid
graph TD
  E[EmbarkationSystem: the vehicle's owner] --> D[Embarkation.Disembark]
  S[EmbarkedStateSystem: the node that moves him] --> T[BoardingDoors.TryExit]
  D --> T
  T --> K[CarKinematicsSystem plays the crossing]
  D -. beside the hull: only T5 and T6 .-> X[set down]
  classDef dead stroke-dasharray: 4 4
```
*What the picture shows: who runs it, and the one way left to be set down.*

| id | decision | rejected: the one fact against it |
|---|---|---|
| **DB-18** | over the Puma's ramp he CROSSES: kind 9 / 10 with the ramp's opening id, side 0, between the foot (−4.53, 0) and the ramp's top (−3.03, 0, 0.53), at a walk; the 0.9 s pace stays (DB-16). ⛔ Supersedes DB-13's "stand beside the foot" and DB-16's rejected column | leaving it to the IG: with no crossing it draws a man popping out (its note) |
| **DB-19** | the HMMWV's gunner gets down into the cab and out by the REAR-RIGHT door, and in the same way (seat 3 joins that door; the crossing runs to the rear-right seat's place). ⛔ Supersedes DB-14 | over the roof: the IG has no clip for it |
| **DB-20** | a vehicle that rolls: he waits for it to stop, in and out. ⛔ Supersedes DB-4's "at once" for a vehicle with doors | a jump from a moving car: no clip, and no design asks for it |
| **DB-21** | "everyone out": each who can walk goes by his door; only those who cannot are set down as before | all or nothing: one wounded man put a whole crew out at once |
| **DB-22** | a seat no door serves takes the nearest door of his vehicle | |
| **DB-23** | a door whose point has no room (no walkable ground, a standing hull over it) is passed over for the nearest other; none free ⇒ he waits | stepping out into a wall |

**As built** (`2027-01-01`):
- DB-20: the owner REFUSES while it rolls; `DisembarkExecutor` sits and waits up to 15 s for it to stop, then asks (again, when it was told no). ⛔ Not held by the owner: a held command outlives its order, and a man would get out at the next halt for an order long given up. "Everyone out" is the vehicle's own, and is held until it stands.
- ⭐ DB-20, CE-13470 (`2027-01-02`; the user, live: *"officer got out … likely before the car stopped"*): in as well as out (only the way out was built on `2027-01-01`; a man told to board a rolling car was in his seat at once), and "stands" is under 0.15 m/s (`BoardingDoors.StandsMps`), no longer 0.5. 📐 From the recording of `lc-showcase-dog-attack`: he began at 0.39 m/s; once begun, the car stood dead still to the end, both ways. Held, it kept the 0.39 m/s on record and crept on with it after: the hold now stores 0. The repeated "getting in" of seated men at 12 m/s was already gone (CE-13448: those aboard move with a car the traffic takes over). Check: `pops` with `"is": "moving"`, by the ground the vehicle covers. ⭐ What the user saw was mostly this: at the end of its traffic leg a car was taken back AT REST, from 12 m/s to 0 in one tick, and the officer got out of a car that did stand; it is taken back at its speed and braked (`TrafficShadowFollowSystem`). And it brakes for its road point while the traffic still drives it (`TrafficHandoverSystem.ApproachSpeed`, 2.5 m/s², on its final straight): 📐 `ir-traffic-accident`'s front car, ordered to x 108, stood still at 102 before, rolled past without this, rests at 107 now. ⭐ The pickups (106 and the technicals) have cab doors: with none, a wrecked one's driver appeared beside it; who stands in the bed has none and climbs over the side (DB-22 does not apply to a standing seat no door names).
- DB-21: with anyone walking out, the vehicle's own fixed weapons and devices stay aboard (`EjectAll(butSeats)`); before, its machine gun was set down beside it.
- DB-22: 📐 of 29 types with a door or a ramp, two seats had no door: the HMMWV's gunner (DB-19) and the cabin HMMWV's commander.
- DB-23: no walkable ground at ANY door (a car on a ferry's deck) ⇒ he goes by his own.
- DB-18 holds for every land vehicle with a ramp and no deck. ⛔ SUPERSEDED `2027-01-01`: "only the Puma's" (and before that, wrongly, "the Bradley's and the AAV7's too"). ⭐ **DB-24 (CE-16050):** a ramp NO SHAPE was given for gets one from the type's body: hinged on its bottom edge at the rear face, 0.75 m up, 1.75 m long, half the hull wide but at most 1.8 m, its lip on the ground (⚠ design values; a measured shape wins, as the Puma's). It covers the Bradley (101), the AAV7 (143), the demo APC (2001) and any later type of the class; rejected: three hand-written shapes, which leave the next APC out. A ramp whose foot is in water deeper than 1.2 m is no way out (the AAV7 swims). A crew seat with no door (the demo APC's gunner) uses the ramp. At the top, or on the back seat, the vehicle's own carry takes him.
- Checks: the scenarios' cue `pops` (`SeatPops`, [Scenario Regression](../../DESIGN_Scenario_Regression.md)). ⚠ Still at once: a man who boards from more than 2.5 m from his door (`NearDoorM`), and one half in when the car is driven off; the cue sees both.

**Done when** (R-4277): a scenario per vehicle, out and back in: the HMMWV's four and its gunner · a VAB section · a Puma section. Rows: every man out or in has a crossing that names a door or the ramp of THAT vehicle, from his seat to its point; it opens before he steps out and shuts after. And in EVERY door scenario (`lc-car-doors`, `lc-army-doors`, `hv-squad-rear-ramp`, the new ones): ⭐ nobody goes from seated to standing beside a vehicle without a crossing. Rails red-proved, strict parallel, threads 1 / 4 / 8, smoke.

## 7. The shared LOOK library — every renderer derives the same picture *(CE-4671, `2026-11-18`)*

🔒 Request (`2026-11-18`, the same lane): *"Move these rules (kinds, anchors, timings, which munition gives which effect) into a shared library with no
presentation dependency. HROT's map should keep using it, and external renderers' gateways should use it too … The same library is the home for the
person-appearance resolver … Pure functions over components and events; deterministic; no Stride, no ImGui."*

⭐ **The overlap with §3:** `VehicleLook` (VA-2) IS such a derivation — so the library is ONE home for three readers: vehicles (this design),
effects, and people (`DESIGN_Person_Outfits.md`). ⛔ Not three libraries.

| measured `2026-11-18` | where | ⛔ what ties it to presentation today |
|---|---|---|
| the effect RULES — muzzle flash per fire event (none for silent weapons, bombs), explosion + ground mark per detonation, impact puffs and marks per surface, dust for inert thrown items and broken barriers; kinds and lifetimes from `EffectTkbCatalog` (the round's `Effect.Set`, else its calibre class, VE-D) | `Hrot.Presentation/Effects/EffectSystems.cs` (`EffectSpawnSystem`, 525 lines) | the rule and the SPAWNING (effect entities on each map host) and two HUD feeds (player messages, the kill feed) share one system |
| the wreck's flames ~60 s and smoke ~180 s | `WreckSpawnSystem` (same file, :449) | a per-display decision ⇒ the thermal `FireState` (CE-4660) replaces the decision; the library keeps only "smoke after the fire" |
| the person-appearance resolver | `Map3D/Outfits.cs` (624 lines), `Wardrobe.cs`, `KitFromTkb.cs` | the resolved look carries `Raylib.Color` |

| # | question | ⭐ lean | why |
|---|---|---|---|
| **LK-1** | where | ⭐ ONE new assembly **`Hrot.Look`** (refs `Fdp.Toolkits` + `Hrot.Core`; ⛔ no Raylib, Stride, ImGui or `Hrot.UI`) — `VehicleLook`, `EffectRules`, `PersonLook` | the person resolver needs `Hrot.Core.Tkb`, so it cannot sit in `Fdp.Toolkits`; one home for all three keeps renderers agreeing (ruling 9) |
| **LK-2** | the effect rules | ⭐ split RULE from SPAWN: `EffectRules.For(event, view, tkb) → EffectSpec[]` (kind, anchor, lifetime, size — pure, deterministic, 0 B on the steady path); `EffectSpawnSystem` keeps spawning the map's effect entities FROM the specs; the HUD feeds move out of it (they are not effects) | a gateway calls the same function on its node's events and gets the same flashes and marks |
| **LK-3** | the wreck | `WreckSpawnSystem` retires into the thermal `FireState` (CE-4660, dispatched); `EffectRules`/`VehicleLook` answer "smoke after the fire" from the spot's end + the type's smoulder seconds | one truth: fire is simulation state |
| **LK-4** | people | `PersonLook.Of(view, entity, tkb) → PersonAppearance` — the outfit, colours as a plain RGBA struct (⛔ no `Raylib.Color`), the face, the extras (Person Outfits design); the map converts to its colour type when drawing | the resolver is already pure apart from the colour type |
| **LK-5** | determinism | every function a pure function of components, events, the TKB and an entity-seeded random (the outfits' seeded variety) — never the wall clock, never a frame count | the same picture on every renderer, in replay too |
| **LK-7** | ⭐ *(approved `2026-11-18`)* effect CATEGORIES vs the DIS entity type | ⭐ BOTH, for different jobs: every `EffectSpec` carries ① the munition's DIS entity type (identity — every TKB type has one, `TkbMaster.DisType`) and ② OUR category = kind × size class × surface (§7a), built to map ONE-TO-ONE onto DIS's detonation-result vocabulary | the DIS type says WHAT exploded, not how it looks (a renderer without that munition's asset cannot size it); the category is the look every renderer and our map share; the gateway fills both DIS fields by table |
| **LK-6** | the order | ⭐ FIRST move what exists (the effect rules, the person resolver) with their rails unchanged — a pure refactor; THEN `VehicleLook` grows there with VA-S1 | moving first is cheap and testable (the map's rails must stay green); new code then lands in its final home |

| slice | builds | done when |
|---|---|---|
| **LK-S1** | `Hrot.Look`; `EffectRules` extracted, `EffectSpawnSystem` spawns from it, the HUD feeds moved out | the map's effect rails (`EffectTests`, the 3-D frame rails under `xvfb-run -a`) green UNCHANGED; a rail calls `EffectRules` with no presentation assembly loaded |
| **LK-S2** | `PersonLook` extracted (RGBA, no Raylib) | the outfit / wardrobe rails green unchanged; the same rail with no presentation assembly |
| **LK-S3** | `VehicleLook` lands here (VA-S1 onward) | as §6 |

### 7a. Effect categories *(LK-7, approved `2026-11-18`)*

| today (measured) | where |
|---|---|
| an effect TYPE = kind (MuzzleFlash · Explosion · Decal · Tracer · Fire · Smoke · Flare · Chaff) + duration, size, colour, fade | `EffectVisualDto`, `EffectDtos.cs:7-52` |
| an AMMO type names its effect set (which flash, explosion, mark) — HEAT and APFSDS of one gun differ | VE-D, `Effect.Set` |
| no set ⇒ a default by SIZE CLASS Small · Medium · Large · Huge, from damage per hit (< 50 small, ≥ 500 large) or explosive mass (0.01 / 1 / 5 kg) — a hit and a miss look alike | `EffectTkbCatalog.cs:46-60` (CE-1231) |
| impacts: a puff + a mark per surface a round enters or leaves, by the same class | CE-1129 |

| ⭐ the `EffectSpec` every renderer receives from `EffectRules` | |
|---|---|
| `Kind` · `SizeClass` (Small · Medium · Large · Huge) · `Surface` (Ground · Water · Building · Vehicle · Air) | our category — the look |
| `MunitionDis` | the munition's DIS entity type — the identity, for a renderer with its own asset and for interop |
| `EffectType` (TKB id) | the exact per-ammo override, when one is set |
| anchor, lifetime, size | as today |

⭐ The category set is chosen so that kind × size × surface maps 1:1 onto DIS's detonation-result codes (HE hit small / medium / large, dirt blast
small / medium / large, water blast, building hit, air burst, smoke …). ⭐ **Pinned `2026-11-19` (VA-S6):** the table is in
[`NED_DDS_Protocol.md`](../../reference/NED_DDS_Protocol.md) §"Appearance and thermal mapping" → *Detonation result* — SISO-REF-010 codes 0–33 as KDIS and
OpenDIS-7 both state them (⚠ not read from the SISO document itself); a KINETIC round on a vehicle ⇒ 10 Armor-piercing hit, a smoke burst ⇒ 5 Detonation
(the munition type says smoke). ⛔ SUPERSEDED: "the exact code list is pinned by the gateway slice (VA-S6) — not verified here".


### 7b. LK-S1 — the effect rules in `Hrot.Look` *(ui, `2026-11-18`; UML drawn before the build, folded to the as-built after)*

```mermaid
graph TD
  FT[Fdp.Toolkits] --> LK[Hrot.Look]
  HC[Hrot.Core: EffectTkbCatalog, EffectAnchor, EntityClassTable] --> LK
  LK --> HP[Hrot.Presentation: the map]
  LK --> GW[a gateway on a node - future]
  HP -->|MapInteraction.InteractionSystems, node side| K[each map host's kernel, PostSimulation]
  HP -->|ReplayBrowserSubsystem runs them itself| RB[the Replay Browser]
```
*What the picture shows that prose hid:* `Hrot.Look` sits BELOW the presentation (no Raylib / ImGui / `Hrot.UI` reference), so a gateway can call the
same rules; the map still reaches its kernel only through `MapInteraction`, and the Replay Browser runs the same two systems by hand — both callers
get the HUD-feed system next to the spawner, or the feeds go dark there.

```mermaid
classDiagram
  class EffectRules {
    <<static, Hrot.Look>>
    +ForShot(fire, world, tkb, now, into) int
    +ForDetonation(hit, world, tkb, now, into) int
    +ForImpact(impact, world, tkb, now, into) int
    +ForContactBreach(breach, tkb, now, into) int
    +ForFrame(world, tkb, now, into) int
    +IsInertHandItem(tkb, ammo) bool
    +ImpactDamage(world, tkb, impact) float
    +SurfaceOf(impact) Vector3
    +MarkRotation(normal) Quaternion
  }
  class EffectSpec {
    <<struct>>
    +EffectKind Kind
    +CalibreClass SizeClass
    +EffectSurface Surface
    +DISEntityType MunitionDis
    +long EffectType
    +Vector3 At
    +Quaternion Rotation
    +EffectAnchor? Anchor
    +float Lifetime
    +float Size
  }
  class EffectSurface { <<enum>> Ground Water Building Vehicle Person Air }
  class FiringBlasts { <<static, Hrot.Look>> +BlastOf() FiringBlast +BackblastPoint() Vector3 +TypeOf() +KindOf() }
  class VisualFamilies { <<moved to Hrot.Look, namespace kept>> +Of(template) VisualFamily }
  class EffectSpawnSystem { <<Hrot.Presentation>> -Spawn(spec) ; keeps decoys, sounds, recent shots, hit memory, housekeeping }
  class HudFeedSystem { <<Hrot.Presentation, NEW>> player messages ; kill feed }
  class WeaponKits { <<Hrot.Presentation>> BlastOf / KindOf / TypeOf forward to FiringBlasts }
  EffectRules --> EffectSpec : appends
  EffectSpec --> EffectSurface
  EffectRules --> FiringBlasts
  FiringBlasts --> VisualFamilies
  EffectSpawnSystem --> EffectRules : one rule per event
  WeaponKits ..> FiringBlasts : forwards
```
*What the picture shows that prose hid:* the RULE (which effects, where, how long) and the SPAWN (an entity per spec) are two classes now; the blast
rule pulls the type classifier (`VisualFamilies`, `WeaponKind`) down with it — moved with its namespace so no presentation caller changes; the
HUD feeds leave the effect system for their own.

```mermaid
sequenceDiagram
  participant K as kernel PostSimulation
  participant H as HudFeedSystem
  participant S as EffectSpawnSystem
  participant R as EffectRules
  K->>H: Execute (also in a replay)
  H->>H: messages, kill feed (feature-gated)
  K->>S: Execute
  S->>S: strikes and hit memory, then stop if a replay
  S->>R: ForContactBreach(each breach)
  R-->>S: dust spec
  S->>R: ForShot(each fire) after recent shots and the sound
  R-->>S: flash spec, blast spec
  S->>R: ForImpact / ForDetonation
  R-->>S: puff + mark / explosion + ground mark
  S->>S: Spawn(spec) = entity, SimTransform, TkbIdentity, Lifespan, EffectAnchor?, ScenarioIgnoreTag
```
*What the picture shows that prose hid:* the specs come back in the order the old inline code spawned them, so the effect entities are created in the
same order — the goldens and frames cannot move.

**As built (LK-S1, `2026-11-18`) — where it differs from LK-2 / §7a, and why**

| | as built | why |
|---|---|---|
| the signature | per event: `ForShot` · `ForDetonation` · `ForImpact` · `ForContactBreach`, and `ForFrame` (all four, in the map's order) — each APPENDS `EffectSpec`s to a caller's list and returns the count | ⛔ not `→ EffectSpec[]`: an array per event allocates; a reused list keeps the steady path at 0 B (rail `LKS1_AFrameWithNoEvents_AllocatesNothing`) |
| `EffectSurface` | Ground · Water · Building · Vehicle · **Person** · Air | a body that is not a vehicle needed its own (§7a had none); ⚠ Water is not told apart yet (reads Ground); Building = an impact more than 0.25 m off the ground — the category only, the map draws by `EffectType` |
| the classifier | `VisualFamily` / `VisualFamilies`, `WeaponKind`, `FiringBlast`, `FiringBlasts`, `AirMissiles` live in `Hrot.Look` UNDER THEIR OLD NAMESPACE `Hrot.UI.Common.Map3D` | the blast rule needs them; keeping the namespace made it a move with no caller edited (`WeaponKits` / `JetStores` forward). ⚠ known-rot: a `Hrot.UI.*` namespace in a non-UI assembly — rename when a renderer-facing name is chosen |
| the HUD feeds | `HudFeedSystem` (presentation), scheduled right before the spawner on every map host and in the Replay Browser | the two HUD rails changed ONE line each (the system they build), their assertions unchanged |
| unchanged | every effect type, position, anchor, lifetime and the creation ORDER | the map's effect rails pass unchanged (`EffectTests` 66 / 66 with the self-check) |

### 7c. LK-S2 — `PersonLook` in `Hrot.Look` *(ui, `2026-11-18`; the plan, drawn before the build)*

**INVENTORY** *(grep + the files read; `search_graph` for `PersonLook|Outfit|Wardrobe` found no look library — `2026-11-18`)*: the outfit RULES are
`Outfits.cs` (624 lines: `Outfit`, `FaceLook`, `PartDetail`, `Outfits.For / FaceOf / Details / ColourOfPart / CarColour`), `OutfitPalettes.cs` (53) and
`Wardrobe.cs` (107) — Raylib only through `Color`; but the INPUTS a gateway needs live in the map's `EntityBodyLayer3D` (2 300 lines): `SeedOf`
(network id, else index), `SideOf`, `OwnColourOf` / `ColourOf` / `HasEntityColour` / `ParseHex`, and the PERSON half of `TypeLook Resolve(template)`
(soldier, child — which reads the kit catalogue's default person height —, kit, elderly, sex, wardrobe, the type's colour). `KitFromTkb` (56) is a
vehicle's turret geometry over `ShapeKit`'s type head (`ShapeKit.cs` lines 1–308, Raylib-free) — moved with LK-S2 as the handoff lists it, but it is
`VehicleLook`'s material, not a person's.

```mermaid
classDiagram
  class Rgba { <<struct, Hrot.Look>> +byte R G B A ; +FromHex(hex) Rgba? }
  class PersonLook {
    <<static, Hrot.Look.People>>
    +Of(world, entity, tkb) PersonAppearance
    +FactsOf(template) PersonFacts
    +SeedOf(world, entity) long
    +OwnColourOf(world, entity, facts) Rgba?
  }
  class PersonFacts { <<struct>> Soldier Child Kit Elderly Sex Wardrobe TypeColour? }
  class PersonAppearance { <<struct>> Outfit Outfit ; long Seed ; ForceId Side }
  class Outfits { <<moved, namespace kept>> For / FaceOf / Details / ColourOfPart }
  class Outfit { <<record struct, colours Rgba>> }
  class EntityBodyLayer3D { <<Hrot.Presentation>> Resolve takes the person half from PersonLook.FactsOf ; draws with Rgba.ToColor() }
  PersonLook --> PersonFacts
  PersonLook --> PersonAppearance
  PersonLook --> Outfits
  Outfits --> Outfit
  Outfit --> Rgba
  EntityBodyLayer3D --> PersonLook
```
*What the picture shows that prose hid:* the outfit rules alone are not enough for a gateway — the FACTS (who the type is) and the seed / side / own-colour
reads move too, or a gateway would dress a man differently; the map's `Resolve` then TAKES its person half from `PersonLook.FactsOf` (one owner).

| ⭐ step | | the check |
|---|---|---|
| 1 | `Rgba` in `Hrot.Look`; the map's `ToColor()` / `ToRgba()` conversions in the presentation | — |
| 2 | move `Outfits`, `OutfitPalettes`, `Wardrobe` (namespace kept), their `Color` → `Rgba`; the person part indices `BlockFigure` names → `PersonParts` (forwarded) | the outfit / wardrobe rails, changed only where a test builds a `Raylib.Color` literal to compare (named in the report) |
| 3 | `PersonLook.FactsOf` = the person half of `Resolve`; `Of` = `SeedOf` + `SideOf` + `OwnColourOf` + `Outfits.For` | a `Hrot.Look.Tests` rail: `PersonLook.Of` on a world with no presentation equals what the map draws for the same entity (the same `Outfit`) |
| 4 | `KitFromTkb` + `ShapeKit`'s type head to `Hrot.Look/Kits` (namespace kept) | the kit rails unchanged |

**As built (LK-S2, `2026-11-18`) — where it differs from the plan above, and why**

| | as built | why |
|---|---|---|
| ⭐ the colour | `Hrot.Look.Rgba` (R G B A bytes, laid out like the map's colour); the moved files say `using Color = Hrot.Look.Rgba`, so the rules' text did not change; the map converts in ONE place, `LookColours.ToColor()` / `ToRgba()` | 20 draw sites in the map (body layer, face shader, held weapons and bows) convert at the boundary |
| one owner each | `PersonLook.SeedOf` / `SideOf` / `ColourOf` / `HasEntityColour` / `OwnColourOf`, `Rgba.FromHex` (the map's span parser, alpha ignored as before), `PersonLook.DefaultSize` / `ChildHeight` / `DefaultColour`, `PersonParts.TorsoIndex` / `HeadIndex` | the map's `EntityBodyLayer3D`, `ShapeKits.DefaultSize(Person)` and `BlockFigure` forward to them; `Resolve` takes its person half from the cached `PersonLook.FactsOf` |
| ⛔ NOT moved: `KitFromTkb` | stays in the presentation | its kit types (`ShapeKit.cs`'s head) import `Hrot.MuscleCharacter.Animation` and call `BlockFigure` / `ShapeKits` helpers — moving them drags the animation assembly into `Hrot.Look`; it is a VEHICLE's turret geometry ⇒ it moves with LK-S3 / VA-S1 (`VehicleLook`), where its owner decides the split |
| the rails | the outfit / wardrobe / kit rails' ASSERTIONS unchanged — 12 lines of `Map3DTests` changed TYPE only (helpers `ColourText` / `Light` / `Gap` take `Rgba`; four colour locals built as `Rgba`; four compares convert); the outfit fingerprint rail (every outfit field over many seeds) is unchanged and green ⇒ the outfits are byte-identical | ⭐ the proof that a gateway dresses a man as the map does: `PersonOutfitsRail.CE4671_LKS2_ThePersonLook_IsWhatTheMapDresses_ForEveryPersonType` (every person type × 4 men); `Hrot.Look.Tests.PersonLookTests` (no presentation) |

### 7d. CE-4670 — our 3-D map DRAWS the openings and the lights; the station's head-out and light keys *(ui, `2026-11-19`; drawn before the build; mockup [`docs/UX/vehicle-openings-lights.svg`](../../UX/vehicle-openings-lights.svg))*

**INVENTORY** *(`2026-11-19`)*: `search_graph name_pattern=.*(Socket|Hatch|Headlight|VehicleLight|Opening).* label=Class` → **1** (`TerrainOpening`, unrelated);
grep over `Hrot/Engine/Hrot.Presentation`, `Hrot/Engine/Hrot.Look`, `FDP/Engine/Fdp.Presentation` for `Socket|Headlight|Hatch` → no socket placement anywhere;
the socket NAMES exist only in `bodies.json` (`hatch_commander` · `hatch_gunner` · `hatch_driver` · `ramp_rear` · `door_front_left/right` · `door_rear` ·
`door_cabin` · `door_cockpit` · `door_crew` · `canopy` · `light_head` · `light_tail` · `light_brake` · `light_convoy` · `light_nav` · `light_beacon` ·
`light_landing` · `light_search` · `light_interior`) — ⛔ no kit or model carries them. The one precedent for "where on the box": `EntityBodyLayer3D.CrewEye`
(a commander's eye above the TURRET's roof, a quarter of its width left — CE-1200). The readers exist (`VehicleLook.OpeningProgress` / `Lights`, §6a / §6b);
the requests exist (`VehicleRequests.HeadOut` / `SwitchLights`); the station's HUD block is `PossessionStation.Hud.Lines` (`SeatLine`, `FireModeLine`).

```mermaid
classDiagram
  class VehicleSockets {
    <<static, Hrot.Look.Vehicles, NEW>>
    +Opening(socket, kind, boxes, out HingedPanel) bool
    +Lights(socket, kind, boxes, Span~LightPoint~) int
    +ColourOf(kind, left) Rgba
    +ExposedCrew(HingedPanel) HeadAndShoulders
  }
  class VehicleBoxes { <<struct>> BodyBox Hull ; BodyBox? Turret ; BodyBox? Cab }
  class BodyBox { <<struct>> Vector3 Centre ; Vector3 Half }
  class HingedPanel { <<struct>> Vector3 Hinge ; Vector3 Along ; Vector3 Across ; Vector3 Axis ; float OpenRadians ; bool OnTurret ; +Corners(progress) }
  class LightPoint { <<struct>> Vector3 At ; Rgba Colour ; float Radius }
  class VehicleLook { <<existing, Hrot.Look>> OpeningProgress ; Lights ; + CrewExposed(world, v, id) }
  class VehicleOpeningsCatalog { <<existing, Fdp.Toolkits>> Of(template) id kind socket }
  class VehicleLightsCatalog { <<existing>> Of(template) id kind socket }
  class EntityBodyLayer3D { <<Hrot.Presentation>> + DrawOpenings ; + DrawLights ; one BrakeLights ; CrewEye follows CrewExposed }
  class PossessionStation { <<Hrot.Presentation>> + H head out / in ; + U lights discipline ; + HUD lines }
  class VehicleRequests { <<existing, Fdp.Toolkits>> HeadOut ; SwitchLights }
  VehicleSockets --> VehicleBoxes
  VehicleSockets --> HingedPanel
  VehicleSockets --> LightPoint
  EntityBodyLayer3D --> VehicleSockets
  EntityBodyLayer3D --> VehicleLook
  EntityBodyLayer3D --> VehicleOpeningsCatalog
  EntityBodyLayer3D --> VehicleLightsCatalog
  PossessionStation --> VehicleRequests
  PossessionStation --> VehicleLook
```
*What the picture shows that prose hid:* WHERE a socket sits is a pure rule over three boxes (hull, turret, cab) in the shared library, so a gateway's renderer
places a hatch where our map does; the map only measures its kit's boxes and draws. A turret socket carries `OnTurret`, so it turns with the turret.

```mermaid
sequenceDiagram
  participant B as EntityBodyLayer3D (a vehicle, each frame)
  participant C as the catalogues (cached per type)
  participant L as VehicleLook
  participant S as VehicleSockets
  B->>B: the kit's boxes (hull, turret, cab) - cached per kind and size
  loop each opening of the type
    B->>L: OpeningProgress(id, now) and CrewExposed(id)
    B->>S: Opening(socket, kind, boxes) - a hinged panel
    B->>B: draw the lid rotated by progress x OpenRadians, a turret lid with the turret, an exposed hatch with head and shoulders
  end
  B->>L: Lights(v, now, the layer's one BrakeLights)
  loop each lit group
    B->>S: Lights(socket, kind, boxes) - 1 or 2 points
    B->>B: draw a small unlit glowing sphere per point
  end
```
*What the picture shows that prose hid:* nothing is stored by the map — the progress, the exposed mark and the light mask are the replicated state read

```mermaid
graph TD
  MIP[MapInteractionPack.AttachMapLayers - every map host] --> EBL[EntityBodyLayer3D.Draw3D - every frame]
  EBL --> OP[DrawOpenings + DrawLights - new]
  OP --> VS[VehicleSockets - Hrot.Look]
  MIP --> PS[PossessionStation - the held unit's driver, every frame]
  PS -->|H| HO[VehicleRequests.HeadOut - event 5018]
  PS -->|U| SL[VehicleRequests.SwitchLights - event 5019]
  HO -->|interaction kind 15| VOS[VehicleOpeningsSystem - the boarding arbiter's node]
  SL -->|interaction kind 16| LRS[LightRuleSystem - the lights owner's node]
  VOS -->|dtVehicleOpenings 243| EBL
  LRS -->|dtVehicleLights 244| EBL
```
*What the picture shows that prose hid:* the station never writes the vehicle — a key is a REQUEST carried to the owner's node, and the picture changes only
when the replicated state comes back; so a key on a node that does not own the vehicle works the same, one round trip later.
each frame (a late joiner and a replay draw the same), and the only memory is the one `BrakeLights` the reader requires.

| ⭐ decision | lean (taken — ui's own topic) | rejected |
|---|---|---|
| **D-1 where sockets sit** | a fixed rule per socket name over the hull / turret / cab boxes (table below), in `Hrot.Look` | sockets in every kit — 40+ kits to edit, and a gateway would not have them · leave undrawn until models carry sockets — the state would stay invisible |
| **D-2 the lid** | a thin box hinged on one edge, rotated by `progress × OpenRadians`: a hatch 0.6 m square, up 100° about its rear edge; a ramp the hull's width × 0.7, down 95° about its bottom; a side door 0.9 × 1.0 m, out 70° about its front edge; a rear door out 100°; a canopy up 50° about its rear | a slide / fade — reads as nothing at map distance |
| **D-3 the exposed crewman** | head and shoulders (the crew's dark green, skin face) out of a `CrewExposed` hatch while it is open ≥ 0.9 | a full figure — it is inside the hull |
| **D-4 lights** | an unlit sphere per point (0.07 m, a halo sphere 0.18 m at 35 % alpha), the colour by kind: head warm white · tail red · brake bright red · convoy dim blue · nav red left / green right · beacon red · landing / search white · interior amber | projected light cones — no lighting model for them; a later slice |
| **D-5 the commander's eye (CE-1200)** | above the turret's roof by `HatchEyeAboveRoof` (0.55) only while the `hatch_commander` is crew-exposed; else at the periscope, 0.12 above the roof | inside the turret — the box culls itself from inside but the view would show its own hull |
| **D-6 the station's keys** | **H** head out / in (a crewman whose seat role a hatch serves — the driver's man when the held unit is the vehicle), **U** lights: Normal → Convoy → Blackout → Off → Normal; both rebindable rows in `EmbodiedKeys`; two HUD lines: `HATCH CLOSED  (H: head out)` / `HEAD OUT  (H: head in)` and `LIGHTS NORMAL  (U: switch)` — shown only in a vehicle whose type has a hatch for him / light groups | a panel — the station has no panels in first person; L was asked but is the fire mode's (CE-4143) |

| socket | on | where (body frame: x forward, y left, z up) |
|---|---|---|
| `hatch_commander` · `hatch_gunner` | turret roof (else the hull roof) | its centre; y ± half its half-width (commander left, as CE-1200) |
| `hatch_driver` | hull roof | x 70 % forward of centre, y 40 % left |
| `ramp_rear` | hull rear face | hinge at the bottom, the hull's width × 0.7, up to 80 % of its height |
| `door_front_left` / `_right` · `door_cockpit` · `door_cabin` · `door_crew` | hull side (left unless `_right`) | x +25 % (front) · +60 % (cockpit) · 0 (cabin, crew) of the half-length |
| `door_rear` · `canopy` | rear face · the cab's top (else the hull's front top) | — |
| `door_rear_left` · `door_rear_right` *(`CE-3924`, the ambulance's `Gen.Openings` 0 / 1)* | half the rear face each, hinged at its OUTER edge | out, 160° |
| `light_head` / `_tail` / `_brake` | front / rear face, a pair at ± 70–75 % of the half-width | mid height (brake a little higher) |
| `light_convoy` · `light_beacon` · `light_landing` · `light_search` · `light_interior` | rear low centre · the top centre · under the front · front top right · the cab's centre | single |
| `light_nav` | the hull's sides at the widest | a pair, red left, green right |

**Acceptance:** rails — `Hrot.Look.Tests` (every socket of `bodies.json` places on an MBT / an APC / a car / a helicopter box; a turret socket is `OnTurret`;
the pair rule; 0 B); a frame rail under `xvfb-run -a` (an APC with its ramp half open and a head out of a hatch; a T-72 with head + tail lit at night;
compared with the mockup, R-4146); the station's keys (`HeadOut` / `SwitchLights` published with the right man / discipline; the HUD lines). Scenarios:
`uc-convoy-hit` (the ramp) and `va-lights-night` / `va-crew-switches` (the lights) run once — their verdicts are sim state, unchanged by drawing.

**As built (`2026-11-19`)** — as drawn above, with these specifics:

| | as built |
|---|---|
| the shared rule | `Hrot.Look.Vehicles.VehicleSockets` (`Opening` → `HingedPanel` with `BoxAt(progress)`, `Lights` → `LightPoint`s, `ExposedCrew`, `ColourOf`) + `VehicleLook.CrewExposed(world, v, id)`; rails `Hrot.Look.Tests/VehicleSocketsTests` (every socket of `bodies.json`, the directions, the pairs, 0 B) |
| the boxes | `EntityBodyLayer3D.BoxesOf`, cached per kit array and size: the hull = the PAINTED hull parts (`ColourRole.Body`) — ⚠ measured: with the tracks in it the lights sat on the track ends — the turret = the turret parts, the cab = the first glass part |
| the drawing | `EntityBodyLayer3D.Fittings.cs` (`DrawFittings`, after the parts, not for a wreck or a weapon system): the lid a box in the vehicle's colour, a turret lid by the turret part's pose against its neutral one; the lit points collected and drawn unlit after the batch (`DrawLightPoints`, a halo with no depth write); counters `OpeningsDrawn` / `CrewOutDrawn` / `LightsDrawn` |
| D-5 the eye | `EntityBodyLayer3D.CommanderEye` — only for a kind whose eye is above the turret (no glass) and a vehicle carrying `VehicleOpenings` whose type has `hatch_commander`; otherwise CE-1200's eye unchanged |
| D-6 the station | `CrewControls` (`ManOf` · `HatchOf` · `ToggleHeadOut` · `CycleLights` · `HatchLine` · `LightsLine`); `EmbodiedKeys.HeadOut` (H, `fps.vehicle.head-out`) and `.Lights` (U, `fps.vehicle.lights`); `PossessionStation` asks on the key and adds the two HUD lines (pale blue / amber); rails `CrewControlsTests` (3, red-proved) |
| the frame rail | `VehicleFittingsFrameRail` (`xvfb-run -a`): an IFV shut → its ramp half down and the commander out (pixels change), a T-72's head lights lit — frames checked against the mockup A / B |
