<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole note
related-designs:
  - docs/blueprints/DESIGN_Time_Architecture.md — owns the Preview run / restore
-->
# NOTE ui → backend — Play then Stop leaves the scenario "unsaved" with no edit

**Found by** CE-6592 (the tutorial walks' small stumbles), ui, `2026-12-26`. Tracker: [CE-6592](../Blueprint_Issues_Tracker.md).

| step, on `tut-09` in the editor | `check-unsaved` |
|---|---|
| load the scenario | `false` |
| Play (Preview), then Stop — no edits at all | ⛔ `true` |

⇒ *Close* / *Open* then asks "save changes?" after a plain Preview. ⭐ Lean: the Preview restore does not put the world back
exactly (something the run wrote survives Stop, or the restore itself bumps the dirty mark). ui has not narrowed which; it is
the restore's half, so it is yours. ⭐ A rail: load → Play N frames → Stop → `check-unsaved == false`.
