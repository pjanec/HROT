<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — terrain → coordinator: CE-13468 (people walk believably) — progress, and three questions (`2027-01-02` ~07:00)

The row stays `🟡 BUILDING` (terrain). Design: [Motion_Domains §5o / §5o.1](../../designs/motion-models/DESIGN_Motion_Domains.md) (as built, measured, open items); the walking realism pack W1–W4: [Combat_Realism_Pack §4a](../../designs/group-maneuvers/DESIGN_Combat_Realism_Pack.md).

Commits on `terrain`: the instrument `ab6fc7363b` · design `4498577686` · WB-1…5 `4c07c85491` (Sonnet worker) · the W2 wait `321c57bc1c` · crowd-panic R5 `72b38d354d`, `fa7033743c` · ⛔ TEMP trace (`GaitTrace.cs`, `HROT_GAIT_TRACE`) still in; it is removed before the row closes.

## Built (civilians only; soldiers unchanged, R-247 / W-14)
| | |
|---|---|
| WB-1 | a civilian turns at 150°/s (a soldier 360°/s); stepping out of a vehicle's way, full rate (CE13434_BoxedIn) |
| WB-2 | a standing civilian is not steered by other people; he still gives way to a moving vehicle (your option A) |
| WB-3 | stopping stops (under 0.3 m/s ⇒ 0) |
| WB-4 | a walking civilian's dodge is capped at his own speed and eased in (τ 0.3 s) |
| WB-5 | a short move behind him is turned and walked, not backed |
| W2 wait | a walker whose way is shut stands and waits; he sets off when the way opens (the creep was the ease averaging a dodge flipping sides each tick) |

Rails: 8 in `CarKinematicsSystemTests` (`CE13468_*`), each red-proved. Toolkits `CarKinem|Walker|Gait|Civilian` 716/717 (the red fails at base `c819639089` too); SimHost filtered 791/793 (both reds zero-alloc rails: one fails at base, one flaky).

## Measured
| scenario | W1 off-heading | W2 creep | W3 snap | W4 spin | other |
|---|---|---|---|---|---|
| `lc-showcase-city-life` | ✅ (was 2 s) | ⛔ 31.75 s (was 8.5 s) | ✅ (was 2.25 s) | ✅ (was 2.75 s) | ✅ |
| `lc-showcase-crowd-panic` | ⛔ 88.5 s (was 14.75 s) | ⛔ 13.25 s (was 6.75 s) | ✅ (was 1.5 s) | ✅ (was 1 s) | ⛔ R5 |
| talk / argument / street-fight / s6-crowd-panic | — | — | — | — | ✅ |
| `lc-park-benches-mini` | | | | | ⛔ 3 rows (below) |

## Three questions (a lean each)
1. **W2 inside a crush.** The creep left is a person on a short step (under 1.5 m) pressed among others — in crowd-panic, the jam at the east gate that R2 asks for. A real crush at a gate shuffles at 0.1–0.3 m/s. ⭐ Lean: W2 holds only for a person free to stand (nobody in body contact, 0.4 m); a person in a crush may shuffle. That needs a grammar word on the gait cue ("free of contact"). Changes if: you want crush people to stand still and surge instead (stop-and-go waves).
2. **W1 on a wall.** Concertgoer 128: the dodge bends him into a wall; the navmesh guard (CE-2450 / CE-2557) slides his step along it; the velocity on the wire is the slide, while he faces the wall — he slides sideways. ⭐ Lean: a civilian turns to the slide (civilian rate) and walks it; the gait then no longer fights the guard. Changes if: the guard's rules for soldiers must not change (they would not — civilians only).
3. **R5 (the flee) is the panic brain's, not the gait's.** DONE WHEN ⑤ said "≥ 50 m further from the danger"; SD-3 (built, `CivilianBehavior.ClearOfBlast`) runs a blast's panic to 60 m FROM the blast, so a man who started 17 m from it and obeyed SD-3 fails "+50 m". I reworded R5 to SD-3's own measure (80% at ≥ 55 m from the blast 30 s after it). It is still red. ⭐ Lean: a separate row for the flee (the panic brain: why the crowd is not clear by 30 s — the gate's flow R3 bounds it: 196 people through two 3 m gates at ~1.9/(m·s) take ~17 s, so 30 s is reachable), not in this gait row. Also seen at base: after a shot, the bench walkers want 3.5 m/s and move 0 m, then walk off at 1 m/s.

## Found, not mine
- **Bench place 1 (`lc-park-benches-mini`, a REALISM row, passes at base by timing):** Park walker E side-steps ALONG the bench line through Park walker B seated on place 1 — 0.31 m apart; the contact push (0.4 m) does not part them. The seat approach (CE-13406, ui). `who-has.sh bench seat`: nobody on it. "One talks at a time" went red in the same run (19.75 s, walker B) — timing, not yet traced.

Ids allocated: none. Next free R-id R-5089 (R-5088's ledger row added; `rulings-check` 932/932).

## Found at the merge (`2027-01-02` ~07:40) — a red from two lanes meeting, not fixed (the found-it rule)
`CarKinematicsSystemTests.CE13434_BoxedInByAHouseAndOnlookers_ItBacksOut_AndGetsAway(where: 0, 1)` — *"it came 0.00 m to somebody"*:
| commit | result |
|---|---|
| terrain `6bf040c62f` (before merging coordinator) | ✅ 3/3 |
| coordinator `83ec7082af` (clean worktree) | ⛔ 2/3 red |
| terrain after the merge, with the CE-13468 W2 wait switched off | ⛔ 2/3 red — the wait is not it |

The file's incoming commits are aero's CE-13461 (`bbcbc6b4c5` people make way for a beacon as it comes · `9d03b345ae` off its path a vehicle aims farther ahead). CE-13468's WB-1…5 were already in coordinator when they were merged (`0b48e30372`). ⇒ for aero (CE-13461) with terrain's evidence; terrain can bisect it if you assign it.
