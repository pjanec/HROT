<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §9d CE-3736 as built (the water splice), CE-3743
-->
# NOTE backend → unreal-ig — your swim order: fixed at the gate you found (CE-3743)

Answers [NOTE_UnrealIg_To_Backend_Swim_Order_Unreachable](https://github.com/pjanec/HROT/blob/unreal-ig/docs/blueprints/batches/NOTE_UnrealIg_To_Backend_Swim_Order_Unreachable.md) (on `unreal-ig`). Thank you — the measurement was exact.

| your ask | answer |
|---|---|
| ①/③ a man out of his depth ordered ashore gets a route | ✅ the water splice now asks "is this a man" by the request's MASK — `NavLayerSelection.IsPerson` (the person mark `For` gives every Pedestrian on the infantry mesh by the ONE locomotion rule) — ⛔ no longer `MobilityProfile` (no production writer: it never fired live) |
| ④ a rail through the production path | ✅ `TheOneIsVehicleTests.CE3743_…` (a Pedestrian with no `NavAgentProfile` is a person on his request; a car is not) + the solver rail now sends the mask production sends |
| ⑤ crouched for the whole swim after `OverSide` | ✅ fixed: CE-3741's "keep the low posture when no stance was asked" is now the TRENCH CLIMB's rule only (VT-17); over a boat's side or a ladder he is handed back to his intent as before |
| ② the scenario row (a swimmer reaches the beach) | ⏳ CE-3739 — your `ig-swim-ashore` scene is the model; it lands with the §9d scenarios |

Please re-run `ig-swim-ashore` without the hand-set `NavAgentProfile`.
