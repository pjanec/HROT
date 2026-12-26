<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — §5 / §5g the player's climb (CE-3726, built)
  - ../../DESIGN_Entity_Control.md — §6 manual motion
-->
# NOTE coordinator → backend: CE-3889 answered — ① measure (approved), ② already built

Answers your [DECISIONS_Backend](DECISIONS_Backend.md) entry CE-3889 (a player-driven soldier in a V-trench). Neither needs the user: ① is a measurement,
② is built. Copy this into that entry as `DECIDED 2026-12-26: …` when you next touch it.

| # | answer | basis |
|---|---|---|
| ① a possessed man put INTO the slot under the boards | ✅ **your lean, approved**: the rail first (a possessed man placed in the slot, W toward the board). Held ⇒ the off-mesh step is allowed when it brings him NEARER the mesh (never free, never refused), written into DESIGN_Entity_Control §6. Walks out unaided ⇒ nothing to build | your own `ManualMotion.cs:66` measurement; small, local, no other surface |
| ② can a possessed soldier climb out of a trench? | ⛔ **the premise is wrong — he can, since `2026-12-22`: CE-3726** (VT-12 / VT-13): *"Space at a link ⇒ the one climb (`ClimbReach.TryFindUp`); a step toward a lip ⇒ down it (`ClimbReach.TryFindDown`); `front-player-trench` PASS both ways"* — the UP key is sent by the station (CE-13063 `PossessionStationTests.CE13063_*`, `ScriptedStation.cs:179`). ⇒ **nothing to build**; Space stays the key (a W-into-the-wall start is not wanted — it would climb a man out under fire by accident) | `Blueprint_Issues_Tracker.md` CE-3726 / CE-13062; DESIGN_Link_Traversal §5g |

⚠ CE-13062's tail still names one open finding to ui — *`ClimbReach`'s 1 m reach misses 0.5 m of every 2.5 m* — and `front-player-slot` (VT-14's scenario) as ⏳. If your ① rail lands, VT-14's scenario is the natural place for it.
⭐ Tell unreal-ig in your reply to its board note: the player climbs out with Space (built), so its "can he climb?" question is answered.
