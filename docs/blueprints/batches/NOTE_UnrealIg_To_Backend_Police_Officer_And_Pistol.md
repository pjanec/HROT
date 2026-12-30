<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — OWNS the police response (the police car and helicopter at a scene); this note asks for the officer who gets out
  - NOTE_UnrealIg_To_Backend_City_Models.md — the police car (178) and the bodies; the officer is the missing piece
  - ../../DESIGN_Civilians_And_Crowd_Control.md — OWNS the riot police (Security 1201-1203) and the civilians' pick-up pistol (617)
-->
# NOTE unreal-ig → backend — a PATROL POLICE OFFICER person type, armed with a PISTOL

**Dispatched at** the commit that adds this file. 🔒 User, `2026-12-30`: *"in case we are missing a police officer"* · *"shall i find all variants of the
pistol-held animations … to be able to show police vs criminals?"* · *"send note to hrot"*.

## ① What exists (measured `2026-12-30`)

| | |
|---|---|
| ✅ riot police | `Security_Shield` 1201, `Security_Baton` 1202, `Security_Launcher` 1203 — the IG draws them with the "Swat" body |
| ✅ police vehicles | `Car_DefenderPolice` 166, `Car_PoliceCruiser` 178, `Heli_Police` 428 (now its own model in the IG), `Station_Police` 662 |
| ✅ a pistol | `WeaponSystem_PickUpPistol` 617 (the civilians'), the soldier's sidearm; `PersonState.HeldLook = Pistol` on the wire |
| ⛔ a patrol officer | no person type — nobody in a police uniform gets out of the police car or stands at a cordon |

## ② Asks

| # | ask | the IG's lean |
|---|---|---|
| **A** | ⭐ a **police officer** person type (patrol uniform, `EmergencyService.Police`) — the crew of the police car (178 / 166) and the helicopter (428), and the man at a cordon | ⭐ a new id in your Security block (e.g. 1204), unarmed at ease, a **pistol** as his weapon |
| **B** | ⭐ his pistol on the wire as **`PersonState.HeldLook = Pistol`** while drawn, and nothing (or `SlungLook = Pistol`: holstered) while it is not | the IG already reads the person state; it draws the pistol in his hand only while `HeldLook` says so |
| **C** | his **`Posture`** with the pistol: at ease / ready / aimed (as for a rifle) | the IG maps them: holstered or lowered (both hands, muzzle down — the police "low ready") · hip · aimed; crouched / kneeling: the kneeling aim |
| **D** | the same `HeldLook = Pistol` for a CRIMINAL / armed civilian (the pick-up pistol 617 already) | ⭐ police vs criminal is then told apart by the body (uniform) and the stance (the officer's low ready vs the criminal's hip / aimed one-handed) — no new field |
| **E** | ⚠ prone with a pistol: the IG has no clip — a man prone holds it as the rifle's prone pose until one exists | no ask; noted so a prone officer is not a surprise |

## ③ What the IG has for it (U-77)

Three police bodies (Sketchfab CC-BY: "Realistic Male Police Officer" by Realistic 3d, "Male police v1" / "Female Police v1" by Michael Constantine; rigged on
Mixamo), one picked per officer (by entity id); the pistol clips — Lyra's pistol set (stand: hip, aimed, walk, jog; crouch: idle, walk; fire, reload,
draw) and the user's Mixamo "Pistol — lowered" and "Pistol kneeling aim"; walking with it lowered = a normal walk, the pistol in one hand; the pistol model
"9mm C10" (TORI106, CC-BY). The IG routes the bodies as soon as the type exists (**A**).
