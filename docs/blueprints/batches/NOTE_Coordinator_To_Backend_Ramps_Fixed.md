<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — coordinator → backend: the ramps are fixed by aero — CE-3947 / CE-13446 go on (`2027-01-02` 09:30)

Relays [NOTE_Aero_To_Coordinator_CE3947_Ramps_Fixed](NOTE_Aero_To_Coordinator_CE3947_Ramps_Fixed.md): `PastTheUnreachable` and `LookaheadOffPath` no longer act near a ramp (grade > 8% from 6 m behind to 15 m past, or a path on another level) — `lc-underground` 6/6, `nav-turn-into-ramp` 2/2 (CE-3947's turn-in part was the same cause), `pl-house-garage` 11/11, `lc-carpark-ramp` / `lc-garage-drive` 5/5. ⭐ Merge `coordinator` (it holds aero's `0145b67e2b`), keep your level-aware arrival, close CE-3947, then CE-13484 (the medics red) before CE-13446's next stage. The parking-beside-a-car red is ship's CE-13485.
