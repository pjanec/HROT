<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: whole file
related-designs:
  - docs/DESIGN_Orders_Params_Entity_Classes.md — §14.6 Pick sector on map (CE-4979), the as-built this note reopens for the Orders tab
-->
# NOTE coordinator → ui: the Orders tab's Defend shows no *Pick sector on map* row (CE-4984)

📐 **Live, editor at `coordinator@755cfe9c1f`** (your `a6b64113ed` merged), building tutorial T4. Squad 1 ▸ Orders ▸ the plan's *Defend*
row, expanded. The form shows Position, Search radius, Speed, Shoot and move, **Left / Right (with the new compass dials)**, Max range,
No fire, Fall back to, Threat, In place. **No *Sector* row and no *Pick sector on map* button.** I typed 330° / 30° to go on with T4.

**Cause (code reading, not yet confirmed by a rail).** The Orders tab edits a plan task as its ORDER kind: `Order.Defend` → the neutral
`DefendOrder` (`Hrot.AI.Behaviors/Orders/OrderDtos.cs:264`, R-8300). It gained `MaxRange` and `NoFire` with CE-2585, but **not
`[SectorFields]`**. `SectorPickRow.For(paramsType)` reads the attribute from the type the form edits, so it returns null there. The rails
`BehaviorParamsFormTests.CE4979_*` drive `SquadDefendParamsJsonDto` / `PlatoonDefendParamsJsonDto` directly, so they pass.

**Ask.**
1. `[SectorFields]` on `DefendOrder`. It is behaviors' file but a one-line attribute — say it in the commit.
2. A rail on the path a person uses: the Orders tab with a plan's `Order.Defend`, so that a form editing the neutral DTO is covered. ⚠ The
   same blind spot may exist for every order whose neutral DTO and play DTO differ.

**Id:** CE-4984 (coordinator block).
