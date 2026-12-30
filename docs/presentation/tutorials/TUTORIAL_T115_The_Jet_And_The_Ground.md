<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 what it teaches · §2 the takes · §3 weak spots
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R105 (this row, CE-13344)
  - docs/blueprints/batches/STEER_Coordinator_To_Ui_Batch_13_Deferred.md — moved to ui
-->
# T115 — The jet and the ground

## 1 · What it teaches

A route says how high above the ground, not how high: the jet picks one clearing height per leg and climbs before the hill.
Models: `ac-cruise-altitude`, `ac-gcas-ridge`, `ac-gcas-inverted`, `ac-map-edge` (all green). Answer key
`scenarios/tutorials/tut-115-the-jet-and-the-ground` on `air-range`: ⭐ **PASS 13 / 13**, golden recorded (`2026-12-29`): a height per leg over the hills and past the map edge

## 2 · The takes — walked `2026-12-29`, through the UI only

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 115.1 | 🖥 | `Add Entity ▸ F-16C` with a drag for its heading | it starts in the air |
| 115.2 | 🖥 | `Map Graphics ▸ Route`, four corners over the hills, Enter | the path |
| 115.3 | 🖥 | right-click the route ▸ **Edit Route**; each waypoint: **220 m/s**, **Height above ground 300** | height over the ground, not sea level |
| 115.4 | 🖥 | the jet: **Orders ▸ Follow route**, pick the route | go |
| 115.5 | 🖥 | a second jet and route that leaves the terrain's edge and returns | the map has an edge, flying does not |
| 115.6 | 🎬 | Preview: one level per leg, climbing before the high ground | it looks ahead |
| 115.7 | 🖥 | a third jet: Unit tab ▸ **Height above ground 1200**, **Start speed 400**, **Dive angle 60**, **Inverted On** | an upset, set up in four fields |
| 115.8 | 🎬 | Preview: ground-collision avoidance takes the stick and pulls it out; `ac-gcas-ridge` shows the ridge case | it saves a pilot who would not |

## 3 · Weak spots — shown, not hidden

| what you see | why | scenario |
|---|---|---|
| **a jet sent 50 m above the ground over hills can fly into one** | found on this walk, **CE-6705**, with aero ([note](../../blueprints/batches/NOTE_Ui_To_Aero_Jet_Crashes_On_A_50m_Route.md)); the key does not include that jet | — |

**Fixed on this walk:** CE-6706 — a plane's start speed, dive and inversion could not be authored.
