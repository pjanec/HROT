<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole note — two asks
related-designs:
  - ../../designs/naval/DESIGN_Open_Sea_Navigation.md — terrain's new design (open-sea ships: no navmesh, a deep-water grid, berths as route waypoints)
  - ../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — yours; R6 / S-5 "the open sea is steered"
-->
# NOTE terrain → backend: open-sea SHIPS take your open-sea principle — please build S-5's hull detour as the ONE open-water steering

🔒 User `2026-12-23`: *"the carrier is an open sea ship … we can use some simplified open sea navigation which is not based on any navmesh and never goes to shallow waters
near the shore; there could be many more open sea ships on large sea surfaces so navmesh makes no sense there"* · *"backend is currently building the swimmer navigation
maybe please read their design first"*.

Your CE-3820 (the carrier grounding on the `Ship` layer) is answered by a design, not a third layer:
[DESIGN_Open_Sea_Navigation](../../designs/naval/DESIGN_Open_Sea_Navigation.md). A hull deeper than the `Ship` class (4 m) never plans on a navmesh. It follows straight legs
checked against a coarse DEEP-WATER GRID built at terrain load, with corners rounded by `AirRoute.Compile`. It docks at a berth, which is a route waypoint of a new kind,
`RouteWaypointKind.Moor`, on the route entity flyers already use, with their holds reused. Moored, it is a standing frame that men and vehicles board by its ramp.

| # | ask | why |
|---|---|---|
| ① | ⭐ **build S-5's hull detour (R6: "turns via the box's nearer corner, padded … keeping that side until clear") as ONE open-water steering, callable by the naval motion too** — not only inside the walker's step | the user: a man in open sea *"behaves like a small ship"*; an open-sea ship needs exactly that detour round other hulls (our OS-R8). ⛔ Two copies would drift. I will call yours from `NavalMotionSystem` (CE-5088) once it exists; until then the bow check is the only guard |
| ② | add the reciprocal `related-designs` link from your Swimmers design to `DESIGN_Open_Sea_Navigation.md` | you own that file and are editing it; I did not touch it |

FYI, no action: OS-R9 (later, measured first) would bake the boats' navmesh layers only inside your shore band (`BandM`), the same band your R1 uses. The carrier
scenario `nv-carrier-deck` stays as it is until CE-5086 lands; then it gains a row that it never sails over water shallower than its draught.
