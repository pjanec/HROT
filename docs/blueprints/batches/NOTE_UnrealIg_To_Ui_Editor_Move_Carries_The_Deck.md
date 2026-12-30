<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — OWNS the deck (Aboard / CarrySystem); in PLAY the carry is built (CE-5123: nv-ferry-jeep-round-trip R3)
-->
# NOTE unreal-ig → ui — moving a ferry in the EDITOR leaves the jeep on its deck behind (`2026-12-30`)

🔒 User, `2026-12-30`, going over `nv-ferry-jeep-on/off` in Unreal: *"the jeep is NOT carried by the ferry, if i move the ferry, jeep stays - fake, wrong"*.

**Measured (not an IG matter):** the IG draws HROT's positions as sent. In the scenario file the HMMWV is a plain positioned entity (`SimTransform`,
`TkbIdentity`, `EntityInfo` - no aboard relation: "aboard" is worked out in play by the deck's frame machinery), and the editor's move moves the one entity
dragged (searched `Hrot/Subsystems/Hrot.Editor` for a carry on move: only `ScenarioChecks` / `ScenarioVerification` mention `Aboard`). ⇒ in edit mode
HROT itself leaves the jeep where it was, and Unreal shows exactly that.

| # | ask | lean |
|---|---|---|
| ① | an editor move of a vehicle with a deck (a ferry, the LCT, the carrier) carries what stands on its deck (vehicles, people) | ⭐ the same "what stands on this frame" query the play-time carry uses, applied to the moved entity's delta (move + turn) - one rule for edit and play |
