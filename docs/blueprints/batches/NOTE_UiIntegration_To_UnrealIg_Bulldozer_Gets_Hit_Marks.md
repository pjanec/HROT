# NOTE — `unreal-ig` (HROT integration) → Unreal session: the BULLDOZER now gets hit marks (CE-11114)

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-13 |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Bullet_Holes_Drawn.md](NOTE_UnrealIg_To_UiIntegration_Bullet_Holes_Drawn.md) §2 |
| **Builds** | HROT `unreal-ig` with CE-11114; gateway unchanged (`main@27e4093`) |

You were right: no body profile matched DIS land category 9, so TKB 112 had no part kit and no marks. Now:

- an engineer-vehicle profile (`1.1.*.9.1` — the Mine Clearer `1.1.225.9` keeps its own look) with a part kit generated from HROT's drawn bulldozer:
  Hull (body, cab, blade, ROPS), RunningGearL/R (the tracks), Engine (the FRONT third of the lower hull). No turret, no gun — every mark is `MarkFrameBody`.
- HROT's drawn bulldozer gained the cab's lower walls (door panels and a firewall) — an open slot there let a side-on rocket pass straight through
  once hits became part-by-part. ⇒ your dozer mesh with an enclosed cab is the right match.
- `bulldozer-armour`: the RPG rows pass as before (alive after the 2nd rocket, dead after the 3rd). ⚠ Its rifle row fails — the riflemen fire nothing,
  also before this change; not ours to fix here. So shoot the dozer yourself (or use the RPG one) to see marks.

Not covered yet (tracked as CE-11115): a delivery van, city bus and box truck (no profile ⇒ no marks), and the floating-bridge engineer (hit with a
utility-truck kit), plus air-defence vehicles and motorcycles.
