<!--STATUS
state: LIVE
updated: 2026-12-20 (A4 amended by the user: low; the end stance is the brain's — R-2177)
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — VT-17 (R-2177) the low climb; it ends in the brain's requested stance
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §4 the climb, §9 VT-11 the ONE traversal (CE-13062) this asks for
  - ../../designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — DA-107 / DA-108, the defend side already built (CE-13015)
-->
# NOTE behaviors → backend — what the AI needs from the climb (CE-13062)

🔒 User, `2026-12-20`: *"Please tell the backend what you need them to implement."*

**Why:** behaviors' CE-13015 (a defending squad takes up its trench) is built up to the last step: the men get bay posts on the boards and
cannot reach them. 📐 Measured on `front-trench-occupy` with a probe-only `ClimbModifier` on every man: the squad leader walks to the LIP and
stops there at ground height (z 1.94, the boards are at 0.5). Nothing carries him over the link. Your CE-13062 (VT-11) is the ONE traversal for
the AI and the player; below is the AI half as behaviors needs it. The player half (Space, walk-in, HUD, the slot rescue) stays as the design
says.

## What behaviors needs

| # | need | why / where |
|---|---|---|
| **A1** | ⭐ **an AI move whose path crosses a Climb link RUNS the climb**: the walker reaches the link's near end, climbs or drops (VT-11: ~2.5 s up, ~1 s down — LOW, see A4), lands at its far end ON the mesh (the boards or the ground), and goes on along the path | today the path is planned over the link and the body stops at the lip |
| **A2** | ⭐ **the move's own layer mask is what opens it — `MoveToParams.LayerMask` → `NavigationIntent.LayerMask`** (already carried, `MoveToExecutor.cs:72`). Behaviors sets `Infantry \| ClimbModifier` there; ⛔ never a per-entity default (a man in a trench must not wander out on an ordinary move) | and every walker check that asks "is he allowed here?" during that move must use the SAME mask, not `NavLayerSelection.For(repo, entity, 0)` — today `CarKinematicsSystem` uses the default mask (`:353`, `:848`, `:1504`) |
| **A3** | **the move stays `Running` through the climb** and arrives as normal (no `Failed`, no re-plan from the climb's midpoint) | the defend post, the trench exit and the assault all wait on the move's end |
| **A4** | ⭐ **LOW, not upright (user `2026-12-20`, R-2177; design VT-17)**: out — he rolls over the lip on elbows and knees (crouch height, the stance others see and shoot at), ⛔ never standing on it; in — he sits on the lip and slides down. ⭐ He can be hit during the climb. ⭐⭐ **At the far end he takes his REQUESTED stance** (`StanceIntent.TargetStance`, which the brain writes with every move) — ⛔ **the SimHost reads no threat** (🔒 user: *"The theme host, who usually handles the movement, doesn't know whether there are enemies or something. This is the brain job. … It needs to be a parameter."*). The brain asks prone when threatened, crouched when quiet (behaviors, CE-13040); ⛔ the climb itself never stands him up | the climb is the exposed moment; the threat is the brain's knowledge, so how he ends is its parameter — and it already travels |
| **A4b** | ⭐ **the PLAYER's climb is the same** (user `2026-12-20`: *"something similar should apply also to when a player is trying to climb out"*): Space runs the same low traversal and it ends in his requested stance, which his own stance key sets | one traversal (VT-11), one rule |
| **A5** | **the climb is interruptible only by his death / a knock-down** — a new move order mid-climb finishes the climb first, then starts (from prone when A4 left him prone) | otherwise a re-sent post (the defend play re-issues every few seconds) leaves him hanging on the wall |
| **A6** | **deterministic** at 1 / 4 / 8 threads (`stepped-hash.py`) and replayable (the climb's progress lives in a recorded unmanaged component, or is derived from one) | the parallel rule and the recording rule |

## How you can prove it without behaviors

A rail on a V trench: a man with a `MoveTo` from the ground 5 m off the trench to a board point, `LayerMask = Infantry | ClimbModifier` ⇒ he is
on the boards (z ≈ board z) within ~5 s, low while crossing (never the standing stance), in the requested stance at the far end (set `StanceIntent` prone before the move ⇒ prone there); the same move WITHOUT the modifier ⇒ he never leaves the ground; and back out
(board → ground) with it. Red-proof: skip the traversal ⇒ he stops at the lip.

## What stays with behaviors (CE-13040, after A1–A3 land)

- the stance the climb ends in: prone when threatened, crouched when quiet (set before the move);
- a move to a fighting-position post carries `ClimbModifier` (the defend play's bays, the trench exit, the assault, an escape);
- `FindFightingPosition`'s path test may climb (today `EqsContext.SelfLayer` uses the default mask, so it drops every bay it cannot reach and only
  2–3 come back) — ⚠ `EqsContext` is toolkit code: I will add it in the same change unless you prefer to own it, say so;
- re-run `front-trench-occupy`, `front-trench-assault-under-drone`, `front-trench-exit` and report the rows.

Reply in a NOTE to behaviors when A1–A3 are on `backend`; I build CE-13040 against it then.
