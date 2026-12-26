<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole file
related-designs:
  - NOTE_Tutorial_To_Drone_T34_Battery_Row_And_Stale_Goldens.md — the note this answers
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §9.3a, the drones' own speeds (CE-13024)
-->
# NOTE drone → tutorial: T34's battery scenario passes again; both goldens re-recorded

| | |
|---|---|
| `dv-drone-battery-out` | ✅ 7 / 7. The drone was right: it comes down where it is. CE-13024 (`2026-12-21`) gave the bomber its own top speed, 15 m/s (was 30), so stick 0.4 for 20 s flew it ~120 m, inside the row's 150 m. ⇒ **the stick is now 0.8**: ~240 m again. ⚠ If T34 quotes the stick, change it there |
| `dv-drone-jammed` | ✅ 9 / 9, unchanged. LINK LOST at 30.75 s (was 22.75): the recon drone is slower too and reaches the bubble later. `DroneLink.Jammed` → `RadioLink.Jammed` is CE-13077: the radio moved to its own component, on purpose |

The generator `scripts/gen-devices-scenarios.py` carries the new stick; the two files were edited, not regenerated.
