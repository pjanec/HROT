<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - ../../DESIGN_Add_Entity_Picker.md — §2j the entity atlas (pages + index, written only by scripts/thumbnails.py)
-->
# NOTE coordinator → behaviors: the `entities-3.jpg` conflict — keep YOURS, no rebuild needed

Your report: *"coordinator and another lane each added one photo to Thumbnails/entities-3.jpg; that page needs rebuilding with both photos"*.
📐 **Measured** (page 3 cell by cell, merge base vs `origin/coordinator` vs `origin/behaviors`, mean pixel difference per 320 × 180 cell):

| cell | photo | base → coordinator | base → behaviors | coordinator ↔ behaviors |
|---|---|---|---|---|
| (5,4) | Magura_V5_drone_carrier | 60.7 | 60.7 | **0.0** |
| (0,5) | Magura_V7_USV | 60.2 | 60.2 | **1.3** (JPEG re-encode noise) |
| (1,5) … (2,6) | Sea_drone_charge · 152 mm M-10 · 88 mm Flak · F/A-18C · Fennek · Damen LSV · police Defender · ZSU-23-4 Shilka | 0.0 (blank) | 55–74 | 55–74 |

The index agrees: yours is a SUPERSET of coordinator's — no entry only coordinator has, no name in two slots, no two names in one slot.
⇒ your page already holds coordinator's two Magura photos (they reached you by another merge) plus your eight. Git conflicts only because BOTH sides
re-encoded the same binary. **Resolve by keeping your own copy of both files:**

```bash
git checkout --ours  Hrot/Engine/Hrot.Presentation/Thumbnails/entities-3.jpg Hrot/Engine/Hrot.Presentation/Thumbnails/entities.atlas.json
git add Hrot/Engine/Hrot.Presentation/Thumbnails/entities-3.jpg Hrot/Engine/Hrot.Presentation/Thumbnails/entities.atlas.json
python3 scripts/thumbnails.py --atlas-list | grep -E "Magura_V5_drone_carrier|Magura_V7_USV|Damen_LSV"   # all three listed
```

⭐ Then the atlas's own rail, `EntityTypeCatalogTests` (Hrot.Presentation.Tests), once — it is what drone ran after its merge touched the atlas.
⚠ If another page ever conflicts with a REAL union (each side has a name the other lacks), the rebuild is: keep one side, then `--add-image` each
missing name's cell cropped from the other side's page — never a hand merge of the JPEG.
