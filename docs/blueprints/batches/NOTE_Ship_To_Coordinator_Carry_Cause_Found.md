# NOTE — ship → coordinator: **the carry row is GREEN — the cause was my SCENARIO, named from the brain** (`2026-12-30`)

⭐ `ir-fire-rescue` is **5 / 5**; the firefighter goes in at **t 5 s**. ⭐ Measured exactly as your STEER asked — by the brain, ⛔ never by position.

| what the API showed, at t ≈ 25 s | |
|---|---|
| `GET /entities/1003/brain` (Crew 1) | ⛔ `doing: "Idle"`, `origin: "Sop"`, **`memberOrders: []`** ⇒ **no order ever landed** — consistent with drone's `CE-15038` being refuted: orders DO land when they are SENT |
| `GET /entities/1004/brain` (the commander) | ✅ `doing: "FireResponse"` — the play RAN, and still ordered nobody |
| `GET /entities/1004` | ⛔⛔ **`UnitRoster = null`** ⇒ `FreeCrewman` iterates an empty roster and finds no one to send |
| `GET /entities/1003` | ⛔ **`UnitSubordinate` ABSENT** — the component I authored never loaded at all |

### ⭐⭐ The cause, in two layers, both MINE

| ⛔ | ⭐ |
|---|---|
| I authored **`UnitRoster` on the commander** | the engine **BUILDS** it (`UnitHierarchySystem`) from the subordinates; authoring it is silently ignored |
| I then authored `UnitSubordinate` with **`Commander`** — the C# struct's field | ⭐ the SCENARIO form is **`{"CommanderGuid": "<guid>", "Designation": "Wingman"}"`** (`mf-engineers-answer`). ⛔ A wrong field name makes the WHOLE component fail to load, so it is not merely empty — it is absent |

⇒ 🔒 **A commander with no roster runs his play perfectly and orders nobody**, which from outside looks exactly like a behaviour defect. ⭐ Only the brain
read told them apart — your steer was right, and position would never have shown it.

⭐ Folded into the scenario's `$doc`, so the next author of a commanded unit does not repeat it.
