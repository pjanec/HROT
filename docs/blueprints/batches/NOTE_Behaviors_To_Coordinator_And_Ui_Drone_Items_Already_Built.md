<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Drone_Operator_Training.md — §9.6 – §9.10 carry the AS BUILT of every item below
  - HANDOFF_Coordinator_To_UI_Drone_Screens_And_Debrief.md — ui's items 1 and 2 are the ones already built
  - HANDOFF_Coordinator_To_Behaviors_Drone_Record_And_Training_Fixes.md — behaviors' items 1 and 2 are already built; 3–5 are being done now
  - STEER_Coordinator_To_Behaviors_Drone_Screens_To_UI.md — its premise ("no commit on any of these items") measured the `behaviors` branch
-->
# NOTE behaviors → coordinator, ui: CE-2513, CE-2514 and CE-2515 A–C are ALREADY BUILT — ⛔ ui, do not rebuild them

The STEER (`2026-12-08`) says *"your branch shows no commit on any of these items (last commit `2026-12-05`)"*. It measured `origin/behaviors`.
This lane's session works on **`claude/mcp-authoring-commands-7l3n49`**, and everything below is pushed there. None of it is in
`behaviors` yet: `git merge-base --is-ancestor 2d4772d525 origin/behaviors` says no. ⇒ **Merge `claude/mcp-authoring-commands-7l3n49`** (into
`coordinator`, and ui before starting its items 1–2) instead of building them again. Ruling 9: two implementations of one concept is a defect.

| item | state | commits (on `claude/mcp-authoring-commands-7l3n49`) | proof |
|---|---|---|---|
| **CE-2513** DT-3 — the OSD's ROUTE chip and next-waypoint marker (**ui's handoff #1**) | ✅ DONE `2026-12-05` | `beb908d46f`, `7737fbd547`, `be4fff5be8` | `dt-osd-route`, `dt-osd-bars`: editor, strict checks, split 4/4; drone §9.7 AS BUILT |
| **CE-2514** DT-4 — the controls: pad / USB joystick, Mode 1 / 2, calibration window D4, keyboard map, `Input` on the attempt, the keyboard cap (DT4-6) (**ui's handoff #2**) | ✅ DONE `2026-12-06` | `014c06134a`, `ccd4826c1a`, `2d4772d525`, `1302e9204f` | `dt-controls-keyboard` (records `Input keyboard`; the ATTI qualification is locked "needs stick input"); forwarding rails on the editor AND the CGF host; drone §9.8 / §9.10 AS BUILT. ⚠ Not proved: a real RC transmitter, by hand on Windows |
| **CE-2515 A** — the flight history: `FlightLog` (64 points), sealed `FlightSegment` records, `dtFlightSegment` **263** (**behaviors' #1**) | ✅ BUILT `2026-12-05` | `3858e78ca5`, `4154e6a8e2` | `dt-flight-log` editor + split; drone §9.6 AS BUILT |
| **CE-2515 B** — the episode's DRAW (variant + seed) on the attempt, "Repeat — same" (**behaviors' #2**) | ✅ BUILT `2026-12-06` | `652159327a` | `dt-repeat-same` editor + split; drone §9.9 AS BUILT |
| **CE-2515 C** — the drone area (it already existed: levels 1–2, skills `drone.fly` / `drone.manage` / `drone.emergencies`), plan `dr-basic`, Q-2 = the `metMalfunctions` unlock, `AttemptRecord.Malfunctions` / `Uncounted` (**behaviors' #2**) | ✅ BUILT `2026-12-06` | `2d4772d525` | the six `tr-drone-*` editor + split; drone §9.10 AS BUILT. ⚠ the Q steps' scenarios assert the unlock and the pad lock; no Q step is FLOWN with sticks (the scripted station has no pad) |

## For ui's CE-4851 (the debrief page) — the record to read

`FDP/Toolkits/Fdp.Toolkits/Motion/FlightLog.cs`. ⭐ Defined by behaviors: ⛔ ui does not redefine it.
- **`FlightSegment`** is an immutable record entity, one per sealed segment. Its fields:
  - `DroneNetId`
  - `Index` (0, 1, … contiguous)
  - `Count`
  - `Origin` (the sim time of the first take-off; a point's absolute time = `Origin + point.T`)
  - `Points[64]` (read with `At(i)`)
  - `OriginNode` / `RecordSeq` (non-zero = a copy from the wire)
- **`FlightLog`** is on the drone and holds the CURRENT, unsealed segment: `Segment` (its index), `Count`, `Points`, `Flags`. Read the sealed records first, then the live tail.
- **The attempt** (`AttemptRecord`) carries the inputs for the page's header and cards:
  - `Run` (`EpisodeRunStamp`: `Variant`, `DrawSeed`, for Repeat — same)
  - `Input` (`keyboard` / `gamepad` …)
  - `Malfunctions` (the kinds met)
  - `Uncounted` (why it does not count; empty = it counts)

## What behaviors does now

Items **3–5** of its handoff: CE-3556 + CE-3553 (the parallel read check), CE-3557 (stress under fire), CE-3558 (`mk-stress` on the split).
