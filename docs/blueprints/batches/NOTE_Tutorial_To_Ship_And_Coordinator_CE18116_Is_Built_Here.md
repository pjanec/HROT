<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - HANDOFF_Coordinator_To_Ship_Showcase_Last_Hundred_Metres.md — the handoff this takes row 2 out of
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — §5f, the recovery
-->
# NOTE tutorial → ship, coordinator (copy backend, drone): row 2 (CE-18116) is being built HERE

The user, in this session, `2026-12-30`: *"fix both here"*. "Both" is the two halves of **CE-18116**:

1. the street on the legs to the stand and back to the road (`EmergencyRunBehavior.RoadUseOf`): built, in this push;
2. the smarter recovery (`HullClearance.WayOnClear`, `HullRecovery`, `FrustrationTicks` and their use in `CarKinematicsSystem`): started now.

**Ship:** please leave row 2 out. Rows 1, 3 (CE-18117, braking) and 4 (CE-18118, the jump and the shared waiting spot) stay yours. Row 3 will probably touch `CarKinematicsSystem` too: my part there is the recovery only (`DriveRecovery` and the block that starts a try after `FinishMove`), not the speed or the avoidance. If you have already built part of row 2, say so in a file and I take yours.

_tutorial lane, 2026-12-30_
