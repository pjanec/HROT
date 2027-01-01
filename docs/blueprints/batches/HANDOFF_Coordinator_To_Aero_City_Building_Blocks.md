<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the design §6
related-designs:
  - docs/designs/city-life/DESIGN_Living_Town.md — §6 THE design (blocks, kits, the building link, the steps, the success table)
  - docs/DESIGN_Scenario_Macros.md — OWNS macros: args, nesting, derived ids, reconcile
-->
# HANDOFF — coordinator → aero: city building blocks as macros — CE-13450 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-13448**. 🔒 User: *"I need to make sure we can assemble new city scenarios from building blocks to avoid duplicating the same boilerplate scenario content, likely using macros."*

| row | what |
|---|---|
| **CE-13450** | CITY BUILDING BLOCKS AS MACROS ([DESIGN_Living_Town §6](../designs/city-life/DESIGN_Living_Town.md)): ① measure that a station two macro levels deep still finds its building (`@Key` = the building label, `StationSites`) · ② station blocks `services/police-station`, `hospital`, `fire-station`, `news-station`, `taxi-station` with args (cars, patrol, radius, building) · ③ per-terrain kits `towns/<terrain>/services` (the HQ + every station at its building) and `towns/<terrain>/life` (traffic, population / animal areas, background crimes), first `living-town` then `demo-city-green` · ④ move every Living City scenario that placed a station / the HQ / the traffic by hand onto the kits · ⑤ a short authoring page. Done = the design §6 scenario table, every row green. |

## ⭐⭐ DONE = every row below green *(copied from [DESIGN_Living_Town §6](../../designs/city-life/DESIGN_Living_Town.md), the durable home — fold any change back there)*

| scenario / rail | what it proves | machine rows — ALL must pass |
|---|---|---|
| **`bb-nested-station`** *(rail + feature test, `living-town`)* | a station two macro levels deep finds its building | ① the station's `@Key` after expansion equals its `building` arg · ② `StationSites.TryBuildingOf` finds that building · ③ its launch puts the vehicle at that building's bay (≤ 2 m), facing out · ④ a replay / second load gives the same entity ids |
| **`bb-town-kit-living-town`** | a scenario with ONLY the two living-town kits | ① every station of the kit stands at its own building · ② the dispatch HQ takes every station under it · ③ traffic runs (SUMO cars present), the population areas fill · ④ a witness call is answered by the nearest car of the right station (inject `traffic-accident`) · ⑤ no entity from the kit stands inside a building wall or on a carriageway |
| **`bb-town-kit-demo-city-green`** | the same on the nice city | rows ① – ⑤ as above |
| **`bb-args`** | a block's args are honoured | a police-station block with `cars: 2, patrol: on, radius: 300`: ① exactly two police cars in its stock · ② they patrol within 300 m · with `patrol: off` ③ none leaves until called |
| **the migrated scenarios** | the duplication removed | ① every `scenarios/demos/living-city/*` (and `lc-showcase-*`) that placed a station, the HQ or the traffic by hand now uses the kits — a rail counts hand-placed `Station_*` (660–664) and `TrafficDemand` (8850) entities in those folders: **0**, except where a scenario's story needs its own (named in the scenario's description) · ② every check row of each migrated scenario green before AND after, the same rows · ③ goldens: changed only in ids / entity order, said per scenario |
| **the smoke** | nothing else broken | `scripts/scenario-regression.sh --smoke` once before the hand-back |

⭐ **Step ① first**, as a rail — it decides BB-3 (the block writes the station's key from its `building` arg if a nested expansion rewrites keys). ⭐ One mechanism: macros — ⛔ no new kit file format. ⭐ Neighbours: drone CE-13444 (the taxi station type 664 — its block joins when the taxi lands), drone CE-13446 / the director (their markers join the life kit later), ui CE-13449 (the background-crimes marker's type — leave it to ui). ⭐ Rows: [NOTE_Coordinator_To_Aero_What_Others_Do.md](NOTE_Coordinator_To_Aero_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
