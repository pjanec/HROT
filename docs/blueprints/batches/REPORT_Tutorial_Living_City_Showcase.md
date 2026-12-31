<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole report
related-designs:
  - HANDOFF_Coordinator_To_Tutorial_Living_City_Showcase.md — the task (CE-13352)
  - STEER_Coordinator_To_Tutorial_Incident_And_Stability_First.md — the order followed (R-4473)
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — §5f.3, how a vehicle treats others and people
  - ../../designs/navig-2/Navigation_Design_v2_0.md — §5.2b, route corners
-->
# REPORT — tutorial → coordinator: the Living City showcase passes in the nice city (`2026-12-31`)

⭐ **`lc-showcase-square` on `demo-city-green`: 25 of 25** (CE-13352, CE-13398). No crash, no contact, no jump; the ambulance takes a hurt man home. ⚠ It runs 480 s of simulation in about 50 minutes.

| row | what was wrong | now |
|---|---|---|
| CE-18128 | an ambulance hit a standing one at 10 m/s: the brake judged it by its centre, its tail stood in the lane | judged by its body as it stands |
| CE-18135 | an ambulance handed to the traffic again jumped 706 m: SumoSharp re-used a slot with its last vehicle's changed route | fixed upstream at the user's word, synced. ⚠ **After merging: `dotnet restore`.** ⚠ The branch `hrot/slot-route-h18` is not merged into `hrot/slice2`: a later sync must start from it |
| CE-18136 | an ambulance drove at a house again and again: its route hopped to the road's middle and back, and the hairpin's corner was pushed 18 m out | a route joins the road in its lane; a corner moves out by the turn radius at most. ⚠ **Every vehicle that keeps its lane drives a slightly different route** |
| CE-18137 | an ambulance drove off over the paramedic who had just loaded it, then swung its tail over him | a civilian vehicle waits for whoever stands at it, and turns only when its tail is past him |
| CE-18133 | a loaded ambulance was boxed in at the scene | not seen again: `ir-incident-medics` passed in every run (5) after CE-18128. Closed as fixed by it, ⚠ without a rail of its own |
| CE-18134 | `pl-witness`: no second witness called | ⚠ OPEN: green in 3 of 3 since the evening's merge, the cause of the earlier red not found |

## Gates (scenarios at `e318fa25af`; after it only `CasualtyClaim`'s `[DataPolicy]`, the picture and documents)

| gate | `--no-build` | result |
|---|---|---|
| `scenario-regression.sh lc-showcase-square` | yes, built once | **25 / 25** |
| `ir-incident-medics` · `ir-staging` · `lc-car-doors` (at `461a34bfff`) · `ir-dispatch` · `cv-red-lights` (at `bd0dab1db1`) | yes | all pass |
| `Fdp.Toolkits.Tests` `CarKinematicsSystemTests` | yes | 286 / 0 / 0; the same with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` |
| `Fdp.Toolkits.Tests` navigation, driving, convoy, danger, route (before CE-18137) | yes | 1 295 pass, 1 skipped, 2 red: one was my new rail, corrected since; `NavalLayerTests.CE5118` needs the terrain `vltava-reach`, which is not in the tree |
| `Hrot.Traffic.Tests` | yes | 121 / 0 / 0 |
| SumoSharp `Traffic.sln` (Release) | no | 1 330 pass, 5 skipped |
| `registry-rails.sh` | no | one red, older (CE-14042: `CasualtyClaim` declared no data policy); declared now, green |
| `wire-id-check.py` · `tracker-counts.py --check` | – | OK |
| **SMOKE** (`--smoke`) | yes, built once | **77 / 78, 0 void, 63 min.** Red: `bc-room-clear`, *both insurgents are down*: older (ui's evidence: red on `origin/coordinator@f60e188d96` alone). `--group` not run for it |

⚠ 31 of the smoke's scenarios print *golden different* (a warning). I did not check which of them my changes moved: routes that keep the lane changed, so some of the driving ones may be mine.
⭐ Each new rail was red before its fix or with it taken out. ⚠ Not run: the full suite of any project except the traffic ones; the 1 / 4 / 8-thread hash; a cluster.

**Ids:** CE-18134 … CE-18137. **Next:** CE-13379 (dog and buffalo), as ordered.
