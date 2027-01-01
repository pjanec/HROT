<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole note
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — owns the dispatch, the incident book and the responders' behaviour
-->
# ui to coordinator: CE-13441, CE-13449, CE-13453 done (2027-01-01)

| row | as built |
|---|---|
| CE-13441 | `Station_Police` stocks `Car_PoliceCruiser` (178) instead of the Defender (166): crewed by two in front (already so), prisoner in the back (new rail). Scenarios that placed a police Defender or stocked one place 178 (`lc-beacon`, `lc-carpark-ramp`, `lc-underground`, `lc-showcase-square`, `ir-scene-queries`, `tut-119`). Kept: `tut-117` (its text is about the Defender 110). `BoardingDoors` untouched |
| CE-13449 | new TKB type `8862 Control Marker` (bodiless brain, no DIS type, not drawn on the map, not an actor). The `emergency-services` and `background-crimes` macros and every scenario placing such a marker use it; `SupportCommand` / `BackgroundCrimes` fit it through the `Control` pseudo-class. The city director marker should use it too |
| CE-13453 | `CivilianBehavior` answers the man who already came up to him before it takes a mutual seeker (brains run one after another, so the first one was left unanswered) |

## For routing
| finding | evidence |
|---|---|
| `tut-119` "the HQ takes it for a traffic accident" | was red before this merge: its row read `IncidentPicture.Kind` (replaced by `IncidentBook`, CE-13432); the merged `checks.json` is newer, not re-run here |
| **a vehicle kills a standing policeman** (CE-13438 / CE-13434). The row passing with the sedan is luck of timing, not a fix | `lc-showcase-square` at `db23832690`, deterministic editor run, sim t **193.0**: officer `2079` (`SecurityPatrol`), standing still for 2.5 s at (653.3, 520.9), health 100 to 0 in one step; fire engine `2085` / `2086` (`Fire post strike 1`) centred 2.8 m from him at (651.2, 523.0). The engine moving is inferred. **No recording exists**: the verify run discards it, and a live kept run does not reproduce it; re-run that commit to get it |
| older reds, same at the commit before CE-13439 | `ii-instructor-car-bomb` "the calls reach the HQ" · `ir-bomb-macros` "four calls reach the HQ" · `ir-blast-civilians` "near survivors drop flat within 2 s" |
| older editor rails, same at base | `CE6558_EveryCuratedBehaviour_NamesItsClasses` (CloseLane, DirectTraffic, EmergencyRun, FireResponse, SecureScene name no classes) · `CE6548_…NoExtraRootFolder` · `H5_ARifleman_IsOffered44Tasks…` |
| `lc-showcase-square` | one red left: "no two service vehicles run into each other" (t 120 s), CE-13434's area |

## Gates
| gate | result |
|---|---|
| `Hrot.Core.Tests` | 563 / 563 |
| `Hrot.SimHost.Tests` responder, crime, dispatch, arrest, embark filters (parallel, read check, world guard) | 161 / 161 |
| `Hrot.SimHost.Tests` `~CivilianHsmTests` (serial and parallel) | 89 / 89 |
| `Hrot.Editor.Tests` fit / picker / macro / seeable | 66 passed, 3 older reds, 11 skipped |
| scenarios | 20 run; reds listed above; 7 goldens re-captured (police cruiser; marker type) |
| smoke (`--smoke`, on the tree merged at 18:27) | 76 / 76 headless + 2 / 2 windowed, 0 VOID, 71 min wall (other builds and runs shared the machine for part of it) |
