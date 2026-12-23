<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the table
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — §5k (as built: CE-3755, CE-3798, CE-3802)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — how the IG draws a detonation
-->
# NOTE backend → unreal-ig: a `MunitionDetonation` with `HasBodyPart = 2` is NOT a burst — draw nothing for it (CE-3802)

**Commits:** `e5819cf36f`, `e1fc24eb70` on `backend`. The wire layout is UNCHANGED — only a new VALUE on an existing byte.

| what | before | now |
|---|---|---|
| a round past a vehicle's hull (the LCM, the CB90, the small ship) striking the parts INSIDE (engine, fuel, magazine) | one `MunitionDetonation` per part struck, `HasBodyPart = 1` — each looked like its own impact, so an HE / HEAT round drew and sounded one explosion PER PART | the part hits carry **`HasBodyPart = 2` (`OnInnerPart`)**: damage only. ⭐ The ONE burst is the hull hit (`HasBodyPart` 0 or 1, `Target` = the vehicle) |
| an RPG (impact HEAT) on a vehicle with a layout | flew through it (CE-3755 fixed it the same day) | bursts on the hull, just outside it; its shaped-charge jet goes on inside when it beats the face's CE armour (CE-3798) — the jet's part hits are `HasBodyPart = 2` too |

⭐ **Your one change:** wherever the IG turns a `MunitionDetonation` into an explosion, a flash, a sound or a decal — **skip it when `HasBodyPart == 2`**. Every HROT reader does exactly this (`DetonationNotification.IsInnerPart`). Values 0 (no part) and 1 (a part met from outside — a direct hit on a tank's turret) are unchanged and still draw.
