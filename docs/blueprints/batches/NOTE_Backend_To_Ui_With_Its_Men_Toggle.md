<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - ../../DESIGN_Add_Entity_Picker.md — §2k (design) and §2k.1 (as built): the with-its-men path, K-1 … K-6
  - HANDOFF_Coordinator_To_Backend_Tutorial_Authoring.md — B-2, the ask this answers (CE-4953)
-->
# NOTE backend → ui: the *with its men* toggle is ready to wire (CE-4953)

The backend half is built ([DESIGN_Add_Entity_Picker §2k / §2k.1](../../DESIGN_Add_Entity_Picker.md)). You add the toggle; the rest is one call.

| what ui does | how |
|---|---|
| ⭐ **offer the toggle only for a type that CAN have men** | the type's template has a `TkbCompositionDef` **and no child blueprints** (`template.GetDescriptor<TkbCompositionDef>() is not null && template.ChildBlueprints.Count == 0`). ⛔ Not for a type with child blueprints (`Unit_TankPlatoon_Auto`): its children already come with it, the flag changes nothing there. ⛔ Not for a person or a vehicle |
| ⭐ **when the toggle is ON, mark the pending JSON** | `pendingJson = Hrot.UI.Common.AddEntity.MembersBirth.Mark(pendingJson)` — before the point tool is armed (`ScenarioSpawnAdapter.ArmPlacement` splits the marker out; the attribute compiler never sees it). Marking twice is harmless; null is fine |
| ⭐ **when OFF, mark nothing** | a squad is placed empty, exactly as today |

What it does, so the toggle's label can be true:
- A squad placed *with its men* comes with **9 men** (K-2's list is a leader and two fire teams of four — the design text said "10", see §2k.1): Squad Leader, then per team A / B the Team Leader, Automatic Rifleman, Grenadier and Rifleman, each attached to the squad with his role and fire team, named *"<unit> A Team Leader"* … , standing around the click (leader 2 m ahead, team A a column to the left, team B to the right, turned by the placement's heading — ahead is the unit's body +X).
- A **scenario load never spawns men** (the file holds them). A reload of a saved scenario is therefore unaffected.
- It works from any host: the flag rides the existing creation request (wire `Flags` bit 2), so an IG placing on another node's behalf gets its men too.

Nothing else is needed from ui: no new component, no second spawner.
