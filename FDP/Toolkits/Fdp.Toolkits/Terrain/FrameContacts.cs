using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3610</c> (C6; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.10, §7.10a) — what a MOVING BUILDING does to what stands in its way,
    /// with no new physics (user <c>2026-12-23</c>: <i>"they should basically stop, as we are not using any advanced physics"</i>). Run by <see cref="CarrySystem"/> — after every mover,
    /// on the node that owns the positions (the Muscle):
    /// <list type="number">
    /// <item><b>A VEHICLE in its way</b> (<see cref="HoldAgainstVehicles"/>, BEFORE the carry): a frame that moved INTO an HROT vehicle's hull this tick is put back where it stood
    /// last tick (so it stops, whichever mover moves it — a lift, a train, a ship, an aircraft) and both take impact damage, once per contact. ⛔ The vehicle is never moved. ⛔ SUMO's
    /// cars (<c>TrafficCar</c>) are not HROT's bodies and are passed over. The hull is the TKB's (<see cref="Fdp.Toolkit.Diagnostics.Gizmos.EntityFootprint.HullDimensions"/>).</item>
    /// <item><b>A MAN in its way</b> (<see cref="PushOutBodies"/>, AFTER the carry): a man (not riding it) left inside a frame's box is put at the nearest point OUTSIDE it, never
    /// into it; with no free point within <see cref="PushMaxM"/> (pinned against a wall, a quay, another frame) he is CRUSHED — killed, the run-over's own blow (a lethal
    /// <see cref="DamageAssessedEvent"/>, the frame its source), which the damage chain carries to his Health's owner (CE-3246).</item>
    /// </list>
    /// Allocation-free in the steady state: the last poses and the hits are kept in dictionaries that only grow.
    /// </summary>
    public sealed class FrameContacts
    {
        /// <summary>A man pushed further than this (m) to get clear is crushed instead.</summary>
        public const float PushMaxM = 1.0f;
        /// <summary>A body's radius when it states none (m).</summary>
        public const float BodyRadiusM = 0.3f;
        /// <summary>How far past the box's edge a pushed man is put (m).</summary>
        public const float ClearM = 0.05f;
        /// <summary>A pair (frame, body) is hit at most once in this long (s): the frame presses, it does not strike every tick.</summary>
        public const float RepeatSeconds = 2f;
        /// <summary>Below this closing speed (m/s) a contact damages nothing — a creeping lift, a nudge.</summary>
        public const float HarmlessBelowMps = 0.5f;
        /// <summary>The closing speed (m/s) at which an equal-mass pair each lose half their health (the bands scale with its square).</summary>
        public const float ReferenceMps = 10f;
        /// <summary>A frame type with no stated mass weighs this (kg) — a lift car, a train car.</summary>
        public const float DefaultFrameMassKg = 20000f;
        /// <summary>A vehicle type with no stated mass weighs this (kg) — a car.</summary>
        public const float DefaultVehicleMassKg = 1500f;
        /// <summary>A vehicle's hull height when nothing states it (m).</summary>
        public const float DefaultHullHeightM = 2.5f;
        /// <summary>The share of its health a crushed man loses — killed (the run-over's).</summary>
        public const float CrushFraction = VehicleImpactSystem.CrushFraction;

        private struct Prev { public Vector3 P; public Quaternion R; public float S; public float V; }
        private struct Hull { public Entity E; public Vector2 C, U; public float HalfL, HalfW, Z0, Z1; public Vector2 V; }

        [Fdp.Core.WorldDerived("each frame's pose at the end of the last tick; rebuilt from the world on the first tick")]
        private readonly Dictionary<Entity, Prev> _prev = new();
        [Fdp.Core.WorldDerived("when each (frame, body) pair was last hit: debounce only")]
        private readonly Dictionary<long, double> _lastHit = new();
        [Fdp.Core.FrameScratch("the vehicles of this tick, refilled at the top of every run")]
        private Hull[] _hulls = new Hull[16];
        private EntityQuery? _frames, _vehicles, _people;
        private EntityRepository? _repo;

        /// <summary>Frames stopped by a vehicle, men pushed out, men crushed (rails).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter")] public long Stops { get; private set; }
        /// <inheritdoc cref="Stops"/>
        [field: Fdp.Core.WorldDerived("diagnostic counter")] public long Pushed { get; private set; }
        /// <inheritdoc cref="Stops"/>
        [field: Fdp.Core.WorldDerived("diagnostic counter")] public long Crushed { get; private set; }

        private bool Ready(EntityRepository repo)
        {
            if (!repo.IsComponentTypeRegistered<FramedBuilding>() || !repo.IsComponentTypeRegistered<SimTransform>()) return false;
            if (!ReferenceEquals(repo, _repo)) { _repo = repo; _frames = _vehicles = _people = null; _prev.Clear(); _lastHit.Clear(); }
            _frames ??= repo.Query().With<FramedBuilding>().With<SimTransform>().Build();
            return true;
        }

        // ── ① a frame that moved into a vehicle: put back, both damaged ──────────────────────────

        /// <summary>BEFORE the carry: every frame this node moves that went INTO an HROT vehicle's hull this tick is put back where it stood last tick; both take impact damage.</summary>
        public void HoldAgainstVehicles(EntityRepository repo, float dt, double now)
        {
            if (!Ready(repo) || dt <= 0f || !repo.IsComponentTypeRegistered<Health>()) return;
            int n = GatherHulls(repo);
            if (n == 0) return;
            bool tracks = repo.IsComponentTypeRegistered<TrackState>(), vels = repo.IsComponentTypeRegistered<SimVelocity>();
            var world = repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            if (world == null) return;
            var assets = world.FrameAssets;
            foreach (var f in _frames!)
            {
                if (!_prev.TryGetValue(f, out var was) || !Fdp.Toolkit.Behavior.Embarkation.OwnsPosition(repo, f)) continue;
                ref readonly var t = ref repo.GetComponentRO<SimTransform>(f);
                var pos = t.Position.AsVector3;
                Quaternion rot = t.Rotation;
                if (pos == was.P && rot == was.R) continue;   // it did not move: it pushes nothing
                var pieces = FramePieces.Of(assets, repo.GetComponentRO<FramedBuilding>(f).Template.ToString());
                if (pieces.Max.X <= pieces.Min.X) continue;
                for (int i = 0; i < n; i++)
                {
                    ref var h = ref _hulls[i];
                    if (h.E == f || Fdp.Toolkit.Behavior.Riding.CarriedBy(repo, h.E, f)) continue;   // its own cargo rides with it
                    if (!Meets(pieces, pos, rot, in h) || Meets(pieces, was.P, was.R, in h)) continue;   // only a NEW contact (one it moved into)
                    // ⭐ put it back: it stops — every mover reads its pose from here next tick
                    ref var tw = ref repo.GetComponentRW<SimTransform>(f);
                    tw.Position = was.P; tw.Rotation = was.R;
                    if (vels && repo.HasComponent<SimVelocity>(f)) { ref var v = ref repo.GetComponentRW<SimVelocity>(f); v.Linear = Vector3.Zero; v.Angular = Vector3.Zero; }
                    if (tracks && repo.HasComponent<TrackState>(f)) { var st = repo.GetComponentRO<TrackState>(f); st.S = was.S; st.V = 0f; repo.SetComponent(f, st); }
                    Stops++;
                    var frameV = (pos - was.P) / dt;
                    float closing = (new Vector2(frameV.X, frameV.Y) - h.V).Length();
                    Damage(repo, f, h.E, closing, now);
                    break;
                }
            }
        }

        private int GatherHulls(EntityRepository repo)
        {
            _vehicles ??= repo.Query().With<SimTransform>().Build();
            bool embarked = repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            bool vels = repo.IsComponentTypeRegistered<SimVelocity>();
            int n = 0;
            foreach (var e in _vehicles)
            {
                var cls = Locomotions.Of(repo, e);
                if (cls is not (LocomotionClass.Wheeled or LocomotionClass.Tracked or LocomotionClass.Amphibious or LocomotionClass.Surface)) continue;
                if (repo.HasComponent<FramedBuilding>(e)) continue;                                   // frame against frame: later (vehicle against vehicle)
                if (repo.HasComponentByTypeId(e, GlobalComponentIds.TrafficCar)) continue;             // a SUMO car is SUMO's, not an HROT body
                if (embarked && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e)) continue;   // carried in another vehicle
                if (!Fdp.Toolkit.Diagnostics.Gizmos.EntityFootprint.HullDimensions(repo, e, out float len, out float wid)) continue;
                ref readonly var t = ref repo.GetComponentRO<SimTransform>(e);
                var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation);
                var u = new Vector2(f3.X, f3.Y);
                if (u.LengthSquared() < 1e-6f) u = Vector2.UnitX; else u = Vector2.Normalize(u);
                if (n == _hulls.Length) Array.Resize(ref _hulls, n * 2);   // growth only
                var v = vels && repo.HasComponent<SimVelocity>(e) ? repo.GetComponentRO<SimVelocity>(e).Linear : Vector3.Zero;
                _hulls[n++] = new Hull
                {
                    E = e, C = new Vector2(t.Position.X, t.Position.Y), U = u, HalfL = len * 0.5f, HalfW = wid * 0.5f,
                    Z0 = t.Position.Z, Z1 = t.Position.Z + DefaultHullHeightM, V = new Vector2(v.X, v.Y),
                };
            }
            return n;
        }

        /// <summary>True when the frame's box at (<paramref name="pos"/>, <paramref name="rot"/>) overlaps the hull (two oriented rectangles, and their heights).</summary>
        private static bool Meets(FramePieces pieces, Vector3 pos, Quaternion rot, in Hull h)
        {
            Box(pieces, pos, rot, out var c, out var u, out float hx, out float hy, out float z0, out float z1);
            if (h.Z1 < z0 || h.Z0 > z1) return false;
            return Overlap(c, u, hx, hy, h.C, h.U, h.HalfL, h.HalfW);
        }

        /// <summary>The frame's box in the world: its centre, its +X axis, its half sizes and its heights (the pieces' box; a tilt is ignored — the yaw is the frame's).</summary>
        private static void Box(FramePieces pieces, Vector3 pos, Quaternion rot, out Vector2 c, out Vector2 u, out float hx, out float hy, out float z0, out float z1)
        {
            var mid = (pieces.Min + pieces.Max) * 0.5f;
            var cw = pos + Vector3.Transform(mid, rot);
            var x3 = Vector3.Transform(Vector3.UnitX, rot);
            u = new Vector2(x3.X, x3.Y);
            u = u.LengthSquared() < 1e-6f ? Vector2.UnitX : Vector2.Normalize(u);
            c = new Vector2(cw.X, cw.Y);
            hx = (pieces.Max.X - pieces.Min.X) * 0.5f; hy = (pieces.Max.Y - pieces.Min.Y) * 0.5f;
            z0 = pos.Z + pieces.Min.Z; z1 = pos.Z + pieces.Max.Z;
        }

        /// <summary>Two oriented rectangles overlap (the separating-axis test over their four axes).</summary>
        public static bool Overlap(Vector2 ca, Vector2 ua, float ax, float ay, Vector2 cb, Vector2 ub, float bx, float by)
        {
            var va = new Vector2(-ua.Y, ua.X); var vb = new Vector2(-ub.Y, ub.X);
            var d = cb - ca;
            return Sep(ua) && Sep(va) && Sep(ub) && Sep(vb);
            bool Sep(Vector2 axis)
            {
                float ra = ax * MathF.Abs(Vector2.Dot(ua, axis)) + ay * MathF.Abs(Vector2.Dot(va, axis));
                float rb = bx * MathF.Abs(Vector2.Dot(ub, axis)) + by * MathF.Abs(Vector2.Dot(vb, axis));
                return MathF.Abs(Vector2.Dot(d, axis)) <= ra + rb;
            }
        }

        /// <summary>
        /// The share of its health each side of a hull-to-hull contact loses: (closing / <see cref="ReferenceMps"/>)² × 2 × the OTHER's share of the two masses, capped at 1.2.
        /// 📐 A ship (500 t) at 3 m/s into a jeep (2 t): the jeep 0.18, the ship ~0; a train car (20 t) at 8 m/s into a jeep: the jeep wrecked (1.2), the car 0.12.
        /// </summary>
        public static float HarmFraction(float closingMps, float selfKg, float otherKg)
        {
            if (closingMps < HarmlessBelowMps) return 0f;
            float r = closingMps / ReferenceMps;
            return MathF.Min(1.2f, r * r * 2f * otherKg / MathF.Max(1f, selfKg + otherKg));
        }

        private void Damage(EntityRepository repo, Entity frame, Entity vehicle, float closing, double now)
        {
            long key = ((long)frame.Index << 32) | (uint)vehicle.Index;
            if (_lastHit.TryGetValue(key, out double last) && now - last < RepeatSeconds) return;
            _lastHit[key] = now;
            if (!repo.Bus.IsRegistered<DamageAssessedEvent>()) return;
            float mf = MassOr(repo, frame, DefaultFrameMassKg), mv = MassOr(repo, vehicle, DefaultVehicleMassKg);
            Hit(repo, vehicle, HarmFraction(closing, mv, mf), frame);
            Hit(repo, frame, HarmFraction(closing, mf, mv), vehicle);
        }

        private static void Hit(EntityRepository repo, Entity target, float fraction, Entity source)
        {
            if (fraction <= 0f || !repo.HasComponent<Health>(target) || repo.GetComponentRO<Health>(target).Current <= 0f) return;
            float max = MathF.Max(1f, repo.GetComponentRO<Health>(target).Max);
            repo.Bus.Publish(new DamageAssessedEvent { HitEntity = target, TotalDamage = fraction * max, Effect = HitEffect.Kinetic, Source = source });
        }

        private static float MassOr(EntityRepository repo, Entity e, float otherwise)
        {
            float m = VehicleImpactSystem.MassOf(repo, e);
            return m > 0f ? m : otherwise;
        }

        // ── ② a man left inside a frame: pushed out, or crushed ──────────────────────────────────

        /// <summary>AFTER the carry: a man (not riding the frame, not crossing a link, alive) inside a frame's box is put at the nearest point outside it; with no free point within
        /// <see cref="PushMaxM"/> he is crushed (killed — the damage chain carries it to his Health's owner).</summary>
        public void PushOutBodies(EntityRepository repo, double now)
        {
            if (!Ready(repo) || !repo.IsComponentTypeRegistered<Health>()) return;
            var world = repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            if (world == null) return;
            var assets = world.FrameAssets;
            var poses = FramePoses.Of(repo, assets);
            if (poses.Count == 0) return;
            _people ??= repo.Query().With<Health>().With<SimTransform>().Build();
            bool aboard = repo.IsComponentTypeRegistered<Aboard>(), embarked = repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            bool crossing = repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>();
            foreach (var m in _people)
            {
                var cls = Locomotions.Of(repo, m);
                if (cls is not (LocomotionClass.Pedestrian or LocomotionClass.Quadruped)) continue;
                if (repo.GetComponentRO<Health>(m).Current <= 0f || !Fdp.Toolkit.Behavior.Embarkation.OwnsPosition(repo, m)) continue;
                if ((aboard && repo.HasComponent<Aboard>(m)) || (embarked && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(m))
                    || (crossing && repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(m))) continue;
                var p = repo.GetComponentRO<SimTransform>(m).Position.AsVector3;
                for (int i = 0; i < poses.Count; i++)
                {
                    ref readonly var f = ref poses[i];
                    if (f.Pieces == null || f.Pieces.Max.X <= f.Pieces.Min.X || !InBand(in f, p)) continue;
                    if (TerrainWorld.FloorFrameAt(poses, p, 0.35f) == i) continue;   // he stands on its floor: his next step makes him a rider
                    Box(f.Pieces, f.Position, f.Rotation, out var c, out var u, out float hx, out float hy, out float z0, out float z1);
                    if (p.Z > z1 || p.Z + BodyHeightM < z0) continue;   // above it or wholly under it
                    var v = new Vector2(-u.Y, u.X);
                    var d = new Vector2(p.X, p.Y) - c;
                    float lx = Vector2.Dot(d, u), ly = Vector2.Dot(d, v);
                    float ex = hx + BodyRadiusM, ey = hy + BodyRadiusM;
                    if (MathF.Abs(lx) >= ex || MathF.Abs(ly) >= ey) continue;
                    // the nearest side OUT of the box (never into it)
                    float toX = ex - MathF.Abs(lx), toY = ey - MathF.Abs(ly);
                    Vector2 outXy = toX <= toY ? c + u * (MathF.Sign(lx == 0f ? 1f : lx) * (ex + ClearM)) + v * ly
                                               : c + u * lx + v * (MathF.Sign(ly == 0f ? 1f : ly) * (ey + ClearM));
                    float push = Vector2.Distance(outXy, new Vector2(p.X, p.Y));
                    var to = new Vector3(outXy, world.SurfaceZ(outXy.X, outXy.Y, p.Z));
                    bool free = push <= PushMaxM && !BlockedBehind(world, poses, i, p, to);
                    if (free)
                    {
                        ref var tw = ref repo.GetComponentRW<SimTransform>(m);
                        tw.Position = to;
                        Pushed++;
                    }
                    else Crush(repo, m, f.Entity, now);
                    break;
                }
            }
        }

        /// <summary>A man's whole height (m): a hull reaches him from his feet to his head.</summary>
        public const float BodyHeightM = 1.7f;

        /// <summary>The frame's world box (grown by his radius) holds any part of his body, feet to head.</summary>
        private static bool InBand(in FramePose f, Vector3 p)
            => p.X >= f.WorldMin.X - BodyRadiusM && p.X <= f.WorldMax.X + BodyRadiusM && p.Y >= f.WorldMin.Y - BodyRadiusM && p.Y <= f.WorldMax.Y + BodyRadiusM
            && p.Z <= f.WorldMax.Z && p.Z + BodyHeightM >= f.WorldMin.Z;

        /// <summary>The way out is shut: a wall of the world between him and the point (a quay wall, a house), or another frame standing on it.</summary>
        private static bool BlockedBehind(TerrainWorld world, FramePoses poses, int self, Vector3 from, Vector3 to)
        {
            if (world.SegmentBlocked(from + new Vector3(0f, 0f, 1.0f), to + new Vector3(0f, 0f, 1.0f))) return true;
            for (int k = 0; k < poses.Count; k++)
                if (k != self && poses[k].Pieces != null && poses[k].BoxHolds(to, BodyRadiusM)) return true;
            return false;
        }

        private void Crush(EntityRepository repo, Entity man, Entity frame, double now)
        {
            long key = (((long)frame.Index << 32) | (uint)man.Index) | long.MinValue;
            if (_lastHit.TryGetValue(key, out double last) && now - last < RepeatSeconds) return;
            _lastHit[key] = now;
            if (!repo.Bus.IsRegistered<DamageAssessedEvent>()) return;
            float max = MathF.Max(1f, repo.GetComponentRO<Health>(man).Max);
            repo.Bus.Publish(new DamageAssessedEvent
            {
                HitEntity = man, TotalDamage = CrushFraction * max, Effect = HitEffect.Impact,
                EffectSeconds = (SimDuration)VehicleImpactSystem.KnockdownSeconds, Source = frame,
            });
            Crushed++;
        }

        // ── the last poses ───────────────────────────────────────────────────────────────────────

        /// <summary>At the end of the carry: where every frame stands now — next tick's "where it stood last tick".</summary>
        public void Remember(EntityRepository repo)
        {
            if (!Ready(repo)) return;
            bool tracks = repo.IsComponentTypeRegistered<TrackState>();
            foreach (var f in _frames!)
            {
                ref readonly var t = ref repo.GetComponentRO<SimTransform>(f);
                var st = tracks && repo.HasComponent<TrackState>(f) ? repo.GetComponentRO<TrackState>(f) : default;
                _prev[f] = new Prev { P = t.Position.AsVector3, R = t.Rotation, S = st.S, V = st.V };
            }
        }
    }

    /// <summary>
    /// ⭐ <c>CE-3610</c> ③ (C6, §7.10a) — a THING that comes to rest on a moving building's floor (a grenade or a stone that lands, a load set down, a charge placed) is
    /// marked <see cref="Aboard"/> WITH its value where it rests, so the ONE carry takes it along. Men are marked by their own step; a thing has none, so the two places a thing
    /// comes to rest call this: <c>BallisticsSystem.NoteLying</c> and <c>Embarkation.Leave</c>. Nothing on a frame's floor ⇒ nothing changes.
    /// </summary>
    public static class RestAboard
    {
        /// <summary>How far over a floor (m) a resting thing still lies on it.</summary>
        public const float RestToleranceM = 0.35f;

        /// <summary>Marks <paramref name="thing"/> aboard the frame whose floor it rests on; true when it did.</summary>
        public static bool Mark(EntityRepository repo, Entity thing)
        {
            if (!repo.IsComponentTypeRegistered<Aboard>() || !repo.IsComponentTypeRegistered<FramedBuilding>() || !repo.HasComponent<SimTransform>(thing)
                || !repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } world) return false;
            var poses = FramePoses.Of(repo, world.FrameAssets);
            if (poses.Count == 0) return false;
            ref readonly var t = ref repo.GetComponentRO<SimTransform>(thing);
            var at = t.Position.AsVector3;
            int i = TerrainWorld.FloorFrameAt(poses, at, RestToleranceM);
            if (i < 0) return false;
            ref readonly var f = ref poses[i];
            if (f.Entity == thing) return false;
            var x = Vector3.Transform(Vector3.UnitX, t.Rotation);
            float local = MathF.IEEERemainder(MathF.Atan2(x.Y, x.X) - f.Yaw, 2f * MathF.PI);
            var value = new Aboard { Frame = Fdp.Toolkit.Replication.EntityRef.Of(repo, f.Entity), Local = f.ToLocal(at), LocalYaw = local };
            if (repo.HasComponent<Aboard>(thing)) repo.SetComponent(thing, value); else repo.AddComponent(thing, value);
            return true;
        }
    }
}
