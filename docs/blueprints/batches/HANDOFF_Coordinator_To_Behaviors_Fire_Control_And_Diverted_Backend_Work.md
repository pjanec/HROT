<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: §1 the decisions · §2 the items
stale-below: none
related-designs:
  - ../../designs/training/DESIGN_Fire_Control_Training.md — FC-S3 and FC-Q10 (§11) this builds
  - ../../designs/mgmt-1/DESIGN.md — §5.6.5 the Future Barrier CE-3547 builds
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — §20 the cabin; the new RWS cabin sits beside it
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §2.3 M-7…M-11 (CE-4810)
-->
# Behaviors — fire-control courses and scenarios, plus work diverted from backend

**Dispatched at `4ad9d07cb4`. Scope FROZEN there; later documents are FYI only.**
⭐ **When:** after your current drone-training batch ([HANDOFF_Coordinator_To_Behaviors_Drone_Training_Finish.md](HANDOFF_Coordinator_To_Behaviors_Drone_Training_Finish.md)) and **before** your queue ([HANDOFF_Coordinator_To_Behaviors_Queue_After_Drone_Training.md](HANDOFF_Coordinator_To_Behaviors_Queue_After_Drone_Training.md)) H-1 / H-2. Merge `coordinator` first and name the sha in the started note.

## 1. The user's decisions (`2026-12-05`, verbatim)

- 🔒 CE-3547 — *"in the all-in-one single node editor we have different time control mechanism implementation which stops immediately and doesn't require future barrier, while in the cluster we have different time controller that works across all the nodes and can use future barrier. So yes, I would like to use the future barrier in multi node cluster mode only."* (R-4312)
- 🔒 FC-Q10 — *"Let's use cabin with the remote weapon station."* (R-4313)
- 🔒 Lanes — *"regarding the scenarios, please don't do it yourself, but delegate it to the behaviors lane. And also the backend lane is busy with reds hunting so its unstaryed tasks can be diverted to behaviors as well."* (R-4314)

## 2. The items, in this order

| # | ids | what | done when |
|---|---|---|---|
| V-1 | [CE-3547](../Blueprint_Issues_Tracker.md) (after a cluster pause a node re-lives the sim time the pause event travelled) | ⭐ the Future Barrier, **cluster only**: `MasterSyncController` stops at a FUTURE instant — the snapshot is the time at the barrier, the master runs on to it like every slave; the single-node editor's controller still stops at once (untouched). Fix mgmt-1 §5.6.5 step 1 (it says the master pauses first) to the as-built | a split-tier rail: after a pause no node's sim time goes back (count the late arrivals); then tell backend whether [CE-3540](../Blueprint_Issues_Tracker.md) (a steered missile on the split) went green — it is theirs |
| V-2 | CE-4827 (FC-Q10) | ⭐ a new cabin TYPE **HMMWV (cabin, RWS)** — `CabinSeats`, the roof ring's RWS MG, the RWS console (645) on the Gunner seat's station, **no** laser designator — and a station **`cabin-fc`** in `training/stations.json`. ⛔ the designator cabin (stations §20, E-59 / R-4302) is unchanged | a check-in at `cabin-fc` seats a trainee at the console; stations design gains a section beside §20 |
| V-3 | [CE-4824](../Blueprint_Issues_Tracker.md)'s waiting scenarios | `fc-tracking-record`, `fc-procedure-record`, a console-optic `fc-exposure` — on `cabin-fc` (fire-control design §11.4) | each passes `scripts/scenario-regression.sh`, editor + parallel + split |
| V-4 | CE-4828 | ui's two record gaps ([NOTE ③ kind + plane size](NOTE_Ui_To_Backend_FireControl_Debrief_Needs_Kind_Plane_Path.md), [NOTE ① path](NOTE_Ui_To_Backend_FireControl_Range_Map_Needs_A_Path.md)): the row's `Kind`, the record's `PlaneW` / `PlaneH`, the row's `Path[64]` — ⭐ the leans in those notes; one writer (`EngagementFigureSystem`), 0 B per tick, the wire appended | rails + a NOTE to ui naming the fields |
| V-5 | [CE-4826](../Blueprint_Issues_Tracker.md) (FC-S3) | the `firecontrol` area, plans, courses C1–C9 (design §5), evaluation macros, the §8 scenarios — on `cabin-fc` | every §8 scenario passes; the debrief (ui, CE-4825) opens on a recorded C6 run |
| V-6 | [CE-4810](../Blueprint_Issues_Tracker.md) (was backend's queue G-4) | the LATER marksmanship courses M-7…M-11 + wind; ⭐ `TrackingError` already exists (FC-S1) — reuse it | the row's scenarios pass |

⛔ R-4302 still stands: no guided round in any course. ⛔ Backend keeps its reds (G-1, G-3, CE-3540, CE-3550) — do not take them.

## 3. Gates
The gate report contract (CLAUDE.md rule 8); row 8 for V-1 (the time-sync integration suites, `SimTimeSyncIntegrationTests`); the parallel checks on every new behaviour; fold the as-built into the owning designs.
