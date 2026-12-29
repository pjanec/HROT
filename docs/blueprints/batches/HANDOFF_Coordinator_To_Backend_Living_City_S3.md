<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §2 S3, §7 the S3 defaults SD-1…SD-14 (R-4456)
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §3.1, §3.6, §20 (the measurement), §18 / §19 (the HQ, the stations)
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — §8.1 G1 (drive onto the road before SUMO)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Living_City_S3.md — the other half of S3; rows 1–3 here feed it
-->
# HANDOFF — coordinator → backend: Living City S3, the engine half (`2026-12-29`, R-4456)

Dispatched at `<DISPATCH>`. 🔒 User, `2026-12-29`: *"let's focus on S3, S4, S5 which i need before S2 and let's use just those S2 features needed for that"* ·
*"yes please write the handoffs"*.

**What S3 is:** a blast in a living town — civilians drop, freeze or flee and shelter away from it, the wounded walk to a collection point, rooms catch fire, and the
dispatch HQ answers with stations that launch onto SUMO. Behaviors builds the behaviour; **this batch builds what it stands on**. Rows 1–3 first: behaviors waits on them.

## How to run it *(read once, before row 1)*

| ⭐ | |
|---|---|
| **autonomous** | under [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md): your hourly self-wake-up (§1a — never delete it), commit + push after EVERY row, rewrite your status file at every push, merge `origin/coordinator` and the other S3 lane after every row (then `dotnet restore` the test projects you run) |
| **scope** | frozen at the dispatch sha; documents that change after it are FYI. A later document that invalidates a row ⇒ STOP that row and report it, never adapt silently |
| **started** | push an empty `chore: started Living City S3 at <sha>` commit right after your first merge (rule 1b) |
| ⭐⭐ **the defaults** | [PLAN_Living_City §7](../../designs/city-life/PLAN_Living_City.md) SD-1…SD-14 are DECISIONS already made (R-4456) — follow them. A premise that measures FALSE ⇒ write it to `DECISIONS_<Lane>.md` with your lean and skip that row (protocol §3, R-106); build every part that does not need it; ⛔ never guess, never wait |
| **the measurement** | [Urban Incident §20](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md) — what the civilians and the medics already do, with `file:line`. Start from it, ⛔ never a second civilian machine, carry or stretcher |
| **design first** | step 1 of each row: the owning design's section for it WITH its class / sequence diagram, `build-state` → READY-TO-BUILD citing R-4456; fold the as-built back before you close the row (CLAUDE.md obligation ⑤) |
| **proof** | a row is done when its scenarios pass (`scripts/scenario-regression.sh <name>`, R-4277) and its rails are green; each new rail red-proved by a compiling mutation; ⭐ realism rows first (R-3130) |
| **minimal data** | every S3 scenario on `living-town` (CE-13302, with its SUMO net CE-13307) |
| **parallel rules** | behaviour code: its rails with `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`; no cross-entity writes (follow-ups, requests); a brain never reads terrain — it asks the EQS (R-3151) |
| **gates, every push** | build the TEST project · `wire-id-check.py` · `tracker-counts.py --check` · `rulings-check.py` if a doc with a ruling changed · display rails under `xvfb-run -a` · `touch` the sources after a mutation batch · mermaid-check on every design you edit |
| **before handing back** | `scripts/scenario-regression.sh --smoke` once (R-4443) — its SMOKE row in your report |
| **ids** | the rows below are yours for the batch (rule 6); new rows from your own block |

## The rows — in this order

| # | row | what | design | done when |
|---|---|---|---|---|
| 1 ⭐ **first push** | **CE-13308** | `GestureKind.PanicRun` + `Treating` appended (SD-6); the ambulance's rear doors as openings 0 / 1 (SD-7); answer unreal-ig's U-68 / U-69 NOTE to backend (the new types, the light groups, the stretcher's position for a carried man, triage kinds — IR-8: none yet, say so) | Urban Incident §20 | rails: the two gestures on the wire; loading a casualty opens the ambulance's doors, driving away shuts them; a NOTE back to unreal-ig |
| 2 | **CE-13309** | G1 — drive onto the road before SUMO (SD-8), generic in `MoveToExecutor` | City §8.1 G1 | rail red without it; scenario `ir-station-run`: an ambulance launched from its bay with `InTrafficPriority` is taken by SUMO (the take logged, no 8 s hold) and reaches the RVP road point with its beacon on |
| 3 | **CE-13310** | the shelter query keeps away from the blast and from burning buildings (SD-4), solved on the SimHost | Urban Incident §3.1, §20 | rail: the nearest building to a blast is never chosen when another clears `ClearOfBlastMetres`; a burning one never |
| 4 | **CE-13311** | a burst ignites burnable rooms (§3.6, IR-6: a TKB threshold on the warhead; the house-fire model CE-3135 lights them) | Urban Incident §3.6 | scenario `ir-blast-fire` (the ignition half): a burnable room within the burst's reach burns within 5 s; one beyond does not |

## The scenarios

| scenario | expect rows (realism first) |
|---|---|
| `ir-station-run` | the ambulance leaves its bay · ⭐ SUMO takes it within 3 s of the road point (no hold) · beacon and siren on · it reaches the RVP road point |
| `ir-blast-fire` | a burnable room near the burst is burning · a room beyond the threshold is not · the fire spreads by the existing model |

## Gate report (rule 8) — rows 1–9 of the contract, plus

the four rows each with its rail / scenario result · `wire-id-check.py` after row 1 · which rows behaviors' S3 handoff can now build on (its rows wait on 1–3).
