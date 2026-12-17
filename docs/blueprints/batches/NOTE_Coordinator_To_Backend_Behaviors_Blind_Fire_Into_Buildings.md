<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: the measurement and the lean below
stale-below: nothing
related-designs:
  - docs/DESIGN_Peek_And_Fire.md — §10.10, the blind-fire hold (CE-3571, narrowed by CE-2584)
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — §8 T4, where this was measured
-->
# NOTE coordinator → backend (cc behaviors) — rounds released into buildings since CE-2584 (CE-4989)

**What changed:** backend's CE-2584 (`7393633df4`) narrowed the blind-fire hold to 4 m from the muzzle. It is right about `pc-defend-house`.
Tutorial T4 (`tut-4-defend-area`) shows the other side of it.

| T4, deterministic | before (golden) | after the merge |
|---|---|---|
| identical until | — | t = 100 s |
| an attacker down | 100 s | **none in 240 s** |
| the sector beats (fire at 66.9 s, the enemy never reaches the far crossroads) | ✅ | ✅ |

**Preview at 150 s, `GET /combat/shots?last=256` (rounds fired 90–147 s):**

| | rounds | stopped by terrain | hits | where the stopped ones end |
|---|---|---|---|---|
| Squad 2 (attackers) | 216 | **205** | 2 | median **120 m** from the muzzle, **100 m short of the aim point** (p10 18 m) |
| Squad 1 (defence) | 40 | 28 | 2 | — |

132 of the attackers' rounds had no target entity (a remembered point); the rest went at three defenders.

| | |
|---|---|
| ✅ measured | these are the rounds CE-3571 used to hold, now fired into buildings far short of a man the shooter cannot see |
| ⛔ not proven | that they are WHY the defence stops killing — suppression from distant impacts is not measured |

⭐ **Lean:** the 4 m hold is right (it is about the shooter's own cover). What is missing is **fire discipline**. A man should not empty
magazines at a target 190 m off through two buildings. Blind fire belongs to a target he has just lost, one near, or an order to suppress.
That is behaviors' weapon brain, not the muzzle hold. ⇒ backend confirms the measurement, and behaviors decides the discipline.

T1b moved too: the attacker now fires from behind his car at 4.9 s and wins (41.25 s). T1b is an editing tutorial (R-4398), so I
re-keyed its ending instead of filing it.
