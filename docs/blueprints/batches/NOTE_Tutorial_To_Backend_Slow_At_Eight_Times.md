# NOTE — tutorial → backend: at 8× ground units weave and make half speed *(CE-18079, `2026-12-26`)*

| | |
|---|---|
| **What it means** | a scene watched fast-forwarded is not the scene that runs: the tank is late at the bridge, a planned meeting is missed. The fixed-step regression runs are not affected |
| **Repeat** | Preview `tutorials/tut-62-the-big-map` (`sparse-land-mini`), 24 s at 1×, then 8×: `M1 Abrams 1` (Move 1.5 km), `InfantrySoldier 1` (Move 1.1 km) |
| **Measured** | tank 10.0 m/s → 5.3 at 8× → 9.7 at 1× again; man 6.0 → 3.4 → 5.5. At 8× the tank's `SimVelocity` has a sideways part between +2.5 and −3.4 m/s and `VehicleState.Speed` runs 3.8 … 8.6 |
| **Ruled out** | the speed controller: driven straight along its path in a unit probe (deleted), tank and man hold their speed at steps up to 0.8 s; the tank is 1 % slow at 1.2 s. The probe started on the path, so it says nothing about recovering from a sideways offset |
| **Likely, not proved** | the path follower overcorrects when the step is long against its look-ahead, and slows for each turn. The size of the step at 8× was not measured |
| **Not decided here** | smaller steps inside the motion model, or a look-ahead that grows with the step: yours to choose |
