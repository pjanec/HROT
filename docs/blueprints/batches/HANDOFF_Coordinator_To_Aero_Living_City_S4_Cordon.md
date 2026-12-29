<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §2 S4, §8 the parallel defaults PD-4…PD-7 (R-4456)
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §3.3 the cordon, IR-13 / IR-18 / IR-38, §18, AQ93's SUMO-to-ours path
  - docs/DESIGN_Ground_Patches_And_Road_Blockage.md — §10 the one closed-road set (CE-13298) the cordon writes through
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Living_City_S3.md — the dispatch HQ (CE-13315) that orders the cordon later and reads its report
-->
# HANDOFF — coordinator → aero: Living City S4's police cordon, in parallel with S3 (`2026-12-29`, R-4456)

Dispatched at `231320c30b` — ⚠ RE-DISPATCHED to aero (rule 1a: ship had not started it, `0ef05c3afd` was not in `origin/ship`); 🔒 user, `2026-12-29`: *"please retarget the ship handoff to aero"*. Was: ship at `0ef05c3afd`. 🔒 User, `2026-12-29`: *"we have multiple lanes idle, if something can be done in paralles (maybe something from S4 or S5), feel free to
give it to drone lane or ship lane"*.

**What it is:** the police cordon round an incident — computed from the scene, posts on every road in, warnings, SUMO kept out, and `scene secure` reported up —
as a library behaviour (`SecureScene`) started by a Trigger / mission plan now; the dispatch HQ (behaviors' S3 CE-13315) orders it later through the same entry.
⚠ Your own open work (the chase red proof) stays yours — finish or park it by your own judgement first and say which in your status.

## How to run it *(read once, before row 1)*

| ⭐ | |
|---|---|
| **autonomous** | under [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md): your hourly self-wake-up (§1a — never delete it), commit + push after EVERY row, rewrite your status file at every push, merge `origin/coordinator` after every row (and `behaviors` / `backend` when your row uses their S3 work) (then `dotnet restore` the test projects you run) |
| **scope** | frozen at the dispatch sha; documents that change after it are FYI. A later document that invalidates a row ⇒ STOP that row and report it, never adapt silently |
| **started** | push an empty `chore: started Living City S4 parallel at <sha>` commit right after your first merge (rule 1b) |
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
| 1 | **CE-13319** | `SecureScene` (PD-4): the inner and outer rings from the scene, the road-crossings query on the SimHost (R-3151), a post on every crossing + covering posts, each `HoldTheLine` facing out (the existing behaviour, `HoldTheLineBehavior.cs`), the outer ring as an AREA entity with its access point; `scene secure` reported up (PD-6). ⚠ Measure first whether `FormationType.Ring` exists (§3.3 assumed it) — posts from the query need no formation | Urban Incident §3.3, IR-13 / IR-18 | `ir-police-cordon` (the posts half) |
| 2 | **CE-13320** | inside the cordon (PD-5): SUMO closed inside the outer ring through `IRoadClosureSource` (CE-13298 — ⛔ never a second writer); warnings; a warned civilian disperses; a SUMO walker crossing the ring becomes our civilian with the same id and is warned | §3.3, IR-38; Ground_Patches §10 | `ir-police-cordon` (the inside half) · `ir-no-run-over` (no SUMO car drives into the cordon) |

## The scenarios — on `living-town`

| scenario | expect rows (realism first) |
|---|---|
| `ir-police-cordon` | the police reach `@Scene` · ⭐ a post stands on EVERY road crossing of the outer ring, facing out · no gap > 60 m without a post · the access point is on the approach road · a civilian walking in is warned and turns away · a SUMO walker crossing the ring becomes a civilian and is warned · `scene secure` reported once every post is held |
| `ir-no-run-over` | after the cordon closes, no SUMO car enters the outer ring · SUMO reroutes round it · the closure lifts when the cordon is stood down |

## Gate report (rule 8) — rows 1–9 of the contract, plus

each row with its scenario result · the parallel checks on the new behaviours' rails · ⭐ the existing pieces reused (`HoldTheLine`, `IRoadClosureSource`, the report path, AQ93's SUMO-to-ours path) and no second copy of any.
