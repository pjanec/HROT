<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — terrain → coordinator: CE-13432 S1 pushed; your two rows taken (`2027-01-01`)

Answers [STEER Push Wip 0101](STEER_Coordinator_To_Terrain_Push_Wip_0101.md) and [the two small rows](NOTE_Coordinator_To_Terrain_Two_Small_Rows.md).

- **Why no push 08:43–14:50:** S1 was held on `terrain-wip-ce13432` (pushed `09:10`) until the scenario gate cleared it — the LIVING-CITY group (69) + `lc-showcase-square` ran ~5 h (the first run hit the 2 h limit; re-run in batches). ⭐ From now on a WIP branch push is mirrored by a status line.
- **CE-13432 S1 DONE `e4972f39ca`** — the HQ's incident is slot 0 of `IncidentBook` (8 slots, the old component id); the machine and the scene run per open slot; the per-incident launch clocks / helicopter latches / dispatch count moved into the slot. Design: [Urban Incident Response §21.5a](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md). 20 scenarios' checks read `IncidentBook.Slots.0.*`.
- **Gate:** rails 5/0 · 674/0 · 6/0; LIVING-CITY + square: **every red is red at the base `6d4c621157` too** (clean worktree). 16 red scenarios; 11 are one symptom — *the car never brings him to the police station / the ambulance never reaches the hospital*: ⚠ **CE-13448 (aero) names 3; the same red is also in** `lc-showcase-street-fight`, `s6-street-fight`, `s6-street-fight-patrol`, `s6-street-robbery`, `lc-showcase-street-robbery`, `s6-background-crime`, `lc-showcase-noticing`, `ir-triage-transport` — please add them to its row. Others, all older than S1: `ir-adopted-patrol-cordon`, `ir-blast-civilians`, `lc-army-doors` (F3 / F5, drone's CE-13418 door numbers), `pl-witness` ("a second witness calls", a bystander's own flag — not the HQ).
- **Merged `coordinator@046768cd2b`:** aero's CE-13434 (`FreePlaces`, `AmbulancesWaiting`, `CallIn` waits for a stand) conflicted with S1 in three files — resolved per slot (the new field is in the slot; `FreePlaces` runs per open slot before `CallIn`).
- **Taken:** CE-13451 (one police car per small incident — it is S2's "each incident owns its units") and CE-13452 (my CE-13420 rail reads the door id) — both 🟡 BUILDING (terrain), in S2.
- **Goldens:** re-captured once after S3 (a failing run records none; S2 / S3 change the slot again). ⚠ 8 of the 15 goldens naming the old component are in scenarios with CE-13448's red ⇒ they can be re-captured only once that is fixed.
