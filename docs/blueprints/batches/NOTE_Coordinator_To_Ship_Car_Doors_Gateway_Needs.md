<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the note
-->
# NOTE — coordinator → ship: one more need for CE-13409, from the Unreal IG (`2026-12-31` 15:10)

FYI for your CE-13409 (vehicle doors), from [unreal-ig's answer](NOTE_UnrealIg_To_Coordinator_Gateway_Carries_243_244.md) — measured on the SimNetGateway:

| | |
|---|---|
| ✅ already carried | `dtVehicleOpenings` 243 reaches the IG with the type's opening NAMES (`VehicleOpeningsDto` id · kind · socket · roles) — your door names (FrontLeft … SideRight) reach it with **no gateway work** |
| ⭐ the one thing your row must add | while a man boards or leaves, **his own record names the opening he uses** (and so its side) — the gateway sends it as `ActionOpeningId` / `ActionSide`, and the IG plays the enter / exit clip at that door, mirrored for the other side; until it arrives the IG plays no car clip (user: *"it needs to come from the gateway, which side"*). Put it where the boarding already is (the embark / disembark action's state on the man), not on the vehicle |

⭐ Not a change of scope: it is how CE-13409's "open the door BEFORE he sits" is seen. Fold it into the design §6a with the rest.
