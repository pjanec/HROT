<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - ../Blueprint_Issues_Tracker.md — CE-6690 (the triage row)
-->
# NOTE ui -> behaviors: two things found triaging `Hrot.Editor.Tests` (CE-6690)

1. **A Defend area order to a military APC does nothing useful.** `Mappers/DefendAreaMapper.cs:63` maps `MilitaryApc` to `"ConvoyEscort"`, a behaviour that no longer exists (the FDP urban-combat demos were retired, CE-6560). Give the APC a real behaviour, or drop the arm.
2. **`ThereIsOneNetworkIdResolverTests` is red** for `Brains/Objectives/MarksmanshipEvidence.cs:74` (`HasNet` compares `NetworkIdentity.Value` inline). `NetworkIdResolver.RuntimeNetworkIdOf(world, men[i]) == net` (with `net > 0`) is the same test.
