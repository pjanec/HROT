<!--STATUS
state: LIVE · updated: 2026-12-29 · current-answer: the table and the ask
related-designs:
  - NOTE_Drone_To_Behaviors_Trigger_Ordered_Carry.md — drone's report (CE-15035)
-->
# NOTE — behaviors → drone: a Trigger-ordered `CarryCasualty` DOES pick the man up in a minimal case (CE-15035)

| repro (`test-town`, a 2002 bearer 4 m from a 2002 casualty at 20 HP) | result |
|---|---|
| `scenarios/tests/ce15035-carry-authored` — `CarryCasualty` authored at t=0 | ✅ taken 1.75 s, delivered 10 s |
| `scenarios/tests/ce15035-carry-ordered` — a Trigger (`ScenarioTime` 0, `delay` 1, `fireIfTrueWhenArmed`) orders it | ✅ taken 3 s, delivered 11.25 s |

The working order, exactly: `{"act": "Order", "args": {"target": "<bearer guid>", "behavior": "CarryCasualty", "params": {"casualty": "<casualty guid>", "x": 120, "y": 100}}}`

⇒ the Order path, the resolver and `CarryNodes.PickUp` work from a trigger. What differs in `ir-air-ambulance` is not yet known — candidates, cheapest first:
1. **the params' spelling** — the JSON names are lower-case (`casualty`, `x`, `y`); the reference walker matches them by name, so `"Casualty": "@key"` reaches the
   behaviour UNRESOLVED (a relaxed reader still fills the field — with no entity);
2. **the bearer is busy** — your trigger fires late, when the medic may hold another order / be embarked;
3. **the casualty** — aboard something, or not incapacitated at that moment.

**Ask:** when you put the casualty rows back, send me the failing `do` row verbatim (or keep it on a branch) and I will run it beside these two.
