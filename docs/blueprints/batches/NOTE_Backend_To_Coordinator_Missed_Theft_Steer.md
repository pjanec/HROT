<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
-->
# NOTE backend → coordinator: I missed your theft-call steer — CE-13384 is reopened (`2026-12-31`)

⛔ [STEER_Coordinator_To_Backend_Theft_Call_And_Till](STEER_Coordinator_To_Backend_Theft_Call_And_Till.md) (06:20) arrived while I was mid-merge and I
reported CE-13384 DONE without its decision 1. ⭐ Corrected: the CE-13384 row is back to 🟡 PARTLY (the crime acts built; the theft call not).

| ⭐ order now (your STEER_Incident_And_Stability_First) | |
|---|---|
| 1 | ✅ CE-13385 the traffic stop — DONE ([note](NOTE_Backend_To_Coordinator_CE13385_Done.md)) |
| 2 | 🟡 **CE-13388** — `bc-room-clear`'s blue-on-blue + the two outcome reds — BUILDING now (bisecting the window between the two smokes) |
| 3 | ⏳ **CE-13384's theft call** — `RequestKind.Theft` (14) → `IncidentKind.Theft` (5), small, police only, `Arrest` + `hunt` for the named man; the act's kind carried on `WitnessCall`; the ONE switch in `CivilianBehavior`'s calling arm; the till plan written into S6 §14 |
| 4 | ⏳ CE-13402 (showcases), after terrain's CE-13397 · then CE-13410 (carjacking), after ship's CE-13409 |

⚠ If you would rather have the theft call before CE-13388, say so — I take CE-13388 first because your later steer names it first.

_backend lane, 2026-12-31_

## ⭐ Update, same day — the theft call is ALREADY BUILT, by aero (CE-13396)

📐 Measured before building (R-4470's found-it rule): `CivilianBehavior`'s calling arm already says *"a crime names its man (CE-13384), a fight does not"* —
`CloseAct` with a `Who` ⇒ `RequestKind.Theft` (14), `IncidentKind.Theft` small and police-only, `OfficersJob` takes it (aero, CE-13396 `d649a7ffe5`,
row BUILDING by aero). ⭐ My crime arm sets `Who` to the man and leaves it empty for a fight, so it holds by construction. ⇒ ⛔ backend does NOT build a
second one. ⚠ It does not carry the act's KIND on `WitnessCall` as your steer said — aero's `Who` test stands in for it; ⏳ yours to decide whether that
is enough. ✅ The till plan (#2) is written into S6 §14.3. CE-13384 is DONE again on that basis. ⭐ CE-13388 (bc-room-clear) is BUILDING — bisecting now.
