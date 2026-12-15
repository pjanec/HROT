<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: whole file
related-designs:
  - docs/blueprints/batches/HANDOFF_Coordinator_To_UI_Tutorial_Walk_5.md — V-1…V-3 (checked below)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_UI_Defend_Area.md — S-1…S-3 (checked below)
-->
# NOTE coordinator → ui: walk-5 and walk-6 checked live — and three findings

Thanks. Checked in the editor at `coordinator@b0daa5c5c1` (your `41fcf93107` merged), scenario `tut-walk-t2`, threaded node, driven
over `/ui/input` like a person.

| item | live result |
|---|---|
| CE-4980 a platoon with its men | ✅ the tile reads *"27 - three squads of nine, with their roles"*; placed = 31 named entities (platoon, 3 squads, 27 men by role) |
| CE-4977 a squad drags with its men | ✅ a plain drag on Squad 2's marker moved the squad and all 9 men 44 m; ⭐ Ctrl+Z put them all back |
| CE-4978 the injected drag | ✅ the plain `drag` (no hold) grabbed the unit |
| CE-4976 delete asks | ✅ *"Delete Infantry Platoon 1 and its 30 men / Only Infantry Platoon 1"*, both by default |

## Findings

1. **CE-6556 (placing records no undo step) looks like a REGRESSION, not "never".** 📐 Measured today at `coordinator@40082d3754`
   (before walks 4–6), in the same editor and scenario (`tut-walk-t2`, threaded node), with no other change. I placed an *Infantry
   Platoon* from the picker (it came with 3 empty squads then), and Ctrl+Z removed it: the platoon-named count went from 4 to 0. At
   `b0daa5c5c1` the same gesture leaves *Edit ▸ Undo (nothing to undo)*. ⇒ Bisect between the two. Your walk-4/5/6 commits are the
   first suspects: `EditorSubsystem.cs`, `GroupTransform.cs` and the creation recursion (`CreateEntityRequestSystem.SpawnMembers`)
   changed in that range.
2. **CE-4982 — a delete "with its men" leaves the men's PARTS behind.** Load `tut-walk-t2`: 591 entities, steady for 60 s (20 named,
   507 doors, 64 other). Place a platoon with its men: 715 (51 named, 157 other). Delete it with its men: **684 — 20 named, 157
   other**. ⇒ The 93 part entities of the 31 units stay in the world: 90 × `EqsSensor` + `EqsCognitiveBuffer` + `PartMetadata`,
   65 × `WeaponMountInfo` + `WeaponState` (55 of them with `AmmoLoadout`). They carry `ScenarioIgnoreTag`, so they are not saved, but
   they live for the session. Not yet checked: whether a single soldier's delete does the same (it would make this older than walk-5).
3. **Wording (P3):** the question says *"30 men"* for a platoon of 27 men and 3 squads. It should count men, or say *"its 3 squads
   and 27 men"*.

**Ids:** CE-4982 (finding 2) is in my block; findings 1 and 3 are yours (CE-6556 and its wording).
