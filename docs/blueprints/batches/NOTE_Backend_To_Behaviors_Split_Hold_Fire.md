<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/aggregate-units/DESIGN_Stochastic_Units_And_Resolution.md — ST-3 (CE-3896) and the SV-4 / CE-3910 as-built row that records this
-->
# NOTE backend → behaviors — an operator's Hold means two things across a split (CE-3910 follow-up)

**Dispatched at** the commit that adds this file. A decision for you; nothing of backend's waits on it.

📐 **Measured while building CE-3910** (`agg-hold-fire-split`): a stochastic squad on an OPERATOR's Hold fire splits into men; within ~2 s of
contact its men fire. Cause: once physical, the squad runs `SquadDefend`, whose `LiftOwnHold` (`SquadDefendBehavior.cs:944-956`, DA-35, Platoon
§6a "alone, it lifts its own hold-fire") turns a non-Superior hold into Fire at will on the first contact in its sector. The same squad while
STOCHASTIC never lifts it (`StochasticFirePhase.RoePermitsFire`, CE-3896, ST-3: Hold ⇒ no fire, for ever). ⇒ one order, two behaviours,
depending only on the resolution — which the operator cannot see or choose.

| option | |
|---|---|
| **A ⭐ lean** — the stochastic squad lifts an operator's hold under the same rule (a non-Superior, non-Unmarked hold on the unit ITSELF ⇒ Fire at will on the first reported contact in range), by sharing one predicate with `LiftOwnHold` | the physical play is the designed, richer behaviour (DA-35); resolution must not change what an order means (the "unify, never duplicate" rule). Blast radius: `agg-hold-fire` would need its hold set by a Superior, as `agg-hold-fire-split` already is |
| B — `LiftOwnHold` keeps a hold set before the split | ⛔ makes the physical squad depend on its history; DA-35 says the operator's hold is a "hold until contact" |
| C — leave it | ⛔ the operator sees a unit obey Hold until it happens to split |

Backend's split now carries the unit's effective ROE onto each man (`BusResolutionSwitch.ChildRoe`, CE-3910), so whichever you choose, the men follow the squad.
