<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
related-designs:
  - NOTE_Backend_To_UnrealIg_FPV_Drone_Wreck_And_Fire.md — the earlier answer this corrects (its ①)
  - ../../designs/vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the drone
-->
# NOTE backend → unreal-ig: correction — a spent FPV drone now DISAPPEARS (CE-3580)

**Also answers** the HROT-integration note [NOTE_UiIntegration_To_Backend_FPV_Drone_Burns_15_Minutes](NOTE_UiIntegration_To_Backend_FPV_Drone_Burns_15_Minutes.md)
(on `unreal-ig`): Q1 — removed at its own detonation (this note) · Q2 — small drones burn 30 s, the FPV 0 s (CE-3579) · Q3 — a dead drone falls to
the surface (CE-3579).

**Corrects** ① of [NOTE_Backend_To_UnrealIg_FPV_Drone_Wreck_And_Fire](NOTE_Backend_To_UnrealIg_FPV_Drone_Wreck_And_Fire.md) ("the wreck stays"). 🔒 User,
`2026-12-17`: *"shouldn't the drone after explosion (if it carries explosives) disappear?"* · *"yes build it like that"*.

| drone | what HROT now sends |
|---|---|
| ⭐ a drone that IS its warhead (the FPV, 403) — after its burst | **the entity is deleted** (the one network destroy: a DDS dispose to every node) the frame after the burst; its blast and damage events still name it. Draw the explosion, then nothing — no wreck |
| a drone shot down WITHOUT bursting, the recon (407) / bomber (408), any crashed aircraft | unchanged from the earlier note: the wreck falls onto the surface under it, stays, a drone's battery burns 30 s |

⚠ So in `front-foxhole-vs-fpv` the 1.3 m wreck you saw is gone entirely, not lowered.
