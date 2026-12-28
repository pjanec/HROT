<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — ui; PLAN_Tutorials R89, CE-13269)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 9, R89) and its outline; this file is T99's takes
  - ../../UX/DESIGN_Details_Forms.md — OWNS the Unit tab the Stowed-in row sits on
-->
# Tutorial T99 — Friend, foe and civilian

Walked through the editor UI only (`POST /ui/input`). ⭐ What it teaches: a soldier engages the most threatening hostile and never a civilian; a covert armed man turns
hostile only when he aims.

✅ **Models at the start:** `ua-threat-ranking` · `ua-armed-draw-aim` · `ua-armed-blend-back` · `civ-afghan-village` — 4 of 4 pass.
⚠ `ua-armed-blend-back`'s scene (only the patrol that saw him remembers) is **not** in a key.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 99.1 | 🖥 | *New Scenario…* ▸ **test-town** ▸ `tutorials/tut-99-friend-foe-and-civilian` | A town. | ✅ |
| 99.2 | 🖥 | **Rifleman** (friendly); three hostile riflemen (43 m · 100 m · behind the tower); **CivilianAdultMale** 20 m off; an Afghan man and woman | Friend, foe, civilian. | ✅ |
| 99.3 | 🖥 | *Brain ▸ Assign* **Combat posture** ▸ *Objective* pick ▸ *SOP* **InertSop**; the others **InertSop** | He advances; the rest stand. | ✅ |
| 99.4 | 🎬 | (key) | The near armed man first; never a civilian. | ✅ (key) |
| 99.5 | 🖥 | *New Scenario…* ▸ `tut-99b-the-covert-man`: **CivilianAdultMale**, **Rifleman**, **Pistol (pick-up)** | A civilian and a rifleman. | ✅ |
| 99.6 | 🖥 | the civilian ▸ *Carries ▸ Add…* ▸ click the pistol; the pistol ▸ *Unit ▸* **Stowed in ▸ Hidden** | A man with a hidden pistol. | ✅ (**CE-6673**: no such field) |
| 99.7 | 🖥 | the civilian ▸ *Orders*: **Civilian** (after 8 s) → **Station weapon** (Hands, 10 s) → **Attack** *Target* Rifleman 1 ▸ Apply | His plan. | ✅ |
| 99.8 | 🎬 | (key) | Drawn, still neutral; aiming makes him hostile. | ✅ (key) |

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6673** | P1 | a carried weapon could not be hidden or slung in the editor | ✅ FIXED (*Unit ▸ Stowed in*), rail red-proved |

## 3. The answer key

| key | what | result |
|---|---|---|
| `scenarios/tutorials/tut-99-friend-foe-and-civilian` | `ua-threat-ranking` with two villagers | ✅ 5 of 5 pass |
| `scenarios/tutorials/tut-99b-the-covert-man` | `ua-armed-draw-aim` | ✅ 7 of 7 pass |

No goldens.
