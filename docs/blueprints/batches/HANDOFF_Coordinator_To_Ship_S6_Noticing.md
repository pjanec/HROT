<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the rows table
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — S6: the calls (§3), the shared pieces (§4), the risks (§5), the human player (§8)
-->
# HANDOFF — coordinator → ship: Living City S6 — noticing (`2026-12-31`)

Dispatched at `49c07b1cd7`. Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ Start: **now (CE-13372 started)**.

🔒 User, `2026-12-31`: *"feel free to continue with the other things overnight"* · *"please address handoffs to concrete lanes. that way they (when their
wakeup trigger fires) will find it and take it"*.

| row | what | done when |
|---|---|---|
| **CE-13372** | NOTICING — THE CIVILIANS' SIDE (S6 §4) — cues per situation (a sound, a sight, a close act), a civilian who notices may call after a delay, the caller reports only what he perceived; the blast becomes one cue among many | already BUILDING (ship, `ff48cfd5`) — this handoff is its record; `pl-witness` still passes; a scenario where a fire seen from the street (no blast) is called in |
| **CE-13373** | NOTICING — THE HQ'S SIDE — several calls about one thing join ONE incident; a patrolling policeman notices by the same piece and reports it himself | a scenario with two witnesses calling the same fire ⇒ one incident; a patrol passing a fire reports it; after CE-13372 AND tutorial's CE-13371 has merged (the same HQ files) |

⭐ **Neighbours** (by row id): tutorial CE-13371 is in `SupportCommandBehavior` / `IncidentScene` — CE-13373 waits for it; drone's CE-13378 will use your noticing.

⭐ **How** (the lane protocol, CLAUDE.md, R-4469 / R-4470; [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md)): mark each row `🟡 BUILDING <date> (<lane>)` in the
tracker and push BEFORE the first line of code · step 1 of each row: design its details in the
[S6 design](../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md) (an `INVENTORY`, the UML) and measure its risk · a scenario per situation with
`description` + `checks.json` REALISM rows (R-4277, R-3130) · gated at the situation only (no situation ⇒ nothing happens, a rail proves it) · the parallel
checks (`HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`) · the design updated to the as-built · develop on minimal data (`living-town` or a new small terrain) ·
`scripts/who-has.sh <keywords>` before touching anything outside your rows. ⭐ Reports: a `NOTE_<Lane>_To_Coordinator_*` per finished row with the gate contract,
the SMOKE row once at the end — ⛔ never to another lane. ⛔ No lane touches submarines.

⭐ **What the other lanes are doing right now:** [NOTE_Coordinator_To_Ship_What_Others_Do.md](NOTE_Coordinator_To_Ship_What_Others_Do.md) — regenerated at every coordinator merge; read it before each row and before fixing anything outside your rows.
