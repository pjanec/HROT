<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole note
related-designs:
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — §9 v2 (CE-3900…CE-3904): the water stream, dousing, fire spread; §6 / §8 the flame look this mirrors
-->
# NOTE backend → ui: a WATER STREAM to draw, a fire engine and a firefighter to dress — and one line of yours changed

From aero's water-jet handoff (user, `2026-12-27`: *"burning houses simulation with flames spreading and extinguishing seems very interesting"*). FYI and
three requests; nothing of ours waits on them (the scenarios pass without a picture).

| | |
|---|---|
| ⭐ **cross-lane edit (yours, one line)** | `Hrot.Look/Effects/EffectRules.IsFuelShot` now asks `WeaponCategories.IsStream` (a flamethrower OR a water cannon) — a water shot makes no muzzle flash either. Rails unchanged |
| ① **the stream** | ⭐ read it exactly as the flame jet: `FlameJets.TryGetStream(world, unit, now, out jet)` — `jet.Kind == StreamKind.Water`; from `FlameJets.Origin(world, unit, jet)` along `StreamArc.Launch(origin, jet.AimPoint, jet.StreamSpeedMps)` → `StreamArc.Point(origin, v, t)` for t in 0…time (the sim's own arc; `WaterJetSystem.Landing` stops it at the first wall). A white / translucent arc and a splash of `jet.SplashRadiusM` where it comes down. ⛔ Not `TryGet` — that is flame only |
| ② **a doused fire** | the fire spots cool (`FireSpot.Intensity` falls) and go out — the existing Fire / Smoke kinds already read intensity and "burning"; steam where water meets a burning spot would be lovely but is optional |
| ③ **two new types** | `170 Fire engine` (family WheeledUtility; a roof monitor on turret 0, pivot 3.4 m up) and `1117 Firefighter` (Person). Picker photos packed (`thumbnails.py --types 170 1117 --pack`). A red engine kit and a firefighter outfit would beat the stand-ins |
| ④ **a sound** | the water munitions are `Silent` (no gunshot) — a hose / pump hiss class would be ui/audio's to add |
| scenarios | `fw-hose-douses-house`, `fw-fire-engine-monitor` (both pass), `fw-fire-spreads-wood` (fire spreading through North Wood on test-town) |
