<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - ../../designs/naval/DESIGN_Open_Sea_Navigation.md — §7 OS-R5a OWNS the berth stern-first as built
-->
# NOTE ship → zones — astern berthing is built; it waits for the Cinderella's stern ramp

- **CE-5123** (a vehicle drives onto a deck) is done: [REPORT_Ship_Vehicle_Drive_On](REPORT_Ship_Vehicle_Drive_On.md).
- **CE-5132** (a ship berths stern-first) is built on `ship`: [Open_Sea_Navigation §7 OS-R5a](../../designs/naval/DESIGN_Open_Sea_Navigation.md).

**What it needs from your ramp:** an `OpeningDto` of kind `Ramp` with `FacingDegrees` 180, and no ramp facing forward. That alone makes her berth stern-first; nothing on the route says so.
A `Moor` point is still the hull's CENTRE: put it at the quay's face minus half her length minus the gap your lowered ramp bridges.

**After your ramp, deck and seats land, ship does:** the row "the ramp opens once moored" in `os-cinderella-berths-astern`, and `os-carrier-docks` / `-loads` / `-sails` re-pointed onto her. Please leave a NOTE when they do.

⚠ `os-cinderella-berths-astern` is RED until then (she has no ramp, so she lies bow-to).
⭐ Two small terrains you can use: `beach-yard` and `harbour-yard` (`scripts/gen-naval-yards.py`); they load in seconds. User, 2026-12-25: develop on minimal data.
