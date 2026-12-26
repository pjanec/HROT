using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.World;
using Raylib_cs;

namespace Fdp.Toolkit.Vis3D
{
    /// <summary>
    /// ⭐ CE-1033 S1 — the terrain in the map's 3-D mode (<c>docs/DESIGN_Map_3D_Mode.md</c> M4, M5): the triangles the world query
    /// hands out through <see cref="ITerrainRenderGeometry"/> (the stand-in: its navmesh soup, unchanged), one colour per kind, lit
    /// and fogged by <see cref="LitShader"/>. Flat shading by un-indexing (each triangle its own normal). The mesh is rebuilt only
    /// when the geometry's <see cref="ITerrainRenderGeometry.Identity"/> changes — ⭐ R-1046: built on a worker (<see cref="BackgroundMeshBuild{TStreams}"/>), uploaded on the frame. Nothing in 2-D.
    /// 🔒 R-250/R-252: the map sees triangles and a kind, never how the terrain is modelled.
    /// </summary>
    public sealed class TerrainLayer3D : ISceneLayer, IMeshLayer3D, IDisposable   // ⭐ CE-3289 — the world: filmed
    {
        public static readonly Color GroundColor = new(112, 142, 86, 255);
        public static readonly Color WallColor = new(206, 200, 188, 255);
        /// <summary>⭐ <c>CE-1341</c> — slate grey, not terracotta: a building's floors arrive as the same upward triangles as its roof, and a red
        /// floor read as the brick walls. 🔒 User, 2026-10-25: "change the roof texture to something non-red what can work as the floor as well".</summary>
        public static readonly Color RoofColor = new(112, 114, 118, 255);

        private readonly Func<ITerrainRenderGeometry?> _source;
        private Mesh _mesh;
        private bool _hasMesh;
        /// <summary>⭐ R-1046 — the CPU streams are built on a worker, keyed by the geometry's identity; the frame thread uploads them (<see cref="PumpBuild"/>).</summary>
        private readonly BackgroundMeshBuild<Streams> _build = new();

        /// <summary>The terrain's un-indexed vertex streams.</summary>
        private sealed record Streams(Vector3[] Positions, Vector3[] Normals, Color[] Colors);

        public TerrainLayer3D(Func<ITerrainRenderGeometry?> source)
            => _source = source ?? throw new ArgumentNullException(nameof(source));

        public string Name => "Terrain (3-D)";
        public int LayerBitIndex => -1;
        public bool Has3D => true;

        /// <summary>Triangles in the uploaded mesh (0 before the first 3-D frame with a world) — for a chunked terrain, the triangles DRAWN last frame.</summary>
        public int TriangleCount
        {
            get
            {
                if (_sets == null) return _triangles;
                int n = 0;
                for (int i = 0; i < _sets.Length; i++) n += _sets[i].TrianglesDrawn;
                return n;
            }
            private set => _triangles = value;
        }
        private int _triangles;

        /// <summary>⭐ CE-3423 (DESIGN_Map_3D_Mode §6ah) — the chunked terrain's meshes, when the source is chunked (null otherwise: the whole-mesh path, L-11).</summary>
        private TerrainChunks3D[]? _sets;   // ⭐ CE-5103 — one per chunk set (a one-grid terrain: one; a terrain with insets: the outer and each inset)
        internal TerrainChunks3D? Chunks => _sets?[0];
        /// <summary>⭐ CE-5103 — the chunk sets drawn (null for a plain source) — a rail's read.</summary>
        internal TerrainChunks3D[]? ChunkSets => _sets;

        /// <summary>
        /// ⭐ U-6 — asked ONLY when the chunked source's identity changed: given the identity of the world the chunks were built for, the rectangles (world metres) the new world differs in, or null when that is unknown (everything is rebuilt, as
        /// before). The editor's map wires it to the live bake's <c>LiveTerrainBakeInfo</c> — the bake already knows where it changed.
        /// </summary>
        public Func<object, System.Collections.Generic.IReadOnlyList<(Vector2 Min, Vector2 Max)>?>? ChangedAreas { get; set; }

        /// <summary>How many times the chunk set was ADOPTED by a new world (kept, only the changed chunks rebuilt) instead of rebuilt whole (a rail).</summary>
        public int Adoptions { get; private set; }

        /// <summary>The chunk sets for a chunked source, rebuilt when its identity changes; null for a plain source.</summary>
        private TerrainChunks3D[]? ChunksFor(ITerrainRenderGeometry? geometry)
        {
            if (geometry is not ITerrainChunkedGeometry chunked) { DisposeSets(); return null; }
            var views = chunked.ChunkSets;   // ⭐ CE-5103 — cached by the geometry: null = this one
            int n = views?.Count ?? 1;
            if (_sets != null && _sets.Length == n && Equals(_sets[0].Identity, chunked.Identity))
            {
                for (int i = 0; i < n; i++) _sets[i].SetDamage(views?[i] ?? chunked);   // ⭐ CE-4392 — the damage of this frame's view
                return _sets;
            }
            // ⭐ U-6 — a NEW world over the same chunk grids whose change is known (the live bake's dirty rectangles): keep the meshes, rebuild only the chunks under them
            if (_sets != null && _sets.Length == n && ChangedAreas?.Invoke(_sets[0].Identity) is { } areas && CanAdopt(views, chunked))
            {
                for (int i = 0; i < n; i++) { var view = views?[i] ?? chunked; _sets[i].Adopt(view, areas); _sets[i].SetDamage(view); }
                Adoptions++;
                return _sets;
            }
            DisposeSets();
            Release(); _build.Reset();
            _sets = new TerrainChunks3D[n];
            for (int i = 0; i < n; i++) { var view = views?[i] ?? chunked; _sets[i] = new TerrainChunks3D(view, sparse: n > 1); _sets[i].SetDamage(view); }
            return _sets;
        }

        private bool CanAdopt(System.Collections.Generic.IReadOnlyList<ITerrainChunkedGeometry>? views, ITerrainChunkedGeometry chunked)
        {
            for (int i = 0; i < _sets!.Length; i++) if (!_sets[i].CanAdopt(views?[i] ?? chunked)) return false;
            return true;
        }

        private void DisposeSets()
        {
            if (_sets == null) return;
            foreach (var s in _sets) s.Dispose();
            _sets = null;
        }

        private static bool AllCoarseBuilt(TerrainChunks3D[] sets) { for (int i = 0; i < sets.Length; i++) if (!sets[i].CoarseBuilt) return false; return true; }
        private static bool AllSettled(TerrainChunks3D[] sets) { for (int i = 0; i < sets.Length; i++) if (!sets[i].Settled) return false; return true; }
        private static string? FailureOf(TerrainChunks3D[]? sets) { if (sets != null) for (int i = 0; i < sets.Length; i++) if (sets[i].Failure is { } f) return f; return null; }
        private static void PumpSets(TerrainChunks3D[] sets) { for (int i = 0; i < sets.Length; i++) sets[i].Pump(); }

        // ⭐ R-1046 — the upload is pumped by the map's Map3DBuild (every frame, 2-D too), not here
        public void Update(float dt) { }
        public void Draw(RenderContext ctx) { }

        string IMeshLayer3D.BuildName => "terrain";
        bool IMeshLayer3D.HasSource => _source() != null;
        bool IMeshLayer3D.IsBuilt => _source() is { } g && (ChunksFor(g) is { } c ? AllCoarseBuilt(c) : _build.IsBuiltFor(g.Identity));
        /// <summary>⭐ CE-4863 — built for the CURRENT geometry (a new bake adopted) and no chunk rebuild waiting.</summary>
        bool IMeshLayer3D.IsSettled => _source() is { } g && (ChunksFor(g) is { } c ? AllCoarseBuilt(c) && AllSettled(c) : _build.IsBuiltFor(g.Identity));
        string? IMeshLayer3D.BuildFailure => FailureOf(_sets) ?? _build.Failure;

        /// <summary>The build state of the mesh (for the rails).</summary>
        public MeshBuildState BuildState => _sets is { } c ? (FailureOf(c) != null ? MeshBuildState.Failed : AllCoarseBuilt(c) ? MeshBuildState.Built : MeshBuildState.Building) : _build.State;

        void IMeshLayer3D.RequestBuild()
        {
            if (_source() is not { } geometry)
            {
                if (_hasMesh || _build.State != MeshBuildState.Idle) { Release(); _build.Reset(); }
                ChunksFor(null);
                return;
            }
            if (ChunksFor(geometry) is { } chunks) { PumpSets(chunks); return; }   // ⭐ CE-3423 — the chunks schedule their own builds
            RequestBuild(geometry);
        }

        void IMeshLayer3D.PumpBuild()
        {
            if (_sets != null) { PumpSets(_sets); return; }
            _build.Pump(Upload);
        }
        public bool HandleInput(Vector2 worldPos, MapMouseButton button, bool isPressed) => false;
        public Entity? PickEntity(Vector2 worldPos) => null;

        public void Draw3D(RenderContext ctx)
        {
            var geometry = _source();
            if (geometry == null) return;
            var chunks = ChunksFor(geometry);
            if (chunks == null)
            {
                // a frame drawn in 3-D wants its mesh: ask (a no-op when asked), and upload what a worker has finished — the build itself never runs here
                RequestBuild(geometry);
                _build.Pump(Upload);
                if (!_hasMesh) return;
            }
            else PumpSets(chunks);
            Rlgl.DisableBackfaceCulling();
            var lit = LitShader.Shared;
            lit.SetGroundDetail(1f);   // ⭐ CE-1328 / CE-1333 — the materials' patterns (grass, brick, concrete, sandbags, roof tiles …)
            if (chunks != null) DrawSets(chunks);   // ⭐ CE-3423 — per chunk, by level of detail, culled
            else Raylib.DrawMesh(_mesh, lit.Tinted(Color.White), Matrix4x4.Identity);
            lit.SetGroundDetail(0f);
            Rlgl.EnableBackfaceCulling();
        }

        /// <summary>
        /// ⭐ R-1046 — starts the CPU build for <paramref name="geometry"/> on a worker. 📐 Safe off the frame thread: <see cref="ITerrainRenderGeometry.BuildTagged"/> of the terrain reads only its
        /// <c>TerrainWorld</c> (init-only, never mutated after the terrain is committed — <c>TerrainWorldMesh.Build</c> is static and pure).
        /// </summary>
        private void RequestBuild(ITerrainRenderGeometry geometry)
            => _build.Request(geometry.Identity, () =>
            {
                // ⭐ CE-1033 S4 — the tagged build: each triangle's material, and the water surfaces.
                geometry.BuildTagged(out var verts, out var indices, out var kinds, out var materials);
                BuildVertexData(verts, indices, kinds, materials, out var positions, out var normals, out var colors);
                return new Streams(positions, normals, colors);
            });

        /// <summary>FRAME THREAD: the finished streams onto the GPU, replacing the previous mesh.</summary>
        private void Upload(Streams streams)
        {
            Release();
            var positions = streams.Positions;
            TriangleCount = positions.Length / 3;
            if (TriangleCount == 0) return;

            _mesh = UploadStreams(positions, streams.Normals, streams.Colors);
            _hasMesh = true;
        }

        /// <summary>FRAME THREAD: <see cref="BuildVertexData(Vector3[], int[], TerrainSurfaceKind[], string?[]?, out Vector3[], out Vector3[], out Color[])"/>'s streams onto the GPU — the one
        /// upload of the terrain's meshes (the whole, the chunks, ⭐ CE-6571 a vehicle's interior). <paramref name="positions"/> must not be empty.</summary>
        public static Mesh UploadStreams(Vector3[] positions, Vector3[] normals, Color[] colors)
        {
            var mesh = new Mesh(positions.Length, positions.Length / 3);
            mesh.AllocVertices();
            mesh.AllocNormals();
            mesh.AllocColors();
            positions.AsSpan().CopyTo(mesh.VerticesAs<Vector3>());
            normals.AsSpan().CopyTo(mesh.NormalsAs<Vector3>());
            colors.AsSpan().CopyTo(mesh.ColorsAs<Color>());
            Raylib.UploadMesh(ref mesh, false);
            return mesh;
        }

        /// <summary>
        /// The un-indexed, flat-shaded vertex streams in Raylib coordinates: three vertices per triangle, each carrying the
        /// triangle's normal and its kind's colour. Pure — the rail tests it without a window.
        /// </summary>
        public static void BuildVertexData(Vector3[] verts, int[] indices, TerrainSurfaceKind[] kinds,
            out Vector3[] positions, out Vector3[] normals, out Color[] colors)
            => BuildVertexData(verts, indices, kinds, null, out positions, out normals, out colors);

        /// <summary>⭐ CE-1033 S4 — as above, coloured by kind AND material (<see cref="ColourOf(TerrainSurfaceKind, string?)"/>).</summary>
        public static void BuildVertexData(Vector3[] verts, int[] indices, TerrainSurfaceKind[] kinds, string?[]? materials,
            out Vector3[] positions, out Vector3[] normals, out Color[] colors)
        {
            int tris = indices.Length / 3;
            // ⭐ CE-13060 (VS-5) — the anti-drone net is TRANSLUCENT: it is not in the opaque mesh (a box over the road hid it); the net layer draws it
            int kept = tris;
            if (materials != null)
                for (int t = 0; t < tris; t++)
                    if (t < materials.Length && IsTranslucent(materials[t])) kept--;
            positions = new Vector3[kept * 3];
            normals = new Vector3[kept * 3];
            colors = new Color[kept * 3];
            int o = 0;
            for (int t = 0; t < tris; t++)
            {
                if (materials != null && t < materials.Length && IsTranslucent(materials[t])) continue;
                var a = HrotToRaylib.Position(verts[indices[3 * t]]);
                var b = HrotToRaylib.Position(verts[indices[3 * t + 1]]);
                var c = HrotToRaylib.Position(verts[indices[3 * t + 2]]);
                var n = Vector3.Cross(b - a, c - a);
                float len = n.Length();
                n = len > 1e-12f ? n / len : Vector3.UnitY;
                var kind = t < kinds.Length ? kinds[t] : TerrainSurfaceKind.Ground;
                string? material = materials != null && t < materials.Length ? materials[t] : null;
                var colour = ColourOf(kind, material);
                colour.A = MaterialCode(kind, material);   // ⭐ CE-1333 — the shader's pattern, carried in the alpha (the terrain draws opaque)
                positions[3 * o] = a; positions[3 * o + 1] = b; positions[3 * o + 2] = c;
                normals[3 * o] = normals[3 * o + 1] = normals[3 * o + 2] = n;
                colors[3 * o] = colors[3 * o + 1] = colors[3 * o + 2] = colour;
                o++;
            }
        }

        /// <summary>⭐ CE-13060 (VS-5) — a material the opaque mesh leaves out because a translucent pass draws it (the anti-drone net, also burnt).</summary>
        public static bool IsTranslucent(string? material)
            => material != null && (Burnt(material, out var unburnt, out _) ? unburnt : material) == Fdp.Toolkit.Terrain.FeatureExpander.NetMaterial;

        public static Color ColourOf(TerrainSurfaceKind kind) => kind switch
        {
            TerrainSurfaceKind.Wall => WallColor,
            TerrainSurfaceKind.Roof => RoofColor,
            TerrainSurfaceKind.Water => WaterColor,
            _ => GroundColor,
        };

        public static readonly Color WaterColor = new(66, 112, 158, 255);
        /// <summary>⭐ CE-11111 (G-39) — bare dug soil: a mid brown the mottled earth pattern breaks up.</summary>
        public static readonly Color SoilColor = new(122, 92, 62, 255);

        /// <summary>⭐ CE-11111 — how much of the way from grass to soil a ground material goes: <c>soil-1</c> … <c>soil-4</c> = a quarter … all of it (<see cref="Fdp.Toolkit.Terrain.TerrainWorldMesh.SoilMaterialOf"/>); null for any other.</summary>
        public static float? SoilBlend(string? material) => material switch { "soil-1" => 0.25f, "soil-2" => 0.5f, "soil-3" => 0.75f, "soil-4" => 1f, _ => null };

        private static Color Lerp(Color a, Color b, float t) => new((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t), (byte)255);
        public static readonly Color ForestColor = new(66, 100, 54, 255);
        public static readonly Color BoardsColor = new(152, 116, 72, 255);
        /// <summary>⭐ CE-13133 — a runway's strip and pads (asphalt).</summary>
        public static readonly Color PavedColor = new(84, 86, 92, 255);
        /// <summary>⭐ The apron round the terrain (<c>TerrainWorldMesh.BuildApron</c>): the ground's grass pattern on a slightly duller, browner green, so
        /// the real terrain's edge stays visible.</summary>
        public static readonly Color ApronColor = new(104, 124, 84, 255);

        /// <summary>
        /// ⭐ CE-1033 S4 — a triangle's colour from its kind and its material (the shared material library's names). A building's
        /// concrete or brick roof keeps the roof colour; a fence, a hedge, sandbags, a berm, glass or a car body shows its own.
        /// </summary>
        public static Color ColourOf(TerrainSurfaceKind kind, string? material)
        {
            // ⭐ CE-4392 X-8 — a material burnt by a blast: its own colour, darkened
            if (Burnt(material, out var unburnt, out float shade)) return Shade(ColourOf(kind, unburnt), shade);
            if (kind == TerrainSurfaceKind.Water) return WaterColor;
            // ⭐ CE-4591 (V-11) — a crater's soot is GROUND (draped on the bowl) in its own colour: ⛔ was GroundColor, so the soot drew as grass (found by the visual pass,
            //   TheDynamicTerrainLooksTests — the V-11 rail checked the tags, not the frame)
            if (kind == TerrainSurfaceKind.Ground) return material switch { "forest" => ForestColor, "paved" => PavedColor, "apron" => ApronColor, "boards" => BoardsColor, "scorch" => new Color(24, 21, 19, 255), "scorch-light" => new Color(70, 58, 50, 255), _ => SoilBlend(material) is float soil ? Lerp(GroundColor, SoilColor, soil) : GroundColor };
            // ⭐ CE-6574 (Trench_Fighting §14) — the CUT side of dug ground (a trench's, a dugout's V: steep enough to class as a wall, and tagged dug soil) is bare earth,
            //   not the default wall white
            if (kind == TerrainSurfaceKind.Wall && SoilBlend(material) != null) return SoilColor;
            Color? own = material switch
            {
                "brick" => new Color(172, 96, 72, 255),
                "glass" => new Color(150, 184, 206, 255),
                "steel-plate" or "fence-metal-sheet" => new Color(124, 130, 138, 255),
                "fence-wood" or "door-wood" => new Color(140, 104, 68, 255),
                "fence-chainlink" => new Color(156, 158, 160, 255),
                "hedge" => new Color(56, 94, 46, 255),
                "sandbags" => new Color(182, 162, 112, 255),
                "earth-berm" => new Color(128, 108, 78, 255),
                // ⭐ CE-13060 (docs/designs/modern-front/DESIGN_Trench_Fighting.md §14 VS-5) — the earthworks: board floors, a dugout's thin roof, a log-and-earth roof (the net is drawn by NetLayer3D, not here)
                "boards" => BoardsColor,
                "branches" => new Color(88, 72, 38, 255),   // dark green-brown: cut branches, olive going brown
                "log-earth" => new Color(112, 90, 62, 255),
                "car-body" => new Color(92, 98, 112, 255),
                // ⭐ CE-4377 (§6ai T-4) — the drawn trees: bark, two crown greens, the far canopy
                "tree-trunk" => new Color(96, 72, 52, 255),
                "tree-crown" => new Color(62, 104, 48, 255),
                "tree-crown-dark" => new Color(50, 88, 40, 255),
                "canopy" => new Color(56, 96, 44, 255),
                "painted-window" => new Color(46, 60, 78, 255),   // ⭐ a solid building's painted windows: dark glass
                "rubble" => new Color(128, 118, 104, 255),
                "scorch" => new Color(24, 21, 19, 255),   // ⭐ CE-4392 X-7 — soot round a breach (the mottled earth pattern breaks it up)
                "scorch-light" => new Color(70, 58, 50, 255),   // … and its lighter streaks further out   // ⭐ CE-4392 X-2 — a collapsed building's heap: dusty grey-brown (the earth pattern)
                "roof-pitched" => new Color(64, 66, 74, 255),   // ⭐ CE-4377 R-2 — a drawn pitched roof: dark ANTHRACITE tiles (user, `2026-11-10`: the clay red was "very similar to the brick wall") — apart from the brick walls in hue AND value, darker than the slate flat roofs
                _ => null,   // concrete and unknown: the kind's colour
            };
            if (kind == TerrainSurfaceKind.Roof)
                return material is null or "concrete" or "brick" ? RoofColor : material is "roof-pitched" or "rubble" ? own!.Value : Shade(own ?? RoofColor, 0.85f);
            return own ?? WallColor;
        }

        /// <summary>⭐ <c>CE-1333</c> — which pattern the lit shader paints on a terrain triangle (<see cref="LitShader.SetGroundDetail"/>), carried
        /// in its vertex colour's alpha: 250 open ground (grass) · 249 forest floor · 248 brick · 247 concrete · 246 sandbags · 245 roof tiles ·
        /// 244 wood · 243 earth · 242 hedge · 241 a brick building's roof (tiles on top, brick on its sides) · 240 a drawn pitched roof (tiles, CE-4377) · 255 none (water, glass, metal,
        /// a car body).</summary>
        /// <summary>⭐ CE-4392 X-8 — <c>&lt;material&gt;-scorched</c> / <c>-singed</c> → the material and how much of its colour is left.</summary>
        private static bool Burnt(string? material, out string? unburnt, out float shade)
        {
            unburnt = material; shade = 1f;
            if (material == null) return false;
            if (material.EndsWith(Fdp.Toolkit.Terrain.TerrainWorldMesh.ScorchedSuffix, StringComparison.Ordinal)) { unburnt = material[..^Fdp.Toolkit.Terrain.TerrainWorldMesh.ScorchedSuffix.Length]; shade = 0.38f; return true; }
            if (material.EndsWith(Fdp.Toolkit.Terrain.TerrainWorldMesh.SingedSuffix, StringComparison.Ordinal)) { unburnt = material[..^Fdp.Toolkit.Terrain.TerrainWorldMesh.SingedSuffix.Length]; shade = 0.62f; return true; }
            return false;
        }

        public static byte MaterialCode(TerrainSurfaceKind kind, string? material) => Burnt(material, out var unburnt, out _) ? CodeFor(kind, unburnt) : CodeFor(kind, material);

        private static byte CodeFor(TerrainSurfaceKind kind, string? material) => kind switch
        {
            TerrainSurfaceKind.Water => 255,
            TerrainSurfaceKind.Ground => material switch { "forest" => (byte)249, "paved" => (byte)239, "scorch" or "scorch-light" or "soil-3" or "soil-4" => (byte)243, _ => (byte)250 },   // ⭐ CE-11111 — mostly-dug ground shows the mottled earth   // ⭐ CE-4591 (V-11) — soot: the mottled earth
            TerrainSurfaceKind.Roof => material == "brick" ? (byte)241 : material == "roof-pitched" ? (byte)240 : material is null or "concrete" ? (byte)245 : CodeOf(material),
            _ => CodeOf(material),
        };

        private static byte CodeOf(string? material) => material switch
        {
            null or "concrete" => 247,
            "brick" => 248,
            "sandbags" => 246,
            "fence-wood" or "door-wood" or "tree-trunk" or "boards" => 244,   // ⭐ CE-13060 — boards: the wood grain
            "tree-crown" or "tree-crown-dark" or "canopy" => 242,   // ⭐ CE-4377 — the leaf pattern (the hedge's)
            "earth-berm" or "rubble" or "scorch" or "scorch-light" or "log-earth" or "soil-1" or "soil-2" or "soil-3" or "soil-4" => 243,   // ⭐ CE-6574 — a cut face: the mottled earth   // ⭐ CE-13060 — log-earth: the mottled earth   // ⭐ CE-4392 — rubble: the mottled earth
            "hedge" or "branches" => 242,   // ⭐ CE-13060 — a dugout's branch roof: the leaf pattern
            // ⭐ CE-1985 (DESIGN_Sensor_View §5c) — codes below 239.5 draw no pattern (LitShader.materialDetail), so these change nothing in the
            //   normal view; they let the THERMAL pass tell the classes apart (⛔ every one of them, and water, shared 255)
            "apron" => 239,                                                                                       // asphalt
            "steel-plate" or "car-body" or "fence-metal-sheet" or "fence-chainlink" => 238,                      // metal
            "glass" or "painted-window" => 237,                                                                    // glass
            _ => 232,                                                                                              // unknown: concrete
        };

        /// <summary>
        /// ⭐ <c>CE-1985</c> (docs/designs/sensor-view/DESIGN_Sensor_View.md §5c) — the material code (<see cref="MaterialCode"/>, 224..255) → the thermal class
        /// (<see cref="Fdp.Toolkit.Perception.Signatures.ThermalClassId"/>), the table the thermal pass reads per terrain fragment. ONE table beside the codes,
        /// so a new code cannot go unclassified.
        /// </summary>
        private static void SetClass(Span<int> codeClass, int code, Fdp.Toolkit.Perception.Signatures.ThermalClassId c)
        {
            if (code - 224 < codeClass.Length) codeClass[code - 224] = (int)c;
        }

        public static void ThermalClassTable(Span<int> codeClass) => ThermalClassTable(codeClass, null);

        /// <summary>⭐ CE-11082 ② — the table over the terrain's own material library: the GROUND codes are mapped through THE surface rule
        /// (<see cref="Fdp.Toolkit.Perception.Signatures.ThermalScene.SurfaceClass"/>, the AI background's too) — 250 plain ground = <c>ground</c> (bare ground: soil-dry by
        /// default; ⛔ it was a hard-coded Grass here while the data file and the AI said soil-dry), 249 = <c>forest</c>, 255 = <c>water</c>.</summary>
        public static void ThermalClassTable(Span<int> codeClass, Fdp.Toolkit.Terrain.TerrainMaterialLibrary? materials)
        {
            for (int i = 0; i < codeClass.Length; i++) codeClass[i] = (int)Fdp.Toolkit.Perception.Signatures.ThermalClassId.Concrete;
            SetClass(codeClass, 255, Fdp.Toolkit.Perception.Signatures.ThermalScene.SurfaceClass(materials, "water"));
            SetClass(codeClass, 250, Fdp.Toolkit.Perception.Signatures.ThermalScene.SurfaceClass(materials, "ground"));    // plain ground (no surface)
            SetClass(codeClass, 249, Fdp.Toolkit.Perception.Signatures.ThermalScene.SurfaceClass(materials, "forest"));    // forest floor
            SetClass(codeClass, 248, Fdp.Toolkit.Perception.Signatures.ThermalClassId.Brick);
            SetClass(codeClass, 247, Fdp.Toolkit.Perception.Signatures.ThermalClassId.Concrete);
            SetClass(codeClass, 246, Fdp.Toolkit.Perception.Signatures.ThermalClassId.Sand);               // sandbags
            SetClass(codeClass, 245, Fdp.Toolkit.Perception.Signatures.ThermalClassId.Concrete);           // roof / floor
            SetClass(codeClass, 244, Fdp.Toolkit.Perception.Signatures.ThermalClassId.Wood);
            SetClass(codeClass, 243, Fdp.Toolkit.Perception.Signatures.ThermalClassId.SoilDry);            // earth, rubble, soot
            SetClass(codeClass, 242, Fdp.Toolkit.Perception.Signatures.ThermalClassId.DenseVegetation);    // hedge, tree crowns
            SetClass(codeClass, 241, Fdp.Toolkit.Perception.Signatures.ThermalClassId.Brick);              // a brick building's roof
            SetClass(codeClass, 240, Fdp.Toolkit.Perception.Signatures.ThermalClassId.Brick);              // roof tiles
            SetClass(codeClass, 239, Fdp.Toolkit.Perception.Signatures.ThermalClassId.Asphalt);
            SetClass(codeClass, 238, Fdp.Toolkit.Perception.Signatures.ThermalClassId.Metal);
            SetClass(codeClass, 237, Fdp.Toolkit.Perception.Signatures.ThermalClassId.Glass);
        }

        private static Color Shade(Color c, float k) => new((byte)(c.R * k), (byte)(c.G * k), (byte)(c.B * k), c.A);

        private void Release()
        {
            if (_hasMesh) Raylib.UnloadMesh(_mesh);
            _hasMesh = false;
            TriangleCount = 0;
        }

        /// <summary>Draws every set; the render telemetry records the SUM (<see cref="TerrainDrawStats"/>).</summary>
        private static void DrawSets(TerrainChunks3D[] sets)
        {
            int tris = 0, meshes = 0; long bytes = 0;
            for (int i = 0; i < sets.Length; i++) { sets[i].Draw(); tris += sets[i].TrianglesDrawn; meshes += sets[i].MeshesDrawn; bytes += sets[i].ResidentBytes; }
            if (sets.Length > 1) TerrainDrawStats.Record(tris, meshes, bytes);
        }

        public void Dispose() { Release(); DisposeSets(); }
    }
}
