<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — ui; PLAN_Tutorials R92, CE-13272)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 9, R92) and its outline; this file is T102's takes
  - ../../DESIGN_Sensing.md — OWNS sight, hearing and memory (§8.6e the perception suite)
-->
# Tutorial T102 — Sentries and the senses

Walked through the editor UI only (`POST /ui/input`). ⭐ What it teaches: a sentry's view cone hides a man behind him until he is heard; a hidden enemy is
remembered, then forgotten; a man crouched behind a hedge is not seen across the field.

✅ **Models at the start:** `ld-sentry-surprise` · `pe-seen-then-hidden` · `pe-seen-shooter` · `front-line-terrain-short` — 4 of 4 pass.
⚠ `pe-seen-shooter` (one contact per shooter) is **not** in a key. The front-line map is 4 × 4 km, so the tree line is bt-range's hedge.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 102.1 | 🖥 | *New Scenario…* ▸ **bt-range** ▸ `tutorials/tut-102-sentries-and-the-senses` | A sentry post. | ✅ |
| 102.2 | 🖥 | *Friendly* ▸ **InfantrySoldierHumanEyes** (185,80), drag north (heading); two *Hostile* **Rifleman** | 200 degrees of view. | ✅ |
| 102.3 | 🖥 | the sentry ▸ *Brain ▸ Assign* **Hold** (Person hold), **InertSop**; Hostile A ▸ *Orders* **Move to location** (198,150), *Fire* **Hold fire**; Hostile B ▸ **Move to location** (185,40) then **Fire at point** | One crosses, one creeps up. | ✅ |
| 102.4 | 🎬 | (key) he sees A; B is unknown until he fires; then he perceives him | A shot turns his head. | ✅ (key) |
| 102.5 | 🖥 | *New Scenario…* ▸ `tut-102b-seen-then-hidden`: two listeners, a walker; all **Hold fire**, **Stay on task**, **InertSop**; walker **Move to location** behind House A | An enemy crosses. | ✅ |
| 102.6 | 🎬 | (key) identified while he crosses; remembered; forgotten | Out of sight, not yet out of mind. | ✅ (key) |
| 102.7 | 🖥 | *New Scenario…* ▸ `tut-102c-the-hedge-hides`: two riflemen **Hold stance ▸ Crouched** (behind the hedge, in the gap), a **Red Watcher** south of it | Hide, or be seen. | ✅ |
| 102.8 | 🎬 | (key) only the man in the open is seen | The hedge hides. | ✅ (key) |

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6676** | P3 | the *Move to location ▸ Location* tooltip showed design citations ("rules §9.8.0, )") | ✅ FIXED, rail red-proved |

## 3. The answer key

| key | what | result |
|---|---|---|
| `scenarios/tutorials/tut-102-sentries-and-the-senses` | `ld-sentry-surprise`, plus the sight rows the model leaves to a live check | ✅ 5 of 5 pass |
| `scenarios/tutorials/tut-102b-seen-then-hidden` | `pe-seen-then-hidden` with two listeners, no squad | ✅ 4 of 4 pass |
| `scenarios/tutorials/tut-102c-the-hedge-hides` | the tree-line rows of `front-line-terrain-short` | ✅ 2 of 2 pass |

No goldens.
