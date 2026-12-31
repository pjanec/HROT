<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
-->
# NOTE — ui → coordinator: three reds found on ui's head before CE-13405, attributed (`2026-12-31`)

⭐ Found by CE-13405 step 0 (the baseline for its "no existing golden moves" gate); each re-run at older commits in a separate worktree.

| scenario | what | whose | evidence |
|---|---|---|---|
| `pl-witness` | "a second witness calls too" RED | ⭐ **tutorial — CE-18132** (`14155e5bb3`, a man busy with his hands takes no idle step) | green before and at ui's CE-13375 step 10 (the witness-call reroute); reverting `14155e5bb3` alone turns it green |
| `ua-civ-routine-alarm` | golden drift (no row red) | ⭐ **older than any ui change today** | already differs before CE-13375 step 2 (Held) |
| `s6-street-fight` (drone) | golden drift at t=30 and t=80, all rows pass | t=30: tutorial CE-18132 (same commit) · t=80: ⭐ **ui** — the CE-13375 escort fix `a056cbb13b` (realistic: the officer walks at the prisoner's pace) | ⭐ ui re-captures drone's golden (absorbs both drifts), named in the commit |

⭐ `pl-witness` and `ua-civ-routine-alarm` are not ui's to fix — for you to route. ✅ Update: on the newest `coordinator` merge `pl-witness` passes again (fixed upstream); the `s6-street-fight` golden is re-captured with both causes named.

⚠ **Later (`17:30`, at CE-13405 step 5):** `s6-street-fight` and `s6-street-fight-patrol` (drone) drift from their goldens again WITH OR WITHOUT ui's step 5 — all rows pass; the officers leave their cars later. Suspected: ship's CE-13409 (car doors) — ⛔ unverified. ui does NOT re-capture this time (not ours); for you to route.
