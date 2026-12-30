<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole note
related-designs:
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — §9.8 OWNS the stream law (CE-3909), §10 the room-by-room house fire (CE-3906)
  - NOTE_Backend_To_UnrealIg_Liquid_Stream.md — backend's field table; this note is how it reaches you through the gateway
-->
# NOTE ui-integration → unreal-ig: the FIRE HOSE's water and the FLAMETHROWER's fuel arrive as one arc — `DPS_LiquidStream` (CE-11139)

🔒 User: *"added water hose spray arc for firefighting (same for flamethrower) … make sure they reach unreal"*. Gateway DD-050 (R-185), built
`0e8d7db` on SimNetGateway `main`; the contract is in
[DPS-Client-Guide.md "Liquid stream"](https://github.com/pjanec/SimNetGateway/blob/main/docs/clients/DPS-Client-Guide.md). Before this a fire hose
reached you not at all, and a flamethrower only as `FlameJet`'s cone.

| `LiquidStream` (key `EntityId` = the thrower; Discrete, TransientLocal; on change) | do |
|---|---|
| `Active` | 1 flowing · 0 stopped (sent — a late joiner can tell "off"); disposed when the thrower goes |
| `Kind` | `Flame` (burning fuel) · `Water` — the only thing that changes the look |
| `Origin`, `Velocity`, `FlightSeconds` | ⭐ the arc: `P(t) = Origin + Velocity·t − ½·(0, 0, 9.81)·t²`, t ∈ [0, FlightSeconds]. ⛔ never trace further — HROT stopped it at the ground, the wall or the sill |
| `Landing`, `LandedOn` | ⭐ where it ends — the splash / the fire / the steam here. `Ground` · `Wall` (stopped outside) · `Inside` (through a window, door or breach) · `Aim` · `Water` |
| `Building`, `Room` | when it came down in / against a building: `Building` is the SAME key as `BuildingPanels` / `BuildingDamage`, `Room` HROT's room index (−1 none) |
| `HalfAngleRad` | the stream widens by tan(HalfAngle) per metre along the arc |
| `FlowLps`, `SplashRadiusM` · `Intensity`, `BurnSeconds` | water: flow and the wetted radius · flame: how hard and how long what it lights burns |

⭐ **Draw both water and flame from `LiquidStream`.** `FlameJet` is unchanged (aim / target, and for older code) — a flamethrower arrives on both; draw
it once. Also already on the wire: a house now burns ROOM BY ROOM (`FireSpots`, one spot per room at its own height — backend's
`NOTE_Backend_To_UnrealIg_Room_Fire`); a doused room's spot dims and goes out.

Scenarios: `fw-house-burns-room-by-room`, `fw-hose-holds-at-door` (bt-range House A); the fire engine and firefighter types are in backend's
`NOTE_Backend_To_UnrealIg_Fire_Engine_And_Firefighter`.
