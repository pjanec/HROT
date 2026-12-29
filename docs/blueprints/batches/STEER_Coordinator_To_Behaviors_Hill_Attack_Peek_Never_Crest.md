<!--STATUS
state: WITHDRAWN
updated: 2026-12-29
superseded-by: docs/blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Hill_Attack_Whole.md
known-conflict: WITHDRAWN AND REPLACED (rule 1a — this lane never merged it): the user wants ONE lane to do the whole hill attack — ridge, behaviour, smoke, compartment damage, tank ballistics; the three rows below are carried there, row 1 sharpened. Read the handoff, not this.
current-answer: the whole note
related-designs:
  - docs/designs/hill-attack/DESIGN.md — HA-2 (when the creep stops), the commander's slot assignment, the smoke hold (CE-2575)
  - docs/blueprints/RULINGS.md — R-4457 (new, the user), R-2180, R-2174 (a), R-3130
-->
# STEER — coordinator → behaviors: the hill attack — three realism defects, FIRST, before S3 row 5 (`2026-12-29`, R-4457)

🔒 User, `2026-12-29`, watching `ua-hill-attack`: *"They are behaving like idiots. They go too far. Before they stop on the crest, they go so they are fully
visible. The goal of this behavior is to go only as far as the tank starts seeing the targets, and because he is on the top of the crest, he will need to peek
only his tower only a little and not be seen in full. Then before they fire, the targets have enough time to turn slowly the turrets, aim and fire back. That's
complete misunderstanding what this behavior should be about."* · *"Then when going from baseline to fire incline, they cross their trajectories and bump to
each other, which triggered the smoke. Complete idiots."* · *"Ua hill attack seems to keep firi g smoke despite my ruling"* (R-2174 (a)) · *"It doesn't matter what no smoke covers. When tanks bump to another tank, it doesn't fire smoke, does it?"*.

**Measured by the coordinator:**

| claim | code | design basis |
|---|---|---|
| the tank creeps PAST first sight when its gun cannot bear | ✅ `7cbc758faa` (CE-2619): an OutOfArc refusal before the first round re-issues the lane creep, 3 m steps, until the gun bears — pitched ~11° up on the climb with a −10° gun, so it crests into full view | ⛔ against R-2180 ("stops the first tick it sees") and now R-4457 |
| the lanes cross | ✅ `HillAttackCommanderNodes.cs:611` `PickFiringPoint` draws each tank's firing slot from a seeded RNG, independent of where the tank stands on the baseline | ⛔ no design asks for crossing |
| the smoke is the ATTACKERS' own, not the T-72s' | ✅ measured on a copy of `ua-hill-attack` with check rows: the first cloud (type 7202) at 31.25 s within 60 m of Tank 1 and Tank 3, then Tank 2 (47 s), Tank 4 (49.5 s); NONE within 80 m of either T-72 | R-2174 (a) |
| the hold covers only the fight, not the run | ✅ `VehicleFightFromCoverNodes.cs:364` sets `HoldSmoke` when the fight starts, `:376` clears it when it ends; `VehicleCrewNodes.SmokeByThreat` (`:134`) reads it — a bump on the approach or the back-off is a "hit it survived" with the hold off | R-2174 (a): "the hill attack behavior sets a no-smoke flag" — the RUN, not one phase |

## The fix — in this order, before CE-13316 (patrol)

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13337** — peek, never crest (R-4457) | ⛔ revert CE-2619's out-of-arc creep: the hull NEVER moves forward after the first tick the tank sees its target. The gunner lays the gun on the target's expected bearing during the climb, so the round goes within ~2 s of the stop. A gun that cannot bear from that spot ⇒ the tank backs off the crest and takes the NEXT slot along the firing line (never forward), once; then backs off and reports. ⭐ The proper answer — a firing point whose ground lets the gun depress onto the target at first sight — is a MUSCLE query (R-2037; HA §6 open point): file it as a follow-up, do not block on it | realism rows in `ua-hill-attack`: ⭐ no M1 moves forward after it first sees its target · ⭐ an M1 fires within 3 s of first seeing its target or backs off · the T-72s do not see an M1's hull before that M1 has fired (the turret only) |
| 2 | **CE-13338** — lanes never cross | assign the wave's firing slots IN THE ORDER of the tanks across the baseline (the scatter stays — which slots — but the left-most tank takes the left-most drawn slot); a pair's mate stays a pair | rail: no two baseline → firing segments intersect · realism row: no two M1s closer than 8 m on the way up |
| 3 | **CE-13339** — a bump never pops smoke | ⭐⭐ 🔒 user: *"It doesn't matter what no smoke covers. When tanks bump to another tank, it doesn't fire smoke, does it?"* — a COLLISION (with any vehicle, friend or foe) is never a threat for `SmokeByThreat`: only enemy FIRE (a launch at it, a round that hit it) is. Generic, in the one reflex, for every vehicle and every behaviour — not a hill-attack special case and not done by widening the hold. (The hold over the whole run is then a nice-to-have, not the fix.) | rail: a vehicle that bumps another fires no salvo (red without the fix) · realism row in `ua-hill-attack`: ⭐ no smoke cloud from an M1 |

⚠ The outcome row "an M1 fires its first round" stays an OUTCOME (R-3130): if the peek-and-fire leaves it red on this map, reword it to the realism it stood
for — never bend the behaviour back. Fold the as-built into hill-attack HA-2. Proof: `ua-hill-attack` + the hill-attack group; the stepped hash at 1 / 4 / 8.
