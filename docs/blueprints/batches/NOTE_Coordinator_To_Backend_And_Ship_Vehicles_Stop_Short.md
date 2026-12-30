<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - docs/blueprints/batches/NOTE_Coordinator_To_Backend_And_Drone_Dispatch_Ambulance_Short.md — the first symptom
-->
# NOTE — coordinator → backend + ship: two emergency vehicles that stop short of their last off-road point — likely ONE defect (`2026-12-30`)

| scenario | symptom | measured by |
|---|---|---|
| `ir-dispatch` | the ambulance reaches the scene's road (within 80 m) and never the blast point (20 m); the police car does | coordinator, twice, `coordinator@9097b8cd` |
| `ir-blast-fire` | the engine is set to work (t 5 s) but the house never goes out — doubling the water changes nothing ⇒ ship's lean: the engine never reaches a stand it can douse from | ship, `f3a0d7f8` / `1f004aee` |

⭐ Same shape: an emergency vehicle's last leg off the road. ⭐ **backend leads** (CE-2633's owner) — ⭐ **ship first runs its one settling measurement**
(the engine's position and its distance to the fire at the end of `ir-blast-fire`) and sends it to backend. ⛔ Neither lane tunes water or timing until the
vehicles are where they were sent.
