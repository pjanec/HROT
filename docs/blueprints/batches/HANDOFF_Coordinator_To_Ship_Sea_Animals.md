<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: DESIGN_Sea_Animals
related-designs:
  - docs/designs/animals/DESIGN_Sea_Animals.md — THE design (approved), §5 the scenarios, §6 the stages
-->
# HANDOFF — coordinator → ship: sea animals, dolphins and sharks — CE-13481 (`2027-01-02`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at `<DISPATCH>`; documents that change after it are FYI only. ⭐ Start: **after CE-13470 and CE-13469**. 🔒 User: *"approved the sea animals design, give it to ship"*. ⭐ You know the water, the boats and the swimmers — the design reuses them (and the dog's bite, the fear, the helicopter orbit).

| row | what (the row carries its DONE WHEN) |
|---|---|
| **CE-13481** | SEA ANIMALS: DOLPHINS AND SHARKS ([DESIGN_Sea_Animals.md](../designs/animals/DESIGN_Sea_Animals.md)): two species (Dolphin 16, Shark 17) and TKB types, a water motion (depth, pitch, roll, open-water steering); dolphins — a pod porpoising (a closed-form leap), riding a boat's bow, curious round a swimmer; sharks — cruising with the fin showing, circling a boat (the existing orbit), stalking / lunging at / retreating from a swimmer (the dog's bite); swimmers who see the fin flee (the existing fear and swimming). ✅ DONE WHEN (full rows: the design §5): `sa-dolphin-porpoise` — all 5 leap (peak 1–2 m, 3–5 m long) at least once in 60 s, under the surface between leaps, pitch following the arc, the pod within 20 m of its centre, the same leaps on a rerun · `sa-dolphin-bow-ride` — within 5 m of the bow ≥ 20 s at the boat's speed, then peels off, no contact · `sa-dolphin-curious` — circles within 10 m of a swimmer ≥ 15 s, surfaces every ≤ 60 s · `sa-shark-circle` — circles a still boat at 10–20 m ≥ 60 s, the radius shrinking, the fin at the surface · `sa-shark-attack` — approach from behind, a final lunge (≥ 2× cruise speed in the last 10 m), the bite hurts, retreat ≥ 30 m, the swimmers who saw the fin swim for the shore or a boat, nobody on the beach or in a boat bitten · the parallel checks · the smoke · a note with the type ids for unreal-ig. |

⭐ Build the design's §6 stages in order; after stage 1 send the two type ids + DIS types in a note (I pass them to unreal-ig — the models are ready). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
