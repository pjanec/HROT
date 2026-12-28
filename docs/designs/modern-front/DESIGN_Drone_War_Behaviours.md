<!--STATUS
state: LIVE
updated: 2026-12-21 (§14.10a CE-13023 as built, backend)
build-state: DESIGN — DW-1…DW-8 APPROVED (R-4408, user `2026-12-17`: "Agreed."); §12.1 the drone team post — DW-9…DW-12 APPROVED as ONE entity (R-4409, user: "The one block drone team post is approved. It should be one entity."); dispatched: backend CE-13023…CE-13027, behaviors CE-13028…CE-13034, unreal-ig CE-13035; not dispatched
current-answer: §14.10a the kill chain as built (CE-13023) · §14.11 the proof — launch platforms and the autonomous swarm, built now, with its scenarios (DW-30, DW-31) · §14.10 drones as a stock, a strike group created per strike (DW-27…DW-29, supersedes DW-21) · §14 coordinated drone strikes, the drone HQ, piloted and autonomous swarms (R-4423) · §13 drones inside buildings + no dodge (R-4422) · §6.4 the one gate for every shot at an aircraft + the quadcopter reach (R-4420) · §6.3 a drone and a ground fight at once (R-4416) · §12 the drone team's position (targets for the drones) · §1 goal · §2 module diagram · §3 classes · §4 the behaviour catalogue · §5 the drones' state machines · §6 the soldier's · §7 the kill chain · §8 decisions · §9 perception and type data · §10 scenarios · §11 build order
stale-below: nothing
supersedes: IDEA_Drones_Hide_Spot_Fire.md (the idea, its independent review §8 and the user's revisions are folded in here)
known-rot: §7's DroneTeam-takes-the-order path is superseded by §14 (CE-13023 decided B, 2026-12-21) · §6 assumed every shot at a drone goes through EngageAircraft / ShelterFromAir — measured `2026-12-20` (CE-13075) the firefight target lock fires at drones too, with no drone gate; §6.4 records it
known-conflict: none
related-designs:
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — §16 generalises this stock to stations: hospitals, fire and police stations create vehicles and helicopters on demand
  - ../naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — OWNS a BOAT as launch platform (DW-31): the release only (DESIGN, 2026-12-24)
  - ../naval/DESIGN_Harbour_Raid_And_Ship_Defence.md — OWNS sea drones as launch platforms (FPVs from a boat on the waves) and the harbour raid (DESIGN, 2026-12-24)
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS drones on and under the sea; no radio under water (DESIGN, 2026-12-24)
  - ../air-attack/DESIGN_Airfields_And_Runways.md — extends the drones' return home and endurance to planes
  - ../naval/DESIGN_Water_And_Boats.md — boats and ships: vehicle targets for drones and launch platforms (DW-31)
  - ../group-maneuvers/DESIGN_Squad_Tactics.md — OWNS SquadManeuverRunner / ISquadPlay, which §14's DroneStrike play runs on (DW-20)
  - ../hit-location/DESIGN_Body_Parts_And_Hit_Location.md — OWNS the vehicle zones (RunningGear, Engine ⇒ the mobility kill) §14's attack choice aims at (DW-19)
  - ../devices/DESIGN_Simulated_Devices.md — OWNS the drone link, battery and ground station §14's control model parameterises (DW-22, DW-24)
  - ../group-maneuvers/DESIGN_Building_Clearing.md — OWNS the squad's room walk (`RoomOrder`, ClearBuildingPlay) that §13's drone shares (DW-15) and asks for a drone look (DW-18)
  - ../../DESIGN_World_Survey_Sensor.md — OWNS the survey rooms / portals the drone reads indoors (DW-14)
  - DESIGN_Combat_Ugv.md — combat ground robots: a robot is one more target of THIS kill chain (§7 there, UG-10), its control link an emitter (UG-11); its cell is this design's drone team post (R-4409)
  - DESIGN_Trench_Fighting.md — trench fighting: TrenchClear / TrenchDefend, the hand-held jammer and direction finding; §13 OWNS the trench's default (Hold) and the drone-vs-ground-fight priority (R-4416) this file's §6.3 points to
  - DESIGN_Earthworks_V_Trench.md — the V trench, the board floor and climb links for people (supersedes the 45° banks for people and the ramp-and-shelter dugout)
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — §4c-3 the netted road (CE-13021): a net is a 0.6-transmittance surface, one of §9.1's "leaves" inputs
  - PLAN_Modern_Front.md — the programme: this design is MF-2a (the kill chain) + MF-3a (soldiers vs drones) + MF-3b (stillness, camouflage, the cloak)
  - IDEA_Drones_Hide_Spot_Fire.md — SUPERSEDED by this file; keeps the independent review against the research (§8 there)
  - EARTHWORKS_Layout.svg / PLAN §11.1 — the roofed hole the soldier hides in (CE-13020)
  - ../../RESEARCH_Modern_Battlefield.md — the evidence ("report, do not shoot", ~25 % small-arms success, baiting, bombers at night)
  - ../vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the drone airframe, the Dive (§5e) and HoverDrop (§5d), DroneRecon (§5c), DroneOperator (§5b), jamming (§5a), DroneTargets
  - ../air-attack/DESIGN_Air_Operations.md — OWNS AirAttack's profiles and AirArmedSearch (manned aircraft keep them unchanged)
  - ../group-maneuvers/DESIGN_Command_Chain_Example.md — §8d OWNS SupportCommand and the FireSupport request this design routes drone strikes through
  - ../group-maneuvers/DESIGN_Assault_Under_Fire.md — §9.6 OWNS DroneTeam (AU-5) and the drone gunner rule (AU-7)
  - ../../DESIGN_Sensors_And_Doctrine.md — §5.7 OWNS the acquisition delay the concealment factor extends
  - ../../DESIGN_Thermal_And_Acoustic_Sensing.md — OWNS thermal contrast (ContrastOf); the skin and the cloak change it
  - ../sensor-view/DESIGN_Sensor_View.md — §5g left "skin in the AI's contrast" open; DW-7 closes it
  - ../IG/DRAFT_Unreal_Image_Generator.md — U-28 draws the drones at its own sizes; DW-6 makes the TKB the one source
  - ../../OVERVIEW_Behaviour_Building_Blocks.md — the "hide from a drone" row is updated when this is built
-->
# The drone war — named behaviours for the drones, the soldiers and the command

## 1. Goal

A player — on the ground or flying a drone — watches drones and soldiers behave **as on the Ukrainian front**: a recon drone circles high and
lingers over what looks wrong; an FPV hunts low and fast and dives; a bomber works holes and parked vehicles at night; a drone team strikes what
the recon drone reports, minutes later. Soldiers **hide, keep still and report**, and fire at a drone only when it attacks them. Every one of these
is a NAMED behaviour a scenario can give, a player can see, and a machine check can judge.

⚠ **Drones only.** Air defence against manned AIRCRAFT (an AA gun or a SAM against a plane or helicopter, `EngageAircraft` / `RadarSamEngage`)
is unchanged. "A drone" = a small unmanned flyer (`DroneBattery.IsUnmannedAir`, `DroneBattery.cs:33`).

## INVENTORY — the queries run (`2026-12-17`)

| query | total | what it found |
|---|---|---|
| `search_graph` `.*(DroneRecon\|DroneOperator\|DroneTeam\|AirArmedSearch\|ShelterFromAir\|SquadShelterFromAir\|EngageAircraft\|AirAttack).*` Class | 28 | the existing behaviours of §4 (each with Params / State / Blackboard) — nothing drone-specific beyond DroneRecon / DroneOperator / DroneTeam |
| `search_graph` `.*Drone.*` · `.*(Fpv\|Loiter\|Kamikaze\|Bomb\|Dropper\|Munition).*` · `.*(AirThreat\|ShelterFromAir\|Overhead).*` Class | 29 + 13 + 8 | `DroneBattery` (`IsUnmannedAir`), `DroneJamming`, `DroneLink`, `DroneImpactSystem`, `DroneTargets`, `OverheadCoverTest`; ⛔ no `AirThreat` |
| `search_graph` `.*Thermal.*` Class | 15 | `ThermalPerception` (`ContrastOf`), `ThermalScene` (`Unit`, `SkinC`), `ThermalSensorDto`; ⛔ no cloak |
| grep `BehaviorNames.cs` air / drone names | 12 | `DroneTeam`, `ShelterFromAir`, `EngageAircraft`, `AirArmedSearch`, `SquadShelterFromAir`, `DroneOperator`, `DroneRecon`, `AirPlatformStrike/Attack` |
| grep `ComposeSupport` / `SupportCommand` | 2 sites | the staff composes FireSupport (`StaffSystems.cs:329`); the HQ answers it with plane / helicopter / battery (`SupportCommandBehavior.cs:50-55`) — the kill chain's path |
| grep the three drone types in `NedTkbCatalog.cs:2279-2400` | 3 | one airframe (0.35 m), one speed, one daylight camera, one sound for all three; no thermal sensor |
| `docs/DESIGN_Node_Roles_And_Policies.md` §2 | — | Brain = behaviours · MuscleGround = flight · Perception = sensors (SimHost) |

⚠ `check_index_coverage` is not available through the CLI — the class counts are best-effort, corroborated by grep.

## 2. Who runs what, each frame (module diagram)

```mermaid
graph TD
  subgraph BRAIN["Brain node - BrainPhase, per-entity parallel"]
    SOP["soldier SOP rows (BasicInfantrySop)"] --> SFA["ShelterFromAir (revised)"]
    SOP --> EA["EngageAircraft - drone branch gated (revised)"]
    SW["SkyWatch (NEW)"]
    SQ["SquadShelterFromAir (revised)"]
    DR["DroneRecon (extended)"]
    FH["DroneFpvHunt (NEW)"]
    BR["DroneBomberRaid (NEW)"]
    DO["DroneOperator (extended)"]
    DT["DroneTeam (extended)"]
    HQ["SupportCommand (extended: a drone team is an asset)"]
    STAFF["StaffComposerSystem - SPOT and FireSupport requests (unchanged)"]
  end
  subgraph PERC["Perception node (SimHost) - EQS solver"]
    VIS["VisualPerception - body-point sight lines"]
    TH["ThermalPerception - ContrastOf (+ skin, + cloak)"]
    ACQ["Acquisition delay (+ concealment factor)"]
    MEM["memory stage - TargetMemory"]
  end
  subgraph MUSCLE["MuscleGround node"]
    AIR["AirMotionModule - RotorcraftModel"]
    IMP["DroneImpactSystem"]
    JAM["DroneJamming index (brain pre-pass reads it)"]
  end
  VIS --> ACQ --> MEM
  TH --> ACQ
  MEM -->|"replicated contacts"| BRAIN
  DR -->|"its memory merges into the team pool"| STAFF
  STAFF -->|"FireSupport request"| HQ
  HQ -->|"order"| DT --> DO -->|"launch order"| FH
  DO -->|"launch order"| BR
  FH -->|"NavigationIntent"| AIR
  BR -->|"NavigationIntent"| AIR
  DR -->|"NavigationIntent"| AIR
  AIR --> IMP
```
*What the picture shows that prose hid: the drones' and soldiers' BRAINS never see — every "seen" arrives as a replicated contact computed on the
Perception node (R-4405: the brain reads no terrain); and the kill chain is the EXISTING staff → FireSupport → SupportCommand path, with the drone
team as one more asset — nothing new is wired between the recon drone and the FPV.*

## 3. Classes

```mermaid
classDiagram
  class AirArmedSearchNodes { <<existing - shared>> FlyTo · Pick · Attack loop }
  class AirAttackNodes { <<existing - shared>> Dive (operator delay 0.4 s, commit 0.7 s) · HoverDrop }
  class DroneTargets { <<existing, extended>> Pick: freshness x damage x kind weight · +priority by role (DW-4) }
  class DroneRecon { <<existing behaviour, extended>> Transit · Orbit · Follow · Linger · Evade · ReturnHome }
  class DroneFpvHunt { <<NEW behaviour>> Transit · Search · Bait · Pursue · Dive · Loiter }
  class DroneBomberRaid { <<NEW behaviour>> Transit · Search · HoverOver · Drop · ReturnToRearm }
  class DroneOperator { <<existing, extended>> launches one at a time · +re-tasks one in flight }
  class DroneTeam { <<existing, extended>> recon over the area · +answers strike requests after the delay }
  class SupportCommand { <<existing, extended>> FireSupport answered by plane / helicopter / battery · +drone team }
  class ShelterFromAir { <<existing, revised>> Classify · MoveToCover · GoToGround · Freeze · LastResortFire }
  class SkyWatch { <<NEW behaviour>> Watch · Report · Handover }
  class SquadShelterFromAir { <<existing, revised>> posts sky-watchers · names the drone gunner }
  class AirThreat { <<NEW static rule>> Kind(contact) · AttackingMe(self, contact) }
  class Acquisition { <<existing, extended>> delay x Concealment(still, camouflage, hole, leaves, fired) }
  class ThermalCloak { <<NEW unmanaged component, replicated>> Leak }
  class ThermalScene { <<existing, extended>> Unit: a cloaked body and face read the air + a leak }
  class ThermalPerception { <<existing, extended>> ContrastOf: + skin when the head point is in sight }
  DroneFpvHunt ..> AirArmedSearchNodes : Pick loop
  DroneFpvHunt ..> AirAttackNodes : Dive
  DroneBomberRaid ..> AirArmedSearchNodes : Pick loop
  DroneBomberRaid ..> AirAttackNodes : HoverDrop
  AirArmedSearchNodes ..> DroneTargets
  DroneTeam ..> DroneRecon : orders
  DroneTeam ..> DroneOperator : orders
  DroneOperator ..> DroneFpvHunt : launch order
  DroneOperator ..> DroneBomberRaid : launch order
  SupportCommand ..> DroneTeam : strike order
  ShelterFromAir ..> AirThreat
  SkyWatch ..> AirThreat
  ThermalPerception ..> ThermalScene
  ThermalScene ..> ThermalCloak
```
*What the picture shows: the two new drone behaviours own only their STATE MACHINES — the pick loop, the dive and the hover drop stay the one
shared implementation (`AirArmedSearchNodes`, `AirAttackNodes`), so a manned helicopter's search and an FPV's hunt cannot drift apart.*

## 4. The behaviour catalogue

| behaviour | who runs it | status | what a player sees |
|---|---|---|---|
| **DroneRecon** | a recon drone | ✅ exists (orbit), ⭐ extended | climbs high, circles the area, swings over to FOLLOW a moving man, LINGERS over a spot that looked wrong, goes home before its battery ends; its sightings become the company's targets |
| **DroneFpvHunt** | an FPV | ⭐ NEW | races in low and fast, sweeps the area, sometimes makes a low BAIT pass, picks a target, closes and dives; a target that vanished is not forgotten — it circles the last known spot |
| **DroneBomberRaid** | a bomber | ⭐ NEW | comes at night, slow and loud, hunts holes and parked vehicles with its thermal camera, hovers over one and drops into it, goes home to re-arm |
| **DroneOperator** | the operator (a man) | ✅ exists, ⭐ extended | launches his drones one at a time; re-tasks one in the air onto a fresh report |
| **DroneTeam** | the team leader | ✅ exists, ⭐ extended | keeps a recon drone over the area; answers the HQ's strike orders with the right drone after the delay |
| **SupportCommand** | the HQ | ✅ exists, ⭐ extended | answers a fire-support request with a free drone team too (today: plane, helicopter, battery) |
| **ShelterFromAir** | a soldier | ✅ exists, ⭐ revised | at a drone: to a roof or hole a few metres away, else DOWN where he is; then still; fires only when it attacks him |
| **SkyWatch** | one man per fireteam / one awake in a hole | ⭐ NEW | scans the sky, reports a drone (to the squad and the drone cell), hands the watch over |
| **SquadShelterFromAir** | the squad leader | ✅ exists, ⭐ revised | everyone down and still; posts the sky-watchers; names the drone gunner |
| **EngageAircraft** (drone branch) | the drone gunner | ✅ exists, ⭐ gated | fires only at a drone ATTACKING his group, inside his weapon's reach (a shotgun's, an MG's) |

## 5. The drones — state machines

### 5.1 DroneRecon

```mermaid
stateDiagram-v2
  [*] --> Transit
  Transit --> Orbit : over the area, at cruise height (high - out of rifle reach)
  Orbit --> Follow : a man or vehicle moving
  Follow --> Orbit : lost him
  Orbit --> Linger : a contact not yet recognised (heard, or seen too briefly)
  Linger --> Orbit : recognised, or the linger budget spent
  Orbit --> Evade : a known jammer bubble or drone gunner ahead
  Evade --> Orbit
  Orbit --> ReturnHome : battery at its reserve
  Follow --> ReturnHome : battery at its reserve
  ReturnHome --> [*] : landed by the operator
  Orbit --> Down : jammed
  Down --> [*]
```
*What it shows: LINGER is the state that makes hiding a contest, not a certainty — the concealment factor (§9) lengthens the time to recognise a
still man, and the linger budget decides whether the drone waits long enough (the review's RV-3).*

⭐ **As built `2026-12-21` (behaviors, CE-13031)** — `DroneReconBehavior.Recon`, one node, `DroneReconParams.Stage`:

| state | as built |
|---|---|
| Orbit | the ONE search circle (`AirAttackNodes.SearchCircle`, the FPV's), at `HeightAgl` (80 m default) — ⚠ no separate Transit: the circle's "straight at the point from afar" is the transit |
| Follow | a hostile its camera saw within 2 s, inside the area, moving faster than 1.5 m/s (a man walking, a vehicle, an enemy drone flying home) ⇒ its circle (60 m) moves with him; unseen 8 s ⇒ Orbit |
| Linger | a fresh (30 s) spot it only HEARD (an anonymous contact) ⇒ a 40 m circle over it until the camera recognises a hostile there or 45 s pass; the last two spots are not lingered over again |
| Evade | every point it steers to is kept outside a KNOWN hostile jammer's bubble (a remembered contact whose type carries `JammerDto`) + 50 m — ⚠ no drone-gunner evasion yet (the gunner is not a fact the drone remembers) |
| ReturnHome | at 20 % battery (`DroneBatteries.Remaining`) ⇒ to its post's launch point (`DroneHqs.LaunchPointOf`, `DroneHqDto.LaunchForwardM`), else where it began; lands ⇒ Success |
| Down | battery out / jammed — unchanged |

⭐ **Scenario `front-recon-orbit` ✅ 10 / 10** (`2026-12-22`, drone lane): on its ring at 80 m, follows a man jogging 160 m off, home at 20 %. 📐 Two facts for an
author: a drone landed at its post is taken back into the stock and despawned (`DroneStrikeGroupSystem.TryRecover`), so no `atEnd` row can judge it landed; and a
man under a dugout's roof is IDENTIFIED by its camera from the side by 3 s, before any sound ⇒ Linger needs a man fully enclosed (no scenario yet).

Rails `AirAttackNodesTests.CE13031_*` (4) and `CE7028_*` (now turns home at its reserve).

### 5.2 DroneFpvHunt

```mermaid
stateDiagram-v2
  [*] --> Transit
  Transit --> Search : over the area, low and fast
  Search --> Bait : a suspected position, no target yet
  Bait --> Search : nobody fired
  Bait --> Pursue : someone fired - recognised
  Search --> Pursue : a target picked (priority: drone crews, antennas, EW, then vehicles, then men)
  Pursue --> Dive : in reach - operator delay 0.4 s, commit 0.7 s
  Dive --> [*] : impact
  Pursue --> Loiter : the target vanished
  Loiter --> Pursue : seen again
  Loiter --> Search : the loiter budget spent - reports the spot
  Search --> Spent : battery out - down where it is
  Spent --> [*]
```
*What it shows: a man who dives into a hole is NOT forgotten — LOITER circles his last spot, and its report hands the hole to a bomber.*

⭐ **As built `2026-12-21` (behaviors, CE-13032)** — `DroneFpvHuntBehavior.Hunt` (order `DroneFpvHunt { Location, RadiusM }`), wrapping the ONE drone
attack:

| state | as built |
|---|---|
| Transit | outside 1.2 × the area's radius: straight at it at 20 m AGL, full speed |
| Search | the ONE search circle at 60 m; a target is picked by `DroneTargets.Pick` (CE-13034's priority) — ⭐ only one its camera saw within 2 s (`seenWithinSeconds`, new) |
| Pursue / Dive | `AirAttackNodes.Run` with the target — the operator's delay, the commit, battery / jamming, the transit defence: unchanged, not copied |
| Loiter | before the commit (`AirAttackNodes.PursuingUncommitted`) the camera has not seen him for 3 s ⇒ circle his last remembered spot (30 m, 40 m AGL; arrival radius `AirAttackNodes.CircleArrivalM(radius)` = 7.5 m, CE-17000, so the 15.5 m 30 deg lead chord does not trip the 20 m default arrival stop) for 60 s; seen again ⇒ Pursue; spent ⇒ Search. The spot stays in its memory: the observer chain reports it (no separate report) |
| Bait | nothing seen, a fresh (30 s) HEARD spot in the area not yet baited (four kept) ⇒ hover 15 m over it for 20 s; a man its camera now sees ⇒ Pursue |
| Spent | battery out / jammed ⇒ the attack's own way down |

⚠ Deviation: Pursue still follows the target's TRUE position between sightings (the attack's B13); the hunt turns away only when sightings stop.
Rails `AirAttackNodesTests.CE13032_*` (3), `CE17000_*` (1); scenario `front-fpv-hunt`.

### 5.3 DroneBomberRaid

```mermaid
stateDiagram-v2
  [*] --> Transit
  Transit --> Search : over the area (30 to 100 m), thermal camera at night
  Search --> HoverOver : a static target picked (a hole, a parked vehicle, a dugout entrance)
  HoverOver --> Drop : steady over it
  Drop --> Search : rounds left
  Drop --> ReturnToRearm : rack empty
  ReturnToRearm --> [*] : the operator re-arms and re-launches
  Search --> ReturnToRearm : battery at its reserve
```

⭐ **As built `2026-12-21` (behaviors, CE-13033)** — `DroneBomberRaidBehavior.Raid` (order `DroneBomberRaid { Location, RadiusM }`):

| state | as built |
|---|---|
| Transit · Search | to the area, then the ONE search circle, both at 60 m AGL (thermal at night is the sensor's own, not the behaviour's) |
| HoverOver · Drop | a STILL hostile (under 0.5 m/s, seen within 3 s, not an aircraft) — a hole's occupant, a parked vehicle — by `DroneTargets.Score`; handed to the ONE hover-drop (`AirAttackNodes.Run`, HoverDrop) |
| after a drop | rounds left (`AirCombatNodes.Rounds`) ⇒ Search again — ⭐ the hover-drop's own "fly home after the drop" is cut short (a raid does not commute between drops) |
| ReturnToRearm | the rack empty, or the battery at 25 % ⇒ its post's launch point (else where it began), lands ⇒ Success |
| Down | battery out / jammed ⇒ down where it is |

Rail `AirAttackNodesTests.CE13033_*`.

## 6. The soldier — state machines

### 6.1 ShelterFromAir (revised)

```mermaid
stateDiagram-v2
  [*] --> Classify
  Classify --> MoveToCover : a roof or hole within a few metres
  Classify --> GoToGround : none near
  MoveToCover --> Freeze
  GoToGround --> Freeze
  Freeze --> LastResortFire : the drone ATTACKS him and (he is the drone gunner or nothing better)
  LastResortFire --> Freeze : it is down or gone
  Freeze --> [*] : nothing sensed for 10 s
```
*What it shows: firing is the END of two conditions — and `Classify` treats a drone only HEARD as an attacker (hide), while one SEEN and identified
as a recon drone high up never reaches `LastResortFire`.*

| state | rule | basis |
|---|---|---|
| Classify | `AirThreat.Kind`: heard only ⇒ unknown, hide; identified ⇒ its type (recon / FPV / bomber) | the memory's identification (`TargetMemory.IsAnonymous`) |
| MoveToCover | overhead cover (`FindShelter` = `OverheadCoverTest`) or a free fighting position within a few metres — ⚠ backend measured that the EQS's XY-only placement (`InsideSolid`) treats a roof's footprint as solid, so `FindShelter` never proposes the dugout's shelter floor until it reads the Z band ([§4c-2](../../DESIGN_Ground_Patches_And_Road_Blockage.md), asked of backend) | research L149, L191 |
| GoToGround | prone where he is — no "keep moving" (today's behaviour, RV-1) | "daylight movement forbidden by default" L149 |
| Freeze | still, weapon down, no fire — the concealment factor (§9) works only while he is still | L92, L171 |
| LastResortFire | `AirThreat.AttackingMe`: a drone closing on him, diving, or hovering over his position, inside his weapon's reach (`AirDefenceWeapons.MayFireAtDrone`) | ~25 % success, it reveals him (L92) |

⭐ **As built `2026-12-20` (behaviors, CE-13028) — `AirThreat` (DW-5)** in `Fdp.Toolkits/Combat/AirThreat.cs`, beside the fire gate:

| | rule (measured on the catalogue types) |
|---|---|
| `Kind(drone)` | from the TYPE's data, never a list of ids: `FlightParamsDto.DetonatesOnImpact` ⇒ **Fpv** · a `Bomb` mount ⇒ **Bomber** · radio-flown (`RemoteLinkDto`) and unarmed ⇒ **Recon** · any other aircraft ⇒ **Manned** · heard only (anonymous) ⇒ **Unknown** |
| `AttackingMe(self, drone)` | motion as this node knows it (`ReplicatedMotion.Of`): an **FPV** within `FpvAttackMetres` 150 m, closing ≥ `ClosingMps` 3 m/s, its line of flight passing within `FpvMissMetres` 10 m of him (a dive at HIM — a bait pass beside him is not); a **bomber** within `BomberOverMetres` 20 m horizontally, moving < `HoverMps` 3 m/s (hovering over him); Recon / Unknown / Manned ⇒ never |
| rails | `AirDefenceNodesTests.CE13028_AirThreatKind_FromTheTypesData`, `…CE13028_AttackingMe_TheDiveAtHim_NotTheBaitPass_NotTheRecon` (each red-proved alone) |

⚠ Not yet read by anyone — `ShelterFromAir`, the drone gunner and the fire gate take it in CE-13029.

### 6.2 SkyWatch (NEW)

```mermaid
stateDiagram-v2
  [*] --> Watch
  Watch --> Report : an air contact
  Report --> Watch : reported to the squad and the drone cell
  Watch --> Handover : his watch is over
  Handover --> [*] : the next man takes it - he rests
```
One man per fireteam on the move; in a 2–3-man hole one watches while one sleeps (research L90, L92). His sensor faces up; he raises the
`AirThreat` sense for his group before anyone else hears it.

#### 6.2a SkyWatch — the design to build *(CE-13030; ✅ DECIDED by the user `2026-12-22`, D-16: "approved as proposed"; build-state: BUILT `2026-12-22` — ①  `a21f47c4cf`, ②③ this lane; as-built below the table)*

📐 **Measured** (`2026-12-21`): the reporting half exists — any member's `AirThreat` edge is re-published on his commander (`SquadSensing.AirThreat`);
nothing makes a WATCHER see a drone sooner. Vision has no pitch to point up; the one per-observer seam is the acquisition dwell
(`SensorMemoryStage.Observe` × `Acquisition.ObserverFactor`). 📐 Replication (`2026-12-22` sweep): a `[ComponentId]` alone replicates nothing — a
cross-node component needs a descriptor, translators, the shared pack, the descriptor map and an ownership bit (precedent `PlaceRequest`, CE-6512,
`cb692cac17`); the editor (every scenario run) fuses Brain and Perception in one world.

```mermaid
classDiagram
  class AirWatch { <<NEW unmanaged component, FDP Perception>> byte On · ComponentId }
  class SensorMemoryStage { <<existing, Perception node>> Observe(): dwell × ObserverFactor × concealment · +× AirWatchDwellFactor (0.25) for an AIRCRAFT target when the observer's AirWatch.On }
  class SkyWatchNodes { <<NEW, behaviors>> Watch(SkyWatchParams.On): the mark on himself while On · Deactivate: off if he set it }
  class SquadManeuverRunner { <<existing, behaviors>> +IsSkyWatcher(ctx, member) · +SkyWatchEpoch(now) · Hold(skyWatch) · re-issues on a new epoch }
  class CombatPosture { <<existing>> +StatefulAction Watch after Look · DTO skyWatch }
  class AirWatchTranslators { <<NEW, NED — the PlaceRequest recipe>> dtAirWatch · egress (brain) · ingress (perception) }
  SquadManeuverRunner --> CombatPosture : the Hold order's skyWatch flag
  CombatPosture *-- SkyWatchNodes : a node in its tree
  SkyWatchNodes --> AirWatch : writes on HIMSELF (his own entity — the parallel rule holds)
  AirWatchTranslators ..> AirWatch : brain ⇒ perception (cluster)
  SensorMemoryStage ..> AirWatch : reads on the observer
```
*What the picture shows: the brain never reads the sky — it writes ONE mark on its own entity; the perception stage, where acquisition already lives,
applies it. The editor needs no wire; the cluster needs the `PlaceRequest` recipe once.*

```mermaid
sequenceDiagram
  participant Q as the squad play (posting)
  participant W as the watcher (CombatPosture's Watch node)
  participant P as SensorMemoryStage (perception)
  participant S as SquadSensing (AirThreat edge)
  Q->>W: you watch (one man per fireteam)
  W->>W: AirWatch.On = 1 (himself)
  loop every sighting
    P->>P: an aircraft target, observer AirWatch.On ⇒ dwell × 0.25
  end
  P-->>W: the drone acquired sooner
  W->>S: his AirThreat edge (existing) ⇒ the squad knows
  Q->>W: 10 min later: the next man watches — he rests (AirWatch.On = 0)
```

| rule | value | basis |
|---|---|---|
| the effect | an AIRCRAFT target's acquisition dwell × **0.25** for a marked observer | D-16 ① |
| who | one man per fireteam (its wingman), rotated every **10 min**; a man in a hole with a partner: one watches, one rests | D-16 ② · research L90, L92 |
| what he does | a sub-slot over `CombatPosture` (stays posted, scans); the existing `AirThreat` edge reports | D-16 ③ |
| the wire | the `PlaceRequest` recipe (descriptor + translators + pack + map + ownership bit) — so a split cluster behaves as the editor | the replication sweep |

⭐ **As-built (`2026-12-22`) — where it departs from the decision, and why:**

| decided | built | why |
|---|---|---|
| the `AirWatch` mark | `Fdp.Toolkit.Perception.Components.AirWatch` (component id 99, `NoScenario`), wire `dtAirWatch` = 276 (`EntityAirWatchTranslators`) | ① as proposed |
| ③ "a sub-slot over `CombatPosture`" | ⚠ a **node in `CombatPosture`'s tree** (`SkyWatchNodes.Watch`, beside `Look`), driven by the Hold order's `skyWatch` flag | the watcher keeps his post and his whole posture — a sub-slot would have displaced it; the node only writes his own mark (parallel rule, D-31) |
| ② one per fireteam, rotated 10 min | `SquadManeuverRunner.IsSkyWatcher`: the team's live members in roster order, the wingman first, `+ SkyWatchEpoch(now)` (600 s); a new epoch re-issues the orders | as proposed |
| ② "in a hole one watches, one rests" | ⛔ **not separately built** — the per-fireteam rota covers a hole's pair when they are one team | open under CE-13058 (`TrenchDefend.Hold`'s rotation, DESIGN_Trench_Fighting §13.1) |
| the scan gesture | ⛔ not built — no head-pitch seam exists | the effect is the acquisition dwell only |

Rails: `SquadManeuverTests.CE13030_OneSkyWatcherPerFireteam_HandedOnEveryTenMinutes`, `CE13030_TheSkyWatchNode_KeepsTheMarkOnTheWatcher_AndClearsIt`
(red-proved: everyone a watcher · no handover · never cleared), `AcquisitionTests.CE13030_*`, `EntityGroundDamageTranslatorTests.CE13030_*`.

### 6.3 A drone and a ground fight at once *(R-4416, user `2026-12-18`)*

⭐ **The priority is owned by [DESIGN_Trench_Fighting §13.2](DESIGN_Trench_Fighting.md)** — ⛔ not restated here. What it changes in THIS file's behaviours:

| behaviour | change |
|---|---|
| `SquadShelterFromAir` (§6, revised) | ⛔ no longer sent to every man while a GROUND FIGHT is on (the squad fired, was fired on, or the enemy assaults) — the SOP's drone row is guarded off (CE-13057) |
| `ShelterFromAir` (§6.1) | ⭐ a man a drone is ATTACKING (`AirThreat.AttackingMe`, DW-5) still runs it — a fight never suppresses it; ⭐ it ends by returning him to the fighting position he left (CE-13057) |
| `SkyWatch` (§6.2) | ⭐ stays posted through the fight — he and the drone gunner are the squad's answer to the drone while the rest fight |

### 6.4 The firefight branch obeys the same rule *(CE-13075, measured `2026-12-20`)*

📐 `cc-battalion`, 150 s: 102 rounds at the three Blue drones, 1 hit — PKM gunners at the recon drone from 275–301 m, a shotgun man's carbine and an
insurgent's rifle at 150–200 m. Three men fired while `CombatPosture` ran, BEFORE `EngageAircraft` started: the firefight's target lock
(`PeekAndFireNodes.LockTarget`) takes the top threat whenever the weapon can hurt it and never asks the drone rule.

| ⭐ the rule | |
|---|---|
| ⭐⭐ **ONE gate for every shot at an aircraft**: `AirDefenceWeapons.MayFireAtAircraft` (DW-3's `AttackingMe` + weapon reach once CE-13028/13029 land) | the firefight's target lock and its fallback (`EqsTacticsNodes.FirstAllowedRemembered`) skip an aircraft the man may not fire at, exactly as the executor's `MayNotRechooseAtAircraft` already does ⛔ no second rule |
| ⭐⭐ **the reach against a quadcopter (R-4420)**: a machine gun **100 m** (`AirDefenceWeapons` — a drone reach, NOT the mount's ground `Range`), a shotgun its own range, any small arm inside 20 m | 📐 the PKM's ground range is 1000 m: that is how gunners fired at the recon drone from 300 m |
| ⭐⭐ **only a drone ATTACKING his group** (DW-3 `AttackingMe`, CE-13028) — a recon drone is never shot at | 🔒 user `2026-12-20`: *"Those drones are quadrocopters, pretty small and almost impossible to hit at larger distances"* · approved: *"Yes, both."* |
| ⭐ a drone he may not fire at is still a THREAT | it stays in his memory and drives `ShelterFromAir` / `SkyWatch`; only the trigger is withheld |

⭐ **As built `2026-12-20` (behaviors, CE-13075 + CE-13029 gate):**

| | as built |
|---|---|
| the ONE gate | `AirDefenceWeapons.MayNotFireAtAircraft(unit, target[, minElevation, range])` — a real air-defence weapon (`CanEngageAir`) keeps its rule; a DRONE (`AirThreat.Kind`: FPV / bomber / recon) only while `AirThreat.AttackingMe` AND inside the drone reach (`MayFireAtDrone`); a manned aircraft only inside the drone reach. A brain passes the range to where it SENSED the aircraft; the executor (`MayNotRechooseAtAircraft`) delegates to the same call |
| the reach (R-4420) | a machine gun **100 m** (`MachineGunDroneMetres`, not the mount's ground range); a shotgun its own range; an autocannon its own range; any small arm 20 m |
| the ONE brain question | `PostureNodes.MayShoot(self, target)` = can hurt it (CE-8317) and not an aircraft he may not fire at — asked by the posture fire step (`PostureNodes.Fire`, every posture's and the move's fire), the firefight lock (`PeekAndFireNodes`) and the fallback (`EqsTacticsNodes.FirstAllowedRemembered`). 📐 the posture fire step was the path left after CE-13075: the squad leader fired at the recon drone ~95 m out at 1.1 s |
| the drone gunner and the shelter's fire | `EngageAircraft` and `ShelterFromAir`'s drone fire ask the gate by the aircraft itself |
| ⭐ the reach, `2026-12-22` (CE-13081, R-4427) | the man a drone dives at may fire at it with any small arm from **50 m** (`AirDefenceWeapons.EveryoneFiresMetres`, was 20 m — R-4420 amended): 📐 `front-fpv-vs-rifles-share-1…5` measured 0 / 5 at 20 m (the riflemen never fired). The target pick still lets him fire only at a drone ATTACKING him; the hit chance stays the hit model's (`AirFactor`) |
| rails | `AirDefenceNodesTests.CE13029_TheMgManFiresOnlyAtADroneAttackingHim_InsideAHundredMetres` (red-proved: each half, and `MayShoot`), `CE13075_…` (the near drone now diving at him); ⛔ SUPERSEDED in `CE2436_AU7_CanEngageADrone…`: "the M249 at 200 m" ⇒ 80 m yes, 200 m no |
| scenarios | `front-trench-assault-under-drone` row (5) ✅ (nobody fires at the recon drone); `cc-battalion`, `ua-air-defence`, `ua-drone-shelter`, `front-foxhole-vs-fpv`, `front-foxhole-vs-rifle`, `front-open-fire` ✅. ⭐ `front-hold-fire` ✅ 9 / 9 (`2026-12-22`, drone lane) |

⭐ **`2026-12-22` (drone lane, CE-15000) — a drone only HEARD is behind the same rule.** The gate asked for a named target, so a blind burst at a rotor's sound passed it (📐 `front-fpv-bait`: two rounds from the foxhole at ~280 m). `PeekAndFireNodes.StartBurst` now refuses an evidence slot that is a heard aircraft, and `FreshestEvidence` skips it when the threat is something else. Any aircraft, manned too. ✅ `front-fpv-bait` (the soldiers' half) 6 / 6 after it.

⭐ **As built `2026-12-20` (CE-13029's rest) — `ShelterFromAir` for a MAN on foot** (`ShelterFromAirNodes.OnFoot`: not a vehicle — `Locomotions.IsVehicle`, the one rule — nor a flyer; a vehicle keeps the V8 drill unchanged):

| §6.1 state | as built |
|---|---|
| Classify → GoToGround | down PRONE at once where he stands while the shelter is sought (the stance asked once) |
| MoveToCover | only a roof within `ManShelterMetres` 15 m, crouched (never in reverse) |
| Freeze | no roof near after `FindSeconds` ⇒ he stays down (Holding) — ⛔ never the vehicle's evade legs; a failed move to a roof ⇒ down, not away |
| LastResortFire | the gate above — a drone ATTACKING him, in reach |
| in a hole | unchanged — CE-13009 (down in it, never out) |

Rails `ShelterFromAirNodesTests.CE13029_AManUnderADrone_GetsDown_FreezesWithNoRoofNear_TakesOneWithinAFewMetres` (red-proved), `CE13009_…` (its out-of-the-hole end now the man's drill: a roof 22 m off is not taken, he lies down). Scenarios: `front-dugout-vs-bomber`, `front-foxhole-vs-fpv`, `ug-fpv-into-dugout`, `city-battle`, `cc-battalion`, `ac-guns-drone`, `ua-drone-shelter` ✅. ⏳ Not built: back to the bay he LEFT (CE-13057 ③) — a man in a hole never leaves it (CE-13009), so it is moot until a man leaves a bay for a roof; ⏳ "his group" (§6.4) — `AttackingMe` is per man.

## 7. The kill chain — a recon sighting becomes a strike (MF-2a)

> ⭐ **`2026-12-21` — the H→T link is built against §14, not the squad-style `DroneTeam` below** (coordinator, deciding backend's CE-13023
> question — option B, [DECISIONS_Backend](../../blueprints/batches/DECISIONS_Backend.md)): the staff's FireSupport tasks a **drone HQ** asset
> (`SupportAsset.DroneHq` — a type carrying the drone HQ data, CE-13027's post or a launcher) with ONE neutral `DroneStrikeOrder { Point, NotBefore }`
> (`NotBefore` carries D-5's delay); the HQ answers with a strike group (§14.10 DW-28) once behaviors' CE-13085 lands. ⚠ **Drones rank AFTER the
> helicopter and BEFORE the battery** in `SupportCommand`'s answer order (the modern front's strike; 0 of 14 existing scenarios change) — a new
> detail, told to the user. ⛔ The `DroneTeam`-takes-the-order, operator-launches path drawn below is SUPERSEDED by §14 (DW-21′/DW-26/DW-28).

```mermaid
sequenceDiagram
  participant R as DroneRecon (recon drone)
  participant P as Perception node
  participant S as StaffComposerSystem (team, company)
  participant H as SupportCommand (HQ)
  participant T as DroneTeam
  participant O as DroneOperator
  participant F as DroneFpvHunt / DroneBomberRaid
  R->>P: its camera looks (sensor interval)
  P-->>R: contact recognised (after the delay x concealment)
  R->>S: its memory merges into the team pool (existing)
  S->>H: SPOT, then a FireSupport request (existing)
  H->>T: strike order on the point (NEW: a drone team is an asset)
  Note over T: waits the scenario's strike delay (D-5: 3 to 5 min default)
  T->>O: launch on the point
  O->>F: launch order (one drone at a time)
  F->>F: Transit, Search, Pursue, Dive or HoverDrop
```
*What it shows: the only new link is H→T — the drone team answering a request it already sits beside in the HQ's roster. The delay sits in the
TEAM, so a target that moves or hides in those minutes is really lost (LOITER and LINGER exist for exactly that).*
⛔ *SUPERSEDED in part by §14.10a (CE-13023, as built): the delay is held by the HQ (one timer, whoever executes), 45 s by default; the point is still the one reported, so the target is still really lost.*

## 8. Decisions — ✅ DW-1…DW-8 approved (R-4408; 🔒 user `2026-12-17`: *"Agreed."*)

| # | decision | lean | rejected |
|---|---|---|---|
| **DW-1** | named drone behaviours per kind | `DroneRecon` (extended), `DroneFpvHunt`, `DroneBomberRaid` — state machines over the SHARED `AirArmedSearchNodes` / `AirAttackNodes` | one generic `AirArmedSearch` with flags — a player and an author cannot see what a drone is doing · separate hunt code per drone — a second implementation |
| **DW-2** | the kill chain | the existing staff → FireSupport → `SupportCommand` path; `DroneTeam` is one more asset; the delay is the team's | a direct recon→FPV link — bypasses the HQ the research says authorises strikes (L80) |
| **DW-3** | the soldier | revise `ShelterFromAir` (no new behaviour); new `SkyWatch`; the drone gunner through `EngageAircraft`'s drone branch, gated by `AttackingMe` | a second "hide from drone" behaviour beside `ShelterFromAir` |
| **DW-4** | what an FPV picks | drone crews, antennas, EW first; then vehicles; then men (research L167) — a role weight in `DroneTargets` · ⭐ **AS BUILT `2026-12-21` (CE-13034):** `DroneTargets.IsDroneCell` (a type carrying `DroneHqDto` — the post, its crew and antennas — or `JammerDto`) weighs ×3 (`DroneCellWeight`) over a vehicle's ×1 and a man's ×0.3, times freshness × the warhead's share of a kill as before; the ×3 keeps the 800 hp post first though an FPV's 450 is 0.56 of its kill. Rail `AirAttackNodesTests.CE13034_*` | today's vehicle 1 / person 0.3 only (most strikes now hit troops, L74) |
| **DW-5** | AirThreat | ONE static rule (kind of a contact; "attacking me") read by `ShelterFromAir`, `SkyWatch`, `EngageAircraft` | each behaviour deciding it its own way |
| **DW-6** | drone characteristics | per-kind TKB values (§9.3); the IG reads the size from the TKB body | the IG's own `SpanM` constants (two sources) |
| **DW-7** | thermal | the AI's contrast reads the face (when the head point is in sight); a `ThermalCloak` kit flag sets body and face to the air + a leak; the barrel still betrays | contrast from clothing only (the face IS the hottest part) |
| **DW-8** | concealment | one factor in the one acquisition delay: still × camouflage × in a hole × leaves; moving or firing cancels it; firing leaves a kept contact; capped | a random "maybe seen" (not deterministic) · a drone-only rule |

## 9. Perception and type data (backend)

### 9.1 The concealment factor (DW-8)

| his state | how hard to recognise (× the delay — design values to tune) |
|---|---|
| moving | × 1 — camouflage barely helps |
| still, in the open | a little longer |
| still, camouflaged | much longer |
| still, camouflaged, in a hole or behind leaves | very long — **capped**, so a drone that lingers still finds him |
| has fired | the observer KEEPS the contact (the position is known, L171) |

Inputs: camouflage = his type's kit · in a hole = `FightingPositionOccupant` (replicated, no terrain read) · leaves = the trace's transmittance ·
still = no movement for a few seconds · fired = his weapon's last shot. Camouflage counts for DAYLIGHT cameras only. ⛔ Not measured: which
component gives perception a target's speed.

#### 9.1a AS BUILT — CE-13025 *(backend `2026-12-22`)*

| design said | built | why |
|---|---|---|
| one factor in the one acquisition delay | `Concealment.FactorOf` × the dwell `SensorMemoryStage` stores per sighting (`Acquisition.DwellOf`) — sight-tested results only | ⛔ no second detection rule |
| moving cancels it | faster than 0.5 m/s ⇒ × 1; ⚠ a body with NO known speed (no `SimVelocity`) is treated as moving | an unknown is not "still" — keeps every motionless test body's old delay |
| still, in the open: a little longer | × 1.25 | design value |
| camouflage (daylight cameras only) | the type's `Gen.Camouflage` (`CamouflageDto.Factor`, default 2) — for a VISUAL sensor only; the sniper (209) carries 2 (a ghillie) | a thermal camera is not fooled |
| in a hole | × 1.5 while `FightingPositionOccupant` | the muscle's replicated occupancy |
| leaves | × (1 + the woods' density at him) | the terrain's `WoodDensityAt`; ⚠ not the sight line's transmittance |
| capped | × 4 at most | a drone that lingers still finds him |
| firing ⇒ the observer keeps him | a shot in the last 10 s (`WeaponAmmo.LastShotAt*`) ⇒ × 0 — acquired at once | the position is known (L171) |
| "still = no movement for a few seconds" | ⚠ "not moving NOW" — no still-for-N-seconds clock exists | a clock needs state per man; not built |

Rail `AcquisitionTests.CE13025_…` (red-proved: the factor not applied ⇒ red).

⛔⛔ **FOUND BY THE SCENARIO `front-still-vs-recon` (`2026-12-22`) — the camouflage and the hole did NOTHING live.** 📐 A camouflaged sniper standing still at 500 m was
acquired at 2.75 s against a walker's 2.25 s — the 1.25 "still" alone, never × 2. ⭐ Cause: the memory stage observes on the perception module's SNAPSHOT, a world
with NO singletons ⇒ `CamouflageOf` (a TKB read) and the occupancy test answered "none". The rail passed because it handed the stage the live world.
⚠ **The first fix was not enough** (📐 still 2.75 s): `Begin` is handed the SAME snapshot repository. ⭐ **The working fix:** the stage reads the LIVE TKB through `SensorMemoryStage.TkbSource`, set by `EqsModule.ForTerrainHost` (`CombatTkb.Live(world)` — the precedent `BeyondThreatRangeTest.InjectTkb` already used for this snapshot) ⇒ 📐 the sniper is acquired at **5.25 s** vs the walker's 2.25 s. The stage also captures and whether occupancy is registered; `Concealment.FactorOf(view, target,
modality, now, db, holes)` reads the target's own components through the view. The rail now asserts the factor on a world WITHOUT a TKB singleton (red-proved:
the old snapshot-blind read ⇒ 1.25). Scenario `front-still-vs-recon` — the observer, a walker and a still camouflaged sniper at 500 m, on coast — rows: the walker
within 4.5 s, the sniper not before 3.5 s, and acquired within 30 s (concealment delays, never hides) — ✅ PASS (hearing off: it judges sight).

### 9.2 Thermal (DW-7)

| change | where |
|---|---|
| contrast = max(body, **skin when his head point is clear**, hot end, barrel) − background | `ThermalPerception.ContrastOf` (`ThermalPerception.cs:56-70`) — §5g of Sensor View left it open |
| `ThermalCloak` (unmanaged, replicated kit) ⇒ body AND face = the air + a leak (small when still, more when running, rising over a long stay) | `ThermalScene.Unit` (`ThermalScene.cs:244-276`) — the AI and the map's thermal view read the same function |
| the barrel is NOT cloaked | firing betrays him for minutes |

### 9.3 The drone types (DW-6) — ⚠ design values from general knowledge, to tune

| | FPV 403 | recon 407 | bomber 408 |
|---|---|---|---|
| today (measured) | all three: body 0.35 m, 30 m/s, daylight camera 1 500 m, heard 300 m — the IG draws 0.35 / 0.5 / 1.2 m | | |
| size | ~0.25 m | ~0.35 m | ~1.2 m |
| speed | ~40 m/s | slow, hovers | ~15 m/s, hovers |
| height | low, then dives | 100–300 m | 30–100 m over its target |
| heard to | ~300–500 m, high whine | ~100 m at height | ~500 m, low hum |
| camera | forward, daylight | zoom, ~3 km (research L22) | **thermal**, ~1 000 m, 2 K |
| works | any time | any time | mostly at night (L78) |

#### 9.3a AS BUILT — CE-13024 *(backend `2026-12-21`; the values in ONE place, `NedTkbCatalog.DroneKinds`)*

| | FPV 403 | recon 407 | bomber 408 |
|---|---|---|---|
| body (`BodyGeometry`, the IG reads it) · collider radius | 0.25 m · 0.125 m | 0.35 m · 0.175 m | 1.2 m · 0.6 m |
| top speed (`FlightParams.MaxSpeedMps`) | 40 m/s | 20 m/s | 15 m/s |
| hover / cruise height (`HoverHeightM`) | 30 m | 120 m | 50 m |
| heard to · band | 400 m · High (a whine) | 100 m · High | 500 m · Low (a hum) |
| day camera (`VisionRange`) | 1 500 m | 3 000 m (zoom) | 1 500 m |
| thermal camera | — | — | 1 000 m, 2 K (`SensorKind Thermal`) |

⚠ "works mostly at night" is the scenario's choice, not a type value. 📐 Effect measured on the drone scenarios: `ua-drone-shelter` — the faster FPV
reached the deck tank before it was under the slab (a realistic outcome, R-3130); the scenario's intent is the shelter, so Drone A starts 613 m out
(460 m × 40 / 30), arriving when it did. `dv-drone-fly` — the trainee's RECON drone at half stick now flies 10 m/s (was 15), so its scripted stick time is 20 s (was 13.3) for the same 200 m. Rail `NedTkbBuilderCombatTests.CE13024_TheDroneKinds_DifferInSizeSpeedHeightSoundAndCamera`.

## 10. Scenarios (each behaviour's own; machine-checked rows)

| scenario | proves | rows |
|---|---|---|
| `front-recon-orbit` | DroneRecon | it circles above rifle reach · it follows a man who starts walking · it lingers over a hidden man before moving on · it is home before its battery ends |
| `front-seen-then-struck` | the kill chain (MF-2a) | a man recognised in the open is struck within the delay band · a man who hides within the delay is not struck |
| `front-fpv-hunt` | DroneFpvHunt | it picks the drone crew before the riflemen · a man who drops into a hole is circled, not forgotten · it dives (commit) |
| `front-fpv-bait` | DroneFpvHunt Bait + soldier Freeze | a low pass over a hole: nobody fires · variant: a man fires ⇒ the hole is recognised and kept |
| `front-dugout-vs-bomber` | DroneBomberRaid + the dugout | the bomber drops into the open foxhole, not onto the man under the roof · a lone man runs under the roof when it comes |
| `front-still-vs-recon` | the concealment factor | camouflaged men at one range: the walker is recognised first, the still man not before the linger budget, the mover soon after he moves |
| `front-cloak-vs-bomber` (night) | thermal + cloak | the uncloaked still man is found, the cloaked one not · variant: the cloaked man fires ⇒ found |
| `front-hold-fire` | ShelterFromAir + drone gunner | a recon drone circles: nobody fires · an FPV dives at the hole: the drone gunner fires, the others stay down |
| `front-sky-watch` | SkyWatch | the watcher reports the drone before it is overhead · the watch is handed over |

## 11. Build order and owners

1. **backend** — the kill chain link (DW-2: `SupportCommand` → `DroneTeam`, the delay) · drone characteristics + IG size from the TKB (DW-6) ·
   the concealment factor (DW-8) · skin + cloak (DW-7) · the bomber's thermal camera.
2. **behaviors** — `AirThreat` (DW-5) · `ShelterFromAir` revised + `SkyWatch` + the drone gunner gate (DW-3) · `DroneRecon` extended ·
   `DroneFpvHunt` · `DroneBomberRaid` · `DroneTargets` priority (DW-4).
3. **unreal-ig** — draw each drone at its TKB size.

Each lane's handoff names its scenarios from §10 upfront (R-4277); the realism rows are strict, the outcome rows never block (R-3130).

## 12. The drone team's position — what the drones hunt *(user `2026-12-17`: "Do we have drone operators as a model? … antennas and jammers … Without these, the behaviors find no target.")*

📐 **Measured — what exists:**

| thing | exists? | where |
|---|---|---|
| a drone OPERATOR | ⚠ **no type** — any soldier given `DroneOperator` (city-battle: an `InfantrySoldier` 2002), his drones landed beside him | `scenarios/showcases/city-battle/city-battle`, `DroneOperatorBehavior` |
| the drone's LINK | ✅ `DroneLink`: quality 1 inside its type's range from its **station device**, falling over the last 20 %; jammed; lost ⇒ failsafe (hover, return, land) | `DroneLink.cs:44-60` |
| a ground station | ✅ `Device_DroneStation` 642 — the trainee's hand-held kit | `TkbEntityTypes.cs:146` |
| an ANTENNA / relay mast | ⛔ none | grep of `TkbEntityTypes.cs` |
| a JAMMER | ⚠ one: `Ew_DroneJammer` 113 — an HMMWV with a 400 m bubble (`JammerDto`); ⛔ no man-portable or trench jammer | `TkbEntityTypes.cs:44`, `NedTkbCatalog.cs:1632` |
| a placeable SET | ✅ a TKB composition: a parent unit with child types and counts (a platoon of 4 tanks) | `TkbCompositionDef.cs` |
| a target ROLE for drones | ⛔ — `DroneTargets` knows vehicle / person only | `AirAttackBehaviors.cs:1660-1690` |

**How it is in reality** (⚠ general knowledge of the war, NOT from the research report — the report only ranks *"enemy drone crews, antennas, EW
and radar first"*, L167): a crew of 2–3 (pilot, navigator, technician) works from a covered spot — a dugout, a basement, a tree-line shelter —
a few km behind the line; its **antennas are set apart from it** (on a mast, a tree, a roof, a cable run of tens of metres) so the radiating
antenna, not the crew, draws the strike; trench jammers guard the position; the enemy finds a crew by its antennas, by **following a drone home**,
and by radio direction finding.

```mermaid
graph TD
  POST["Drone team post (NEW, ONE entity): a covered bunker, antennas on it, the crew inside"]
  POST -->|"runs DroneTeam + DroneOperator"| DR["its drones - launch and land at the post"]
  POST -->|"DroneLink range measured from the post"| DR
  POST -->|"optional jammer bubble (JammerDto)"| ED["enemy drones near it"]
  ED -->|"see the antennas, or follow a drone home"| POST
```
*What the picture shows: the post is found by what SHOWS — its antennas to a camera, and its own drones flying home — never by a radio
detector on a drone; and everything the team needs (crew, link, launch point, jammer) is the one entity a strike can hit.*

### 12.1 ✅ APPROVED `2026-12-17` (R-4409) — ONE block *(user: "Drone operator team is usually somewhere hidden in a bunker. So doesn't it make sense to make it one single block, like the operator place with antennas?")*

| # | decision | lean |
|---|---|---|
| **DW-9** | the drone team | ONE new static type **"Drone team post"**: a covered bunker with antennas on it and its crew inside (role `DroneCrew` for DW-4). It runs `DroneTeam` / `DroneOperator`; its drones launch and land beside it; the drone link range is measured from it; it may carry a jammer bubble (`JammerDto`) that guards it |
| **DW-10** | when it is hit | damaged ⇒ it launches nothing until repaired (a set delay); destroyed ⇒ the team is gone and its drones in the air lose the link (the existing failsafe: hover, fly home, land) |
| **DW-11** | how it is found | ONLY by what shows: its antennas to a camera (a recognisable shape, the concealment rule as for anything else) and `DroneRecon` **following an enemy drone home**. ⛔ No "spotted faster while it transmits" — a drone carries no radio direction finder |
| **DW-12** | jammers | the existing HMMWV jammer (113) stays; a post may carry a jammer; ⏭ a separate trench jammer only if a scenario needs it |
| ⏭ later | radio direction finding | a ground EW unit with a direction-finding sensor (bearings from two or more sets ⇒ a position), feeding the staff → strike chain like a sighting — the research's "an active jammer raises its own detectability, so it attracts direction-finding and strikes" (L167) belongs THERE, not on a drone |

⛔ **SUPERSEDED by §12.1 (user, same day):** a separate operator soldier type, an antenna mast 30–80 m away carrying the link, a trench jammer
"recognised faster while on", and a five-part composition — more parts than the gameplay needs, and the "faster while on" rule put a radio
detector on a camera.

**Its scenarios:** `front-hunt-the-team` — a recon drone follows an enemy FPV home and the post is recognised; an FPV strikes the post first
(before the riflemen); once it is destroyed its drones in the air go to failsafe · `front-team-post` — the post launches its drones, they fly
inside its range, a drone sent beyond it loses the link.

### 12.2 BUILD DESIGN — CE-13027 the post *(backend `2026-12-21`; build-state: READY-TO-BUILD)*

**INVENTORY** — `search_graph name_pattern=".*(DroneTeam|DroneOperator|DroneLink|RemoteLink|DroneStation|Jammer|DroneCrew).*" label=Class` → **24**
(`has_more:false`): `DroneLink` + `RemoteLinks` (`DroneLink.cs:52-120`), `RemoteLinkDto`, `JammerDto`, `DroneTeamBehavior`, `DroneOperatorBehavior`,
`DroneStationBehavior` (+ state, HUD), `EntityDroneLink` (wire). grep `DroneCrew|DroneStock|DroneHq|DroneControlDto` → **0**. ⚠ only
`RemotePilotBehavior.cs:111` writes a `DroneLink` (the trainee's drone, its station = `ControlledBy.Of`) — **AI-flown drones carry no link today.**

| the lean rests on | code — how it IS | design basis |
|---|---|---|
| a commanding UNIT has no body | ✅ `CombatEffective.IsUnit` (`CombatEffective.cs:82`: "a body-less unit commander") | ✅ §14.10: the HQ is "a role of an existing unit" — a post, a launcher VEHICLE |
| the HQ needs no roster: a strike CREATES its own group | ✅ `OneManCommand.cs:37-54` | ✅ DW-28 ("its HQ stays the launcher — the link source, the seats") |
| a body type gets a brain from its type | ✅ `NedTkbBuilder.WithBehavior` (`:596`) | — |
| one station per drone, found from the DRONE | ✅ `ControlledBy.Of` (`RemotePilotBehavior.cs:99`); a station's list has 4 slots (`ControlledEntities.cs:26`) — a pairing, not a stock | ✅ DW-24: "`RemoteLinks.Of` already takes a station point and a range — the control model supplies them" |
| the proven solution | a GCS (ground control station) with its antennas IS the link end; the airframe's radio sets the range | ⭐ adopted: range stays the DRONE's `RemoteLinkDto`, the station POINT becomes its HQ |

```mermaid
classDiagram
  class DronePostType { <<NEW TKB type 8828>> Drone team post - static, sided, a brain, a bunker body }
  class DroneHqDto { <<NEW TKB data>> launch offset · repair seconds }
  class JammerDto { <<existing>> optional bubble on the post }
  class DroneHqLink { <<NEW unmanaged, recorded>> on a drone - its HQ (EntityLink) }
  class DroneHqs { <<NEW pure>> StationOf(drone) · CanLaunch(hq) · LaunchPoint(hq) }
  class RemoteLinks { <<existing, extended>> Of(drone, at, station, range) }
  class ControlledBy { <<existing>> the device flying a drone }
  class DroneLink { <<existing>> quality · jammed · lost }
  class DroneLinkSystem { <<NEW, per drone>> writes DroneLink for an AI drone }
  class RemotePilotBehavior { <<existing>> the trainee's drone - unchanged }
  DronePostType --> DroneHqDto
  DronePostType --> JammerDto : optional
  DroneHqLink --> DronePostType : names
  DroneHqs ..> ControlledBy : a device first
  DroneHqs ..> DroneHqLink : else its HQ
  DroneLinkSystem ..> DroneHqs : StationOf
  DroneLinkSystem ..> RemoteLinks : Of
  RemotePilotBehavior ..> RemoteLinks : Of (unchanged)
  RemoteLinks ..> DroneLink : writes
```
*What the picture shows that prose hid: ONE station rule (`DroneHqs.StationOf`) — the device flying a drone, else its HQ — and ONE link rule
(`RemoteLinks.Of`); the post adds data and a reference, never a second link path. CE-13083 later makes the station selectable (relay, satellite).*

```mermaid
sequenceDiagram
  participant D as an AI drone (its brain's node)
  participant L as DroneLinkSystem
  participant H as DroneHqs
  participant P as the post
  L->>H: StationOf(drone)
  H->>P: alive and not destroyed? its position
  H-->>L: station point (or none)
  L->>L: RemoteLinks.Of(drone, at, station, the drone's range)
  L->>D: DroneLink (on change) - lost when the post is gone, out of range or jammed
  Note over D: the brain's flight reads DroneLink.Lost - failsafe (behaviors)
```

```mermaid
graph TD
  BP[BrainPhase - the drone's owner node] --> LS[DroneLinkSystem - NEW, every frame, drones with DroneHqLink]
  LS --> SR[DroneHqs.StationOf]
  LS --> RL[RemoteLinks.Of]
  RP[RemotePilotBehavior - the trainee drone] --> RL
  HQ[the post's brain - its HQ play, behaviors CE-13085] --> CL[DroneHqs.CanLaunch / LaunchPoint]
```
*Who calls it each frame: the link update runs where the drone's brain runs (the owner writes its own `DroneLink`, R-4212); the post's own launches
are its brain's, through the same `CanLaunch` rule.*

| slice | what | owner | judged by |
|---|---|---|---|
| ① ✅ | type 8828 *Drone team post* (`NedTkbCatalog.DroneTeamPost`): the vehicle composition with speed 0, faction 1, `WithBehavior`, a 6 × 4 × 2.2 m body (⚠ design armour 40 / top 25, 800 hp), structure DIS 5.1.0.30.201, `DroneHqDto` (launch 6 m ahead, repair 120 s). ⭐ AS BUILT: **no `DroneCrew` role field** — DW-4's "drone crew" IS a type carrying `DroneHqDto` (EW: one carrying `JammerDto`); one fact, read by `DroneTargets` (behaviors) | backend | rail `NedTkbBuilderCombatTests.CE13027_*` (red-proved) |
| ② ✅ | `DroneHqLink` (component 14, authored on a drone, recorded) + `DroneHqs` (`HqOf` · `Stands` · `StationOf`) + `DroneLinkSystem` (serial, CGF pack beside the battery, gated on the link's authority; skips a device-flown drone) — `Fdp.Toolkits/Motion/DroneHq.cs`. ⭐ AS BUILT: `RemotePilotBehavior` now takes its radio end from `DroneHqs.StationOf` too, and the type's range read moved to `RemoteLinks.RangeOf` / `LinkOf` (one read for both) | backend | rails `DroneLinkSystemTests` ×2 (in range 1 · beyond lost · post destroyed lost · unlinked untouched · 0 B a steady frame), red-proved |
| ③ ⏭ | `DroneHqs.CanLaunch`: damaged ⇒ no launch until `RepairSeconds` pass (DW-10) — ⏭ MOVED to CE-13088 (the stock, the first launcher): 📐 nothing records a body's last-hit time (grep `LastHitAt|DamagedAt|LastDamage` → one air-combat field only), so the rule needs its own state and writer, and nothing would call it before launches exist — a rule with no consumer is dormant code | backend (rule) · behaviors (the launches obey it) | rails |
| ④ ✅ | `front-team-post` (`scenarios/demos/modern-front/`, front-line): a post, a recon drone 500 m from it and one 5.2 km away (beyond its 5 km radio), the post destroyed at 10 s — rows F1 near keeps its link · F1b its quality > 0.9 · F2 far has lost it · F3 near has lost it once the post is destroyed. ⭐ AS BUILT: an HQ named but not yet on this node is UNKNOWN, not gone — no link written (`NetworkIdResolver.IsKnownDeadAnchor` tells them apart); and a drone carries a creation-default `DroneLink` (lost) before its first tick, so F1 starts at 0.5 s. What a drone DOES with a lost link (hover, fly home) is behaviors' | backend | 4 / 4, red-proved (the link system unregistered ⇒ F1 / F1b red) |

## 13. Drones inside buildings, and a drone that does not dodge *(R-4422, user `2026-12-20`)*

🔒 **User, `2026-12-20`:** *"do the drones somehow dodge, trying to avoid the fire from the soldiers … Whether the game AI drones should be even more
difficult to shoot down"* · *"the drones are often used for going inside the buildings and observing or maybe even attacking there … for
reconnaissance the drone simply might want to go to the room, look to different rooms where the doors are opened, and even go upstairs … if it
is an attack drone, it is likely that he will attack the enemy found there"* · on the lean: *"Yes, please."*

**The evidence** *(sought `2026-12-20`)*: documented evasion is a RECON drone dodging an FPV INTERCEPTOR, not an FPV weaving through rifle fire
([Euromaidan](https://euromaidanpress.com/2024/10/29/russian-recon-drones-start-performing-evasive-maneuvers-to-avoid-ukrainian-fpv-interceptors/),
[Militarnyi](https://militarnyi.com/en/news/russian-uavs-begin-to-maneuver-away-from-threats/)); rifle kills are last-second and close, a guide
gives small arms up to ~50 m ([Defence-UA](https://en.defence-ua.com/news/russian_fpv_drone_approaches_ukrainian_fighter_who_shoots_it_down_with_small_arms_video-20091.html));
RUSI puts human efficiency at ~25 % (research L92). Indoors: the 225th Assault Regiment attaches fibre FPVs to squads for building clearance —
they scout ahead and strike ([Euromaidan](https://euromaidanpress.com/2025/09/03/fpvs-clear-buildings/)); the 426th trains pilots through
window and door frames for buildings, basements and dugouts; a researcher notes armed indoor flights are rarely documented publicly
([SPAS](https://www.spasconsulting.com/p/another-documented-case-of-a-fiber)).

### 13.1 INVENTORY — the queries run (`2026-12-20`)

| query | total | what it found |
|---|---|---|
| `search_graph` `.*(BuildingLayout\|BuildingPortal\|BuildingRoom\|RoomGraph).*` Class | 5 | `BuildingLayout` (+Cache): rooms, portals `Door · Window · Gap · Stair`, faces — derived on the MUSCLE from walls (`BuildingLayout.cs:9-40`) |
| `search_graph` `.*(ClearBuilding\|StackAndRoom\|SurveyRoom\|ClearRoom\|RoomEntry).*` Class | 13 | `ClearBuildingPlay`, `ClearRoomPlay`, `RoomEntryPlan`, `StackAndRoomEntryManeuver`, the survey's `SurveyRoom` / `SurveyPortal` — ⭐ **`RoomOrder.Next`** (`ClearBuildingBehavior.cs:51-56`): the pure "next room + its way in" over the SURVEY answer |
| `search_graph` `.*(AirMotion\|AirRoute\|Rotorcraft\|DroneLink\|Fib(re\|er)\|DroneJamming).*` Class | 9 | `AirMotionSystem` flies over `GroundHeightAt` (`AirMotionSystem.cs:121`) — ⛔ no wall avoidance, no route through an opening; `DroneLink` quality from range + jammer (`DroneLink.cs:97`) — ⛔ no wall loss; the fibre share exists (`DroneJamming.cs:40`, CE-13022) |
| `search_graph` `.*(DroneRecon\|DroneFpv\|AirArmedSearch\|DroneTargets\|DroneOperator\|DroneTeam).*` Class | 16 | `DroneReconBehavior`, `AirArmedSearchBehavior`, `DroneTargets`, `DroneOperatorBehavior`, `DroneTeamBehavior` — ⛔ nothing indoors |
| grep `HitModel.AirFactor` | 1 | aim error × (1 + speed / 10 m/s) on an air target (`HitModel.cs:142`) — a 30 m/s FPV is ×4 |

⚠ `check_index_coverage` is not available through the CLI — the absence rows (⛔) are graph + grep, coverage unchecked.

### 13.2 Decisions — ✅ DW-13…DW-18 approved (R-4422)

| # | decision | why | rejected |
|---|---|---|---|
| **DW-13** | ⛔ **no evasive zigzag for an attacking drone**; what makes it hard to hit is what exists — its speed (`AirFactor`), the low approach, the dive the man has ~1 s to answer (0.4 s delay + 0.7 s commit) and R-4420's reach. ⭐ The defenders' success is CALIBRATED, not tuned blind: an outcome band over several seeds near RUSI's ~25 % | the sources show no FPV weave against rifles; a weave costs the operator the dive | a jink pattern on the dive (no source; it would make the share a magic number) |
| **DW-14** | a drone enters a building only by an OPEN way — a door that is open, a gap, a window without its pane (or a broken one), a breach; it reads the SAME survey rooms and portals the squad does | R-2037 / R-4405: the brain never reads terrain; one picture of a house | a drone-only room graph (a second copy of the house) |
| **DW-15** | **one room walk**: `RoomOrder.Next` gains a FLYER flag — a window counts as a way in, a stair is flown, an upper window may be the first way | the squad's walk is already the "next room + its way in" rule | a second ordering for drones |
| **DW-16** | indoor flight is the MUSCLE's: portal to portal through `BuildingLayout` at walking pace (~2–3 m/s), a hover at each room's look point, a wall STOPS it (it crashes) | the brain asks "fly into room R by portal P", the muscle knows the walls | flying through walls; a brain that steers by geometry |
| **DW-17** | a RADIO drone loses link quality per wall between it and its operator ⇒ deep inside it loses the link (failsafe); a FIBRE drone does not ⇒ indoor work is a fibre job (the scenario's fibre share) | the reports: fibre is what makes indoor flight work | free indoor radio flight |
| **DW-18** | **recon**: look into every room it can reach, report each contact (the squad's contacts / the staff, as `DroneRecon`); **strike**: an FPV strikes the first enemy it finds there (target priority + ROE); the squad's `ClearBuilding` may ask its drone for a LOOK before it enters — drone first, then the squad | the 225th's pattern | a drone that clears instead of the squad (it looks and strikes, it does not hold rooms) |

### 13.3 Classes

```mermaid
classDiagram
  class RoomOrder { <<existing, extended>> Next(answer, building, states, from, flyer) ⇒ room + way }
  class ClearBuildingPlay { <<existing, extended>> asks its drone for a look first (DW-18) }
  class DroneClearBuilding { <<NEW behaviour>> Approach · Enter · Look · Report · Strike · Exit }
  class WorldSurveyModel { <<existing>> SurveyRoom · SurveyPortal }
  class BuildingLayout { <<existing>> rooms · portals · faces (muscle) }
  class AirMotionSystem { <<existing, extended>> IndoorRoute portal to portal · a wall stops it }
  class DroneLink { <<existing, extended>> quality − per wall (radio) · fibre unaffected }
  class DroneReconBehavior { <<existing>> report path }
  class AirAttackNodes { <<existing>> Dive }
  DroneClearBuilding ..> RoomOrder : flyer = true
  ClearBuildingPlay ..> RoomOrder
  RoomOrder ..> WorldSurveyModel
  DroneClearBuilding ..> DroneReconBehavior : report
  DroneClearBuilding ..> AirAttackNodes : strike
  DroneClearBuilding ..> AirMotionSystem : fly into room R by P
  AirMotionSystem ..> BuildingLayout
  DroneLink ..> BuildingLayout : walls crossed
```

*What the picture shows that prose hid: the drone and the squad share ONE room walk (`RoomOrder`) over ONE picture of the house (the survey);
only the muscle reads the walls — for the route and for the link.*

### 13.4 The drone in a house

```mermaid
stateDiagram-v2
  [*] --> Approach
  Approach --> Enter : an open way in (door, gap, paneless window)
  Approach --> Exit : no way in
  Enter --> Look : in the room
  Look --> Report : a contact
  Report --> Strike : strike drone and an enemy
  Report --> Look : recon drone
  Look --> Enter : RoomOrder.Next has a room
  Look --> Exit : no room left
  Strike --> [*] : impact
  Enter --> Lost : link lost (radio, walls)
  Lost --> [*] : failsafe
  Exit --> [*]
```

*What it shows: a recon drone loops Look → Report → Enter until no room is left; a radio drone can end in Lost on the way in, a fibre one cannot.*

### 13.5 Drone first, then the squad

```mermaid
sequenceDiagram
  participant S as ClearBuildingPlay
  participant D as DroneClearBuilding
  participant R as RoomOrder
  participant M as AirMotionSystem
  S->>D: look into house H (before stacking)
  loop each reachable room
    D->>R: Next(H, states, flyer)
    R-->>D: room R, way P
    D->>M: fly into R by P
    M-->>D: in R (or crashed / link lost)
    D->>S: report contacts in R
  end
  D-->>S: done (rooms seen, contacts)
  S->>S: stack on the first room - now knowing who is inside
```

### 13.6 Who runs what

```mermaid
graph TD
  BP[BrainPhase - every frame] --> DCB[DroneClearBuilding - the drone's brain]
  BP --> CBP[ClearBuildingPlay - the squad's play]
  DCB --> RO[RoomOrder - pure]
  CBP --> RO
  RO --> SV[World Survey answer]
  DCB -->|intent: room R by P| AMS[AirMotionSystem - Air Motion module, every frame]
  AMS --> BL[BuildingLayout - muscle]
  DLS[DroneLink update - every frame] --> BL
```

*Every arrow already ticks on every node (the brain phase, the air motion module, the link update); nothing new is registered except the behaviour.*

### 14.11c AS BUILT `2026-12-22` — a launcher's `Defend` (CE-13089, D-16)

```mermaid
graph TD
  ORD["Order.Defend (the ONE neutral DefendOrder: Position, SearchRadius, …)"] --> RRT["ResolutionRoutingTable — PHYSICAL fallback rows"]
  RRT -->|"DroneLauncherTruck (1.1.*.6.1.18.201)"| DLS["DroneLaunchSwarm (Params = DefendOrder, Fulfils = Defend)"]
  RRT -->|"DroneCarrierHelicopter (1.2.*.21.2.1.201)"| DLS
  RRT -.->|"a plain HMMWV / UH-60: no row"| REF["refused - no Defend in its menu"]
  DLS -->|"follow-up (R-4212)"| REQ["DroneStrikeGroups.Request: the whole FPV stock, one SwarmDefendArea group on Position / SearchRadius"]
```
*What the picture shows that the prose hid: the launchers get Defend through their OWN classes (the DIS extra 201), so no other vehicle gains a Defend it
would refuse; and the launch reads the one neutral Defend order (R-8300), not a second order shape.* ⛔ Rejected: `LandPlatformDefend` / `AirPlatformDefend` on
every vehicle (menu noise, a refusal per vehicle with no stock). Rails `ResolutionRoutingTableTests.CE13089_*`, `DroneStrikeGroupsTests.CE13089_ALaunchersDefendOrder_*`,
`BehaviorParamsValidationTests.X2C2_*` (the rows fulfil Defend; the name rule finds nothing).

### 13.7 Scenarios

| scenario | behaviour | rows (machine-checked) |
|---|---|---|
| `front-drone-house-look` | DroneClearBuilding recon (fibre) | it enters by the open door · it looks into ≥ 3 rooms on 2 storeys · it reports the enemy in the upper room · it never passes a closed door or a wall |
| `front-drone-house-strike` | DroneClearBuilding strike (fibre FPV) | it enters · it strikes the enemy in the back room · it hits no friendly |
| `front-drone-house-radio` | the link behind walls (DW-17) | a radio drone loses the link inside (failsafe), a fibre one completes the look |
| `front-house-drone-first` | ClearBuildingPlay + its drone | the drone's look comes BEFORE the first man stacks · the squad's first room is the one the drone reported (or the nearest when empty) |
| `front-fpv-vs-rifles-share` | DW-13 calibration | OUTCOME band over 5 seeds: the defenders down the FPV in 10–40 % of runs (R-3130: an outcome band, never a blocker) |

### 13.8 Tasks

| # | id | lane | what | needs |
|---|---|---|---|---|
| 1 | **CE-13076** | backend | DW-16 indoor flight: portal-to-portal route through `BuildingLayout`, the look hover, a wall stops it | — |
| 2 | **CE-13077** | backend | DW-17 the link loses quality per wall (radio); fibre unaffected | — |
| 3 | **CE-13078** | behaviors | DW-15 `RoomOrder.Next` flyer flag + DW-18 `DroneClearBuilding` (recon, strike) | CE-13076, CE-13028 |
| 4 | **CE-13079** | behaviors | DW-18 `ClearBuildingPlay` asks its drone for a look first | CE-13078 |
| 5 | **CE-13080** | behaviors | the five scenarios of §13.7 | CE-13076…13079 |
| 6 | **CE-13081** | behaviors | DW-13 the calibration run (`front-fpv-vs-rifles-share`) — after CE-13029 | CE-13029 |

### 13.9 The backend half — measured before building *(backend, `2026-12-21`; user: "what is required for the drone to be able to fly inside a building … the behaviors lane says there is something he is waiting for")*

⭐ **What behaviors waits for:** CE-13078 (`DroneClearBuilding` + the flyer flag) needs **CE-13076** (indoor flight); CE-13080's `front-drone-house-radio`
needs **CE-13077** (the link behind walls). CE-13028 (its other need) is done. Behaviors may build against a rail double meanwhile (their handoff, R-106).

| what CE-13076 / CE-13077 need | measured — code | ⭐ lean |
|---|---|---|
| **who flies a drone** | a drone is `Rotorcraft` — `RotorcraftModel.Autonomous`: a point move is a STRAIGHT line to `FinalDestination` (`RotorcraftModel.cs:48-115`); `Fly` just moves (`:428-435`) — no wall in the model | indoor flight is a PATH the model follows, not a new model |
| **the house the muscle knows** | `BuildingLayout` (cached per building, `BuildingLayoutCache`): rooms (level, floor z, centre, corners, indoors) and portals (Door / Window / Gap / Stair, centre, width, sill, head, the door index — its state read LIVE, the window's `Glazed`), + `AppendBreachPortals` (breaches) (`BuildingLayout.cs:9-30, :350`); the brain's survey is derived from the SAME layout (`WorldSurveySolve.cs:123, :186`) ⇒ room / portal indices agree on both nodes | the brain names (building, room, portal) by survey index; the muscle reads the same layout |
| ⭐ **a room-to-room route** | ⭐ **ONE EXISTS** — hearing's `SoundPaths.ThroughOpenings`: Dijkstra over the room / portal graph with LIVE door states (`SoundPaths.cs:183-230`) | ⭐ EXTRACT it into one portal-graph search with a per-portal passability: sound (closed door / glass attenuate) and a flyer (open door, gap, stair, breach, a window with NO pane or a broken one; ⛔ a closed door, an intact pane, a wall) — ⛔ never a second graph search (ruling 9) |
| **following it** | `AirMotionSystem` compiles a `FollowRoute` into an `AirPath` the model follows (`AirRoute.Compile`, `AirMotionSystem.cs:79-123`) — but over terrain height (AGL), outdoors | the indoor route compiles to the same follower: portal centres at mid-opening height, the room's look point last, the speed capped at ~2.5 m/s indoors, a hover there (Arrived) |
| **the intent** | `NavigationIntent` (Brain → Muscle) has a mode, a point, a speed, flags — no room / portal | ⭐ a new mode `Indoor` (appended) with the room's look point as `FinalDestination` and the building / room / entry portal in its existing id fields or appended ones (⏳ decide at build: the wire field order is append-only) |
| **a wall stops it** | ⭐ ALREADY: `DroneImpactSystem` ends a live flyer at the first wall / roof / deck on its frame's segment (`SightBlocked` + the ground, `DroneImpactSystem.cs:125-151`; CE-3594 flew an FPV through a buried room's doorway) | ✅ reuse — ⛔ **but glass passes**: the sight test passes glass (`materials.json` `glass` sight 1.0) ⇒ a drone flies through an INTACT pane today. Fix: the flyer's line also stops at an intact pane (it crashes, or breaks it — a design value) |
| **the radio behind walls** (CE-13077) | `DroneLink.Of`: quality from range + jamming only (`DroneLink.cs:92-99`); the fibre share exists (`DroneJamming.cs:40-46`) | quality × (1 − 0.25)ⁿ for n WALL panels crossed between the drone and its station — one fire-style trace per drone per tick into a reused list (R-2084: 0 B); fibre drones skip it |
| **parallel / cluster** | the route and the link run on the muscle (the drone's position owner); the brain reads the survey only (R-2037) | rails under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` |

#### 13.9a AS BUILT — CE-13076, indoor flight (backend `2026-12-21`)

```mermaid
classDiagram
  class PortalGraph { <<NEW static, Terrain — EXTRACTED from SoundPaths>> Locate · Reaches · Adjacent · Turns · Search(nodes, from, to, …) }
  class PortalNode { <<NEW>> At · Building · RoomA · RoomB · Penalty (∞ = shut) }
  class SoundPaths { <<existing>> ThroughOpenings: a closed door / pane = its dB as Penalty }
  class IndoorFlight { <<NEW static, Motion>> Passable · Plan(world, doors, from, to, route) · LookPoint(building, room) }
  class BuildingPortal { <<existing, +Foot +Head for a stair>> }
  class AirMotionSystem { <<existing>> +EnsureIndoor: plan ONCE per IntentId ⇒ AirPath (absolute points) }
  class RotorcraftModel { <<existing>> +Indoor: point by point, braking for each turn, hover at the end }
  class TerrainWorldQuery { <<existing>> FlyerCaught: +an INTACT pane catches a flyer }
  class NavigationMode { <<existing>> +FlyIndoors = 9 (wire NAV_INDOOR) }
  SoundPaths ..> PortalGraph
  IndoorFlight ..> PortalGraph
  IndoorFlight ..> BuildingPortal
  AirMotionSystem ..> IndoorFlight
  RotorcraftModel ..> IndoorFlight : speeds, reach
```

*What the picture shows: ONE room search serves hearing and flight (a closed opening is a loss for sound, a wall for a drone); the order needs no new wire
field — the brain names a point, the motion node finds the way.*

| | as built |
|---|---|
| the order | ⭐ `NavigationMode.FlyIndoors` (9; wire `NAV_INDOOR`, both `MapMode`s) with `FinalDestination` = the room's look point (`IndoorFlight.LookPoint`: its centre, 1.5 m above its floor). ⛔ No room / portal id on the wire: the motion node locates the room from the point (the survey and the layout agree, §13.9). ⚠ Named `FlyIndoors`, not `Indoor`: the DDS IDL rejects a second `Indoor` member in `NavigationComponents` (a floor surface kind has it) |
| the plan | `AirMotionSystem.EnsureIndoor`, ONCE per IntentId (an allocation per ORDER, not per frame): `IndoorFlight.Plan` from the drone to the point through open ways — open / destroyed door, gap, paneless or broken window, stair, breach (`AppendBreachPortals`). Per opening: 0.8 m before (square to its wall: its panel, else its face, pointing INTO the room entered), its middle, 0.8 m beyond. From OUTSIDE: up over the roof (+2 m), across, down to a point 4 m out, square to the facade. A STAIR along its length: round it to its foot (never under its high end), 1.2 m over the ramp to its head, a step beyond. ⛔ No way ⇒ an empty path ⇒ `FailedUnreachable`, hovering where it is |
| the flight | `RotorcraftModel.Indoor`: straight at each point (a multirotor slides), ≤ 2.5 m/s, braking for each point by the turn the next leg makes there — reaching the turn's speed by the time the point counts as reached (0.3 m) — to a hover at the last (`Arrived`) |
| glass | ⭐ `TerrainWorldQuery.FlyerCaught` (the impact arm's catcher question, the anti-drone net's) now also catches at an INTACT pane — the drone is downed there (the net's outcome; an FPV bursts on the glass). ⛔ Before, a drone flew through a closed window: the arm's sight test passes glass |
| the stair's ends | `BuildingPortal.Foot` / `Head` (init, a stair only) — set by `BuildingLayout.Derive`, which already computed them |
| rails | `IndoorFlightTests` ×6: ① outside → the upper room of bt-range's House A (front LOCKED, windows glazed): round the back, the back door, up the stair; every leg passes the impact arm's own tests; the front never; 0 B on a repeat plan · ② a one-room house: closed door / glazed window ⇒ no way (and the pane catches a line), open door / paneless window ⇒ a flyable way · ③ the FLIGHT with the impact arm: arrives, never down, ≤ 2.5 m/s inside; `AirCombatContractTests.CE13076_ModeNine_Indoor_RoundTripsTheWire`. 📌 The rails' first reds found three planner / flight defects (an approach point inside the house, a leg under the stair's high end, a dive overshooting into the ground) — each fixed in the rule, not the test |
| ⏳ not built | a door that CLOSES after the plan (the drone then meets it — realistic, no re-plan); the radio link behind walls — CE-13077, ⛔ STOPPED (R-106): below |

#### 13.9b CE-13077 — THE RADIO IS THE MUSCLE'S MODEL; the brain only READS it *(user `2026-12-21`)*

🔒 **User, verbatim:** *"the whole radio signal strength is nothing for the brain. This is something what a muscle must model and calculate. So no, do not
send a number of walls to the brain. Brain should not determine the signal strength. It needs to simply read it from that component, and it needs to be
calculated and filled by the muscle who knows everything, who knows the walls, who knows the terrain profile, who knows where the operator is."*

⛔ **SUPERSEDED (same day):** *"the motion node counts the walls and replicates the count; the brain's link rule multiplies by it"* — the brain would still
compute the signal.

📐 **Measured — today the BRAIN computes the radio:** `RemoteLinks.Of` (range from the station, the jammer bubble, the link-loss malfunction ⇒ `Quality`,
`Jammed`, `Lost`, `GpsSats`) is called by `RemotePilotBehavior.Pilot` (`RemotePilotBehavior.cs:105-108`, the pilot of a device-flown drone) and by
`DroneHqs.Update` (`DroneHq.cs:92-101`, an AI drone's link to its HQ), and written into `DroneLink` (brain group, `HrotOwnershipGroups.cs:143-144`,
`dtDroneLink`) — ONE component mixing the RADIO (`Quality · Jammed · Lost · GpsSats`) with the PILOT's telemetry (`Phase · AckSeq`) and the airframe's
alerts (`Alerts · WindMps`, from its malfunctions). ⚠ A component has ONE owner ⇒ the radio must leave it. Everything the radio needs is readable on the
motion node: the drone's and the station's poses (`DroneHqs.StationOf` reads only replicated components: the device's `RemoteControl` and pose, the HQ's
pose), the jammers (entities), the fibre share (the scenario's), the malfunction registry (replicated), the walls and the ground. The IG does not read
`dtDroneLink` (searched `unreal-ig`: history only).

```mermaid
classDiagram
  class RadioLink { <<NEW, unmanaged, MUSCLE group, replicated dtRadioLink>> Quality · Jammed · Lost · GpsSats · Walls · TerrainBlocked }
  class RadioLinkSystem { <<NEW, PostSimulation, the drone's POSITION owner>> the ONE radio model }
  class DroneLink { <<existing, brain>> Phase · AckSeq · Alerts · WindMps — ⛔ Quality / Jammed / Lost / GpsSats MOVED OUT }
  class RemotePilotBehavior { <<existing, brain>> READS RadioLink.Lost ⇒ failsafe; writes Phase / AckSeq }
  class DroneHqs { <<existing>> StationOf — the ONE station rule, now asked by the muscle }
  class DroneJamming { <<existing>> InBubble · IsFibre }
  class DroneStationHud { <<existing>> reads RadioLink + DroneLink }
  RadioLinkSystem ..> DroneHqs : where the operator's radio is
  RadioLinkSystem ..> DroneJamming
  RadioLinkSystem --> RadioLink : writes, on change
  RemotePilotBehavior ..> RadioLink : reads
  DroneStationHud ..> RadioLink : reads
```

*What the picture shows: the brain never computes a radio number — it reads one; the muscle's model has every input (poses, walls, ground, jammers).*

| the model (`RadioLinkSystem`, each tick, written only on change, 0 B) | |
|---|---|
| range | quality 1 within the type's range from the station, falling to 0 over the last 20 % — as today (`RemoteLinks.Quality`) |
| ⭐ walls (DW-17) | − 0.34 (`RadioLinks.WallLoss`) per wall panel the straight line crosses (`QueryFire` from the drone to the station's antenna, `AntennaM` 1.5 m up, into a `[ThreadStatic]` list) ⇒ one wall 0.66, three walls lost — ⚠ design value. ⛔ SUPERSEDED: × 0.75 per wall (three walls still left 0.42, so the handoff's "three walls ⇒ lost" never held) |
| ⭐ the terrain profile | the ground between them blocks the line (`IWorldQuery.GroundEntry`) ⇒ × 0.1 (`TerrainShare`; diffraction keeps a little) — ⚠ design value |
| jamming | inside an enemy jammer's bubble ⇒ jammed, lost — as today |
| fibre | an AI fibre drone (`DroneJamming.IsFibre`): no jamming, no wall or terrain loss (the cable), range only. ⭐ A drone a DEVICE flies is always radio (SD-S2c D-106) |
| faults | `AirframeCondition.RadioFault` ⇒ lost; `GpsLost` ⇒ 0 satellites. ⭐ As-built: the muscle never reads the malfunction registry (marksmanship §26) — the brain's `DroneMalfunctions.Of` folds `drone.link-loss` / `drone.gps-loss` / the drain factor into the replicated `AirframeCondition` (three new fields), and the muscle reads that. ⛔ SUPERSEDED: "read from the replicated registry" |

| ⭐ decision | lean | blast radius |
|---|---|---|
| **R-1** split the radio out of `DroneLink` into `RadioLink` (Muscle) — `DroneLink` keeps the pilot's telemetry | ✅ — one owner per component; ⛔ not a mirrored copy in both (two numbers for one signal) | `DroneLink`'s four radio fields and `dtDroneLink`'s four leave; ~6 readers move (`DroneStationHudGizmo`, `DroneStationBehavior`, `DroneMeasures`, `RemotePilotBehavior`, the translators) — the IG reads neither |
| **R-2** a component id + descriptor | ✅ one id from the backend block's holes, measured free on every branch first; descriptor from the backend's | the id space note (`GlobalComponentIds.cs:20-40`) |
| **R-3** the pilot reads `Lost` one replication behind on a split cluster | ✅ — a real downlink is late too | none on one node |
| **R-4** ⭐ the BATTERY moves too (user `2026-12-21`: *"yes, move the battery to the muscle too"*) — `DroneBattery { Remaining01 }` (brain group today, `HrotOwnershipGroups.cs:140-142`, drained by `DroneBatterySystem` on the brain: airborne ⇒ − dt × the drain-malfunction factor ÷ endurance) becomes MUSCLE-owned and drained where the drone's position is owned | ✅ APPROVED | the component holds only the charge: its readers (the station HUD, `RemotePilotBehavior`'s forced landing, recon / air-attack, `RadarSamBehaviors`) read it unchanged; `dtDroneBattery` keeps its shape, only its owner moves |

**⭐ AS-BUILT `2026-12-21` (CE-13077, backend):** `RadioLink` component 198, topic `dtRadioLink` 272, Muscle group; `RadioLinkSystem` (PostSimulation,
`SimHostCoreLogicPack` after the air motion; its query `With<DroneBattery>().With<SimTransform>().WithOwned<SimTransform>()`) — an HQ named but not on this
node yet writes nothing (`DroneHqs.HqUnresolved`). The brain's `DroneLinkSystem` and `RemoteLinks.Of` are GONE; `RemotePilotBehavior`, the station, its HUD and
`DroneMeasures` read `RadioLinks.Read`. ⭐ R-4: `DroneBattery` is Muscle-owned and `DroneBatterySystem` runs in the SimHost sim list, draining by
`AirframeCondition.DrainFactor`. Rails: `RadioLinkSystemTests` (range, walls 1 ⇒ 0.66 / 3 ⇒ lost, fibre keeps it, a ridge ⇒ 0.1, the radio fault, 0 B a steady
frame), `DroneStationTests` (the whole station / pilot suite on the new split), `EntityDroneTranslatorTests` (ownership + the radio hop).

**Scenarios (unchanged, §13.7):** `front-drone-house-look` and `front-drone-house-radio` (backend's rows: enters by the open door · ≥ 3 rooms on 2 storeys ·
never passes a closed door, a wall or an intact pane · the radio drone loses its link inside, the fibre one does not).

#### 13.10 AS BUILT — CE-13078, the drone in a house (behaviors `2026-12-21`)

```mermaid
classDiagram
  class DroneClearBuildingBehavior { <<NEW behaviour, Uav>> Survey · Enter · Look · Strike · Exit · Down }
  class RoomOrder { <<existing, extended>> Next(answer, building, states, from, way, flyer) }
  class SurveyPortal { <<existing, +Flyable>> }
  class WorldSurveySolve { <<existing>> Flyable = IndoorFlight.Passable }
  class IndoorFlight { <<existing, CE-13076>> Passable · Plan }
  class LocomotionMoveTo { <<existing, +indoors>> Issue(..., indoors) }
  class MoveToExecutor { <<existing>> BackendForce FlyerIndoors ⇒ NavigationMode.FlyIndoors }
  class DroneTargets { <<existing>> Pick — the dive's target priority }
  DroneClearBuildingBehavior ..> RoomOrder : flyer = true
  RoomOrder ..> SurveyPortal : Flyable
  WorldSurveySolve ..> IndoorFlight : the ONE passability rule
  DroneClearBuildingBehavior ..> LocomotionMoveTo : a room's look point, indoors
  LocomotionMoveTo ..> MoveToExecutor
  DroneClearBuildingBehavior ..> DroneTargets : an enemy inside the house
```

*What the picture shows that prose hid: the flyer's "may I pass it" lives ONCE, in the muscle's `IndoorFlight.Passable`, and reaches the brain only as
the survey's `Flyable` — the brain's room walk never reasons about panes or door states itself; and the indoor move is the SAME MoveTo action with a
backend choice, so its status, owner stamps and journal are the ordinary ones.*

| as built | why / deviation |
|---|---|
| `SurveyPortal.Flyable` (WorldSurveySolve: `IndoorFlight.Passable(world, doors, p)`; a breach portal true) | ⛔ not a second rule in the brain: the brain never reads the walls (R-2037) and the window's pane is the muscle's fact |
| `RoomOrder.Next(…, flyer: true)` — the ways are the `Flyable` ones (a paneless or broken window, an open door, a gap, a stair, a breach); the first room may be any storey | DW-15: ONE walk; the squad's call is unchanged (`flyer` defaults false) |
| `DroneClearBuilding` (Uav): survey round the point (site `0x13078001`) → the building nearest it, its extent (the rooms' corners) → for each room the walk picks, `LocomotionMoveTo.Issue(…, indoors: true)` to its LOOK POINT (the room's middle, 1.5 m over its floor, from the survey) → a 3 s hover (the camera fills its memory: the observer chain reports it, as `DroneRecon`) → the next; none left ⇒ back to where it began, indoors ⇒ Success. A move that fails (no way now) marks the room Blocked | §13.4. ⚠ Deviation: no separate Approach stage — the indoor flight plans "over the roof first when it comes from outside" (§13.9a) |
| strike (an armed drone — `DetonatesOnImpact` — unless `LookOnly`): in Enter or Look, `DroneTargets.Pick` over the house's extent ⇒ fly INDOORS at the man (1 m over his feet, re-aimed every 0.5 s) — the impact arm bursts it on him | ⚠ deviation from §13.3's `AirAttackNodes` Dive: a dive climbs to 60 m first, which indoors is a ceiling. The pick is the dive's own (target priority, CE-13034 improves both) |
| down: battery out, a jammer's bubble, or `RadioLink.Lost` (only a drone that HAS one — `RadioLinks.Read` reports a missing one as lost) ⇒ down where it is | CE-13077: the brain reads the radio, never computes it |
| `NavigationBackend.FlyerIndoors` (5) on `MoveToParams.BackendForce` → `MoveToExecutor` writes `FlyIndoors` and sends backend 0 on | ⚠ named `FlyerIndoors`: the DDS IDL rejects a second `Indoor` (as §13.9a's `FlyIndoors`) |
| rails: `DroneClearBuildingTests` ×3 (the walk: a flyer takes the paneless window, not the shut door · a recon looks into both rooms indoors and comes back out · a strike FPV flies indoors at the enemy inside, not the one outside) · `WorldSurveySolveTests.CE3249_TheBuildingSurvey_…` (Flyable: locked door no, destroyed yes, glazed windows no, stair yes) | live: CE-13080's scenarios |

⭐ **As built `2026-12-21` (behaviors, CE-13079) — drone first, then the squad:**

| | as built |
|---|---|
| `ClearBuildingPlay.DroneLooks` (before the survey) | a live AIRCRAFT member (`Locomotions.IsAircraft`) of the squad ⇒ `CommandOrders.Assign` it `DroneClearBuilding` (look only) on the building, after 5 s; the men are ordered `Stay` (`OrderFor`) until it ends (Success, Failure, or 180 s) — then the drill begins. No drone ⇒ unchanged |
| the first room | `Begin` with nothing cleared yet: `RoomOrder.Next(…, prefer)` ranks first a room the squad's pool knows a hostile in (`RoomSuspicion` HostileKnown) — the drone's report reaches the pool as any observer's; nothing reported ⇒ the nearest, as before |
| the drill counts men only | `RoomDrill.InDrill` and the squad centre skip an aircraft member — 📌 measured: counted as a man, the drone left the stack short and the clear failed |
| ⚠ a drone with no HQ has NO link | CE-13077: `RadioLinkSystem` gives every drone a `RadioLink`, and one with no station (no `DroneHqLink`, no device) is `Lost` ⇒ `DroneClearBuilding` goes down at once. ⇒ a scenario's indoor drone names its drone-team post (`DroneHqLink`) — the realistic case (every drone has an operator) |
| rails | `SquadManeuverTests.CE13079_ASquadWithADrone_SendsItInFirst_AndHoldsOutsideUntilItIsDone` · `DroneClearBuildingTests.CE13079_TheRoomWalk_TakesAPreferredRoomFirst` |

## 14. Coordinated drone strikes — the drone HQ, piloted today, autonomous swarms tomorrow *(R-4423, user `2026-12-20`)*

🔒 **User, `2026-12-20`:** *"Can a drone immobilize a vehicle by attacking his wheels or tracks? … How do drones choose the type of attack against
vehicle targets?"* · *"we have multiple individual drones and they need to be somehow told from what direction to what place. With what time
offsets to attack … the drone group needs some kind of higher level command … similar technology also for individual drones to avoid duplicating
the decision-making code … something similar to Squad Commander virtual unit"* · *"in reality, each drone needs his own operator … Would it be
enough to have just one operator post who defines how many drones can be run at once? Or shall we consider the operator post to be the
headquarters of a drone squad consisting of just the drone entities?"* · ⭐ *"think about some probably not so distant future world where the
drones in the swarm work autonomously not needing one operator each, more likely the whole swarm being controlled remotely, on some higher
level … The swarms can be launched from some other platform not necessarily starting from the operator post. They might even be controlled over
a satellite … I would like our solution architecturally support both modes … Likely sharing the code that can be shared."*

**The evidence** *(sought `2026-12-20`)*: tracks first to stop the vehicle, then terminal strikes on top armour or optics; 3–5 FPVs converging
from different directions; a disabled tank finished by follow-up drones, sometimes ten or more
([KBO study](https://reference-global.com/article/10.2478/kbo-2025-0005),
[Army Recognition](https://www.armyrecognition.com/focus-analysis-conflicts/army/conflicts-in-the-world/russia-ukraine-war-2022/russian-tanks-change-battlefield-tactics-as-drone-attacks-dominate-fighting-in-ukraine),
[Forbes](https://www.forbes.com/sites/vikrammittal/2026/10/16/ukraine-adopts-new-tactic-to-allow-tanks-back-on-the-battlefield/)).
⚠ The autonomous swarm is a FUTURE capability by the user's brief — its parameters are design values, not sourced.

### 14.1 INVENTORY — the queries run (`2026-12-20`)

| query | total | what it found |
|---|---|---|
| `search_graph` `.*(Mobility\|Immobil\|Track(s)?Damage\|WheelDamage\|Subsystem(Damage\|Hit)\|ComponentDamage\|HitZone\|DamageZone\|AimPoint).*` Class | 5 | `MobilityKill`, `AimPoint` — the vehicle zones live in the TKB body profiles: `bodies.json` Tank = Hull · Turret (Firepower, 160) · Gun (Firepower, 32) · **RunningGear (Mobility, 32)** · **Engine (Mobility, 96)**, applied by `CombatLife.cs:58` |
| `search_graph` `.*(SquadManeuverRunner\|ISquadPlay\|SquadPlay\|FlightLead\|Wingm\|Cap(Play\|Behavior)\|Converg\|TimeOnTarget\|Tot[A-Z]\|GroupCommander\|VirtualUnit\|UnitEntity).*` Class | 14 | ⭐ `SquadManeuverRunner` + `ISquadPlay<T>` (`SquadManeuverRunner.cs:359-379`: Start/partition · Update · PhaseComplete · `OrderFor(member, element, at)`) — 15 plays on it (grep `: ISquadPlay`); `UnitEntity` |
| grep `DroneTeamBehavior.cs`, `DroneOperatorBehavior.cs` | 2 | the team = a squad (operator + drones) whose brain hands out orders once; the operator flies ONE drone at a time from an authored stock of ≤ 4 (CE-7026, no runtime creation) |
| grep `DroneLink.cs`, `DroneBattery.cs` | 2 | link quality / jamming / loss and the battery are ON THE DRONE; `RemoteLinks.Of(drone, at, station point, range)` (`DroneLink.cs:91`) takes ANY station point |
| grep `AimPoint.Middle` in the dive | 1 | the dive aims at the hull's middle (`AirAttackBehaviors.cs:777`); it arrives on the Top face (`DroneImpactSystem.cs:22`) — ⛔ no part is ever chosen |

⚠ `check_index_coverage` is not available through the CLI — the absence rows are graph + grep, coverage unchecked.

### 14.2 The architecture — three layers, each ONE implementation; the MODE is data

| layer | ONE implementation | piloted (today) | supervised swarm (future) | autonomous swarm (future) |
|---|---|---|---|---|
| **① the group's commander** — the drone HQ | whatever entity holds the drones' STOCK runs the `DroneStrike` play (`ISquadPlay` on `SquadManeuverRunner`) | the drone team post (R-4409) | a launcher vehicle, ship, aircraft — or the post | the launcher; once launched the play runs on with no HQ link |
| **② the control model** (TKB data, on the HQ type and the drone type) | one `DroneControlDto` read by the play, the link update and the dive | seats = the post's pilots; link from the post; pilot delay 0.4 s + commit 0.7 s; link lost ⇒ failsafe; the pilot recognises | seats = the controller's capacity (many); link from the HQ, a relay or a satellite; onboard terminal guidance; link lost ⇒ the last task for N s, then home | no seat limit; no link needed after launch; onboard recognition (a confusion chance — decoys); link lost ⇒ the mission goes on |
| **③ the drone** | `DroneAttackPlan` (pure: role, part, bearing) + the dive (extended: bearing, aim part, arrival time) | ← the same | ← the same | ← the same |

*What the table shows that prose hid: nothing in a row is written twice — the three modes differ ONLY in the control model's values; a lone FPV
is layer ③ alone.*

### 14.3 Decisions — ✅ DW-19…DW-26 approved (R-4423)

| # | decision | why | rejected |
|---|---|---|---|
| **DW-19** | **the attack choice by the vehicle's state**: a MOVING vehicle ⇒ STOP it — low from its side or rear onto the running gear or the engine; a STOPPED or disabled one ⇒ FINISH it — the engine deck, the turret top, an open hatch — or switch target; ONE pure `DroneAttackPlan`, used by a lone FPV (CE-13032 / CE-13034) and by the group | the sources' pattern; the zones exist (`bodies.json`) | "always the tracks" (a stopped tank needs another shot) · a random part |
| **DW-20** | **`DroneStrike`, a play on `SquadManeuverRunner`**: Assemble (each drone to a standoff point on its own bearing) → Stop → Assess (a recon drone, or the impacts) → Finish or Retarget; two timings — **converge** (all within ~1 s from ≥ 2 bearings: it splits the defenders' fire, R-4420) and **sequence** (stop, assess, finish); roles stopper · finisher · watcher | the squad runner already partitions members, orders each and advances by phases | a new drone coordinator beside the squad runner (a second copy) |
| ~~**DW-21**~~ | ⛔ **SUPERSEDED by DW-27 / DW-28 (§14.10, user `2026-12-20`)** — was: *the drone HQ is whatever holds the stock; a strike is a play of that standing unit, no group created per order* — it could not run two strikes at once and made a scenario author every drone | | |
| **DW-22** | **pilot seats**: a piloted HQ type declares its pilots (e.g. 3) = how many drones fly at once; ⛔ no operator entities — link, battery and jamming are already the drone's; a player may take a seat through the drone ground station | each FPV needs its own pilot; per-drone limits already live on the drone | an operator entity per drone · one operator flying all |
| **DW-23** | **the control model is DATA** — `Piloted · Supervised · Autonomous` on the HQ / drone type: seats, link source, reaction delay, link-loss policy, recognition; one parameter set, ⛔ no second behaviour per mode | the user: support both, share the code | a swarm behaviour beside the piloted one |
| **DW-24** | **the link source generalised**: the HQ's position (today), a relay (a vehicle, another drone), a satellite (no range, a latency, jammed only by a satcom / GNSS jammer); `RemoteLinks.Of` already takes a station point and a range — the control model supplies them | the seam exists | a satellite special case inside the drone |
| **DW-25** | **mission-level control**: the HQ gives the group ONE order (the target area, the mission, its rules); the play turns it into per-drone tasks; with the HQ link lost a Supervised group runs its last play for N s then goes home, an Autonomous one finishes it | "the whole swarm being controlled remotely, on some higher level" | per-drone commands from the HQ every frame |
| **DW-26** | **the kill chain tasks any drone HQ with free capacity** — a post or a launcher — through the staff's FireSupport request (CE-13023), the same way | one request path for every drone asset | a separate swarm tasking |

### 14.4 Classes

```mermaid
classDiagram
  class SquadManeuverRunner { <<existing>> runs a play for a unit }
  class ISquadPlay { <<existing interface>> Start · Update · PhaseComplete · OrderFor }
  class DroneStrikePlay { <<NEW play>> Assemble · Stop · Assess · Finish · Retarget }
  class DroneHq { <<role of an existing unit>> the stock holder - post, launcher, ship, aircraft }
  class DroneControlDto { <<NEW TKB data>> mode · seats · linkSource · delay · onLinkLost · recognition }
  class DroneAttackPlan { <<NEW, pure>> For(drone, target state, role) - part, bearing }
  class AirAttackNodes { <<existing, extended>> Dive + bearing, aim part, arrival time }
  class RemoteLinks { <<existing, extended>> Of(drone, at, station, range) - station from the control model }
  class DroneLink { <<existing>> on each drone - quality, jammed, lost }
  class DroneBattery { <<existing>> on each drone }
  class DroneTeamBehavior { <<existing, replaced>> becomes DroneHq running plays }
  class SupportCommand { <<existing>> FireSupport to any drone HQ }
  SquadManeuverRunner o-- ISquadPlay
  DroneStrikePlay ..|> ISquadPlay
  DroneHq --> DroneStrikePlay : runs
  DroneHq --> DroneControlDto : its type
  DroneStrikePlay ..> DroneAttackPlan : each member
  DroneStrikePlay ..> AirAttackNodes : the member's order
  AirAttackNodes ..> DroneAttackPlan : a lone FPV too
  RemoteLinks ..> DroneControlDto : station and range
  RemoteLinks ..> DroneLink : writes
  SupportCommand ..> DroneHq : tasks
  DroneTeamBehavior ..> DroneHq : superseded by
```

*What the picture shows that prose hid: the ONLY new logic boxes are the play and the pure attack plan; the mode lives in one data box that three
existing seams read.*

#### 14.4a AS BUILT — CE-13083 the control model *(backend `2026-12-21`)*

| design said | built | why |
|---|---|---|
| `DroneControlDto` on the HQ type and the drone type | `Gen.DroneControl`: `Mode` (Piloted · Supervised · Autonomous) · `Seats` (0 = no limit) · `LinkSource` (Hq · Relay · Satellite) · `LinkRangeM` (0 = the drone's own) · `ReactionDelay` 0.4 s · `CommitDelay` 0.7 s · `Latency` · `OnLinkLost` (Failsafe · LastTaskThenHome · Continue) · `LastTask` 30 s (all `SimDuration`) · `Recognition` (Pilot · Onboard) · `ConfusionChance`. ONE reader, `DroneControls.Of(drone)`: the HQ type's, else the drone type's, else `Default` (piloted from its HQ) | the controller decides the link; a drone type still carries its onboard abilities |
| "`RemoteLinks.Of` takes its station point and range from it" | ⛔ SUPERSEDED by CE-13077 — the radio is the MUSCLE's `RadioLinks.Of`; it now takes the link SOURCE and range from the control model (`RadioLinkSystem.Update`) | the brain computes no radio (R-4) |
| a satellite: everywhere, a latency, jammed only by a satcom / GNSS jammer | quality 1 at any range, no walls, no ground; cut only by a jammer whose `JammerDto.Satcom` is true (and an ordinary jammer never cuts it); `Latency` is data for the readers | the sky is everywhere; ⚠ a drone indoors still links by satellite — a roof is not modelled |
| a relay | `Electronic.RadioRelay` (`RadioRelayDto.RangeM`) on a type; the drone links to its HQ or the best relay of its side, whichever is better, and the walls and the ground are counted to THAT end. Relays are indexed in `DroneJamming`'s one pass over the typed entities | ⚠ the relay's own link to the HQ is assumed (a mast, a satcom terminal) |
| — | the drone team post: `Piloted`, 3 seats | DW-22 |
| the link-loss policy, the seats, the recognition | data only — read by behaviors' strike play (CE-13085) and swarm (CE-13089); ⚠ no AI drone reads `RadioLink.Lost` yet (only the trainee's pilot) | the play is behaviors' |

Rails: `RadioLinkSystemTests.CE13083_*` (the model's precedence; a satellite link 50 km out, cut only by a satcom jammer, a radio drone untouched by one; a relay
extends the link, an enemy relay does not; 0 B on the relay path).

### 14.5 The strike, end to end

```mermaid
sequenceDiagram
  participant O as Observer
  participant S as Staff and SupportCommand
  participant H as Drone HQ (post or launcher)
  participant P as DroneStrikePlay
  participant D as Drones
  participant R as Recon drone
  O->>S: a vehicle reported
  S->>H: FireSupport - the target, its rules
  H->>P: start DroneStrike (free seats, stock on the ground)
  P->>D: Assemble - a standoff point on each bearing
  P->>D: Stop - stoppers dive, aim the running gear or engine
  D-->>P: impacts
  R-->>P: the vehicle stopped (or not)
  P->>D: Finish - finishers dive, aim the deck, turret top or hatch
  P-->>H: done - destroyed, or Retarget
  H-->>S: report
```

### 14.6 The play's phases

```mermaid
stateDiagram-v2
  [*] --> Assemble
  Assemble --> Stop : sequence timing
  Assemble --> Converge : converge timing
  Converge --> Assess : impacts
  Stop --> Assess : impacts
  Assess --> Finish : stopped, not destroyed
  Assess --> Stop : still moving, stoppers left
  Assess --> Retarget : destroyed or lost
  Finish --> Assess : impacts
  Retarget --> Assemble : a new target
  Retarget --> [*] : none left
  Assemble --> Holding : HQ link lost
  Holding --> Assemble : link back
  Holding --> [*] : Supervised timeout - home
```

*What it shows: an Autonomous group never enters Holding (its control model says the mission goes on); a Piloted drone that loses its link
leaves the play through the existing failsafe.*

#### 14.6a AS BUILT — CE-13084 the attack choice, CE-13085 the strike play *(behaviors `2026-12-21`)*

```mermaid
classDiagram
  class DroneAttackPlan { <<NEW, pure>> For(world, drone at, target, role) · Plan(fwd, toDrone, stop) }
  class DroneAttack { <<NEW>> Part · From · DiveAngleDeg · Stops }
  class DroneStrikePlay { <<NEW ISquadPlay>> Assemble · Stop · Converge · Assess · Finish }
  class DroneStrikeManeuver { <<NEW toolkit>> kind 20, one shell phase }
  class SquadManeuverRunner { <<existing, extended>> AirStrike order · an aircraft member's move = AirPlatformMove }
  class DroneHqStrikeBehavior { <<NEW>> CulturalFeatureStrike - the post's Order.Strike }
  class DroneStrikeGroups { <<existing, backend CE-13088>> Request }
  class AirPlatformAttack { <<existing>> the ONE drone attack }
  DroneStrikePlay ..|> ISquadPlay
  DroneStrikePlay --> DroneStrikeManeuver
  DroneStrikePlay ..> DroneAttackPlan : the stop's bearing
  DroneStrikePlay ..> SquadManeuverRunner : orders
  SquadManeuverRunner ..> AirPlatformAttack : AirStrike
  DroneHqStrikeBehavior ..> DroneStrikeGroups : one group, play DroneStrike
```

*What the picture shows that prose hid: the strike adds ONE order kind to the runner and ONE pure plan; the dive, the group's creation and the
order routing are all existing seams.*

| design said | as built | why |
|---|---|---|
| DW-19 `DroneAttackPlan` (part, bearing) | ✅ pure: moving (or a stopper) ⇒ STOP: the near side's `RunningGearL/R`, low (15°), from its rear quarter — from behind, the `Engine`; stopped / immobilised (or a finisher) ⇒ FINISH: the `Engine` deck, steep (70°); not a vehicle ⇒ the middle | ⚠ the dive does not take a part or a bearing yet — CE-13082 part 2 (backend). The play reads the plan for the standoff bearings and the roles; every dive still aims at the middle |
| DW-20 the play's phases on `SquadManeuverRunner` | ✅ `DroneStrikePlay` — ONE shell phase (`DroneStrikeManeuver`, kind 20); the stages are the play's own and re-issue the orders when they change. Assemble: each drone to a point 250 m out, 60 m up, on its own bearing (the first on the stop's approach, the rest ±60° steps). Assembled (40 m) or 45 s ⇒ Stop (one drone) or Converge (all). Assess once the sent drones are spent or 40 s: destroyed ⇒ Success; stopped / immobilised ⇒ Finish (the next drone); moving ⇒ Stop again; no drone left ⇒ Failure | ⭐ the runner's phase table has no use for a strike's branching; a play that owns its stages is the `SquadEmbark` precedent |
| a drone's order | ✅ NEW `MemberOrderKind.AirStrike` ⇒ the library `AirPlatformAttack` on the target, sent with `Keep` (a diving drone is never re-sent); ⭐ an AIRCRAFT member's move is now `AirPlatformMove`, never the infantry `AdvanceTo` | one order kind; the dive is the ONE drone attack |
| the target | the order's, else the first a member's camera picks near the point (`DroneTargets.Pick` — CE-13034's priority); none yet ⇒ the drones hold their ring | the HQ's Strike names a point only |
| DW-22 / DW-28 the HQ asks for a group | ✅ `CulturalFeatureStrike` (the post's `Order.Strike` by the name rule — CE-13023's FireSupport sends it): ONE group of `min(seats, stock)` FPVs (seats: the control model's, 3 when none) running `DroneStrike` on the point; inside the brains' phase the request is a FOLLOW-UP (`BatchContext.Later`; the point packed into its long) | ⚠ seats count this request only, not drones already in the air from earlier groups (§14.10's "across the HQ's groups" — CE-13086) |

Rails: `AirAttackNodesTests.CE13084_*` · `SquadManeuverTests.CE13085_*` ×2 (sequence: assemble ≥ 60° apart, one stopper, the finisher after; converge: all at
once) · `DroneStrikeGroupsTests.CE13085_*` (the post's answer, capped by its seats and its stock). ⏭ the §14.8 scenarios are CE-13087.

#### 14.6b AS BUILT — CE-13086 the control model's reads *(behaviors `2026-12-21`)*

| design said | as built | why |
|---|---|---|
| DW-23 the link-loss policy, read by the play and the drone | ✅ ONE rule, `DroneLinkPolicy.Decide(drone, ref lostSince, now)` over the muscle's `RadioLink` and `DroneControls.Of`: **Failsafe** ⇒ Hold, then Down after the type's `FailsafeSeconds` · **LastTaskThenHome** ⇒ Fly for `LastTaskSeconds`, then Home (the post's launch point, `AirAttackNodes.DroneHome`) · **Continue** ⇒ Fly. Read by the dive (`AirAttackNodes`, not once committed), `DroneFpvHunt`, `DroneRecon`, `DroneBomberRaid`, `DroneClearBuilding` | one reader per concept; ⭐ a drone that names NO station (no `DroneHqLink`, no device — an authored drone of an older scenario) is not judged: it flies as before, so no older scenario's FPV starts falling (`RadioLinkSystem` reads such a drone as lost) |
| DW-22 seats count across the HQ's groups | ✅ `DroneHqStrikeBehavior.Airborne` — the HQ's drones in the air now (alive, naming it) — taken off its seats when the request is made; ⭐ counted inside the FOLLOW-UP (serial), so the brain never reads another drone in the parallel phase | the R-4212 rule; the seats are a launch-time cap |
| DW-23 onboard recognition (`Recognition`, `ConfusionChance`) | ⛔ not built — no decoy exists for a drone to confuse; the pick is the camera's identified contacts for every mode | nothing to read yet |

Rails: `DroneStrikeGroupsTests.CE13086_*` ×2 (seats across groups; the rule under each policy) · `DroneClearBuildingTests.CE13078_ALinkLost*` (the hold, then down).

### 14.7 Who runs what

```mermaid
graph TD
  BP[BrainPhase - every frame] --> HQ[Drone HQ brain - SquadManeuverRunner with DroneStrikePlay]
  BP --> DR[each drone's brain - the dive, DroneAttackPlan]
  HQ -->|orders - a command, next tick| DR
  LU[the drone link update - every frame, on each drone] --> RL[RemoteLinks.Of]
  RL --> CM[DroneControlDto - station and range]
  DR --> DI[DroneImpactSystem - the burst on the part it met]
  SC[Staff and SupportCommand - every frame] -->|FireSupport| HQ
```

*Every box already ticks on every node; the HQ writes only its own state and orders its drones by command (R-4212).*

### 14.8 Scenarios

| scenario | what | rows (machine-checked) |
|---|---|---|
| `front-drones-converge` | a post with 3 pilots sends 3 FPVs at a moving tank | all three arrive within 2 s · from ≥ 2 bearings ≥ 60° apart · the tank stops |
| `front-drones-stop-and-finish` | sequence timing with a recon drone | the first hit is on the running gear or engine · the finisher dives only after the tank has stopped · the tank is destroyed |
| `front-post-seats` | a post with 2 pilots and 5 drones on the ground | never more than 2 of its drones in the air |
| `front-lone-fpv-stops-tank` | a lone FPV (no group) on a moving tank | it aims at the running gear (the same `DroneAttackPlan`) |
| `front-swarm-autonomous` | a launcher truck releases 6 autonomous drones; the launcher is destroyed after launch; a jammer bubble on the route | the swarm reaches the target and strikes · nothing stops at the jammer · the launcher's loss changes nothing |
| `front-swarm-supervised-link-loss` | a supervised swarm over a satellite link; the link is cut | it holds its last play for N s, then flies home |

### 14.9 Tasks

| # | id | lane | what | needs |
|---|---|---|---|---|
| 1 | **CE-13082** | backend | the dive takes a bearing, an aim part and an arrival time; ⚠ prove the burst damages the part it met (a low side hit ⇒ RunningGear) | — |
| 2 | **CE-13083** | backend | `DroneControlDto` (mode, seats, link source, delay, link-loss policy, recognition) on HQ / drone types; `RemoteLinks` takes its station from it (HQ, relay, satellite); a launcher vehicle may hold a drone stock | CE-13027 |
| 3 | **CE-13084** | behaviors | DW-19 `DroneAttackPlan`, used by the lone FPV (with CE-13032 / CE-13034) | CE-13082 |
| 4 | **CE-13085** | behaviors | DW-20…DW-22 `DroneStrikePlay`; the drone team becomes the HQ running plays with its seats (`DroneTeam` / `DroneOperator` folded in) | CE-13084, CE-13027 |
| 5 | **CE-13086** | behaviors | DW-23 / DW-25 the control model's reads in the play and the drone (link-loss policy, autonomy, recognition) | CE-13083, CE-13085 |
| 6 | **CE-13087** | behaviors | the scenarios of §14.8 | CE-13082…13086, CE-13023 |

### 14.9a AS BUILT — CE-13082 part 1: the burst lands on the part it met *(backend `2026-12-21`)*

| | |
|---|---|
| 📐 measured first ("measure, do not assume") | a drone's burst published its `DetonationNotification` with **no part** (`DroneImpactSystem`, `HasBodyPart` unset) and the blast splits over parts only for a PERSON (`AreaEffectSystem` CE-3212) ⇒ **a drone never damaged a vehicle part** — a burst low on a tank's side took only the total |
| the rule | `DroneImpactSystem.PartMet`: the drone's own flight line, 1.5 m before the contact point to 6 m into the body, through THE part rule a bullet uses (`BodyPartRay.TryHit`); the burst carries the part and the face ⇒ `DamageCalculationSystem` applies that zone, the Health owner adds it to `PartDamage` |
| measured result | low on a tank's side ⇒ `RunningGearL/R`; down onto the rear deck ⇒ `Engine`; down onto the front deck ⇒ not the engine |
| rails | `BodyPartDamageTests.CE13082_*` (the rule on a class-kit tank) · `DroneImpactSystemTests.CE13082_*` (the system: a low side run bursts on the running gear) — both red-proved |
| ⏭ part 2 | the dive's BEARING, AIM PART and ARRIVAL TIME (`AirAttackNodes`, `AirAttackBehaviors.cs:777` aims at the hull's middle) |

### 14.10 Drones are a STOCK; a strike CREATES its group *(DW-27…DW-29, R-4424 — supersedes DW-21)*

🔒 **User, `2026-12-20`:** *"How can we repeat the attack with another set of drones if no group is created per order? How do we create a new
group?"* · *"the drones are expendables like ammo, and we certainly do not want to define each individual small drone entity in a scenario when we
can just say how many drones of what types are available at the operator post or at launch platform, create the individual drone entities in the
group when the play starts"*

| what it rests on | code — how it IS | design basis |
|---|---|---|
| a unit runs ONE play at a time | ✅ `SquadManeuverRunner.cs:415` (`squad0.ManeuverKind = play.ManeuverKind`) | ✅ Squad_Tactics |
| ⭐ a GROUP is already created at run time and given a play once it exists | ✅ `OneManCommand` (CE-2375): an `EntityCreationRequest` for a squad, the man assigned under it, the play given when it exists on the node (`OneManCommand.cs:37-54`) | ✅ AQ104 §7.3a, R-2081 — *"creating an entity is a cross cluster operation … nothing local and immediate"* |
| a brain asks for several entities as ONE request | ✅ `MacroInsertion` / `MacroInstanceRequest` (CE-4765): a macro instance expands into its entities | ✅ Training_Data_And_Rules §40 |
| today's drones are AUTHORED, one entity each | ✅ `DroneOperatorBehavior.cs:39` (CE-7026, the R-7007 deviation: "no runtime creation") | ⛔ superseded here by the user |

| # | decision | why | rejected |
|---|---|---|---|
| **DW-27** | **drones are a STOCK, like ammunition**: an HQ / launcher type carries `DroneStockDto` (drone type ⇒ count) — the scenario authors counts, never drone entities; the live count is unmanaged state on the HQ (recorded, like `WeaponState.Ammo`) | the user: expendables | authoring every drone (today's CE-7026 stock) |
| **DW-28** | **a strike CREATES its group**: the HQ answers a request by asking ONE creation — a strike group (a unit) with N drones of the chosen types beside the launcher (`EntityCreationRequest`, the `OneManCommand` pattern; a macro-style request when it helps) — the stock falls by N; once the group exists on the node it is given `DroneStrike`; its HQ stays the launcher (the link source, the seats) | the group machinery exists; every strike is its own group ⇒ strikes run in PARALLEL and repeat freely | flights authored under the HQ (they cap parallel strikes and still need authoring) · one HQ play juggling targets |
| **DW-29** | **the group's life**: the play ends ⇒ the group dissolves; a drone that lands unused goes back into the stock (the entity removed, the count +1); a spent drone (burst, shot down) is simply gone; creation is ASYNCHRONOUS — the HQ marks the request pending and waits, as `OneManCommand` does; piloted seats count drones in the air across ALL the HQ's groups | the ELM owns creation and removal; replay records both | synchronous local creation (forbidden: cross-cluster) |

⭐ **Kept from §14.2–§14.9:** the three layers, the control model (DW-23), `DroneAttackPlan`, the play — only WHO the group is and where its drones
come from changed. ⭐ An authored drone still works (a tutorial, a trainee's drone on a ground station) — a stock is the default for AI drone teams.

```mermaid
classDiagram
  class DroneHq { <<role of an existing unit>> post, launcher vehicle, ship, aircraft }
  class DroneStockDto { <<NEW TKB data>> drone type to count }
  class DroneStock { <<NEW unmanaged, recorded>> live counts on the HQ }
  class StrikeGroup { <<runtime UnitEntity>> created per strike, dissolved after }
  class EntityCreationRequest { <<existing>> the one creation path }
  class OneManCommand { <<existing pattern>> request a unit, give it a play once it exists }
  class DroneStrikePlay { <<NEW play>> run by the StrikeGroup }
  class DroneControlDto { <<NEW TKB data>> on the HQ - seats, link source }
  DroneHq --> DroneStockDto : its type
  DroneHq --> DroneStock : live
  DroneHq ..> EntityCreationRequest : a group and N drones
  DroneHq ..> OneManCommand : the same pattern
  StrikeGroup --> DroneStrikePlay : runs
  StrikeGroup --> DroneHq : its HQ - link and seats
  DroneHq --> DroneControlDto
```

*What the picture shows that prose hid: the HQ keeps the stock, the link and the seats; the group is a short-lived unit that only runs the play —
so two requests make two groups, side by side.*

```mermaid
sequenceDiagram
  participant S as Staff and SupportCommand
  participant H as Drone HQ
  participant C as Creation - ELM
  participant G as Strike group
  participant D as Drones
  S->>H: FireSupport - target A
  H->>H: stock minus 3, request pending
  H->>C: a strike group with 3 FPVs beside the launcher
  S->>H: FireSupport - target B
  H->>C: a second group with 2 FPVs
  C-->>G: group A exists, its drones too
  H->>G: run DroneStrike on target A
  G->>D: Assemble, Stop, Finish
  G-->>H: done - 1 drone landed unused
  H->>H: stock plus 1, group A dissolved
```

| task | change |
|---|---|
| **CE-13088** (backend, NEW) | DW-27 `DroneStockDto` + the live `DroneStock`; DW-28 / DW-29 the launch: ONE creation of a strike group + N drones beside the HQ, the return of an unused drone to the stock, the group dissolved when it is empty — rails: two requests ⇒ two groups at once; replay holds both |
| **CE-13085** (behaviors) | the HQ asks for a group per request (the `OneManCommand` pattern) and gives it `DroneStrike` once it exists; seats count across the HQ's groups |
| **CE-13087** (behaviors) | + `front-two-strikes` — one post, two FireSupport requests ⇒ two groups strike two vehicles at once; the stock falls by the drones launched and rises by the ones that land unused |

#### 14.10-AB AS BUILT — CE-13088 the stock and the strike group *(backend `2026-12-21`)*

```mermaid
classDiagram
  class DroneStockDto { <<NEW TKB Gen.DroneStock>> Entries: type, count }
  class DroneStock { <<NEW 199, unmanaged, recorded, Brain, dtDroneStock 274>> 8 slots type+count (CE-13109: 4 to 7 appended) · Launched · Recovered }
  class PendingStrikeGroups { <<NEW 241, managed record, brain-local>> group name · drone names+types · play · asked at }
  class DroneStrikeGroups { <<NEW static, Hrot.AI.Behaviors>> Request(hq, types+counts, play, params) }
  class DroneStrikeGroupSystem { <<NEW, CgfLogicPack sim>> assign · take back · dissolve }
  class DroneHqLink { <<existing>> NOW replicated dtDroneHqLink 273, Brain }
  class DroneHqs { <<existing>> + CanLaunch · LaunchPointOf }
  class EntityCreationRequest { <<existing>> }
  DroneStrikeGroups ..> DroneHqs : CanLaunch, launch point
  DroneStrikeGroups --> DroneStock : takes
  DroneStrikeGroups ..> EntityCreationRequest : 1 group + N drones naming the HQ
  DroneStrikeGroups --> PendingStrikeGroups : appends
  DroneStrikeGroupSystem --> PendingStrikeGroups : settles
  DroneStrikeGroupSystem --> DroneStock : puts back
```

*What it shows: the caller (CE-13085's HQ play) makes ONE call; everything after it — waiting for the cross-cluster creation, the assignment, the return of
unused drones, the end of the group — is the system's, so no play keeps that bookkeeping.*

| design said | built | why |
|---|---|---|
| DW-28 "a strike group (a unit)" | an `Unit_InfantrySquad` unit named `<HQ> strike <n>` (the drone team is that class today); drones `<group> #k`, assigned `Wingman` | the `OneManCommand` recognition by name (no creation result reaches the brain) |
| DW-29 "a drone that lands unused goes back" | taken back when alive, `FlightState.Airborne` 0, battery below 0.999 (it has flown — the motion node drains only in the air), within 25 m of the launch point; removed through `NetworkEntityDestroy` | no new "has flown" state; a freshly created drone on the pad is never taken back |
| DW-29 "the group dissolves when empty" | a strike-named unit whose roster has no live member | an authored squad is never touched (the name) |
| creation is asynchronous | not all there in 20 s ⇒ the drones that never came go back into the stock | the stock never leaks |
| §12.2 slice ③ (moved here) | `DroneHqs.CanLaunch`: damaged ⇒ no launch until `RepairSeconds` after it was first damaged (`Health.StateSince`); a launcher with no `DroneHqDto` launches while it stands | — |
| — | ⭐ `DroneHqLink` is now REPLICATED (273): CE-13077 moved the radio model to the motion node, which on a split cluster never had it (an AI drone would read lost) | found while building this row |
| the post's stock | `Facility_DroneTeamPost`: 6 FPV + 2 recon (⚠ design values) | — |

Rails: `DroneStrikeGroupsTests` (the request, two groups at once, the give-up, the take-back, the dissolve, `CanLaunch`, 0 B a steady frame) ·
`EntityDroneTranslatorTests.CE13088_*` (273 to the muscle, 274 to every node). ⏭ `front-two-strikes` is behaviors' (CE-13087) once CE-13085 calls `Request`.

### 14.10a AS BUILT — CE-13023: the HQ's FireSupport tasks a drone HQ, after the kill chain's delay *(backend `2026-12-21`, option B)*

🔒 User, `2026-12-21`: *"dont do anything which is already planned for retirement, so likely option B"* · *"shorten the delay to under one minute max to
avoid the test scenarios running long"*.

```mermaid
sequenceDiagram
  participant S as Staff - SPOT, FireSupport request (existing)
  participant H as SupportCommand (HQ)
  participant T as Drone HQ - a drone team (today) or the post
  S->>H: FireSupport at P
  Note over H: helicopter free? it searches P (unchanged)
  H->>H: else a drone HQ free - ACCEPT: pending P, due = now + delay (D-5)
  Note over H: a second request meanwhile goes to the battery
  H->>T: at due - team: DroneTeam on P · post: the neutral Order.Strike on P
  Note over T: a target that moved or hid since is really lost
```

*What it shows that prose hid: the delay is the HQ's — the command post's authorisation (RESEARCH §kill chain) — so no executor keeps a timer: today's
`DroneTeam` and CE-13085's strike play take the order the same way, at the same time.*

| design said | built | why |
|---|---|---|
| §7: "the delay sits in the TEAM"; DECISIONS lean B: a new neutral `DroneStrikeOrder { Point, NotBefore }` carrying the delay | ⛔ SUPERSEDED — the HQ holds the delay (one pending drone strike: point, due time) and orders at the due time; ⭐ no new order type: the post gets the existing neutral `StrikeOrder` (`Order.Strike`, which every receiver fulfils by its own play) | ONE timer instead of one per executor; the existing neutral order already is the "strike this point" message (shared, never duplicated). The point is still the one REPORTED, so a target that moved is lost — the design's intent kept |
| D-5: 3–5 min default | **45 s** (`SupportCommandParamsJsonDto.DroneStrikeDelaySeconds`, 0 ⇒ 45) — a 2023 front states 180–300 | the user (above); RESEARCH: ≤ 1 min on a 2026 networked front |
| DW-26: any drone HQ | `SupportAsset.DroneHq` = a UNIT whose roster holds a drone (the authored drone team — before `GroundUnit`) or a type carrying `Gen.DroneHq` (the post); answered after the helicopter, before the battery; smoke stays the guns' | the coordinator's ranking (NOTE CE-13023); one line in `Command` to change |
| — | the team is given `DroneTeam` (watch and strike at P); ⚠ it then runs for good, so it is busy — one strike per team until the stock (CE-13088) | the retiring path gets only this call; CE-13085 replaces it |
| — | ⏳ the POST's `Order.Strike` has no play until CE-13085 — it is refused (logged, the refusal reaches the HQ) | stated, not hidden |

✅ Rail `SquadManeuverTests.CE13023_FireSupport_ADroneTeamStrikes_AfterTheKillChainsDelay_BeforeTheBattery` (accepted, not struck before the delay, the
team ordered on the point after it, a second request to the battery).

### 14.11 Proving the architecture — launch platforms and an autonomous swarm, BUILT now *(DW-30, DW-31, R-4425)*

🔒 **User, `2026-12-20`:** *"To prove the architecture, we need to implement also the 'future' stuff, like the drones that are launching from
another platform, and the swarm that operates autonomously. For that we might need a simple autonomous behavior for a swarm, which might be
defending an area, and whenever a target appears, then attacking it until it is killed. Could you please define scenarios testing those features
so that we have concrete goals?"*

| # | decision | why | rejected |
|---|---|---|---|
| **DW-30** | **`SwarmDefendArea` — the first autonomous behaviour**, a play on `SquadManeuverRunner` run by the swarm's group: Launch → Transit → **Loiter** (spread over the area at a set height, a minimum spacing) → a hostile the swarm's own sensors recognise inside the area ⇒ **Strike** (`DroneAttackPlan` picks one or two members, the stop / finish roles) → **Assess with its own sensors** → re-strike until the target is DESTROYED → back to Loiter; the stock or the drones spent ⇒ Done; a drone low on battery returns to its launcher when it can reach it, else lands. ⭐ Its Strike / Assess / Finish are the SAME step functions `DroneStrike` uses — one implementation, two plays | the user's "defend an area, attack whatever appears until it is killed"; no HQ link needed after launch (DW-25) | a swarm brain beside the play runner · a second strike logic inside the swarm |
| **DW-31** | **any platform launches**: a launcher type (a truck, a helicopter, later a ship) carries a `DroneStock`; an order to it (`Defend` an area, or a FireSupport request) makes ONE creation of the group + N drones at the platform's pose — on the ground beside a stopped truck, IN THE AIR from a flying helicopter (created airborne, at its speed) — the DW-28 path | the user: "launched from some other platform" | a platform-specific launch per type |

```mermaid
stateDiagram-v2
  [*] --> Launch
  Launch --> Transit : group and drones exist
  Transit --> Loiter : over the area
  Loiter --> Strike : a hostile recognised inside the area
  Strike --> Assess : impacts
  Assess --> Strike : not destroyed - next drone
  Assess --> Loiter : destroyed
  Loiter --> Home : battery low and the launcher in reach
  Strike --> Done : no drone left
  Loiter --> Done : no drone left
  Home --> [*]
  Done --> [*]
```

*What it shows: the swarm needs no order after launch — Loiter is its resting state, and Strike / Assess are the same steps `DroneStrike` runs.*

**The proof scenarios** *(`scenarios/demos/drone-swarm/…`; ⚠ names of runtime-created drones: the creation names them `<launcher> Drone <n>`, so
a row's `who: "*Launcher Truck Drone"` matches them; every row below is in the existing grammar unless marked ⚠)*

| scenario | the scene | machine-checked rows |
|---|---|---|
| **`swarm-launch-from-truck`** | a Blue launcher truck (stock 6 autonomous drones) is ordered to DEFEND an area 1 km away (radius 300 m) at 10 s; no enemy | F `field` `*Launcher Truck Drone` alive `atLeast:6` before 40 s (created at run time) · F `field` the truck's `DroneStock` count `== 0` after 40 s (⚠ the component is CE-13088's) · F `near` `all` drones within 300 m of the area centre before 150 s · R `never` `atLeast:7` drones (never beyond the stock) · R `never` a `blast` (nothing to attack) |
| **`swarm-defend-area`** | the swarm loitering; 3 Red BMPs enter the area at 90 s; a Red truck drives past 500 m OUTSIDE it; a civilian car crosses the area | F `hit` each BMP before 150 s · F `field` the 3 BMPs `Health.Current <= 0` `all` before 300 s · R `never` a `hit` on *Red Outside Truck* · R `never` a `hit` on *Civilian Car* · R `never` a `hit` on any Blue |
| **`swarm-attack-until-killed`** | one Red T-72 enters the area; a single burst stops but does not destroy it | anchor `firstHit` = the first `hit` on the T-72 · F `still` the T-72 for 20 s `after` `firstHit` (the mobility kill) · F `hit` n:2 on the T-72 `after` `firstHit+2` (it comes back) · F `field` the T-72 `Health.Current <= 0` before 300 s |
| **`swarm-launcher-destroyed`** | an autonomous swarm launched at 10 s; a Red FPV is ordered at the launcher truck at 30 s; a Red BMP enters the area at 90 s | F `field` the truck `Health.Current <= 0` before 60 s (the scene worked) · F `hit` the BMP before 200 s (the swarm fights on without its launcher) · R `never` a swarm drone `field Airborne == 0` before the BMP is hit (none lands or falls back) |
| **`swarm-supervised-jammed`** | a SUPERVISED swarm (radio link from its launcher); a Red jammer HMMWV (400 m bubble) covers half the area | F the drones inside the bubble `still` (hold) ≥ 10 s, then `near` the launcher before 240 s (the link-loss policy) · F the drones outside the bubble still `near` the area at 240 s · R `never` a `blast` by a jammed drone after its hold began |
| **`swarm-launch-from-helicopter`** | a Blue helicopter carrying 4 drones flies to a point 2 km out at 60 m and launches them IN FLIGHT, then flies home; they defend the area there | F `field` `*Helicopter Drone` alive `atLeast:4` before 90 s · R `never` the helicopter `field Airborne == 0` before 90 s (it launched without landing) · F `near` `all` drones within 300 m of the area centre before 180 s · F `near` the helicopter its home pad before 300 s |
| **`swarm-stock-exhausted`** | a launcher with 3 drones; 5 Red BMPs enter the area | R `never` `atLeast:4` drones · F `hit` `atLeast` 2 different BMPs (⚠ "distinct targets" — a count over targets, CE-13091) · F `field` the truck's `DroneStock` `== 0` after 60 s |
| **`swarm-vs-piloted`** *(the architecture's proof)* | the SAME area and BMP column, run twice: a piloted post (2 seats) and an autonomous launcher (6 drones) — two scenarios, one `checks.json` shape | F both: each BMP `hit` · F piloted: `never` more than 2 drones airborne · F autonomous: `atLeast:4` drones airborne at once — ⭐ the only difference between the two scenario files is the HQ type's control model |

| task | lane | what | needs |
|---|---|---|---|
| **CE-13089** | behaviors | DW-30 `SwarmDefendArea` (loiter, recognise, strike, assess, re-strike until destroyed, battery home) sharing `DroneStrike`'s step functions | CE-13085, CE-13086, CE-13088 |
| **CE-13090** | backend | DW-31 launch from any platform: a launcher truck and a helicopter carrying `DroneStock`; creation at the platform's pose — airborne at its speed when it flies; the `Defend` order on a launcher starts the swarm | CE-13088, CE-13083 |
| **CE-13091** | behaviors (+ coordinator for the checks) | the eight scenarios above under `scenarios/demos/drone-swarm/`; ⚠ the grammar's "distinct targets hit" count if no existing cue says it | CE-13089, CE-13090 |

#### 14.11b AS BUILT — CE-13089 the autonomous swarm *(behaviors `2026-12-21`)*

| design said | as built | why |
|---|---|---|
| DW-30 `SwarmDefendArea`, a play on `SquadManeuverRunner` | ✅ `SwarmDefendAreaPlay` (maneuver kind 21, one shell phase): **Loiter** — each drone on its point of a ring at half the area's radius, spread by roster index, at the loiter height (80 m) · a hostile a drone's camera sees INSIDE the area (`DroneTargets.Pick`) ⇒ **Strike** — ⭐ the strike play's OWN step (`DroneStrikePlay.Step`: stop, assess, finish, re-strike) with no assembly (the swarm is already spread) · destroyed ⇒ Loiter · every drone spent ⇒ Success | ⭐ one strike logic, two plays (ruling 9) |
| "needs no order after launch" | ✅ it reads only its drones' cameras; its link is the control model's (CE-13086: an autonomous launcher's `Continue` flies on) | DW-25 |
| the launcher's `Defend` starts it | ⚠ **`DroneLaunchSwarm`** (by name, on any `LandPlatform` / `AirPlatform` / `CulturalFeature`): asks for ONE group of the WHOLE FPV stock running `SwarmDefendArea` on the area (a follow-up in the parallel phase). ⏸ A plain `Defend` order needs a `LandPlatformDefend` / `AirPlatformDefend` by the order's name rule, which would offer Defend to EVERY vehicle — a decision recorded for the user | a name rule cannot say "a vehicle with a stock" |
| "a drone low on battery returns to its launcher" | ⛔ not built — a swarm drone flies until its battery ends (the attack's own way down) | ⏭ |

Rails: `SquadManeuverTests.CE13089_*` (loiter ring, a hostile outside ignored, one strike inside, back to the ring, a second target) ·
`DroneStrikeGroupsTests.CE13089_*` (the whole FPV stock as one swarm). ⏭ the §14.11 scenarios are CE-13091.

#### 14.11a AS BUILT — CE-13090 the launch platforms *(backend `2026-12-21`)*

| design said | built | why |
|---|---|---|
| a launcher truck and a helicopter carry a `DroneStock` | `Truck_DroneLauncher` **128** (the crewed HMMWV, DIS extra 201) with 6 FPVs; `Heli_UH60_DroneCarrier` **414** (the flying doors-off Black Hawk, DIS extra 201) with 4 FPVs — each `Gen.DroneHq` + `Gen.DroneStock` + the AUTONOMOUS control model (no seats, `Continue` on link loss, `Onboard` recognition) through ONE catalog helper `DroneLauncher` | the post's descriptors on another body: one launch path (DW-28) |
| creation at the platform's pose — airborne at its speed when it flies | `DroneStrikeGroups.Request`: a platform IN FLIGHT (`FlightState.Airborne` ≠ 0 — its motion model sets 0 on its gear) releases its drones `DropBelowM` 5 m UNDER it, side by side, each born with the platform's `SimVelocity`; a standing one (truck, post, a landed helicopter) as before — beside it, ahead | no per-platform launch: the one request decides by flight state (DW-31 "a platform-specific launch per type" rejected) |
| the `Defend` order on a launcher starts the swarm | ⏭ **MOVED to behaviors' CE-13089** ([NOTE](../../blueprints/batches/NOTE_Backend_To_Behaviors_Launch_Platforms_Built.md)): the launcher's Defend play is the swarm's first step (Request the whole stock with `SwarmDefendArea`), and it is the first caller of `Request` from a brain phase (the parallel rules: a bus publish, its own stock) — one author for the swarm's start and its play | ⛔ a backend play naming a play that does not exist yet |

Rails: `DroneStrikeGroupsTests.CE13090_*` (in flight: under it, at its speed — red-proved by not reading `Airborne`; on its gear: beside it,
no speed) · `NedTkbBuilderCombatTests.CE13090_TheLaunchPlatforms_AreAutonomousDroneHqsWithAStock`.
