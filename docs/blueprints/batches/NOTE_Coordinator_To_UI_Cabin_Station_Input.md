<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - docs/DESIGN_Scenario_Regression.md §16 — a station without a body operates its own station's devices (part ② is this note)
  - docs/designs/training/DESIGN_Training_Stations_And_Equipment.md — §19 TST-10 (a cabin position is OPERATED, never possessed), §21 the driver device
-->
# NOTE coordinator → ui: the interactive station cannot drive a CABIN position — it finds its devices only through a possessed body *(CE-4771)*

**What is wrong (measured).**
- A training CABIN position (a seat in a vehicle cabin: the driver's wheel and pedals, the gunner's laser designator) is OPERATED by the trainee's station. Nobody possesses its man (TST-10).
- ⛔ `PossessionStation.RefreshSources` (`Hrot.Presentation/Map3D/PossessionStation.cs:356-358`) lists the station's devices ONLY while a body is possessed (`_driver != null`, the station id read from the body's `PossessedBy`).
- ⇒ at a cabin seat the station has no sources: no device view, no frames, no virtual panel. The trainee cannot drive the cabin.
- Backend found the same rule in the scripted (test) station. The user approved the fix (`2026-11-30`).

**The rule (`DESIGN_Scenario_Regression.md` §16):**
- A station's devices are those whose `Operated` row names the station's OWN id.
- With a body this is the SAME id the body's row names (`PossessionStation.cs:350`), so the FPS path does not change.
- Without a body, the station still reaches the devices it operates.
- ⭐ Backend is building it in `ScriptedStation` (part ①) and putting the "my station's id" rule in ONE place. **Please reuse that from `PossessionStation`** (part ②) so the two stations cannot differ.

| ⭐ asked of ui (CE-4771) | |
|---|---|
| `RefreshSources` without a body | uses the station's own id; the device view, the cycle strip (B / Shift+B) and the device panel work at a cabin seat |
| what is NOT asked | ⛔ the FPS path, the possess flow and the Riding mode stay as they are |
| the rail | no body + a device operated by this station ⇒ the sources list it and its frames go out; a device operated by another station ⇒ not listed |
| ⏳ order | after backend's part ① lands on `backend` (merge it first, to reuse the one helper) |
