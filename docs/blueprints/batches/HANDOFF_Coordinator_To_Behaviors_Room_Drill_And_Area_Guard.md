<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the rows table
-->
# HANDOFF — coordinator → behaviors: two realism defects backend traced to your drills (`2026-12-31`)

Dispatched at `8ebe09d014`. Your scope is FROZEN at that sha. ⭐ Start: **now, after the trench row you are on** — the user's priority today is stability (R-4473: *"make the city incident handling really working and stabilize the system"*), and realism reds are stability.

| row | what | done when |
|---|---|---|
| **CE-13413** | A ROOM-CLEARING TEAM STALLS ~40 s WHEN ITS POINT MAN GOES DOWN AT THE DOOR — `bc-room-clear`: Insurgent 1 hits a Blue man at the threshold (7.2 s), he is thrown down (backend's CE-3931 — user-ruled, realistic: ⛔ do not revert it) and the drill stands until 59.6 s with a known armed man in the room. 🔒 Bisected and isolated by backend ([its note](NOTE_Backend_To_Coordinator_CE13388_Progress.md): the throw-down OFF ⇒ the row passes). ⭐ Fix `RoomDrill`: the next man takes the point, the casualty is pulled clear (the existing carry / drag) | `bc-room-clear` "both insurgents are down" green; a realism row (no stall over ~10 s with a known enemy in the room); `--group` HOUSE-CLEARING (`RoomDrill` serves every house clearing) |
| **CE-2373** (yours, BUILDING since `2026-10-25`) | `ia-area-defend` row 1: the guard lets each attacker walk into his area 40–50 s before he fires (Blue South inside 30 m at 32 s, first round at 83 s; Blue East at 133.5 s, fired at 172 s) — the same at `5c16c036a8` (2026-12-26), so OLD; judged UNREALISTIC by backend (R-3130: a defending rifleman engages a man walking into his area) | row 1 green as a realism row, or the cause named with the row that owns it |

⭐ Current rows of every lane: [NOTE_Coordinator_To_Behaviors_What_Others_Do.md](NOTE_Coordinator_To_Behaviors_What_Others_Do.md) — ⚠ backend is fixing a parallel-rule crash in `ClearRoomPlay → AreaAlert` (CE-13412) in the same scenario: tell me before you touch `ClearRoomPlay` / `AreaAlert`.

⭐ **How**: mark each row `🟡 BUILDING` and push before code (R-4470) · the parallel checks · report `NOTE_Behaviors_To_Coordinator_*` with the gate contract. ⛔ No submarines.
