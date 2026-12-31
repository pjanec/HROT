<!--STATUS
state: LIVE
updated: 2026-12-18
build-state: READY-TO-BUILD — every decision APPROVED: TF-1′, TF-2′, TF-3, TF-4′, TF-6…TF-19 and the scenarios (R-4412, R-4413, R-4414); TF-5 resolved into TF-11…TF-14; independent review DONE (§11) — its corrections folded in; U-1 / U-2 APPROVED (R-4415); §12 stages and tasks — DISPATCHED: backend CE-13042…CE-13048, behaviors CE-13049…CE-13054; §13 the trench's default + a drone and infantry at once — APPROVED (R-4416), DISPATCHED: behaviors CE-13057, CE-13058; §14 the visuals (user: FIRST) — ui CE-13060, backend CE-13046 / CE-13045 / CE-13048 (re-ordered first, scope extended), unreal-ig CE-13061
current-answer: §14 the visuals (§14.3 CE-13046, §14.4 CE-13045 as built) — Unreal and the 3-D map (FIRST, user) · §13 the trench's default and two threats at once (R-4416) · §12 stages and tasks · §11 the independent review · §10 converging squads · §9 the user's review (TF-1 format, trench networks and bunkers, the defender's sixth sense, natural cover) · §2 module diagram · §3 classes · §4 TrenchClear · §5 TrenchDefend · §6 the hand-held jammer and direction finding · §7 decisions · §8 scenarios
stale-below: nothing
known-rot: none
known-conflict: the conversation the user brought (Gemini, unsourced) puts the grenade with man #1; the research (RUSI, sourced) puts it with #2 — TF-3 follows RUSI
related-designs:
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the buried side dugout and the trench tunnels (CE-3591); the side dugout's shape moves there
  - DESIGN_Combat_Ugv.md — combat ground robots: a robot post covering a trench, the robot assault on a bunker; the robot's control link priced like the hand jammer (R-4415)
  - ../../DESIGN_Vehicle_Breaching.md — §7.7 OWNS felling a lone tree (TreeDamage, the felled set, who fells); §14.3 here owns what it leaves lying
  - DESIGN_Earthworks_V_Trench.md — the V trench this fighting happens in: the board floor, the climb links (VT-3/VT-4), the fighting positions on the boards (VT-9); §11 OWNS the unfortified SIDE DUGOUT (CE-3590) beside the bunker here
  - DESIGN_Drone_War_Behaviours.md — the kill chain (§7) a direction-finding fix feeds; SkyWatch (§6.2) is the file's air-watcher; the jammer rule (§9) and the drone team post (R-4409)
  - ../group-maneuvers/DESIGN_Building_Clearing.md — OWNS the room-clearing drill (stack, #1/#2 entry roles, the grenade before entry, CB-6 intensity, the friend-in-radius rule) TrenchClear reuses
  - ../vehicle-tactics/DESIGN_FPV_Drone.md — §5a OWNS jamming (JammerDto, DroneJamming); §5f the fibre-optic share a jammer cannot touch
  - ../devices/DESIGN_Simulated_Devices.md — §3.10 OWNS carried devices (kit stations, DeviceEquip) the hand-held jammer is one of
  - ../air-attack/DESIGN_Radar_SAM.md — OWNS the side's direction finding (`EmitterLocatingSystem`, `RadarEmission`, CE-4617) the hand jammer's price reuses (§11.2 R-1)
  - ../../RESEARCH_Modern_Battlefield.md — "in a trench, the first man covers, the second throws grenades and the third covers the air" (L90); "an active jammer raises its own detectability, so it attracts direction-finding and strikes" (L167)
  - PLAN_Modern_Front.md — MF-6 (the trench assault), MF-2 (the kill chain), MF-3 (soldiers vs drones)
-->
# Trench fighting — clearing a trench, holding it, and the soldier's jammer

🔒 User, `2026-12-18`, bringing a conversation on trench combat: *"yes, write the trench fighting design. What about the jammers that are used by
soldiers? Maybe the jammer could be an equipment that the soldier from a trench can use at the cost of being tracked down and another drone sent if it
is used for too long."*

⚠ **The conversation ([INPUT_Trench_Combat_Conversation.md](INPUT_Trench_Combat_Conversation.md)) is unsourced input** (a chat answer, not evidence); every rule below says whether the research report supports it.

## 1. Goal

A player sees a trench fought for **as it is fought**: attackers file along the boards and clear it **corner by corner with a grenade first**; defenders
hold their bays with weapons on the corners, throw at a man who shows there, and help each other **along the trench, never over the top**. A soldier in
the trench may switch on a **hand-held jammer** when a drone comes for him — it downs a radio drone near him, and **the longer it transmits, the surer
the enemy is of where he is**, until a strike follows.

## INVENTORY *(queries run `2026-12-18`)*

| query | found |
|---|---|
| `search_graph .*(RoomClear\|Clear.*Room\|Stack\|Corridor\|HouseHunt\|Breach.*Room\|ClearBuilding\|Cqb).*` Class | `ClearRoomBehavior`, `ClearBuildingBehavior` (+ Params / Play / Blackboard), `StackAndRoomEntryManeuver` (`Squad/Maneuvers`) — ⛔ nothing for a trench |
| grep `BehaviorNames.cs` | `ClearRoom`, `ClearBuilding`, `ClearArea`, `EvadeGrenade`, `BoundingOverwatch`, `ShelterFromAir`, `EngageAircraft` |
| `DESIGN_Building_Clearing.md` §CB-6, CB-30 | a fragmentation grenade before entering a room thought to hold enemy (high intensity), never with a friend inside its lethal radius; stun / precision variants |
| `FightingPositions.cs` | bays every 2.5 m along a trench, facing each bank — the defender's places (FP-1, VT-9: on the boards) |
| `JammerDto.cs`, `DroneJamming.cs` | a TYPE carrying `JammerDto { RadiusM }` jams other forces' drones in its bubble, always while alive — ⛔ no on / off, no emission record |
| `search_graph .*(KitStation\|CarriedDevice\|Equipment\|Loadout\|Kit).*` Class | `CarriedDevices`, `DeviceEquip` (THE one API to give a unit a device), `AmmoLoadout` — a hand-held device is its own entity in his kit station |
| `TkbEntityTypes.cs` | `Ew_DroneJammer` 113 (a jammer HMMWV, 400 m), `Infantry_AntiDrone` 212 / 213 (the shotgun drone gunner) — ⛔ no hand-held jammer, ⛔ no direction finding |

## 2. Who runs what (module diagram)

```mermaid
graph TD
  subgraph BRAIN["Brain node - BrainPhase"]
    TC["TrenchClear (NEW, squad)"]
    TD["TrenchDefend (NEW, squad / section)"]
    RD["the room drill's pieces (existing: roles, grenade rule)"]
    JU["UseJammer (NEW, soldier)"]
    STAFF["StaffComposerSystem - reports, FireSupport (existing)"]
    HQ["SupportCommand -> DroneTeam (the kill chain, CE-13023)"]
  end
  subgraph SIM["SimHost / Perception node"]
    TS["TrenchSections (NEW): corners and junctions of each trench, served like fighting positions"]
    FP["FightingPositions (existing)"]
    DF["EmitterLocatingSystem (EXISTING, CE-4617): an emitter on for 30 s becomes a SPOT for the other side (§11 R-1)"]
  end
  subgraph MUSCLE["MuscleGround node"]
    DJ["DroneJamming (existing; prepared in the BRAIN pre-pass, BrainPhase.cs:116 — corrected §11)"]
  end
  TS -->|"replicated list / EQS answer (R-4405: no terrain read)"| TC
  TS --> TD
  FP --> TD
  TC --> RD
  JU -->|"switches his carried jammer"| DJ
  DJ -->|"emission time"| DF
  DF -->|"a contact in the other side's picture"| STAFF
  STAFF --> HQ
```
*What the picture shows that prose hid: the brain never reads the trench's shape — its corners come from the simulation like its fighting positions;
and the jammer's price is paid through the EXISTING report → FireSupport → drone team chain, not a second strike path.*

## 3. Classes

```mermaid
classDiagram
  class TrenchSections { <<NEW, Fdp.Toolkits/Terrain>> Of(world): corners + junctions per trench (from its line) }
  class FightingPositions { <<existing>> bays every 2.5 m on the boards }
  class TrenchClear { <<NEW behaviour>> Approach · Enter · File · HoldAtCorner · Grenade · Advance · Junction · Cleared }
  class TrenchDefend { <<NEW behaviour>> Hold · WatchCorner · Grenade · Reinforce · FallBack }
  class RoomDrill { <<existing pieces, Building Clearing>> entry roles · grenade before entry · friend-in-radius rule }
  class UseJammer { <<NEW behaviour>> Off · On · Cooldown }
  class HandJammer { <<NEW device type>> JammerDto RadiusM 150 · battery }
  class JammerState { <<NEW unmanaged component, replicated>> On · EmittingSeconds }
  class DroneJamming { <<existing>> bubbles of live jammers · +only when On }
  class EmitterFix { <<NEW>> emission time -> a fix (error shrinking) for the other side }
  TrenchClear ..> TrenchSections
  TrenchClear ..> RoomDrill : reuses
  TrenchDefend ..> TrenchSections
  TrenchDefend ..> FightingPositions
  UseJammer ..> JammerState
  HandJammer --> JammerState
  DroneJamming ..> JammerState
  EmitterFix ..> JammerState
```

## 4. TrenchClear — the attack, corner by corner

```mermaid
stateDiagram-v2
  [*] --> Approach
  Approach --> Enter : at the trench (rushes, smoke, covering fire)
  Enter --> File : jumped in over the edge (climb links, VT-4)
  File --> HoldAtCorner : the next corner or junction ahead
  HoldAtCorner --> Grenade : enemy thought round it, no friend in the radius
  HoldAtCorner --> Advance : known empty
  Grenade --> Advance : after the burst
  Advance --> File : round the corner, the section taken
  File --> Junction : a branch
  Junction --> Grenade : the branch first
  File --> Cleared : the trench's end, or its line held
  Cleared --> [*]
```
*What it shows: the corner is the trench's door — the same hold, grenade, enter rhythm as a room, so the drill is the room drill's pieces.*

| role in the file | does | basis |
|---|---|---|
| #1 | leads, covers ahead with his weapon | research L90 (RUSI): *"the first man covers"* |
| #2 | throws the grenade round each corner | L90: *"the second throws grenades"* (⚠ the conversation gives it to #1) |
| #3 | watches the AIR (SkyWatch, CE-13030) | L90: *"the third covers the air"* |
| the rest | watch the rear and the ground above the trench | the conversation |

### 4a Stage A — the way IN, built before backend's stage 1 *(behaviors, `2026-12-30`; handoff [Trench Assault](../../blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Trench_Assault.md))*

⭐ `TrenchClear`'s first three states (Approach · Enter · the jump in) need neither CE-13042 (the grenade check counts the earth) nor CE-13043 (trench
corners as EQS answers): they are built now, from existing pieces. ⛔ File · HoldAtCorner · Grenade-round-a-corner · Junction wait for CE-13043 — no
local stand-in (the handoff).

```mermaid
graph TD
  ATK["InfantrySquadAttack (EXISTING) - Order.Attack on a squad"] --> SM["SuppressAndManeuver (EXISTING) - base of fire + the assault element, to the threat"]
  ATK --> TC["SquadTrenchClearPlay (NEW) - runs after it, only when the threat holds a trench"]
  TC -->|"asks (SimHost answers, R-4405)"| EQ["FindFightingPositionNearPoint (EXISTING EQS) - free bays near the threat"]
  TC -->|"the grenade before entry"| GC["GrenadeCheck.Choose / Carried / SafeFor (EXISTING, the room drill CB-67..70)"]
  TC -->|"Hold + a HOLE post per man"| AT["CombatPosture post (EXISTING) -> Advance.MayClimb -> the climb mask (CE-13040, VT-4): how the defenders climb INTO their bays"]
  TC -. "waits for CE-13043" .-> FILE["File / HoldAtCorner / Junction (stage B)"]
```
*What it shows: the trench is found by the same bay ask the defence uses, the grenade by the room drill's own checks, the jump in by the hole post the
defenders already climb in by — the only new code is the play's order of steps. ⛔ A `JumpIn` flag on `AdvanceTo` was drafted and dropped: a second
way to the same climb (one implementation per concept).*

```mermaid
sequenceDiagram
  participant P as SquadTrenchClearPlay
  participant E as SimHost EQS
  participant T as No.2 (the thrower)
  participant F as the file
  P->>E: free bays near the threat (FindFightingPositionNearPoint)
  E-->>P: bays (none => not a trench: Success, the attack is done)
  P->>F: APPROACH - the whole file to a line 8 m short of the entry bay, square to it (the bound rushes and drops them under fire)
  P->>T: to the lip by the entry bay, then the grenade at the nearest defended bay (GrenadeCheck.SafeFor: no friend in its radius)
  T-->>P: thrown, then the bang (fuze + flight)
  P->>F: Hold, each on a HOLE post at a bay (No.1 the entry bay, the rest the next ones)
  F-->>P: No.1 in a fighting position (FightingPositionOccupant on him)
  P-->>P: stage B (CE-13043) or, until it lands, hold the entry bay and fight from it
```

| piece | where | rail |
|---|---|---|
| the play's entry: ask · grenade · jump in | `SquadTrenchClearPlay` (NEW, `Brains/TrenchClearBehavior.cs`) + `TrenchClearManeuver` (NEW phase table, kind 22) | the play's steps on a fake squad (SquadManeuverTests) |
| the grenade's throwing point | #2 throws from **8 m back** on the squad's side, the file holding where it is until the bang — an M67 is ~5 m lethal (`GrenadeRules.LethalRadius`); the friend check is the real one (`GrenadeCheck.SafeFor` → `GrenadeRules.Hurts`, which counts the earth since CE-13042, backend `2026-12-29`) | `CE13049_TrenchClear_AGrenadeAtTheEntryBay_*` |
| ⭐ APPROACH (added `2026-12-30`) | the first grenade step: the file closes up to a line 8 m short of the entry bay, 2.5 m apart, square to it, on the surface, before #2 throws; done at 5 m, given up after 150 s. 📐 measured on `front-trench-assault`: the squad attack's assault timed out phase by phase and handed over at 344 s with **no attacker within 60 m of the trench** — without this #2 walked 60 m up alone while the file waited | `CE13049_TrenchClear_AGrenadeAtTheEntryBay_*` (red-proved: the approach skipped) |
| stage B | §4b | — |

### 4b Stage B — corner by corner, AS BUILT *(behaviors, `2026-12-30`, on CE-13043's `TrenchAhead`)*

```mermaid
sequenceDiagram
  participant P as TrenchClearPlay (in the trench)
  participant E as SimHost EQS (TrenchAhead)
  participant L as No.1
  participant T as No.2
  P->>E: TrenchAhead from No.1 toward the threat, later on along the leg he turned onto
  E-->>P: the vertices ahead, one result per leg (Kind, heading in SignatureToken, nearest = highest Score)
  P->>L: AdvanceTo 9 m short of the corner, back along his leg (past an M67's 7.6 m lethal radius), KeepToWorks (the file to where he asked from)
  alt a man carries a grenade and the throw spares every friend
    P->>T: AdvanceTo a metre behind No.1, then a FRAGMENTATION grenade 3 m round the corner (GrenadeCheck.SafeFor, the earth counted, CE-13042)
    T-->>P: thrown, then the bang
  end
  P->>L: round the corner, 3 m onto the leg away from him (No.2 to the hold point)
  P-->>P: ask again (the END reached, no leg ahead, 12 corners or no answer: cleared, Success)
```
*What it shows: every corner comes from a fresh one-shot EQS ask from #1's position — no trench graph in the brain (R-4405) — and the throw is the
same grenade step the entry uses.*

| as built | |
|---|---|
| the steps | `TrenchClearPlay.InTrench` runs **inside `PhaseInTrench`** (Ask → ToCorner → Hold → CornerGrenade → Round → Ask … → Cleared), as the room drill runs its grenade inside a phase — the phase table is unchanged |
| the hold and the stack | ON the leg the file came by (its heading from the `TrenchAhead` answer): #1 9 m back from the corner, #2 a metre behind him (he throws from there), the rest 1.5 m apart, at most 7 m past the hold — and the friend check judges the throw against those points (as the room drill does its stack). ⛔ WAS: 9 m back along the line from #1 to the corner — 📐 logged: #1 1.2 m off the centre line ⇒ the hold 2.3 m off the trench, he climbed out and walked the top (the steer's row 2) |
| the stack ROUND the last corner (`2026-12-31`) | `AlongBack`: a hold or stack point further back than the leg is long runs on ROUND the corner the file last rounded, along the leg before it — ⛔ never straight on over the top. A leg shorter than 9 m + 2.5 m holds 2.5 m short of the corner instead of 9 m (`HoldShort`). 📐 `front-trench-junction` R2: a 9 m leg into the junction put the Automatic Rifleman's stack point past the bend, on the surface, and he climbed out to it. Rail `CE13049_TheStack_RunsRoundTheCornerTheFileRounded_NeverStraightOverTheTop` (red-proved both ways) |
| the FILE ORDER (`2026-12-31`) | `FileRank`: #1, then the BOMBERS (the men who carried a frag grenade when the clear started, by roster), then the rest — the drill's bombing party behind the lead. Fixed for the clear: the file never reshuffles as grenades run out |
| who is IN (`2026-12-31`) | `GotIn`: a man counts as in once seen in a fighting position, and stays counted (the occupant drops while he walks the boards between bays). A man still on the SURFACE in the trench phase gets the hole post at a bay (he climbs in) before his place in the file; only a man who is in throws round a corner or is left as the rear guard. 📐 `front-trench-junction` (traced): the B team — with the last grenade — stood on the surface 8 m off the trench for the whole clear (a walk along the boards never climbs in) and the junction went ungrenaded (J1). Rail `CE13049_AManStillOnTheSurface_ClimbsInFirst_ThenTakesHisPlaceInTheFile` (red-proved both ways) |
| the throw round a bend (`2026-12-31`, CE-2637) | the muscle's "clears" check now counts the ground ([Weapon Layers §5f](../../DESIGN_Weapon_Layers.md)): 📐 both junction grenades were thrown on a low arc through the bend's bank and burst on the earth 4 m short, the second within 5 m of the file (R3). Now the lob that clears the bank flies, or the throw is refused |
| ONE entry point | the file takes the bays within 6 m of the entry bay and stacks in them (⛔ WAS every bay within 20 m of the threat — 📐 men were posted round the next corner while jumping in) |
| the END | held short and grenaded like a corner, then entered — the clear ends AT the end bay (⛔ WAS: cleared from the hold point, its last 6 m never checked) |
| the leg | `PickCorner`: the nearest vertex at least 1 m off #1; of its legs, not the one back toward him (dot > 0.7), the one most toward where he is going; none left, or a `TrenchEnd` ⇒ he goes there and the trench is cleared |
| every corner | grenaded before it is rounded (`2026-12-30`, the realism steer row 1) — ⛔ WAS: only when an identified enemy was within 25 m of it; 📐 measured on `front-trench-clear`: with the remnant down or unseen the file rounded every corner blind |
| stuck | a step not done in 40 s ⇒ ask again from where he stands |
| the JUNCTION (`2026-12-30`, the realism steer row 4) | `PickCorner` marks the BRANCH — the leg on that is neither the one he came by nor the one taken (toward the threat) — and the corner grenade goes DOWN THE BRANCH first; past the junction the file's LAST live man (never #1, never the thrower) stays ON it as the rear guard: a Watch post there, his arc down the branch (±30°), until the clear ends. Rail `CE13049_AtAJunction_*`, scenario `front-trench-junction` (J1 / J2) |
| ⛔ not built | #3 SkyWatch in the file; the hold facing back once cleared; ✅ the corner grenade flies (`2026-12-31`): the thrower could not walk the boards to his throwing point — CE-2636, not his fight; `front-trench-clear` (3) and R1@(620,100) pass. ✅ R1@(635,110) too (`2026-12-31`): the corner thrower is the grenade carrier FOREMOST in the file and throws from HIS OWN stack point — a trench is one man wide; 📐 traced, the second Grenadier at the file's tail was sent to #2's stack point past four men and the step gave up after 30 s. `front-trench-clear` all rows PASS |
| rails | `SquadManeuverTests.CE13049_StageB_TheFileWalksTheTrench_CornerByCorner_ToItsEnd` (red-proved: the back-leg filter dropped ⇒ he turns back) |
| the attack runs it after the assault | `InfantrySquadAttackBehavior.BuildTree` | `front-trench-assault` rows 2 and 3 |

## 5. TrenchDefend — holding the trench

```mermaid
stateDiagram-v2
  [*] --> Hold
  Hold --> WatchCorner : an attacker in the trench system
  WatchCorner --> Grenade : an attacker seen or heard at the corner
  Grenade --> WatchCorner
  WatchCorner --> Reinforce : the neighbouring section is attacked and ours is not
  Reinforce --> WatchCorner : along the boards to its bays (never over the top)
  WatchCorner --> FallBack : the corner is lost
  FallBack --> WatchCorner : to the next corner back
```
*`Hold` is defined in §13.1 (R-4416). What it shows: every move the defence makes stays on the boards — the climb links stay closed for the defender (VT-4), which is what makes "help
from the neighbouring section" an inside-the-trench move.*

### 5a The build (CE-13358, R-4464) — the trench layer ON the squad defence, never a second defence *(behaviors, `2026-12-30`, ⏳ BUILDING)*

🔒 User `2026-12-30`: *"They keep moving in the trenches, they keep fighting inside the trenches"* · *"the defenders should be active … they should respond
and fight the attacker"* · *"if the attacker jumps in the trench behind their back … they should turn, they should feel him"*.

```mermaid
graph TD
  SD["SquadDefendPlay (EXISTING, CE-2275) - posts the men in the trench's bays (DefencePlan, hole posts)"] --> TL["TrenchLayer (NEW, in its Update) - when an attacker is IN the trench"]
  TL -->|"the posts nearest him keep fighting; the far ones"| RE["REINFORCE: move along the boards toward him (KeepToWorks)"]
  TL -->|"the man whose bay he reached"| FB["FALL BACK: to the next bay away from him (KeepToWorks)"]
  W["WatchCorner = TrenchAlert + FaceHeard (BUILT, 2b7c54daa)"] -.-> SD
  G["Grenade at a corner = HiddenTargetThrow (EXISTING weapon brain) - measured first"] -.-> SD
```
*What it shows: the only new code is the trench layer's two moves; turning to the corner and throwing round it are what every defender already does.*

| piece | lean |
|---|---|
| "an attacker IN the trench" | an identified enemy contact within 1.5 m of one of the squad's own trench posts (a bay — `Posts.Hole`), i.e. on the boards; ⛔ never the terrain |
| REINFORCE | the posts more than 12 m from him move to the free bays nearest him on the boards (each one bay apart), ⛔ never over the top |
| FALL BACK | a man whose own post he is within 3 m of moves to the nearest free post at least 5 m further from him |
| GRENADE | ⏳ measure `HiddenTargetThrow` in `front-trench-defend` first — build only what it does not do |

📐 **Measured `2026-12-30` (behaviors):** `front-trench-defend` baseline — D1 (never climbs out) ✅, the defence fights back (an attacker down at 14.75 s) ✅; ⛔ D2 (a
defender's grenade near an attacker) and ⛔ D3 (the next section reaches the first bend) red. ⚠ A first layer's rails passed with the layer REMOVED: a trace showed every move
was **`Flanked`** — the intruder stood outside the men's arcs, so each took his "alternate" post at once (a whole-squad shuffle round the bays, no direction).

| ✅ as built (`SquadDefendPlay.TrenchLayer`, run before `Flanked`; `b89fa1ad3`) | |
|---|---|
| "on our boards" | an identified, live contact within 1.5 m of one of the squad's own bays (`OnOurBoards`) — ⭐ `Flanked` LEAVES such a contact to the layer |
| FALL BACK | only the man NEAREST him, his bay within 3 m, to the nearest free bay ≥ 5 m further from him; ⭐ one fall-back per 10 s squad-wide (`TrenchFellBackAt`) — 📐 without it the next-nearest man went the next tick and the squad ran bay after bay |
| REINFORCE | men whose bay is > 12 m from him come to the free bay nearest him (never within 4 m, at least 3 m closer); at most 2 near him at once (a standing cap) |
| everyone else | holds his bay, his arc turned to face him |
| rails | `SquadManeuverTests.CE13358_AnEnemyInTheTrench_*` (fall back: nobody else moves; reinforce: nobody moves away) — red-proved (the layer removed ⇒ both red) |

⏳ Still red in the scenario: D2 / D3 — ⚠ the scenario itself needs fixing first (five attackers authored on ONE spot; the defenders start on the open ground, not in the
trench). D2: the weapon brain's `HiddenTargetThrow` needs a live NAMED contact; a man heard round a corner (TrenchAlert A) is anonymous by design — the next question.

✅ **As built, `2026-12-31` — `front-trench-defend` 4 / 4.** Three causes, each measured by trace: ① the scenario authored five attackers on one spot and the defenders off the trench
(fixed in the scenario); ② **a trench is one man wide** — the plan's greedy post pick sent men PAST squad-mates in their bays, every move answered *blocked*
(`DefencePostPicker.Untangle`, hole-to-hole posts only, the squared walk ⇒ the order-keeping assignment); ③ **no man could walk the boards at all** — CE-13003's 45° gait rule
read the V's cut UNDER the boards (CE-2636, the boards now exempt like a floor frame, `CarKinematicsSystem`). ⭐ D2 needed no code: an attacker within 6 m round a corner is heard
clearly (TrenchAlert B) ⇒ the weapon brain's existing `HiddenTargetThrow` throws, and CE-13042 lets the earth shield the thrower.


## 6. The hand-held jammer and direction finding *(the user's idea)*

📐 **Measured:** a jammer today is a TYPE that is always on (`JammerDto`, `DroneJamming.cs:13-40`); a soldier's equipment is a CARRIED DEVICE entity in
his kit station (`CarriedDevices`, `DeviceEquip`). ⇒ a hand-held jammer = **a device type carrying `JammerDto`**, given to a soldier the usual way.

```mermaid
sequenceDiagram
  participant S as soldier (UseJammer)
  participant J as his hand jammer (JammerState)
  participant DJ as DroneJamming
  participant F as EmitterFix (the other side's direction finding)
  participant ST as the other side's staff
  participant H as SupportCommand -> DroneTeam
  S->>J: ON (an FPV identified, closing on him)
  J->>DJ: a 150 m bubble: a RADIO drone inside loses its link (a fibre one does not, CE-13022)
  loop every second it transmits
    J->>F: emission time grows
  end
  F->>ST: past the fix time: a contact at his place (error shrinking the longer he transmits)
  ST->>H: FireSupport on it (the kill chain, CE-13023)
  S->>J: OFF (no drone sensed for 20 s) - the emission time decays
  H-->>S: after the strike delay, a drone comes for the fixed spot
```
*What it shows: the price the user asked for comes out of time alone — a short burst is safe, a long one is a fix, and the strike is the ordinary
kill chain; switching off early is the soldier's real choice.*

| rule | lean (design values to tune) | basis |
|---|---|---|
| the device | `HandJammer`: `JammerDto` radius **150 m**, a battery (~30 min of transmission), carried in a kit station | the vehicle jammer is 400 m; a hand-held one is smaller |
| on / off | `JammerState { On, EmittingSeconds }` (unmanaged, replicated); `DroneJamming` counts a jammer only while **On** (a type with no `JammerState` stays always on — the vehicle) | one jamming rule |
| when he uses it | `UseJammer`: ON when an identified drone is attacking him or his group (DW-5 `AttackingMe`); OFF 20 s after the last THREATENING contact (⭐ CE-6620, `2026-12-24`, ui — as-built: `UnderAttack(seenWithin: 20 s)`, the ON rule's own question; ⛔ was *any* air contact, so a recon drone circling over the trench held the jammer on for good — the long burst the direction-finding price forbids, found by tutorial M3) | the research's "report, do not shoot" — the jammer is the other answer |
| the fix | **EmitterFix**: the other side gets a contact at the jammer once it has transmitted **~60 s within 5 min**; the error starts ~300 m and shrinks to ~30 m by ~3 min; off, the count decays | research L167: *"an active jammer raises its own detectability, so it attracts direction-finding and strikes"*; the conversation: a fix "within minutes" |
| who finds it | a **side-level setting** (the scenario's "enemy EW direction finding: on / off, fix time, accuracy") — no direction-finding entity in this slice | ⏭ later: a DF team entity that can be found and killed |
| every jammer | the SAME emission rule for the vehicle jammer and the drone team post's jammer | one rule, R-4409's post included |

### 6a AS BUILT — CE-13044 the hand jammer *(backend `2026-12-21`; ⛔ the table above is SUPERSEDED by R-1 where they differ)*

```mermaid
classDiagram
  class JammerDto { <<existing, extended>> RadiusM · Satcom · +StartsOn }
  class RadarEmission { <<existing, the ONE emission record>> Mode +Jam · EmitterClass +Jammer · RangeM · OnSince }
  class JammerEmissions { <<NEW static>> Transmits(jammer) · Switch(jammer, on) SERIAL }
  class JammerEmissionSystem { <<NEW, CGF pack, brain group>> a StartsOn jammer with no record starts transmitting, once }
  class DroneJamming { <<existing>> counts a jammer only while it Transmits · downs own side too unless Deconflicted }
  class EmitterLocatingSystem { <<existing>> 30 s ⇒ SPOT · a Jammer is a contact, no equipment }
  class FibreOpticShare { <<existing World Environment>> Share · +Deconflicted }
  class HandJammer { <<NEW device 652>> 150 m · StartsOn false }
  JammerEmissions --> RadarEmission : writes
  JammerEmissionSystem ..> JammerEmissions
  DroneJamming ..> RadarEmission : reads Mode
  DroneJamming ..> FibreOpticShare : reads Deconflicted
  EmitterLocatingSystem ..> RadarEmission : reads
  HandJammer ..> JammerDto
```
*What the picture shows: no second jammer state — the record a radar already writes carries the jammer too, so ONE direction finding locates both.*

| design said | built | why |
|---|---|---|
| `JammerState { On, EmittingSeconds }` · `EmitterFix` | ⛔ dropped (R-1): the jammer writes `RadarEmission` with the new `RadarMode.Jam` and `RadarEmitterClass.Jammer`; `JammerEmissions.Switch` is the one writer (serial — a behaviour calls it from `BatchContext.Later`, R-5) | one emission record, one direction finding |
| "a type with no `JammerState` stays always on — the vehicle" | `JammerDto.StartsOn` (default true): `JammerEmissionSystem` gives a live `StartsOn` jammer its record ON once; a record already there (switched off) is never overridden; the hand jammer starts silent. A world that does not register the record keeps every jammer on (unit worlds) | every jammer through the same rule (§6 "every jammer") |
| a jammer is located after ~60 s | the existing 30 s (U-2); the SPOT is a contact at its place with NO equipment (never air defence) — ⚠ the equipment byte has no free bit (the wire's IDL enum is a signed byte, 128 refused by the code generator) | one rule |
| a jammer is no radar | `RadarEmission.IsRadar` (Search · Track): the radar sensor (`RadarEmissions.IsOn`) and the warning receiver ignore a jammer | an aircraft's RWR does not warn of a jammer |
| U-1: a jammer downs EVERY radio drone, own side's too, unless "coordinated" | ✅ `DroneJamming.InBubble`; the scenario switch is `FibreOpticShare.Deconflicted` — the World Environment's ONE component for the scenario's EW settings (the fibre share and the deconfliction are read together by `DroneJamming`'s pre-pass); ⚠ not for want of an id: `ComponentIdCatalogueTests` lists 26 free on `backend` (`2026-12-21`) | the research (L76, L167) |
| `HandJammer` device | `Device_HandJammer` **652**: a carried device (`DevicesFolder`, look `Box`), `JammerDto` 150 m, `StartsOn` false; ⏭ no controls of its own — behaviors' `UseJammer` (CE-13053) switches it | — |
| the fix goes through the kill chain | ⏭ the jammer's SPOT reaches the top commander's picture; whether the staff answers it with FireSupport is behaviors' (CE-13053 / the kill chain) — [NOTE](../../blueprints/batches/NOTE_Backend_To_Behaviors_Hand_Jammer_Built.md) | the play is behaviors' |

**`UseJammer` as built (behaviors `2026-12-22`, CE-13053):** ⭐ not a behaviour that replaces his task but a SERIAL per-soldier system,
`UseJammerSystem` (CGF pack, after `UnderFireMoveSystem`): a man whose carried device (`PassengerBuffer` occupant with `DeviceInfo`) is a jammer
switches it ON when an identified drone he remembers is attacking him or a man of his squad (⭐ R-15000, `2026-12-22`: an FPV closing on him inside 150 m whatever its line, `AirThreat.FpvClosing`; a bomber hovering over him, `AttackingMe` — never a recon drone,
never rotors only heard; ⛔ SUPERSEDED: `AttackingMe` alone, whose 10 m line-of-flight test holds only in an FPV's last second) and OFF once nothing has been in the air for 20 s (his memory's newest air sighting). ⭐ No state of its own: "on" is the
jammer's emission record (`JammerEmissions.Transmits`), so ONE writer (`Switch`) — serial, as R-5 requires. ⛔ Rejected: a BTree `UseJammer`
behaviour (Off · On · Cooldown in §3) — it would replace the task the man is on (firing from his bay) instead of running beside it.
⏭ Not built: the staff answering the jammer's SPOT with FireSupport (the kill chain) · ~~the feature scenario `front-jammer-burst`~~ (written; red). 📐 `2026-12-22` (drone lane): with a squad's sky watcher the FPV is identified 14 s before it bursts, yet the jammer comes on 1.25 s before: `AirThreat.AttackingMe`'s 10 m line-of-flight test holds only once a level-flying FPV noses down ⇒ the trigger, not the identification, is late ([STATUS](../../blueprints/batches/STATUS_Drone_Queue.md) §2; decided: R-15000).
Rail `AirDefenceNodesTests.CE13053_UseJammer_OnWhenADroneDivesAtHimOrHisSquad_OffTwentySecondsAfterTheLastAirContact`.

Rails: `AirAttackNodesTests.CE13044_AHandJammer_JamsOnlyWhileSwitchedOn_ThroughItsEmissionRecord`, `CE7014_…` (U-1 rows: own side jammed, deconflicted spared),
`SquadManeuverTests.CE4617_…` (a jammer located as a contact), `NedTkbBuilderCombatTests.CE13044_TheHandJammer_…`.

## 7. Decisions — ✅ approved (TF-1/2/4 as revised in §9; TF-5 resolved by TF-11…TF-14)

| # | decision | lean | rejected |
|---|---|---|---|
| **TF-1** | the trench's corners and junctions reach the brain as a list the simulation serves (`TrenchSections`, like fighting positions) | R-4405: no terrain read in a brain | the brain walking the trench's polyline |
| **TF-2** | `TrenchClear` reuses the room drill's pieces (roles, the grenade before entry, the friend-in-radius rule, CB-6 intensity) | one drill, two kinds of door | a second clearing implementation |
| **TF-3** | the file's roles: #1 covers, #2 throws, #3 watches the air | the research (sourced) over the conversation | #1 throws (the conversation) |
| **TF-4** | `TrenchDefend`: hold the bays, watch the nearest corners, grenade at a corner, reinforce ALONG the trench, fall back corner by corner | the conversation; the trench route (CE-13016) | reinforcing over the top |
| **TF-5** | the approach: the existing rushes and bounding overwatch; smoke where the squad carries it | ⛔ smoke not measured — checked when built | — |
| **TF-6** | the hand-held jammer is a carried DEVICE with `JammerDto` and an on / off state | the devices' one API | a soldier type that jams |
| **TF-7** | the price of jamming = an emission time that becomes a direction-finding fix, fed into the existing kill chain | the user's idea; L167 | an instant fix · no price |
| **TF-8** | direction finding is a side-level scenario setting in this slice | small; a DF team entity later | — |
| **TF-9** | the jammer downs RADIO drones only — a fibre FPV flies through it | CE-13022's share | — |
| **TF-10** | owners: backend — `TrenchSections`, the hand jammer device + `JammerState` + `DroneJamming` on / off, `EmitterFix`; behaviors — `TrenchClear`, `TrenchDefend`, `UseJammer` | as the lanes own them | — |

## 8. Scenarios

| scenario | proves | rows |
|---|---|---|
| `front-trench-clear` | TrenchClear | the squad files along the boards · a grenade bursts round each corner BEFORE the first man passes it · no friend within its radius · the branch is grenaded before the file passes the junction |
| `front-trench-defend` | TrenchDefend | defenders stay on the boards (never climb out) · a man at a corner is grenaded · the next section moves along the trench to help |
| `front-jammer-burst` | UseJammer + DroneJamming | an FPV diving at a man with a jammer loses its link and falls short · he switches it off within ~20 s of the last drone · no fix (short burst) |
| `front-jammer-tracked` | EmitterFix + the kill chain | a man who keeps his jammer on for minutes is fixed and a drone comes for his spot after the strike delay · the man who switched off early is not struck |
| `front-jammer-vs-fibre` | TF-9 | a fibre FPV flies through the bubble and hits |

## 9. The user's review `2026-12-18` — four points answered

🔒 User: *"'The AI gets each trench's corners and junctions as a ready-made list …' — yes, but how? be more specific please. What format etc."* ·
*"trenches might have bunkers (we should extend our trenches to support those), there the building clearing would fit. But how would it to a 'trench
network' where there are no small rooms but possibly long branches?"* · *"TF-4: ok, just we might need something like the 6th sense for entering a
trench segment … to get the defender a chance to aim the weapon at expected point of arrival of the enemy"* · *"TF-5: ok, check what is missing; also in
Ukraine tree lines … lots of fallen trees and ground features counting as natural cover - and hrot likely does not remember fallen trees or they do not
count as cover … also burnt tree instead of those with leaves - much less cover"* · TF-3, TF-6…TF-10, the scenarios: *"OK"*.

### 9.1 TF-1 — the format: an EQS answer, one result per corner, packed like the acquisition bits

📐 **Measured:** the brain already gets fighting positions this way — the cover database (`TerrainCoverProvider`, built from the terrain world on the
Perception / SimHost node) holds 28-byte `CoverPoint`s (`CoverPoint.cs:14-52`: position, a 2-D direction, quality, stance, `CoverKind` — `Cover`,
`WindowFiring`, `FightingPosition`), and the brain asks an EQS template (`FindFightingPosition`), whose answer is a list of 32-byte `EqsResult`s
(`EqsComponents.cs:18-45`: entity, position xyz, score, a 16-bit `Flags` + `FlagsMeaningful`, the stance byte, the cover-kind byte). ⚠ An
`EqsResult` carries NO direction — and a precedent packs extra data into `Flags`: the sight test writes the clear body points into bits 8–14
(`Acquisition.Encode`).

| piece | the format (lean) |
|---|---|
| the source | `TrenchSections.Of(world)` — ONE derivation from the trench features' lines (as `FightingPositions.Of`), on the node that holds the terrain; a scenario trench and a base-terrain trench alike (VT-8) |
| new cover kinds | `CoverKind.TrenchCorner` (3) · `TrenchJunction` (4) · `TrenchEnd` (5) · `BunkerDoor` (6, §9.2) |
| one point per LEG leaving a vertex | a bend gives 2 points (one per leg), a T junction 3, an end 1 — each `CoverPoint` at the vertex ON THE BOARDS, `Direction` = the way that leg goes |
| the question (two EQS templates) | `TrenchAhead(from, heading, maxM)` — the next vertices ALONG the trench in that heading, nearest first (the attacker's file) · `TrenchCornersNear(radiusM)` — the vertices within N m along the trench of the asker (the defender) |
| the answer (`EqsResult`, unchanged struct) | `Position` = the vertex on the boards · `Score` = metres ALONG the trench from the asker · `CoverKind` byte = the kind above · ⭐ `Flags` bits 0–9 = the LEG's heading, 0…1023 (0.35° steps), marked in `FlagsMeaningful` — the `Acquisition.Encode` precedent |
| what the brain then does | walks the trench by asking again from the vertex it reached — **no trench graph is replicated**, nothing is read from the terrain (R-4405) |

### 9.1a AS BUILT — CE-13043 trench corners as EQS answers *(backend `2026-12-30`; ⛔ where §9.1's table differs, THIS wins — §11.2 R-2 / R-3 / R-8 folded in)*

```mermaid
classDiagram
  class TrenchSections { <<NEW, Fdp.Toolkits/Terrain>> Of(world) cached per world object · Nodes on the boards · Kinds · EdgeA/EdgeB/EdgeLength · Into (a door) · Snap() · EncodeHeading/DecodeHeading }
  class FightingPositions { <<existing>> IsTrench() · BoardZ() }
  class TrenchPointsGenerator { <<NEW IEqsGenerator>> Question: Ahead / Near / Distance · walk along the legs, per-thread buffers }
  class TrenchAhead { <<NEW template>> MaxCandidates 16 · no tests }
  class TrenchCornersNear { <<NEW template>> MaxCandidates 16 · no tests }
  class TrenchDistance { <<NEW template>> MaxCandidates 1 · no tests }
  class CoverKind { <<existing enum>> +TrenchCorner 3 · TrenchJunction 4 · TrenchEnd 5 · BunkerDoor 6 }
  class EqsResult { <<existing, unchanged>> Score = reach - distance along · Kind · SignatureToken = the leg's heading }
  TrenchSections ..> FightingPositions : the one trench rule + board height
  TrenchPointsGenerator ..> TrenchSections
  TrenchAhead --> TrenchPointsGenerator
  TrenchCornersNear --> TrenchPointsGenerator
  TrenchDistance --> TrenchPointsGenerator
  TrenchPointsGenerator ..> EqsResult
```
*What the picture shows that prose hid: ONE network and ONE generator serve all three questions — the cover database is untouched (no trench point is stored there), and
the bays (`FightingPositions`) and the corners read the same trench rule and the same board height.*

| piece | as built |
|---|---|
| the network | every V trench (`IsTrench`) as a graph of its centreline vertices ON THE BOARDS; shared vertices merge (0.75 m); a trench END within 1.25 m of another's line becomes a **tee** on it; a bunker (template `bunker`) door within 3 m of a trench joins it by a spur (`BunkerDoor`, its heading INTO the bunker) |
| a vertex's kind | 1 leg END · ≥ 3 JUNCTION · 2 legs bending > 15° CORNER · straighter = walked through, never answered |
| the self | snapped onto the trench line within 2.5 m — out of a trench ⇒ no answer |
| `TrenchAhead` | the vertices along the trench in his heading (towards slot-1 point when the ask sets it, else his facing), branches included; standing AT a vertex (≤ 0.75 m) he leaves by its legs facing his way; never back by the leg he came (an end's only leg stays) |
| `TrenchCornersNear` | every vertex within the reach along the trench, both ways |
| `TrenchDistance` | ONE result at point 1 snapped onto the trench: distance along = `SearchRadius − Score` |
| the answer | one `EqsResult` per leg leaving a vertex: `Kind` = its kind, `SignatureToken` = the leg's heading (`TrenchSections.DecodeHeading`, angle from +X CCW in 65 536 steps — R-2, never `Flags`), `Score` = reach − distance along (nearest first — R-3); the templates run NO test |
| ⛔ not covered | the older Ditch-mode trench quads (one per segment, no line to join) — every current trench is a V |

✅ Rails `TrenchSectionsTests.CE13043_*` (7, over `front-trench-assault`'s zig-zag + a tee + a bunker; nearest-first red-proved; a warm ask allocates 0 B).

### 9.2 TF-2 revised — a trench NETWORK is cleared leg by leg; a BUNKER is a room

The room drill fits a room; a trench network has long legs and branches, not rooms. ⇒ two drills, the corner shared:

| part | how it is cleared |
|---|---|
| a **leg** (corner to corner) | #1 covers down the leg — a long straight leg is cleared by FIRE and observation, not grenades; the file moves up behind him to the next corner |
| a **corner** | the room drill's ENTRY pieces: hold, #2 grenades round it (never with a friend in the radius — CB-6), #1 rounds it and covers the next leg |
| a **junction** | grenade the branch NOT taken; post ONE man there covering it (rear guard) until the follow-on takes it; the file takes the branch toward the order's objective — ⭐ each junction costs a man ⇒ under three left in the file, the squad stops, holds and reports |
| a **bunker** on the trench | ⭐ a real room: the file reaches its door (`BunkerDoor` point) ⇒ hand over to the EXISTING `ClearRoom` drill (stack, grenade, entry) |

⭐ **Bunkers need terrain** (TF-11): a bunker = a ONE-ROOM building sunk to the board level with its door on the trench — the building machinery
(rooms, doors, the survey `ClearRoom` reads) unchanged. ⭐ **The drone team post (R-4409) IS such a bunker** — one bunker model for both.

### 9.3a The user, `2026-12-30` — the defender is never passive *(R-4464; folds into TrenchDefend, CE-13358)*

🔒 User: *"The defenders should be active, even in case when the attackers simply jump in to their range. That is likely something like the sixth sense
for the building clearing. They shouldn't be passive, they should respond and fight the attacker."* · *"The defenders might expect the attackers coming
along the line of the trench because they simply hear the fight that is happening in another segment of the trench … And also, if the attacker jumps in
the trench behind their back, that's another case for that. They should turn, they should feel him, not waiting for something else."*

| case | what the defender does | lean — the existing path (⏳ measured before it is built) |
|---|---|---|
| **A — the fight heard down the trench** | from his bay he turns to the nearest corner ON THAT SIDE along the trench (`TrenchCornersNear`, CE-13043), weapon up — the expected point of arrival — and fires the moment a man rounds it | the heard contact (shots and bursts are sounds already) → the corner on its side, through the building defence's sixth sense (CE-2588: face what he hears, the latch with hysteresis) |
| **B — an attacker lands in his section, even behind him** | he FEELS him: turns at once and fights, never waits for a sighting | the climb-in is loud and close: a sound at the landing point that every defender within a few metres hears ⇒ the same turn-to-the-heard swings him round. ⏳ measure whether a climb already makes a sound |

📐 **Measured `2026-12-30` (an Explore pass, every call site):** the building "sixth sense" is `RoomAlert` (`Fdp.Toolkits/Perception/Sensors/RoomAlert.cs`, muscle
side, rooms + walkable portals of `BuildingLayout`) → `AcousticPerception.Clear` writes ONE clear footstep contact at the enemy's TRUE position →
`WeaponPostureOf.FaceHeard` (the weapon brain's idle step, `WeaponDispatcherSystem.cs:245`) aims at the nearest clear contact ≤ 8 m, heard ≤ 1 s, radius ≤ 3 m
— ⛔ never one heard through an opening / round a corner (`Anonymous == 2`, CE-4666 D-8: "where to LOOK, not where he IS"), ⛔ never while `Fighting`.
⇒ ⚠ §9.3's "aims at the expected entry" was NEVER built (the doorway laid aim was parked by the user `2026-12-15`, AQ104 LA-1/LA-2). ⇒ ⛔ in a trench
nothing fires today: `RoomAlert` needs rooms.

| ⭐ the build (CE-13358) — ONE mechanism, the building's, extended | |
|---|---|
| **`TrenchAlert`** (NEW, beside `RoomAlert`, same shape: a struct from the listener's position, asked per heard enemy, no allocation) | on `TrenchSections` (CE-13043) — the trench graph on the node that holds the terrain (R-4405). The listener must be on the boards |
| B — an enemy on the boards (or landing on them) within **6 m** | a clear contact at his TRUE position (`Anonymous` 1) — `FaceHeard` turns the defender onto him |
| A — a MOVING enemy on the boards within **30 m along the trench**, round a corner | a contact AT THAT CORNER, marked round-a-corner (`Anonymous` 2) — the point he will appear at |
| **`FaceHeard`**, for a man holding a TRENCH fighting position only (`FightingPositionOccupant.Kind == Trench`, replicated — no terrain read) | ① aims at a round-a-corner contact out to 30 m (the user's A; ⛔ not in buildings, D-8 / the parked LA stay as they are) · ② a clear contact within **4 m** overrides `Fighting` — the man behind him beats the enemy in front (the user's B) |

### 9.3 TF-4 revised — the defender's "sixth sense" at a trench corner

📐 **Measured:** the building defence already has it — a posted defender faces what he HEARS and aims at the expected entry (`bd-sixth-sense-clear`,
`bd-sixth-sense-clear-known`; the latch with hysteresis, CE-2588, `DESIGN_Defend_And_Attack_Position.md` §as built; `StandardInputs.cs:331`).
⇒ the trench version, no cheating (he knows his own trench):
- **WatchCorner**: from his bay he aims at the nearest corner ALONG the trench on the threatened side (`TrenchCornersNear`), crouched with his weapon
  up — the expected point of arrival;
- an attacker **heard** in the trench (a grenade, steps, shots) ⇒ he turns to the corner on THAT side (the existing FaceHeard), and the latch keeps
  him from flipping between two corners.

### 9.4 TF-5 — what is missing for the approach and the tree lines

| need | today (measured) | gap ⇒ item |
|---|---|---|
| smoke for the approach | ✅ clouds block sight (`TerrainWorldQuery.cs:188` obscurant crossings); smoke rounds exist (artillery CE-7025, vehicle crews, `FireAtPointExecutor.RoundSmoke`) | ⛔ not measured whether a SQUAD throws its own smoke before a rush — checked when TrenchClear is built |
| **fallen trees as cover** | ⛔ a felled trunk is REMOVED — *"a felled trunk is gone for this view"* (`TerrainWorld.cs:982`, `:1173`, `StaticObstacles.cs:264`); the fall's direction IS recorded (`FallYaw`, CE-11110) | **TF-12**: a felled trunk becomes a LYING LOG (a low prism along its `FallYaw`, ~0.5 m high) — cover for a prone / crouched man, a small obstacle; and an authored *fallen trunk* feature for the logs a tree line already has |
| the cover database seeing new logs | ⛔ built ONCE per terrain load (`TerrainCoverProvider.cs:9-18`) | **TF-13**: a cell-local rebuild of the cover points when a solid appears (a log; the same need as rubble) |
| **burnt / leafless tree lines** | ⛔ no burnt or bare state — a wood's sight loss is fixed | **TF-14**: a FOLIAGE factor per wood / tree line (1 summer … ~0.3 bare … ~0.1 burnt) scaling its sight loss, with a scenario SEASON default — research: *"leaf fall exposes movement to drones"* (L39), burned windbreaks (L153); trunks still stop rounds |

| # | decision (lean) |
|---|---|
| **TF-1′** | the corner list = an EQS answer as §9.1 (new cover kinds, one point per leg, the leg's heading in `Flags` bits 0–9) |
| **TF-2′** | legs by fire, corners by the room drill's entry pieces, junctions with a rear guard (a man per junction), bunkers by `ClearRoom` |
| **TF-4′** | WatchCorner at the nearest corner on the threatened side + FaceHeard with the existing latch |
| **TF-11** | bunkers: a one-room building sunk to the board level, its door on the trench; the drone team post is one |
| **TF-12** | a felled trunk lies as a log (cover, a small obstacle); an authored fallen-trunk feature |
| **TF-13** | the cover database rebuilt per cell when a solid appears |
| **TF-14** | a foliage factor per wood (season / burnt) scaling sight loss |

## 10. Converging squads — not killing each other at the link-up *(user `2026-12-18`: "i guess that multiple squads are doing the trench cleaning from different branches; how can we avoid them killing each other when they finally meet?")*

📐 **Measured — today the engine cannot let them kill each other, by perfect knowledge:**

| rule | what it does | where |
|---|---|---|
| a man never fires THROUGH a friend | any other entity of his force with a collider on his line of fire holds his fire | `LineOfFire.cs:9-16` (CE-321) |
| a grenade is never thrown when a friend would be hurt | ANY living member of his FORCE, at its TRUE position, within the burst's reach and not shielded — the room drill and the hidden-target throw | `HiddenTargetThrow.FriendHurtByBurst`, `HiddenTargetThrow.cs:170-192` (CE-2452); `GrenadeRules.Hurts` |
| he aims only at an IDENTIFIED hostile | a contact is fired on once recognised as the enemy (the acquisition delay) | `DroneTargets` / the weapon brain's target memory |

⚠ That is **omniscient**: the thrower "knows" a friend he cannot see is round the corner. ⇒ squads meeting in a trench will not grenade each other —
but they also do nothing a player would recognise as the real procedure, and a real link-up is exactly where fratricide happens.

**How it is done for real** (⚠ general practice, not from the research report): each element clears only to a **limit of advance** (a named junction
or corner) agreed beforehand; the converging elements meet at a **link-up point**; the first to arrive **stops and holds**, the other approaches
with a **recognition signal** (a call and answer, a marker, a radio check) and only then they join; **nothing is thrown or fired past one's own
limit** without contact.

| # | decision — ✅ APPROVED (R-4414) | why |
|---|---|---|
| **TF-15** | ⭐ **the link-up procedure as behaviour**: a platoon-level `ClearTrench` play (as `ClearBuilding` assigns rooms) gives each squad its branch and a LIMIT — a trench point from `TrenchAhead` (§9.1) — and names the link-up point; a squad stops at its limit and HOLDS; the one arriving second halts one corner short, signals, and joins on the answer; **no grenade past its own limit** even with no friend in the burst | it shows the real procedure, and it holds even when the engine's knowledge is made realistic (TF-16) |
| **TF-16** | ⭐ **keep the engine's perfect friend checks as the safety net now**; ⏭ later a scenario setting *"realistic friendly fire"* that lets the grenade and fire checks see only friends the thrower KNOWS of (his squad, reported positions) — then a botched link-up can cost lives, as it does for real | the procedure first, the risk later and switchable; ⛔ never fratricide by accident of the code |

**Scenario `front-trench-linkup`:** two squads clear one trench from its two ends toward a junction · neither throws or fires past its limit · the
first to arrive holds · they join after the signal · no friend is hurt (a strict row) · the trench is cleared end to end.

### 10.1 Talking at the link-up — radio and shouting *(user: "do they communicate, like over radio? do we simulate something like that?" · "without comm they can't know who is waiting behind the corner and the tactics is throwing a grenade first" · "or maybe they shout?")*

📐 **Measured — both exist, one in each direction:**

| channel | what it carries today | where |
|---|---|---|
| **shouting** (callouts) | a man's combat calls to friends within **25 m** (grenade, man down, moving, covering, acknowledgements); silent when hidden on purpose or alone; **the enemy hears a shout**; the IG plays the voice line | `Callouts.cs:17-29` (CE-2372, AQ105); `Utterances.IsShouted` |
| **radio** (the command chain) | a unit's staff REPORTS UP to its superior (spot, contact, progress, fire support requests) after **3 s**, and ORDERS come down; a unit's radio can be cut (lost comms) | `StaffSystems.cs:36` (`ReportDelaySeconds`), `ReportInjection.cs:100-140` (CE-2295, CC-15) |
| squad ↔ squad sideways | ⛔ none — two squads know of each other only through their common superior | — |

⇒ the user's point holds: a squad at a corner does NOT know who is round it unless someone told it. The real answer is the three things below,
and the corner rule follows from what the thrower KNOWS:

| # | decision — ✅ APPROVED (R-4414) | why |
|---|---|---|
| **TF-17** | ⭐ **radio, through the platoon** — each squad reports PROGRESS up as it takes a corner (the existing progress report); the platoon's `ClearTrench` play knows both squads' last corners and ORDERS the leading one to HOLD when the other is within two legs of it | the real link: squads talk to the platoon, not sideways; no new channel — the report and the order exist |
| **TF-18** | ⭐ **shouting at the corner** — two new call kinds: a CHALLENGE ("who's there?") and its ANSWER (the agreed recognition word); a squad expecting friends shouts before rounding; an answer within earshot (25 m) ⇒ friends, join; ⚠ the enemy hears it too — a real risk the scenario can show | the existing callout policy, two more kinds |
| **TF-19** | ⭐ **the corner rule by knowledge**: grenade first round a corner (TF-2′) UNLESS the thrower knows friends may be beyond — his own limit is reached, the platoon told him the other squad is near, or he heard an answering call; then challenge, never grenade | the user's *"the tactics is throwing a grenade first"* stays the default; it is knowledge, not omniscience, that stops it |

⚠ With today's perfect friend checks (TF-16) a mistake still cannot kill a friend; under *"realistic friendly fire"* it can — that is when TF-17…TF-19
are what keeps the squads alive, as for real.

## 11. Independent review

*(`2026-12-18` — an independent reviewer, given the design, the research report and the code; the coordinator re-checked its load-bearing findings:
`EmitterLocatingSystem.cs:12-21` exists; `Acquisition.cs:17-19` uses `Flags` bits 8–14; `GrenadeRules.cs:55` leaves the terrain shadow out.)*

### 11.1 What the review found

| finding | verdict |
|---|---|
| the file's roles #1 covers / #2 throws / #3 air (L90, L175); jammer detectability (L76, L167); foliage (L39, L153); bunkers (L45, L201) | ✅ supported |
| ⛔ **direction finding already EXISTS** — `EmitterLocatingSystem` (CE-4617, the radar SAM): an emitter radiating continuously 30 s is located (error 200 → 50 m, seeded), a SPOT to the other side's top commander, a strike through `SupportCommand` | ⛔ the design's "no direction finding" (INVENTORY) was WRONG — the inventory never queried `.*Emitter.*`; `EmitterFix` would have been a second implementation |
| ⛔ **`Flags` bits 0–9 are NOT free** — a shared map (sight per context bits 0–2, navmesh 3, threat exposure 4–5, dot 6, fire-clear 7, set-back 8, acquisition 8–14, acoustic 8–15) | ⛔ my reading of the acquisition precedent was wrong |
| ⛔ **`Score` keeps the HIGHEST** (top-K) — a raw distance returns the farthest vertex first | a defect in §9.1 |
| ⛔ **the grenade friend-check leaves out the terrain shadow** (`GrenadeRules.cs:55`) — trench earth is terrain, so a corner grenade is VETOED whenever the file (or the thrower) is within ~5 m of the burst: TrenchClear's main move would never happen | the biggest gap |
| ⚠ "under three men left, stop" — the research: *"usually two attackers come in to clear it"* (L86, L179) | a two-man team must stay valid |
| ⚠ TrenchDefend's "reinforce along the trench" and the junction rules rest on the unsourced chat; the research's line is held by 2–3-man holes (L18, L37, L171), a continuous trench is the 2023 picture (L201) | keep it for trench LINES; holes are the foxhole behaviour |
| ⚠ `UseJammer` writing the device's state = writing ANOTHER entity in the parallel phase (R-4212) | a command / `BatchContext.Later` |
| ⚠ TF-13's cell rebuild breaks the cover database's immutability for the background EQS thread | rebuild a copy, swap it in the serial pre-pass |
| ⚠ `Callouts.Say` is silent for a HUSHED or ALONE man — a squad holding silently at its limit, or a lone rear guard, could never challenge / answer | exempt the two kinds |
| ⚠ TF-17 "within two legs" needs a distance ALONG the trench between two squads — no template gives it | one more EQS question |
| ⚠ no states for losing #2 mid-file, a stranded rear guard, his recall | role succession; the rear guard's hold / recall / fall back |
| ⚠ friendly EW: the research says a side's own jammer ALSO downs its own radio drones (L76, L167); `DroneJamming` spares its own side | a realism question for the user (U-1) |

### 11.2 The corrections folded in (they keep the approved decisions; they fix how)

| # | correction |
|---|---|
| **R-1** | ⭐ the jammer's price REUSES `EmitterLocatingSystem`: a jammer carries the same emission record the radar does (`RadarEmission`-style `Mode` / `OnSince`, generalised to "an emitter"), so the ONE direction finding locates radars and jammers alike — `EmitterFix` and `JammerState` are dropped; TF-8's "side-level setting" = that system's existing knobs |
| **R-2** | the trench result's leg heading goes in `EqsResult.SignatureToken` (16 bits, meaningful only when the cover kind is a trench kind) — never in `Flags`; a rail pins that the trench templates run no other test |
| **R-3** | `Score` = (the query's reach − the distance along the trench), so the NEAREST vertex ranks first |
| **R-4** | ⭐ `GrenadeRules.Hurts` counts the TERRAIN shadow (`AreaEffect.TerrainShadow`) — the trench earth shields a man round the bend; a rail: a thrower 3 m from a bend may throw round it. ⚠ shared with the room drill (more throws allowed only where earth truly shields) |
| ↳ **R-4 as built** (`CE-13042`, `2026-12-29`) | 📐 measured: FRAGMENTS round a bend were never vetoed — the earth is a ground crossing on the trace, `FragmentTransmission` stops them; the STUN prediction lacked the shadow ⇒ `Hurts` now applies `TerrainShadow` to a standing man's top (= the burst; errs safe). ⚠ a shallow bend shades weakly (0.55 / 0.79 at 2 / 3 m): a 6 s stun still stuns there — the burst's law |
| **R-5** | `UseJammer` switches his jammer by a command (`BatchContext.Later`); a serial system owns the emission record |
| **R-6** | TF-13: rebuild the cover cells into a copy and swap it in the serial pre-pass |
| **R-7** | the CHALLENGE / ANSWER calls are exempt from the hush and alone rules |
| **R-8** | one more EQS question: the distance along the trench between two points (TF-17's "within two legs") |
| **R-9** | TrenchClear: role succession when #1 or #2 falls; the rear guard's Hold → Recall (when the squad comes back or the follow-on arrives) → FallBack |
| **R-10** | a two-man clearing team is valid: the file stops and holds only when ONE man is left |
| **R-11** | TrenchDefend is the trench-LINE defence (the 2023-style line, L201); the 2–3-man holes keep the foxhole behaviour |

### 11.3 For the user

| # | question | lean |
|---|---|---|
| **U-1** | ⭐ **friendly jammers**: the research says a side's own EW also downs its OWN radio drones unless a deconfliction window is scheduled (L76, L167); today `DroneJamming` spares its own side | ⭐ follow the research: a jammer downs EVERY radio drone in its bubble; a scenario option *"deconflicted"* (own drones spared) for simpler scenarios — it changes existing behaviour, so it is the user's call |
| **U-2** | **how fast a jammer is located**: the research: *"within a few emissions"* (L76); the existing system: 30 s continuous; my earlier lean: 60 s within 5 min | ⭐ use the existing 30 s (one system), tunable per scenario; the strike after it goes through the kill chain with the scenario's delay (D-5) |

## 12. Stages and tasks *(user `2026-12-18`: "U-1 and U-2 approved. pls break the work to stages and tasks")*

```mermaid
graph LR
  subgraph S1["Stage 1 - foundations (backend)"]
    B1["CE-13042 grenade check counts the earth"]
    B2["CE-13043 trench corners as EQS answers"]
  end
  subgraph S2["Stage 2 - trench fighting (behaviors)"]
    H1["CE-13049 TrenchClear"]
    H2["CE-13050 TrenchDefend"]
    H4["CE-13052 challenge / answer + corner rule"]
    H3["CE-13051 ClearTrench platoon play + link-up"]
  end
  subgraph S3["Stage 3 - bunkers and the jammer"]
    B5["CE-13045 bunkers (backend)"]
    H6["CE-13054 bunker handover to ClearRoom (behaviors)"]
    B3["CE-13044 hand jammer + emission + friendly EW (backend)"]
    H5["CE-13053 UseJammer (behaviors)"]
  end
  subgraph S4["Stage 4 - natural cover (backend)"]
    B6["CE-13046 fallen trunks as logs"]
    B7["CE-13047 cover database refresh"]
    B8["CE-13048 foliage / season / burnt"]
  end
  PRE["done or queued: V trench (CE-13036..39), climb opening (CE-13040), occupy / leave (CE-13015, CE-13017), foxhole fire (CE-3586)"] --> H1
  B1 --> H1
  B2 --> H1
  B2 --> H2
  H1 --> H3
  B2 --> H3
  H4 --> H3
  B5 --> H6
  H1 --> H6
  B3 --> H5
  B6 --> B7
```
*What the picture shows: Stage 1 is small and is the only thing behaviors waits for; the bunker (CE-13045) also carries the drone team post
(R-4409, CE-13027), and the jammer (CE-13044) builds on the existing direction finding — no stage needs a new system beside an old one.*

| stage | task | lane | what | scenario (rows in §8 / §10) | needs |
|---|---|---|---|---|---|
| 1 | **CE-13042** | backend | `GrenadeRules.Hurts` counts the terrain shadow (R-4) | rail: a thrower 3 m from a bend may throw round it | — |
| 1 | **CE-13043** | backend | `TrenchSections` + cover kinds 3–6 + EQS `TrenchAhead` / `TrenchCornersNear` / `TrenchDistance`; heading in `SignatureToken`, nearest-first score (TF-1′, R-2, R-3, R-8) | rails | V trench (done) |
| 2 | **CE-13049** | behaviors | `TrenchClear`: legs by fire, corners by grenade, junction rear guard, role succession, two-man team (TF-2′, R-9, R-10) | `front-trench-clear` | CE-13042, CE-13043, CE-13040 |
| 2 | **CE-13050** | behaviors | `TrenchDefend` with WatchCorner (the sixth sense) for trench lines (TF-4′, R-11) | `front-trench-defend` | CE-13043 |
| 2 | **CE-13052** | behaviors | the CHALLENGE / ANSWER calls (exempt from hush / alone) and the corner rule by knowledge (TF-18, TF-19, R-7) | inside `front-trench-linkup` | — |
| 2 | **CE-13051** | behaviors | the platoon's `ClearTrench` play: branches, limits, link-up point; progress up, "hold" down (TF-15, TF-17) | `front-trench-linkup` | CE-13049, CE-13052, CE-13043 |
| 3 | **CE-13045** | backend | bunkers: a one-room building sunk to the board level, its door on the trench; the drone team post is one (TF-11) | rails + `front-team-post` | V trench |
| 3 | **CE-13054** | behaviors | the file hands a bunker to `ClearRoom` at its door | inside `front-trench-clear` | CE-13045, CE-13049 |
| 3 | **CE-13044** | backend | the hand jammer device; jammers carry the emission record `EmitterLocatingSystem` reads (R-1); on / off by command (R-5); a jammer downs every radio drone, own side's too, unless the scenario says "coordinated" (U-1); located after 30 s (U-2) | `front-jammer-tracked`, `front-jammer-vs-fibre` | — |
| 3 | **CE-13053** | behaviors | `UseJammer`: on when attacked, off 20 s after the last drone | `front-jammer-burst` | CE-13044 |
| 4 | **CE-13046** | backend | a felled trunk lies as a log (cover, small obstacle); an authored fallen-trunk feature (TF-12) | rail + a tree-line scenario | — |
| 4 | **CE-13047** | backend | the cover database refreshed per cell, swapped in the serial pre-pass (TF-13, R-6) | rail | CE-13046 |
| 4 | **CE-13048** | backend | a foliage factor per wood / tree line, a scenario season, burnt (TF-14) | `front-line-terrain` row variant | — |
| 2 | **CE-13057** | behaviors | the drone row guarded off during a ground fight (squad + lone man); a top row "a drone ATTACKING me → ShelterFromAir"; ShelterFromAir returns him to his bay (§13, R-4416) | `front-trench-assault-under-drone`, `front-trench-fpv-in-assault` | CE-13029 |
| 2 | **CE-13058** | behaviors | `TrenchDefend.Hold`: the ground watch, the sky watch, rest, rotation; the SOP row "in a trench, no task → TrenchDefend" (§13.1) | `front-trench-quiet-watch` | CE-13050, CE-13030 |
| later | **CE-13055** | — | *"realistic friendly fire"*: friend checks see only known friends (TF-16) | — | Stage 2 |

## 13. The trench's default, and a drone and infantry at once *(user `2026-12-18`: "What should a soldier do by default if located in the trenches with no special task? Should he defend it? … What if there are drones and enemy soldiers at the same time?" — ✅ approved, R-4416)*

📐 **Measured before the ruling** (the shipped reaction tables, `Hrot/Subsystems/Hrot.SimHost.Tests/Snapshots/ShippedTrees/`):

| what | where | consequence |
|---|---|---|
| a man with no task idles; a squad holds only "while an enemy is still known" | `BasicInfantrySop` last row (`Idle`), `BasicSquadSop` last row (`SquadHold`) | ⛔ nobody watches a sector in a quiet trench |
| the squad's drone row sits ABOVE "squad under fire" and has no `NotDefending` guard (the contact rows have one) | `BasicSquadSop` row `c7029…10` vs `c2123…10` | ⛔ a drone heard in the last 3 s sends the WHOLE squad to shelter, even mid-assault — at the front a drone is almost always heard ⇒ the trench is lost |
| the lone man's drone row also sits above "hit" / "near miss" / "contact" | `BasicInfantrySop` row `c7029…20` | ⛔ the same, for a man alone |
| `TrenchDefend`'s `Hold` state was never defined (§5) | this file | it is defined here |

### 13.1 TD-1 — the default: a squad in a trench defends it QUIETLY

```mermaid
stateDiagram-v2
  [*] --> Hold
  state Hold {
    [*] --> Posted
    Posted --> Posted : the watch rotates (TD-1)
  }
  Hold --> WatchCorner : an attacker in the trench system (§5)
  Hold --> Fight : an enemy identified in range (ROE) / the squad fired on
  Fight --> Hold : 60 s quiet
```
*What it shows: "no task" in a trench is not `Idle` — it is `TrenchDefend`'s `Hold`, and Hold is posts, not everyone at the parapet.*

| post in Hold | who | does | basis |
|---|---|---|---|
| **ground watch** | one man per fireteam | from his bay, crouched and STILL, faces the enemy's side (the trench's front, else the last known enemy); peeks, never stands | doctrine (a sentry per fireteam) — ⚠ not in our research |
| **sky watch** | one man per squad (`SkyWatch`, CE-13030) | as the drone war design §6.2 | research L90, L92 |
| **rest** | everyone else | still, under a roof / in the dugout / low on the boards; weapon down | research L149, L171 (stillness hides) |
| **rotation** | the squad | the watches change every N minutes (scenario-tunable, default 20 min) | research L90 ("one watches while one sleeps") |

⭐ A squad that OCCUPIES a trench (CE-13015) ends in Hold; ⭐ a squad that is ALREADY in a trench with no task is put in Hold by its SOP (a new row above `SquadHold`: *"in a trench, no task → TrenchDefend"*; ⚠ a squad under a platoon gets the same from the platoon's own rows — behaviors places it so both paths reach Hold).

### 13.2 TD-2 — two threats at once: the most immediate wins

| situation | the squad | the man a drone ATTACKS (`AirThreat.AttackingMe`) |
|---|---|---|
| a drone, no ground fight | hide and freeze (`SquadShelterFromAir`, as designed) | `ShelterFromAir` → `LastResortFire` |
| ⭐ a ground fight is ON (the squad has fired, been fired on, or the enemy assaults — `SquadUnderFire` / `FirstThreat` fresh, or `TrenchDefend` past `Hold`) | ⭐ **keeps fighting** from its bays: short exposures (duck and rise, CE-13010), no bunching; the drone is the sky-watcher's and the drone gunner's | ⭐ **breaks off** — ducks under a roof / into the dugout / to the bottom of his bay, or fires at it as the last resort; ⭐ **returns to his bay** once it is down or gone |
| a recon drone overhead during the fight | ignored — it has already seen them | — |

**Priority, highest first:** an FPV attacking ME › an enemy at my corner › enemy infantry in sight › a recon drone.

⚠ *"Keep fighting through the drones once engaged"* is our inference from how an assault works (concealment is already lost once the squad fires); the research does not state it in those words.

### 13.3 TD-3 — where it is built (no new system)

| change | where | owner |
|---|---|---|
| the squad's drone row gets the guard **"not in a ground fight"** (the same shape as the contact rows' `NotDefending`); in a fight, the squad's reaction stays its fight and `SquadShelterFromAir` is NOT sent to every man | `BasicSquadSop` row `c7029…10` + one `SquadSopConditions` condition | behaviors (CE-13057) |
| the lone man: the drone row gets the same guard, and a NEW top row **"a drone ATTACKING me → ShelterFromAir"** (`AirThreat.AttackingMe`, DW-5) above every fight row — the one air reaction a fight never suppresses | `BasicInfantrySop` | behaviors (CE-13057) |
| `ShelterFromAir` ends by **returning to the fighting position he left** when it was a bay (the occupant state, R-4405) | `ShelterFromAir` (revised, CE-13029) | behaviors (CE-13057) |
| `TrenchDefend.Hold` with the posts and the rotation of §13.1; the SOP row "in a trench, no task → TrenchDefend" | `TrenchDefend` (CE-13050) + `BasicSquadSop` | behaviors (CE-13058) |

```mermaid
sequenceDiagram
  participant R as Red squad
  participant D as Red recon drone
  participant F as Red FPV
  participant S as Blue squad (BasicSquadSop)
  participant M as Blue man in bay 3
  D->>S: AirThreat sensed (no fight yet)
  S->>S: SquadShelterFromAir - hide and freeze
  R->>S: fires (SquadUnderFire)
  S->>S: drone row now guarded off - TrenchDefend fights from the bays
  F->>M: dives at him (AttackingMe)
  M->>M: ShelterFromAir (his own top row) - ducks under the roof
  F-->>M: down or gone
  M->>M: back to bay 3 (his fighting position)
  S->>R: the rest kept firing throughout
```
*What it shows: the drone row stops deciding for the squad the moment the ground fight starts; the only air reaction left is the attacked man's own, and it ends by putting him back in his bay.*

⭐ **As built `2026-12-19` (behaviors, CE-13057 ① only):** "a ground fight is on" = `GroundFightConditions` — the squad: `SquadUnderFire` or `SquadContact` within **10 s**; the man: `Hit`, `NearMiss` or `FirstThreat` within 10 s (the fire senses are published per round, so the window stays open while the shooting goes on). Both drone rows carry it (`c7029…13`, `c7029…23`). ⚠ `TrenchDefend` past `Hold` is not in it yet (CE-13050 builds `TrenchDefend`). ⚠ An `UnderFire`-urgency fight was never pre-empted by the drone row (equal urgency); the defect was a Contact-level fight or a running order. Rails `CE13057_*` (squad + man, red-proved). ⚠ `front-trench-assault-under-drone` has no `checks.json` yet — it cannot judge this. ② ③ come with CE-13029.

### 13.4 Scenarios *(R-4277 — written before the feature, red until it lands; ⚠ realism rows strict, outcome rows not judged, R-3130)*

| scenario | setting | rows (machine-checked) |
|---|---|---|
| `front-trench-quiet-watch` | Blue squad in a V trench, no task; a Red recon drone circles from t 0; a Red patrol walks into view at ~400 m at t 90 s and does not fire | ① *(feature)* the watch is posted: at least 2 men on the ground watch and 1 on the sky watch after 60 s (`task`) · ② *(realism)* the drone perceives at most 3 Blue men at once after 60 s (`perceives`, the watchers only) · ③ *(realism)* nobody fires before the patrol is identified — never a Blue shot before the patrol is inside 400 m (`shot`, never) · ④ *(feature)* the watch sees the patrol: Blue perceives it within 20 s of its first man inside 400 m (`perceives`) · ⑤ *(realism)* no Blue man upright in Red's sight for 5 s (`exposed`) |
| `front-trench-assault-under-drone` | Blue squad in Hold; a Red recon drone circles from t 0; a Red squad assaults, opening fire at ~t 30 s | ① *(realism)* the defence fires back within 10 s of Red's first shot (`shot` by Blue, anchored) · ② *(realism)* the squad does not all hide: never 5 or more Blue men in `ShelterFromAir` for 10 s after Red fires (`task` + quantifier — ⚠ the grammar may need `quantifier` on `task` rows: extend it, never a log verdict) · ③ *(realism)* no defender upright in an enemy's sight for 5 s (`exposed`, as `front-trench-occupy` ③) · ④ *(realism)* not bunched: never 3 men within 3 m for 10 s while fighting (`bunched`) · ⑤ *(realism)* nobody fires at the recon drone (it never attacks) |
| `front-trench-fpv-in-assault` | as above, plus a Red FPV dives at `Blue Gunner` at ~t 60 s | ① *(feature)* the attacked man breaks off: `Blue Gunner` runs `ShelterFromAir` within 3 s of the FPV coming within 50 m of him (`task`, anchored on `near`) · ② *(realism)* the others keep firing: a Blue shot by someone other than `Blue Gunner` between the dive and dive + 10 s · ③ *(feature)* he returns: his `FightingPositionOccupant.Depth` > 1.4 again within 30 s after the FPV is down or gone (`field`) · ④ *(realism)* no defender upright in an enemy's sight for 5 s |
| `front-hold-fire` *(existing, drone war §10)* | a recon drone circles, no ground fight | unchanged — the "no fight ⇒ hide, nobody fires" half of TD-2 |

⭐ Every row runs in the cluster tier too (R-4405): the fight / drone guard reads replicated state on the brain, never the terrain.

## 14. The visuals — what reaches Unreal (the target) and the 3-D map (for debugging) *(user `2026-12-18`: "I would like to have the visuals right … the trenches with the board floor and the bunkers and foxholes with the roof and fallen trees that are creating an obstacle, and the burnt trees … Let's do that first" · "By visuals, I meant also the data that the gateway can send to the Unreal, which is the main target. The 3D map, of course, as well, for debugging.")*

```mermaid
graph LR
  F["a feature (scenario or base terrain)"] --> X["FeatureKinds expansion"]
  X --> P["prisms / slabs in TerrainWorld"]
  P --> PO["ScenarioTerrain.PartsOf"]
  PO --> GW["gateway DPS_TerrainPart (R-175)"]
  GW --> UE["Unreal draws the part by its material"]
  P --> M3["3-D map: TerrainLayer3D colour by material"]
  TD["TreeDamage (felled, FallYaw, FelledAt)"] --> FT["gateway FelledTrees (CE-11110)"]
  FT --> UE2["Unreal: stump + trunk lying"]
  TD -.->|"today: the trunk VANISHES"| M3
  FOL["foliage / burnt state"] -.->|"does not exist"| GW
```
*What it shows: everything built as a FEATURE reaches Unreal and the 3-D map by one path (parts) — so a bunker and an authored log built as features
need no new wire; the two dashed edges are the gaps: the map does not draw a felled trunk, and no burnt / bare state exists at all.*

📐 **Measured `2026-12-18`:**

| item | HROT sim | gateway → Unreal | 3-D map | gap |
|---|---|---|---|---|
| trench board floor | ✅ `boards` slabs, 2 m pieces (CE-13039, CE-13056) | ✅ parts (CE-11128); Unreal draws them (CE-13041) | ⚠ drawn, but `boards` has no colour ⇒ the default grey of concrete (`TerrainLayer3D.cs` material table) | map colour |
| foxhole / dugout thin roof | ✅ `branches` screen prism (CE-13036) | ✅ parts; drawn (CE-13041) | ⚠ grey box (no `branches` colour) | map colour |
| anti-drone net | ✅ `anti-drone-net` prisms (CE-13021) | ✅ parts; drawn (CE-13041) | ⚠ an OPAQUE grey box over the road — hides what is under it | map: translucent |
| bunker | ⛔ not built (CE-13045) | ⛔ | ⛔ | build it AS A FEATURE (parts) |
| felled tree | ✅ `TreeDamage` + `FallYaw` (CE-11110) — sight / fire / hull skip it | ✅ `FelledTrees`; Unreal draws a stump + the trunk lying | ⛔ the trunk VANISHES; no stump, no log | sim log + map |
| fallen trunk as an obstacle / cover | ⛔ the felled trunk blocks nothing (CE-11110: "the lying trunk blocks nothing") — CE-13046 | — | — | CE-13046 |
| authored fallen trunk (a tree line's debris) | ⛔ no feature (TF-12) | ⛔ | ⛔ | a feature ⇒ parts |
| burnt / bare tree | ⛔ no state (CE-13048 is the sight factor only) | ⛔ no field | ⛔ | state + wire + both drawings |

### 14.1 The decisions *(leans; the user asked to proceed — "Let's do that first")*

| # | decision | why | rejected |
|---|---|---|---|
| **VS-1** | a **bunker is a FEATURE** whose expansion is prisms + one room (sunk walls, a `log-earth` roof, a door on the trench) ⇒ it reaches Unreal as parts and the map draws it with no new wire; the room survey (`ClearRoom`, TF-11) reads the same expansion | one path for every earthwork (R-175, VT-8) | a building entity of its own — a second wire path |
| **VS-2** | a **felled trunk becomes a stump + a log PRISM** (`tree-trunk`) at ONE placement rule — the stump at the trunk's key, the log lying from it along `FallYaw`, its length the tree's height — used by the sim (cover, a small obstacle, CE-13046) and the map; ⭐ the live log is NOT sent as a part: Unreal keeps drawing it from `FelledTrees` (CE-11110), which carries the same key and yaw | Unreal already draws it; two drawings of one trunk would differ | sending it as a part too (double-drawn) |
| **VS-3** | an **authored fallen trunk** (tree-line debris, TF-12) is a feature kind `log` ⇒ a `tree-trunk` prism ⇒ parts ⇒ Unreal and the map | the same path as every feature | — |
| **VS-4** | ⭐ *(`2026-12-18`: the state IS the `look` mark unreal-ig's CE-12023 already writes on a wood's forest surface — one field)* **foliage per wood / tree line / lone tree**: `summer` · `bare` · `burnt` (a feature property; a scenario SEASON default; CE-13048's sight factor reads it) ⇒ the map draws `bare` as no crown, `burnt` as a black trunk (the existing `-scorched` material shade) and no crown ⇒ Unreal gets it as a gateway field on the woods / trees it already knows (a gateway design, unreal-ig) | one state, three readers (sight, map, Unreal) | a burnt tree as a separate object |
| **VS-5** | the **3-D map's material table** gains `boards` (wood), `branches` (dark green-brown), `log-earth` (earth), `anti-drone-net` (TRANSLUCENT, through the glass layer's path) | debugging must show what is there and what is under it | — |

### 14.2 Tasks — ⭐ FIRST, before the behaviours (user)

| # | task | lane | what | proof |
|---|---|---|---|---|
| 1 | **CE-13060** | ui | VS-5: the map's colours for `boards`, `branches`, `log-earth`; `anti-drone-net` translucent | a frame of `front-dugout-vs-bomber` + `front-netted-road` (`xvfb-run`, the rail's shots) |
| 2 | **CE-13046** | backend | VS-2: a felled trunk → stump + log prism (one rule), cover for a prone / crouched man, a small obstacle; + VS-3 the `log` feature | rails + a scenario: a tank fells a tree, a man takes cover behind the log |
| 3 | **CE-13045** | backend | VS-1: the bunker feature (and the drone team post as one) | rails + `front-team-post`; its parts reach the gateway list (`hrot-ig-export parts`) |
| 4 | **CE-13048** | backend | VS-4: the foliage state + season + the sight factor; the map draws bare / burnt | rails + a `front-line-terrain` row variant (a burnt tree line hides less) |
| 5 | **CE-13061** | unreal-ig | the gateway field for foliage (a gateway design); Unreal draws bare / burnt trees, the bunker's parts (`log-earth`, the door), the authored `log` parts — and does NOT double-draw a live felled log | the Unreal level on `front-line` |

**⭐ AS BUILT — CE-13060 (VS-5), ui `2026-12-22`.**

| design said | built | rail (red-proved) |
|---|---|---|
| the table gains `boards` (wood), `branches` (dark green-brown), `log-earth` (earth) | `TerrainLayer3D.ColourOf` / `CodeOf`: boards = wood (152, 116, 72) with the wood grain (pattern 244), branches = (88, 72, 38) with the leaf pattern (242), log-earth = (112, 90, 62) with the mottled earth (243) — none the default concrete grey | `ModernFrontVisualsRail.TheEarthworkMaterials_…` (colour + code) · the frame rail reads the log-earth and branches tops off the real frame |
| `anti-drone-net` TRANSLUCENT "through the glass layer's path" | the net's triangles are left out of the opaque mesh (`TerrainLayer3D.IsTranslucent`, also the burnt net) and drawn by the new **`NetLayer3D`** — an own pass after the terrain and the bodies, depth test on / write off, `NetColour` alpha 72 — registered beside `GlassLayer3D` in `MapInteractionPack`. It reads the net PRISMS (`TerrainWorld.Prisms`, material `anti-drone-net`), cached per world: a net is drawn once, here | the frame rail: the same view with and without the net — the pixel under it is the ground pulled ~28 % toward the net's tint (0.12 < t < 0.55); red-proved with `NetColour` opaque (t = 1) |
| ⭐ **found, not in the design:** a dugout's `branches` roof was in NO mesh | `TerrainWorldMesh.IsVolumeEffect` (CE-1165: sight > 0, blocks no movement, catches no flyer = a gas cloud, "drawn by its own layer") also caught the foxhole's thin roof (sight 0.1) — so it was neither in the navmesh soup (intended: the boards under it stay walkable) NOR drawn: a roofed foxhole drew OPEN. `TerrainWorldMesh.IsDrawn` now also draws a prism of `DitchPresets.DugoutRoofMaterial` (`IsRoofOfBranches`); `IsSolid` / the navmesh unchanged (a cross-lane one-line edit) | the frame rail (the branches box shows; without the change it is the grass) |
| `boards` | a slab's material (never a prism's: not in `materials.json`) — only its colour / pattern are tested (the pure rail); no frame of a board floor | — |
| the scenario frames of `front-dugout-vs-bomber`, `front-netted-road`, `front-trench-move` and the CE-13046 / 13045 / 13048 look | ⚠ **not shot** — they need a launched editor; the rail's synthetic frame is the proof (CE-6566) | — |


**⭐ AS BUILT — CE-6574, ui `2026-12-22`** *(user: the net a bit darker; the cut walls brownish)*.

| built | where | rail (red-proved) |
|---|---|---|
| the CUT side of dug ground is earth brown: a steep ground triangle (classed Wall) tagged dug soil takes `SoilColor`, the mottled-earth pattern. A wall with no material is unchanged | `TerrainLayer3D.ColourOf` | `ModernFrontVisualsRail.CE6574_…` |
| every cut face IS tagged: a STEEP cell whose centre is off the dug mask takes the soil of its most-dug corner (a trench off the grid left every other face white) | `TerrainWorldMesh` `GroundBins.CellMaterial` | `FeatureKindsTests.CE6574_…` (a trench running off the grid) |
| ⭐ **found: the board floor was never drawn as boards** — a walkable carried no material, so it drew as a slate roof. `TerrainWalkable.Material` (from the slab's `"material"`), tagged on the mesh; the sim never reads it. ⛔ Supersedes CE-13060's "`boards` … only its colour / pattern are tested" | parser · merge · expander · `AddWalkable` | the same two |
| the net's tint (168,184,150) → (118,132,102), alpha and bay lines kept | `NetLayer3D.NetColour` | the CE-13060 frame rail (still in its see-through band) |

**⭐ AS BUILT — CE-6577, the MAP half of VS-4 for `burnt`, ui `2026-12-22`** *(user: burnt trees as a type of wood, static)*. ⛔ Not built: `bare`, the season, the sight factor (CE-13048), the gateway field (CE-13061).

| built | where | rail (red-proved) |
|---|---|---|
| the mark: an authored wood's `Template` = `burnt` ⇒ the forest part's `look` (the same property the importer writes, CE-12023) ⇒ `TerrainSurface.Look` (`TerrainWoodLook`) ⇒ `TerrainWoods.BurntAt` per cell. No new struct field | `FeatureKinds` · parser · `TerrainWoods` | `FeatureKindsTests.CE6577_…` |
| drawn: black trunks (`tree-trunk-scorched`) to 0.8 of the tree's height, no crown; no canopy sheet far off — the bare trunks are drawn there instead | `TerrainWorldMesh.Trees` | the same |
| authoring: a wood's Terrain tab has a **Look** row, Summer · Burnt (one undo step) | `TerrainFeatureDetailsView` / `TerrainFeatureOps.SetBurnt` | `TerrainFeatureDetailsViewTests.TheForm_…` |

⚠ The ground under a burnt wood stays the forest green, and sight through it is a living wood's until CE-13048. One wood at a time: the several-selected form has no Look row.

### 14.3 As built — CE-13046: a felled trunk lies as a log; an authored log *(backend, `2026-12-18`)*

**INVENTORY** *(queries run `2026-12-18`)*: `search_graph name_pattern=".*(Felled|TreeDamage|Trunk|TreeFell|Stump).*" label=Class` ⇒ 12 (`TreeDamage`, `TreeDamages`,
`FelledTrees`, `TreeFellEvent`, `TreeDamageSystem`, `TreeFellTable`, `EntityTreeDamage` + its two translators, `TreeDamageTkb`, two test classes); the same pattern as Method ⇒
14 (`TerrainWorldMesh.AddTrunk`, `FelledTrees.Felled`, `ClearObstacleBehavior.Felled`, rails); grep `felled.Felled(` ⇒ the three `TerrainWorld` query loops,
`TerrainObstacles.With`, `ClearObstacleBehavior`; grep `ClutterTypes.All` ⇒ the editor's terrain picker (`TerrainPicks.cs:122`) + two rails. ⚠ index coverage cannot be
checked through the CLI. ⭐ Reused, not built: the collapsed-solid swap (CE-11116 — a piece replaced by what it became, at query time AND in the rebake), the rubble array
the query loops already walk after the pieces (CE-4391), `LoneTrees.Near` (a trunk by key), `TerrainCoverProvider.PointsAround` (a 0.45–0.9 m solid ⇒ prone cover points),
the clutter path for the authored log.

```mermaid
classDiagram
  class TreeDamage { <<existing, recorded>> X, Y, FelledAt, FallYaw }
  class FelledTrees { <<existing>> Felled(prism) · +YawAt(i) · +TryYaw(key) · +PiecesStandingIn(world) }
  class FallenTrunks { <<new, static — the ONE rule>> StumpOf(trunk) · LogOf(trunk, yaw, world) · PiecesOf(world, felled) }
  class OrientedBox { <<new, static>> Ring(centre, yaw, length, width) }
  class TerrainObstacles { <<existing>> With(… trees …) }
  class TerrainWorld { <<existing>> SegmentBlocked · QuerySight · QueryFire / hull loop }
  class ClutterTypes { <<existing>> +Log 10 × 0.6 × 0.6 tree-trunk }
  class FeatureExpander { <<existing>> Clutter(type, at, heading) }
  class TerrainResidency { <<existing>> TreeDirt(now, terrain, rects) }
  TreeDamage --> FelledTrees : collected per view (key + fall)
  FelledTrees ..> FallenTrunks : PiecesStandingIn
  TerrainObstacles ..> FallenTrunks : the rebake swaps trunk → stump + log
  TerrainWorld ..> FelledTrees : before the rebake — skip the trunk, test its pieces
  FallenTrunks ..> OrientedBox
  FeatureExpander ..> OrientedBox
  FeatureExpander ..> ClutterTypes
  TerrainResidency ..> FallenTrunks : the dirty region covers the log
```
*What it shows: ONE rule (`FallenTrunks`) feeds both worlds a query can see — the base before its rebake (through the felled set's cached pieces) and the rebaked one
(as its own pieces) — and the clutter log shares the box. Nothing new on the wire: the fall already rides `dtTreeDamage` (CE-11110).*

```mermaid
sequenceDiagram
  participant B as a blast / a hull
  participant S as TreeDamageSystem
  participant V as DoorStates.Of(view) → FelledTrees
  participant Q as TerrainWorld query (sight, fire, hull)
  participant R as TerrainResidency (the rebake)
  B->>S: TreeFellEvent (key, FallYaw)
  S->>V: TreeDamage record (replicated)
  Q->>V: felled.Felled(trunk)? skip it
  Q->>V: PiecesStandingIn(this world) — stump + log, built once per world
  Q->>Q: test them after the pieces (as rubble)
  R->>R: With(…, trees): trunk out, FallenTrunks.PiecesOf in · dirty = trunk ± 2 m ∪ the log's box
  R->>Q: the rebaked world (its pieces) — PiecesStandingIn(it) is EMPTY: never tested twice
  R->>R: cover build ⇒ prone points round the log · navmesh ⇒ an obstacle · 3-D map draws it (tree-trunk)
```

```mermaid
graph TD
  TD["TreeDamageSystem (Simulation phase, every node that fells)"] --> REC["TreeDamage entities (dtTreeDamage, every node)"]
  REC --> DS["DoorStates.Of — every world query, every frame"]
  DS --> Q["TerrainWorld loops: SegmentBlocked · QuerySight · QueryFire/hull"]
  REC --> BAKE["StaticObstacleBake → TerrainResidency.BakeObstacles (on a change)"]
  BAKE --> W["rebaked TerrainWorld (singleton) — navmesh, cover, 3-D map"]
  W --> Q
  W -. "never" .-> P["ScenarioTerrain.PartsOf (gateway parts: features only)"]
  CL["a clutter feature 'log'"] --> P
```
*Caption: the dashed edge is the guarantee VS-2 needs — `PartsOf` reads the feature worlds (`FeatureWorld`, `OverlayWorld`), never the rebaked pieces, so a felled log never
becomes a part (Unreal draws it from `FelledTrees`); an authored log is a feature and does.*

| # | as built | why |
|---|---|---|
| L-1 | the log: from the stump's centre along `FallYaw`, as long as the trunk prism was tall (10 m default), as thick as it (0.6 m, ≥ 0.3), its base the lowest ground under its corners; the stump 0.5 m; both `Wall` kind, `tree-trunk` | `Wall` ⇒ never "felled" again, a solid to sight / fire / the navmesh; 0.6 m ⇒ prone cover (`StanceFor` ≥ 0.45) and above the infantry step (0.4 m) — a walker goes round |
| L-2 | two records holding one trunk keep the EARLIEST fall (sorted by key, then time) | the same log on every node |
| L-3 | a torn net bay (also "felled", CE-13021) leaves nothing | only `Tree` pieces lie down |
| L-4 | the authored log is the clutter type `log` — ⚠ **deviation from VS-3's "a feature kind `log`"**: a clutter item already IS a headed box of a material that reaches the parts list, the map and the editor's picker | a new feature kind would be a second path (and a new `TerrainFeature` byte); a length other than 10 m is a later clutter scale |
| L-5 | a log from a SAVE (no live fall, `FelledAt` 0) lies east (yaw 0) | deterministic; the gateway sends the same yaw |
| — | not done here: a hull driving OVER a log (a tank) — the hull test treats it as any 0.6 m solid | CE-13047 / a later item if a scenario shows it |

Rails (`TreeFellingTests`): `CE13046_AFelledTrunk_LiesAsALogAlongItsFall_ItHidesAManLyingBehindIt_BeforeAndAfterTheRebake` ·
`CE13046_TheLogLiesWhereTheTreeFell_AndItsPiecesAreBuiltOncePerWorld` (0 bytes allocated per query) · `CE13046_AnAuthoredLog_IsALogClutterItem_TheSizeAFelledTreeLiesAs`.
Scenario `front-log-cover` (solid-yard, flat): (1) a man at the authored log has a cover point within 1 m — 🔴 red with the log moved away (measured); (2) the control: standing,
he is seen at once. ⚠ Not judged: *"never seen lying behind it"* — a man lying down at 21 m is not seen even in the open (measured, both with and without the log) ⇒ the row
could not fail; filed as **CE-3588** (perception). The felled half has no scenario: a felling needs a blast ≥ 2 kg (it kills a man lying 10 m off) or an operator's hull
(AI hulls go round a tree, R-4241) — the rails carry it.

### 14.4 As built — CE-13045: the bunker, a feature *(backend, `2026-12-18`)*

**INVENTORY** *(queries run `2026-12-18`)*: `search_graph name_pattern=".*(RoomSurvey|Rooms|RoomOf|BuildingRoom).*" label=Class` ⇒ 2 (`BuildingLayout.BuildingRoom`, `RoomGrenade.RoomSuspicion`);
grep `DugoutRoofLabel` ⇒ `TerrainWorldQuery.IsClosedBarrier` (the heavy-roof rule, CE-3583) + a combat rail; grep `DitchPresets.Dugout` / `"dugout"` ⇒ `FeatureExpander.OfKind` and the editor's
`TerrainBirth` name; `assets/buildings/` ⇒ 10 templates, the smallest one-room one `shed`. ⚠ index coverage cannot be checked through the CLI. ⭐ Reused, not built: the HOUSE path
(a `building` part of a template ⇒ walls, the door, the room survey `BuildingLayout`, the gateway's `Building` part), CE-4597's ONE pad rule (a pad at the house's base — set below
the ground, it DIGS the pit), the heavy roof's label rule (`dugout-roof/…` ⇒ a closed barrier), `OrientedBox` (CE-13046).

```mermaid
classDiagram
  class FeatureExpander { <<existing>> OfKind(Ground, "bunker") → +Bunker(key, pad, at, heading) }
  class bunker_building_json { <<new asset>> one room 4 × 3 m · log-earth 0.4 m walls · storey 2.2 m · door 0.9 × 2.1 m (south wall, CE-3700) }
  class TerrainBuildingExpander { <<existing>> walls · door · flat roof slab }
  class BuildingLayout { <<existing>> Rooms · Portals (the survey ClearRoom reads) }
  class TerrainWorldQuery { <<existing>> IsClosedBarrier(label "dugout-roof/…") }
  class ScenarioTerrain { <<existing>> PartsOf → Building part + the roof prism }
  class DitchPresets { <<existing>> +Bunker · +BunkerTemplate · +BunkerRoofThickness 0.7 · +BunkerRoofMargin 0.5 · BoardDepth 1.5 }
  FeatureExpander ..> bunker_building_json : a building part, baseZ = ground − 1.5, pad = baseZ
  FeatureExpander ..> DitchPresets
  bunker_building_json ..> TerrainBuildingExpander : the merge parses it
  TerrainBuildingExpander --> BuildingLayout : one indoor room + a door to OUTSIDE
  FeatureExpander ..> TerrainWorldQuery : the roof prism's label ⇒ a closed barrier
  FeatureExpander ..> ScenarioTerrain : both parts reach the gateway
```
*What it shows: the bunker adds NO new kind of thing — it is two FEATURE parts (a house of a new template, a prism) on paths every consumer already walks: the gateway (Unreal), the
3-D map, the room survey `ClearRoom` reads, the fire / blast rules.*

| # | as built | why |
|---|---|---|
| B-1 | a Ground template `bunker` (like `dugout`) ⇒ `FeatureExpander.Bunker`: the `bunker` building centred on the feature, its DOOR toward the heading (compass, 0 = north — the earthworks' convention; the building's rotation is `180° − heading`) | one feature kind for the earthworks; the editor's Earthworks picker gets "Bunker" beside "Dugout" (a ui-file edit, named in the commit) |
| B-2 | base = the lowest ground under the footprint − `Pad` (default `BoardDepth` 1.5 m: the trench's board level), on a pad at that base | the ONE pad rule digs the pit — no new ground code |
| B-3 | a 0.7 m `log-earth` prism on the room's top, 0.5 m past its walls, labelled `dugout-roof/<key>` | CE-3583's heavy roof: a closed barrier, the burst on the roof and the man under it |
| B-4 | the door 0.9 × **2.1 m** in a **2.2 m** storey *(CE-3700, backend `2026-12-19`, user-approved; ⛔ SUPERSEDED: 1.9 m in a 2.0 m storey)* | the infantry walker is 1.8 m (Recast `AgentHeight`) and the navmesh measures headroom in 0.15 m voxels, losing up to two of them between a floor rounded up and a lintel rounded down — 📐 the 1.9 m door passed at a floor of −3.40 / −3.45 / −3.65 m and NOT at −3.50 / −3.55 / −3.60 m. ⇒ 1.8 + 0.3 = 2.1 m (`TerrainBuildingExpander.PassableHeadroom`, the default door's height), and every shipped template is held to it (`TemplatePlacementTests.CE3700_*`) |
| B-5 | ⭐ the APPROACH: a `boards` slab at the floor from just inside the doorway 2 m out, 1 m wide (`<key>/boards/approach`), and the ground over it dug to the floor 3 m wide (a `level` part) — place the bunker with its door wall within 2 m of the trench line (`front-bunker`: 1.2 m) | 📐 measured on a baked navmesh: without it the boards and the floor were both on the mesh and NOT joined — the V's side between them is too steep; a levelled strip alone does not survive the V carved over it, a slab alone runs under the V side's earth; the dig is 3 m because the height grid is 1 m. ⚠ Set ON the board band, the wall cuts the trench. ⛔ SUPERSEDED: "the bunker does not carve its own way" |
| B-7 | ⭐ **user decision `2026-12-19`:** *"We can leave the bunker as a house, and we will use the dugout with side entrance instead for the Unreal. So no change is necessary."* — the bunker stays as built; unreal-ig's ask to bury it (NOTE_UnrealIg_To_Backend_Bunker_Below_Ground) is closed; the levelled one is the SIDE DUGOUT (DESIGN_Earthworks_V_Trench §11, CE-3590) | — |
| B-6 | ✅ **CE-3589** fixed — the runner was held on the threshold by CE-13003's slope refusal reading the V's cut BEHIND him (the centred grade); it now reads the grade AHEAD (DESIGN_Terrain_Height §10 SL-3) | 📐 reproduced in pure kinematics; the navmesh and the door were never the cause |
| — | the drone team post (R-4409, CE-13027) is one of these with antennas and a crew — its type and roles are CE-13027's | TF-11 |

Rails (`TerrainWorldMergeTests`): `CE13045_ABunker_IsASunkOneRoomBuilding_ItsDoorToTheHeading_UnderAHeavyRoof` ·
`CE13045_TheBunkersParts_ReachTheGateway_ItIsOneRoomWithADoor_AndItsRoofCoversTheManInside`. Scenario `front-bunker`. Both its rows pass (after CE-3589). ⚠ A V trench needs a terrain WITH a height grid (solid-yard has none: the trench did not exist there).


