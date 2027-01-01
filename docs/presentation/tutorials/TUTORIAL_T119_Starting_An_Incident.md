<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §1 what it teaches · §2 the takes · §3 weak spots. ⏳ NOT CLOSED: key 15 / 16, the last leg (the ambulance driving off) waits for CE-13434; a final walk follows
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R109 (this row, CE-13430)
  - docs/DESIGN_Scenario_Macros.md — §1.1 the instructor's incident list and how it is placed
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — what the HQ, the police and the paramedics do about it (§21.6i the medics)
-->
# T119 — Starting an incident during the exercise

## 1 · What it teaches

The instructor decides WHAT happens and WHERE, while the exercise runs. Nobody tells the town: people who see it phone, and the services answer.
Models: `ii-instructor-car-bomb`, `ir-traffic-accident`, `s6-street-fight`. Answer key `scenarios/tutorials/tut-119-instructor-injects` on `demo-city-green`: 15 / 16, the last row KNOWN RED (CE-13434).

## 2 · The takes — walked `2027-01-01`, through the UI only

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 119.1 | 🖥 | `New scenario…` ▸ **demo-city-green**; `Add Entity ▸ Neutral` ▸ **Hospital station**, **Police station**, and the macro **Emergency services** (it makes the dispatch centre) | a town that can answer |
| 119.2 | 🖥 | `Map Graphics ▸ Population area` along two pavements; Details ▸ **Civilians**, 12 each | somebody has to see it |
| 119.3 | 🖥 | Details ▸ Scenario ▸ **Civilian traffic**, Cars 50; save; the toolbar's pencil ▾ ▸ **Live**; Play | an ordinary morning |
| 119.4 | 🖥 | `View ▸ Windows ▸ Scenario ▸ Game master`; hover over an incident: what it does | the instructor's list |
| 119.5 | 🖥 | click **Traffic accident**, click the street on the map, **Heading 90**, **Run now** | what, where, now |
| 119.6 | 🎬 | the crash; passers-by phone the dispatch centre (Reports) | nobody scripted that call |
| 119.7 | 🎬 | a police car and an ambulance come; the paramedics treat the hurt, the worst one goes in first | triage |
| 119.8 | 🖥 | while they work: **Street fight**, a click on the other street, **Run now** | a second one, now |
| 119.9 | 🎬 | that street phones too; another police car goes there; the officer tells the two to stop | the town has more than one pair of hands |

## 3 · Weak spots — shown, not hidden

| what you see | why | where |
|---|---|---|
| ⛔ the loaded ambulance sets off and stops in front of the wrecks | it cannot back out and does not notice it is stuck: **CE-13434** ([note](../../blueprints/batches/NOTE_Drone_To_Coordinator_T119_The_Ambulance_Is_Boxed_In.md)) | `tut-119` |
| two incidents within 300 m of each other become ONE, and only the first is answered as it should be | the dispatch centre holds one incident at a time: **CE-13432** ([note](../../blueprints/batches/NOTE_Drone_To_Coordinator_T119_The_HQ_Answers_One_Incident.md)). The lesson places them 370 m apart | — |
| once in a while the pickup is held up by traffic and there is no crash | the accident is driven, not faked: if the street is blocked it does not happen. Place it on a clear stretch, or again | — |
| the fighters have parted by the time the police come from far away | the fight lasts about 80 s | place it nearer the station |

**Fixed on this walk:** CE-15055 (the place was hidden in a folded row; *Run now* worked without one; the tooltips were empty) · CE-15056 (six faults between a hurt man and his hospital) · CE-15057 (the admission inside the parallel brains) · CE-13421, by ship (two corners in turn).
