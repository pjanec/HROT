<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2b B3b (this tutorial) · §3.7 T10, which it follows
  - docs/designs/air-attack/ — aero OWNS the C-130, AirDrop and the cargo canopies (CE-13160…CE-13166, R-4433); behaviors owns the stick's ground operation
-->
# HANDOFF coordinator → tutorial: B3b — T10b The heavy-drop raid (CE-13184) — ⭐ right AFTER T10

Dispatched at `99276efdb4` on `coordinator`. 🔒 User, `2026-12-24`: *"also the ac130 multi-drop followed by land operation if not already done"*.
⭐ Read as the **C-130** multi-drop (there is no AC-130 gunship type in the repo — the C-130 is the one that drops). ⛔ Not already done: T10 (B3)
lists `ab-c130-heavy-drop-raid` as a model, but its outline (§3.7) builds only the helicopter assault and the static-line stick — the vehicles, the
de-rig and the ground operation were never in it. Scope frozen at the dispatch sha.

| | |
|---|---|
| **teaches (edited in the UI)** | a C-130 placed with two HMMWVs in its hold and a nine-man stick aboard; its run-in and drop zone; the drop order (vehicles over the ramp under cargo canopies, the men by the doors after them); after landing the stick frees the vehicles, mounts, drives to a dismount point and clears a house — every order given in the editor, and showing each phase happen |
| **builds on** | T10's C-130 placement (do T10 first; reuse what it taught) |
| **model scenario** (check it green at the start, PLAN §1) | `scenarios/demos/air/ab-c130-heavy-drop-raid` — drop to house (aero CE-13160) — aero: every row passes `2026-12-23` (`d4523bd7c2`). ⚠ coordinator `2026-12-24` could NOT re-run it: on a cold VM its terrain `airfield` imports on first use and the verify gives up after 30 s with *"the scenario's load made no progress"* — warm the terrain first (open the scenario once in the editor) before trusting a red |
| **answer key** | `tut-10b-heavy-drop-raid` |
| **done** | PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/TUTORIAL_T10b_Heavy_Drop_Raid.md`, every editor gap filed AND resolved by you (R-4436), the key passes `scripts/scenario-regression.sh` |

⛔ The aircraft, the drop and the canopies are aero's; the stick's march and the clearing are behaviors' — a red model is a NOTE to its lane.
Queue after it unchanged: T11, then T16.
