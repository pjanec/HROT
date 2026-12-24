<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order; the first row not ✅ and not ⏸ is the one IN PROGRESS
stale-below: nothing
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — the loop this file serves (§1, §1a the hourly self-wake-up)
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — going home, the HQ, helicopters at a field
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §10 the canopies
-->
# STATUS — aero's queue

Self-wake-up: ✅ hourly at **:31**, `aero self-wake-up` (`trig_0118K5A3N32mQ7eBxFHrBmUa`), re-created `2026-12-23` at the user's ask ("create hourly wakeup for checking other lane status (as other lanes use)"). Merged: coordinator *(`0578899f`, `2026-12-23` 22:45)*, behaviors, ui, terrain.

**IN PROGRESS — shipboard aviation** *(`2026-12-23` 22:5x UTC; user: "Both fixed wing aircraft and helis should be able to land and takeoff from a ship. How to approach that?")*. Design written and pushed: [DESIGN_Shipboard_Aviation](../../designs/naval/DESIGN_Shipboard_Aviation.md) — measured, diagram-first, 3 mermaid blocks parse, reciprocal links added to Vehicles With Decks / Open Sea Navigation / Airfields And Runways. Rows filed **CE-14004…CE-14013** in four slices (A the helicopter rides the deck — closes **CE-3819** · B the framed runway · C the fixed wing · D the deck as a working place). ✅ **All three decisions ANSWERED by the user `2026-12-23` (R-14001)**: both kinds land and launch from a ship · the short deck is a SIMPLIFICATION — the length rule, written up in the design's §9 (the runway supplies the run AVAILABLE and an assist; `Airfields.LongEnoughToTakeOff/ToLand` compare against that instead of the physical length — a two-token change reaching every caller) · `aero` owns the framed runway and all shipboard motion. ⭐ **The EQS question answered and measured (design §10, user: "how can the runway EQS queries find out there is vehicle carried runway, will it work?")**: YES, and with no new machinery — `FrameCover` (CE-3627) already answers EQS from a MOVING frame and is railed on a sailing ship, and `EqsRunway.Table` reads the runway list live from the solving node's own world, on the muscle, which owns the frame poses. ⛔ But FOUR places identify a runway by its WORLD POSITION and a sailing runway breaks all four — filed **CE-14014…CE-14017**; ① and ② are defects of the existing terrain code that a deck merely exposes. The fix is one move, the one `FrameCover` already made: a framed runway is identified by its FRAME (`EqsRunway.Result`'s `EntityId` is free — it is 0 today), and a framed answer is re-posed from the frame's CURRENT transform. ⭐ Free finding: `SpotClearTest`'s body check already works on a deck, so a parked helicopter already takes its spot — half of CE-14013. ⭐ **CE-14005 MEASURED AND BUILT** (design §11): the claim was NARROWER than SA-R2 assumed — an airframe its own model LANDED on a deck was always fine (`Airborne == 0` answers first); the defect is the PLACED case only, which is exactly CE-3819's and exactly what `nv-carrier-deck` does. Fix is ONE line — `FlightGround.OnTheGround` asks `SurfaceZ` instead of `GroundHeightAt`; no plumbing needed, the query it already held carries the frame poses. Rail `FlightGroundTests.CE14005_*` 2/2 green, red-proved (the line reverted ⇒ only the new rail reddens). ⚠ Stated behaviour change: a flyer resting on a ROOF is now on-the-ground too. ⏳ The touched project's whole suite is running. ⏭ Next in slice A: CE-14004 (`MotionFrame.Surface` on the landing paths), then CE-14006 (the shared `Aboard` marker — CE-3819's actual fix), CE-14007 (the hold).

Also open and mine to raise: CE-14000 an authored landing route never diverts · CE-14001 cluster sampling · CE-14002 air defence on a cluster · CE-14003 a run that rarely does not repeat.

| # | from | item | state |
|---|---|---|---|
| 1 | [Aircraft follow-ups](HANDOFF_Coordinator_To_Aero_Aircraft_Followups.md) | CE-13142 — planes go home, and divert after 5 min | ✅ **DONE** — [as-built §19a](../../designs/air-attack/DESIGN_Airfields_And_Runways.md). S6 `af-sortie` 5/5, S9 `af-divert` 3/3, red-proofs 4/4, 12 of 13 plane scenarios pass (`ac-sam-dodge` is CE-3784, red before). ⚠ `ac-winchester` and `ua-air-strike` pass but differ from their goldens; `ac-winchester` differs the same way without this work |
| 2 | same | CE-13143 — the HQ | ✅ **DONE** — S8 `af-hq-sortie` 13/13 |
| 3 | same | CE-13150 — helicopters at a field | ✅ **DONE** — `af-heli-park` 7/7 |
| 4 | same | red-proofs and a cluster run for CE-13151 / CE-13152 / CE-4272 | ✅ red-proofs done (CE-4272, CE-13152; CE-13151's rail not re-proved); cluster run done: the ejection works; the jet is hit in 2 of 4 runs (CE-14002) |
| 5 | [Canopy routes](HANDOFF_Coordinator_To_Aero_Canopy_Routes.md) | CE-13153 — the canopy scenarios S1–S7, FIRST | ✅ **DONE** — S1–S7 pass. ⚠ the stack is 45 m above and 30 m beside, not AB-5's 15 / 30: ruled as built (R-14000) |
| 6 | same | CE-13154 the canopy flies a route · CE-13155 the landing pattern · CE-13156 HALO *(⛔ CE-13158 withdrawn into CE-13163, [STEER](STEER_Coordinator_To_Aero_Behaviors_CE13158_Absorbed.md))* | ✅ **DONE** |
| 7 | [Heavy drop](HANDOFF_Coordinator_To_Aero_Heavy_Drop.md) (R-4433; scope frozen at `5e5890461b`) | CE-13160 — `ab-c130-heavy-drop-raid`, FIRST | ✅ **DONE** — passes every row, drop to house |
| 8 | same | CE-13159 — the C-130 flies, seats, anchors, a brain | ✅ **DONE** (para doors provisional) |
| 9 | same | CE-13161 — the cargo descent and `CargoRig` (ui's CE-13166 waits for it) | ✅ **DONE** |
| 10 | same | CE-13162 — the HMMWVs in the hold, `ReleaseCargo` | ✅ **DONE** |
| 11 | same | CE-13163, the plane and the dispatcher — `AirDrop` over the manifest | ✅ **DONE** |
