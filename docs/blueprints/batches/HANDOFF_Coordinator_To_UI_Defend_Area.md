<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: whole file
related-designs:
  - docs/DESIGN_Orders_Params_Entity_Classes.md — §13 / R-2003 (a sector is an area entity), the Designate ▸ Set sector gesture (CE-2149), the params form (§14.3)
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — §13 sectors, DA-36 (the EA), DA-52 (a platoon's arc split among its squads)
  - docs/UX/DESIGN_Mission_Plan_Editor.md — the Orders tab and its map picks
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — the Defend-area tutorial part these unblock
-->
# HANDOFF coordinator → ui: Defend an area, authored by a person (walk 6, R-4397)

Dispatched at `f98daa1d76` on `coordinator`. ⭐ Your scope is FROZEN at that sha; later documents are FYI only. R-4393 holds: fill the
gaps in place, no reorganising. Queue it after walk-4 (CE-4974) and walk-5 (CE-4976…4978).

🔒 **User, `2026-12-15`:** *"I will also need a \"Defend area\" order demonstrated … user defines/selects an area, game ai will make the units
to defend this area"* · *"what about the sectors … how can user draw/specify them?"* · on the three leans below: *"the defend-area:
accepting your leans"* (R-4397).

**Measured (editor at `40082d3754`).**
- Defend exists for a squad (`SquadDefend`, which includes the squad of one), a platoon (`PlatoonDefend`) and a company (`CompanyDefend`).
- The AI picks the posts itself: windows, the roof, and cover within the search radius.
- The order already HOLDS the sector and saves it with the plan:
  - squad: `Left` / `Right` bearings;
  - platoon: also `MinRange` / `MaxRange` — and the platoon splits its arc among its squads (DA-52).
- A person can only TYPE the sector, in compass degrees. Nothing draws it.
- *Designate ▸ Set sector* appears only while running (`Modes = Running`). It picks an existing drawn area and fills an order field that accepts one; only the hill attack has such a field.

| item | P | build | ⭐ done when |
|---|---|---|---|
| **S-1** CE-4979 | P1 | **Draw the sector on the map.** Beside the Defend form's Left / Right (squad and platoon): *Pick sector on map*. First click = the left edge, second click = the right edge, both measured from the order's Position. The arc draws live while picking (the same arc `CommandPictureGizmo.DrawArc` draws for a man's sector). For a platoon, a third click sets the outer range (`MaxRange`). It writes the existing fields, so they save with the plan. Esc cancels; Ctrl+Z undoes it as one step. | **A mockup first** (house style, `scripts/mockup_kit.py`, R-4143). A rail: two picks ⇒ the bearings, measured clockwise from north; the arc drawn in the frame. Live: a squad defends a house with a drawn sector and mans the windows facing it |
| **S-2** CE-4980 | P1 | **A platoon / company "with its men" comes with its soldiers.** Today *Infantry Platoon* with *with its men* ticked places the platoon and 3 squads, each with **no soldiers** (measured: 4 entities in total). The expansion must recurse: platoon → squads → men, company → platoons → … | Placing an Infantry Platoon gives 3 squads of 9 men, each named by role. One undo step. A rail on the composition walk |
| **S-3** CE-4981 | P2 | **NoFire areas from drawn areas.** In the Defend form: pick up to 4 drawn areas no round may end in (`EngagementArea.NoFire`). ⚠ **Not ui-only:** the Defend order has no NoFire field today (`DefendOrder`, `SquadDefendParamsJsonDto`). Behaviors adds the field, and the play passes it into the sector event. Ask behaviors for the field first, then the form shows it through the shared params form (an area pick, as `targetAreaNetworkId` is). | A squad with a NoFire area over a friendly house never fires into it (a scenario row) |

**Out of scope (R-4397):** a drawn polygon as the defended ZONE itself, and a Defend for vehicles. Both are behaviour design, left for later.

Gates: the gate report contract (CLAUDE.md rule 8). Run the params form's and the Orders tab's own suites first (T-1). Also run
`scripts/scenario-regression.sh sq-defend-house,pc-defend-dry,tut-2-squad-house`.

**Ids:** CE-4979, CE-4980, CE-4981. Allocate any new row from ui's block.
