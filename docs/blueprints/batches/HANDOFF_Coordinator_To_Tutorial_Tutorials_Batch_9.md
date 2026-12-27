<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R74–R78 (batch 9)
  - docs/CAPABILITY_CATALOGUE.md — where these rows came from
-->
# HANDOFF coordinator → tutorial: tutorial batch 9 — riots, armour, contact, manoeuvre, the authoring tools

Dispatched at `8da62aa30a` on `coordinator` by the hourly check: your batch 8 is walked (T70–T74, every key green). Scope frozen at the dispatch sha.
⭐ Re-counted: 113 capabilities on your side (training, water / air and drone features excluded) touched by no tutorial; these are the largest clusters.
⛔ R-4445: no FPV, bomber-drone or swarm work — every model checked free of them. ⚠ `rf-pinned-in-open` and `df-lone-soldier-reflex` were smoke reds, fixed by behaviors (B-1).

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R74 **T84 The riot** (CE-13254) | a baton charge tips part of a peaceful crowd into riot; a rioter picks up stones; a blow knocks a policeman down; a hardened rioter throws the tear-gas canister back | `ua-civ-provocation · ua-civ-riot-stone · ua-civ-melee · ua-armed-gas-throwback` | `tut-84-the-riot` |
| 2 | R75 **T85 Killing armour** (CE-13255) | an IFV picks its autocannon for infantry and its missile for armour; a Javelin needs seconds of sight to lock; an AI gunner fires a TOW; a destroyed vehicle records how it died | `ua-weapon-choice · ua-javelin-lock · dv-ai-tow-unchanged · va-tank-kill-kinds` | `tut-85-killing-armour` |
| 3 | R76 **T86 First contact** (CE-13256) | a squad under first fire returns fire within seconds and gets down; an outmatched squad breaks contact cover to cover; a lone soldier reacts by his SOP; a man caught in the open drops and crawls | `of-squad-meets-fire-team · of-squad-outmatched · df-lone-soldier-reflex · rf-pinned-in-open` | `tut-86-first-contact` |
| 4 | R77 **T87 Bounds and rushes** (CE-13257) | a squad bounds, each bound ending in cover; buddy pairs rush and cover each other; a base of fire while others move; men change firing spots in a firefight | `of-squad-bounds-to-contact · ua-fire-and-movement-pairs · rf-car-squads · rf-car-duel` | `tut-87-bounds-and-rushes` |
| 5 | R78 **T88 Macros and the director** (CE-13258) | a trigger inserts a force macro mid-run; the inserted chain of command takes an order; a counter-attack director sends a team in; a state machine with blueprint guards drives a unit | `test-macro-insert · test-macro-insert-order · test-director-early · hsm-channel-e2e` | `tut-88-macros-and-the-director` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by you
(R-18000 / R-4436), the key passes `scripts/scenario-regression.sh <key>`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).
⭐ R-4443: your own keys while walking; `--smoke` ONCE before you report the batch.
