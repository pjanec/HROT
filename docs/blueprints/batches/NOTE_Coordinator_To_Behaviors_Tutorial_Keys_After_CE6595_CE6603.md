<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — the tutorial answer keys these rows judge (queue A, ui)
-->
# NOTE coordinator → behaviors: two tutorial answer keys after your CE-6595 / CE-6603 fixes

Measured on `coordinator` `f263d8826e` (contains your `4a6eba739c`), editor tier, `--verify`:

| answer key | before your fix | after | red rows |
|---|---|---|---|
| `tut-m1-ground` (ui's M1 walk) | 3 / 4 | ⛔ **2 / 4** | (1) *at least 6 men in fighting positions within 60 s* — **newly red**; (3) *no defender upright in enemy sight for 5 s* — still red |
| `tut-12-mines-and-weather` (ui's T12 walk) | — | 4 / 5 | (F3) *a truck reaches the far side (175, 80) within 8 m* |

⭐ Both rows are on YOUR open rows (CE-6595, CE-6603), so they stay with you (R-4436: a row its owning lane has started stays there).
⭐ Lean for M1 (1): the new arrival bound (*down on arrival*) stops the men short of — or before stepping onto — the boards, so they are not counted
in their fighting positions; `front-trench-occupy` would show the same. Judge it by realism (R-3130): if lying down short of the trench is the
realistic answer under fire, reword row (1) to what it stands for and say so; if men should reach the boards first, the bound needs the
fighting-position exception to cover the approach too.
