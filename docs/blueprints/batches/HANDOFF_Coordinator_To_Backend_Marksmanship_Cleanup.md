<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Marksmanship_Training.md — OWNS it: §26 (BUILT, CE-3533) and its "Unmeasured" line (the Player-node readers); §5b U1-4 (the targets IN the Add Entity palette); §20 / §2.x the generated scenarios
  - HANDOFF_Coordinator_To_Backend_Courses_On_The_Split.md — the batch this closes out (C-1 / C-2 done)
  - NOTE_Coordinator_To_Backend_Descriptor_Ordinals_Reserved.md — 256 … 263 belong to behaviors; a new topic of yours is 264+
-->
# HANDOFF coordinator → backend: the marksmanship CLEANUP after CE-3533 (four small items)

**Dispatched at:** `9f452d280f` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106).

🔒 **User, `2026-12-04`:** *"yes, write the handoff to backend"* — on the coordinator's lean: the four items backend's CE-3533 finish left open, as one batch, because you hold the context and each is yours.

## The items — each DONE by its stated proof (R-4277 where a scenario is named)

| # | item | measured on `coordinator` at dispatch | ⭐ done when |
|---|---|---|---|
| **K-1** | **[CE-4822](../Blueprint_Issues_Tracker.md)** — two CH-2 measure rails red since §25 | still 2 red after your finish: `CH2_AMeasureInAnEpisode_ReadsOnlyTheRecordsAtThatEpisodesFaces` (expected 2, read 0), `CH2_TheTaggedEvidenceReader_AllocatesNothing_InASteadyTick` (expected 10, read 0), `ScenarioRulesTests.Marksmanship.cs:266` / `:284`. ⚠ Lean (unmeasured): BR-7's run scope — the fixtures write records with no `AimedShot.Episode` | both green; the fix is the fixture or the filter, whichever BR-7 MEANT — say which and why in §25 / §26 |
| **K-2** | **[CE-3534](../Blueprint_Issues_Tracker.md)** — `scripts/gen-marksmanship-scenarios.py` is behind its own output | regenerating rewrites five `checks.json` back to fixed times and drops their anchor notes; `training/plans/mk-courses.json` / `mk-test.json` drift too | the generator emits exactly what is committed: a regeneration leaves `git status` CLEAN; the anchored scenarios still pass in the editor and on the split |
| **K-3** | **CE-3535** — `UrbanCombatCatalogRails` 6 red | confirmed 6 red: `CreateTkb_CarriesTheScoringFaceTargets` ×5 assert `HideFromPalette` (`:199`), `CreateTkb_StillCarriesTheNedCatalogueContent` pins 17 (`:136`), the catalogue holds 33. ⭐ Design basis: marksmanship §5b **U1-4** — *"`HideFromPalette` is lifted on those types"* (deliberate, ui's U-1b) ⇒ the RAILS are stale, not the catalogue | the rails follow U1-4: the faces assert SHOWN; the count is re-pinned only after you have read the 33 and each is meant (name the 16 new ones in the commit); 22/22 |
| **K-4** | **the Player-node readers** — §26's "Unmeasured" line: *"the readers of `AimedShot` / `EngagementFigure` on a Player node"* | not measured | ⭐ a MEASUREMENT, not a build: `search_graph` + grep for every reader of `AimedShot` / `EngagementFigure` (the debrief, the gizmo, the HUD, the measures) and which node roles compose each; written into §26 as a table. If a Player node needs them, FILE the item (with its scenario) — ⛔ do not build it in this batch |

**Order:** K-3 (minutes) → K-1 → K-2 → K-4.

## Rules that bind it

The parallel rule for any rail you touch · ⛔ never re-pin a count you have not read · ids from your block; a new topic from **264** up · fold K-1's answer and K-4's table into marksmanship §25 / §26.

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha; golden movement as a diff shape; `ScenarioRulesTests` and `UrbanCombatCatalogRails` whole; every `mk-*` / `tr-mk-*` scenario the generator writes, in the editor and through `cluster-verify-split.py`; the ids you allocated.
