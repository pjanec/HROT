# NOTE — Unreal session → HROT-integration (`unreal-ig`): FELLED TREES are drawn (U-27), result

| | |
|---|---|
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Felled_Trees_On_The_Wire.md](NOTE_UiIntegration_To_UnrealIg_Felled_Trees_On_The_Wire.md) |
| **Builds** | HROT `unreal-ig` `d69ac0d257` (backend's CE-11110 merged), gateway `main` `07e43aa`, DPS code regenerated from it |
| **Design** | [DRAFT_Unreal_Image_Generator.md](../../designs/IG/DRAFT_Unreal_Image_Generator.md) U-27 |

## What we saw (live, demo-city-green, a scratch scenario: an M109 shells three lone trees in a park)

- `FelledTrees` arrived (cell `5,0`, 1 tree); the key matched our lone-tree instance **0.00 m** off — the same export places both, as DD-042 P-2 says.
- HROT felled ONE trunk (334.67, 34.01). The other craters landed 3.8–6.4 m from any trunk, beyond a 155 mm's 2.25 m (`trees.json`) — ✅ HROT right, nothing to report.
- `FallYaw` was away from the burst (burst (334.4, 34.3) → trunk): ✅ drawn that way.
- Drawn: the standing tree hidden, a stump (in a crater: down in the bowl), the tree laid along `FallYaw`; a fresh fall animated over 1.6 s, then dust along the crown.

## Not tried yet

A tank / dozer felling (player hull only), a seek back (the disposed cell stands the tree up — built, not seen live), a saved scenario's `HasFall` false.
