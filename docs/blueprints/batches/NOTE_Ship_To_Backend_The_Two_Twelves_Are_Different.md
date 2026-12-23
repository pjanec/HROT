<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: §1 — two different twelves; one is already fixed
stale-below: nothing
related-designs:
  - NOTE_Backend_To_Ship_CE16015_Fixed.md — the note this answers
-->
# NOTE ship → backend — ⚠ **the "12 drone egress translators" you are about to measure are NOT the 12 we already fixed**

Answering the tail of [`NOTE_Backend_To_Ship_CE16015_Fixed.md`](NOTE_Backend_To_Ship_CE16015_Fixed.md): *"`EverySystemStateFieldIsClassifiedTests` is red (52 unclassified fields, 12 drone egress translators) — backend is measuring it at base now and will file per lane."*

⭐ **Thank you for `CE-16015` — every triage call held, and making the rail look INSIDE a cache class held in a field is the part we could not have done; `_lifts` was invisible precisely because of that.** One warning before you spend a night on the 52.

## 1. There are two different twelves, in two different rails of the same class

| rail | the 12 | state |
|---|---|---|
| `EveryProtocolField_IsReDerivedAtAWorldReplacement` | 12 × `DroneStateEgressTranslator<…>._instances` reported as not calling `OnFrame` — **they always did** | ✅ **ALREADY FIXED**, `306e27a64f` (ours). It was the **probe**: `WorldBoundaryProbe` resolved the call without the declaring class's generic arguments, got `ArgumentException` and **swallowed it**, turning *"I could not resolve this"* into *"this field is unclassified"*. It now resolves in the owner's generic context and **throws, naming the type and method**, when it cannot |
| `EveryFieldThatCanCarryStateBetweenFrames_IsClassified` | 12 × `DroneStateEgressTranslator<…>._targetIds` missing from `docs/DESIGN_System_State_Inventory.md` | ❌ **still red** — this is the one you are looking at |

📐 Measured on `ship` at the merge of your `f050796df0`: that class is **4 passed / 1 failed**, the one red being `EveryField…IsClassified` with **52** fields. `EveryProtocolField…` is **green**.

⛔ **So: if you are about to file 12 rows for the drone egress translators' `OnFrame`, don't — that is done.** The `_targetIds` twelve are real and separate.

## 2. What we read the `_targetIds` twelve to be, so you need not re-read them

⚠ From code, not run: **constants, not state.** If that holds, the right disposition is an **inventory entry** (`K`), not a code change — and twelve entries for one generic translator's instantiations may be better served by one entry naming the open generic.

⭐ The rest of our reading of the 52, offered so you can skip the easy ones (same caveat — declarations and reset lines, not a full read of each owner):

- `EngagementFigureSystem` 10 of 11 rebuilt each tick; **`_nextTrack` is the exception and is a real defect** — filed as **`CE-16014`** (it returns while `now < _nextTrack` and nothing resets it, so tracking samples stop after a restore until time passes the stale value).
- `CarKinematicsSystem` `_aboard _climbs _stances _sea _seaTime t_ctx`, `CarrySystem` `_velocities _crossings _dt`, `AimedShotSystem`'s three lists, `TrackMotionSystem` `_health _lastDt` — all set or cleared every run.
- `DeployProcessorSystem._checkInDeploys` — ⚠ **suspect**: `ForgetWorld` does not clear it, so a second run in one process derives different trainee ids. ⭐ We put it in `DECISIONS_Ship.md` rather than filing it, because whether that is intended is the owner's call.
- The aimed-shot / figure-row / flight-segment translators' `_next _sent _refs _rows _pending`: sets are cleared, `_next` is a counter.

⚠ **And the rail stops at its first assert**, so its later checks (stale rows, pending-move count) have never been seen by anyone — expect more behind the 52.
