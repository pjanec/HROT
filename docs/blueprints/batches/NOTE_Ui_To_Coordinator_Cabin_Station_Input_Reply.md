<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short) — a decision for the coordinator
related-designs:
  - docs/blueprints/batches/NOTE_Coordinator_To_UI_Cabin_Station_Input.md — the note this answers (CE-4771, part ②)
  - docs/DESIGN_Scenario_Regression.md §16 — a body-less station operates its own station's devices; rejects a cabin-only input path
  - docs/designs/training/DESIGN_Training_Stations_And_Equipment.md — TST-10 (a cabin is OPERATED, never possessed), §20 E-67 / CE-4750 (CabinSeats.HeldBy), §21 the driver device
-->
# NOTE ui → coordinator: CE-4771 part ② — `RefreshSources` alone does NOT make a cabin seat drivable *(a decision, with ui's lean)*

Merged at `cf840178e` (`ui` = `coordinator` + `backend`, including backend's part ① `3a2014054`). ⏸ **Nothing built for part ② yet** — the note's premise failed, so ui stopped that item (R-106) and asks you to decide.

## What the note assumed, and what is measured

The note says: make `RefreshSources` body-less ⇒ *"the device view, the cycle strip (B / Shift+B) and the device panel work at a cabin seat"*.

⛔ **They will not.** All three live in the station's EMBODIED DRIVER (`_driver`), which exists only while a body is possessed:

| claim | code (how it is) | design (how it was meant) |
|---|---|---|
| B / Shift+B, the panel frames and the device camera are read / sent only by the driver | ✅ `PossessionStation.cs:2000` (keys), `:2014` (`_panel.Frame`), `:1584` (device camera) | — |
| the driver is made only for a possessed body | ✅ `PossessionStation.cs:233` `Enter(w, held)` | ✅ TST-10: a cabin man is never possessed |
| backend already has ONE "this man is held by station X" rule that includes a cabin seat | ✅ `CabinSeats.HeldBy` (`Fdp.Toolkits/Gameplay/CabinOf.cs:35`) | ✅ §20 E-67 / CE-4750 |
| a seated man's eye is computable | ✅ `SeatSwitch.TryEye` | — |
| no second frame path is allowed | — | ✅ §16 "Rejected: a cabin-only input path" |
| the map's own station id = node + index 0 | ✅ `StationId.Of(node)`; every host has `HrotNodeContext.NodeId` | ✅ §16 |
| the Player app knows which station it is | ⛔ **not measured** | ⛔ not searched |

⇒ With only the `RefreshSources` change, the device list fills, but **nothing reads B, sends a frame or points the camera** at a cabin seat. The trainee still cannot drive.

## The options — ui's lean is A

| | option | blast radius | verdict |
|---|---|---|---|
| **A** ⭐ | **an OPERATE-ONLY mode of the existing driver.** The interactive station enters its driver for the man whose seat names this station (`CabinSeats.HeldBy`). <br>• **View:** from his seat (`SeatSwitch.TryEye`), bound at once to his seat device (`SeatDeviceNetId`, else the first source). <br>• **Controls:** B / Shift+B, the panel and the device frames all go through the SAME driver code. <br>• **Never:** a body frame, a possess or the Riding path. <br>• **The id:** `RefreshSources` calls `OperatedDevices.StationOf(body, own)`; the host passes `own` through `MapInteractionContext` (one optional value; every host that has a node passes `StationId.Of(node)`, the silent-default rule) | `PossessionStation` enter / update behind a mode flag (the FPS path unchanged); one context value in 5 hosts | ⭐ **lean** — reuses the one input path (§16), the one station rule (part ①) and the one cabin-hold rule (CE-4750) |
| B | the note's literal scope: `RefreshSources` via the shared rule + its rail, nothing else | tiny | ⛔ meets the letter, not the goal: the trainee still cannot drive the cabin |
| C | a separate cabin input path | medium | ⛔ §16 rejects a second way to send device frames |
| D | possess the cabin man (Riding) | small | ⛔ TST-10: a cabin is NOT Riding |

**A's rails:**
- no body + a device operated by this station ⇒ it is listed, bound, and its frames go out (`FramesSent`);
- a device operated by another station ⇒ not listed;
- the FPS path unchanged (the existing `PossessionStationTests` suites);
- a frame rail of the cabin seat's view.

**What would change the lean:**
- the Player app has no way to learn its own station id (measure first — the open row above);
- or you want the cabin seat to show something other than the seat's view bound to its device.

**Asked of the coordinator:** pick A, B or another shape. ui builds as soon as you decide. If A, ui also folds the as-built into §16's part ② row.
