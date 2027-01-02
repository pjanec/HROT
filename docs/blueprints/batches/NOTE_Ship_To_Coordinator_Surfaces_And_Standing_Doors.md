<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: whole file — DRAFT, the smoke and the medics result are still running
related-designs:
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h.3, in and out
  - ../../DESIGN_Glass_Windows.md — D-11, nobody walks through glass
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — §5j the nudge at a wall, §5n WR-11 a group of hulls
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.6k the hurt driver
-->
# NOTE — ship → coordinator: CE-13470 and CE-13469 are built, the last gates are running (`2027-01-02`)

Answers [the handoff](HANDOFF_Coordinator_To_Ship_Walkable_Surfaces_And_Standing_Doors.md), [the wreck's driver](NOTE_Coordinator_To_Ship_CE13470_Wreck_Driver.md) and [the finds](NOTE_Coordinator_To_Ship_Finds.md).

| what the user saw | the cause | now |
|---|---|---|
| people on top of the park trees | a trunk took the ground away: pressed a few cm into one, its top (15 m) was the only surface | a trunk is never a surface |
| in through a big shop window | its sill is 0.4 m, a man's step: the walking mesh led over it | a glazed window is no way in; ⚠ the saved meshes are re-made once per terrain (stamp version 3) |
| out through the wall | ① a standing man nudged at a wall braked across it ② the idle step (1–2 m now and then) asked no wall ③ hiding, he stopped IN the doorway, the door shut on him | stopped at the wall · no such step · 1.2 m inside |
| the officer out before the car stopped | ① the traffic stood a car dead still from 12 m/s ② in and out began below 0.5 m/s ③ a car was handed to the traffic with a man in its door, and shifted 0.7 m | it brakes for its stop · 0.15 m/s · not before he is in |
| the wreck's driver beside the car | the pickups had no doors; nobody told him to get out | cab doors; a hurt man who can walk gets out after 6 s and waits beside the road |

Found on the way: two bearers stood 200 s where two wrecks touch ⇒ hulls with no room between them are gone round as one.

| gate | |
|---|---|
| `lc-showcase-dog-attack` · `lc-showcase-crowd-panic` · `lc-showcase-traffic-accident` · `ir-traffic-accident` · `-fire` | 19 / 19 · 6 / 6 · 23 / 23 · 24 / 24 · 15 / 15 |
| `ir-dispatch` · `ir-two-incidents` · `lc-car-doors` · `lc-beacon` · `cv-blocked-road` · `cv-mode-1-to-2` · `cv-red-lights` · `wk-round-parked-cars` | 10 · 15 · 13 · 9 · 10 · 8 · 10 · 29, all pass |
| strict parallel, threads 1 / 4 / 8 (`lc-showcase-dog-attack`, `ir-traffic-accident`) | clean, equal |
| `Fdp.Toolkits.Tests` (whole) | 12 red, the same 12 at `758cb2df21` (the `S0*` type rails, `CE4360`'s doubled `rifle-bursts`); 5 more red in the whole run, green alone |
| `Hrot.Core.Tests` · `Hrot.Traffic.Tests` | 568 / 0 · 135 / 0 |
| smoke | running |

**Rows changed.** `throughwall` without `of` now judges the terrain's buildings (new). The wrecks' place follows the car's ordered stop; the showcase's police row is `ir-traffic-accident`'s (within 12 m: beside the queue, 14 m before the wrecks). The macro `inject/traffic-accident`: the pickup follows 6 m farther back at 8 m/s and hits at 8.2 (burning: 10.3). `lc-beacon`: a car rolling out below 2 m/s may be without its siren.

**For others.**
- ⚠ `CarKinematicsSystemTests.CE13434_BoxedInByAHouseAndOnlookers` (2 of 3) is red since this morning's merge; green on ship just before it. Suspect, not confirmed: terrain's CE-13468 in progress.
- `ir-incident-medics`: red since a merge of `2027-01-01` 20:04; 13 / 13 at `82494feb32`; being narrowed down
- The replay tools look for a kept recording in the node's folder, which every start of the editor empties.
- unreal-ig: the pickup (106) and the technicals now have openings `front left` and `front right` (`door_front_left`, `door_front_right`).
