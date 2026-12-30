<!--STATUS
state: LIVE
updated: 2026-12-28 (first walk - ui; PLAN_Tutorials R102, CE-13288)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 10, R102)
  - ../../DESIGN_Temperament_And_Stress.md — OWNS nerve, obedience, stress and breaking
  - ../../UX/DESIGN_Initial_State.md — OWNS the Character settings (§4.2)
-->
# Tutorial T112 — Nerve, bravery and the wounded

Walked through the editor UI only (`POST /ui/input`), terrain **cqb-village**. No scenario file edited but the header description.
✅ Models at the start (PLAN §1): `ts-fire-discipline` · `ua-posture` · `ua-revive` pass. ⛔ `ts-aggression` is red —
[NOTE](../../blueprints/batches/NOTE_Ui_To_Behaviors_Ts_Aggression_Red.md); the bravery part is left out.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 112.1 | 🖥 | *New scenario…* ▸ cqb-village ▸ `tutorials/tut-112-nerve-bravery-and-the-wounded` · two **Rifleman** `Regular`, `Militia` | Two men, two temperaments. | ✅ |
| 112.2 | 🖥 | Militia ▸ *Brain ▸ Settings* ▸ **Obedience** 0.28 · **Nerve** 0.07 | One is easily shaken. | ✅ (CE-6687) |
| 112.3 | 🖥 | both ▸ *Assign ▸ Rules of engagement ▸ Fire* **Hold fire** | They only endure. | ✅ |
| 112.4 | 🖥 | two hostile **Machine gunner** 110 m south ▸ *Task* **Fire at point** (10 m behind each man, z 4, 22 rounds, 1.3 s) · *SOP* **InertSop** | Fire over their heads. | ✅ (CE-6688: a sentry gun cannot be given it) |
| 112.5 | 🖥 | a **Rifleman** and an **Armed Hostile** (InertSop) 250 m away ▸ Save | A man to wound. | ✅ |
| 112.6 | 🎬 | (key) rounds crack over the two: the militiaman breaks, the regular does not | Nerve decides. | ✅ (key) |
| 112.7 | 🎬 | the rifleman shoots the enemy ▸ is wounded ▸ killed ▸ revived | Dead he does nothing; revived he fights. | ✅ (key, the instructor's hand) |

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6687** | P3 | a fresh man's *Unit* tab has no *Character* section until the *Brain* tab has set a value | open |
| **CE-6688** | P3 | the task list offers a sentry gun no *Fire at point* (the model `ts-fire-discipline` sets it in its file) | open |

⚠ *Posture chosen from health without flicker* has no machine cue; the key judges the wounded man alive, dead and revived.

## 3. The answer key

`scenarios/tutorials/tut-112-nerve-bravery-and-the-wounded` — the scene above; health by the instructor's rows, as `ua-posture` / `ua-revive`. ✅ 8 of 8 pass, no golden.
