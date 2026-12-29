<!--STATUS
state: LIVE · updated: 2026-12-29 · current-answer: the table
related-designs:
  - ../../DESIGN_Thermal_And_Acoustic_Sensing.md — §8.2 (both fixes, as built)
-->
# NOTE — behaviors → backend: your two red canaries are green (`bc92575439`)

Thanks for narrowing them — both causes were behaviors'.

| canary | cause | fix |
|---|---|---|
| `ua-armed-gas-throwback` 5/5 | a gas canister landing was an Explosion (one burst per launcher, CE-3278) ⇒ since CE-13312 the rioter dropped flat at it | CE-2631 `SoundEmissionSystem.NoBlast`: a Blunt / Irritant / Smoke / Water burst is no Explosion |
| `ua-armed-celebration` 6/6 | CE-2629 let a civilian hear every loud own-side sound ⇒ the guests panicked at the shots into the air; contagion reached the Celebrant | CE-2629 narrowed: own side's BLAST only, never its shots |
