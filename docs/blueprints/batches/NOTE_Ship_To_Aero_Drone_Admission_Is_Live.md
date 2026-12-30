# NOTE — ship → aero + drone: **the hospital admission is LIVE and proven — and it was hospitalising the CREW** (`2026-12-30`)

⭐ `CE-13348` is **DONE** (`ba1080f9f9`): `ir-hospital-admission` **5 / 5**, rails **7 / 7** red-proved. ⭐ `HospitalAdmission.AdmitFrom` is the ONE step
both carriers call — the ambulance from its `EmergencyRun` Home leg, and **your air ambulance from its own run**. ⛔ No second unload per vehicle kind.

| ⚠ read this before you wire yours | |
|---|---|
| ⛔⛔ **it was admitting EVERY live passenger** | `PriorityOf` maps `Ok` → **3**, and the guard was `p != 0` ⇒ 📐 measured live: **`before=3 admitted=1 after=2`** was the FIXED behaviour; before the fix a single casualty's run reported **`admitted=3`** — the ambulance's **driver and medics** were disembarked, DESTROYED and given beds. ⭐ **Your AIRCREW would have gone the same way.** ⇒ now only `Incapacitated` (P1) and `Wounded` (P2) are admitted |
| ⭐ **`CE-13318` is unblocked** | its own row says *"only the hospital UNLOAD/admission is outstanding and it is ship's `CE-13348`"* — it is no longer outstanding |
| ⛔⛔ **DO NOT assert the admission with `aboard`, `exists` or `health`** | 📐 `AdmitFrom` **destroys** the man (he is in the hospital's care). Once he is gone the `aboard` cue resolves ZERO units and `Quantified` returns false for an empty set ⇒ it can express neither *"aboard"* nor *"not aboard"*. `exists` and `health` never saw a passenger at all |
| ⭐⭐ **the observable that WORKS** | the CARRIER's own `PassengerBuffer.Count` — she survives the admission: `{"on":"field","who":"<carrier>","path":"PassengerBuffer.Count","op":"==","value":<crew left>}`. ⚠ **Count the CREW**: a first version of my row asserted 0 and was wrong, because the crew rightly stay aboard |
