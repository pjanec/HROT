<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 — the open decision
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16b, the FireResponse play this blocks a scenario for
  - HANDOFF_Coordinator_To_Ship_Living_City_S4_Fire_Response.md — the dispatch
-->
# DECISIONS — ship lane

## 1. 🔴 OPEN — `ir-fire-rescue` cannot be staged: **nothing can light a fire without killing the man it traps** *(`CE-13332`, `2026-12-29`)*

⭐ **`CE-13332`'s CODE IS BUILT AND RAIL-PROVED** (`FireResponseTests`, 3 rails, 2 of 3 red under compiling mutants). ⛔ **Only its SCENARIO is blocked**,
and the block is in the content, not in the feature.

### What was measured

| # | measurement | consequence |
|---|---|---|
| ① | **`FireState` is `[DataPolicy(NoScenario)]`** (`HeatSource.cs:92`) | ⛔ a fire can **never** be authored in a scenario — it must be LIT by something |
| ② | **Exactly one thing lights a room:** a warhead with `IgnitesWithinM > 0` (`AreaEffectSystem.cs:80`), and the only one is the **8 kg explosive charge** (`MunitionTkbCatalog.cs:169`, `ChargeIgnitesWithinM = 10`) | ⛔ there is no gentler ignition source in the catalogue |
| ③ | **That charge kills the man it is meant to trap** — measured FOUR ways on `ir-blast-fire` / `ir-fire-rescue`: 2.8 m and 16 m on the ground, and **upstairs at z 4**, at both 15 hp and **100 hp**. Dead every time | ⛔ and **the dead are not casualties**, so there is nobody to rescue |

⇒ 🔒 **A LIVING casualty beside a scenario-started fire is not stageable today.** ⚠ The three rows that need one (*"a crew goes in before Working"*,
*"carried out by firefighters"*, *"no medic enters the danger"*) therefore cannot be written against a real run — ⛔ not because the play is wrong, but
because the scenario cannot make the situation.

### ⭐ My lean — **a small incendiary in the catalogue**, not an engine change

⭐ Add a munition/charge variant with the **same `IgnitesWithinM`** and a **tiny blast injury radius** — a molotov or a smouldering source. ⭐ It is
**catalogue content**, not engine work, and it makes every future fire-rescue scenario possible, not just this one.
⛔ **Rejected:** authoring `FireState` (its `NoScenario` policy is deliberate — a fire is derived state, and `CE-16029` already records what a
non-saveable component does when a scenario tries to carry one) · ⛔ placing the man outside the blast (he is then outside the fire's 15 m danger too,
so there is no rescue to make) · ⛔ a Trigger that wounds him after the burst (he is already dead by then).

⚠ **Whose:** the catalogue is **backend's**. ⛔ Adding it here would be outside this batch's frozen scope. ⇒ **Noted for the coordinator to route.**

### What I did instead, rather than wait

⭐ `ir-blast-fire` carries the **response** half and **passes 9 / 9** (backend's six rows untouched) — the commander runs the play, the engine is **not**
set to work before the house is alight, and **is** once it is. ⭐ `ir-fire-rescue` is committed with its rows as the specification they are, and is
**expected red until a fire source exists**; its description says so in its own words.
