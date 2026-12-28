<!--STATUS
state: LIVE
updated: 2026-12-28 night
current-answer: the queue table — the hourly self-wake-up continues the FIRST row not ✅
related-designs:
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Backend_Living_City_S1.md — the handoff (scope frozen at b5ef2a9fdd)
  - docs/designs/city-life/PLAN_Living_City.md — §6 the defaults D-1…D-25 (decisions already made)
-->
# STATUS — behaviors builds Living City S0 + S1 (backend's handoff), overnight

🔒 User `2026-12-28`: *"merge coordinator. take the living city handoff. work autonomously overnight. use warm sonnet for well defined task as claude.md specifies"*.
Started `fb26486e14`. ⭐ Rules: commit + push after every row; merge `origin/coordinator` (+ terrain for `living-town`) after every row, then restore the
test projects you run; a premise that measures FALSE ⇒ `DECISIONS_Behaviors_Living_City.md` with a lean, skip the row (R-106); never wait on the user.
⭐ One standing Sonnet worker for well-specified rows (CLAUDE.md "SONNET DELEGATION"); Opus keeps the risk / judgment rows. One build at a time.

| # | row | state |
|---|---|---|
| 1 | CE-13291 door kinds | ✅ parse + warn + export (`dd1cd94d6f`) · ⏳ editor drawing D-10 (worker, in progress) · ⏳ `lc-door-kinds` (needs `living-town`) |
| 2 | CE-13293 vehicle ramps | ✅ schema + validation (`dd1cd94d6f`) · ⏳ D-12 measure + bake rail · ⏳ `lc-carpark-ramp` |
| 3 | CE-13292 vehicles through an open Garage door (RISK, Opus) | ✅ path + N2 change + reach (`e13789873b`) · ⏳ `lc-garage-drive` (needs `living-town`) |
| 4 | CE-13290 S0 grammar | ✅ designed (Scenario_Regression §25) · ⏳ build (worker, after D-10) — the `edge` cue after row 9 |
| 5 | CE-13294 station types | ✅ designed (Urban Incident §19.1; ids 660–663) · ⏳ build |
| 6 | CE-13295 stock launch / recovery | ⏳ |
| 7 | CE-13296 new types | ✅ designed (§19.1; ids 176–177, 427–429) · ⏳ build |
| 8 | CE-13297 beacon + siren (wire) | ⏳ |
| 9 | CE-13298 closed-road set | ⏳ |
| 10 | CE-13299 roof landing | ⏳ |
| 11 | CE-13300 population area | ⏳ |
| 12 | CE-13301 `--macro` tier | ✅ `8783d57a10` (worker) — ⚠ a macro used only in checks.json (`course`) is not selected (noted in the design) |
| — | the smoke run for CE-2620 (stopped to free the machine; `scripts/smoke-run.sh` resumes into `artifacts/smoke-v0`) | ⏳ before the hand-back |
