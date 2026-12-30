<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.1 the new types and crew presets (CE-13296), §21.6a the cordon as built (CE-3928)
  - docs/DESIGN_Civilians_And_Crowd_Control.md — §5j the police (CE-2239: non-lethal force, self-defence lifts it)
-->
# HANDOFF — coordinator → backend: the police car's crew are POLICEMEN, not civilians (`2026-12-30`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha; documents that change after it are FYI only.

⭐ Your own blocker (`55a8cb3e`): the police cruiser's crew are `Civilian_AdultMale` (`NedTkbCatalog.cs:2555` `const long Crew`), so they flee the blast
and `ir-dispatch` stays red. ⭐ **Decided by the coordinator** (content, within the design — police at an incident): a patrol policeman type.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13351** — a patrol policeman | ONE new person type built by the existing `Security(...)` template (`CivilianTkbCatalog.cs:174` — non-lethal ROE, self-defence lifts it, police brain) with a sidearm and the patrol dress (⛔ no shield / riot kit), a TKB id from your block and the thumbnail via `scripts/thumbnails.py`. ⭐ The crew of the police cruiser (178) and the police Defender (166) and the police station's crew preset. ⛔ Not a new police behaviour: the cordon (aero's `SecureScene`) and the HQ's order (CE-3928) stay as built | `ir-dispatch` 10 / 10 (the police crew secure the scene, the ambulance is called in and reaches the blast point); `ir-police-cordon`, `ir-no-run-over`, `ir-patrol`, `lc-beacon` still pass; the design §19.1 updated |

⭐ Report with the gate contract (CLAUDE.md) and the SMOKE row.
