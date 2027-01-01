using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>⭐ <c>CE-3866</c> — one vessel's ORIENTED BOX for the open-water detour (unmanaged; filled once per tick into <see cref="VesselBoxes"/>).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct VesselBox
    {
        /// <summary>The box's centre (terrain local, m).</summary>
        public Vector2 Centre;
        /// <summary>The unit vector along its length.</summary>
        public Vector2 Axis;
        public float HalfLength, HalfWidth;
        /// <summary>Its velocity (m/s): the box is swept along it over the time the mover needs to reach it.</summary>
        public Vector2 Velocity;
        /// <summary>The vessel (never avoided by itself).</summary>
        public Entity Entity;
        /// <summary>⭐ CE-16047 — the height of its base (m); only the land table fills it.</summary>
        public float Z;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3866</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §8.2 ⑧) — THE VESSEL BOXES: one table of oriented boxes, rebuilt ONCE per tick in the
    /// Simulation phase's serial pre-pass (from the tick-start state) and only READ by the movers after it. Grown, never shrunk: 0 B in a steady tick.
    /// </summary>
    public sealed class VesselBoxes
    {
        private VesselBox[] _boxes = new VesselBox[16];

        public int Count { get; private set; }

        public void Clear() => Count = 0;

        public void Add(in VesselBox box)
        {
            if (Count == _boxes.Length) Array.Resize(ref _boxes, _boxes.Length * 2);
            _boxes[Count++] = box;
        }

        public ReadOnlySpan<VesselBox> Boxes => new(_boxes, 0, Count);

        /// <summary>
        /// Refills the table from <paramref name="repo"/>: every vehicle whose centre lies over water (a boat, a ship, an amphibian, a moored barge — never a person), its box by the one
        /// dimensions rule (<c>VehicleCover.DimensionsOf</c>), its yaw and its velocity. ⛔ From a SERIAL phase only. 0 B once grown.
        /// </summary>
        public void Fill(EntityRepository repo, Fdp.Toolkit.Terrain.TerrainWater water)
        {
            Clear();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()) return;
            bool velocity = repo.IsComponentTypeRegistered<SimVelocity>();
            foreach (var e in repo.Query().With<SimTransform>().With<Fdp.Toolkit.Physics.Components.PhysicsCollider>().Build())
            {
                // ⭐ CE-5088 — a BOAT or SHIP too: IsVehicle is the GROUND's rule (a Surface body is not one), so without the second test no ship was ever in the table
                if (!Fdp.Toolkit.Motion.Locomotions.IsVehicle(repo, e)
                    && Fdp.Toolkit.Motion.Locomotions.DomainOf(Fdp.Toolkit.Motion.Locomotions.Of(repo, e)) != Fdp.Toolkit.Motion.MotionDomain.Naval) continue;
                ref readonly var t = ref repo.GetComponentRO<SimTransform>(e);
                var centre = new Vector2(t.Position.X, t.Position.Y);
                if (!water.Contains(centre)) continue;
                ref readonly var collider = ref repo.GetComponentRO<Fdp.Toolkit.Physics.Components.PhysicsCollider>(e);
                var (length, width) = Fdp.Toolkit.Spatial.Eqs.VehicleCover.DimensionsOf(repo, e, in collider);
                float yaw = Fdp.Toolkit.Terrain.TerrainObstacles.Yaw(t.Rotation);
                var v = velocity && repo.HasComponent<SimVelocity>(e) ? repo.GetComponentRO<SimVelocity>(e).Linear : default;
                Add(new VesselBox { Centre = centre, Axis = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)), HalfLength = 0.5f * length, HalfWidth = 0.5f * width,
                                    Velocity = new Vector2(v.X, v.Y), Entity = e });
            }
        }

        /// <summary>
        /// ⭐ <c>CE-16047</c> (Motion Domains §5n) — refills the table with the LAND vehicles that stand (under <paramref name="standingMps"/>): what a person on foot goes round. ⛔ None with a layout men walk in (a deck,
        /// a cabin: its walls and its way aboard are its own, CE-3607), none that rides in another. ⛔ From a SERIAL phase only. 0 B once grown.
        /// </summary>
        public void FillStanding(EntityRepository repo, float standingMps)
        {
            Clear();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()) return;
            _standing = _standingOf == repo && _standing != null ? _standing : repo.Query().With<SimTransform>().With<Fdp.Toolkit.Physics.Components.PhysicsCollider>().Build();
            _standingOf = repo;
            foreach (var e in _standing)
            {
                if (TryStanding(repo, e, standingMps, out var box)) Add(in box);
            }
        }

        /// <summary>⭐ CE-16047 — the one rule: <paramref name="e"/> (with a pose and a collider) is a land vehicle that stands, and its box.</summary>
        private static bool TryStanding(EntityRepository repo, Entity e, float standingMps, out VesselBox box)
        {
            box = default;
            if (Fdp.Toolkit.Motion.Locomotions.IsAircraft(repo, e)) return TryLanded(repo, e, out box);
            if (!Fdp.Toolkit.Motion.Locomotions.IsVehicle(repo, e) || Fdp.Toolkit.Motion.Locomotions.SpeedOf(repo, e) >= standingMps || Fdp.Toolkit.Terrain.TerrainObstacles.IsFramed(repo, e)
                || repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e)) return false;
            ref readonly var t = ref repo.GetComponentRO<SimTransform>(e);
            var (length, width) = Fdp.Toolkit.Spatial.Eqs.VehicleCover.DimensionsOf(repo, e, in repo.GetComponentRO<Fdp.Toolkit.Physics.Components.PhysicsCollider>(e));
            float yaw = Fdp.Toolkit.Terrain.TerrainObstacles.Yaw(t.Rotation);
            box = new VesselBox { Centre = new Vector2(t.Position.X, t.Position.Y), Axis = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)), HalfLength = 0.5f * length, HalfWidth = 0.5f * width, Entity = e, Z = t.Position.Z };
            return true;
        }

        /// <summary>How far an aircraft's nose reaches ahead of its foremost wheel or skid (m).</summary>
        private const float NoseAheadM = 1.5f;

        /// <summary>
        /// ⭐ <c>CE-16047</c> (the user, live: <i>"medic carrying the patient went through the landed helicopter, not around it"</i>) — an aircraft ON THE GROUND, as its BODY stands there: as wide as its wheels or skids, from
        /// its tail to just ahead of its nose. ⛔ Not its type's width, which is the rotor disc or the wings (its doors would lie inside), and none men walk into (a ramp, a deck: their way aboard is their own).
        /// </summary>
        private static bool TryLanded(EntityRepository repo, Entity e, out VesselBox box)
        {
            box = default;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.FlightState>() || !repo.HasComponent<Fdp.Toolkit.Motion.FlightState>(e) || repo.GetComponentRO<Fdp.Toolkit.Motion.FlightState>(e).Airborne != 0
                || Fdp.Toolkit.Terrain.TerrainObstacles.IsFramed(repo, e) || !Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, e, out var type)
                || type.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BodyGeometryDto>() is not { GroundContacts.Count: > 0, Length: > 0f } body || type.GetDescriptor<Fdp.Toolkit.Terrain.DeckLayoutDto>() != null) return false;
            var openings = Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.Of(type);
            for (int i = 0; i < openings.Length; i++) if (openings[i].Kind == Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp) return false;
            float side = 0f, front = 0f;
            for (int i = 0; i < body.GroundContacts.Count; i++) { side = MathF.Max(side, MathF.Abs(body.GroundContacts[i].Y)); front = MathF.Max(front, body.GroundContacts[i].X); }
            front = MathF.Min(front + NoseAheadM, body.Length * 0.5f);
            ref readonly var t = ref repo.GetComponentRO<SimTransform>(e);
            if (repo.IsComponentTypeRegistered<SimVelocity>() && repo.HasComponent<SimVelocity>(e) && repo.GetComponentRO<SimVelocity>(e).Linear.LengthSquared() > 0.36f) return false;   // it taxies
            float yaw = Fdp.Toolkit.Terrain.TerrainObstacles.Yaw(t.Rotation), back = body.Length * 0.5f;
            var axis = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw));
            box = new VesselBox { Centre = new Vector2(t.Position.X, t.Position.Y) + axis * ((front - back) * 0.5f), Axis = axis, HalfLength = (front + back) * 0.5f, HalfWidth = side, Entity = e, Z = t.Position.Z };
            return true;
        }

        [ThreadStatic] private static EntityQuery? t_hulls;
        [ThreadStatic] private static EntityRepository? t_hullsOf;

        /// <summary>⭐ CE-16047 — does <paramref name="point"/> lie in (or within <paramref name="room"/> m of) a land vehicle that stands? For a brain choosing a PLACE for a man; not per frame per man. 0 B once warm.</summary>
        public static bool InStanding(EntityRepository repo, System.Numerics.Vector3 point, float standingMps, float room, Entity except = default)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()) return false;
            if (t_hullsOf != repo) { t_hulls = repo.Query().With<SimTransform>().With<Fdp.Toolkit.Physics.Components.PhysicsCollider>().Build(); t_hullsOf = repo; }
            foreach (var e in t_hulls!)
            {
                if (e == except) continue;
                var d3 = repo.GetComponentRO<SimTransform>(e).Position.AsVector3 - point;
                if (d3.X * d3.X + d3.Y * d3.Y > 400f || MathF.Abs(d3.Z) > 2.5f || !TryStanding(repo, e, standingMps, out var box)) continue;
                var d = new Vector2(point.X, point.Y) - box.Centre;
                if (MathF.Abs(Vector2.Dot(d, box.Axis)) < box.HalfLength + room && MathF.Abs(d.Y * box.Axis.X - d.X * box.Axis.Y) < box.HalfWidth + room) return true;
            }
            return false;
        }

        private EntityQuery? _standing;
        private EntityRepository? _standingOf;
    }

    /// <summary>⭐ <c>CE-3866</c> — a mover's kept detour (its own state; unmanaged): which side of which vessel he is rounding. Cleared when his line is clear.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct OpenWaterDetour
    {
        /// <summary>The vessel the detour began at (<see cref="Entity.Null"/> = none).</summary>
        public Entity Vessel;
        /// <summary>+1 pass with the vessel's cluster on the right (turn left of the line), −1 the other way, 0 none.</summary>
        public sbyte Side;

        public readonly bool Active => Side != 0;

        /// <summary>⭐ CE-3866 — the detour's side kept by the mover's own motion: already turned off its line, it stays on that side (no state of its own —
        /// the velocity is it). Every mover of the one detour uses it (a swimmer, an amphibian, an open-sea ship, CE-5088).</summary>
        public static OpenWaterDetour SideOfMotion(Vector2 line, Vector2 was)
        {
            float cross = line.X * was.Y - line.Y * was.X;
            return new OpenWaterDetour
            {
                Side = was.LengthSquared() > 0.01f && MathF.Abs(cross) > 0.1f * line.Length() * was.Length() ? (sbyte)(cross > 0f ? 1 : -1) : (sbyte)0,
            };
        }
    }

    /// <summary>⭐ <c>CE-3866</c> — who is steering (design §8.2 ⑤): a swimmer and a ship differ only in these figures.</summary>
    public struct Mover
    {
        public Vector2 Position;
        /// <summary>His speed through the water (m/s) — how far a moving box is swept (the time he needs to reach it).</summary>
        public float Speed;
        /// <summary>His own half length / half width (m).</summary>
        public float HalfLength, HalfWidth;
        /// <summary>The room he keeps off a hull (m): a swimmer 1 m, a ship its own (scaled by speed).</summary>
        public float Pad;
        /// <summary>How far a corner is set out beyond the padded box for his turn (m): a swimmer 0.</summary>
        public float TurnRadius;
        /// <summary>How far ahead a box is looked for (m): a swimmer the whole leg, a ship its stopping distance.</summary>
        public float LookAhead;
        /// <summary>His own entity (never avoided).</summary>
        public Entity Self;
        /// <summary>His move's goal, when <see cref="HasGoal"/>: a vessel whose BARE hull holds it is the one he goes aboard — not steered round (his path, its ramp and its walls take him in).</summary>
        public Vector2 Goal;
        public bool HasGoal;
        /// <summary>⭐ CE-5088 — a SHIP under way (a swimmer: false): the point headed for is only an aim far along its way, never a boarding point, so a hull's
        /// pad is kept even when it covers that point; and another hull is swept over the time until they MEET (its closing speed counted), not the time this
        /// one alone would take to reach it — two ships closing would otherwise each find itself inside the other's swept box.</summary>
        public bool Underway;
    }

    /// <summary>⭐ <c>CE-3866</c> — is a point open water for this mover (a corner is never placed off it)?</summary>
    public interface IOpenWater
    {
        bool IsOpen(Vector2 p);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3866</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §8.2 ⑤ ⑥ ⑪) — THE ONE OPEN-WATER DETOUR, shared by a swimmer's step and (terrain OS-R8 /
    /// CE-5088) an open-sea ship's: given where he is, the point he is heading for and the tick's <see cref="VesselBoxes"/>, the point to head for NOW — the point itself
    /// when nothing lies across the line, else the corner round the hull(s): overlapping padded boxes merge into one cluster, each box is swept along its velocity over the
    /// time he needs to reach it, the side is chosen once (the corner nearer his line, on open water) and kept until the line clears. A goal lying inside a box's pad (a
    /// boarding point beside the hull) is tested against the bare hull. Pure; allocation-free.
    /// </summary>
    public static class OpenWaterSteer
    {
        /// <summary>A corner nearer than this (m) counts as reached: the next one along is taken.</summary>
        public const float CornerReachedM = 0.25f;

        /// <summary>How far (m) a corner is set out beyond the padded box.</summary>
        public const float CornerMarginM = 0.5f;

        /// <summary>The most boxes one cluster merges (a moored group); beyond it the rest are met as he nears them.</summary>
        public const int MaxCluster = 16;

        public static Vector2 Heading<TWater>(in Mover m, Vector2 next, VesselBoxes boxes, ref OpenWaterDetour detour, in TWater water) where TWater : struct, IOpenWater
        {
            var all = boxes.Boxes;
            Vector2 line = next - m.Position;
            float len = line.Length();
            if (len < 0.01f || all.IsEmpty) { detour = default; return next; }
            Vector2 dir = line / len;

            // ① the nearest box across the line (swept, padded)
            int first = -1; float firstAt = float.MaxValue;
            float reach = MathF.Min(len, m.LookAhead > 0f ? m.LookAhead : len);
            Span<Quad> quads = stackalloc Quad[MaxCluster];
            for (int i = 0; i < all.Length; i++)
            {
                if ((all[i].Entity == m.Self && !m.Self.IsNull) || Holds(in all[i], in m)) continue;
                var q = QuadOf(in all[i], in m, next);
                if (q.Enter(m.Position, dir, reach, out float t) && t < firstAt) { firstAt = t; first = i; }
            }
            if (first < 0) { detour = default; return next; }

            // ② the cluster: every box whose padded quad overlaps one already in it
            Span<int> members = stackalloc int[MaxCluster];
            int n = 0;
            members[n] = first; quads[n] = QuadOf(in all[first], in m, next); n++;
            for (int k = 0; k < n; k++)
                for (int i = 0; i < all.Length && n < MaxCluster; i++)
                {
                    if ((all[i].Entity == m.Self && !m.Self.IsNull) || Holds(in all[i], in m)) continue;
                    bool have = false;
                    for (int j = 0; j < n; j++) have |= members[j] == i;
                    if (have) continue;
                    var q = QuadOf(in all[i], in m, next);
                    if (!q.Overlaps(in quads[k])) continue;
                    members[n] = i; quads[n] = q; n++;
                }

            // ③ the tangent corner on each side: the corner with the widest bearing off the line
            var left = Tangent(quads[..n], m.Position, dir, +1, in m, out float leftAngle);
            var right = Tangent(quads[..n], m.Position, dir, -1, in m, out float rightAngle);
            bool leftOpen = water.IsOpen(left), rightOpen = water.IsOpen(right);

            // ④ the side: kept while the line is blocked; else the corner nearer the line that is open water
            sbyte side = detour.Side;
            if (side == 0 || (side > 0 && !leftOpen && rightOpen) || (side < 0 && !rightOpen && leftOpen))
                side = leftOpen == rightOpen ? (sbyte)(leftAngle <= rightAngle ? 1 : -1) : (sbyte)(leftOpen ? 1 : -1);
            detour.Side = side;
            detour.Vessel = all[first].Entity;
            return side > 0 ? left : right;
        }

        /// <summary>Is the mover's goal on this vessel (inside its bare hull)?</summary>
        private static bool Holds(in VesselBox b, in Mover m)
        {
            if (!m.HasGoal) return false;
            var d = m.Goal - b.Centre;
            return MathF.Abs(Vector2.Dot(d, b.Axis)) < b.HalfLength && MathF.Abs(d.Y * b.Axis.X - d.X * b.Axis.Y) < b.HalfWidth;
        }

        /// <summary>The corner of the cluster with the widest bearing to <paramref name="side"/> of the line (+1 left), ignoring the corner he stands at.</summary>
        private static Vector2 Tangent(ReadOnlySpan<Quad> quads, Vector2 from, Vector2 dir, int side, in Mover m, out float angle)
        {
            float best = float.MinValue; Vector2 corner = from + dir;
            for (int k = 0; k < quads.Length; k++)
                for (int c = 0; c < 4; c++)
                {
                    var p = quads[k].Corner(c, CornerMarginM + m.TurnRadius);
                    var to = p - from;
                    if (to.LengthSquared() < CornerReachedM * CornerReachedM) continue;
                    float bearing = side * MathF.Atan2(dir.X * to.Y - dir.Y * to.X, Vector2.Dot(dir, to));
                    if (bearing > best) { best = bearing; corner = p; }
                }
            angle = MathF.Abs(best);
            return corner;
        }

        /// <summary>A vessel's padded, swept box for this mover: the pad and his own size added all round, lengthened along its motion over the time he needs to reach it;
        /// a goal inside the padded box (a boarding point beside the hull) takes the bare hull instead (§8.2 ⑥).</summary>
        private static Quad QuadOf(in VesselBox b, in Mover m, Vector2 next)
        {
            var side = new Vector2(-b.Axis.Y, b.Axis.X);
            float grow = m.Pad + m.HalfWidth;
            var q = new Quad { Centre = b.Centre, Axis = b.Axis, Half = new Vector2(b.HalfLength + grow, b.HalfWidth + grow) };
            if (!m.Underway && q.Contains(next))
            {
                q.Half = new Vector2(b.HalfLength + m.HalfWidth, b.HalfWidth + m.HalfWidth);   // his own size still keeps him off it
                if (q.Contains(next)) q.Half = new Vector2(b.HalfLength, b.HalfWidth);
            }
            if (b.Velocity != Vector2.Zero)
            {
                float apart = Vector2.Distance(m.Position, b.Centre);
                float closing = m.Underway && apart > 0.1f ? MathF.Max(0f, Vector2.Dot(b.Velocity, (m.Position - b.Centre) / apart)) : 0f;
                float t = apart / (MathF.Max(0.1f, m.Speed) + closing);
                t = MathF.Min(t, 60f);
                var sweep = b.Velocity * t;
                float along = Vector2.Dot(sweep, b.Axis), across = Vector2.Dot(sweep, side);
                q.Centre += b.Axis * (along * 0.5f) + side * (across * 0.5f);
                q.Half += new Vector2(MathF.Abs(along) * 0.5f, MathF.Abs(across) * 0.5f);
            }
            return q;
        }

        /// <summary>An oriented rectangle: centre, unit axis, half extents along the axis and across it.</summary>
        private struct Quad
        {
            public Vector2 Centre, Axis, Half;

            private readonly Vector2 Local(Vector2 p) { var d = p - Centre; return new Vector2(Vector2.Dot(d, Axis), d.Y * Axis.X - d.X * Axis.Y); }

            public readonly bool Contains(Vector2 p) { var l = Local(p); return MathF.Abs(l.X) < Half.X && MathF.Abs(l.Y) < Half.Y; }

            public readonly Vector2 Corner(int i, float margin)
            {
                float x = (i & 1) == 0 ? -(Half.X + margin) : Half.X + margin;
                float y = (i & 2) == 0 ? -(Half.Y + margin) : Half.Y + margin;
                return Centre + Axis * x + new Vector2(-Axis.Y, Axis.X) * y;
            }

            /// <summary>Does the ray from <paramref name="from"/> along <paramref name="dir"/> enter the rectangle within <paramref name="reach"/>? Inside it already: at 0.</summary>
            public readonly bool Enter(Vector2 from, Vector2 dir, float reach, out float t)
            {
                var o = Local(from);
                var d = new Vector2(Vector2.Dot(dir, Axis), dir.Y * Axis.X - dir.X * Axis.Y);
                float t0 = 0f, t1 = reach;
                t = 0f;
                if (!Slab(o.X, d.X, Half.X, ref t0, ref t1) || !Slab(o.Y, d.Y, Half.Y, ref t0, ref t1)) return false;
                t = t0;
                return true;
            }

            private static bool Slab(float o, float d, float half, ref float t0, ref float t1)
            {
                if (MathF.Abs(d) < 1e-6f) return MathF.Abs(o) < half;
                float a = (-half - o) / d, b = (half - o) / d;
                if (a > b) (a, b) = (b, a);
                t0 = MathF.Max(t0, a); t1 = MathF.Min(t1, b);
                return t0 < t1;
            }

            /// <summary>Do two rectangles overlap (separating axes: each one's two)?</summary>
            public readonly bool Overlaps(in Quad o)
                => !Separated(in o, Axis) && !Separated(in o, new Vector2(-Axis.Y, Axis.X)) && !Separated(in o, o.Axis) && !Separated(in o, new Vector2(-o.Axis.Y, o.Axis.X));

            private readonly bool Separated(in Quad o, Vector2 axis)
                => MathF.Abs(Vector2.Dot(o.Centre - Centre, axis)) > Radius(axis) + o.Radius(axis);

            private readonly float Radius(Vector2 axis)
                => Half.X * MathF.Abs(Vector2.Dot(Axis, axis)) + Half.Y * MathF.Abs(Vector2.Dot(new Vector2(-Axis.Y, Axis.X), axis));
        }
    }
}
