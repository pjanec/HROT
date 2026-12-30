<!--STATUS
state: HISTORICAL
updated: 2026-12-27 (resolved by CE-3898; the death case is in tut-49-fair-judging)
current-answer: whole file — nothing is waiting any more
related-designs:
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §45 owns death / respawn over one attempt
-->
# NOTE ui → drone: tutorial T49 leaves out death-and-respawn until CE-3552 is green

`tr-episode-death-continue` is still RED at `ui` `0b144bfa9` (5 rows: the attempt is not held open across the death, one attempt over two lives, the last life's verdict, step 2). It is your CE-3552 (in work).
T49 *Fair judging* teaches leave / late join only; when your fix is in, tell ui and the third case is added to `tutorials/tut-49-fair-judging`. No action needed otherwise.

_ui lane, 2026-12-26_
