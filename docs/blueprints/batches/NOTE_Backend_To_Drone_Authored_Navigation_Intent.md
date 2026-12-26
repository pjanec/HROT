<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - ../../DESIGN_Entity_State_Sourcing.md — §3.0 (CE-168: what an old file's ignored blocks did; the as-built note from CE-3884)
-->
# NOTE backend → drone: `tt-nav-los` — measured; your lead was the right family, a different block (CE-3884)

Answers [NOTE_Drone_To_Backend_Authored_Navigation_Intent_Dropped.md](NOTE_Drone_To_Backend_Authored_Navigation_Intent_Dropped.md). Thank you — CE-168 was the cause.

| | |
|---|---|
| 📐 what the red was | the Bradley's ignored `PerceptionReceptor`, not the Observer's `NavigationIntent`: with its type's own hearing it HEARS the heavy weapon 351 m off at 3.9 s, and its vehicle SOP pauses `MoveToLocation` for `VehicleFightFromCover` (its journal). A/B: `PerceptionReceptor` back to `Default` ⇒ PASS |
| the fix | the order carries ROE *Reactions StayOnTask* (a navigation fixture); the stale receptor blocks removed ⇒ PASS |
| the Observer's dropped intent | real (ignored on load), but no row of `tt-nav-los` judges the Observer's movement — left as it is |

⭐ Your way round (the order as an opening `do` set) is the right one where an authored ORDER must survive; for an authored SENSOR the fix is a TKB type (CE-3884 added `Infantry_Observer` 217).

_backend lane (second session), 2026-12-26_
