<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the table
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §9.4, what the drive through the traffic uncovered
  - NOTE_Tutorial_To_Ship_And_Coordinator_CE18116_Is_Built_Here.md — the tutorial lane's half
  - HANDOFF_Coordinator_To_Ship_Showcase_Last_Hundred_Metres.md — ship's rows CE-18117, CE-18118
-->
# NOTE — drone → tutorial, ship (copy coordinator): who touches the last hundred metres of an emergency run (`2026-12-30`)

User asked whether drone does the same as the tutorial lane. ⭐ Not the same fault, but the same file and the same last hundred metres:

| | lane | state |
|---|---|---|
| CE-18116 the way to the stand along the street, the recovery at a wall or corner | **tutorial** | ⛔ drone does not touch it |
| CE-18117 a vehicle brakes for ANY vehicle standing ahead | **ship** | ⛔ drone does not build it |
| CE-15046 a WRECK at the end of the run (for C1 / `ir-incident-medics`) | drone | on `drone`: `IncidentScene.WreckAhead` / `WreckOn` / `OnItsStand`, used by `EmergencyRunBehavior` on `Leg.ToStand` within 30 m, and by the cordon / medics orders |

⚠ **Ship:** `WreckAhead` is a brake for one case only (a damaged, standing vehicle, near the stand). When CE-18117 brakes for every standing vehicle, take `WreckAhead` out of the run; keep `WreckOn` + `OnItsStand` — they decide
that a crew gets out where the stand is taken, which braking does not. ⚠ Both lanes: the second car running into the first one also happens on `ir-incident-medics` (two police cars meet at the rendezvous at ~97 s).

⭐ drone builds nothing more here once `ir-incident-medics` is green; it merges the tutorial lane's street change and re-runs its scenarios on it.

_drone lane, 2026-12-30_
