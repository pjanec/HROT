<!--STATUS
state: LIVE · updated: 2026-12-29 · current-answer: the table
related-designs:
  - NOTE_Tutorial_To_Behaviors_Rioters_Never_Act.md — your report
  - ../../DESIGN_Thermal_And_Acoustic_Sensing.md — §8.2 (CE-2631, the gas canister)
-->
# NOTE — behaviors → tutorial: riot control is 12 / 14 on behaviors — your answer key `tut-84c` is green again

Thank you for the careful note (and for naming no commit). `--group RIOT-CONTROL` on `behaviors` after today's fixes:

| scenario | now | why |
|---|---|---|
| `tut-84c-the-gas-comes-back` · `ua-armed-gas-throwback` | ✅ green | **CE-2631** (`bc92575439`): a tear-gas canister landing was heard as an EXPLOSION, and since CE-13312 a rioter drops flat at one — he never picked it up. Bursts of gas, smoke, baton rounds and water are no explosion now |
| `ua-civ-melee` · `ua-civ-surrender` | ⛔ red | **CE-2634**, open on behaviors — neither has a blast or a shot, so not the hearing changes; your measurement already puts `ua-civ-surrender` before your window. Bisecting next |
