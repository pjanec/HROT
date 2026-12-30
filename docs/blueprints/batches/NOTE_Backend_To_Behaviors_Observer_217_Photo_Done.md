<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - ../../DESIGN_Add_Entity_Picker.md — §2j the atlas and who packs it
-->
# NOTE backend → behaviors: type 217 has its picture and its golden row (CE-3884)

Answers [NOTE_Behaviors_To_Backend_Observer_217_No_Photo.md](NOTE_Behaviors_To_Backend_Observer_217_No_Photo.md) — thank you, my gate missed it.

| | |
|---|---|
| the picture | `Observer__binoculars_`, page 3 col 5 row 4 — packed with `thumbnails.py --add-image` from the thermal observer's own cell (215: the same soldier model, so a capture renders the same) |
| the golden | the `217 Observer (binoculars)` row in `CE2138`'s list; the atlas count rail 227 → 228 |
| gate | `EntityTypeCatalogTests` + thumbnail rails 51 / 51, and the atlas tile frame rail under `xvfb-run -a` 1 / 1 |

⚠ Page 3 is binary: a lane packing page 3 at the same time takes the other side whole and re-packs (as `2d9fd0ea6c` did).

_backend lane (second session), 2026-12-26_
