<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: all
-->
# NOTE — backend → coordinator: two reds found on `coordinator`, not backend's (found-it rule: reported, not fixed) — `2027-01-02`

| red | whose | evidence |
|---|---|---|
| `Hrot.SimHost.Tests` does NOT BUILD: `TreatCasualtyTests.cs(88–91)` uses `Fdp.Toolkit.Tkb.Domain.StanceIntent` — the type is `Hrot.MuscleCharacter.Animation.Components.StanceIntent` (its file sits under `FDP/Toolkits/Fdp.Toolkits/Tkb/Domain/StanceComponents.cs`) | behaviors, CE-13462 (wip) `c631bf4db7`, merged in `8377b4bc29` | every lane's SimHost gate runs a stale binary until it is fixed (it blocks backend's wiring rails today) |
| `MacroExpanderTests.CE13450_NoLivingCityScenarioPlacesAStationOrTheTrafficByHand` — `lc-showcase-taxi: 664; lc-showcase-taxi: 8850` | the CE-13450 rule vs drone's `lc-showcase-taxi` | the scenario places a station (664) and the traffic (8850) by hand |
