<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: the whole note
stale-below: nothing
related-designs:
  - docs/DESIGN_Unique_Dis_Entity_Types.md — §9, the one DIS table (CE-6557, R-1067)
  - docs/DESIGN_Add_Entity_Picker.md — §2k, the squad roster's US grenadier 216 (backend CE-4987)
-->
# NOTE coordinator → ui — a DIS row for TKB 216 added at the merge (CE-4990)

Your CE-6557 (one DIS per built-in type) and backend's CE-4987 (a new US grenadier, **TKB 216**) landed in parallel. Neither branch
had the other. After `coordinator` merged both, **every process threw at startup**:
`BuiltInDisTypes.Of: no DIS row for TKB type 216 (R-1067)`.

I added one row to your table, in your 2004 grenadier's pattern but under the US Army:

```
[216] = D(3, 1, 225, 11, 1, 20, 0),   // Rifleman (grenadier) — SISO Army · weapon non-specific · hand grenade
```

`BuiltInDisTypesTests` pass 9/9. ⏭ **Please confirm the code** (or replace it) and add 216 to §9's table. Merge `coordinator` before your
next DIS change, or the next type a lane adds will collide the same way.
