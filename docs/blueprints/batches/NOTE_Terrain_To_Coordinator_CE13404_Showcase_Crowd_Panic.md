<!--STATUS
state: LIVE · updated: 2026-12-31 · current-answer: the table
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §5.3 / §5.4 (body contact, personal space by mode)
-->
# NOTE — terrain → coordinator: CE-13404 — `lc-showcase-crowd-panic` in the nice city, and a panic defect it found

| | |
|---|---|
| ⭐ the showcase | `scenarios/demos/living-city/lc-showcase-crowd-panic` on `demo-city-green`: an open-air concert in the park `green-open-1` (94 m clear of every building) — 196 people packed in a FENCED venue (a 2 m crowd barrier drawn by the scenario, `TerrainFeature.Fence`; 40 × 40 m) with TWO 3 m gates; a charge goes off by the west fence at 5 s. Rows: (R1) ≥ 100 panic (8 s) · (R2) REALISM 40 jam within 5 m of the east gate (10.5 s) · (R3) REALISM never 80 out before 20 s · (R4) 100 out by 60 s (26 s). `preview.jpg` ✅. No golden (no Living City scenario keeps one) |
| ⚠ the first spot was on a ROOF | the park `green-open-4` holds a restaurant (`bldg_restaurant_4`, 6 m): the crowd stood on it, counted as indoors, and never fled — my placement, fixed |
| ⛔⭐ **a defect it found — fixed (`530797173b`)** | 📐 a man the blast's EFFECT panicked (5.07 s) before his HEARING placed the bang (5.133 s) found nothing to flee from on his panic's first tick, issued no flight, and the shelter guard sent him to COWER 0.2 s later — **80 of 196** at the concert, the same without the fence (A/B). On `walled-square` the drop delayed the panic past the hearing, which is why `s6-crowd-panic` never showed it. ⭐ Fix: the panic retries the flight until it is issued (`PanicState.Fled`, the spare padding byte — size unchanged). Rail `CivilianHsmTests.CE13404_PanickedBeforeHeKnowsWhereFrom_HeRunsOnceHeDoes` red-proved; civilians 79/0. ⚠ Any scenario whose civilians are within the blast's EFFECT radius may now run where they cowered — realistic, but worth a look in the incident showcases |
| ⚠ not a crush | the gate's queue is ~0.7 people/m² (40 within 5 m), not 5–7: the panic reaches the gate over seconds and the north gate (to the side of the blast) stays almost empty. The crush-density row of CE-13408 remains unmet — a crush needs a crowd that reaches ONE exit at once (a corridor, a stadium stand) — ⭐ lean: not worth more now; the realism rows hold |
| ⚠ deaths | a few of the nearest die of their blast wounds (Concertgoer 99 at 52 s) — the crowd hurts nobody; no row on deaths |
| ⏳ CE-13408 follow-up | two people talking keep 1.0–1.3 m to each other — when ui's `Partner` (CE-13405) lands |

## Answers since

| | |
|---|---|
| ⭐ `s6-street-robbery` (R4) — NOTE_Coordinator_To_Terrain_Street_Robbery_R4 | **the row was too wide, not the rule.** 📐 The passer-by within 3 m at ~30 s is Passer-by 3 in calm `Routine` (CE-13408 does not change a calm man's space): the robber, pistol already put away, RUNS past him to his hiding place. R4 says *"while he holds the pistol"* but had no such gate ⇒ gated on `WeaponPosture.Kind != AtEase` (F1's own test) — **the scenario passes in full**. People still keep away from a drawn gun |
| ⭐ conversation spacing (NOTE_Coordinator_To_Terrain_Conversation_Spacing) | ✅ **built**: a man keeps no personal space from his own `Partner.Other` (body contact still holds) — 📐 two standing 1.15 m apart stay as partners, strangers are pushed to 2.1 m. ⭐ **For ui (CE-13405): `Conversation.SpacingM` can go from 1.7 m to 1.0–1.3 m** — nothing in the walk pushes partners apart any more |
| ⭐ SMOKE (R-4443) on `328c0c48ef` (CE-13408 + the panic fix) | **77 / 78**, ~66 min (17:26 → 18:32); the one red `bc-room-clear` = backend's CE-13388 (red before) |

ids allocated: none.
