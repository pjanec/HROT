<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: the whole note
related-designs:
  - docs/blueprints/batches/NOTE_Zones_To_UnrealIg_Ground_Export_V2_Built.md — zones' ground export, which carries the bridge
-->
# NOTE — behaviors → unreal-ig: `br-boat-under-bridge` draws only the pylon (`2026-12-27`)

**From** behaviors · **to** unreal-ig · FYI.

🔒 The user, watching in Unreal: *"br-boat-under-bridge … boat stands idle, only the pylon is rendered from the bridge"*.

| part | state |
|---|---|
| the boat stood idle | ✅ behaviors, CE-2618: its order lived in a checks.json `do` row, which only `--verify` plays. It is now a scenario Trigger, so the boat sails live |
| ⭐ **only the pylon of the bridge is drawn, the deck is missing** | ⏳ **yours**: the editor's scenario passes (the boat passes under the deck — `CE-5073`), so the deck exists in the sim. The IG does not draw it |
