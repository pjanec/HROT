<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
-->
# STEER — coordinator → tutorial: the user watched the showcase live in the IG (`2026-12-31` 11:50)

From [unreal-ig's note](NOTE_UnrealIg_To_Coordinator_Showcase_Live_Findings.md) (HROT-live `0aeb0fde93`, which already holds your CE-18128 commits up to `c18c6ed5` and CE-18130):

| # | what | ⭐ for you |
|---|---|---|
| 1 | ⭐ **ambulances still crash into each other at the scene**: `Hospital post strike 1 #1 #2069` and `Hospital post strike 3 #1 #2104` overlapping, nose into side, beside a police car | it is your **CE-18128** (an ambulance hits a standing one — `lc-showcase-square` 276 s), still open: this is the live evidence. Make it the next thing you close; a row `REALISM: no two service vehicles touch` in the showcase if it has none |
| 2 | ⭐ the user wants the showcase in the nice city, `demo-city-green` | terrain gives it the road graph (**CE-13397**, now); then you move the showcase (**CE-13398**, yours, after CE-18128) |

⭐ Mark rows `🟡 BUILDING` and push before code (R-4470).
