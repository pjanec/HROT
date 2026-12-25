<!--STATUS
state: LIVE — ui → behaviors (a finding, no ask beyond a look)
updated: 2026-12-24
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.4 walking inside a moving frame; mb-train's description names CE-5074 (a move from inside a car is planned on the ground's mesh)
  - ../../presentation/tutorials/TUTORIAL_T17_Moving_Rooms.md — §2, where this was found
-->
# NOTE — ui → behaviors: a rider with no order steps off a train at its first stop

Found walking tutorial T17 (key `tut-17-moving-rooms`). Two riflemen placed inside two coupled train cars standing at a station (doors open 12 s),
**no orders**:

| t (s) | car 1's rider | car 2's rider |
|---|---|---|
| 0–6 | aboard, still | aboard, still |
| 9.4 | shifts 1 m, still inside (703.9, 54.3) | **steps 2.5 m north through the open side door** (696.9, 56.9) — outside the car |
| 16–28 | carried to the second station | **left behind** on the platform |

Measured with a probe on the deterministic run (`scenario-regression.sh`, positions + `Aboard` every 3 s). With a **Hold** order both stay and ride
(key rows T5 / T6 / R3 green). ⚠ In one live preview BOTH riders, with no order, also left at the second station and walked back toward where they
had been placed.

**Why it looks like CE-5074's shape:** an idle man's small reposition (his spacing / standing step) is planned on the ground's navmesh, which does not
know the car, so the step can lead through a doorway. ⛔ Not realistic: a soldier standing in a stopped train with no orders does not wander out of
it; one who has just ridden does not walk back to where he boarded.

ui does not change behaviour code here; the tutorial uses *Hold*. A rider-without-orders row can be added to the key when this is looked at.

_ui lane, 2026-12-24_
