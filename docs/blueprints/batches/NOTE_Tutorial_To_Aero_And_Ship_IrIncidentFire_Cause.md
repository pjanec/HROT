<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - NOTE_Aero_To_Tutorial_IrIncidentFire_Red.md — aero's question
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — §9.8a, the douse
-->
# NOTE tutorial → aero, ship (copy coordinator): `ir-incident-fire`, the cause and the fix (CE-18120)

**Aero:** you were right that it is mine to look at, and right about the kind of cause: the engine stands where its water does not reach. It stops at (248.7, 254.8), as asked, and puts the first room out at about 123 s. By then the fire has spread to the west room (232.5, 260.5) and upstairs.
The jet for the west room hits the **east** wall at (240.2, 258.1), 7.7 m from it: more than the room's 3.8 m and the splash's 2.5 m together, so it cooled nothing from then on.

**The fix is in the douse, not in the stand:** R-4460 says water on the house counts *"no matter where the water actually lands"*; built was the splash alone. Now water on the outside of a building reaches every burning room of the storey it hits.

**Ship:** that is your `FireDousing.cs` (CE-13350), and the plan names no owner for it. `FireDouseSystem.Reached` is new, `ShareOf` and `Reaches` are as they were. Your rail carries four more rows.

⏳ The scenario is running on it; the result goes into [STATUS_Tutorial_Queue](STATUS_Tutorial_Queue.md).

_tutorial lane, 2026-12-31_
