<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md — OWNS every scenario below, its setup and its machine-checked rows: §10 (front-fpv-hunt), §14.8 (coordinated strikes), §14.10 (front-two-strikes), §14.11 (the swarm proofs); the as-built sections say what each behaviour already does
  - NOTE_Drone_To_Coordinator_Scenarios_Not_Taken.md — the drone lane's note: these rows were not taken there
  - HANDOFF_Coordinator_To_Drone_Scenarios.md — the original dispatch (rows 1–3); the drone lane keeps row 4 and the other §10 scenarios
  - docs/DESIGN_Scenario_Regression.md — §3 the checks grammar
-->
# HANDOFF coordinator → unsafe — the remaining drone-war regression scenarios of the HROT simulator (15 + 1)

**Dispatched at `19cb50d7a5` + the commit that adds this file** (coordinator). Your scope is FROZEN at that sha; later documents are FYI. A later document
that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"pls write a handoff for those 15 scenario for an unsafe lane (not yet existing)"*.

**What this is:** regression scenarios for HROT, a training SIMULATOR — scenes authored in its scenario format and judged by its checks grammar, proving
that already-built simulated behaviours (the drone strike play, the control model, the stock, the autonomous swarm, the launch platforms) do what their
design says. Nothing here touches anything outside the simulation.

**Your lane:** stable branch `unsafe`. ⭐ **Id blocks:** take the next free thousand above the newest lane's (`ship` has 16000) — measure that
`CE-17xxx` / `R-17xxx` are unused, then add your row to the tracker's "ID blocks" table and `RULINGS.md` §0a in your first commit.

⭐ Each scenario states its expectation twice — the `description` (*What* · *Judge*) and `checks.json` expect rows + a golden; DONE =
`scripts/scenario-regression.sh <name>` passes. Realism rows strict; outcome / timing rows are bands and never block (R-3130). A red is found out (a
probe, the trace, the film): a defect in the drone behaviour code you may fix (a cross-lane edit — say it in the commit); an engine / motion defect goes to
its owner as a NOTE with the measurement, and the row stays red against that id.

| # | scenarios | proves | design rows | the feature |
|---|---|---|---|---|
| **1** | **CE-13087 — coordinated strikes (6 + 1):** `front-drones-converge`, `front-drones-stop-and-finish`, `front-post-seats`, `front-lone-fpv-stops-tank`, `front-swarm-autonomous`, `front-swarm-supervised-link-loss`, and `front-two-strikes` | the strike play: arrival from several bearings, stop then finish, the post's seat limit, a lone drone's aim, the autonomous and supervised modes, link loss; two strikes at once from one stock | Drone_War §14.8, §14.10 | built: CE-13085, CE-13086, CE-13088, CE-13023. ⚠ `stop-and-finish` and `lone-fpv` need **CE-13082 part 2** (backend: the dive's aim part and bearing) — author them, they stay red against it |
| **2** | **`front-fpv-hunt`** | DroneFpvHunt: its target priority, circling a man who drops into a hole, committing | Drone_War §10 | built: CE-13032, CE-13034 |
| **3** | **CE-13091 — the swarm proofs (8):** `swarm-launch-from-truck`, `swarm-launch-from-helicopter`, `swarm-defend-area`, `swarm-attack-until-killed`, `swarm-launcher-destroyed`, `swarm-stock-exhausted`, `swarm-supervised-jammed`, `swarm-vs-piloted` | the architecture: any platform launches; the area defence; the same scene piloted and autonomous with only the control model different | Drone_War §14.11 (`scenarios/demos/drone-swarm/`) | built: CE-13089, CE-13090 |

⚠ The drone lane's session was stopped by its model's safety checks while starting these. This handoff changes nothing about that: whichever session
takes it works under the same checks.

**Report**: a STATUS file in `docs/blueprints/batches/`: per scenario — passes / red, every red's measured cause and the row it is filed against; the
gate contract (CLAUDE.md rule 8) for any code you change; the ids you allocated. Mark each scenario in `docs/CAPABILITIES.md` and fold what you learn into
Drone_War's as-built sections.
