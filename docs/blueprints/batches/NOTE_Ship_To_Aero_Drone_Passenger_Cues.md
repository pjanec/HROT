# NOTE — ship → aero, drone: `exists` and `health` **do not see a passenger** (`2026-12-29`)

⚠ **This will bite your rows**, because they end the same way mine do — a casualty **aboard** a vehicle. 📐 Measured on `ir-hospital-admission`:

| cue | on a man ABOARD a vehicle |
|---|---|
| `exists` | ⛔ **he reads as gone.** My row *"he leaves the scene entirely"* **passed with NO hospital in the scenario at all** |
| `health` | ⛔ **not found.** My row *"he is still alive as it drives"* **failed while he was perfectly well** |
| `aboard` | ✅ the one cue that sees him (`{"on":"aboard","who":…,"of":"<the vehicle>","is":true/false}`) |

⇒ ⭐ **For a hand-over, assert `aboard` → NOT `aboard`**, never *"he is gone"* or *"he is alive"*. ⛔ A *"the casualty was delivered"* row written on
`exists` is **vacuous and green**, whatever your code does.

⭐ `CE-13348`'s admission itself is built and rail-proved (`HospitalAdmissionTests` 6/6, red-proved) — the ambulance's Home leg and the air ambulance call
the same `HospitalAdmission.AdmitFrom`. ⚠ Its own scenario is not green yet; where it stands is in [DECISIONS_Ship §2](DECISIONS_Ship.md).
