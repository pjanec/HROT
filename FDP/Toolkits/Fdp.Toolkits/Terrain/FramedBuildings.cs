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
    /// <para>⭐ <c>CE-3611</c> (C7, §7.7) — replicated (<c>dtAboard</c>, the Muscle → every node) and ⛔ NOT SAVED in a scenario (<see cref="DataPolicy.NoScenario"/>): it is DERIVED — the walk sets it
    /// from the floor under him on every step — and its frame link is a NETWORK id, which a load reallocates (a saved link could name another entity). A loaded man standing on a deck is aboard
    /// again on his first step (red-proved: <c>CarrySystemTests.CE3611_*</c>). Recorded as before.</para>
    [ComponentId(GlobalComponentIds.Aboard)]
    [DataPolicy(DataPolicy.NoScenario)]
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
    /// ⭐⭐ <c>CE-3763</c> ② (R-4446; 📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §5o) — the speed a man KEEPS for a moment after he steps off a moving frame: added WITH its value
    /// by the step that takes his <see cref="Aboard"/> off (<see cref="AboardMarking"/>) when the frame moved faster than <see cref="AboardMarking.KeepsSpeedAboveMs"/>; his own step adds
    /// it to his move, fading to nothing by <see cref="Until"/>, and drops it then. Unmanaged; recorded (it moves him); ⛔ not saved (a moment of motion, not authored state).
    /// </summary>
    [ComponentId(GlobalComponentIds.FrameMomentum)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct FrameMomentum
    {
        /// <summary>The frame's horizontal velocity when he left it (m/s, world).</summary>
        public Vector2 Velocity;
        /// <summary>When it has faded to nothing (sim time).</summary>
        public SimInstant Until;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-14009</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R6) — a deck layout's RUNWAY as the template declares it: its
    /// two thresholds in the FRAME's coordinates and its width. ⛔ Not a <see cref="TerrainRunway"/> — the template is shared by every instance of
    /// it, so the posed runway belongs to a frame and a view (§18.5), never to the template.
    /// </summary>
    /// <param name="TakeOffRun">⭐ <c>CE-14012</c> — the run this strip MAKES AVAILABLE for a take-off (m), whatever its physical length: a
    /// carrier's catapult is worth far more deck than she has. 0 = her own length, as ashore.</param>
    /// <param name="LandingRun">⭐ <c>CE-14012</c> — the same for a landing (an arrestor wire). 0 = her own length.</param>
    /// <param name="Spots">⭐ <c>CE-14013</c> — her PARKING SPOTS in frame-local metres. ⛔ A framed runway inherits no generic pads (CE-14021: a land
    /// airfield's reach 65 m from the strip and would hang over her side), so a deck declares its own or has none.</param>
    public readonly record struct FrameRunwayDef(string Label, Vector3 LocalA, Vector3 LocalB, float Width, float TakeOffRun = 0f, float LandingRun = 0f,
                                                 Vector3[]? Spots = null);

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

        /// <summary>⭐ <c>CE-3627</c> (C9, §7.12) — the template's cover points and window firing positions in FRAME coordinates: the SAME generator as static cover
        /// (<see cref="Fdp.Toolkit.Spatial.Eqs.TerrainCoverProvider"/>) run once over <see cref="Local"/>, built with the pieces (never lazily by a query). Points off the
        /// template's own floors (the scratch ground far below) are dropped.</summary>
        public Fdp.Toolkit.Spatial.Eqs.CoverPoint[] Cover { get; private set; } = Array.Empty<Fdp.Toolkit.Spatial.Eqs.CoverPoint>();

        /// <summary>How far under the pieces' lowest point a cover point may stand and still be the template's (m).</summary>
        private const float CoverFloorSlackM = 0.5f;

        private void BuildCover()
        {
            var all = Fdp.Toolkit.Spatial.Eqs.TerrainCoverProvider.Build(Local).Points;
            var mine = new System.Collections.Generic.List<Fdp.Toolkit.Spatial.Eqs.CoverPoint>(all.Count);
            for (int i = 0; i < all.Count; i++) if (all[i].PositionZ >= Min.Z - CoverFloorSlackM) mine.Add(all[i]);
            Cover = mine.ToArray();
        }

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
        /// <summary>
        /// ⭐ <c>CE-3620</c> (E2) — the template's top-level <c>pathsAboard</c> (default false): men aboard get paths planned on its navmesh. ⭐ An OPT-IN, because a template
        /// is not always a closed space — 📐 the LCM's well is open at the bow (the ramp is the pose's, not the template's) and a trooper's cover move walked off it
        /// into the sea; a closed multi-deck hull (a ship, a transport) opts in.
        /// </summary>
        public bool PathsAboard { get; private set; }

        /// <summary>
        /// ⭐⭐ <c>CE-14009</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R6, §18.6) — the template's optional top-level
        /// <c>runway</c>: <c>{"a":[x,y], "b":[x,y], "width":m}</c> in the FRAME's own coordinates, at the template's <c>frameZ</c>. Null when the
        /// template declares none, which is every template but a flight deck.
        /// <para>⭐ A STRIP only: a framed runway inherits no pad and no parking spot (<c>CE-14021</c>, §18.6 — the pads are land-airfield sized
        /// and would hang over a carrier's side).</para>
        /// <para>⛔ It is the LOCAL definition, not a <see cref="TerrainRunway"/>: the template is shared by every instance of it, so the posed
        /// runway belongs to a frame and a view (§18.5), never to the template.</para>
        /// </summary>
        public FrameRunwayDef? Runway { get; private set; }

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

        /// <summary>
        /// ⭐ <c>CE-3620</c> (E2, design §7.4b) — the template expanded on a scratch world SIZED TO IT (its box + <see cref="NavMarginM"/>), for the navmesh bake:
        /// 📐 the readers' ±1 000 m world baked in 6.1 s, this one in 0.2 s (`house-2f`), the same deck-to-deck path. Built on first ask.
        /// </summary>
        public TerrainWorld NavWorld => _navWorld ??= Expand(_assets!, Template, NavExtent());
        private TerrainWorld? _navWorld;
        private TerrainAssets? _assets;
        /// <summary>The scratch margin round the template's box in its bake world (m).</summary>
        public const float NavMarginM = 10f;
        private float NavExtent() => MathF.Max(MathF.Max(MathF.Abs(Min.X), MathF.Abs(Max.X)), MathF.Max(MathF.Abs(Min.Y), MathF.Abs(Max.Y))) + NavMarginM;

        private static FramePieces Build(TerrainAssets assets, string template)
        {
            var local = Expand(assets, template, Extent);
            if (local.Buildings.Count != 1) throw new InvalidOperationException($"Framed building template '{template}' expanded to {local.Buildings.Count} buildings, not one.");
            var pieces = new FramePieces(template, local) { _assets = assets, PathsAboard = PathsAboardOf(assets, template),
                                                            Runway = RunwayOf(assets, template, FrameZOf(assets, template)) };   // ⭐ CE-14009
            pieces.BuildCover();   // ⭐ CE-3627 — with the pieces, so no query builds it
            return pieces;
        }

        /// <summary>⭐ <c>CE-14009</c> — the template's <c>runway</c>, at <paramref name="frameZ"/>; null when it declares none, or the numbers fail the ONE length / width rule the field uses ashore.</summary>
        private static FrameRunwayDef? RunwayOf(TerrainAssets assets, string template, float frameZ)
        {
            var text = assets.Templates?.Invoke(template);
            if (string.IsNullOrEmpty(text)) return null;
            try
            {
                if (System.Text.Json.Nodes.JsonNode.Parse(text)?["runway"] is not System.Text.Json.Nodes.JsonObject o) return null;
                if (Pt(o["a"]) is not Vector2 a || Pt(o["b"]) is not Vector2 b) return null;
                float w = o["width"] is System.Text.Json.Nodes.JsonValue wv && wv.TryGetValue<float>(out float f) ? f : TerrainRunway.DefaultWidth;
                if (w < TerrainRunway.MinWidth || Vector2.Distance(a, b) < TerrainRunway.MinLength) return null;
                Vector3[]? spots = null;
                if (o["spots"] is System.Text.Json.Nodes.JsonArray sa && sa.Count > 0)   // ⭐ CE-14013
                {
                    var list = new System.Collections.Generic.List<Vector3>(sa.Count);
                    for (int i = 0; i < sa.Count; i++) if (Pt(sa[i]) is { } sp) list.Add(new Vector3(sp.X, sp.Y, frameZ));
                    if (list.Count > 0) spots = list.ToArray();
                }
                return new FrameRunwayDef(template, new Vector3(a.X, a.Y, frameZ), new Vector3(b.X, b.Y, frameZ), w,
                                          Num(o["takeOffRun"]), Num(o["landingRun"]), spots);   // ⭐ CE-14012 / CE-14013
            }
            catch (System.Text.Json.JsonException) { return null; }

            static float Num(System.Text.Json.Nodes.JsonNode? n)
                => n is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<float>(out float f) && f > 0f ? f : 0f;

            static Vector2? Pt(System.Text.Json.Nodes.JsonNode? n)
                => n is System.Text.Json.Nodes.JsonArray arr && arr.Count >= 2
                   && arr[0] is System.Text.Json.Nodes.JsonValue x && x.TryGetValue<float>(out float px)
                   && arr[1] is System.Text.Json.Nodes.JsonValue y && y.TryGetValue<float>(out float py)
                   ? new Vector2(px, py) : null;
        }

        private static bool PathsAboardOf(TerrainAssets assets, string template)
        {
            var text = assets.Templates?.Invoke(template);
            if (string.IsNullOrEmpty(text)) return false;
            try { return System.Text.Json.Nodes.JsonNode.Parse(text)?["pathsAboard"] is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<bool>(out bool b) && b; }
            catch (System.Text.Json.JsonException) { return false; }
        }

        private static TerrainWorld Expand(TerrainAssets assets, string template, float extent)
        {
            string doc = string.Format(CultureInfo.InvariantCulture,
                """
                {{"type":"FeatureCollection","hrot":{{"schemaVersion":1,"bounds":[{1},{1},{2},{2}],"groundZ":{3}}},"features":[
                 {{"type":"Feature","properties":{{"kind":"building","template":"{0}","label":"frame","rotation":0,"baseZ":{4}}},
                  "geometry":{{"type":"Point","coordinates":[0,0]}}}}]}}
                """, System.Text.Json.JsonEncodedText.Encode(template).ToString(), -extent, extent, -GroundDepth, FrameZOf(assets, template));   // ⭐ CE-3747 (H-6) — baseZ = frameZ
            return TerrainWorldParser.Parse(doc, "frame:" + template, assets);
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
        /// <summary>⭐ CE-3763 ② — the frame's velocity (its <c>SimVelocity.Linear</c>, m/s; zero without one): what a man stepping off it keeps.</summary>
        public Vector3 Velocity;
        /// <summary>⭐ <c>CE-3609</c> (C5) — the frame's OWN doors as this view sees them (index-aligned with <c>Pieces.Local.Doors</c>; <see cref="FrameDoors"/>), or null
        /// (no door entities: the doors as the template authored them).</summary>
        public DoorStates? Doors;
        /// <summary>The template's pieces.</summary>
        public FramePieces Pieces;

        /// <summary>
        /// ⭐⭐ <c>CE-14008</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §18.5) — the POSED runway of a frame whose layout declares one
        /// (<see cref="FramePieces.Runway"/>, CE-14009); null for every other frame. ⭐ It lives HERE, in the per-view per-thread table, and NOT in
        /// the shared <c>TerrainWorld.Runways</c>: those tables are <c>[ThreadStatic]</c>, so one shared mutable runway reposed from several of them
        /// would be written by several threads at once. ⭐ Made once (while the table keeps this entity) and re-posed on every refill — i.e. exactly
        /// when a pose changed, never per asker, so the hot path (<c>Airfields.Table</c>, read every frame per air body) allocates nothing.
        /// </summary>
        public TerrainRunway? Runway;

        /// <summary>The frame's heading (rad, counter-clockwise from the world's +X): where its +X points, level.</summary>
        public readonly float Yaw { get { var x = Vector3.Transform(Vector3.UnitX, Rotation); return MathF.Atan2(x.Y, x.X); } }

        /// <summary>A world point in the frame's coordinates.</summary>
        public readonly Vector3 ToLocal(Vector3 world) => Vector3.Transform(world - Position, Inverse);

        /// <summary>A frame point in world coordinates.</summary>
        public readonly Vector3 ToWorld(Vector3 local) => Position + Vector3.Transform(local, Rotation);

        /// <summary>True when the world box holds <paramref name="world"/> (grown by <paramref name="margin"/>).</summary>
        // ── ⭐⭐ CE-3749 (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md H-7, C-4, C-5, slice B3) — the RAMP: the craft's ramp OPENING given its shape
        //    (OpeningDto hinge / length / width / down°), posed with the frame each fill: a hinged steel slab, its TOP face on the line from the hinge along
        //    (sin a, 0, cos a) in the frame — a = 0 up (closed, a wall across the bow), a = the turn at its progress, stopped where its lip meets the ground
        //    (C-5). ⛔ Not a template piece and not a door entity: every frame reader asks it beside the template's pieces. ──

        /// <summary>1 when this frame carries a shaped ramp.</summary>
        public byte RampOn;
        /// <summary>1 when the ramp is fully DOWN (progress 1): a floor men walk on. Up or part-way it is a wall.</summary>
        public byte RampDown;
        /// <summary>The hinge, in the frame.</summary>
        public Vector3 RampHinge;
        /// <summary>The slab's turn from up: sin a, cos a (a = 0 up, closed).</summary>
        public float RampSin, RampCos;
        /// <summary>⭐ CE-3785 — the way the ramp opens, a unit direction in the frame's plane (forward (1, 0) for the LCM's bow; aft (−1, 0) for a rear ramp).</summary>
        public float RampDirX, RampDirY;

        /// <summary>⭐ CE-3785 — the slab's direction from the hinge at the turn (<paramref name="sin"/>, <paramref name="cos"/>): outward by its sine, up by its cosine.</summary>
        public readonly Vector3 RampOut(float sin, float cos) => new(RampDirX * sin, RampDirY * sin, cos);
        /// <summary>⭐ CE-3785 — across the ramp (its width), in the frame's plane.</summary>
        public readonly Vector3 RampAcross => new(-RampDirY, RampDirX, 0f);
        /// <summary>⭐ CE-3785 — how far <paramref name="local"/> lies OUT from the hinge (along the way the ramp opens), and how far across it.</summary>
        public readonly float RampAlong(Vector3 local) => (local.X - RampHinge.X) * RampDirX + (local.Y - RampHinge.Y) * RampDirY;
        /// <inheritdoc cref="RampAlong"/>
        public readonly float RampSide(Vector3 local) => -(local.X - RampHinge.X) * RampDirY + (local.Y - RampHinge.Y) * RampDirX;
        /// <summary>Its length and width (m).</summary>
        public float RampLength, RampWidth;
        /// <summary>⭐ CE-19038 — 1 when the ramp is a ship's GANGWAY (<see cref="Fdp.Toolkit.Tkb.Domain.OpeningDto.Gangway"/>).</summary>
        public byte RampGangway;

        /// <summary>⭐ CE-3750 (C-7) — 1 when the frame's vehicle has a combat platform: its shell pieces resist by its armour.</summary>
        public byte HasArmour;
        /// <summary>⭐ CE-3750 (C-7) — the vehicle's armour by face (mm RHA, kinetic): front, side, rear, top, bottom — filled with the pose, once per fill.</summary>
        public float ArmourFront, ArmourSide, ArmourRear, ArmourTop, ArmourBottom;

        /// <summary>The armour of face <paramref name="face"/> (the <c>Facing</c> order).</summary>
        public readonly float ArmourOf(int face) => face switch { 0 => ArmourFront, 1 => ArmourSide, 2 => ArmourRear, 3 => ArmourTop, _ => ArmourBottom };

        /// <summary>The slab's thickness (m) — a steel ramp's plate and ribs.</summary>
        public const float RampThickness = 0.12f;

        /// <summary>⭐ CE-3749 — the lowered ramp's floor under the frame point <paramref name="local"/> (its top face's height, in the frame), when it is DOWN.</summary>
        public readonly bool RampFloorAt(Vector3 local, out float z)
        {
            z = 0f;
            if (RampDown == 0 || RampSin < 0.2f) return false;
            float s = RampAlong(local) / RampSin;
            if (s < 0f || s > RampLength || MathF.Abs(RampSide(local)) > RampWidth * 0.5f) return false;
            z = RampHinge.Z + s * RampCos;
            return true;
        }

        /// <summary>⭐ CE-3749 — where the frame segment <paramref name="from"/> → <paramref name="to"/> enters the ramp's slab (<paramref name="t"/> 0..1), and the
        /// face's outward normal there (in the frame).</summary>
        public readonly bool RampSegment(Vector3 from, Vector3 to, out float t, out Vector3 normal)
        {
            t = 0f; normal = default;
            if (RampOn == 0) return false;
            var d = RampOut(RampSin, RampCos);
            var n = RampOut(-RampCos, RampSin);   // the top face's normal (a = 90°: up)
            var across = RampAcross;
            var r0 = from - RampHinge; var r1 = to - RampHinge;
            float t0 = 0f, t1 = 1f; int axis = -1; float sign = 0f;
            // u along the slab [0, L], v across [-W/2, W/2], w through it [-T, 0]
            if (!Clip(Vector3.Dot(r0, d), Vector3.Dot(r1, d), 0f, RampLength, 0, ref t0, ref t1, ref axis, ref sign)) return false;
            if (!Clip(Vector3.Dot(r0, across), Vector3.Dot(r1, across), -RampWidth * 0.5f, RampWidth * 0.5f, 1, ref t0, ref t1, ref axis, ref sign)) return false;
            if (!Clip(Vector3.Dot(r0, n), Vector3.Dot(r1, n), -RampThickness, 0f, 2, ref t0, ref t1, ref axis, ref sign)) return false;
            t = t0;
            normal = axis switch { 0 => d * sign, 1 => across * sign, _ => n * sign };
            return true;
        }

        private static bool Clip(float a, float b, float lo, float hi, int ax, ref float t0, ref float t1, ref int axis, ref float sign)
        {
            float delta = b - a;
            if (MathF.Abs(delta) < 1e-9f) return a >= lo && a <= hi;
            float ta = (lo - a) / delta, tb = (hi - a) / delta;
            float enter = MathF.Min(ta, tb), leave = MathF.Max(ta, tb);
            if (enter > t0) { t0 = enter; axis = ax; sign = delta > 0f ? -1f : 1f; }
            if (leave < t1) t1 = leave;
            return t0 <= t1;
        }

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
            public double Time;   // ⭐ CE-3749 — the sim time of the last fill
            public long FramedAdded = -1;   // ⭐ CE-3425 — ComponentsAddedOf(FramedBuilding) at the last fill (−1: never filled)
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
            // ⭐⭐ CE-3425 — a world with NO framed building stays empty until one is ADDED (the AreaEffectClouds precedent): ⛔ the stamp below is broken by ANY transform written this frame,
            //   so on a node where men move every frame every DoorStates.Of re-filled, walking every entity for none. 📐 1 000 men, CGF trace: Fill 7.1 s of 15 s (as much as the whole utility scorer)
            int framedId = ComponentType<FramedBuilding>.ID;
            if (table.Count == 0 && slot.Repo == repo && ReferenceEquals(assets, slot.Assets) && slot.Stamp.HoldsSinceTaken(repo, typeof(FramedBuilding))
                && repo.ComponentsAddedOf(framedId) == slot.FramedAdded && repo.StructuralChanges == slot.Structural)   // ⭐ CE-2621 — and nothing structural since the fill
                return table;
            double now = repo.HasSingletonUnmanaged<GlobalTime>() ? repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : 0d;
            bool openings = repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.VehicleOpenings>();
            if (ReferenceEquals(assets, slot.Assets) && repo.StructuralChanges == slot.Structural
                && slot.Stamp.Holds(repo, typeof(SimTransform)) && slot.Stamp.Holds(repo, typeof(FramedBuilding))
                && (!repo.IsComponentTypeRegistered<SimVelocity>() || slot.Stamp.Holds(repo, typeof(SimVelocity)))   // ⭐ CE-3763 ② — a frame that stopped (no new pose) has a new velocity
                && (!openings || slot.Stamp.Holds(repo, typeof(Fdp.Toolkit.Behavior.Components.VehicleOpenings)))   // ⭐ CE-3749 — a ramp asked down or up
                && (!table._doored || !repo.IsComponentTypeRegistered<DoorState>() || slot.Stamp.Holds(repo, typeof(DoorState)))   // ⭐ CE-3609 — a frame door opened or shut
                && (!table._doored || !repo.IsComponentTypeRegistered<BuildingDamage>() || slot.Stamp.Holds(repo, typeof(BuildingDamage)))   // ⭐ CE-3609 slice 2 — a frame wall breached
                && (!table._doored || !repo.IsComponentTypeRegistered<WindowDamage>() || slot.Stamp.Holds(repo, typeof(WindowDamage)))   // ⭐ CE-3754 — a frame pane hit
                && !(table._moving && now != slot.Time))   // ⭐ CE-3749 — a ramp turning: its pose moves with sim time
                return table;
            slot.Query ??= repo.Query().With<FramedBuilding>().With<SimTransform>().Build();
            Fill(table, slot.Query, repo, assets);
            slot.Stamp.Take(repo); slot.Structural = repo.StructuralChanges; slot.Assets = assets; slot.Time = now; slot.FramedAdded = repo.ComponentsAddedOf(framedId);
            t_fills++;
            return table;
        }

        /// <summary>⭐ CE-3749 — true while a ramp of this table is still turning (its pose changes with sim time alone, not with a component).</summary>
        private bool _moving;
        private bool _doored;   // ⭐ CE-3609 — a frame of this table has doors of its own

        /// <summary>
        /// ⭐⭐ CE-3749 (H-7, C-5) — the frame's RAMP posed from its type's shaped ramp opening (<see cref="Fdp.Toolkit.Behavior.VehicleOpeningsCatalog"/>) and its replicated
        /// progress (<see cref="Fdp.Toolkit.Behavior.Components.VehicleOpenings"/>, sim time): turned progress × its down angle about the hinge, and STOPPED where its
        /// lip meets the ground under it (C-5: on a beach the lip rests on the sand). No shaped ramp ⇒ none.
        /// </summary>
        private static void PoseRamp(ref FramePose p, ISimulationView view, Entity e, ref bool moving)
        {
            p.RampOn = 0; p.RampDown = 0;
            if (view is not EntityRepository repo || !repo.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(e)
                || !repo.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() || repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is not { } tkb
                || !tkb.TryGetByType(repo.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(e).TkbType, out var type)) return;
            var openings = Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.Of(type);
            int slot = -1;
            for (int i = 0; i < openings.Length; i++) if (openings[i].Kind == Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp && openings[i].LengthM > 0f) { slot = i; break; }
            if (slot < 0) return;
            var ramp = openings[slot];
            double now = repo.HasSingletonUnmanaged<GlobalTime>() ? repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : 0d;
            float progress = Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.RampProgress(repo, e, slot, ramp, now);
            if (progress > 0f && progress < 1f) moving = true;
            float a = progress * ramp.DownDegrees * (MathF.PI / 180f);
            p.RampOn = 1;
            p.RampHinge = new Vector3(ramp.HingeX, ramp.HingeY, ramp.HingeZ);
            float facing = ramp.FacingDegrees * (MathF.PI / 180f);   // ⭐ CE-3785 — the way it opens (0 = forward)
            p.RampDirX = MathF.Cos(facing); p.RampDirY = MathF.Sin(facing);
            p.RampLength = ramp.LengthM; p.RampWidth = ramp.WidthM; p.RampGangway = ramp.Gangway ? (byte)1 : (byte)0;
            // C-5 — the lip stops on the ground (the bed under water, the sand on a beach): the first angle at which it touches
            if (repo.HasSingletonManaged<TerrainWorld>() && repo.GetSingletonManaged<TerrainWorld>() is { } world && a > 0f)
            {
                var pose = p;
                float Gap(float ang)
                {
                    var lip = pose.ToWorld(pose.RampHinge + ramp.LengthM * pose.RampOut(MathF.Sin(ang), MathF.Cos(ang)));
                    return lip.Z - world.GroundHeightAt(lip.X, lip.Y);
                }
                if (Gap(a) < 0f)
                {
                    float lo = 0f, hi = a;
                    for (int k = 0; k < 16; k++) { float mid = 0.5f * (lo + hi); if (Gap(mid) < 0f) hi = mid; else lo = mid; }
                    a = lo;
                }
            }
            p.RampSin = MathF.Sin(a); p.RampCos = MathF.Cos(a);
            p.RampDown = progress >= 1f ? (byte)1 : (byte)0;
        }

        /// <summary>⭐ CE-3750 (C-7) — the frame vehicle's armour by face, from its type's combat platform (the one number the vehicle itself is struck by).</summary>
        private static void PoseArmour(ref FramePose p, ISimulationView view, Entity e)
        {
            p.HasArmour = 0;
            if (view is not EntityRepository repo || Fdp.Toolkit.Combat.CombatTkb.PlatformOf(repo, e) is not { } platform) return;
            p.HasArmour = 1;
            p.ArmourFront = Fdp.Toolkit.Combat.ArmorModel.ArmourFor(platform, Fdp.Toolkit.Combat.Facing.Front, Fdp.Toolkit.Combat.Penetrator.Kinetic);
            p.ArmourSide = Fdp.Toolkit.Combat.ArmorModel.ArmourFor(platform, Fdp.Toolkit.Combat.Facing.Side, Fdp.Toolkit.Combat.Penetrator.Kinetic);
            p.ArmourRear = Fdp.Toolkit.Combat.ArmorModel.ArmourFor(platform, Fdp.Toolkit.Combat.Facing.Rear, Fdp.Toolkit.Combat.Penetrator.Kinetic);
            p.ArmourTop = Fdp.Toolkit.Combat.ArmorModel.ArmourFor(platform, Fdp.Toolkit.Combat.Facing.Top, Fdp.Toolkit.Combat.Penetrator.Kinetic);
            p.ArmourBottom = Fdp.Toolkit.Combat.ArmorModel.ArmourFor(platform, Fdp.Toolkit.Combat.Facing.Bottom, Fdp.Toolkit.Combat.Penetrator.Kinetic);
        }

        /// <summary>⭐ <c>CE-14008</c> — this table's POSED framed runways (empty for every view with no flight deck in it); rebuilt in <see cref="Fill"/>.</summary>
        private TerrainRunway[] _framed = Array.Empty<TerrainRunway>();
        private int _framedCount;
        private IReadOnlyList<TerrainRunway>? _combined, _combinedFor;

        /// <summary>
        /// ⭐⭐ <c>CE-14008</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §21) — <paramref name="terrain"/>'s runways PLUS this view's
        /// framed ones, posed where their ships are now.
        /// <para>⭐ The common case — no flight deck in the view — returns <paramref name="terrain"/>'s own list UNCHANGED, so it costs nothing:
        /// <c>Airfields.Table</c> is read inside the motion step, every frame per air body.</para>
        /// <para>⭐ With a deck present, the combined list is built ONCE PER FILL and handed back to every asker after that (keyed on the terrain
        /// list it was built from, which a world keeps for its life). ⛔ Never per call.</para>
        /// </summary>
        public IReadOnlyList<TerrainRunway> RunwaysWith(IReadOnlyList<TerrainRunway> terrain)
        {
            if (_framedCount == 0) return terrain;
            if (_combined != null && ReferenceEquals(_combinedFor, terrain)) return _combined;
            var list = new List<TerrainRunway>(terrain.Count + _framedCount);
            for (int i = 0; i < terrain.Count; i++) list.Add(terrain[i]);
            for (int i = 0; i < _framedCount; i++) list.Add(_framed[i]);
            _combinedFor = terrain; _combined = list;
            return list;
        }

        private static FramePoses Fill(FramePoses table, EntityQuery query, ISimulationView view, TerrainAssets assets)
        {
            int n = 0;
            table._moving = false;
            table._doored = false;
            foreach (var e in query)
            {
                if (n == table._poses.Length) Array.Resize(ref table._poses, n * 2);   // growth only — never in the steady state
                ref var p = ref table._poses[n++];
                var tr = view.GetComponentRO<SimTransform>(e);
                var pieces = p.Entity == e && p.Pieces != null ? p.Pieces : FramePieces.Of(assets, view.GetComponentRO<FramedBuilding>(e).Template.ToString());
                p.Entity = e;
                p.Pieces = pieces;
                p.Position = tr.Position.AsVector3;
                p.Velocity = view.HasComponent<SimVelocity>(e) ? view.GetComponentRO<SimVelocity>(e).Linear : default;   // ⭐ CE-3763 ②
                Quaternion q = tr.Rotation;
                p.Rotation = q.LengthSquared() > 1e-12f ? Quaternion.Normalize(q) : Quaternion.Identity;   // an unset rotation is level
                p.Inverse = Quaternion.Conjugate(p.Rotation);
                // ⭐⭐ CE-14008 (§18.5) — the framed runway: made once while this slot keeps this entity, re-posed on every refill
                if (pieces.Runway is { } def)
                {
                    if (p.Runway is not { } made || made.Frame != e) p.Runway = new TerrainRunway(def.Label, e, def.LocalA, def.LocalB, def.Width, def.TakeOffRun, def.LandingRun, def.Spots);
                    p.Runway!.Repose(in p);
                }
                else p.Runway = null;
                PoseRamp(ref p, view, e, ref table._moving);
                PoseArmour(ref p, view, e);
                if (pieces.Local.Doors.Count > 0 || pieces.Local.Panels.Count > 0) table._doored = true;
                p.Doors = pieces.Local.Doors.Count > 0 || pieces.Local.Panels.Count > 0 ? FrameDoors.StatesOf(view, e, pieces.Local, p.Doors, ref table._moving) : null;   // ⭐ CE-3609 (C5) — its doors and (slice 2) its breaches
                Box(ref p);
            }
            for (int i = n; i < table.Count; i++) table._poses[i] = default;
            table.Count = n;
            // ⭐ CE-14008 (§21) — this view's framed runways, gathered once per fill; the combined list is dropped so the next asker rebuilds it
            int rc = 0;
            for (int i = 0; i < n; i++) if (table._poses[i].Runway != null) rc++;
            if (rc > table._framed.Length) table._framed = new TerrainRunway[rc];
            int w = 0;
            for (int i = 0; i < n; i++) if (table._poses[i].Runway is { } rw) table._framed[w++] = rw;
            for (int i = w; i < table._framed.Length; i++) table._framed[i] = null!;
            table._framedCount = w;
            table._combined = null; table._combinedFor = null;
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
            if (p.RampOn != 0)   // ⭐ CE-3749 (C-4) — a lowered ramp's outer half lies outside the template: the box grows by its slab, or every reader skips it
            {
                var d = p.RampOut(p.RampSin, p.RampCos); var nrm = p.RampOut(-p.RampCos, p.RampSin);
                for (int c = 0; c < 8; c++)
                {
                    var local = p.RampHinge + ((c & 1) == 0 ? 0f : p.RampLength) * d + ((c & 2) == 0 ? -0.5f : 0.5f) * p.RampWidth * p.RampAcross
                                + ((c & 4) == 0 ? 0f : -FramePose.RampThickness) * nrm;
                    var w = p.ToWorld(local);
                    min = Vector3.Min(min, w); max = Vector3.Max(max, w);
                }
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
