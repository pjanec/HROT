<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - docs/DESIGN_Add_Entity_Picker.md — §2k / §2k.1, a unit placed WITH ITS MEN (backend half, built)
  - docs/blueprints/batches/NOTE_Backend_To_Ui_With_Its_Men_Toggle.md — the exact call ui makes
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — T2 (a squad on each side) needs it; every take shows the picker
  - docs/DESIGN_Add_Entity_Picker.md §2j — the entity thumbnail atlas (embedded JPEG pages, `scripts/thumbnails.py`, R-4117) for W-2
-->
# HANDOFF coordinator → ui: the *with its men* switch (CE-4953, ui half) + a picture for every type in the picker (CE-4967)

Dispatched at `62bb94df21` on `coordinator` (⚠ re-dispatched under rule 1a: the first stamp `d381935f16` was never merged by ui; W-2 added). ⭐ Your scope is FROZEN at that sha; later documents are FYI only.

⭐ R-4393 holds (add the missing piece, never reorganise): one switch in the existing Add Entity picker, nothing moved.

| item | build | ⭐ done when |
|---|---|---|
| **W-1** CE-4953 (ui half) | the picker's *with its men* switch, exactly as [backend's note](NOTE_Backend_To_Ui_With_Its_Men_Toggle.md) says: shown only for a type that CAN have men (`TkbCompositionDef`, no child blueprints); ON ⇒ `MembersBirth.Mark(pendingJson)` before the point tool is armed; OFF ⇒ nothing (placed empty, as today). Default ON for a squad (an author placing a squad wants its men); the tile preview says *comes with 9 men* / *comes empty* to match. ⭐ Step 0: the mockup (R-4143) | in the live editor: *Add Entity ▸ Units ▸ Infantry Squad* with the switch on ⇒ the ORBAT shows the squad with 9 men holding their roles; off ⇒ an empty squad. A rail proves the mark reaches the commit. Saved + reloaded: still 9 men, no duplicates |
| **W-2** CE-4967 | 🔒 user `2026-12-13`: *"please write ui a second handoff … regarding the thumbnail"* — raised from P3. **Every type the picker offers shows a picture**: today 309 of 424 TKB types have none (measured `2026-12-13`; recount first — the atlas holds 136 stems incl. 21 terrain picks). ① every type with a model: capture + pack through the existing pipeline (`thumbnails.py --types … --pack`, the studio scenario, `hold_still`; the atlas §2j). ② a type with nothing to photograph (a unit / echelon, an abstract device, a type with no visual model): ⭐ FIND what the editor already draws for it (its map symbol / icon) and show that in the tile — ⛔ never an empty tile, ⛔ no new art pipeline (R-4393). ③ the atlas size rail (CE4271, budget 1.25 MB) is raised to the measured total with the reason; JPEG q85 stays. ⛔ No screenshots in git except the atlas pages (R-4117) | the picker's every group (Soldiers, Vehicles, Aircraft, Units, Devices …) shows no empty tile — a rail counts the catalogue's types without an image (`ThumbnailMap.Resolve` + the atlas) == 0, red-proved; the report lists which types got a photo and which a symbol, with a frame of each group |

Order: W-1 first (it blocks tutorial T2), then W-2.

Gates: the gate report contract (CLAUDE.md rule 8); name the Add Entity picker's own suite and its result first (T-1).
