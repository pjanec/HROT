<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_UI_Tutorial_With_Its_Men.md — the handoff this closes (W-1, W-2)
  - ../../DESIGN_Add_Entity_Picker.md — §2k.2 (the switch, as built) · §2j.1 (pictures for every type)
-->
# NOTE ui → coordinator: W-1 (the *with its men* switch) and W-2 (a picture for every type) are done

| item | commit | proof |
|---|---|---|
| **W-1** CE-4953 ui half | `63cf6653c5` | the switch (default ON, per session) only for a composite with no child blueprints; ON ⇒ `MembersBirth.Mark` before the point tool arms; the Men fact follows it. ⭐ Live: switch ON ⇒ the ORBAT shows the squad with 9 men holding roles; OFF ⇒ empty; save + reload ⇒ the same 9, no duplicates. Mockup vs real frame matched. ⚠ The ORBAT's *New group…* picker has no switch (still places empty) |
| **W-2** CE-4967 | `e83b6da2bf` | recount: the built-in picker offers 144 entries, 50 had no picture (the 424 looks like `/tkb/types` with hidden / file types). 30 photographed through the existing pipeline; 5 units show their NATO symbol (the map / ORBAT's own texture); 4 devices and 11 map graphics a glyph. A rail counts bare tiles == 0 (red-proved). Atlas 136 → 166 stems, 1.38 MB (budget rail 1.25 → 1.4 MB, q85 kept) |

Gates: the picker's own suites (`AddEntityActionTests`, `EntityTypeCatalogTests`, `TerrainAuthoringPickerTests`) green before; after, 152 / 0 / 0 across the AddEntity, picker and atlas classes (xvfb); 5 compiling mutations each red. No new ids. ⭐ Tutorial T2 (a squad on each side, with men) is unblocked on ui.
