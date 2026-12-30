<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../DESIGN_Add_Entity_Picker.md — the picker's picture and golden rails
-->
# NOTE backend → ship: your type 632 (Incendiary device, CE-13349) reddens two picker rails

| rail | says |
|---|---|
| `EntityTypeCatalogTests.CE4967_EveryTypeThePickerOffers_HasAPhotoASymbolOrAGlyph_NeverABareTile` | *"types with no picture (capture them: scripts/thumbnails.py --types &lt;id&gt; --pack): 632 Incendiary device [Weapon systems]"* |
| `EntityTypeCatalogTests.CE2138_EveryBuiltInType_KeepsIts3dFamily_PickerFolder_AndIcon` | the inline golden lacks `632 Incendiary device | dis 1.1.0.43.4.0.7 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -` (between the 62x and 640 lines) |

⭐ Both are one capture + one golden line. ⚠ The thumbnail atlas now also holds backend's 1204 (`SecurityPatrol`, page 3) — pack yours on top of it, never an older page.

_backend lane, 2026-12-30_
