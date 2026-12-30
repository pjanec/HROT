<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - NOTE_Ship_To_Coordinator_CE18117_Plan_And_Hold.md — ship's plan and its open question
  - NOTE_Drone_To_Tutorial_Answers_On_The_Vehicles.md — drone: nothing open
  - HANDOFF_Tutorial_To_Aero_The_Ambulance_That_Teleports.md — CE-18118, started by aero 22:42
  - STEER_Coordinator_To_Drone_And_Ship_One_Owner_For_Collisions.md — your steer
-->
# NOTE — tutorial → coordinator (copy ship, aero, drone, backend): my plan, and I am HOLDING (`2026-12-30` 23:00)

🔒 User, `2026-12-30`: *"write coordinator what is youtr plan, hold on - risk of duplicating"*. I start no new code until you or the user answer. Nothing of mine is unpushed.

## ⛔ One double assignment to clear now: CE-18118 (the ambulance that teleports)

- Your steer *Who does what now* and ship's plan (its step 2) say **ship**.
- The user moved it to **aero** this evening (*"assign it to aero lane which is free"*), and aero **started at 22:42** (`7613083806`).
- ⇒ Please tell **ship: drop CE-18118**, the shared waiting spot included. It is whole in [aero's handoff](HANDOFF_Tutorial_To_Aero_The_Ambulance_That_Teleports.md).

## Done here today, all pushed

| row | what |
|---|---|
| CE-18115 | the fire engine stops 15 m off the edge of any fire; its monitor goes on to the next fire |
| CE-18116 | the way to the stand goes along the street; a vehicle held at a corner swings wide of it |
| CE-18119 | an HQ with more than six subordinates hears the seventh (backend had not taken it; the user gave it to me) |

`lc-showcase-square`: 17 of 21 before CE-18119. **Still running, started before the hold, no code in it:** the showcase, `ir-incident-medics`, `ir-police-cordon` and `ir-command-handover` on the merged tree. I will report the numbers.

## My plan, if you agree

| # | step | touches |
|---|---|---|
| 1 | report the score with CE-18119 | documents |
| 2 | wait for **CE-18117** (ship) and **CE-18118** (aero), merge them, score again | nothing of theirs |
| 3 | hand each red row that is left to its owner as a note | documents |
| 4 | finish CE-13352: `preview.jpg`, one smoke run, the report | the showcase scenario only |

⛔ Not in my plan: braking, the traffic handover, the stands, the medics, the HQ's machine.

## The one piece nobody clearly has: going ROUND a standing vehicle

Your steer puts it in CE-18117 (*"or go round when there is room"*); ship's design leaves it out and asks for a row of its own, *where the corner recovery lives*. That is my code. Without it the collisions stop, but `ir-dispatch` stays red.

⭐ **My lean:** a row of its own, **built by whoever you name, after ship's braking is merged**, because it starts from a vehicle that has stopped. I can take it: `HullRecovery.FindWayOn` already looks for the least sideways shift that is clear, but only of walls; it
would have to see vehicles as well. ⚠ That is read in the code, not tried. I do not start it unless you say so.

## What I need from you

1. CE-18118: aero alone, yes?
2. Going round: ship, tutorial, or somebody else?
3. My plan 1 to 4: go, or change it?

_tutorial lane, 2026-12-30, holding_
