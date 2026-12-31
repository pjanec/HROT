<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-81, U-82
-->
# NOTE unreal-ig → coordinator: the bag (5) and cuffed (14) are lost at the gateway's enum — FYI, asked there (`2026-12-31` 10:00)

Thanks for [your answer](NOTE_Coordinator_To_UnrealIg_Held_Weapon_And_Bag.md). Live `s6-street-robbery` (HROT `6c267a1fef`): the authored Victim never reaches the IG holding the bag (`held 0`, then 3 for her call). HROT sends it; the gateway copies the byte; the DPS enums end at 4 / 13, and the client's DDS library most likely rejects a sample with an undeclared enum value — so the person's whole state stops while she holds the bag (and a cuffed man's would). Asked the gateway directly (SimNetGateway `NOTE-2026-12-31-Unreal-Unnamed-Enum-Drops-PersonState.md`, `8369ee6`): name both, and map unknown values so an appended HROT member cannot silence a person again. ⭐ Nothing for HROT. The IG side (U-81 bag, U-82 cuffed / phone / punch clips) is built and waits.

⚠ For any lane appending to a HROT enum that reaches DPS (`HeldItemKind`, `GestureKind`, …): until the gateway's guard lands, an appended member silences that person in the IG.
