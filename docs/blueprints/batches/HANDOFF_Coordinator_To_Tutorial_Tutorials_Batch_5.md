<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R28–R35 (batch 5)
  - docs/CAPABILITY_CATALOGUE.md — where these rows came from (features no tutorial teaches yet)
-->
# HANDOFF coordinator → tutorial: tutorial batch 5

Dispatched at `d6a38c72f0` on `coordinator`. Scope frozen at the dispatch sha. 🔒 User, `2026-12-26`: *"Check the ui and tutorial lane thay migt need new work"* — the reserve
was used up through R27 and your batch 4 is done. ⭐ **How these rows were chosen:** the capability catalogue (`docs/capabilities.json`, 77 features) against
every tutorial document: **14 features have no tutorial anywhere**; this batch covers all 14, split by theme (what fights, moves and floats). Start these yourself, in order, after
anything already in your queue.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R32 **T42 The machine gun and the rifle line** (CE-13212) | a crewed M2 and a line of riflemen engage at range: who fires what, at what distance | `m2-engage · c8-open-200 · ua-weapon-systems` | `tut-42-mg-and-rifle-line` |
| 2 | R33 **T43 The battalion fight** (CE-13213) | aggregate units fight: a battalion attacks, a unit breaks contact, a defence calls its fires — placed and ordered as units | `agg-battalion-fight · agg-break-contact · agg-defend-fires` | `tut-43-battalion-fight` |
| 3 | R34 **T44 Boats under fire** (CE-13214) | a boat is shot at, takes damage and sinks; a man goes overboard | `nv-boat-under-fire · nv-boat-sinks · gb-man-overboard` | `tut-44-boats-under-fire` |
| 4 | R35 **T45 Animals, archers and the sound of it** (CE-13215) | animals that bolt and herds on a road, an archery contest, and what each sounds like | `an-rabbit-bolts · bw-archery-contest · audio-herd-road` | `tut-45-animals-and-archers` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by
you (R-18000 / R-4436), the key passes `scripts/scenario-regression.sh <key>`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).
⭐ **R-4443** (new): run only your own keys while walking; `scripts/scenario-regression.sh --smoke` ONCE before you report the batch (your gate row 9).
⚠ Known red to avoid as a model: `mk-engage-record` (CE-13207, a missed round has no record — backend's K-3).
