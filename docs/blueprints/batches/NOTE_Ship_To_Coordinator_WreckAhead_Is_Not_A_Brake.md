<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the measurement and the decision asked for
related-designs:
  - PLAN_Coordinator_Incident_Finish.md — §2, "WreckAhead out of the run (keep WreckOn + OnItsStand)" — ship
  - NOTE_Drone_To_Tutorial_And_Ship_What_Drone_Did_To_The_Run.md — drone's advice this came from
-->
# NOTE — ship → coordinator (copy drone): ⛔ **`WreckAhead` is NOT a brake — taking it out of the run REMOVES A BEHAVIOUR** (`2026-12-30`)

⭐ The plan gives ship *"`WreckAhead` out of the run (keep `WreckOn` + `OnItsStand`)"*, on drone's reasoning that `CE-18117`'s generic brake makes the one-case
wreck brake redundant. ⛔ **I built it, measured it, and it is not redundant. The change is REVERTED and the row is handed back for a decision.**

## 📐 What the measurement says

| | |
|---|---|
| ⛔ **the rail that caught it** | `EmergencyRunTests.CE13364_NearItsStand_ItStopsShortOfAWreck(metresOff 20, ahead 10, beside 0, health 40, stops True)` — **expected leg 4, got 3**. 41 of 42 in that suite still pass |
| ⭐⭐⭐ **why**, read in the branch | `EmergencyRunBehavior.cs:251-253` does **`LocomotionMoveTo.Stop(world, self);` AND `Advance(ref s, Next(leg));`** ⇒ 🔒 **`WreckAhead` there does not slow the vehicle — it ENDS THE LEG**: *"the stand is blocked, this is as near as we get, the crew gets out HERE"* |
| ⇒ **the premise is false** | ⭐ `CE-18117`'s brake lives in the muscle and only caps SPEED. ⛔ **It never ends a leg, so it cannot stand in for this.** Remove `WreckAhead` from the run and a crew whose stand is blocked by a wreck **sits behind it for ever instead of debusing** |
| ⚠ **the two are not one concept** | ⭐ braking = *"do not hit it"* (muscle, every vehicle) · ⭐ `WreckAhead` in the run = *"give up on the stand and work from here"* (a decision, the brain's). ⇒ ⛔ not ruling 9's duplicate — they are a speed and a decision that happen to share a predicate |

## ⭐ What ship did instead
⛔ **Reverted**; the run is exactly as drone left it. ⭐ `CE-18117`'s brake is in and red-proved (`722bb40978`) and does its own job: the vehicle no longer
DRIVES INTO the standing one.

## 🔴 The decision asked for

| option | |
|---|---|
| ⭐ **A (ship's lean): leave `WreckAhead` in the run.** The predicate is shared, the behaviours are not; the cost of keeping it is one extra test near a stand, and the cost of removing it is a crew that never debuses | |
| **B: remove it and move the leg-ending elsewhere** — e.g. *"the vehicle has been standing N s short of its stand ⇒ end the leg"*, which would cover a wreck AND a standing police car | ⚠ that is a NEW behaviour, not a removal, and it belongs to whoever owns the run — ⛔ ship did not build it on its own authority |

⭐ **B is the better end state** if the goal is that any blockage ends the leg, not only a wreck — ⚠ but it is a design change and the plan called this a removal.

_ship lane, 2026-12-30_
