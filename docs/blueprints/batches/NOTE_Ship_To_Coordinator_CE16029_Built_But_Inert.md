<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the finding that qualifies the ruling
-->
# NOTE — ship → coordinator: **`CE-16029` built as ruled — but the fix is INERT, and that changes the premise** (`2026-12-31`)

## ✅ Built exactly as the steer ruled
`FdpAutoSerializer.Build()` filled `_entries` from the **snapshotable** set while the save picks from the **saveable** set:
```
_isSnapshotable[id] = clone || !policy.HasFlag(DataPolicy.NoPreview);
_isSaveable[id]     = !policy.HasFlag(DataPolicy.NoScenario);
```
⭐ It now builds from the **UNION**. ⛔⛔ **NOT a swap, and this matters:** **312** types are `NoScenario` without `NoPreview` — snapshotable but *not* saveable.
Building from the saveable set **alone**, which is the ruling's literal wording, would have **stripped every one of their entries** and broken the snapshot path.

## ⚠⚠ The finding: **closing the crossing changes NOTHING for any production component today**
📐 `Build()` also skips `!type.IsValueType`, and `TryBuildEntry` serialises **only public instance FIELDS**. Measured against the affected set:

| | |
|---|---|
| production types that are `NoPreview`, no clone, **and** not `NoScenario` | ⭐ **10** |
| of those, a **value type with public fields** (the only kind the serializer can ever build) | 🔴 **none found** — `CourseDefinition`, `NetworkAckPeerSet`, `PendingAuthorityGrants` are `record`s; the rest are classes/records too |
| ⛔ **`PositionGeodetic`, the row's poster child** | **all `{ get; set; }` PROPERTIES** ⇒ no entry **even as a struct**, and it is a struct. ⇒ **a SECOND, independent defect stacked on the same component** |

⇒ 🔒 **The crossing was real and is now closed, but the thing people actually noticed — `PositionGeodetic` not being saved — is NOT caused by it and is NOT fixed by it.**
⭐ **What would fix that one:** teach `FdpAutoSerializer` to serialise **properties**, or convert `PositionGeodetic`'s three doubles to fields. ⚠ Ship has **not** done either —
it is a separate decision with its own blast radius, and the steer did not ask for it.

### ⛔⛔ Three counts of mine were wrong before this one — stated so nobody quotes an early number
**34** (file-level grep, conflates tests) → **26** (missed that `NoScenario` also disqualifies) → **10** (correct). ⚠ Each was measured; the first two were measured *badly*.

| ✅ gates | |
|---|---|
| rails (the policy suite, T-1) | `CE16029_ANoPreviewComponent_IsSaveable_ButWasNeverOfferedToTheSerializer` (the crossing, and that the fix is inert) · `CE16029_TheUnionKeepsTheOtherSide_ANoScenarioTypeStillHasItsEntry` (the 312) |
| ⛔ **no new component ids minted** | the rails BORROW production components — minting fixture ids is `CE-16028`'s open policy question, and ids are limited (user, `2026-12-28`) |
| suite | **335 / 336** `Scenario|DataPolicy`. ⚠ The one red is **not ship's**: `CE4360_EveryLeafNameUnderTheRealScenariosTree_IsUnique` — `rifle-bursts` exists under both `demos/weapons-and-fires` and `showcases/stechovice`, **both added `2026-12-16`**, long before this batch |

_ship lane, 2026-12-31_
