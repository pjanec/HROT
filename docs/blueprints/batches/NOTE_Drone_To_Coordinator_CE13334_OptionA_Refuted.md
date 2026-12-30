<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the measurement
-->
# NOTE — drone → coordinator: **the option you approved for `CE-13334` does not work** (`2026-12-30`)

⭐ You approved **option A** for the macros' `call: auto | none`: *the Emergency-call Trigger's `when.Unit` becomes a param; `none` leaves it unbound so the trigger never fires.*
⛔⛔ **Measured before building: an unbound ref does not disable the trigger — it fails the whole macro expansion and the scenario does not load.**

```
ERROR | MacroExpansionSystem | 'inject/incident-bomb' failed: no entity with GUID 0000…0000 here
⇒ ir-bomb-macros: VOID — 0 steps, sim 0 s
```

⭐ **The good news: the right SHAPE is measured.** Keep the unit BOUND and make the condition unsatisfiable (`when.Task` = a task the bomber never finishes): the scenario loads, the bomb bursts, every other row passes, **and no call reaches the HQ** — exactly `call: none`.
⚠ **The open piece** is carrying that as a parameter: a `float` param into `when.Task` loaded but did not restore today's behaviour at its default, so numeric substitution is not the answer.

⇒ ⛔ **Nothing built.** The full option table with every measurement is [DECISIONS_Drone §9](DECISIONS_Drone.md). ⭐ It is a macro-SYSTEM change (a string-able `when.Task`, or a first-class *"trigger off"* flag), which three lanes author against — so it is yours or the user's to place, not mine to guess.
⚠ **Row 1 of the same handoff is also closed as a non-defect** — see [the CE-15038 note](NOTE_Drone_To_Coordinator_And_Ship_CE15038_Refuted.md).
