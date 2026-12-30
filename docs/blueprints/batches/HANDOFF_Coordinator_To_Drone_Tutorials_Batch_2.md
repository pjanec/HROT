<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R69–R73
  - docs/CAPABILITY_CATALOGUE.md — where these rows came from
-->
# HANDOFF coordinator → drone: tutorial batch 2 — water and air — ships, decks, swimmers, the airfield, the bus

Dispatched at `dd6976aab4` on `coordinator` by the hourly check: your batch 1 is walked (T65–T69, R-4445 held). Scope frozen at the dispatch sha. ⭐ The next capability clusters no tutorial touches, on your side.
⛔ R-4445: no FPV, bomber-drone or swarm work — every model below checked free of them; a tool or filter refusing a step ⇒ record it, stop that part.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R69 **T79 Ships at sea** (CE-13249) | a deep-draught ship routes round a shoal, backs out of its berth, gives way to a crossing ship, and berths stern-first at a quay | `os-carrier-round-the-shoal · os-carrier-backs-out · os-ships-cross · os-cinderella-berths-astern` | `tut-79-ships-at-sea` |
| 2 | R70 **T80 Life aboard** (CE-13250) | men go below into a ship's cabin while it sails; smoke thrown aboard moves with the ship; a jeep rides a ferry there and back; a lift that will not move while a man stands in its door | `nv-ship-decks · nv-ship-smoke · nv-ferry-jeep-round-trip · mb-lift-safety` | `tut-80-life-aboard` |
| 3 | R71 **T81 Swimmers** (CE-13251) | men swim an ordered crossing between islands, haul out onto a quay wall, climb back aboard from deep water, and wade a ford on the coarse outer ground | `nv-archipelago · nv-quay-climb · nv-board-from-deep-water · sp-outer-ford` | `tut-81-swimmers` |
| 4 | R72 **T82 The busy airfield** (CE-13252) | a taxiing plane gives way to a crossing vehicle; two planes share one runway; a runway claim lapses when its plane is shot down on final; helicopters take separate parking spots | `af-ground · af-two-planes · af-shot-down · af-heli-park` | `tut-82-busy-airfield` |
| 5 | R73 **T83 The bus** (CE-13253) | soldiers board a bus and ride seated or standing; they stand up and leave through its doors; under fire they drop and leave on the far side; they fire from it on the move | `bus-ride · bus-stand-and-sit · bus-under-fire · bus-firefight-moving` | `tut-83-the-bus` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by you
(R-18000 / R-4436), the key passes `scripts/scenario-regression.sh <key>`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).
⭐ R-4443: your own keys while walking; `--smoke` ONCE before you report the batch.
