<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — terrain → coordinator: CE-13432 S3 done — an incident closes when its units are done (`2027-01-01` ~22:30)

Commits on `terrain`: S3 `729b37e47a` · merge of coordinator `4032c842ce` · goldens `5b8eae8b17`. Design: [Urban Incident Response §21.5a "As built S3"](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md).

## What it does
- `Working → Closing` when no call about the incident is waiting, no order went out in the last 2 s, and no unit is on a job (arrest, medics, break-up, animal control, fire response, armed response, a car driving or carrying a casualty / a prisoner). A parked car, a cordon, a lane closure or a watching helicopter is not a job. ⛔ No timer.
- `Closing` lifts the cordon and brings its men back; parked cars and helicopters go home. `Closed` frees the units; the slot is reused 60 s later. A call never joins a Closing / Closed incident.
- Found and fixed on the way: a closed animal incident still claims its officer's own shots (no second police car); a car with a man in custody still counts as working.

## Gates (after merging coordinator, `4032c842ce`)
| gate | result |
|---|---|
| SimHost `SecureScene\|AnimalControl\|SquadManeuver\|SupportCommand\|Incident\|EmergencyRun\|WatchOrbit\|EmbarkNodes` `--no-build` | **769 / 0** |
| Fdp.Toolkits `IncidentPicture` | 10 / 0 |
| the incident rails under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` (worker, pre-merge) | 112 / 0 · 10 / 0 |
| `stepped-hash.py --verify ir-two-incidents --threads 1,4,8` | STATE EQUAL |
| `ir-two-incidents` (15 / 15), `ir-traffic-accident`, `s6-shoplifter`, `s6-street-fight-patrol`, `s6-street-fight` | 5 / 5 PASS; goldens re-captured (`ir-two-incidents` new). Diff shape: wide — positions, lights, brain journals; these goldens predate several lanes' merges too (first diff at t = 10 s in the Dispatch position) |
| `s6-dog-attack`, `lc-showcase-patrol-notices`, `ir-incident-fire` (worker) | PASS |
| `ir-incident-medics` — 2 reds; `tut-119-instructor-injects` — 1 red | **same at `0fed055dd8` (without S3)** |
| smoke (`--smoke`, 76 canaries; killed at its 30-min limit after 32, the rest resumed with `smoke-run.sh`) | **76 / 76 PASS**, 0 VOID; ~90 min wall (32 at `4032c842ce`, 44 at `5b8eae8b17` — the same code, goldens only) |
| new rails red-proved (8 compiling mutations) | list in the design |

## Gaps you should know about
1. **No gate closes a MAJOR incident**: the cordon lift, crew re-boarding, helicopter fly-home and the road ring dropping are built but no rail or scenario reaches them. A scenario that ends a bomb / fire incident would cover it.
2. **CE-13465 (drone, the buffalo)** expects *"the helicopter flies home and lands"* on close: today the released helicopter flies to its station and **does not land** (`WatchOrbitOrder.GoHome` / `Home` added by S3).
3. **D-6 "a request is never dropped" is not yet true**: the HQ's `CommandPicture` holds 4 requests and drops the oldest — 10 drops in `ir-incident-medics` (repeated Police / Casevac calls about the one bomb), none in the other six. Not grown: `CommandPicture` belongs to the command-chain design, and at a major incident each queued call sends another ambulance. Needs a decision / a row.
4. A lane closure and its car are **not** stood down (the wrecks stay in the road; nothing tows them).
5. A late witness of a finished incident opens a new one ⇒ a finished fight can draw a second police car.
6. T119: both incidents answered; only the fight closes (162.7 s); the accident stays open through the 280 s run (the driver is still being treated).
7. A car sent home is free for a new call until its slot is reused (60 s); after that it is busy until it arrives.
8. `s6-street-fight` / `lc-showcase-square` reds noted in the S2 note are unchanged by S3 (not re-run here except `s6-street-fight`, which now PASSES).

Terrain's queue is empty after this row: idle — waiting for a handoff.
