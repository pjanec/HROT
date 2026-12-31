<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the rows table
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — S6: the calls (§3), the shared pieces (§4), the risks (§5), the human player (§8)
-->
# HANDOFF — coordinator → tutorial: Living City S6 — the dog + the buffalo (`2026-12-31`)

Dispatched at `49c07b1cd7`. Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ Start: **now — CE-13371, then CE-13352, then CE-13379**.

🔒 User, `2026-12-31`: *"feel free to continue with the other things overnight"* · *"please address handoffs to concrete lanes. that way they (when their
wakeup trigger fires) will find it and take it"*.

| row | what | done when |
|---|---|---|
| **CE-13371** (first) | A VEHICLE HELD FOR GOOD NEAR ITS STAND IS ON ITS STAND — held ~10 s within ~30 m of its stand with no way on ⇒ its crew gets out there, whatever blocks it (generalising `WreckOn` / `OnItsStand`, which count only a wreck); in `EmergencyRunBehavior` / `IncidentScene` | the showcase's *a casualty is taken aboard an ambulance* and `ir-incident-medics` green (already BUILDING — this handoff is its record) |
| **CE-13352** (second) | CLOSE THE SHOWCASE — `lc-showcase-square` 21 / 21, `preview.jpg`, the smoke run once, the report | 21 / 21 on the merged tree; each row still red handed to the coordinator as a note the same hour |
| **CE-13379** | E5 A DOG ATTACKING PEOPLE + E6 AN ESCAPED BUFFALO (S6 §3) — a stray that goes for people (beyond `GuardDog`'s yard), the police play against an animal (drive off, catch, or shoot — animals are destructible and neutral, AN-12); a BUFFALO species (the Unreal model exists: TKB + kit) loose in the streets, people panic, cars stop, the police hunt or herd it | `s6-dog-attack` and `s6-buffalo` on `living-town`: realism rows (people flee the animal, the police deal with it, nobody shoots into a crowd) |

⭐ **Neighbours** (by row id): none in your files.

⭐ **How** (the lane protocol, CLAUDE.md, R-4469 / R-4470; [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md)): mark each row `🟡 BUILDING <date> (<lane>)` in the
tracker and push BEFORE the first line of code · step 1 of each row: design its details in the
[S6 design](../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md) (an `INVENTORY`, the UML) and measure its risk · a scenario per situation with
`description` + `checks.json` REALISM rows (R-4277, R-3130) · gated at the situation only (no situation ⇒ nothing happens, a rail proves it) · the parallel
checks (`HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`) · the design updated to the as-built · develop on minimal data (`living-town` or a new small terrain) ·
`scripts/who-has.sh <keywords>` before touching anything outside your rows. ⭐ Reports: a `NOTE_<Lane>_To_Coordinator_*` per finished row with the gate contract,
the SMOKE row once at the end — ⛔ never to another lane. ⛔ No lane touches submarines.

⭐ **What the other lanes are doing right now:** [NOTE_Coordinator_To_Tutorial_What_Others_Do.md](NOTE_Coordinator_To_Tutorial_What_Others_Do.md) — regenerated at every coordinator merge; read it before each row and before fixing anything outside your rows.
