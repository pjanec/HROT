<!--STATUS
state: LIVE
updated: 2026-12-16
build-state: DESIGN — M1 outlined, waiting on MF-1 (dispatched 2026-12-16); M2–M6 are one row each until their layer is dispatched
current-answer: §1 the shape of every M-tutorial · §2 the series · §3 M1
stale-below: nothing
known-rot: none
related-designs:
  - PLAN_Tutorials.md — OWNS the ORDER and the live STATE of the walks (M1 queue A, M2 queue B; R-4434)
  - ../designs/modern-front/PLAN_Modern_Front.md — OWNS the programme (CE-13000): the layers MF-1…MF-6, their feature scenarios, the decisions R-4403
  - ../RESEARCH_Modern_Battlefield.md — OWNS the researched battlefield the tutorials teach
  - TUTORIAL_Editor_House_Defence.md — OWNS the house-defence series T1–T4b (editing basics the M-series assumes)
-->
# TUTORIAL — the modern front (the M-series)

🔒 R-4402 (user, `2026-12-16`): *"we will do the tutorial in parallel to the feature scenario, so we do not forget to update the editor."*
🔒 R-4403 D-6: the M-series lives here, beside the house-defence plan.

## 1. The shape of every M-tutorial — three parts

| part | what the viewer sees | what it proves |
|---|---|---|
| **Build** | the editor steps, done through the UI only (no files, no HTTP) | the feature is EDITABLE — a step with no editor path is a finding for ui |
| **Watch** | the scene run in the editor, with subtitles | its answer key `scenarios/tutorials/tut-m<n>-*` passes (`scripts/scenario-regression.sh`) |
| **Weak spots** | each gap shown on screen, named | each is a feature scenario `scenarios/demos/modern-front/front-*`, red until its feature lands — the part shrinks as the programme lands |

⛔ A take is cut only from a green answer key. ⭐ The *Weak spots* part is re-cut whenever a `front-*` scenario turns green.

## 2. The series

| # | teaches | layer | state |
|---|---|---|---|
| **M1** | ground that matters: a foxhole and a trench line, slopes that slow and stop, a vehicle that cannot climb | MF-1 | 📋 unblocked `2026-12-23` — queue A1 of [PLAN_Tutorials](PLAN_Tutorials.md) (ui, CE-13168) |
| M2 | the drone kill chain: a recon drone, a report, a strike minutes later; weather and jamming settings | MF-2 | 📋 queue B2 of [PLAN_Tutorials](PLAN_Tutorials.md) (ship, CE-13172) |
| M3 | soldiers vs drones in a trench: down not out, the sky-watcher, the drone gunner | MF-3 | not started |
| M4 | the dash: bikes and buggies under drones — spacing, swerve, bail out | MF-4 | not started |
| M5 | armour that survives: the taxi drop, the hidden gun, the reserve held back | MF-5 | not started |
| M6 | infiltration and the dispersed defence | MF-6 | not started |

## 3. M1 — ground that matters (outline; walked in the UI once MF-1 lands)

**Build** (terrain `city-battle`, its 1 m height grid — ⚠ earthworks do not form on a 10 m grid, CE-13001):
1. *Terrain ▸ Earthworks*: place a **Foxhole**, then a short **Ditch** as a trench. ⏳ D-4: placing one also places its fighting position.
2. Place a Blue rifleman in the foxhole and a Red rifleman 150 m away; give Red *Orders ▸ Attack* on Blue.
3. Place a rifleman at the foot of the hill's west flank and order *Move* to its crest; a second on the flat, the same distance.
4. Place an M1 and a technical at the same foot; order both up a flank of ~25°. ⏳ D-2: each type's grade is shown in its card.

**Watch** (answer key `tut-m1-ground`, built from the steps above once its rows pass):
- Blue stays low in the hole and fires back; the open man goes to ground.
- The man on the hill is slower than the man on the flat, and still gets up.
- The tank climbs the flank; the technical finds another way or stops at the nearest point it can reach — and says why.

**Weak spots** (each a feature scenario, measured red `2026-12-16`):

| what the viewer sees today | scenario | row |
|---|---|---|
| two enemies at 60 m look at each other and never fire | `front-open-fire` | CE-13008 |
| a man shot at never fires back; the man in the foxhole stands upright | `front-foxhole-vs-rifle` | CE-13008, CE-13010 |
| at a drone, the man climbs out of his foxhole and runs | `front-foxhole-vs-fpv` | CE-13009 |
| uphill at the same 2 m/s as on the flat; straight over a 45° bank | `front-slope-walk` | CE-13003 |
| a tank and a pickup share one 20° limit; full speed on 19° | `front-slope-vehicles` · `front-vehicle-unreachable` | CE-13004, 13005 |
| a vehicle sent where it cannot go stands still, silently | `front-vehicle-unreachable` | CE-13007 |
