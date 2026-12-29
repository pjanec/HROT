<!--STATUS
state: LIVE
updated: 2026-12-29 12:10
current-answer: the queue table — the hourly self-wake-up continues the FIRST row not ✅ whose dependencies are in
related-designs:
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Living_City_S3.md — the handoff (scope frozen at 9ca6704e17)
  - docs/designs/city-life/PLAN_Living_City.md — §7 the S3 defaults SD-1…SD-14 (decisions already made, R-4456)
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §3.1, §3.9, §11, §18–§20 (the owning design)
-->
# STATUS — behaviors' Living City S3

🔒 Handoff dispatched at `9ca6704e17`; started `64f6082a8c` (merged coordinator `f523d4c55f`, backend `a35c9849c4`).
⭐ Rules: commit + push after every row; merge `origin/coordinator` + `origin/backend` after every row, then restore the test projects run; a premise
that measures FALSE ⇒ `DECISIONS_Behaviors_Living_City.md` with a lean, skip the row (R-106); never wait on the user. Rows 1, 4, 5 wait on
backend's S3 rows 1–3 (CE-13308 gestures, CE-13309 G1, CE-13310 the shelter query) — design them meanwhile, build rows 2 and 3 first.

| # | row | needs | state |
|---|---|---|---|
| 2 | CE-13313 walking wounded (SD-5) | — | 🟡 BUILT `08692efc6e` (rails red-proved, Civilian 40/40 + parallel checks); ✅ its row in `ir-blast-civilians` passes (a wounded man walks to the CCS, 65.75 s) |
| 3 | CE-13314 the attack macros (LC-2, §3.9, SD-9) | ⚠ `RaiseRequest` (row 4's piece, M9 — no backend need: built FIRST) | 🟡 `RaiseRequest` BUILT `c0c1dc3a9b`; ✅ `incident-ram-then-blast` + `ir-ram-then-blast` 6/6 (findings CE-2625 / 2626 / 2627 → backend); ✅ `incident-bomb` + `incident-car-bomb` (`ir-bomb-macros` 6/6, a new `Detonate` act); ⏳ only the civilian-reaction rows, with row 1 · ✅ `ir-ram-then-blast` 7/7 with "the crowd hears the blast" (`8f54014a12`); every civilian there is hurt by the charge, so the drop / run-clear rows stay in `ir-blast-civilians`; the open realism question is CE-2632 |
| 1 | CE-13312 civilians after a blast (SD-1…SD-4) | backend CE-13308 (PanicRun), CE-13310 (shelter query) — both landed | ✅ BUILT `474a8a8e3d` — `ir-blast-civilians` 7/7; the live run found CE-2628 (a charge's burst silent, `1db0522ea9`), CE-2629 (Neutral crowd dropped the Neutral bomber's blast, `24166f60da`), contagion zeroing the fright's class, the drop fading fear below panic — all fixed; ⚠ stepped hash to 32 s differs — but 1 thread vs 1 thread differs too, right after the blast, and IDENTICALLY at the pre-change base ⇒ PRE-EXISTING, filed CE-2630 (→ backend); not caused by row 1 |
| 4 | CE-13315 the dispatch HQ (LC-1, SD-9…SD-12) | backend rows 1–3 ✅ | 🟡 **slice A BUILT** (`3bda631788`, §21.4): services macro, stations under the HQ, nearest station launches, the vehicle drives with beacon + siren — `ir-dispatch` 8/8 (`b4c2d2ca88`); ⚠ CE-2633 the last off-road stretch stalls (→ backend NOTE); ✅ **slice B BUILT** (`8dc74f2ccc`, §21.5): IncidentPicture + incident machine + scene commanders — `ir-command-handover` 7/7; ✅ **slice C BUILT** (§21.6): RVP + stands from EQS, `EmergencyRun` with staging and call-in — `ir-command-handover` 10/10, `ir-dispatch` 8/8; ⏳ the fire request, the Fire-station fallback; aero sends `ObjectiveSecure` (NOTE) |
| 5 | CE-13316 patrol (IR-26, SD-13) | backend CE-13309 (G1) | ⏳ |


⭐ `2026-12-29` — backend's two red smoke canaries (their NOTE) were behaviors': `ua-armed-gas-throwback` (CE-2631) and `ua-armed-celebration` (CE-2629 narrowed), both green at `bc92575439`. ✅ smoke **76 / 76** (+2 / 2 windowed) at `c7df0cdf6a`, ~60 min.
