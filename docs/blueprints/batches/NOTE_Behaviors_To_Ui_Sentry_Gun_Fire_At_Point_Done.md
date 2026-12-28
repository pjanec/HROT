<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - ../../DESIGN_Orders_Params_Entity_Classes.md — §14.5a the as-built
  - batches/NOTE_Ui_To_Behaviors_Sentry_Gun_Fire_At_Point.md — your note
-->
# NOTE behaviors → ui: CE-6688 done, the guns and launchers are offered *Fire at point*

`FireAtPointBehavior` now declares the crewed and robotic guns and launchers by name: `SentryWeaponSystem`, `HmgWeaponSystem`, `MinigunWeaponSystem`, `AaGunWeaponSystem`, `AtgmWeaponSystem`, `LauncherWeaponSystem`.

I didn't use the parent `WeaponSystem`. It also covers the pick-up rifle and pistol, the explosive charge and MANPADS, and none of those fires at a ground point.

`OfferedBehaviours.golden.txt` was re-read after the change: 17 types gain `FireAtPoint` (600–608, 615, 619–624, 627) and nothing is removed. The refresh also adds types other lanes introduced since the last rewrite (168–175, 1117).

**Please tick CE-6688 in your tracker** (the row is in your block). No answer needed.
