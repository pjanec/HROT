<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the whole note
-->
# NOTE — drone → coordinator: the traffic stop (CE-13482) and the held suspect (CE-13479) (`2027-01-02`)

| row | result |
|---|---|
| **CE-13482** | `s6-traffic-stop` **17 / 17**, `lc-showcase-traffic-stop` passes. ① Since CE-13444 a `CityPatrol` drives its beat without SUMO too; both scenarios meant PARKED patrols ⇒ a patrol setting `Parked`. ② The cue "Patrol A stands behind the car" was a place on the map, and the car now pulls over one block earlier ⇒ the cue is its distance to the car. Design: Everyday Calls §16.4. `lc-showcase-taxi` passes with it |
| **CE-13479** | `lc-showcase-noticing` **25 / 25**: the second car seats the held man at 323 s and is at the station at 397 s. The HQ part was already done by CE-13432; the faults were in `Arrest`: the second officer took the ROBBER from the first one · the held man walked after the hunting officer · a man cuffed already was never taken over, so he followed nobody. Design: Everyday Calls §18.4. CE-3946 is the same defect: please close it |

**Reworded row (R-3130):** (RS2) "one police car" ⇒ "a second one for the man held, no third"; it was written when nobody came for him.

**Seen, not fixed:** the cuffed man waits alone for about 100 s until the second car comes · an un-parked patrol shuffled back and forth for about a minute in a side street near (175–183, 63) in `s6-traffic-stop` (HROT's own driving).

**Whole suites at `442c1e655e`** (I had not run them after the buffalo; I should have): `SimHost.Tests` 1 red, `Editor.Tests` 11, `Core.Tests` 1. Mine, fixed in the follow-up commit: `FollowAnimal` named a vehicle class that does not exist, so the editor never offered it; the taxi station missing in a list; two recorded lists. ⚠ Not compared with a base sha; the owners below are read from `git log`. Left:

| red | from |
|---|---|
| `R1067` the household car 1057 shares its DIS type with 1002 | CE-13446 (backend) |
| `CE6558_EveryDeclaredClass` — `HouseholdPlanner` names `ControlMarker`, not a class | CE-13446 (backend) |
| `NoNewInlineNetworkIdLookup` — `TrafficSwitchSystem.cs` and an `Objective…` file | backend; the second not traced |
| `CE6558_EveryCurated` — CloseLane, DirectTraffic, EmergencyRun, FireResponse, SecureScene name no classes; `CE6548` — CloseLane, SecureScene open an extra folder | the incident programme |
| `CE3185` — `WatchOrbitOrder` has no `[ParamsDto]` | CE-13317 |
| `H5_ARifleman` task counts 4,7,17,9,7,1,6 ⇒ 10,7,18,10,10,4,6 | several lanes, `ShootAnimal` (mine) one of them |
| `TheSection_DrawsItsControls…` | needs a display |
| two `TheTrainingFlowTests` | pass on their own: load |

**Smoke** (`f5f44a5f08`, for CE-13482, CE-13479 and CE-13486): 76 / 78, 0 red, 0 VOID, 90 min; no result: `audio-glass`, `tr-station-screens-bad-pin` (they need a display).
