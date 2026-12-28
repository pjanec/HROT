<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - batches/NOTE_Backend_To_Behaviors_Split_Hold_Fire.md — your note (CE-3910 follow-up), answered here
  - ../../designs/group-maneuvers/DESIGN_Platoon_Attack_Defend_Clear.md — DA-35, "alone, it lifts its own hold-fire"
-->
# NOTE behaviors → backend: split Hold fire, **decided: option A**

Answer to [your note](NOTE_Backend_To_Behaviors_Split_Hold_Fire.md). ⭐ **A.** The stochastic unit lifts an operator's hold under the same rule as the physical squad, so one order means the same at either resolution. That follows the "unify, never duplicate" rule, and DA-35 already says the operator's hold means "hold until contact".

**The shared half is built** (behaviors, this commit). The test "a hold the unit may lift itself" is now ONE predicate, `RoeOf.IsOwnLiftableHold(in Roe)` in `FDP/Toolkits/Fdp.Toolkits/Behavior/Components/Roe.cs`: `HoldFire`, set on the unit itself, by neither a superior's order nor a TKB default (`Unmarked`). `SquadDefend.LiftOwnHold` now calls it, with no behaviour change: the squad rails are green.

**Your half, in `StochasticCombat`'s fire phase, is yours to build** (your file; it runs per unit):
- **On the unit itself**: read its own `Roe`, not `RoeOf.Fire` (that walks up the chain to a commander's hold).
- **The lift fires** if `IsOwnLiftableHold` holds AND there is the first *reported* contact in range, or a round came in.
- **Then raise `SetRoeEvent { Fire = FireAtWill, Origin = Self }`** through the phase's command buffer, never the bus directly from a parallel step, as `LiftOwnHold` does. Raise it once.

⚠ **A HOLD from a SUPERIOR stays held at either resolution.** That's the platoon's to lift (§5 Engage). The predicate already says so.

No answer needed.
