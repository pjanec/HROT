<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R104–R106 (this batch)
  - docs/CAPABILITY_CATALOGUE.md — the capabilities these tutorials cover (checked: no PLAN row and no tutorial scenario touches them)
-->
# HANDOFF coordinator → tutorial: tutorial batch 12 — take these IN ORDER

Dispatched at `<DISPATCH>` on `coordinator` — ⚠ RE-DISPATCHED AGAIN (rule 1a, unstarted: `tutorial` has not merged `1894a31a4e`): rows 2–3 (T115, T116) MOVED to the ui lane (its Living City batch waits — user: *"How can UI do Living City tutorials when Living City is not yet finished and working?"*); your batch is T114 alone. Was `1894a31a4e`; first: row 1 trimmed — T14 *Buildings that break* (ui, ✅ `2026-12-24`) already teaches the window, the wall breach and the tank through a garage. Was: `f502d7a82b`. By the hourly check: your batch 11 (T103–T105) and the drone's batch 3 (T89–T92) are walked — the lane is
idle. 🔒 User, `2026-12-29`: *"Chexk lanes some are idle"* — and the standing `2026-12-24`: *"propose tutorials now the ui and tutrial lanes will pick
it using their hourly wakeups"*. ⭐ Merge `coordinator` first; start each row yourself, setting its PLAN §2e cell to 🔨 / ✅. Scope frozen at the
dispatch sha. ⛔ R-4445: no FPV / bomber / swarm content.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R104 **T114 Bulldozers and shells** (CE-13343) | a bulldozer or tank drives through small sheds and they collapse, a car is stopped; artillery HE flattens a small building but not a big one (⭐ the window, the wall breach and the tank through a garage are T14's — not repeated) | `sc-dozer-sheds · sc-garage-shelled` | `tut-114-bulldozers-and-shells` |
| ~~2~~ | ⛔ MOVED to ui — R105 **T115 The jet and the ground** (CE-13344) | a jet's route over hills: one terrain-clearing height per leg, climbing before the high ground; ground-collision avoidance takes the stick from a dive, an inversion, a ridge; a route past the map's edge and back | `ac-cruise-altitude · ac-gcas-ridge · ac-gcas-inverted · ac-map-edge` | `tut-115-the-jet-and-the-ground` |
| ~~3~~ | ⛔ MOVED to ui — R106 **T116 Craft at sea** (CE-13345) | a soldier swims to a jet ski, takes its seat and rides to a point; a 322 m tanker works up to speed and holds its course; a patrol boat runs a 30 kn leg and its bow gun engages a hostile boat | `nv-jet-ski-ride · nv-tanker-holds-course · nv-patrol-boat-engages` | `tut-116-craft-at-sea` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by
you (R-18000 / R-4436), the key passes `scripts/scenario-regression.sh`, the key placed beside its models in `docs/capabilities.json` (ONE-space indent).
A red MODEL is a NOTE to its owning lane, never a wait. Realism rows where a cue exists (R-3130). Minimal data — the models' own small terrains. Smoke
once at the end (R-4443).
