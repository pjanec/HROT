<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 what it teaches · §2 the takes · §3 weak spots
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R106 (this row, CE-13345)
  - docs/blueprints/batches/STEER_Coordinator_To_Ui_Batch_13_Deferred.md — moved to ui
-->
# T116 — Craft at sea

## 1 · What it teaches

A boat is a vehicle like any other: a man boards it from the water, it takes orders, its gun is crewed.
Models: `nv-jet-ski-ride`, `nv-tanker-holds-course`, `nv-patrol-boat-engages` (all green). Answer key
`scenarios/tutorials/tut-116-craft-at-sea` on `sparse-sea-mini`: ⭐ **PASS 14 / 14**, golden recorded (`2026-12-29`): the jet ski ridden, the tanker on its line, the bow gun on the speedboat

## 2 · The takes — walked `2026-12-29`, through the UI only

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 116.1 | 🖥 | `Add Entity ▸ Jet ski`, and an `InfantrySoldier` in the water beside it | he floats where you put him |
| 116.2 | 🖥 | the man: **Orders ▸ Embark**, Vehicle: the jet ski, Role: **Driver** | the seat is a choice |
| 116.3 | 🖥 | the jet ski: **Wait**, then after 0.7 min **Move** south | wait for the rider |
| 116.4 | 🖥 | `Crude tanker (Suezmax)`: **Move** 1.5 km east | 322 m takes its time |
| 116.5 | 🖥 | `Patrol boat (18 m)`: **Move**, then **Attack** the hostile speedboat | run first, then shoot |
| 116.6 | 🎬 | Preview: he climbs on and rides; the tanker works up and holds its line; the bow gun opens up at the end of the leg | three kinds of craft |

## 3 · Weak spots — shown, not hidden

| what you see | why |
|---|---|
| the patrol boat's crew stand as loose rows in the ORBAT | the Command view lists only the chain of command; the Structure view nests them |
| the jet ski waits a fixed time for its rider, not for him | a plan's *then* offers a delay or a task's end, on one unit |

**Fixed on this walk:** CE-6707 — a swimmer placed on the sea lay on its bed in the editor, and was saved there.
