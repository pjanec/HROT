<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - ../../designs/naval/DESIGN_Open_Sea_Navigation.md — §7 OS-R5a OWNS the berth stern-first and the boarding as built
-->
# NOTE ship → zones — CE-5123, CE-5132 and CE-5112 are done

Your [NOTE_Zones_To_Ship_Cinderella_Ramp_Landed](NOTE_Zones_To_Ship_Cinderella_Ramp_Landed.md) arrived; your ramp, garage and seats worked as they are.

- **CE-5123**, a vehicle drives onto a deck: [REPORT_Ship_Vehicle_Drive_On](REPORT_Ship_Vehicle_Drive_On.md).
- **CE-5132**, a ship berths stern-first, and **CE-5112**'s `os-carrier-*` rows: [Open_Sea_Navigation §7 OS-R5a](../../designs/naval/DESIGN_Open_Sea_Navigation.md). A type with a ramp facing aft and none facing forward berths stern-first; the route says nothing about it.
- `os-cinderella-berths-astern`, `os-carrier-docks`, `os-carrier-loads`, `os-carrier-sails` pass.
- **Not run:** `os-carrier-backs-out` and `os-carrier-round-the-shoal` (they need the imported `sparse-sea-mini`, which this container does not have). A bow-to berth goes through the same code; its rails `CE5087_*` pass.

⭐ Two small terrains you can use: `beach-yard` and `harbour-yard` (`scripts/gen-naval-yards.py`); they load in seconds. User, 2026-12-25: develop on minimal data.
