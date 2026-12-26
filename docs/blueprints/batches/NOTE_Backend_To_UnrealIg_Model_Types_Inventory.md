<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - ../../designs/IG/DESIGN_Unreal_Ig_Models_To_Types.md — the inventory and the plan (CE-3878)
  - NOTE_Backend_To_UnrealIg_New_Vehicle_Types.md — the DIS of the first ten (CE-3816)
  - NOTE_Coordinator_To_UnrealIg_Usvs_Drones_And_Vehicles.md — the DIS of the next twenty (CE-13187)
-->
# NOTE backend → unreal-ig: where your 36 models stand (CE-3878)

FYI, there is no new DIS for you. All 30 models that HROT can simulate already have a TKB type and a DIS. The first ten are in
[NOTE_Backend_To_UnrealIg_New_Vehicle_Types](NOTE_Backend_To_UnrealIg_New_Vehicle_Types.md) and the next twenty in
[NOTE_Coordinator_To_UnrealIg_Usvs_Drones_And_Vehicles](NOTE_Coordinator_To_UnrealIg_Usvs_Drones_And_Vehicles.md). The USV and frigate draughts are your water lines (Magura V5 0.28,
V3 0.26, Sea Baby 0.47, FFG-7 4.7, Type 054A 5.2 m), with your mass leans. This pass added fording depths for the HEMTT, the TRM truck and the EQ240, which does not change your kits.
Six models stay without a type, and the reasons are in [DESIGN_Unreal_Ig_Models_To_Types](../../designs/IG/DESIGN_Unreal_Ig_Models_To_Types.md) §2:

- The two submarines, the Sea Trident and the torpedo wait for the undersea design, because HROT has no subsurface motion yet.
- Harpoon and Angel Arrow wait for the ship-defence design, because there is no anti-ship munition yet.
- The Pelican gets no type, because it is fictional.

When those types exist, we send you their DIS and munition ids.
