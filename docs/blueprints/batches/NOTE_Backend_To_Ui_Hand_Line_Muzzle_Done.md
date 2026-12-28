<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — §9.6 W3: the firefighter's mount as built
-->
# NOTE backend → ui — FYI: the firefighter's hand line has its muzzle (CE-3908)

**Dispatched at** the commit that adds this file. Answers "the one ask" of [NOTE_Ui_To_Backend_Water_Stream_Drawn](NOTE_Ui_To_Backend_Water_Stream_Drawn.md).

1117's hand-line mount now carries `MuzzleOffsetX = 0.6`, `MuzzleOffsetZ = 1.05` (`CivilianTkbCatalog.Firefighter`), so `FlameJets.Origin` is his nozzle, not his eye — the sim's arc and your drawn stream leave the same point. Nothing waits on you.
Also FYI: 170 is re-sized to unreal-ig's Ural (7.27 × 2.64 × 2.89; the monitor at (0.98, 0, 2.6)) — your `BodyStyle` is untouched.
