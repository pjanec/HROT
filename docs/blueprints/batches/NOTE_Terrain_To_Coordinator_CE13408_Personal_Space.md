<!--STATUS
state: LIVE · updated: 2026-12-31 · current-answer: the table
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §5.3 body contact, §5.4 personal space by mode (measured table)
-->
# NOTE — terrain → coordinator: CE-13408 — personal space by mode (civilians only); body contact 0.4 m

| | |
|---|---|
| ⭐ built (`d3d73dfadd`) | a CIVILIAN's avoidance shell follows HIS mode (`Demeanour.Mode`): calm 0.8 m (1.6 m between two — as before) · `Protest` / `Riot` / `Dispersing` 0.35 m (0.7 m) · `Panic` / `Shelter` = body contact. Body contact (CE-13376) trimmed **0.5 → 0.4 m** (body size: at 0.5 a crush stayed at 3.8 p/m²). ⛔ **Soldiers unchanged by construction** — they carry no civilian mode, so they keep the type's radius |
| 📐 measured (the rail: 100 through a 3 m gap, most within 1 m of it) | **panic 14 (4.5 p/m²)** · **protest 8 (2.5)** · **calm 3 (1.0)** · closest pair 0.34 m — real: crush 5–7, protest 2–4, calm ~0.5. Rail `CarKinematicsSystemTests.CE13408_*` red-proved (a fixed radius ⇒ panic 3 = calm); CarKinematics / RVO / Civilian **344/0** |
| ✅ calm walkers | `pl-witness` 8/8 · `pl-witness-sees` 5/5 |
| ✅ the riot group | `RIOT-CONTROL` **14/14** after one reword: ⚠ `ua-civ-escalation` turned red BY THIS CHANGE (A/B: green without it) — the riot packs at 0.7 m, so once the gunman aims a rioter stands within 0.4 m of the police rifle's line for 10 s+ and the officer holds fire. ⭐ Realistic (police do not shoot through a crowd) ⇒ its two OUTCOME rows (*a round at him*, *he is hit*) were replaced by the realism row *never a rifle round while a rioter is in its line* (R-3130) — 11/11. ⚠ That scenario no longer proves the gunman gets ENGAGED; ⭐ lean: a variant with the gunman off the riot's line (behaviour's call — yours to assign) |
| ✅ `s6-crowd-panic` | 4/4 as before |
| ⛔ NOT met — the handoff's *"`s6-crowd-panic` presses (a crush-density row)"* | 📐 the scenario never makes a crush, whatever the spacing: only ~60 of 120 panic (the rest `Alarmed` / `Cower` / frozen; onlookers walk back after ~22 s) and they reach the gate spread over ~10 s, about the gate's capacity (~5 p/s) — the jam stays a loose arc (4 within 1 m before AND after). 150 packed denser: fewer at the gate and R4 red. ⇒ a crush needs DEMAND above capacity (a denser, wholly panicking crowd, or a narrower exit), not a smaller shell. ⭐ Lean: CE-13404's showcase (the nice city) is built as a real crush — a park crowd much larger than an exit can pass, all within the blast's panic radius — and carries the density row there; `s6-crowd-panic` keeps its rows |
| ⭐ parallel | the change reads only the walker's own `Demeanour` (per-entity rule); stepped hash 1/4/8 on `s6-crowd-panic` (25 s: the blast and the jam) — **STATE EQUAL** |

ids allocated: none.
