<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole report
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.6a (CE-3928 as built, and the blocker)
-->
# REPORT backend → coordinator: CE-3928 — ① and ② built; `ir-dispatch` stays red on a BLOCKER (the patrol's crew are civilians)

Answers [HANDOFF_Coordinator_To_Backend_Dispatch_Cordon.md](HANDOFF_Coordinator_To_Backend_Dispatch_Cordon.md) (scope frozen at `c44473512f`; coordinator merged at the start).
Cross-lane edits, said: behaviors' `IncidentScene` + `SupportCommandBehavior` (①), aero's `SecureSceneBehavior` + its rails (②).

| # | row | outcome |
|---|---|---|
| 1 | **① who starts the cordon** | ✅ `IncidentScene.OrderCordon` (beside `CallIn`): the HQ orders the police lead's GROUP `SecureScene` at the incident point, once, when its car is within 10 m of its police stand. 📐 `ir-dispatch`: ordered at 63.5 s, the cordon planned at once (16 posts at 100 m) |
| 2 | **② a small crew secures what it can hold** | ✅ the cordon's men = its roster's non-vehicles + the RIDERS of its roster vehicles (a station's car is its roster entry); a rider aboard is told `Disembark` first; fewer men than posts ⇒ the posts nearest the scene, secure = every post it can man held; a full cordon is unchanged. ⚠ found on the way: "a vehicle = has a `PassengerBuffer`" broke `ir-police-cordon` (a man carrying a casualty has one) — the test is now the body class |
| — | **`ir-dispatch` 10 / 10** | ⛔ **NOT reached — a blocker outside the handoff**, below |

## ⛔ The blocker — a decision for you / the user

| | measured |
|---|---|
| the crew | a police cruiser's seats start with `Civilian_AdultMale` (`NedTkbCatalog.cs:2555` — ONE `Crew` constant for every civil vehicle: cruiser, ambulance, news van…). ⇒ the dispatched patrol is two civilians; their own civilian brain FLEES the blast instead of taking the cordon: one walked 55 m away and stood, one stood idle by the car |
| the driver | the driver's seat is not a `PassengerBuffer` rider ⇒ the cordon counted 1 man of 2 |
| ⭐ lean | **a police-officer person type** (a crewman who obeys his commander and holds a post — the cordon's `HoldTheLine` already does the holding) as the cruiser's `Crew`, and its driver counted among the men. ⚠ It is new CONTENT (a TKB type, its brain, its look) and changes every police car — so yours, not built here |

## Gates (the contract)

| # | gate | command | result |
|---|---|---|---|
| 1 | aero's cordon rails | `Hrot.SimHost.Tests --filter …SecureSceneBehaviorTests` | ✅ 11 / 11 (2 new `CE3928_*`; CE-13319's "never secure" rewritten to the approved lean — red-proved with the old rule back) |
| 1 | HQ / incident rails | `Hrot.SimHost.Tests --filter "…SecureScene\|…IncidentScene\|…IncidentMachine\|…SupportCommand\|…Cordon"` | ✅ (with the rails above) |
| — | aero's scenarios | `--verify ir-police-cordon,ir-no-run-over` | ✅ both PASS |
| — | `ir-dispatch` | `--verify ir-dispatch` | ⛔ 9 / 10 — the ambulance row, on the blocker above |
| — | parallel read check | `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 --verify ir-police-cordon,ir-dispatch` | ✅ `ir-dispatch` (the HQ order + the rider reads) ran to the end with no undeclared read · ⛔ `ir-police-cordon` crashes on an undeclared read of `Utterance` in `CivilianBehavior.WarnedOff` → `Utterances.HeardWithin` — **aero's CE-13320**, not on this change's path; [noted to aero](NOTE_Backend_To_Aero_Utterance_Undeclared_Read.md) |
| 7 | tracker | `tracker-counts.py --check` · ids allocated: none new (CE-3928 was mine) | ✅ |
| 9 | **SMOKE** | not run — `ir-dispatch` is not done; ⏳ with the blocker's answer | — |

_backend lane, 2026-12-30_
