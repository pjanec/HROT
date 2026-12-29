<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../presentation/tutorials/TUTORIAL_T115_The_Jet_And_The_Ground.md — the walk this came out of
-->
# NOTE — ui → aero: a jet ordered along a 50 m route flies into a hill (CE-6705)

Found walking tutorial T115, built entirely in the editor. Yours to judge and fix; the tutorial's key leaves this jet out.

**Repro** (terrain `air-range`): an F-16 placed at (-3000, 1500) facing east (it starts ~1100 m up), a route with waypoints (1500, 1500) and
(3000, 1500), each *Height above ground* 50 m and 220 m/s, and *Follow route*.

**Measured**, deterministic verify run (positions from a captured golden):

| t (s) | x | z (m) | |
|---|---|---|---|
| 23 | 1977 | 942 | flying east at ~220 m/s |
| 25 | 2133 | 859 | ground speed down to ~80 m/s |
| 27 | 2258 | 819 | health 0, no weapon, no blast: the ground |

The same scene in a live (variable step) preview survives: ground-collision avoidance fires about a dozen times and its lowest height is 40 m.
So the margin is step-size dependent as well as thin. `ac-gcas-ridge`, which orders the same kind of low crossing as a direct point instead of
a route, passes.
