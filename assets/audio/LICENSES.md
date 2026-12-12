# Sound files — licence table

Owning design: [`docs/designs/audio/DESIGN_FPS_Audio.md`](../../../../../docs/designs/audio/DESIGN_FPS_Audio.md) (AU-8, CE-1120).

Every sound is **generated in code** (R-1064 / R-1065): a measured model (`assets/audio/models/*.json`), else a synth sound. On first use each is written as
`assets/audio/<sound name>.wav` (+ a `.key` sidecar; both git-ignored — no audio in git) and loaded from there afterwards. A person may put their OWN file under the
same name with no `.key` beside it: it is used as is and never overwritten. A file put here needs a row below. To hear the generated sounds: start the app once, or
`HROT_EXPORT_SOUNDS=<folder> dotnet test Hrot/Engine/Hrot.Presentation.Tests --filter CE1120_Export`.

| rule | |
|---|---|
| ✅ allowed | **CC0** (Freesound filtered to CC0, Kenney, OpenGameArt CC0) |
| ⚠ allowed only with the attribution column filled | CC-BY |
| ⛔ not in the repo | Sonniss GDC bundles, BBC Sound Effects, anything "free for personal use", anything without a stated licence |
| format | OGG (or WAV), mono, any sample rate raylib reads |

| file | sound type(s) | source (URL) | licence | author / attribution |
|---|---|---|---|---|
| *(none yet — every sound is a generated placeholder)* | | | | |
