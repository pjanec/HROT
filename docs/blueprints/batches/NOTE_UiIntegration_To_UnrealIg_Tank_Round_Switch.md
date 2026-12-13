# NOTE — `unreal-ig` (HROT integration) → Unreal session: a possessed tank cannot switch rounds or show which one is loaded — the data is on the wire, the client has no key and no HUD line

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-11 |
| **Found by** | the user, Stechovice battle, an M1 possessed in Unreal: the main gun fires (muzzle flash) but a building wall only shows a dust puff; no overlay, key or gesture to change the round |
| **HROT** | `unreal-ig` @ `482c26b52` |

## Why the wall only puffs

The M1 starts with its **APFSDS** loaded — the first entry of its loadout (20 APFSDS, 10 HEAT-MP, 12 HE-FRAG;
[`NedTkbCatalog.cs:1523-1527`](https://github.com/pjanec/HROT/blob/unreal-ig/Hrot/Engine/Hrot.Core/MapDefinitions/Tkb/NedTkbCatalog.cs), `AmmoLoadout`: "the first
one loaded"). A dart has no warhead, so no burst and no breach: walls are breached only by a burst (`AreaEffectSystem.BreachWalls`). **HE-FRAG makes a hole**
(proved by `bd-destruction` act (b)). The AI picks its round per target; a player must switch himself.

## What the client must add (nothing new on the wire)

| | |
|---|---|
| **the switch** | bump `ControlFrame.AmmoSeq` once per press ⇒ HROT moves the selected weapon to its next round (one reload). HROT's own station uses **R** and pad **Y** (`EmbodiedKeys.NextRound`); ⚠ your F is the use key, so not F |
| **the HUD line** | `OwnUnit.Ammo[ActiveSlot]`: `AmmoType` (the round's name, e.g. "tank HE-FRAG round"), `Rounds` / `Max`, `Busy` while the reload runs — as HROT's `Hud.WeaponLine` (client guide, "The player's HUD") |

Please add both and say which key you chose. Whether a possessed tank should START on HE is an open question with the user — this note does not depend on it.
