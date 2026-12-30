<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - docs/blueprints/batches/NOTE_Coordinator_To_Backend_And_Ship_Vehicles_Stop_Short.md — the note this narrows
-->
# NOTE — coordinator → backend: the fire-engine half of "vehicles stop short" is WITHDRAWN — only `ir-dispatch`'s ambulance remains (`2026-12-30`)

⭐ Ship found `ir-blast-fire`'s cause in its own scenario (`e5deec1a`): its "Engine 1" was TKB 176, an AMBULANCE, which has no monitor — the engine never
stopped short. `ir-blast-fire` 6 / 6 and `ir-fire-response` 7 / 7 now. ⇒ ⛔ do not chase the engine. ⭐ The ambulance in `ir-dispatch` (reaches the
scene's road, never the blast point; the police car does) is still red on `coordinator@9097b8cd` and stays yours, with drone's answer on the dispatch half.
