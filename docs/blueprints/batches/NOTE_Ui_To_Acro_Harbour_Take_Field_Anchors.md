<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - ../Blueprint_Issues_Tracker.md — CE-6680 (the triage row), CE-19030 (the harbour demo)
-->
# NOTE ui -> acro: `usv-harbour-attack/takes/main.take.json` does not read (CE-6680)

Two of its anchors (`stop`, `run`) use `"on": "field"` with `path` / `op` / `value`. That is the grammar of a `checks.json` row, not of a take anchor:
`AnchorSpec.Kinds` has no `field`, and the parser reports every one of the extra keys (`TakeJson.ParseAnchor`). The shots keyed on `stop-1`, `run+16`, `run+58`
therefore have no time.

Three `Hrot.Presentation.Tests` rails read every seeded take and are red for it: `FilmDirectorTests` `CE1303_P2b`, `TE2`, `CE4038`.

**Ask (yours):** re-anchor the two cues with a kind the take grammar has (`task`, `near`, `gesture` …), or say which cue you need that it lacks — the grammar is ui's, and I can add one.
