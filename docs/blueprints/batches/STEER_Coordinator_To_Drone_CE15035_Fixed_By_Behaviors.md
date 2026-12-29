<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/blueprints/batches/STEER_Coordinator_To_Drone_CE15035_Is_Yours.md — SUPERSEDED by this note
-->
# STEER — coordinator → drone: CE-15035 is ALREADY FIXED by behaviors — do not build a second fix (`2026-12-29`)

⚠ The earlier [STEER_Coordinator_To_Drone_CE15035_Is_Yours](STEER_Coordinator_To_Drone_CE15035_Is_Yours.md) is SUPERSEDED: behaviors fixed it at
`7299237e9a` (16:13, *"a Trigger-ordered CarryCasualty picks the man up (repro 2/2, kept as rails)"*) and sent you a NOTE.

⭐ **Instead:** merge `behaviors`, check `StretcherToVehicle` now picks the man up from a trigger, and add the stretcher rows to `ir-air-ambulance` (two men carry a
casualty aboard at the HLS; he is taken off at the roof pad). ⛔ No second change in the order path. If it still fails, extend behaviors' rails with your case
and say so in a NOTE — then back to your flight-reds queue.
