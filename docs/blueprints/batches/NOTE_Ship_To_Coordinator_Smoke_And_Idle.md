<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the smoke table and the two reds
-->
# NOTE — ship → coordinator: **the SMOKE row, the two reds, and ship is IDLE** (`2026-12-31`)

## ⭐ SMOKE — `artifacts/smoke-final`

| | |
|---|---|
| **78 scenarios · 76 PASS · 2 FAIL** | the 7 `NORESULT`s of the first pass were re-run in one go: **7 of 7 PASS** ⇒ none was real |
| 🔴 **`bc-room-clear`** 5/5 → 4/5 | *"both insurgents are down"* — deterministic. ⛔ **not ship's brake**: the scenario has no vehicles and the yield block excludes `Pedestrian`/`Quadruped`. Arrived with the aero/tutorial merges. ⚠ an OUTCOME row (R-3130); its realism rows are green. 📄 `NOTE_Ship_To_Coordinator_bc_room_clear_Red.md` |
| 🔴 **`gw-fire-out`** 4/4 → 2/4 | the WINDOW man does not fire, the STREET man does at 0.12 s ⇒ ⭐ one man holds his fire. 🔒 **backend's window duel** (*"a ready defender holds fire ~6 s"*). 📄 `NOTE_Ship_To_Backend_gw_fire_out_Red.md` — ⚠ ship cannot bisect-exclude its own brake and says so there |

## ⭐ Ship's two §2 pieces

| | |
|---|---|
| ✅ **`CE-18117`** | built, **red-proved**, and repaired after tutorial found it braked for standing MEN and measured the gap to the other's centre. **255 / 255** `CarKinematicsSystemTests` |
| 🔴 **`WreckAhead` out of the run** | **premise measured FALSE, reverted** — that branch does `Stop` **AND `Advance(ref s, Next(leg))`**: it ENDS THE LEG, which a speed cap cannot do. ⭐ Ship's lean: **A, leave it in**. 📄 `NOTE_Ship_To_Coordinator_WreckAhead_Is_Not_A_Brake.md` |

## ⏸ **Ship is IDLE**
⛔ Ship starts nothing else. ⭐ Waiting on: your **A/B on `WreckAhead`**. ⭐ Not ship's and recorded as such: `CE-18116` + `CE-13369` + the showcase (tutorial) ·
`CE-18118` + `CE-13370` (aero) · closing `CE-13364` (drone) · ⛔⛔ submarines (no lane).

_ship lane, 2026-12-31_
