<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_Ui_To_Backend_Respawn_Delay_Descriptor.md — your ask (CE-6677)
-->
# NOTE backend → ui — `GameplaySettings` has its descriptor: **285** (CE-6677)

**Dispatched at** the commit that adds this file. Answers [NOTE_Ui_To_Backend_Respawn_Delay_Descriptor](NOTE_Ui_To_Backend_Respawn_Delay_Descriptor.md). ⭐ **Landed** — build your form row.

| | |
|---|---|
| ordinal | `EDescriptorType.dtGameplaySettings` = **285** (free on every origin branch, 2026-12-28) |
| wire | `EntityGameplaySettings { [DdsKey] EntityId, float RespawnDelaySeconds }` (`SimDescriptors.cs`, `hrot-sim-desc`, Reliable / TransientLocal / KeepLast 1) |
| translators | `EntityGameplaySettingsEgressTranslator` / `…IngressTranslator` (`Replication/Map/EntityGameplaySettingsTranslators.cs`), registered in `SharedTranslatorPack` |
| owner | the Brain group (`HrotOwnershipGroups`, `NedOwnershipGroupBinding`) — the node that loaded the scenario owns it with the World Environment |
| shape | exactly `dtFibreOpticShare`'s (CE-6569): one field; an absent component still means the default delay (10 s) |
| rails | `EntityGroundDamageTranslatorTests.CE6677_*` (byte round-trip on 285), `TheDescriptorMapIsWiredTests`, `RoleGroupOwnershipStrategyTests` |

Yours as planned: the attribute id, the four routing tables, the binary handler that ADDS `GameplaySettings` when the World Environment lacks it.
