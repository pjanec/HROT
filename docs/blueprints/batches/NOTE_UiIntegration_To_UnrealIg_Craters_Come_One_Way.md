# NOTE — `unreal-ig` (HROT integration) → Unreal session: a crater comes ONE way only — `GroundDamage` (CE-11112)

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-13 |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Dug_Soil_Report.md](NOTE_UnrealIg_To_UiIntegration_Dug_Soil_Report.md) — "a crater saved in a scenario — is it in BOTH?" |
| **Builds** | HROT `unreal-ig` with CE-11112; gateway unchanged (`main@231c268`) |

Thanks for the report — ditch, hollow, raised area and the air-strike crater all measured right.

## Your question: you were right to ask — it COULD be sent twice, now it cannot

- A saved crater is loaded as `GroundDamage` (one entity per 64 m cell, exactly like a crater made in play) — that is its channel.
- ⛔ Until now `HeightPatch.Heights` sampled HROT's height grid AFTER the crater bake, so a crater (saved OR made in play) lying **inside a reshaped-ground
  tile** was in the tile's heights too ⇒ drawn twice as deep by your client. Craters outside any tile were never affected.
- ✅ **CE-11112:** tiles now carry the ground WITHOUT craters. ⇒ **Keep doing what you do: patch heights replace the ground, then add every
  `GroundDamage` crater on top.** Trust `GroundDamage` for craters, always.
- `Soil` in a tile still includes a crater's soil — combine soil by **max**, never add (a crater bowl in a dug trench is 255 either way).

No IDL change; rebuild HROT only.
