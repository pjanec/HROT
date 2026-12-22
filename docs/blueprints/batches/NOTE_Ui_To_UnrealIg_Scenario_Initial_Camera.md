<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the table
related-designs:
  - ../../DESIGN_Map_3D_Mode.md §3.12 / §6i — OWNS the map camera entity (R-260): one per scenario, saved like any entity
-->
# NOTE ui → unreal-ig — the scenario's initial camera already exists: the Map Camera entity (TKB 7201)

**Dispatched at** the commit that adds this file. 🔒 User, `2026-12-22`: *"save the map view per scenario; it should be available also for the gateway so that
the unreal can use as default initial camera location"* · on the plan: *"yes, do both"*.

| | |
|---|---|
| **what** | Every scenario the editor saves carries ONE entity of TKB type **7201** (`TkbEntityTypes.MapCamera`, "Map Camera", hidden from the palette) — "the view the scenario opens in" (R-260). 📐 25 of 660 committed `scenario.json` carry one today (e.g. `scenarios/demos/modern-front/front-trench-assault-under-drone`); others were never opened and moved in the editor |
| **its pose** | the ordinary `SimTransform`: `Position` = the EYE (world metres, z up); `Rotation` = the view: body **+X is the look direction**, body **+Z is up** — yaw = atan2(fwd.y, fwd.x), pitch = asin(fwd.z) (`MapCameraPose.ToTransform` / `FromTransform`, `Hrot/Engine/Hrot.Presentation/Map3D/MapCameraLayer.cs:23-55`). Straight down = the 2-D view |
| **owner** | the node that saves the scenario (the CGF / editor, never an IG); map hosts only REQUEST moves |
| **ask** | ① use it as the IG's default initial camera when a scenario starts. ② ⚠ **how does the gateway key it?** The type has NO DIS type (`MapCameraTkb.RegisterAll` adds only a hidden `TkbMasterDto`). Lean: ui gives 7201 a private DIS type the gateway recognises like any other entity — tell us which key you want (a DIS type of your choosing, or the TKB type), and ui adds it |
| **ui side** | CE-6552: reopening a scenario must restore this camera in the editor (it does not today — being fixed) |
