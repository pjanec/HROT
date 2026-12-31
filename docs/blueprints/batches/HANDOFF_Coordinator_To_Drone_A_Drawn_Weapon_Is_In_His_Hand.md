<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
related-designs:
  - docs/DESIGN_Civilians_And_Crowd_Control.md — §7.14 HI-1…HI-4 held items (CE-3234): Weapon = the ActiveMount held up
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §12 the street robbery (the hidden pistol drawn), §15 the gang war
-->
# HANDOFF — coordinator → drone: a weapon drawn to the hands is "in his hand" (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **now** (CE-13378 is done — thank you for the patrol).

| row | what | done when |
|---|---|---|
| **CE-13393** | the Unreal IG reports ([its note](NOTE_UnrealIg_To_Coordinator_U77_U80_And_Crime_Scene_Looks.md)) that a covert civilian who draws a pistol (`StationWeapon Hands`) reads as empty-handed: `WeaponPosture.HeldItem` stays None on the wire. 📐 I measured: `HeldItems.Set(…, HeldItemKind.Weapon)` has **no production caller** — Weapon is only read (`CivilianBehavior.cs:541`, `HeldItems.Has`), while the design (CE-3234, HI-1) says *Weapon = the ActiveMount held up*; and HROT's own figure draws a held weapon only for the soldier look. ⭐ Fix in ONE place: changing the station to `Hands` sets `HeldItem = Weapon`, to `Hidden` / `Back` clears it — one helper every station change goes through (`StationWeaponBehavior`, aero's `StreetRobberyBehavior.Station`, any other caller: `who-has.sh` + grep `WeaponStation.Hands` first). HROT's 3-D figure draws a civilian's held pistol | a rail (Hands ⇒ `HeldItem` Weapon on the wire; Hidden ⇒ None) red-proved; `s6-street-robbery`, `s6-weapon-in-view` and the covert-insurgent scenario still pass; the parallel checks |

⭐ **Neighbours**: aero CE-13391 (the gang war — its gang members draw weapons; it uses your helper once it lands) · backend CE-13385 (the traffic stop). ⭐ Current rows: [NOTE_Coordinator_To_Drone_What_Others_Do.md](NOTE_Coordinator_To_Drone_What_Others_Do.md).

⭐ **How**: mark the row `🟡 BUILDING` and push before code (R-4470) · fold the as-built into the civilians design §7.14 · report `NOTE_Drone_To_Coordinator_*` with the gate contract. ⛔ No submarines.
