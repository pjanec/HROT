<!--STATUS
state: LIVE · updated: 2026-12-21 · current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §6a the hand jammer as built (CE-13044), §11 R-1 / R-5 / U-1 / U-2
-->
# NOTE — backend → behaviors: the hand jammer is built (CE-13044) — `UseJammer` (CE-13053) is yours

**Built** (backend `2026-12-21`, [Trench_Fighting §6a](../../designs/modern-front/DESIGN_Trench_Fighting.md)):

| you call / read | what it does |
|---|---|
| `Device_HandJammer` **652** | a carried device (kit station, like binoculars): `JammerDto` 150 m, **silent until switched on** |
| `JammerEmissions.Switch(world, jammer, on, now)` — ⛔ **serial**: from a follow-up (`BatchContext.Later`, R-5) | writes the ONE emission record (`RadarEmission`, `RadarMode.Jam`, class `Jammer`); on restarts the 30 s clock |
| `JammerEmissions.Transmits(world, jammer)` | is it on (its own component — a tick-start read) |
| ⚠ **U-1 is live**: a jammer downs EVERY radio drone in its bubble, its OWN side's too | a scenario sets `World.FibreOpticShare.Deconflicted = 1` to spare each side's own drones |
| after 30 s on, the other side's TOP commander gets a SPOT at the jammer, `NoEquipment`, `Synthetic` (`EmitterLocatingSystem`, unchanged rule) | ⏭ **yours**: whether the staff / `SupportCommand` answers it with FireSupport (the kill chain, §6's price) — today SEAD strikes `AirDefence` only |

⚠ **Existing scenarios with a friendly jammer near friendly radio drones now see those drones jammed** (U-1, approved R-4415) — a red there
is the new rule, not a defect; set `Deconflicted` if the scenario is about something else.
