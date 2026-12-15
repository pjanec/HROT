# HANDOFF — coordinator → backend: tutorial T3, a land vehicle's Attack never fires (CE-4975)

**Dispatched at `c29e8547a4`** (coordinator) · scope FROZEN at that sha — documents changed after it are FYI only; one that invalidates
the item ⇒ STOP and report. Cross-lane: the file is behaviors' `BasicVehicleSop` (behaviors is busy — R-4390 routes tutorial gaps to
backend and ui), exactly as backend built CE-4703 in it. Say it in the commit.

🔒 User, `2026-12-15` (R-4395): *"when adding helicopter or armed ground vehicle to the running scenario and ordered them to move or
attack, it did nothing; this would be a good other part to show working"*.

## Z-1 · CE-4975 — the vehicle's own contact reaction keeps pausing its Attack

📐 **Measured** ([tutorial §7](../../presentation/TUTORIAL_Editor_House_Defence.md), tracker [CE-4975](../Blueprint_Issues_Tracker.md)):
an M2 Bradley added in Preview, *Attack* ▸ *Rifleman 2* (221 m, behind a house corner). `GET /entities/{id}/brain`:

```
632.82 started LandPlatformAttack (Superior), replacing Idle
633.31 paused LandPlatformAttack for VehicleFightFromCover
633.31 started VehicleFightFromCover (Reaction, Contact) after FirstThreat
… four CoverSearch moves within 20 m, weapon "aiming" at a contact "how: reported", age 394 s, not in sight …
708.55 VehicleFightFromCover ended: Success  →  resumed LandPlatformAttack
708.98 paused LandPlatformAttack for VehicleFightFromCover   (AllClear 708.69, FirstThreat 708.84)
```
Rounds 300 / 7 / 2 unchanged after 90 s. *Move* works; the AH-64's `AirPlatformAttack` works (passes, rockets, Failure after 3 — as designed).

**Design basis.**
- [Exposure Cycle](../../designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md) §line 339 says *"a SEEDED memory never fires the
  `FirstThreat` sense the SOP reacts to"*. Measured: it does, through the attack's own seeding of its named target (CE-2230).
- Line 276: `LandPlatformAttack` is `Parallel(1){ UntilTargetDown ‖ the cycle }`. The contact reaction is the same cycle without the
  named target, so pausing the attack for it can only lose the target.
- R-199 ② ([Decision Layer](../../DESIGN_Decision_Layer.md)): a reaction pauses the task unless the order forbids reactions.
  `OrderConduct.Forbids(Attack)` is `None` (`OrderKind.cs:64`).
- CE-4703 (`BasicVehicleSop.cs:129`) is the precedent shape: a row below the self-defence rows (hit, launch, air) and above the contact
  row.

**Lean, two parts.** Both are needed: ② alone leaves real sight of a contact able to pause the attack. ① alone leaves a FirstThreat that
the design says cannot happen.
1. The contact row does not pre-empt a task that already runs the vehicle fight.
   - Read it from the running task's behaviour (`LandPlatformAttack` / `VehicleFightFromCover`); do not hard-code a name list if
     `BehaviorConduct` can carry it.
   - The self-defence rows stay above it.
2. The attack's seeding of its named target does not raise `FirstThreat` (§339 as designed). If that is the perception's edge and not
   the seed, say which and fold the as-built into §339.
3. Measure the infantry `PlatformAttack` against `BasicInfantrySop`'s contact row the same way, and report it. Fix it only if it loops
   the same way and the fix is the same row; otherwise file it.

**Acceptance — a scenario (R-4277), not only rails.**
- New: `scenarios/demos/…/va-attack-order-live` or similar — a Bradley on an *Attack* order against a Hostile 200 m off, behind a corner.
- Expect rows:
  - `{"on":"shot","by":"M2 Bradley IFV 1"}`
  - the target is out of the fight by ~90 s
  - no `TaskPaused` of the attack by a Contact reaction (if the grammar cannot say it, the first two rows are enough)
- Plus a `BasicVehicleSopTests` rail beside `CE4703_*`, red-proved.

**Gates (the report contract, CLAUDE.md rule 8).**
- `BasicVehicleSopTests` (full class) and the shipped-tree snapshot (re-record if purely additive, and say so).
- The vehicle scenarios CE-4703 ran:
  - `ua-hill-attack`
  - `ua-ifv-standoff`
  - `ua-javelin-lock`
  - `ua-tank-corner`
  - `uc-convoy-hit`
  - `uc-convoy-hit-ifv`
  - `va-pop-smoke`
  - `va-tank-kill-kinds`
- `scripts/scenario-regression.sh tut-1-house-duel tut-1b-house-duel-plan tut-2-squad-house` — no vehicle in them, so they must not move.
- The parallel-rule checks on the new rail (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`).

**Ids:** CE-4975 (this). Allocate any new row from backend's block.
