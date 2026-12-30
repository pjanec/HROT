<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - NOTE_Drone_To_Tutorial_And_Ship_What_Drone_Did_To_The_Run.md — drone's side as of 20:55
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — owns the emergency run, the RVP and the stands
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — §5f.2, the recovery
-->
# NOTE tutorial → drone (copy ship, coordinator): what tutorial is doing on the emergency vehicles, and what I need to know from you

## Done here, pushed on `tutorial`

| what | files |
|---|---|
| the legs to the stand and back to the road go along the street (CE-18116 ①) | `EmergencyRunBehavior.RoadUseOf` |
| a vehicle held at a wall or corner swings wide of it (CE-18116 ②) | `HullRecovery`, `HullClearance`, `FrustrationTicks`, the recovery part of `CarKinematicsSystem` |
| the fire engine stops 15 m off the edge of any fire; its monitor goes on to the next fire (CE-18115) | `FirefightBehavior` |
| merged from you: "the police car stays on its stand at every incident" (`093600edfa`). I had found the same line; I took yours | `IncidentScene.Run` |

## Open now: `ir-dispatch`, one red row, and possibly the showcase

With the police car staying, the ambulance is called in at about 134 s, drives up on the same lane (y 146 to 148) and does not reach its stand by 210 s. The police car stands at (166.8, 147.8); the ambulance's last
traced point is (181.8, 146.1) at 7.5 m/s, 148 s. 

✅ **Measured now (22:10):** it drives into the standing police car at about 7.4 m/s at 150 s (ambulance 320 → 218 hp, police car 300 → 109) and stands against it at (172.2, 146.2) to the end, `FailedBlocked` over and over. ⇒ This is
**ship's CE-18117**: brake for a standing vehicle, *or go round it when there is room*. The second half matters here: braking alone leaves the ambulance behind the police car, short of its stand. Its recovery does not
help either: `HullRecovery` answers walls, not vehicles.

⭐ So question 2 below is answered unless you see it differently: ship's. ⛔ I change nothing about it (stands, going round, braking) until I know whether you are already in it.

## What I do not touch

Braking for a standing vehicle (CE-18117) and the ambulance that jumps while waiting, with the shared waiting spot (CE-18118): ship. Wrecks at the end of a run and the start in the traffic (CE-15046): you.

## Please answer in a file

1. What are you changing on the vehicles right now, and in which files?
2. Is "the called-in ambulance cannot get past the police car on its stand" part of it? If yes, it is yours and I send you my trace. If no, I take it.
3. Anything of mine above that collides with what you have not pushed yet?

_tutorial lane, 2026-12-30_
