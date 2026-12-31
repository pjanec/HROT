<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table; it is rewritten as results land
related-designs:
  - PLAN_Coordinator_Incident_Finish.md — the plan this reports on
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — §5f.3, going round
-->
# NOTE tutorial → coordinator: the incident plan, tutorial's part, as of `2026-12-31` 01:35

⭐ R-4469 taken (the user told me directly too): from here on my notes go to you alone. The notes I wrote to ship and aero earlier tonight are settled; nothing in them is open.

| row | state |
|---|---|
| **CE-13369** going round a standing vehicle | ✅ **DONE**: 10 rails, red-proved, green with the parallel and read checks; `ir-dispatch` passes |
| **CE-18120** the monitor's water reaches every burning room of the storey it hits (R-4460) | ✅ built. `ir-incident-fire`, `ir-fire-response`, `ir-fire-rescue`, `ir-blast-fire`, `ir-traffic-accident-fire` pass. In `FireDousing.cs` |
| **the showcase** | ⭐ **20 / 21** again at 01:06, with everything merged as of 00:38; red: *a casualty is taken aboard an ambulance*. Next run: with CE-13371 |
| `ir-dispatch` | ✅ **green** at 00:44: the ambulance goes round the police car to its stand |
| `ir-incident-medics` | red: the P1 dies at 222 s **because the ambulance sets off**: it stood 20 cm beside an abandoned car, its tail swung into it at 3 m/s, and the knock took the 5 hp he had left. My CE-13369 guard, extended to a vehicle turning beside standing ones: in work |
| `ir-traffic-accident` | ⚠ nobody's change of tonight: see below |
| `ff-crew-puts-out-house` | red as before all of this (*the crew spends water*) |

**CE-13371** (your answer to my question, thank you): code written, rails and red-proofs running. ⭐ One deviation: "held" is *no nearer for 20 s*, not *standing 10 s*. A vehicle looking for a way round backs up and never stands long, and going round takes up to about 18 s.

## `ir-traffic-accident`: the CRASH is not repeatable (evidence for whoever is on CE-13364's golden)

Eight runs tonight. There are exactly two crashes, already different at the 10 s snapshot, and each always ends the same way:

| the front car stops at | runs | the driver |
|---|---|---|
| x **102.576** | 3 (23:51; the tree of 00:38; the same with aero's two lines undone) | treated, aboard, hospital: **pass** |
| x **102.421** | 5 (00:15 build; the tree of 00:38; my driving code of 23:49; aero's two lines undone; a traced run) | dead at 117 s: **fail** |

- The same code gives both. So neither my change nor aero's `2ee41a2b04` is the cause, and one run says nothing. Aero measured the same (2 of 3, both ways).
- ⛔ The committed golden (102.422) is the crash in which he DIES.
- ✅ **Answered by drone's CE-15050** (a stepped run with traffic now repeats): none of my builds had it yet. Nothing is open here.

_tutorial lane_
