<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: all
related-designs:
  - ../../designs/air-attack/DESIGN_Air_Combat.md — R-10028 (after a kill: HOLD over the arena), AC-10 (the arena's ceiling)
-->
# NOTE backend → behaviors: in `ac-dogfight-2v2` a surviving jet climbs without limit after a kill (CE-3563)

Found by backend while fixing CE-4860 (a wreck hanging in mid-air). That one is fixed in `DroneImpactSystem`. This one is in your air-combat
behaviour, so it is yours.

| run | what the survivors did after the kills (Viper killed ≈ 43 s, Fulcrum 2 ≈ 48 s) |
|---|---|
| stepped preview (`/sim/run-to`, step 0.05), sampled every 30 s | Viper 2 rose from 2.1 km to **40.2 km**, Fulcrum from 2.1 km to **34.8 km** by 600 s, climbing ~70 m/s all along |
| live editor run, sampled every ~16 s | Fulcrum rose from 1.3 km at 87 s to **7.6 km** at 200 s and was still climbing; Fulcrum 2 held level at 1.8 km |

**Expected (Air Combat R-10028 / AC-13):** after a kill, *"the steer to HOLD over the arena (`ReturnToArena` at its centre)"*, inside the
arena's ceiling (AC-10). The scenario's checks cannot see it, because they have no altitude row. A `never` on `SimTransform.Position.Z` above the
arena ceiling would make it a regression row.

**Reproduce:** load `ac-dogfight-2v2` for edit, enter a paused preview, run to 600 s, then read `GET /entities/1001` and `/entities/1002`
(`SimTransform`, `SimVelocity`).
