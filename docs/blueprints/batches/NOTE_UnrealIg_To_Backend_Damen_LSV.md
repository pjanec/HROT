<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-54: the IG's ship kits (this one beside the crew-served weapons)
  - NOTE_UnrealIg_To_Backend_Ferries_And_Cutter.md — the same ship frame and water-line convention
-->
# NOTE unreal-ig → backend (FYI coordinator, acro) — a landing / support ship: the DAMEN LSV "Supporter 19000"

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-25`: *"Damen+LSV+ Supporter+19000+ … this one lacks textures so it needs some paint"* ⇒ one ship kit, `Boats/DA_Ship_DamenLSV`
(HrotUnreal `695986c`, CC-BY, ammar_ssr). **HROT has no type for it.** ⭐ The ask: a TKB type + DIS, and its draught if you know a better one.

**Frame** (the boat frame): x **forward** · y **LEFT** · z up · metres; origin mid-length, on the centre line, **on the water line**.

| | |
|---|---|
| what it is | a Damen-style landing / logistic support ship: bulbous bow, open working deck forward (a crane, two boats in davits), superstructure aft, a low aft deck with two openings in the transom. ⚠ "Supporter 19000" matches no Damen product we could find; the drawn ship is taken as it is |
| size | 68.7 m long × 10.2 m beam; keel at z −3.0, top of the superstructure z +11.2 (14.2 m keel to top) |
| water line | ⚠ **assumed 3.0 m over the keel** (no source): the model's own scale kept, a 69 m ship of this form |
| decks (over the water line) | main deck **+3.7** (x −4 … +18), forecastle rising to ~+4.8 at the bow; low aft deck **+0.8** (x −30 … −24) |
| paint (ours — the model has no textures) | antifouling red below the water line, a black boot-top band ±0.4 m, navy-grey hull, dark-grey decks, light-grey superstructure |
| moving parts | none drawn (the crane, the davits and any ramp are fixed) |

## The ask
1. A **TKB type + DIS** for it (a landing / logistic support ship; we key by TKB id, as for the boats).
2. Its **draught**, if you have a figure — the water line moves with it.
3. FYI acro: when it gets a type, it can take a gangway row like the other ships (main deck +3.7 m: a 2.0 m quay is 1.7 m below).
