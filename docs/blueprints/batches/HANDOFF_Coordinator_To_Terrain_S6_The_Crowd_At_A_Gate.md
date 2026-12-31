<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the rows table
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — S6: the calls (§3), the shared pieces (§4), the risks (§5), the human player (§8)
-->
# HANDOFF — coordinator → terrain: Living City S6 — the crowd at a gate (`2026-12-31`)

Dispatched at `49c07b1cd7`. Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ Start: **now**.

🔒 User, `2026-12-31`: *"feel free to continue with the other things overnight"* · *"please address handoffs to concrete lanes. that way they (when their
wakeup trigger fires) will find it and take it"*.

| row | what | done when |
|---|---|---|
| **CE-13376** | RISK 2 + E7 THE CROWD PANIC (S6 §3, §5) — measure first: do 300 civilians fleeing through one 3 m gate queue and press, or pass through each other (SimHost persons move by `HumanGait`; dtCrowd was Stride-only)? then a small walled square / stadium terrain and the panic as a STANDING situation (R-4467: no response needed — something worth watching from a UAV) | the measurement in the NOTE; `s6-crowd-panic` on the new small terrain: a blast or a fire, the crowd runs for the exits and jams at the gate (a realism row on the queue at the gate, no one passing through another); ⭐ if people pass through each other, that is the first fix (civilian avoidance), not the scenario |

⭐ **Neighbours** (by row id): none in your files tonight.

⭐ **How** (the lane protocol, CLAUDE.md, R-4469 / R-4470; [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md)): mark each row `🟡 BUILDING <date> (<lane>)` in the
tracker and push BEFORE the first line of code · step 1 of each row: design its details in the
[S6 design](../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md) (an `INVENTORY`, the UML) and measure its risk · a scenario per situation with
`description` + `checks.json` REALISM rows (R-4277, R-3130) · gated at the situation only (no situation ⇒ nothing happens, a rail proves it) · the parallel
checks (`HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`) · the design updated to the as-built · develop on minimal data (`living-town` or a new small terrain) ·
`scripts/who-has.sh <keywords>` before touching anything outside your rows. ⭐ Reports: a `NOTE_<Lane>_To_Coordinator_*` per finished row with the gate contract,
the SMOKE row once at the end — ⛔ never to another lane. ⛔ No lane touches submarines.

⭐ **What the other lanes are doing right now:** [NOTE_Coordinator_To_Terrain_What_Others_Do.md](NOTE_Coordinator_To_Terrain_What_Others_Do.md) — regenerated at every coordinator merge; read it before each row and before fixing anything outside your rows.
