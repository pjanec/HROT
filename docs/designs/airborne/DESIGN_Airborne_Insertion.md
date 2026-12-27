<!--STATUS
state: LIVE
updated: 2026-12-22 (§10 canopy routes) · 2026-10-16
build-state: BUILDING (§10 canopy routes, team flight and the C-130 drop: APPROVED 2026-12-22, R-4432 — CE-13153…CE-13158) — H-1/H-3 BUILT 2026-10-16 (as-built §6.7, live pending); B-1…B-4 BUILT 2026-10-16 (as-built §7a), B-5 BUILT but the scenario wind (§7b D-13, open), B-6 BUILT (§7c), B-7…B-9 BUILT (§7d) — §3 APPROVED 2026-10-15 (R-1003); slice 3 DESIGN
current-answer: ⭐ §11 heavy drop and the full cycle (HD-1…HD-7 and §11.4 APPROVED 2026-12-22; ⭐ §11.8 the review's corrections and R-1…R-3 (approved, R-4433) OVERRIDE §11.3–§11.7; tasks CE-13159…CE-13166) · ⭐ §10 canopy routes, team flight, the C-130 drop (DESIGN) · §1 the diagrams, §3 the decisions (approved), §5 the descent models, §6.1–§6.6 the drills' design (H-1/H-3, behaviors), §7 the slices per lane, §7a the as-built of B-1…B-4 and §7b of B-5 (win over §1/§5 where they differ), §8 the three demos, §9 hit by part during a descent.
stale-below: nothing.
known-rot: §10 AB-7 (the plane Drop hold) conflicts with §11 HD-7 — §11.8 R-2 proposes one mechanism; ⛔ 2026-10-27 (CE-1410, R-1042): the shipped trees named here as `*.btree.json` (Library/Sop · Library/Tactics · Demos/HillAttack) are C#-built since — `Hrot.AI.Behaviors/Brains/{BasicInfantrySop,BasicSquadSop,BasicPlatoonSop,BasicVehicleSop,CivilianInertPilotSops,LibraryTactics,DangerCrossing,HillAttackTrees}.cs`, same names, ids and AssetIds (blueprints/DESIGN_Behavior_Self_Registration.md §10d); `.btree.json` is what the EDITOR saves. Read those file paths as history. · none.
known-conflict: DESIGN_Map_3D_Mode.md §6m C-4 rejects "a jump in the simulation" — this design keeps that for a short hop (≤ 3 m) and
  SIMULATES a rope or parachute descent (D-8); the ui lane amends §6m when slice 1 lands.
related-designs:
  - ../air-show/DESIGN_Air_Show.md — OWNS the air show: aerobatic figures on a route waypoint, a display team in slots, coloured smoke (proposed, `2026-12-24`)
  - ../naval/DESIGN_Water_And_Boats.md — §10 the same shape on water: the plan on the top commander, the insertion as its first task (R-4428)
  - ../air-attack/DESIGN_Air_Operations.md — §5 OWNS the route a canopy now flies (AB-1); §6a the fixed-wing model the C-130 drop hold extends (AB-7)
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.4c the C-130's hold and rear ramp the stick leaves over (AB-7)
  - docs/OVERVIEW_Rules_And_Demos.md — the INDEX of the rules and demos built across the behaviour designs (rule → what implements it → demo); this design OWNS the rows that cite it
  - docs/designs/weather/DESIGN_Weather_And_Time.md — OWNS the weather: supersedes §7d D-13 (the wind reaches every node on the replicated World Environment); the parachute reads its wind PROFILE
  - docs/designs/motion-models/DESIGN_Motion_Domains.md — owns LocomotionClass, IMotionModel, MotionModelTable and the domain modules; this adds two classes (Rope, Parachute) and two models
  - docs/designs/air-attack/DESIGN_Air_Operations.md — owns the helicopter's route, holds and phases (B1, B8 air assault = SOP rows, §7c a killed aircraft); this adds the Rope / Drop holds and the Roping / Dropping phases
  - docs/DESIGN_Entity_Interactions.md — §7 owns embarkation (Embarkation, EmbarkationSystem, the dismount point); this adds the DOOR exit into a descent
  - docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md — owns the squad drills (SquadDismount, ISquadPlay, BasicSquadSop rows); this adds SquadFastRope, SquadAirborneExit, AssembleAfterDrop
  - docs/DESIGN_Map_3D_Mode.md — owns the 3-D drawing (§6m carriage kinds, §6n weapon drawings); this adds the rope, the canopy and the descent poses
  - docs/DESIGN_Dead_Reckoning.md — owns the replicated transform; the canopy's bank rides its pitch / roll (§9, P3)
  - docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md — OWNS hit-by-part (R-3010: PersonBody / VehicleBody generated from the drawing, PartDamage, HitMarks); §9 here says how a descending man, the canopy and the rope meet it
-->

# Airborne insertion — fast-rope and parachute (and later the ejecting pilot)

🔒 **User, `2026-10-15`:** *"I need them to jump out of the helicopter and fly to a given place on the ground. also the pilot of a malfunctioning
fighter jet … simple movement model for a descending paratrooper so he can navigate and finally hit the landing spot, with spiraling, proper tilts
when turning … maybe we could also add a special forces descending from a hovering helicopter on a rope"* → *"ok write the design but put both
rope and parachuting to slice one"*. ✅ **Approved `2026-10-15` (R-1003):** *"approved. i will need a demo scenario for a squad of paratrooper
jumping out of helicopter and regrouping on the ground … a squad sliding down to building roof using rope from a helicopter then needs to come
and hover above the building and fly away when all men are safely on the roof … and a demo of a catapulting pilot"* (§8).

## 0. INVENTORY — what exists (codebase-memory graph, re-indexed `2026-10-15`, 231 427 nodes; + grep)

| query | total | finding |
|---|---|---|
| `search_graph` Class / Struct / Enum `.*(parachut\|paratroop\|airborne\|eject\|freefall\|rappel\|fastrope\|abseil\|canopy).*` | **0 / 0 / 0** | nothing to reuse or duplicate |
| `search_graph` Class `.*(Parachut\|Eject\|Rope\|Fall).*` | 56 | none relevant: `EjectPassengersExecutor` (unload a vehicle), `ShapeKit.DeathFall` (drawing) |
| `search_graph` `.*(MotionModel\|LocomotionClass).*` | 7 | `IMotionModel`, `MotionModelTable`, `LocomotionClass` — **the seam** (`FDP/Toolkits/Fdp.Toolkits/Motion/IMotionModel.cs`) |
| `trace_path` inbound `MotionModelTable.Model` | 4 | one production caller: `AirMotionSystem.Execute` (the rest tests) |
| design corpus (`docs/` 956 md, `.dev/` 2 939 md), by topic | — | ⛔ **searched, no design or ruling** for paratroopers, parachutes, ejection, CSAR, fast-rope, rappel |
| ⚠ `check_index_coverage` | — | not available through the CLI this session (the MCP server was down) — every absence above is grep-corroborated |

| fact the design rests on | code — how it IS | design basis — how it was MEANT |
|---|---|---|
| the air module picks a model PER BODY per frame from its class | ✅ `AirMotionSystem.cs:31-46` | ✅ Motion Domains MD-C *"a new mover is a new model + a table row"* |
| `Locomotion` is NOT replicated — every node writes it from the type | ✅ `Locomotion.cs:22-31` (`NoScenario`, `LocomotionTkbTranslator` on every node) | ✅ MD-A |
| ⚠ the ground mover would move and ground-clamp a descending man | ✅ `CarKinematicsSystem.cs:80-89` (no air skip), `:465` (clamp) | ✅ MD-G *"each model owns its Z"* ⇒ a gap |
| a dismount stands the man BESIDE the hull at the HULL's height | ✅ `Embarkation.cs:337-353` | ✅ Air Ops §9b *"Disembark has no airborne gate"* |
| a helicopter already HOVERS at an air waypoint with an Unload hold | ✅ `RotorcraftModel.cs:193-217`, `AirRoute.IsStop` | ✅ Air Ops B1 / §4c |
| ⇒ today a hover-unload at 15 m TELEPORTS the squad down (the next ground step clamps) | ✅ the two rows above | ⛔ unintended — §7 B-3 refuses it |
| ⚠ a body whose class is air is an AIR TARGET (SAM ammo, shelter-from-air) | ✅ `AmmoChoice.cs:47-54`, `AirContacts.cs:19`, `ShelterFromAirNodes.cs:153` | ⛔ searched, no ruling ⇒ D-4 |
| no wind exists | ✅ grep `Wind` in `FDP/Toolkits`, `Hrot/Engine`, `Hrot/Subsystems`: none | ⛔ none ⇒ D-6 |
| air assault = squad SOP rows + route holds, no special order | ✅ `SquadSopConditions.CarrierUnloading` (`SquadDismountBehavior.cs:158`) | ✅ Air Ops B8 (R-2015) |
| a killed aircraft's riders die with it | ✅ embarkation I-2c | ✅ Air Ops §7c (R-2021) ⇒ ejection must come BEFORE the kill (slice 2) |

## 1. The diagrams

```mermaid
classDiagram
    direction LR
    class Locomotion { <<existing, per type, not replicated>> Class }
    class LocomotionClass { <<existing enum, grows>> Pedestrian Rotorcraft FixedWing ... Rope Parachute }
    class Descent { <<NEW component, replicated>> Kind Phase Canopy PhaseSince Anchor AnchorIndex Target }
    class Locomotions { <<existing>> Of(e) DomainOf(c) IsAircraft(e) NEW }
    class IMotionModel { <<existing seam>> Autonomous Manual }
    class MotionModelTable { <<existing, grows>> Model(class) }
    class RopeSlideModel { <<NEW>> }
    class ParachuteModel { <<NEW>> }
    class RotorcraftModel { <<existing>> Rope and Drop holds NEW }
    class AirMotionSystem { <<existing>> reads Locomotions.Of }
    class CarKinematicsSystem { <<existing>> Without Descent NEW }
    class Embarkation { <<existing>> ExitIntoDescent NEW }
    class ParachuteDto { <<NEW TKB Gen.Parachute>> }
    class RopeAnchorsDto { <<NEW TKB, on the carrier>> }
    class Wind { <<NEW singleton, scenario>> Vector }
    Descent ..> LocomotionClass : implies
    Locomotions ..> Descent : reads first
    Locomotions ..> Locomotion
    AirMotionSystem ..> Locomotions
    AirMotionSystem ..> MotionModelTable
    MotionModelTable ..> RopeSlideModel
    MotionModelTable ..> ParachuteModel
    RopeSlideModel ..|> IMotionModel
    ParachuteModel ..|> IMotionModel
    ParachuteModel ..> ParachuteDto
    ParachuteModel ..> Wind
    RopeSlideModel ..> RopeAnchorsDto
    Embarkation ..> Descent : adds
    CarKinematicsSystem ..> Descent : skips
```

*Caption:* the **descent component is the one truth** — present ⇒ a descent model moves the body, on every node the same (it replicates; the
type's `Locomotion` does not). Nothing new schedules anything: `AirMotionSystem` already loops the owned air bodies; the ground mover only learns to
skip them, exactly as it skips a carried passenger (`Without<IsEmbarkedTag>`).

```mermaid
graph TD
    subgraph SimHost / editor Muscle - SimHostCoreLogicPack
      GK[GroundKinematicsModule] --> CK[CarKinematicsSystem<br/>skips Descent NEW]
      AM[AirMotionModule] --> AMS[AirMotionSystem<br/>Rotorcraft · FixedWing · Rope NEW · Parachute NEW]
      AMS --> DI[DroneImpactSystem]
      EM[EmbarkationSystem<br/>on the CARRIER's owner] --> EX[Embarkation.ExitIntoDescent NEW]
      LS[DescentLandingSystem NEW<br/>Landed: Descent removed, Pedestrian again]
    end
    subgraph Brain - behaviours
      SOP[BasicSquadSop rows NEW: carrier Roping / Dropping] --> FR[SquadFastRope NEW]
      SOP --> AE[SquadAirborneExit NEW]
      FR --> AS[AssembleAfterDrop NEW]
      AE --> PD[ParachuteDescent NEW<br/>NavigationIntent = landing point]
      PD --> AS
    end
    subgraph Network
      EG[EntityDescent egress / ingress NEW<br/>pattern: EntityWeaponPosture]
    end
    subgraph IG / editor / CGF - drawing
      MAP[EntityBodyLayer3D<br/>canopy, rope, descent poses NEW]
    end
    FR -. DisembarkEntityCommand + exit = Rope .-> EM
    AE -. DisembarkEntityCommand + exit = Jump .-> EM
    EX --> EG
    EG --> MAP
```

*Caption:* who runs it each frame. Both movers live in the SAME PostSimulation pack on the node that owns the soldier's position
(`WithOwned<SimTransform>`), so a descent moves on exactly one node; every other node draws it from the replicated `Descent` + transform. ⚠
the exit runs on the CARRIER's owner (R-224) — the open CE-3059 (the passenger's position written on the wrong node) applies here too.

```mermaid
sequenceDiagram
    participant H as UH-60 (RotorcraftModel)
    participant S as squad (SquadFastRope)
    participant E as EmbarkationSystem
    participant R as RopeSlideModel
    participant G as ground
    H->>H: Rope hold at the waypoint height (12 m): phase Roping
    S->>S: SOP row: carrier Roping, start the drill
    loop each rope, one man at a time
      S->>E: Disembark(man, exit Rope, anchor k)
      E->>R: man at the door anchor, Descent{FastRope, Grip}
      R->>R: Slide 4 m/s under the anchor, Brake near the bottom
      R->>G: Landed on the surface under him (ground or roof)
      S->>S: next man when the one below is 3 m down
    end
    R->>R: Descent removed: Pedestrian again
    S->>S: each lander takes a security spot, AssembleAfterDrop
    H->>H: nobody aboard: hold released, ropes dropped, route goes on
```

```mermaid
sequenceDiagram
    participant H as UH-60 / transport (RotorcraftModel)
    participant S as squad (SquadAirborneExit)
    participant E as EmbarkationSystem
    participant P as ParachuteModel
    participant B as jumper (ParachuteDescent)
    H->>H: Drop hold: fly the DZ leg at jump height and speed, phase Dropping
    S->>S: SOP row: carrier Dropping, the jumpmaster drill
    loop the stick, one per second
      S->>B: your landing point (DZ point + stick offset)
      S->>E: Disembark(man, exit Jump)
      E->>P: man at the door, Descent{StaticLine or FreeFall, Exit}
    end
    P->>P: Exit, FreeFall (MFF), Deploying, Canopy
    B->>P: NavigationIntent = the landing point
    P->>P: guidance: spiral while high, downwind, base, final into the wind
    P->>P: Flare at 4 m, Landing, Landed
    P->>P: Descent removed after the landing time: Pedestrian
    B->>S: landed: AssembleAfterDrop to the rally point
```

```mermaid
stateDiagram-v2
    [*] --> Exit
    Exit --> Grip: rope
    Grip --> Slide
    Slide --> Brake: 3 m above the surface
    Brake --> Landed
    Exit --> FreeFall: free fall
    Exit --> Deploying: static line
    FreeFall --> Deploying: pull height
    Deploying --> Canopy: open
    Canopy --> Flare: 4 m (steerable)
    Canopy --> Landing: 1 m (round)
    Flare --> Landing
    Landing --> Landed
    Slide --> Falling: anchor lost
    Falling --> Landed
    Landed --> [*]: landing time over
```

*Caption:* one phase machine for both kinds, kept in `Descent.Phase` — the animation reads it (D-5). `Falling` is the anchor (the helicopter)
killed mid-rope: gravity, then fall damage (§5.3).

## 2. How the real thing works (public figures, rounded — the TKB defaults)

| | fast-rope | static line, round canopy (T-11 class) | military free fall, ram-air (MC-4 class) |
|---|---|---|---|
| from | hover 10–20 m (UH-60 30–60 ft; ropes 60–90 ft), a rope per door | 250–450 m AGL, helicopter ~ 35 m/s (70 kt) | HALO exit up to 7 600 m with oxygen; HAHO opens high and glides 30+ km |
| exit | both doors at once, one man per rope; the next when the one below is ~3 m down | the stick one per ~1 s, alternate doors | a team, 1–2 s apart |
| descent | slide 3–5 m/s, brake near the bottom | opens in ~4 s / ~60 m; sinks ~5.5 m/s; drifts with the wind | free fall ~55 m/s (belly), pull ~1 100 m AGL; under canopy sink 4–5 m/s, forward 10–13 m/s (glide ~3:1); a banked turn sinks faster (a spiral 10+ m/s) |
| steering | none (the anchor) | slips of ~1–2 m/s | toggles: turn, brake (half brakes slow and flatten) |
| landing | on whatever is below (a roof included) | parachute landing fall (PLF); the stick spreads 50–200 m | downwind → base → final into the wind; flare at ~4 m; stands up within ~10 m |
| after | clear the rope, 360° security, assault; ropes cut; the helicopter leaves or orbits (DoorGunOrbit) | out of the harness (~30–60 s, vulnerable), rally at the assembly point | the same, faster (~10 s) |
| total | 8–10 men in ~10–15 s | a squad over ~10 s of flight | — |

## 3. Decisions — ✅ APPROVED `2026-10-15` (R-1003), as written

| # | decision | lean | rejected — one line each |
|---|---|---|---|
| **D-1** | where the descent lives | a NEW replicated component **`Descent`** (Kind, Phase, Canopy, PhaseSince, Anchor + index, Target); present ⇒ the body's class is `Rope` / `Parachute` through `Locomotions.Of` (read FIRST, before the type's `Locomotion`) | mutate `Locomotion.Class` — it is not replicated, so other nodes would disagree on what he is |
| **D-2** | who moves him | two new classes + models behind the existing seam: **`RopeSlideModel`** (Rope = 8), **`ParachuteModel`** (Parachute = 9), both Air domain, scheduled by the existing `AirMotionSystem` | one descent model with modes — two unrelated parameter sets; a new descent system — duplicates `AirMotionSystem`'s loop |
| **D-3** | the ground mover | `CarKinematicsSystem` gains `.Without<Descent>()` (the `IsEmbarkedTag` precedent) | a domain check inside the mover — the query is the house style and costs nothing |
| **D-4** | can he be shot | **yes by guns, never by SAMs**: a NEW `Locomotions.IsAircraft(e)` = air domain and not a descent class, used by `AmmoChoice` and `AirContacts` (no one shelters from a paratrooper) | air-domain = aircraft — a Stinger would lock a man under a canopy |
| **D-5** | the animation state | `Descent.Phase` (§1 state diagram) is the animation key; the canopy's **bank is the body's roll** in `SimTransform.Rotation` (P3 put pitch / roll on the wire) | a bank field in the descriptor — two homes for one angle |
| **D-6** ⛔ SUPERSEDED `2026-10-16` by [Weather and Time](../weather/DESIGN_Weather_And_Time.md) W-5 (CE-3216): the singleton is retired; the parachute and the release point read `WeatherField.WindAt` (regional, a profile with height; a world with no weather is calm, as here). ~~was:~~ | wind | a scenario-wide constant **`Wind`** singleton (direction, speed; absent = calm), read by the parachute model and the release-point rule | no wind — drops look too clean and "land into the wind" means nothing |
| **D-7** | how the helicopter carries it | two new route holds on an AIR waypoint: **`Rope`** (hover at the waypoint height, phase `Roping`, released when nobody aboard — `Unload`'s rule) and **`Drop`** (fly the DZ leg at the waypoint's height and speed, phase `Dropping`, released when nobody aboard); SOP rows react to the phase (Air Ops B8) | a special air-assault order — B8 rejected it |
| **D-8** | the CE-1084 ruling (C-4: a jump-down is drawn, not simulated) | keep it for a hop ≤ 3 m (landed / low hover); **simulate** a rope or parachute descent; an `Unload` hover above 3 m is REFUSED (warned) — no more teleport | simulate every dismount — a 1 m step needs no model |
| **D-9** | slicing | **slice 1 = fast-rope AND parachute** (user); slice 2 = the ejecting pilot + evade; slice 3 = rappel, rope extraction (SPIES), fixed-wing transport drops | — |
| **D-10** *(user, `2026-12-22`, CE-12043)* | the PARATROOPER's canopy | 🔒 *"do they use the ram air canopy? I would like to develop some steering behavior for paratroopers with a steerable parachute, so I think this is a good default, and only the ejected pilot really needs his own round parachute, because pilot seat is not steerable anyway"* ⇒ **`Infantry_Paratrooper` = `RamAir`** (he jumps free-fall, `DescentKind.FreeFall`); SF operator unchanged (ram-air), Pilot unchanged (round). ⛔ SUPERSEDES the "T-11 class round" paratrooper of §4 / §7a B-5 and the round stick of `ua-airborne-drop`; steering behaviour is the behaviors lane's next step. 📄 [unreal-ig's note](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Paratrooper_RamAir_Default.md) | keep round by default — the user wants steerable jumpers |

## 4. TKB

| descriptor | on | fields (defaults from §2) |
|---|---|---|
| **`Gen.Parachute`** (`ParachuteDto`) | a jumper type (Paratrooper, SF operator, slice 2 Pilot) | `Canopy` (Round · RamAir), `SinkMps`, `ForwardMps`, `TurnRateDeg`, `MaxBankDeg`, `BrakeSinkFactor`, `FlareHeightM`, `OpenSeconds`, `PullHeightM` (free fall), `LandingSeconds` (harness off) |
| **`RopeAnchors`** on `Gen.Carrier` | a helicopter type (UH-60: one per door; CH-47 later: the ramp) | anchor places (x, y, z), `RopeLengthM`, `SlideMps`, `BrakeHeightM`; each seat → its anchor |
| new types | — | **Paratrooper** (⭐ ram-air, D-10, rifle; ⛔ SUPERSEDED: round canopy), **SF operator** (ram-air, fast-rope trained, carbine), later **Pilot** (slice 2) |

## 5. The descent models (Muscle, pure arithmetic beside the seam)

### 5.1 `RopeSlideModel`
Each frame: the anchor's WORLD point (the helicopter's transform × the anchor place) gives x, y; z falls at `SlideMps` (eased in over 0.3 s),
slowing to 1 m/s below `BrakeHeightM` *(⚠ as-built §7a: a RAMP from the slide speed down to 1 m/s at the surface — a flat 1 m/s over 3 m alone
takes 3 s and misses B-2's "12 m in ~3.5 s")*; the surface under the anchor (`IWorldQuery.SurfaceZ` — the ground or a roof) ends it ⇒ `Landed`. The
anchor dead or out of the hold ⇒ `Falling` (§5.3). Yaw = facing the helicopter's side.

### 5.2 `ParachuteModel`
State: heading ψ, bank φ, forward speed V, sink w (all from the body's transform + velocity and `Descent`). Inputs from the guidance: turn
u ∈ [−1, 1], brake b ∈ [0, 1].

| quantity | rule |
|---|---|
| turn rate | ψ̇ = u · `TurnRateDeg` |
| bank (the tilt) | φ → atan(V · ψ̇ / g), lagged 0.5 s, clamped `MaxBankDeg` |
| forward | V = `ForwardMps` · (1 − 0.6 b) (round: ≈ 0, slips only) |
| sink | w = `SinkMps` / cos φ^1.5 · (1 − 0.5 b) — a banked turn sinks faster (the spiral) and brakes flatten it |
| flare | below `FlareHeightM`: b → 1 over 1 s ⇒ w ≈ 1 m/s, V small |
| drift | position += (V along ψ + `Wind`) · dt; z −= w · dt |
| free fall | before the pull: w → 55 m/s (drag), V tracking ≤ 15 m/s toward the target |

**Guidance (ram-air), each frame toward the landing point P (the `NavigationIntent` target):**
1. **too high** (height above the pattern entry 300 m > what a straight glide to P burns) ⇒ **spiral** over P: hold a circle of ~60 m at
   u = ±0.7 — the bank and the faster sink come from §5.2;
2. **pattern** (≤ 300 m): downwind leg beside P, base, then **final into the wind** aimed at P with the glide ratio (V − wind) / w, brakes as
   the trim (too high ⇒ brakes, too low ⇒ none);
3. **flare** at `FlareHeightM` ⇒ landed. **Round canopy:** face into the wind and slip toward P; it lands where the drift takes it (so the
   release point, §6, is the real aim).

### 5.3 Landing and falls
`Landed` holds `LandingSeconds` (the PLF / harness — he cannot move or fire), then `Descent` is removed and he is a Pedestrian at that spot.
A `Falling` man (the anchor lost, a canopy that never opened — not modelled in slice 1) hits at his speed: > 10 m/s kills, 6–10 m/s
incapacitates (the existing injury path).

## 6. Behaviours (Brain)

| behaviour / drill | does | reuses |
|---|---|---|
| route `Rope` / `Drop` holds (D-7) | the helicopter hovers / flies the DZ leg and reports `Roping` / `Dropping` | `RotorcraftModel` holds, `AirHolds` release rules |
| SOP rows | carrier `Roping` ⇒ `SquadFastRope`; carrier `Dropping` ⇒ `SquadAirborneExit` | `BasicSquadSop`, `SquadSopConditions` (as `CarrierUnloading`) |
| **`SquadFastRope`** (ISquadPlay) | alternate the ropes; the next man when the one below is 3 m down; each lander to a security spot round the rope point (360°) | `SquadManeuverRunner`, `SquadDismount`'s positions |
| **`SquadAirborneExit`** (ISquadPlay — the jumpmaster) | the stick in seat order, one per second, alternating doors; each man's landing point = the order's DZ point + his offset along the track (a line for a stick, a cluster for a free-fall team) | the same runner |
| **release point** (pure helper) | where along the DZ leg to start the stick: upwind of P by the drift during descent (round: w, height, `Wind`; ram-air: within glide reach) | `Wind` (D-6) |
| **`ParachuteDescent`** (individual) | writes the landing point as his `NavigationIntent`; nothing else — the model steers | `NavigationIntent` (Autonomous) |
| **`AssembleAfterDrop`** (squad) | rally at the assembly point (the order's, else the DZ centre); the leader counts heads; the squad resumes its mission | group machinery (orders, formation) |

⚠ The table above is the approved sketch (R-1003). §6.1–§6.6 below is the design detail (H-1, H-3 — behaviors, `2026-10-16`) and wins where
they differ: ⛔ the `ParachuteDescent` row is SUPERSEDED by D-18 (the landing point rides the exit decision).

### 6.0 INVENTORY (codebase-memory CLI, re-indexed `2026-10-16`; + grep)

| query | total | what it found that this design builds on |
|---|---|---|
| `search_graph name_pattern=.*Descent.*` | 65 | `Descent` (+ `Target`, replicated by `EntityDescent` — `TargetX/Y/Z`), `DescentRules` (`DoorPoint`, `HighestSurface`, `TryAnchor`), `Descents.Start`, `DescentLandingSystem`, `ReleasePoint` (in `DescentModels.cs`) |
| `.*AirHold.*` | 3 | `AirHolds` — `CarrierOf`, `AnyOnRopes`, `ShouldRelease` (the Rope hold waits for the last man `Landed`) |
| `.*Dismount.*` | 33 | `SquadDismountPlay : ISquadPlay`, `SquadDismountManeuver` (kind 10), `SquadManeuverRunner.Dismount`, `SquadSopConditions.CarrierUnloading` |
| `.*Eject.*` | 69 | `BehaviorConstants.ActionIdEject` (11), `EjectionDto`, the report's `EjectExecutor`; `ActionIdEjectPassengers` (unrelated) |
| `.*Parachut.*` | 13 | `ParachuteModel` (`Of`, `Defaults`), `ParachuteDto`, `LocomotionClass.Parachute`, `NedTkbBuilder.WithParachute` |
| `^NavigationIntent$`, `^LocomotionMoveTo$`, `^DisembarkExecutor$`, `^DisembarkNodeParams$` | 2 / 1 / 1 / 1 | the move path a jumper's landing point might have taken (D-18 rejects it), and the exit path it takes instead |
| grep `Descent` in `Fdp.Toolkits/Navigation/` | **0** | ⛔ no ground-navigation system skips a descent — `NavigationIntentBridgeSystem` registers any `PathToPoint` with the infantry crowd (D-18) |
| grep `DefaultBehaviorHash =` / `DefaultSop =` in production | **0 / 0** | ⚠ a SPAWNED unit's first behaviour from its type is plumbed (`BehaviorTkbTranslator`) but used by no type yet (D-23) |
| `ManeuverKind = ` in `Squad/Maneuvers` | 14 | kinds 1…14 taken ⇒ the new drills take **15, 16, 17** |

### 6.1 Classes

```mermaid
classDiagram
    direction LR
    class SquadManeuverRunner { <<existing>> Tick Issue Dismount(order) CHANGED }
    class ISquadPlay { <<existing seam>> Start Update Outcome OrderFor }
    class MemberOrder { <<existing>> Kind Point +Exit +AnchorIndex NEW }
    class MemberOrderKind { <<existing>> Hold..FireAtPoint=7 +Stay=8 NEW }
    class SquadFastRopePlay { <<NEW kind 15>> Roping, Securing }
    class SquadAirborneExitPlay { <<NEW kind 16, the jumpmaster>> Jumping, Assembling }
    class AssembleAfterDropPlay { <<NEW kind 17>> Assembling }
    class AirborneDrill { <<NEW static>> RopeCount NextOnRope Leg StickPoints RingSpot Landed }
    class SquadSopConditions { <<existing>> CarrierUnloading +CarrierRoping +CarrierDropping NEW }
    class BasicSquadSop { <<existing asset>> +2 rows NEW }
    class DisembarkBehavior { <<existing>> Params NoParams to DisembarkParamsJsonDto CHANGED }
    class DisembarkNodeParams { <<existing>> Started +Exit +AnchorIndex +Landing NEW }
    class DisembarkParams { <<NEW Toolkits, the channel's params>> Exit AnchorIndex Landing }
    class DisembarkExecutor { <<existing>> reads DisembarkParams CHANGED }
    class DisembarkEntityCommand { <<existing>> Exit AnchorIndex +Target NEW }
    class StartDescentCommand { <<existing>> Exit AnchorIndex +Target NEW }
    class Embarkation { <<existing>> Disembark(+target) ExitIntoDescent(+target) }
    class Descents { <<existing>> Start(+target) writes Descent.Target }
    class ReleasePoint { <<existing>> For(point, height, chute, wind, v) }
    class AirHolds { <<existing>> CarrierOf AnyOnRopes }
    class EjectBehavior { <<NEW library, aircraft>> Eject node, action 11 }
    class EvadeAndSignalBehavior { <<NEW library, person>> wait Descent gone, away, cover, prone, hold }
    SquadFastRopePlay ..|> ISquadPlay
    SquadAirborneExitPlay ..|> ISquadPlay
    AssembleAfterDropPlay ..|> ISquadPlay
    SquadFastRopePlay ..> AirborneDrill
    SquadAirborneExitPlay ..> AirborneDrill
    AssembleAfterDropPlay ..> AirborneDrill
    AirborneDrill ..> ReleasePoint
    AirborneDrill ..> AirHolds
    SquadManeuverRunner ..> MemberOrder
    SquadManeuverRunner ..> DisembarkBehavior : Disembark with exit, anchor, landing
    DisembarkBehavior ..> DisembarkNodeParams
    DisembarkNodeParams ..> DisembarkParams : written into channel.Params
    DisembarkExecutor ..> DisembarkParams : reads
    DisembarkExecutor ..> DisembarkEntityCommand : raises
    DisembarkEntityCommand ..> Embarkation : the carrier's owner applies
    Embarkation ..> StartDescentCommand : another node owns his position
    Embarkation ..> Descents
    Descents ..> Descent : Target = the landing point
    BasicSquadSop ..> SquadSopConditions
```

*Caption:* what the picture shows that the §6 table hid — the jumper's landing point has **one writer, set once, at the jumpmaster's
decision**, and it rides the SAME path the exit kind already rides (order → `Disembark` → channel params → command → `Descents.Start`), so
the Muscle that owns his position writes `Descent.Target`. Every NEW field is APPENDED (R-169). No new system: three plays over the
existing runner and one helper class.

### 6.2 Who runs it each frame

```mermaid
graph TD
    subgraph Brain - the squad leader's node
      SOP[BasicSquadSop rows NEW<br/>CarrierRoping / CarrierDropping] -->|React, Contact| FR[SquadFastRope]
      SOP -->|React, Contact| AE[SquadAirborneExit]
      FR --> RUN[SquadManeuverRunner.Tick<br/>BrainTickSystem]
      AE --> RUN
      AS[AssembleAfterDrop<br/>a mission task] --> RUN
      RUN -->|Disembark exit + anchor + landing| MAN[the man's Disembark<br/>DisembarkExecutor]
      RUN -->|Watch at his spot| CP[the man's CombatPosture]
    end
    subgraph Brain - the carrier's node
      CNode[CgfNodes route node] --> AH[AirHolds.ShouldRelease<br/>existing]
    end
    subgraph Muscle - the carrier's owner and the man's
      MAN -.DisembarkEntityCommand + Target.-> ES[EmbarkationSystem]
      ES --> DS[Descents.Start<br/>Descent.Target]
      DS --> AMS[AirMotionSystem<br/>RopeSlide / Parachute]
    end
    subgraph Brain - the pilot's node
      EJ[Eject, a mission task on the jet] -->|action 11| EX[EjectExecutor existing]
      EV[EvadeAndSignal<br/>the pilot type's default] --> MV[LocomotionMoveTo / EQS]
    end
```

*Caption:* every drill is ticked by the existing `BrainTickSystem` through `SquadManeuverRunner.Tick` — no new system; the only
cross-node edge is the existing interaction transport. ⚠ The pilot is SPAWNED, so nothing scenario-authored gives him a behaviour — his
TYPE must (D-23).

### 6.3 The fast rope

```mermaid
sequenceDiagram
    participant H as UH-60 (Rope hold)
    participant L as squad leader (SquadFastRope)
    participant M as man k (Disembark)
    participant E as EmbarkationSystem / RopeSlideModel
    H->>H: phase Roping (12 m above the roof)
    L->>L: SOP row CarrierRoping: React SquadFastRope
    loop every tick (Update)
      L->>L: per rope r: is its last man 3 m down, Landed or gone? then the next aboard man on r
      L->>M: Disembark(exit RopeDown, anchor r)  [re-issue]
      M->>E: DisembarkEntityCommand(RopeDown, r)
      E->>E: Descent FastRope: Exit, Grip, Slide, Brake, Landed, removed after 1 s
      L->>L: a man whose Descent is gone: Watch at his RingSpot on the roof  [re-issue]
    end
    L->>L: nobody aboard, nobody on a rope, everyone at his spot: Success, the task resumes
    H->>H: AirHolds.ShouldRelease: nobody aboard nor on a rope: the hold ends
```

### 6.4 The stick

```mermaid
sequenceDiagram
    participant H as UH-60 (Drop leg)
    participant J as jumpmaster (SquadAirborneExit)
    participant M as man i (Disembark)
    participant P as ParachuteModel (his Muscle)
    H->>H: past the Drop waypoint W0: phase Dropping, toward W1
    J->>J: first tick: the leg W0 to W1 at the carrier's speed v, P_i = W0 + track (s0 + i v 1 s), s0 puts R_0 on the leg
    loop Jumping
      J->>J: the carrier past R_i = ReleasePoint.For(P_i) and 1 s since the last man
      J->>M: Disembark(exit JumpOut, door i mod 2, landing P_i)
      M->>P: Descent{StaticLine or FreeFall, Target P_i}
    end
    J->>J: nobody aboard: phase Assembling
    loop Assembling
      P->>P: canopy, slips / glides to P_i, Landed, harness off, Descent removed
      J->>M: a man whose Descent is gone: Watch at his RingSpot round the rally point
    end
    J->>J: everyone within 5 m of his spot (or 300 s): Success
```

### 6.5 Decisions (behaviors, `2026-10-16`)

| # | decision | lean (built) | rejected — one line each |
|---|---|---|---|
| **D-18** | how a jumper's landing point reaches his parachute | **on the exit decision**: `MemberOrder.Point` → `DisembarkParamsJsonDto.Landing` → `DisembarkParams` → `DisembarkEntityCommand.Target` → `StartDescentCommand.Target` → `Descents.Start` writes `Descent.Target` (replicated) | `ParachuteDescent` writing `NavigationIntent` — a `PathToPoint` on a man in the air is registered with the infantry crowd (`NavigationIntentBridgeSystem`, no Descent filter, §6.0) · the Brain writing `Descent.Target` — it is Muscle state (B-4) |
| **D-19** | pacing (the next man on a rope; one jumper per second) | the play's PARAMS hold per-member state (`fixed` arrays — the `BatteryFireParams` precedent); `Update` sets `Reissue` when a man's turn comes or he lands; a man waiting aboard or coming down gets **`MemberOrderKind.Stay`** (nothing is published — he keeps what he does) | a CombatPosture for a man aboard / on a rope — it would pull him out of his ride and is meaningless in the air · one Disembark to every man at once (SquadDismount) — no pacing |
| **D-20** | the security ring on a roof | `AirborneDrill.RingSpot(centre, k, n)`: radius 5 m, shrunk to 3 m then 1.5 m until `HighestSurface` at the spot AND at the midpoint is the centre's surface ± 0.5 m (a man is never sent off the ledge — CE-3145); a spot that never fits is the centre | the dismount column (`DismountPoint`) — beside a hull, not on a roof · an EQS query — one per man, slower, and the roof test is the whole requirement |
| **D-21** | where the stick lands | the DZ is the Drop LEG as B-3 built it (the Drop waypoint W0 to the next waypoint W1; no W1 ⇒ the carrier's heading): landing points one second of flight apart along it, the first placed so its release point is already on the leg; a free-fall team (ram-air) lands in a 5 m ring round the leg's first point instead | an authored DZ point on the order — the SOP's React row carries no params, and the route already says where the leg is |
| **D-22** | `AssembleAfterDrop` | the LAST PHASE of both drills (one helper, `RingSpot` round the rally point = the stick's middle landing point / the rope point) AND a standalone squad behaviour (kind 17, a mission task: the rally point as its param) | a third SOP row — "landed and not yet assembled" has no squad edge to key on |
| **D-23** | how the spawned pilot gets `EvadeAndSignal` | the pilot TYPE (206)'s behaviour profile names it — whichever of `DefaultSop` / `DefaultBehaviorHash` the ingress honours on a SPAWNED entity (⛔ unmeasured — both are plumbed, neither is used yet; measured at build) | an SOP row in the infantry `BasicSop` — every soldier would carry a pilot's drill |
| **D-24** | `Eject` | a library behaviour for an AIRCRAFT: one node starting interaction action 11 (`EjectExecutor`) and forwarding its answer; the timer is the mission's (`TimerElapsed` on the task) | the node raising `EjectRequestEvent` itself — the executor already does, on the Brain (backend D-14) |
| **D-25** | `EvadeAndSignal` | waits while he has a `Descent` (and the harness time); then a point 120 m from the nearest REMEMBERED live enemy (straight away from him; none ⇒ where he is) through the plain move, then `FindSafeRetreatPoint` (existing, hidden from every known threat) round it, then prone and hold (Running for ever). The beacon / rescue stays Air Ops §4c / §9 | a new EQS template — the existing retreat template already hides from every known threat |

### 6.6 The rails (★ = the handoff's acceptance)

| rail | proves |
|---|---|
| ★ `SquadFastRope`: 8 men, 2 ropes — never two on one rope closer than 3 m, all Landed ≤ 15 s, each at a distinct ring spot ON the roof | H-1 rope |
| `RingSpot` on a 10 × 10 m roof never lands off it; on open ground it is the 5 m ring | D-20 |
| ★ `SquadAirborneExit`: a stick of 8 from 400 m — one per second, alternate doors, each `Descent.Target` = his point along the leg, then assembled | H-1 stick |
| the exit plumbing: `Disembark{JumpOut, door 1, landing P}` ⇒ `DisembarkEntityCommand.Target = P` ⇒ `Descent.Target = P` (one node and across the transport's codecs) | D-18 |
| `CarrierRoping` / `CarrierDropping` true only for a member aboard a carrier in that phase | the SOP rows |
| ★ `EvadeAndSignal`: the landed pilot ends ≥ 100 m from the nearest known enemy, prone, still Running | H-3 |
| `Eject` starts action 11 once and answers Success when the executor does | H-3 |

### 6.7 As-built — H-1, H-3 (`2026-10-16`, behaviors) — wins over §6.1–§6.6 where they differ

| built | where | ★ rail (red-proved by a mutant) |
|---|---|---|
| the exit plumbing (D-18): `MemberOrder.Exit/AnchorIndex`, `DisembarkParamsJsonDto` (the library `Disembark` now takes it — `{}` still steps out), `DisembarkNodeParams` → `DisembarkParams` (channel) → `DisembarkEntityCommand.Target` → `StartDescentCommand.Target` → `Descents.Start` → `Descent.Target`; both interaction payloads APPEND `TargetX/Y/Z` | `EmbarkNodes`, `DisembarkExecutor`, `Embarkation`, `DescentModels`, `InteractionTransport` | `EmbarkNodesTests.CE1118_Disembark_*` (the executor dropping the exit ⇒ red) · `InteractionTransportTests.B4_*` · `EmbarkationTests.B4_AJumper_*` |
| `MemberOrderKind.Stay = 8` — nothing published (D-19) | `SquadManeuverRunner` | through the drills' rails |
| `SquadFastRopePlay` (kind 15), `SquadAirborneExitPlay` (16), `AssembleAfterDropPlay` (17) + `AirborneDrill` (`RopeClear`, `RingSpot`, `DropLeg`, `RopeCount`) | `AirborneDrillBehaviors.cs`, `Squad/Maneuvers/AirborneManeuvers.cs` | `SquadManeuverTests.CE1118_*` (5): the rope pace (the aboard check and the 3 m gap each ⇒ red), the stick at its release points (⇒ red), the roof ring, assembly, the two SOP rows (⇒ red) |
| the SOP rows `CarrierRoping` ⇒ `SquadFastRope`, `CarrierDropping` ⇒ `SquadAirborneExit` (Contact, above the ride row) | `BasicSquadSop.btree.json`, `SquadSopConditions` | `CE1118_BasicSquadSop_ARopeHoldFastRopes_ADropLegJumps` |
| `Eject` (one node, action 11) and `EvadeAndSignal` (wait for the ground → `GetAway` → the existing `FallBack` → the existing `HoldProne`) | `EjectAndEvadeBehaviors.cs` | `EmbarkNodesTests.CE1118_Eject_*`, `CE1118_EvadeAndSignal_*` (away toward the enemy ⇒ red) |
| ⭐ **D-23 as measured**: the pilot type 206 gets `DefaultSop = "PilotSop"` (a new library SOP: on the ground ⇒ React `EvadeAndSignal`) — `BehaviorTkbTranslator` starts a type's `DefaultSop` by NAME; `DefaultBehaviorHash` needs a registry hash a TKB cannot know | `PilotSop.btree.json`, `NedTkbBuilder.WithBehavior(defaultSop)`, `NedTkbCatalog` (Pilot) | goldens: corpus 35 → 36, purely additive |
| ⭐ **found and fixed (CE-2207)**: a stop's release counted the CREW — the doors-off UH-60's two door gunners (seats 8–11) held every Unload / Drop / Rope stop for ever; `AirHolds.AnyLiveAboard` now counts `SeatRole.Passenger` seats only | `AirHolds.cs` | `B3_TheHelicoptersBrain_*` (every passenger counted ⇒ red) |

| deviation from §6.1–§6.6, and why | |
|---|---|
| `ParachuteDescent` is not a behaviour — D-18 left it nothing to do (the point is set at the exit) | §6 table row superseded |
| the jumpmaster's 1 s gap is a FLOOR (0.8 × the interval), the release points set the pace — they are one interval of flight apart by construction; a strict 1 s gap drifted the stick one tick later per man | `SquadAirborneExitBehavior.MinGapShare` |
| the plays keep ONE shell phase (+ Aborted); "jumping → assembling" is the per-member state in the play's params, not a shell phase | the phase table adds nothing the per-member state does not say |
| `DisembarkParamsJsonDto.Exit` is a byte (0 / 1 / 2), not a named enum — ⚠ R-2005 asks for enums by name in JSON; a follow-up if it is authored by hand | — |
| ~~⚠ not yet measured live: a man WALKING on a roof~~ ✅ measured `2026-10-16` — see the live table below | §8 |

| ⭐ live, `--mode all` (`scripts/utility-demo-check.py <demo> --launch`) | result | what the run had to fix first |
|---|---|---|
| **`ua-fast-rope-roof`** | ✅ **PASS** — 8 down two ropes in **7.6 s**, 8 ring spots ON the 12 m roof (radius ≈ 5 m, none on the ground, none within 1 m), the UH-60 left at 31.3 s after the last landing at 25.8 s | ① a scenario route entity needs `TkbIdentity 8802` AND a `SimTransform` — without the transform `MapRouteEgressTranslator` never publishes its `RoutePlan`, so SimHost had no route and the helicopter sat in `AwaitingPath` (**CE-2209** — ✅ fixed `2026-10-16`, backend: the translator never read the transform; the filter is gone, a route needs only `TkbIdentity 8802` + its `RoutePlan`) · ② ⭐⭐ **CE-2208**: the Brain's hold release (a `Flags` bit on the same command) never crossed the wire — `NavigationIntentEgressTranslator` keyed on `IntentId` alone, so EVERY Unload / Pickup / Rope / Drop release was dead on a split cluster; fixed (fingerprint `(IntentId, Flags)`) |
| **`ua-airborne-drop`** | ✅ **PASS** — a stick of 8 from 400 m at 35 m/s, one man at a time (exit gaps 0.78–0.85 s: the `MinGapShare` floor of 0.8 × the 1 s interval paces it — the release points come up no slower), every man down 7.8–10.5 m from his planned point, the squad assembled within 13 m of the stick's middle after 56 s of walking, the UH-60 flew on empty | the checker only: a man's exit time is his descent's `PhaseSince` (a ~2 s poll could not resolve the stick), and the walk is WAITED for — a round canopy holds a man 40 s on the ground (`LandingSeconds`, out of the harness) before the stick's ends walk ~140 m at 3 m/s |
| **`ua-eject`** | ⛔ **BLOCKED on CE-2210 (backend)** — the A-10 follows its mission route (FollowRoute task → `TimerElapsed 40` → `Eject`), ejects at sim 40 s, one Pilot (206) spawns and the jet goes down (health 0). ⛔ The pilot never flies: on CGF he keeps `Descent{Ejection, Exit}` at z ≈ 0; SimHost (which moves him after the `DeferredTakeOwnership` grant) has no `Descent` at all ⇒ no canopy, and `PilotSop` never sees him on the ground | the scenario's route entity needed the same `TkbIdentity` + `SimTransform` as the others (CE-2209) |
| ⭐ walking on a roof | ✅ the ring spots are reached and held at roof height (z = 12) — pedestrian navigation holds the roof | — |
| the seat presets beside a scenario's own passengers | ✅ the UH-60's StartWith crew (2 × Rifleman + 2 × M134, seats 8–11) and the scenario's 8 riders (seats 0–7) coexist; only the riders count for the hold (CE-2207) | — |

## 7. Slices

### Slice 1 — fast-rope AND parachute (user: both at once)

| # | lane | item | acceptance |
|---|---|---|---|
| **B-1** | backend | `Descent` component + `EntityDescent` descriptor (egress / ingress, the `EntityWeaponPosture` pattern) + `Locomotions.Of` reads it first | ★ a man with `Descent{Parachute}` reports class Parachute on every node |
| **B-2** | backend | `LocomotionClass.Rope / Parachute`, `RopeSlideModel`, `ParachuteModel` (§5), `MotionModelTable` rows; `CarKinematicsSystem.Without<Descent>` | ★ rope: 12 m in ~3.5 s, x,y under the anchor; ★ ram-air from 1 000 m lands within 10 m of P in calm and in 5 m/s wind; ★ round lands within its drift; ★ bank = atan(V ψ̇ / g) ± 2°; ★ a spiral sinks faster than a straight glide |
| **B-3** | backend | `RouteHold.Rope / Drop`, `NavigationPhase.Roping / Dropping` in `RotorcraftModel`; an `Unload` hover above 3 m refused (warned). ⭐ **A `Rope` hold's height is above the HIGHEST SURFACE under the waypoint** (a roof — `IWorldQuery.SurfacesAt`), not the ground (`AirRoute.cs:229` measures `HeightAgl` from the ground: over a 12 m building a 12 m hover is AT the roof); refused when that height exceeds the rope. ⭐ **It is released when nobody is aboard AND nobody is on its ropes** (no live `Descent` anchored to it short of `Landed`) — `Unload`'s rule alone would fly off with men hanging (they leave the passenger list at the door) | ★ the UH-60 hovers 12 m above a roof; ★ it leaves only after the last man is `Landed`; ★ a Rope hold over a 30 m-high hover on a 20 m rope is refused |
| **B-4** | backend | `Embarkation.ExitIntoDescent(passenger, exit kind, anchor)`: leave at the DOOR (seat place / anchor) at its height, add `Descent{Exit}` — via `DisembarkEntityCommand`'s new exit field | ★ a roped man starts at the door, not beside the hull |
| **B-5** | backend | TKB: `Gen.Parachute`, `RopeAnchors` (UH-60 404 + 400), types Paratrooper, SF operator; `Wind` singleton (scenario) | the catalogue suites; ★ the release-point helper's rail |
| **B-6** | backend | `Locomotions.IsAircraft` used by `AmmoChoice` / `AirContacts` (D-4); fall damage (§5.3) | ★ a Stinger never selects a parachutist; a rifle does |
| **H-1** | behaviors | SOP rows + `SquadFastRope`, `SquadAirborneExit` (jumpmaster), `ParachuteDescent`, `AssembleAfterDrop`, the release point | ★ 8 men down two ropes in ≤ 15 s and in a 360° ring; ★ a stick of 8 from 400 m lands along the DZ and assembles |
| **H-2** | behaviors | demo `ua-airborne`: ① SF fast-rope onto a rooftop, the helicopter then orbits ② a static-line stick onto a DZ ③ a free-fall team spirals down onto a point | live, PASS per vignette |
| **U-1** | ui | the 3-D drawing: the rope from the anchor to the surface (dropped after the hold); round and ram-air canopies with lines, banked with the body; poses per phase (exit tuck, free-fall arch, under canopy hands on toggles, flare, PLF roll, rope slide); amend §6m C-4 (D-8) | frame rails + screenshots per phase ✅ **BUILT `2026-10-16` (ui)** — [Map 3D §6w](../../DESIGN_Map_3D_Mode.md): `DescentDraw` + seven `BlockFigure` descent poses, canopies in the body frame, ropes from `DescentRules.TryAnchor`, cut ropes; C-4 amended |

### 7a. As-built — B-1…B-4 (`2026-10-16`, backend)

```mermaid
classDiagram
    direction LR
    class Descent { <<component 392, Muscle group, dtDescent 137>> Kind Phase Canopy AnchorIndex PhaseSince Anchor Target Class }
    class Wind { <<singleton 393>> Velocity Of(world) }
    class DescentRules { <<static>> SurfaceBelow HighestSurface TryAnchor DoorPoint RopeLength Fall DefaultRopeLengthM 18 }
    class Descents { <<static NEW>> Start(world, man, carrier, exit, anchorIndex) }
    class RopeSlideModel { SlideMps 5 BrakeHeightM 3 brake ramp }
    class ParachuteModel { Defaults(canopy) Of(world, jumper, canopy) Guide() }
    class DescentLandingSystem { <<PostSimulation, AirMotionModule>> }
    class AirMotionSystem { AirborneHolds() StepDownMaxM 3 DefaultRopeHoverM 12 }
    class RotorcraftModel { Rope hold / Drop leg }
    class AirPath { Dropping NEW }
    class AirHolds { <<behaviors lane>> ShouldRelease AnyOnRopes NEW }
    class Embarkation { Disembark(exit, anchorIndex) ExitIntoDescent() NEW }
    class EmbarkationSystem { applies StartDescentCommand on the POSITION owner }
    class DisembarkEntityCommand { +Exit +AnchorIndex appended }
    class StartDescentCommand { <<event 3204 NEW>> Passenger Anchor Exit AnchorIndex IsRemote }
    class InteractionCodecs { StartDescent = kind 8 NEW }
    Embarkation ..> Descents : owns his position
    Embarkation ..> StartDescentCommand : else publishes
    InteractionCodecs ..> StartDescentCommand : carries to the position owner
    EmbarkationSystem ..> Descents
    Descents ..> Descent : adds
    AirMotionSystem ..> RopeSlideModel
    AirMotionSystem ..> ParachuteModel
    ParachuteModel ..> Wind
    RotorcraftModel ..> AirPath
    AirHolds ..> Descent : reads the ropes
```

*Caption:* what the picture shows that §1 did not — the **second interaction** (`StartDescentCommand`) that closes CE-3059 for a descent: the
carrier's owner decides the exit, but only the man's POSITION owner may add the `Descent` (a Muscle-group component whose egress is gated
on that ownership).

```mermaid
sequenceDiagram
    participant B as Brain node (the carrier's dtPassengerBuffer)
    participant T as interaction transport
    participant M as Muscle node (the man's dtWorldPos)
    B->>B: EmbarkationSystem: Disembark(man, heli, exit RopeDown, anchor k)
    B->>B: out of the list, Leave(door point) (a no-op write here)
    alt this node owns his position (one node, the editor)
      B->>B: Descents.Start: Descent{FastRope, Exit, Anchor heli}
    else another node owns it
      B->>T: StartDescentCommand (target = the man, actor = the heli)
      T->>M: StartDescentCommand, IsRemote
      M->>M: EmbarkationSystem: OwnsPosition ⇒ Descents.Start
    end
    M->>M: AirMotionSystem: RopeSlideModel snaps him to the anchor (Exit), Grip, Slide, Brake, Landed
    M->>B: EntityDescent (dtDescent) + the transform: every node sees a Rope body
```

*Caption:* the message that crosses is the DECISION, not a position — the Muscle re-derives the door point from the same carrier and anchor
index, so there is one rule for where the door is (`DescentRules.DoorPoint`) and no second copy of the column rule CE-3059 warned against.

| deviation from §1 / §5 / §7, and why | where |
|---|---|
| ⭐ **CE-3059 resolved for a descent** by a new interaction kind `StartDescent = 8` (`StartDescentCommand`, event 3204, payload `{Exit, AnchorIndex}`) applied by the man's POSITION owner; one node applies it at once. ⚠ The plain step-out dismount is unchanged — CE-3059 stays open for it | `Embarkation.ExitIntoDescent`, `InteractionCodecs.StartDescent` |
| ⭐ an Unload **or Pickup** hover > 3 m above the ground is refused as a hover and **lands** instead (warned) — Pickup added: boarding a 30 m hover is the same teleport upwards | `AirMotionSystem.AirborneHolds` |
| ⭐ a Rope waypoint's `HeightAgl` counts above the ROOF (the highest surface); unstated ⇒ **12 m**; the rope unstated on the type ⇒ **18 m** (60 ft); refused ⇒ flown through (hold dropped, warned) | same; `DescentRules.RopeLength` |
| ⭐ a Drop waypoint is **flown through** at speed (not a stop); `Dropping` runs until the Brain releases it or the next REAL stop; a route ending on its DZ hovers there still `Dropping` | `RotorcraftModel.FollowRoute`, `AirRoute.IsFlownThrough`, `AirPath.Dropping` |
| the rope: `SlideMps` **5** (§2: 3–5) and a brake **ramp** (§5.1 above) — 12 m in ~3.5 s | `RopeSlideModel` |
| `Wind` needed a component id (**393**) — a singleton lookup on an id-less type THROWS, so every parachute frame would have crashed | `GlobalComponentIds.Wind` |
| IDL forbids two enumerators of one name in a module (case-insensitive): `DescentPhase.FreeFalling`, `CanopyKind.NoCanopy`, `ExitKind.StepOut / RopeDown / JumpOut` | `Descent.cs` |
| a jump is a free fall under a ram-air canopy, a static line under a round one — by the man's `Gen.Parachute` (none ⇒ round) | `Descents.Start` |
| ★ (ui steer) a man with a `Descent` is still `IsPerson` — it keys on `VehicleParams`, never on `Locomotions.Of` — and a round through his torso under a canopy hits Torso | `RaycastSolverSystemTests.B1_AManUnderACanopy_IsStillAPerson…` |

### 7b. As-built — B-5 (`2026-10-16`, backend)

| built | where | note |
|---|---|---|
| types **204 Paratrooper** (⭐ ram-air since CE-12043, §3 D-10; ⛔ SUPERSEDED: round canopy) · **205 SF operator** (ram-air), the rifleman's body / M4 / injury / person carrier / brain + `Gen.Parachute` | `NedTkbCatalog.Jumper`, `NedTkbBuilder.WithParachute` | every canopy figure is `ParachuteModel.Defaults` (§2) — nothing invented per type. DIS 3.1.225.1 like the rifleman: SISO-REF-010 v37 sorts US lifeforms by the WEAPON carried, not by role |
| fast ropes on the **doors-off UH-60 (404)**: one over each cabin door (`RopeAnchors` (1.5, ±1.6, 0.4) — outboard of the door guns), 60 ft (18.3 m) | `NedTkbCatalog.DoorSeats` | ⚠ the arm's place is estimated from the drawn fuselage. ⛔ **Not on the plain UH-60 (400)**: it has no `Gen.Carrier` and no flight — Air Ops keeps it "a static body" — so ropes there would be dead data |
| the **release point** — `ReleasePoint.For(point, height, chute, wind, carrierVelocity)`: upwind by the drift under the canopy (round) or of the fall before the pull (ram-air), short by the door throw `(v − wind)·OpenSeconds/3` | `DescentModels.cs` | ★ a static-line jumper leaving a 35 m/s helicopter 400 m up in a 4 m/s crosswind lands within 30 m of the DZ point |
| ⏳ **the scenario's wind — NOT BUILT, a decision for the user (D-13 below)** | — | absent = calm, which every model and the release point already handle; the three demos (§8) need no wind |

### 7c. As-built — B-6 (`2026-10-16`, backend)

| built | where | ★ rail |
|---|---|---|
| a man coming down is no target for a GUIDED round of either domain (a Stinger never locks him, a Javelin never picks him); a gun's round (Either) still is | `AmmoChoice.InDomain` | `AmmoChoiceTests.B6_*` |
| an air contact (what one shelters from, what cues a SAM) and a missile warning are for an AIRCRAFT (`Locomotions.IsAircraft`) — a descent is not one | `AirContacts.IsAir`, `FireProcessingSystem` (the warning) | the B-1 class rail (`IsAircraft` false for both descents) |
| ⭐ the lead aim stays on `InAir` — leading a falling man is right | `FireProcessingSystem` (`TargetLead`) | — |
| a FALL hurts (§5.3): ≤ 6 m/s nothing (a canopy lands at ≤ 5.5), 6–10 m/s 75 % of his health (from full ⇒ under the injury's 0.3 ⇒ incapacitated), > 10 m/s all of it — a whole-body `DamageAssessedEvent` (no part: a zone multiplier would bend the thresholds), applied by his Health owner | `DescentRules.Fall` → `Impact` | `DescentModelsTests.B6_AFall_*` (1.5 m / 3.5 m / 20 m) |

### 7d. B-7…B-9, the ejecting pilot — BUILT `2026-10-16` as drawn (backend)

```mermaid
classDiagram
    direction LR
    class EjectionDto { <<NEW TKB Gen.Ejection, on the jet>> PilotType SeatX SeatY SeatZ AutoEjectBelowFraction }
    class EjectRequestEvent { <<NEW event>> Aircraft }
    class EjectExecutor { <<NEW interaction action 11, Brain>> raises EjectRequestEvent once, Success when the jet is down }
    class EjectionSystem { <<NEW Hrot.Common, Interactions capability, every node>> gate OwnsHealth(jet) }
    class EntityCreation { <<existing>> RequestEntityCreation(type, transform, components) }
    class ScenarioEntityCreationRequestSource { <<existing world singleton>> Enqueue }
    class HealthApplicationSystem { <<existing>> the jet's Health to 0 }
    class FixedWingModel { <<existing>> Fall when not Alive }
    class ParachuteModel { <<existing>> Ejection: the seat's arc, then a round canopy }
    class Descent { <<existing>> Kind Ejection }
    EjectExecutor ..> EjectRequestEvent : raises
    EjectionSystem ..> EjectRequestEvent : reads
    EjectionSystem ..> EjectionDto : reads the jet's type
    EjectionSystem ..> ScenarioEntityCreationRequestSource : the pilot, FIRST
    EjectionSystem ..> HealthApplicationSystem : DamageAssessedEvent(jet, all its health), THEN
    HealthApplicationSystem ..> FixedWingModel : Health 0 ⇒ it falls and crashes
    ScenarioEntityCreationRequestSource ..> Descent : the pilot is born with Descent{Ejection}
    ParachuteModel ..> Descent
```

*Caption:* what the picture shows that prose hid — **two writers, one order, one node**: the pilot is a CREATION and the jet's end is a
DAMAGE, both raised by `EjectionSystem` on the node that owns the jet's `Health` (the node that may kill it), in that order — so the pilot is
never a rider who dies with it (R-2021). Nothing new moves anything: the pilot's descent is the existing parachute model's.

```mermaid
sequenceDiagram
    participant B as behaviour Eject / the auto rule
    participant E as EjectionSystem (the jet's Health owner)
    participant C as entity creation (the arbiter)
    participant H as HealthApplicationSystem
    participant M as the pilot's Muscle (ParachuteModel)
    B->>E: EjectRequestEvent(jet), or Health/Max at or below the type's AutoEjectBelowFraction
    E->>E: once per jet (a latch), only while it is alive
    E->>C: RequestEntityCreation(Pilot, the seat's world point, SimVelocity = jet + 40 m/s up, Descent{Ejection, Exit, Round})
    E->>H: DamageAssessedEvent(jet, its health): the jet is abandoned
    H->>H: Health 0 ⇒ FixedWingModel falls, DroneImpactSystem crashes it
    C->>M: the pilot spawns and replicates
    M->>M: Exit: the seat's arc (gravity, the air brakes the jet's speed) 1.5 s, Deploying 1.5 s, Canopy (round) by 3 s
```

| decision | lean | rejected — one line each |
|---|---|---|
| **D-14** who ejects | `EjectionSystem` in the Interactions capability (every node, gated on `OwnsHealth`), reading `EjectRequestEvent` and the auto rule | the executor spawning by itself — it runs on the Brain of the JET, which need not own its Health; two triggers would be two spawn sites |
| **D-15** the pilot's start | spawned with the jet's velocity PLUS the rocket (40 m/s up) as its `SimVelocity`; `Descent{Ejection}` in its initial components, no anchor | an anchor on the jet — the jet is being abandoned, and `Descent.Anchor` is a node-local handle |
| **D-16** the type's figures | `Gen.Ejection` on the jet (pilot type, seat place, auto-eject fraction); the pilot type **206** carries `Gen.Parachute` round with `OpenSeconds` 1.5 (canopy by ~3 s, §7 B-7) | figures in code — every aircraft differs |
| **D-17** once | a latch in `EjectionSystem` plus "only while alive" (the abandoned jet is at Health 0) | a replicated flag — only the Health owner ever ejects, so a local latch is enough |

| as built | where | ★ rail |
|---|---|---|
| `Gen.Ejection` (`EjectionDto`), `EjectRequestEvent` (3205), `EjectExecutor` (interaction action **11**, on the Brain in `CgfLogicPack`) | Fdp.Toolkits | `EjectionSystemTests.B9_TheEjectAction_*` |
| `EjectionSystem` in the Interactions capability (every node; gated on `OwnsHealth`), the per-type `Gen.Ejection` cached | `Hrot.Common/EntityCreation/EjectionSystem.cs` | `B8_AnOrderedEjection_*` (the seat's world point, the velocity + 40 m/s, `Descent{Ejection}`, all the jet's health as damage, once) · `B9_TheCrewEjectsOnItsOwn_*` · `B8_ANodeNotOwning…` |
| the seat's arc in `ParachuteModel` (`Exit` when `Ejection`): gravity, the air braking the aircraft's speed off him (1.5 / s), 1.5 s, then the canopy | `DescentModels.cs` | `DescentModelsTests.B7_*` — canopy open at ~3 s, ≥ 50 m above, the apex 50–100 m (★ §7 B-7) |
| the **Pilot (206)** — a `Jumper` with a round canopy opening in 1.5 s; the **A-10 (405)** ejects him from 4.5 m ahead of the CG, 1.2 m up, on its own at 20 % health | `NedTkbCatalog` | `NedTkbBuilderCombatTests.B7_*` |
| ⚠ figures estimated, not published | the rocket's 40 m/s, the seat's 1.5 s and 1.5 / s drag; the A-10's seat place; its 20 % threshold | — |
| ⛔ not done | the F-16 (401) and C-130 (402) — no combat block and no brain (nothing could order or apply an ejection); the drawing (U-2) is ui's | — |
| ⭐ **`CE-2210` (`2026-10-16`) — the pilot crosses to the Muscle DESCENDING.** 📐 Measured on two real nodes (CGF creates, SimHost takes the motion grant): position ✅ and velocity ✅ crossed; the **descent never did** — `EntityDescentEgressTranslator` scanned **Active** entities only, and the creator owns his Muscle group only while he is **Constructing** (it yields it before he turns Active, Ownership Groups D-7) ⇒ nobody ever sent it, SimHost moved him as a Pedestrian (velocity 0, on the terrain), and that grounded position replicated back to CGF (the z ≈ 0 behaviors saw there). Fixed: the egress scans **every lifecycle**, as `GeoSpatialEgressTranslator` does. And the Health owner (the Brain) does not own the JET's motion, so its `SimVelocity` stood still there — the seat and the speed now come from `ReplicatedMotion.Of` (CE-2173) | `EntityDescentTranslators.cs`, `EjectionSystem.cs` | `SplitAuthoritySpawnTests.BrainCreatesAManComingDown_TheMuscleFliesHim` (IT-SA-4, two nodes) · `DescentReplicationTests.CE2210_*` · `EjectionSystemTests.CE2210_*` |
| ⚠ the rule it teaches | a component in a group the creator GRANTS AWAY is the creator's to publish only while the entity is Constructing ⇒ its egress must not be Active-only. Swept `2026-10-16`: of the 8 authority-gated egresses without a lifecycle filter, only the descent and the hit marks carry a Muscle-group component, and hit marks are empty at birth; the other six are Brain group (kept by the creator — a few frames' delay at most) | — |

#### D-13 — how the scenario's wind reaches every node ⛔ *SUPERSEDED `2026-10-16` by [Weather and Time](../weather/DESIGN_Weather_And_Time.md) (R-3012): the wind is regional weather on replicated scenario ENTITIES; the options below are history*

| measured | code | design basis |
|---|---|---|
| ⛔ only BRAIN nodes read the scenario file (CGF, the editor); SimHost, Stride SimHost and IG never construct `ScenarioLoadStep` | `RoleLoadRequirements.cs:64-65` (*"Brain is the only role that reads the scenario file … every other role receives a replicated world"*), `SimHostNodeBootstrapper.cs:442-462` | `DESIGN_Cluster_Load_Phase.md` §4.1c |
| ⛔ the parachute model runs on the MUSCLE (the man's position owner) ⇒ a scenario SECTION alone never reaches it | `AirMotionSystem.cs` (`WithOwned<SimTransform>`) | this design D-2 |
| ⛔ no translator writes a world SINGLETON from the wire | searched every `[DdsTopic]` and `Hrot/Network` translator | — |
| ⭐ a scenario-wide value every role needs already exists: the TKB and terrain NAMES ride the load message (`NodeTransitionPayloadDto.TkbName / TerrainName`), with a staged `ScenarioHeader.json` fallback — *"four of the five roles never open the scenario file"* | `OrchestrationPayloadDtos.cs:139-147`, `StorageGatewayModule.cs:429,606`, `TerrainLoadStep.cs:44-46` | ⛔ `ScenarioHeader.cs` forbids growing the header into an ASSET block — wind is not an asset, but the line is the user's to draw |
| ⛔ an environment ENTITY is ruled out | — | [tkb-1 DESIGN.md:873-893](../tkb-1/DESIGN.md) *"Global Weather is a SINGLETON, not a positionless entity"* |

| option | | |
|---|---|---|
| ① a top-level scenario section only (the `TerrainObjects` shape) | ⛔ reaches only the Brain — the parachute model on the Muscle stays calm | rejected |
| ② a new keyed DDS topic the loading Brain publishes and every node writes into the singleton | a NEW pattern (singleton-from-wire) for one value | rejected unless weather grows |
| ⭐ **③ the load message, like the terrain name**: an `Environment` section in the scenario (one writer / reader, merged like `TerrainObjects`), copied by the orchestrator into `NodeTransitionPayloadDto` (APPENDED wind fields) and the staged `ScenarioHeader.json`; each node's load sets the `Wind` singleton | ⭐ the existing channel for exactly this shape of value; ⚠ blast radius: the orchestration payload (appended, R-169), the storage gateway's staging, one load step | **lean** — would change if weather is to VARY in time (then ②) |

### Slice 2 — the ejecting pilot (✅ READY — the user's third demo needs it)
The jet's crew is the type itself, so ejection **spawns a Pilot entity** (the existing entity-creation path) at the canopy BEFORE the kill (R-2021):
`Descent{Ejection}` — the rocket seat (apex 50–100 m above, seat away at 1–2 s, round canopy by ~3 s, sink 6–7 m/s); trigger: health below a
threshold or a damage state (the "malfunction"); then **`EvadeAndSignal`** (out of the harness, hide, move away from the enemy, a beacon) feeding
the planned rescue (Air Ops §4c / §9, `SquadRecover`, `ua-air-rescue`). Drawing: the seat, the rocket flame, the canopy.

| # | lane | item | acceptance |
|---|---|---|---|
| **B-7** | backend | a **Pilot** type (pistol, `Gen.Parachute` round, ejection figures); `Descent.Kind = Ejection` in `ParachuteModel` (rocket arc: up 60–100 m in ~1 s, seat away at 1.5 s, canopy by ~3 s, then the round canopy) | ★ from a level A-10 at 300 m / 150 m/s the canopy is open by 3 s, ≥ 50 m above the ejection height |
| **B-8** | backend | **`EjectExecutor`** + the pilot SPAWN (the entity-creation path) at the cockpit, given the aircraft's velocity; the aircraft is then abandoned ⇒ it falls and crashes as a killed one (`FixedWingModel.Fall`, R-2021, R-3007) — the pilot is out BEFORE, so he does not die with it | ★ one Pilot entity per ejection, the jet down within its fall time |
| **B-9** | backend | the trigger: an `Eject` action (a behaviour may order it) and the automatic rule health ≤ the type's eject threshold | ★ a jet hit below the threshold ejects once |
| **H-3** | behaviors | **`Eject`** behaviour (a mission task — after a `TimerElapsed` trigger it plays the malfunction) and **`EvadeAndSignal`** for the landed pilot: out of the harness, away from known enemies to the nearest cover, prone / crouched, holding there (the beacon and the rescue round trip stay Air Ops §4c / §9) | ★ the landed pilot reaches cover ≥ 100 m from the nearest known enemy and stays down |
| **U-2** | ui | the drawing: the seat and its rocket flame for ~1 s, the seat tumbling away, the round canopy; the abandoned jet's fall uses the existing crash drawing — ✅ **BUILT `2026-10-21`** ([Map 3-D §6w.U2](../../DESIGN_Map_3D_Mode.md)) | frame rail + screenshots |

### Slice 3 — later
Rappel (harness, 1–2 m/s, can stop; down a wall to a window), rope extraction (SPIES / FRIES: hooked on, flown away), fixed-wing transport
drops (a C-130 type), varying wind, a canopy that fails (reserve).

## 8. The demos (user, `2026-10-15`) — behaviors authors them (H-2), each a scenario `scenarios/<name>/scenario.json` in the existing form

| demo | what happens | PASS when |
|---|---|---|
| **`ua-airborne-drop`** | a doors-off UH-60 (404) with a paratrooper squad (8, ⛔ round canopies — SUPERSEDED by §3 D-10: ram-air) flies a route: climb to 400 m AGL → a `Drop` hold on the DZ leg (35 m/s) → back to its start. `SquadAirborneExit` sends the stick out one per second; each man drifts down to his point along the DZ; `AssembleAfterDrop` takes the squad to the assembly point beside the DZ | all 8 land on the DZ (within 150 m of their points), each takes off his harness, the squad stands assembled at the rally point; the helicopter flies home empty |
| **`ua-fast-rope-roof`** | an SF squad (8) in a UH-60 approaches a flat-roofed building (≥ 10 × 10 m, ~10–15 m high), comes to a **`Rope` hold 12 m above the ROOF** over it, `SquadFastRope` sends them down both ropes; each lander takes a security spot ON THE ROOF (spots kept inside the roof's outline — a man never steps off a ledge, CE-3145); when the last man is `Landed` the hold releases and the helicopter flies away | 8 men on the roof in ≤ 15 s of roping, none on the ground, in a ring; the helicopter left only after the last landing (never with a man on a rope) |
| **`ua-eject`** | an A-10 (405) flies a route at 300 m; its mission's second task is `Eject` after `TimerElapsed` 40 s (the malfunction). The pilot ejects, the jet falls and crashes, the pilot lands under his round canopy and `EvadeAndSignal` takes him to cover; a hostile patrol 500 m off (so "away from the enemy" means something) | one Pilot entity, the canopy open by 3 s, the jet crashed, the pilot in cover and down |

⚠ **Terrain for `ua-fast-rope-roof`:** a building with a flat, reachable roof — the authoring lane picks one (or adds one to a test terrain) and states
its roof height in the scenario's notes; the rope hold's height is above THAT roof (B-3).

## 9. Hit by part during a descent — with [Body Parts and Hit Location](../hit-location/DESIGN_Body_Parts_And_Hit_Location.md) (R-3010)

| fact | code (backend, `2026-10-16`) | what it means here |
|---|---|---|
| a round's target is a PERSON when its `VehicleParams.Class` is `Pedestrian` | `PhysicsComponents.cs:63-68` (`IsPerson`) | ✅ a descending man keeps his `VehicleParams` ⇒ he is still hit BY PART under a canopy or on a rope. ⛔ **keep it that way**: `IsPerson` must NOT move to `Locomotions.Of` — under D-1 that answers Parachute / Rope and he would become untouchable |
| the sim poses a man by LOGICAL STANCE + weapon posture (HL-9), 11 poses generated from `BlockFigure` | `PersonBody.PoseOf`, `PersonBody.Tables.g.cs` | v1: a man on a rope or under a canopy (upright) collides as STANDING — close to how he hangs. A free-fall arch (flat) collides as standing too: rare and fast, accepted. ⏭ a descent pose in `PersonBody` only if a rail shows it matters |
| the parity rails compare the 11 generated poses with the drawing (`PersonBodyParityTests`, ui's suite) | — | U-1's descent poses are NEW drawing poses beside the 11 ⇒ they do not touch the parity; ⛔ U-1 must not change the 11 |
| `HitMarks` are part-local, drawn wherever the body is | HL-8 | ✅ holes and blood on a jumper are drawn the same way (S1c) |

| decision | lean | rejected |
|---|---|---|
| **D-10** the canopy and the rope | NOT hittable parts in v1 — a round through a canopy barely matters; a rope is not cut by gunfire in practice | canopy parts (a torn canopy, a faster sink) — later, if a demo asks |
| **D-11** the ejection seat | not an entity and not hittable (it is gone in ~1.5 s) | — |
| **D-12** a man hit on the rope or under the canopy | the existing chain applies (`PartDamage`, `Health`, `Injury`): killed or incapacitated ⇒ the model keeps him on the rope until the bottom / under the canopy to the ground with no steering (§5.3: a man who lets go is `Falling`) | dropping every hit man off the rope — a wound does not open the hands |

## 10. Canopy routes, team flight and the drop from a transport aircraft *(`2026-12-22` — ✅ APPROVED by the user: "Approved. Send." — R-4432)*

🔒 **User, `2026-12-22`:** *"do we have any behaviors for paratroopers, something that make them do some operations, at least steering to some point.
Maybe these are not really behaviors, but maneuvers that the muscle will do. And input could be a route, trajectory with waypoints, including the landing
one as we have for aircraft."* · *"please write a design including the feature test scenarios with the success conditions."*

### 10.1 INVENTORY *(queries run `2026-12-22`)*

| query | found |
|---|---|
| `search_graph` `.*(Descent\|Parachute\|Canopy\|Airborne\|ReleasePoint\|Assemble).*` Class | `Descent` (component, `dtDescent`), `Descents`, `DescentRules`, `DescentLandingSystem`, `DescentPoses`, `DescentDraw`, `ParachuteModel`, `ParachuteDto`, `ReleasePoint`, `StartDescentCommand`, `SquadAirborneExit{Behavior,Play,Maneuver,Params}`, `AssembleAfterDrop{Behavior,Play,Maneuver,Params}`, `AirborneDrill`, `AirborneIndividualNodes`, `CanopyPiece` — coverage not checkable through the CLI |
| `ParachuteModel` guidance (`DescentModels.cs:262-425`) | ✅ ONE point: `Descent.Target`, else the move order's `FinalDestination` (`:317`); ram-air: a spiral while too high, then a final into the point trimmed with the brakes, a flare; round: slips toward the point; free fall tracks toward it |
| grep `RouteEntityId` in `DescentModels.cs` | ⛔ none — a canopy never reads a route |
| the aircraft route (Air_Operations §5) | ✅ `RoutePlan` waypoints with `Kind {Pass, Ground}`, `HeightAgl`, holds; `NavigationIntent.RouteEntityId`; `AirRoute.Compile` |
| the C-130 | ✅ a framed hold with an upper deck and a rear ramp (Moving Rooms §7.4c) · ⚠ `FixedWingModel` IGNORES holds on its route (Air_Operations §6a, B9: "a hold on a plane's route is flown over / ignored") — so the helicopter's `Drop` hold does not work from a plane |
| scenarios | ✅ `ua-airborne-drop` · `ua-fast-rope-roof` · `ua-eject` |

### 10.2 The proven solution *(military free fall and static-line doctrine)*

A **HAHO** team opens high and **navigates under canopy**: a planned route of checkpoints to the drop zone, the team flying a **stack** behind the leader
(each man trailing and above the one ahead so nobody is overrun), checking at each point that the remaining glide still reaches the DZ against the wind,
and dropping the rest of the route when it does not. At the DZ each man flies a **landing pattern** (downwind, base, final into the wind) to his own spot
and flares. A **HALO** team free-falls, tracks apart, opens low and lands together. **Static-line** paratroopers leave a transport aircraft over the DZ,
one per second, alternating doors (or the ramp), and drift onto their points. ⭐ **Adopted**, all four. ⛔ **Not adopted:** oxygen and cold, canopy
collisions as physics (the stack spacing avoids them), a reserve canopy (slice 3 stays later).

### 10.3 Decisions *(✅ approved `2026-12-22`)*

| # | decision | why | rejected — one line each |
|---|---|---|---|
| **AB-1** | ⭐ **the canopy flies a ROUTE — the aircraft's**: a jumper whose move order is a `FollowRoute` (the existing `RouteEntityId`) flies it under canopy; `Pass` waypoints are glided through, the LAST waypoint (`Ground`) is the landing point; no route ⇒ today's single point (`Descent.Target`) | user: "a route … including the landing one as we have for aircraft"; one route type for every flyer | a canopy route type · a list of points on `Descent` |
| **AB-2** | ⭐ **the muscle flies it** (`ParachuteModel`): leg by leg toward the next waypoint; at each leg it checks the **energy** — the still-air glide ratio, the wind along the leg and the height left — and when the landing point would no longer be reached it **drops the remaining waypoints** and goes straight for it (reported on `NavigationStatus`: `RouteCut`) | user: "maneuvers that the muscle will do"; frame-accurate, the same for every jumper | the brain steering waypoint by waypoint |
| **AB-3** | **the landing pattern** (ram-air): from 300 m above the landing point — downwind leg beside it, base, **final into the wind**, brakes as the trim, a flare at `FlareHeightM`; too high on arrival ⇒ the spiral (built); a round canopy faces into the wind and slips (built) | design §5.2 always said so; the build has only spiral + final | the spiral only |
| **AB-4** | **the wind** is the weather field's at the jumper's height (`WeatherField.WindAt`, built) — the energy check and the pattern read it | built, regional, with height | a constant |
| **AB-5** *(⚠ its distances superseded by R-14000, §10.10: 45 m above, 30 m beside, spots 30 m apart)* | ⭐ **team flight = a small brain behaviour `CanopyTeamFlight`**: the leader gets the route; each other man gets the SAME route offset — trailing 30 m behind and 15 m above the man ahead per place in the stack — and his own landing spot 15 m apart around the DZ point (`AirborneDrill`'s spacing); then `AssembleAfterDrop` (built). The muscle never looks at another jumper | the stack is a plan, not physics; one route per man is what the muscle already reads | a "follow the leader" mode in the muscle |
| **AB-6** | **HALO**: free fall (built) tracking toward the route's FIRST waypoint, the pull at `PullHeightM`, then AB-1 | the free fall exists | a separate HALO model |
| **AB-7** | ⭐ **the drop from a transport aircraft**: the C-130 route gains the `Drop` hold for **planes** — `FixedWingModel` flies the drop leg at its waypoint height and speed (phase `Dropping`), never stops (a plane cannot hover), and the hold ends when nobody is aboard; `SquadAirborneExit` sends the stick over the **rear ramp** (the C-130's ramp opening, Moving Rooms §7.4c), one man per second | a transport aircraft is the real platform for static line; the hold and the stick exist | a spawned stick in the air |
| **AB-8** | the RELEASE point for a route jump = where the jumper must leave for his canopy to reach the route's FIRST waypoint (the built `ReleasePoint.For`, aimed at that waypoint instead of the landing point) | built | — |
| **AB-9** | the route is AUTHORED like an aircraft route (the editor's route tools, per-waypoint height and kind — built, CE-2172 / CE-1096) and named on the jump order; the team's offsets are computed, never authored | no new editor | authoring a route per jumper |

### 10.4 Classes

```mermaid
classDiagram
  class RoutePlan { <<existing>> Pass and Ground waypoints, heights }
  class NavigationIntent { <<existing>> FollowRoute, RouteEntityId }
  class Descent { <<existing>> Kind, Phase, Canopy, Target }
  class ParachuteModel { <<existing muscle>> + route legs, energy check, landing pattern }
  class CanopyRoute { <<NEW, inside the muscle>> the legs of the route, the current one }
  class WeatherField { <<existing>> WindAt height }
  class ReleasePoint { <<existing>> + aimed at the first waypoint }
  class SquadAirborneExit { <<existing play>> the stick, + the rear ramp }
  class CanopyTeamFlight { <<NEW brain behaviour>> the stack offsets, the landing spots }
  class AssembleAfterDrop { <<existing>> rally after landing }
  class FixedWingModel { <<existing muscle>> + the Drop hold for planes }
  class C130 { <<existing type>> framed hold, rear ramp }
  NavigationIntent --> RoutePlan
  ParachuteModel --> Descent
  ParachuteModel --> CanopyRoute
  CanopyRoute ..> RoutePlan
  ParachuteModel --> WeatherField
  CanopyTeamFlight ..> NavigationIntent : one offset route per man
  CanopyTeamFlight --> AssembleAfterDrop
  SquadAirborneExit ..> ReleasePoint
  SquadAirborneExit ..> C130 : over the ramp
  C130 --> FixedWingModel
```

*What the picture shows that prose hid:* only two NEW pieces — the route legs inside the parachute model and the team behaviour that hands each man his
offset route; the route, the wind, the release point, the stick, the rally and the C-130's ramp exist.

### 10.5 Sequences

```mermaid
sequenceDiagram
  participant T as CanopyTeamFlight - the team
  participant M as a jumper's ParachuteModel
  participant W as WeatherField
  T->>M: FollowRoute - the route offset for his place in the stack
  loop each frame under canopy
    M->>W: wind at his height
    M->>M: steer to the current waypoint
    M->>M: energy check - can the landing point still be reached
    alt it cannot
      M->>M: drop the remaining waypoints - status RouteCut
    end
    M->>M: waypoint passed - next leg
  end
  M->>M: 300 m above the landing point - downwind, base, final into the wind
  M->>M: flare - Landed
  T->>T: all landed - AssembleAfterDrop
```

```mermaid
sequenceDiagram
  participant P as C-130 - FixedWingModel
  participant J as jumpmaster - SquadAirborneExit
  participant R as the ramp opening
  participant M as a paratrooper
  P->>P: the Drop waypoint - phase Dropping, the leg at its height and speed
  J->>R: open the ramp
  loop one man per second
    J->>M: Disembark over the ramp, his landing point
    M->>M: static line - round canopy, drift to his point
  end
  J-->>P: nobody aboard - the hold ends, the route goes on
```

### 10.6 Who runs what

```mermaid
graph TD
  subgraph CGF["CGF brain node"]
    TF["CanopyTeamFlight - offsets, spots"]
    SE["SquadAirborneExit - the stick"]
    AA["AssembleAfterDrop"]
  end
  subgraph SIM["SimHost"]
    PM["ParachuteModel + route legs - AirMotionSystem"]
    FW["FixedWingModel + Drop hold"]
  end
  TF --> PM
  SE --> PM
  SE --> FW
  AA --> PM
```

*Caption:* nothing new is scheduled — the canopy's route rides the existing `AirMotionSystem` model, the plane's drop hold the existing fixed-wing
model, the team behaviour the existing play runner.

### 10.7 Feature test scenarios — written FIRST *(`scenarios/demos/air/ab-*`; R = realism, strict; F = feature; O = outcome band, never blocking)*

| # | scenario | setup | success conditions |
|---|---|---|---|
| **S1** | `ab-canopy-route` | one SF jumper (ram-air) released at 2 000 m AGL, a route of three waypoints 1.5 km apart and a landing point, light wind 3 m/s | F `near` each waypoint (within 100 m) in order · F `Landed` within 20 m of the landing point · F his last 15 s heading within 30° of INTO the wind · R `never` a sink rate above 8 m/s in the final 50 m · R `never` landing outside the drop zone (300 m) |
| **S2** | `ab-route-headwind` | as S1, a 12 m/s headwind on the second leg | F a `RouteCut` status before the second waypoint · F `Landed` within 50 m of the landing point (he went straight for it) · R `never` landing short of the drop zone by more than 300 m |
| **S3** | `ab-too-high` | released 800 m above a landing point 400 m away | F a spiral (at least one full turn, `field` heading wraps) above 300 m · F `Landed` within 20 m of the point |
| **S4** | `ab-haho-team` | a 4-man SF team released together at 3 000 m, one route, `CanopyTeamFlight` | F every man `near` every waypoint in order · R `never` two jumpers closer than 15 m in the air · F all four `Landed`, each within 20 m of his own spot, the spots 15 m apart · F `AssembleAfterDrop` completes (all at the rally point) before T |
| **S5** | `ab-halo-team` | a 4-man team free-falls from 4 000 m, pulls at `PullHeightM` | F every canopy open at or above 900 m AGL · R `never` two jumpers closer than 15 m · F all four `Landed` within 20 m of their spots |
| **S6** | `ab-c130-static-line` | a C-130 with a 10-man paratrooper stick flies a route with a `Drop` waypoint at 400 m AGL, 60 m/s | F the C-130 never below 300 m AGL on the drop leg and never stopping (speed ≥ stall) · F every man leaves over the rear ramp (`near` the ramp opening as he exits), one per second or slower · F all ten `Landed` along the drop leg, each within 50 m of his point · F the C-130 flies on after the last man (phase leaves `Dropping`) |
| **S7** | `ab-route-shot-at` | as S1, a rifleman 300 m from the second waypoint | F the jumper is hit or not (O band) · R a hit jumper's descent continues (wounded: he keeps steering; killed: an uncontrolled descent, round-canopy drift) — never a teleport, never a stop in the air |

⚠ Cues to add with S1–S6 (the scenarios task): `Landed` as a `field` on `Descent.Phase`; "in order" over several `near` rows (anchors); the minimum
distance between two entities over time (S4, S5 — an `apart` cue); the heading into the wind over a window (S1).

### 10.8 Tasks *(filed `2026-12-22`: T1 CE-13153 · T2 CE-13154 · T3 CE-13155 · T4 CE-13156 · T5 CE-13157 · T6 CE-13158; ⭐ the scenarios FIRST)*

| # | task | done when | lean lane |
|---|---|---|---|
| **T1** | ⭐ the §10.7 scenarios S1–S7 and their cues | committed, red for the right reason | aero |
| **T2** | AB-1 / AB-2: the parachute model reads the jumper's route (`RouteEntityId`), flies leg to leg, the energy check and `RouteCut`; no allocation per frame (rail) | S1, S2 pass | aero (motion) |
| **T3** | AB-3: the ram-air landing pattern (downwind, base, final into the wind) | S1's into-the-wind row, S3 | aero |
| **T4** | AB-6 / AB-8: free fall toward the first waypoint; the release point aimed at it | S5 | aero |
| **T5** | AB-5: `CanopyTeamFlight` (the stack offsets, the landing spots, then `AssembleAfterDrop`) | S4 | behaviors (or aero with behaviors' review) |
| **T6** | AB-7: the `Drop` hold for planes in `FixedWingModel`; the stick over the C-130's rear ramp | S6 | aero (the plane) + behaviors (the ramp exit in `SquadAirborneExit`) |

### 10.9 How a ram-air canopy is flown *(`aero` lane, CE-13154 / CE-13155 / CE-13156, `2026-12-22`; build-state: BUILDING)*

📐 **INVENTORY** (grep; the graph was not indexed this session, so "none" is grep-only): `ParachuteModel.Guide` (one point; spiral, straight final) · `AirPath` + `AirFollower` + `AirMotionSystem.EnsurePath` (the aircraft's compiled route and its follower) · `Disembark` with `exit: 2` (a man told to jump) · `FollowRoute` (writes `RouteEntityId`) · the check cues `near`, `close`, `far`, `heading`, `bearing`, `field` — no new cue was needed. ⇒ new: `CanopyFlight`, the arithmetic.

⭐ **The one idea: solve the landing in the AIR, not over the ground.** During the time his height lasts, the air he flies in moves by wind × time. Seen from that air the landing point is a fixed point, and the question is always the same: the distance left to fly against the distance the height gives. A headwind stronger than the canopy, far too much height and too little are the same comparison.

```mermaid
classDiagram
  class ParachuteModel { <<existing, grows>> the route's legs · the pull · reports }
  class CanopyFlight { <<NEW, pure>> LegSeconds · Heading · Land }
  class AirMotionSystem { <<existing, grows>> CanopyPath - the route as drawn }
  class AirPath { <<existing>> Points, S }
  class AirFollower { <<existing, grows>> NextStop · Cut }
  class NavigationStatus { <<existing>> Following · RouteCut NEW · Landed }
  class WeatherField { <<existing>> WindAt }
  AirMotionSystem --> AirPath : once per order
  ParachuteModel --> AirPath
  ParachuteModel --> AirFollower
  ParachuteModel --> CanopyFlight
  ParachuteModel --> WeatherField : here, half way down, the ground
  ParachuteModel --> NavigationStatus
```
*What it shows: a canopy's route is an aircraft's route — the same component and follower, compiled without rounding.*

```mermaid
stateDiagram-v2
  [*] --> FreeFall
  FreeFall --> Route : at the pull height, or earlier when falling on would cost him the route
  Route --> Route : a waypoint within 50 m - the next leg
  Route --> Cut : the legs left take longer than his height lasts
  Route --> Spiral : at the landing point, too high
  Cut --> Spiral
  Cut --> Pattern
  Spiral --> Pattern : the pattern just fits
  Pattern --> Flare : downwind from 300 m, base from 130 m, final from 80 m
  Flare --> [*]
```

| decision | reason |
|---|---|
| a HAHO jump is not a setting: he pulls while the route still has 30 % of its time to spare | one rule gives both: a long route opens him high, a short one lets him fall to 1 100 m (HALO) |
| the pattern is planned at 30 % brakes | room to fly faster and slower, so height errors are trimmed, not turned away |
| in still air he lands facing east | any fixed direction will do; one that follows him around would never settle |
| killed under the canopy ⇒ nobody steers | he comes down at the canopy's own sink where it takes him (S7) |
| `ParachuteModel.Of` merges a type's figures once | it built a new record for every jumper every frame (also §11.8 D) |
| ⛔ rejected: keep the ground-frame glide solution and add a pattern to it | it has no answer for a wind faster than the canopy, and circling in a wind drifted him off his point |

### 10.10 CE-13157 `CanopyTeamFlight` — how it is built *(behaviors `2026-12-23`; build-state: READY-TO-BUILD; AB-5 approved, the mechanics are behaviors' call)*

📐 **INVENTORY** (`2026-12-23`, grep — the graph predates aero's §10.9): `SquadAirborneExit{Behavior,Play,Maneuver,Params}` (`Brains/AirborneDrillBehaviors.cs:351-584`: the
stick planned on a `Drop` leg, one man per release point, `Disembark` JumpOut with his landing point, then the ring at the rally), `AssembleAfterDrop` (`:586`),
`ReleasePoint.For` (`Motion/DescentModels.cs:145`), `FollowRoute` + `FollowRouteParamsJsonDto { routeEntityId: EntityLink }` (`CgfNodes.cs:719`), `MemberOrderKind`
(`SquadManeuverRunner.cs:37-64` — Hold … Stay, no route), aero's §10.9 (a man whose intent is `FollowRoute` flies it under canopy; the LAST waypoint is his landing point;
`RouteCut`; `Landed` + `Arrived`). The scenarios: `ab-haho-team` (S4), `ab-halo-team` (S5) — the order `CanopyTeamFlight { routeEntityId }` on the TEAM, given while aboard.

```mermaid
classDiagram
  class CanopyTeamFlight { <<NEW behaviour, InfantrySquad>> routeEntityId ; runs the SquadAirborneExit play in ROUTE mode }
  class SquadAirborneExitPlay { <<existing play>> + route mode: no Drop leg, the stick released for the route's FIRST waypoint }
  class SquadAirborneExitParams { <<existing>> + RouteNid, RouteFirst, RouteLast }
  class MemberOrderKind { <<existing enum>> + FollowRoute appended }
  class SquadManeuverRunner { <<existing>> issues FollowRoute as the man's FollowRoute behaviour }
  class FollowRoute { <<existing behaviour>> the man's intent FollowRoute, the route's id }
  class ParachuteModel { <<aero, §10.9>> flies the route under canopy }
  class ReleasePoint { <<existing>> For(first waypoint) }
  CanopyTeamFlight --> SquadAirborneExitPlay : the same play
  SquadAirborneExitPlay --> SquadAirborneExitParams
  SquadAirborneExitPlay ..> ReleasePoint : aimed at the first waypoint (AB-8)
  SquadAirborneExitPlay ..> MemberOrderKind : FollowRoute once under canopy
  SquadManeuverRunner ..> FollowRoute
  FollowRoute ..> ParachuteModel : the man's NavigationIntent
```
*What the picture shows: no second jumpmaster — the TEAM flight is the stick play in a ROUTE mode (ruling 9: one implementation of "the stick leaves"); the only new
pieces are the mode, one member-order kind and the behaviour name.*

```mermaid
sequenceDiagram
  participant T as the team - CanopyTeamFlight (the stick play, route mode)
  participant H as the UH-60 - its own route
  participant M as each man
  participant P as his ParachuteModel (aero)
  T->>T: plan: the leg = the aircraft's track now, each release point aimed at the route's FIRST waypoint
  loop one man per interval, at his release point
    T->>M: Disembark JumpOut
  end
  M->>P: free fall, then the canopy (aero: opens by itself)
  T->>M: FollowRoute - the canopy route (once he is coming down)
  P->>P: leg by leg, RouteCut if short, the landing point = the LAST waypoint
  P-->>T: Landed
  T->>M: his spot in the ring round the LAST waypoint (the play's own assembling)
```

| rule | value | why |
|---|---|---|
| the team's spacing *(aero, `2026-12-23`; ⛔ supersedes "the exit interval on one route", whose first flight brought every pair within 15 m)* | **the stack, planned in the air:** the man after opens 45 m higher (`ParachuteModel.StackHeight`) and flies the WHOLE route in his own lane 30 m to the side (`LaneMetres`, `ParachuteModel.Lane`: his jump aim lies beside the first waypoint, on `CanopyFlight.PatternSide`) | nobody looks at anybody (AB-5): equal canopies sink alike, so the height stays. The lanes help on the straight legs and give each his own landing spot; in the circle over the point only the height does |
| what had to be equal for that | a team reckons its opening from the first waypoint, not from each man's place; the circle is flown at 0.3 turn and at the pattern's own brakes | 📐 else: the later man is farther on, opens lower, ends level · a steep unbraked circle sinks 4.9 m/s against the pattern's 3.9, so the man above caught up with the first to join the pattern |
| measured | 6 jumps (high / low opening, 5 winds) × 3 gaps (1, 2, 3 s) at 35 m/s, and 1 s at 67 m/s: never under 20 m | rail `CE13157_ATeamOnOneRoute_StaysApart` |
| ✅ against AB-5's numbers (R-4432): **RULED, R-14000**. 🔒 User, `2026-12-23`: *"Keep the spacing as built."* | above the man ahead: yes, 45 m, not 15 (a man joining the pattern loses some of it) · 30 m BEHIND: not flown, 30 m beside · spots 30 m apart, not 15 | the larger gap keeps everyone 20 m apart; behind would mean each man reacting to the one ahead |
| the landing points | the last waypoint shifted by the same offset; then the ring round the last waypoint, on foot | own spots 30 m apart |
| given while riding *(aero, `2026-12-23`)* | `SquadSopConditions.Riding` is false while the squad's task, running or paused, is `CanopyTeamFlight` | first flight: the SOP's `SquadRide` paused the order from the first instant and nobody jumped |
| given with the scenario *(aero, `2026-12-23`)* | waits up to 5 s for its route and for a man aboard | both arrive after the order's first tick, and the play fails for good without a carrier |
| the release | `ReleasePoint.For(the FIRST waypoint)` for every man, the leg the aircraft's track at plan time (AB-8) | the stick play's own law |
| ⛔ parallel | the play writes its own state; each man's FollowRoute is an ORDER | the parallel rule |

## 11. Heavy drop and the full cycle — a C-130 drops two Humvees and a squad, which drives off and clears a house *(`2026-12-22`)*

🔒 **User, `2026-12-22`:** *"Is C-130 capable of dropping a vehicle with its own parachute? … I would like to create a scenario where a flying C-130 drops
not just paratroopers but also a vehicle on its own parachute"* · *"the scenario contain the full cycle … the people on the ground will embark the vehicle,
and the vehicle will go somewhere away with the people, where the people disembarks and will do something like attack a house. Let's say it's a squad."* ·
on the leans: *"approved. Just please minimize the de-rig time to 30 seconds"* · on the release: *"The split is good. Record the design"* · *"Where this
mission plan is stored, it cannot be the aircraft … when will it be activated?"*

### 11.1 INVENTORY *(queries run `2026-12-22`)*

| query | found |
|---|---|
| `DescentKind` (`Descent.cs:9-17`) | FastRope · StaticLine · FreeFall — ⛔ no cargo |
| `ReleasePoint.For` (`DescentModels.cs:143-146`) | a jumper's release point from his canopy, the wind and the carrier's velocity — the CARP for one man |
| the bomb release (Air_Operations §8a) | ⭐ the PRECEDENT: the brain flies the run-in; the weapon executor (`AimAndFireExecutor` + `BombBallistics.ReleaseCue`) predicts each frame where a bomb released NOW lands and releases in the frame it reaches the target |
| the jumpmaster today (§6.4, D-21) | the squad's play `SquadAirborneExit` (brain) spaces landing points along the hand-placed Drop leg and sends one man per second; in `ua-airborne-drop` the squad's standing orders start it when the carrier's phase is `Dropping` |
| `MissionPlanQueue` / `MissionTrigger` (`MissionComponents.cs:11-51`) | a plan of tasks on ANY entity, each a behaviour, advanced by `TimerElapsed`, `UnderAttack`, `HealthCritical`, `BehaviorFinished` or a stored `Condition` (CE-4298) |
| the squad unit | a body-less unit entity (TKB 302) with its roster — `of-platoon-attack` authors `Behavior` on such units |
| squad steps | `SquadEmbark` (each soldier gets `Embark`), `SquadDismount` (and the SOP dismount when the carrier halts), `AssembleAfterDrop`, `ClearBuilding` |
| the HMMWV (`NedTkbCatalog.cs:236-262`) | three passenger seats, a gunner standing in the roof ring with an M2, a driver seat — 5 men |
| a vehicle inside a flying aircraft | ⏳ CE-3623 (E5 vehicles aboard and nesting) planned, not built; the LCM carries a jeep on its deck (`nv-landing-craft-jeep`, ⚠ it stalls at the ramp's foot) |
| the precedent for the ground plan | ⭐ ship to shore (Water_And_Boats §10, R-4428): the plan lives on the landing force's TOP commander, its FIRST task is the insertion, the ground tasks follow — the same shape here |

### 11.2 How the real thing works *(public figures, rounded)*

**Heavy-equipment airdrop:** the vehicle is lashed to a platform on crushable honeycomb; over the DZ at ~300–400 m the ramp opens, an extraction chute
pulls the platform out, three large round cargo canopies open (a HMMWV: three), it sinks ~8 m/s and the honeycomb absorbs the landing. The jumpers leave
right after it; they de-rig it (10–15 min) and drive off. **The release:** the navigator computes the **CARP** (computed air release point) from the wind
and each load's parachute; the aircraft flies a straight, level run-in from an **initial point**; at the CARP the green light comes on and the
loadmaster (cargo) and the jumpmaster (men) dispatch. A C-130 drops light vehicles (HMMWV, light trucks, light howitzers); a Stryker or heavier needs a
C-17. ⭐ **Adopted.** ⛔ **Not adopted:** the extraction's physics in detail (a few seconds of pull, then the canopies), LAPES (a low-level extraction).

### 11.3 Decisions *(✅ the user's, `2026-12-22`)*

| # | decision |
|---|---|
| **HD-1** ✅ | the load: **two HMMWVs** (5 seats each) for a 9-man squad, dropped first, then the squad |
| **HD-2** ✅ | **a cargo descent**: `DescentKind.CargoDrop` — the extraction over the ramp, then a cluster of round cargo canopies (no steering, the wind drift, ~8 m/s); the landing judged by its speed: ≤ the platform's rating (8.5 m/s) ⇒ intact, above ⇒ damaged — the same `ParachuteModel` with a cargo parameter set (`ParachuteDto` on the platform) |
| **HD-3** ✅ | the vehicles ride IN the C-130's hold (finishing CE-3623 for the C-130) and leave over its rear ramp |
| **HD-4** ✅ | the vehicles drop EMPTY; the squad crews them (a driver and a gunner per vehicle) |
| **HD-5** ✅ | **de-rig time: a scenario setting — 30 s in this demo** (user: unrealistic, for the impression; the default stays 10 min) — the vehicle cannot move until it has been de-rigged |
| **HD-6** ✅ | the C-130 starts airborne in v1; a variant takes off from a runway once aero's airfield work lands |
| **HD-7** ✅ | ⭐ **the release split — as bombing**: the C-130's BRAIN runs a mission task **`AirDrop`** that plans the run-in: from the DZ point it computes the run-in line (into the wind, or a heading), each load's landing point along the track (speed × gap apart, the vehicles first), each load's release point (its CARP, by its own parachute) and an **initial point** far enough back to be straight, level and at speed — reachable BY CONSTRUCTION, never a hand-placed waypoint; then it flies to the initial point and onto the line. A **drop dispatcher on the aircraft** (the weapon executor's role; the MANIFEST is its ammunition) predicts each frame where the next load released NOW would land and releases it when that reaches its point and the minimum gap (1 s) has passed — vehicles over the ramp first, then the men. The muscle flies and the loads fall by their models. `SquadAirborneExit` keeps only the squad's side (its men onto the manifest, in order) — ONE release mechanism for helicopter and plane (`ua-airborne-drop` must stay green) |

### 11.4 The ground plan — who knows what to do after landing *(✅ approved by the user `2026-12-22`)*

⭐ **The "virtual commander" already exists: it is the SQUAD's unit entity** (body-less, its roster the nine men). ⭐ **The plan is stored on it**, a
`MissionPlanQueue` authored in the scenario like any unit's (Command_Chain §7b: the plan on the top commander). ⭐ **It is active from the scenario's
start** — its FIRST task is the jump itself, which simply waits while the men ride in the C-130; each later task starts when the one before finishes
(`BehaviorFinished`). ⇒ ⛔ **nothing has to "activate" the plan after the landing**: the landing is the END of task 1.

| # | task on the squad | its behaviour | finishes when | built? |
|---|---|---|---|---|
| 1 | **Jump** | `AirborneJump` — the squad's side of the drop: its men on the C-130's manifest (in order), then wait | every man has landed and is out of his harness | ⚠ today the SOP starts the jump; 🆕 a plan task that ENDS on landing (GP-1) |
| 2 | **Rally at the vehicles and de-rig** | `AssembleAfterDrop` with its rally point = the dropped vehicles (named in the plan, their landing place read when they land) | all at the vehicles AND both de-rigged (the 30 s counts while ≥ 2 men are beside a vehicle) | ✅ assembling; 🆕 rally at a vehicle + de-rig (GP-2) |
| 3 | **Mount** | `SquadEmbark` onto the named vehicles: a driver and a roof gunner in each, the rest as passengers | everyone aboard | ✅ boarding; ⚠ measure that it fills the DRIVER and GUNNER seats (GP-3) |
| 4 | **Drive to the dismount point** | `MountedMove` — the squad orders its two vehicles to the point, in column (a command to each vehicle; the parallel rule) | both vehicles stopped at the point | 🆕 (GP-4) — ⚠ measure that a vehicle needs its driver seat filled to move |
| 5 | **Dismount** | `SquadDismount` (and the SOP's dismount at the halt) | everyone out | ✅ |
| 6 | **Clear the house** | `ClearBuilding` (the house named in the plan) | the house cleared | ✅ |

**What is missing in the engine (and only this):** GP-1 a jump task that finishes on landing · GP-2 rally at a vehicle and the de-rig state · GP-3
the driver / gunner seats in boarding (measure first) · GP-4 a squad's mounted move · plus the drop itself (HD-2, HD-3, HD-7). ⭐ Everything else — the
plan, its triggers, the squad as commander, assembling, boarding, dismounting, clearing — is built.

```mermaid
sequenceDiagram
  participant P as the squad's plan - on the squad unit
  participant A as C-130 - AirDrop task and dispatcher
  participant V as the two HMMWVs
  participant S as the nine men
  P->>S: task 1 Jump - onto the manifest, wait
  A->>A: initial point, run-in, green light
  A->>V: release - over the ramp, cargo canopies
  A->>S: release - one per second
  V-->>P: landed intact - rigged
  S-->>P: all landed - task 1 finished
  P->>S: task 2 rally at the vehicles - de-rig 30 s
  P->>S: task 3 mount - drivers, gunners, passengers
  P->>V: task 4 drive in column to the dismount point
  P->>S: task 5 dismount
  P->>S: task 6 clear the house
```

### 11.5 In the scenario — what the author writes

| entity | authored |
|---|---|
| the C-130 | a short route to the area + the mission task **`AirDrop`** { `dropZone`, `runIn` (into the wind or a heading), height 400 m, speed 60 m/s, gap 1 s, **manifest**: HMMWV 1, HMMWV 2, squad Alpha } |
| the two HMMWVs | placed **in the C-130's hold**, rigged (`deRigSeconds` 30 — the scenario setting) |
| squad Alpha | the unit + its nine men placed **aboard the C-130**; its **plan**: Jump → Rally at the vehicles → Mount → Drive to the dismount point → Dismount → Clear the house |
| the house | two Red defenders inside |

### 11.6 The scenario — `ab-c130-heavy-drop-raid` *(R = realism, strict; F = feature; O = outcome band)*

| # | row |
|---|---|
| F1 | the C-130 reaches the initial point and flies the run-in straight and level (heading within 5°, height within 30 m of 400 m AGL, speed ≥ stall) |
| F2 | HMMWV 1, then HMMWV 2, then the nine men leave — in that order, at least 1 s apart, every one over the rear ramp (`near` the ramp opening as it exits) |
| F3 | both HMMWVs land intact (`Health` unchanged; landing speed ≤ 8.5 m/s), each within 150 m of its landing point |
| F4 | all nine men land within 300 m of the drop-zone point |
| F5 | the plan reaches task 3 (mount) only after both vehicles are de-rigged (≥ 30 s after their landing, men beside them) |
| F6 | all nine aboard the two HMMWVs, a driver and a gunner in each, before either moves |
| F7 | both HMMWVs stopped within 30 m of the dismount point |
| F8 | all nine dismounted there |
| F9 | the plan reaches task 6 (clear the house) |
| R1 | `never` a vehicle falling faster than 15 m/s once its canopies are out (no free fall to the ground) |
| R2 | `never` anyone or anything leaving the C-130 except over the ramp |
| R3 | `never` a HMMWV moving while rigged, or before everyone is aboard |
| R4 | the realism pack's rows in the house fight (no man upright in the open in an enemy's sight …) |
| O1 | the house cleared before T — a band, never blocking (R-3130) |

### 11.7 Tasks *(filed when the user approves §11.4; ⭐ the scenario FIRST)*

| # | task | done when | lean lane |
|---|---|---|---|
| H1 | ⭐ the scenario `ab-c130-heavy-drop-raid` and its cues (exit order, over the ramp, landing speed, plan task index) | committed, red for the right reason | aero |
| H2 | HD-2 the cargo descent (`CargoDrop`, the cargo `ParachuteDto`, landing judged by speed) | rails; F3, R1 | aero |
| H3 | HD-3 the HMMWVs in the C-130's hold and out over the ramp (CE-3623 for the C-130) | F2's vehicle half, R2 | aero (or terrain — the frames) |
| H4 | HD-7 the C-130's `AirDrop` task (the run-in, the CARPs, the initial point) and the aircraft's drop dispatcher with the manifest; `SquadAirborneExit` reduced to the squad's side, `ua-airborne-drop` still green | F1, F2 | aero (the plane, the dispatcher) + behaviors (the squad's side) |
| H5 | GP-1 the `AirborneJump` task (finishes on landing) · GP-2 rally at the vehicles + de-rig (HD-5) | F4, F5 | behaviors |
| H6 | GP-3 boarding fills the driver and gunner seats (measure first) · GP-4 `MountedMove` | F6, F7, R3 | behaviors |

### 11.8 Independent review `2026-12-22` — what changes *(spot-checked: `NedTkbCatalog.cs:2157` the C-130 has no flight, seats or brain · `BasicSquadSop.cs` "Every live member aboard a vehicle → SquadRide" pauses the plan · `Embarkation.cs:664` a plain boarding "never takes a crew seat")*

⭐ **These rows OVERRIDE §11.3–§11.7 where they differ.**

**Folded — corrections inside the approved idea:**

| # | finding | ⭐ the design now says |
|---|---|---|
| A1 | the C-130 (402) has no flight model, no seats and no brain — it cannot fly, carry men or run `AirDrop` (also blocks §10 S6) | a new task **H0**: the C-130 gets fixed-wing flight (stall, cruise), passenger seats forward of the platforms (≤ 12, the seat list), para-door and ramp anchors, and a brain |
| A3 | boarding never takes a driver or gunner seat, and `SquadEmbark` boards ONE vehicle — a 9-man squad would leave 6 behind and the plan would advance on the Failure | boarding splits by FIRE TEAM (leader + A team → HMMWV 1, B team → HMMWV 2), the driver and gunner taken with the existing `EmbarkNodeParams.Role`; the plan task has a give-up condition, never a silent advance |
| A4 | a released vehicle keeps `Aboard` and the carry keeps placing it in the hold — glued to the aircraft | the release is ONE command on the position owner: remove `Aboard`, slide the vehicle to the ramp's hinge, add `Descent{CargoDrop}` |
| A5 | where the dispatcher runs and how a release crosses nodes was unstated | the dispatcher is BRAIN-side (the bomb precedent); a new `ReleaseCargo` command carries the `RaisedAt` stamp and is applied with the CE-2180 catch-up; men keep their path (`DisembarkEntityCommand` → `StartDescentCommand`) |
| A6 | `ParachuteModel` would steer a round cargo canopy toward the vehicle's intent and read a person's canopy defaults | a `CargoDrop` branch: no slip, no intent; the cargo canopy figures on a **`CargoRig`** component on the vehicle (unmanaged, recorded: canopies, sink, rating, de-rig progress) |
| A7 | a canopy landing never records its speed — the 8.5 m/s rating is never judged | the touchdown vertical speed is recorded on `Descent`; a vehicle landing rule names the damage (mobility, Health) above the rating |
| A8 | while it carries `Descent` a landed vehicle is not a vehicle (boarding refused, "flying") | cargo's `LandingSeconds` is short (2 s); "rigged" is the `CargoRig`, never `Descent` |
| B2 | three owners for one stick (the manifest, `AirborneJump`, `SquadAirborneExit`) | the AUTHORED manifest on the C-130 is the only source; `AirborneJump` only WAITS until every man has landed and is out of his harness |
| B3 | `AirDrop`'s run-in reinvents `AirAttack` LevelBomb's (a plane told a point circles it) | the run-in REUSES `AirAttack`'s states (steer beyond, freeze the line, up to 3 passes); a missed release ⇒ another pass; the ramp opens 8 s before the first release; the task ends when the manifest is empty |
| B4 | "predict where the load lands" would be a second formula | ONE formula: `ReleasePoint.For` (per load's canopy) and the gate "the carrier is past R_i" — as the stick does today |
| B5 | a HMMWV drives without a driver (`NedTkbCatalog.cs:258-260`) | the "no move before everyone is aboard / while rigged" gate is explicit in the move step and the `CargoRig` (`CanMove` false while rigged) |
| B6 | the de-rig owner was unstated | the vehicle's own step advances `CargoRig` while ≥ 2 of its squad stand within 5 m (declared reads); 30 s in this scenario |
| B7 | rows not expressible | exit events recorded (the exit point and door); F5 / F9 read `field MissionPlanQueue.CurrentTask`; F1 an `AirDrop` state field; R3 the `CargoRig` |
| B8 | nothing draws three cargo canopies on a vehicle | task **H7**: ui (`DescentDraw`) and unreal-ig draw the cargo canopies; `DescentKind.CargoDrop` is a wire enum change |
| C | the ramp hangs open "to the ground"; 60 m/s is slow; the canopy cannot fail; a defender within 300 m dismounts the squad at the DZ | the ramp opens to LEVEL in flight; the run-in at ~67 m/s; a rail with a failed canopy (R1 must be able to fail); the house ≥ 500 m from the DZ |
| D | `ParachuteModel.Of` allocates per frame (a `record` copied) | fixed in H2 with a cached struct (the hot-path rule) |

**✅ The design-level points — APPROVED as leaned by the user `2026-12-22` (*"Approve and dispatch"*, R-4433):**

| # | point | lean |
|---|---|---|
| **R-1** (A2) | the squad's own "riding" reaction pauses its plan while everyone is aboard — the jump, the drive and the dismount would never run; the built answer one level up is `PlatoonConvoy` (orders the vehicles its squads ride, column, contact, remount) | ⭐ the plan moves to a body-less **platoon HQ** (TKB 305) with squad Alpha under it; task 4 is the built **`PlatoonConvoy`**, not a new `MountedMove` (⛔ withdraws GP-4) |
| **R-2** (B1) | §10 AB-7 (a plane `Drop` hold, `SquadAirborneExit` the jumpmaster) and §11 HD-7 (`AirDrop` + a dispatcher) are two release mechanisms for planes | ⭐ ONE: HD-7 — `AirDrop` sets the carrier's `Dropping` phase (so the SOP row keyed on it still works), AB-7's plane hold is retired, CE-13158 re-scoped into H4 |
| **R-3** (C) | real combination drops put the men out of the PARA DOORS, with a delay after the last platform so they do not meet its inflating canopies | ⭐ platforms over the ramp, men by the two para doors, ≥ 8 s after the last platform; R2 becomes "vehicles only over the ramp, men only by the doors" |

### 11.9 The tasks as dispatched *(`2026-12-22`, R-4433 — they replace §11.7)*

| id | task | done when | lane |
|---|---|---|---|
| **CE-13159** | H0 — the C-130 flies (fixed-wing params), seats ≤ 12 forward of the platforms, para-door and ramp anchors, a brain | a rail: it flies a route; men seated; anchors resolve | aero |
| **CE-13160** | ⭐ H1 FIRST — `ab-c130-heavy-drop-raid` (§11.6 as corrected by §11.8: men by the para doors ≥ 8 s after the last platform, the house ≥ 500 m from the DZ) + its cues | committed, red for the right reason | aero |
| **CE-13161** | H2 — `DescentKind.CargoDrop` (no steering), the `CargoRig` component, the touchdown speed recorded, the vehicle landing rule, short `LandingSeconds`; fix `ParachuteModel.Of`'s per-frame allocation; a failed-canopy rail | rails; F3, R1 | aero |
| **CE-13162** | H3 — the HMMWVs ride in the C-130's hold (CE-3623 for the C-130) and the `ReleaseCargo` command (remove `Aboard`, slide to the ramp hinge, start the descent) on the position owner | F2's vehicle half | aero |
| **CE-13163** | H4 — `AirDrop` (the `AirAttack` run-in states, passes, the ramp opened level 8 s before, sets `Dropping`), the brain-side dispatcher over the authored manifest (`ReleasePoint.For`, the CE-2180 catch-up), men by the para doors; `SquadAirborneExit` reduced; ⭐ absorbs CE-13158; `ua-airborne-drop` stays green | F1, F2, R2 | aero (the plane, the dispatcher) + behaviors (the squad side) |
| **CE-13164** | H5 — `AirborneJump` (waits until all landed and out of harness) · rally at the named vehicles · de-rig counted on `CargoRig` while ≥ 2 men within 5 m | F4, F5 | behaviors |
| **CE-13165** | H6 — the plan on a body-less platoon HQ above squad Alpha; boarding by fire team with the driver / gunner roles and a give-up; the drive by the built `PlatoonConvoy` | F6–F9, R3 | behaviors |
| **CE-13166** | H7 — the cargo canopies drawn: the editor (`DescentDraw`) and the IG (`CargoDrop` on the wire) | a frame rail; a NOTE back from unreal-ig | ui + unreal-ig |

### 11.10 CE-13166 (H7), the editor half — what `DescentDraw` draws for a `CargoDrop` *(ui; ✅ BUILT `2026-12-23` — as built below)*

📄 Mockup: [`cargo-canopies.svg`](cargo-canopies.svg) (`scripts/gen-cargo-canopies-mockup.py`).

📐 Today's round canopy (`DescentDraw.Canopy`): a `Cone` dome (10 m across, 2.4 m high), a `Cylinder` skirt band 0.4 m, eight `Stick` lines to the riser points, colour (92,100,64), lines (176,174,160) 2.5 cm. The cargo canopy reuses all of it.

| piece | proposed (⚠ drawing values, not a physics input) |
|---|---|
| three canopies | each 20 m across (a G-11 is ~30 m flat, about 20 m inflated), dome 4.8 m, band 0.8 m; centres 11.6 m out at 120°, rims touching, one ahead |
| lines | eight per canopy to ONE confluence point 5 m above the deck; four slings from it to the platform's corners |
| platform | 5.6 × 2.8 × 0.35 m under a HMMWV (4.6 × 2.2 m), with its honeycomb; sized from the carried vehicle's box, so a larger load gets a larger one |
| skirt height | 20 m above the deck |
| phases | as the personnel canopy: they grow from streamers while deploying, and collapse onto the ground behind the platform on landing |

**As built** (`DescentDraw.CargoCanopies` / `CargoPlatform` pure; `EntityBodyLayer3D.DrawCargoDrop` places them):

| descent / rig | drawn |
|---|---|
| `Exit` (on its rollers down the hold) | the platform only — the canopies are packed |
| `Deploying` | the three grow from streamers over `CargoDrop.OpenSeconds` (4 s) |
| `Canopy` | open, as the table above |
| `Landed` | they collapse behind the platform over 1.2 s, the lines and confluence coming down with them; gone when the descent is removed (`LandingSeconds` 2 s) |
| no descent, `CargoRig` touched down and not freed | the platform stays under it |
| freed (`DeRigged01` 1), or never dropped | nothing |
| `CargoRig.FailedCanopies` | the last N stay streamers |

⭐ Drawn before the screen-size band, so the canopies show when the vehicle is a few pixels; 0 B per steady frame. Rails: `Map3DFrameRail.CE13166_ACargoDrop_…` (red-proved), `Map3DTests.CE13166_CargoCanopies_…`.

### 11.11 CE-13159 (H0) — the C-130 flies *(`aero`, `2026-12-22`; build-state: BUILT, rail `CE13159_…`)*

| point | as built | why |
|---|---|---|
| flight | fixed wing: stall 50, cruise 150, bank 30°, climb 9 m/s, Vr 58, approach 65; the run-in's 67 m/s is 1.3 × its stall | public figures, rounded; ⚠ a mid-weight aircraft's runs |
| brain | `PlaneSop` (Airfields §19), the dispenser its only mount | it goes home like the other planes |
| seats | the twelve backend declared (CE-3622), now with PLACES: four along the left wall ahead of the platforms, eight on the flight-deck platform | 📐 two HMMWVs (4.6 m each) fill the hold from x −5.6 to 4.1 of its 6.5: the men cannot get past them, so the vehicles MUST leave first (R-3's order) |
| para doors | the hold template's openings 2 (left) and 3 (right), middle x −4.55, 0.9 m wide, 2.1 m high; exits `RopeAnchors` 0 / 1 just outside them | ⚠ PROVISIONAL. The NOTE's x −7.9 was for the hold before CE-12042: the hinge is now at x −5.6, so −7.9 is behind the aircraft's floor. unreal-ig's measurements replace it |
| ⛔ the doors have NO seat role | the NOTE asked for `Passenger` | a role opens its door for everyone who boards or leaves; parked, the sill is 1 m up. The drop opens them (CE-13163) |

### 11.12 CE-13161 (H2) — the cargo descent and `CargoRig` *(`aero`, `2026-12-23`; build-state: BUILT, rails `CE13161_…`)*

```mermaid
classDiagram
  class CargoRig { <<NEW component, recorded, saved, dtCargoRig 279>> sink · rating · failed canopies · de-rig time and progress · touchdown speed }
  class CargoDrop { <<NEW>> Start · the extraction, the canopies, the touchdown }
  class CargoRigSystem { <<NEW, on the motion node>> two men within 5 m free it }
  class Descent { <<existing, grows>> Kind CargoDrop }
  class ParachuteModel { <<existing>> hands a CargoDrop over }
  class CarKinematicsSystem { <<existing, grows>> a rigged vehicle stands still }
  ParachuteModel --> CargoDrop
  CargoDrop --> Descent
  CargoDrop --> CargoRig : the touchdown
  CargoRigSystem --> CargoRig : the progress
  CarKinematicsSystem ..> CargoRig
```
*What it shows: one component with one writer, the node that moves the vehicle; the brains only read it.*

```mermaid
stateDiagram-v2
  [*] --> Exit : released - its place in the hold is remembered
  Exit --> Deploying : clear of the ramp's lip, or its aircraft is gone
  Deploying --> Canopy : 4 s
  Canopy --> Landed : 8 m/s under three canopies
  Landed --> Rigged : 2 s - a vehicle again, but it cannot move
  Rigged --> Free : two men beside it for its de-rig time
```

| decision | reason |
|---|---|
| the de-rig runs on the motion node, not in the vehicle's brain (⛔ §11.8 B6) | one writer for the whole component and no message between brain and motion; ⇒ behaviors' CE-13164 only waits for `DeRigged01` = 1 |
| above the platform's 8.5 m/s: at least half its health (it will not drive), all of it at 1.5 × | A7 asked for a named rule |
| two canopies sink at 9.8 m/s, one at 13.9, none at 60 | the drag is the canopies' area; R1 can fail (C) |
| a load's place in the hold is kept in `Descent.Target` | a load means to land nowhere; measured each frame against a moving aircraft it slipped out in 0.1 s (the rail's first run) |
| ⚠ component ids: `CargoRig` took 501; only 504, 509 and 510 are left of 512 | the next lanes need a bigger table: for the coordinator |

### 11.13 CE-13162 / CE-13163 (H3, H4) — the hold, the release, the drop run *(`aero`, `2026-12-23`; build-state: BUILDING; rails `AirDropTests`, `CE13161_…`)*

```mermaid
classDiagram
  class AirDrop { <<NEW behaviour of the CargoPlane class>> the run · the dispatcher over the manifest }
  class LocomotionMoveTo { <<existing>> dropRun: true }
  class NavigationMode { <<existing, grows>> DropRun 11 }
  class FixedWingModel { <<existing, grows>> flies it as a point, reports Dropping }
  class ReleasePoint { <<existing>> one formula for every load }
  class Embarkation { <<existing, grows>> ExitIntoDescent with the time it was raised }
  class StartDescentCommand { <<existing, grows>> RaisedAt }
  class CargoDrop { <<existing>> Release - out of the hold }
  class DisembarkEntityCommand { <<existing>> JumpOut by a para door }
  class VehicleOpenings { <<existing>> the ramp and the doors asked open }
  AirDrop --> LocomotionMoveTo
  LocomotionMoveTo --> NavigationMode
  NavigationMode --> FixedWingModel
  AirDrop --> ReleasePoint
  AirDrop --> Embarkation : a vehicle - ExitKind.RollOut
  AirDrop --> DisembarkEntityCommand : a man
  AirDrop --> VehicleOpenings
  Embarkation --> StartDescentCommand : when another node owns its position
  Embarkation --> CargoDrop
```
*What it shows: no new message. A vehicle leaves by the road a jumper's descent already takes, a man by the road a dismount takes.*

```mermaid
sequenceDiagram
  participant A as AirDrop - the C-130's brain
  participant P as after the brains' phase
  participant O as the owner of the load's position
  A->>A: to the start of the run, or straight on when already on its line
  A->>P: 8 s before the first release - ramp and doors asked open
  loop the manifest
    A->>A: past this load's release point, and the gap has passed
    A->>P: release it
    P->>O: a vehicle - RollOut, raised at this time
    O->>O: no longer Aboard, CargoDrop from its place in the hold
    P->>O: a man - JumpOut, his landing point
  end
  A->>A: empty - done
```

| decision | reason |
|---|---|
| no new `ReleaseCargo` message (⛔ §11.8 A5) | `StartDescentCommand` already goes to the owner of a body's position; it gained `RaisedAt`, so a late order finds the load that far down the hold |
| off its line by more than 100 m at the first release point ⇒ round again, three runs at most | B3 |
| the men land on a 30 m ring round the point (golden-angle places) | any number spread evenly; their canopies fly them there |
| a layout door opens on a MOVING aircraft | the rule "no door opens on a moving vehicle" was for the bus; these are jump doors |
| a rigged vehicle still marks itself `Aboard` while it is held | held still by an early exit it never joined the hold, and the aircraft would have left it in the air |
| ⚠ NOT built: the ramp opening to LEVEL in flight | it turns to its one lowered angle (down to the ground); drawing only |
| `CargoRig` goes out while its vehicle is still CONSTRUCTING (`DroneStateEgressTranslator.FromBirth`, the CE-2210 rule) | a scenario writes it on the brain node, the motion node owns it; sent only when active, it never got there and the release was refused. Seen only on a cluster |
| an aircraft with a layout asks the terrain as itself (`TerrainWorld.Asker`, in `AirMotionSystem` and `DroneImpactSystem`) | its walls are terrain to everyone else: one step longer than its hold reached through them and destroyed it. Seen only on a cluster, whose first step is long; the editor steps 1.1 m |
| `SquadAirborneExit` does not start for a plane (`CarrierDropping`) | R-2. First flight: it took the aircraft's course for its drop leg and sent all nine men out at once |
| the dispatcher waits up to 5 s for a rigged vehicle standing in its hold to be `Aboard` | its own first step marks it. First flight: both were crossed off at the first instant |
| a plane whose drop run ended reports `Idle` | the phase `Dropping` stood on and kept everything keyed on it active |

### 11.14 CE-13164 / CE-13165 (H5, H6) — the platoon's ground plan *(`behaviors`, `2026-12-23`; build-state: BUILT — `ab-c130-heavy-drop-raid` passes every row)*

⭐ INVENTORY *(queries run `2026-12-23`)*: `search_code` `AirborneJump` → only the scenario and a name, no behaviour · `grep` `[Behavior(BehaviorNames.SquadEmbark|SquadDismount|ClearBuilding` → `Classes = InfantrySquad`, all three plays of `SquadManeuverRunner.Tick`, whose roster is the commander's OWN (a platoon HQ's members are squads) · `UnitRelayBehaviors.Relay` (CE-8307) → ⭐ the one relay: an order passed on to every child, done when none still runs it · `PlatoonConvoyBehavior.RiddenVehicle` → ONE vehicle per squad · `PlatoonConvoyParamsJsonDto` → a `Route` entity only (the scenario's `Destination` was not a field) · `CargoRigSystem` (aero, CE-13161) → the de-rig is BUILT on the vehicle's side · `EmbarkNodeParams.Role` (CE-2176) → the seat role exists, the `Embark` DTO did not carry it.

```mermaid
classDiagram
  class AirborneJump { <<NEW>> waits: every man under the unit down, out of any carrier }
  class SquadManeuverRunner { <<existing, grows>> TickOrPassDown }
  class UnitRelayBehaviors { <<existing, grows>> Relay by kind · RelayPlay by name }
  class AssembleAfterDrop { <<existing, grows>> Vehicles - a ring round each, done when none is rigged }
  class SquadEmbark { <<existing, grows>> Vehicles - one per fire team, a driver and a gunner each }
  class Embark { <<existing, grows>> Role }
  class SquadDismount { <<existing>> }
  class ClearBuilding { <<existing>> }
  class PlatoonConvoy { <<existing, grows>> every vehicle a squad rides }
  class CargoRigSystem { <<existing, aero>> }
  SquadManeuverRunner --> UnitRelayBehaviors : a unit over units
  AssembleAfterDrop --> SquadManeuverRunner
  SquadEmbark --> SquadManeuverRunner
  SquadDismount --> SquadManeuverRunner
  ClearBuilding --> SquadManeuverRunner
  SquadEmbark --> Embark : Role
  AssembleAfterDrop ..> CargoRigSystem : reads CargoRig
```
*What it shows: one new behaviour; every other step is an existing play that a platoon HQ passes down to its squads through the existing relay.*

```mermaid
sequenceDiagram
  participant H as Raid Platoon (HQ, the plan)
  participant S as squad Alpha
  participant V as HMMWV 1 / 2
  H->>H: AirborneJump - waits until all nine are down
  H->>S: AssembleAfterDrop {Vehicles} (passed down)
  S->>S: men round the vehicles as each lands
  V->>V: CargoRigSystem - two men beside it, 30 s
  S-->>H: done - all at their spots, none rigged
  H->>S: SquadEmbark {Vehicles} (passed down)
  S->>V: leader + first team -> HMMWV 1, the rest -> HMMWV 2, a driver and a gunner each
  H->>V: PlatoonConvoy - the column to the route's end
  H->>S: SquadDismount, then ClearBuilding (passed down)
```

| decision | reason |
|---|---|
| ⭐ a squad play given to a unit whose live roster is all units is PASSED DOWN: the same play, by name, with the same params, to every child, through `UnitRelayBehaviors` (one relay, CE-8307); done when no child still runs it | the plan sits on the HQ (R-1), the plays are squad plays; ⛔ not a second copy of each play at platoon level. Opt-in per play (`TickOrPassDown`): AssembleAfterDrop, SquadEmbark, SquadDismount, ClearBuilding — ⛔ never every play: platoon plays use the runner with squads as members on purpose |
| `AirborneJump` only waits (B2); a give-up after its time (0 ⇒ 900 s) | the manifest on the aircraft is the one source of who jumps |
| AssembleAfterDrop `Vehicles`: man i rallies round vehicle i mod n (4 m ring), sent there once he and it are both down; done when everyone holds his spot AND no vehicle is still rigged | B6: the de-rig is the vehicle's own step; the squad only has to stand beside it |
| SquadEmbark `Vehicles`: the roster split in contiguous groups, one per vehicle (a composed squad's order is leader, A team, B team ⇒ by fire team, A3); in each group the first man who is not the leader takes the driver's seat, the next the gunner's | A3; the leader never drives. Done when every man is aboard ONE of them; the existing time limit is the give-up |
| ⭐ **CE-18062** (`ship`, `2026-12-26`): the crew seats are handed out by ONE rule, for one vehicle as for several (`SquadEmbarkBehavior.SeatOf` / `NeedsCrew`) — a vehicle that declares crew seats, none of them held by somebody outside the squad, gets the squad's driver and gunner (only for a seat it has); a vehicle with any crew of its own, or a craft with a ramp, takes passengers only. SUPERSEDES "one vehicle keeps a plain boarding". Scenario `hv-squad-boards-one`, rail `CE18062_…` | one empty HMMWV was asked for five passenger seats and has three: two men stood beside it and `PlatoonConvoy` remounted for ever |
| the scenario drives a ROUTE (a route entity DZ → dismount point) | the built `PlatoonConvoy` reads only a route (§11.8 R-1 withdrew a new mounted move) |
| `PlatoonConvoy` orders every vehicle a squad rides | one squad in two HMMWVs; ⛔ before, only the first was recorded and the second stayed |
| ⛔ the new `vehicles` fields carry NO `[JsonIgnore]` | 📌 first live run: a `WhenWritingNull` ignore (to keep old JSON byte-identical) hid them from the scenario load's reference walk (`EntityRefRemap` skips an ignored member) — the GUIDs stayed unresolved, Alpha found no vehicle, rallied at its own centre and failed the boarding at once. Rail `CE13165_TheNamedVehicles_…` |
| F4 judged on the ground, not on `Descent.Phase == Landed` | that phase lasts the 2 s after each landing, so all nine are never in it at once over a minute of landings (checks.json, cross-lane) |
| measured live (probe, `2026-12-23`): `AirborneJump` ends at ~205 s with all nine down within 60 m of the point; the pass-down reaches Alpha with the HQ's params | the men leave ≥ 8 s after the platforms (~540 m on) and their canopies fly back to the ring |

### 11.15 CE-18061 — loading the hold in the editor *(`tutorial`, `2026-12-26`; build-state: BUILT, rails `CargoHoldTests`)*

📌 Found walking tutorial T10b: nothing in the editor could make a vehicle this aircraft drops. *Put aboard…* refuses a vehicle (a hold is no seat), and `CargoRig` was on no form.

⭐ INVENTORY *(grep, `2026-12-26`; the graph was indexing)*: `CargoRig` → 11 files, all simulation, wire or drawing, no editor · the hold's shape → `VehicleCabins.Of` / `FramePieces.Local` · one-step edits → `WorldUndoRecorder` (same label within 1 s joins)
· a component an author may add → any that an attribute targets (`ComponentEdits.Editable`).

![The Cargo hold list and the Time to free it row](../../blueprints/img/cargo-hold.svg)

```mermaid
classDiagram
  class HrotForms_CrewAndCargo { <<existing, grows>> Seats · Cargo hold · Device stations }
  class CargoHoldOps { <<NEW>> HasHold · Fill · FreeText · Load · Unload }
  class VehicleCabins { <<existing>> Of }
  class CargoRig { <<existing>> DeRigSeconds }
  class Edits { <<existing>> Submit }
  class AirDropBehavior { <<existing>> drops what stands in the hold and is rigged }
  HrotForms_CrewAndCargo --> CargoHoldOps
  CargoHoldOps --> VehicleCabins : the floor, up to the first stair
  CargoHoldOps --> Edits : add the rig, then the place - one label, one undo step
  Edits --> CargoRig
  AirDropBehavior ..> CargoRig : reads
```

```mermaid
sequenceDiagram
  participant A as Author
  participant F as Cargo hold list
  participant O as CargoHoldOps
  participant E as Edits
  A->>F: Load a vehicle... and click it
  F->>O: Load(aircraft, vehicle)
  O->>O: room on the floor? width? a ground vehicle?
  alt refused
    O-->>F: the reason, nothing changed
  else
    O->>E: AddComponent CargoRig
    O->>E: Write position and heading in the hold
  end
```

*What the picture shows that prose hides:* the list keeps NO state. What is loaded is read from where the rigged vehicles stand, which is also what the drop reads.

| decision | why |
|---|---|
| ramp first, then forward | the drop's order is the manifest's; a vehicle nearer the ramp has a clear way out |
| the floor ends at the first stair up | the C-130's flight deck: the hold's own data, not a number for this type |
| ⚠ moving the aircraft in Edit mode leaves its loads behind | they stand in the world, they are not passengers (§11.8 A4). Load last; the list then shows it empty |

