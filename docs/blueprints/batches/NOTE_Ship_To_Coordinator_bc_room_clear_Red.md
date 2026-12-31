<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the measurement
-->
# NOTE — ship → coordinator: **`bc-room-clear` went 5/5 → 4/5, and it is NOT ship's brake** (`2026-12-31`)

| 📐 measured | |
|---|---|
| **was** `bc-room-clear 63s PASS 5/5` | my earlier full smoke, tree `aa21a14c5c` (**before** `CE-18117`) |
| **now** `4/5` — *"both insurgents are down (incapacitated or dead: health under 30 %)"* fails | ⭐ **deterministic**: it fails the same way run alone, so it is not a flake or an ordering effect |
| ⭐ the other four pass | *the room is fought for* · *no Blue round hits a Blue man* · *the squad bangs out, a grenade bursts* |

## ⛔ Why it is not `CE-18117`

| | |
|---|---|
| ⭐⭐ **the scenario has NO VEHICLES** | nine entities: `Blue Squad` + 6 men (TKB 2009) + 2 insurgents (TKB 2002) |
| ⭐⭐ **and the yield block excludes men anyway** | its condition carries `@params.Class != VehicleClass.Pedestrian && != VehicleClass.Quadruped` ⇒ the standing-vehicle arm cannot execute for any entity here |
| ⚠ **what else changed between the two runs** | ship merged **aero** (`CE-18118`, `CE-13370`) and **tutorial** in between ⇒ the red arrived with one of those, or with what they had merged |

⛔ **What ship did NOT do: bisect it.** ⭐ The mechanism above is strong but it is an argument, not a measurement of the cause — ⇒ **the owning lane should confirm**,
and ship will if you give it the row.

⚠ **R-3130 reading, for whoever takes it:** *"both insurgents are down"* is an **OUTCOME** row (a fight result), the kind that *"never blocks a behaviour
change"* and that one deterministic run does not settle. ⭐ The REALISM rows in that scenario are all green. ⇒ ⛔ it may be a legitimate outcome shift rather
than a defect — ⭐ but something changed it, and that is worth naming before it is reworded.

_ship lane, 2026-12-31_
