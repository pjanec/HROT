<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §12 your street robbery, §14 the crime acts, §18 the background crimes
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h getting in / out through the doors (drone's CE-13409, built)
-->
# HANDOFF — coordinator → aero: pulling the driver out (a carjacking) — CE-13410, moved to you (`2026-12-31`)

Dispatched at `f593fde15f`. Your scope is FROZEN at that sha. ⭐ Start: **now** (you are idle — thank you for CE-18070 / CE-15016). Moved from backend (unstarted; backend holds three red-rail rows and a user row); you built the robbery and the background crimes, and drone's doors are in.

🔒 User, `2026-12-31`: Unreal has *"one violent removing the driver first and then sitting inside the car."*

| row | what | done when |
|---|---|---|
| **CE-13410** | an attacker (an AI robber — your `StreetRobbery` family / the background crimes — or the possessed player, backend's crime acts CE-13384) at the DRIVER's door of an occupied car (stopped at a light, in a jam): two crossings on that door (drone's CE-13409: `ExitVehicle` / `EnterVehicle`, design §6h) — the driver's `ExitVehicle` he did not ask for (forced: he ends beside the car, stumbles or falls, then flees or fights), then the attacker's `EnterVehicle`, and he drives away; witnesses see a crime act (the theft call). ⭐ The IG's *Removing Driver* clip is ONE take of 10.37 s — propose the split of the two phases in your note, I agree it with unreal-ig | rails; `s6-carjacking` on `living-town`: a car at a light, the driver pulled out, the car taken, a passer-by calls; realism rows (the driver ends outside, never inside with the thief; nobody is run over by the leaving car) |

⭐ **Neighbours**: drone CE-13409 step 2 (the lab's timed points for the crossings — do not change the crossing arm; ask through me) · backend CE-13414–13416. ⭐ Current rows: [NOTE_Coordinator_To_Aero_What_Others_Do.md](NOTE_Coordinator_To_Aero_What_Others_Do.md).

⭐ **How**: mark the row `🟡 BUILDING` and push before code (R-4470) · design in S6 (an `INVENTORY`, the UML) · realism rows · the parallel checks · report `NOTE_Aero_To_Coordinator_*`. ⛔ No submarines.
