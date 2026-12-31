<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the rows table
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — S6: E16 (§3), police use of force · armed response unit · criminal types (§4), risk 5 (§5)
-->
# HANDOFF — coordinator → aero: Living City S6 — E16 the gang war (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ Start: **after CE-13381 closes** (its smoke).

🔒 User, `2026-12-30`: *"some armed criminals situations … gang war"* · *"not to kill the enemy at any cost, only when in danger"*.

| row | what | done when |
|---|---|---|
| **CE-13391** | E16 THE GANG WAR: two gangs (your criminal type, two sides of their own — risk 5: three sides, civilians neutral) fight in a street with guns; civilians flee and shelter; calls pour in — the HQ joins them into ONE incident (it already merges within `MergeMetres`, ship measured); the first patrols contain (cover, the cordon, warn people away) and fire only in danger — ⭐ add **defence of others** to the police use of force (self-defence lifts the cap against THAT man, AW-18 `ForceLevels.cs`; extend it, ⛔ no second ROE); an **ARMED RESPONSE UNIT** — a police team on the infantry squad's existing plays (fire and movement, cover) under the POLICE ROE — comes and fights the gang that keeps shooting; the wounded go to the CCS chain (CE-13360…13362); arrests after (ui's `Arrest`) | `s6-gang-war` on `living-town`: realism rows — no policeman fires first at a man who is not shooting, nobody fires into a fleeing crowd, civilians shelter, the response unit moves by bounds; 1 / 4 / 8 threads equal |

⭐ **Neighbours**: backend CE-13384 (adds `RequestKind.Theft` 14 / `IncidentKind.Theft` 5 — the next free numbers after that are yours if you need any) · drone CE-13378 (the street fight, `Disturbance`) · ui CE-13387 (an adopted patrol car's officers get out) · ship CE-13373 (a patrol notices on its beat). ⭐ Every lane's current rows: [NOTE_Coordinator_To_Aero_What_Others_Do.md](NOTE_Coordinator_To_Aero_What_Others_Do.md).

⭐ **How** (CLAUDE.md lane protocol, R-4469 / R-4470; [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md)): mark the row `🟡 BUILDING` and push before code · design in S6 (an `INVENTORY`, the UML) · realism rows · `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1` · small data · `scripts/who-has.sh` before touching anything outside your row. Report: `NOTE_Aero_To_Coordinator_*` with the gate contract and the SMOKE row. ⛔ No submarines.
