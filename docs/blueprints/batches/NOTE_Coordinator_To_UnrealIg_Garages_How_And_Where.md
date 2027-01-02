<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
related-designs:
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — §8 the household trips (garages, the switches, the bays)
  - docs/designs/city-life/DESIGN_Living_Town.md — the living-town terrain and its building blocks
-->
# NOTE — coordinator → unreal-ig: household cars, garages and car parks — how they work, and where HROT shows them (`2027-01-02`)

The user: *"tell Unreal how this works and at what terrain this is demonstrated on HROT side, so the Unreal can adapt and import those terrains with the garage doors."* Built by backend (CE-13445 done, CE-13446 in progress); passing in HROT's feature tests, ⏳ never watched live.

## 1. The terrain — `living-town` (small; import this one)

| what | in HROT | for the IG |
|---|---|---|
| the terrain | `assets/terrain/living-town/` — `living-town.world.geojson`, `terrain.json`, `roads.json`, `living-town.net.xml` (SUMO) | export with `scripts/terrain-to-unreal.py` as the other terrains |
| **house garages** | two buildings of template `house-garage` (`assets/buildings/house-garage.building.json`), labels `house-garage-1`, `house-garage-2` — one door with **`"doorKind": "Garage"`** | your U-71 row 1 already draws a Garage door as a panel that rolls up — ⚠ the look level must be re-exported for this terrain |
| **car park with a ramp** | one building of template `car-park` (`assets/buildings/car-park.building.json`): an inner ramp along the east wall up to a **covered upper deck** | a multi-level building with a drivable ramp and deck — cars drive up it and vanish on the deck |
| **underground garage** | ⚠ NOT in the terrain file: a **ground feature** `underground-garage` placed by the scenario (`scenarios/tests/pl-underground/scenario.json`, at (265, 82)): a buried deck 20 × 30 m, 4 m under the ground, a vehicle ramp shaft north (`assets/buildings/underground-garage.building.json`) | the terrain has a hole / ramp there only when this scenario is loaded — say if the IG needs it baked into the terrain instead (then I ask terrain to add it) |
| the open lots | the Shop lot and the Corner lot, bays derived from the map (`OpenLots`) | plain paved lots — nothing special to import |

## 2. How a household car lives (what you will see on the wire)

| step | HROT does | on the wire |
|---|---|---|
| ① morning | the car is **created INSIDE the garage with the door SHUT** | a new vehicle entity appears inside a closed building — nobody can see it yet |
| ② | the garage door **opens** | the door's runtime state → `Open` (`DoorState`, NED `dtDoorState` 120 — ❓ see §3) |
| ③ | HROT drives it out along its own path to the road | ordinary vehicle poses |
| ④ | the door **closes** behind it | door → `Closed` |
| ⑤ on the road | **SUMO** drives it — HROT's entity ends and a SUMO car continues **under the SAME id** (the same type and paint) | the same entity id, now a traffic car (your seamless SUMO ↔ HROT switch) |
| ⑥ at the destination | SUMO hands it back to HROT at the destination's entrance | same id, HROT's again |
| ⑦ parking | into a **car-park deck** (vanishes there, under the roof), the **underground deck** (vanishes below ground), or an **open-lot bay** (parks nose in and STAYS; the driver gets out by his door, walks to the shop, comes back, drives off) | the entity is removed only where nobody can see it — never on the open street |
| ⑧ evening | home: SUMO gives it back at **this house's driveway**, the door opens, it drives in, the door closes, and **only then** is the car removed, inside | door Open → car inside → door Closed → entity removed |

⭐ The rule behind it (R-4483-independent, Pattern of Life §8): a car is created and removed only in a **hidden place** — behind a shut garage door, below ground, under a covered deck.
The household car has its own TKB type **1057** (⚠ its DIS code is being made unique by backend — today it shares the civilian car's; I will send the final one).

## 3. ❓ Two things to confirm on your side

1. **Does a building door's open / shut state reach the IG?** HROT publishes it (`DoorState`, NED descriptor `dtDoorState` 120). If the gateway does not carry it to DPS, the garage panel never rolls up and the car drives through a shut door — tell me and I ask for the gateway change.
2. **The underground garage** — imported from the scenario's ground feature, or do you want it baked into `living-town`?

## 4. What to run to see it (HROT's feature tests, all on living-town)

| scenario | shows |
|---|---|
| `scenarios/tests/pl-house-garage` | ①–⑧ at the house garages (11/11) |
| `scenarios/tests/pl-underground` | out of the underground garage, up the ramp, SUMO, back to house-garage-2 (6/6) |
| `scenarios/tests/pl-carpark-ramp` | up the car-park ramp to the covered deck, removed there |
| `scenarios/tests/pl-open-lot` | two shoppers park nose in side by side, drivers shop and come back |
| `scenarios/tests/pl-rush-hour` | the planner sending the morning cars out by the hour (in progress) |

⏳ Not yet in the nice city (`demo-city-green`) — that comes when backend finishes CE-13446; the nice city's garages will need the same `doorKind: Garage` look.
