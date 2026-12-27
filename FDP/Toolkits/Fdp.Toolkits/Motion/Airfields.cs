using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.World;

namespace Fdp.Toolkit.Motion
{
    /// <summary>⭐ CE-13135…13137 (📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §16c) — where a plane is in its use of a runway. None = flying its order, or parked (<c>FlightState.Airborne</c> says which).</summary>
    public enum FieldStage : byte { None, Taxi, HoldShort, LineUp, Roll, ClimbOut, Join, GateHold, Final, Rollout, TaxiIn, Pivot, GoAround }

    /// <summary>⭐ CE-13135 — a plane's runway procedure on its motion node (<c>FixedWingModel.OnField</c>): the stage, the runway end, the spot, the join's curve. Unmanaged and recorded; never saved, never on the wire. Added once with its final value
    /// and kept (stage None between uses).</summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.FieldProcedure)]
    [DataPolicy(DataPolicy.NoPreview | DataPolicy.NoScenario)]
    public struct FieldProcedure
    {
        public FieldStage Stage;
        /// <summary>The step of a taxi (<c>FixedWingModel</c>); the shape of the join (<see cref="JoinCurve"/>).</summary>
        public byte Leg, Shape;
        /// <summary>The runway was named by the order (or its route holds for clearance): wait for <c>ReleaseHold</c>.</summary>
        [MarshalAs(UnmanagedType.I1)] public bool Waits;
        /// <summary>The climb-out ended: a route order needs a path from here.</summary>
        [MarshalAs(UnmanagedType.I1)] public bool Replan;
        /// <summary>The order being served; the order that is finished (parked after it, or refused) and must not start again; the order the landing belongs to.</summary>
        public uint IntentId, DoneIntent, LandIntent;
        /// <summary>The threshold in use (it names the runway and the end) and the parking spot (0, 0, 0 = none given).</summary>
        public WorldPoint Threshold, Spot;
        public float Speed;
        /// <summary>Where along the runway the taxi began (m from A); how far along the join or the gate circle it is (m).</summary>
        public float TaxiFrom, Run;
        public Angle Pitch, Roll;
        /// <summary>The join: where it began, in which direction, its first arc, straight and last arc (m) and the arcs' radius.</summary>
        public Vector2 JoinFrom, JoinDir;
        public float Arc1, Straight, Arc2, Radius;
    }

    /// <summary>
    /// ⭐ CE-13136 / CE-13137 (§12a B8, as built §16c) — what this plane DID on runways: the count, speed and place of its lift-offs and touchdowns, and its go-arounds. The scenario rows, sounds and a report read it. Unmanaged, recorded; never saved.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.RunwayLog)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct RunwayLog
    {
        public int LiftOffs, Touchdowns, GoArounds;
        public float LiftOffSpeed, TouchdownSpeed;
        public WorldPoint LiftOffPoint, TouchdownPoint;
    }

    /// <summary>⭐ CE-13137 — the shortest curve of one arc, a straight and one arc (Dubins' four CSC words) from a pose to a pose at one turn radius: how a plane joins the final approach exactly on its line. Pure, allocation-free.</summary>
    public static class JoinCurve
    {
        private const float Tau = 2f * MathF.PI;
        /// <summary>The turn directions of word <paramref name="shape"/> (+1 = left): 0 LSL · 1 RSR · 2 LSR · 3 RSL.</summary>
        public static (float First, float Last) Turns(byte shape) => (shape is 0 or 2 ? 1f : -1f, shape is 0 or 3 ? 1f : -1f);

        public static float Plan(Vector2 from, Vector2 dir, Vector2 to, Vector2 toDir, float radius, out byte shape, out float arc1, out float straight, out float arc2)
        {
            var line = to - from;
            float d = line.Length() / radius, th = d > 1e-6f ? MathF.Atan2(line.Y, line.X) : 0f;
            float a = Mod(MathF.Atan2(dir.Y, dir.X) - th), b = Mod(MathF.Atan2(toDir.Y, toDir.X) - th);
            float sa = MathF.Sin(a), ca = MathF.Cos(a), sb = MathF.Sin(b), cb = MathF.Cos(b), cab = MathF.Cos(a - b);
            float best = float.MaxValue; shape = 0; arc1 = straight = arc2 = 0f;
            for (byte w = 0; w < 4; w++)
            {
                float pp = w switch
                {
                    0 => 2f + d * d - 2f * cab + 2f * d * (sa - sb),
                    1 => 2f + d * d - 2f * cab + 2f * d * (sb - sa),
                    2 => -2f + d * d + 2f * cab + 2f * d * (sa + sb),
                    _ => -2f + d * d + 2f * cab - 2f * d * (sa + sb),
                };
                if (pp < 0f) continue;
                float p = MathF.Sqrt(pp), t, q;
                switch (w)
                {
                    case 0: { float m = MathF.Atan2(cb - ca, d + sa - sb); t = Mod(m - a); q = Mod(b - m); break; }
                    case 1: { float m = MathF.Atan2(ca - cb, d - sa + sb); t = Mod(a - m); q = Mod(m - b); break; }
                    case 2: { float m = MathF.Atan2(-ca - cb, d + sa + sb) - MathF.Atan2(-2f, p); t = Mod(m - a); q = Mod(m - b); break; }
                    default: { float m = MathF.Atan2(ca + cb, d - sa - sb) - MathF.Atan2(2f, p); t = Mod(a - m); q = Mod(b - m); break; }
                }
                float len = (t + p + q) * radius;
                if (len >= best) continue;
                best = len; shape = w; arc1 = t * radius; straight = p * radius; arc2 = q * radius;
            }
            return best;
        }

        /// <summary>The place, heading (radians) and curvature <paramref name="s"/> m along the curve.</summary>
        public static void Sample(Vector2 from, Vector2 dir, float radius, byte shape, float arc1, float straight, float arc2, float s, out Vector2 at, out float yaw, out float curvature)
        {
            var (first, last) = Turns(shape);
            at = from; yaw = MathF.Atan2(dir.Y, dir.X);
            float l = MathF.Min(s, arc1); Advance(ref at, ref yaw, first, radius, l); curvature = first / radius;
            if (s <= arc1) return;
            l = MathF.Min(s - arc1, straight); at += new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)) * l; curvature = 0f;
            if (s <= arc1 + straight) return;
            Advance(ref at, ref yaw, last, radius, MathF.Min(s - arc1 - straight, arc2)); curvature = last / radius;
        }

        private static void Advance(ref Vector2 at, ref float yaw, float side, float radius, float length)
        {
            float to = yaw + side * length / radius;
            at += new Vector2(MathF.Sin(to) - MathF.Sin(yaw), MathF.Cos(yaw) - MathF.Cos(to)) * (radius * side);
            yaw = to;
        }

        private static float Mod(float v) { v %= Tau; if (v < 0f) v += Tau; return v > Tau - 1e-3f ? 0f : v; }
    }

    /// <summary>⭐ CE-13135 — the motion node's reads of the runway table (AF-16) and of who is on a runway now.</summary>
    public static class Airfields
    {
        /// <summary>A plane, or a route's end, this close to a runway's paved ground uses it (m).</summary>
        public const float NearM = 300f;
        /// <summary>A flying body lower than this over a strip is on it (m).</summary>
        public const float LowM = 10f;

        /// <summary>⭐⭐ <c>CE-14008</c> (§21) — the terrain's runways PLUS the view's FRAMED ones (a carrier's flight deck), posed where their ships are now. ⭐ A view with no deck gets the terrain's own list, unchanged and free.</summary>
        public static IReadOnlyList<TerrainRunway> Table(IWorldQuery? world)
            => world is not TerrainWorldQuery q ? Array.Empty<TerrainRunway>()
               : q.Doors?.Frames is { } frames ? frames.RunwaysWith(q.World.Runways) : q.World.Runways;

        /// <summary>
        /// ⭐⭐⭐ <c>CE-14015</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §27) — RE-ANCHOR a runway handle onto its CURRENT pose.
        /// <para>🔒 A runway's identity across this whole system is its TWO WORLD ENDPOINTS, matched within 5 m: <c>RunwayClaims.On</c> decides two
        /// claims are the same runway that way, and a plane recognises its OWN claim that way. ⛔ That is a key sized for something that never
        /// moves — a carrier at 8 m/s leaves it in 0.63 s, at 30 kn in 0.33 s.</para>
        /// <para>⛔ Asking the EQS more often does NOT cure it and makes it worse: every answer is a different point, so a plane stops recognising
        /// its own claim (and re-picks the named end, which it must never do), and two planes that asked a second apart believe they are on
        /// different runways and both claim the deck. ⭐ So instead every holder re-anchors each tick onto the SAME posed object and they CONVERGE.</para>
        /// ⚠ A stopgap, not the cure: the cure is to hold the handle frame-relative, as <c>Aboard</c> does (§27.3). It holds while the deck moves
        /// less than <see cref="TerrainRunway.MatchDistance"/> between two reads — 0.5 m at 30 kn and 30 Hz.
        /// </summary>
        /// <returns>True when the pair named a runway of the live table (and <paramref name="a"/>/<paramref name="b"/> now hold its current ends).</returns>
        public static bool ReAnchor(EntityRepository world, ref Vector3 a, ref Vector3 b)
        {
            if (!Resolve(world, a, b, out var r) || r is null) return false;
            bool flipped = Vector2.DistanceSquared(new Vector2(r.A.X, r.A.Y), new Vector2(b.X, b.Y))
                         < Vector2.DistanceSquared(new Vector2(r.A.X, r.A.Y), new Vector2(a.X, a.Y));
            a = flipped ? r.B : r.A; b = flipped ? r.A : r.B;   // ⭐ keep the caller's order: its claim and its named end depend on it
            return true;
        }

        /// <summary>⭐ <c>CE-14024</c> (§28) — the LIVE runway a world pair names, deck or field (within <see cref="TerrainRunway.MatchDistance"/>); its
        /// <see cref="TerrainRunway.Frame"/> is the ship, null ashore. ⭐ The one table lookup, shared by <see cref="ReAnchor"/> and the claim.</summary>
        public static bool Resolve(EntityRepository world, Vector3 a, Vector3 b, out TerrainRunway? runway)
        {
            runway = null;
            if (!world.HasSingletonManaged<TerrainWorld>()) return false;
            var terrain = world.GetSingletonManaged<TerrainWorld>();
            if (terrain is null) return false;
            var frames = Fdp.Toolkit.Terrain.DoorStates.Of(world, terrain).Frames;
            var table = frames is null ? terrain.Runways : frames.RunwaysWith(terrain.Runways);
            if (table is null) return false;
            var p = new Vector2(a.X, a.Y); var q = new Vector2(b.X, b.Y);
            for (int i = 0; i < table.Count; i++)   // ⭐ R-2084: an index loop over a few runways, no LINQ, no allocation
                if (table[i].Matches(p, q)) { runway = table[i]; return true; }
            return false;
        }

        /// <summary>⭐ <c>CE-14032</c> (§77) — a parking spot of the runway <paramref name="a"/>–<paramref name="b"/> as a place ON ITS SHIP: the declared deck spot nearest <paramref name="spot"/> (an answer is a
        /// moment old and she sails on), in her frame. False ashore.</summary>
        public static bool SpotOnDeck(EntityRepository world, Vector3 a, Vector3 b, Vector3 spot, out Entity ship, out Vector3 local)
        {
            ship = default; local = default;
            if (!Resolve(world, a, b, out var r) || r is null || r.Frame.IsNull || !PoseOf(world, r.Frame, out var pose)) return false;
            var at = spot; float best = DeckSpotSnapM * DeckSpotSnapM;
            var spots = r.DeckSpots;
            for (int i = 0; i < spots.Length; i++)
            {
                float d = Vector2.DistanceSquared(new Vector2(spots[i].X, spots[i].Y), new Vector2(spot.X, spot.Y));
                if (d < best) { best = d; at = spots[i]; }
            }
            ship = r.Frame; local = pose.ToLocal(at);
            return true;
        }

        /// <summary>How far (m) an answered spot may lie from the declared one it names.</summary>
        private const float DeckSpotSnapM = 12f;

        /// <summary>⭐ <c>CE-14024</c> (§28) — the pose of a frame entity, for turning a frame-local handle back into world. False when she is gone.</summary>
        public static bool PoseOf(EntityRepository world, Entity frame, out Fdp.Toolkit.Terrain.FramePose pose)
        {
            pose = default;
            if (frame.IsNull || !world.HasSingletonManaged<TerrainWorld>()) return false;
            var terrain = world.GetSingletonManaged<TerrainWorld>();
            if (terrain is null) return false;
            var frames = Fdp.Toolkit.Terrain.DoorStates.Of(world, terrain).Frames;
            if (frames is null) return false;
            int i = frames.IndexOf(frame);
            if (i < 0) return false;
            pose = frames[i];
            return true;
        }

        /// <summary>⭐ CE-13144 — the ONE length rules (§16c refusals), asked by the muscle and by the editor's warnings.</summary>
        /// <summary>
        /// ⭐⭐ <c>CE-13141</c> (§12a C6, §14b) — the end of the runway <paramref name="a"/> → <paramref name="b"/> whose take-off and landing run INTO the wind: 0 = roll from
        /// <paramref name="a"/> toward <paramref name="b"/>, 1 = the reverse. False when the wind along the runway is calm (≤ <see cref="FixedWingModel.CalmMps"/>): the caller picks.
        /// ⭐ ONE rule for the motion node (its own pick when no end is named) and the brain (the end it names and claims); reads the weather, never the terrain.
        /// </summary>
        public static bool IntoWind(EntityRepository world, Vector3 a, Vector3 b, out int end)
            => IntoWindOver(world, a, b, Resolve(world, a, b, out var r) && r is not null ? r.Frame : default, out end);

        /// <summary>
        /// ⭐⭐ <c>CE-14011</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §55) — the same rule for a caller that ALREADY HOLDS the runway.
        /// <para>⭐⭐⭐ <c>R-2084</c>: the motion node asks this EVERY FRAME and already has <paramref name="r"/> in hand, so it must NOT pay
        /// <see cref="Resolve"/>'s table walk. ⛔ The endpoint overload above is for the BRAIN, which holds only two points from an EQS answer and
        /// runs at brain cadence.</para>
        /// </summary>
        public static bool IntoWind(EntityRepository world, TerrainRunway r, out int end)
            => IntoWindOver(world, r.A, r.B, r.Frame, out end);

        /// <summary>
        /// ⭐⭐⭐ <c>CE-14011</c> — the ONE wind rule, over a strip that may be MOVING: <b>the apparent wind over the deck is the true wind MINUS
        /// her own velocity.</b>
        /// <para>🔒 Why minus: <c>toward</c> is the direction the wind blows TOWARD. A ship steaming INTO the wind moves against that vector, so
        /// subtracting her velocity LENGTHENS it — which is exactly what a carrier turning into the wind buys her aircraft.</para>
        /// ⚠ Ashore <paramref name="frame"/> is null and this is the true wind, unchanged — ⭐ the ashore behaviour is bit-for-bit what it was.
        /// </summary>
        private static bool IntoWindOver(EntityRepository world, Vector3 a, Vector3 b, Entity frame, out int end)
        {
            end = 0;
            var toward = Fdp.Toolkit.Weather.WeatherField.WindOf(Fdp.Toolkit.Weather.WeatherField.GlobalOf(world, out _), a.Z + 10f, a.Z, out _);
            if (!frame.IsNull && world.HasComponent<SimVelocity>(frame))
            {
                var v = world.GetComponentRO<SimVelocity>(frame).Linear;   // ⭐ CE-14011 — wind over the deck
                toward -= new Vector2(v.X, v.Y);
            }
            var d = new Vector2(b.X - a.X, b.Y - a.Y);
            float len = d.Length();
            float along = len > 0f ? Vector2.Dot(toward, d / len) : 0f;
            end = along <= 0f ? 0 : 1;   // it blows toward B ⇒ use B, rolling toward A
            return MathF.Abs(along) > FixedWingModel.CalmMps;
        }

        /// <summary>⭐ <c>CE-14012</c> (§9) — against the run the strip MAKES AVAILABLE, which ashore is its own length and on a deck is what her catapult is worth.</summary>
        public static bool LongEnoughToTakeOff(TerrainRunway r, in FlightParams p) => r.TakeOffRunAvailable >= p.TakeOffRun;
        /// <summary>The aim point inside the threshold plus the landing run.</summary>
        public static float LandingNeed(in FlightParams p) => FixedWingModel.AimM + p.LandingRun;
        /// <summary>⭐ <c>CE-14012</c> (§9) — against the run available for a landing: ashore the strip, on a deck what her wire is worth.</summary>
        public static bool LongEnoughToLand(TerrainRunway r, in FlightParams p) => r.LandingRunAvailable >= LandingNeed(in p);

        /// <summary>The runway whose strip or pads are nearest to <paramref name="p"/> within <paramref name="within"/> m, else −1.</summary>
        public static int Near(IReadOnlyList<TerrainRunway> table, Vector2 p, float within)
        {
            int best = -1; float most = within;
            for (int i = 0; i < table.Count; i++)
            {
                var r = table[i]; var l = r.ToLocal(p);
                float x = MathF.Max(0f, MathF.Max(-l.X, l.X - r.Length)), y = MathF.Max(0f, MathF.Max(-r.HalfWidth - l.Y, l.Y - r.HalfWidth - TerrainRunway.PadDepth));
                float d = MathF.Sqrt(x * x + y * y);
                if (d <= most) { most = d; best = i; }
            }
            return best;
        }

        /// <summary>The runway and end a threshold names (AF-18), or false.</summary>
        public static bool TryEnd(IReadOnlyList<TerrainRunway> table, WorldPoint threshold, out TerrainRunway runway, out int end)
        {
            var p = new Vector2(threshold.X, threshold.Y);
            for (int i = 0; i < table.Count; i++)
                for (end = 0; end < 2; end++)
                {
                    var t = table[i].Threshold(end);
                    if (Vector2.DistanceSquared(new Vector2(t.X, t.Y), p) <= TerrainRunway.MatchDistance * TerrainRunway.MatchDistance) { runway = table[i]; return true; }
                }
            runway = null!; end = 0;
            return false;
        }

        /// <summary>Is a body at <paramref name="at"/> over a strip or a pad and below <see cref="LowM"/>? — where a plane meets the ground on purpose (§12a A8).</summary>
        public static bool LowOverField(IWorldQuery? world, Vector3 at)
        {
            var table = Table(world); var p = new Vector2(at.X, at.Y);
            for (int i = 0; i < table.Count; i++) if (table[i].OnPaved(p, 10f) && at.Z - table[i].HeightAt(p) < LowM) return true;
            return false;
        }

        // ── who is on the ground near the runways: gathered once per tick, only when a plane asks ──
        private struct Body { public Entity E; public Vector3 At; public Vector2 Vel; public float Radius; public bool Lands; public WorldPoint Threshold; }
        [ThreadStatic] private static Body[]? t_bodies;
        [ThreadStatic] private static int t_count;
        [ThreadStatic] private static EntityRepository? t_repo;
        [ThreadStatic] private static EntityQuery? t_query;
        [ThreadStatic] private static long t_frame;

        private static ReadOnlySpan<Body> Bodies(EntityRepository repo)
        {
            long frame = repo.HasSingletonUnmanaged<GlobalTime>() ? repo.GetSingletonUnmanagedRO<GlobalTime>().FrameNumber : long.MinValue;
            if (ReferenceEquals(repo, t_repo) && frame == t_frame && frame != long.MinValue) return t_bodies.AsSpan(0, t_count);   // no clock (a rail) ⇒ gather every call
            if (!ReferenceEquals(repo, t_repo)) t_query = null;
            t_repo = repo; t_frame = frame; t_count = 0; t_bodies ??= new Body[64];
            if (!repo.IsComponentTypeRegistered<PhysicsCollider>()) return default;
            t_query ??= repo.Query().With<PhysicsCollider>().With<SimTransform>().Build();
            bool rounds = repo.IsComponentTypeRegistered<BallisticProjectile>(), fields = repo.IsComponentTypeRegistered<FieldProcedure>(), moving = repo.IsComponentTypeRegistered<SimVelocity>();
            foreach (var e in t_query)
            {
                if (rounds && repo.HasComponent<BallisticProjectile>(e)) continue;
                if (t_count == t_bodies!.Length) Array.Resize(ref t_bodies, t_count * 2);
                var v = moving && repo.HasComponent<SimVelocity>(e) ? repo.GetComponentRO<SimVelocity>(e).Linear : default;
                var b = new Body { E = e, At = repo.GetComponentRO<SimTransform>(e).Position, Vel = new Vector2(v.X, v.Y), Radius = repo.GetComponentRO<PhysicsCollider>(e).Radius };
                if (fields && repo.HasComponent<FieldProcedure>(e))
                {
                    var f = repo.GetComponentRO<FieldProcedure>(e);
                    b.Lands = f.Stage == FieldStage.Final; b.Threshold = f.Threshold;
                }
                t_bodies[t_count++] = b;
            }
            return t_bodies.AsSpan(0, t_count);
        }

        /// <summary>Is another body on the strip (or one on its final approach to it when <paramref name="orLanding"/>)? A flyer counts below <see cref="LowM"/>.</summary>
        public static bool Busy(EntityRepository repo, Entity self, TerrainRunway r, bool orLanding, float fromAlong = float.MinValue, float toAlong = float.MaxValue)
        {
            var bodies = Bodies(repo);
            for (int i = 0; i < bodies.Length; i++)
            {
                ref readonly var b = ref bodies[i];
                if (b.E == self) continue;
                // ⭐⭐⭐ CE-14029 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §42) — A SHIP IS NOT AN OBSTACLE ON HER OWN FLIGHT DECK.
                //   📐 Measured: her hull sits ON the strip (it runs down her centreline) and BELOW it, so the "too high to matter" test does not skip
                //   her and RidesWith is false for an aircraft in the air ⇒ her deck read as permanently BUSY and a returning jet held overhead for
                //   ever, AwaitingClearance. ⚠ The asymmetry that hid it: ON her deck the aircraft RIDES WITH her, so a TAKE-OFF cleared normally.
                //   ⛔ Anything else aboard her — a parked aircraft — still makes her busy, which is the point of the test.
                if (!r.Frame.IsNull && b.E == r.Frame) continue;
                if (orLanding && b.Lands && (Near2(b.Threshold, r.A) || Near2(b.Threshold, r.B))) return true;
                var p = new Vector2(b.At.X, b.At.Y); var l = r.ToLocal(p);
                if (MathF.Abs(l.Y) > r.HalfWidth + b.Radius || l.X < MathF.Max(-b.Radius, fromAlong) || l.X > MathF.Min(r.Length + b.Radius, toAlong) || b.At.Z - r.HeightAt(p) > LowM) continue;
                if (!Fdp.Toolkit.Behavior.Riding.RidesWith(repo, self, b.E)) return true;
            }
            return false;
        }

        /// <summary>Would a plane rolling at <paramref name="speed"/> along <paramref name="dir"/> meet a body on the ground — now or by the body's own movement before the plane gets there (2 s at least, 5 at most) — inside its stopping distance?</summary>
        public static bool Ahead(EntityRepository repo, Entity self, Vector3 at, Vector2 dir, float speed, float halfLength, float halfSpan)
        {
            var bodies = Bodies(repo);
            var side = new Vector2(-dir.Y, dir.X);
            float reach = halfLength + 8f + speed + speed * speed / 6f;
            // ⭐ CE-15031 (found walking tutorial T82) — as far ahead in TIME as in distance: 📐 at 9 m/s it looks 38 m out, 4 s of rolling, but a jeep crossing at 10 m/s was seen only 2 s
            //   before the line, so the jet stopped with its nose on the jeep's track (7.6 m between centres, a 16 m aircraft)
            int seconds = Math.Clamp((int)MathF.Ceiling(reach / MathF.Max(speed, 0.1f)), 2, 5);
            if (speed < 1f) seconds = 2;   // standing: only what is about to cross keeps it there
            for (int i = 0; i < bodies.Length; i++)
            {
                ref readonly var b = ref bodies[i];
                if (b.E == self || MathF.Abs(b.At.Z - at.Z) > LowM) continue;
                var d = new Vector2(b.At.X - at.X, b.At.Y - at.Y);
                if (d.LengthSquared() > 10000f) continue;
                for (int t = 0; t <= seconds; t++)
                {
                    var q = d + b.Vel * t;
                    float x = Vector2.Dot(q, dir), y = MathF.Abs(Vector2.Dot(q, side));
                    if (x < 0f || x > reach + b.Radius || y > halfSpan + b.Radius + 2f) continue;
                    if (Fdp.Toolkit.Behavior.Riding.RidesWith(repo, self, b.E)) break;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Does another body stand on this parking spot?</summary>
        public static bool Taken(EntityRepository repo, Entity self, Vector3 spot)
        {
            var bodies = Bodies(repo);
            const float d2 = TerrainRunway.SpotPitch * TerrainRunway.SpotPitch * 0.25f;
            for (int i = 0; i < bodies.Length; i++)
                if (bodies[i].E != self && Vector2.DistanceSquared(new Vector2(bodies[i].At.X, bodies[i].At.Y), new Vector2(spot.X, spot.Y)) < d2 && bodies[i].At.Z - spot.Z < LowM) return true;
            return false;
        }

        private static bool Near2(WorldPoint p, Vector3 q) => (p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y) < TerrainRunway.MatchDistance * TerrainRunway.MatchDistance;
    }
}
