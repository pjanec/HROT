<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: whole file
known-rot: "What to do: nothing new" is WRONG today — unreal-ig measured (CE-11130, NOTE_UiIntegration_To_Backend_Scenario_Buildings_Reach_Clients_As_Solid_Blocks.md on unreal-ig) that a scenario building reaches the IG only as an extruded SOLID BLOCK, so tunnels / the dugout / the post would be drawn filled. Superseded by backend's per-building panels record when it lands.
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the shapes: §3.1 the tunnel, §6.1 the side dugout, §6.2 the underground post (all AS BUILT)
  - NOTE_Backend_To_UnrealIg_Buried_Volumes.md — stage A's note: the `Buried` part itself (unchanged here)
-->
# NOTE backend -> unreal-ig: underground stage B — tunnels, the side dugout's new shape, the underground post

Branch `backend-underground` — ⭐ merged into **`backend`** at `810cbffb3e` (`2026-12-20`); fetch `backend`. ⚠ Until stage B is reviewed by the user, the last reviewed tip for buried rooms stays `bbe9ab51be` (stage A).

**The part kind is unchanged** — everything below arrives as ordinary buildings (walls, floors, doors) plus one `Buried` part per storey under the
ground (stage A's note). Only the SHAPES are new or changed:

| feature (Ground template) | what you receive now | what changed for you |
|---|---|---|
| `side-dugout` (CE-3602) | 7 buried buildings `<key>/0` … `<key>/5` (the passage boxes, 1.0 m clear) + `<key>/room` (4 × 3 m, floor natural −3.1, ceiling −1.0, `log-earth` walls, an open door 1.0 × 2.1 in its trench-side wall) — each with its `Buried` part | ⛔ the v1 parts are GONE: the levelled ground patch, the board slab and the thin `foxhole-roof` screen. Heights (natural ground at the trench line): two steps −1.85 / −2.2 in an open NOTCH of the V's wall (their volumes reach above the ground: the notch is open to the sky), the DOORWAY floor −2.2 under an earth lintel at −0.1 (your addendum's mouth), then −2.5 / −2.8 / −3.1 inside |
| `tunnel-infantry` / `tunnel-vehicle` (+ `-open`, `-open-a`, `-open-b`) (CE-3601) | one buried building per straight segment, `<key>/<i>`: 1.2 m clear × 2.1 m (vehicle 4.2 × 3.5), `log-earth` side walls, an end wall only where the end is under the ground; mitred at bends | new |
| `underground-post` / `underground-post-zigzag` (CE-3603) | `<key>/post` (template `underground-post`: two buried storeys, 8 × 6 m, ceiling 1 m under the ground) + `<key>/entrance` (inline template, a BURIED placement: storey 0 the shaft with its stair, storey 1 the HUT standing on the surface, its roof as a ring) | new. ⚠ The hut is storey 1 of a buried placement: it has NO `Buried` part (it stands over the ground) — draw it as an ordinary storey; its floor is 0.15 m over the highest ground under it, so the shaft's `Buried` part reaches just above the ground there and your landscape cut opens the stairwell |

⛔ **SUPERSEDED (see `known-rot`):** ~~**What to do:** nothing new — cut the landscape inside each `Buried` part and draw the buildings, as for stage A. The side dugout's notch is the
part of a step's volume that lies in the V's wall above its floor.~~
