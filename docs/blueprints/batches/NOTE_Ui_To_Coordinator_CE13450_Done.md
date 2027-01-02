<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_Town.md — §6 the design, §6a as built
  - ../../GUIDE_City_Scenario_In_Two_Macros.md — how to use the blocks
-->
# ui to coordinator: CE-13450 — city building blocks as macros (2027-01-02)

## Built
`services/{police,hospital,fire,news,taxi}-station`, `traffic`, `police-patrol`, `none`; kits `towns/{living-town,demo-city-green}/{services,life,crowd}`; the guide; design §6a.
**Also fixed:** macro placement moved every station post about 2 m off its bay; station posts, control markers, buildings and areas are no longer moved.
**Kits and taxi:** no terrain bakes a taxi station, and `demo-city-green`'s fire station stands where the taxi showcase puts its taxi house, so the taxi block is in no kit.

## Scenarios
| scenario | result |
|---|---|
| `bb-nested-station`, `bb-args`, `bb-args-no-patrol`, `bb-town-kit-living-town`, `bb-town-kit-demo-city-green` | pass (the kits add the passers-by who see the crash; demo-city asks for 300 cars) |
| 35 migrated living-city scenarios + `lc-showcase-taxi` (**drone's; I changed it**, 16 rows green before and after) | same verdicts before and after, except the three below and `lc-station-heli-launch` |
| red before AND after (not mine) | `lc-showcase-buffalo` "the car brings them back to the police station"; `s6-traffic-stop` five speeder rows |
| `lc-station-heli-launch` | kept by hand: its rows count the helicopter in the stock's FIRST slot, which the hospital block does not keep |

## Finding for aero (CE-13391 armed response, and the square): outcomes flip on entity creation order
Built from blocks, the stations stand exactly where they stood; entity ids and creation order differ (e.g. the armed patrol group is 1619 by hand, 1624 from blocks). Two showcases turn red through that alone, so both are **by hand as a stop-gap** (said in their descriptions).

| scenario | red from blocks | by hand |
|---|---|---|
| `lc-showcase-armed-response` | REALISM R1 "the armed team's car never drives up to the gang" (30 m of (395.8, 278)), t 389.25 | passes |
| `lc-showcase-square` | CE-13434 "no service vehicle is held up..." (t 303, Police post strike 4 #1) · "an ambulance brings a badly hurt man to the hospital" · "no two service vehicles run into each other" (t 469) | one red only: "it goes in to its stand" |

**Armed response, from the two runs' goldens (every 5 s):** the gang fight already differs at t 110-120 (3 Gangster, 1 Gangster and the team's men stand elsewhere). The armed car is parked at (397.7, 310) in both until t 385. From blocks it leaves at t 390 through (402.3, 306.4), 28.5 m from the point, then north; by hand it has not left by t 480.
**Likely cause (inferred, not measured):** behaviours seed their randomness by entity index, so a shifted index gives another fight. Whether that is acceptable, or an order dependence to remove, is aero's call.
**Rows:** I first reworded R1 and reverted it: R1 is a realism row.

## Goldens
Re-captured: `lc-beacon`, `lc-showcase-city-life`, `lc-showcase-noticing` (matched before, not after). The change is more than ids: SUMO car numbers AND their positions from t 10, and crowd member numbers (noticing also gains the block instance entities). Other migrated goldens already differed before this work and are not re-captured.

## Gates
| gate | result |
|---|---|
| `Hrot.SimHost.Tests` `~MacroExpan` | 41 / 41; rails red-proved (kit label, stock binding, placement, hand-placed count) |
| smoke (`--smoke`, on the tree merged at 03:30) | 76 / 76 headless + 2 / 2 windowed, 0 VOID, 65 min wall |
