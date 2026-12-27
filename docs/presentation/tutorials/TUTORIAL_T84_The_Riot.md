<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R74 (this row, CE-13254)
  - TUTORIAL_T22_The_Crowd.md — the first protest: placing a crowd and giving it its orders
  - ../../DESIGN_Civilians_And_Crowd_Control.md — OWNS anger, provocation, the riot and the police orders
-->
# T84 — The riot *(batch 9 row 1, CE-13254)*

## 1 · The models

`ua-civ-provocation` · `ua-civ-riot-stone` · `ua-civ-melee` · `ua-armed-gas-throwback` pass (`2026-12-27`).

## 2 · Takes — walked `2026-12-27`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 84.1 | 🖥 | a blank scenario on `test-town` · eight **CivilianAdultMale**, *Neutral*, round (200, 266), each ▸ **Civilian hsm** ▸ *Protest* ✓ ▸ *Protest at ▸ Pick Map* (224, 265) | A protest. So far, a calm one. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 84.2 | 🖥 | *Attitude* for each: 0.6 · −1 · 0.2 · 0 · −1 · 0.8 · −1 · 0.4 | Some would never throw a stone. Some are waiting for a reason. | ✅ |
| 84.3 | 🖥 | a **SecurityShield** and two **SecurityBaton** 65 m west ▸ **Move** to (194, 259 / 265 / 271) ▸ **Hold the line** ▸ *after* 0.25 *min* ▸ **Baton charge** ▸ *Pick point on map* (212, 265), *Reach* 8, *Seconds* 12 ▸ **Hold the line** | Three policemen: walk up, stand, charge. | ✅ ⭐ after CE-18090: the charge's place was typed numbers |
| 84.4 | 🎬 | Preview | The first blow is the reason. | rows of the first key |
| 84.5 | 🖥 | a second scenario · *Add Entity ▸ Map Graphics ▸ **Stone Source***, four clicks round (109, 200), Enter · three protesters on it, one *Instigator* ✓ · a policeman at (96, 200) ▸ **Idle** | Loose stones, and one man who came for trouble. | ✅ |
| 84.6 | 🎬 | Preview | He is a civilian until he throws. | rows of the second key |
| 84.7 | 🖥 | a third scenario · a **SecurityLauncher** at (90, 200) ▸ **Fire at point** ▸ *Pick point on map* (103, 200), *Mount* 2, *Rounds* 1 · the *Instigator* also *Panic at* 1.5 | One gas canister. One man it does not scare. | ✅ ⚠ which weapon is *Mount* 2 stands nowhere in the form (CE-18092) |
| 84.8 | 🎬 | Preview | It comes back. | rows of the third key |

⚠ Hold the line for a minute instead of 15 seconds and the police's presence alone tips the first man, before any charge (so does the model).

## 3 · The answer keys

`scenarios/tutorials/tut-84-the-riot` — ⭐ **PASS 7 / 7**, golden recorded (`2026-12-27`): the first blow at 35.8 s, and the first rioter with it.
`scenarios/tutorials/tut-84b-the-first-stone` — ⭐ **PASS 7 / 7**, golden recorded (`2026-12-27`): the first stone at 1.8 s, the policeman down at 35.5 s.
`scenarios/tutorials/tut-84c-the-gas-comes-back` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-27`): picked up at 2.8 s, thrown back at 4 s.
