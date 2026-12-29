<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §2 S5, §8 the parallel defaults PD-1…PD-3 (R-4456)
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §12, IR-21 / IR-27 (§18.2), §19.1 the air types, §20
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Living_City_S3.md — the dispatch HQ (CE-13315) that orders these later
-->
# HANDOFF — coordinator → drone: Living City S5's helicopters, in parallel with S3 (`2026-12-29`, R-4456)

Dispatched at `0ef05c3afd`. 🔒 User, `2026-12-29`: *"we have multiple lanes idle, if something can be done in paralles (maybe something from S4 or S5), feel free to
give it to drone lane or ship lane"*.

**What it is:** the police and news helicopters circling an incident, and the air ambulance flying a casualty to the hospital roof — built as library behaviours
started by a Trigger / mission plan now; the dispatch HQ (behaviors' S3 CE-13315) orders them later through the same entry. Everything they stand on exists:
the types 427 / 428 / 429 (CE-13296), roof landing (CE-13299), the launch from and return to a roof pad (CE-13295 / CE-3921), `AirFollower`'s orbit, `LoadCasualty`
and the two-man stretcher. ⚠ Tutorials stay yours too (R-4449) — this batch first, then back to your tutorial queue.

## How to run it *(read once, before row 1)*

| ⭐ | |
|---|---|
| **autonomous** | under [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md): your hourly self-wake-up (§1a — never delete it), commit + push after EVERY row, rewrite your status file at every push, merge `origin/coordinator` after every row (and `behaviors` / `backend` when your row uses their S3 work) (then `dotnet restore` the test projects you run) |
| **scope** | frozen at the dispatch sha; documents that change after it are FYI. A later document that invalidates a row ⇒ STOP that row and report it, never adapt silently |
| **started** | push an empty `chore: started Living City S5 parallel at <sha>` commit right after your first merge (rule 1b) |
| ⭐⭐ **the defaults** | [PLAN_Living_City §8](../../designs/city-life/PLAN_Living_City.md) PD-1…PD-7 (and §7 SD-1…SD-14) are DECISIONS already made (R-4456) — follow them. A premise that measures FALSE ⇒ write it to `DECISIONS_<Lane>.md` with your lean and skip that row (protocol §3, R-106); build every part that does not need it; ⛔ never guess, never wait |
| **the measurement** | [Urban Incident §20](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md) — what the civilians and the medics already do, with `file:line`. Start from it, ⛔ never a second civilian machine, carry or stretcher |
| **design first** | step 1 of each row: the owning design's section for it WITH its class / sequence diagram, `build-state` → READY-TO-BUILD citing R-4456; fold the as-built back before you close the row (CLAUDE.md obligation ⑤) |
| **proof** | a row is done when its scenarios pass (`scripts/scenario-regression.sh <name>`, R-4277) and its rails are green; each new rail red-proved by a compiling mutation; ⭐ realism rows first (R-3130) |
| **minimal data** | every scenario on `living-town` (CE-13302, with its SUMO net CE-13307) |
| **parallel rules** | behaviour code: its rails with `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`; no cross-entity writes (follow-ups, requests); a brain never reads terrain — it asks the EQS (R-3151) |
| **gates, every push** | build the TEST project · `wire-id-check.py` · `tracker-counts.py --check` · `rulings-check.py` if a doc with a ruling changed · display rails under `xvfb-run -a` · `touch` the sources after a mutation batch · mermaid-check on every design you edit |
| **before handing back** | `scripts/scenario-regression.sh --smoke` once (R-4443) — its SMOKE row in your report |
| **ids** | the rows below are yours for the batch (rule 6); new rows from your own block |

## The rows — in this order

| # | row | what | design | done when |
|---|---|---|---|---|
| 1 | **CE-13317** | the watch orbit for police and news helicopters (PD-1, IR-21) on the EXISTING `AirFollower` orbit, and where they come from (PD-2, IR-27): their pad, a news station, else the map edge | Urban Incident §12, IR-21 / IR-27 | `ir-helicopters` |
| 2 | **CE-13318** | the air ambulance run (PD-3): pad → `HLS` marker → land → load by stretcher → back to its hospital's roof pad → unload | §12, IR-27, §20 | `ir-air-ambulance` |

## The scenarios — on `living-town`

| scenario | expect rows (realism first) |
|---|---|
| `ir-helicopters` | the police helicopter lifts from its pad (or enters at the map edge when none) · it orbits `@Scene` at ~400 m / ~150 m · ⭐ the news helicopter keeps out of the police orbit (centre ≥ 300 m off, higher) · neither lands · both go home the way they came |
| `ir-air-ambulance` | it lifts from the hospital roof · ⭐ lands at `@HLS` only when no one stands on it · two men stretcher a casualty in · it lands back on the roof pad · the casualty is taken off there |

## Gate report (rule 8) — rows 1–9 of the contract, plus

each row with its scenario result · the parallel checks on the new behaviours' rails · ⭐ no second orbit or landing code (name the existing pieces you reused).
