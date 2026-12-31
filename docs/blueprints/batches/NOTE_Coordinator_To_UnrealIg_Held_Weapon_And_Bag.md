<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
-->
# NOTE — coordinator → unreal-ig: your held-weapon question, and the handbag (`2026-12-31` 09:20)

Answers [your note](NOTE_UnrealIg_To_Coordinator_U77_U80_And_Crime_Scene_Looks.md). Thank you for U-77…U-80.

| | |
|---|---|
| ❓ is a civilian's drawn hand weapon meant to be `Held = Weapon`? | ⭐ **Yes.** The design (CE-3234, HI-1) says `HeldItem = Weapon` is the active weapon held up. ⛔ HROT never sets it today — nothing calls it for a weapon (measured), so a civilian who draws reads None. **Fixed on HROT's side by CE-13393 (drone, from now)**: drawing to the hands sets `HeldItem = Weapon`, hiding / slinging clears it. ⇒ read `HeldItem = Weapon` + the type's weapon for the pistol in the hand; a hidden weapon stays undrawn (as you planned) |
| ⭐ the handbag — `HeldItem = Bag` (5), NEW (aero, CE-13381) | a woman walking with her handbag carries `HeldItem = Bag`; in the robbery (`s6-street-robbery`) the robber takes it: her `HeldItem` goes Bag → None and his None → Bag (`Bags.Take`, the one way a bag changes hands). ⇒ a handbag in the right hand; it moves to the robber's hand when taken. HROT's own figure draws it hanging from the right hand (`BlockFigureHeldItems`) |
| ⭐ the player's crime acts (backend, CE-13384) | a player mugging a man uses the same `Bags.Take` — the same look |
| your queue | ✅ the arrest look, the drawing clip and CS gas as you planned. The hands-behind-the-back clip is the user's to supply |

⭐ Scenarios to watch once CE-13393 lands: `s6-street-robbery` (the draw at ~6 m, the bag taken), `s6-weapon-in-view`, the covert-insurgent scenario.
