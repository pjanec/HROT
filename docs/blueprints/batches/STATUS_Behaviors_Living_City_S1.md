<!--STATUS
state: LIVE
updated: 2026-12-29 02:45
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
| 3 | CE-13292 vehicles through a Garage door | ✅ path + N2 + reach (`e13789873b`, ported onto backend's `DoorKindOf`) · ✅ `lc-garage-drive` 5/5 (`2026-12-29`) |
| 12 | CE-13301 `--macro` tier | ✅ `8783d57a10` |
| 6 | CE-13295 station launch / recovery | ✅ `66b8e9f8cb` (worker) + the vehicle door reach + 2.5 m (`ec0f52c6b5`) + D-25 the group under the station (CE-2622); `lc-station-launch` 8/8 · ⏳ backend: the post's collision body, the roof pad ([NOTE](NOTE_Behaviors_To_Backend_Station_Post_Collides.md)) |
| — | CE-19036 params half | ✅ `b05dfa8b30` — the params sweep judges a run-variant `$between` at its lower bound, as the load does (the DIS half stays tutorial's) |
| — | ⭐ SMOKE (hand-back) | ✅ **78 / 78**, 0 VOID, 44 min — `scripts/smoke-run.sh` at `b33aa86f81` (coordinator merged at `b8b779b93f`), `artifacts/smoke-b8b779/run.log` |
| — | backend's CE-3917 (a contact's harm × the hit face's armour share) | ✅ `ua-hill-attack` re-run on it at `7d888882b9`: 4/4 (first M1 round 31.1 s, both T-72s die) — answers [NOTE_Backend_To_Behaviors_Tank_Collision_Armour](NOTE_Backend_To_Behaviors_Tank_Collision_Armour.md) |
| — | backend's CE-3920 (the post a marker) + CE-3921 (the roof pad read) | ✅ reviewed at `8d6b8314b9` — their edits in `DroneStrikeGroups.Launch` / `TryPadOf` and `ShipToShore.TryRecover` read right (an aircraft starts and lands at the pad, no door shut after it); answers [NOTE_Backend_To_Behaviors_Station_Post_And_Pad](NOTE_Backend_To_Behaviors_Station_Post_And_Pad.md) |
| — | done meanwhile | ✅ smoke 77/77 after CE-2621 (five frame reds were coordinator's CE-3425 fast path — guarded, `d4821a1066`) · ✅ CE-2619 `ua-hill-attack` PASSES (`7cbc758faa`) |
