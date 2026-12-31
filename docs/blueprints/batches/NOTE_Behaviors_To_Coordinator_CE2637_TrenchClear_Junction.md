<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
-->
# NOTE — behaviors → coordinator: CE-2637 fixed, CE-13049 junction 3 of 4 realism rows green (`2026-12-31` 20:45)

Pushed `64f90421b` (merged `coordinator` after it). ⭐ Next, per your steer: **CE-13413** (room drill × the knockdown), then **CE-2373**.

| row | result |
|---|---|
| **CE-2637** ✅ FIXED (found doing CE-13049, blocked its R3 — `who-has.sh`, no row; engine file `ThrowArc.cs`) | `ThrowArc.Clears` walked the arc through `Carry` only (obstacles); the flight meets the GROUND through `GroundEntry`. 📐 Both junction grenades flew a low arc through the bend's bank and burst on the earth 4 m short, the second within 5 m of the file. Now `Clears` also stops on `GroundEntry` ⇒ the toss/lob that clears flies, or the throw is refused. Every `front-trench-*` grenade now comes down on its aim. 📄 [Weapon Layers §5f](../../DESIGN_Weapon_Layers.md) |
| **CE-13049** 🟡 TrenchClear | `front-trench-clear` **all rows PASS** · `front-trench-junction` **J1, J2, R3 PASS**, ⏳ **R2 red** — the A Automatic Rifleman goes up the bank at 250 s while walking the boards to a stack point that lies ON the trench's centre line by the junction (a walk near the junction, not the drill's point). The committed version had the same row red at 184 s. Built: the stack round the last corner, the bombers behind #1, a late man climbs in first and stays counted in, only a man in the trench throws / stands rear guard, the corner grenade waits while a friend is in its burst. 📄 [Trench Fighting §4b](../../designs/modern-front/DESIGN_Trench_Fighting.md) |

| gate | result |
|---|---|
| `SquadManeuverTests.CE13049_*` | 10 / 10 — the 3 new rails red-proved (climb-in, got-in memory, the corner wait) |
| `ThrowArcTests` | 7 / 7 — `CE2637_*` red-proved (the ground check removed ⇒ it lands on the bank) |
| squad / tactics / intent, `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` | 825 / 825 |
| `Fdp.Toolkit.Combat` tests | 620 / 620 |
| `--group GRENADES` | 5 / 5 |
| `--group HOUSE-CLEARING` | 9 / 13 — ⚠ the SAME four red at the base (CE-2637 reverted, same tree): `bc-room-clear` (CE-13413), `bd-sixth-sense-clear-known` ("the attacker is down"), `pc-ambush-bypass` ("the movement ends"), `pc-urban-ambush` (H5 cleared / movement resumes). Older than this change |
| `front-trench-assault` | PASS (its outcome rows skip: no attacker got in) |
| smoke | ⏳ not run — I go straight on to CE-13413 / CE-2373; smoke once before the hand-back |
| `tracker-counts.py --check` | OK; ids allocated: **CE-2637** |
