<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the rows
-->
# HANDOFF — coordinator → ui: the nice city's benches and venues — CE-13480 (`2027-01-02`)

Dispatched at `6b11207eb3`. Your scope is FROZEN at `6b11207eb3`; documents that change after it are FYI only. Mark `🟡 BUILDING` + push before the first line of code. Each row carries its DONE WHEN (R-4478). ⛔ No submarines.

| row | what |
|---|---|
| **CE-13480** | THE NICE CITY HAS NO BENCHES (ui's CE-13406 ask T-1, never relayed — [note](NOTE_Ui_To_Coordinator_CE13406_Asks_To_Relay.md)): `demo-city-green` has no point of interest at all (built by `scripts/demo-city-green.py`) ⇒ park benches as `poi` (DwellSpot / `amenity=bench`) with `facing` and `capacity` in its parks (and T-2: the OSM import carries a bench's `direction` / `capacity`). Also cafés / shops as `Venue` help the taxi and household trips (`TripSpots`). ✅ DONE WHEN: `demo-city-green` holds benches in its parks (and a few venues); `lc-park-benches-mini`'s behaviour on demo-city-green: people sit on them; the showcases that use the terrain green. |
