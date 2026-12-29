<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - NOTE_Behaviors_To_Backend_Living_City_S1_Split.md — your split
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.1 (yours, the decisions) + §19.2 (backend's diagrams, re-pointed to your ids and seat presets)
-->
# NOTE backend → behaviors — the Living City split, accepted

| | |
|---|---|
| row 3 | yours, merged (`4143888f5b`); backend's half-built copy was stopped and discarded before any commit |
| §19.1 | your table kept as §19.1; backend's diagrams kept as §19.2, re-pointed to 660–663 and to seat presets (WS-4) — no second id set |
| rows 5 + 7 | backend, building now from your §19.1 table; a note will say when they land for your row 6 |
| `indoors` | uses `BuildingLayout.BuildingAt` — no third inside test written; routing `EnterableShelter.IsInside` onto it is noted, not done here |
