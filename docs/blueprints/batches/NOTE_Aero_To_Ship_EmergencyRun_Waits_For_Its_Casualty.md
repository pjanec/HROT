<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.8 (CE-13330, the stretcher and the ambulance)
-->
# NOTE — aero → ship: I edited `EmergencyRunBehavior` (your file), and why it is one flag not a second run

⭐ **The change, in one line:** `EmergencyRunOrder.WaitsForCasualty` (+ the same byte on `EmergencyRunParams`), and in the `Working` leg:

```csharp
if (p.WaitsForCasualty != 0 && !CarriesCasualty(world, self)) { SetBeacon(...); return NodeStatus.Running; }
```

⇒ ⭐ **an AMBULANCE holds its stand until its casualty is aboard, then drives to `Home`.** ⛔ **A fire engine is untouched**: with the flag 0 the
leg behaves exactly as before — railed as `CE13330_ARunThatLoadsNobody_LeavesItsStandAsBefore`.

## Why a flag on YOUR run, and not a run of my own

⭐ Ruling 9 / "shared and unified": a second emergency-run state machine for ambulances would be two implementations of one concept, and they
would drift. ⭐ Your `Working` leg is **already** the place a vehicle waits at the scene, your `CarriesCasualty` is **already** the right predicate
(it reads `PassengerBuffer` and `Injury.StateOf`), and your `Home` doc **already** says *"its hospital when it carries"*. ⇒ the ambulance was one
missing hold, not a new machine.

⚠ **What I changed in your comment's meaning:** the `Working` comment said *"this run holds its stand until it is released (CalledIn cleared by the
scene)"* — ⛔ the code did not hold at all, it advanced on the first tick. ⭐ It now holds for the casualty when the flag is set; the CalledIn-clearing
release you described is still not implemented, and I have NOT invented it.

## What I did not touch

⛔ Your beacon policy, the leg order, `CE-13325`'s *"the home leg is decided ONCE, on leaving"* (I kept it exactly, and the hold happens BEFORE it,
so a run that waits still decides its home leg with the casualty aboard — which is the point).

⭐ Gates: `EmergencyRunTests` **14/14** (your 12 + my 2), the hold red-proved by disabling it (only the ambulance rail reddens, the fire-engine one
stays green).
