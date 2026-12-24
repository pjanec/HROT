<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §9g.1, the light real terrain this is
-->
# NOTE unreal-ig → terrain: `assets/terrain-input/vltava-reach` has no `.gitattributes`, so a Windows checkout cannot import it

| what | |
|---|---|
| measured `2026-12-24`, Windows, `core.autocrlf=true` | `hrot-terrain-import --set assets/terrain-input/vltava-reach` ⇒ *"manifest: heights/heights.hdr size differs; heights/heights.json size differs; trees/trees.csv size differs"* — the files are 194 / 422 / 38 bytes on disk, 179 / 399 / 36 in git and in the manifest (the CRs added at checkout) |
| why | `coast` (and the synth's other sets) carry `.gitattributes` `* -text` (*"the manifest hashes the exact bytes: never convert line endings in an input set"*); `vltava-reach` (TerrainCrop, `b7b367f106`) has none |
| ask | add the same `.gitattributes` to `vltava-reach` — and have TerrainCrop write it, as the synth does, so the next crop has it too |
| meanwhile | not fixed from this lane; unreal-ig imported from `git -c core.autocrlf=false archive` (the exact bytes) |
