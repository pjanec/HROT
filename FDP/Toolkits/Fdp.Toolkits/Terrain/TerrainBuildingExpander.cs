using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ Buildings programme Stage 1 — a building TEMPLATE placed by an INSTANCE becomes ordinary primitives at parse
    /// (📄 docs/DESIGN_Building_Interiors.md §3a): each wall a <see cref="TerrainWallPanel"/> expanded into thin prisms
    /// around its openings, each upper storey a floor slab, each stair a ramp, the roof a slab (⭐ UI-2: or rings — a roof storey's
    /// stair-house lid — and a wall may be LOW, a parapet). 🔒 <i>"Solid building is
    /// just special case of a generic building"</i> — <c>"solid": true</c> yields today's prism.
    /// <para>Template coordinates are LOCAL metres; the instance rotates them by <c>rotation</c> degrees counter-clockwise
    /// (engine yaw: 0 = east, 90 = north) about the template origin, then moves them to <c>position</c>.</para>
    /// </summary>
    internal static class TerrainBuildingExpander
    {
        internal sealed class Sink
        {
            public readonly List<TerrainPrism> Prisms = new();
            public readonly List<TerrainWalkable> Walkables = new();
            public readonly List<TerrainWallPanel> Panels = new();
            public readonly List<TerrainDoorDef> Doors = new();
            public readonly List<TerrainBuilding> Buildings = new();
        }

        internal readonly record struct Placement(
            Vector2 Position, float RotationDegrees, float? BaseZ, string Label, string? TemplateName,
            IReadOnlyDictionary<string, TerrainDoorState> DoorOverrides, string? Name = null, bool Pad = false, bool Buried = false, IReadOnlyList<Vector3>? Mouths = null);

        /// <summary>Default sill/head (m above the storey floor) per opening kind; a gap is full height.</summary>
        public const float DoorHead = 2.1f, WindowSill = 0.9f, WindowHead = 2.1f;

        /// <summary>
        /// ⭐ <c>CE-3700</c> — the least headroom (m) a walk-through opening or a storey must give for the infantry navmesh to pass it AT ANY HEIGHT: the 1.8 m walker
        /// (<c>RecastNavmeshBaker</c> infantry <c>AgentHeight</c>) + two 0.15 m height voxels, which the rasterizer can lose between a floor rounded up and a lintel rounded down.
        /// 📐 Measured: the bunker's 1.9 m door passed at a floor of −3.40 / −3.45 / −3.65 m and did not at −3.50 / −3.55 / −3.60 m. A lower one is WARNED at expansion (never refused —
        /// a template may want a crawl-through), and every shipped template is held to it by <c>TemplatePlacementTests.CE3700_*</c>.
        /// </summary>
        public const float PassableHeadroom = 2.1f;

        /// <summary>The log category of the expander's warnings.</summary>
        internal sealed class Log { }

        /// <param name="groundUnder">⭐ CE-1034 H1 (TH-C) — the lowest ground under a world-space footprint; a placement with no
        /// explicit base stands on it, and the ground storey needs no floor slab when it stands on the ground.</param>
        public static void Expand(JsonObject template, Placement at, Func<IReadOnlyList<Vector2>, float> groundUnder, TerrainMaterialLibrary materials,
            string? terrainName, Sink sink, string where)
        {
            int firstPrism = sink.Prisms.Count, firstWalkable = sink.Walkables.Count, building = sink.Buildings.Count;
            ExpandCore(template, at, groundUnder, materials, terrainName, sink, where);
            // ⭐ CE-4391 S-2 (B-8) — every piece this building made (panel prisms, the solid prism, slabs, ramps) names its building
            for (int i = firstPrism; i < sink.Prisms.Count; i++) sink.Prisms[i] = Clone(sink.Prisms[i], sink.Prisms[i].Material!, sink.Prisms[i].Panel, building);
            for (int i = firstWalkable; i < sink.Walkables.Count; i++)
            {
                var w = sink.Walkables[i];
                sink.Walkables[i] = new TerrainWalkable { Kind = w.Kind, Vertices = w.Vertices, Triangles = w.Triangles, Min = w.Min, Max = w.Max, MinZ = w.MinZ, MaxZ = w.MaxZ, Building = building, DrawnByEntity = w.DrawnByEntity, Material = w.Material };   // ⭐ CE-11133 — a merged floor / roof keeps its mark
            }
        }

        private static void ExpandCore(JsonObject template, Placement at, Func<IReadOnlyList<Vector2>, float> groundUnder, TerrainMaterialLibrary materials,
            string? terrainName, Sink sink, string where)
        {
            if (at.Buried && at.BaseZ is null) throw new ArgumentException($"Terrain world {where}: a buried building needs an explicit 'baseZ' (its floor depth), never the ground under it.");
            if (at.Buried && at.Pad) throw new ArgumentException($"Terrain world {where}: a buried building has no pad (the ground over it is never dug, R-3131).");
            float rad = at.RotationDegrees * MathF.PI / 180f;
            float cos = MathF.Cos(rad), sin = MathF.Sin(rad);
            Vector2 W(Vector2 local) => at.Position + new Vector2(local.X * cos - local.Y * sin, local.X * sin + local.Y * cos);

            string defaultMaterial = (string?)template["material"] ?? TerrainMaterialLibrary.DefaultMaterial;
            int buildingIndex = sink.Buildings.Count;

            // ── solid: today's prism, the special case ─────────────────────────────────────────────────
            if (template["solid"]?.GetValue<bool>() == true)
            {
                var fp = Ccw(ReadRing(template["footprint"], where + ".footprint").Select(W).ToArray());
                float height = ReadFloat(template["height"], where + ".height");
                float solidBase = at.BaseZ ?? groundUnder(fp);
                var prism = TerrainWorldParser.MakePrismForExpander(TerrainPrismKind.Building, fp, solidBase, solidBase + height,
                    template["floors"]?.GetValue<int>() ?? 0, at.Label, where);
                sink.Prisms.Add(Clone(prism, materials.Get(defaultMaterial, where), -1));
                sink.Buildings.Add(new TerrainBuilding
                {
                    Label = at.Label, Name = at.Name, Template = at.TemplateName, Position = at.Position, RotationDegrees = at.RotationDegrees,
                    BaseZ = solidBase, StoreyZ = new[] { solidBase, solidBase + height }, Footprint = fp, Solid = true,
                });
                return;
            }

            if (template["storeys"] is not JsonArray storeys || storeys.Count == 0)
                throw new ArgumentException($"Terrain world {where}: a building template needs 'storeys' (or \"solid\": true).");

            // ── footprint: explicit, else the bounding box of the ground storey's walls ───────────────
            Vector2[] localFootprint = template["footprint"] is JsonNode fpn
                ? ReadRing(fpn, where + ".footprint")
                : WallBox((JsonObject)storeys[0]!, where);
            var footprint = Ccw(localFootprint.Select(W).ToArray());
            float ground = groundUnder(footprint);   // ⭐ TH-C — the lowest ground under it
            float baseZ = at.BaseZ ?? ground;

            // ── storey floors ──────────────────────────────────────────────────────────────────────────
            var storeyZ = new List<float> { baseZ };
            foreach (var (s, i) in storeys.Select((s, i) => (s, i)))
            {
                if (s is not JsonObject so) throw new ArgumentException($"Terrain world {where}.storeys[{i}] is not an object.");
                storeyZ.Add(storeyZ[^1] + ReadFloat(so["height"], $"{where}.storeys[{i}].height"));
            }

            for (int k = 0; k < storeys.Count; k++)
            {
                var so = (JsonObject)storeys[k]!;
                string sw = $"{where}.storeys[{k}]";
                float floor = storeyZ[k], ceiling = storeyZ[k + 1];

                // walls → panels → prisms
                if (so["walls"] is JsonArray walls)
                    for (int w = 0; w < walls.Count; w++)
                    {
                        var wo = walls[w] as JsonObject ?? throw new ArgumentException($"Terrain world {sw}.walls[{w}] is not an object.");
                        string ww = $"{sw}.walls[{w}]";
                        var a = W(ReadPoint(wo["from"], ww + ".from"));
                        var b = W(ReadPoint(wo["to"], ww + ".to"));
                        float thickness = wo["thickness"] is JsonNode t ? ReadFloat(t, ww + ".thickness") : 0.3f;
                        var material = materials.Get((string?)wo["material"] ?? defaultMaterial, ww);
                        // ⭐ UI-2 (Defend §16 DA-22) — a LOW wall: "height" below the storey's (the roof's parapet); default full height
                        float top = ceiling;
                        if (wo["height"] is JsonNode hn)
                        {
                            float h = ReadFloat(hn, ww + ".height");
                            if (h <= 0f || h > ceiling - floor + 1e-3f)
                                throw new ArgumentException($"Terrain world {ww}: height {F(h)} must be in (0, storey height {F(ceiling - floor)}].");
                            top = floor + h;
                        }
                        AddPanel(sink, a, b, thickness, floor, top, material, wo["openings"] as JsonArray, buildingIndex, k,
                            at.Label, terrainName, at.DoorOverrides, ww);
                        if (wo["merged"] is JsonValue mv && mv.TryGetValue<bool>(out bool merged) && merged)   // ⭐ CE-11133 — the vehicle's model draws this wall (a moving building's hull)
                            sink.Panels[^1].Merged = true;
                    }

                // the floor of every upper storey (the ground storey stands on the ground unless the building is raised)
                if (k > 0 || at.Buried || MathF.Abs(baseZ - ground) > TerrainWorld.LevelMergeDistance)   // ⭐ CE-3593 — a BURIED building always has its floor (the ground at its mouth is no floor, A3)
                {
                    var rings = so["floor"] is JsonNode fl ? ReadRings(fl, sw + ".floor") : new List<Vector2[]> { localFootprint };
                    bool floorMerged = so["floorMerged"] is JsonValue fm && fm.TryGetValue<bool>(out bool fmb) && fmb;   // ⭐ CE-11133 — the vehicle's model draws this floor
                    foreach (var r in rings)
                        sink.Walkables.Add(Merge(TerrainWorldParser.MakeWalkableForExpander(TerrainWalkableKind.Slab,
                            r.Select(p => { var q = W(p); return new Vector3(q.X, q.Y, floor); }).ToList(), null, sw + ".floor"), floorMerged));
                }

                // stairs → ramps from this storey's floor to the target storey's floor
                // ⭐ CE-13293 (D-12 / D-13) — a VEHICLE ramp is a stair with the stairs' exact shape and a vehicle's validation: ONE step for both keys
                for (int rk = 0; rk < 2; rk++)
                if (so[rk == 0 ? "stairs" : "vehicleRamps"] is JsonArray stairs)
                    for (int j = 0; j < stairs.Count; j++)
                    {
                        bool vehicleRamp = rk == 1;
                        string rampKey = vehicleRamp ? "vehicleRamps" : "stairs";
                        var st = stairs[j] as JsonObject ?? throw new ArgumentException($"Terrain world {sw}.{rampKey}[{j}] is not an object.");
                        string stw = $"{sw}.{rampKey}[{j}]";
                        var from = W(ReadPoint(st["from"], stw + ".from"));
                        var to = W(ReadPoint(st["to"], stw + ".to"));
                        float width = st["width"] is JsonNode wn ? ReadFloat(wn, stw + ".width") : 1.0f;
                        int toStorey = st["toStorey"]?.GetValue<int>() ?? k + 1;
                        if (toStorey <= k || toStorey > storeys.Count)
                            throw new ArgumentException($"Terrain world {stw}: toStorey {toStorey} must be above storey {k} and at most {storeys.Count}.");
                        var dir = to - from;
                        if (dir.LengthSquared() < 1e-6f) throw new ArgumentException($"Terrain world {stw}: from and to coincide.");
                        var n = Vector2.Normalize(new Vector2(-dir.Y, dir.X)) * (width / 2f);
                        // ⭐ CE-4379 — a flight of a SWITCH-BACK stair ends at a mid-height landing: optional "fromRise" / "toRise" (m above THIS
                        //   storey's floor) replace the default (the floor, the target storey's floor); absent = the straight flight, unchanged
                        float z0 = st["fromRise"] is JsonNode fr ? floor + ReadFloat(fr, stw + ".fromRise") : floor;
                        float z1 = st["toRise"] is JsonNode tr ? floor + ReadFloat(tr, stw + ".toRise") : storeyZ[toStorey];
                        if (vehicleRamp) ValidateVehicleRamp(from, to, z0, z1, width, ceiling - floor, stw);
                        sink.Walkables.Add(TerrainWorldParser.MakeWalkableForExpander(TerrainWalkableKind.Ramp, new List<Vector3>
                        {
                            new(from.X - n.X, from.Y - n.Y, z0), new(to.X - n.X, to.Y - n.Y, z1),
                            new(to.X + n.X, to.Y + n.Y, z1), new(from.X + n.X, from.Y + n.Y, z0),
                        }, null, stw));
                    }

                // ⭐ CE-4379 — landings: slabs at a height above this storey's floor, between the two flights of a switch-back stair
                if (so["landings"] is JsonArray landings)
                    for (int j = 0; j < landings.Count; j++)
                    {
                        var lo = landings[j] as JsonObject ?? throw new ArgumentException($"Terrain world {sw}.landings[{j}] is not an object.");
                        string lw = $"{sw}.landings[{j}]";
                        float rise = ReadFloat(lo["rise"], lw + ".rise");
                        if (rise <= 0f || rise >= ceiling - floor)
                            throw new ArgumentException($"Terrain world {lw}: rise {F(rise)} must be in (0, storey height {F(ceiling - floor)}).");
                        foreach (var r in ReadRings(lo["ring"] ?? throw new ArgumentException($"Terrain world {lw}.ring is missing."), lw + ".ring"))
                            sink.Walkables.Add(TerrainWorldParser.MakeWalkableForExpander(TerrainWalkableKind.Slab,
                                r.Select(p => { var q = W(p); return new Vector3(q.X, q.Y, floor + rise); }).ToList(), null, lw));
                    }
            }

            // roof — "flat" (the footprint), "none", or ⭐ UI-2 (Defend §16 DA-22) RINGS like a storey's floor: the roof storey is then
            //   a storey of its own (its floor leaves the stairwell open, its walls a stair house and a parapet) and these rings are
            //   the only lid over it — the stair house's.
            bool roofMerged = template["roofMerged"] is JsonValue rm && rm.TryGetValue<bool>(out bool rmb) && rmb;   // ⭐ CE-11133 — the vehicle's model draws the roof
            if (template["roof"] is JsonArray roofRings)
                foreach (var r in ReadRings(roofRings, where + ".roof"))
                    sink.Walkables.Add(Merge(TerrainWorldParser.MakeWalkableForExpander(TerrainWalkableKind.Slab,
                        r.Select(p => { var q = W(p); return new Vector3(q.X, q.Y, storeyZ[^1]); }).ToList(), null, where + ".roof"), roofMerged));
            else
            {
                string roof = (string?)template["roof"] ?? "flat";
                if (roof == "flat" && !at.Buried)   // ⭐ CE-3596 — a BURIED building's lid is the earth over it (a crater breaks into the volume, not through a slab); a hut above the ground has its own roof rings / storeys
                    sink.Walkables.Add(Merge(TerrainWorldParser.MakeWalkableForExpander(TerrainWalkableKind.Slab,
                        footprint.Select(p => new Vector3(p.X, p.Y, storeyZ[^1])).ToList(), null, where + ".roof"), roofMerged));
                else if (roof != "none" && !(roof == "flat" && at.Buried))
                    throw new ArgumentException($"Terrain world {where}: unknown roof '{roof}' (flat, none, or rings).");
            }

            // ⭐ CE-3721 (DESIGN_Link_Traversal LT-12 A) — the template's LADDERS: "ladders": [{ "at": [x, y] (on the wall line), "facing": deg (the way the climber faces:
            //   toward the wall from its foot), "from": storey (default 0), "to": storey or "roof" (default) }] — the foot 0.6 m out, the top 0.6 m in
            var ladders = new List<TerrainLadder>();
            if (template["ladders"] is JsonArray ls)
                for (int j = 0; j < ls.Count; j++)
                {
                    var lo = ls[j] as JsonObject ?? throw new ArgumentException($"Terrain world {where}.ladders[{j}] is not an object.");
                    string lw = $"{where}.ladders[{j}]";
                    var atL = ReadPoint(lo["at"], lw + ".at");
                    float facing = lo["facing"] is JsonNode fn ? ReadFloat(fn, lw + ".facing") : throw new ArgumentException($"Terrain world {lw}: a ladder needs \"facing\" (deg, the way the climber faces).");
                    int fromStorey = lo["from"]?.GetValue<int>() ?? 0;
                    int toStorey = lo["to"] is JsonValue tv && tv.TryGetValue<int>(out int ti) ? ti : storeys.Count;   // "roof" (or absent) = the roof
                    if (fromStorey < 0 || toStorey <= fromStorey || toStorey > storeys.Count)
                        throw new ArgumentException($"Terrain world {lw}: from {fromStorey} / to {toStorey} must satisfy 0 <= from < to <= {storeys.Count} (the roof).");
                    float facingRad = facing * MathF.PI / 180f;
                    var f = new Vector2(MathF.Cos(facingRad), MathF.Sin(facingRad)) * Fdp.Toolkit.Navigation.LadderLinks.StandOffM;
                    var foot = W(atL - f); var top = W(atL + f);
                    ladders.Add(new TerrainLadder(new Vector3(foot, storeyZ[fromStorey]), new Vector3(top, storeyZ[toStorey])));
                }

            sink.Buildings.Add(new TerrainBuilding
            {
                Label = at.Label, Name = at.Name, Template = at.TemplateName, Position = at.Position, RotationDegrees = at.RotationDegrees,
                BaseZ = baseZ, StoreyZ = storeyZ, Footprint = footprint, Solid = false, Pad = at.Pad, Buried = at.Buried, Ladders = ladders,
            });
        }

        /// <summary>
        /// ⭐ THE one panel → prisms function (<c>CE-4391</c> S-3 extracted it from <see cref="AddPanel"/>): the solid pieces of
        /// <paramref name="panel"/> between and around <paramref name="openings"/> (ascending, non-overlapping; they need not be the panel's own
        /// — the live-damage overlay passes a panel's openings widened by a breach), each a thin wall prism naming <paramref name="panelIndex"/>
        /// and the panel's building. Used by the parser and by <see cref="TerrainObstacles.With(TerrainWorld, IReadOnlyList{TerrainPrism}, BuildingDamageTable?)"/>.
        /// </summary>
        public static void ExpandPanelPieces(TerrainWallPanel panel, int panelIndex, IReadOnlyList<TerrainOpening> openings, List<TerrainPrism> into, string where)
        {
            float length = Vector2.Distance(panel.A, panel.B);
            var dir = (panel.B - panel.A) / length;
            Vector2 P(float along) => panel.A + dir * along;
            float floor = panel.BaseZ, ceiling = panel.TopZ, thickness = panel.Thickness;
            void Piece(float s0, float s1, float z0, float z1)
            {
                if (s1 - s0 < 1e-3f || z1 - z0 < 1e-3f) return;
                var prism = TerrainWorldParser.MakePrismForExpander(TerrainPrismKind.Wall,
                    TerrainWorldParser.WallQuadForExpander(P(s0), P(s1), thickness), z0, z1, 0, panel.Label, where);
                into.Add(Clone(prism, panel.Material, panelIndex, panel.Building));
            }

            float cursor = 0f;
            foreach (var op in openings)
            {
                Piece(cursor, op.At, floor, ceiling);
                Piece(op.At, op.At + op.Width, floor, op.SillZ);     // under a window's sill
                Piece(op.At, op.At + op.Width, op.HeadZ, ceiling);   // over the head
                cursor = op.At + op.Width;
            }
            Piece(cursor, length, floor, ceiling);
        }

        /// <summary>
        /// One wall panel A→B, floor..ceiling, with openings; its solid pieces become thin prisms (between openings: full
        /// height; under a window's sill and over any opening's head: the remaining strip).
        /// </summary>
        /// <summary>⭐ CE-11133 — <paramref name="w"/> marked drawn by the entity (a moving building's floor / roof that IS the vehicle's hull) when <paramref name="merged"/>.</summary>
        private static TerrainWalkable Merge(TerrainWalkable w, bool merged)
            => !merged ? w : new TerrainWalkable { Kind = w.Kind, Vertices = w.Vertices, Triangles = w.Triangles, Min = w.Min, Max = w.Max, MinZ = w.MinZ, MaxZ = w.MaxZ, Building = w.Building, DrawnByEntity = true, Material = w.Material };

        public static void AddPanel(Sink sink, Vector2 a, Vector2 b, float thickness, float floor, float ceiling,
            TerrainMaterial material, JsonArray? openingsJson, int building, int storey, string? label, string? terrainName,
            IReadOnlyDictionary<string, TerrainDoorState>? doorOverrides, string where)
        {
            float length = Vector2.Distance(a, b);
            if (length < 1e-3f) throw new ArgumentException($"Terrain world {where}: wall endpoints coincide.");
            float height = ceiling - floor;
            if (height <= 0f) throw new ArgumentException($"Terrain world {where}: height must be positive.");

            var openings = new List<TerrainOpening>();
            var doorIds = new List<(int Index, string Id, TerrainDoorState State, int Vehicle)>();
            if (openingsJson != null)
                for (int i = 0; i < openingsJson.Count; i++)
                {
                    var o = openingsJson[i] as JsonObject ?? throw new ArgumentException($"Terrain world {where}.openings[{i}] is not an object.");
                    string ow = $"{where}.openings[{i}]";
                    string kindText = (string?)o["kind"] ?? throw new ArgumentException($"Terrain world {ow}: an opening needs 'kind' (door, window, gap).");
                    var kind = kindText switch
                    {
                        "door" => TerrainOpeningKind.Door, "window" => TerrainOpeningKind.Window, "gap" => TerrainOpeningKind.Gap,
                        _ => throw new ArgumentException($"Terrain world {ow}: unknown opening kind '{kindText}' (door, window, gap)."),
                    };
                    float atAlong = ReadFloat(o["at"], ow + ".at");
                    float width = ReadFloat(o["width"], ow + ".width");
                    float sill = o["sillZ"] is JsonNode sn ? ReadFloat(sn, ow + ".sillZ") : kind == TerrainOpeningKind.Window ? WindowSill : 0f;
                    float head = o["headZ"] is JsonNode hn ? ReadFloat(hn, ow + ".headZ")
                        : kind == TerrainOpeningKind.Gap ? height : kind == TerrainOpeningKind.Window ? WindowHead : DoorHead;
                    if (width <= 0f || atAlong < 0f || atAlong + width > length + 1e-3f)
                        throw new ArgumentException($"Terrain world {ow}: the opening [{F(atAlong)}, {F(atAlong + width)}] m does not fit the {F(length)} m wall.");
                    if (sill < 0f || head <= sill || head > height + 1e-3f)
                        throw new ArgumentException($"Terrain world {ow}: sillZ {F(sill)} / headZ {F(head)} must satisfy 0 ≤ sill < head ≤ storey height {F(height)}.");
                    // ⭐ CE-3700 — a walk-through opening (a door, a gap from the floor) lower than PassableHeadroom passes the navmesh only at lucky heights: say so, by name
                    if (kind != TerrainOpeningKind.Window && sill < 0.4f && head - sill < PassableHeadroom - 1e-3f)
                        Fdp.Core.Logging.FdpLog<Log>.Warn($"Terrain world {ow}: a {kindText} {F(head - sill)} m high is below the {F(PassableHeadroom)} m the infantry navmesh needs to pass it at every height (CE-3700) - men may not path through it.");
                    string? doorId = (string?)o["doorId"];
                    if (doorId != null && kind != TerrainOpeningKind.Door)
                        throw new ArgumentException($"Terrain world {ow}: only a door may carry a doorId.");
                    var state = ParseDoorState((string?)o["initial"], ow);
                    // ⭐ CE-3757 — "opening": id makes this door the carrying vehicle's opening of that id
                    int vehicleOpening = -1;
                    if (o["opening"] is JsonNode on)
                    {
                        vehicleOpening = on.GetValue<int>();
                        if (doorId == null || vehicleOpening < 0 || vehicleOpening > 254) throw new ArgumentException($"Terrain world {ow}: 'opening' (0..254) belongs to a door with a doorId.");
                    }
                    if (doorId != null && doorOverrides != null && doorOverrides.TryGetValue(doorId, out var over)) state = over;
                    string? key = doorId == null ? null : DoorKey(terrainName, label, doorId);
                    var doorKind = ParseDoorKind((string?)o["doorKind"], kind, ow);
                    // ⭐ CE-13291 (D-6) — a GARAGE door a vehicle cannot pass: the vehicle layer bakes at r 1.8 m, h 2.0 m ⇒ ≥ 4.8 m wide, ≥ 2.4 m head
                    if (doorKind == TerrainDoorKind.Garage && (width < GarageDoorMinWidth - 1e-3f || head - sill < GarageDoorMinHead - 1e-3f))
                        Fdp.Core.Logging.FdpLog<Log>.Warn($"Terrain world {ow}: a Garage door {F(width)} m wide and {F(head - sill)} m high is below the {F(GarageDoorMinWidth)} × {F(GarageDoorMinHead)} m a vehicle needs (the vehicle navmesh layer, D-6) - vehicles may not pass it.");
                    bool glazed = o["glazed"] is JsonNode gn ? gn.GetValue<bool>() : kind == TerrainOpeningKind.Window;   // ⭐ CE-5032 GW-1 — a window has glass unless it says not
                    if (glazed && kind != TerrainOpeningKind.Window) throw new ArgumentException($"Terrain world {ow}: only a window may be glazed.");
                    openings.Add(new TerrainOpening
                    {
                        Kind = kind, At = atAlong, Width = width, SillZ = floor + sill, HeadZ = floor + head, DoorKey = key, Glazed = glazed, DoorKind = doorKind,
                    });
                    if (doorId != null) doorIds.Add((openings.Count - 1, doorId, state, vehicleOpening));
                }

            openings.Sort((x, y) => x.At.CompareTo(y.At));
            for (int i = 1; i < openings.Count; i++)
                if (openings[i].At < openings[i - 1].At + openings[i - 1].Width - 1e-3f)
                    throw new ArgumentException($"Terrain world {where}: openings at {F(openings[i - 1].At)} m and {F(openings[i].At)} m overlap.");

            int panelIndex = sink.Panels.Count;
            sink.Panels.Add(new TerrainWallPanel
            {
                A = a, B = b, Thickness = thickness, BaseZ = floor, TopZ = ceiling, Material = material,
                Openings = openings, Building = building, Storey = storey, Label = label,
            });

            ExpandPanelPieces(sink.Panels[panelIndex], panelIndex, openings, sink.Prisms, where);

            var dirAB = (b - a) / length;
            Vector2 P(float along) => a + dirAB * along;
            foreach (var (idx, id, state, vehicleOpening) in doorIds)
            {
                var op = openings.FindIndex(x => x.DoorKey == DoorKey(terrainName, label, id));
                var o = openings[op];
                if (sink.Doors.Any(d => d.Key == o.DoorKey))
                    throw new ArgumentException($"Terrain world {where}: door '{o.DoorKey}' is defined twice.");
                sink.Doors.Add(new TerrainDoorDef
                {
                    Key = o.DoorKey!, Panel = panelIndex, Opening = op, Initial = state,
                    Center = P(o.At + o.Width / 2f), SillZ = o.SillZ, VehicleOpening = vehicleOpening, Kind = o.DoorKind,
                });
            }
        }

        /// <summary>§3b K2 — <c>"&lt;terrain&gt;/&lt;building&gt;/&lt;doorId&gt;"</c>; a world built without a name drops the first part.</summary>
        public static string DoorKey(string? terrain, string? building, string doorId)
            => string.Join('/', new[] { terrain, building, doorId }.Where(p => !string.IsNullOrEmpty(p)));

        /// <summary>⭐ <c>CE-13293</c> (D-13) — the vehicle ramp's limits: ≥ 4.5 m wide, ≤ 12° (Recast keeps only slopes strictly below the layer's
        /// limit), ≥ 2.4 m clear height in the storey it starts from (the hole in the floor above is authored as floor rings).</summary>
        public const float VehicleRampMinWidth = 4.5f, VehicleRampMaxSlopeDegrees = 12f, VehicleRampMinHeadroom = 2.4f;

        /// <summary>⭐ <c>CE-13293</c> (D-13) — a vehicle ramp a vehicle cannot use is an ERROR naming the ramp (a template is authored once).</summary>
        public static void ValidateVehicleRamp(Vector2 from, Vector2 to, float z0, float z1, float width, float headroom, string where)
        {
            if (width < VehicleRampMinWidth - 1e-3f)
                throw new ArgumentException($"Terrain world {where}: a vehicle ramp {F(width)} m wide is narrower than the {F(VehicleRampMinWidth)} m a vehicle needs (D-13).");
            float run = Vector2.Distance(from, to);
            float slope = MathF.Atan2(MathF.Abs(z1 - z0), run) * 180f / MathF.PI;
            if (slope > VehicleRampMaxSlopeDegrees + 1e-3f)
                throw new ArgumentException($"Terrain world {where}: a vehicle ramp rising {F(MathF.Abs(z1 - z0))} m over {F(run)} m is {F(slope)}°, steeper than {F(VehicleRampMaxSlopeDegrees)}° (D-13).");
            if (headroom < VehicleRampMinHeadroom - 1e-3f)
                throw new ArgumentException($"Terrain world {where}: a vehicle ramp under a {F(headroom)} m storey has less than the {F(VehicleRampMinHeadroom)} m headroom a vehicle needs (D-13).");
        }

        /// <summary>⭐ <c>CE-13291</c> (D-6) — the smallest Garage door the vehicle layer (r 1.8 m, h 2.0 m) passes: 4.8 m wide, 2.4 m head.</summary>
        public const float GarageDoorMinWidth = 4.8f, GarageDoorMinHead = 2.4f;

        /// <summary>⭐ <c>CE-13291</c> (D-5) — <c>doorKind</c>: <c>Single</c> (absent) · <c>Double</c> · <c>Garage</c>, on a DOOR only.</summary>
        public static TerrainDoorKind ParseDoorKind(string? text, TerrainOpeningKind opening, string where)
        {
            if (text == null) return TerrainDoorKind.Single;
            if (opening != TerrainOpeningKind.Door) throw new ArgumentException($"Terrain world {where}: only a door may carry a doorKind.");
            return text switch
            {
                "Single" => TerrainDoorKind.Single, "Double" => TerrainDoorKind.Double, "Garage" => TerrainDoorKind.Garage,
                _ => throw new ArgumentException($"Terrain world {where}: unknown doorKind '{text}' (Single, Double, Garage)."),
            };
        }

        public static TerrainDoorState ParseDoorState(string? text, string where) => text switch
        {
            null or "open" => TerrainDoorState.Open,
            "closed" => TerrainDoorState.Closed,
            "locked" => TerrainDoorState.Locked,
            "destroyed" => TerrainDoorState.Destroyed,
            _ => throw new ArgumentException($"Terrain world {where}: unknown door state '{text}' (open, closed, locked, destroyed)."),
        };

        private static TerrainPrism Clone(TerrainPrism p, TerrainMaterial material, int panel, int building = -1) => new()
        {
            Kind = p.Kind, Footprint = p.Footprint, BaseZ = p.BaseZ, TopZ = p.TopZ, Floors = p.Floors, Label = p.Label,
            Triangles = p.Triangles, Min = p.Min, Max = p.Max, Material = material, Panel = panel, Building = building,
        };

        /// <summary>⭐ O-4 — a template's footprint in its own local metres, read exactly as <see cref="ExpandCore"/> reads it (the explicit ring, else the box of the ground storey's walls).</summary>
        internal static Vector2[] LocalFootprint(JsonObject template, string where)
        {
            if (template["footprint"] is JsonNode fpn) return ReadRing(fpn, where + ".footprint");
            if (template["storeys"] is not JsonArray storeys || storeys.Count == 0)
                throw new ArgumentException($"Terrain world {where}: a building template needs 'footprint' or 'storeys'.");
            return WallBox((JsonObject)storeys[0]!, where);
        }

        private static Vector2[] WallBox(JsonObject storey0, string where)
        {
            if (storey0["walls"] is not JsonArray walls || walls.Count == 0)
                throw new ArgumentException($"Terrain world {where}: no 'footprint' and no ground-storey walls to derive one from.");
            var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
            foreach (var w in walls)
                foreach (var key in new[] { "from", "to" })
                {
                    var p = ReadPoint((w as JsonObject)?[key], where + ".walls." + key);
                    min = Vector2.Min(min, p); max = Vector2.Max(max, p);
                }
            return new[] { min, new Vector2(max.X, min.Y), max, new Vector2(min.X, max.Y) };
        }

        private static Vector2[] Ccw(Vector2[] ring)
        {
            if (PolygonMath.SignedArea2(ring) < 0f) Array.Reverse(ring);
            return ring;
        }

        private static List<Vector2[]> ReadRings(JsonNode node, string where)
        {
            // one ring [[x,y],...] or a list of rings [[[x,y],...], ...]
            if (node is JsonArray arr && arr.Count > 0 && arr[0] is JsonArray first && first.Count > 0 && first[0] is JsonArray)
                return arr.Select((r, i) => ReadRing(r, $"{where}[{i}]")).ToList();
            return new List<Vector2[]> { ReadRing(node, where) };
        }

        private static Vector2[] ReadRing(JsonNode? node, string where)
        {
            if (node is not JsonArray arr || arr.Count < 3)
                throw new ArgumentException($"Terrain world {where}: expected a ring of at least 3 [x, y] points.");
            var pts = arr.Select((p, i) => ReadPoint(p, $"{where}[{i}]")).ToList();
            if (pts.Count > 3 && Vector2.Distance(pts[0], pts[^1]) < 1e-4f) pts.RemoveAt(pts.Count - 1);   // closing point optional
            return pts.ToArray();
        }

        private static Vector2 ReadPoint(JsonNode? node, string where)
        {
            if (node is not JsonArray a || a.Count < 2)
                throw new ArgumentException($"Terrain world {where}: expected [x, y].");
            return new Vector2(ReadFloat(a[0], where), ReadFloat(a[1], where));
        }

        private static float ReadFloat(JsonNode? node, string where)
        {
            if (node == null) throw new ArgumentException($"Terrain world {where} is missing.");
            try { return (float)node.GetValue<double>(); }
            catch (Exception ex) when (ex is FormatException or InvalidOperationException)
            {
                throw new ArgumentException($"Terrain world {where} must be a number.", ex);
            }
        }

        private static string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        /// <summary>⭐ <c>CE-3593</c> — how far (m) the ground must stand above a buried storey's ceiling (the earth cover), except within <see cref="MouthLength"/> of a door.</summary>
        public const float MinEarthCover = 1.0f, MouthLength = 2.0f;

        /// <summary>
        /// ⭐ <c>CE-3593</c> (D-11) — the buried volumes of a buried <paramref name="b"/> (one per storey whose space reaches under the ground) and the earth-cover SHORTFALLS (messages, empty when it
        /// places): a storey whose ground is lower than its ceiling + <see cref="MinEarthCover"/> anywhere in its footprint more than <see cref="MouthLength"/> from every door of the building; a storey
        /// whose ground nowhere reaches over its floor gives no volume. <paramref name="groundAt"/> is the ground the building stands in (the base terrain's natural relief).
        /// </summary>
        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float l2 = ab.LengthSquared(); float t = l2 < 1e-9f ? 0f : Math.Clamp(Vector2.Dot(p - a, ab) / l2, 0f, 1f);
            return Vector2.Distance(p, a + ab * t);
        }

        internal static List<BuriedVolume> BuriedVolumesOf(TerrainBuilding b, int buildingIndex, Func<float, float, float> groundAt, IReadOnlyList<Vector2> doors, List<string> shortfalls, IReadOnlyList<Vector3>? mouths = null)
        {
            var list = new List<BuriedVolume>();
            var fp = b.Footprint; if (fp.Length < 3) return list;
            var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
            foreach (var p in fp) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            // the MOUTH: within MouthLength of the footprint edge a door stands in (the passage may rise to its doorway there)
            var mouthEdges = new List<(Vector2 A, Vector2 B)>();
            foreach (var d in doors)
            {
                float best = float.MaxValue; (Vector2, Vector2) be = default;
                for (int i = 0, j = fp.Length - 1; i < fp.Length; j = i++) { float dd = DistToSegment(d, fp[j], fp[i]); if (dd < best) { best = dd; be = (fp[j], fp[i]); } }
                if (best < float.MaxValue) mouthEdges.Add(be);
            }
            for (int k = 0; k < b.Storeys; k++)
            {
                float floor = b.StoreyZ[k], ceiling = b.StoreyZ[k + 1];
                float worstCover = float.MaxValue; Vector2 worstAt = default; float maxGround = float.MinValue;
                // ⭐ CE-3705 — at least one sample per axis, every ≤ 0.5 m, at the centres of equal steps: a fixed 0.5 m lattice from min + 0.25 left a footprint thinner than 0.5 m
                //   (a side dugout's 0.25 m tread) with NO sample at some positions ⇒ no volume, silently (📐 city-battle's dugout at y 100.5)
                int nx = Math.Max(1, (int)MathF.Ceiling((max.X - min.X) / 0.5f)), ny = Math.Max(1, (int)MathF.Ceiling((max.Y - min.Y) / 0.5f));
                float sx = (max.X - min.X) / nx, sy = (max.Y - min.Y) / ny;
                bool anyInside = false;
                for (int jy = 0; jy < ny; jy++)
                    for (int ix = 0; ix < nx; ix++)
                    {
                        float x = min.X + (ix + 0.5f) * sx, y = min.Y + (jy + 0.5f) * sy;
                        var q = new Vector2(x, y);
                        if (!PolygonMath.Contains(fp, q)) continue;
                        anyInside = true;
                        float g = groundAt(x, y); maxGround = MathF.Max(maxGround, g);
                        bool nearDoor = false;
                        foreach (var e in mouthEdges) if (DistToSegment(q, e.A, e.B) <= MouthLength) { nearDoor = true; break; }
                        if (!nearDoor && mouths != null) foreach (var m in mouths) if (Vector2.Distance(q, new Vector2(m.X, m.Y)) <= MouthLength + m.Z) { nearDoor = true; break; }   // ⭐ CE-3601 — an OPEN END (a tunnel's mouth) is a mouth too
                        if (nearDoor) continue;
                        float cover = g - ceiling;
                        if (cover < worstCover) { worstCover = cover; worstAt = q; }
                    }
                if (!anyInside)   // a thin footprint turned off the axes: its centroid
                {
                    var cq = Vector2.Zero; foreach (var p in fp) cq += p; cq /= fp.Length;
                    maxGround = groundAt(cq.X, cq.Y);
                }
                if (maxGround <= floor + 0.05f) continue;   // the ground nowhere reaches over this floor: an ordinary storey above the ground
                // ⭐ CE-3603 — RISING OUT (design §3, §6.2): the storey above stands over the ground everywhere ⇒ IT is this storey's lid, no earth is demanded (the post's shaft under its stair hut)
                bool risesOut = k + 1 < b.Storeys && maxGround <= b.StoreyZ[k + 1] + 0.05f;
                if (!risesOut && worstCover < MinEarthCover - 1e-3f && worstCover != float.MaxValue)
                    shortfalls.Add($"a buried storey {k} of '{b.Label}' has {worstCover.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} m of earth over its ceiling at ({worstAt.X.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}, {worstAt.Y.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}); at least {MinEarthCover.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} m is needed (a shortfall of {(MinEarthCover - worstCover).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} m), except within {MouthLength.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} m of the wall a door stands in");
                list.Add(BuriedVolume.Make(fp, floor, ceiling, buildingIndex, b.Label, k));
            }
            return list;
        }
    }
}
