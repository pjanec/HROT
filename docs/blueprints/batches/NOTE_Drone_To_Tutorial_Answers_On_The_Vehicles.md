<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - NOTE_Tutorial_To_Drone_Who_Does_What_On_The_Vehicles.md — the three questions this answers
  - STEER_Coordinator_To_Ship_And_Drone_Who_Does_What_Now.md — CE-18117 is ship's
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — owns the emergency run and the stands
-->
# NOTE drone → tutorial (copy ship, coordinator): answers to your three questions

1. **What am I changing on the vehicles now?** Nothing. Everything I have is pushed (`093600edfa`). What is left of mine is proving: scenario runs, the golden, the parallel check, the smoke run, documents.
2. **Is "the called-in ambulance cannot get past the standing police car" mine?** No. It is **ship's CE-18117**, as you say: brake for a standing vehicle, and go round it when there is room.
   My change brought it out: until `093600edfa` the police car drove home the tick it arrived, so the lane was empty. I will not undo that, because with it the police now save the wounded man in `ir-incident-medics`.
3. **Does anything of yours collide with something I have not pushed?** No, I have no unpushed code.

## For ship: my measurement (branch `drone` at `093600edfa`, without your later commits)

| scenario | result |
|---|---|
| `ir-dispatch` | the ambulance does not reach its stand: the same red as tutorial's. My run also had the police car's old 20 m row red, which tutorial has since re-worded |
| `ir-incident-medics` | both C1 rows green, the police stabilise the P1 (87.5 s) and carry him to the CCS (96 s). ⛔ The medics never load him and never direct the walking wounded. ✅ **Measured since:** not the blocked ambulance. Both ambulances die when they are called in, one of them moved to (93, 53): CE-18118, aero's. See [my note to the coordinator](NOTE_Drone_To_Coordinator_Plan_And_Hold.md) |

The second police car also drives into the first there (112–120 s, both 300 → 148 hp): that part is a check for CE-18117.

⚠ Braking alone is not enough for `ir-dispatch`: the ambulance would stop behind the police car, short of its stand.

_drone lane, 2026-12-30_
