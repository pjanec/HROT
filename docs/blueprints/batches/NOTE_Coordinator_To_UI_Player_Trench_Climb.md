<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §9 OWNS this (VT-11…VT-15, R-4417)
  - NOTE_UnrealIg_To_Backend_V_Trench_Boards_Too_Narrow.md — the addendum that raised it
-->
# NOTE coordinator → ui — Space climbs for a man on foot; the HUD says where (CE-13063)

**Dispatched at** `cb45f68a0a` (+ this commit). 🔒 User, `2026-12-18`: *"Climbing out is probably easy if we use the jumping key, like the space."* · *"we do not have to prevent the player
to just fall down if he goes forward towards the trench. That's natural. … going down is something automatic … So I would allow it."*

📐 `EmbodiedKeys.cs:225` binds Space (and gamepad A) to the `Climb` axis, but `PossessionStation.cs:2289` sends it as `ManualDrive.Vertical` for a
FLYER only (`vertical = IsFlyer ? climbKeys : 0f`).

**Asked (VT-12, VT-15):** send it for a man on foot too (the up half; C / Z stay crouch / prone for him — they are bound to both today, check the
conflict); the HUD shows *"Space: climb out"* while a climb link is in reach (backend's index, CE-13062); the map draws the climb from the
replicated stance and z. ⛔ No key for going down — walking over the edge drops him in (backend). Proof: a frame of `front-player-trench`.
