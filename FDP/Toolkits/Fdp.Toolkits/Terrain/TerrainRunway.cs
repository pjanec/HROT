using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Core;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-13133</c> (AF-1, AF-16; 📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §16a) — ONE runway of a merged world: its two thresholds in CANONICAL order (<see cref="A"/> has the smaller X,
    /// then the smaller Y — AF-18, the order that names it), its width and everything derived from them: the strip, the two pads and their parking spots. The strip and the pads lie on ONE plane that is level across and
    /// falls at most <see cref="MaxGradient"/> along (<see cref="HeightAt"/>). Built once with the world and immutable; every member is allocation-free.
    /// <para>⭐ An END is 0 (a plane rolls from A toward B) or 1 (from B toward A). The pads lie on the RIGHT of A→B, one inward from each threshold — clear of the approach and the climb-out (§12a B4).</para>
    /// </summary>
    public sealed class TerrainRunway
    {
        /// <summary>The strip's steepest longitudinal gradient (§12a C2).</summary>
        public const float MaxGradient = 0.015f;
        public const float DefaultWidth = 45f, MinWidth = 10f, MinLength = 300f;
        /// <summary>A pad: its length along the strip, its depth from the strip's edge; the taxi lane's and the parking row's distance from that edge; a spot's pitch along the row (m).</summary>
        public const float PadLength = 160f, PadDepth = 65f, LaneOffset = 17.5f, SpotOffset = 45f, SpotPitch = 25f;
        /// <summary>AF-18 — two thresholds within this of a runway's own name it (m).</summary>
        public const float MatchDistance = 5f;

        public string Label { get; }
        public Vector3 A { get; private set; }
        public Vector3 B { get; private set; }
        public float Width { get; }
        public float Length { get; }
        /// <summary>The unit direction A→B.</summary>
        public Vector2 Along { get; private set; }
        /// <summary>The unit direction from the centreline toward the pads (right of A→B).</summary>
        public Vector2 PadSide { get; private set; }

        /// <summary>
        /// ⭐⭐ <c>CE-14008</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R5, §18) — the moving building this runway BELONGS to
        /// (a carrier's flight deck), or <see cref="Entity.Null"/> for a runway of the terrain. A framed runway's thresholds are its frame's
        /// LOCAL ones, turned into world points by <see cref="Repose"/> once a tick.
        /// </summary>
        public Entity Frame { get; }

        /// <summary>The thresholds in the FRAME's coordinates (a framed runway only); <see cref="Repose"/> turns them into <see cref="A"/> / <see cref="B"/>.</summary>
        private readonly Vector3 _localA, _localB;
        /// <summary>This runway's pad length: <see cref="PadLength"/>, or half a short strip.</summary>
        public float PadRun { get; private set; }
        public int SpotsPerPad { get; private set; }

        /// <summary>
        /// ⭐⭐ <c>CE-14012</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §9, R-14001) — THE LENGTH RULE: the run this strip MAKES
        /// AVAILABLE for a take-off (m), which ashore is simply its <see cref="Length"/>. A carrier declares far more than she has: her CATAPULT is
        /// worth that much deck. ⭐ So the ONE acceptance rule (<c>Airfields.LongEnoughToTakeOff</c>) needs no second set of numbers for decks, and
        /// the aircraft type is untouched — the same jet needs 1 800 m ashore and launches from 310 m afloat, because the RUNWAY said so.
        /// 🔒 User, <c>2026-12-23</c>: <i>"could be a simplification, does not need to be high fidelity"</i>.
        /// </summary>
        public float TakeOffRunAvailable { get; private set; }

        /// <summary>⭐⭐ <c>CE-14012</c> — the same for a landing: ashore its <see cref="Length"/>, on a deck what her ARRESTOR WIRE is worth.</summary>
        public float LandingRunAvailable { get; private set; }

        /// <summary>
        /// ⭐⭐ <c>CE-14008</c> (§18) — a runway that BELONGS TO A MOVING BUILDING: <paramref name="localA"/> / <paramref name="localB"/> are its
        /// thresholds in <paramref name="frame"/>'s coordinates, and <see cref="Repose"/> puts them in the world once a tick.
        /// ⭐ It is otherwise an ordinary <see cref="TerrainRunway"/> — every consumer (the EQS generators, the claim, <c>ReturnToBase</c>, the
        /// length rules, the editor's warnings) keeps taking one and needs no change (SA-R5).
        /// </summary>
        public TerrainRunway(string label, Entity frame, Vector3 localA, Vector3 localB, float width, float takeOffRun = 0f, float landingRun = 0f,
                             Vector3[]? localSpots = null)
            : this(label, localA, localB, width)
        {
            if (localSpots is { Length: > 0 }) { _localSpots = localSpots; _deckSpots = new Vector3[localSpots.Length]; }
            if (takeOffRun > 0f) TakeOffRunAvailable = takeOffRun;
            if (landingRun > 0f) LandingRunAvailable = landingRun;
            Frame = frame;
            _localA = localA; _localB = localB;
            // ⭐⭐ CE-14021 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §18.6) — A FRAMED RUNWAY DECLARES A STRIP AND NOTHING ELSE.
            //   📐 The pads are land-airfield sized (PadDepth 65 m from the strip's edge, a spot 45 m out) and lie RIGHT of A→B. A carrier's deck
            //   is 330 × 85 m — half-width 42.3 m — with her ISLAND on that same side, so an inherited pad hangs 23 m over the water, its near end
            //   runs through the island, and every parking spot sits IN THE SEA. ⇒ no pad, no spot: FindParkingSpots answers nothing for a framed
            //   runway BY CONSTRUCTION, and deck parking is CE-14013's (deck spotting) — a different problem with different numbers, not these
            //   pads with a smaller offset.
            PadRun = 0f;
            SpotsPerPad = 0;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-14008</c> (§18.2) — put this framed runway where its frame is NOW. Only the POSE-DEPENDENT members move
        /// (<see cref="A"/>, <see cref="B"/>, <see cref="Along"/>, <see cref="PadSide"/>); <see cref="Length"/>, <see cref="PadRun"/>,
        /// <see cref="SpotsPerPad"/> and <see cref="Width"/> are invariant under a rigid frame and stay exactly as built — so every derived member
        /// (<see cref="ToLocal"/>, <see cref="At"/>, <see cref="HeightAt"/>, <see cref="OnStrip"/>, <see cref="OnPad"/>, <see cref="Spot"/>,
        /// <see cref="Threshold"/>, <see cref="Heading"/>) is correct again with no further work.
        /// <para>⛔ Called ONCE A TICK from the serial pre-pass that builds <see cref="FramePoses"/> — never per asker: <c>Airfields.Table</c> is
        /// read inside the motion step, every frame per air body (<c>FixedWingModel.Airfield.cs:43</c>, <c>AirMotionSystem.cs:225</c>), so a posed
        /// runway built per call would allocate on the hot path (R-2084). Reposing before any reader runs also keeps the immutability that mattered:
        /// a reader still sees one unchanging runway for the whole of its solve.</para>
        /// <para>⚠ A runway of the TERRAIN (<see cref="Frame"/> null) is never reposed; calling this on one does nothing.</para>
        /// </summary>
        /// <summary>⭐⭐ <c>CE-14013</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §31) — her PARKING SPOTS, posed where she lies now; empty
        /// for a land runway, which uses its pads instead. ⛔ A framed runway has no pads (CE-14021), so these are a deck's ONLY parking.</summary>
        public System.ReadOnlySpan<Vector3> DeckSpots => _deckSpots is null ? default : _deckSpots.AsSpan(0, _deckSpots.Length);
        private readonly Vector3[]? _localSpots;
        private readonly Vector3[]? _deckSpots;

        public void Repose(in FramePose pose)
        {
            if (Frame.IsNull) return;
            if (_localSpots is { } ls && _deckSpots is { } ds)
                for (int i = 0; i < ls.Length; i++) ds[i] = pose.ToWorld(ls[i]);   // ⭐ R-2084: in place, no allocation per fill
            A = pose.ToWorld(_localA);
            B = pose.ToWorld(_localB);
            var d = new Vector2(B.X - A.X, B.Y - A.Y);
            float len = d.Length();
            Along = len > 1e-6f ? d / len : Along;   // a deck tilted on its beam ends shortens the PLAN projection, never the runway
            PadSide = new Vector2(Along.Y, -Along.X);
        }

        public TerrainRunway(string label, Vector3 a, Vector3 b, float width)
        {
            Label = label; A = a; B = b; Width = width;
            var d = new Vector2(b.X - a.X, b.Y - a.Y);
            Length = d.Length();
            Along = Length > 0f ? d / Length : Vector2.UnitX;
            PadSide = new Vector2(Along.Y, -Along.X);
            PadRun = MathF.Min(PadLength, Length * 0.5f);
            SpotsPerPad = (int)MathF.Floor(PadRun / SpotPitch);
            TakeOffRunAvailable = Length; LandingRunAvailable = Length;   // ⭐ CE-14012 — ashore, the run available IS the strip
        }

        public float HalfWidth => Width * 0.5f;
        public Vector3 Threshold(int end) => end == 0 ? A : B;
        /// <summary>The direction a plane using <paramref name="end"/> rolls and lands.</summary>
        public Vector2 Heading(int end) => end == 0 ? Along : -Along;

        /// <summary><paramref name="p"/> in the runway's frame: X along from A, Y across toward the pads.</summary>
        public Vector2 ToLocal(Vector2 p)
        {
            var d = p - new Vector2(A.X, A.Y);
            return new Vector2(Vector2.Dot(d, Along), Vector2.Dot(d, PadSide));
        }

        /// <summary>The world point <paramref name="along"/> m from A and <paramref name="across"/> m toward the pads, on the runway's plane.</summary>
        public Vector3 At(float along, float across)
        {
            var p = new Vector2(A.X, A.Y) + Along * along + PadSide * across;
            return new Vector3(p.X, p.Y, HeightAlong(along));
        }

        /// <summary>The plane's height at <paramref name="p"/> (level across, straight along).</summary>
        public float HeightAt(Vector2 p) => HeightAlong(ToLocal(p).X);
        private float HeightAlong(float along) => Length > 0f ? A.Z + (B.Z - A.Z) * (along / Length) : A.Z;

        /// <summary>Is <paramref name="p"/> on the strip (grown by <paramref name="margin"/>)?</summary>
        public bool OnStrip(Vector2 p, float margin = 0f)
        {
            var l = ToLocal(p);
            return l.X >= -margin && l.X <= Length + margin && MathF.Abs(l.Y) <= HalfWidth + margin;
        }

        /// <summary>Is <paramref name="p"/> on a pad (grown by <paramref name="margin"/>)?</summary>
        public bool OnPad(Vector2 p, float margin = 0f) => PadOf(p, margin) >= 0;

        /// <summary>The end whose pad holds <paramref name="p"/>, −1 for none.</summary>
        public int PadOf(Vector2 p, float margin = 0f)
        {
            var l = ToLocal(p);
            if (l.Y < HalfWidth - margin || l.Y > HalfWidth + PadDepth + margin) return -1;
            if (l.X >= -margin && l.X <= PadRun + margin) return 0;
            return l.X >= Length - PadRun - margin && l.X <= Length + margin ? 1 : -1;
        }

        /// <summary>On the strip or a pad: the paved ground an aircraft may roll on.</summary>
        public bool OnPaved(Vector2 p, float margin = 0f) => OnStrip(p, margin) || OnPad(p, margin);

        /// <summary>Parking spot <paramref name="k"/> (0 … <see cref="SpotsPerPad"/> − 1, outward from the threshold) of <paramref name="end"/>'s pad, on the ground.</summary>
        public Vector3 Spot(int end, int k)
        {
            float s = (k + 0.5f) * SpotPitch;
            return At(end == 0 ? s : Length - s, HalfWidth + SpotOffset);
        }

        /// <summary>AF-18 — is this the runway named by the two thresholds (either order, within <see cref="MatchDistance"/>)?</summary>
        public bool Matches(Vector2 p, Vector2 q)
        {
            const float d2 = MatchDistance * MatchDistance;
            var a = new Vector2(A.X, A.Y); var b = new Vector2(B.X, B.Y);
            return (Vector2.DistanceSquared(a, p) <= d2 && Vector2.DistanceSquared(b, q) <= d2) || (Vector2.DistanceSquared(a, q) <= d2 && Vector2.DistanceSquared(b, p) <= d2);
        }

        /// <summary>True when <paramref name="p"/> comes before <paramref name="q"/> in the canonical order.</summary>
        public static bool Before(Vector2 p, Vector2 q) => p.X != q.X ? p.X < q.X : p.Y < q.Y;

        /// <summary>The rectangles of the strip and the two pads (counter-clockwise).</summary>
        public IReadOnlyList<Vector2[]> Areas()
        {
            float h = HalfWidth;
            return new[] { Rect(0f, Length, -h, h), Rect(0f, PadRun, h, h + PadDepth), Rect(Length - PadRun, Length, h, h + PadDepth) };
        }

        private Vector2[] Rect(float x0, float x1, float y0, float y1)
        {
            Vector2 P(float x, float y) { var v = At(x, y); return new Vector2(v.X, v.Y); }
            return new[] { P(x0, y1), P(x1, y1), P(x1, y0), P(x0, y0) };   // the pad side is the RIGHT, so this order is counter-clockwise
        }

        /// <summary>
        /// The plane a strip between <paramref name="p"/> and <paramref name="q"/> gets: the least-squares line of the natural ground along the centreline (every 10 m), its slope held to <see cref="MaxGradient"/> about
        /// the same mean — the least earth moved. + − × ÷ √ only (V-10), millimetres.
        /// </summary>
        public static TerrainRunway Fit(string label, Vector2 p, Vector2 q, float width, Func<float, float, float> groundAt)
        {
            if (!Before(p, q)) (p, q) = (q, p);
            float len = Vector2.Distance(p, q);
            int n = Math.Max(2, (int)MathF.Ceiling(len / 10f) + 1);
            double sum = 0, sumT = 0, sumTT = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)(n - 1) - 0.5;
                var at = p + (q - p) * (i / (float)(n - 1));
                double z = groundAt(at.X, at.Y);
                sum += z; sumT += t * z; sumTT += t * t;
            }
            double mean = sum / n, rise = sumT / sumTT, most = MaxGradient * len;
            rise = Math.Clamp(rise, -most, most);
            float za = (float)Math.Round(mean - rise * 0.5, 3), zb = (float)Math.Round(mean + rise * 0.5, 3);
            return new TerrainRunway(label, new Vector3(p, za), new Vector3(q, zb), width);
        }
    }

    public static partial class FeatureExpander
    {
        /// <summary>
        /// ⭐⭐ <c>CE-13133</c> (AF-16) — a RUNWAY: <paramref name="points"/>' first and last point are its thresholds, <paramref name="width"/> its width (0 = 45 m). Seven parts: <c>runway</c> (the table's row), then for the
        /// strip and each pad a <c>ground</c> part of mode <c>grade</c> (one plane under all three, so no step between them) and a <c>paved</c> surface.
        /// </summary>
        private static IReadOnlyList<JsonObject> Runway(string key, IReadOnlyList<Vector2> points, float width, uint order, TerrainWorld baseWorld, string where)
        {
            if (points.Count < 2) throw new ArgumentException($"[Terrain] {where}: a runway needs its two thresholds (got {points.Count} point(s)).");
            static Vector2 Mm(Vector2 v) => new((float)Math.Round(v.X, 3), (float)Math.Round(v.Y, 3));
            var p = Mm(points[0]); var q = Mm(points[points.Count - 1]);
            if (width <= 0f) width = TerrainRunway.DefaultWidth;
            if (width < TerrainRunway.MinWidth) throw new ArgumentException($"[Terrain] {where}: a runway is at least {TerrainRunway.MinWidth} m wide.");
            if (Vector2.Distance(p, q) < TerrainRunway.MinLength) throw new ArgumentException($"[Terrain] {where}: a runway is at least {TerrainRunway.MinLength} m long.");
            var r = TerrainRunway.Fit(key, p, q, width, baseWorld.GroundHeightAt);
            JsonObject Axis(JsonObject props)
            {
                props["zA"] = Round(r.A.Z); props["zB"] = Round(r.B.Z);
                return props;
            }
            var parts = new List<JsonObject>(7)
            {
                Feature(Axis(new JsonObject { ["kind"] = "runway", ["width"] = Round(width), ["label"] = key + "/0" }),
                        new JsonObject { ["type"] = "LineString", ["coordinates"] = new JsonArray(new JsonArray(Round(r.A.X), Round(r.A.Y)), new JsonArray(Round(r.B.X), Round(r.B.Y))) }),
            };
            int i = 1;
            foreach (var area in r.Areas())
            {
                var ground = Ground($"{key}/{i++}", "grade", 0f, order, area, where);
                var props = Axis((JsonObject)ground["properties"]!);
                props["axis"] = new JsonArray(Round(r.A.X), Round(r.A.Y), Round(r.B.X), Round(r.B.Y));
                parts.Add(ground);
                parts.Add(Area("paved", $"{key}/{i++}", area, null, where));
            }
            return parts;
        }
    }
}
