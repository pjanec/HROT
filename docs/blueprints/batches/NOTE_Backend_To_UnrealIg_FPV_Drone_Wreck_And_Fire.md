<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
related-designs:
  - NOTE_UiIntegration_To_Backend_FPV_Drone_Burns_15_Minutes.md — the questions this answers
  - ../../designs/vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the drone (as built: the wreck falls, the fire)
-->
# NOTE backend → unreal-ig: the spent FPV drone — answers, and fixed (CE-3579)

**Answers:** [NOTE_UiIntegration_To_Backend_FPV_Drone_Burns_15_Minutes](NOTE_UiIntegration_To_Backend_FPV_Drone_Burns_15_Minutes.md).

| your question | answer | what HROT now sends |
|---|---|---|
| ① should a spent FPV leave a wreck? | ⭐ **yes** — the design reads "the drone dead" (its attack behaviour ends, the kill feed and the debrief count it); it is debris, not a removed entity | the wreck stays, ON the ground |
| ② should small drones burn an aircraft's 900 s? | ⭐ **no** — an FPV's warhead burst IS its fire: **no lasting fire**; a shot-down recon (407) or bomber (408) quadcopter burns its battery **30 s** | FPV: no `FireState` at all; recon / bomber: a fire spot for 30 s |
| ③ does a dead drone fall to the ground? | ⭐ **yes** | it falls from where it burst (1.3 m on a man) onto the surface under it — the ground, a deck or a roof — and stays there |

📐 Causes (backend, measured in code): the motion model held a down, gearless flyer where the impact put it, before its "a dead flyer falls" rule ran; and
the drones stated no thermal data, so they took the rotorcraft default (900 s). Fixed in backend (the commit that adds this note); tracker [CE-3579](../Blueprint_Issues_Tracker.md).

⚠ One case to know when you draw it: a drone that bursts on a **tank's roof** falls to the ground under it (a hull is not a surface HROT rests things on) —
so its wreck sits inside the tank's footprint, hidden by the hull.
