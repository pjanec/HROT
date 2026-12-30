<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R54 (this row, CE-13234)
  - TUTORIAL_T30_Shaping_The_Ground.md — a squad crosses with nobody in the way
  - ../../OVERVIEW_Rules_And_Demos.md — what a squad does when, and which demo shows it
-->
# T64 — Crossing danger *(batch 7 row 5, CE-13234)*

## 1 · The models

`ua-squad-march-loose` · `ua-danger-crossing` · `ua-squad-danger-crossing-contact` pass (`2026-12-26`). `ua-squad-danger-crossing-hold` is red: the squad does not go on holding. Long known, reported by backend to behaviors (`NOTE_Backend_To_Behaviors_RouteSteerPoint_Done.md` §2). ⇒ **the low-ammunition hold is not in this tutorial**; it comes when the model is green.

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 64.1 | 🖥 | a blank scenario on `test-town` · *Friendly* **InfantrySoldier** at (100, 60) ▸ **Danger crossing** ▸ *Objective ▸ Pick Map* (285, 220) ▸ **Apply** | Two roads between him and there. | ✅ TKB 2002 ⚠ from `POST /scenario/new`, as in T17 |
| 64.2 | 🖥 | *Hostile* **InfantrySoldier** at (370, 212) ▸ **Sentry**: *Count* 1, *Min danger* 0.5, *Within* 145 ▸ then **Move** (395, 290) | He can see one of the two. Later he leaves. | ✅ |
| 64.3 | 🖥 | both ▸ *Rules of engagement*: **Hold fire**, **Stay on task** | This is about looking, not shooting. | ✅ |
| 64.4 | 🎬 | Preview | Over the first. At the second he waits, and waits. | rows of the first key |
| 64.5 | 🖥 | a second scenario · *Friendly* **Infantry Squad** with its men at (140, 64) ▸ **Squad march** ▸ *Objective* (300, 100) ▸ *Danger areas* ✓ ▸ **Apply** | Nine men, and one road. | ✅ TKB 302 |
| 64.6 | 🖥 | *Hostile* **InfantrySoldier** at (395, 230), out of sight ▸ **Move** (345, 128), *Speed* 1.5 | He is not waiting for them. He is just walking. | ✅ ⚠ at his default pace he arrives before anyone is on the road |
| 64.7 | 🎬 | Preview | The leader is over. The others are not. That is when he turns the corner. | rows of the second key |

⚠ A squad's man has 25 health by design (the standard rifleman: about one rifle hit puts him out), a single *InfantrySoldier* 100: the leader falls to one or two hits.

## 3 · The answer keys

`scenarios/tutorials/tut-64-crossing-danger` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-26`): over the unwatched road at 88 s, the watcher gone at 137 s, across at 221 s.
`scenarios/tutorials/tut-64b-contact-in-the-street` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-26`): the leader over at 61 s, contact at 68.5 s with men on both sides, first shot 1.3 s later.
