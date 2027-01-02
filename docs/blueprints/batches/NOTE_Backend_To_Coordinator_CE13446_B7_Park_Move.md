# NOTE backend → coordinator: CE-13446 B-7 — the park move into a bay (G4) needs a turn-in curve

`2027-01-02` · CE-13446 (household trips, the behaviour half) · `pl-open-lot` ② · design: [Pattern of Life §8.5](../../designs/city-life/DESIGN_City_Pattern_Of_Life.md) ("G4 the park move — as built").

## Measured (design says X, the build does Y)

| | |
|---|---|
| **G4 says** | path to the bay's approach point, then a straight leg along the bay axis; ⛔ a manoeuvre planner "not needed for straight bays" |
| **built** | `MyBayPoints` (EQS: the granted bay's approach + centre) → order move to the approach → straight to the centre |
| **result** | Shopper 2: 0.05 m from the centre, **60–90° off the axis** (it lies along the aisle) · Shopper 1: tangles with Shopper 2 in the aisle, never parks |
| **why** | a car reaches the approach moving ALONG the aisle; the approach is 5.5 m from the centre (½ bay 2.5 + ½ aisle 3) — under a car's 90° turn. The premise "arrives aligned" is false |

## B-7 — how a car gets into a bay

The proven solution (robotics / games parking): a **Dubins / Reeds–Shepp** path — straight, an arc at the car's minimum turning radius, straight — planned from the car's own pose to the bay's pose (centre + axis), sampled into a trajectory the follower already drives (`CustomTrajectory`).

| | option | blast radius |
|---|---|---|
| **A ⭐ lean** | a **turn-in curve**: from where the car stands in the aisle, a set-up point past the bay on the aisle's far side, then one arc (min radius, `VehicleParams`) onto the bay axis and straight in; reverse-in the same shape backwards when the far side is too close. One new pure helper in the toolkit (`BayTurnIn.Plan(pose, bay, radius) → points`) + the park node writing it as a path | backend only · no new component · the follower unchanged |
| B | full Reeds–Shepp (all 48 words) | more code than straight bays need |
| C | widen the lot's aisle (OpenLots) so a straight leg is long enough | every lot's bay count shrinks; still not "aligned" on arrival |
| D | relax ② to "in the bay, any heading" | ⛔ a realism row (R-3130): a car parked sideways across a bay is not realistic |

Lean **A** — it is the smallest version of the proven solution that covers straight bays, which is all OpenLots derives.

## Meanwhile

① stays green; ② is two strict realism rows, red today. The `heading` cue's absolute form (`"yaw"`) is added to the checks grammar (rail `CE13446_Heading_Yaw_IsAnAbsoluteHeading`, red-proved). I go on with `pl-rush-hour` (no parking) while B-7 waits.
