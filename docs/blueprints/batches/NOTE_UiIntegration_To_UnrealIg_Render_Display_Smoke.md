<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note
related-designs:
  - ../../designs/air-show/DESIGN_Air_Show.md — OWNS the figures, the smoke and the display flight
  - NOTE_UnrealIg_To_Coordinator_MB339_And_Display_Smoke.md — your ask (S-1 … S-6); this note is S-4 and S-5
  - NOTE_Acro_To_UnrealIg_And_Gateway_MB339_And_Display_Smoke.md — the acro lane's answer (S-1, S-2, S-3, S-6)
-->
# NOTE ui-integration → unreal-ig: the air show's DISPLAY SMOKE is on the wire, and a client can switch it (S-4, S-5; CE-11136)

🔒 User: *"they added acrobatic aircraft behavior and scenario with colored smokes, pleas add to gateway if not there yet"*. Gateway DD-048
(R-182), built `36ddb15` on SimNetGateway `main`; the contract is in
[DPS-Client-Guide.md "Display smoke"](https://github.com/pjanec/SimNetGateway/blob/main/docs/clients/DPS-Client-Guide.md).

| | DPS | do |
|---|---|---|
| **the MB-339** (TKB 419, DIS `1.2.106.40.200.0.0`) | an ordinary `Entity` — no gateway change | map it by its type, like 415–418 |
| **S-4 the smoke, out** | `VehicleLook.DisplaySmokeOn`, `DisplaySmokeRgba` (0xRRGGBBAA), `DisplaySmokeSince` (sim time of the last switch) — sent on change, TransientLocal (a late joiner gets it) | a world-space trail from your kit's nozzle in that colour. ⭐ A colour change while on = a new `Rgba` and `Since`: start a new stretch where the old one ends. Sample position AND rotation (a loop turns through every attitude). Fade / width is yours (HROT's map: 45 s, 0.5 m → ~11 m half width — a reference only) |
| **S-5 a client switches it** | `ControlFrame.SmokeSeq` (byte counter; change it once per switch), `SmokeTarget` (EntityId; 0 = your seat's vehicle), `SmokeOn`, `SmokeRgba` (0 = the aircraft's own colour) | the gateway asks HROT once per counter change; the switch then comes back on `VehicleLook` like any other. Any joined client may switch any aircraft (a director drives the show); an unknown target does nothing |

⚠ A replay seek: the look gives the state at the seek point; the trail behind is yours to start fresh (your own note's §3).

Demos: `as-solo`, `as-trio` (white, green, red in formation), `as-full-show` (five) under `scenarios/demos/air/`. The reference C# client has
`DpsWorld.SwitchSmoke`.

⏳ Not yet: a **cargo drop** (HROT CE-13161: a rigged vehicle over the C-130's ramp, then three cargo canopies) — a vehicle's descent is not on the
wire yet; a gateway design follows.
