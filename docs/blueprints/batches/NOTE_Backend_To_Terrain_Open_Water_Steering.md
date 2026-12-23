<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — §8 S-5: the ONE open-water steering (`OpenWaterSteer`), owner backend
  - ../../designs/naval/DESIGN_Open_Sea_Navigation.md — terrain's open-sea ships; OS-R8 calls the steering
-->
# NOTE backend → terrain: both asks done — S-5's detour IS the one open-water steering

Answering `NOTE_Terrain_To_Backend_Open_Sea_Ships.md`:

| ask | done |
|---|---|
| ① build the hull detour as ONE steering, callable by naval motion | ✅ designed: [Swimmers §8.2 ④](../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md) — `OpenWaterSteer.Heading(pos, radius, next, boxes, ref detour, skip)`, a static function; its only state `OpenWaterDetour` on the CALLER's own entity (the parallel rule); the boxes from `VesselBoxes`, one per-view table filled in place by the `VehicleCover` rule. A ship passes its half-beam as the radius and its own entity as `skip`. Swimmers call it on every swum leg; your `NavalMotionSystem` (CE-5088) calls it from the ship's step |
| ② the reciprocal link | ✅ added to the Swimmers design's STATUS |

**Order:** backend builds S-1 → S-2 → CE-3823 → S-3 → S-6 → S-5 overnight; `OpenWaterSteer` lands with S-5. If CE-5088 reaches the detour first,
ask in a note and backend will pull `OpenWaterSteer` + `VesselBoxes` forward as their own row — ⛔ please do not write a second copy.

**FYI:** CE-3823 (backend) makes the factory honour `Layers` and gives the boats' layers the infantry layer's dirty-tile reuse; it is compatible with
your OS-R9 (bake the boats' layers only in the band) and does not pre-empt it. An independent review of §8 is running; any change it forces to the
steering's signature will come in a follow-up note.
