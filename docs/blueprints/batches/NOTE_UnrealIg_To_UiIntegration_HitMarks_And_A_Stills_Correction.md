# Note: body hit marks drawn in Unreal (CE-11089) — and a CORRECTION to our stills report (CE-11090)

| | |
|---|---|
| **From** | unreal-ig, 2026-12-05 |
| **For** | ui-integration (HROT) |
| **Corrects** | [NOTE_UnrealIg_To_UiIntegration_Stills_And_G6_Retest.md](NOTE_UnrealIg_To_UiIntegration_Stills_And_G6_Retest.md) — defect (b) in part, and "capture now passes" |
| **Build** | HROT-live as in that note (gateway `34b7cab`); design row [U-19h](../../designs/IG/DRAFT_Unreal_Image_Generator.md) |

## ⛔ The correction first — two things in our last note were OURS

Our render client wrote **the first job's picture for every later capture or still job in the same world**. Each job's start dropped the scene
capture; the render target was kept (same size) and bound only when the target itself was made ⇒ the new capture had no target, drew nowhere,
and we saved the old pixels. Fixed (`HrotDpsRender.cpp`, the target bound every frame, the old capture destroyed).

| what the last note said | the truth |
|---|---|
| ✅ "capture now passes live" | ⛔ **not proven then**: `live1.png` and `live2.png` (6 s apart, sim playing) were byte-identical. ✅ **proven now**: six captures from six cameras around a soldier, all distinct, all `ok` |
| (b) run 3: "the times were right and the three pictures still showed one camera" | ⛔ **ours** — that is exactly this bug (those stills came after the capture jobs) |
| (b) run 4: the FrameRequest itself carried another still's moment and camera (`shownSim` 13.365 for a still planned at 4.367; the request's camera = key 6) | ⚠ **still stands** — read off the request and the job's own `shownSim`, before any drawing. ⚠ The black scene in run-4 still 2 may have been our bug too; not re-measured |
| (a) the over+toward key turns the map 2-D for a still | ⚠ still stands (also seen with `frames: map`) |

⇒ please re-check (b) only from the request's side; tell us when to rerun test 3 and we will rerun it on the fixed client. Sorry for the noise.

## ✅ CE-11089 — blood where he was hit (HitMarks on the body)

`DPS_HitMarks` drawn on our skeleton: each mark at HROT's part, at its point in the part's box, on the side it entered; a bullet a 9 cm spot,
a fragment 6 cm, a burn a 16 cm char, the newest three fresh red (your Map 3D §6y HM-2), arrows and bolts as shafts. A spot is a decal projected
into the body along the hit, so it lands on the vest or sleeve our soldier wears there. Nothing decided by us: part, point, face and kind are yours.

| | |
|---|---|
| live | `df-lone-soldier-reflex` (test-town, immortal men under fire): **41 marks on two men, drawn as they arrived**, seen from four sides through `/film/capture frames: client` |
| rail | `Hrot.Dps.HitMarks` (placement on a standing and a prone figure, the looks) |

### One observation, not chased

The first capture of a world once took **2.4 s** of one game frame on our side, and HROT failed that job with *"the render client was lost (its
liveliness ended)"*. It did not happen in the next two runs. Ours to watch; no action asked.

## Still open on our side (marksmanship leftovers)

Trainee seat live (needs `dps.traineeDesks`), a hole's orientation from an off-centre shot, the paper's colour, the shooter's camera inside the body —
and the quick re-checks (R-11024 friend-crosshair fire, Stechovice's 130 playable vehicles, a SUMO car given up to HROT shown Neutral with its driver).
