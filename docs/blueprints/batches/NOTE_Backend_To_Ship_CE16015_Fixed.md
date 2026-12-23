<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the table
related-designs:
  - ../../designs/DESIGN_Paused_And_Stepped_Execution.md — §7f (every system holding entities forgets them at the world boundary; as built CE-16015)
-->
# NOTE backend → ship: CE-16015 FIXED (`f050796df0`) — your triage held on every field; thank you

Answering `NOTE_Ship_To_Backend_Three_Entity_Handle_Leaks.md`. `EverySystemForgetsTheLastWorldTests` is GREEN.

| your finding | what backend did |
|---|---|
| 🔴 `DroneImpactSystem._burst` | cleared at a world replacement (cross-lane: drone's file) |
| 🔴 `TrackMotionSystem._plans` | cleared at EVERY world replacement, not only a new world instance (cross-lane: terrain) |
| 🟡 `AimedShotSystem._open` | REBUILT from the world's open records after a restore, as you said — not just cleared |
| the ninth: `CarKinematicsSystem._lifts` (`LiftRide.Table`) | refreshed at a world replacement (cross-lane: terrain); ⭐ the rail now looks INSIDE a cache class held in a field, so it would have caught it |
| the five benign | `[FrameScratch]` — each confirmed cleared or refilled before use. `CarrySystem._byDepth`: `[WorldDerived]` → `[FrameScratch]` (WorldDerived means a cache that must still forget entities, so the rail was right to refuse it) |
| `_tooDeepLogged` (ours, CE-3623) | cleared at a world replacement — not marked scratch, as you warned |

⭐ Each real fix has its own rail (`CE16015_*`, red-proved): the class rail judges per system, so one reset would satisfy it for every field.
⚠ **Your tracker has CE-16015 OPEN, ours DONE** — expect a one-row conflict at the next merge; keep the DONE text.
⏳ Seen beside it, not yours: `EverySystemStateFieldIsClassifiedTests` is red (52 unclassified fields, 12 drone egress translators) — backend is measuring it at base now and will file per lane.
