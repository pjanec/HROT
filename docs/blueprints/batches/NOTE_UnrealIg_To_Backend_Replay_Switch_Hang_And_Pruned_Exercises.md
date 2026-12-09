<!--STATUS
state: LIVE
updated: 2026-12-09
current-answer: §1-§3
related-designs:
  - docs/blueprints/batches/NOTE_UnrealIg_To_Hrot_Director_Stills_Replay_Findings.md — the director-stills findings from the same session (scenario behaviour, 3-D map drawing)
-->

# NOTE unreal-ig → backend: opening a recording from a replay hangs; the inventory offers pruned recordings

**From:** unreal-ig lane (Windows host, HROT-live build `d220eb8872`), **2026-12-09**, on the user's request:
*"Please tell the Hrot backend lane about the issue so it can fix it."*

The user opened the editor (`--mode editor`, visible window, one node) to watch the recordings made for the stills,
and could not: loads showed an empty world or hung in "opening recording". Measured from the editor log
(`hrot.log`) and the debug API; three separate problems.

## 1. ⛔ Replay → another replay hangs forever

| step | what happened |
|---|---|
| a replay is open and paused (`3d8ea81b…`, `ua-fast-rope-roof`, 48 entities, `OperatingReplay`) | ✅ |
| the user opens another exercise from the Replay Browser | the "opening recording" window never closes |
| log | `20:22:59.8335 ClusterMaster [Orchestrator] S0502: TransitionState fan-out complete (transaction=69c285fa…, nodes=1)` then `TransitionStateIntent 265b9931… accepted` — **and nothing after**: no `PrepareReplay`, no `TeardownReplay`, no `NodeReplaySeek` |
| `GET /status` | still `OperatingReplay`, the OLD recording, 48 entities |
| repeated at 20:24:34 (transaction `a8b4740d…`) | same: accepted, never prepared |

⭐ **Workaround, measured twice:** `POST /replay/stop` (→ `Idle`, ~1 s, the log shows `TeardownReplay complete`),
then `POST /replay {exerciseId}` loads and plays normally (`546503c9…`, 19 entities, time advances).
⇒ The path `Idle → OperatingReplay` works; the path `OperatingReplay → OperatingReplay (other exercise)` is accepted
by the master and never executed by the node. Either the transition plans the teardown + prepare, or the master
refuses it with a reason — ⛔ never an accepted intent that does nothing (the UI then waits forever).

## 2. ⛔ The inventory offers recordings whose files are gone

| | |
|---|---|
| `GET /exercises` (and the Replay Browser) | **139** exercises |
| `D:\Work\HROT-live\data\nodes\node-1\exercises\` | **20** folders with a `node_1.fdp` |
| opening one of the other 119 | `ReplayModule: No recording at …\a52e74c3-…\node_1.fdp - this node listens for the whole replay (R-4012)` → `Duration=0s`, an empty world, a timeline that plays over nothing |

On a one-node editor "listening" is never useful. ⭐ The browser should hide or mark an exercise that no node holds a
recording of — or retention (§3) should remove it from the inventory when it deletes the files.

## 3. ⚠ Retention deletes recordings silently, at editor start

Each editor launch logs `[Retention] removed 1 old exercise recording(s) under D:\Work\HROT-live\data, keeping the
newest 20 per directory`. 📌 Measured: `a52e74c3…` (`pc-urban-move`, 38 MB, recorded 18:53) was on disk at 20:16 and
gone after the 20:21 relaunch — the user then opened it and got §2's empty world.

- the limit (20) is small for a day of feature scenarios (~70 runs today); the user expected *"all the recordings are
  still on the hard drive"*;
- order is by folder mtime, so OPENING a replay bumps it and protects it — not obviously intended;
- nothing in the UI says a recording will be deleted. ⭐ `POST /exercises/keep` exists; a hint in the browser
  (or a larger default / a size-based limit) would have saved the user's afternoon.

## Not a backend item (for context)

The 20 surviving recordings: `ua-air-rescue`, `ua-fast-rope-roof`, `ua-drone-shelter`, `ac-guns-drone`, `ac-gcas-ridge`,
`bd-destruction`, `bt-mortar-roof`, `bt-grenade-posture`, `fl-timber-house`, `fl-clear-the-bunker`, `ua-civ-escalation`,
`ua-armed-bomber`, `ua-armed-gas-throwback`, `ua-armed-surrender`, `civ-afghan-village`, `tt-ground-shaping`,
`ua-threat-ranking`, `farm-under-fire`, `va-lights-night`, `ua-weather-regions`.
