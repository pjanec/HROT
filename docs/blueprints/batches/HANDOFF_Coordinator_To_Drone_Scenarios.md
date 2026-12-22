<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md — OWNS every scenario below and its rows: §10 (the drone behaviours), §14.8 (coordinated strikes), §14.11 (the swarm proofs), §13.7 (drones in houses); the as-built sections say what each behaviour does
  - docs/DESIGN_Scenario_Regression.md — §3 the checks grammar (expect rows, cues, golden)
  - STATUS_Behaviors_Overnight_2026-12-21.md — the latest results of the drone scenarios that exist, and the measured reds
-->
# HANDOFF coordinator → drone — create and test the missing drone-war scenarios (19 new, 3 re-runs)

**Dispatched at `b110e531df` + the commit that adds this file** (coordinator). Your scope is FROZEN at that sha; later documents are FYI. A later document
that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"what is missing from the drone war stuff? do we have all the planned features and scenarios showing them?"* · *"please send
handoff to a new drone lane i am creating for creating and testing the missing scenarios"*.

⭐ **Why:** the drone-war behaviours are mostly BUILT, but 19 scenarios the design promised do not exist — so those features are unproven (R-4277: a
feature works only when its scenarios pass). Each scenario states its expectation twice: the `description` (*What* · *Judge*) and `checks.json` expect
rows + a golden; DONE = `scripts/scenario-regression.sh <name>` passes. Realism rows strict; outcome / timing rows are bands and never block (R-3130).

**Your lane:** stable branch `drone`. ⭐ **Id blocks:** take `CE-15000`–`CE-15999` and `R-15000`–`R-15999` (measured free on `b110e531df`) — add your row
to the tracker's "ID blocks" table and `RULINGS.md` §0a in your first commit.

⭐ **When a scenario goes red, find out why** — a probe, the trace, the film. A defect in drone BEHAVIOUR code (`Hrot.AI.Behaviors/Brains/Drone*`,
`SwarmDefendArea*`, the strike play) is yours to fix (a cross-lane edit of behaviors' code — say it in the commit). An engine / motion defect goes to its
owner as a NOTE with the measurement, and the row stays red against that id. ⛔ Never bend a row to pass a realistic behaviour, and never keep an
unrealistic one (CLAUDE.md, *A behaviour change is judged by realism*).

| # | scenarios | proves | design rows | status of the feature |
|---|---|---|---|---|
| **1** | **CE-13087 — the coordinated strikes (6):** `front-drones-converge`, `front-drones-stop-and-finish`, `front-post-seats`, `front-lone-fpv-stops-tank`, `front-swarm-autonomous`, `front-swarm-supervised-link-loss` | the strike play: drones from a post converge on a tank from different bearings, stop it, then finish it; seat limits; link loss | Drone_War §14.8 | built: CE-13085 (the play), CE-13086 (the control model), CE-13088 (the stock), CE-13023 (the HQ). ⚠ **"stop then finish" and the lone FPV's aim need CE-13082 part 2** (the dive's aim part and bearing — backend, open: today an FPV aims at a vehicle's middle). Author all six; those two stay red against CE-13082 until it lands — ⭐ if backend has not started it when you reach them, you may build it yourself (backend is busy) |
| **2** | **the drone behaviours (4):** `front-recon-orbit`, `front-fpv-hunt`, `front-fpv-bait`, `front-hold-fire` | DroneRecon (circle above rifle reach, follow a walker, linger, home on battery); DroneFpvHunt (picks the drone crew first, circles a man who drops into a hole, commits); bait (a low pass: nobody fires); hold fire (recon circles ⇒ nobody fires; an FPV dives ⇒ only the drone gunner fires) | Drone_War §10 | built: CE-13031, CE-13032, CE-13029, CE-13028 — never shown in a scenario. ⛔ `front-cloak-vs-bomber` is NOT yours yet: the cloak (CE-13026, backend) is not built |
| **3** | **CE-13091 — the swarm proofs (8):** `swarm-launch-from-truck`, `swarm-launch-from-helicopter`, `swarm-defend-area`, `swarm-attack-until-killed`, `swarm-launcher-destroyed`, `swarm-stock-exhausted`, `swarm-supervised-jammed`, `swarm-vs-piloted` (the same fight piloted and autonomous, only the control model differs) | any platform launches; the autonomous swarm defends an area and strikes until destroyed; the architecture | Drone_War §14.11 (`scenarios/demos/drone-swarm/`) | built: CE-13089 (the swarm, a launcher's Defend), CE-13090 (the launchers) |
| **4** | **re-runs (3):** `front-fpv-vs-rifles-share` (the 5-seed outcome band after R-4427: the attacked man fires from 50 m — CE-13081) · `front-jammer-burst` (after SkyWatch's faster identification — CE-13053, D-16) · `front-trench-assault-under-drone`'s trench-occupation row (waits on behaviors' moving-under-fire bounds, CE-13015) | | §13.7, D-16 | report the result against each row; ⛔ do not change the band |

**Report** (a STATUS file in `docs/blueprints/batches/`, as the other lanes do): per scenario — passes / red, and for every red the measured cause and the
row it is filed against; the gate contract (CLAUDE.md rule 8) for any code you change; the ids you allocated. Mark each scenario in
`docs/CAPABILITIES.md` (✅ / ⚠ / ⏳) and fold what you learn into Drone_War's as-built sections.
