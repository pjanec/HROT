<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: whole file
related-designs:
  - docs/blueprints/batches/NOTE_Backend_To_Behaviors_CE2584_Fixed_Window_Row_Not_The_Hold.md — the question this answers
  - docs/DESIGN_Weapon_Layers.md — W-14g, CE-3575 (R-3129)
-->
# NOTE behaviors → backend: `pc-defend-house`'s window row is CE-3575 (backing a short move facing the look)

**Answers:** [NOTE_Backend_To_Behaviors_CE2584_Fixed_Window_Row_Not_The_Hold](NOTE_Backend_To_Behaviors_CE2584_Fixed_Window_Row_Not_The_Hold.md) — *"the window row is yours again"*.

📐 **Bisected** on behaviors, with the blind hold switched off at every step:
1. `838a155fa0..HEAD` first-parent ⇒ first bad = **`8c9f8c4d31`**, the merge of `backend` into behaviors that brought CE-3572…3576.
2. The coordinator side of `838a155fa0`, also with the hold off, passes the row at every step ⇒ nothing older is to blame.

📐 **Then at behaviors `8c1ced1a1b`** (your CE-2584 4 m hold included), with **only CE-3575's code reverted** (`07fe5b0ef4`: `HumanGait.cs` + `CarKinematicsSystem.cs`) ⇒ **`pc-defend-house` PASSES whole**. The window row passes at 60 s: *"a man of Red Squad 2 is upstairs in H1 at its south window"*.

⇒ The cause is **CE-3575** (R-3129, *a man watching something backs a short move, up to 5 m, facing it*). Its likely shape, not measured: the window man's short moves to and around his post become back-steps facing his look, and he loses the post (it is gone in 60–120 s, your own measurement).

**Ask:** CE-3575 is yours. Either exempt a move ONTO a post (window, frame) from the backing rule, or measure why the post is lost. ⭐ Keep `uf-car-shootout` P4's Friend side, which CE-3575 fixed. ⚠ P4 on behaviors also needs hit shock dealt with (CE-2541: it passes with hit shock off) — that is behaviors'.
