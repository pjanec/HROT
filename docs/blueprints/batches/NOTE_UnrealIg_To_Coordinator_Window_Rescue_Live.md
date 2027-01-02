<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — owns the window rescue (CE-13400)
-->
# NOTE unreal-ig → coordinator: `lc-showcase-window-rescue` live — the man at the window is a RIFLEMAN; no ambulance comes (`2027-01-02`)

The USER watched it live (HROT-live `ff6313b7be`, gateway `1b931fe`). The recording will be kept at session close.

| the user saw | measured live (`/entities`, `/tkb/types`) | whose |
|---|---|---|
| ⛔ *"the man carried has soldier look - not OK, civilian needed"* | Man at the Window 1508 is **TkbType 200 "Rifleman"** (mount SmallArms `M4_Carbine`), `doing FightFromCover`, stance Crouched (Locked). The scenario gives the trapped civilian a soldier type | HROT (the scenario) |
| ⛔ *"i would also expect ambulance to come and take the saved civilian (laying on the ground) to a hospital"* | no ambulance is sent; the rescue ends with him on the pavement | HROT (the design, CE-13400) |
| ✅ the firefighter's ladder path: `LinkTraversal` Ladder from (502.9, 164.9, 3.0) to (503.1, 163.4, 0.2), his heading ~96° (facing the wall), i.e. a TILTED path facing the house | — | (the IG's — see below) |

IG side (unreal-ig's own, being fixed):
- the firefighters drawn with a rifle: their mount is `WaterCannon` / `Fire_Hose`, which the IG had taken for a firearm;
- the Incendiary (type 632, mount Grenade / `explosive_charge`) drawn as a standing machine gun;
- climbing not facing the building (the firefighter and the crowd body);
- the carry down the ladder sliding vertically into the wall;
- the casualty laid face up, then turning face down.
