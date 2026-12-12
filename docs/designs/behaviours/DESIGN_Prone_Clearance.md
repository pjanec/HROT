<!--STATUS
state: LIVE
updated: 2026-12-12
build-state: BUILT (backend, CE-3568, R-3126) — S1 pure ProneClearance + S2 muscle systems / facing rungs / wire BUILT 2026-12-12; BUILT 2026-12-12 (S3 + the rest rule, §7 A-16) — see §7 AS BUILT
current-answer: §2 the decision, §3 the diagrams, §4 the decisions, §5 done-when — ⭐ AND §7 AS BUILT where it differs (the as-built wins; each superseded line below names its §7 row)
stale-below: nothing — new document
known-rot: none
known-conflict: none
related-designs:
  - ../../DESIGN_Decision_Layer.md — §3.3g OWNS the stance contract (the brain asks with StanceRequest, the muscle's StanceTransitionSystem performs it and reports StanceStatus); THIS document adds the muscle's clearance step inside that performance
  - ../../DESIGN_Weapon_Layers.md — W-14b–e OWNS the body's facing for an AIMED person (CarKinematicsSystem / BulletCharacterMotor turn him to the aim); THIS document adds the prone lie's yaw BELOW the aim and ABOVE the look
  - ../group-maneuvers/DESIGN_Defend_And_Attack_Position.md — §8c D-2b OWNS TerrainCoverProvider.SetBack (the "push a point back along its facing, keep it only where floor continues, nothing stands, no wall between" tests) that the push-back reuses
-->

# DESIGN — PRONE CLEARANCE: a man lying down at a wall is pushed back, turned along it, or stays crouched *(CE-3568)*

> 🔒 **User, `2026-12-12`:** *"when they go prone, they are so close to the wall, that when they lie down, their belly is where they had their legs before, and the
> body is peeking out of the wall on the other side … especially when the soldier is having his rifle"* · on the leans: *"pls write the design, measure whatever
> the pushback and the turn, they look like a good solution. The muscle is maintaining the movement model, so this might be the right place where it can happen."*

![prone clearance](prone-clearance.svg)

*What the picture shows that prose hid:* the prone body is not centred on the man — it reaches 0.6 m (head), 0.9 m (forearms) and ~1.2 m (rifle) AHEAD of his
position and 1.06 m behind. A crouched man 0.3 m off a wall (the navmesh edge) therefore lies with his head, arms and rifle through it — seen, and HIT, from the
far side. The three outcomes are drawn to scale from the same box table the hit model uses.

## 1. INVENTORY — what exists *(graph: `search_graph` `.*Prone.*`, `.*Stance.*`, `.*Posture.*`, `.*CoverPost.*|.*CoverPoint.*`, `.*(Facing|BodyYaw|TurnTo|LookAt|Heading).*(System|Dispatcher)`, `.*(Crowd|PathFollow|NavAgent|Steering).*System`; grep `Prone`, `CurrentStance =`, `AckVersion`, `Rotation =`; ⚠ coverage could not be checked — no `check_index_coverage` through the CLI)*

| what | where | role here |
|---|---|---|
| the Prone body boxes: head centre x = +0.48 (front +0.60), forearm L front +0.92, legs back −1.06; crouched / standing stay within ~±0.2 m | `FDP/Toolkits/Fdp.Toolkits/Physics/BodyParts/PersonBody.Tables.g.cs:89-100` | ⭐ THE footprint (the hit model and the block figure use the same table) |
| the hit model places those boxes from `SimTransform` (position + rotation) | `BodyPartHit.Placed` (`BodyPartHit.cs:34`), read by `Engagement.cs:198`, `BodyPartRay.cs:38,66` | ⇒ a head through the wall is HIT through it |
| the navmesh agent radius 0.3 m ⇒ a man can stand 0.3 m off a wall face | `RecastNavmeshBaker.cs:70` | the common case |
| cover points stand 0.75 m off the wall, facing it; stance from wall height | `TerrainCoverProvider.cs:23` (`StandOff`), `:180-184` | ⚠ the forearms (0.92) still cross at a post |
| `SetBack(world, point, metres, min)`: push back along the facing, kept only with floor (`HasFloor`), nothing standing (`Occupied`), no wall between (`SegmentBlocked` 1 m up) | `TerrainCoverProvider.cs:269-295` | ⭐ REUSED for the push-back (its private tests become shared) |
| `TerrainWorld.InsideFootprint(x, y, zLo, zHi)`, `SegmentBlocked(a, b)`, `SurfacesAt(x, y)` | `TerrainWorld.cs:792, 896, 739` | ⭐ the clearance test's queries |
| ⭐ **`StanceTransitionSystem`** — the ONE place a stance request is performed (intent version ≠ ack ⇒ start the transition through the animation backend) | `Hrot/Subsystems/Hrot.MuscleCharacter.Animation/Systems/StanceTransitionSystem.cs:28-89`, registered by `AnimationMuscleModule.cs:49` | ⭐ THE seam: every caller (≈10 behaviour nodes) passes through it |
| the brain's only way to ask: `StanceRequest.Set` (bumps the version only on a change) | `Hrot.MuscleCharacter.Animation/Stance/StanceRequest.cs` | unchanged |
| `StanceStatus` (muscle → brain, replicated) and its wire message `DdsStanceStatus` with a spare `ushort Pad1` | `StanceComponents.cs:58-90`, `AnimationDdsMessages.cs:95-107` | ⭐ `ProneBlocked` takes a byte of the pad — no wire size change |
| R-2037: the brain never reads world geometry; the muscle does | `docs/OVERVIEW_Behaviour_Building_Blocks.md:233` | ⭐ why the muscle, not the brain |
| the pose writer, FDP authority: most soldiers are `VehicleClass.Pedestrian` in **`CarKinematicsSystem`** (crowd enrolment skips entities with `VehicleState`, `NavigationIntentBridgeSystem.cs:549`); it reads the position and yaw back from `SimTransform` each tick (`:291`) and writes them (`:1019`) | `FDP/Toolkits/Fdp.Toolkits/CarKinem/Systems/CarKinematicsSystem.cs` | ⇒ a position / yaw written by another system SURVIVES unless a facing rule overrides it |
| its facing priority: **aim** (`WeaponPostureOf.TryAimPoint`, `:543-554`) > **look** for a standing man (`LookState`, `:556-570`) > a short step keeps facing (`:572-582`) > the path | same | ⚠ a one-off turn is UNDONE by the look target ⇒ the lie needs its own rung |
| the crowd path (`CrowdAgentUpdateSystem`) writes position only and syncs the crowd FROM `SimTransform` every update | `CrowdAgentUpdateSystem.cs:100-122`, `DotRecastDtCrowdProvider.cs:333-346` | a shifted position is adopted by the crowd |
| split authority (Stride): `BulletReverseSyncSystem` rewrites `SimTransform` from the body each frame; an EXTERNAL `SimTransform` write is detected and the body TELEPORTED to it (`SyncBodyToExternalPose`); an external rotation becomes a `ManualFacingHold` until aim / travel facing clears it; `BulletCharacterMotor` faces aim (`:213-229`) else travel (`:231-243`), never the look | `BulletPhysicsBodyService.cs:1144-1234`, `BulletReverseSyncSystem.cs:159-164`, `Stride/Hrot.Stride.Core/BulletCharacterMotor.cs` | ⭐ a muscle `SimTransform` write is honoured on both authorities (built for the editor's drag) |
| `UnderFireMove.CoverFacing` copies the cover direction but never turns the body | `UnderFireMoveSystem.cs:191, 259` | not a facing source |

**Design docs checked:** Decision Layer §3.3g *applies* (the stance contract this step lives inside) · Weapon Layers W-14b–e *applies* (the aim facing it ranks
under) · Defend/Attack §8c D-2b *applies* (SetBack, reused) · EQS v1.3 line 1320 / Defend/Attack line 73 *do not settle it* (cover stance by wall height, no body
length) · ⛔ searched `docs/` and `.dev/` for prone-near-wall clearance: none found.

## 2. The decision

⭐ **The muscle checks the lying body against the terrain when it performs a prone request, and resolves it in a fixed order: PUSH BACK (keep the facing) → TURN
along the wall (only when not aiming) → STAY CROUCHED.** The man's real position / yaw moves, so the picture, the hit boxes and the eye point agree. One pure
function computes it; one muscle system applies it; the two pose writers honour one new facing rung.

| the proven solution for this problem class | adopted / adapted / rejected, and why (measured) |
|---|---|
| a clearance sweep of the prone body before committing, then **push back** (Battlefield, PUBG, Hell Let Loose) | ✅ adopted — the box table is the footprint; `SetBack` already has the "is there floor and nothing behind" tests |
| **turn** to a heading that fits | ✅ adopted, ranked below the aim — the look rung would undo it (`CarKinematicsSystem.cs:556-570`), so the lie gets its own rung |
| **refuse** prone (stay crouched) — PUBG, Squad | ✅ adopted as the last resort, REPORTED (`ProneBlocked`) so the brain is not lied to |
| **root the prone animation at the chest** (the body extends backwards) | ⚠ adapted — moving the real position does it in the SIMULATION; an animation-only root offset would leave the hit boxes through the wall |
| **weapon pull-in** when the muzzle hits geometry (Tarkov, Insurgency) | ⏳ not needed for the prone case once the footprint includes the rifle; a general weapon-obstruction pose is a separate, render-side item |

**Rejected:** an offset in the PICTURE only — the hit model and the eyes stay through the wall · one check per behaviour that asks for prone (≈10 nodes) — ten
copies, and the next node forgets · a larger cover-point stand-off — does not help a man going prone where he stands, and a prone firing post behind a low berm is
meant to rest the rifle on it · the BRAIN deciding the shift — R-2037, the brain does not read geometry.

## 3. The structure

```mermaid
classDiagram
  class ProneClearance {
    <<Fdp.Toolkits/Physics/BodyParts, NEW, pure>>
    +Footprint(bool armed) BodyExtent
    +Resolve(TerrainWorld, Vector3 at, float floorZ, float yaw, bool aiming, ProneClearanceParams) ProneFit
    +Clear(TerrainWorld, Vector3 at, float floorZ, float yaw, BodyExtent) bool
  }
  class ProneFit { <<NEW>> Kind Fits|Pushed|Turned|Blocked  Vector3 Position  float Yaw  float Shift }
  class ProneLie { <<component NEW, unmanaged, recorded, muscle-owned>> Angle Yaw  Vector3 From  Vector3 To  SimInstant StartedAt  SimDuration Seconds  byte Active }
  class StanceStatus { <<existing, replicated>> +byte ProneBlocked NEW (in DdsStanceStatus.Pad1) }
  class StanceTransitionSystem { <<muscle existing>> prone request ⇒ ProneClearance.Resolve }
  class ProneClearanceSystem { <<muscle NEW>> slides From→To over the transition · re-resolves on an aim turn }
  class TerrainCoverProvider { <<existing>> +SetBack() · HasFloor / Occupied become internal static, shared }
  class CarKinematicsSystem { <<existing>> facing: aim > ProneLie.Yaw > look > step > path }
  class BulletCharacterMotor { <<Stride existing>> facing: aim > ProneLie.Yaw > travel }
  StanceTransitionSystem ..> ProneClearance
  ProneClearanceSystem ..> ProneClearance
  ProneClearance ..> TerrainCoverProvider : HasFloor / Occupied
  ProneClearance ..> PersonBody : the Prone box table
  StanceTransitionSystem --> ProneLie : writes
  StanceTransitionSystem --> StanceStatus : ProneBlocked
  CarKinematicsSystem ..> ProneLie : reads
  BulletCharacterMotor ..> ProneLie : reads
```

*What the class diagram shows that prose hid:* the footprint comes from the SAME table as the hit boxes (one source), the floor tests are `SetBack`'s (shared, not
copied), and the two pose writers each gain ONE read — no new owner of position or facing.

```mermaid
sequenceDiagram
  participant B as Brain (any node)
  participant T as StanceTransitionSystem (muscle)
  participant P as ProneClearance (pure)
  participant S as ProneClearanceSystem (muscle)
  participant K as CarKinematics / BulletMotor
  B->>T: StanceIntent Prone (version++)
  T->>P: Resolve(world, pos, floor, yaw, aiming)
  alt Fits
    T->>T: transition as today
  else Pushed (≤ MaxShift) / Turned
    T->>T: ProneLie {From = pos, To = fit.Position, Yaw = fit.Yaw, over the transition}, transition as today
  else Blocked
    T->>T: no transition · StanceStatus = Crouched, ProneBlocked = 1, ack the version
  end
  loop every frame while ProneLie.Active
    S->>S: SimTransform.Position = lerp(From, To, progress) (Bullet: teleport via SyncBodyToExternalPose)
    K->>K: facing: aim, else ProneLie.Yaw, else look
  end
  Note over S,K: prone and his AIM turns > 20° off the lie ⇒ S re-resolves for the aim yaw (push back) — none fits ⇒ he rises to crouch, ProneBlocked = 1
  B->>T: StanceIntent Crouched/Standing ⇒ ProneLie.Active = 0, ProneBlocked = 0
```

*What the sequence shows:* the brain's contract is unchanged (it asks, it reads the status); the only new thing it can see is `ProneBlocked`. The slide runs over
the transition's own seconds, so nothing pops.

```mermaid
graph TD
  BR[Brain node — behaviour trees, StanceRequest.Set] -->|StanceIntent replicated| MU
  subgraph MU[Muscle node — AnimationMuscleModule]
    ST[StanceTransitionSystem — Simulation, WhenTimeAdvances] --> PC[ProneClearanceSystem NEW — after ST]
    PC --> CK[CarKinematicsSystem — FDP authority pose]
    PC --> BM[BulletCharacterMotor + ReverseSync — Stride authority pose]
  end
  MU -->|StanceStatus + ProneBlocked, SimTransform replicated| BR
  ED[Editor single node / verify run] -.|same module, same order|.-> MU
  RP[Replay] -.|both systems skip, ProneLie recorded|.-> MU
```

*What the module diagram shows:* every host that performs stance runs the same module, so the clearance exists everywhere stance exists (by construction); in a
replay both systems step aside and the recorded `ProneLie` / `SimTransform` play back.

## 4. Decisions

| # | decision | why |
|---|---|---|
| PC-1 | ⭐⭐⭐ **the clearance runs in the MUSCLE, in `StanceTransitionSystem`, on every prone request** | 🔒 user; the one seam all callers pass; R-2037 |
| PC-2 | ⭐⭐ **the footprint = the Prone box table's extent** (+ the rifle when he carries a long weapon: from the right shoulder along the facing by the weapon's length, read from his weapon type; ⚠ ~1.2 m for an M4-class rifle is an ESTIMATE — the builder measures it from the TKB weapon length), half-width the table's, height band floor+0.05…floor+0.45 m | one source with the hit model |
| PC-3 | ⭐⭐ **`Clear`**: no `InsideFootprint(x, y, floor+0.05, floor+0.45)` at samples every 0.15 m along the centreline and both sides, and no `SegmentBlocked` along the centreline 0.25 m up (a thin wall between samples) | the queries `SetBack` and the cover provider already trust |
| PC-3 ⭐ **REST RULE (user ruling `2026-12-12`, §7 A-16) — supersedes the single band above for the arms and rifle** | ⭐⭐ the samples of the FOREARM + RIFLE part (from the FRONT OF THE HEAD BOX forward, `BodyExtent.RestFrom`) test the band from `floor + RestHeight` (= `EngineFallbacks.EyeHeightProne`, 0.35 m, `ProneClearanceParams.RestHeight`) instead of `floor + BandLow`, and the centreline segment of that front part runs at `floor + RestHeight` (not 0.25 m); head, torso and legs keep the full band | he rests his forearms and rifle on anything lower than his eye and aims over it: a berm ≤ 0.35 m is overlapped only by the arms / rifle ⇒ Fits; a taller obstacle (0.45 m) has the rifle INSIDE it ⇒ pushed back |
| PC-4 | ⭐⭐⭐ **order: Fits → PUSH BACK → TURN → STAY CROUCHED.** Push back = the smallest shift along −facing (0.05 m steps) up to `MaxShift` = 1.0 m whose footprint is `Clear` and whose spot passes `SetBack`'s tests (floor within tolerance, nothing standing, no wall between old and new spot) | 🔒 user: "the pushback and the turn look like a good solution"; push back keeps him watching the threat |
| PC-5 | ⭐⭐ **turn only when NOT aiming** (`WeaponPostureOf.TryAimPoint` false): try yaw ±90° (then ±60°, ±120°) at the current spot, then each with the push back; pick the first that is `Clear`, ties to the smaller turn | an aiming man must face his aim; a hiding man may lie along the wall |
| PC-6 | ⭐⭐ **facing rung**: `CarKinematicsSystem` and `BulletCharacterMotor` face **aim > `ProneLie.Yaw` (prone, Active) > look (> step > path / travel)**; the head still follows the look (`LookFollowSystem`, head yaw only) | measured: the look rung undoes a one-off turn (`CarKinematicsSystem.cs:556-570`) |
| PC-7 | ⭐⭐ **the shift is a real position change, slid over the transition's seconds** (`StanceTiming.Effective` of crouch→prone), written to `SimTransform`; on Stride the existing external-pose detection teleports the body each frame (`BulletPhysicsBodyService.cs:1144-1234`) | no pop; the hit boxes, eyes and picture agree |
| PC-8 | ⭐⭐ **Blocked ⇒ the muscle does not perform prone**: `StanceStatus.CurrentStance = Crouched`, `ProneBlocked = 1`, the version acked; the brain's intent stays Prone (it is the brain's) and is NOT re-tried until the intent changes or the man moves > 0.5 m | the brain reads the truth; no thrash |
| PC-9 | ⭐ **while prone, an AIM that turns > 20° off the lie re-resolves** for the aim's yaw (push back only — an aiming man is never turned away); none fits ⇒ he rises to crouch, `ProneBlocked = 1` | a man who starts firing toward the wall would otherwise put the rifle through it |
| PC-10 | ⭐ **`ProneLie` is unmanaged and recorded** (CLAUDE.md "NEW COMPONENTS"); both systems skip in a replay (`ReplayState.IsActive`) | replay plays the recorded pose |
| PC-11 | ⭐ **parallel rule**: both systems write only their own entity's `SimTransform` / `ProneLie` / `StanceStatus`; terrain reads are of data prepared before the phase | the per-entity rule |
| PC-12 | ⛔ **SUPERSEDED by the rest rule (PC-3 ⭐, §7 A-16)** — ~~the clearance's height band (≤ 0.45 m) only flags a wall the lying body would enter~~ (it flagged EVERY berm ≥ 5 cm, A-13) | ⭐ **a cover point's own prone post is unchanged (`StandOff` 0.75): behind a berm LOWER than his eye (≤ 0.35 m) he Fits and is not shifted (measured 0.10 and 0.25 m); behind one above his eye (0.45 m) he is pushed back** |

**Parameters** (`ProneClearanceParams`, engine defaults, TKB-overridable later): `MaxShift` 1.0 m · `Step` 0.05 m · `Band` 0.05–0.45 m · `ReAimDegrees` 20 ·
`MoveRetryMetres` 0.5.

## 5. Done when — rails + feature scenarios *(R-4277)*

**Rails** (pure, `ProneClearanceTests`): `Fits_InTheOpen` · `PushesBack_ByTheOverlap_AtAWall` · `NeverPushesThroughAWallBehind` · `Turns_WhenNoRoomBehind_NotAiming`
· `NeverTurns_WhenAiming` · `Blocked_InAnAlcove` · `FootprintIsThePersonBodyTable` (the extents read from `PersonBody`, not a copy) · `RifleLengthAddsToTheFront`.
**System rails**: `StanceTransition_Prone_AtWall_ShiftsAndSlides` · `Blocked_ReportsCrouchedAndProneBlocked_NoThrash` · `ProneLie_BeatsLook_NotAim`
(CarKinematics) · the Stride rail for the motor's rung · `Replay_PlaysTheRecordedLie`. Run under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` and the world guard.

**Feature scenarios** (`scenarios/tests/`, each a `description` What/Judge + `checks.json` expect rows):

| scenario | situation | expect rows (machine) |
|---|---|---|
| `bt-prone-wall-push-back` | a rifleman crouched 0.3 m behind a 2 m wall, fired on, goes prone | stance prone; his position ≥ 0.6 m further from the wall than before; ⭐ an enemy rifleman on the far side fires 20 rounds at the wall: **0 hits** on him |
| `bt-prone-wall-turn` | the same, a second wall 0.75 m behind him (a trench / alley) | stance prone; body yaw within 15° of the wall's line; 0 hits through the wall; his head still looks at the threat |
| `bt-prone-alcove-stays-crouched` | a 0.8 m deep alcove | stance crouched, `ProneBlocked` 1 for the whole run, no stance thrash (≤ 1 transition) |
| `bt-prone-berm-post` *(regression)* | a prone firing post behind a 0.45 m berm | stance prone at the post, NOT shifted (PC-12), he fires and hits |

⚠ If the expect grammar cannot read `ProneBlocked` or "hits on unit X", extend it (the training `instructor` row is the precedent) — ⛔ never a verdict from a log.

## 6. Where it is built

**Lane: behaviors** (the muscle animation module and the stance contract). ⚠ It touches `CarKinematicsSystem` (FDP toolkit, the pose writer), the Stride motor and
the `DdsStanceStatus` pad (a wire field inside existing padding — the integration suite `ClusterRunner.Integration.Tests` stance rows must be named in the gates,
CLAUDE.md gate contract row 8).

## 7. AS BUILT *(backend, 2026-12-12, CE-3568 S1 + S2 — prior text above is SUPERSEDED where a row here says so)*

| # | what the build did differently | supersedes |
|---|---|---|
| A-1 | **`ProneLie` lives in the FDP toolkit** beside `StanceStatus` (`FDP/Toolkits/Fdp.Toolkits/Tkb/Domain/StanceComponents.cs`, namespace `Hrot.MuscleCharacter.Animation.Components`), not in the muscle module — `CarKinematicsSystem` (FDP) reads it. **Id `GlobalComponentIds.ProneLie = 193`** (a toolkit hole measured free by `ComponentIdCatalogueTests`; the behaviors block 418–433 is full). `DataPolicy.NoScenario` (recorded, not saved) | §3 class diagram's home of `ProneLie` |
| A-2 | **Fields:** `Angle Yaw`, `Vector3 From / To`, `SimInstant StartedAt`, `SimDuration Seconds` (**0 once the slide finished** — the final position is written once, never again), `byte Active`, **`Angle ClearedYaw`** (the yaw the body was last checked clear for — written on EVERY resolved prone request, a Fits too with `Active` 0; PC-9 compares the aim against it) and **`Vector3 BlockedAt`** (PC-8 retry anchor). `AimYaw` / `HasAim` of §3 were never built | §3 `ProneLie` box |
| A-3 | **Replication choice (measured): `ProneLie` is NOT replicated, only recorded.** It is in the MuscleGround ownership group (`HrotOwnershipGroups`, beside `FrustrationTicks` / `WeaponMuscleState`: the muscle writes it on its node, no descriptor). The position / yaw it produces travel in `SimTransform`; the brain reads only `StanceStatus.ProneBlocked` | open question of the brief |
| A-4 | **`ProneBlocked` sits right after `Phase` in `StanceStatus`** (the struct stays 32 B — `Phase0ContractsTests.StanceStatus_LayoutSmall` pins ≤ 32; appended at the end it was 40). On the wire it is the first byte of the former `ushort Pad1` (`DdsStanceStatus`: `byte ProneBlocked; byte Pad1;` — a rail compares `Marshal.SizeOf` with the old layout); a change of it alone republishes (egress dirty trigger) | §3 / PC-8 "a byte of the pad" (same, placed precisely) |
| A-5 | **`LogicalStance.Of` reads `ProneBlocked`**: intent Prone + `ProneBlocked` ⇒ Crouched — otherwise the hit boxes, the eye and the fire chain (they read the brain's INTENT) would still put the prone boxes through the wall of a man the muscle refused. Not in the design; required by "the hit boxes, eyes and picture agree" | §2 |
| A-6 | **`ProneClearance` API**: `Resolve(world, at, floorZ, yaw, aiming, armed, in ProneClearanceParams)`, `Clear(world, at, floorZ, yaw, in BodyExtent, in params)`, `TryPush(...)`, `Footprint(armed)` (armed ⇒ the Prone table extent with the front lengthened to the rifle's muzzle; unarmed ⇒ `CivilianProne`). The extent is **`PersonBody.Extent(pose)`** (new: the boxes' rotated corners — one source with the hit model; measured prone front 0.884 m, back 1.06 m) and **`PersonBody.IsArmed`** (the `PoseOf` rule, extracted). **Rifle length: there is no weapon length in the TKB** (a mount's `MuzzleOffsetX` is the shot's muzzle offset) ⇒ named constants `RifleLength` 1.12 m (the drawn rifle, `BlockFigureWeapons`) and `RifleStockInset` 0.3 m ⇒ muzzle ≈ 1.2 m ahead; a weapon type carrying its length replaces them | PC-2, §3 `ProneClearance` box |
| A-7 | **Turn order** exactly PC-5 (±90°, ±60°, ±120° at the spot, then each with the push back); a turned lie pushes back along the NEW yaw | — |
| A-8 | **The refusal (PC-8)** is performed by one shared `ProneLieSupport.Refuse`: the backend is asked for Crouched when he is not already, and the status is written AT ONCE (`CurrentStance` Crouched, `Phase` Locked, `ProneBlocked` 1, `BlockedAt`) — the state reporter ends a transition only when the backend reaches the INTENT's stance (Prone), which a refusal never does. The same helper is the PC-9 "rise to crouch". The retry (moved > 0.5 m) is `ProneClearanceSystem` un-acking the version (`AckVersion = Version − 1`); `StanceTransitionSystem` resolves it again the next tick | PC-8 / PC-9 mechanics |
| A-9 | **Facing rung** built as designed: `CarKinematicsSystem` — the lie takes the `lookingPerson` slot (stationary pedestrian, below the aim, above the look); `BulletCharacterMotor` — `TurnBodyTo` (the aim code extracted, one implementation) for the aim, else for the lie (only when not moving) | PC-6 |
| A-10 | **Hot path**: `StanceTransitionSystem`'s per-frame `Query().Build()` is now cached per world (it allocated every frame); rails pin 0 bytes for both stance systems and for the pose writer with a lie (measured equal with / without it — the strict world guard's own bookkeeping is 56 B / frame, so the absolute-zero line is skipped under `HROT_WORLD_GUARD=1`) | PC-11 |
| A-11 | **Not covered:** the Edit mode (paused time) seeds a stance without the muscle (`FormAttributes.SeedStatus` — now also clears `ProneBlocked`), so a man seeded prone at a wall is not pushed back; a prone man who CRAWLS keeps the pose writer's travel facing (the lie rung applies only to a stationary man). The Stride body's teleport on a muscle `SimTransform` write (`BulletPhysicsBodyService.cs:1144-1234`) is relied upon, not run: the Stride rail runs the motor against a fake body service (the Windows session proves the real body) | PC-7 |
| A-12 | **S3 — the feature scenarios** (`scenarios/tests/bt-prone-wall-push-back` · `-wall-turn` · `-alcove-stays-crouched`) are authored for the editor verifier on `bt-range` with two 24 m concrete block obstacles (`TkbType 8808`, `ObstacleShape`) as the walls, an `Idle`-brained, hold-fire, immobile rifleman 'Prone Man' who is told to crouch (0.5 s) and — turned to face the wall at 3.0 s, because a man pressed to a wall is pushed out by the collision and turns away from it — to go prone (3.0 s), and an immobile `CombatPosture` 'Far Rifleman' shooting at the wall from 6 m beyond it. Judged by `field` rows over `StanceStatus` / `ProneLie` / `SimTransform` — **no grammar extension**. 📌 **Measured on the way:** a man cannot stand closer than ~0.6 m to a wall (the 0.3 m of the design's §1 is the navmesh agent radius; the collision pushes him out and turns him), so push-back starts at 0.6 m; a 0.75 m alley left no slack for his 0.62 m lying width (0.9 m now); and the Far Rifleman lies prone and aims at 0.5 m, so his rounds fly ABOVE a lying man — the "0 hits" rows are guards, ⛔ **they do NOT tell the fix from the bug** (red-proved: with the clearance off the position / `ProneLie` / `ProneBlocked` rows go red, the hit rows stay green). | §5 expect rows ("0 hits" as the proof) |
| A-13 | ✅ **RESOLVED by the rest rule (A-16)** — was: ⛔ `bt-prone-berm-post` NOT BUILT — PC-12 contradicts PC-3. Measured (`ProneClearance.Resolve`, armed, aiming, a 0.6 m wide berm, the man 0.75 m behind its face — the cover point's stand-off): berm heights 0.10 / 0.25 / 0.45 m are ALL `Pushed` by 0.5 m. The clearance band (floor + 0.05 … 0.45 m) is entered by any berm ≥ 5 cm, and the lying body's forearms (0.88 m) and rifle (1.2 m) reach 0.13 / 0.45 m past the 0.75 m post. PC-12 ("a prone firing post behind a low berm is NOT shifted, the rifle rests on it") needs a rule PC-3 does not have — e.g. the part of the footprint BEYOND the head (arms, rifle) tested at a band above the berm's top only when the berm is lower than the rifle's resting height, or a berm the cover provider marks as a firing rest. ⏭ Needs the user's call (a design question: *which* obstacle may a rifle rest on) — not decided here | PC-12 |
| A-14 | **Parallel read declarations (found by `stepped-hash.py --verify … --threads 1,4,8` with `HROT_READ_CHECK=1`, the first run threw):** `LogicalStance.Of` now reads another entity's `StanceStatus.ProneBlocked`, so `StanceStatus` is declared a tick-start read beside `StanceIntent` (`BrainReads.cs`, `WeaponDispatcherSystem.cs`). The same world then hashes EQUAL at 1, 4 and 8 threads | PC-11 |
| A-15 | `ClusterRunner.Integration.Tests/CompositionSnapshots/*.json` were ALREADY stale at the base (other lanes' systems / components: `RunTokenMarkSystem`, `MuzzleSweep`, `FlightLog`, `FlightSegment`, `HeatTrack`) — not re-captured here; this feature adds one system (`ProneClearanceSystem`, after `StanceTransitionSystem`) and one component type (`ProneLie`) to the editor, simhost, cgf, fused-server and player goldens | — |
| A-16 | ⭐ **THE REST RULE** (user ruling `2026-12-12`, resolves A-13): see PC-3 ⭐ / PC-12. Built as `BodyExtent.RestFrom` (the head box's front, 0.60 m — read from the table) and `ProneClearanceParams.RestHeight` (default `EngineFallbacks.EyeHeightProne`, one source). **Measured, a post 0.75 m behind a 0.6 m wide berm, armed, aiming:** 0.10 m ⇒ Fits · 0.25 m ⇒ Fits · 0.45 m ⇒ Pushed (0.5 m). Rails `RestsOnABermBelowHisEye_Fits` (red-proved by removing the rest band) and `ABermAboveHisEye_PushesBack`; scenario `bt-prone-berm-post` (0.25 m berm). ⚠ The scenario judges the post only (prone, not shifted within 5 cm, `ProneLie` inactive, `ProneBlocked` 0) — **NOT "he fires ≥ 10 rounds"**: a firing brain (`CombatPosture`) owns his stance and re-requests Crouched every tick, so the prone order does not hold; the firing-from-the-post claim needs a behaviour that holds prone and fires (not built) | PC-3, PC-12, A-13 |
