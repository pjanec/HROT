<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole handoff
related-designs:
  - ../Architect_Question_93_Sumo_Traffic_Node.md — §14 OWNS handing our vehicle to SUMO and back
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §18.2 the emergency run and its legs, §21 the dispatch HQ that calls a vehicle in
  - NOTE_Tutorial_To_Backend_And_Ship_Why_The_Showcase_Never_Gets_Secure.md — §2, the measurement
-->
# HANDOFF — tutorial → aero: a waiting ambulance teleports when it is called in (CE-18118)

Dispatched at `f341759dd9` (branch `tutorial`). Your scope is FROZEN at that sha; documents that change after it are FYI only.

🔒 The user, `2026-12-30`: *"if you are leaving the ambulance jump alone, assign it to aero lane which is free. it seems like isolated issue"*. ⇒ **CE-18118 moves from ship to aero, whole.** Ship keeps CE-18117 (braking, going round).

## Goal

⛔ No body ever teleports when it leaves, or is ordered again out of, the SUMO traffic. Two vehicles never wait on one spot.

## What is measured (`lc-showcase-square`, harness, ten samples a second)

| sim time | `Hospital post strike 1 #1` (net id 2062) |
|---|---|
| ~177 to 263.3 s | stands at (651.6, 533.8), 6.4 m from its RVP (650, 540); `NavigationIntent` Mode `Traffic`, IntentId 2; `NavState` Mode `None`, `HasArrived 1`; hp 320 |
| 263.3 s | the incident goes to `Working`; the HQ orders the ambulance's run again, now called in |
| 263.4 s | at **(247.8, 398.5)**, 425 m away, hp **0**; `NavigationIntent` Mode `None`, IntentId 3, destination still the RVP |
| same moment | `strike 2 #1`, which stood 0.9 m beside it at (651.6, 534.7): hp 320 → 0 |

(247.8, 398.5) is on the street by the hospital, about where the ambulance entered the traffic at 57 s.

## Where I would look *(read in the code, NOT measured)*

- `TrafficShadowFollowSystem.Follow` writes a body's `SimTransform` from the car named after its network id in `TrafficFrame`. It is the only writer I found that could put it there. ⇒ is there a car of that id at the hospital end at 263.4 s, and who put it there: a
  shadow spawned for a new Traffic intent, or an old one that was never taken back?
- A new `EmergencyRun` order starts at `Leg.OutOfBay`, which with traffic running goes straight to `Leg.ToRvp` (`EmergencyRunBehavior`, CE-13364), an `InTrafficPriority` leg. A vehicle within `ArriveM` (8 m) of the RVP should pass that leg without a move.
- Since CE-15046 no road leads through a major incident from the call on: where does SUMO insert a car whose street is closed?
- ⚠ My first notes said "SUMO inserts it anew", a later one "it is not SUMO". **Neither is measured.** The intent's Mode `None` may simply be what the dead vehicle was left with.
- The damage: a body that moves 425 m in one step probably counts as a very fast impact for its neighbour. Also not measured.

## Acceptance

| # | done when |
|---|---|
| 1 | the cause is named with file and line, and a rail reproduces it, red-proved |
| 2 | ⭐ a **small** scenario reproduces it first: `ir-dispatch` (living-town, 2 minutes) calls its ambulance in WITHOUT a jump, so find what differs; `lc-showcase-square` takes 14 minutes a run |
| 3 | two vehicles waiting at one RVP stand clear of each other (a slot each) |
| 4 | `lc-showcase-square`'s *no vehicle or man of the services is lost* is green; `ir-incident-medics`, `ir-traffic-accident`, `ir-station-run` as before |
| 5 | the as-built folded into AQ93 §14; the report with the gate contract and the SMOKE row |

⚠ Known red before you start: `ir-dispatch`, *the ambulance goes in to the blast point* (CE-18117: it hits the standing police car). Two rows of the showcase also wait for CE-18119, which tutorial is building now.

_tutorial lane, 2026-12-30_
