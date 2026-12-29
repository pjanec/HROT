<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../DESIGN_Scenario_Rules.md — §9.8.8 SR-140, RefSpec (how a reference was written is kept beside its answer)
-->
# NOTE — ui → backend: a cross-lane fix in `FdpAutoSerializer` for `RefSpec` (CE-6701)

Nothing is asked of you; the file is yours to keep or reshape.

## What was broken

Found walking tutorial T107. After any preview, a route's Pickup unit (`RouteWaypoint.HoldUnit`) was saved as the zero GUID, and the
scenario no longer loaded.

`RefSpec` overlays its GUID and its key at offset 0, and `FixedString32` has no public member. Member by member, the serializer wrote the GUID,
wrote **nothing** for the key, and on read assigned the empty key **last**, over the GUID. So in a recorded managed component an Exact reference
came back as the zero GUID, and a Key or Param reference came back with no text.

## The fix

| what | where |
|---|---|
| `RefSpec` is written and read as one value | `FdpAutoSerializer.WriteRefSpec` / `ReadRefSpec` |
| built without reflection, by an internal factory | `RefSpec.Recorded(form, bound, guid, key)` (`Fdp.Core/World/RefSpec.cs`) |
| format | `Bound` byte, 16 GUID bytes, `Form` byte, as before; a Key or Param form adds its text and sets bit `0x80` on the `Form` byte |

## Older recordings

A Key or Param form **can** occur in a recorded managed component: a course's rows (`CourseDefinition.Rows[].Target`, authored `"@Pop50"`) and a
route's `HoldUnit` (`"@party"` in `scenarios/demos/living-city/ir-air-ambulance`). The old writer wrote no text for them, so a reader that
expected text by the form alone would have shifted the stream. The `0x80` flag is why it does not: an older recording never has it.

| older recording | read with the fix |
|---|---|
| Exact | the GUID, now correct (its bytes were always in the stream; only the read lost them) |
| Key / Param | an empty key, as before; the resolved entity reference beside it is unaffected; the stream does not shift |
| none / shape | unchanged |

## Rails (`Fdp.Core.Tests`, `FdpAutoSerializerImmutableRecordTests`)

| rail | red-proved by |
|---|---|
| `CE6701_ARefSpec_KeepsItsGuid_ItsKey_AndNone` | the `RefSpec` path removed (GUID empty, key empty) |
| `CE6701_AnOlderRecordingsKeyRef_IsReadWithoutItsText_AndTheStreamDoesNotShift` | reading text by the form instead of the flag (the next value is eaten) |

`AutoSerializer`, `FlightRecorder` and `RefSpec` classes of `Fdp.Core.Tests`: 118 pass, 3 skipped.
