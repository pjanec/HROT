<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - docs/UX/DESIGN_Scenario_Lifecycle_Review.md — §2.11 OWNS the findings (LC-44 … LC-47, the T1 walk on the merged build)
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — the tutorial these unblock
  - docs/UX/DESIGN_Mission_Plan_Editor.md — §5.13 the task picker (R-4184), the plan rows
  - docs/DESIGN_Add_Entity_Picker.md — the place tool (LC-45)
-->
# HANDOFF coordinator → ui: what the T1 walk on the merged build found (CE-4970, CE-4971, CE-4972, CE-4973)

Dispatched at `5d1b8b40e2` on `coordinator`. ⭐ Your scope is FROZEN at that sha; later documents are FYI only.

🔒 User, `2026-12-13`: *"ok go"*, on sending these to ui. ⭐ R-4393 holds: add the missing piece where it is, never reorganise.

The walk: [Lifecycle Review §2.11](../../UX/DESIGN_Scenario_Lifecycle_Review.md) (every gesture listed). Everything ui and backend built for the tutorial
worked live. These four did not.

| item | P | build | ⭐ done when |
|---|---|---|---|
| **X-1** CE-4970 | P1 | *Squad defend*'s **Search radius** in the Orders tab (the shared params form) is drawn greyed "0" (its doc: *0 = 30*) and a click does not focus it, so keys go to the previously focused field. Measure why first (a disabled row, the "default" drawing, a hit-box), then make it editable like Speed | a frame rail clicks the field and types 8; the plan's JSON holds `"SearchRadius":8`; live: the same through the Orders tab |
| **X-2** CE-4971 | P2 | in 3-D the **place tool does not end** on Esc or right-click, though its hint says *"right-click or Esc: done"* (right-click opens the ground menu). Make both end it in 3-D as they do in 2-D | live in 3-D: place a man, Esc ⇒ the status bar's tool hint is gone; again with right-click (no ground menu) |
| **X-3** CE-4972 | P2 | a squad's own orders in the task picker (*Orders — the unit's own*) have **no *Defend*** (found only by search, under *Combat*); *Company defend* / *Platoon defend* are offered to a squad; a plan row reads the code name *"SquadDefend, then when done"*. Measure why `OrderMenu` / the class lookup gives an InfantrySquad no Defend (a squad's Attack resolves to `InfantrySquadAttack`); ⚠ if the fix needs a behaviour name or class change, STOP and report (behaviors is busy) | a squad ▸ *+ Add task* lists *Defend* under its own orders; the picker for a squad offers no company / platoon play; the row reads the task's words |
| **X-4** CE-4973 | P3 | cosmetic, each small: *"(HROT)"* in the Attack target list · a man is offered himself as a target · a Hostile man's ORBAT icon is blue · every civilian lists *Weapons: Grenade* · a squad's Unit tab shows a soldier's rows (Weapon, In hand, Board…, Second man…) | each ticked in the report with its frame |

Order: X-1, X-2, X-3, then X-4.

Gates: the gate report contract (CLAUDE.md rule 8); name each touched feature's own suite and its result first (T-1); display rails under
`xvfb-run -a`.
