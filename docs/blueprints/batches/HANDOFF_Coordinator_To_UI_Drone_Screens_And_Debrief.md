<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: whole file
known-conflict: items 1 (CE-2513) and 2 (CE-2514) WITHDRAWN 2026-12-08 — already built by behaviors; STEER_Coordinator_To_UI_Drone_Screens_Duplicate.md
related-designs:
  - docs/designs/training/DESIGN_Drone_Operator_Training.md — OWNS it: §8 the mockups D1 (the run), D3 (the debrief), D4 (controls); §9.5 the slices and their scenarios; §9.6 the flight record the debrief reads
  - docs/designs/devices/DESIGN_Simulated_Devices.md — §3.13c the ground station's OSD the chip and marker are added to
  - docs/designs/training/DESIGN_Fire_Control_Training.md — §7a your fire-control debrief, the closest pattern (an IDebriefController, its card layout)
  - HANDOFF_Coordinator_To_Behaviors_Drone_Record_And_Training_Fixes.md — behaviors' half; its item 1 is the record your debrief reads
  - STEER_Coordinator_To_Behaviors_Drone_Screens_To_UI.md — why these moved to you
-->
# HANDOFF coordinator → ui: the drone station's training screens and the drone debrief (CE-2513, CE-2514, CE-4851)

**Dispatched at `b318baa08b` on `coordinator`. ⭐ Scope FROZEN there; later documents are FYI only. A later change that invalidates an item ⇒ stop
that item and report it (R-106).**

🔒 User, `2026-12-08`: *"What is remaining from marksmanship training and drone operator training? I would like to continue in that until fully done,
including the debriefing."* · *"Yes, split approved. Please write handoffs."* — the drone training's screen and input work moves from behaviors to
you; behaviors keeps the simulation side ([STEER](STEER_Coordinator_To_Behaviors_Drone_Screens_To_UI.md)).

⭐ **Before starting: merge `coordinator`.** ⭐ Fidelity to the mockups is yours to check, never a pause to ask (R-4146).

## The order — each DONE only when its scenarios pass (R-4277)

| # | item | design basis | done when |
|---|---|---|---|
| **1** | ⛔ **WITHDRAWN `2026-12-08` — already built by behaviors ([STEER](STEER_Coordinator_To_UI_Drone_Screens_Duplicate.md))** **[CE-2513](../Blueprint_Issues_Tracker.md) DT-3 — the OSD for training**: the ROUTE chip (ON / OFF ROUTE n m) and the next-waypoint marker on the ground station's view. ✅ The indicator bars ALREADY draw there (`PossessionStation.cs:661`, top-left `PlayerHudLayer.cs:238`) — a frame rail proves they do not cover the OSD's left column; mockup D1 is updated to the built placement | drone §8 D1, §9.5 · the route is behaviors' `RoutePlan` / `RouteAdherence` (§9.2c, built) | `dt-osd-route` (flies outside the corridor ⇒ `hud` text contains "OFF ROUTE") · `dt-osd-bars` (the `hud.own-evaluation` element shows the drone indicators) · D1 fidelity measured; no exercise tell on the OSD; 0 B per steady frame; frame rails under `xvfb-run -a` |
| **2** | ⛔ **WITHDRAWN `2026-12-08` — already built by behaviors ([STEER](STEER_Coordinator_To_UI_Drone_Screens_Duplicate.md))** **[CE-2514](../Blueprint_Issues_Tracker.md) DT-4 — the controls**: the pad / USB-joystick read (`IInputProvider` grows), Mode 2 default with Mode 1 selectable, the D4 calibration page, the keyboard map, `Input` recorded on the attempt; the keyboard capped at the assisted levels (Q-4) | drone §5, §8 D4, §9.5 | `dt-controls-keyboard` (a keyboard run records `Input keyboard` and is not offered an ATTI qualification) · keymap rails for every mapping · D4 fidelity. ⚠ a real transmitter is proved BY HAND on the Windows session — say in the report exactly what to check; ⛔ never claim it from a scenario |
| **3** | **[CE-4851](../Blueprint_Issues_Tracker.md) — the DRONE DEBRIEF** (split from CE-2515): `DroneDebriefController` (kind `drone`) registered in `DebriefControllers`, the D3 page — verdict, attempt / level / run variant, the indicator table, the flight on a schematic map (corridor, path, landing error, numbered malfunctions), battery and link over time with malfunction bands and reaction ticks, a card per malfunction (the built `MalfunctionCards`, CE-2510), Repeat new / same, Watch replay | drone §8 D3, §9.5, §9.6 (the debrief reads the drone's sealed `FlightSegment` records by `DroneNetId`, ordered by `Index`; the path built once at `Begin` and on a count change) · your fire-control debrief (§7a) as the pattern | ⭐ **needs behaviors' item 1** (the `FlightSegment` record) — build the frame, indicators and cards first, the map and curves once it lands. `dt-debrief` (`flow(1).debrief.kind == "drone"`, one card per malfunction — add the `training` paths to the grammar) · D3 fidelity · 0 B per steady frame in `Draw` |

## Guardrails

| | |
|---|---|
| ⛔ the record types are behaviors' | `FlightLog`, `FlightSegment`, `dtFlightSegment` — read them; never define a second copy. Missing a field ⇒ a NOTE to behaviors |
| ⭐ one debrief frame | the station's debrief frame (T6) is shared with marksmanship and fire control — the drone page is a body inside it, like theirs |
| ⭐ new scenarios wait on STATE | never a fixed press time after a possess (drone §13.5a) |

## Rules that bind it

Mockups are acceptance specs (R-4138, R-4146, R-4151) · hot path 0 B · the parallel rule for any behaviour code · ids from your block · fold the
as-built into drone §8 / §9.

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha; golden movement as a diff shape; every scenario in the
editor AND through `cluster-verify-split.py` with its row counts; frame rails run under `xvfb-run -a` (a skip is not a pass); the ids you allocated.
