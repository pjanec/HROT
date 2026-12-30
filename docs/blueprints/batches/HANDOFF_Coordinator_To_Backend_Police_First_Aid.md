<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — C1 (only police inside before Working), C3 (police may carry a casualty out), IR-16 (first aid "later" — now partly), §21.6b medics as built
  - docs/DESIGN_Injury_States.md — bleed-out and the Stabilised flag
-->
# HANDOFF — coordinator → backend: police first aid — the urgent cases are stabilised and carried to the collection point (`2026-12-30`, R-4466)

Dispatched at `042f8d7210`. Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ Before CE-15042.

🔒 User, `2026-12-30`: *"approved, the police can treat the urgent cases and carry them to the collection point where the medics can reach them. Unreal is adding new
animations for carrying. Which HROT is already supporting. So there is likely nothing new to do for HROT regarding the carrying."*

⭐ Your report: in `ir-incident-medics` a P1 bleeds out 120 s after he falls while secure-then-call-in reaches him at ~135 s (C1 holds the medics at the RVP).
⭐ The answer keeps C1: the police already inside do what police do today (they carry tourniquets) — ⛔ no longer bleed-out, ⛔ no medics before Working.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13360** — police first aid + carry | ⭐ once the cordon is up, police at the scene not on a post go to the incapacitated (P1) casualties, nearest first: kneel, the existing treatment that sets **Stabilised** (bleeding stops), then carry him to the **CCS** (the scene plan's casualty clearing station) with the EXISTING carry (`CarryCasualty` — ⛔ no new carry, no new animation); the medics, called in at Working, find him there. ⛔ police never enter a fire's danger radius (C3 stays fire's); ⛔ not the walking wounded (they walk to the CCS) | `ir-incident-medics`: no P1 dies who was alive when the police reached the scene; a policeman kneels beside him and he is Stabilised before the medics arrive; he is at the CCS when they come; C1 still holds (no medic inside before Working) — realism rows, red-proved |
| 2 | **CE-13361** — a walking casualty waits for the medic | ⭐ your lean ①: a wounded civilian who has a medic coming to him stops walking (cross-lane into the civilians' behaviour, said) | `ir-incident-medics`: the medic reaches and treats him; `ir-blast-civilians` still passes |

⭐ Also from your report, NOT in this handoff: the air ambulance by C4 gets its own row later (your lean); the IED's missing wounded band (12–26 m wounds nobody) is
the damage model's — note it to its owner with the measurement. ⭐ Report with the gate contract (CLAUDE.md) and the SMOKE row; the design (C1/C3, §21.6b, IR-16) to the as-built.
