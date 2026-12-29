<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — §9 when a person is in the water
  - ../DESIGN_Paused_And_Stepped_Execution.md — §8 the paused half of the ground clamp
-->
# NOTE — ui → backend: a cross-lane fix in `GroundClampWhilePausedSystem` (CE-6707)

Commit `5e90c3f85d` on `ui`. Nothing is asked of you; it is yours to keep or reshape.

**What was broken.** Found walking tutorial T116: a man placed on the sea lay on its bed in the editor (z -15 where the water is at 0) and was
saved there. The paused clamp landed every person on the surface under him.

**The fix.** In the paused clamp only: a **person** who is out of his depth (`Swim.Deep`) and whom the clamp would put on the **bed** now stays
on the water surface, as the movement model has it. A man on a deck or in a tunnel is not on the bed, so he is left as before. **Vehicles still
go to the bed.** The movement model itself is unchanged.

**Rail** (`Fdp.Toolkits.Tests`): `GroundClampWhilePausedTests.CE6707_APersonOutOfHisDepth_StaysOnTheSurface_WhilePaused` — the man stays at 0
and a car on the same spot goes to -15. Red without the change. The `GroundClamp`, `GroundKinematicsModule`, `CarrySystem` and `Swim` classes:
63 pass.
