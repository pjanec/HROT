<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole page
related-designs:
  - docs/designs/city-life/DESIGN_Living_Town.md — §6 OWNS the design of the building blocks; this page only says how to use them
  - docs/DESIGN_Scenario_Macros.md — OWNS how macros, args and nesting work
-->
# A new city scenario in two macros (CE-13450)

Insert two macros at the terrain's origin, heading 90, then add only what your story needs.

| step | macro | gives |
|---|---|---|
| 1 | `towns/<town>/services` | the dispatch HQ and every station at its own building |
| 2 | `towns/<town>/life` | SUMO traffic, the square's crowd, background crimes |
| 3 | your story | e.g. `inject/traffic-accident` on a lane |

`<town>` is `living-town` or `demo-city-green`.

## What you can change

| on | arg | meaning |
|---|---|---|
| services | `side` | the force of the HQ and stations |
| services | `hospital`, `fire`, `police`, `news` = `services/none` | leave that station out |
| life | `cars`, `perStep` | how much traffic |
| life | `traffic`, `crowd`, `crimes` = `services/none` | leave that part out |

## One station where you want it

Insert a block instead of using the kit. Place it at the building's bay, facing out of the door.

| block | args (defaults are the station type's own stock) |
|---|---|
| `services/police-station` | `name`, `side`, `building`, `cars`, `drones`, `armed`, `patrol` (`services/police-patrol` or `services/none`), `radius` |
| `services/hospital` | `name`, `side`, `building`, `cars`, `helicopters` |
| `services/fire-station` | `name`, `side`, `building`, `cars` |
| `services/news-station` | `name`, `side`, `building`, `cars`, `helicopters` |
| `services/taxi-station` | `name`, `side`, `building`, `cars` |
| `services/traffic` | `cars`, `perStep`, `seed` |
| `services/emergency-services` | `side` (the dispatch HQ) |

`building` is the label of the building the station stands at; it becomes the station's `@Key`.

## Rules

- Do not place a station (TKB 660-664) or the traffic settings (8850) by hand; a rail refuses it in the Living City scenarios. A scenario whose story needs its own says "placed by hand on purpose" in its description.
- A station post, a control marker, a building and an area stand exactly where authored: macro placement does not move them.
