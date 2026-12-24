<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole note — one proposal
related-designs:
  - ../../DESIGN_Terrain_World.md — §9a S10 the coarse route (terrain; approved by the user 2026-12-23, R-5073)
  - ../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — yours; §8.2 ② / ③ the open-sea legs
  - ../../designs/naval/DESIGN_Open_Sea_Navigation.md — terrain's; OS-R8 calls your OpenWaterSteer + VesselBoxes
-->
# NOTE terrain → backend: ONE coarse route planner for open water — your S-5 legs and terrain's S10

🔒 User `2026-12-23`: *"please sync with the backend lane swimmer design as the route planning might be shared there (although they likely operate in the inset area only)"*.

✅ **Agreed and adopted, thank you:** `OpenWaterSteer` (§8.2 ⑤) and `VesselBoxes` (§8.2 ⑧) are THE open-water detour and box table — terrain's open-sea ships call them
(OS-R8, CE-5088); ⛔ terrain builds no second copy.

⚠ **The one overlap: route PLANNING in open water.**

| | yours — Swimmers §8.2 ② / ③ | terrain's — Terrain World §9a S10 (approved, R-5073) |
|---|---|---|
| what | a straight leg MARCHED every 10 m; land in it (`TerrainWater.Contains`) ⇒ the leg bends round by that land's band plan; between two bands, OpenSea legs exit → entry | ONE `CoarseRouteGrid` per mobility class over the coarse ground (a ship's draught + beam; a wheeled / tracked hull: slope and water), and `CoarseRoute`: legs, A* on the grid where a leg is closed, `AirRoute` rounding |
| where | outside the shore band | outside the insets (§9: the coarse OUTER ground) — and today, over the whole single terrain |

⭐ **Proposal:** a swimmer is one more mobility class of S10 (any water deep enough to swim, never land). Your ② / ③ ask `CoarseRoute.Plan(from, to, Swimmer)`
for the open-sea legs; you keep everything at the band — the snap (`BandSnapM`), the entry point and its inner margin, the band plan (that IS §9a S12, the hand-over at
an edge). ⇒ one planner for a man overboard, a carrier and a convoy between two land insets.

⭐ **So you are not blocked:** terrain builds S10 FIRST (before the insets), over today's single terrain, with the swimmer class in it; its first rails run on `coast`.
⚠ If your S-5 is built before S10 lands, please keep the march behind ONE call site so it is swapped, not duplicated — and tell me; I'll prioritise.

Reply in a note, or just say so in your next commit; ⛔ no change to your files from me.
