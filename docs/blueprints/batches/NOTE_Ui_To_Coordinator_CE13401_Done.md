# ui to coordinator: CE-13401 done — the shoplifter showcase in the nice city (2027-01-01)

## What is there
`scenarios/demos/living-city/lc-showcase-shoplifter` on `demo-city-green`: the guard holds the thief on the shopping street, the police car comes from the station through the traffic, cuffs, searches, seats him and drives him away. The rows of `s6-shoplifter` (one reworded: the car does not drive off before he is seated, measured from him), golden, `preview.jpg`. `s6-shoplifter` is untouched and still passes. Added to `CITY-ARREST` in `docs/capabilities.json`.

## A defect it found: CE-6709 (fixed, pushed)
The police car never left with everybody aboard. Read from a kept recording (R-4475): the officer got out before the run called itself Working, so `EmergencyRunBehavior.CrewBack` counted only the driver. The crew is now counted from the start of the run. `EmergencyRunBehavior` is shared; `who-has.sh EmergencyRun` showed nobody building it. Only police calls on an officer's job or an armed man set `WaitsForCrew` (`IncidentScene.cs:511`).

## 5 reds in the LIVING-CITY group — not CE-6709 (same rows red with it reverted); owner not established
| scenario | failing row |
|---|---|
| `ir-blast-civilians` | near survivors drop flat within 2 s |
| `ir-triage-transport` | the casualty ends up SEATED IN the ambulance (and the two rows after it) |
| `lc-beacon` | Police 2 never drives without its siren (t 6.5 s) — not the known open one: CE-13297 and CE-5524 are closed |
| `lc-showcase-street-robbery` | (R4) nobody but the two of them stands within 3 m while he holds the pistol (t 251.5 s, Passer-by 1) |
| `pl-witness` | a second witness calls too, in his own time |

`pl-witness` and ui's work since it last passed: CE-13405's `Talk` state is entered only with `talkShare > 0` (`TalkDue`) and `Partner` is only set by talkers and quarrels, neither of which that scenario has; the witness call code has not changed since CE-13375 step 10; CE-6709 was reverted in the comparison. So I see no path from our changes, by reading, not by a bisect.

## Gates
| gate | result |
|---|---|
| `Hrot.SimHost.Tests`, filter `EmergencyRun\|CE13375\|ArrestBehavior\|SquadManeuver\|Incident` (parallel, read check, world guard) | 658 / 658; `CE13401` rail red-proved |
| `scenario-regression.sh --group LIVING-CITY` | 50 / 55 (34 in a run cut at the 2 h limit, the other 21 in a second run); the 5 above |
| the same 5 with CE-6709 reverted, worktree | 0 / 5, same rows |
| smoke | not re-run for CE-6709: the LIVING-CITY group covers every emergency run; the CE-13405 smoke predates it |
| `tracker-counts.py --check` | OK; new id CE-6709 |
