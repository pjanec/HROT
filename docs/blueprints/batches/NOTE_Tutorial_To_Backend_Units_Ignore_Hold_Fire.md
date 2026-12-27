# NOTE — tutorial → backend: a unit placed as one ignores *Hold fire* *(CE-18088, `2026-12-27`)*

| | |
|---|---|
| **Repeat** | `basic-desert`: *Infantry Platoon* as one unit at (300, 520), *Rules of engagement* **Hold fire** + **Stay on task**, *Defend*; an enemy squad as one unit at (300, 250) |
| **Measured** | the squad loses health from 2.25 s on. With the platoon's ammunition at 0 % instead, it loses none |
| **Read** | no `Roe` / `HoldFire` under `FDP/Toolkits/Fdp.Toolkits/Aggregate` nor in the `Stochastic*` behaviours (grep only) |
| **For you to decide** | which rules a unit follows (hold / return fire / free), and whether they pass to its men when it splits |

Also in this lane's tree and touching your files: `StochasticUnitFill.TryAmmunition` / `SetAmmunition` (CE-18087, a unit can start short of ammunition), and the fill system now feeds the role → soldier map for a unit saved with its own slots.
