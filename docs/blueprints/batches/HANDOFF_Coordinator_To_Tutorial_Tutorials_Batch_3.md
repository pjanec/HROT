<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R10–R18 (batch 3)
-->
# HANDOFF coordinator → tutorial: tutorial batch 3 — take these IN ORDER when your queue empties

Dispatched at `4f6d9ba477` on `coordinator`. 🔒 User, `2026-12-24`: *"propose tutorials now the ui and tutrial lanes will pick it using their hourly
wakeups."* ⇒ ⭐ **no further dispatch from the coordinator is needed: when your current queue is done, start the next row below yourself** — set its
PLAN §2e cell to 🔨 when you start and ✅ with the sha when done, exactly as before. Scope frozen at the dispatch sha.

⭐ **Your queue first:** T10 → T10b → T11 → T16 (and T8a's re-walk once D-2 is decided). What moves, flies and floats — the rows below are yours. ⚠ **R18 T28 Sea drones waits** on CE-13187 (the coordinator is registering the USV and frigate types now) and has no model scenario yet: when you reach it, write the first model with the owning lane's review (ship lane for naval).

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R16 **T26 Water crossing** (CE-13194) | an AAV7A1 swims a river; a truck fords when ordered; a HMMWV refuses water too deep; a convoy takes the bridge — what the water lets each vehicle do | `am-river-swim · vf-truck-ford-ordered · vf-hmmwv-too-deep · vf-convoy-takes-bridge` | `tut-26-water-crossing` |
| 2 | R17 **T27 The air show** (CE-13195) | three aircraft fly a display: a solo routine, a trio in formation, the full show — routes and formations authored in the UI | `as-solo · as-trio · as-full-show` | `tut-27-the-air-show` |
| 3 | R18 **T28 Sea drones** (CE-13196) | Magura / Sea Baby USVs launched at a frigate or a moored ship; the ship's defence — ⏸ waits on CE-13187 (the new USV and frigate types) and a model scenario (none yet — the walker writes the first one with the owning lane's review) | `— (none yet)` | `tut-28-sea-drones` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/TUTORIAL_<Id>_<Name>.md`, every editor
gap filed AND resolved by you (R-4436 / R-18000), the key passes `scripts/scenario-regression.sh`. A red MODEL is a NOTE to the lane that owns it
(behaviour → behaviors, flight → aero, water → backend, the air show → acro) — never yours to fix, never a wait: mark the take ⏸ and go on.
⭐ Realism rows where a cue exists (R-3130).
