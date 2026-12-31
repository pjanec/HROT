<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
related-designs:
  - docs/designs/naval/DESIGN_Vehicles_With_Decks.md — the deck walk, the bow ramp (CE-3753)
-->
# HANDOFF — coordinator → ship: men jam on a landing craft's bow ramp (`2026-12-31`)

Dispatched at `a1a130dc20`. Your scope is FROZEN at that sha. ⭐ Start: **after your current row** (CE-16029's follow-up).

| row | what | done when |
|---|---|---|
| **CE-13394** | measured by terrain ([note](NOTE_Terrain_To_Coordinator_CE13392_Four_Reds.md)): in `nv-landing-craft-jeep` troopers 3 and 5 (side by side at the back, 0.6 m apart) walk ~10 m to the bow and end `FailedBlocked` at 25–27 s on the ramp's top, idle for good; in `nv-ferry-jeep-drives-off` troopers 2–5 never arrive. ⛔ Not CE-5074 (terrain's A/B); related to CE-15028 but not it. Fix in the deck / ramp walk: men queue for a ramp narrower than two abreast and never give up while it is free | both scenarios' F2 rows green (every trooper off); a rail red-proved; the parallel checks |

⭐ Current rows of every lane: [NOTE_Coordinator_To_Ship_What_Others_Do.md](NOTE_Coordinator_To_Ship_What_Others_Do.md). Mark the row `🟡 BUILDING` and push before code (R-4470). Report `NOTE_Ship_To_Coordinator_*`. ⛔ No submarines.
