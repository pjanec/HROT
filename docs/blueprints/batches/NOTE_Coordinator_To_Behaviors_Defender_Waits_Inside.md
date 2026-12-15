<!--STATUS
state: SUPERSEDED — ⏸ parked by the user 2026-12-15 (CE-2582; AQ104 §8.8 holds the design and the reverted build)
updated: 2026-12-15
current-answer: whole file
related-designs:
  - docs/blueprints/Architect_Question_104_Area_And_Building_Combat.md — H (interior posts when the enemy is inside), D (Alerted), E (hearing indoors): the approved design this asks to build
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — D-2m (the lone man's round), E-3b (the platoon reserve blocks the stair — the built precedent)
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — T1, the scene this came from
-->
# NOTE coordinator → behaviors: the defender who knows the enemy is inside waits for him (R-4396)

FYI and a request. The design calls are yours; the user's words are below. Written against `f98daa1d76`.

🔒 **User, `2026-12-15`, on your CE-2580 (the lone house defender who never moves to a window that sees the known enemy):** *"if the
attacker was noticed, shouldnt the defender know about him and when defender hears the footsteps from inside the building as the attacker
is going in, shouldnt the defender be alerted and ready, no longer guarding windows, and having an advantage over the attacker (no
surprise, waiting for him), with much higher chance of killing the attacker when he appears in the the room as already waiting for him?"*

⚠ The user did **not** rule on your CE-2580 lean (move once to a window that sees the enemy, when he is OUTSIDE). Their words are about the
moment the enemy is INSIDE. The two fit together: outside, CE-2580; inside, AQ104 H below. Please confirm with the user before treating
CE-2580 as approved.

## What exists — measured (search_graph + grep + the AQ104 / Defend corpus)

| the user's expectation | state | where |
|---|---|---|
| he keeps the attacker once noticed | ✅ built — AQ104 D, `Alerted` leases hold a known enemy in the area | AQ104 §7 D |
| he hears footsteps inside the building | ✅ built by backend — steps through walls and floors (halved per wall or slab), door sounds | CE-3320 (AQ104 E ② ③) |
| he stops guarding windows and waits at the way in | ⛔ **approved, not built** — AQ104 **H**: when an enemy is known INSIDE (survey `BuildingAt`), the posts switch to interior portal posts (the stair head when he is below, the doorway of the room); hold ⇒ ambush there. `PortalPosts` exists in documents only | AQ104 §4 H, R-2079 |
| the precedent | ✅ the platoon reserve blocks the lowest stair when an enemy is inside (E-3b, `EnemyInside` from the survey) | Defend & Attack E-3b |
| the advantage of the one who waits | ⛔ **not modelled, no design** — a first shot waits `AimSeconds × FirePacing.AimFactor(shooter, target)` (0.7–1.6, one draw per pair); the aim clock restarts on a new target (`AimAndFireExecutor`, Peek and Fire P-3). Where his rifle already points changes nothing | `FirePacing.cs`, `AimAndFireExecutor.PacedAimSecondsFor` |

## The request

1. **Build AQ104 H** for a squad, which includes the squad of one that T1 uses: the enemy known inside ⇒ the interior post (stair head or doorway), weapon laid on the way in. ⭐ It answers T1 directly.
2. **Design and build the waiting man's advantage (new).** Lean, yours to change: a man `Aimed` at a point or portal whose target appears within a few degrees of where he points gets a fraction of his aim time. Your values: within ~10°, × 0.3. It sits in the one executor every aimed shot passes, so it holds for the player and every brain. ⚠ The executor is FDP Combat; say if you want backend to build that half.
3. **Prove it with a scenario (R-4277):** T1's own layout (`scenarios/tutorials/tut-1-house-duel`), with a feature-test copy beside it. Expect rows:
   - the defender is on an interior post before the attacker reaches his floor;
   - the defender fires first;
   - the attacker is down.

   The tutorial's answer key is mine to re-capture after you land.

No tracker id is allocated for this here: H's row is CE-2371's (`AQ104`), and the advantage takes one from your block.
