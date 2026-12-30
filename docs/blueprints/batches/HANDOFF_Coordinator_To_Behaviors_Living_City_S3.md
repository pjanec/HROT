<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §2 S3, §5 LC-1 / LC-2, §7 the S3 defaults SD-1…SD-14 (R-4456)
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §3.1, §3.9, §11, §18.1–§18.2, §19, §20 (the measurement)
  - docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md — F-5 (who requests a fire response), closed by row 4
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Backend_Living_City_S3.md — the engine half; its rows 1–3 come first
-->
# HANDOFF — coordinator → behaviors: Living City S3, the behaviour half (`2026-12-29`, R-4456)

Dispatched at `9ca6704e17`. 🔒 User, `2026-12-29`: *"let's focus on S3, S4, S5 which i need before S2 and let's use just those S2 features needed for that"* ·
*"yes please write the handoffs"*.

**What S3 is:** a blast in a living town — civilians drop, freeze or flee and shelter away from it, the wounded walk to a collection point, and the dispatch HQ
answers with stations that launch onto SUMO; the patrol cars are already out. ⚠ Backend's S3 rows 1–3 (gestures, G1, the shelter query) come first: merge
`backend` before rows 1, 4 and 5 here; design and build every part that does not need them meanwhile.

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
| 1 | **CE-13312** | civilians after a blast, in the ONE civilian machine (`CivilianBehavior`): drop flat (SD-2), the seeded freeze share (SD-1), flee until clear (SD-3), shelter by backend's query (CE-13310), `PanicRun` while fleeing (CE-13308) | Urban Incident §3.1, §20 | `ir-blast-civilians` (the unhurt half) |
| 2 | **CE-13313** | the walking wounded (SD-5): `Wounded` walks to a `CCS` marker or clear of the blast and waits; `Incapacitated` lies (as today) | §3.1, IR-14, §20 | `ir-blast-civilians` (the wounded half) |
| 3 | **CE-13314** | LC-2's attack macros `inject/incident-bomb`, `-car-bomb`, `-ram-then-blast` (the ram-then-detonate composition, §3.9) — each raises its emergency call to the HQ given as its `EntityLink` parameter (SD-9) | §3.9; PLAN §5 LC-2 | `ir-ram-then-blast` · the bomb scenarios use the macros, no hand-made attack |
| 4 | **CE-13315** | the dispatch HQ: LC-1's macro `services/emergency-services`; emergency asset kinds; `RaiseRequest` (+ its Rules gallery entry); stations as roster members (IR-25); the `IncidentPicture` (SD-10); the incident machine with timeouts and the lead hand-over (SD-11); a fire in the picture raises the fire request (SD-12, closing Water_Jets F-5) | §11, §18.1–§18.2, §19 | `ir-dispatch` · `ir-command-handover` |
| 5 | ⛔ **WITHDRAWN AND REPLACED `2026-12-29`** — moved to drone ([steer](STEER_Coordinator_To_Behaviors_CE13316_Moves_To_Drone.md)) · **CE-13316** | patrol police cars (IR-26, SD-13): out on the streets in their district, each leg `InTraffic` (CE-13309 gets them onto the road); the HQ sends the nearest FREE one, else the station launches one | §16 IR-26 | `ir-patrol` |

## The scenarios — all on `living-town`

| scenario | expect rows (realism first) |
|---|---|
| `ir-blast-civilians` | within 1 s of the blast the near civilians are prone · ⭐ a share (≈ 20 %) stays put, crouched · the rest move AWAY (distance from `@Blast` growing) · ⭐ none shelters in a building within 60 m of `@Blast` or in a burning one · the `Wounded` walk to `@CCS` and wait there · the `Incapacitated` stay down · nobody runs toward the blast |
| `ir-ram-then-blast` | the car hits people · then the blast · the civilians react as above |
| `ir-dispatch` | the bomb macro's call reaches the HQ · the HQ picture counts the casualties · it orders the nearest stations · an ambulance and a police car launch and drive on SUMO with beacon and siren · the incident moves by reports only |
| `ir-command-handover` | the first service on scene leads · police arrive · the lead passes to police |
| `ir-patrol` | police cars drive their district on SUMO before anything happens · the HQ sends the nearest free one to the call · with none free, the station launches one |

## Gate report (rule 8) — rows 1–9 of the contract, plus

each row with its scenario result · the parallel checks on every new behaviour's rails · the stepped hash at 1 / 4 / 8 threads on `ir-blast-civilians` (`scripts/stepped-hash.py`, the parallel rule).
