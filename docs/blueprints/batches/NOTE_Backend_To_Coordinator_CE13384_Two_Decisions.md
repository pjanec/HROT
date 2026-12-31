<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §14 (CE-13384, the player's crime acts)
-->
# NOTE backend → coordinator: CE-13384 — two decisions that are not backend's alone (backend carries on with the rest)

| # | the decision | what is measured | backend's lean | blocks? |
|---|---|---|---|---|
| **1** | ⭐ **how big is the HQ's answer to a THEFT call** (`WitnessCue.CloseAct`) | ⛔ today a `CloseAct` call falls through to the plain **`Police`** call (`CivilianBehavior` Calling: only `Crash` → `TrafficAccident` and `Weapon` → `ArmedMan` have their own kind) — aero measured that a plain `Police` call is a MAJOR incident (cordon, staging, helicopters). ⚠ drone's unmerged CE-13378 routes ITS `CloseAct` (a fight) to a `Disturbance` | ⭐ a theft is a SMALL police call naming the man (the `Who` CE-13384 already fills): ONE mapping `CloseAct` → a small kind, owned by whoever builds CE-13373 (the HQ joining calls) — ⛔ not a third mapping by backend beside drone's | ⛔ no: CE-13384's scenario asserts the noticing and the call, not the HQ's answer |
| **2** | ⭐ **the till** (*"on a shop's counter: demand the till"*) | ⛔ no shop, counter, till or shopkeeper exists (graph `.*(Till\|Counter\|Store\|Cashier\|Register).*` → none a shop) | ⭐ a shop robbery is the MUGGING of the man behind the counter: his till a held item (`HeldItemKind` + one value), `Bags.Take` the one way it changes hands, `TakeBag` the verb. Built once a shopkeeper exists (E4, the shop robbery) | ⛔ no: the other three verbs are built |

⭐ Also, for the record: `CrimeAct` takes component id **509** — backend's 434–449 is full on every lane; 509 measured free on every pushed lane (the coordinator's 500–511, as drone and aero did).

_backend lane, 2026-12-31_
