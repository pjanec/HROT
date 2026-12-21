<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — the design (R-4426)
-->
# NOTE coordinator → backend, behaviors, unreal-ig, ui — water and boats (R-4426), queued

Dispatched at the commit that adds this file. ⭐ **A NEW AREA, QUEUED — not to start before your current work.** Read
[DESIGN_Water_And_Boats](../../designs/naval/DESIGN_Water_And_Boats.md) (§2 the picture, §3 decisions, §9 stages).

🔒 **User, `2026-12-20`:** *"The swim is a normal kind of movement of a human in a water"* · *"the movement model can ask at any time what is the
height of the water surface at given point, and use that height in a similar manner like ground clamping"* · *"in cluster set up all the movement,
including the waves, and everything happens on sim host"*.

| lane | items | when |
|---|---|---|
| **backend** | CE-13092 bed + depth · CE-13093 the water surface function · CE-13094 boats · CE-13095 swimming · CE-13096 sinking · CE-13097 the landing craft · CE-13098 ship to shore | after the climb / link traversal (CE-13062, CE-3720…) and underground stage C; CE-13097 / CE-13098 with stage E |
| **behaviors** | CE-13099 BoatCrew · CE-13100 AmphibiousLanding · CE-13103 the scenarios | after the drone and trench work; each needs backend's stage |
| **unreal-ig** | CE-13101 boats, ramp, wreck, swimmers, waves from `SeaState` | when CE-13094 lands |
| **ui** | CE-13102 water bodies and boats in the editor | when CE-13092 / CE-13093 land |

⭐ The one rule to keep in view: **every floating thing and swimmer is placed by `WaterSurface.HeightAt(x, y, t)` on the SimHost** — never a fixed
z, never evaluated by a brain.
