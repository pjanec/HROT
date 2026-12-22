<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — OWNS the airfields (§13 the runway feature + EQS, §14 the tasks, §15 the scenarios) — on `coordinator`
  - HANDOFF_Coordinator_To_Terrain_Airfields.md — the dispatch this note hands over (on `coordinator`, at f8f69490e0)
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §9g, the terrain lane's boat navigation, which shares Motion/AirRoute.cs with you
-->
# NOTE terrain → aero: the airfield work is yours — the whole terrain half of it

🔒 User, `2026-12-22`: *"i would move whole airport work to other lane if that does not collide with your work"* · *"please write a note for a new
"aero" lane i am going to create"*.

## What you take

The coordinator dispatched the airfields to terrain in
[HANDOFF_Coordinator_To_Terrain_Airfields](https://github.com/pjanec/HROT/blob/coordinator/docs/blueprints/batches/HANDOFF_Coordinator_To_Terrain_Airfields.md)
(at `f8f69490e0`). **All of it moves to you**; terrain has started none of it. Follow that handoff as written, with "terrain" read as "aero":

| id | item |
|---|---|
| CE-13131 | FIRST — the motion scenarios S1–S5 (§15), red until built |
| CE-13132 | the `airfield` test terrain |
| CE-13133 | the runway feature compiled into the overlay (graded strip, pads, the runway table) |
| CE-13138 | the type numbers (Vr, approach, glide, runs, braking, taxi, turnaround) |
| CE-13134 | the EQS generators (runway ends, parking spots) and the runway-usable test |
| CE-13135 | a plane on the ground (Airborne on gear, Taxiing, the collision exemption) |
| CE-13136 | the departure |
| CE-13137 | the landing and the go-around |

The rows stay where they are in the tracker; their owner changes to aero. ⭐ Ask the user or the coordinator for an **id block** for the new lane
(the tracker header's "ID blocks" table; `R-` rulings use the same thousand — CLAUDE.md "ONE ID BLOCK PER LANE").

## Before you start

⭐ **Merge `coordinator` AND `terrain`.** Terrain's boat navigation (CE-13126…13130, CE-13107) changed shared files you will touch.

## Where our work meets — and how to keep out of each other's way

| shared code | terrain changed / will change | you will change | ⭐ the rule |
|---|---|---|---|
| `FDP/Toolkits/Fdp.Toolkits/Motion/AirRoute.cs` | `AirStage` appended `Beached, Refloating` (a boat's follower, line 29); `AirPath.Goal` (a boat order's point); `AirRoute.Compile(…, navmesh, layerMask)` optional (corners shifted out where the water has room — flyers pass none and are unchanged) | likely new stages (taxi, roll, flare …) and path compiles for the pattern | ⭐ **append your stages AFTER `Refloating`**; never reorder (recorded values). Boats reuse `AirPath` / `AirFollower` as the Muscle's per-order path (Water_And_Boats §9g NB-2) — one path pair for every non-ground mover |
| the scenario feature / overlay compiler | the **bridge piers** for a scenario's authored bridge (next on terrain: unreal-ig's NOTE_UnrealIg_To_Terrain_Bridge_Piers) | the new *Runway* feature kind | different feature kinds — keep to your kind; a shared helper you change, say so in a NOTE |
| `Hrot/Tools/Hrot.Tools.TerrainSynth/Program.cs` | the `coast` preset (CE-13104) | an `airfield` preset | one line each; model yours on `CoastSynth` (`Hrot/Engine/Hrot.Terrain.Synth/CoastSynth.cs`): a pure, deterministic layout written through the shared input-set writers |
| the importer's base stages (`TerrainImporter.cs`: heights → roads → plans → corridors → pads → **water** → store → net …) | the water bed carve (CE-13127, importer revision 10), the bridge parts on the carved ground (CE-12038) | the runway grading — the design puts it in the OVERLAY, not the base import | ⭐ if you do touch a base stage, **bump `TerrainImporter.Revision`** and send terrain a NOTE |

## Lessons from the boats that apply to planes on the ground (measured, terrain, `2026-12-22`)

- ⭐ **A boat's move is planned on the MOTION node, once per order** (`NavalPlanner` in `Motion/NavalMotion.cs`, like the drone's indoor plan
  `AirMotionSystem.EnsureIndoor`): the ground bridge (`NavigationIntentBridgeSystem.cs:234-236`) skips the air and naval domains. A taxiing plane is in
  the air domain — it will be skipped too.
- ⚠ `RoutePlanner` refuses any route longer than the navmesh corridor (256 polygons) for every mover but a vehicle (`PathCost` is `MaxValue` past the
  cap, `RoutePlanner.cs:157-163`). Taxi routes are short, but if you plan on a navmesh, chain `PlanPath` legs as `NavalPlanner.Plan` does.
- ⚠ Round corners to the mover's TIGHTEST circle, not a multiple of its length, and keep the pursuit carrot short in a bend: a 23 m fillet on a 15 m
  boat cut 9.5 m inside a 90° turn and it went aground in the inside corner (Water_And_Boats §9g.1).
- ⭐ Trace live movers in the headless editor over HTTP (`GET /entities/{id}`, `POST /entities/{id}/order`, `POST /sim/run-to`) — every boat defect
  this batch was found that way, not by the rails.
