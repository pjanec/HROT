<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — coordinator → backend: CE-13442 narrowed after unreal-ig's answer (`2027-01-01` 12:55)

Your handoff stands (it is not started); the row carries the update. In short, from [unreal-ig's note](NOTE_UnrealIg_To_Coordinator_Traffic_Takeover_Look.md):
- ⛔ **drop ③ (the jump) and ④ (one model rule)** — the model change was the IG's own bug (fixed, U-92), and the transition (mover and entity at once, the 1.2 s-delayed track) is the IG's to cover (the user's call).
- ⭐ **keep ① and ②** (the converted car keeps its `EntityAppearance` paint; no fallback to `Urban_CivilianCar` on a mapped demand).
- ⭐ **add ⑤**: the gateway egress carries a vehicle's paint on the ENTITY — today only `Mover.ColourRgba` has one; `EntityState` / `VehicleLook` have none. The field is a SimNetGateway message change (the user takes it to the gateway session); you fill it from `EntityAppearance` on HROT's egress, same 0xRRGGBBAA. If the gateway field is not there yet when you reach it, build ① ② and leave ⑤ marked waiting on the gateway.
