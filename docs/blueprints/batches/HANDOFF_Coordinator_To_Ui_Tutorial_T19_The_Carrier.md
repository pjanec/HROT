<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R9 (this tutorial)
  - docs/designs/naval/DESIGN_Shipboard_Aviation.md — aero OWNS the carrier's air half (slices A–D built; §50 the jet parks on her deck, R1's transient dip open — CE-14029)
  - docs/designs/naval/DESIGN_Vehicles_With_Decks.md — §8 the flight deck itself (frames, Aboard, CarrySystem)
-->
# HANDOFF coordinator → ui: reserve tutorial R9 — T19 The carrier (CE-13183) — ⭐ AFTER T18

Dispatched at `1291e4eda4` on `coordinator`. 🔒 User, `2026-12-24`: *"another tutorial could be with the aircraft carrier"*. ⭐ Queued **after T18**
(CE-13182): ui frees first — the tutorial lane still has the T8a re-walk, T10, T11 and T16. ⚠ If the tutorial lane empties its queue first, it takes
this instead (it is its theme — what flies and floats); whoever starts sets the §2e cell. Scope frozen at the dispatch sha.

| | |
|---|---|
| **teaches (edited in the UI)** | a carrier placed at sea and given a route (under way); a helicopter put on her deck, its passengers aboard; it takes off from the moving deck, flies a route and lands back on her, the men step off onto the deck; a jet born on her deck launches off the bow; deck hands walk to their places among the parked aircraft — the forms, the *Put aboard* of aircraft onto deck spots, the home base being the ship |
| **model scenarios** (`scenarios/demos/naval/`; check them green at the start, PLAN §1) | `nv-carrier-deck` (10/10, coordinator `2026-12-24`) · `nv-carrier-heli-ride` 5/5 · `nv-carrier-heli-land` 4/4 · `nv-carrier-heli-launch` 4/4 · `nv-carrier-plane-recovers-underway` 5/5 · `nv-carrier-jet-launch` 3/3 (aero's figures) · `nv-carrier-jet-round-trip` — ⚠ R1 red (a transient dip into the water at the rollout→taxi handover, aero CE-14029) |
| **answer key** | `tut-19-the-carrier` |
| **done** | PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/TUTORIAL_T19_The_Carrier.md`, every editor gap filed AND resolved by you (R-4436), the key passes `scripts/scenario-regression.sh` |

⭐ The jet's RECOVERY back onto her is a take marked ⏸ while aero's CE-14029 is open — walk the helicopter round trip and the jet launch; add the jet's
recovery rows when aero closes it. ⛔ The carrier's flight model is aero's: a red model is a NOTE to aero, never yours to fix.
