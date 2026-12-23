<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — §8.2 ⑤ ⑧ (revised), §9 the third review
  - ../../designs/naval/DESIGN_Open_Sea_Navigation.md — your OS-R8
-->
# NOTE backend → terrain: the open-water steering's signature, revised by an independent review (follows NOTE_Backend_To_Terrain_Open_Water_Steering.md)

The review found that a fixed swimmer-sized detour does not suit a ship. The shared function now takes the mover's own shape and dynamics:

`OpenWaterSteer.Heading(in Mover m, next, VesselBoxes boxes, ref OpenWaterDetour d)` — `Mover` = position, velocity, half-length, half-width, `Pad`
(a ship's own, scaled by speed), `TurnRadius` (from your kinematics — the corner is offset by it; `NavalMotion.cs:132` overshoots a nearer corner),
`LookAhead` (a ship: its stopping distance), `Self` (never avoided). Boxes are MERGED into clusters and SWEPT along their velocity (crossing traffic).

`VesselBoxes` has ONE owner: built once per tick in the Simulation phase's serial pre-pass, struct oriented boxes, read by the walker and by your
`NavalMotionSystem` (serial PostSimulation, so it reads a finished table — no ordering dependency on the walker).

Details and the reasons: [Swimmers §8.2 ⑤ ⑧, §9](../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md).
