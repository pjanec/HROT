<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — ui; PLAN_Tutorials R46, CE-13226)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 7, R46) and its outline; this file is T56's takes
  - ../../designs/devices/DESIGN_Simulated_Devices.md — OWNS the RWS console (§3.13f), the control of remote guns (D-149), Equip and Controls (D-173, D-175)
-->
# Tutorial T56 — The remote weapon station

Walked through the editor UI only (`POST /ui/input`), editor on `ui`. ⛔ No scenario file is edited (the header's description excepted), no authoring route.
⭐ What it teaches: a gunner's RWS — stick, SINGLE / BURST / AUTO, ranging a parked target, locking and leading a mover — and one console commanding two remote guns.

✅ **Models at the start:** `dv-rws-mg` · `dv-rws-modes` · `dv-rws-lock` · `dv-rws-point` · `dv-rws-two-guns` — 5 of 5 pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 56.1 | 🖥 | *New Scenario…* ▸ **basic-desert** ▸ `tutorials/tut-56-remote-weapon-station` | A flat range. | ✅ |
| 56.2 | 🖥 | *Add Entity ▸ Friendly… ▸ **HMMWV (RWS)*** ▸ place; name `RWS vehicle`; right-click ▸ *Rotate* ▸ click to the east | The station comes with the vehicle: gunner, gun, console. | ✅ |
| 56.3 | 🖥 | *Hostile… ▸* truck ▸ `Truck` 60 m out, 20° left; `Far truck` 340 m out, a few degrees right | A near target and a parked one. | ✅ |
| 56.4 | 🖥 | *Hostile… ▸ **T-72*** 150 m out, to the right; name `Tank`; *Orders ▸ Add task ▸ Move* ▸ *Pick Map* north across the front, speed 3 | A mover to lead. | ✅ |
| 56.5 | 🖥 | Tank ▸ *Brain ▸ Assign ▸ Standing procedure ▸* **InertSop** ▸ Apply | A range target holds its fire. | ✅ (⚠ without it the T-72 kills the gunner at 12 s — realism, not a defect) |
| 56.6 | 🖥 | *Friendly… ▸* search *RWS 7.62* ▸ **RWS 7.62 mm MG** ▸ two guns 100 m north, `Remote gun A`, `Remote gun B`; each ▸ *Rotate* east; *Brain ▸ What he does ▸ Choose…* ▸ **Remote operated** ▸ Apply | Two unmanned guns, waiting for a console. | ✅ |
| 56.7 | 🖥 | two trucks 70 m in front of them, `Truck A`, `Truck B` | A target for each. | ✅ |
| 56.8 | 🖥 | *Rifleman* 30 m behind, `Observer`; *Unit ▸ Kit ▸ + Equip…* ▸ search *console* ▸ **RWS console**; name `Operator console` | His own console. | ✅ (**CE-6665**, fixed) |
| 56.9 | 🖥 | console ▸ *Device ▸ Controls 1* ▸ Remote gun A · *Controls 2* ▸ Remote gun B | One console, two guns. | ✅ (**CE-6666**, fixed) |
| 56.10 | 🖥 | Save | — | ✅ |
| 56.11 | 🎬 | the trainee (the key's hands): possess the Rifleman ▸ view the console ▸ POWER ▸ ARM (refused during the self-test) ▸ ARM | Power, self-test, arm. | ✅ (key) |
| 56.12 | 🎬 | stick right ▸ FIRE (SINGLE) ▸ MODE ▸ FIRE (BURST) at the parked truck | The console ranges it; one round, then a burst. | ✅ (key) |
| 56.13 | 🎬 | stick left 20° ▸ MODE (AUTO) ▸ hold FIRE | A held burst on the near truck. | ✅ (key) |
| 56.14 | 🎬 | stick back, nose down ▸ TRACK as the tank crosses ▸ hold FIRE ▸ TRACK | Locked, the gun leads the mover. | ✅ (key) |
| 56.15 | 🎬 | the second station: POWER ▸ ARM ▸ SELECT ▸ ARM ▸ hold FIRE | SELECT steps to the other gun; only it fires. | ✅ (key) |

## 2. What the walk found

| id | what | state |
|---|---|---|
| **CE-6665** | *Equip…* offered no RWS console; a search in it listed soldiers and helicopters | ✅ FIXED, red-proved |
| **CE-6666** | an equipped console *"controls nothing"* — no *Controls* picks | ✅ FIXED, red-proved |
| P3 (in CE-6592) | deleting a crewed vehicle leaves its crew, gun and console lying where it stood · Add Entity search *RWS* also lists the earthworks | open |

## 3. The answer key

`scenarios/tutorials/tut-56-remote-weapon-station` — the scene above; `checks.json` drives two scripted stations (the vehicle's gunner and the Observer)
with the models' gestures. ✅ **23 of 23 pass** (32 s): ARM refused during the self-test · the parked truck ranged (325–350 m) and hit · SINGLE one round,
BURST a burst, AUTO · the near truck hit on a 20° lay · the moving tank locked, led and hit by more than 10 rounds · the second console finds both guns,
SELECT steps to gun B, gun A never fires and Truck A is never hurt.
