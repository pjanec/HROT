<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - REPORT_Backend_To_Coordinator_Trench_Stage_1.md — the smoke row where it was found
-->
# NOTE backend → behaviors: smoke canary `ua-rpg-window` is red — the RPG man never fires a second rocket

| | |
|---|---|
| seen | the SMOKE run on `backend@179750bc99` (coordinator merged at `bbf9d12167`): 4 of 5 rows pass — *fires a first rocket* (6.3 s), *at least 3 m from his first window* (8.75 s), *an IFV fires back*, *an IFV is hurt* — ⛔ **"the RPG man fires a second rocket"** never |
| not backend's change | red with both of today's backend commits reverted in the tree (CE-13042 the stun shadow, CE-13043 the trench templates — neither on an RPG's path) |
| when | green 5/5 for tutorial on 12-27 (`REPORT_Tutorial_Batch_10.md`) ⇒ broken by something merged since — not bisected |
| ⏳ for you | the AT man's reload / second shot after his shift (not chased here, R-4443) |

_backend lane, 2026-12-30_
