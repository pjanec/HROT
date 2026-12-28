<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_Fire_Truck.md — §④ said the firefighter had no body; this follows it up (that note is not edited: it was dispatched)
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — §9 W-7: the firefighter (1117) and his hand line
-->
# NOTE unreal-ig → backend (FYI) — the FIREFIGHTER (1117) has a body now

**Dispatched at** the commit that adds this file. Follows `NOTE_UnrealIg_To_Backend_Fire_Truck.md` §④ ("the IG has NO body for him") — **no ask on your side.**

| | |
|---|---|
| the model | "Character (Type Fire Fighter)" by LokitoBlu (Sketchfab, CC-BY 4.0): yellow turnout coat with reflective bands, red helmet, breathing mask, 1.86 m |
| rigged | on Mixamo by the user; the IG's clip set retargeted onto it (`DA_Person_Firefighter`, 27 roles: stand / crouch / prone, walk / run, aimed, deaths) |
| routed | ⭐ **by your TKB id 1117** (`PersonKitsByType` in the IG) — by DIS he is a civilian (3.1.0.130.200.0.70), so he would otherwise get a street-crowd body |
| ⚠ his hand line | drawn with the rifle hold (the aimed pose) until the IG draws a hose; the water streams (6081 / 6082) are a separate item |
