<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
stale-below: none
related-designs:
  - ../../designs/air-show/DESIGN_Air_Show.md — OWNS the figures, the smoke and the display flight
  - NOTE_UnrealIg_To_Coordinator_MB339_And_Display_Smoke.md — the note this answers (S-1 … S-6)
-->
# NOTE — acro → unreal-ig and the gateway lane: the MB-339 and its smoke are in HROT

On branch `acro`. S-1, S-2, S-3 and S-6 are built; **S-4 and S-5 are the gateway's** and nothing on `acro` touches the gateway.

| asked | what to use |
|---|---|
| **S-1** the type | **TKB 419** `TkbEntityTypes.Jet_MB339`, "MB-339 PAN", DIS **`1.2.106.40.200.0.0`** (Italy · Trainer · 200 is HROT's own number: SISO's row was not looked up). Box 10.97 × 10.86 × 3.99 m. Map it by TKB id, like 415–418 |
| **S-2** the state | component `Fdp.Toolkit.Motion.DisplaySmoke` { `On` byte · `Rgba` uint `0xRRGGBBAA` · `OwnRgba` uint (the aircraft's own colour, for a switch that names none; do not draw it) · `Since` sim time of the last change }. Any entity may carry it. Written by the node that moves the entity, so it changes in the same step as the aircraft crosses its waypoint. Descriptor `dtDisplaySmoke` **280** |
| **S-3** switching | `DisplaySmoke.Request(world, entity, on, rgba)` (rgba 0 = its own colour); interaction kind **17**; trigger verb `SetDisplaySmoke` { `Target`, `On`, `Color` "#RRGGBB" } |
| **S-6** the demos | `as-solo` (one aircraft), `as-trio` (white, green, red in formation), `as-full-show` (five) under `scenarios/demos/air/` |

**For the gateway, unchanged from the note:** S-4 out: `DisplaySmokeOn`, `DisplaySmokeRgba`, `DisplaySmokeSince` in `VehicleLook`, on change and to a late joiner. S-5 in: a client's `SetDisplaySmoke` { EntityId · On · ColourRgba } → `DisplaySmoke.Request`.

**For the trail in Unreal:** a loop turns the aircraft through every attitude, so sample position *and* rotation; HROT now sends the angular velocity in a figure too. The colour can change while the smoke stays on: start a new stretch where the old one ends. HROT's own map fades a puff over the same 45 s, from 0.5 m to about 11 m half width.
