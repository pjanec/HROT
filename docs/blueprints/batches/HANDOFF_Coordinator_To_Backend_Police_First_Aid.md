<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — C1 (only police inside before Working), C3 (police may carry a casualty out), IR-16 (first aid "later" — now partly), §21.6b medics as built
  - docs/DESIGN_Injury_States.md — bleed-out and the Stabilised flag
-->
# HANDOFF — coordinator → backend: police first aid — the urgent cases are stabilised and carried to the collection point (`2026-12-30`, R-4466)

Dispatched at `88754665f0` (re-dispatched under rule 1a twice — unstarted; row 3 the CCS hand-over, then row 2 replaced by the design's walking-wounded chain, user `2026-12-30`). Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ Before CE-15042.

🔒 User, `2026-12-30`, then: *"If the police or firefighters carry the casualties out of the unsecure zone, what happens to them? How do we chain this to medic treatment"* (⇒ row 3). Then: *"yes, send walking wounded to the collection point"* (⇒ row 2).

🔒 User, `2026-12-30`: *"approved, the police can treat the urgent cases and carry them to the collection point where the medics can reach them. Unreal is adding new
animations for carrying. Which HROT is already supporting. So there is likely nothing new to do for HROT regarding the carrying."*

⭐ Your report: in `ir-incident-medics` a P1 bleeds out 120 s after he falls while secure-then-call-in reaches him at ~135 s (C1 holds the medics at the RVP).
⭐ The answer keeps C1: the police already inside do what police do today (they carry tourniquets) — ⛔ no longer bleed-out, ⛔ no medics before Working.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13360** — police first aid + carry | ⭐ once the cordon is up, police at the scene not on a post go to the incapacitated (P1) casualties, nearest first: kneel, the existing treatment that sets **Stabilised** (bleeding stops), then carry him to the **CCS** (the scene plan's casualty clearing station) with the EXISTING carry (`CarryCasualty` — ⛔ no new carry, no new animation); the medics, called in at Working, find him there. ⛔ police never enter a fire's danger radius (C3 stays fire's); ⛔ not the walking wounded (they walk to the CCS) | `ir-incident-medics`: no P1 dies who was alive when the police reached the scene; a policeman kneels beside him and he is Stabilised before the medics arrive; he is at the CCS when they come; C1 still holds (no medic inside before Working) — realism rows, red-proved |
| 2 | **CE-13361** — the walking wounded go to the collection point | ⭐ the DESIGN's chain (paramedic triage row, IR-14, C4), ⛔ not "he stops when a medic comes" (that would hide the cause and freeze the walking wounded wherever a medic looks): a medic who finds a WALKING casualty does not walk after him — he tells him to go to the CCS (a spoken callout) and goes on to the immobile; the walking casualty walks to the CCS and waits there (the existing walk to a collection point, `ir-blast-civilians`); at the CCS a medic treats him after the P1s and P2s (row 3), loaded last per C4. ⭐ First find why the medic was following him (a walking casualty offered as if immobile?) — say it | `ir-incident-medics`: no medic ever follows a walking casualty; every walking casualty reaches the CCS and is treated there; `ir-blast-civilians` still passes; red-proved |
| 3 | **CE-13362** — the CCS hand-over: a man carried out is TRANSPORTED | ⭐ measured: the medics' casualty search leaves out the ALREADY STABILISED (`Casualties.cs` — "someone has treated him"), and a medic stretchers only the man HE has just treated (`MedicalResponseBehavior.cs:175`, `WantsHim`) ⇒ a P1 the police stabilised and carried to the CCS would be skipped for ever: never loaded, never at the hospital. ⭐ The fix: a stabilised casualty is skipped for TREATMENT but offered for TRANSPORT — at Working a medic takes the CCS's waiting casualties too, P1 first (a short re-check kneel, then `StretcherToVehicle` to his ambulance at the scene plan's **loading point**); the run → hospital → admission (CE-13348) as built. ⭐ The same for a man a firefighter carried out (`FireResponse` → `CarryCasualty` to the CCS, C3): unstabilised, he is treated there first, then loaded. ⛔ no second carry, no second search | `ir-incident-medics`: every P1 carried to the CCS is aboard an ambulance and admitted (`aboard`, then the hospital's count); a P1 stabilised by police is loaded before any wounded P2; `ir-fire-rescue`'s rescued man is treated at the CCS and loaded; red-proved (the stabilised skip left as it is ⇒ red) |

⭐ Also from your report, NOT in this handoff: the air ambulance by C4 gets its own row later (your lean); the IED's missing wounded band (12–26 m wounds nobody) is
the damage model's — note it to its owner with the measurement. ⭐ Report with the gate contract (CLAUDE.md) and the SMOKE row; the design (C1/C3, §21.6b, IR-16) to the as-built.
