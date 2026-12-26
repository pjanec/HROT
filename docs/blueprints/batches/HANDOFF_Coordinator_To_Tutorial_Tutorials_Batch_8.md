<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R60–R64 (batch 8)
  - docs/CAPABILITY_CATALOGUE.md — where these rows came from
-->
# HANDOFF coordinator → tutorial: tutorial batch 8 — senses, animals, units, civilians

Dispatched at `898ae790f2` on `coordinator` by the hourly check: your batch 7 is walked (T60–T64, every key green). Scope frozen at the dispatch sha.
⭐ Re-counted across every walker's branch: 217 capabilities (drone features excluded) touched by no tutorial; these are the largest clusters off the training side (ui's).
⛔ R-4445: no FPV, bomber-drone or swarm work. ⚠ Three models were red in the first smoke run and are fixed since (`pe-steps-round-corner` behaviors, `front-log-cover` and
`front-still-vs-recon` backend) — check them green at the start as always.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R60 **T70 Animals in the field** (CE-13240) | a hunter shoots a duck from the air; birds flush and fall silent as men come near, giving them away; a guard dog barks and bites an intruder; soldiers never fire on livestock | `an-duck-hunt · ua-animal-flock-flush · ua-animal-guard-dog · ua-animal-village-fight` | `tut-70-animals-in-the-field` |
| 2 | R61 **T71 Seeing and hiding** (CE-13241) | a high wall blocks sight; men in a dugout are not seen through the earth; a fallen trunk is cover; a still, camouflaged man is seen later than a moving one | `tt-nav-los · ug-dugout-hidden · front-log-cover · front-still-vs-recon` | `tut-71-seeing-and-hiding` |
| 3 | R62 **T72 What they hear** (CE-13242) | listeners place one shooter through walls and doors; two shooters stay two; footsteps round a corner are only a place to look; shell bursts make no phantom enemy | `pe-house-shot · pe-two-shooters · pe-steps-round-corner · pe-shelled` | `tut-72-what-they-hear` |
| 4 | R63 **T73 Units that fight as one** (CE-13243) | two aggregate platoons duel and both take losses; a unit runs out of ammunition; a prepared defender loses men more slowly; indirect fire on a unit | `agg-platoon-duel · agg-out-of-ammo · agg-prepared-defence · agg-shelled-unit` | `tut-73-units-that-fight-as-one` |
| 5 | R64 **T74 Panic in the street** (CE-13244) | fear spreads through a crowd to people who never heard the shots; onlookers ring a hurt man; a panicking civilian runs into an unlocked house; a frightened civilian reacts on top of his order | `ua-civ-contagion · ua-civ-gathering · ua-civ-shelter · df-civilian-ordered` | `tut-74-panic-in-the-street` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by you
(R-18000 / R-4436), the key passes `scripts/scenario-regression.sh <key>`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).
⭐ R-4443: your own keys while walking; `--smoke` ONCE before you report the batch.
