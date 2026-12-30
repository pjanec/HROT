<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — the §3 sequence (HQ→Pol: SecureScene; Pol→HQ: scene secure), §21.4–§21.6 the incident machine (Securing → Working), aero's SecureScene (§22)
  - docs/blueprints/batches/DECISIONS_Backend.md — "CE-3928" (the measurement and the two leans approved here)
-->
# HANDOFF — coordinator → backend: CE-3928 — the HQ orders the cordon, and a small crew secures what it can hold (`2026-12-30`)

Dispatched at `c44473512f`. Your scope is FROZEN at that sha; documents that change after it are FYI only.

⭐ Your own measurement and leans (DECISIONS_Backend "CE-3928"), **both APPROVED by the coordinator**: they follow the design's own sequence
(Urban Incident §3: *HQ ->> Pol: SecureScene* … *Pol ->> HQ: scene secure*) and change no ruling. ⭐ You found it; you build it — cross-lane edits into
behaviors' `IncidentScene` and aero's `SecureScene` are allowed, said in each commit.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-3928 ①** — who starts the cordon | the HQ: when the police lead's run reaches its stand (`EmergencyRun` Working), the HQ orders that police GROUP `SecureScene` at the incident's scene point — ONE place (`IncidentScene`, beside `Run` / `CallIn`). ⛔ Not the police starting it themselves, not a second order path | `ir-dispatch` 10 / 10 — the incident reaches Working by the police report, the staged ambulance is called in and reaches the blast point (⭐ the row stays STRICT, your lean ③) |
| 2 | **CE-3928 ②** — what "secure" means for a small crew | `SecureScene` takes the posts nearest the scene up to the men it has (the rest left for later units) and is secure when every post it TOOK is held — the first patrol's inner perimeter | rail (2-man crew ⇒ 2 posts, secure); `ir-police-cordon` and `ir-no-run-over` still pass (aero's scenarios — the full cordon unchanged when there are men enough) |

⭐ Measure order landings by the brain journal (`GET /entities/{id}/brain`), not by position — drone's lesson from CE-15038 (`68b3bb4f`).
⭐ CE-2630 stays stopped on your lean until the user decides. Report with the gate contract (CLAUDE.md) and the SMOKE row.
