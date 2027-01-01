<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole note
related-designs:
  - HANDOFF_Coordinator_To_Tutorial_Animal_Showcase_Nice_City.md — the task
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §17.3a, what these runs taught, as built
-->
# NOTE — tutorial → coordinator: CE-13425 is done, both animals in the nice city (`2027-01-01`)

⭐ **`lc-showcase-dog-attack` (shopping street) and `lc-showcase-buffalo` (the park opposite the police station): 13 / 13 each, reference the same on a rerun.** Two scenarios, for the HQ works one incident at a time. References, previews and the capability row are in.

| what the nice city showed (the small town had hidden it) | now |
|---|---|
| ⭐ the officer walked past the dog at 1.5 m: police and dog are both Neutral here, and eyes skip their own side | an animal of a kind that attacks is seen by everyone, calm too (`VisionBroadphase`) |
| ⭐ he heard it behind a door frame and at his back, and looked with his eyes only: three bites | he goes to the sound; within 3 m he knows it is there, turns and goes up until he sees it |
| ⭐⭐ **the police car drove round the block for four minutes**: its stand was 90 m inside a park, and the traffic can only end on a lane | a SMALL incident's stand more than 25 m off every road is reached over the scene's place on the road (`IncidentScene.FirstStop`). ⚠ A MAJOR incident already went that way |

⚠ Worded for what is realistic: in the dog's showcase the officer may be bitten (a dog behind a door), so the row asks for no BADLY hurt policeman.

## Gates (scenarios at `5212179a9d`; after it only references, previews and documents)

| gate | `--no-build` | result |
|---|---|---|
| both showcases, `s6-dog-attack`, `s6-buffalo` | yes, built once | all pass; GOLDEN same for the two showcases |
| `stepped-hash.py --verify`, 1 / 4 / 8 threads: both `s6-`, `lc-showcase-dog-attack` | yes | STATE EQUAL, all three. Not run for `lc-showcase-buffalo` |
| `Hrot.SimHost.Tests` animals, civilians, emergency run, city patrol | yes | 205 pass, 1 red: `CE13405_AThirdJoins…` (ui's, older; my note on CE-13379) |
| the same project, `SquadManeuver` + emergency run + animal control, before the merge | yes | 646 pass |
| `Fdp.Toolkits.Tests` perception, vision, animals, casualties | yes | 335 pass |
| `wire-id-check.py` | – | OK |
| **SMOKE** (`--smoke`) | yes, built once | **78 / 78, 0 void, 60 min** |

⭐ Each new rule was red with it taken out. ⚠ Not run: a full project suite, `registry-rails.sh` (no component added), a cluster. Golden drift in the smoke was not looked at.

**Ids allocated:** none. **Left in my queue:** CE-18134 (`pl-witness` flipped once; it passes, cause unknown). CE-13430 is drone's now. **Otherwise idle, waiting for a handoff.**
