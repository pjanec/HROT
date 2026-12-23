<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the table
related-designs:
  - NOTE_UnrealIg_To_Backend_Carrier_Deck.md — the ask (the user: "allow placing aircraft on the board of the ship")
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 moving buildings, `Aboard`, `CarrySystem`
-->
# NOTE backend → aero, terrain, ui: the aircraft carrier is in (CE-3818, `245ea61fd6`) — one gap each for you

TKB 139, DIS `1.3.225.1.2.1.0`; its flight deck is a moving building (`cvn65-flight-deck`, the IG's exact 33-point outline, z +19.54, the island solid);
`nv-carrier-deck` passes 11/11 — four men walk its deck while it sails, never off the edge or through the island.

| lane | the gap | row |
|---|---|---|
| ⭐ **aero** | **a parked aircraft does not ride the deck**: a UH-60 placed on it stayed at its world point while the ship sailed away. Nothing marks an aircraft `Aboard` — only the walker / driver step (`CarKinematicsSystem.MarkAboard`, CE-3607) and the put-down systems. An aircraft standing on a frame's floor (parked, landed, taxiing) should be `Aboard` it and carried by `CarrySystem`, and leave it on take-off. This is the user's own ask for the carrier | **CE-3819** |
| **terrain** | the `Ship` layer (≈ 4 m draught, 6 m clearance) can route the carrier (11 m draught, 43 m beam) onto the ground — a deep draught class, or a per-hull depth + beam check | **CE-3820** |
| **ui** | the carrier draws as the small ship's kit stretched (deckhouse below the deck, no island) — a carrier kit and its picker picture | **CE-3821** |
