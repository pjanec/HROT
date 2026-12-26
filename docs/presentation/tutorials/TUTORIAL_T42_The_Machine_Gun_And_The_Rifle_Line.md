<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 the answer key
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R32 (this row, CE-13212)
  - ../../designs/weapons/DESIGN_Weapon_Systems.md — OWNS a weapon that stands on its own: setting up, crewing, packing
-->
# T42 — The machine gun and the rifle line *(batch 5 row 1, CE-13212)*

## 1 · The models

`ua-weapon-systems` (a man sets up an M2) · `c8-open-200` (two rifle lines, a measurement) — the first passes; the second is a count over many runs, not a verdict (one run says nothing). ⚠ `m2-engage` stands on Štěchovice, which is not in this checkout: not run here. The tutorial stands on `basic-desert`.

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 42.1 | 🖥 | a blank scenario on `basic-desert` | Open ground. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 42.2 | 🖥 | *Add Entity ▸ Friendly…* ▸ **M2 HMG** ▸ press at (300, 100) and **drag north** | A gun is a thing of its own. Point it. | ✅ TKB 600 |
| 42.3 | 🖥 | five friendly **Riflemen**: four in line to its right, one behind it | Four for the line. One for the gun. | ✅ TKB 200 |
| 42.4 | 🖥 | the fifth ▸ *Orders ▸ + Add task* ▸ **Set up weapon** ▸ *Weapon ▸ Pick on the map* ▸ the M2 ▸ **Apply** | A gun fires for nobody. Give it a man. | ✅ ⚠ a gun placed on the ground stands ready (*Deployed*): he only has to take it, 2 s |
| 42.5 | 🖥 | four hostile **Riflemen** at y 440 ▸ the first ▸ **Move to location** ▸ in front of the line ▸ **Apply** | They will walk straight at us. | ✅ |
| 42.6 | 🖥 | right-click him ▸ **Copy plan** · each of the others ▸ **Paste plan** | One order, copied to the rest. | ✅ |
| 42.7 | 🖥 | *Ctrl+S* | Save. | ✅ |
| 42.8 | 🎬 | Preview: he takes the gun and they wait | Ready — and silent. Nobody shoots at what he cannot see. | the key's rows C, R |
| 42.9 | 🎬 | the enemy at about 110 m: the gun and the line together | Now everyone at once. | the key's rows E |

⭐ No step was blocked: everything it needed was already in the editor.

## 3 · The answer key

`scenarios/tutorials/tut-42-mg-and-rifle-line` — ⭐ **PASS 14 / 14**, golden recorded (`2026-12-26`): the gun is manned at 2 s, the enemy is within 150 m at 34 s, the gun fires at 50 s, the line from 59 s; not a round before.
