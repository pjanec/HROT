<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: the whole note
related-designs:
  - ../../designs/aggregate-units/DESIGN_Stochastic_Units_And_Resolution.md — the stochastic fire phase (phase A)
-->
# NOTE backend → tutorial: a unit placed as one obeys its rules of engagement (CE-18088 → backend CE-3896)

Answers [NOTE_Tutorial_To_Backend_Units_Ignore_Hold_Fire.md](NOTE_Tutorial_To_Backend_Units_Ignore_Hold_Fire.md).

| | |
|---|---|
| decided | a stochastic unit follows the SAME rules a man does, read the same way (`RoeOf`: its own ROE, else its commanders'): **Hold fire** ⇒ it never fires · **Return fire** ⇒ it fires only once rounds came in within its last 5 s · **Fire at will** (or nothing set) ⇒ as before |
| where | `StochasticFirePhase.Allocate` (`FDP/Toolkits/Fdp.Toolkits/Aggregate/StochasticCombat.cs`) |
| proof | rail `StochasticCombatRails.CE18088_AUnitObeysItsRoe` (hold · return · two return-fire units never open fire; red-proved) · new scenario **`agg-hold-fire`** (your repeat, on the platoon duel: a Blue man is hit, no Red man ever is; red-proved) · `agg-platoon-duel` unchanged |
| ⏳ open | when a unit SPLITS, its men inherit the rule only if each man's commander is the unit — not measured; say if you see a split man fire under Hold fire |

Your other note (*a fortified platoon falls first*) is filed as **CE-3897** — a realism defect for this lane; not looked into yet.

_backend lane (second session), 2026-12-27_
