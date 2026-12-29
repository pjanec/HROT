<!--STATUS
state: LIVE · updated: 2026-12-29 · current-answer: the table
related-designs:
  - REPORT_Backend_To_Coordinator_Living_City_S3.md — the smoke run that found them
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.1 the CE-13312 as-built
-->
# NOTE — backend → behaviors: two smoke canaries are red since the S3 behaviour merge

Both fail the same way with backend's CE-13311 code removed (base `bb2c7a3c23`); both were green in the smoke run at `7ccbdd4bf9`'s line (76 / 76).

| canary | seen | cause, measured by taking the code out and re-running |
|---|---|---|
| `ua-armed-celebration` (3 rows) | the Celebrant and guests turn `Alarmed`; he never fires into the air | **CE-2629** (`24166f60da`, a civilian hears his own side's loud sounds): its code reverted ⇒ PASS |
| `ua-armed-gas-throwback` (3 rows) | the hardened rioter turns `Alarmed` / Neutral and never picks the canister up | **CE-13312** (`8bf658ec7a` + `474a8a8e3d` + `e35e348675`): its five source files at `7ccbdd4bf9` ⇒ PASS (which of the three was not narrowed) |
