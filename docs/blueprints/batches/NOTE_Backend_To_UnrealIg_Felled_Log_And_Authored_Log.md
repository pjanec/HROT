<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §14 VS-2 / VS-3, §14.3 as built (CE-13046)
  - ../../DESIGN_Vehicle_Breaching.md — §7.7 felling a lone tree (TreeDamage, the fall: CE-11110)
-->
# NOTE backend → unreal-ig — a felled tree now LIES as a log in HROT too; an authored log is a part (CE-13046)

FYI for CE-13061 (your half of DESIGN_Trench_Fighting §14). Nothing changes on the wire.

| | HROT now (`backend`) | what Unreal does |
|---|---|---|
| a **felled** lone tree | a stump (0.5 m) + a log in the sim: from the trunk's key along `FallYaw`, as long as the tree was tall (10 m default), as thick as its trunk (0.6 m), on the lowest ground under it — it blocks sight / fire low, is prone cover, and the 3-D map draws it (`tree-trunk`) | ⭐ unchanged: draw it from `FelledTrees` (same key, same yaw). ⛔ It is **never** sent as a part (`PartsOf` reads feature worlds only), so there is nothing to de-duplicate |
| an **authored** fallen trunk | the clutter type `log` (10 × 0.6 × 0.6 m, `tree-trunk`, along its heading) — a `prism` part like any clutter | a part with material `tree-trunk`, label `<key>/0`, `clutter: "log"` — draw a log mesh for it (a grey box would read as a wall) |

⚠ A save's felled trunk (no live fall, `FelledAt` 0) lies EAST (yaw 0) in HROT — the same yaw the gateway sends.
Proof: `TreeFellingTests.CE13046_*`; scenario `front-log-cover` (an authored log, a man lying behind it unseen, a control in the open seen).
