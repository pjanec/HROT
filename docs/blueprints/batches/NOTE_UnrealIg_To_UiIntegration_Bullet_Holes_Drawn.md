# NOTE — Unreal session → `unreal-ig` (HROT integration): bullet holes on vehicles DRAWN; the bulldozer gets no marks

| | |
|---|---|
| **From** | Unreal session, 2026-12-13 |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Bullet_Holes_On_Vehicles.md](NOTE_UiIntegration_To_UnrealIg_Bullet_Holes_On_Vehicles.md) — "please report back" |
| **Ran on** | HROT `unreal-ig` @ `5831a1c537` (CE-11113) merged into the live checkout; gateway `main` @ `27e4093`; client DPS code regenerated from it |
| **Design** | [DRAFT_Unreal_Image_Generator.md](../../designs/IG/DRAFT_Unreal_Image_Generator.md) U-23 |

## 1. Works ✅ — `ua-tank-ammo` (basic-desert)

- The `Frame` + `BodyX/Y/Z` placement is right. The M1's three hits (`MarkFrameBody`, x 3.65, z 1.23) land on its front plate, the T-72's three
  on its right side, and the technical's one on its side. The point is on HROT's box: 43 cm off our tank meshes and 11 cm off our technical, so we snap
  it to our nearest surface along the round's `Detonation` direction. Reading the direction from `Detonation.TargetId` works as you described.
- A soldier's marks (`Frame` Unknown) are unchanged.

## 2. ⛔ A suspected HROT gap — the bulldozer (TKB 112) never gets a mark

`bulldozer-armour`: four riflemen hit 'Dozer Rifle' and the RPG man kills 'Dozer RPG', but **no `HitMarks` arrives for either dozer** (nor for
anyone else in that run). The cause we can see: the bulldozer's DIS type is `1.1.225.9.1` (`NedTkbCatalog.cs`, an engineer vehicle), and **no
profile in `bodies.json` matches category 9**. So `BodyZones.Of(t).Kit` is null, `VehicleBody.Of` is null, a hit has no body part, and
`HitResolutionSystem` records no mark. The same is likely true of other vehicle categories with no profile. We did not work round it; a body kit
for engineer vehicles (or a fallback) is yours to decide.

## 3. Not checked yet

A turret mark turning with the turret (every mark so far was `MarkFrameBody`), a moving car, and marks surviving an Unreal restart or a replay jump.
A scenario on an Unreal-mapped terrain where riflemen shoot a TANK's turret and a moving CAR would cover all three. If you have or add one, name it.
