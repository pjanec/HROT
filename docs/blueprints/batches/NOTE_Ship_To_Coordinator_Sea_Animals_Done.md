<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: whole file
related-designs:
  - ../../designs/animals/DESIGN_Sea_Animals.md — §7 as built
-->
# NOTE — ship → coordinator: CE-13481, the dolphins and the shark, is done (`2027-01-02`)

Answers [the handoff](HANDOFF_Coordinator_To_Ship_Sea_Animals.md); all stages. The types are in [the earlier note](NOTE_Ship_To_Coordinator_Sea_Animal_Types.md). As built, with what differs from the design: [§7](../../designs/animals/DESIGN_Sea_Animals.md).

| gate | |
|---|---|
| `sa-dolphin-porpoise` · `sa-dolphin-bow-ride` · `sa-dolphin-curious` · `sa-shark-circle` · `sa-shark-attack` | 10 / 10 · 6 / 6 · 6 / 6 · 6 / 6 · 9 / 9 |
| strict parallel (`sa-shark-attack`, `sa-dolphin-bow-ride`); threads 1 / 4 / 8; a second run (`sa-dolphin-porpoise`) | no undeclared read; equal; equal. ⚠ taken before the shark's last change (it lines up before it runs) |
| rails | `SeaAnimalMotionTests` 6, `SeaAnimalBehaviorTests` 9 cases, `CE13481_TheSeaAnimals_…` 2; `CivilianHsmTests`, `AnimalHsmTests`, `NavalMotionTests` green |
| `Hrot.Core.Tests` | 571 / 1: `R1067_NoTwoBuiltInTkbTypes_ShareADis`, the household car (1057) shares the civilian car's DIS — CE-13446, not this |
| smoke | 78 / 78 |

**Left open:** the showcase (no nice terrain with a sea) · a swimmer flees for the shore only, not for a boat · HROT's own 3-D view has no body for them (Unreal draws them).
