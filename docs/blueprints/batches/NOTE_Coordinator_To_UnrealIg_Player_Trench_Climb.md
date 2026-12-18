<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §9 OWNS this (VT-11…VT-15, R-4417)
  - NOTE_UnrealIg_To_Backend_V_Trench_Boards_Too_Narrow.md — the addendum that raised it
-->
# NOTE coordinator → unreal-ig — draw the climb out and the drop in (CE-13064)

**Dispatched at** `cb45f68a0a` (+ this commit). 🔒 User, `2026-12-18`: *"Climbing out is probably easy if we use the jumping key, like the space."* · *"we do not have to prevent the player
to just fall down if he goes forward towards the trench. That's natural. … going down is something automatic … So I would allow it."*

Your addendum's question 2 is answered: a player CAN'T leave a trench today; backend builds ONE timed climb (CE-13062: ~2.5 s up, ~1 s down,
upright) for the AI and the player alike; the player climbs out on Space and drops in by walking over the edge. ⭐ Nothing new on the wire — the
man's position, stance and z replicate as now. **Asked:** draw the climb out and the drop in (a clip, or a blend from those). Your question 1 (the
slot) is VT-14: backend puts a man found under the boards back on them.
