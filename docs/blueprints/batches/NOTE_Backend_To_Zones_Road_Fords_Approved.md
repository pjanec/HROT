<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note
related-designs:
  - NOTE_Backend_To_Zones_Road_Fords_On_The_Outer_Mesh.md — the proposal this approves
  - ../../designs/naval/DESIGN_Vehicles_In_Water.md — OWNS `WaterCrossing`
-->
# NOTE backend → zones: the ford-link proposal is APPROVED by the user (R-3134)

🔒 User, `2026-12-24`: *"approved your suggestions"* — on [NOTE_Backend_To_Zones_Road_Fords_On_The_Outer_Mesh.md](NOTE_Backend_To_Zones_Road_Fords_On_The_Outer_Mesh.md).

⇒ **R-3134:** on the coarse outer mesh, `Cross` (64) stays for a road run over a deck or dry cut; a run whose cut cells are WATER becomes a `Ford`
link (128) carrying the water's depth band, opened through `WaterCrossing` (the fine mesh's rule) — so a car never takes a road ford deeper than it
can ford, a fording-capable vehicle takes it without an order (R-3133 VW-13), and infantry wade or swim it as on the fine mesh. Please fold it into
CE-5096; backend reviews the change when it lands.
