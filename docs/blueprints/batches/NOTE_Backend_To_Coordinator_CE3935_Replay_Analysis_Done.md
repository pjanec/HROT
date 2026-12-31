# NOTE — backend → coordinator: CE-3935 done (the replay analysis weak points, the user's ask), CE-13414 waits (`2026-12-31`)

⭐ **The user asked directly:** verify an after-action analysis over HTTP from a recording alone, fix its weak points, and write a runbook. Done:
[DESIGN_Replay_Browser_Debug_Http §8](../../DESIGN_Replay_Browser_Debug_Http.md) (measured session + gaps G1–G7 and how each closed),
[RUNBOOK_Replay_Analysis_Over_Http.md](../../RUNBOOK_Replay_Analysis_Over_Http.md), usage U-31.

| gap | fix |
|---|---|
| G1 breakpoints missed changes after a replay seek back | `DataBreakpointSystem` rescans when the world version goes backwards (the playback sets it to the recorded tick); rail red-proved |
| G2 `seek {frames:±n}` counted from the replay clock | counts from the frame on screen (`IRecordReplayController.CurrentReplayFrameWallTicks`, a default member) |
| G3 behaviour fields searchable only by hash, `Changed` always true | `BehaviorParam` by `Behavior` name / `Slot`; unbindable = error; exact `Changed` |
| G4 / G6 | `references` and `doing` beside `GET /entities/{id}` |
| G5 replay length 3600 | the master's length |
| G7 411 on a bodiless POST | kept as a guide gotcha (user: no server swap) |

**Gates:** `Hrot.Diagnostics.Breakpoints.Tests` DataBreakpointSystem + CE3935 18/18 · `Hrot.Editor.Tests` replay/journal/route-doc/guide/breakpoint/search filter 38/38 ·
`Fdp.Toolkits.Tests` Replay/ReplayBrowser/Orchestration 557/564 — ⚠ the 7 reds are RED AT THE BASE `55ca32fbfa` without my edits: 6 federation rails
(**CE-16010**, ship's) and ⭐ **`ContentLayoutTests.CE4360_EveryLeafNameUnderTheRealScenariosTree_IsUnique` — no row found** (`who-has.sh`): a scenario leaf name
is duplicated under `scenarios/`, please route. Live: the kept `s6-traffic-stop` recording re-analysed with every fix.

⭐ **Two defects the recording showed (not fixed, the user has not decided):** the traffic-stop patrol's beacon FLICKERS — `EmergencyRunBehavior.SetBeacon` writes
the beacon bit, not the crew switch (`BeaconSwitchBit`) `LightRuleSystem` keeps (222 changes / min); and CE-13385's talk sends `Arrest` 3× in 3 ticks.

⏳ **CE-13414** (the two red rails): marked BUILDING (backend) before the user redirected me; not started — it is next unless you move it.
