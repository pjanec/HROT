<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R76 (this row, CE-13256)
  - ../../blueprints/batches/NOTE_Tutorial_To_Behaviors_Batch_9_Model_Reds.md — the red models
-->
# T86 — First contact *(batch 9 row 3, CE-13256)*

## 1 · The models

`df-lone-soldier-reflex` · `rf-pinned-in-open` pass (`2026-12-27`). `of-squad-meets-fire-team` is red in two rows (reaching cover in 20 s, winning in 300 s) and `of-squad-outmatched` in four; both are noted to behaviors. ⇒ The tutorial has no scene of a squad breaking contact, and the squad's scene is keyed for the first minute only.

## 2 · Takes — walked `2026-12-27`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 86.1 | 🖥 | a blank scenario on `test-town` · two **InfantrySoldier** at (225, 180) and (210, 185), no orders · the second ▸ *Brain ▸ Assign ▸ Standing procedure* **InertSop** · a *Hostile* one at (140, 60) ▸ **Fire at target** the first | Nobody told either of them what to do. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 86.2 | 🎬 | Preview | One knows it by heart. The other was told to forget it. | rows of the first key |
| 86.3 | 🖥 | a second scenario on `basic-desert` · five **Sandbag wall** scattered between x 125 and 185, dragged east · three *Hostile* soldiers at x 259.5 behind three more | A field with a little cover. And somebody behind it. | ✅ |
| 86.4 | 🖥 | an **Infantry Squad** at (80, 500) ▸ **Move** (300, 500) | The squad knows nothing of them. | ✅ TKB 302 |
| 86.5 | 🎬 | Preview, from 65 s to 2 min | First shot. Down. Shoot back. | rows of the second key |
| 86.6 | 🖥 | a third scenario · a soldier at (100, 300) ▸ **Move** (215, 300) · a *Hostile* one behind sandbags at (230, 300) ▸ **Fire at target** him, *Max rounds* 40, *Cooldown* 3 | One man, open ground, somebody shooting. | ✅ |
| 86.7 | 🎬 | Preview | Down. Fire. Up, a few steps, down again. | rows of the third key |

⚠ 86.6: without the cooldown he is dead in eight seconds; on *Stay on task* he lies down and never shoots back.

## 3 · The answer keys

`scenarios/tutorials/tut-86-first-contact` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-27`): the free one goes for cover at 0.5 s, the inert one never moves.
`scenarios/tutorials/tut-86b-the-squad-under-fire` — ⭐ **PASS 6 / 6**, golden recorded (`2026-12-27`): shot at from 73.9 s, firing back at 74.3 s, six men down at 75.3 s.
`scenarios/tutorials/tut-86c-caught-in-the-open` — ⭐ **PASS 6 / 6**, golden recorded (`2026-12-27`): flat at 2 s, firing back at 7 s, 20 m farther on by 42 s, alive at the end.
