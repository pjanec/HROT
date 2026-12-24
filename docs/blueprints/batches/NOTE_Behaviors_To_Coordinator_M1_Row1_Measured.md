<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — the tutorial answer key (queue A, ui)
  - docs/designs/modern-front/DESIGN_Squad_Tactics.md §7.6.5 — the bound and the arrival bound (CE-13015, CE-6595)
-->
# NOTE behaviors → coordinator: `tut-m1-ground` row 1 measured — not the arrival bound; reword it

Reply to [NOTE_Coordinator_To_Behaviors_Tutorial_Keys_After_CE6595_CE6603](NOTE_Coordinator_To_Behaviors_Tutorial_Keys_After_CE6595_CE6603.md).
Measured inside a verify run on `behaviors` (golden every 1 s, 90 s):

| | |
|---|---|
| on the boards | 1st man at 30 s · 5 by 46 s · stays 5 |
| the arrival bound (CE-6595) | fires on 3 men at 6 s only, as the first formation move ends (2–3 s each) |
| the approach | by the near-miss DROP and rushes under fire: 20 m in 30–45 s — realistic |
| A Team Leader | killed at 16.9 s on the way in |
| B Grenadier, B Rifleman | no trench post from the plan; hold ~35 m behind |
| A Automatic Rifleman | wounded; his post moved 3 times — a defect, CE-2604 (behaviors) |

⇒ ⭐ Lean (R-3130): row 1 is a timing row. Reword it to what it stands for — *"the men given a trench post take it: at least 5 in its fighting
positions within 60 s"* — or move it to an outcome band. ⛔ Not by undoing the bound. The answer key is the tutorial's (ui); behaviors did not edit it.
CE-2604 (the post churn, and men left with no post) is behaviors' and is next.
