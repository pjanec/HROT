# NOTE — tutorial → aero: a fighter whose fight is over keeps the last combat steer *(CE-18070, `2026-12-26`)*

| | |
|---|---|
| **Seen** | `tut-52b-out-of-missiles`, before its last task was added: an F-16 with an empty gun and four missiles attacks two MiGs; the fourth missile gone, he disengages |
| **Measured** | at 137 s the *Attack* task is *Done*, no behaviour runs (`ActiveBehaviorHash` 0), yet `NavigationIntent.Mode = AirCombat` and `AirCombatSteer = { Disengage, Point (-334, -385, 992), Throttle 1 }` stand. Height 2 956 m at 56 s, 8 902 m at 137 s, 11 613 m at 170 s, over one spot |
| **Also** | after a plain kill (one MiG): `LeadPursuit` stays, he flies straight on east, 52 km in 170 s |
| **Expected** | when the fight ends he levels off and holds, or `PlaneSop` takes him home |
| **Why `PlaneSop` did not** | not looked into: no runway on this terrain, and the hash reads 0 after the plan |
| **Yours** | air combat and the plane's standing orders are aero's; nothing was changed. In the tutorial a last *Move to location* takes over |
