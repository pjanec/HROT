<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — ui; PLAN_Tutorials R91, CE-13271)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 9, R91) and its outline; this file is T101's takes
  - ../../DESIGN_Weapon_Layers.md — §5l OWNS burst length by range and suppressing fire at a remembered position
  - ../../UX/DESIGN_Initial_State.md — OWNS the Unit form's *Knows about* (CE-6675)
-->
# Tutorial T101 — Grenades and suppressing fire

Walked through the editor UI only (`POST /ui/input`). ⭐ What it teaches: a grenade over a low wall bursts by its fuze and hurts by posture and cover; men run clear
or throw it back; bursts are sized by range, and a man suppresses a place he only remembers.

✅ **Models at the start:** `bt-grenade-posture` · `rf-grenade-reaction` · `ua-grenade-or-rifle` · `rifle-bursts` — 4 of 4 pass.
⚠ `ua-grenade-or-rifle`'s choice (rifle or grenade) is **not** in a key.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 101.1 | 🖥 | *New Scenario…* ▸ **bt-range** ▸ `tutorials/tut-101-grenades-and-suppressing-fire` | A range with a low wall. | ✅ |
| 101.2 | 🖥 | **Rifleman (grenadier)** `Thrower` (110,22); two **Rifleman** behind the wall: `Standing`, `Prone` | A thrower and two men. | ✅ |
| 101.3 | 🖥 | Thrower ▸ *Orders* **Fire at point** ▸ *Pick point on map* short of the wall ▸ Mount 1 ▸ Rounds 1 ▸ *Brain* **InertSop** | One grenade. | ✅ |
| 101.4 | 🖥 | the two men ▸ *Brain ▸ Assign* **Hold stance** (Standing / Prone), **InertSop**, *Reactions* **Stay on task** | Stand, or lie down. | ✅ |
| 101.5 | 🎬 | (key) it bursts after the fuze; the standing man is hurt, the prone man is not | Posture is cover. | ✅ (key) |
| 101.6 | 🖥 | *New Scenario…* ▸ **basic-desert** ▸ `tut-101b-run-or-throw-back`: a hostile grenadier 15 m from four **Rifleman**, **Fire at point** in their middle | A grenade lands among them. | ✅ |
| 101.7 | 🎬 | (key) they run clear; one throws it back; all live | Throw it back. | ✅ (key) |
| 101.8 | 🖥 | *New Scenario…* ▸ `tut-101c-short-and-suppressing-bursts`: a pair 40 m apart (**Rifleman**) and a pair 200 m apart (**InfantrySoldier**, sight 150 m); each *Brain ▸ Assign* **Combat posture** (*Here*, *Stay*, *Watch towards* the other), **InertSop** | Near and far. | ✅ |
| 101.9 | 🖥 | the far pair ▸ *Unit ▸ Knows about ▸ Add…* ▸ click the other | He knows where the enemy is. | ✅ (**CE-6675**) |
| 101.10 | 🎬 | (key) the near pair fires 2–3 round bursts; the far pair suppresses with 3–5 | Short bursts, long bursts. | ✅ (key) |

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6675** | P1 | *Knows about* was forgotten after 5 s (score 1), so the far pair never fired | ✅ FIXED (score 500), rail red-proved |

⚠ Observation, not filed: the picker orders equal matches by recent use, so *Rifleman* is not always the first tile — read the tile's name.

## 3. The answer key

| key | what | result |
|---|---|---|
| `scenarios/tutorials/tut-101-grenades-and-suppressing-fire` | `bt-grenade-posture` (25 HP men, so *hurt* is < 25) | ✅ 4 of 4 pass |
| `scenarios/tutorials/tut-101b-run-or-throw-back` | `rf-grenade-reaction` (mortal men: all alive at the end) | ✅ 3 of 3 pass |
| `scenarios/tutorials/tut-101c-short-and-suppressing-bursts` | `rifle-bursts`, Near and Supp pairs | ✅ 8 of 8 pass |

No goldens.
