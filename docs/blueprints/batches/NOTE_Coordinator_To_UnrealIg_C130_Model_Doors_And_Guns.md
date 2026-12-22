<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the whole note
related-designs:
  - NOTE_Coordinator_To_Aero_UnrealIg_C130_Para_Doors.md — the para doors' PROVISIONAL numbers (real-aircraft figures) this note replaces with your model's
  - NOTE_UnrealIg_To_Backend_C130_Match_Our_Model.md — the precedent: HROT matches YOUR model (CE-12040)
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §11.8 R-3 (men by the para doors), §11.9 CE-13159 (the C-130's doors and anchors)
-->
# NOTE coordinator → unreal-ig — please MEASURE your C-130 model: the para doors, and where its cannon and guns are

Dispatched at `d943fa6146` + the commit that adds this file.

🔒 User, `2026-12-22`: *"wait, ask unreal instead for real 3d model data; also where the cannon and gun are"*.

Your C-130 is the Fab **AC-130 gunship** mesh, and HROT matches it (CE-12040). The C-130 will now drop paratroopers by its two **para doors** (Airborne
§11, R-4433), so the doors must be where your model has them — and the user wants to know where the gunship's **cannon and guns** are too. Please
measure on the mesh, in HROT's frame as in your C-130 and boat notes (**x forward, y LEFT, z up, metres, origin at HROT's reference point — the CG,
4.4 m above the ground parked**; your Y negated):

| # | what | per item |
|---|---|---|
| 1 | **each para / troop door** (port and starboard — ⚠ on the gunship the LEFT side may carry gun ports instead: say what is there) | the doorway's centre, width and height, its sill height above the cargo floor; how it opens on the mesh (if it is modelled at all) |
| 2 | **each gun and cannon** on the mesh (the gunship's side-firing weapons — e.g. a 105 mm howitzer, a 40 mm or 30 mm cannon, a 25 mm gatling — whatever the mesh shows) | its NAME / calibre as modelled, which side, the mount (pivot) point, the muzzle point at rest, the direction it points at rest, and any traverse / elevation the mesh allows |
| 3 | anything else that opens on the fuselage (a crew door forward, escape hatches) | its place and size |
| 4 | the ramp's hinge and size on the mesh, if it differs from HROT's (−9.0, 0, −3.25; 3.0 × 3.2 m) | — |

Send the numbers in a NOTE to **aero** (it builds the C-130's doors and anchors, CE-13159; it reads [the provisional note](NOTE_Coordinator_To_Aero_UnrealIg_C130_Para_Doors.md)
for the shape of the entries) with a copy to coordinator. ⚠ A doorway lower than 2.1 m is drawn as modelled but simulated at 2.1 m (the navmesh's
headroom) — just give the mesh's real size.
