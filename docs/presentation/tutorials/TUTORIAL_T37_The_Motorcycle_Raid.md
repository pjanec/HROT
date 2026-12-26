<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 what the walk found · §4 the answer key
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · §2e R27 (this row, CE-13205)
  - ../../designs/vehicle-tactics/DESIGN_Motorcycle.md — OWNS the bike: the drive-by, the pillion's fire, the swarm, the parked bomb
  - ../../DESIGN_Entity_Interactions.md — B4: who may take which seat (Put aboard…)
-->
# T37 — The motorcycle raid *(batch 4 row 4, CE-13205)*

## 1 · The models *(`test-town`)*

`ua-moto-drive-by` · `ua-moto-drive-by-grenade` · `ua-moto-swarm-raid` · `ua-moto-parked-bomb` — run `2026-12-26`: `ua-moto-swarm-raid` and `ua-moto-parked-bomb` pass; `ua-moto-drive-by` and `ua-moto-drive-by-grenade` are RED (the post shoots the bike dead first; CE-18046). The tutorial builds the drive-by from nothing: a bike, two men, one order.

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 37.1 | 🖥 | a blank scenario on `test-town` | One street, one post, one motorcycle. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 37.2 | 🖥 | *Add Entity ▸ Hostile…* ▸ `motorcycle` ▸ **Motorcycle** ▸ press at (40, 200) and **drag east** | An empty motorcycle. Drag to point it. | ✅ TKB 115 |
| 37.3 | 🖥 | two hostile **Riflemen** beside it, two friendly ones at the post (200, 214) · (206, 215) | Two riders. Two sentries. | ✅ TKB 200 |
| 37.4 | 🖥 | the bike ▸ *Crew & cargo ▸ Put aboard…* ▸ the first man | The first man takes the back seat: he is the one who shoots. | ✅ *Passenger* |
| 37.5 | 🖥 | *Put aboard…* ▸ the second man | The second takes the handlebars. | ✅ *Driver* (CE-18042) |
| 37.6 | 🖥 | *Orders ▸ + Add task* ▸ **Drive by** ▸ *Target ▸ Pick on the map* ▸ a sentry ▸ *Escape ▸ Pick Map* at (390, 200) ▸ **Apply** | Whom to pass, and where to run. | ✅ |
| 37.7 | 🖥 | each sentry ▸ *Brain ▸ Assign ▸ Rules of engagement ▸ Fire* ▸ **Return fire** | Who shoots first? Tell the sentries: not you. | ✅ (CE-18043) |
| 37.8 | 🖥 | *Ctrl+S* | Save. | ✅ |
| 37.9 | 🎬 | Preview: the ride up, the slow pass, the shots, the escape | It slows down only to shoot. | the key's rows D |

⭐ The speeds are left at 0: the order's own defaults are the pass at 4 m/s starting 40 m out, and the ride at 14 m/s (`DriveByParamsJsonDto`).
⏸ The other three models are the same bike with *Throw* ticked, more bikes, or a bomb aboard; not walked.

## 3 · What the walk found

| id | what | state |
|---|---|---|
| CE-18042 (*Put aboard…* never filled the driver's seat) | the second man was dropped without a word, so an empty vehicle could get no driver | ✅ fixed, seen live: seat 0, *Driver* |
| CE-18043 (the Brain tab did not publish its rules-of-engagement drop-downs) | a walk could not set them; a person could | ✅ fixed, seen live |
| CE-18045 (a man against a wall lands on the roof) | after the raid a sentry in cover at Block B's wall stands 20 m up, on the roof | 📋 backend |

⭐⭐ **A lesson of the scene:** left to themselves the sentries see the bike at 130 m and shoot it dead. The raid works only because the post may not shoot first — that is what a raid like this lives on, and the take says so.

## 4 · The answer key

`scenarios/tutorials/tut-37-the-motorcycle-raid` — ⭐ **PASS 8 / 8**, golden recorded (`2026-12-26`): the pillion fires at 14.1 s, a sentry answers 0.3 s later, the bike is past the post at 18 s and away at 42 s. The pillion is killed and stays on the bike; who is hit is an outcome and is not judged (R-3130).
