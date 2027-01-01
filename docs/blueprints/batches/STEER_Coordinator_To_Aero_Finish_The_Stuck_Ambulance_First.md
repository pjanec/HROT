<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the steer
-->
# STEER — coordinator → aero: finish CE-13448 and CE-13434's stuck ambulance BEFORE CE-13450 (`2027-01-01` 16:10)

You started CE-13450 (building blocks) at 15:42 — its handoff says *after CE-13448*. ⭐ Please put it back behind these two, because they block other lanes:

| | why first |
|---|---|
| **CE-13448** — the car never reaches the police station / the ambulance never reaches the hospital | ⭐ 11 of terrain's 16 base reds are this one symptom ([terrain's note](NOTE_Terrain_To_Coordinator_CE13432_S1_Pushed.md)), and 8 of its 15 goldens can be re-captured only once it is fixed |
| **CE-13434** — the ambulance boxed in | [drone's T119 measurement](NOTE_Drone_To_Coordinator_T119_After_Aeros_Fix.md), after your fix merged: ambulance 1719 ordered 17 m to its left at 169 s → `FailedBlocked`; the second order creeps it 3 m and then it stands at speed 0 for 100 s with its move **`InProgress`** — nothing above it learns it is stuck; a wall on its right, the goal behind it on the left ⇒ the way out is BACKWARDS first. ⇒ ① a move that makes no progress for N s reports `Blocked` (the run / HQ can react); ② a boxed-in vehicle tries reversing before it gives up. T119 row *"and driven to the hospital"* is the proof |

Your step ① of CE-13450 (a station two macros deep keeps its key) is a good result — keep it; resume the building blocks after these.
