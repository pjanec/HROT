<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the tables
related-designs:
  - docs/DESIGN_Entity_Control.md — §8t, the design and its diagrams (this note reports it)
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h, the door data and the crossing (unchanged)
-->
# NOTE — terrain → coordinator: CE-13420 built — the player's use key boards by the door he stands at (`2027-01-01`)

Handoff: [HANDOFF_Coordinator_To_Terrain_Player_Boards_By_His_Door.md](HANDOFF_Coordinator_To_Terrain_Player_Boards_By_His_Door.md), scope as the withdrawal steer left it (normal enter / exit only — nothing of ①–⑥ was built).
Design: [DESIGN_Entity_Control.md §8t](../../DESIGN_Entity_Control.md) (INVENTORY, class / sequence / module diagrams, D-1…D-6).

| | as built |
|---|---|
| the menu | a vehicle with doors offers ONE entry: the door he stands at (the nearest door point), named by it — **"Get in (rear left)"**, **"Drive (front left)"** (**"Pilot (…)"** in an aircraft). Its seats all taken ⇒ the entry is refused, `SeatTaken` (go to another door). No doors, or a door serving neither role ⇒ Drive / Board as before. Labels built once (no per-frame allocation) |
| the seat | `Embarkation.SeatFor` gives a POSSESSED man the free seat of his role served by that door (`BoardingDoors.SeatAtDoor`) ⇒ the menu, his walk (`TryPointFor`) and the owner's seat pick the same one by construction. ⛔ No seat on the wire: every node recomputes it from the replicated position, as the use rule already did |
| the crossing | through THAT door (`TryEnter(tag.Seat)`, unchanged) — the IG plays its clip |
| getting out | unchanged: by his seat's door, any man |
| AI | ⛔ untouched — `SeatAtDoor` is asked for a player only (an AI man already walks to his seat's door; drone is adding doors to many types, CE-13418) |
| ⛔ not touched | `BoardingDoors.Of`, `OpeningDto` (drone's CE-13418), the wire |

## Gates

| gate | result |
|---|---|
| rails — `EmbarkNodesTests` (the feature's suite), the cruiser 178: `CE13420_ThePlayerAtADoor_IsOfferedThatDoor_AndGetsInThroughIt_NotRoundTheCar`, `CE13420_ADoorWhoseSeatsAreTaken_IsRefusedWithTheReason` | ✅ both red under each mutation (the seat by role only · the door entry left out), green restored |
| `EmbarkNodesTests` + `RwsGunnerSeat` under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` | ✅ 54 / 0 |
| Fdp.Toolkits.Tests `OperatorUseActions|VehicleOpenings|Embark|CarrierTkb` | 98 / 1 — ⛔ the one red is `VehicleOpeningsTests.CE13394_ARampStaysDown_ForAManOnHisWayOff_AndComesUpBehindHim`, **red at the base too** (the three changed files swapped back to `HEAD`: same `Opening` vs `Closing`) — ship's CE-13394, in flight |
| Hrot.Core.Tests `VehicleDoors` · Hrot.Presentation.Tests `PossessionStationTests` | ✅ 9 / 0 · 113 / 0 |
| scenario **`s6-player-boards-by-door`** (new, living-town: the rear left door ⇒ seat 3; out on the left; the occupied driver's door ⇒ refused, SeatTaken; REALISM never on the car's right side) | ✅ 7 / 7, golden + preview committed. 🔴 red-proved: the old seat rule ⇒ seat 0, and he walks round the car (the realism row fails at 18.75 s) |
| `s6-player-car-theft` (the one existing scenario a player boards in) | ✅ passes; golden re-captured — the thief now sits in seat 3, behind the door he reached (was 0), plus the knock-on brain state |
| stepped-hash `--verify s6-player-boards-by-door` | ✅ 1,1 STATE EQUAL · 1,4,8 STATE EQUAL |
| SMOKE (R-4443) `scripts/smoke-run.sh` at `4446a00a1b` | ✅ **76 / 76**, 0 VOID, 61.6 min |
| ids allocated | none (the row is yours, CE-13420) |

## Found on the way (for you to route — not fixed)

| | |
|---|---|
| ① the cruiser starts with a **patrolman at the wheel** (`StartWith = Security_Patrol` on its Driver seat) | so a player can never "Drive" a parked cruiser — correct, and the scenario now proves the refusal. ⚠ If a player is meant to take an EMPTY police car, it needs an authoring switch (no start crew) — a design question, not built |
| ② goldens write `IsEmbarkedTag.Vehicle` as a raw id (`1003`) where an older capture had the handle (`"@Parked car"`) | seen in `lc-showcase-traffic-stop` too (182 raw / 90 handle) — the golden writer, not this change. Harmless to the verdicts; a handle is steadier across entity-order changes |
