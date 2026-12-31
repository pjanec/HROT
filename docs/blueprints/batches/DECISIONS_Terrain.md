<!--STATUS
state: LIVE — the terrain lane's decisions (PROTOCOL_Autonomous_Lanes §3), newest at the top
updated: 2026-11-19
current-answer: the whole file
-->
# DECISIONS — terrain

## CE-13376 — a crowd's bodies overlap at a gate: the contact rule, and who gets it
**DECIDED `2026-12-31` (coordinator, under the handoff — STEER_Coordinator_To_Terrain_Contact_Rule_Go): build the lean, CIVILIANS ONLY. Every person is NOT decided — the user's, once civilians are proven.** The lean was: a CONTACT rule in the walker's own step — he drops the part of his wanted velocity that points into a body within ~0.5 m and
steps back by half any overlap, reading neighbours at the tick start (per-entity, deterministic) — for CIVILIANS ONLY first (the handoff's "civilian
avoidance"); every person as a follow-up row once proven. 📐 Measured (S6 design §5.2): 4.6 people/(m·s) through a 3 m gate vs ~1.3–1.9 for a real crowd —
bodies interpenetrate because overlap is only a spring added to the velocity (`RVOAvoidance.cs:55-64`). Rejected: a stiffer spring (still yields) ·
dtCrowd / ORCA in SimHost (a second movement system). Blast radius if all persons: soldiers' doorway stacks and room clearing.

## R-5087 · CE-5074 — how a man leaves a moving building for a goal outside it
**DECIDED `2026-12-29` (user: *"Yes, I'm approving lean B."*) — built, §7.6c.** Lean B: the path solver plans the exit only while the building is STOPPED — through its cheapest OPEN doorway: the frame-mesh leg to
the doorway, posed to the world once (the frame is still), then the ground path from just outside; moving or every door shut ⇒ unreachable, he stays. Beside
CE-3874's `TryDeckExit`. Rejected A: a two-stage behaviour step (works on a moving frame; nothing asks for that yet; the aircraft jump is AB-7's).
Blast radius: men on any `pathsAboard` frame (train / lift cars, the C-130, ship decks); `KeepAboard` moves never leave. Proof: `mb-train` without its
door workaround + a new scenario. 📄 DESIGN_Buried_Buildings_And_Moving_Rooms §7.4b / §7.6b.

## R-5085 · CE-13326 / CE-13327 — street lights and lit windows are Unreal's picture, not HROT's
**DECIDED `2026-12-29` (user: *"Yes, Unreal can render it itself, HROT doesn't need to."*).** Measured: nothing in the simulation reads a local light —
the AI's sight at night is cut by one area-wide natural light level (`WeatherField` `RelativeLight`, `PerceptionWeather.cs:52`, detect ×0.25 in full dark);
even vehicle headlamps light nothing for perception. ⇒ street lamps and lit windows would be pure picture, so HROT builds NONE of it (no poles, no
schedule, no drawing, no `pl-night`) and the CE-1990 (`SceneLights`) dependency goes away. ⭐ Unreal may place lamps along the roads it already has and
light windows from the time of day it already gets — an optional look item, NOTE to unreal-ig. Revisit only if light should change PERCEPTION (a man
under a lamp seen further, a silhouette in a lit window): then a cheap "is this point lit?" query for perception, a separate realism decision. The draft
design is parked on branch `terrain-wip-night-lights`.

## CE-5039 — may a run start before the scenario's own terrain overlay is baked?
**DECIDED `2026-11-19` (user, via coordinator: "approved"): the run gate stays closed until the live overlay's FIRST commit for the loaded scenario (built by ui — `HANDOFF_Coordinator_To_Ui_Run_Gate.md`); the independent hardening — a path that failed for an off-mesh target retries when the navmesh version changes — is backend's (`HANDOFF_Coordinator_To_Backend_Path_Retry.md`)**

## R-5068 · CE-5026 — glass windows: D-1…D-10
**DECIDED `2026-11-18` (user: "approved"; D-10 the user's own: "building break which removes the wall should of course remove the window glass").** Glazed
windows get a pane piece; hits / cracks / broken in a separate `WindowDamage` on the building's damage entity (SimHost decides, every map draws it), no navmesh
rebake; broken by the 3rd hit, a man firing out, a blast's pressure (∛kg) or nearby fragments; sound through the AQ106 portal graph (an intact pane = a closed
window portal); a breach or collapse that removes the wall removes the glass. 📄 DESIGN_Glass_Windows.md §3.

## R-5067 · CE-5024 / CE-5025 — editing baked-in buildings: D-1…D-8
**DECIDED `2026-11-18` (user: "approved").** An edit is a `TerrainFeature` kind `Edit` keyed by the building's label; `Merge(base, overlay, removed)` compacts
the base; a removed footprint is levelled (bare flat ground); its doors and damage go in the same commit (G-3 closed); *Make enterable* / *Add door* reuse the
importer's generator with a ≥ 1 door rule the importer adopts; "Save terrain as" deletes the removed features. 📄 DESIGN_Terrain_Base_Edits.md §3.

## R-5066 · CE-4662 ② — the smoke cloud carries "blocks infrared" as a FIELD, not by its type *(the lane's own ruling, for review)*
**DECIDED `2026-11-19` (user, via coordinator: "approved"): KEPT as built**
**DECIDED (lane): `AreaEffectCloud.BlocksInfrared` (byte, appended to `dtAreaEffectCloud`), copied from the munition's `WarheadDto.SmokeBlocksInfrared` when
the burst asks for the cloud.** Why: every cloud is the one bare TKB type 7202, so its type cannot tell a phosphorus screen from a signal smoke. Starter
values: the 60 / 81 / 120 mm mortar smoke bombs block infrared; the hand smoke grenade does not. Revisit if a cloud should get its own TKB type per munition.
📄 DESIGN_Thermal_Drivers §4c.

## R-5065 · CE-4662 ① — the ground SURFACES get thermal classes too *(the lane's own ruling, for review)*
**DECIDED `2026-11-19` (user, via coordinator: "approved"): KEPT as built**
**DECIDED (lane): `materials.json` gains a `surfaceThermalClasses` map beside the materials** — ground soil-dry · open grass · forest dense-vegetation ·
water water · scrub grass; a terrain folder may override it. Why: TD-9 named materials only, but most of what an image generator paints (fields, forest,
water) is a surface with no material. Revisit: wet soil after rain (soil-dry → soil-wet) belongs to the generator's solve from the weather, not to us.
📄 DESIGN_Thermal_Drivers §4c.

## R-5064 · CE-5019 — a burst that breaches a wall within 0.5 m makes no crater *(the lane's own ruling, for review)*
**DECIDED `2026-11-18` (user, via coordinator): KEPT as built. Revisit only if a big bomb landing at a wall should still crater (then scale the skip by kg).**
