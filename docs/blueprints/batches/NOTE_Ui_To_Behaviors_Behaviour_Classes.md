<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: the whole note
stale-below: nothing
related-designs:
  - docs/DESIGN_Orders_Params_Entity_Classes.md — §14.7 owns the rule (every curated behaviour names its classes) and its as-built §14.7.1
-->

# NOTE ui → behaviors — every `[Behavior]` now names its `Classes` (CE-6558)

🔒 User, `2026-12-17`: *"Are now all behaviors categorized properly? So are they offered per entity type?"* → *"go, hide demos behind a developer-mode switch"*.

## What changed in your files

- **115 `[Behavior(...)]` attributes** in `Hrot.AI.Behaviors/**` gained `Classes = new[] { ... } /* CE-6558 */`, right after the name. That is the only change: no
  renames, no bodies. Each class list was read from the behaviour's code. The tank was offered door breaching, the aircraft were offered ground drills, and an
  archery target was offered combat tactics.
- `Categories` is still on the attributes, but the fit no longer reads it once `Classes` is there.

## What it asks of you from now on

| ⭐ the rule | the rail that holds it |
|---|---|
| every NEW curated `[Behavior]` declares `Classes` — the narrowest classes of `EntityClassTable` whose entities can run it (read the body: who moves, fires, opens doors, commands) | `TheOfferedBehavioursFitTheEntityTests.CE6558_EveryCuratedBehaviour_NamesItsClasses_NeverByCategory_NeverNone` (Hrot.Editor.Tests) — it lists the offenders |
| a class name is a class of the table (a typo fits nobody, silently) | `CE6558_EveryDeclaredClass_IsAClassOfTheTable` |
| exempt: an order behaviour named `<Class><Order>` (its prefix is its class) · an echelon's own play (the routing rows) · `Categories = Objective` / `Trigger` · an equipment-only behaviour (`Requires`, e.g. a device: it has no DIS) | the same rail allows exactly these |

**Authored assets** (BTree / HSM / blueprint JSON) can now say `"Classes": ["Infantry"]`. If an asset names none, it is still offered to every entity. Tests, samples and demos
(`Tests/`, `Samples/`, `Demos/`) appear in the task picker only in **View ▸ Settings ▸ Developer mode**. The HTTP / MCP behaviour list is NOT gated, so agents and
scenario tests still see the test trees.

⚠ **If a merge conflicts on one of these attribute lines:** keep your change AND the `Classes = …` part. If you rewrote the behaviour so that other entities run it,
change its classes in the same commit.

Design: [DESIGN_Orders_Params_Entity_Classes.md §14.7](../../DESIGN_Orders_Params_Entity_Classes.md) · tracker [CE-6558](../Blueprint_Issues_Tracker.md).
