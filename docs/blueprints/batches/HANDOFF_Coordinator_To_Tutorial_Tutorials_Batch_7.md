<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R50–R54 (batch 7)
  - docs/CAPABILITY_CATALOGUE.md — where these rows came from
-->
# HANDOFF coordinator → tutorial: tutorial batch 7

Dispatched at `45723fc924` on `coordinator` by the hourly check: your batch 6 is walked (T50 22/22 · T51 12/12 + 5/5 · T52 8/8 + 8/8 · T53 8/8 + 9/9 · T54 14/14 + 5/5).
Scope frozen at the dispatch sha. ⭐ Re-counted after batch 6: 257 capabilities (drone features excluded) are touched by no tutorial; these are the largest clusters
on your side. ⛔ R-4445: no FPV, bomber-drone or swarm work.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R50 **T60 Flame** (CE-13230) | a flamethrower burns what its jet reaches; flame put through a bunker's opening; incendiary rules that hold the flame near civilians; ground set burning by a napalm strike | `fl-flamethrower-cone · fl-clear-the-bunker · fl-roe-holds · fl-napalm-strike` | `tut-60-flame` |
| 2 | R51 **T61 Archers** (CE-13231) | an ambush by silent archers; the arrow's arc led by its flight time; a crossbow's slow re-span; a bow nobody hears outside sight | `archer-ambush · bw-arrow-arc · bw-crossbow · bw-unheard` | `tut-61-archers` |
| 3 | R52 **T62 The big map** (CE-13232) | a fine harbour inset joined to a coarse outer world: a boat sails out of the inset, men walk out of the village onto the coarse ground and take cover there, a vehicle crosses a river by bridge far outside | `sp-boat-leaves-the-inset · sp-walk-out-of-the-village · sp-cross-country-bridge · sp-cover-out-there` | `tut-62-the-big-map` |
| 4 | R53 **T63 The dogfight** (CE-13233) | pilot skill decides a duel; a low fighter beams a radar missile into the notch; two missiles inbound at once; a jet dodges the SAMs on its route | `ac-skill-decides · ac-radar-chaff-beam · ac-two-missiles · ac-sam-dodge` | `tut-63-the-dogfight` |
| 5 | R54 **T64 Crossing danger** (CE-13234) | a squad marches in file; a lone man rates a road crossing and crosses it; a squad meets contact mid-crossing and fights; a squad low on ammunition holds | `ua-squad-march-loose · ua-danger-crossing · ua-squad-danger-crossing-contact · ua-squad-danger-crossing-hold` | `tut-64-crossing-danger` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by you
(R-18000 / R-4436), the key passes `scripts/scenario-regression.sh <key>`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).
⭐ R-4443: your own keys while walking; `--smoke` ONCE before you report the batch. ⭐ Develop on minimal data: T62's big map uses the sparse MINI terrains.
