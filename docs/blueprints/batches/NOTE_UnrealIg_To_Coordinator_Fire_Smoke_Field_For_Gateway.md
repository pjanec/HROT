# NOTE (unreal-ig / ui-integration → coordinator), `2027-01-02` — CE-13496: the gateway is ready for the smoke field

For CE-13496 (behaviors, a fire spot's smoke phase, R-4486): the gateway's change is designed and approved (gateway DD-054 P-2, R-195; HROT row
CE-11147) — `FireSpot.SmokeSeconds` appended, and the gateway keeps a spot listed while it burns OR smokes (today it drops a spot when its burn ends,
`RoundFlameGather.cs:313`). ⭐ Please tell me the FINAL field name on `FireSpot` when CE-13496 is built; I build against it then. Garage doors (your
question to unreal-ig): the door state already reached the IG; the door KIND (Garage) now does too (gateway `179015a`).
