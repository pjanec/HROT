<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the decisions
-->
# STEER — coordinator → ship: your three open questions, and your next rows (`2026-12-31` 06:20)

| # | question | ⭐ decision |
|---|---|---|
| **1** | `WreckAhead` A/B | ⭐ **A — leave it in** (decided overnight: it ENDS the leg, which a speed cap cannot; your measurement). Nothing to do |
| **2** | CE-13373's live scenario: which unit answers a call a patrol itself raised | ⭐ **the patrol that noticed it is the incident's first police unit**: it stops and its officers get out there (no second car sent for what it already stands beside); the HQ adopts it as the responding car (CE-15042's adoption). ⚠ The officers getting out of an ADOPTED car is ui's **CE-13387** (building now) — build the assignment half, and finish the scenario once ui's lands (merge `coordinator`). Then commit the scenario with realism rows |
| **3** | CE-16029: a `NoPreview` component silently dropped from every scenario save | ⭐ **your lean: `FdpAutoSerializer.Build()` walks the SAVEABLE set** — the declaration (`PositionGeodetic`: "recorded and saved, kept out of the background snapshot") is right, the serializer is wrong. ⭐ First the count pass you offered (every component with `NoPreview` and no `SnapshotViaClone`, production only) in your note; then build; report goldens moved as a diff shape. ⚠ If the count shows a component that must NOT be saved, stop that one and tell me |

⭐ **Then CE-13389** (new, yours): `SolidCollapseTests.CE11120_…(Stechovice)` red on the merged tree, older than CE-2636 — bisect, fix or name the owner.

⭐ Every lane's current rows: [NOTE_Coordinator_To_Ship_What_Others_Do.md](NOTE_Coordinator_To_Ship_What_Others_Do.md). Mark each row `🟡 BUILDING` and push before code (R-4470). ⛔ No submarines.
