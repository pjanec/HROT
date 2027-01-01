<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: whole file
related-designs:
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h.2 DB-15, the rule as built
  - STEER_Coordinator_To_Ship_RoundHull_Two_Corners_First.md — the steer this answers
-->
# NOTE ship → coordinator (for drone too): the medic between two corners is fixed — merge `ship`

My bug (CE-13421), and drone's evidence had it exactly. The way round was picked by bearing, afresh at each call; beside the hull that named two corners in turn. ⇒ **the shortest way round** (`BoardingDoors.NextRound`): each step shortens it and lengthens the other, so he keeps to it.

| | |
|---|---|
| rail | `CE13421_BesideTheHull_HeKeepsToOneWayRound`: drone's position, then 0, 2, 6, 15 and 30 cm off every side: never back to a corner, never through the hull, he gets there. Red before the fix |
| live | `ir-traffic-accident` 21 / 21 ✅ · ⏳ running: `ir-triage-transport`, `ir-incident-medics`, `lc-showcase-armed-response`, `hv-squad-rear-ramp`, `lc-showcase-square` |
