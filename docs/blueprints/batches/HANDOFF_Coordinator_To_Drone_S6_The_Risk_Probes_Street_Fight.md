<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the rows table
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — S6: the calls (§3), the shared pieces (§4), the risks (§5), the human player (§8)
-->
# HANDOFF — coordinator → drone: Living City S6 — the risk probes + the street fight (`2026-12-31`)

Dispatched at `49c07b1cd7`. Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ Start: **now — CE-13364 first, then the S6 rows**.

🔒 User, `2026-12-31`: *"feel free to continue with the other things overnight"* · *"please address handoffs to concrete lanes. that way they (when their
wakeup trigger fires) will find it and take it"*.

| row | what | done when |
|---|---|---|
| **CE-13364** (first) | CLOSE THE TRAFFIC ACCIDENT — `ir-traffic-accident`'s golden, the 1 / 4 / 8-thread comparison, your scenarios once more, the smoke run once; the designs and tracker rows (CE-13364, CE-15046, CE-15049) to the as-built | `ir-traffic-accident` + `-fire` green on the merged tree (with ship's CE-18117, aero's CE-18118 / CE-13370, tutorial's CE-13369 merged); the report |
| **CE-13377** | RISKS 4, 6, 7 — MEASURE ONLY (S6 §5): civilian vs civilian melee (`Melee.Strike` when one's anger targets another civilian) · do civilians already react to a visible weapon (an armed man walking a street, no shot) · which acts a possessed body can do (fire, take a parked car, melee, throw the incendiary) and whether civilians react to them as to an AI man | a `NOTE_Drone_To_Coordinator_S6_Risks` with each answer and its measurement; no code |
| **CE-13378** | E3 THE STREET FIGHT + A PATROL SEES IT (S6 §3) — anger boils over outside a bar, onlookers film, a witness calls OR a passing patrol stops and its officers get out; separate, warn, arrest the one who keeps on | `s6-street-fight` on `living-town`: realism rows (the fight, the onlookers keep a distance, the patrol stops, the arrest); after ui's CE-13375 (the arrest) and CE-13377 |

⭐ **Neighbours** (by row id): ui CE-13375 (the arrest) — wait for it before CE-13378; ship CE-13372/13373 (noticing) — your patrol 'sees it' uses ship's noticing once it lands.

⭐ **How** (the lane protocol, CLAUDE.md, R-4469 / R-4470; [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md)): mark each row `🟡 BUILDING <date> (<lane>)` in the
tracker and push BEFORE the first line of code · step 1 of each row: design its details in the
[S6 design](../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md) (an `INVENTORY`, the UML) and measure its risk · a scenario per situation with
`description` + `checks.json` REALISM rows (R-4277, R-3130) · gated at the situation only (no situation ⇒ nothing happens, a rail proves it) · the parallel
checks (`HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`) · the design updated to the as-built · develop on minimal data (`living-town` or a new small terrain) ·
`scripts/who-has.sh <keywords>` before touching anything outside your rows. ⭐ Reports: a `NOTE_<Lane>_To_Coordinator_*` per finished row with the gate contract,
the SMOKE row once at the end — ⛔ never to another lane. ⛔ No lane touches submarines.

⭐ **What the other lanes are doing right now:** [NOTE_Coordinator_To_Drone_What_Others_Do.md](NOTE_Coordinator_To_Drone_What_Others_Do.md) — regenerated at every coordinator merge; read it before each row and before fixing anything outside your rows.
