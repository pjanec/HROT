<!--STATUS
state: LIVE
updated: 2026-12-06
build-state: DESIGN — ⛔ waits for the user's approval of WM-1 … WM-7 (behaviors queue H-1: "STOP after the design")
current-answer: the whole file
stale-below: nothing
known-rot: none
known-conflict: DESIGN_Malfunctions.md M-5 says the entity that carries the registry lists every kind in ITS type; WM-2 proposes that weapon kinds are listed on the WEAPON type instead (the draft's "a catalogue per weapon type") — to be ruled with WM-2
related-designs:
  - ../malfunctions/DESIGN_Malfunctions.md — OWNS the registry (Malfunctions, MalfunctionControl, MalfunctionStep, MalfunctionCommands, the verbs, the tab, the debrief cards); this design adds weapon KINDS on it and NO second mechanism
  - DRAFT_Weapon_Malfunctions_And_Physical_Devices.md — the draft this design turns into a design (§1); its §2 (physical devices) stays a draft
  - ../training/DESIGN_Training_Stations_And_Equipment.md — OWNS the replica weapon carried in HANDS and the one weapon device 649 (§22, RW-1 / RW-6 / RW-7 / RW-9); the drill's CHARGE element joins RW-9's list
  - ../devices/DESIGN_Simulated_Devices.md — OWNS the rifle device's logic (RifleBehavior, §3.13g SD-S7) and its HUD; the STOPPAGE banner is drawn there
  - DESIGN_Weapon_Systems.md — OWNS weapon systems (a carried / manned / station weapon fires as itself, controlled by one man); the stoppage acts on the weapon the controller fires
  - ../../DESIGN_Weapon_Layers.md — OWNS the barrel heat (§5k) — the precedent: a temporary hold on WeaponState read by Magazine.Ready
  - ../training/DESIGN_Fire_Control_Training.md — its debrief timeline already draws a stoppage band (MalfunctionCards)
  - ../fun/BACKLOG_Fun_Ideas.md — F-25 / S-5: the WWI gun's jam is the same kind
-->

# DESIGN — weapon stoppages and the immediate-action drill *(CE-4644, behaviors, `2026-12-06`)*

🔒 User, `2026-11-16`: *"Weapon malfunction is a very important concept … the scenario for instructor can trigger one of those. While sometimes the
trainee can fix those by applying a correct procedure."* · Handoff lean (queue H-1): *"a stoppage is a malfunction kind on the existing registry
(`rifle.stoppage`), never a second mechanism; the drill is the trainee's action that clears it."*

## 0. The proven solution, and what is adopted

| | |
|---|---|
| **the problem class** | a weapon stops firing until the firer performs the right immediate action; caused by chance (per round, worse when hot or dirty) or injected by the instructor; scored by time to clear and by procedure |
| **how trainers do it** | the failure is a STATE of the weapon; firing is refused while it stands; the firer's actions (tap, rack, magazine out / in) are matched against the kind's procedure; the AI simply loses a drill time; the instructor injects "a stoppage at the next shot" |
| **adopted** | the stoppage refuses every round at the ONE place every fire path asks (`Magazine.Ready`, the player's `CanFireNow`) · the instructor's inject = the existing `MalfunctionCommands` · time-to-clear scoring = the registry's existing `Expected` Cleared + `WithinSeconds` standard (`MalfunctionReaction`) |
| **adapted** | the registry row lives on the CONTROLLING MAN, not on the weapon (WM-1) — a carried weapon has no brain and no device, and the registry is only allowed on one of those (Malfunctions M-3) |
| **rejected** | a `Stoppage` component of its own (a second registry — handoff lean, ruling 9) · a stoppage on the weapon entity with its own step (a weapon system has no tick to carry it) · writing the weapon from the brain (the parallel rule — `OperatorWeaponOrders` exists exactly to avoid it) |

## 1. INVENTORY *(measured `2026-12-06`)*

Graph: `scripts/cbm.sh search_graph` `.*(Stoppage|Jam|Misfire|Malfunction|WeaponState|WeaponSystem|Reload|Magazine|Ammo).*` Class (158, two pages; no
stoppage / jam type exists — the `Jam` hits are `DroneJamming` / `JammerDto`, link jamming) · `(Weapon|Rifle|Gun).*(System|State|Device|Fire|Firing|Trigger|Behavior|Phase)`
Class (52) · grep `IsBroken`, `Magazine.Ready|Spend|Reload`, `IsOverheated`, `stoppage|unjam|immediate action` over `docs/` and `.dev/`. ⚠ Coverage cannot be
checked (no `check_index_coverage` in the CLI).

| seam | as it is | where | used here |
|---|---|---|---|
| ⭐⭐ **the registry** | `Malfunctions` (8 rows: Kind hash · RowId · State · EndedBy · Source · Expected · Mistakes · Progress · Severity · WithinSeconds · StartedAt / EndsAt / EndedAt), written only by the entity; requests through `MalfunctionCommands` → `MalfunctionControl` ring → `MalfunctionStep` in the device / brain tick; verdicts in `EditOutcomeLog`; replicated `dtMalfunctions` 260 | `Fdp.Toolkits/Malfunctions/*`, Malfunctions design §3 | ⭐⭐ the stoppage IS a row |
| ⭐⭐ **the ONE "may a round be asked" gate** | `Magazine.Ready(in WeaponState)`: ammo, magazine, reload, ⭐ `BarrelHeat.IsOverheated` | `Combat/Magazine.cs:27-35`; callers: `AimAndFireExecutor` ×3, `FireAtPointExecutor`, `AirCombatNodes:461`, `HiddenTargetThrow`, `Countermeasures`, `StandardInputs:125` | ⭐⭐ + the stoppage |
| ⭐ **the player's gate** | `OperatorControlBehavior.CanFireNow` — ammo, reloading, overheated (not `Ready`: a second quick press must count) | `OperatorControlBehavior.cs:519-528` | ⭐ + the stoppage |
| ⭐⭐ **the precedent hold** | barrel heat: `WeaponState.Overheated` / `Heat`, set at `Magazine.Spend`, cooled each frame, read by `Ready`; `ActionReason.Overheated` says why | `BarrelHeat.cs`, `CombatComponents.cs:84-96` | ⭐⭐ the stoppage copies its SHAPE |
| ⭐⭐ **who writes a weapon** | the weapon TASK (`AimAndFireExecutor`, weapon phase, the job that claims the weapons a man controls) is the one writer of the fired weapon's `WeaponState`; the brain marks orders as monotonic counts on HIMSELF (`OperatorWeaponOrders.ReloadSeq` / `AmmoSteps`), the task applies them | `CombatComponents.cs:7-28`, `AimAndFireExecutor.cs:436-441` (RW-7) | ⭐⭐ the stoppage flag rides the same split |
| where `WeaponState` lives | mount 0 on the owner, other mounts on mount children; a weapon SYSTEM (M2, RWS gun, the trainee's carried M4A1) on itself, fired by its controller | `WeaponMountQuery.MountEntity:86-96`, `WeaponSystems.cs`, stations §22 RW-1 / RW-6 | the hold is on the fired weapon's `WeaponState` |
| the permanent break | `WeaponSystems.IsBroken` (health 0 or a Firepower wound) → `WeaponHold.Destroyed` | `WeaponSystems.cs:285-288` | ⛔ not this — a stoppage is temporary (M-7) |
| ⭐ **the replica's input** | ONE weapon device 649: TRIGGER, MODE, MAG (the reload's only source, RW-7); the device never writes the weapon — the man's brain reads `WeaponDeviceAim` (`Seq`, `ReloadSeq`) and fires | `RifleBehavior.cs`, `WeaponDeviceAim.cs:20-44`, stations §22 RW-9 | ⭐ + a CHARGE element and `WeaponDeviceAim.ChargeSeq` |
| the debrief | `MalfunctionCards` (stoppage cards, the fire-control timeline's stoppage band) | `Panels/Training/Debrief/MalfunctionCards.cs` | reads the rows — unchanged |
| a per-entity seeded random | `SimRng` mixed with `RunSeed` | `GlobalComponentIds.cs:1636` | the natural draw |

## 2. The model

```mermaid
classDiagram
  class Malfunctions { <<EXISTING registry, on the CONTROLLING MAN>> rows; a weapon.* row = a stoppage of the weapon he fires }
  class MalfunctionStep { <<EXISTING, grows a weapon arm>> accepts weapon.* when the weapon he fires lists it · makes the Natural row · the AI's drill }
  class MalfunctionCommands { <<EXISTING>> Start(man, weapon.stoppage, …) — the instructor / trigger inject }
  class WeaponStoppages { <<NEW static, 0 B>> Live(world, man) · KindsOf(weaponType) · Draw(rng, chance, heat) · Clear(world, man, step) }
  class WeaponStoppageDto { <<NEW, on WeaponMountDto — the WEAPON type>> Kinds[]: Kind · ChancePerRound · DrillSeconds · Steps · WithinSeconds }
  class WeaponState { <<EXISTING, grows>> + byte Stoppage (0 none · 1 drawn, waiting for its row · 2 held by a row) }
  class Magazine { <<EXISTING gate>> Ready: … && Stoppage == 0 }
  class CanFireNow { <<EXISTING player gate>> … && Stoppage == 0 }
  class AimAndFireExecutor { <<EXISTING weapon task — the one writer of the weapon>> derives Stoppage from the man's rows; draws a natural one at Spend }
  class OperatorWeaponOrders { <<EXISTING>> + uint ChargeSeq (the drill's rack, marked by the brain) }
  class RifleBehavior { <<EXISTING device logic>> + the CHARGE element ⇒ WeaponDeviceAim.ChargeSeq }
  class OperatorControlBehavior { <<EXISTING man's brain, station-driven>> CHARGE / the clear key ⇒ WeaponStoppages.Clear }
  class MalfunctionCards { <<EXISTING debrief>> }
  MalfunctionCommands ..> MalfunctionStep : request (EditRequests)
  MalfunctionStep --> Malfunctions : writes (own entity)
  MalfunctionStep ..> WeaponStoppageDto : is the kind listed? drill seconds
  MalfunctionStep ..> WeaponState : reads Stoppage 1 (a declared read) ⇒ a Natural row
  AimAndFireExecutor ..> Malfunctions : reads the man's live weapon.* rows (own entity)
  AimAndFireExecutor --> WeaponState : writes Stoppage (the one writer)
  AimAndFireExecutor ..> WeaponStoppageDto : ChancePerRound at Spend
  Magazine ..> WeaponState
  CanFireNow ..> WeaponState
  RifleBehavior ..> OperatorControlBehavior : WeaponDeviceAim.ChargeSeq
  OperatorControlBehavior ..> WeaponStoppages : Clear (own registry)
  WeaponStoppages --> Malfunctions : ends the row Cleared / counts Mistakes
  MalfunctionCards ..> Malfunctions
```
*What the picture shows that prose hid: the registry gains no field and no second writer. The man's brain owns the ROW (start, natural, clear); the weapon task
owns the weapon's one byte — and the two meet only by READING each other's output, exactly as `OperatorWeaponOrders` already splits a reload.*

```mermaid
graph TD
  TRIG["a trigger's Malfunction verb · the instructor's tab · the API"] --> MC["MalfunctionCommands.Start(man, weapon.stoppage)"]
  MC --> CTRL["MalfunctionControl on the man's owner node"]
  BT["BrainTickSystem — the man's brain, when due"] --> STEP["MalfunctionStep (weapon arm)"]
  CTRL --> STEP
  STEP --> REG["Malfunctions on the MAN"]
  WP["the weapon phase — AimAndFireExecutor, per man"] --> TASK["derive Stoppage · draw at Spend"]
  REG -.->|read, own entity| TASK
  TASK --> WS["WeaponState.Stoppage on the fired weapon"]
  WS --> READY["Magazine.Ready — every AI fire path"]
  WS --> CFN["CanFireNow — the possessed / station man"]
  DEV["DeviceTickSystem — the rifle device 649"] -->|CHARGE ⇒ WeaponDeviceAim.ChargeSeq| BT
  REG -->|dtMalfunctions 260| INSTR["instructor tab · measures · debrief"]
  MUSCLE["the muscle node"] -.->|⛔ never reads it: the brain simply asks for no round| WS
  NOPHASE["a man with no running brain"] -.->|"handles no request: Pending in the tab, Malfunctions §3b"| STEP
  classDef dead stroke:#E65555,stroke-dasharray:4 3
  class MUSCLE,NOPHASE dead
```
*What the picture shows that prose hid: the stoppage needs NO new tick and NO wire — the brain tick carries the row, the weapon phase carries the hold, and the
registry already replicates; the muscle is untouched because a held weapon never asks for a round.*

```mermaid
sequenceDiagram
  participant I as instructor / trigger
  participant S as man's MalfunctionStep (brain)
  participant T as weapon task (weapon phase)
  participant D as rifle device 649
  participant B as man's brain (OperatorControl / the AI)
  I->>S: Start(trainee, weapon.stoppage, within 5 s)
  S->>S: the weapon he fires lists weapon.stoppage ⇒ row #3 Active, Expected Cleared
  T->>T: a live weapon.* row ⇒ WeaponState.Stoppage = 2
  B->>B: TRIGGER press ⇒ CanFireNow false ⇒ refused (the HUD: STOPPAGE)
  D->>B: CHARGE pressed ⇒ ChargeSeq + 1
  B->>S: WeaponStoppages.Clear ⇒ the kind's steps done ⇒ row #3 Ended, Cleared (Mistakes 0)
  T->>T: no live row ⇒ Stoppage = 0 ⇒ fires again
  Note over T,S: NATURAL: at Spend the task draws ChancePerRound ⇒ Stoppage = 1 ⇒ next brain tick the step makes a Natural row (then 2)
  Note over B,S: the AI: the step ends its row Cleared after the kind's DrillSeconds (seeded jitter) — no input
```

## 3. Decisions — the questions for the user, each with a lean

| # | question | ⭐ lean | why — and what would change it |
|---|---|---|---|
| **WM-1** | where does a stoppage ROW live? | ⭐⭐ **on the man who FIRES the weapon** (its controller — the trainee, the AI rifleman, the gunner); a `weapon.*` row means *the weapon he fires* (his primary, `WeaponSystems.PrimaryMount` / the operated mount) | the registry is allowed only on a brain or device entity (Malfunctions M-3) and a carried / station weapon has neither; the man has the brain that must deal with it. ⚠ Limit: one weapon per man is stopped at a time (his primary); a vehicle with two guns and one gunner jams the one he fires. Changes if a weapon must jam while NOBODY controls it (a lone sentry gun with its own brain is fine — it is its own controller) |
| **WM-2** | where are the kinds DECLARED? | ⭐⭐ **on the WEAPON type**: `WeaponMountDto.Stoppages` — kinds, `ChancePerRound`, `DrillSeconds`, `Steps`, `WithinSeconds`; the step accepts a `weapon.*` request when the weapon the man fires lists the kind | the draft: *"a catalogue per weapon type"*; an M4 and an M2 jam differently, the man does not. ⚠ **This widens M-5** (*"the carrying type lists every kind"*) for the `weapon.*` layer only — the man's type lists nothing; the registry is ensured on every brain-hosted type that has a weapon mount or can control one. Changes if the user prefers M-5 kept literally ⇒ every soldier / trainee type lists `weapon.stoppage` (many TKB edits, drift) |
| **WM-3** | what stops the weapon? | ⭐⭐ **one byte `WeaponState.Stoppage`**, written only by the weapon task from the man's live rows, read by `Magazine.Ready` and `CanFireNow` (the barrel-heat shape); `ActionReason.Stoppage` says why in the status line | every fire path already asks one of the two gates ⇒ a new path cannot forget it; the brain never writes the weapon (RW-7). Rejected: each executor reading the registry — 8 call sites remembering |
| **WM-4** | the first slice's kinds and drill | ⭐ **one kind `weapon.stoppage`, one step RACK** (the immediate action "tap-rack" as one press); the replica's new CHARGE element (RW-9), the keyboard player's clear key, ⚠ the AI after `DrillSeconds` ± 20 % (seeded). `Steps` is a list from the start so `weapon.double-feed` (MAG out → RACK ×3 → MAG in) and `weapon.misfire` follow as data + their step names, never a new mechanism; a wrong step counts `Mistakes` | the draft's first user (the WWI jam, F-25) is one step; a list from day one costs nothing and keeps the next kinds data-only |
| **WM-5** | natural stoppages (by chance) | ⭐ **the weapon type's `ChancePerRound`, drawn at `Magazine.Spend` from the man's `SimRng`, × (1 + 2·Heat); OFF unless the scenario turns it on** (`ScenarioSettings.NaturalStoppages`, default false) | ⭐ default off keeps every existing scenario and golden byte-identical, and a training run stays what the instructor scripted; a fun pack turns it on. Seeded ⇒ the same seed jams on the same round (replay, `stepped-hash`) |
| **WM-6** | how is it scored? | ⭐ **the existing standard**: `Expected` Cleared + `WithinSeconds` from the kind ⇒ `MalfunctionReaction` met / not met, `Mistakes` shown; shots lost = trigger presses refused while it stood (the rifle device already counts `Refused`) | no new measure; the debrief's stoppage band already reads the rows |
| **WM-7** | the HUD | ⭐ the rifle device HUD (and the keyboard player's weapon readout) shows **STOPPAGE** while `Stoppage != 0` — the NO SIGNAL banner style | the trainee must see why the trigger is dead; ⛔ no "exercise" marker (Malfunctions M-6: only real behaviour) |

Rejected, one line each: a `Stoppage` component · the row on the weapon entity (no tick) · each fire path reading the registry (N sites) · natural stoppages
ON by default (moves every golden) · the device judging the drill (the engine judges every input the same way — draft §3).

## 4. The feature-test scenarios *(R-4277 — the `checks.json` expect rows, up front)*

| scenario | what happens | expect rows (the machine) |
|---|---|---|
| `wm-instructor-stoppage` | a trainee at a lane with a replica M4 fires at a face; a trigger injects `weapon.stoppage` (within 5 s) at t = 10 s; the scripted trainee presses TRIGGER twice, then CHARGE, then fires again | ① the request Applied · ② the two presses refused (`memory.Refused` +2, no round in the ledger) · ③ the row Ended **Cleared**, `Mistakes` 0 · ④ a round after CHARGE · ⑤ `MalfunctionReaction` met (cleared within 5 s) |
| `wm-ai-drill` | an AI rifleman engages a target; a trigger injects `weapon.stoppage` at t = 8 s | ① no round for at least `DrillSeconds` × 0.8 · ② the row Ended **Cleared** by the drill · ③ he fires again within `DrillSeconds` × 1.2 + 1 s · ④ the status line said `Stoppage` |
| `wm-natural-seeded` | a test weapon with `ChancePerRound` 1.0 (a test TKB type), `NaturalStoppages` on; an AI fires | ① a **Natural** row after the first round · ② exactly one round before it · ③ cleared by the drill; ⭐ the same in run B (`stepped-hash.py --threads 1,4,8` same world) |
| `wm-natural-off` | the same weapon, `NaturalStoppages` off | ① no row in 60 s of fire |
| `wm-not-listed` | a request for `weapon.double-feed` on a man whose weapon lists only `weapon.stoppage` | ① Refused *"not in this weapon's list"* · ② no row |
| `wm-split` | `wm-instructor-stoppage` on the split cluster (brain and muscle apart, the instructor's Start from a third node) | ① the verdict reaches the sender · ② the row on the instructor's node · ③ no round leaves the muscle while it stands |

Each passes `scripts/scenario-regression.sh <name>` (editor) and `python3 scripts/cluster-verify-split.py <name>`; the behaviour runs under
`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`.

## 5. Slices *(after approval)*

| slice | builds | scenarios |
|---|---|---|
| **WM-S1** | `WeaponStoppageDto` on the mount · `MalfunctionKinds` `weapon.stoppage` · the step's weapon arm (accept by the fired weapon's list) · `WeaponState.Stoppage` + the two gates + `ActionReason.Stoppage` · the AI drill · the M4A1 and the rifleman types' M4 list it | `wm-instructor-stoppage` (keyboard: the clear key), `wm-ai-drill`, `wm-not-listed` |
| **WM-S2** | the CHARGE element on 649 + `WeaponDeviceAim.ChargeSeq` + `OperatorWeaponOrders.ChargeSeq` · the STOPPAGE HUD | `wm-instructor-stoppage` on the replica, `wm-split` |
| **WM-S3** | natural stoppages (`ChancePerRound`, heat, `ScenarioSettings.NaturalStoppages`) | `wm-natural-seeded`, `wm-natural-off` |
| later | `weapon.double-feed` / `weapon.misfire` (data + step names) · the WWI gun (F-25) · a physical replica's raw steps (draft §2) | — |

⭐ Rails, per slice, in the existing suites (T-1): the step's accept / refuse (`MalfunctionStepTests`), `Magazine.Ready` with a stoppage, the weapon task's
derivation (0 B per steady frame, R-2084), the drill clear and `Mistakes`.
