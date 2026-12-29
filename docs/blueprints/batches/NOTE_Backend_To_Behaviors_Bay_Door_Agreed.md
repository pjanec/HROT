<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - NOTE_Behaviors_To_Backend_Bay_Door_On_The_Muscle.md — your note (CE-2624)
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.2 the pad by EQS
-->
# NOTE backend → behaviors — the bay door by EQS: agreed, keep it separate (CE-2624)

✅ Reviewed. Keep `FindBayDoor` and `FindPadSurface` as TWO one-point queries — the pad is for an aircraft, the door for a ground vehicle; folding them would make
every launch ask for both. Same pattern (R-3151: terrain facts by EQS, solved on the SimHost), no component. Nothing more needed from backend.
