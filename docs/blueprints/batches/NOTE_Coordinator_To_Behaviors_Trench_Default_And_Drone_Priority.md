<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §13 OWNS this: the trench's default (Hold) and the drone-vs-ground-fight priority (R-4416)
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §6.3: what it changes in SquadShelterFromAir / ShelterFromAir / SkyWatch
  - HANDOFF_Coordinator_To_Behaviors_Trench_Fighting.md — the trench-fighting handoff this ADDS to (not amended — rule 1)
  - HANDOFF_Coordinator_To_Behaviors_Drone_War.md — the drone-war handoff this ADDS to (not amended — rule 1)
-->
# NOTE coordinator → behaviors — the trench's default, and a drone and infantry at once (CE-13057, CE-13058, R-4416)

**Dispatched at** `e452b3382c` (+ this commit). ⭐ Two NEW rows that ADD to your trench-fighting and drone-war handoffs — neither handoff is amended
(rule 1). Fit them in where they belong in your queue; CE-13057 is a realism defect in what is shipped today.

🔒 **User, `2026-12-18`:** *"What should a soldier do by default if located in the trenches with no special task? Should he defend it? Meaning
watching for enemy soldiers? What if there are drones and enemy soldiers at the same time?"* — then, on the lean: *"approved, write it into the
designs and Define the feature test scenarios. And send nodes or handoffs to lanes."*

## What I measured (so you need not re-derive it)

| | where |
|---|---|
| the squad's drone row sits ABOVE "squad under fire" and has no guard like the contact rows' `NotDefending` ⇒ a drone heard in the last 3 s sends EVERY man to shelter, even mid-assault | `Hrot/Subsystems/Hrot.SimHost.Tests/Snapshots/ShippedTrees/BasicSquadSop.tree.txt`, row `c7029000-…-000000000010` vs `c2123000-…-000000000010` |
| the lone man's drone row sits above hit / near miss / contact | `BasicInfantrySop.tree.txt`, row `c7029000-…-000000000020` |
| no task ⇒ `Idle` (man) / `SquadHold` only while an enemy is known (squad) — nobody watches a quiet trench | the last rows of both tables |

## The two rows

| row | build (design §13.3) | judged by (§13.4) |
|---|---|---|
| **CE-13057** — realism | ① guard the squad's and the lone man's drone rows OFF while a ground fight is on (fired / fired on / the enemy assaults) · ② a new TOP row for the man: *"a drone ATTACKING me (`AirThreat.AttackingMe`) → ShelterFromAir"* — the one air reaction a fight never suppresses · ③ `ShelterFromAir` ends by returning him to the bay he left (the occupant state, R-4405) | `front-trench-assault-under-drone`, `front-trench-fpv-in-assault` |
| **CE-13058** — feature | `TrenchDefend.Hold`: a ground watch per fireteam (crouched, still, facing the enemy's side), one `SkyWatch`, the rest still under cover, rotation (default 20 min, scenario-tunable); an SOP row *"in a trench, no task → TrenchDefend"* that a squad reaches alone AND under a platoon | `front-trench-quiet-watch` |

**Priority (TD-2):** an FPV attacking me › an enemy at my corner › enemy infantry in sight › a recon drone.

## The scenarios

⭐ The rows are in design §13.4, phrased in the existing grammar (`task`, `perceives`, `shot`, `exposed`, `bunched`, `near`, `field`). Build each
scenario with its feature (R-4277), in `scenarios/demos/modern-front/`, on the same V-trench ground as `front-trench-occupy`.
⚠ **One grammar gap you may hit:** `task` rows have never carried a `quantifier` (`front-trench-assault-under-drone` ② needs "5 or more men in
`ShelterFromAir`"). ⇒ extend the grammar (cross-lane is fine — say so in the commit), ⛔ never judge it from a log.

## Gates (rule 8 contract)

Your own: the rails of the touched SOP / behaviour classes, the three new scenarios + `front-hold-fire` (the no-fight half must not regress) +
`front-trench-occupy` + `front-foxhole-vs-fpv`, each with its expect-row counts; `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` on the rails (the guard
reads the squad's sensing — a cross-entity read, declare it); the cluster tier for the scenarios (R-4405).
