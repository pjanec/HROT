<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Drone_Operator_Training.md — OWNS both items: §9.2 DR-0 (ATTI + wind), §13.5 (the link), §13.10 (the split rule applied to the drone)
  - docs/designs/malfunctions/DESIGN_Malfunctions.md — the AirframeCondition CE-2508 applies when present (built later by behaviors, CE-2509)
  - docs/DESIGN_Scenario_Regression.md — §11.6 the multi-process tier (`scripts/cluster-verify-split.py`) CE-2516 lives in
  - HANDOFF_Coordinator_To_Behaviors_Drone_And_Malfunctions.md — the behaviors batch CE-2508 moves OUT of (NOTE_Coordinator_To_Behaviors_CE2508_Moved_To_Backend.md)
  - NOTE_Coordinator_To_Backend_Descriptor_Ordinals_Reserved.md — 256 … 263 are behaviors'; a new topic of yours is 264+
-->
# HANDOFF coordinator → backend: the drone on the split under load (CE-2516) + ATTI and wind in the flight model (CE-2508)

**Dispatched at:** `526babf6d2` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106).

🔒 **User, `2026-12-04`:** *"backend seem finished; if there is anything it can do from the drone and malfunction stuff, we can use it"*, then *"yes, i think behaviors hasn't touched CE-2508, write both"*.

⭐ Why you: CE-2516 sits in the split harness you maintain (BR-6′, CE-5050 were the same kind of race); CE-2508 is muscle-side motion physics and on the critical path to the drone's malfunctions (CE-2509 needs it AND behaviors' CE-2503→2505) — building it beside behaviors halves that path. The design is behaviors' and READY-TO-BUILD; this handoff adds none.

## The items — each DONE only when its scenarios pass (R-4277)

| # | item | ⭐ done when |
|---|---|---|
| **D-1** | **[CE-2516](../Blueprint_Issues_Tracker.md)** — on the brain / muscle split with every core busy, `dv-drone-fly` never links (12 / 16 rows, link lost at 2.5–2.9 s), base `089b497204` too; unloaded it passes 16 / 16. ⚠ Unknown: the PRODUCT (a start-order / first-sample race the load exposes) or the HARNESS (fixed press times against a starved sim). Step 0 per the row: both nodes' logs in a loaded run (`--logdir`), the station's `RemoteControl` and the drone's `DroneLink` over time (`--scan-at`) — ⭐ say which it is, with the evidence, before fixing | `cluster-verify-split.py dv-drone-fly` 16 / 16 under the row's load recipe (a busy loop per core) in 5 of 5 runs, and unloaded unchanged. If it is the product: a rail red before the fix. If it is the harness: the driver waits on the state it needs, never on wall time — and say which other `dv-*` / `mk-*` split runs used the same fixed-time pattern |
| **D-2** | **[CE-2508](../Blueprint_Issues_Tracker.md)** DT-0a — `RemoteControl.Stabilise` (POS / ATTI) · `ManualDrive.Flags` (Atti) · `RotorcraftModel` (`FDP/Toolkits/Fdp.Toolkits/Motion/RotorcraftModel.cs`): ATTI = the sticks ask a tilt, no position hold; wind from `WeatherField.WindAt`; applies `AirframeCondition` when present (thrust factor, yaw drift, extra wind) — ⚠ that component is behaviors' (CE-2509): if it does not exist yet, leave the seam named in drone §9.2 and say so, ⛔ do not build the component | the row's ①–④: POS holds within 1 m in a 6 m/s wind; ATTI drifts > 20 m in 30 s at 6 m/s; no weather ⇒ unchanged (`RotorcraftModelTests` green); 0 B per steady frame. Scenarios `dt-pos-wind`, `dt-atti-wind` pass in `scripts/scenario-regression.sh`; `dv-drone-*` / `dv-menu-and-modes*` stay green (T-1) |

**Order:** D-1 first (it makes every drone split run trustworthy, behaviors' included), then D-2.

## Decided — do not reopen

| | |
|---|---|
| ⛔ not yours | CE-2502, CE-2503 … CE-2507, CE-2509 / 2510, DT-1 … DT-5 (behaviors) |
| ⭐ the split rule | the muscle flies the drone; the brain decides (§26 / drone §13.10) — ATTI is a mode the brain's `RemoteControl` asks for, the muscle's model applies it |

## Rules that bind it

The parallel rule (rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`) · hot path 0 B · recorded components unmanaged · ids from your block; a new topic from **264** up · ⭐ **merge `behaviors` before each item** — you share `RemoteControl` / `DroneLink` with CE-2502; regenerate composition snapshots, never hand-merge · fold the as-built into drone §9.2 / §13.5.

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha; golden movement as a diff shape; the split runs with their row counts and run counts (loaded and unloaded); `RotorcraftModelTests` whole; every scenario above in the editor; the ids you allocated.
