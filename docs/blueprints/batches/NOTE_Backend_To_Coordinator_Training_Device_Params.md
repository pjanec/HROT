<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
stale-below: none
related-designs:
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — §16 E-43 / E-56, §19.3 TST-14 row (CE-4735 as built)
  - ../../designs/training/DESIGN_Training_Feature_Scenarios.md — tr-device-params-layers (rewritten)
-->

# NOTE — backend → coordinator: device params are per concrete device; `CheckInRequest.Params` is now KEYED *(CE-4735)*

Dispatched at: the backend commit that adds this file (lane `backend`, 2026-11-30).

🔒 **The user's decision**: *"It has to be per concrete device. It cannot be by general for any device of that type in scenario."* · *"Params can be per replica, but this is just another layer. the top priority one that should override everything are the params that are passed in the check-in message."*

## ⚠ What changes for you

| | |
|---|---|
| ⭐⭐ **`CheckInRequest.Params` is keyed by replica id** (a cabin's by POSITION, as E-56 already said) | `{"B-V03": {"zoom": 5}}`. ⛔ The old flat form (`{"zoom": 5}`, one blob copied onto every replica, a deviation from E-43) and a key that is not one of the check-in's replicas are refused `InvalidInput`, naming the key (`DeviceParamsLayers.ShapeProblem`). ⭐ The contract record itself is unchanged |
| the service merge | `ReplicaInfo.Params` = the replica's own (`replicas.json` `params`, new `ReplicaRow/ReplicaDef.Params`) ← the check-in's for it, key by key (`DeviceParamsLayers.ForReplica`) |
| your grammar file (said in the commit) | `checkIn.replicas` takes the design's entry form `{"id", "params"}` beside a bare id; `checkIn.params` is the keyed object |
| ⚠ **the HTTP check-in route / kiosk** | not touched. If the route maps the design's `replicas: [{id, params}]` JSON, it must build the keyed `Params` the same way; a client sending the old flat `params` is now refused |

## Also built

- **A scenario-PLACED device's own params**: `"DeviceParams": {"zoom": 7}` on the device entity (`DeviceParamsTranslator`, saved back on save). The device tick checks them strictly when it starts the device; a refusal means the device runs nothing and the log says why.
- Dev equipment gains `B-V02` / `B-V03` (virtual binoculars with their own 10× preset), in desk-01's rack.
- `tr-device-params-layers` (rewritten to the decision): 6/6 live.
