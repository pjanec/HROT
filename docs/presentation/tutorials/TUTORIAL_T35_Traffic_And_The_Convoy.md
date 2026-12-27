<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §3 the takes · §4 what the walk found · §5 the answer key
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · §2e R25 (this row, CE-13203)
  - ../../designs/vehicle-tactics/DESIGN_Road_Convoy.md — OWNS the convoy order (C-9) and its rules
  - ../../blueprints/Architect_Question_93_Sumo_Traffic_Node.md — OWNS civilian traffic: the settings are one scenario entity (R-4021)
  - ../../DESIGN_Simulated_User_Input.md — the walker, `scripts/ui_walk.py`
-->
# T35 — Traffic and the convoy *(batch 4 row 2, CE-13203)*

## 1 · The models — all four pass *(`2026-12-26`, at `7392dd1245`)*

| model | terrain | what it shows | rows |
|---|---|---|---|
| `cv-red-lights` | `demo-city` | the lead with its beacon crosses on red, the column with it | ✅ 10 |
| `cv-no-cut-in` | `demo-city` | no civilian car enters a gap in the column | ✅ 10 |
| `cv-offroad-join-leave` | `city-battle` | the column joins a road, keeps its lane, leaves it | ✅ 15 |
| `cv-blocked-road` | `demo-city` | it waits behind a breakdown, whole, and goes on once it is cleared | ✅ 10 |

⚠ 190–490 s of wall time each (600 cars, a city terrain). The answer key uses fewer cars; `demo-city` stays, because traffic needs a terrain with a traffic net.

## 2 · The editor questions

| # | question | answer |
|---|---|---|
| ① | how is a convoy ordered? | each vehicle takes its own *Convoy* task: the lead with a *Destination*, every other one with the same destination, a *Lead* and a *Rank*. *Mode* stays *Auto*: it drives in the traffic when there is any, else on its own route |
| ② | how is civilian traffic added? | ⭐ click empty ground ▸ the *Scenario* tab ▸ **Traffic ▸ Civilian traffic** (new, CE-18040). The *demo-city* recipe of *New Scenario* also starts with it |

## 3 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 35.1 | 🖥 | a blank scenario on `demo-city` | A city with its own streets and traffic lights. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 35.2 | 🖥 | nothing selected ▸ *Scenario* tab ▸ **Traffic** ▸ tick **Civilian traffic** ▸ *Cars* **300** | One tick, and the city drives. | ✅ |
| 35.3 | 🖥 | frame the avenue at (145, 1510) ▸ *Add Entity ▸ Friendly…* ▸ `military` ▸ **MilitaryAPC** ▸ press on the lane and **drag south** before letting go; four, 15 m apart | Drag as you place: it faces that way. | ✅ TKB 2001 |
| 35.4 | 🖥 | the first ▸ *Orders ▸ + Add task* ▸ **Convoy** ▸ *Destination ▸ Pick Map* on (145, 735) ▸ tick **Priority** ▸ *Speed* **12** ▸ **Apply** | The lead: where to, how fast, beacon on. | ✅ |
| 35.5 | 🖥 | right-click it ▸ **Copy plan**; right-click the second ▸ **Paste plan** | Give the others the same order. | ✅ since CE-18041 the plan shows at once |
| 35.6 | 🖥 | in the pasted task: *Lead ▸ Pick on the map* ▸ the first vehicle; *Rank* **1** ▸ **Apply**; then ranks 2 and 3 | Then only two things change: whom to follow, and the place in line. | ✅ |
| 35.7 | 🖥 | *Ctrl+S* | Save. | ✅ |
| 35.8 | 🎬 | Preview: the column drives down the avenue and through the red light | The lead has its beacon on. The column crosses as one. | the key's rows L |
| 35.9 | 🎬 | cars beside and behind it | Nobody cuts in. | the key's rows R |

⏸ The other two models (leaving the road and rejoining it, a blocked road) are the same order in another place; not walked.

## 4 · What the walk found

| id | what | state |
|---|---|---|
| CE-18040 (civilian traffic in the Scenario form) | a scenario's traffic could not be seen, changed or added | ✅ built |
| CE-18041 (the Orders tab after *Paste plan*) | the tab said *"No plan"* on a unit that had just got one | ✅ fixed |

## 5 · The answer key

`scenarios/tutorials/tut-35-traffic-and-the-convoy` — ⭐ **PASS 12 / 12** (`2026-12-26`): the lead crosses the light on red at 56 s, the last vehicle at 61 s, the lead arrives at 66 s; cars come within 12 m from 62 s on and none cuts in until 92 s (the first run stopped those rows at 61 s, before any car was near — they are longer now).
