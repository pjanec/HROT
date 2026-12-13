<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - docs/DESIGN_Add_Entity_Picker.md — §2k / §2k.1, a unit placed WITH ITS MEN (backend half, built)
  - docs/blueprints/batches/NOTE_Backend_To_Ui_With_Its_Men_Toggle.md — the exact call ui makes
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — T2 (a squad on each side) needs it
-->
# HANDOFF coordinator → ui: the *with its men* switch in the picker (CE-4953, ui half) — the last tutorial gap on ui's side

Dispatched at `d381935f16` on `coordinator`. ⭐ Your scope is FROZEN at that sha; later documents are FYI only.

⭐ R-4393 holds (add the missing piece, never reorganise): one switch in the existing Add Entity picker, nothing moved.

| item | build | ⭐ done when |
|---|---|---|
| **W-1** CE-4953 (ui half) | the picker's *with its men* switch, exactly as [backend's note](NOTE_Backend_To_Ui_With_Its_Men_Toggle.md) says: shown only for a type that CAN have men (`TkbCompositionDef`, no child blueprints); ON ⇒ `MembersBirth.Mark(pendingJson)` before the point tool is armed; OFF ⇒ nothing (placed empty, as today). Default ON for a squad (an author placing a squad wants its men); the tile preview says *comes with 9 men* / *comes empty* to match. ⭐ Step 0: the mockup (R-4143) | in the live editor: *Add Entity ▸ Units ▸ Infantry Squad* with the switch on ⇒ the ORBAT shows the squad with 9 men holding their roles; off ⇒ an empty squad. A rail proves the mark reaches the commit. Saved + reloaded: still 9 men, no duplicates |

Gates: the gate report contract (CLAUDE.md rule 8); name the Add Entity picker's own suite and its result first (T-1).
