<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §13 WC-1…WC-5 (R-4456, PL-8)
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — PL-8 witness calls, the `pl-witness` scenario
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.3 RaiseRequest, §21.4 / §21.5 the HQ (behaviors' CE-13315)
-->
# HANDOFF — coordinator → drone: Living City S5's witness calls, in parallel (`2026-12-29`, R-4456)

Dispatched at `4369e0d850`. 🔒 User, `2026-12-29`: *"Drone idle"*. Your S5 helicopters are done — `ir-air-ambulance` 8/8 with its stretcher half, and CE-15035
refuted by measurement (thank you for the correction; the coordinator's ledger now says so).

**What it is:** nobody scripts the call — civilians who heard the blast or see the wounded phone the dispatch HQ themselves, so the response starts from the city
(PL-8, *"the city never reacts by itself"* is the gap). Behaviour work in the ONE civilian machine; cross-lane edits into behaviors' files are allowed and named
(behaviors is on the HQ, CE-13315 — coordinate through NOTEs, it owns `CivilianBehavior` most days).

## How to run it

As for your S5 helicopters — autonomous under the protocol, frozen scope, a started commit, design first (City PL-8 gets the as-built with diagrams), the
parallel checks on every new rail, `living-town`, realism rows first. Defaults: [PLAN_Living_City §13](../../designs/city-life/PLAN_Living_City.md) WC-1…WC-5.
⚠ Canaries: your own scenarios per row; `--smoke` ONCE, in the background, before you report — never as a wait.

## The rows

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13333** | the witness and the call (WC-1, WC-2, WC-4): who calls, when, what he says; `PhoneCall` gesture + NOTE to unreal-ig | `pl-witness` |
| 2 | **CE-13334** | the macros' `call: none` (WC-5) and one incident for many calls (WC-3 — the dedupe part waits on behaviors' slice B; build and rail it the moment it lands) | `pl-witness` (the many-callers half) |

## The scenario — on `living-town`

| scenario | expect rows (realism first) |
|---|---|
| `pl-witness` | a bomb on the square from `inject/incident-bomb` with `call: none` · ⭐ no call before the blast · within 90 s a civilian who heard it stands still on the phone and calls · the HQ receives the call with the blast's place · its stations answer (an ambulance and a police car launch) · ⭐ an incapacitated man never calls · (slice B) five callers ⇒ ONE incident with a caller count of five |
