<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — ui; PLAN_Tutorials R36, CE-13216)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 6, R36)
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — OWNS the course block (§27) and the editor's Training course section (§51, kits CE-6647-6)
  - ../../designs/training/DESIGN_Training_Stations.md — OWNS check-in, check-out, spawn points and their refusals
  - TUTORIAL_T38_The_Rifle_Range.md — the course setup this one repeats in short
-->
# Tutorial T46 — The trainee's check-in

Walked through the editor UI only (`POST /ui/input`). No scenario file edited but the header description; no authoring route.
What it teaches: a one-man start point, a role with a second kit, and what a check-in is refused for.
✅ Models at the start (PLAN §1): `tr-checkin-point-taken` · `tr-checkin-replica-busy` · `tr-checkin-authored-role` · `tr-checkout-despawn` pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 46.1 | 🖥 | *New scenario…* ▸ basic-desert ▸ `tutorials/tut-46-trainee-check-in` | A flat range. | ✅ |
| 46.2 | 🖥 | *Add Entity ▸ Map Graphics… ▸ Spawn Area* ▸ draw a square ▸ Enter · *Deploy Role* ▸ click beside it | Where he starts, and who he becomes. | ✅ |
| 46.3 | 🖥 | *Shape* tab ▸ **Spawn at ▸ This point, one man** | One man at a time, exactly here. | ✅ (**CE-6662**: no surface made a point) |
| 46.4 | 🖥 | *Rules ▸ + Add ▸ More… ▸ MemberEvaluation*: title, `macros/evaluation/marksmanship`, `trainees`, `self` ▸ Apply | What scores him. | ✅ |
| 46.5 | 🖥 | *Scenario ▸ Training course*: tick · Kind rehearsal · Role name `Trainee` · Person *TraineeBody* · **+ Add kit** `Grenadier`, *Rifleman (grenadier)* | His own body, and a kit he may ask for. | ✅ (**CE-6661**: kits had no surface) |
| 46.6 | 🖥 | Ctrl+S | — | ✅ |
| 46.7 | 🎬 | DEV-001 checks in at desk-01 with binoculars B-V01 (the key's hands) | He appears on the point. | ✅ (key) |
| 46.8 | 🎬 | DEV-002 asks for B-V01, then B-V02 | Held kit is refused; free kit is given. | ✅ (key) |
| 46.9 | 🎬 | DEV-002 asks a kit the role lacks, then the taken point | No such kit. Spawn taken. | ✅ (key) |
| 46.10 | 🎬 | DEV-001 checks out; DEV-002 deploys with kit 1 | His man goes, the point is free, a grenadier stands there. | ✅ (key) |

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6661** | P2 | a role's extra kits had no editor surface | ✅ FIXED (*Training course ▸ Kit n / + Add kit*) |
| **CE-6662** | P1 | no editor surface made a spawn point (a drawn area is "anywhere inside") | ✅ FIXED (*Shape ▸ Spawn at*) |
| P3 | — | the station's own check-in spawns the role's person and offers no kit choice (kits are asked through the deploy client) · a new Deploy Role / Spawn Area shows side *Neutral* on *Unit* while it spawns *Blue* | CE-6592 |

## 3. The answer key

`scenarios/tutorials/tut-46-trainee-check-in` — the scene above. ✅ 13 of 13 pass (live, no golden).
