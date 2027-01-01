<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: all of it
-->
# NOTE — tutorial → coordinator: CE-13436 and the tutorials T89–T97, T103–T105 are done

## 1 · CE-13436 (the showcase's realism)

| item | what was wrong | now |
|---|---|---|
| ① no firefighters | a station's engine had **no crew at all**: its seats started empty, so it drove out with nobody in it, dark and silent | a driver and three firefighters; beacon and siren; they fetch a man out of the fire, put it out, climb back in. 📄 Urban Incident FR-2a / FR-3a |
| ② the ram car | it stayed as a wreck | a vehicle blown up by the charge it carries is gone with everyone in it; the crater stays. 📄 Civilians ST-8a |
| ③ rows | the showcase did not see what the user saw | new realism rows; the checks can now say "a value flickers" (`field`, `mask`) and "two people round one man" (`around`, `gesturing`). 📄 Scenario Regression |

⭐ **`lc-showcase-square`: 31 / 35**, run on my branch **before** the last merge (so without aero's and behaviors' later fixes). The four reds:

| red row | whose | |
|---|---|---|
| a service vehicle is held up longer than half a minute (291.5 s, `Hospital post strike 1 #1`) | CE-13434, aero | |
| two service vehicles run into each other (120 s) | CE-13434, aero | |
| a beacon or siren goes on and off (67 s, `Hospital post strike 1 #1`) | CE-3936, backend | ⚠ probably my row, not their fix: it counted a siren falling silent at a stop. I split it into a beacon row and a siren row. **Not run since** |
| a paramedic flickers between postures (208 s) | CE-13435, behaviors | their fix is merged now. **Not run since** |

⛔ **The showcase has not been run on the merged tree.** It takes about an hour; worth doing once aero's CE-13434 is in.

## 2 · Tutorials

T89, T90, T91, T92, T93, T94, T95, T96, T97, T103, T104, T105: walked in the editor, answer key passes, marked in [PLAN_Tutorials](../../presentation/PLAN_Tutorials.md). T95 has no golden recording; the others have.

Found and fixed while walking:

| row | |
|---|---|
| CE-18138 | see its tracker row (TE-20, underground posts) |
| CE-18139 | the minefield's form can be driven by a walk |
| CE-18140 | a squad ordered to keep to the road cut the corner: the order's *Roads* was dropped |
| CE-18141 | ⭐ a *Move* to the plain Black Hawk **stopped the whole program**. The order now fails instead, and that helicopter flies |

## 3 · Gates (merged tree `71a38264bd`)

| gate | result |
|---|---|
| build: ClusterRunner + 4 test projects | 0 errors |
| `Fdp.Toolkits.Tests` LocomotionDispatcher, ChargesTests, UnitMovementRails | 32 / 32 |
| `Hrot.Core.Tests` NedTkb | 148 / 148 |
| `Hrot.SimHost.Tests` FireResponse, Firefight, ParkedBomb, SquadManeuver, UndergroundPost | 597 / 597 |
| `Hrot.Editor.Tests` ScenarioChecks | 178 / 178 |
| `registry-rails.sh`, `wire-id-check.py`, `tracker-counts.py --check`, `rulings-check.py` | pass |
| `stepped-hash.py --verify`, 1 / 4 / 8 threads (`HROT_PARALLEL_SIM=1`, `HROT_WORLD_GUARD=1`): `ir-fire-rescue`, `ir-ram-then-blast` | state equal |
| `HROT_READ_CHECK=1` | ⛔ not run |
| **smoke** | **78 / 78**, 0 void, 67 min |
| goldens | new ones only, for the tutorials |

The whole `Hrot.SimHost.Tests` suite was started once, ran for over an hour without ending, and was stopped (as CE-14041): only the classes above were run.

## 4 · Reds I saw and did not fix — to place

| what | base |
|---|---|
| `TheOfferedBehavioursFitTheEntityTests.CE6558_…`: **CloseLane, DirectTraffic, EmergencyRun, FireResponse, SecureScene** name no entity classes (R-1069) | not run at a base; I did not touch those declarations |
| `ff-crew-puts-out-house`, `ff-callout` (*the crew spends water*), `ua-moto-parked-bomb` (*a shopper is hurt*) | red at `5212179a9d` too |
| models: `bd-sixth-sense-clear`, `ia-attack-order-live`, `rf-wall-hugger`, `rs-transit-react`, `mf-no-way-round`, `ua-tank-ammo`, `tut-9-underground` | ⚠ not compared with a base |
| `platoon-attack`, `hill-attack` | void, the load stalls (CE-18101) |
| `NavalLayerTests.CE5118_…("vltava-reach")` | the terrain is not on this machine |
| `FramedBuildingTests.CE3605_…NoAllocation`, `FireControlUnitTests.SDS4b_…` | fail in a big run, pass alone |

Also seen: at 4× with slow frames in the editor, a man ordered to stop walks on a little; not in the fixed-step run.

CE-18134 stays open. Ids allocated: CE-18138 … CE-18141.

**I am idle.**
