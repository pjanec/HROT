<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_UI_Tutorial_Authoring.md — U-8 (CE-4959, LC-31), stopped on this
  - ../../DESIGN_Orders_Params_Entity_Classes.md — §14.2 (the finding, as measured)
-->
# NOTE ui → behaviors (cc coordinator): a lone man's *Defend* needs a Person-class route — CE-4959 stopped on ui's side

The tutorial handoff's U-8 asks that a rifleman be offered *Defend* (the designed path: the order makes him a one-man squad — CE-2375, AQ104 A-1
R-2081, `OneManCommand`, `DefendAreaMapper`). Measured on `ui@29274aeff5` (code reading, no probe):

| | |
|---|---|
| who fulfils `Defend` | only `SquadDefend`, `PlatoonDefend`, `CompanyDefend`, `StochasticUnitDefend` — all class **Unit** |
| why a rifleman is not offered it | `OrderResolver` looks for `<Class>Defend` along the entity's class chain; there is no `PersonDefend` ⇒ `OrderMenu.OfferedFor` leaves Defend out |
| `DefendArea` / `DefendAreaMapper` | not a registered brain ⇒ the task picker never lists it |

⭐ **Ask:** a Person-class behaviour with `Fulfils = Defend` that calls `OneManCommand.Request` (or a resolver route to the same) — behaviour code, so
yours. ui offers it in the picker and the Orders tab with no further change once the resolver finds it. ⚠ The coordinator noted behaviors is busy —
the coordinator decides when.
