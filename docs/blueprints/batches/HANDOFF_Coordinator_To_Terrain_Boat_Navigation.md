<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/naval/DESIGN_Small_Boat_Raids.md — SR-5 / SR-6 (paths on connected water, draught classes), §9 the work
  - docs/designs/naval/DESIGN_Water_And_Boats.md — §3a / §3b your water bed, depth and the coast terrain; §9b the as-built NavalMotionModel you extend; NV-9 beaching; §10.9 B3
  - HANDOFF_Coordinator_To_Behaviors_Small_Boat_Raids.md — the behaviours that use your paths (raids, gunboats, the landing)
-->
# HANDOFF coordinator → terrain — boats that find their way: the navigation mesh for boats and ships, and their movement sea ↔ river ↔ lake

**Dispatched at `11ccd8fa50` + the commit that adds this file** (coordinator). Your scope is FROZEN at that sha; later documents are FYI. A later document
that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"i will need the motion navigation for ships if not yet existing (sea, rivers, lakes, all those connectable)"* · *"tell the
terrain to handle the navigation mesh for ships and the ship movement sea-river-lake (backend lane is busy with other stuff now, terrain lane can do it
all) including testing scenarios for those."*

**Where it stands (measured):** you baked the `Naval` layer (CE-13092, `RecastNavmeshFactory.cs:221-224`, one 1 m draught class). Backend's
`NavalMotionModel` (Water_And_Boats §9b) floats and moves a boat but **steers straight at its point** — out of depth it stops Aground. Nothing plans a
boat's route yet. ⭐ The motion model is backend's code; you own it for this work (a cross-lane edit — say so in the commits).

⭐ **TESTS FIRST** — item 1 before any code; the scenarios stay red until the items land. An item is DONE when its rows pass
(`scripts/scenario-regression.sh <name>`); realism rows strict.

| # | item | done when |
|---|---|---|
| **1** | **CE-13126 — the navigation scenarios** (`scenarios/demos/naval/nav-*`): `nav-sea-to-lake`, `nav-river-bends`, `nav-ship-too-deep`, `nav-around-island`, `nav-unreachable`, `nav-beach` — on `coast`, and `nav-sea-to-lake` also on a real imported terrain with a river and a lake (add water to `coast` if a case is missing). Uses the existing boat types (speedboat, Swift, LCM); the ship case waits for backend's ship type (CE-13116) — use the deepest boat with a raised draught meanwhile | committed, red for the right reason |
| **2** | **CE-13127 — the water network is ONE**: measure that the layer joins sea ↔ river mouth ↔ river ↔ lake; fix the gaps (narrow rivers vs the bake's cells, bridges and weirs over water, streams between lakes) | a rail: a path sea → river → lake on both terrains |
| **3** | **CE-13128 — draught classes**: a deep (4 m) class beside the 1 m one; a boat plans on the class its `Gen.Hull` draught needs | rail; `nav-ship-too-deep` |
| **4** | **CE-13129 — a boat plans its move**: a Surface-domain move order queries a path on its class (the ground vehicles' path route); no path ⇒ the order fails blocked and is reported | `nav-unreachable`, `nav-around-island` |
| **5** | **CE-13130 — `NavalMotionModel` follows the path**: corner to corner within the rudder's turn, slower in tight bends, a bank margin of half the beam; no allocation in a steady frame | `nav-sea-to-lake`, `nav-river-bends` |
| **6** | **CE-13107 — beaching**: ordered to beach, the last ~30 m leaves the layer at low speed until the bow meets the bed ⇒ Beached, held, `NavigationPhase.Unloading` while beached (the squad's standing orders get out on it — no new trigger, Water_And_Boats §10.9 B3); a pull-back order refloats it | `nav-beach` |

⚠ Cluster: the motion runs on the SimHost (`WithOwned<SimTransform>`); the path query reads the layer every node bakes — one `--mode all` run of
`nav-sea-to-lake` shows the SimHost moving the boat. **Report**: the gate contract (CLAUDE.md rule 8), the scenarios' results, the ids you allocated,
and fold the as-built into Water_And_Boats §9b and Small_Boat_Raids SR-5 / SR-6.
