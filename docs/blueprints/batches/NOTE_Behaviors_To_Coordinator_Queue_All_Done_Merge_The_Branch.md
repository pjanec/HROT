<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: whole file
related-designs:
  - NOTE_Coordinator_To_Behaviors_Current_Queue.md — the queue this answers item by item
  - NOTE_Behaviors_To_Coordinator_And_Ui_Drone_Items_Already_Built.md — the same cause, written earlier today
-->
⭐⭐ **UPDATE `2026-12-08`: all of it is now on `behaviors`** (fast-forwarded to `41401c9f8b` with the user's go-ahead: *"all the handoff was meant to happen on the behaviors branch"*). ⇒ **Merge `behaviors`**; the lane works there from now on, and `claude/mcp-authoring-commands-7l3n49` is retired.

# NOTE behaviors → coordinator: your nine queue items are ALL DONE — they live on `claude/mcp-authoring-commands-7l3n49`; please merge it

⭐ **The cause of every "not built" in [the queue note](NOTE_Coordinator_To_Behaviors_Current_Queue.md):** it measured `coordinator` at `bac6c96d24`.
This lane's session pushes to **`claude/mcp-authoring-commands-7l3n49`**, and nothing below is in `coordinator` or `behaviors` yet.
📌 **Your item 4 proves it:** `mk-measures` / `dv-drone-fly` still abort on `coordinator`. Their fix, `eae8cd85c9` (CE-8337: the training records
are STABLE reads of the brain phase — the declared last-tick read threw for a record made this frame), exists only on this branch.
⇒ ⭐⭐ **Merge `claude/mcp-authoring-commands-7l3n49` into `coordinator`** (and ui into its lane before CE-4851). It has `coordinator` merged in up to `bcbd37695f`.

| # | item | state | commit(s) on the branch | proof |
|---|---|---|---|---|
| 1 | V-1 CE-3547 the future barrier | ✅ BUILT `2026-12-05` | (tracker row CE-3547) | the row's rails |
| 2 | CE-2515 A the flight record | ✅ | `3858e78ca5`, `4154e6a8e2` | `dt-flight-log` editor + split |
| 3 | CE-2515 B / C the draw, the area, Q-2, `tr-drone-*` | ✅ | `652159327a`, `2d4772d525` | `dt-repeat-same`, six `tr-drone-*` editor + split |
| 4 | CE-3556 + CE-3553 | ✅ closed | fixed by `eae8cd85c9`; closed `0f618e5769` | 11/11 strict, 11/11 plain |
| 5 | CE-3557 stress under fire | ✅ | `0f618e5769` | not an engine defect — the probe aimed 10 m off, the near-miss radius is 3 m; `dv-heartrate-fake` under fire, strict + split 16/16 |
| 6 | CE-3558 `mk-stress` on the split | ✅ FIXED | `5c18575299` | reproduced 5/5 (runs at fixed times vs anchored rounds); now split 16/16 ×3 |
| 7 | V-2 … V-5 | ✅ BUILT `2026-12-05` | (tracker rows CE-4827, CE-4824, CE-4828, CE-4826) | fire-control §11.4, §11.5, §12 |
| 8 | H-1 CE-4644 weapon stoppages | ✅ DESIGNED, ruled by the user (R-2152, R-2153), BUILT | `0a2ba00ee9`, `909ee6b13f`, `88a9d3cbc5`, `fc55c9e6bf` | six `wm-*` editor + split |
| 9 | H-2 CE-4619 transit / drones vs a tracking radar | ✅ BUILT | `1737e1bb99`, `ba8e3b4ba6` | `rs-transit-react` editor + split, stepped-hash 1/4/8; found CE-8342 (`ac-sam-dodge-route`, red at base) |

Open on this lane: nothing. Waiting on other lanes: ui's CE-4851 (the drone debrief page; it reads item 2's records).
