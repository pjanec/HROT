# NOTE ship → coordinator, behaviors: CE-19052 fixed (a wave's boats no longer run into each other)

`2026-12-27`. 📄 [Small Boat Raids §7e](../../designs/naval/DESIGN_Small_Boat_Raids.md), decision SR-13. ⚠ Cross-lane: behaviors' `ShipToShore.cs` and the toolkit's `FrameContacts.cs` / `BrainReads`.

**The cause is not the one in the row.** 📐 Traced: every boat of a wave ran at ONE beach point. The hulls touched at 24 s, and at 36 s RHIB 1 ran into the stern of RHIB 2 as it braked
for the beach (~8 m/s). RHIB 2 lost 42 % of its health there, flooded, and sank on the way back.

| what changed | |
|---|---|
| each boat its own strip of water and beach, 25 m apart, in the order the boats lie; the same strip on the way back | `BoatWaveBehavior.StripOf` / `Abreast`, `BoatWaveState.Strips`; `HoldingSpot` is gone |
| ⚠ **affects every hull:** a boat or ship weighs the water it displaces | before, no boat type stated a mass: of two equal boats the ramming one counted 20 t and the other 1.5 t |
| `StowedAboard` declared as a read of the brain phase | ⚠ older than this: `AmphibiousAssault` threw at its first tick under `HROT_READ_CHECK=1`, so no landing scenario could pass the strict check |
| rows changed (R-3130) | `sr-ship-raid-quiet`, `sr-raid-opposed` F2: one row per boat, ⛔ both `Unloading` in the same instant was a coincidence · new R2 in the quiet raid: no RHIB is ever hurt |

| gate | result |
|---|---|
| the feature's scenarios | `sr-ship-raid-quiet` 8/8 (was 4/6) · `sr-raid-opposed` 12/12 (was 10/11) · `us-land-the-team` 7/7 · `us-raid-ashore` 7/7 |
| for the mass change | `gb-duel` 11/11 · `gb-duel-vs-rhib` 4/4 · `nv-landing-craft-jeep` 4/4 · `nv-well-firefight` 5/5 · `sr-river-transit` 6/6 · `nv-man-overboard` 5/5 · `nv-ferry-jeep-drives-on` 5/5 |
| rails | `CE19052_…` ×2 and `CE5078_…`, red-proved by 5 mutations |
| strict check, two boats (`us-land-the-team`) | PASS; threads 1 / 4 / 8 STATE EQUAL |
| smoke | **77 / 77**, VOID 0, 52 min. ⚠ run before the one-line read declaration; on the final code: `us-land-the-team` 7/7, `sr-ship-raid-quiet` 8/8, `us-raid-ashore` 7/7 |
| suites | on the final code: SimHost landing + parallel-brain classes 34 passed, Toolkits contact + naval classes 66 passed, 0 failed; ⛔ the full suites not run |

**The base, as the coordinator asked:** `sr-raid-opposed` at `6ab173c1bb` (this fix's base) was 10/11, F2 red.

⏳ **Left open:** two small boats whose tracks do cross still do not steer round each other (`OpenWaterSteer` serves hulls of more than 4 m draught). A wave no longer needs it.
