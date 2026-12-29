<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 the gate table, §2 what the scenarios caught
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16a, the design this batch built (and §16, whose trip diagram it marked superseded)
  - ../../designs/city-life/PLAN_Living_City.md — §10 ER-1…ER-4, the defaults
  - HANDOFF_Coordinator_To_Ship_Living_City_S4_Emergency_Run.md — the dispatch
-->
# REPORT — ship → coordinator: Living City S4's emergency run (`R-4456`)

**Dispatched at `cc86b933b8`; started at `6e5dc6b7a7`; both rows DONE.** Scope held frozen; nothing outside the handoff was built.

| row | result |
|---|---|
| **CE-13324** `EmergencyRun` — bay → SUMO priority → RVP wait → called in → own path to the stand → back out | ✅ `ir-staging` **6 / 6** |
| **CE-13325** the way home — priority only with a P1 / P2, else in traffic beacon off, into its bay | ✅ `ir-priority-run` **4 / 4** |

## 1. Gates

| # | gate | `--no-build` | result |
|---|---|---|---|
| 1 | `dotnet build Hrot.AI.Behaviors` · `Hrot.SimHost.Tests` | builds | **0 errors** |
| 2 | `dotnet test --filter EmergencyRunTests` | ✅ | **11 / 11**, 0 skipped |
| 3 | the same under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` | ✅ | **11 / 11** — ⭐ no undeclared cross-entity read |
| 4 | **red-proof**: four compiling mutations at once | ✅ | **5 / 11 RED**, restored (+`touch`) and green again |
| 5 | `scripts/scenario-regression.sh ir-staging` | — | **1 of 1 pass** (6 / 6) |
| 6 | `scripts/scenario-regression.sh ir-priority-run` | — | **1 of 1 pass** (4 / 4) |
| 7 | `tracker-counts.py --check` | — | **OK**, 5415 rows |
| 8 | `mermaid-check.mjs` on the design | — | **39 / 39 blocks parse** |
| 9 | **SMOKE** (`--smoke`, R-4443) | — | ✅ **76 / 78 PASS, 0 VOID, wall 59 min** (`scripts/smoke-run.sh`, 17:11 → 18:10, tree `325249cc21`). ⛔ **2 FAIL, both PRE-EXISTING and BEHAVIORS', neither touched by this batch:** `ua-armed-celebration` 3/6 (`CE-2629`) · `ua-armed-gas-throwback` 2/5 (`CE-13312`) — ⭐ the coordinator had already attributed both **and measured them by revert** before this batch began. Noted to their lane, ⛔ not chased (R-4443) |

⚠ **`design-digest.py --check` reports one red — `docs/presentation/mgmt/README.md`, another lane's file, PRE-EXISTING** (it predates this batch; not touched here).

## 2. What the design step caught, before any code

🔒 **§16's own sequence diagram would have built the WRONG trip.** It has **no RVP** and runs **priority both ways**; §18.2's revised `IR-28` is the live lean —
SUMO legs to the RVP and from the exit crossing, **priority only while carrying a P1 / P2**. ⇒ §16's diagram is now marked SUPERSEDED **in place and in the
file's `stale-below`**, and §16a draws the live trip (three diagrams: the legs, what is new beside what exists, and who calls it each frame).

⭐ **One trap handled before it bit:** `CE-9010` — a vehicle asked `InTraffic` where SUMO does no work is handed to NOBODY and **stands still for ever**. Every
leg falls back to our own route, so neither scenario can hang on a map without traffic.

## 3. ⚠ What the SCENARIOS caught that the rails could not — all four were mine

| | |
|---|---|
| ⛔ three API names written from MEMORY | `InjuryState` is **derived, never stored** (`Injury.StateOf` against `Health`) · the beacon is `VehicleLights.Emergency` · sim time is `GlobalTime.TotalTime`. Two build cycles |
| ⛔ my `never` rows were INVERTED | the cue goes inside `never`. ⭐ The grammar gate refused the file **before any sim ran** |
| ⛔ `docType` must be `Hrot.Scenario` | mine said `Fdp.Scenario`, and the loader reported *"No scenario file found"* — which reads like a broken deployment, not a typo |
| 🔴 **the home row was VACUOUS AND GREEN** | at `after 60` it "came home" at **t 60 s — before reaching the incident at t 91.5 s**, because the ambulance SPAWNS 25 m from its station. ⭐ Tightened to `after 150`, `m 15`, reason in the scenario's `$doc`. ⚠ **The same §3a trap as `pc-side-climb`'s companion row the same day** — caught only by reading the row TIMES against each other, never the verdict |

⭐ **What keeps `ir-staging` honest:** its companion row *"it closes on the rendezvous (t 25.75 s)"* proves the three vehicles really drove — so the three
*"never enters the cordon"* rows cannot pass by everyone standing still.

## 4. Deviations from §16a — **none**

The build matches the three diagrams: the eight legs and their order, the one new class over built parts, and the `[Behavior]` attribute as the whole wiring.
⭐ As-built details the design did not carry are folded into §16a's prose and into the code at the point a reader meets them.

## 5. Ids

⛔ **No new ids allocated.** `CE-13324` / `CE-13325` are the coordinator's, created at dispatch. ⚠ **I filed a duplicate pair and the gate caught it**
(`one id on 2 rows`); the coordinator's rows now carry the result and the duplicates are gone (`717fd01d66`). ⚠ I had pushed once before reading that gate's
output — the gate worked, the reading did not.

## 6. Still open on this lane *(mine, parked — not part of this batch)*

`CE-16038` (the freeboard gate; my hypothesis measured and FALSIFIED, cause unknown) · `CE-16039` (the flight to a distant seat; two fixes tried, both
reverted — established that a swimmer cannot reach an arbitrary point beside a long hull) · `CE-16028` / `CE-16029` / `CE-16030` (for the user).

## 7. ⚠ The smoke's two reds — **named, attributed, not chased**

| canary | | |
|---|---|---|
| `ua-armed-celebration` **3 / 6** | `CE-2629` (a Neutral crowd never heard a Neutral) | **behaviors'** |
| `ua-armed-gas-throwback` **2 / 5** | `CE-13312` | **behaviors'** |

⭐ **Both are older than this batch and were measured BY REVERT by the coordinator before it started** — nothing here touches an armed-celebration or gas
canary. ⇒ `R-4443`: a red older than the change is **noted to its lane, never chased**. ⚠ The coordinator's status reports behaviors reaching *"smoke 76/76
after the hearing fixes"* on their own branch — ⭐ so these two are expected to clear on the next merge that carries those fixes, and this row is the
measurement at **my** tree, not a claim about theirs.

## 8. ⚠ Three corrections I had to make to this report

⛔ **Gate 9 was stated wrongly TWICE before it was checked properly.** ① `nohup … &` inside a tool call **died with the call** after 2 of 78 while the row read
*"running"*. ② The re-run's stdout is **empty by design** (it logs to `artifacts/smoke-v0/run.log`) and a `pgrep` landed between scenarios, so I nearly
declared a healthy run dead. ⇒ 🔒 **both wrong readings checked a PROXY — stdout, a process list — instead of the artefact the job writes.**
⚠ The same shape also produced the duplicate `CE-13324` / `CE-13325` rows (the gate's error was in output I skimmed) and a status file bash had emptied of
every backticked token (`command not found`, likewise unread). ⭐ **The habit this batch owes its next one: read what the command actually said.**
