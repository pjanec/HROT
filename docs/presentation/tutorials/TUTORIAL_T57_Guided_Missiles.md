<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — ui; PLAN_Tutorials R47, CE-13227)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 7, R47) and its outline; this file is T57's takes
  - ../../designs/devices/DESIGN_Simulated_Devices.md — OWNS the launchers, sight units and control boxes (§3.13b–g), Equip and Controls (D-173, D-175)
-->
# Tutorial T57 — Guided missiles

Walked through the editor UI only (`POST /ui/input`). ⭐ What it teaches: a lock-on launcher that will not fire untracked and can be re-targeted in flight,
a sight-guided (command) missile, and a stick-steered one.

✅ **Models at the start:** `dv-sight-procedure` · `dv-steer-manual` · `dv-lock-fire` · `dv-retarget-in-flight` · `dv-lock-lost` — 5 of 5 pass.
⚠ *Lock lost behind cover* stays with its model `dv-lock-lost` (13 cover objects placed by the model); the key does not repeat it.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 57.1 | 🖥 | *New Scenario…* ▸ **basic-desert** ▸ `tutorials/tut-57-guided-missiles` | A flat range. | ✅ |
| 57.2 | 🖥 | *Friendly… ▸* search *Spike-LR* ▸ **Spike-LR (tripod, lock unit)** ▸ (40, 20); name `Lock launcher`. *Rifleman* `Gunner` ▸ *Unit ▸ Board… ▸* the launcher | He sits at the launcher — the gunner's seat. | ✅ (**CE-6667**, fixed: he sat as loader) |
| 57.3 | 🖥 | *Hostile ▸ T-72* `Tank A` 560 m north, `Tank B` 95 m right of it | Two tanks. | ✅ |
| 57.4 | 🖥 | *Friendly ▸* **TOW (tripod, sight unit)** (440, 20), its `TOW gunner` boards; *Hostile ▸ Rifleman* `Target` 460 m north | A sight-guided launcher and a man. | ✅ |
| 57.5 | 🖥 | *Friendly ▸* **Malyutka (suitcase)** (20, 350) ▸ *Rotate* east ▸ *Brain ▸ What he does ▸* **Remote operated**; *Rifleman* `Observer` ▸ *Kit ▸ Equip… ▸* **9S415 control box** | A suitcase missile and its control box. | ✅ (**CE-6665**) |
| 57.6 | 🖥 | box ▸ *Device ▸ Controls 1 ▸* Malyutka | The box flies that missile. | ✅ (**CE-6666**) |
| 57.7 | 🖥 | *Hostile* truck `Decoy` straight ahead at 420 m; `T-72` `Tank C` 79 m right at 400 m; every man and tank ▸ **InertSop** | Targets hold their fire. | ✅ |
| 57.8 | 🖥 | Save | — | ✅ |
| 57.9 | 🎬 | trainee 1 (key): view the lock unit ▸ POWER ▸ ARM ▸ FIRE (nothing) ▸ TRACK ▸ FIRE ▸ VIEW ▸ GUIDE (stick) ▸ stick right ▸ TRACK ▸ GUIDE | It will not fire untracked; in flight he moves it to the other tank. | ✅ (key) |
| 57.10 | 🎬 | trainee 2 (key): view the sight ▸ crosshair on the man ▸ POWER ▸ ARM (refused in the self-test) ▸ ARM ▸ FIRE | The missile follows the sight line. | ✅ (key) |
| 57.11 | 🎬 | trainee 3 (key): view the box ▸ aim at the decoy ▸ POWER ▸ ARM ▸ FIRE ▸ stick right for 1 s | Steered by hand past the decoy into the tank. | ✅ (key) |

## 2. What the walk found

| id | what | state |
|---|---|---|
| **CE-6667** | *Board…* onto a crew-served weapon seated the man as loader — no way to man the gunner's seat, so his sight was not his | ✅ FIXED, red-proved |
| **CE-6666** (ext.) | the 9S415 box, a fire-control type that is not a *control unit*, still offered no *Controls* | ✅ FIXED (a fire-control box not mounted on a weapon offers them), red-proved |
| P3 (in CE-6592) | *Board ▸ List* offers tanks and the map camera; picking a non-carrier only says *Embark got no answer* | open |

## 3. The answer key

`scenarios/tutorials/tut-57-guided-missiles` — three scripted stations. ✅ **22 of 22 pass** (32 s): no launch before TRACK · launched in seeker ·
GUIDE → stick → TRACK B → seeker · Tank B hit, Tank A untouched · the TOW refuses ARM in self-test, guides, kills the man · the box never self-tests ·
the stick missile hits Tank C past an untouched decoy.
