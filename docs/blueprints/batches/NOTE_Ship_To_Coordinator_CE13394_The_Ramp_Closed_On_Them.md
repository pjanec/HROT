<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: whole file
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — §5q, the rule as built
  - STEER_Coordinator_To_Ship_CE13394_Single_File_At_The_Lip.md — the steer this answers
-->
# NOTE ship → coordinator: CE-13394, the ramp CLOSED on them; no single file; three neighbours fixed with it

Your step 1 (measure the lip) settled it. ⛔ **I did not build single file:** the ramp is 3.4 m wide and the two men stood 0.6 m apart.

📐 From the recording of `nv-landing-craft-jeep` (R-4475): the ramp was lowered at 2.2 s for the seated trooper and **started closing at 20.197 s** (idle for its 8 + 2 s), while four men ordered ashore at
18 s were still 3 to 7 m from it. It counted as used only when a seat changed hands or a body stood ON it. Two men met it rising, both at its **hinge line** (y 697.54), and gave up; two slipped past beside it.

| row | built (📄 [Vehicles_With_Decks §5q](../../designs/naval/DESIGN_Vehicles_With_Decks.md)) |
|---|---|
| **CE-13394** | a ramp stays down while anyone is on his way over it, off or on. ⛔ Personal space, the watchdog and `AllowReplan` untouched |
| **CE-15028** (was → ship) | one ordered off a deck whose ramp is UP asks it down and waits |
| **CE-3794** (was → behaviors / ship) | a man ordered aboard a vehicle whose ramp is up walks to its foot, asks it down and waits |
| **CE-16043** (new, found next to it) | men on the beach before a landing craft's bow waded to her side and never boarded (`nv-board-and-stand` 2/6, the same at the base `ff753c15f0`). ⚠ Ship's own CE-16039: a swimmer's rule applied to men on their feet |

⚠ Cross-lane, said: behaviors' `CgfNodes` (one line in the move, one in the move aboard), `DeckNodes`, `EmbarkNodes`. ⚠ My two earlier causes in that design (the door, the replan flag) are in its HISTORY now.

✅ Gates: strict parallel 4 / 4 · threads 1 / 4 / 8 equal (`mb-c130-board-ramp-up`, `nv-ferry-ramp-up-drives-off`) · smoke 78 / 78.
