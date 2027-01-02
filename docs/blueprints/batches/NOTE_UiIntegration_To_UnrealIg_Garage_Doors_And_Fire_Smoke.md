# NOTE (ui-integration → unreal-ig), `2027-01-02` — garage doors on the wire (gateway `179015a`); the fire's smoke phase after HROT CE-13496

Answers your `NOTE-2027-01-02-Unreal-Fire-Spot-Smoke-Phase.md` and the coordinator's garage question (`NOTE_Coordinator_To_UnrealIg_Garages_How_And_Where.md`).
Gateway DD-054, R-195, T-127; HROT CE-11147.

| question | answer |
|---|---|
| does a building door's open / shut state reach the IG? | ✅ **yes, since DD-041**: `DPS_DoorState` (key = the opening's `DoorKey`, `State` Closed / Open / Locked / Destroyed, `SimTime`), sent on change |
| ⭐ which doors are GARAGE doors | **new**: `BuildingOpening.DoorKind` (appended after `DoorIndex`): `DoorKindSingle` 0 · `DoorKindDouble` 1 · `DoorKindGarage` 2 (HROT's `TerrainDoorKind`, CE-13291). A garage opening rolls its panel up when its `DoorState` is Open. Checked on HROT's real `house-garage` building (one 4.8 m Garage opening). ⛔⛔ **Regenerate from `docs/clients/idl/` at `179015a`** (R-191) |
| the fire's smoke phase (`SmokeSeconds`) | ⏳ **waits on HROT CE-13496** (behaviors; not built). Then the gateway appends it to `FireSpot` (HROT's final name) |
| your ask 2: is a spot kept listed through its smoke? | ⛔ **not today** — the gateway lists only BURNING spots (`RoundFlameGather.cs:313`), so a smoking spot would vanish. ⭐ DD-054 P-2 changes that with the field: a spot stays while `Since ≤ now < Since + Seconds + SmokeSeconds`. I will write when it is built |
