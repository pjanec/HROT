<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the rows table
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — S6: the calls (§3, E15), the shared pieces (§4: police use of force, criminal types, search at the last known position), the risks (§5.2: risk 6 measured), the human player (§8)
-->
# HANDOFF — coordinator → aero: Living City S6 — a weapon in view frightens, then E15 the street robbery (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ Start: **now** (you are idle after CE-13374).

🔒 User, `2026-12-31`: *"feel free to continue with the other things overnight"*.

| row | what | done when |
|---|---|---|
| **CE-13382** (first, small) | a civilian rail fails by TEST ORDER: the civilian machine and `CivilianReact` register the same action key (`CivilianBehavior.<action>@0`) with different block types and the dispatcher keeps the last; lean: `HsmSharedBinder.Block` checks that the FIELD fits (`offset + sizeof(field)`), not the whole block — ⚠ check behaviour hot reload too | a rail that builds both in either order, red-proved; `CivilianHsmTests` green in a full-class run |
| **CE-13380** | A WEAPON IN VIEW FRIGHTENS (drone measured: a gunman walked past six civilians within a metre and aimed at one from 2 m, fear stayed 0) — a fifth source of fear: a man carrying a weapon ⇒ people keep away, some flee, one may call (through ship's CE-13372 noticing — the `Routine` door, ⛔ not the alarmed paths); a weapon aimed AT him ⇒ he freezes or complies. ⛔ Police and soldiers in uniform carrying a weapon do not frighten (a side check, not a new list) | rails red-proved; `s6-weapon-in-view` on `living-town`: a man with a rifle walks a street, people step aside, one calls (realism rows); `pl-witness`, `pl-witness-sees` still pass |
| **CE-13381** (after CE-13380 and ui's CE-13375 has merged) | E15 THE STREET ROBBERY AND ITS ESCAPE — the criminal type (an armed civilian in civilian clothes, a side of his own, from `ArmedHostile` and the existing weapons — ⛔ no second hostile machinery), a robber threatens a passer-by, takes the bag, runs on foot or to a waiting car; a witness calls; the police come under the POLICE ROE (NonLethal by default; self-defence lifts it against that man only, AW-18), search round the last known position, arrest him with ui's arrest | `s6-street-robbery` on `living-town`: realism rows — the victim complies, nobody shoots into a crowd, the police do not fire first; the arrest ends it |

⭐ **Neighbours** (by row id): ui CE-13375 (the arrest — `Custody`, `Arrest`, `SuspectHeld`, `CarryNodes.SeatIn`: use them, do not build another) · ship CE-13373 (noticing, the HQ side — several calls ⇒ one incident) · drone CE-13378 (the street fight: a blow between civilians becomes a disturbance, not hostile — `HostileActs`; coordinate through me if your robbery needs `HostileActs` too) · terrain CE-13376 (civilian contact rule in the walker's step). ⭐ Each lane's current rows: [NOTE_Coordinator_To_Aero_What_Others_Do.md](NOTE_Coordinator_To_Aero_What_Others_Do.md), regenerated at every coordinator merge.

⭐ **How** (the lane protocol, CLAUDE.md, R-4469 / R-4470; [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md)): mark each row `🟡 BUILDING <date> (aero)` in the tracker and push BEFORE the first line of code · design each row's details in the S6 design (an `INVENTORY`, the UML) · realism rows (R-4277, R-3130) · gated at the situation (no weapon in view ⇒ no fear, a rail proves it) · `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1` · the design to the as-built · small data (`living-town`) · `scripts/who-has.sh` before touching anything outside your rows. Reports: a `NOTE_Aero_To_Coordinator_*` per finished row with the gate contract, the SMOKE row once at the end. ⛔ No lane touches submarines.
