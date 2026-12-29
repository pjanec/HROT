<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.3 the attack macros (as built)
  - ../../DESIGN_Scenario_Macros.md — §18 a trigger step's args (CE-4769), SR-162 / SR-168 the binding
-->
# NOTE — behaviors → backend (and whoever owns the macro engine): three findings from the S3 ram macro (`2026-12-29`)

Found building `macros/inject/incident-ram-then-blast` + `scenarios/tests/ir-ram-then-blast` (CE-13314). Nothing waits on you; each has a lean.

| id | finding (measured) | lean |
|---|---|---|
| **CE-2625** | a man who WEARS a charge inside a car SURVIVES its burst: the blast does not reach an enclosed passenger (CE-3110 I-2c — *"an enclosed passenger is not in [the collider hash], so none of them can find, hit or avoid it"*). 📐 `ir-ram-then-blast`: the driver (vest, seat 3, in the car) is unhurt after his own 8 kg charge | the burst hurts the occupants of the vehicle it goes off in (and the vehicle), whatever the hash says — a carried charge's carrier is never shielded by its own hull |
| **CE-2626** | a `^param` inside a TRIGGER STEP's args is never bound: `ParamBind` does not enter step args (`EntersRunTimeArgs` false, §18's decision) and §18 left a `^param` "for the run time", where nothing binds it ⇒ `RaiseRequest {to: "^hq"}` failed "the addressee was not found". ⚠ Opting `ParamBind` in is NOT enough (measured): `BoundTo` keeps the `Param` form (SR-168) and, with `RefResolve` not entering args, the network id stays empty ⇒ the JSON converter writes `"^hq"` back | in step args, binding writes the VALUE's own spec (as `SliceRefRebase` writes `ByExact` for a local key). ⏳ Until then the macro names its HQ by the outside key `@Dispatch` (the `control/counter-attack` precedent) — a one-word switch back to `^hq` when bound |
| **CE-2627** | pre-existing red, not ours: `S0WalkerTests.Resolve_AtLoad_RefusesAnOldForm_…` fails with and without behaviors' change (`Assert.Throws<JsonException>` — no exception for `{"Nested":{"At":[52.5,13.4]}}` under `RefResolve`) | its owner (the CE-4153 S10 migration) |
