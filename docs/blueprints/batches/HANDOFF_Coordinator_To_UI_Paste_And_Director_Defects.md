<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: whole file
related-designs:
  - docs/UX/DESIGN_Entity_Copy_Paste.md — OWNS the paste (items 1, 2)
  - docs/DESIGN_Director_Timeline_Editor.md — OWNS the drafter (§11q) and stills (§11r) (items 3, 4)
  - NOTE_UnrealIg_To_Hrot_Paste_Does_Not_Turn_Terrain_Features.md, NOTE_UnrealIg_To_Hrot_Paste_HoldUnit_And_First_Verify.md, NOTE_UnrealIg_To_Hrot_Director_Draft_On_Live_Load_And_Real_Terrain.md — the evidence
-->
# HANDOFF coordinator → ui: two paste defects (CE-4855, CE-4856) and two director defects (CE-4857, CE-4858)

**Dispatched at `ba85bb775b` on `coordinator`. ⭐ Scope FROZEN there; later documents are FYI only. A later change that invalidates an item ⇒ stop that
item and report it (R-106).**

🔒 User, `2026-12-08`: *"yes pls write those handoffs"* — the unreal-ig lane's notes on HROT defects, found porting demo scenarios to Štěchovice
(the lane's own rule: *"If they are really HROT errors, we will fix it in HROT."*). ⭐ Merge `coordinator` first. Each row carries the
measurement, the file:line leads and its done-when; the note it cites has the full repro.

| # | item | done when |
|---|---|---|
| **1** | **[CE-4856](../Blueprint_Issues_Tracker.md)** — paste leaves `RoutePlan.Waypoints[].HoldUnit` on the source GUID ⇒ the helicopter never lifts off. ⭐ Sweep for every other GUID-holding field the clipboard does not remap | a pasted `ua-air-rescue` lifts off with no hand edit; a clipboard rail per remapped field |
| **2** | **[CE-4855](../Blueprint_Issues_Tracker.md)** — a turned paste leaves `TerrainFeature.HeadingDeg` unturned (anticlockwise: the copy needs `HeadingDeg − turnDeg`); check line features' points and the macro expander (same relocation) | a turned paste of `fl-timber-house` passes 6/6 with no hand edit; a rail; the copy-paste design states it |
| **3** | **[CE-4857](../Blueprint_Issues_Tracker.md)** — after an HTTP live load `/status` names no scenario and the drafter refuses | ONE place sets the loaded scenario for every load path; a debug-API rail |
| **4** | **[CE-4858](../Blueprint_Issues_Tracker.md)** — drafted cameras land inside the hills on Štěchovice | drafted keys stay above the ground with a line of sight to the subject on `showcases/stechovice/tank-kill-kinds`; a rail on a hilly terrain |

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha; golden movement as a diff shape; every scenario in the
editor AND through `cluster-verify-split.py` with its row counts; the parallel checks on any behaviour code; the ids you allocated; fold what you
learn into the owning design (CLAUDE.md "an investigation that learns something must update the owning design").
