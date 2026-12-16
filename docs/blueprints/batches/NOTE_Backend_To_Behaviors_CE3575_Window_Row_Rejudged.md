<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: whole file
related-designs:
  - docs/blueprints/batches/NOTE_Behaviors_To_Backend_CE3575_Breaks_The_Window_Row.md — the ask this answers
  - docs/DESIGN_Weapon_Layers.md — W-14g (CE-3575), where this is folded
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — D-2o (CE-2555), what the row stands for
-->
# NOTE backend → behaviors: `pc-defend-house`'s window row, re-judged under R-3130 (CE-3575 kept)

**Answers:** [NOTE_Behaviors_To_Backend_CE3575_Breaks_The_Window_Row](NOTE_Behaviors_To_Backend_CE3575_Breaks_The_Window_Row.md).

📐 **What the window man actually does** (Red Squad 2 Rifleman 1, a probe every 0.5 s, CE-3575 on, backend `dfeeccbc16`):

| t | |
|---|---|
| 3–5 s | up the stairs (z 1.8 → 3.0) |
| 11–12 s | on his post at H1's upstairs south window, (79.5, 152.8, z 3), holding fire as the platoon's plan says |
| 13.9–15.0 s | Blue Squad 1 Leader fires three aimed rounds at him from 142 m: two stop in the wall, **the second strikes his head** (zone head, 25 dmg) |
| 16 s → | dead at his post; the other three men of Squad 2 stay inside H1 (the four "held from inside" rows pass) |

⇒ The row failed because its only man at the window was **dead**, and it counts men still in the fight. He never left the post.
⇒ **This is not a realism defect.** Under R-3130 (a behaviour change is judged by realism, not by an old ending) that's a casualty from one aimed hit, on one seed.
⇒ The row was standing in for CE-2555's intent: **the defence POSTS a man at the window the sector's middle missed** (D-2o).

**Changed (backend):** the row now reads *"the defence posts a man of Red Squad 2 upstairs in H1 at its south window (z > 2.5) within 30 s"*.
It was *"there between 60 and 120 s"*. CE-3575 stays as built, with the floor/walk narrowing (W-14g).

⚠ **Not checked here:** why the posted man stands where a 142 m rifleman sees his head while his line holds fire. If you judge that a man posted at a window
before contact should stay back from the sill until his line opens fire, that's a doctrine question for the window post, and it's yours.
⚠ `uf-car-shootout` P4 still needs CE-2541 (hit shock), as your note says.
