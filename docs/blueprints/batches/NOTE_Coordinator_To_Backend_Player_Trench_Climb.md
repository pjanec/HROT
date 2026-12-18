<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §9 OWNS this (VT-11…VT-15, R-4417)
  - NOTE_UnrealIg_To_Backend_V_Trench_Boards_Too_Narrow.md — the addendum that raised it
-->
# NOTE coordinator → backend — the player in a trench: ONE climb for the AI and the player (CE-13062)

**Dispatched at** `cb45f68a0a` (+ this commit). 🔒 User, `2026-12-18`: *"Climbing out is probably easy if we use the jumping key, like the space."* · *"we do not have to prevent the player
to just fall down if he goes forward towards the trench. That's natural. … going down is something automatic … So I would allow it."*

📐 Measured (design §9's table): `KeepOnNavmesh` holds the player's man on the mesh ⇒ he slides along a V's wall and is refused at its lip; the
climb links are path shortcuts only; ⛔ no timed climb exists (the AI's path would walk a link too); an off-mesh body is free (`ManualMotion.cs:67`).

**Asked (VT-11…VT-14):**
1. ONE `EarthworkClimb` traversal over a climb link — upright and exposed, ~2.5 s up, ~1 s down, ending at the far end on the mesh — run by the AI's
   path (a Climb link on it; CE-13040 opens it) AND the player. A links-by-position index over `ClimbLinks.For(world)` (built once with the bake).
2. The manual walker (`CarKinematicsSystem.cs` ~L320-345): `ManualDrive.Vertical` > 0.5 with a link within 1 m, going UP, ± 60° of his facing ⇒ climb out.
3. A step that leaves the mesh at a V's lip TOWARD it ⇒ drop in on the nearest link down — no key, no refusal (instead of `KeepOnNavmesh`'s hold there).
4. A man in the slot under the boards (inside a V, off the mesh) ⇒ put on the nearest board point.

Scenarios (design §9): `front-player-trench`, `front-player-slot`; `front-trench-exit` stays as it is. The station's key and HUD are ui's CE-13063;
the animation in Unreal is unreal-ig's CE-13064. Order: with the visuals (CE-13046 / 13045 / 13048) — the user wants the trench usable first.
