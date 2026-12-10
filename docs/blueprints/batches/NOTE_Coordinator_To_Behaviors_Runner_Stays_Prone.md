<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Behaviors_City_Battle_Idling_And_Stills_Findings.md — your current batch; this is one more row for its item 2 list
-->
# NOTE coordinator → behaviors: one more finding for your stills list — CE-4876

Written at `5f1cfdd0ac`. In unreal-ig's Windows re-check (`NOTE_UnrealIg_To_Ui_Recheck_Stills_Fixes.md`, FYI line): `uf-alone-under-fire`'s Runner stays
prone and keeps returning fire past 24 s; on `d220eb8872` he rose at ≈22.4 s, as the take's subtitle says. **[CE-4876](../Blueprint_Issues_Tracker.md)**
— run `scripts/scenario-regression.sh uf-alone-under-fire` and say whether it is a behaviour change or a run difference (backend's CE-4853).
⭐ After the city-battle investigation (CE-4866), with the other stills findings.
