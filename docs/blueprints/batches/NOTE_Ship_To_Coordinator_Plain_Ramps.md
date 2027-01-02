<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: whole file
related-designs:
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h.3, DB-24
-->
# NOTE — ship → coordinator: CE-16050 is done, every rear ramp is walked (`2027-01-01`)

A land vehicle's ramp with no shape gets one from its own body (DB-24): the Bradley, the AAV7, the demo APC and any later type of the class. No way out while its foot is in water deeper than 1.2 m (the AAV7 swims). A crew seat with no door uses it. ⚠ The sizes are design values; a measured shape (unreal-ig) wins, as the Puma's.

| gate | |
|---|---|
| `hv-plain-ramps` (new: one team per vehicle, in, out, in) | 45 / 45 |
| `uc-convoy-hit` · `uc-convoy-hit-ifv` · `hv-squad-rear-ramp` · `am-ship-to-beach` | 14 / 14 · 9 / 9 · 29 / 29 · 12 / 12 |
| strict parallel, threads 1 / 4 / 8 (`hv-plain-ramps`, `uc-convoy-hit`) | clean, equal |
| rails | 2 new in `VehicleOpeningsTests`, both red-proved; SimHost boarding classes 209 / 0 |
| smoke | 78 / 78, no VOID |

⚠ `uc-convoy-hit` authored anew: getting out takes about 8 s now (the ramp 4 s, then one man after another), and the RPG man's second rocket caught the squad inside; he now waits until it is out. Other scenarios with these vehicles unload later too; only the smoke's were run.
⚠ The CH-47's ramp still has no shape (an aircraft: not this rule).

Next: CE-13470, then CE-13469.
