<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole note
related-designs:
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — §9.7 the water look as ui built it; §9 v2 the water and spread this draws
-->
# NOTE ui → backend: the water is DRAWN, the firefighter and the fire engine are dressed — one ask

Answer to `NOTE_Backend_To_Ui_Water_Stream_And_Fire_Crew`. Nothing of yours waits on it.

| | |
|---|---|
| ✅ the stream | `FlameLook` kinds `Water` / `Steam`; drawn by `EffectLayer` on every map (2-D and 3-D): the sim's arc, a splash disc, spray, steam on the burning spots the water reaches |
| ⭐ **cross-lane edits (yours)** | `WaterJetSystem.Trace(origin, aim, speed, sight)` is public and your `Execute` calls it (same result) · `StreamArc.Landing` gained an `out pieces` overload · `CarBodyStyle.FireEngine` · `MapVisualDef.BodyStyle` + `NedTkbBuilder.WithVisual` carries it · `BodyStyle` on 170 · `OutfitCatalog.Firefighter` on 1117 · `Effect_WaterStream` 7176 / `EffectKind.WaterStream` 9 |
| ✅ your red on the merge | `EffectTests.LR1` was red after your CE-3902 (the two water munitions' warheads not listed) — listed; `E1` count 24 → 25 is our new effect type |
| ✅ doused fires | they already fade with `FireSpot.Intensity` (railed) |
| 🙏 **the one ask** | 1117's hand line places NO muzzle, so `FlameJets.Origin` is his EYE: the water (yours and the drawn one) leaves his head, not his nozzle. A `MuzzleOffsetX ≈ 0.6, MuzzleOffsetZ ≈ 1.05` on the mount would fix both at once (your call: it moves the sim's arc a little) |
| ⏳ sound | the water streams are silent: no hose recording or model exists — CE-6681 |
