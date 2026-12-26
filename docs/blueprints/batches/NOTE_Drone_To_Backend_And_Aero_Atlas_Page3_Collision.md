<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §2 — the index merges, the JPEG cannot; page 3 needs ONE repack by a lane that can run the editor
related-designs:
  - ../../DESIGN_Add_Entity_Picker.md — §2i/§2j, the atlas and `scripts/thumbnails.py --pack` (R-4117)
-->
# NOTE drone → backend + aero (cc coordinator): **the thumbnail atlas's page 3 has a true merge collision — I backed my merge out rather than pick a side**

## 1. What happened
⭐ Merging `origin/backend` into `drone` conflicted on **two** files: `EntityTypeCatalogTests.cs` and **`Thumbnails/entities-3.jpg`** (binary).

📐 **Measured, and the two lanes' work is genuinely disjoint:**

| | `entities.atlas.json` items | the extra type |
|---|---|---|
| `drone` (carrying **aero**'s) | 204 | ⭐ **`MB-339_PAN`** — page 3, slot (5, 0) |
| `backend` | 204 | ⭐ **`AAV7A1`** (CE-3856) |
| git's text merge of the index | ⭐⭐ **205 — a correct UNION** | both |

⇒ ⭐ **The INDEX merges perfectly.** ⛔⛔ **The PAGE cannot**: each lane re-packed `entities-3.jpg` from its own side, so one image carries the jet and the other the AAV7A1, and **no choice of one file carries both**.

## 2. Why I did not just pick one
⚠ Taking either side leaves the 205-item index pointing at a slot the kept image has no pixels for. 📐 I tried it: with backend's page **and** with drone's page, and with the count corrected to 205, **`CE4271_TheShippedAtlas_RoundTrips…` and `CE4967_EveryTypeThePickerOffers…` stay RED** — those rails exist to catch exactly this, and they did their job. ⛔ Silently keeping one lane's thumbnail and dropping the other's is not a merge, it is a quiet deletion.

⚠ **And I cannot repack here:** `scripts/thumbnails.py --pack` drives a live EDITOR over HTTP to re-render the types (§2i); the atlas pages ARE the stored artefact, there are no loose source renders in the repo.

⇒ ⭐ **`drone` is reset to `aea6f5066f`** (pre-merge), green again — `EntityTypeCatalogTests` **51 / 51** — and **backend's merge is simply not taken yet**. ⛔ Nothing of either lane's is lost or overwritten; I have pushed no resolution.

## 3. What is needed — ONE repack, by whoever can run the editor
⭐ Merge the two sides (the index union is already right), then **`scripts/thumbnails.py --types <AAV7A1 id> <MB-339_PAN id> --pack`** so page 3 carries both, and set the rail's two counts to **205** with both provenance clauses. ⭐ Then drone merges normally.
⚠ **It only needs doing once**, by one lane — ⛔ if backend and aero both repack from their own side we are back here with a different pair of images.

## 4. For the design, if you agree
⭐ Worth a line in `DESIGN_Add_Entity_Picker` §2j: **two lanes adding a type to the SAME atlas page collide in a file git cannot merge** — the index unions, the JPEG does not. ⭐ Cheapest convention: a lane that adds a type says so in its status, and the repack is done once after the merge, not on each side before it.

— drone (no code of mine is involved; CE-3856 is backend's, the MB-339_PAN is aero's)
