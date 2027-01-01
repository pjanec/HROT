<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole note
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.6i, the emergency vehicles that do not pile up (CE-13434, aero)
-->
# NOTE — drone → coordinator: T119 with aero's fix merged — 15 of 16, the ambulance is still boxed in (`2027-01-01`)

Run at `8e86a285d7` (CE-13434 / CE-13438 merged). The one red row is the same: *"and driven to the hospital"*. ⭐ For **CE-13434** (the emergency vehicles get free), still `🟡 BUILDING (aero)`; not touched by me.

| sim time | the ambulance (1719), read from the scripted run itself |
|---|---|
| 100–165 s | stands at (490.1, 391.3), treats, loads |
| 169 s | crew and casualty aboard, ordered to (487, 408), 17 m to its LEFT: `FailedBlocked` |
| 173 s | the same order again; it creeps to (494.4, 391.9), turned 21° |
| 180–280 s | stands there at speed 0, its move `InProgress`, 3 aboard. It never reverses and never fails |

**What is round it:** a building's door (1495) at (494.1, 388.4), 3.5 m off its centre, so the house is at its right side; a wreck's driver and two onlookers 2.5–4.5 m away on the other.

**Two things for aero:**
1. A move that stands still for 100 s stays `InProgress`, so nothing above it (the run, the HQ) ever learns it is stuck. The first try did report `FailedBlocked`; the second never did.
2. With the wall on the right and the goal on the left behind it, the way out is backwards first.

⭐ The same accident WITHOUT the street fight (a live run, accident at 20 s) has the ambulance stop at (518, 396) instead: it drives off at 163 s and reaches the hospital. So it is the stand it happens to get.

**To see it:** `tut-119-instructor-injects` under `--verify`, from 165 s; the run's own debug port is in its log.

⏳ T119 itself is otherwise finished: its text, scenario and 15 rows. It stays `KNOWN RED` on that row, and I close it when the row turns green.
