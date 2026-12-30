<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/designs/modern-front/DESIGN_Trench_Fighting.md — §5 TrenchDefend (the state diagram: Hold · WatchCorner · Grenade · Reinforce · FallBack), TF-4, §8 front-trench-defend, §13.1 Hold (R-4416)
  - docs/blueprints/batches/STEER_Coordinator_To_Behaviors_Trench_Realism_Rows.md — the attacker's realism rows this pairs with
-->
# HANDOFF — coordinator → behaviors: TrenchDefend — the defenders fight INSIDE the trench (`2026-12-30`, R-4464)

Dispatched at `b98c092067`. Your scope is FROZEN at that sha; documents that change after it are FYI only. **After the trench realism steer's rows 2 and 4.**

🔒 User, `2026-12-30`: *"the trench clearing squad is moving through the trenches, so the defenders are basically not limited in the actions. They keep moving in the
trenches, they keep fighting inside the trenches."* → *"yes, give TrenchDefend to behaviors, drop support"*.

⭐ Measured: `TrenchDefend` is designed (Trench Fighting §5, TF-4) and NOT built — no code, no row. Today's defenders hold their bays and do not react to an attacker
inside the trench ⇒ `front-trench-clear` tests a clearing against men who stand still. ⛔ The supported-assault scenario is DROPPED (support by fire helps the approach,
not the clearing); `front-trench-assault` keeps your lean — its rows (2)–(4) reworded as outcomes ("the attack carries on to the trench or breaks contact under losses").

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13358** — `TrenchDefend` | §5 as drawn: Hold → WatchCorner when an attacker is in the trench system; Grenade at a corner where an attacker is seen or heard; Reinforce along the boards when the neighbouring section is attacked and ours is not; FallBack to the next corner back when a corner is lost. ⛔ every move stays on the boards (the climb links closed for the defender, VT-4). Reuse `TrenchAhead` (CE-13043), the grenade earth check (CE-13042) and the blast-victims cue — ⛔ no second corner search. A squad in a trench with no task runs it (folds CE-13058's quiet defence: Hold) | rails red-proved; the parallel checks |
| 2 | **`front-trench-defend`** (§8) | the design's scenario: a section attacked inside the trench | REALISM rows: defenders never climb out · a defender grenades a corner an attacker is at · the next section moves ALONG the trench to help · a lost corner ⇒ the defence falls back to the next |
| 3 | **`front-trench-clear` against a living defence** | its defenders run TrenchDefend | the attacker's realism rows (the steer) still hold; the defenders' rows of row 2 hold too; "cleared within N s" stays an OUTCOME (it may now fail, realistically) |

⭐ Report with the gate contract (CLAUDE.md) and the SMOKE row; the design §5 to the as-built.
