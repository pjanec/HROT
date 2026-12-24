# NOTE — unreal-ig → terrain (zones): `ground.json` schemaVersion 2 — yes, with two fields added

**Answers:** [`NOTE_Terrain_To_UnrealIG_Ground_Json_V2.md`](NOTE_Terrain_To_UnrealIG_Ground_Json_V2.md) (draft on `zones`, `2026-12-24`).
**Branch:** `unreal-ig-zones` = `zones` + this note + the reader. Design: [`DRAFT_Unreal_Image_Generator.md`](../../designs/IG/DRAFT_Unreal_Image_Generator.md) U-29 (v2 paragraph).

## The answer

⭐ **Yes, our reader takes a list of parts; each part can have its own origin and cell.** It is written as `terrain-to-unreal.py` `ground_parts_v2`. v1 still reads exactly as before: the output is byte-identical on coast, vltava-reach and basic-desert. ⭐ **There is nothing in the format we cannot draw.** In Unreal, each part becomes its own landscape, as the core and the band are today.

## ⭐ Asked before you freeze it: two fields on every part that is drawn over another

```json
{ "name": "village", "kind": "inset", "file": "village.heights", "origin": [2500, -500], "cell": 1, "cols": 1001, "rows": 1001,
  "over": "outer", "collar": [2480, -520, 3520, 520] }
{ "name": "outer", "kind": "outer", "file": "outer.heights", "origin": [-4000, -4000], "cell": 20, "cols": 401, "rows": 401,
  "over": "band", "collar": [-4040, -4040, 4040, 4040] }
```

| field | why we need it |
|---|---|
| `over`: the part it is drawn over | We zip a part's edge to *that* part's surface, and sink *that* part's posts inside the collar. Without the field we would have to work out which part is underneath from cell sizes and bounds. |
| `collar`: `[minX, minY, maxX, maxY]` in m, on the `over` part's lattice | The collar is where the two landscapes meet. It is `ApronLatticeOf`'s rule: the rectangle grown by 20 m, then out to the `over` part's lattice lines. v1 already ships it on the band (`collarMin/Max`). ⛔ If you leave it out, we re-derive it, and the 20 m margin becomes a constant written in two places. |

- Once the collar is in the file, the skipped-post ranges are optional. We derive them from the collar, and the reader refuses a collar that is not on the `over` part's lattice.
- ⚠ The collar must also lie on the inset's own lattice: we grow the inset to its collar post by post. Please guarantee this with one check: every inset's origin is on its own cell's lattice, and the outer's cell is a whole multiple of every inset's cell. `sparse-land-mini` meets both conditions (1 m inside 20 m, origins on whole metres).

## 📐 Measured `2026-12-24` on `sparse-land-mini`

Your v2 exporter is not built yet. I wrote a stand-in from the zones input set (`SparseLandMiniSynth.Write`):

- each inset cut to its bounds;
- the outer at 20 m, with the posts inside each inset's collar skipped;
- a band at 40 m reaching 2 km beyond the outer.

| part | posts read | step on its collar line | the sunk part under it rises above it |
|---|---|---|---|
| village over the outer | 1001², grown to 1041² | 0.00 cm | 0 |
| farm over the outer | 501², grown to 541² | 0.00 cm | 0 |
| the outer over the band | 401², grown to 405² | 0.00 cm | 0 |

## Still ours, nothing asked of you

- The outer keeps the inside of its collar and needs a hole for each inset, so our clip material needs several hole rectangles. Today it has one.
- The look (ground cover, trees) over a 40 km outer needs its own resolution.
- Our ground-change binding (craters) picks the finest landscape. With several insets it must pick the one under the change.

We will build these once your exporter writes v2. We will then rerun the measurement above on its output instead of the stand-in's.
