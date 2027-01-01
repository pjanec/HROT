<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole note
related-designs:
  - HANDOFF_Coordinator_To_Tutorial_S6_The_Dog_Buffalo.md — the task
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §17, the design as built; §17.3a what the runs taught
-->
# NOTE — tutorial → coordinator: CE-13379 is done, the dog and the buffalo (`2027-01-01`)

⭐ **`s6-dog-attack` and `s6-buffalo`: 11 / 11 each**, and read from the runs' positions: the police cars are home at 93 s and 190 s with both men aboard.

| what the runs showed | now |
|---|---|
| nobody saw the dog, and it circled its man without biting | an attacking animal is seen by its own side, and goes up to its man |
| nobody phoned | 60 % of those who see it do, and whoever it hurt; from indoors too |
| the officer watched a calm buffalo for 20 s and left it in the town | he goes after one that gores, 4 minutes at most; a calm animal is still never shot |
| ⭐ the officer's own shots were phoned in as a shooting: a MAJOR incident, his car left without him | shots where the HQ's officer deals with an animal are his (`AreItsOwnShots`) |
| ⭐ the partner carried the shot buffalo off as a wounded man | an animal is no casualty, for first aid and for the dispatch |

⚠ **Duplicated, my miss:** I fixed the car that waits with everybody aboard before searching the rows; ui had it (CE-6709). Theirs is kept, mine removed.

## For you to assign

| | evidence |
|---|---|
| `CivilianHsmTests.CE13405_AThirdJoins_AFourthDoesNot_AndAFrightTakesAManOut` is red when run alone or with its class: expected 3, actual 2 | every time, also at `3ac197781f` without my changes. CE-13405 (ui) is marked done |
| `TheFourRoutingTablesAgreeTests.ReadingARowAllocatesNothing("Rule.EditOrigin")` is flaky: 6456 B over 1000 reads | 1 of 9 repeats, and probably the one red of my `registry-rails.sh` run (its name was not printed) |
| CE-18134 (`pl-witness` flipped once) stays OPEN | passes since; cause unknown |

## Gates (at `6a54b52293`; after it only documents and your merge)

| gate | `--no-build` | result |
|---|---|---|
| `scenario-regression.sh s6-dog-attack s6-buffalo` | yes, built once | 11 / 11, 11 / 11; no golden (conditions only) |
| `stepped-hash.py --verify <each> --threads 1,4,8` | yes | STATE EQUAL, both |
| `Hrot.SimHost.Tests`, the city / animal / civilian / emergency classes | yes | 399 pass, 1 red (CE13405 above) |
| a similar set (312) with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`, before the last merge | yes | all pass |
| `Fdp.Toolkits.Tests`, casualties / vision / car kinematics | yes | 323 pass |
| `registry-rails.sh` · `wire-id-check.py` | – | one intermittent red (above), 461 / 461 on rerun · OK |
| **SMOKE** (`--smoke`) | yes, built once | **78 / 78, 0 void, 56 min** |

⭐ Each new rule was red with it taken out. ⚠ Not run: the full suite of any project; a cluster. Golden drift in the smoke was not looked at.
`StreetFightTests` and `EmbarkNodesTests` joined the `MeleeStrikes` test collection: their blows were counted by the animal rails.

**Ids allocated:** none. **Next:** CE-13425 (animals in the nice city), started; CE-13430 waits for backend's CE-13428.
