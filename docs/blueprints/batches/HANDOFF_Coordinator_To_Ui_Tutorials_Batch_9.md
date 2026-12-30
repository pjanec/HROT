<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R88–R92 (batch 9)
  - docs/CAPABILITY_CATALOGUE.md — the capabilities these tutorials cover (no tutorial touched them before)
  - NOTE_Coordinator_To_All_Lanes_Duplicate_Fixes_At_Merge.md — the two pick rows (item 0)
-->
# HANDOFF coordinator → ui: batch 8 (already waiting), then the pick-row unification, then tutorial batch 9

Dispatched at `7451ceaf9c` on `coordinator`. 🔒 User, `2026-12-27`: *"Find tutorial work for ui"*. ⚠ Your wake-ups are off and your branch does not have
**batch 8** yet — ⭐ **merge `coordinator` first**; you start each row yourself, setting its PLAN §2e cell to 🔨 / ✅. Scope frozen at the dispatch sha.

## Order

1. ⭐ **Batch 8** — [HANDOFF_Coordinator_To_Ui_Tutorials_Batch_8.md](HANDOFF_Coordinator_To_Ui_Tutorials_Batch_8.md): T75 Episodes and attempts · T76 Scoring the shot ·
   T77 Check-in, refused and retried · T78 Sights and HUDs (CE-13245…13248).
2. ⭐ **Unify the two *Pick on map* rows (CE-13273)** — you own the editor. The all-lanes merge kept BOTH: drone's `PlacePickRow` (CE-15024) and tutorial's
   `PointPickRow` (CE-18077), Point first and Place as the fallback, with the `CE15024_…` rail relaxed to "either path, 5 cm". ⇒ ONE row, ONE rounding rule;
   keep both lanes' rails' intent in `BehaviorParamsFormTests` (the feature's own suite). Shared and unified, never duplicated (CLAUDE.md).
3. ⭐ **Batch 9** — below. Chosen from `docs/capabilities.json`: 173 capabilities had no tutorial on `coordinator` / `ui` / `tutorial` / `drone`; these are the
   ground, buildings and people clusters among them.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R88 **T98 Editing the built world** (CE-13268) | a solid block made enterable; a baked building removed so men walk across its footprint; a killed vehicle's wreck closing a gate and a charge reopening it — the terrain-edit tools and the wreck | `te-make-enterable · te-remove-building · wreck-blocks-street` | `tut-98-editing-the-built-world` |
| 2 | R89 **T99 Friend, foe and civilian** (CE-13269) | a soldier shoots the most threatening hostile and never the civilian; a covert armed man turns hostile only when he aims; only the patrol that saw him remembers — the sides, the civilians and the covert man placed | `ua-threat-ranking · ua-armed-draw-aim · ua-armed-blend-back · civ-afghan-village` | `tut-99-friend-foe-and-civilian` |
| 3 | R90 **T100 The platoon defends** (CE-13270) | a platoon given an area and a wide sector places its squads, holds fire until the enemy is in range; a guard picks its posts — the Defend order and its sector authored | `pc-defend-dry · pc-defend-house · pd-area-wide-sector · ia-area-defend` | `tut-100-the-platoon-defends` |
| 4 | R91 **T101 Grenades and suppressing fire** (CE-13271) | a grenade over a wall bursting by its fuze, injury by posture and cover, men running clear or throwing it back; bursts sized by range at a remembered position | `bt-grenade-posture · rf-grenade-reaction · ua-grenade-or-rifle · rifle-bursts` | `tut-101-grenades-and-suppressing-fire` |
| 5 | R92 **T102 Sentries and the senses** (CE-13272) | a sentry's view cone hides a man behind him until seen or heard; a hidden enemy remembered, then forgotten; a man crouched in a tree line not seen across the field | `ld-sentry-surprise · pe-seen-then-hidden · pe-seen-shooter · front-line-terrain-short` | `tut-102-sentries-and-the-senses` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by
you (R-4436), the key passes `scripts/scenario-regression.sh`, and the key placed beside its models in `docs/capabilities.json` (ONE-space indent). A red
MODEL is a NOTE to its owning lane, never a wait. Realism rows where a cue exists (R-3130).
