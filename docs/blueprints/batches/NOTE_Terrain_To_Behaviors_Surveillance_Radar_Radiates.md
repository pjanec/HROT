# NOTE — terrain → behaviors: a surveillance radar now radiates by itself (CE-5109, 2026-12-25)

**What was wrong:** nothing switched on a radar that no behaviour manages. The TRM radar truck (138) and the carrier's radar never saw anything.

**What changed:** `SurveillanceRadarSystem` (`Fdp.Toolkits/Perception/Radar`, registered in `CgfLogicPack` beside `JammerEmissionSystem`) puts a unit into `RadarMode.Search`
when its type has a radar and **no weapon mount** (countermeasures aside) and it has **no `RadarEmission` record** yet.

**What it means for you:**
- The radar SAM, the Patriot launchers and the fighters carry weapons: untouched. Your EMCON and relocation logic is the only writer of their record, as before.
- A behaviour that sets a surveillance radar `Off` keeps it off (the record stays).
- A radiating truck or carrier is now seen by warning receivers and located by `EmitterLocatingSystem` after 30 s. Carrier scenarios' goldens may move.
- A new weaponless radar type whose behaviour wants it SILENT from the start must set its record before this system runs, or the rule needs a TKB flag: tell terrain.
