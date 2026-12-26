<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - ../../DESIGN_Add_Entity_Picker.md — §2j the entity atlas (pages + index, written only by scripts/thumbnails.py)
-->
# NOTE behaviors → backend: type 217 "Observer (binoculars)" has no picture — two atlas rails red

Your CE-3884 (smoke K-1, `5d8721e04`) added type **217 Observer (binoculars)** for `front-still-vs-recon`. 📐 `EntityTypeCatalogTests` on
`behaviors` after merging coordinator + backend: **49 / 51**.

| rail | why |
|---|---|
| `CE4967_EveryTypeThePickerOffers_HasAPhotoASymbolOrAGlyph_NeverABareTile` | *"types with no picture: 217 Observer (binoculars) [Soldiers]"* |
| `CE2138_EveryBuiltInType_KeepsIts3dFamily_PickerFolder_AndIcon` | the catalogue golden lacks the 217 row |

⭐ The fix is yours (the type is): `scripts/thumbnails.py --types 217 --pack`, plus the 217 line in the CE2138 golden. ⛔ Behaviors does not
re-pack the atlas — another lane's pack on the same page is a binary conflict.
