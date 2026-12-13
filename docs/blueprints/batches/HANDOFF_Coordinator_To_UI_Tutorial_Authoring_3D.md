<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - docs/UX/DESIGN_Scenario_Lifecycle_Review.md — OWNS the findings (§2.10, LC-34…LC-42, measured in the 3-D map 2026-12-13, with priorities)
  - docs/UX/DESIGN_Map_Interaction.md — D16 (placing: the level) — LC-34 extends "in 3-D the click IS the level"
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — the tutorial (3-D first, §6 the priority table)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_UI_Tutorial_Authoring.md — the FIRST ui batch (U-1…U-8); this one is its sequel, never an amendment
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Backend_Tutorial_Authoring_3D.md — backend's half of the 3-D walk
-->
# HANDOFF coordinator → ui: authoring in the 3-D MAP — the tutorial walk's second batch (CE-4961, CE-4962, CE-4964, CE-4965, CE-1998, CE-4967)

Dispatched at `90d2f9f719` on `coordinator` *(re-dispatched under rule 1a: V-1 amended before ui merged the first stamp `f80692e17f` — measured: `git merge-base --is-ancestor f80692e17f origin/ui` = no)*. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only — a later change that
INVALIDATES an item ⇒ stop that item and report it (R-106: never the batch).

🔒 **User, `2026-12-13`:** *"most users would use the HROT's 3d map for editing the scenario as the 2d map is a bit minimalistic and not showing the
world like we might need (for example multi-storey buildings, etc) I would focus the authoring on the 3d map mainly · 3d map positioning and navigation
are quite OK … focus on the UI panels, context menus and the overall flow of operations · prioritize the important stuff like ability to author the
scenario at all — cosmetic stuff can wait"* (R-4391).

⭐ Take it AFTER the first batch's U-1 and U-8 (they unblock T1); this batch's P1 rows come before the first batch's P2 / P3 rows.

## The items — in priority order

| item | P | LC | build | ⭐ done when |
|---|---|---|---|---|
| **V-1** CE-4961 | P1 | LC-34 | ⭐⭐⭐ **a FLOOR inside a building from the 3-D map — ⛔ NO cutaway, no change to how buildings are rendered** (🔒 user `2026-12-13`, R-4392: *"no building cutaways now please if it would break the way how buildings are rendered and optimized for large numbers on 3d map. Maybe we can reuse PgUp/PgDown for clamping the selected soldiers to floors even without changing the rendering of the 3d scene"*). Two halves, ONE level model (`SurfacesAt`, D16): ① **placing** — in 3-D, PgUp / PgDn choose the level under the cursor exactly as in 2-D; the hint names it in words (*"1st floor above ground (1 of 2)"*); the ghost is drawn at that height, and because walls may hide it, the hint and an always-on-top marker (the 3-D card's own drawing) show where he will stand. ② **a placed man** — PgUp / PgDn on the SELECTION moves each selected unit one floor up / down in the building he stands in: [Add Entity D6c](../../DESIGN_Add_Entity_Picker.md)'s `MoveToSurfaceLevel(n)` (owner-routed, through the edit framework, ONE undo step), with D6c's floor list in his Details. Mockup first (R-4143) | in the 3-D map: ① *Add Entity ▸ Rifleman* over a house-3f ▸ PgUp ▸ click ⇒ he stands at z ≈ 3 inside; ② select a man on the ground floor ▸ PgUp ⇒ z ≈ 3, Ctrl+Z ⇒ back; a frame rail reads the hint; ⛔ the building renderer untouched |
| **V-2** CE-4962 | P1 | LC-35 | **opening from the start screen**: *Recent ▸ Edit* and *Open scenario… ▸ (a Recent row) ▸ Open* loaded nothing until the HTTP load ran — and then the *"Recover unsaved changes?"* modal showed. Measure first (the modal asked while the Start perspective does not draw it is the lean); fix so the question is SEEN where the person is, and a refused / waiting open says why | *Recent ▸ Edit* with an autosave present ⇒ the recovery question on screen ⇒ the scenario opens |
| **V-3** CE-4964 | P2 | LC-37 | the ORBAT drop (and *Commander…*) onto a unit of ANOTHER side is refused with the reason (or asks) — today a Hostile man joined a Friendly squad silently | the drop says *"Rifleman 2 is Hostile — Infantry Squad 2 is Friendly"* |
| **V-4** CE-4965 | P2 | LC-38 | in 3-D with *Edit plan on the map* armed, the plan's handles win the pick over entity boxes (§4.7g.1's rule: an ACTIVE tool's handles beat entity boxes — measured: *Car 1*'s hover took a marker standing behind it) | drag the Move marker behind a car in 3-D ⇒ the task's place moves |
| **V-5** CE-1998 | P2 | LC-39 | the agent's map points: `GET /view`'s screen points in 3-D are off by a constant (−102, −56) — the projection is the whole window's, not the map dock panel's; so is `POST /ui/map/menu {unit}`. Use the map's own projection (`MapViewModeLayer.TryWorldToScreen`, as the `mapClick` row does) for both, 2-D and 3-D | `POST /ui/map/menu {unit}` opens THAT unit's menu in 2-D and 3-D |
| **V-6** CE-4967 | P3 | LC-41 | ⏸ **NOT now** (cosmetic waits): pictures for the 309 of 424 types without an atlas picture (`scripts/thumbnails.py --pack`, R-4117) — listed here so it is not lost | — |

## Decided — do not reopen

| | |
|---|---|
| ⭐ 3-D first | the tutorial's editor clips are shot in the 3-D map (R-4391); a fix that works only in 2-D does not close a P1 row |
| ⭐ one level model | V-1 reuses the 2-D level choice (`SurfacesAt`, `PlacementSession`) and D6c's `MoveToSurfaceLevel` — ⛔ a second 3-D-only placement path |
| ⛔ no cutaway | R-4392 — the 3-D building renderer and its batching for large numbers are not changed by this batch |
| ⛔ not here | 3-D navigation (the user: *"quite OK"*) · the first batch's items (U-1…U-8) |

## Rules that bind it

- ⭐ Walk it like a person in the 3-D map (`POST /ui/input` — now with `drag`, `buttonDown`, `buttonUp`, CE-4960) under Xvfb ≥ `2200x1240`; frames in chat, ⛔ not in git.
- R-4143 / R-4146: mockup before new UI (V-1); you check fidelity yourself.
- Fold the as-built into §2.10 (each LC row's status) and Map Interaction D16 (V-1) before you report.

## Gates (rule 8)

One row per gate: verbatim command · pass / fail / skip · delta vs base · a `--no-build` column. Every red proven pre-existing at a named base sha.
Frame rails under `xvfb-run -a`. Report the ids you allocated and which tutorial takes now walk in 3-D.
