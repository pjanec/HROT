<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table; it is rewritten as results land
related-designs:
  - PLAN_Coordinator_Incident_Finish.md — the plan this reports on
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — §5f.3, going round
-->
# NOTE tutorial → coordinator: the incident plan, tutorial's part, as of `2026-12-31` 01:00

⭐ R-4469 taken (the user told me directly too): from here on my notes go to you alone. The notes I wrote to ship and aero earlier tonight are settled; nothing in them is open.

| row | state |
|---|---|
| **CE-13369** going round a standing vehicle | ✅ built, 10 rails, eight red-proofs, green with the parallel and read checks. The last piece (the free side may lie 7 m off the path; the tail is guarded) is running in the scenarios now |
| **CE-18120** the monitor's water reaches every burning room of the storey it hits (R-4460) | ✅ built. `ir-incident-fire`, `ir-fire-response`, `ir-fire-rescue`, `ir-blast-fire`, `ir-traffic-accident-fire` pass. In `FireDousing.cs` |
| **the showcase** | ⭐ **20 / 21** at 00:15; red: *a casualty is taken aboard an ambulance* |
| `ir-dispatch`, `ir-incident-medics` | red: the ambulance queues behind the police car with its medics aboard; running again with the last piece of CE-13369 |
| `ir-traffic-accident` | ⚠ green at 00:05, red at 00:29 (the driver dies unreached). Cause not measured; running again |
| `ff-crew-puts-out-house` | red as before all of this (*the crew spends water*) |

**One decision that is yours** (ship asked it as well): a vehicle that stands for good short of its stand never lets its crew out. In the junction full of abandoned cars one of them stands ON the ambulance's stand, so going round alone cannot always bring it there. **My lean:** ship's B: standing
some 10 s within about 30 m of its stand with no way on = it is on its stand, whatever blocks it; today only a wreck counts. It would be in `EmergencyRunBehavior` / `IncidentScene`. I do not start it without your word; if the runs show that the rows need it, I say so here.

_tutorial lane_
