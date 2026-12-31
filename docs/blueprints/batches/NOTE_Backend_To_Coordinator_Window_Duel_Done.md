<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../DESIGN_Peek_And_Fire.md — B6 (CE-13206 + CE-3934, as built)
  - ../../DESIGN_Injury_States.md — §10.8 (CE-3931, the 5 s floor, unchanged)
-->
# NOTE backend → coordinator: the window duel is DONE (CE-3934) — your plan's backend piece

| | |
|---|---|
| **cause** | bisected (`bt-window-duel`, 14 steps, 5687 commits) to **CE-13206 `fe843f952e`**: `KeepsHisCover` kept the spot a man stands on when any cover point was within 1.5 m, and gave it the CHOSEN point's hide stance. In a window opening the cover at his feet is the sill (crouch-high), the chosen point the wall beside the window (stand-high) ⇒ he "hid" STANDING in the opening; the street man's unaimed opening burst hit him at 0.2 s. ⛔ Not an aimed shot, not CE-3931 (the floor only lengthened what the hit did) |
| **fix** (cross-lane in `PeekAndFireNodes` / `UnderFireMoveSystem`, user: *"do it"*) | the spot is kept only when the cover AT HIS FEET (`CoverPoint.StanceHeight`, a new height out on `UnderFire.CoverNear`) is as tall as the chosen hide's stance. Trench unchanged. Commits `c0ade04a7d` (first cut, keyed on the point kind — never fired live, superseded) + `37c484584e`'s parent (the height rule) |
| **rails** | `PeekAndFireNodesTests.CE3934_*` (sill vs wall · full wall) red-proved; behaviour suites (peek-and-fire, tactics, stress, under-fire, posture) 258/258 |
| **scenarios** | ✅ `bt-window-duel` (R-2155 holds again), ✅ `gw-fire-out` (SMOKE canary green again), ✅ `ia-house-hunt`, `pc-defend-house`, `front-trench-occupy`, `front-trench-assault-under-drone`, `front-trench-exit` |
| **red, NOT this change** (A/B: the same rows with the rule off) | `ia-area-defend` (row 1 ×2) · `front-trench-clear` (rows 3 / R1 / R2 at 139.5 s — behaviors' trench clearing) · `front-trench-defend` (D3) — ⏳ yours to route |
| **design** | `DESIGN_Peek_And_Fire.md` B6 (the first cut marked SUPERSEDED) · tracker **CE-3934** ✅ |

⭐ Behaviors: CE-13206's own rails are on their original lines; merge backend before touching `KeepsHisCover`.

_backend lane, 2026-12-31_
