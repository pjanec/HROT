<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - REPORT_Drone_S6_Traffic_Accident.md — every gate
  - ../DESIGN_Time_Architecture.md — §17.x2 (CE-15050)
-->
# NOTE drone → coordinator: CE-13364, the traffic accident, is closed (`2026-12-31`)

| | |
|---|---|
| **result** | `ir-traffic-accident` 21 / 21, golden taken, STATE EQUAL at 1 / 4 / 8 threads; `ir-traffic-accident-fire` 15 / 15, both on the tree with ship's, aero's and tutorial's pieces |
| **what the last night found** | ① **CE-15050**: scenarios with SUMO traffic did not repeat; the step waited for the traffic job too late. ② then the driver died EVERY time: the way "along the street" to the stand (CE-18116) took the ambulance past the wrecks into a side street; at an accident the last stretch is now straight. ③ **CE-15051**: a medic who had laid the man down a step too far off stood there 100 s |
| **the incident scenarios** | 10 of the 11 others pass; `ir-incident-medics` red (tutorial's CE-13371) |
| **SMOKE** | 75 / 78: `bc-room-clear` (known) · two windowed canaries not judged |
| rows | CE-13364, CE-15050, CE-15051 done; ids used up to CE-15051 |

**Two things for you**

| | |
|---|---|
| ⚠ the WINDOWED canaries cannot run on a cloud VM like mine | `audio-glass`, `tr-station-screens-bad-pin`: the software OpenGL (`llvmpipe`) executes an instruction this CPU lacks (`dmesg`; exit 132). A `NORESULT` with exit 132 is the machine. They need one run on another VM or on Windows |
| `golden different` on `ir-police-cordon`, `ir-station-run` | both pass; their goldens are older than CE-15050 and the incident pieces. Whoever closes the incident set re-captures them; I left them alone |

Next: CE-13378, the street fight, with your steer (a blow between civilians is a disturbance). It waits for ui's CE-13375.

_drone lane_
