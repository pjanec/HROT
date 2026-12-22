using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3605</c> (underground stage C1; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.0–§7.1) — this entity
    /// CARRIES A BUILDING: the template named here, expanded once in the entity's own frame (<see cref="FramePieces"/>), stands each tick wherever
    /// the entity's <see cref="SimTransform"/> puts it (<see cref="FramePoses"/>). A lift cabin, a platform, a train car, a ship, a transport
    /// aircraft — one concept, data only (R-3131's sibling: a building with a moving frame).
    /// <para>⭐ Unmanaged and recorded (CLAUDE.md "NEW COMPONENTS"): set at birth, never changed; the pose is the entity's own transform.</para>
    /// </summary>
    [ComponentId(GlobalComponentIds.FramedBuilding)]
    [DataPolicy(DataPolicy.Default)]
    public struct FramedBuilding
    {
        /// <summary>The building template id (<c>assets/buildings/&lt;id&gt;.building.json</c>, or the terrain's own / inline template).</summary>
        public FixedString32 Template;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3607</c> (underground stage C3; 📄 design §7.2, D-7) — this body STANDS in a moving building (a man on a platform, a truck on a ferry): its
    /// <see cref="Frame"/>, and where it stands in the frame's coordinates. ⛔ Not a seat (<c>IsEmbarkedTag</c>): he walks; the frame carries him (C4).
    /// <para>⭐ Set and removed by the body's OWN step (<c>CarKinematicsSystem</c>): added WITH its value when the floor under him becomes a frame's,
    /// updated in place while he stays, removed when the floor is the world's. Unmanaged, recorded; a link to the frame, never a local handle (§7.7).</para>
    /// </summary>
    [ComponentId(GlobalComponentIds.Aboard)]
    [DataPolicy(DataPolicy.Default)]
    public struct Aboard
    {
        /// <summary>The framed entity he stands in.</summary>
        public Fdp.Toolkit.Replication.EntityRef Frame;
        /// <summary>His position in the frame's coordinates.</summary>
        public Vector3 Local;
        /// <summary>His heading in the frame (rad, counter-clockwise from the frame's +X).</summary>
        public float LocalYaw;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3605</c> (design §7.1, R8) — one template's pieces, EXPANDED ONCE AT THE ORIGIN by the one expander
    /// (<see cref="TerrainBuildingExpander"/> through <see cref="TerrainWorldParser"/>), held as a LOCAL <see cref="TerrainWorld"/>: its prisms,
    /// panels, walkables, stairs, doors and openings, with the world's own spatial indexes in the FRAME's coordinates. ⛔ The pieces never move;
    /// a query is transformed into the frame instead (<see cref="FramePose.ToLocal"/>). The room layout is the static one's
    /// (<see cref="BuildingLayout.Of(TerrainWorld, int)"/>), cached per local world = PER TEMPLATE.
    /// <para>The frame: x / y / z as the template authors them (the template's origin at the frame's origin, rotation 0), the floor of its
    /// lowest storey at z 0 (a slab: see <see cref="GroundDepth"/>). ⚠ <see cref="Local"/> also holds a flat ground <see cref="GroundDepth"/> below — never part of the building: a reader of the frame asks only its
    /// pieces (C2).</para>
    /// </summary>
    public sealed class FramePieces
    {
        /// <summary>The template id.</summary>
        public string Template { get; }

        /// <summary>The template expanded at the frame's origin (see the class remark on its ground).</summary>
        public TerrainWorld Local { get; }

        /// <summary>The pieces' box in the frame (prisms, walkables, panels), never empty for a template with a piece.</summary>
        public Vector3 Min { get; }

        /// <inheritdoc cref="Min"/>
        public Vector3 Max { get; }

        /// <summary>The building's index in <see cref="Local"/> (0).</summary>
        public int Building => 0;

        private FramePieces(string template, TerrainWorld local)
        {
            Template = template;
            Local = local;
            var min = new Vector3(float.MaxValue); var max = new Vector3(float.MinValue);
            foreach (var p in local.Prisms)
                foreach (var v in p.Footprint) { Grow(ref min, ref max, new Vector3(v, p.BaseZ)); Grow(ref min, ref max, new Vector3(v, p.TopZ)); }
            foreach (var w in local.Walkables)
                foreach (var v in w.Vertices) Grow(ref min, ref max, v);
            if (min.X > max.X) { min = max = Vector3.Zero; }
            Min = min; Max = max;
        }

        private static void Grow(ref Vector3 min, ref Vector3 max, Vector3 v) { min = Vector3.Min(min, v); max = Vector3.Max(max, v); }

        private static readonly ConcurrentDictionary<(string Folder, string Template), FramePieces> Cache = new();

        /// <summary>
        /// The pieces of <paramref name="template"/> as <paramref name="assets"/> define it — expanded on the FIRST ask, the same instance after
        /// (per assets folder and template). Throws, naming the template, when it does not expand.
        /// </summary>
        public static FramePieces Of(TerrainAssets assets, string template)
        {
            if (string.IsNullOrEmpty(template)) throw new ArgumentException("A framed building needs a template id.", nameof(template));
            return Cache.GetOrAdd((assets.Folder ?? "", template), k => Build(assets, k.Template));
        }

        /// <summary>
        /// ⭐ <c>CE-3606</c> — how far under the frame's floor its scratch world's ground lies (m). The template stands RAISED at base 0 (an explicit base), so its
        /// LOWEST storey gets its floor slab like every upper one (a frame stands on no ground: <c>TerrainBuildingExpander</c> lays the storey-0 floor when the
        /// base is off the ground), and the scratch ground is far below every piece.
        /// </summary>
        public const float GroundDepth = 50f;

        /// <summary>Half the extent of the scratch world a template is expanded in (a ship or a carrier fits).</summary>
        private const float Extent = 1000f;

        /// <summary>
        /// ⭐ <c>CE-3747</c> (Vehicles_With_Decks H-6, S2) — the template's top-level <c>frameZ</c> (m, default 0): its lowest floor above the carrier's origin (a boat's
        /// origin is its WATER LINE — the LCM's well is 0.27 m up). Read once, with the expansion.
        /// </summary>
        public static float FrameZOf(TerrainAssets assets, string template)
        {
            var text = assets.Templates?.Invoke(template);
            if (string.IsNullOrEmpty(text)) return 0f;
            try
            {
                return System.Text.Json.Nodes.JsonNode.Parse(text)?["frameZ"] is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<float>(out float z) ? z : 0f;
            }
            catch (System.Text.Json.JsonException) { return 0f; }   // the expander names a malformed template
        }

        private static FramePieces Build(TerrainAssets assets, string template)
        {
            string doc = string.Format(CultureInfo.InvariantCulture,
                """
                {{"type":"FeatureCollection","hrot":{{"schemaVersion":1,"bounds":[{1},{1},{2},{2}],"groundZ":{3}}},"features":[
                 {{"type":"Feature","properties":{{"kind":"building","template":"{0}","label":"frame","rotation":0,"baseZ":{4}}},
                  "geometry":{{"type":"Point","coordinates":[0,0]}}}}]}}
                """, System.Text.Json.JsonEncodedText.Encode(template).ToString(), -Extent, Extent, -GroundDepth, FrameZOf(assets, template));   // ⭐ CE-3747 (H-6) — baseZ = frameZ
            var local = TerrainWorldParser.Parse(doc, "frame:" + template, assets);
            if (local.Buildings.Count != 1) throw new InvalidOperationException($"Framed building template '{template}' expanded to {local.Buildings.Count} buildings, not one.");
            return new FramePieces(template, local);
        }
    }

    /// <summary>⭐ <c>CE-3605</c> — where one framed entity stands this tick: its transform, the inverse, and its pieces' box in the world.</summary>
    public struct FramePose
    {
        /// <summary>The framed entity.</summary>
        public Entity Entity;
        /// <summary>The frame's origin in the world.</summary>
        public Vector3 Position;
        /// <summary>The frame's orientation (world from frame).</summary>
        public Quaternion Rotation;
        /// <summary>The inverse orientation (frame from world).</summary>
        public Quaternion Inverse;
        /// <summary>The pieces' box in the world (the frame box's eight corners, posed).</summary>
        public Vector3 WorldMin, WorldMax;
        /// <summary>The template's pieces.</summary>
        public FramePieces Pieces;

        /// <summary>The frame's heading (rad, counter-clockwise from the world's +X): where its +X points, level.</summary>
        public readonly float Yaw { get { var x = Vector3.Transform(Vector3.UnitX, Rotation); return MathF.Atan2(x.Y, x.X); } }

        /// <summary>A world point in the frame's coordinates.</summary>
        public readonly Vector3 ToLocal(Vector3 world) => Vector3.Transform(world - Position, Inverse);

        /// <summary>A frame point in world coordinates.</summary>
        public readonly Vector3 ToWorld(Vector3 local) => Position + Vector3.Transform(local, Rotation);

        /// <summary>True when the world box holds <paramref name="world"/> (grown by <paramref name="margin"/>).</summary>
        public readonly bool BoxHolds(Vector3 world, float margin = 0f)
            => world.X >= WorldMin.X - margin && world.X <= WorldMax.X + margin
            && world.Y >= WorldMin.Y - margin && world.Y <= WorldMax.Y + margin
            && world.Z >= WorldMin.Z - margin && world.Z <= WorldMax.Z + margin;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3605</c> (design §7.1, R6) — the framed entities AS ONE VIEW SEES THEM, this tick: each one's <see cref="FramePose"/>.
    /// <para>⭐ Built from the view's OWN components (<see cref="FramedBuilding"/> + <see cref="SimTransform"/>) — the R-219 rule of
    /// <see cref="DoorStates"/>: a background snapshot COPIES per-entity components, so its table holds the poses of the tick it was taken at,
    /// never the live ones. ⇒ the design's "double-buffered, stamped by tick" is met by the snapshot itself (deviation, design §7.1 as built).</para>
    /// <para>⭐ Per THREAD and per VIEW, refilled IN PLACE (R-2084: 0 B in the steady state). The table is re-read when a transform, a framed entity or the
    /// view changed since it was filled; otherwise the same table is handed back. ⚠ So a table held across a write to a transform of ITS view (the main thread)
    /// shows the newer poses — the live view's truth; a background batch on a snapshot sees no write. A second view on the same thread has its own table.</para>
    /// </summary>
    [Fdp.Core.WorldDerived("framed entities' poses recomputed from their transforms each call")]
    public sealed class FramePoses
    {
        private FramePose[] _poses = new FramePose[4];

        /// <summary>How many framed entities this view holds.</summary>
        public int Count { get; private set; }

        /// <summary>Pose <paramref name="i"/> (0 … <see cref="Count"/> − 1).</summary>
        public ref readonly FramePose this[int i] => ref _poses[i];

        /// <summary>No framed entity.</summary>
        public static readonly FramePoses Empty = new();

        /// <summary>One view's table on one thread: the view, its table, and when it was filled.</summary>
        private sealed class Slot
        {
            public EntityRepository? Repo;
            public readonly FramePoses Table = new();
            public Fdp.Toolkit.Replication.Utilities.FrameStamp Stamp;
            public long Structural;
            public TerrainAssets? Assets;
            public EntityQuery? Query;
        }

        /// <summary>⭐ How many views one thread keeps a table for at once (a module's snapshot, the live world, an editor's second world …).</summary>
        private const int SlotsPerThread = 4;

        [ThreadStatic] private static Slot[]? t_slots;
        [ThreadStatic] private static int t_next;
        [ThreadStatic] private static int t_fills;

        /// <summary>⭐ How many times THIS thread re-read the poses (rails).</summary>
        internal static int FillsOnThisThread => t_fills;

        /// <summary>
        /// The framed entities of <paramref name="view"/> and where each stands in it, their pieces taken from <paramref name="assets"/>.
        /// <see cref="Empty"/> when the view registers no <see cref="FramedBuilding"/>.
        /// <para>⭐ One table PER VIEW per thread (<see cref="SlotsPerThread"/> views, the oldest given up first): a table handed out for one view is
        /// never refilled for ANOTHER view — so a <see cref="DoorStates"/> built for one view keeps that view's frames while the same thread asks
        /// about a second (📌 measured: with one table per thread, a second view's empty table emptied the first's — the C2 sight rail).</para>
        /// </summary>
        public static FramePoses Of(ISimulationView view, TerrainAssets assets)
        {
            if (view is not EntityRepository repo) return Fill(new FramePoses(), view.Query().With<FramedBuilding>().With<SimTransform>().Build(), view, assets);
            if (!repo.IsComponentTypeRegistered<FramedBuilding>()) return Empty;
            var slots = t_slots ??= new Slot[SlotsPerThread];
            Slot? slot = null;
            for (int k = 0; k < slots.Length; k++) if (slots[k] is { } s0 && ReferenceEquals(s0.Repo, repo)) { slot = s0; break; }
            if (slot == null)
            {
                slot = slots[t_next] ??= new Slot();
                t_next = (t_next + 1) % slots.Length;
                slot.Repo = repo; slot.Query = null; slot.Assets = null; slot.Stamp.Clear();
                Array.Clear(slot.Table._poses); slot.Table.Count = 0;   // another view's entities: an entity id here may name another template
            }
            var table = slot.Table;
            if (ReferenceEquals(assets, slot.Assets) && repo.StructuralChanges == slot.Structural
                && slot.Stamp.Holds(repo, typeof(SimTransform)) && slot.Stamp.Holds(repo, typeof(FramedBuilding)))
                return table;
            slot.Query ??= repo.Query().With<FramedBuilding>().With<SimTransform>().Build();
            Fill(table, slot.Query, repo, assets);
            slot.Stamp.Take(repo); slot.Structural = repo.StructuralChanges; slot.Assets = assets;
            t_fills++;
            return table;
        }

        private static FramePoses Fill(FramePoses table, EntityQuery query, ISimulationView view, TerrainAssets assets)
        {
            int n = 0;
            foreach (var e in query)
            {
                if (n == table._poses.Length) Array.Resize(ref table._poses, n * 2);   // growth only — never in the steady state
                ref var p = ref table._poses[n++];
                var tr = view.GetComponentRO<SimTransform>(e);
                var pieces = p.Entity == e && p.Pieces != null ? p.Pieces : FramePieces.Of(assets, view.GetComponentRO<FramedBuilding>(e).Template.ToString());
                p.Entity = e;
                p.Pieces = pieces;
                p.Position = tr.Position.AsVector3;
                Quaternion q = tr.Rotation;
                p.Rotation = q.LengthSquared() > 1e-12f ? Quaternion.Normalize(q) : Quaternion.Identity;   // an unset rotation is level
                p.Inverse = Quaternion.Conjugate(p.Rotation);
                Box(ref p);
            }
            for (int i = n; i < table.Count; i++) table._poses[i] = default;
            table.Count = n;
            return table;
        }

        private static void Box(ref FramePose p)
        {
            var a = p.Pieces.Min; var b = p.Pieces.Max;
            var min = new Vector3(float.MaxValue); var max = new Vector3(float.MinValue);
            for (int c = 0; c < 8; c++)
            {
                var w = p.ToWorld(new Vector3((c & 1) == 0 ? a.X : b.X, (c & 2) == 0 ? a.Y : b.Y, (c & 4) == 0 ? a.Z : b.Z));
                min = Vector3.Min(min, w); max = Vector3.Max(max, w);
            }
            p.WorldMin = min; p.WorldMax = max;
        }

        /// <summary>The index of <paramref name="entity"/>'s pose, or −1.</summary>
        public int IndexOf(Entity entity)
        {
            for (int i = 0; i < Count; i++) if (_poses[i].Entity == entity) return i;
            return -1;
        }
    }
}
