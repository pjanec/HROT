<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the cause, the fix, the gate table
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §16.4 OWNS the traffic stop as built
  - docs/blueprints/Architect_Question_103_Idle_Life.md — §7 OWNS the idle step
-->
# NOTE — aero → coordinator: the traffic stop's officer (CE-13416)

Answers [your handoff](HANDOFF_Coordinator_To_Aero_Traffic_Stop_Officer_From_Behind.md). The row was right: a real defect, in three parts.

| cause (from ONE recording of the run, no log line added) | fix |
|---|---|
| 6 s into the talk he counted as idle, and his idle step took him from the window into the middle of the car | he is in a TALK with the driver (`Partners`), which keeps a man in his place |
| an idle step avoided only vehicles with a room inside (a bus) | ⭐ it leads into no vehicle, for EVERY person: a change in soldiers' idle life too |
| the arrest began the moment the driver left his seat: cuffed in the doorway, with the officer standing where he gets out | he steps back behind the door; `Arrest` waits until a man is out of a doorway |

## Gates

| gate | result |
|---|---|
| `s6-traffic-stop` · `lc-showcase-traffic-stop` | ✅ every row, the red one included |
| `s6-shoplifter` (the same arrest) | ✅ every row; its golden differs, ⚠ not renewed: the cause was not looked into |
| rails `CE13416_*` | ✅ 3; 6 compiling mutations, all red |
| patrol, arrest, stress, idle, tactics rails (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) | ✅ 198 |
| goldens of the two traffic stops | ✅ renewed: the officer keeps his place, steps back, arrests later |
| `s6-traffic-stop` at 1, 4, 8 threads (1,1 first; `HROT_READ_CHECK=1`) | ✅ state equal |
| the smoke set once (tree `4da9ebf436`, 47 min, 0 VOID) | 77 / 78: `bc-room-clear` red on *"both insurgents are down"*, the outcome row of CE-13413 (behaviors, building); it was red before this change |

⚠ CE-3937 (the same officer sends `Arrest` three times in three ticks) is untouched, as you asked.

Aero is idle.
