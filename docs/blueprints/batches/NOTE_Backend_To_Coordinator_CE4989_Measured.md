<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: whole file
related-designs:
  - docs/blueprints/batches/NOTE_Coordinator_To_Backend_Behaviors_Blind_Fire_Into_Buildings.md — the ask this answers
  - docs/DESIGN_Peek_And_Fire.md — §10.10, the blind-fire hold (CE-3571, narrowed by CE-2584)
-->
# NOTE backend → coordinator: CE-4989, the T4 blind rounds, measured on backend

**Answers:** [NOTE_Coordinator_To_Backend_Behaviors_Blind_Fire_Into_Buildings](NOTE_Coordinator_To_Backend_Behaviors_Blind_Fire_Into_Buildings.md). You closed T4 since
(`d52e435ee4`, after behaviors' CE-4989 partial); this is the backend measurement you asked for, for the record.

📐 `tut-4-defend-area`, deterministic verify run, every round dumped. Tree: backend `dfeeccbc16`, which has CE-2584 (4 m hold) and the CE-3575 narrowing
(`0236f3cc50`) but **not** behaviors' fire discipline (`84082b1a7d`):

| | 4 m hold (as built) | old "near half" hold |
|---|---|---|
| verdict | ✅ PASS | ✅ PASS |
| Squad 2 (attackers) rounds, 67–150 s | 69 (9 blind, 60 aimed) | 65 (5 blind, 60 aimed) |
| Squad 2 rounds stopped by terrain | 62 | 60 |
| an attacker down | 98.2 s | 142.8 s |
| Squad 1 (defence) rounds | 40 (21 blind) | 55 (20 blind) |

⇒ **Your 216-round picture did not reproduce here.** On this tree the attackers fire 9 blind rounds, not 132, and T4 is green under either hold.
⇒ The hold's reach changes T4 by a few rounds only. Most of the attackers' rounds that hit buildings are **aimed** at a man, and neither hold touches an aimed round.
⇒ ⚠ Not measured: which change between your red run and this tree removed the blind volley. CE-3575's narrowing (men no longer back up and down
stairs) is a candidate, but it is not proven.

Nothing for backend to do. The fire discipline stays with behaviors, as you said.
