<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: DESIGN_Living_Town §6
related-designs:
  - docs/designs/city-life/DESIGN_Living_Town.md — §6 THE design
-->
# HANDOFF — coordinator → ui: city building blocks as macros — CE-13450 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at `<DISPATCH>`; documents that change after it are FYI only. ⭐ Start: **now**. Moved to you from aero (you went idle; aero is still on the stuck-ambulance work). ⭐ Aero's step ① is done and stays (`d141237f7`: a station two macro levels deep keeps its key) — start at step ②. Neighbours: drone CE-13444 (the taxi station type 664 — its block joins when the taxi is merged), drone CE-13446 / the director (their markers join the life kit later), your own CE-13449 (the control marker type 8862 — use it for the kits' markers).

| row | what (the row carries its DONE WHEN) |
|---|---|
| **CE-13450** | was 📋 **OPEN `2027-01-01` (coordinator → UI lane — MOVED `2027-01-01` 20:10 from aero (ui idle; aero still on CE-13434 / CE-13461; aero's step ① stays: a station two macro levels deep keeps its key, `d141237f7`); the USER: *"I need to make sure we can assemble new city scenarios from building blocks to avoid duplicating the same boilerplate scenario content, likely using macros … the director and all the HQs and dispatchers. As well as some police stations, hospitals and so on"* · *"give it to aero. Make sure they know what the success conditions are"*)** — CITY BUILDING BLOCKS AS MACROS ([DESIGN_Living_Town §6](../designs/city-life/DESIGN_Living_Town.md)): ① measure that a station two macro levels deep still finds its building (`@Key` = the building label, `StationSites`) · ② station blocks `services/police-station`, `hospital`, `fire-station`, `news-station`, `taxi-station` with args (cars, patrol, radius, building) · ③ per-terrain kits `towns/<terrain>/services` (the HQ + every station at its building) and `towns/<terrain>/life` (traffic, population / animal areas, background crimes), first `living-town` then `demo-city-green` · ④ move every Living City scenario that placed a station / the HQ / the traffic by hand onto the kits · ⑤ a short authoring page. Done = the design §6 scenario table, every row green. ✅ **DONE WHEN** (full rows: [Living Town §6](../designs/city-life/DESIGN_Living_Town.md)): `bb-nested-station` — a station two macros deep keeps `@Key` = its `building` arg, finds its building, its car appears at that bay (≤ 2 m, facing out), same ids on replay · `bb-town-kit-living-town` and `bb-town-kit-demo-city-green` — only the two kits: every station at its building, the HQ takes them all, traffic runs and the areas fill, a phoned accident is answered by the nearest car of the right station, nothing inside a wall or on a carriageway · `bb-args` — `cars 2, patrol on, radius 300` ⇒ exactly two cars patrolling within 300 m; `patrol off` ⇒ none leaves until called · the migration — a rail counts hand-placed `Station_*` (660–664) and `TrafficDemand` (8850) in the Living City scenarios: 0 (except a story's own, named in its description); every migrated scenario's check rows green before AND after; goldens changed only in ids / entity order, said per scenario · the smoke. |

## DONE = every row below green *(copied from the design §6)*

| scenario / rail | what it proves | machine rows — ALL must pass |
|---|---|---|
| **`bb-nested-station`** *(rail + feature test, `living-town`)* | a station two macro levels deep finds its building | ① the station's `@Key` after expansion equals its `building` arg · ② `StationSites.TryBuildingOf` finds that building · ③ its launch puts the vehicle at that building's bay (≤ 2 m), facing out · ④ a replay / second load gives the same entity ids |
| **`bb-town-kit-living-town`** | a scenario with ONLY the two living-town kits | ① every station of the kit stands at its own building · ② the dispatch HQ takes every station under it · ③ traffic runs (SUMO cars present), the population areas fill · ④ a witness call is answered by the nearest car of the right station (inject `traffic-accident`) · ⑤ no entity from the kit stands inside a building wall or on a carriageway |
| **`bb-town-kit-demo-city-green`** | the same on the nice city | rows ① – ⑤ as above |
| **`bb-args`** | a block's args are honoured | a police-station block with `cars: 2, patrol: on, radius: 300`: ① exactly two police cars in its stock · ② they patrol within 300 m · with `patrol: off` ③ none leaves until called |
| **the migrated scenarios** | the duplication removed | ① every `scenarios/demos/living-city/*` (and `lc-showcase-*`) that placed a station, the HQ or the traffic by hand now uses the kits — a rail counts hand-placed `Station_*` (660–664) and `TrafficDemand` (8850) entities in those folders: **0**, except where a scenario's story needs its own (named in the scenario's description) · ② every check row of each migrated scenario green before AND after, the same rows · ③ goldens: changed only in ids / entity order, said per scenario |
| **the smoke** | nothing else broken | `scripts/scenario-regression.sh --smoke` once before the hand-back |

⭐ Mark `🟡 BUILDING` + push first.
