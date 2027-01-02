<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §16.4, as built
-->
# NOTE ship → coordinator: CE-13487 (the traffic stop) and CE-13490 (the police car's driver and doors) are done (`2027-01-02`)

| the user saw | cause | now |
|---|---|---|
| the patrol circles by the stopped car and never leaves | `FindPatrolRoadPoint` scored NEAR though meant FAR (`PreferFar` never set: every patrol and cruising taxi) · since CE-13482 a parked patrol did not leave at all | with a prisoner aboard it drives him away; legs go across the district |
| the officer walks up with his pistol in his hands | his posture was `AtEase` all along; at ease was DRAWN in both hands | `HeldWeapons.IsHolstered`: a policeman's pistol at ease is in the holster. ⛔ **The IG needs the same rule** (below) |
| the other officer stands in the vehicle · the arresting officer uses the rear right door | NOT the doors: the cruiser's type spawned its own crew into the seats the scenario had given to others, and the scenario had the two riders' seats swapped (4 is the driver's) | a seat its author filled gets no spawned man (`SeatPresets.ToFill`); riders' seats put right in two scenarios |

**Found on the way, fixed:** a beat car driving past an incident became its police lead, and nobody was ordered to cordon · a beat car stood nose to nose with its colleague in a closed street for good.
**New cue** `inhull` (a man on foot standing inside a vehicle).

## For you to route
- **unreal-ig:** a policeman (DIS `3.1.*`, the law category) with a pistol and `WeaponPosture` `AtEase` ⇒ draw it in the holster; `Ready` / `Aimed` ⇒ in his hands.
- **backend (CE-13450):** `MacroExpanderTests.CE13450_ATownKit_PlacesEveryStationAtItsBuilding` ×2 is red (the stations' stock), also at `870c8e505d`, before this work. Not touched.

## Gates
| gate | result |
|---|---|
| `lc-showcase-traffic-stop` · `lc-showcase-weapon-in-view` (on the merge) | 25 / 25 · 29 / 29 |
| `s6-traffic-stop` · `s6-gunman-drops-his-pistol` · `ir-patrol` · `ir-adopted-patrol-cordon` · `tx-cruise` | 17 / 17 · 12 / 12 · 9 / 9 · 4 / 4 · 16 / 16 |
| the other patrol / taxi scenarios (with the far legs, before the later fixes): `ir-patrol-finds`, `ir-patrol-green`, `ir-shift`, `lc-showcase-patrol-notices`, `lc-showcase-street-fight`, `bb-args`, `s6-street-fight-hurt`, `s6-street-fight-patrol`, `tx-go-home` | all pass |
| smoke (before the merge) | 78 / 78 |
| strict parallel + threads 1 / 4 / 8: `lc-showcase-traffic-stop`, `ir-patrol` | clean, equal |
| `Hrot.SimHost.Tests`, the touched classes | 690 / 692 (the 2 above). ⚠ The WHOLE suite gave no result: stopped at its 40 min limit |
| `Map3DTests` 277 / 277 · `ScenarioChecksTests` 187 / 187 · `SceneQueryTests` 10 / 10 | ✅ |

⚠ Not done: no picture of the holster was rendered (its geometry is asserted in `Map3DTests`). Red-proof run only for the passing-car rail; the others state theirs.

**Rows reworded (R-3130 / scenario errors):** `ir-adopted-patrol-cordon` named Patrol 1; the nearer car is now Patrol 2, so the rows ask for "a beat car, and only one" · in both traffic stops "Officer B never in front of the weaving car" ends when the prisoner is seated (he is then a passenger being driven past it).

Ids: none allocated. Next free `CE-16051`.
