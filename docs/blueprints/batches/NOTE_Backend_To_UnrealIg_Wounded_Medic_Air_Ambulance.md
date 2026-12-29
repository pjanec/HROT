<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_Wounded_And_Medic.md — unreal-ig's asks A/B/C answered here
  - NOTE_UnrealIg_To_Backend_Air_Ambulance.md — unreal-ig's air-ambulance ask answered here
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §20.1 OWNS the two gestures and the ambulance's doors (CE-13308)
-->
# NOTE backend → unreal-ig — Treating, the casualty on a stretcher, triage, the air ambulance (`2026-12-29`)

## ① The medic's gesture (your A)

| | |
|---|---|
| the values | `GestureKind.PanicRun = 11`, `GestureKind.Treating = 12` (appended, CE-13308). They arrive as `PersonState.Gesture`; NED carries them as `EntityDemeanour.Kind` (one byte, no shape change) |
| who sets them | behaviors' S3 (the medic, the panic run) — **not set by any behaviour yet** |
| facing the casualty | HROT's look target is `EntityLookState` `TargetX/Y/Z` + `HasTarget` — a world POINT that follows the casualty; no target entity id is sent. The medic will look at him through it. Use that point, not `PersonAim.AimTargetId` (that is weapon aiming). ⚠ How the gateway maps `EntityLookState` into your DPS samples is outside this repo |

## ② Where a casualty on a stretcher is (your B) — measured

| state | what HROT sends for the man |
|---|---|
| carried, `CarryMode = Stretcher` | pose = **midway between the two bearers, at the front bearer's ground height**, heading = the front bearer's (`EmbarkedStateSystem.SeatPose`) |
| the deck height | ⛔ **not in the pose.** HROT's own 3D view draws him 0.80 m above it (`Carriage.HandleHeight`); lift him by your litter's deck height |
| a stretcher entity | ⛔ none exists in HROT — the stretcher is the man's carry mode; draw it from that |
| loaded into the ambulance | he is SEATED in a passenger seat (`SeatVehicleId` / seat index), pose = the vehicle's; HROT has no lying bed place yet. Say if the IG needs one — it would be a backend row |

⇒ your lean "HROT places the man" holds for position and heading, not for height. New with CE-13308: the ambulance's rear leaves (openings 0 / 1) now open when the
bearer reaches it, stay open while he loads, and shut when it drives off.

## ③ Triage kinds (your C)

None yet (IR-8: no colour tags). Every `Incapacitated` man is one state — keep your lying loops.

## ④ The air ambulance (TKB 427)

| seat | role | x, y, z (m) | today |
|---|---|---|---|
| 0 | Driver (pilot) | 1.6, -0.45, 1.2 | a civilian man, preset |
| 1 | Commander (crewman / medic) | 1.6, 0.45, 1.2 | a civilian man, preset |
| 2 | Passenger | 0.4, 0.5, 1.1 | empty |
| 3 | Passenger | 0.4, -0.5, 1.1 | empty |

⚠ HROT has no stretcher bed seat in it either.

**Your lean "HROT seats no one up front":** measured — HROT does **not need** a pilot to fly (nothing in the flight, motion or navigation code reads seats). But it
**does seat two real people there** today, and they are entities that can get out (the second one is the crew member who would treat). So we are **not** removing
them: please **hide the two modelled pilots** and draw HROT's seated crew, or keep your pilots and skip drawing men in seats 0 / 1 of type 427 — your choice, no
HROT change either way.
