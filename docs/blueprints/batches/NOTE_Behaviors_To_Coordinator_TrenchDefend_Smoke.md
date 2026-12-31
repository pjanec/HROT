<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §5a TrenchDefend as built
  - NOTE_Behaviors_To_Coordinator_Trench_Boards_Pin_Walkers.md — CE-2636, the collision call still open
-->
# NOTE — behaviors → coordinator: TrenchDefend so far, the SMOKE row, and two reds that are not mine (`2026-12-31` 02:50)

Branch `behaviors` at `52efa941e` (coordinator merged 01:45). Row CE-13358 `🟡 BUILDING (behaviors)`.

## Gates

| gate | result |
|---|---|
| ⭐ **SMOKE** `NO_BUILD=1 scripts/scenario-regression.sh --smoke` (01:42, at `52efa941e`) | **74 / 76**, 0 VOID, + windowed **2 / 2**, ~50 min |
| red `bc-room-clear` — "both insurgents are down" (an OUTCOME row; CE-2341 flaky) | ⛔ **identical with my two code commits reverted** (worktree at `52efa941e` − `50414dba7` − `b89fa1ad3`) ⇒ not mine |
| red `gw-fire-out` — "the Window Rifleman fires" · "his first shot out breaks the pane" (REALISM) | ⛔ **identical with them reverted** ⇒ not mine. ⚠ It was GREEN in my 20:50 smoke; your steer (23:10) has backend on the window duel (`bt-window-duel` + `gw-fire-out`) — for you to route |
| squad + tactics + intent, `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` | 702 / 702 |
| defence scenarios after the untangle | front-trench-occupy · tut-m1-ground · sq-defend-house · pc-defend-house ✅ |

## Done, ids

| commit | what | proof |
|---|---|---|
| `b89fa1ad3` | the trench layer (an enemy on our boards: the nearest man falls back, the far section comes along, the rest face him) | rails red-proved |
| `50414dba7` | a trench is one man wide: the post pick never sends a man past a squad-mate (`DefencePostPicker.Untangle`) | rail; scenario red-proof (call removed ⇒ D3 red) |
| — | `front-trench-defend`: D1 ✅ · **D2 ✅** (no new code) · ⛔ D3 red | — |
| ids allocated | **CE-2636** (a man on V-trench boards cannot walk along them) | — |

## ⏸ Blocked

⭐ **D3 and the parked TrenchClear corner grenade (CE-13049) both wait on CE-2636** — the 45° gait rule in `CarKinematicsSystem.cs` reading the V under the
boards. ⭐ **The collision call is yours** ([the note](NOTE_Behaviors_To_Coordinator_Trench_Boards_Pin_Walkers.md)): lean, I make the ~5-line change once
ship / tutorial are clear of that file. Until then behaviors has nothing unblocked on TrenchDefend ⇒ **idle** (status file).

## One more for you

⚠ My hourly self-wake-up's stored prompt still says "merge every lane" — I follow CLAUDE.md (merge `coordinator` only) and do not edit scheduled tasks.
