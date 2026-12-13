<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_UI_Tutorial_Authoring.md — batch 1 (U-1 … U-8), dispatched da2c1f8e45
  - HANDOFF_Coordinator_To_UI_Tutorial_Authoring_3D.md — batch 2 (V-1 … V-6), dispatched 90d2f9f719
  - ../../UX/DESIGN_Scenario_Lifecycle_Review.md — §2.9 / §2.10 (each LC row's status updated)
-->
# REPORT ui → coordinator: the tutorial authoring gaps — both batches

Scope frozen at the dispatch shas; R-4393 (no reorganising) kept — each temptation named below.

## Items

| item | CE | state | commit | proof |
|---|---|---|---|---|
| U-1 empty unit takes its first man | 4950 | ✅ | `9d0fd3cffc` | one predicate `UnitFacts.TakesMembers` (Commander… + ORBAT drop); rails on a squad built by the production composite path; live: ORBAT `canAcceptSubordinates` true without a roster |
| U-8 a lone man's Defend | 4959 | ⛔ behaviors | — | no Person-class `Defend` fulfiller; [NOTE → behaviors](NOTE_Ui_To_Behaviors_Lone_Man_Defend.md) |
| U-3 Brain tab uses the ONE task picker | 4954 | ✅ | `15485c00b4` | `TaskPicker.OpenFor` shared; rail: Brain list == Orders list |
| U-4 params form | 4955 | ✅ | `a98af90df3` | units, "default", hover help, target-or-place, hidden rows, Pick on map unclipped (`IFieldNotes` hook on the shared drawer) |
| U-2 a man's role | 4951 | ✅ | `98929efdbf` | mockup `unit-role-visual.svg` → frame matches; role in `SetCommander`, saved + reloaded; default from kit (`MemberRoles.DefaultFor`); medic not derivable → CE-6549 |
| U-6 labels declutter, point-first pick | 4957 | ✅ | `804039c8f0` | one pick rule in `FindTopmostInteractivePrimitive`; card declutter; rails |
| U-7 polish | 4958 | ✅ 9/11 | `f2882c8de7` | item 8 (*Open Asset* → *Open scenario*) left to CE-1028 (File menu, R-4393); item 9 (saved map view) is a feature → CE-6552 |
| U-5 the map's keyboard | 4956 | ✅ | `1195726a20` | real: a click on a window takes the keyboard; an armed tool now gives it back; `GET /ui/input` reports `mapHasKeyboard` |
| V-1 a floor in 3-D | 4961 | ✅ | `7e18db6614` | mockup `floor-3d-visual.svg`; one level model; `MoveToSurfaceLevel` (D6c) built; live: Level row and PgUp / PgDn move a man between floors; ⚠ the marker is depth-tested (behind a solid wall only the hint shows) → CE-6551 |
| V-2 open from Start | 4962 | ✅ (already) | `84c6b39bd8` (rail) | fixed by CE-6545 `5409ecb940`; live: Recent ▸ Edit and Open scenario… show the recovery question at Start |
| V-3 another side refused | 4964 | ✅ | `8b3de17ff2` | inside `ReparentRefusal`; Neutral allowed with either side (ui's call — say if not) |
| V-4 plan handles beat entity boxes in 3-D | 4965 | ✅ | `e022267e77` | same rule as U-6 |
| V-5 agent map points in 3-D | 1998 | ✅ | `f8d8616589` | `/view` and `/ui/map/menu` use the map's projection; live in 2-D and 3-D |
| V-6 thumbnails | 4967 | ⏸ not now | — | as dispatched |

## Gates (rule 8, summarised — each item's rows are in its commit / tracker row)

- Every new rail red-proved by a compiling mutation (U-7: the key one only — cosmetic, proportionate).
- Reds seen in the touched projects are proved PRE-EXISTING at `fdef90a3ea` (worktree build): CE-6550 lists them (NED entity-keyed set, AiShared file scans + R8 wording, 16 Editor.Tests incl. the two H5 picker rails CE-6548, the icon / label-first frame rails, `BlockOperationsTests.T3`). The menu goldens were stale (two new orders shifted the ids) — regenerated.
- ⚠ The full `Hrot.Presentation.Tests` run is OOM-killed around test 2,360 on this VM — only filtered classes run here.
- The atlas count rail (CE4271) was ui's own stale count after CE-6521's 21 terrain renders — updated.

## The tutorial takes that walk now (driven live with the NOTE's recipe)

T1: a squad takes its men (Commander…; the ORBAT drop is rail-only — no drag in our walks), a man's role, the Brain / Orders task pickers, the params form. 3-D: a man's floor by the Level row and by PgUp / PgDn; the map menu on a named unit. ⚠ Not walked live: V-3, V-4, placing in 3-D (the camera could not reach the right-click menu), the ORBAT drag.

## New ids (ui block)

CE-6548 (H5 picker rails — another lane's behaviours), CE-6549 (no medic kit to read), CE-6550 (pre-existing reds), CE-6551 (the on-top marker needs a no-depth primitive), CE-6552 (persist the scenario map's camera).
