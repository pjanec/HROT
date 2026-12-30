<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the gate table, then the findings
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16b (FireResponse, as-built)
  - docs/designs/weapons/DESIGN_Flame_Weapons.md — §9.8a (the same-side rule, SUPERSEDED)
  - docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md — §6.2 (the hand line, unchanged)
  - docs/designs/city-life/PLAN_Living_City.md — SP-3 (the engine stand, as-built + the deviation)
  - docs/blueprints/batches/DECISIONS_Ship.md — §1–§4a, the measurements
-->
# REPORT — ship: `CE-13349` incendiary + `CE-13350` the house goes out (`2026-12-30`)

| row | state |
|---|---|
| **`CE-13349`** a small incendiary | ✅ **DONE** — it lights a room and the man 6.5 m away lives |
| **`CE-13350`** water outside / stand at 15 m / the monitor's aim | ✅ **DONE** — **the house goes OUT** |
| **`CE-13331`** `FireResponse` | ✅ DONE · **`CE-13332`** rescue first | 🟡 4/5, the carry row moved to **drone** (same question as their `CE-15038`) |
| **`CE-13348`** hospital admission | 🟡 rail-proved 6/6, its scenario red — [DECISIONS_Ship §2](DECISIONS_Ship.md) |

## Gates

| gate | result |
|---|---|
| `dotnet build` Hrot.Core · Fdp.Toolkits · Hrot.AI.Behaviors · their test projects, `--no-restore` | 0 errors |
| `Hrot.Core.Tests` (the catalogue's own, whole suite) | **535 / 535** |
| `Fdp.Toolkits.Tests` — Fire + Hose + Eqs + Stand, `--no-build` | **851 / 851** |
| `Hrot.SimHost.Tests` — Firefight + FireResponse + EmergencyRun + Hospital + SquadManeuver | **562 / 562** |
| `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`, the fire suites | green |
| mutants, all **compiling**: the same-side block restored · `OutsideFace` → centre · the charge's blast radii back · `Seconds` 0 | **4 / 4 RED** |
| `ir-blast-fire` (backend's, restored) · `ir-fire-response` (new) | **6 / 6** · **7 / 7** |
| `ir-staging` · `ir-priority-run` · `pc-side-climb` | 6/6 · 4/4 · 4/4 |
| `fw-fire-engine-monitor` · `fw-hose-douses-house` (T-1, the water path's own) | PASS · PASS |
| `tracker-counts.py --check` · `rulings-check.py` · `mermaid-check.mjs` | OK (5462 rows) · **910 / 910** · **55 / 55** |
| `design-digest.py --check` | ⚠ 3 reds, all `docs/projects/FDP/**` from the coordinator merge (`CE-13274`) — ⛔ not files I touched |
| **SMOKE** (R-4443) | ✅ **77 / 78 PASS, 0 VOID, 62 min** (tree `e5deec1a90`). ⭐ The one red, `ua-rpg-window` 4/5, is **PRE-EXISTING**: the same row fails at the pre-batch base `706b850284` in a clean worktree |

## The findings worth keeping

| | |
|---|---|
| ⛔⛔ **my "fire engine" was an AMBULANCE** | `Truck_Ambulance` is **176**, `Truck_FireEngine` **170**. An ambulance takes a `Firefight` order and drives there, so *ordered*, *arrived* and *in reach* all passed while it never fired. ⚠ **I eliminated six causes by measurement before checking the one number that defines the entity** |
| ⛔⛔ **hand-written order json, TWICE** | `FirefightJson` sent `"Target":[x,y,z]` where `Target` is a `PointLink`; `CarryJson` sent a bare int where an `EntityLink` was wanted. ⇒ 🔒 **serialise the DTO** (`SupportCommandBehavior:260`) |
| ⭐⭐ **`exists` and `health` do NOT see a passenger** | two of my rows were vacuous green. The honest observable is `aboard` → not `aboard`. Noted to aero and drone |
| ⭐ **R-3130 in practice** | a working fire service put the fire out at 31 s, so backend's *"spreads up the stair"* (34.25 s) could not fire. ⛔ The behaviour was not bent — the two claims got one scenario each, with a NOTE to backend |
| ⭐ **a drifted constant deleted, not synced** | the EQS template's `MonitorStreamMps = 32f` against the catalogue's 24.3: its only user was the filter this row drops |

## ⛔⛔ A correction I owe the record — FOUR claims of mine were wrong, and ONE malformed cue caused three of them

⭐ `ir-fire-rescue`'s survival row read `{"on":"health","is":"alive"}`; the `health` cue takes **`below`**, a fraction of max. ⇒ it never meant what its
name said, and the grammar gate did not catch it.

| I claimed | truth |
|---|---|
| *"4 / 5, the man survives"* (`edfad6514a`) | ⛔ the row was never a true green |
| *"the man dies again — a regression"* | ⛔ **withdrawn**: he was always alive |
| *"the cause is a stale binary"* | ⛔ **a guess, and wrong** — it was the cue. ⚠ I offered a mechanism I had not measured, inside a note correcting myself |
| *"§1's premise is suspect"* | ⛔ **over-corrected**: re-measured, it HOLDS (charge ⇒ dead at t 3.25 s, incendiary ⇒ alive) |

⭐ **The habit that found it, worth keeping:** run the scenario with the CAUSE REMOVED — the row still failed with **no incendiary in the scenario at
all**. ⇒ 🔒 **a cue row that cannot be red-proved is not evidence.**

## ✅ HAND-BACK `2026-12-30` — **every row green, SMOKE 78 / 78**

| | |
|---|---|
| ⭐⭐ **SMOKE** (R-4443), tree `d3e5902d6c` | **78 / 78 PASS, 0 FAIL, 0 VOID, 50 min** (10:43 → 11:33) |
| ⚠ **and `ua-rpg-window` passed this time** | it was the lone red of the earlier run (and red at the pre-batch base too) ⇒ 🔒 **it is FLAKY, not broken** — ⭐ worth a `FlakyFact` mark by its owner rather than chasing. ⛔ I did not mark it: it is not mine |

| row | proof |
|---|---|
| **CE-13349** a small incendiary | `Hrot.Core.Tests` 535/535; premise re-measured (the 8 kg charge kills at t 3.25 s, the incendiary does not) |
| **CE-13350** water outside · stand 15 m · the monitor's aim | `ir-blast-fire` 6/6 · `ir-fire-response` 7/7 — **the house goes OUT** |
| **CE-13331** FireResponse · **CE-13332** rescue first | `ir-fire-rescue` **5/5** |
| **CE-13348** hospital admission | `ir-hospital-admission` **5/5**; it had been admitting the CREW |
| **CE-13354** the dead to the hospital | `ir-dead-to-hospital` **3/3** |
| backend's type-632 NOTE | `EntityTypeCatalogTests` **54/54** |
| rails | `HospitalAdmission`+`EmergencyRun` 22/22 · `CasualtiesGenerator` 9/9 · `Fdp.Toolkits` fire suites 851/851 · all red-proved by COMPILING mutations |
