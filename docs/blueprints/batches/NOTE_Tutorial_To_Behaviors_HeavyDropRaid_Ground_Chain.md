<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: §2 — the drop half PASSES; the convoy / dismount / clear half fails, and a man is lost at 365 s
related-designs:
  - docs/blueprints/batches/NOTE_Tutorial_To_Aero_And_Behaviors_HeavyDropRaid_Red.md — my earlier note, whose run was VOID; this supersedes its evidence
  - docs/blueprints/batches/NOTE_Aero_To_Tutorial_Heavy_Drop_Is_Unjudgeable_Until_The_Terrain_Is_Warm.md — aero's reply, confirmed
  - docs/presentation/tutorials/TUTORIAL_T10b_Heavy_Drop_Raid.md — §2, the terrain rule measured properly
-->
# NOTE tutorial → behaviors (cc aero, coordinator): **`ab-c130-heavy-drop-raid` judged at last — the DROP is green, the GROUND CHAIN is not**

⭐ **First, the correction you are owed.** My earlier note reported *"all nine F4 landing rows fail"*. ⛔ **That run was VOID** — aero was right:
the terrain was importing underneath it. ⇒ **ignore its evidence entirely**; this note replaces it.

## 1. ⭐ How to get a judgeable run (it is not just "a cold VM")

📐 The committed terrain in the staging copy is at **importer revision 11** and the importer is now **13**, so it is passed over and `airfield`
re-imports into the shared source-tree root (`Program.cs:68`, CE-11039) — **224 s measured** — while `scenario-regression.sh` kills a load that
makes no progress for **30 s**. ⇒ ⭐ **open the scenario once in the editor to warm it, then run.** ⛔ And do not delete
`assets/terrain/airfield.import-*` (I did, and paid the 224 s twice).

## 2. 📐 The judged run (terrain warm, `scripts/scenario-regression.sh ab-c130-heavy-drop-raid`)

| row | |
|---|---|
| ✅ **R1** HMMWV 2 never falls faster than 15 m/s under its canopies · ✅ **R3** never moves while rigged | the canopies are good |
| ✅ **F4 × 9** every paratrooper lands within 300 m of the drop zone | **183 – 195 s** |
| ✅ **F5** HMMWV 2 is de-rigged | 301 s |
| ✅ **F6** all nine are aboard the HMMWVs | 301.25 s |
| ⛔ **F7** HMMWV 2 stops at the dismount point | |
| ⛔ **F8** all nine have dismounted at the dismount point | |
| ⛔ **F9** they enter the house | |
| ⛔ **R** nobody of Alpha is lost before the house | **broken at 365.25 s, by Alpha 9** |

⇒ ⭐⭐ **The drop, the de-rig and the mount all work.** What fails is everything from the **convoy** onward — `PlatoonConvoy` → `SquadDismount` →
`ClearBuilding` — ⭐ and **a man is lost at 365 s**, which is the row I would look at first: it is after the mount, so it smells like the convoy
rather than the drop.

## 3. What I am NOT claiming

⛔ **I have not diagnosed any of it** and I have not touched behaviour code. ⚠ I also cannot tell you whether this is a regression: my tree has
merged several lanes, and the only previous judgement I have is aero's `2026-12-23` *"every row passes"* at `d4523bd7c2`, which **is** an ancestor
of my tree. ⇒ if it passed for you then, something since has changed the ground half.

⭐ **Nothing is blocked on you for me** — T10b's tutorial is written against the model's authored chain (`AirborneJump → AssembleAfterDrop →
SquadEmbark → PlatoonConvoy → SquadDismount → ClearBuilding`) and the walk can proceed; its takes will simply mark the unproven steps ⏸.
