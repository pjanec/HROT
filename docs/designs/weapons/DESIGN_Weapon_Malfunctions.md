<!--STATUS
state: LIVE
updated: 2026-12-08 (round 2 — the user's ruling R-2152: the stoppage lives on the weapon DEVICE and its brain decides everything; the round-1 WM table is HISTORY)
build-state: DESIGN — ⏳ two questions left (WS-6, WS-7), then READY-TO-BUILD
current-answer: §1 – §5 (round 2)
stale-below: ⛔ HISTORY — round 1's WM-1 … WM-7 (the row on the man, a WeaponState flag, kinds on the weapon type): SUPERSEDED by R-2152, do not quote
known-rot: none
known-conflict: none (round 1's widening of Malfunctions M-5 is withdrawn — the device's own TKB type lists its kinds, exactly M-5)
related-designs:
  - ../malfunctions/DESIGN_Malfunctions.md — OWNS the registry (Malfunctions, MalfunctionControl, MalfunctionStep, MalfunctionCommands, the verbs, the tab, the debrief cards) and the generic device kinds (§5a, DeviceMalfunctions); a stoppage is one more DEVICE kind on it
  - DRAFT_Weapon_Malfunctions_And_Physical_Devices.md — the draft this design turns into a design (§1); its §2 (physical devices) stays a draft
  - ../devices/DESIGN_Simulated_Devices.md — OWNS the weapon device 649 and its logic (RifleBehavior, §3.13g SD-S7), its HUD; the stoppage acts in that logic
  - ../training/DESIGN_Training_Stations_And_Equipment.md — OWNS the replica (§22, RW-1 … RW-9: one weapon device for every replica, its elements); the drill's CHARGE element joins RW-9's list
  - ../training/DESIGN_Fire_Control_Training.md — its debrief timeline already draws a stoppage band (MalfunctionCards)
  - ../fun/BACKLOG_Fun_Ideas.md — F-25 / S-5: the WWI gun's jam is the same kind
-->

# DESIGN — weapon stoppages and the immediate-action drill *(CE-4644, behaviors; round 2, `2026-12-08`)*

🔒 User, `2026-12-08` (R-2152), verbatim:
- *"it is a device brain that should detect the proper procedure to unjam the weapon (deactivate the malfunction). Jam is just one of malfunction types, nothing special — and declared as such in the TKB. device brain decides how to handle malfunctions if one is activated. it could be also device brain which activates some malfunction based on the device parameters from the scenario."*
- *"Nothing stops gun firing. It is just the device brain logic that block sensing the fire request when trigger press is detected in the device inputs and jam malfunction is active."*
- *"scoring jam — as you suggest"*
- *"trainee can see STOPPAGE banner in purely virtual training; not when physical replica is used (no one tells him in reality, he has to deduce from his weapon not firing what it should)"*

## 1. INVENTORY *(measured `2026-12-08`; round 1's graph queries stand: no stoppage / jam type exists)*

| seam | as it is | where | used |
|---|---|---|---|
| ⭐⭐ **the registry on a DEVICE** | `Malfunctions` rows, the request ring, `MalfunctionStep` in the device tick (every frame, paused or not); a device TYPE lists its kinds in `Gen.Malfunctions` | Malfunctions design §3, §4; `NedTkbCatalog.cs:395` (rangefinder), `:467` (designator) | ⭐⭐ the stoppage is a row on the WEAPON DEVICE |
| ⭐⭐ **the weapon device's logic** | `RifleBehavior.Tick` on device 649: reads the presses (`DevicePressReader`), the MODE lever, the MAG switch; a TRIGGER press on SAFE / magazine out is **refused** (`st.Refused += presses`) and steps nothing | `RifleBehavior.cs:134-171` | ⭐⭐ a jam is one more refusal reason, the clearing drill one more reading of its inputs |
| ⭐ **what the man's brain fires** | `WeaponDeviceAim.Seq` (one round per step) and `ReloadSeq`, written by the device; the man's brain fires on a change (RW-6 / RW-7) — ⛔ the device never writes the weapon | `WeaponDeviceAim.cs:20-44` | untouched — a refused press never steps `Seq`, so no round is asked |
| the generic device kinds | `DeviceMalfunctions` acts in the ONE press reader and the ONE HUD rule (`device.power-loss` cleared by a power cycle, the precedent of a drill) | Malfunctions §5a | the precedent: a kind acted on in the device's own code |
| ⭐ **who drives the device** | `DeviceInputBinding.Source`: `Virtual` (keys / mouse / pad, the HUD's chips) · `Script` · `Instructor` · a physical `Replica` / `Tracker` | `DeviceInput.cs:63-75`, `DeviceInputBinding.cs:19-28` | ⭐ the STOPPAGE banner shows only when NOT a physical replica |
| the debrief | `MalfunctionCards`, the fire-control timeline's stoppage band | `Panels/Training/Debrief/MalfunctionCards.cs` | reads the rows — unchanged |

## 2. The model

```mermaid
classDiagram
  class WeaponDevice649 { <<EXISTING device entity, TKB 649>> Gen.Malfunctions lists weapon.stoppage (+ later kinds) · params: the scenario's natural chance }
  class Malfunctions { <<EXISTING registry, on the DEVICE>> a weapon.stoppage row: Active → Ended Cleared by the drill }
  class MalfunctionStep { <<EXISTING, in the device tick>> accepts / refuses the instructor's or a trigger's request by the device type's list }
  class RifleBehavior { <<EXISTING device logic, grows>> ① stoppage Active ⇒ a TRIGGER press is REFUSED (Seq not stepped) ② the drill: CHARGE (+ the kind's steps) ⇒ row Ended Cleared, Mistakes ③ the natural draw: a let-through round may start a row (Source Natural) }
  class RifleState { <<EXISTING memory, grows>> + DrillStep · + ChargeSeen (the drill's progress) }
  class WeaponDeviceAim { <<EXISTING>> Seq — unchanged; a refused press never steps it }
  class ManBrain { <<EXISTING OperatorControlBehavior>> fires on a Seq change — UNCHANGED }
  class StoppageBanner { <<NEW HUD rule>> STOPPAGE while a stoppage row is Active AND the device's input is not a physical replica }
  class MalfunctionCards { <<EXISTING debrief>> }
  MalfunctionStep --> Malfunctions : writes (own entity)
  RifleBehavior ..> Malfunctions : reads Active · ends it Cleared · starts a Natural row
  RifleBehavior --> RifleState
  RifleBehavior --> WeaponDeviceAim : Seq only for a let-through press
  ManBrain ..> WeaponDeviceAim : fires on a change
  StoppageBanner ..> Malfunctions
  StoppageBanner ..> DeviceInputBinding : Source
  MalfunctionCards ..> Malfunctions
```
*What the picture shows that prose hid: nothing outside the device changes — the man's brain, the weapon, `WeaponState` and every fire path are untouched,
because a jammed device simply never reports the trigger press. Everything about the jam lives where the user put it: in the device's own logic.*

```mermaid
graph TD
  TKB["TKB 649: Gen.Malfunctions weapon.stoppage"] -->|at creation| REG["Malfunctions + MalfunctionControl on the device"]
  INSTR["instructor tab · a scenario trigger's Malfunction verb · the API"] -->|MalfunctionCommands| REG
  DT["DeviceTickSystem — every device, every frame"] --> STEP["MalfunctionStep"]
  DT --> RB["RifleBehavior.Tick"]
  STEP --> REG
  RB -->|refuse TRIGGER · read the drill · natural draw| REG
  RB --> AIM["WeaponDeviceAim.Seq — stepped only by a let-through press"]
  BT["BrainTickSystem — the man"] -->|fires on a Seq change| FIRE["the one fire path (RW-6)"]
  AIM --> BT
  REG -->|dtMalfunctions 260| TAB["instructor tab · measures · debrief"]
  REG --> HUD["STOPPAGE banner — virtual input only"]
  AI["an AI soldier: no device"] -.->|no weapon device ⇒ no stoppage in this design — WS-6| REG
  classDef dead stroke:#E65555,stroke-dasharray:4 3
  class AI dead
```
*What the picture shows that prose hid: the device tick already carries both the request step and the device's logic, so the jam needs no new tick,
no new wire and no change to the man or the weapon. The red edge is the open question: an AI soldier has no device.*

```mermaid
sequenceDiagram
  participant I as instructor / trigger / the device's own draw
  participant S as MalfunctionStep (device tick)
  participant R as RifleBehavior (device tick)
  participant M as the man's brain
  I->>S: Start(device, weapon.stoppage, within 5 s)
  S->>S: 649 lists weapon.stoppage ⇒ row #2 Active, Expected Cleared
  R->>R: TRIGGER pressed ⇒ stoppage Active ⇒ Refused + 1, Seq unchanged
  Note over M: no Seq change ⇒ no round — nothing else in the engine knows
  R->>R: CHARGE pressed (the kind's step) ⇒ row #2 Ended, Cleared (Mistakes 0)
  R->>R: TRIGGER pressed ⇒ let through ⇒ Seq + 1
  M->>M: Seq changed ⇒ fires
  Note over I,R: NATURAL — a let-through round: the device draws the scenario's chance (per-device seeded) ⇒ starts the row itself (Source Natural)
```

## 3. Decisions

| # | decision | why |
|---|---|---|
| **WS-1** | ⭐⭐ **a stoppage is a malfunction KIND of the weapon DEVICE** (`weapon.stoppage`), listed in the device type's TKB `Gen.Malfunctions` — nothing special, exactly as the rangefinder's and the designator's kinds | 🔒 R-2152; Malfunctions M-5 as written (round 1's widening withdrawn) |
| **WS-2** | ⭐⭐ **the device's brain decides everything about it**: while a stoppage row is Active, a TRIGGER press is REFUSED (counted in `Refused`, `Seq` not stepped); the drill read from the device's inputs ends the row **Cleared**; a wrong step counts `Mistakes` | 🔒 R-2152 — *"Nothing stops gun firing"*: the man's brain, the weapon and every fire path stay untouched |
| **WS-3** | ⭐ **the device may START a stoppage itself** from its parameters set by the scenario (a chance per let-through round, the device's own seeded random; `Source` Natural); ⭐ off unless the scenario gives a chance | 🔒 R-2152; off by default keeps every scenario and golden unchanged; seeded ⇒ the same run jams on the same round |
| **WS-4** | ⭐ the first kind, `weapon.stoppage`, is cleared by ONE step — **CHARGE** (the replica's charging handle; RW-9 gains the element; the virtual panel a key / chip); the kind's steps are a list, so `weapon.double-feed` (MAG out → CHARGE ×3 → MAG in) follows as data | the draft's first user is one step; a list costs nothing now |
| **WS-5** | ⭐ **scoring as proposed**: `Expected` Cleared + `WithinSeconds` ⇒ `MalfunctionReaction` met / not met; `Mistakes` and the refused presses (shots lost) on the debrief card | 🔒 R-2152 *"as you suggest"* |
| **WS-8** | ⭐⭐ **the STOPPAGE banner only when the device is NOT driven by a physical replica** (`DeviceInputBinding.Source` ≠ `Replica` / `Tracker`) — in purely virtual training it says so; with a replica he must deduce it from the weapon not firing | 🔒 R-2152 |

### ⏳ Two questions left — each with a lean

| # | question | ⭐ lean | what would change it |
|---|---|---|---|
| **WS-6** | **AI soldiers carry no device — do they jam?** | ⭐ **not in this design.** A stoppage is a device's malfunction; an AI soldier has no device, so nothing hosts it. If AI jams are wanted later (realism, the WWI fun pack F-25), that is a separate design — e.g. the AI's weapon gets the same kind through its own brain | you want AI riflemen to lose a few seconds to jams now |
| **WS-7** | **does the natural chance rise with barrel heat?** | ⭐ **no — the scenario's flat chance per round.** The heat lives on the WEAPON's `WeaponState`, another entity; the device reading it would be a cross-entity read for a small effect | you want hot barrels to jam more — then the device reads the weapon's heat as a declared read |

## 4. The feature-test scenarios *(R-4277 — the `checks.json` expect rows, up front)*

| scenario | what happens | expect rows (the machine) |
|---|---|---|
| `wm-instructor-stoppage` | a scripted trainee with a rifle at a lane fires at a face; a trigger starts `weapon.stoppage` on his device (within 5 s) at 10 s; he presses TRIGGER twice, then CHARGE, then fires again | ① the request Applied · ② the two presses refused (`memory.Refused` + 2, no round) · ③ the row Ended **Cleared**, `Mistakes` 0 · ④ a round after CHARGE · ⑤ the reaction met (cleared within 5 s) · ⑥ the HUD shows STOPPAGE while it stands (`Source` Script) |
| `wm-replica-no-banner` | the same, the device driven as a physical replica | ① the presses refused · ② ⛔ **no** STOPPAGE on the HUD · ③ CHARGE clears it |
| `wm-natural-seeded` | the scenario gives the device a chance 1.0 | ① a **Natural** row after the first round · ② exactly one round before it · ③ the same in run B |
| `wm-natural-off` | no chance given | ① no row in 60 s of fire |
| `wm-not-listed` | a request for `weapon.double-feed` on a 649 that lists only `weapon.stoppage` | ① Refused *"not in this type's list"* · ② no row |
| `wm-split` | `wm-instructor-stoppage` on the split cluster, the instructor's Start from a third node | ① the verdict reaches the sender · ② the row on the instructor's node · ③ no round while it stands |

Each passes `scripts/scenario-regression.sh <name>` and `python3 scripts/cluster-verify-split.py <name>`, the device logic under
`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`.

## 5. Slices *(after WS-6 / WS-7)*

| slice | builds | scenarios |
|---|---|---|
| **WS-S1** | `weapon.stoppage` registered + listed on 649 · `RifleBehavior`: refuse while Active, the CHARGE element and the drill, `Mistakes` · the banner rule | `wm-instructor-stoppage`, `wm-replica-no-banner`, `wm-not-listed`, `wm-split` |
| **WS-S2** | the natural draw from the device's scenario parameter | `wm-natural-seeded`, `wm-natural-off` |
| later | `weapon.double-feed`, `weapon.misfire` (data + step names) · the WWI gun (F-25) · AI jams (WS-6) | — |

⭐ Rails in the existing suites (T-1): the rifle device's tests (refuse while Active, the drill clears, a wrong step counts) — 0 B per steady frame (R-2084).

## ⛔ HISTORY — round 1 (`2026-12-06`), SUPERSEDED by R-2152 — do not quote

Round 1 proposed WM-1 … WM-7: the row on the CONTROLLING MAN (a carried weapon has no brain), the kinds on the WEAPON type (a widening of
Malfunctions M-5), the hold as a `WeaponState.Stoppage` byte read by `Magazine.Ready` and `CanFireNow`, the AI's drill time, a natural chance
raised by heat, scoring by the existing standard, a STOPPAGE banner always. 🔒 The user ruled instead that the stoppage is the DEVICE's malfunction,
handled wholly by the device's brain, nothing outside it changing; scoring as proposed; the banner only without a physical replica. Full text in git:
`8f93c2d9c8`.
