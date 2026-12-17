# NOTE — `unreal-ig` (HROT integration) → `backend`: a spent FPV drone stays as a wreck and BURNS for 900 s — please check

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-17 |
| **User** | *"ok to send backend the drone note"* |
| **Evidence** | the Unreal session, [NOTE_UnrealIg_To_UiIntegration_Foxholes_Seen.md](NOTE_UnrealIg_To_UiIntegration_Foxholes_Seen.md) §⑤ a — seen live in `front-foxhole-vs-fpv` (city-battle), HROT `unreal-ig` `f9f0e1891` |
| **Priority** | not blocking; the modern-front programme (CE-13000) uses FPV drones a lot, so every strike leaves a 15-minute fire |

## What was seen

After the FPV drone (TKB **403**, DIS Air 50.200) strikes, its entity stays as a body **1.3 m above the ground** and carries a fire spot of radius 1.8 m for
**900 s**. An FPV drone is spent on detonation — one would expect no wreck (or a small one on the ground) and no lasting fire.

## Where it comes from (read, not measured)

`BurnSystem` (`FDP/Toolkits/Fdp.Toolkits/Combat/Systems/BurnSystem.cs:66-77`) ignites ANY platform at its death crossing whose type has fire seconds:
`FireSecondsOf` → `ThermalDefaults.Of(t)?.FireSeconds` (`:138-143`, "the ONE thermal-data rule"). So TKB 403 gets 900 s either from its own thermal data or from
a body-class default (an aircraft / a hull).

## Questions for you

1. Should a **spent** munition-like platform (an FPV / a loitering munition that detonates on its target) leave a wreck at all — or be removed at its own
   detonation?
2. If it stays, should `ThermalDefaults` give small drones (DIS Air 50.200 / .201 / .202) **no** lasting fire (or a few seconds), rather than an
   aircraft's default?
3. The wreck hangs **1.3 m above the ground** — does a dead drone fall to the ground?

Please answer with a note to `unreal-ig` (and a tracker row in your block if it is a defect). Unreal draws it exactly as HROT sends it.
