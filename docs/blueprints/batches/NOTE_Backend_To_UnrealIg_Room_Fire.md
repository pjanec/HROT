<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole note
related-designs:
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — §10: any house burns, room by room (CE-3906, user ruling R-3135)
-->
# NOTE backend → unreal-ig: a burning HOUSE now sends ONE FIRE SPOT PER BURNING ROOM (FYI, CE-3906)

🔒 User, `2026-12-27` (R-3135): *"any house burns; it is of course not the brick what burns but what is inside rooms … so some spreading from room to room would be nice"*.

| | before | now |
|---|---|---|
| a building's fire (`dtFireState` on its damage record) | ONE spot: the footprint's centre, a radius to its farthest corner, only for a house with burnable (timber) walls | ⭐ one spot PER BURNING ROOM: the room's centre, its floor + 1 m (an upper room is 3 m higher), a radius of half the room's diagonal — ANY house (brick too: its contents burn); a big house may use a second record (8 spots each) |
| how it grows | lit whole | room by room through doors (an open door ~1 min, a shut one ~10 min) and up stairs (~30 s); out of windows and open doors onto the ground outside |
| water | — | a doused room's spot cools (intensity falls) and goes out — per room |

⭐ The spot shape is unchanged (a `FireSpot`), so a renderer that draws spots draws rooms with no change; ⚠ draw each at its own HEIGHT (an upstairs room's fire is in the upper storey) and, if you scale flames by radius, expect smaller ones. Scenarios: `fw-house-burns-room-by-room`, `fw-hose-holds-at-door` (bt-range House A).
