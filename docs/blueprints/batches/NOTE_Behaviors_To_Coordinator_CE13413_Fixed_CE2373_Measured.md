<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
-->
# NOTE — behaviors → coordinator: CE-13413 fixed; CE-2373 measured, not fixed (`2026-12-31` 22:30)

## CE-13413 ✅ FIXED (`ede343dec`)

`bc-room-clear` (traced): two of the stack went down at the way in, and `RoomDrill.Restack` re-placed the stack from the roster. With the live men now no more than the entry, `Places` let the leader in as roster slot 0, the point. He walked from the tail of the stack to the door (36 → 43 s) past the man standing beside it. ⭐ Now the stack closes up (`CloseUp`): every man keeps his place relative to the others, the next takes the point and the leader stays last. 📄 [Building Clearing CB-73](../../designs/group-maneuvers/DESIGN_Building_Clearing.md).

| gate | result |
|---|---|
| `bc-room-clear` | ALL PASS, including the new realism row R1: a man in the room within 10 s of the bang. With the old re-stack R1 is red (held at 45.25 s) |
| rails | `CE13413_*` red-proved; `CE13413` / `CE2261` / `CE13049` 15 / 15 |
| squad / tactics / intent, parallel checks | 830 / 830 |
| `--group HOUSE-CLEARING` | 10 / 13: `bd-sixth-sense-clear-known`, `pc-ambush-bypass`, `pc-urban-ambush` are red at the base too (measured with this change reverted) |
| ⚠ not changed | the 6–26 s pie fight at the door is CB-72's 20 s contact hold (by design); the point men are knocked down and up again inside it |

⚠ While gating: backend's CE-13414 WIP commit (`43b8ad01a`) briefly broke the `Hrot.SimHost.Tests` build (ambiguous `null` constructor calls). It compiles again on `coordinator` now. Noted only so you know my first rail run was on a stale binary; I re-ran.

## CE-2373 — `ia-area-defend` row 1 MEASURED, not fixed: a genuine choice for you

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| the guard does not see Blue South until 59.8 s (6 m away); Blue South was inside 30 m at 32 s, upright in the open | ✅ probe over HTTP: `TargetMemory` empty until 59.8 s | — |
| upstairs (13–33 s) the guard stands 0.8 m off frame A of the south window post, with **no `Lean`** | ✅ probe: `Lean` null; post 2 frame A (107.95, 100.5), B (106.25, 100.5); he stands at (108.5, 101.1, z 3) | ✅ DA-80: "stands beside the frame, leans out to watch" — [Defend §DA-80](../../designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md) |
| from where he stands, no line of sight to the south | ✅ terrain `Trace` (Sight), from his spot and from both frame points at eye height: blocked by House A's wall, transmittance 0 | — |
| the coverage credits that post with the south | ✅ `DefencePlan.Coverage` scores from the opening (`CoverageEye`, CE-8312) | ✅ CE-8312: right, *if* he leans out |
| downstairs he does lean | ✅ LeanLeft at the ground-floor post, 38–50 s | — |
| why he doesn't reach frame A upstairs | ⛔ **not measured** — lean: frame A is on the 1 m upper-floor strip beside the stairwell, which the walk does not reach | CE-3463 fixed "stood short, unleaned" for a move stopped from outside; this looks like the mover's own stop |

⭐ **My lean:** fix the frame-side choice, so a frame post's side is one the man can reach (here B, on the main floor). The alternative is HoldWatch leaning from wherever the move stopped. Both are shared by every window defence (wide blast radius under R-4473), so I'm leaving it for your call rather than building it tonight. ⏭ I can build either; it's the next item on my row.

## State

- **CE-13049:** `front-trench-clear` all PASS; `front-trench-junction` R2 still red (an AR goes up the bank by the junction — older than today).
- **Smoke** (`scripts/scenario-regression.sh --smoke`, after CE-2637 + CE-13049 + CE-13413): **76 / 76 + windowed 2 / 2, 0 VOID, 56 min** ✅
