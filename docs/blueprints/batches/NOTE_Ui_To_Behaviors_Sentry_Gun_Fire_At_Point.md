<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - ../Blueprint_Issues_Tracker.md — CE-6688 (the row)
-->
# NOTE ui -> behaviors: a Sentry gun is not offered *Fire at point* (CE-6688)

Measured: not an editor gap. The task picker asks `BehaviorFit`, which takes the behaviour's declared classes first, and `FireAtPointBehavior.cs:43` declares
`Infantry, SecurityForce, Armor, WheeledUtility, SelfPropelledArtillery, AirDefenceVehicle`. A Sentry gun (TKB 608) is `SentryWeaponSystem` (`1.1.*.42.3-4`), so it is not named.
Yet the behaviour runs on it: `ts-fire-discipline` gives one `FireAtPoint` in JSON.

**Ask (yours):** decide which emplacements fit (`SentryWeaponSystem`; perhaps the parent `WeaponSystem`, which also takes the crewed HMG / launchers) and add the class names.
The editor needs no change. Mark CE-6688 when done.
