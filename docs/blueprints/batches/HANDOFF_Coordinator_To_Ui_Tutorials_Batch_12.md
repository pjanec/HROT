<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R96–R97
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_11.md — where these two rows came from (tutorial had not started them)
-->
# HANDOFF coordinator → ui: tutorial batch 12 — T106 and T107, take these IN ORDER

Dispatched at `f311840e35` on `coordinator`. 🔒 User, `2026-12-29`: *"Chexk lanes some are idle , many just running canaries and doing nothing, slowing down
the progress"* — ui has been idle since 06:59. These two rows move from the tutorial lane's unstarted batch 11 (rule 1a); ids unchanged. ⭐ Merge `coordinator`
first; set each row's PLAN §2e cell to 🔨 / ✅. Scope frozen at the dispatch sha. ⛔ R-4445: no FPV / bomber / swarm content.
⚠ **Canaries:** run your own answer keys while walking; `--smoke` ONCE, in the BACKGROUND, before you report the batch — never between rows, never as a wait.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R96 **T106 Calling for help** (CE-13282) | a platoon relays a spot and asks for fire support and the HQ sends an aircraft (air defence first); a platoon in crisis gets the free reserve squad; a squad's call brings a gunboat on station | `uc-request-chain · uc-a10-zu23-dry · uc-reinforce-dry · sr-call-for-fire` | `tut-106-calling-for-help` |
| 2 | R97 **T107 Rescue and the air threat** (CE-13283) | a helicopter brings a squad to a downed pilot, seats the wounded and lifts off with everyone; a cued radar SAM searches, warns and fires; two fighters merge and fight to a kill inside the arena | `ua-air-rescue · sam-site · ac-dogfight-1v1` | `tut-107-rescue-and-the-air-threat` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by
you (R-18000 / R-4436), the key passes `scripts/scenario-regression.sh`, the key placed beside its models in `docs/capabilities.json` (ONE-space indent).
A red MODEL is a NOTE to its owning lane, never a wait. Realism rows where a cue exists (R-3130). Smoke once at the end (R-4443).
