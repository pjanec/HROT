<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the design
related-designs:
  - docs/designs/city-life/DESIGN_Taxi_Service.md — THE design (approved); build §7's stages in order
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — §8.1 / §8.2 the household trip that reuses what you build (§8 of the taxi design)
-->
# HANDOFF — coordinator → drone: the taxi service — CE-13444 (`2027-01-01`)

Dispatched at `<DISPATCH>` (⭐ RE-DISPATCHED under rule 1a — first stamp `541b5faf35`, never merged by drone nor started: checked by ancestry at 12:28; the one change is the garage line below). Your scope is FROZEN at that sha. ⭐ Start: **after T119**. 🔒 User: *"approved"* — with T-9 his: SUMO drives every road leg (no priority), the taxi is ours only while a passenger gets in or out; the look across the switch is the IG's.

| row | what |
|---|---|
| **CE-13444** | THE TAXI SERVICE: [DESIGN_Taxi_Service.md](../designs/city-life/DESIGN_Taxi_Service.md) — a calm civilian phones (PL-8's call), a `TaxiDispatch` on the taxi station sends the nearest FREE taxi (greedy; launched from the garage when none is free), the taxi (`Car_Taxi`: the cruiser's body, taxi livery, `LightKind.TaxiSign` lit while free) pulls over at his kerb, he boards by a rear door, rides, gets out at an activity spot 300–1500 m away and walks on; reuses the station, launch, HQ lookup (generalised) and the patrol's cruising legs (extracted). Stages 1–5 in the design §7. |

⭐ **Build the design's §7 stages in order**, each proven before the next. ⭐⭐ **§8: build the shared pieces in their SHARED homes** — the spot query (PL-1's first slice), the person in / out by the door and walking on to a spot (one civilian step), the kerb stop — the household car trips (Pattern of Life PL-18, §8.1 / §8.2) reuse them next; ⛔ nothing taxi-only where a household trip needs the same. ⭐ **T-4 (a taxi goes home and is removed in its station garage) uses the household trip's garage end, built ONCE here** (the user restated it `2027-01-01`, [Pattern of Life §8.2](../../designs/city-life/DESIGN_City_Pattern_Of_Life.md)): drive in through the opened Garage door (CE-13292's path) · the door closes behind it — move the close-behind helper `ShipToShore.CloseBayDoor` to ONE shared place and call it (G5) · remove car and driver only once the door is SHUT · and the reverse for a taxi launched from the garage (made inside with the door shut, then the door opens). ⛔ No taxi-only copy: the household cars reuse exactly this. ⭐ Extract `CruiseLegs` from `CityPatrol` with `CityPatrolTests` untouched; generalise `EmergencyDispatch.HqFor` by behaviour hash (the witness call unchanged).
⭐ Parallel rule on every new step (`HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`, `stepped-hash --threads 1,4,8` on `tx-call-ride`). ⭐ A note to me when stage 1 is in, so I tell unreal-ig the new type and `LightKind.TaxiSign` (or write it to unreal-ig through me). ⭐ Neighbours: ui CE-13441 (the cruiser itself — the taxi copies its body by reference; do not change the cruiser's seats), backend CE-13442 (the conversion's paint), unreal-ig U-92 / U-93 (the switch, the plain rear clip). ⭐ Rows: [NOTE_Coordinator_To_Drone_What_Others_Do.md](NOTE_Coordinator_To_Drone_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
