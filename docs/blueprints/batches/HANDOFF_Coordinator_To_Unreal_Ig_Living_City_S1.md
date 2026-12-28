<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §2 S0 / S1, ⭐ §6 the build defaults D-1…D-25, the lane order, file ownership
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16–§19 (stations, doors, the station as terrain building + station entity)
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — §8 (car parks, garages, vehicle ramps, PL-13…PL-17)
  - docs/DESIGN_Scenario_Macros.md — §19.5 / §19.6 (the population area ML-G4, the --macro tier ML-G5; Repeat dropped)
-->
# HANDOFF coordinator → unreal-ig: Living City S0 + S1 — the infrastructure, overnight

Dispatched at `<DISPATCH>` on `coordinator`. 🔒 User, `2026-12-28`: *"approved. please give it one more independent review. i would like then to implement s0
and s1 autonomously overnight so we need to cover the various edge cases to avoid question blockage in the overnight run"* (R-4453) · *"yes, drop repeat and
write the S0 and S1 handoffs"*. Three independent reviews shaped this; their resolutions are the designs' §18 / §19 / §19.5 and the plan's §6.
⭐ Your first row needs nothing from anyone (the models); the doors wait on backend's first push (`doorKind` in the panel export) — `git fetch origin backend` at every loop.

## How to run this overnight *(read once, before row 1)*

| ⭐ | |
|---|---|
| **autonomous** | you run under [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md): ⭐ create your hourly self-wake-up first (§1a — never delete it), commit + push after EVERY row, rewrite your status file at every push, merge `origin/coordinator` and the lanes you depend on after every row (then `dotnet restore` the test projects you run) |
| **scope** | frozen at the dispatch sha; documents that change after it are FYI. A later document that invalidates a row ⇒ STOP that row and report it, never adapt silently |
| **started** | push an empty `chore: started Living City S1 at <sha>` commit right after your first merge (rule 1b) |
| ⭐⭐ **the defaults** | [PLAN_Living_City §6](../../designs/city-life/PLAN_Living_City.md) D-1…D-25 are DECISIONS already made — follow them. A premise that measures FALSE ⇒ write it to `DECISIONS_<Lane>.md` with your lean and skip that row (protocol §3, R-106); build every part that does not need it; ⛔ never guess, never wait |
| **design first** | step 1 of each row: the owning design's section for it WITH its class / sequence diagram (the row names the design), `build-state` → READY-TO-BUILD citing R-4453; fold the as-built back before you close the row (CLAUDE.md obligation ⑤) |
| **proof** | a row is done when its scenarios pass (`scripts/scenario-regression.sh <name>`, R-4277) and its rails are green; each new rail red-proved by a compiling mutation; ⭐ proof proportionate to risk (a look change: one key rail) |
| **minimal data** | every S1 scenario on the new small terrain `living-town` (D-14, terrain builds it) — ⛔ never edit `test-town` |
| **parallel rules** | behaviour code: its rails with `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`; no cross-entity writes (follow-ups, requests) |
| **gates, every push** | build the TEST project (never only the production one) · `wire-id-check.py` · `tracker-counts.py --check` · `rulings-check.py` if a doc with a ruling changed · display rails under `xvfb-run -a` · `touch` the sources after a mutation batch · mermaid-check on every design you edit |
| **before handing back** | `scripts/scenario-regression.sh --smoke` once (R-4443) — its SMOKE row in your report with pass / total and wall time; a red canary ⇒ its `--group`, and whether it is older than your change |
| **ids** | the rows below are yours for the batch (rule 6). NEW rows you file: your own block, the next id by the measured maximum (D-19) |

## The rows — in this order

| # | row | what | design | proves it |
|---|---|---|---|---|
| 1 | **CE-13306** part A — models | the ambulance, air ambulance, police helicopter, news helicopter, news van (backend CE-13296 gives their TKB ids and DIS types — until then build the assets against placeholder ids) | Urban Incident §17 IR-22 | each drawn on a frame |
| 2 | **CE-13306** part B — doors | `doorKind` from the panel export (backend CE-13291): Double = two leaves swinging, Garage = one wide panel rolling up; state from the same live door state as today | Urban Incident §17 IR-33 | a frame of each, open and closed |
| 3 | **CE-13306** part C — beacon and siren | the `light_emergency` sockets flashing (blue for police and ambulance, amber where the type says) from `VehicleLights.Emergency` (topic 244, backend CE-13297), the siren sound while the siren bit is set | Urban Incident §3.5 | a frame with the beacon lit; the siren audible |

⭐ The station buildings are ordinary terrain buildings (Urban Incident §19, D-1) — you already draw terrain buildings; only their new doors are new.
