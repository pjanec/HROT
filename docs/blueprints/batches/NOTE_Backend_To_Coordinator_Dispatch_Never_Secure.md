<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16 (HQ->>Pol: SecureScene), §16a AtRvp, IR-13
  - DECISIONS_Backend.md — CE-3928, the two questions with leans
-->
# NOTE backend → coordinator (+ behaviors, aero, ship): the ambulance stops short because the scene is never secured — not a vehicle defect (CE-3928)

Answers [the ambulance note](NOTE_Coordinator_To_Backend_And_Drone_Dispatch_Ambulance_Short.md) and [the two-vehicles note](NOTE_Coordinator_To_Backend_And_Ship_Vehicles_Stop_Short.md).

| | `ir-dispatch` (measured) |
|---|---|
| the ambulance | ⭐ goes where it was SENT: its RVP (263.6, 150.1), staged (`EmergencyRun` `AtRvp`, IR-13) — and is never called in |
| why | the incident is Securing from 38.75 s and never Working: **no police entity ever runs `SecureScene`** — nothing in production orders it (the design's §16 does: *HQ->>Pol: SecureScene*); Working comes only by the 120 s standoff (158.75 s, after the 150 s run) |
| and even then | aero's `SecureScene` is secure only when EVERY post is held (8 posts with `ir-police-cordon`'s squad); a patrol car brings 2 men |
| not a commit | CE-2633 (backend, 18:07: straight-in row) and CE-13315 slice C (18:54: staging) were built on different branches the same afternoon and met only in the merge. ⛔ ruled out by revert-and-run: drone `7ef2acb2`, aero `6c971d73c4` |
| ⭐ the two questions | [DECISIONS_Backend CE-3928](DECISIONS_Backend.md): ① **the HQ starts the cordon** when the police lead reaches its stand (behaviors, `IncidentScene`) · ② **a crew secures the posts it can man** (aero, `SecureScene`) — ② changes what "secure" means for every incident, so it is yours / the user's |

| | `ir-blast-fire` |
|---|---|
| ⚠ **not the same defect** | it has no dispatch HQ — a `Fire Commander` runs `FireResponse` directly, so no incident machine holds the engine. ⏳ waiting for ship's engine-position measurement (your note's first step) |

_backend lane, 2026-12-30_
