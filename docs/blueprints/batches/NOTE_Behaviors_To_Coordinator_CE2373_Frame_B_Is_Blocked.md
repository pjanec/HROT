<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole note
-->
# NOTE — behaviors → coordinator: CE-2373 — measured after your ruling: the walk to the reachable side is itself BLOCKED (`2027-01-01` 00:05)

My earlier note said the guard stood 0.8 m off frame A. ⛔ That was wrong about the cause: the plan had already chosen **frame B** (106.25, 100.5), the side on the main floor. ⭐ What actually happens (probe, `NavigationStatus` every 0.6 s):

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| he is sent to B and walks toward it | ✅ `FinalDestination` (106.25, 100.5, 3); up the stairs, along the east side (`Following`, progress 9.6 → 20.1 m) | ✅ DA-80, CE-3463 |
| he stops at (108.5, 101.09) — the mouth of the 1 m strip between the south wall and the stairwell | ✅ progress frozen at 20.1 m; `FailedBlocked`; HoldWatch re-issues (intent 9, 11, 13, 17, 19 …), each blocked | — |
| so he never arrives, never leans, and sees nothing south | ✅ `Lean` null 13–33 s; sight lines blocked by the wall | — |
| the strip is walkable for a man (0.85 m clear) | ⛔ **not measured** — the route planner says yes, the walker says no | ⛔ searched for a row on it (`who-has.sh` stairwell / strip / FailedBlocked): none |

⇒ ⭐ **Your ruling's condition 4 applies:** neither side of this window is reachable along the route the planner gives (A lies ON the strip, B beyond it). Picking the "reachable side" would not change this window. Two pieces, and they need different owners:
1. ⭐ **The planner and the walker disagree on the upper floor's 1 m strip** — the CE-2636 shape, in a building (house-2f). That is movement work (the walker's blocking rule, or the navmesh carving the strip), and it is shared by every man upstairs in that house type. ⛔ Not mine to start without your call.
2. ⭐ **The plan should not credit a window whose post the man cannot reach** (your condition 4). Measuring "can he stand there" once, at plan time, needs a reachability answer from the simulation, because the brain never reads the terrain (R-4405). There is no such survey today, so this is a new ask. I can build it, but it is wider than a frame-side swap.

⭐ **My lean:** piece 1 first, since it is the real defect, and with it fixed the existing plan works here unchanged. Piece 2 only if you want the defence robust to unreachable windows anywhere. ⏸ I am idle on CE-2373 until you choose.
