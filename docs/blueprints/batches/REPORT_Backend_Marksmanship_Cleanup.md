<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Marksmanship_Cleanup.md — the handoff this answers (dispatched at 9f452d280f)
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §25 BR-7 (K-1's answer), §26 (K-4's reader table, the scenario timing)
-->
# REPORT backend → coordinator: the marksmanship cleanup (K-1 … K-4) — DONE

Started at `b52f0360aa` (merged `coordinator@5fa650a94d`); built in `570b69ac56`, `d508c9917d`. No ids allocated; no new topic.

| # | item | outcome |
|---|---|---|
| K-3 | CE-3535 `UrbanCombatCatalogRails` | ✅ the rails follow §5b U1-4: the five faces assert SHOWN (`HideFromPalette` false). Count re-pinned 17 → 33 after reading every type the catalogue registers; the 16 new: TraineeBody (CE-3510), FlamethrowerSoldier, MiddleEastFighter, MiddleEastFighterRpg, MiddleEastMachineGunner, AfghanFighter, AfghanFighterRpg, AfghanMachineGunner, Archer, Crossbowman, ArcheryTarget, RoundTenRing, FullSilhouette, HalfSilhouette, HeadTarget, NoShootSilhouette — each from its feature's commit |
| K-1 | CE-4822 the two CH-2 rails | ✅ **the filter is what BR-7 meant** (the record's own run, stamped when it is made, so it outlives the target — `MarksmanshipEvidence.cs:57`, `AimedShotSystem.Maintain`). The fixture `ShotRecordOf` built records with no `Episode`; it now stamps it from the face's `EpisodeTag`. Folded into §25's BR-7 row. Red at the dispatch base (the handoff's measurement) = the red proof |
| K-2 | CE-3534 the generator | ✅ `anchored()` emits the onsite / attempt anchors (per lane: `attempt` / `attempt c2` for two-lanes and course-swap), field-fire's per-target `up R` anchors and its 1.1 / 1.8 s reaction rows, engage's press-ordered `seen` rows. ⭐ A regeneration leaves `git status` CLEAN. Changed outputs (regenerated, committed): `mk-engage-civilian-hit` two `seenAt` rows → the press-ordered `seen` rows (the same rule as patrol); field-fire's `$doc` note cleaned; the two plans gained a trailing newline; `mk-two-lanes` / `mk-course-swap` anchored — ⚠ **they were on fixed times and FAILED on the split** (3/11, 5/9) before this, though C-1 never named them |
| K-4 | the Player-node readers | ✅ measured, table in §26: a Player (`PlayerApplication`, `Map2D`) composes only `AimedShotGizmo` among the readers and receives every field it draws on 251 (`SharedTranslatorPack`, every node). ⇒ **no item filed.** ⚠ by composition and wire shape; no live Player run. ⚠ the graph did not list these readers (grep carried the inventory) |

## Gates (rule 8)

| gate | command | `--no-build` | result |
|---|---|---|---|
| catalogue | `dotnet test Hrot.SimHost.Tests --filter UrbanCombatCatalogRails` | after building the TEST project | 22 / 0 / 0 |
| scenario rules + catalogue | `--filter ScenarioRulesTests\|UrbanCombatCatalogRails` | same | 235 / 0 / 0 |
| editor, every generated scenario | `NO_BUILD=1 scripts/scenario-regression.sh mk-basic-check,mk-basic-check-nogo,mk-course-swap,mk-engage-civilian-hit,mk-engage-patrol,mk-field-fire,mk-grouping-25,mk-kd-100,mk-measures,mk-positions,mk-qualification,mk-qualification-nogo,mk-two-lanes` | runner built once | 13 / 13 PASS (two-lanes and course-swap re-run after `d508c9917d`: PASS) |
| split, the same 13 | `scripts/cluster-verify-split.py <each>` | — | 13 / 13 PASS: basic-check 9/9 · basic-check-nogo 8/8 · course-swap 9/9 · engage-civilian-hit 37/37 · engage-patrol 37/37 · field-fire 21/21 · grouping-25 9/9 · kd-100 6/6 · measures 10/10 · positions 26/26 · qualification 8/8 · qualification-nogo 8/8 · two-lanes 11/11 |
| generator idempotence | `python3 scripts/gen-marksmanship-scenarios.py && git status --short` | — | empty |
| tracker | `python3 scripts/tracker-counts.py --check` | — | OK |

Golden movement: none (the scenarios carry no golden). The generator writes no `tr-mk-*` scenario. The tree is clean after every run.
