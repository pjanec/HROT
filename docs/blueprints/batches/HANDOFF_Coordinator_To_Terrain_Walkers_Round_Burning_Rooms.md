<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the rows table
-->
# HANDOFF — coordinator → terrain: a walker's way goes round a burning room (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ Start: **after CE-13383**.

| row | what | done when |
|---|---|---|
| **CE-13386** | A WALKER'S WAY GOES ROUND A BURNING ROOM: the walking wounded sent to the collection point walk straight through the burning market hall (`lc-showcase-square`, traced by tutorial: Market crowd 31, 50 hp at 216 s, in the fire at 257 s). Fix in the ONE planner every person uses — a burning room costs too much / is closed while it burns, read from the fire state that exists (⛔ no second fire map); firefighters going IN keep their way | a rail (round it while it burns, through it once out) red-proved; a `lc-showcase-square` row: no walker burnt on his way; `ir-incident-fire`, `ir-fire-rescue`, `s6-window-rescue` still pass |

⭐ **Neighbours**: tutorial CE-13352 (the showcase — its scenario), aero CE-13374 (the ladder rescue — firefighters' ways). ⭐ Every lane's current rows: [NOTE_Coordinator_To_Terrain_What_Others_Do.md](NOTE_Coordinator_To_Terrain_What_Others_Do.md), regenerated at every coordinator merge.

⭐ **How** (CLAUDE.md lane protocol, R-4469 / R-4470; [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md)): mark the row `🟡 BUILDING <date> (terrain)` and push BEFORE the first line of code · fold the as-built into the owning design · realism rows (R-4277, R-3130) · `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1` · small data · `scripts/who-has.sh` before touching anything outside your rows. Reports: a `NOTE_Terrain_To_Coordinator_*` per row with the gate contract. ⛔ No lane touches submarines.
