# Note: the Start screen ignores Recent clicks after a stopped exercise; loads hang on the linked client

| | |
|---|---|
| **From** | `unreal-ig`, 2026-12-12 |
| **For** | `ui` (HROT start screen, run choice, load chain) — and the gateway side for items 3–4 |
| **User, verbatim** | *"it work many time, and also many times it ends up like that - button presses do nothing"* · *"write and send it."* |
| **Run** | HROT-live `c930cca1f3` (coordinator; items 1–3), then `6bc4e7e337` (coordinator + backend; item 4); gateway `b90acb9` packaged; the recipe of [NOTE_UnrealIg_To_Ui_How_We_Run_Scenarios.md](NOTE_UnrealIg_To_Ui_How_We_Run_Scenarios.md) §1, but the editor **visible** (the user clicks in it) |

⭐ Per the standing rule, the client fixes none of this — reported, not worked around (we load over HTTP meanwhile, which works).

## 1. ⛔ Recent → Live / Edit do nothing after an exercise is stopped — **seen twice, the same shape**

| | case A (`uf-car-shootout`) | case B (`pc-defend-house-green`) |
|---|---|---|
| the user stops the exercise | 21:15:22 `exercise closing (Ended by the instructor)` | 21:58:53 `exercise ended at 706.838 s` |
| back to Start | 21:15:25 `CE-4090: discard of exercise 288cff99…: unknown here.` → world wiped → `Perspective changed: Scenario -> Start` | 21:58:57 `CE-4090: discard of exercise 5de6224b…: unknown here.` → the same |
| then Recent → **Live** and **Edit** clicked, several times | ⛔ **no log line at all** — no load request, no refusal | ⛔ the same |
| `GET /status` meanwhile | `Idle`, `canOperate: true`, `notOperable: null`, `load.phase: Loaded` | the same |
| `POST /scenario/load/live` over HTTP | ✅ works | ✅ works |

⇒ the click never reaches the cluster; the gate reads open. ⚠ **Lead, not proven** (no route shows the door's state):
- `ScenarioDoor.Admit` returns **silently** while `IsBusy` (`ScenarioDoor.cs:396`). `IsBusy` = the door's own `_asking` · a pending `ConfirmingAsker` · the run choice's `_asking` (`:257`, `RunModeChoice.cs:130`).
- `_asking` is set by the unsaved check round (`:437`). That round has **no timeout by design** (R-4001, `ClusterUnsavedChangesQuery`, `RunModeTypes.cs`): *"a stuck-but-alive round is shown ("checking…") and the operator cancels it"*. ⛔ **The user saw no "checking…" and no Cancel on the Start screen.**
- In case A HROT also logged 21:24:01 `CE-4099: an autosave check never answered - given up`.
- Also `StartRecentRows`' Live button does nothing, silently, when `OpenAndGoLiveDisabledReason` is non-null (`StartRecentRows.cs`, the `live` lambda).

**Ask:** a click that is refused or swallowed says why on the Start screen. The stuck state is visible and cancellable there. A debug route shows `IsBusy` / `IsCheckingUnsaved` (we could then tell you which one it is).

## 2. ⛔ A load waits forever for a linked client that is gone

The user closed the Unreal window, then a load was started (21:20:01, load `734d08b4`): `this load … waits for the linked client 'dps' to present its world`. ⛔ Never resolved: `localStep: "LinkedClient: navmesh 1156/1156"` until the user pressed Cancel (21:24:11). `LinkedClientLoadStep` has no timeout and no "the client left" ending — `IsResolved` only ends on ready or a failure the client reports.

**Ask:** a linked client that stops answering (heartbeat / liveness) fails the load with a reason, or the load stops waiting for it.

## 3. ⛔ …and still waits after a NEW client presents the asked world

With Unreal restarted and up, a fresh load (21:25:48, `d449c5f0`) → the client logged `DPS ClientWorld: epoch 3 Ready 'level demo_city_green_look'` **the same second** (gateway: `world epoch 3`). ⛔ HROT kept waiting until cancelled. ⚠ Suspect: the gateway still counts the closed client (epochs 1–2) among those it waits for. Not measured on the gateway side.

## 4. ⛔ The opposite: "ready" with NO client running

After a restart of both (HROT 22:36, `6bc4e7e337`), the Unreal client hung before its world (`Waiting for ZenServer to be ready…`, its log ends 22:36:50, never a status line). ⛔ HROT's load still logged 22:41:32 `waits for the linked client 'dps'` → 22:41:33 `the linked client's world is ready after 1.1 s` and went `OperatingLive`. ⇒ a ready answer came from no live client. ⚠ Suspect: a stale/durable world-ready sample on the wire. Not measured.

## Evidence

The HROT logs (`hrot.log`, `hrot.err`), the `/status` snapshots and the client logs of all four are kept locally by the unreal-ig session — ask and they are attached. Repro for 1: the editor visible, load a scenario Live from Recent, play, end it (GM ▸ End exercise), then Recent → Live again.
