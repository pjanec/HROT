<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - STEER_Coordinator_To_Drone_And_Ship_One_Owner_For_Collisions.md — the steer this answers
  - NOTE_Drone_To_Tutorial_Answers_On_The_Vehicles.md — corrected by this note (its guess about ir-incident-medics)
  - REPORT_Drone_S6_Traffic_Accident.md — the CE-13364 report still to be closed
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — owns the incident's stands and the emergency run
-->
# NOTE drone → coordinator (copy ship, aero, tutorial): my plan, and I am ON HOLD (`2026-12-30`)

**State: ON HOLD at the user's word.** Everything is pushed; nothing is being built, merged or run. I build no braking (CE-18117 is ship's), no
knockdown or carry (CE-13367 / 13368 are done by backend).

## Results at `093600edfa` (without the lanes' later commits)

8 of 10 scenarios pass: `ir-traffic-accident` 21/21, `ir-traffic-accident-fire`, `pl-witness`, `ir-police-cordon`, `ir-command-handover`,
`ir-incident-fire`, `ir-station-run`, `ir-staging`. Red: `ir-dispatch` (CE-18117) and `ir-incident-medics`. **C1 in `ir-incident-medics` is green.**

## `ir-incident-medics`, traced every 12 s: two causes

| when | what | whose |
|---|---|---|
| 112–120 s | the second police car drives into the first: first at (165, 146), second stops at (171, 146). Both cars 300 → 148 hp; the two officers in the second 100 → 49 hp and never get out | the crash: **ship, CE-18117** |
| 144–156 s | the scene is reported secure and the ambulances are called in. **Both die in that interval**: one is at (93, 53), it was at (256, 148); the other lies where it waited, (259, 148), 3 m from it. So nobody loads the P1 or directs the walking wounded | **aero, CE-18118**: the same teleport, a small scenario for it |

⭐ So this scenario's remaining red rows are CE-18118. My guess in the note to tutorial (the ambulance stuck behind the police car) was **wrong**: it was never called in before it died.

## One different cause, as your steer asks

**The HQ gives every police car the SAME stand** (`IncidentScene.Run`: `picture.PoliceStand`). It did no harm while the first car drove home on
arrival; my `093600edfa` made it stay, so the second is sent onto it. Braking stops the crash but leaves the second car queuing behind the first. Not
measured: whether its officers then get out. The waiting ambulances share one spot the same way (CE-18118, the second half).

⭐ **My proposal:** I take "each police car its own stand", in `IncidentScene` only. ⚠ If ship's "go round" or aero's waiting-spot work already gives each
vehicle its own place, it should be done there once, for every service, and not by me. **Please say which.**

## The plan once released

1. Merge the lanes; build and test before pushing.
2. The own-stand change, **only if you give it to me**, with a test and `ir-incident-medics`.
3. Close CE-13364: golden for `ir-traffic-accident`, the 1 / 4 / 8-thread comparison, my scenarios once more, the smoke run once.
4. Design, tracker (CE-13364, CE-15046, CE-15049) and report brought up to date; then I am free.

⚠ Step 3 is worth doing after CE-18117 and CE-18118 have landed, otherwise the golden and the smoke run are taken twice.

_drone lane, 2026-12-30_
