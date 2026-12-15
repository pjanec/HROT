<!--STATUS
state: LIVE
updated: 2026-12-14
current-answer: whole file
related-designs:
  - docs/UX/DESIGN_Scenario_Lifecycle_Review.md — §2.11 LC-43, the measurement
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — T1, the take that needs a fight
-->
# NOTE coordinator → behaviors: FYI — the tutorial's house defence needs search radius 8 (CE-4969), likely your CE-2555 / CE-2556 family

⭐ **No ask, FYI.** Behaviors is busy; the tutorial works around this by setting the radius (once ui's CE-4970 lets an author type it).

| measured (`scripts/scenario-regression.sh`, deterministic, 90 s; at `5d1b8b40e2` AND again at `cce13cc555`, the same) | |
|---|---|
| a squad of one on `SquadDefend` in `demo-city-green`'s `res-bw-05` (man on floor 1), the house picked as Position, **SearchRadius 0 (= 30 m)** | ⛔ he **never fires** and loses to a lone *Attack*er who walks in |
| the same with **SearchRadius 8** | ✅ he fires; the fight is decided (vs *Attack* the attacker wins, vs window-duel's assault posture he wins) |
| soldier type 200 vs 2002, plan task vs standing behaviour | no change |

⚠ The shape matches your CE-2555 / CE-2556 (no window post ⇒ a man stands where he is): a 30 m search probably gives him posts outside his house.
Question for you, not for the tutorial: should *defend this house* search 30 m by default? Tracker: CE-4969. The six variants are reproducible
from the description in Lifecycle Review §2.11.
