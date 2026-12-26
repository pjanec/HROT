<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R53 (this row, CE-13233)
  - ../../designs/air-attack/DESIGN_Air_Combat.md — OWNS the pilots, the missile defence and the arena (AC-1 … AC-15)
  - TUTORIAL_T52_Air_To_Air.md — two against two, and out of missiles
-->
# T63 — The dogfight *(batch 7 row 4, CE-13233)*

## 1 · The models

`ac-skill-decides` · `ac-radar-chaff-beam` · `ac-two-missiles` pass (`2026-12-26`). `ac-sam-dodge` is red in one row, *a SAM missile is defeated*: the jet beams, drops decoys and lives, but the missiles end as *Detonated*. Not new: ship recorded the same scenario red and traced it to aero (`STATUS_Ship_HasComponent.md`); it is aero's. The third key therefore asks that no missile hits.

## 2 · Takes — walked `2026-12-27`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 63.1 | 🖥 | a blank scenario on `air-range` · *Friendly* **F-16C Fighting Falcon** in the west, *Hostile* **MiG-29 Fulcrum** in the east, nose to nose, 10 km | The same sky. The same height. | ✅ TKB 401 · 409 ⚠ from `POST /scenario/new`, as in T17 |
| 63.2 | 🖥 | each ▸ *Unit* ▸ *Height above ground* **2000** · *Pilot*: the F-16 **Ace**, the MiG **Rookie** · each ▸ **Attack** the other ▸ **Apply** | Only the pilots are different. | ✅ |
| 63.3 | 🖥 | 30 km north: one **F-16**, two **MiG-29** 2.5 km behind it, all **Veteran**, all **Attack** | And here: two on one, from behind. | ✅ |
| 63.4 | 🎬 | Preview | Skill wins the first. Two missiles at once decide the second. | rows of the first key |
| 63.5 | 🖥 | a second scenario · *Map Graphics… ▸* **Air Arena** on the middle · click its ring ▸ *Radius* **8000**, *Floor* **100** | How low may they fly? You decide. | ✅ ⭐ after CE-18080: a placed arena could not be selected ⚠ at the default floor of 300 m he may not fly low enough, and is hit |
| 63.6 | 🖥 | an **F-16** at 150 m, a **MiG-29** 5.5 km behind it at 2000 m, both **Veteran**, both **Attack** | Low, slow, and somebody is behind you. | ✅ |
| 63.7 | 🎬 | Preview | He turns across the missile. The radar loses him. | rows of the second key |
| 63.8 | 🖥 | a third scenario · *Hostile* **Radar SAM vehicle** at (−300, −100), **Rifleman (Stinger)** at (300, 150) · an **F-16** in the west, *Height* 120 ▸ **Move** (9000, 500), *Speed* 130 | He only wants to get past. | ✅ TKB 114 · 202 |
| 63.9 | 🎬 | Preview | Nobody told him to dodge. | rows of the third key |

## 3 · The answer keys

`scenarios/tutorials/tut-63-the-dogfight` — ⭐ **PASS 7 / 7**, golden recorded (`2026-12-26`): the rookie down at 15 s; two missiles inbound at 2.3 s.
`scenarios/tutorials/tut-63b-low-and-hunted` — ⭐ **PASS 4 / 4**, golden recorded (`2026-12-27`): he turns at 2.8 s, chaff from 8 s, no hit in 20 s.
`scenarios/tutorials/tut-63c-past-the-sams` — ⭐ **PASS 6 / 6**, golden recorded (`2026-12-27`): the SAM fires at 37 s, no missile hits, he flies on.
