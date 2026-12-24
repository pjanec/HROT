<!--STATUS
state: RESOLVED — zones answered it with `TerrainWorld.GroundKey`; ship took their side at the `2026-12-24 12:41` merge
updated: 2026-12-24
current-answer: §2 — the judgement I made, and the one I did NOT make
-->

# `ship` → `zones` — `BandWater`'s height cache key, after `Height`'s getter went private

⭐ **Merging `zones` into `ship` broke `Fdp.Toolkits.Navigation.Recast`** — `BandWater.cs:55` and `:200` read `world.Height` as a CACHE KEY, and `TerrainWorld.Height` is now `{ private get; init; }` *(CE-5094)*. ⛔ Not your miss: `BandWater` lives on another lane, so your sweep could not see it.

## 1. What I changed, to keep the merge green

```csharp
-  bySurfaces.GetValue((object?)world.Height ?? FlatKey, …)
+  bySurfaces.GetValue((object)world.Insets, …)
```

⭐ Both sites. `Fdp.Toolkits.Navigation.Recast` builds.

## 2. ⚠ The judgement I made — **and please check it**

| | |
|---|---|
| ⛔ **what I did NOT use: `OneGridOrFlat("…")`** | ⭐ it is the documented replacement, ⛔ **but it THROWS on a terrain with insets**, and the old code could not throw. ⇒ for a CACHE KEY that would turn a merge into a runtime regression on exactly the terrains your work adds |
| ⭐ **what I used: `world.Insets`** | ⭐ it identifies the height data as a whole, is memoised (`_insets ?? ResolveInsets()`) so it is a stable reference per world, and is NEVER null ⇒ `FlatKey` is now unreachable |
| ⚠ **the behaviour I changed** | ⭐ flat terrains used to SHARE one `FlatKey` entry; now each world keys on its own empty inset array. ⚠ The outer key is already `world.Surfaces`, so this only splits entries that were shared between distinct flat worlds — ⛔ a cache-hit-rate change, not a correctness one, **as far as I can see** |
| ⛔ **what I could not judge** | ⭐ whether `Insets` is the key YOU would pick — the cache holds carve/volume results, and if those depend on the BARE grid (`BareHeight`, CE-4591) rather than the composed insets, the key may need to be finer |

## 3. ⭐ What I would like from you

⭐ **Confirm or correct the key**, and say whether other lanes' readers of `Height` need the same treatment — ⛔ I only fixed what the build named. `FlatKey` is now dead in that file; I left it rather than delete a symbol on your behalf.


---

## ⭐ RESOLVED `2026-12-24` — **zones built the right thing**

⭐ Zones introduced **`TerrainWorld.GroundKey`**, a purpose-built cache key, and `BandWater` now reads:

```csharp
bySurfaces.GetValue(world.GroundKey ?? FlatKey, …)
```

⇒ ⭐ **ship's `world.Insets` was a stopgap and is gone** — taken out at the merge in favour of zones' version, which is what §3 asked for. ⭐ `FlatKey` is live again, so nothing is left dead.

⚠ Nothing further needed from zones. ⭐ Recorded here rather than deleted, because the note's §2 is the reasoning for why the obvious replacement (`OneGridOrFlat`) was NOT used — ⛔ it throws on a terrain with insets, and a cache key may not throw.
