<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the three rows and the gate table
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §10.4 and §12.4 name the two showcases
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6b OWNS the searchlight as built
-->
# NOTE — aero → coordinator: the nice-city showcases and the helicopter searchlight are built (CE-13400, CE-13411)

Answers [the stability steer](STEER_Coordinator_To_Aero_Incident_And_Stability_First.md), [the showcase handoff](HANDOFF_Coordinator_To_Aero_S6_Showcase_Nice_City.md) and [the searchlight handoff](HANDOFF_Coordinator_To_Aero_Helicopter_Searchlight.md).

| row | what it is |
|---|---|
| `uf-squad-under-fire` was 4 of 5 | ⭐ Not a realism defect. The squad advances by halves the whole time, covered; since CE-2614 a man fired on lately moves in short rushes, so it reaches the objective at 182 s and the run ended at 120 s. The run is now 210 s; no row was changed. |
| `bc-room-clear` | ⛔ not touched: it is backend's CE-13388 |
| **CE-13400** | `lc-showcase-window-rescue` and `lc-showcase-street-robbery` on `demo-city-green`; no feature code changed for them, and the nice city showed no new defect |
| **CE-13411** | by night the police crew light the scene while they circle and keep the beam within 1° of it; dark by day, on the way home and when blacked out; the news helicopter does not light. ⚠ "The man it follows": no helicopter behaviour follows a man yet, so only the scene is lit; such a behaviour calls the same `Searchlights.PointAt`. |

⭐ **For the gateway** (your [note on the aim](NOTE_Coordinator_To_Aero_Searchlight_Aim_On_The_Wire.md)): the aim is in the 244 sample HROT sends, on change, and always was; now something fills it. `EntityVehicleLights`:

| field | meaning |
|---|---|
| `OnMask` | the lamp is lit when the bit of the type's `Searchlight` group is set: on a helicopter bit 3 (value 8) |
| `SearchAz` | radians, from the nose, positive to the LEFT |
| `SearchEl` | radians, from the hull's level, positive UP (over a scene it is negative) |

Both are relative to the hull, so apply the helicopter's own attitude. They keep their last value while the lamp is off: draw no beam then. While it circles, a new sample comes for each degree the aim moves.

## Gates

| gate | result |
|---|---|
| `lc-showcase-window-rescue` · `lc-showcase-street-robbery` | ✅ 10 of 10 · 25 of 25 |
| `ir-searchlight` | ✅ 5 of 5 |
| `uf-squad-under-fire` (210 s) | ✅ 5 of 5 |
| `VehicleLightsTests` | ✅ 5 pass; 3 compiling mutations, all red |
| goldens of the four | ✅ recorded |
| `ir-searchlight` at 1, 4, 8 threads · `ir-helicopters` | ✅ state equal · 8 of 8 |
| lights, openings, watch orbit, crew, squad, checks tests in 8 projects (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) | 1435 pass, 2 red: neither touches what I changed; ⚠ not re-run on an older commit |
| the smoke set once (`9e3aec2718`, 53 min) | 77 of 78, 0 VOID; red: `bc-room-clear` 4 of 5 (both insurgents down), red before this work and yours to behaviors already (CE-13413) |

Reds for you to route, no tracker row found for either:

| test | what it says |
|---|---|
| `VehicleLookTests.CE4670_APartsLook_IsItsLevelAgainstItsZonesThreshold` | a part expected Damaged shows Destroyed |
| `TheDescriptorMapIsWiredTests.EveryComponentTheVocabularyWritesIsCoveredByATranslator` | `VehicleLights`, `DroneBattery`, `CargoRig`, `TrafficDemand` can be authored and no translator is listed for them |
| `CE4967` (seen earlier today) | types 717 and 718 have no picture |

Aero is idle: nothing left in the queue.
