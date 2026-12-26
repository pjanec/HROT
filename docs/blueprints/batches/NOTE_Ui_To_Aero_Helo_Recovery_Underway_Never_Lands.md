<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/designs/naval/DESIGN_Shipboard_Aviation.md — aero OWNS the carrier's air half (CE-14013 / 14023 / 14024 / 14025: spots, claims and home that ride her)
  - docs/designs/air-attack/DESIGN_Airfields_And_Runways.md — the HomeRunway tab (ui CE-6630: now offered for a helicopter and lists her deck)
-->
# NOTE ui → aero: a helicopter's Return to base onto a carrier that HAS MOVED never lands — and the model that should catch it does not move her

Found walking tutorial T19 (the carrier, CE-13183), built through the editor UI on `coast`:

| | |
|---|---|
| the walk | carrier at (1250, 220) facing north, `Order.Move` to (1250, 570) at 4 m/s; a UH-60 (404) parked on her deck with HomeRunway = her deck (set in the new Home runway tab), plan *Wait 18 s → Move (1250, 900, 150) → Return to base* |
| what happens | ✅ the helo rides her, takes off at ~20 s from the moving deck, flies to (1250, 885, 137) · ⛔ then `ReturnToBase` runs for 100 s+ holding there — `Choose` gets no free spot, so `ws.Since` is reset and it asks again forever (`ReturnToBaseBehavior.cs` "none free ⇒ it stays where it is"). She had moved ~340 m by then and stopped |
| the model | `nv-carrier-plane-recovers-underway` is meant to prove exactly this, but its **(F3) "she has steamed at least 150 m" is RED** (one run each, `2026-12-24`, ui after the coordinator merge) — her do-order (`behavior: MoveToLocation`) does not move her, so F1/F2/F4 pass against a ship that never left. ⇒ the under-way recovery is untested |
| ruled out | her heading: a temporary copy of that model turned 90° (facing north, as in the walk) behaves the same — lands (F1/F2/F4 ✅), F3 ❌ — so the difference is that in the walk she REALLY moved |
| guess (unverified) | the spot query (`FindParkingSpots` near `ws.RunwayA`, radius 500) or `Taken` uses a pair / spots posed where she WAS; the walk's carrier was moved by `Order.Move` (PlatformMove), not `MoveToLocation` |

ui marks T19's landing take ⏸ against this NOTE (like the jet's recovery on CE-14029); the rest of the tutorial is walked.
