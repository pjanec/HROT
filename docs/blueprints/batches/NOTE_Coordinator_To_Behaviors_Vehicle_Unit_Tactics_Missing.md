<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: the whole note
stale-below: nothing
related-designs:
  - docs/RESEARCH_Modern_Battlefield.md — the researched modern battlefield this gap is re-scoped to (R-4401); its last section lists the behaviour rules and parameters
  - docs/designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md — OWNS one vehicle's fight (shoot and scoot / reverse); a unit play builds on it
  - docs/designs/hill-attack/DESIGN.md — OWNS PlatoonHillAttack, the one vehicle-unit attack that exists (a crest)
  - docs/designs/vehicle-tactics/DESIGN_Road_Convoy.md — OWNS the road column (PlatoonConvoy)
  - docs/designs/group-maneuvers/DESIGN_Platoon_Attack_Defend_Clear.md — OWNS the squad platoon plays, which R-4400 keeps OFF vehicles
  - docs/designs/group-maneuvers/DESIGN_City_Battle_Showcase.md — its mechanised companies (IFVs + tanks) will need these plays
-->
# NOTE coordinator → behaviors — vehicle-unit tactics are missing (CE-4993, R-4400)

⭐ **RE-SCOPED `2026-12-16` (R-4401):** build for the MODERN battlefield — taxi, stand-off fire from hides, survival under drones, vehicles held back — from [the research](../../RESEARCH_Modern_Battlefield.md) (its last section: behaviour rules + tunable parameters). The classic rows below (formations, bounding, battle positions in a line) are demoted.

**Record only — not a dispatched batch.** The user decides when it is built.

🔒 **User, `2026-12-16`:** *"I do not want to use infantry tactics for vehicles. With that thinking about the tutorial reveals that there is
missing a big part of behavior that it should be recorded as a missing feature."*

**How it surfaced:** planning the vehicle tutorials (T5 duel, T6 tank platoon, T7 ambush, T8 mechanised). One vehicle fights well, but
a vehicle UNIT has almost nothing of its own.

| level | exists (measured) | missing |
|---|---|---|
| one vehicle | `VehicleFightFromCover` (shoot and scoot / reverse), `ShelterFromAir`, `LandPlatformAttack`, `VehicleSupportByFire`; `BasicVehicleSop` by default | — |
| vehicle platoon: move | the road column only (R-9012, `PlatoonConvoy`) | formations off road (column / wedge / line / echelon), sections of two |
| vehicle platoon: attack | `PlatoonHillAttack`: one shape (pairs over a crest), not reached by the Orders tab's *Attack* (no `Fulfils`) | bounding overwatch and fire-and-movement on any ground, assault through |
| vehicle platoon: defend | — | battle positions: hull-down per vehicle, primary / alternate / supplementary, a sector per vehicle, the fire plan |
| vehicle platoon: delay, support by fire | — | delay / withdraw by bounds; the platoon as a base of fire |
| unit SOP | none (the Tank Platoon has no default SOP) | contact drills as a unit: react to AT fire, smoke, break contact |
| mechanised | `PlatoonConvoy` carries squads, they fight on contact | the vehicles overwatch their dismounts; dismount and remount points |
| orders | *Move / Attack / Defend* resolve to the squad plays | resolve to the vehicle plays (R-4400) |
| the type | Tank Platoon = 4 × M1, no leader designation | a leader vehicle, sections |

⛔ **Not measured:** what *Defend* / *Attack* on a Tank Platoon resolves to today in the Orders tab. Measure it first in the design's INVENTORY.

⭐ **Suggested start** (when scheduled): a design in `docs/designs/vehicle-tactics/` with an INVENTORY from the graph. It needs a lean per
play and per order mapping, a scenario per situation (R-4277), and the user's approval before building. It builds on the exposure cycle
and the hill attack, not on the squad plays.
