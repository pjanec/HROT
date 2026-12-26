<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 what the walk found · §4 the answer key
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · §2e R26 (this row, CE-13204)
  - ../../designs/air-attack/DESIGN_Air_Operations.md — OWNS the aircraft's attack and strike behaviours
  - ../../UX/DESIGN_Map_Interaction.md — Q3: an aircraft is placed in the air; Shift parks it
  - TUTORIAL_T34_The_Drone_Pilot.md — the other half of that rule (a drone parked with Shift)
-->
# T36 — Attack from the air *(batch 4 row 3, CE-13204)*

## 1 · The models *(`basic-desert`)*

`ua-air-strike` · `ua-air-defence` · `ua-air-attack` · `ah-flame-attack` — all four pass (`2026-12-26`). The tutorial takes one scene from each of the first two: a bomb on a technical, and an attack the ground answers.

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 36.1 | 🖥 | a blank scenario on `basic-desert` | Open desert: nowhere to hide. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 36.2 | 🖥 | *Add Entity ▸ Hostile…* ▸ **Technical (HMG)** at (600, 300) · **Pickup (Toyota)** at (480, 520) · **Rifleman (Stinger)** at (560, 120) | Two targets, and one man with a missile. | ✅ TKB 104 · 106 · 202 |
| 36.3 | 🖥 | 9 km west ▸ *Friendly…* ▸ `thunderbolt` ▸ **A-10C Thunderbolt II** ▸ press and **drag east** | An aircraft is placed flying. Drag to aim it. | ✅ TKB 405, 300 m up at (-8500, 300) |
| 36.4 | 🖥 | 2 km east ▸ **AH-64 Apache** ▸ press and **drag west** | The helicopter comes from the other side. | ✅ TKB 406, 37 m up |
| 36.5 | 🖥 | the A-10 (from the ORBAT) ▸ *Orders ▸ + Add task* ▸ **Strike** ▸ *Location ▸ Pick Map* on the technical ▸ *Target ▸ Pick on the map* ▸ the technical ▸ **Apply** | A strike: a place, and what stands there. | ✅ |
| 36.6 | 🖥 | the Apache ▸ *+ Add task* ▸ **Attack** ▸ *Target ▸ Pick on the map* ▸ the pickup ▸ **Apply** | An attack: just the target. It finds its own way in. | ✅ |
| 36.7 | 🖥 | *Ctrl+S* | Save. | ✅ |
| 36.8 | 🎬 | Preview: the Apache comes in; the Stinger is fired; it breaks off low | The ground shoots back. | the key's rows D |
| 36.9 | 🎬 | the A-10's run and its one bomb | One pass, one bomb. | the key's rows B |

## 3 · What the walk found

| what | state |
|---|---|
| *Strike* on an aircraft shows the artillery's fields too (*Sheaf, Observer, Impact in s*) — a person must know to leave them alone | CE-18044 (hide them per performer), P3, open |

⭐⭐ **A lesson of the scene:** one gunner has ONE missile. With the A-10 4 km out both aircraft arrived together, he fired at the A-10 and the Apache was never warned. A *Wait* before the strike does not help: an aircraft that waits keeps flying straight on, over the gunner. **Distance is the timer** — the A-10 starts 9 km out.

⭐ No step of this walk was blocked: everything it needed was already in the editor.

## 4 · The answer key

`scenarios/tutorials/tut-36-attack-from-the-air` — ⭐ **PASS 11 / 11**, golden recorded (`2026-12-26`): the Stinger is fired at the Apache at 35 s, it is under 30 m by 41 s; the A-10 releases at 53 s, the bomb bursts at 61 s within 25 m of the ordered place. ⚠ The technical has driven 90 m by then (it reacts to the helicopter) and is damaged, not destroyed: **a strike hits a place, not a vehicle**.
