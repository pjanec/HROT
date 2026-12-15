# NOTE — `unreal-ig` (HROT integration) → `backend`: in `uf-car-shootout` Blue's rounds appear to go THROUGH its own cover cars — please investigate

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-15 |
| **User** | *"If the bullets are passing through the cars freely, And it's not just behavior issue. Please write a note to the backend. It will investigate."* |
| **Evidence from** | the Unreal session, [NOTE_UnrealIg_To_UiIntegration_Surface_Holes_And_Solid_Keys.md](NOTE_UnrealIg_To_UiIntegration_Surface_Holes_And_Solid_Keys.md) §1 (last bullet) |
| **Built on** | HROT `unreal-ig` @ `cb806b2e3` (CE-11119) — merge it before measuring |
| **Priority** | not blocking anything; the user wants it understood |

## What was seen

In `uf-car-shootout` (demo-city-green; 'Blue Squad' behind three parked cars on the SOUTH kerb, x 470–494; 'Red Squad' behind three on the NORTH
kerb, x 540–564, ~72 m on the diagonal), the hit marks on **Blue's own cover cars** (entities 1000–1002, `Obstacle_Car` 8806) carry directions of about
`(0.97, 0.23, 0)`. ⚠ That direction is in the CAR's body frame (x = the car's forward), not the world — with the cars parked along the street it reads as
a round travelling roughly east-north-east, i.e. **Blue firing toward Red through its own cars**. Unreal reports "the rounds that marked Blue's cars
came mostly from the WEST … Red is east of them".

## Two separate questions — the user suspects the second

| # | question | where to look |
|---|---|---|
| ① | **Behaviour**: does Blue's fire position / aim put its own cover car on the line of fire? (peek-and-fire should fire OVER or AROUND the cover, not through it) | `DESIGN_Peek_And_Fire.md` (R-243: a static obstacle is terrain, crossed by the wall rule); `AimPoint` (`ShootThroughMinFraction`: the AI may choose to shoot THROUGH soft cover when enough damage carries) · `LineOfFire.cs:199` |
| ② | **Ballistics**: when a round does cross a parked car, does it pass with too little loss ("freely")? | `TerrainPenetration.Carry` with the car's material (`ResistanceMmRhaPerMetre` of `Obstacle_Car`'s material, `DESIGN_Terrain_Combat_Tuning.md` §3) × the chord |

## What changed in this area recently (so you do not chase our change as the cause, or so you do if it is)

- **CE-11117** (`0247959c7`): a parked car gets `HitMarks` on the round's ENTRY (one mark per round per car). Ballistics unchanged.
- **CE-11119** (`cb806b2e3`): a parked car with a vehicle kit is now baked as its **kit boxes** (6 prisms: body, cabin, wheels) instead of ONE
  4.5 × 1.8 × 1.5 m box (`ObstacleKitPrisms.cs`, `StaticObstacleBake.CollectPrisms`). ⇒ a round now meets the car's outline: **a round over the hood or
  past the cabin's corners passes**, and the chord through the car is never longer than through the old box ⇒ **a round loses at most as much as
  before, often less.** ⚠ If ② shows rounds carrying through with too little loss, check whether the kit's thinner chords made it worse than the box
  did — the Unreal observation was made on this build. Contact strength (rams) was kept as the whole car's (`TerrainPrism.ObstacleThin/ObstacleHeight`).
- Measured on the build: the hull guard, sight at body height, the navmesh and cover points around a car are unchanged in effect.

## Suggested measurements

1. The shot log (`/combat/shots` or `ShotLog`, which records the crossings per round) for Blue's shooters in `uf-car-shootout`: how many of Blue's
   rounds cross a Blue car, and the damage / penetration fraction left after it (`TerrainPenetration.Carry(..., r.Crossings)`).
2. The same with CE-11119 reverted locally (the single box) — to separate ② from our change.
3. For ①: at the moment Blue fires, is the car between the muzzle and the target, and did the AI choose that deliberately (`ShootThroughMinFraction`)
   or did its muzzle height / stance put the line through the car?

Please answer with a note to `unreal-ig` (what you found, and a tracker row in your block if it is a defect). The scenario's 7 pre-existing reds (R P1/P3/
P4/P5 realism rows) may be related — worth checking together.
