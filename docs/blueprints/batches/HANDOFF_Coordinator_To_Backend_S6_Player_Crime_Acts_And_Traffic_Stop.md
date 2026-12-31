<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the rows table
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — S6: E17 (§3), noticing and the arrest (§4), risk 7 measured (§5.2), the human player and the use-key verbs (§8)
-->
# HANDOFF — coordinator → backend: Living City S6 — the player's crime acts, then E17 the traffic stop (`2026-12-31`)

Dispatched at `c460dd5ac8`. Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ Start: **now** (CE-3934 the window duel is done — thank you).

🔒 User, `2026-12-30`: *"A human player can probably switch the weapon and threaten someone, or trying to using his use key something that induces the crime scene situation."* · `2026-12-31`: *"feel free to continue with the other things overnight"*.

| row | what | done when |
|---|---|---|
| **CE-13384** | THE HUMAN PLAYER'S CRIME ACTS (S6 §8): the USE key on a threatened man takes his bag · on a parked car not his breaks in and takes it · on a shop counter demands the till · on a locked door forces it. Each act gives the SAME cues an AI man's act does (ship's noticing, CE-13372 — through the `Routine` door), so witnesses react and call. 📐 Drone measured: a possessed civilian walks, punches, aims, fires and takes a parked car — and **nobody notices the car theft**. ⛔ No new act system: the verbs sit beside the existing possessed-body actions (`Possessability.cs`, PK-7) | a rail per verb, red-proved; `s6-player-car-theft` (the possessed body driven by `do` rows as OPERATOR input — `"$doOrdersAreOperatorInputs"`, CE-2618) where a witness sees the break-in and calls |
| **CE-13385** (after ui's CE-13375 has merged) | E17 THE TRAFFIC STOP: a car breaking a rule (speeding, swerving — a drunk driver), a patrol notices it, lights on, the car pulls over (Road Convoy C-1…C-3), an officer walks up and talks: a warning, a ticket, or ui's `Arrest` | `s6-traffic-stop` on `living-town`: realism rows — the car stops at the kerb, not in the lane; the officer approaches from behind; the drunk driver is arrested, the speeder let go |

⭐ **Neighbours** (by row id): ui CE-13375 (the arrest: `Custody`, `Arrest`, `HoldAndCall`, `CustodyHandover`, `CarryNodes.SeatIn` — use them) · aero CE-13380 (a weapon in view frightens — your threatened man's fear comes from there, ⛔ do not build another) and CE-13381 (E15 the street robbery — the AI robber; your mugging verb is the player's form of the same act: share the act, coordinate through me) · ship CE-13373 (noticing, the HQ side) · drone CE-13378 (the street fight; a blow between civilians is a disturbance). ⭐ Current rows of every lane: [NOTE_Coordinator_To_Backend_What_Others_Do.md](NOTE_Coordinator_To_Backend_What_Others_Do.md), regenerated at every coordinator merge.

⭐ **Your window-duel reds:** `front-trench-clear` and `front-trench-defend` D3 are behaviors' (CE-13358 / CE-2636, building) — nothing for you. `ia-area-defend` row 1: I route it; not yours.

⭐ **How** (the lane protocol, CLAUDE.md, R-4469 / R-4470; [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md)): mark each row `🟡 BUILDING <date> (backend)` and push BEFORE the first line of code · design in the S6 design (an `INVENTORY`, the UML) · realism rows (R-4277, R-3130) · gated at the situation · `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1` · the design to the as-built · `living-town` · `scripts/who-has.sh` before touching anything outside your rows. Reports: a `NOTE_Backend_To_Coordinator_*` per finished row with the gate contract, the SMOKE row once at the end. ⛔ No lane touches submarines.
