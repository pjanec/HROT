<!--STATUS
state: LIVE
updated: 2026-12-28 night
current-answer: the queue table — the hourly self-wake-up continues the FIRST row not ✅
related-designs:
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Backend_Living_City_S1.md — the handoff (scope frozen at b5ef2a9fdd)
  - docs/designs/city-life/PLAN_Living_City.md — §6 the defaults D-1…D-25 (decisions already made)
-->
# STATUS — behaviors' share of Living City S1 (after the split with backend)

🔒 User `2026-12-28`: *"merge coordinator. take the living city handoff. work autonomously overnight. use warm sonnet for well defined task as claude.md specifies"*.
Started `fb26486e14`. ⭐ Rules: commit + push after every row; merge `origin/coordinator` (+ terrain for `living-town`) after every row, then restore the
test projects you run; a premise that measures FALSE ⇒ `DECISIONS_Behaviors_Living_City.md` with a lean, skip the row (R-106); never wait on the user.
⭐ One standing Sonnet worker for well-specified rows (CLAUDE.md "SONNET DELEGATION"); Opus keeps the risk / judgment rows. One build at a time.

⛔⛔ **`2026-12-29` 00:00 — backend started the same handoff in the same minute (23:32).** Behaviors YIELDED its duplicates (rows 1, 2, 4, D-10) at the merge; the split is [NOTE_Behaviors_To_Backend_Living_City_S1_Split](NOTE_Behaviors_To_Backend_Living_City_S1_Split.md). ⭐ Behaviors' rows only:

| # | row | state |
|---|---|---|
| 3 | CE-13292 vehicles through a Garage door | ✅ path + N2 + reach (`e13789873b`, ported onto backend's `DoorKindOf`) · ⏳ `lc-garage-drive` waits on `living-town` (terrain) |
| 12 | CE-13301 `--macro` tier | ✅ `8783d57a10` |
| 6 | CE-13295 station launch / recovery | ⏳ waits on backend's rows 5 (station types) + 7 (new types) — then build (Urban Incident §19.1) |
| — | while waiting | ⭐ back to the [smoke-reds resume §0](../RESUME_Behaviors_Smoke_Reds_And_Approved_Fixes.md) queue: the smoke run for CE-2620 (resume `scripts/smoke-run.sh`, `artifacts/smoke-v0`), CE-2619 (the hill attack: Tank 1 backs off unfired) |
