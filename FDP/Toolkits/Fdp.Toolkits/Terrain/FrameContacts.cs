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

        private struct Prev { public Vector3 P; public Quaternion R; public float S; public float V; public long Tick; }
        private struct Hull { public Entity E; public Vector2 C, U; public float HalfL, HalfW, Z0, Z1; public Vector2 V; }

        [Fdp.Core.WorldDerived("each frame's pose at the end of the last tick; rebuilt from the world on the first tick")]
        private readonly Dictionary<Entity, Prev> _prev = new();
        /// <summary>⭐ CE-5078 — every HROT hull's pose last tick (after the carry): "where it stood", to put it back.</summary>
        private readonly Dictionary<Entity, Prev> _prevHull = new();
        /// <summary>⭐ <c>CE-18118</c> — counts <see cref="Remember"/>: a hull's pose is "where it stood last tick" only when it was remembered by the last one.</summary>
        [Fdp.Core.WorldDerived("a tick count that only tells a fresh remembered pose from an old one")]
        private long _rememberTick;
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
            if (!ReferenceEquals(repo, _repo)) { _repo = repo; _frames = _vehicles = _people = null; _prev.Clear(); _prevHull.Clear(); _lastHit.Clear(); }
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

        // ── CE-5078…5080 a vehicle that moved into another HROT vehicle: stop · crush · push ────────

        /// <summary>Outcome of a hull meeting another (DESIGN_Vehicle_Collisions §1).</summary>
        public enum VehicleContact : byte { Stop = 0, Crush = 1, Push = 2 }

        /// <summary>Contacts this node decided, by outcome (rails, diagnostics).</summary>
        public int VehicleStops { get; private set; }
        /// <summary>Light vehicles this node crushed.</summary>
        public int VehicleCrushes { get; private set; }
        /// <summary>Ticks a vehicle was pushed by a blade on this node.</summary>
        public int VehiclePushes { get; private set; }

        /// <summary>
        /// ⭐ CE-5078 — an HROT vehicle HANDED TO SUMO (its intent or its kinematics in <c>Traffic</c> mode): SUMO moves it and brakes it for the HROT bodies it is told of, so it is
        /// SUMO's (user <c>2026-12-23</c>: <i>"the vehicles controlled by HROT, not those from Sumo, should not overlap"</i>). 📐 Putting it back fought SUMO's positions:
        /// <c>va-dozer-breach-wall</c>'s car never passed the cut. ⚠ The same two-field test as <c>Hrot.Traffic.TrafficBodies.HandedToSumo</c>, which this assembly cannot reach.
        /// </summary>
        public static bool SumoDrives(EntityRepository repo, Entity e)
            => (repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationIntent>() && repo.HasComponent<Fdp.Toolkit.Navigation.NavigationIntent>(e)
                && repo.GetComponentRO<Fdp.Toolkit.Navigation.NavigationIntent>(e).Mode == Fdp.Toolkit.Navigation.NavigationMode.Traffic)
               || (repo.IsComponentTypeRegistered<global::CarKinem.Core.NavState>() && repo.HasComponent<global::CarKinem.Core.NavState>(e)
                   && repo.GetComponentRO<global::CarKinem.Core.NavState>(e).Mode == global::CarKinem.Core.KinematicsMode.Traffic);

        /// <summary>A crushed hulk (destroyed, <see cref="DestructionKind.Crushed"/>) is flat: no hull meets it.</summary>
        public static bool Flat(EntityRepository repo, Entity e)
            => repo.HasComponent<Health>(e) && repo.GetComponentRO<Health>(e) is { Current: <= 0f, Destruction: DestructionKind.Crushed };

        /// <summary>⭐ The rule (DESIGN_Vehicle_Collisions §1): the MOVER's <c>contact-breach.json</c> row decides — a wheeled vehicle at most its
        /// <c>crushVehicleMaxKg</c> is crushed, a vehicle at most its <c>pushVehicleMaxKg</c> is pushed; anything else stops. Pure.</summary>
        public static VehicleContact Decide(ContactBreachTable table, bool moverTracked, float moverKg, Fdp.Core.DISEntityType moverDis, bool ramming, bool otherWheeled, float otherKg)
        {
            var row = table.For(moverTracked, moverKg, false, moverDis, ramming);
            if (row == null || otherKg <= 0f) return VehicleContact.Stop;
            if (otherWheeled && row.CrushVehicleMaxKg > 0f && otherKg <= row.CrushVehicleMaxKg) return VehicleContact.Crush;
            if (row.PushVehicleMaxKg > 0f && otherKg <= row.PushVehicleMaxKg) return VehicleContact.Push;
            return VehicleContact.Stop;
        }

        /// <summary>
        /// ⭐ <c>CE-5078</c>…<c>CE-5080</c> (VC-1…VC-3) — BEFORE the carry: every HROT hull this node moves that went INTO another HROT hull this tick (a NEW contact:
        /// it did not overlap that hull where it stood) — STOP: put back where it stood, its speed zeroed, both hurt once per contact; CRUSH: it keeps going, the other is
        /// killed (<see cref="HitEffect.Crush"/>: flat); PUSH: the other is moved by the blade's displacement (never into anything — else both stand: a stall), hurt once per contact.
        /// </summary>
        public void HoldVehicles(EntityRepository repo, float dt, double now)
        {
            if (!Ready(repo) || dt <= 0f || !repo.IsComponentTypeRegistered<Health>()) return;
            int n = GatherHulls(repo);
            if (n < 2) return;
            bool vels = repo.IsComponentTypeRegistered<SimVelocity>(), states = repo.IsComponentTypeRegistered<global::CarKinem.Core.VehicleState>();
            var table = ContactBreachTable.Shared;
            for (int a = 0; a < n; a++)
            {
                var A = _hulls[a];
                // ⭐⭐ CE-18118 — ⛔ never an OLD pose. A hull that was not gathered for a while (SUMO drove it, it rode in another vehicle) keeps the one from before: 📐 an ambulance called in at the
                //   rendezvous, touching its neighbour, was put back 425 m to the street where it had entered the traffic, and the 425 m counted as the closing speed: both died
                if (!_prevHull.TryGetValue(A.E, out var was) || was.Tick != _rememberTick || !Fdp.Toolkit.Behavior.Embarkation.OwnsPosition(repo, A.E)) continue;
                ref readonly var ta = ref repo.GetComponentRO<SimTransform>(A.E);
                var pos = ta.Position.AsVector3;
                if (pos == was.P && (Quaternion)ta.Rotation == was.R) continue;                       // it did not move: it drove into nothing
                var wasU = Axis(was.R);
                for (int b = 0; b < n; b++)
                {
                    if (b == a) continue;
                    ref var B = ref _hulls[b];
                    if (Fdp.Toolkit.Behavior.Riding.CarriedBy(repo, B.E, A.E) || Fdp.Toolkit.Behavior.Riding.CarriedBy(repo, A.E, B.E)) continue;
                    if (!HullsMeet(in A, A.C, A.U, in B, B.C)) continue;
                    if (HullsMeet(in A, new Vector2(was.P.X, was.P.Y), wasU, in B, B.C)) continue;   // only a NEW contact
                    var dA = new Vector2(pos.X - was.P.X, pos.Y - was.P.Y);
                    float closing = (dA / dt - B.V).Length();
                    bool aTracked = Locomotions.HasTracks(repo, A.E);   // ⭐ CE-3856 (VW-11a)
                    var outcome = Decide(table, aTracked, MassOr(repo, A.E, DefaultVehicleMassKg), repo.GetDisType(A.E), global::CarKinem.Core.RamOrder.On(repo, A.E, out _),
                                         Locomotions.Of(repo, B.E) == LocomotionClass.Wheeled, MassOr(repo, B.E, 0f));
                    if (outcome == VehicleContact.Crush)
                    {
                        CrushVehicle(repo, B.E, A.E, now);
                        continue;                                                          // ⭐ not stopped, not hurt: it drives over
                    }
                    if (outcome == VehicleContact.Push && PushAhead(repo, a, b, n, dA))
                    {
                        VehiclePushes++;
                        DamageOne(repo, B.E, A.E, closing, now);                           // the pushed one is hurt; the blade is not
                        continue;
                    }
                    // ⭐ STOP (or a stalled push): put back where it stood — every mover reads its pose from here next tick
                    ref var tw = ref repo.GetComponentRW<SimTransform>(A.E);
                    tw.Position = was.P; tw.Rotation = was.R;
                    if (vels && repo.HasComponent<SimVelocity>(A.E)) { ref var v = ref repo.GetComponentRW<SimVelocity>(A.E); v.Linear = Vector3.Zero; v.Angular = Vector3.Zero; }
                    if (states && repo.HasComponent<global::CarKinem.Core.VehicleState>(A.E)) repo.GetComponentRW<global::CarKinem.Core.VehicleState>(A.E).Speed = 0f;
                    _hulls[a].C = new Vector2(was.P.X, was.P.Y); _hulls[a].U = wasU;
                    VehicleStops++;
                    if (outcome != VehicleContact.Push) Damage(repo, A.E, B.E, closing, now, DefaultVehicleMassKg);   // ⭐ CE-19052 — two hulls: the mover is no 20 t frame
                    break;
                }
            }
        }

        /// <summary>The blade's push: <paramref name="b"/> moved by the pusher's displacement (and on, up to <see cref="PushMaxM"/>, until it clears the blade) — false (a stall)
        /// when its new place meets another hull, a frame or a wall.</summary>
        private bool PushAhead(EntityRepository repo, int a, int b, int n, Vector2 d)
        {
            ref var A = ref _hulls[a]; ref var B = ref _hulls[b];
            float step = d.Length();
            if (step < 1e-4f) return false;
            var dir = d / step;
            var to = B.C + d;
            for (float extra = 0f; HullsMeet(in A, A.C, A.U, in B, to); extra += 0.1f)
            {
                if (extra > PushMaxM) return false;
                to += dir * 0.1f;
            }
            for (int i = 0; i < n; i++)
                if (i != a && i != b && HullsMeet(in B, to, B.U, in _hulls[i], _hulls[i].C)) return false;   // ⛔ one level of push: a car pushing a car stalls
            var world = repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            ref readonly var tb = ref repo.GetComponentRO<SimTransform>(B.E);
            var from3 = tb.Position.AsVector3;
            if (world != null)
            {
                var front = to + dir * B.HalfL;
                if (world.SegmentBlocked(new Vector3(B.C.X + dir.X * B.HalfL, B.C.Y + dir.Y * B.HalfL, from3.Z + 1f), new Vector3(front.X, front.Y, from3.Z + 1f))) return false;
                var poses = FramePoses.Of(repo, world.FrameAssets);
                for (int i = 0; i < poses.Count; i++) if (poses[i].BoxHolds(new Vector3(front.X, front.Y, from3.Z + 1f), 0f)) return false;
            }
            if (!Fdp.Toolkit.Behavior.Embarkation.OwnsPosition(repo, B.E)) return false;   // ⛔ another node moves it: this one cannot
            float z = world != null ? world.SurfaceZ(to.X, to.Y, from3.Z) : from3.Z;
            ref var tw = ref repo.GetComponentRW<SimTransform>(B.E);
            tw.Position = new Vector3(to.X, to.Y, float.IsFinite(z) ? z : from3.Z);
            if (repo.IsComponentTypeRegistered<SimVelocity>() && repo.HasComponent<SimVelocity>(B.E)) repo.GetComponentRW<SimVelocity>(B.E).Linear = Vector3.Zero;
            B.C = to;
            return true;
        }

        private static Vector2 Axis(Quaternion r)
        {
            var f3 = Vector3.Transform(Vector3.UnitX, r);
            var u = new Vector2(f3.X, f3.Y);
            return u.LengthSquared() < 1e-6f ? Vector2.UnitX : Vector2.Normalize(u);
        }

        /// <summary>Hull <paramref name="h"/> placed at (<paramref name="c"/>, <paramref name="u"/>) overlaps hull <paramref name="o"/> at <paramref name="oc"/> (its own axis), heights too.</summary>
        private static bool HullsMeet(in Hull h, Vector2 c, Vector2 u, in Hull o, Vector2 oc)
        {
            if (h.Z1 < o.Z0 || h.Z0 > o.Z1) return false;
            float r = h.HalfL + h.HalfW + o.HalfL + o.HalfW;
            if (Vector2.DistanceSquared(c, oc) > r * r) return false;
            return Overlap(c, u, h.HalfL, h.HalfW, oc, o.U, o.HalfL, o.HalfW);
        }

        /// <summary>⭐ CE-5079 — drive over it: a lethal <see cref="HitEffect.Crush"/> (its Health owner marks it flat; its crew dies by the existing rule).</summary>
        private void CrushVehicle(EntityRepository repo, Entity victim, Entity by, double now)
        {
            long key = ((long)by.Index << 32) | (uint)victim.Index;
            if (_lastHit.TryGetValue(key, out double last) && now - last < RepeatSeconds) return;
            _lastHit[key] = now;
            if (!repo.Bus.IsRegistered<DamageAssessedEvent>() || !repo.HasComponent<Health>(victim) || repo.GetComponentRO<Health>(victim).Current <= 0f) return;
            VehicleCrushes++;
            float max = MathF.Max(1f, repo.GetComponentRO<Health>(victim).Max);
            repo.Bus.Publish(new DamageAssessedEvent { HitEntity = victim, TotalDamage = 2f * max, Effect = HitEffect.Crush, Source = by });
        }

        /// <summary>The pushed vehicle's harm, once per contact (the blade is not hurt).</summary>
        private void DamageOne(EntityRepository repo, Entity victim, Entity by, float closing, double now)
        {
            long key = ((long)by.Index << 32) | (uint)victim.Index;
            if (_lastHit.TryGetValue(key, out double last) && now - last < RepeatSeconds) return;
            _lastHit[key] = now;
            if (!repo.Bus.IsRegistered<DamageAssessedEvent>()) return;
            Hit(repo, victim, MathF.Max(0.02f, HarmFraction(closing, MassOr(repo, victim, DefaultVehicleMassKg), MassOr(repo, by, DefaultVehicleMassKg))), by);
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
                if (SumoDrives(repo, e)) continue;                                                     // ⭐ CE-5078 — nor is an HROT car while SUMO drives it (va-dozer-breach-wall)
                if (embarked && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e)) continue;   // carried in another vehicle
                if (!Fdp.Toolkit.Diagnostics.Gizmos.EntityFootprint.HullDimensions(repo, e, out float len, out float wid)) continue;
                if (Flat(repo, e)) continue;                                                           // ⭐ CE-5079 — a crushed hulk is flat: met by nothing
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

        private void Damage(EntityRepository repo, Entity frame, Entity vehicle, float closing, double now, float moverDefaultKg = DefaultFrameMassKg)
        {
            int lo = Math.Min(frame.Index, vehicle.Index), hi = Math.Max(frame.Index, vehicle.Index);   // ⭐ CE-5078 — a head-on pair is hurt ONCE (both movers decide it)
            long key = ((long)lo << 32) | (uint)hi;
            if (_lastHit.TryGetValue(key, out double last) && now - last < RepeatSeconds) return;
            _lastHit[key] = now;
            if (!repo.Bus.IsRegistered<DamageAssessedEvent>()) return;
            float mf = MassOr(repo, frame, moverDefaultKg), mv = MassOr(repo, vehicle, DefaultVehicleMassKg);
            Hit(repo, vehicle, HarmFraction(closing, mv, mf), frame);
            Hit(repo, frame, HarmFraction(closing, mf, mv), vehicle);
        }

        /// <summary>
        /// ⭐ <c>CE-3917</c> (behaviors' note: two T-72s touching at ~9 m/s each lost 82 % of their health) — the share of a contact's harm an ARMOURED
        /// hull keeps: 1 / (1 + armour / <see cref="ArmourReferenceMm"/>), the armour the struck face carries (RHA mm, kinetic). 0 mm (a car, a truck, a
        /// frame) keeps all of it; a T-72's ~500 mm front keeps 1/6. 📐 The mass law alone made a 41 t tank lose a car's share at the same closing speed.
        /// </summary>
        public static float ArmourShare(float armourMm) => armourMm <= 0f ? 1f : 1f / (1f + armourMm / ArmourReferenceMm);

        /// <summary>⭐ <c>CE-3917</c> — the armour (mm) at which a hull keeps half a contact's harm.</summary>
        public const float ArmourReferenceMm = 100f;

        private static void Hit(EntityRepository repo, Entity target, float fraction, Entity source)
        {
            if (fraction <= 0f || !repo.HasComponent<Health>(target) || repo.GetComponentRO<Health>(target).Current <= 0f) return;
            // ⭐ CE-3917 — the struck face's armour: the face the other hull came FROM (cold: once per contact, never per frame)
            if (repo.HasComponent<SimTransform>(target) && repo.HasComponent<SimTransform>(source)
                && CombatTkb.TryGetTemplate(repo, target, out var t) && t.GetDescriptor<CombatPlatformDefDto>() is { } platform)
            {
                var face = ArmorModel.FacingOf(repo.GetComponentRO<SimTransform>(target), repo.GetComponentRO<SimTransform>(source).Position);
                fraction *= ArmourShare(ArmorModel.ArmourFor(platform, face));
            }
            float max = MathF.Max(1f, repo.GetComponentRO<Health>(target).Max);
            repo.Bus.Publish(new DamageAssessedEvent { HitEntity = target, TotalDamage = fraction * max, Effect = HitEffect.Collision, Source = source });
        }

        private static float MassOr(EntityRepository repo, Entity e, float otherwise)
        {
            float m = VehicleImpactSystem.MassOf(repo, e);
            if (m <= 0f) m = DisplacementKg(repo, e);
            return m > 0f ? m : otherwise;
        }

        /// <summary>The share of the box length × beam × draught a hull fills under water (its block coefficient; a design value between a planing boat's ~0.4 and a ship's ~0.6).</summary>
        public const float BlockCoefficient = 0.5f;

        /// <summary>⭐ <c>CE-19052</c> — what a boat or ship weighs (kg): the water it displaces, from its type's length, beam and draught (no boat states a mass); 0 for anything else.
        /// 📐 Before, a 7 m RHIB, a landing craft and a ship all weighed the default, and of two equal boats the one that rammed counted 13 times heavier.</summary>
        public static float DisplacementKg(EntityRepository repo, Entity e)
            => CombatTkb.TryGetTemplate(repo, e, out var t) && t.GetDescriptor<HullParamsDto>() is { DraughtM: > 0f } hull && t.GetDescriptor<BodyGeometryDto>() is { Length: > 0f, Width: > 0f } g
                ? 1000f * BlockCoefficient * g.Length * g.Width * hull.DraughtM : 0f;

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
                    // ⭐ CE-2606 (behaviors, cross-lane) — a PASSENGER of this frame (in its own list) is carried, never pushed or crushed: 📐 the C-130's nine
                    //   paratroopers in ab-c130-heavy-drop-raid were all crushed at t 0 — on the first tick their IsEmbarkedTag is not yet there, the list already is
                    if (Fdp.Toolkit.Behavior.Embarkation.IsAboard(repo, m, f.Entity)) continue;
                    Box(f.Pieces, f.Position, f.Rotation, out var c, out var u, out float hx, out float hy, out float z0, out float z1);
                    if (p.Z > z1 || p.Z + BodyHeightM < z0) continue;   // above it or wholly under it
                    var v = new Vector2(-u.Y, u.X);
                    var d = new Vector2(p.X, p.Y) - c;
                    float lx = Vector2.Dot(d, u), ly = Vector2.Dot(d, v);
                    float ex = hx + BodyRadiusM, ey = hy + BodyRadiusM;
                    if (MathF.Abs(lx) >= ex || MathF.Abs(ly) >= ey) continue;
                    // ⭐⭐ CE-2606 — only a NEW contact, as for a vehicle (①): the frame moved INTO him this tick. Inside it where it stood last tick (or on its first
                    //   tick, nothing having moved) he was not run over — 📐 the C-130's paratroopers on the run's first tick, before the load had boarded them
                    //   (no passenger list, no embark tag yet): all nine crushed at t 0
                    if (!_prev.TryGetValue(f.Entity, out var was) || InsideBox(f.Pieces, was.P, was.R, p)) continue;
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

        /// <summary>⭐ CE-2606 — does the frame's box at (<paramref name="pos"/>, <paramref name="rot"/>), grown by his radius, hold any part of his body (feet to head)?</summary>
        private static bool InsideBox(FramePieces pieces, Vector3 pos, Quaternion rot, Vector3 p)
        {
            Box(pieces, pos, rot, out var c, out var u, out float hx, out float hy, out float z0, out float z1);
            if (p.Z > z1 || p.Z + BodyHeightM < z0) return false;
            var v = new Vector2(-u.Y, u.X);
            var d = new Vector2(p.X, p.Y) - c;
            return MathF.Abs(Vector2.Dot(d, u)) < hx + BodyRadiusM && MathF.Abs(Vector2.Dot(d, v)) < hy + BodyRadiusM;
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
            _rememberTick++;
            // ⭐ CE-5078 — every HROT hull too (after the carry, so a ride on a deck is never a "move into" anything)
            int n = GatherHulls(repo);
            for (int i = 0; i < n; i++)
            {
                ref readonly var t = ref repo.GetComponentRO<SimTransform>(_hulls[i].E);
                _prevHull[_hulls[i].E] = new Prev { P = t.Position.AsVector3, R = t.Rotation, Tick = _rememberTick };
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
