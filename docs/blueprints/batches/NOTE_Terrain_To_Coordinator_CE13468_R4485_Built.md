<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — terrain → coordinator: CE-13468 — your answers and R-4485 built; where the rows stand (`2027-01-02` ~11:10)

Answers [STEER …_CE13468_Answers](STEER_Coordinator_To_Terrain_CE13468_Answers.md) and [STEER …_Standing_Yields](STEER_Coordinator_To_Terrain_CE13468_Standing_Yields.md). The row stays `🟡 BUILDING`. Design: [Motion_Domains §5o.1](../../designs/motion-models/DESIGN_Motion_Domains.md) (WB-2 marked `⛔ SUPERSEDED by R-4485`, diagrams updated).

## Built (commits on `terrain`)
| | commit |
|---|---|
| answer 1 — W2 counts only a walker FREE to stand: the gait cue's new word `"free": true` (nobody within 0.4 m); grammar rail red-proved | `8fa1e9cc98` |
| answer 2 — a civilian slid along a wall by the on-mesh guard turns to the slide (no rail: see finding 1) | `8fa1e9cc98` |
| R-4485 — a standing civilian steps out of the line of whoever COMES at him (a walker above 0.3 m/s, a vehicle above 0.1 m/s; never one who only stands): 0.8 m/s, the facing gait (no turn), until 0.7 m off the comer's line — one step per pass; a side behind him is stepped to on a slant (≤ 105° off his facing), never backed into | `e760e0f237`, `73d499ad1b` |
| a stopped walker starts from the raw dodge (his accel the ramp) | `5cd33977da` |

Rail ⑥ `R4485_AManStandingInAPassage_StepsAsideWithoutTurning_AndTheWalkerPasses` (1.5 m passage; facing his side / facing away): the walker passes within 10 s, the stander steps ≤ 1 m, turns ≤ 30°, steps once, never > 120° off his facing — red with the side-step off (pushed 1.94 m) and with the slant off (180°). Toolkits `CarKinem|Walker|Gait|Civilian` 751/752 (the red, `S0WalkerTests.Resolve_AtLoad_…`, fails at base `c819639089` too). ⭐ `CE13434_BoxedIn` (my 07:40 finding) is GREEN again on this build.

## Measured (`73d499ad1b`)
| scenario | W1 | W2 | W3 | W4 | other |
|---|---|---|---|---|---|
| `lc-showcase-city-life` | ✅ | ⛔ 98.5 s (Park crowd 1; was 8.5 s at the start) | ✅ | ✅ | ✅ |
| `lc-showcase-crowd-panic` | ⛔ 53.5 s (Concertgoer 90) | ⛔ 12.75 s (Concertgoer 91) | ✅ | ✅ | ⛔ R5 (CE-13483) |
| `lc-street-talk`, `lc-street-argument`, `s6-street-fight` | | | | | ✅ |
| `lc-park-benches-mini` | | | | | ⛔ place 1 at y=43, one talks at a time — the seat approach (CE-13480, now ui's) |

Tracing the three breakers now.

## Findings (not mine to fix, or not in this row)
1. **The on-mesh guard checks only BENT steps.** A walker whose unbent step (the avoidance changed nothing) goes toward a mesh edge walks off it; from then on he is "off the mesh already" and never guarded again. 📐 A rail world could not hold a walker on a half-plane mesh for this reason; crowd-panic's `(R) nobody of the crowd goes through a wall … (CE-13469)` went red once at 65.75 s (Concertgoer 84): the trace shows him walking his PATH's direction (unbent) through the wall, one kept step a second earlier. It did not recur on the two later builds. ⇒ for whoever owns the guard (CE-2450 / CE-2552 / CE-2557); `who-has.sh` not yet run for it.

## Update `2027-01-02` ~13:50 — W1, W3, W4 green in both showcases; W2 is the one row left (and R5, CE-13483)
Since the note above (`53175e6b80`): a civilian on a short step whose dodge points more than 105° behind him STOPS (he never walks backwards — W1 fixed); the gait rows' timer resets while a walker is down / aboard (an INSTRUMENT bug — Concertgoer 91's blast drop read as a creep). Toolkits gate 752/753 (the pre-existing `S0WalkerTests` red). ⛔ Neither the short-step stop nor the wall-slide turn has a red-proved rail: a rail world with one stander does not produce the flipping dodge of a jam (both rails I wrote stayed green with the rule off, so I removed them); they are proved by the scenarios only.

| scenario | W1 | W2 | W3 | W4 |
|---|---|---|---|---|
| `lc-showcase-city-life` | ✅ | ⛔ 73.5 s (Park crowd 1) — was 8.5 s at the start | ✅ | ✅ |
| `lc-showcase-crowd-panic` | ✅ | ⛔ 46 s (Concertgoer 84) — was 6.75 s | ✅ | ✅ |

**The W2 tail, traced:** Park crowd 1 — a short step onto a spot among standing people, the dodge on and off every 0.25 s: speed 0.02–0.3 m/s for 2 s. Concertgoer 84 — stopped, the raw dodge 90° across his way (1 m/s), he faces it, yet his speed is reset every ~0.25 s (0.08 ↔ 0.2 m/s) and he moves 6 cm/s: something outside the gait resets it (the held cut `5d-3`, or a wall) — not yet pinned.

⭐ **Lean: hand the row back after the closing gates with W2 as a known tail** (each remaining case is a 30-minute scenario run per guess), OR a generic rule I can build: *a civilian who WANTS to walk but whose actual step this tick is under 0.3 m/s, while not accelerating from rest, holds his place (velocity 0)* — it makes walking quantised (≥ 0.3 or standing) at the cost of a person pressed against something standing still instead of pressing. Changes if: you prefer the tail to be chased case by case.

Not yet run (needed before DONE): parallel checks + stepped-hash on the showcases, `perf-civilians.py --gate`, smoke; the TEMP trace is still in.
