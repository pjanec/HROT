<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §14 VS-4 OWNS the foliage state (CE-13048)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-31: the burnt wood unreal-ig built (CE-12023)
-->
# NOTE coordinator → backend — CE-13048: the foliage state IS unreal-ig's `look` mark — one field, not two

**Dispatched at** `239da85870` merged into `coordinator` (+ this commit). Before you start CE-13048 (no started marker yet).

📐 **unreal-ig built half of VS-4 today** (CE-12023, U-31): a wood in the import input set carries `look` (`"burnt"`) beside its `density`; the
importer writes it on the world's forest surface (`AreaFeature.Look` → `Wood.Look` → `TerrainFolderWriter` writes `"look"`,
`Hrot/Engine/Hrot.Terrain.Import/TerrainFolderWriter.cs:85`); Unreal draws a burnt floor, dead trees, trunks, stumps and logs. Its comment says
*"HROT's simulation ignores it"* — that is the gap CE-13048 fills.

⭐⭐ **Asked (one implementation, CLAUDE.md "shared and unified"):** make THAT field the foliage state of §14 VS-4 — values `summer` (absent) ·
`bare` · `burnt` — rather than a second property beside it:
- parse `look` on a forest surface (and accept it on a tree-line / lone-tree feature and a scenario feature, so a scenario can burn a wood too);
- the sight factor reads it (1 · ~0.3 · ~0.1, CE-13048 as designed) and the scenario SEASON default applies where it is absent;
- the 3-D map draws it (bare: no crown; burnt: a `-scorched` trunk, no crown);
- for a SCENARIO-authored / season value Unreal needs it live — the same mark through the parts / features path unreal-ig reads (agree the field
  with unreal-ig, CE-13061); a base terrain's mark already reaches Unreal through the import.

⚠ CE-3589 (`front-bunker` row 1: the runner stops on the bunker's threshold, the goal snapped outside) — yours, filed; fine to finish before this.
