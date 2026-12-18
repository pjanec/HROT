<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file — the ORDER of the behaviors lane's modern-front queue
related-designs:
  - ../../designs/modern-front/PLAN_Modern_Front.md — the programme
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §12 stages, §13 the trench's default (R-4416)
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §11 build order (the drone war)
-->
# STEER coordinator → behaviors — the ORDER of your modern-front queue

**Dispatched at** `63b035a1fd`; ⭐ **re-dispatched at `365e5fb99c`** (rule 1a — unstarted: not an ancestor of `behaviors`).

⭐⭐ **`2026-12-18` — the visuals come FIRST (user), so: work GROUP A NOW, in parallel with the other lanes' visuals; groups B–F wait until the
visuals land** ([DESIGN_Trench_Fighting §14](../../designs/modern-front/DESIGN_Trench_Fighting.md); the coordinator tells you when). 🔒 User:
*"Let's do that first, please, before we start fixing the behaviors."* · then *"let behaviors work on group A in parallel"*. ⇒ after group A,
check this file for the go; nothing new here ⇒ stop and report. ⭐ The ORDER only: no handoff is amended (rule 1). Every item keeps its own handoff, design and scenario.

🔒 **User, `2026-12-18`:** *"I think the behaviors lane haven't yet taken the handoffs. If you think that we should reorder the behaviors development,
please do it."*

**The principle:** fix what is shipped and already red first; then what has NO backend dependency; then what waits for backend. 📐 Measured
`2026-12-18`: every backend item these depend on is still OPEN (drone war CE-13023…13027, trench fighting stage 1 CE-13042 / CE-13043), so an
item that needs one would stall you.

| # | item | what | red today / judged by | needs | from |
|---|---|---|---|---|---|
| **A — shipped and red (realism)** |||||
| 1 | **CE-13057 ①** | guard the squad's and the lone man's drone rows OFF during a ground fight (only the guard — ②③ come with #9) | a drone overrides every defence today; `front-trench-assault-under-drone` | — | [NOTE](NOTE_Coordinator_To_Behaviors_Trench_Default_And_Drone_Priority.md) |
| 2 | **CE-3586** | the foxhole man rises to fire again | `front-foxhole-vs-rifle` row ② red | — | backend's root cause in the row |
| 3 | **CE-2592** | the T2 / T4 defence hits no one | tutorials T2 / T4 red; their goldens wait on it | — | the row |
| **B — the trench, basics (scenarios exist, red)** |||||
| 4 | **CE-13015** | a defending squad takes up the trench | `front-trench-occupy` rows ① ①b ③ red | — | [Modern_Front_Trenches](HANDOFF_Coordinator_To_Behaviors_Modern_Front_Trenches.md) |
| 5 | **CE-13058** | `TrenchDefend.Hold`: the quiet watch (ground watch, sky post, rest, rotation) + the SOP row "in a trench, no task" — ⭐ Hold only; WatchCorner waits for #12 | `front-trench-quiet-watch` (the sky post may be a plain watcher until #10) | #4 | [NOTE](NOTE_Coordinator_To_Behaviors_Trench_Default_And_Drone_Priority.md) |
| 6 | **CE-13017** | crouched along the trench; leave it together | `front-trench-move`, `front-trench-exit` | — | [Modern_Front_Trenches](HANDOFF_Coordinator_To_Behaviors_Modern_Front_Trenches.md) |
| 7 | **CE-13040** | who may climb in / out (VT-4) | rails | — | [Climb](HANDOFF_Coordinator_To_Behaviors_Climb.md) |
| **C — the soldier under a drone (no backend dependency)** |||||
| 8 | **CE-13028** | `AirThreat` (Kind, AttackingMe) | rails | — | [Drone_War](HANDOFF_Coordinator_To_Behaviors_Drone_War.md) |
| 9 | **CE-13029 + CE-13057 ②③** | `ShelterFromAir` revised; the "drone ATTACKING me" top row; back to his bay | `front-hold-fire`, `front-trench-fpv-in-assault` | #8 | Drone_War + NOTE |
| 10 | **CE-13030** | `SkyWatch` (and #5's sky post becomes it) | `front-sky-watch`, `front-trench-quiet-watch` | #8 | Drone_War |
| **D — after backend's trench stage 1 (CE-13042, CE-13043)** |||||
| 11 | **CE-13050** | `TrenchDefend` WatchCorner / Grenade / Reinforce / FallBack | `front-trench-defend` | CE-13043 | [Trench_Fighting](HANDOFF_Coordinator_To_Behaviors_Trench_Fighting.md) |
| 12 | **CE-13049** | `TrenchClear` — ⭐ **CE-13018 (the trench assault drill) is built AS this**; close both with one commit | `front-trench-clear`, `front-trench-assault` | CE-13042, CE-13043, #7 | Trench_Fighting |
| 13 | **CE-13052 → CE-13051** | challenge / answer, then the platoon's `ClearTrench` | `front-trench-linkup` | #12 | Trench_Fighting |
| **E — after backend's drone war (CE-13023 kill chain, CE-13024 kinds)** |||||
| 14 | **CE-13031 → CE-13034 → CE-13032 → CE-13033** | recon drone, target priority, FPV hunt, bomber raid | the drone-war scenarios (§10) | CE-13023, CE-13024 (CE-13027 the post, for the targets) | Drone_War |
| **F — after backend's stage 3 (CE-13044 jammer, CE-13045 bunkers)** |||||
| 15 | **CE-13053, CE-13054** | `UseJammer`; the bunker handover | `front-jammer-burst`, inside `front-trench-clear` | CE-13044, CE-13045, #12 | Trench_Fighting |

⭐ **When a group waits for backend, go on to the next group** (R-106: stop the item, never the batch). ⭐ Report each item's scenario rows as
you close it; I re-verify on merge.

**Backend's side is already in that order:** its [trench handoff](HANDOFF_Coordinator_To_Backend_Trench_Fighting.md) puts stage 1 (CE-13042,
CE-13043) FIRST — it is all group D waits for.
