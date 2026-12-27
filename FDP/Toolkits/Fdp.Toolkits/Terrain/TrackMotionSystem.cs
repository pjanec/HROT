using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replication.Components;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3613</c> (D1) + <c>CE-3614</c> (D2) — 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.6a, §7.10 — the ONE mover of cars on tracks
    /// (lifts and trains), on the node that OWNS the car's position (the Muscle: <c>HrotOwnershipGroups.HasKinematics</c> takes a <see cref="TrackDto"/> type). Each tick, per car:
    /// <list type="number">
    /// <item>its <see cref="TrackState"/> is added WITH its value the first time (its origin = where it was placed, at its nearest stop);</item>
    /// <item>the calls (<see cref="TrackCallEvent"/>) are queued, FIFO, a stop already queued not twice (TR-4);</item>
    /// <item>its phase steps: a call ⇒ shut doors ⇒ run to the stop (±1 cm) ⇒ open its door and the landing's (unlocked) ⇒ hold ⇒ close — ⛔ a door closes only when its doorway is clear
    /// (it reopens), and the car moves only with both doors SHUT and its swept path clear (TR-5); a landing door the car is not at is LOCKED, so nobody opens it onto an empty shaft;</item>
    /// <item>a shuttle (<see cref="Track.Dwell"/> &gt; 0) runs its stops back and forth by itself, standing <see cref="Track.Dwell"/> at each;</item>
    /// <item>a trailing car (<see cref="TrackCoupling"/>) is put <see cref="TrackCoupling.Behind"/> metres behind its leader on the leader's route, after every leader.</item>
    /// </list>
    /// The riders are carried AFTER it by <see cref="CarrySystem"/> (<c>[UpdateAfter]</c> there). The doors are driven by <see cref="DoorCommandEvent"/> (another entity: a command,
    /// never a write). Allocation-free in the steady state: a car's stops and doors are found once and cached (R-2084).
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public sealed class TrackMotionSystem : IEcsModuleSystem
    {
        /// <summary>How long a lift stands open after a stop when nobody holds it (s).</summary>
        public const float HoldOpenSeconds = 4f;
        /// <summary>⭐ CE-15027 — how long after its doors should be shut the car tells them to close once more (s).</summary>
        public const float CloseAgainSeconds = 1f;
        /// <summary>A car arrives when within this of its stop (m) — then it is put exactly on it.</summary>
        public const float ArriveM = 0.005f;
        /// <summary>A car's acceleration and braking (m/s²).</summary>
        public const float AccelMps2 = 1.0f;
        /// <summary>A doorway is clear when no body stands within this of its middle (m, horizontally; and within <see cref="DoorwayHeightM"/> over its sill).</summary>
        public const float DoorwayClearM = 0.55f;
        /// <summary>See <see cref="DoorwayClearM"/>.</summary>
        public const float DoorwayHeightM = 2.0f;
        /// <summary>Where a lift's doorway lies from its car's middle, toward its landing (m) — its landing door is the terrain door within <see cref="DoorFindM"/> of there.</summary>
        public const float DoorwayOutM = 1.0f;
        /// <summary>See <see cref="DoorwayOutM"/>.</summary>
        public const float DoorFindM = 0.8f;
        /// <summary>A car's swept path is clear when no body that does not ride it stands within this of its column (m).</summary>
        public const float SweptHalfM = 0.85f;
        /// <summary>A car's cabin height (m): a body standing this much over its floor is not in its way.</summary>
        public const float CabinHeightM = 2.4f;

        private sealed class Plan
        {
            public Vector3[] Stops = Array.Empty<Vector3>();
            public float[] StopS = Array.Empty<float>();
            public Entity CarDoor = Entity.Null;
            public Entity[] LandingDoors = Array.Empty<Entity>();
            public string?[] LandingKeys = Array.Empty<string?>();
            public double NextResolve;
        }

        [Fdp.Core.WorldDerived("a car's stops and doors, found from the static world once per car")]
        private readonly Dictionary<Entity, Plan> _plans = new();
        [Fdp.Core.WorldDerived("scratch for TrackStops.Of")]
        private readonly List<Vector3> _scratch = new();
        [Fdp.Core.WorldDerived("the calls read this tick")]
        private readonly List<TrackCallEvent> _calls = new();
        private TerrainWorld? _world;
        private int _epoch;
        private EntityRepository? _repo;
        private EntityQuery? _cars, _bodies;

        /// <summary>Ticks in which a car was held by a body in its doorway or its path (rails).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter")]
        public long Held { get; private set; }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<Track>() || !repo.IsComponentTypeRegistered<TrackState>()) return;
            var world = repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            if (world == null) return;
            // ⭐ CE-16015 — a same-terrain reload keeps both instances: the plans (stops, door entities) go at any world replacement
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(view, ref _epoch) || !ReferenceEquals(world, _world) || !ReferenceEquals(repo, _repo)) { _plans.Clear(); _world = world; _repo = repo; _cars = _bodies = null; }
            _cars ??= repo.Query().With<Track>().With<SimTransform>().WithOwned<SimTransform>().Build();
            if (_bodies == null && repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>())
                _bodies = repo.Query().With<SimTransform>().With<Fdp.Toolkit.Combat.Components.Health>().Build();
            double now = repo.HasSingletonUnmanaged<GlobalTime>() ? repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : 0d;

            _calls.Clear();
            _health = repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>();
            if (repo.Bus.IsRegistered<TrackCallEvent>())
                foreach (ref readonly var c in repo.ReadEvents<TrackCallEvent>()) _calls.Add(c);

            bool coupled = repo.IsComponentTypeRegistered<TrackCoupling>();
            // ⭐ CE-5075 (user 2026-12-22: "wrecks stay standable") — a train with a DESTROYED car stops whole: its lead car is marked here (serial, a reused set — no allocation once grown)
            _wrecked.Clear();
            if (coupled && _health)
                foreach (var car in _cars)
                    if (repo.HasComponent<TrackCoupling>(car) && Fdp.Toolkit.Combat.CombatLife.IsDestroyed(repo, car)) _wrecked.Add(RootOf(repo, car));
            // leaders first (a car that runs its own route), then the trailing cars on their leaders' routes
            foreach (var car in _cars)
            {
                if (coupled && repo.HasComponent<TrackCoupling>(car)) continue;
                StepLeader(repo, world, car, deltaTime, now);
            }
            if (coupled)
                for (int pass = 0; pass < 4; pass++)   // a trailing car may lead another: up to four deep
                    foreach (var car in _cars)
                        if (repo.HasComponent<TrackCoupling>(car)) StepTrailer(repo, car, pass);
        }

        // ── a car on its own route ───────────────────────────────────────────────────────────────

        [Fdp.Core.FrameScratch("the lead cars of trains with a destroyed car, cleared and rebuilt at the top of every tick")]
        private readonly HashSet<Entity> _wrecked = new();
        [Fdp.Core.FrameScratch("set at the top of every run")]
        private bool _health;

        /// <summary>The first car of <paramref name="car"/>'s train (itself when it leads).</summary>
        private static Entity RootOf(EntityRepository repo, Entity car)
        {
            for (int d = 0; d < 4 && repo.HasComponent<TrackCoupling>(car); d++)
            {
                var up = TrackCoupling.LeaderOf(repo, repo.GetComponentRO<TrackCoupling>(car));
                if (!repo.IsAlive(up)) break;
                car = up;
            }
            return car;
        }

        private void StepLeader(EntityRepository repo, TerrainWorld world, Entity car, float dt, double now)
        {
            ref readonly var track = ref repo.GetComponentRO<Track>(car);
            var plan = PlanOf(repo, world, car, in track);
            if (plan.Stops.Length == 0) return;
            if (!repo.HasComponent<TrackState>(car))
            {
                var tf0 = repo.GetComponentRO<SimTransform>(car);
                byte at = NearestStop(plan, tf0.Position.AsVector3);
                repo.AddComponent(car, new TrackState { Origin = tf0.Position.AsVector3, Yaw = YawOf(tf0.Rotation), S = plan.StopS[at], At = at, Target = TrackState.None,
                                                        Phase = track.Dwell > 0f ? TrackPhase.Opening : TrackPhase.Idle });
                LockLandings(repo, plan, at, open: track.Dwell > 0f);
                if (track.Dwell > 0f) OpenDoors(repo, plan, at);
                return;
            }
            var st = repo.GetComponentRO<TrackState>(car);
            // ⭐⭐ CE-5075 (user 2026-12-22: "wrecks stay standable") — a DESTROYED car (or a train with one) is a WRECK: held where it is (a lift's safety brake, a train on its
            //   rails), its doors jammed as they are, its calls dropped. ⛔ Its floor still carries: the men in it stand in it and leave by an open door or a breach (design §7.7).
            if (_health && (Fdp.Toolkit.Combat.CombatLife.IsDestroyed(repo, car) || _wrecked.Contains(car)))
            {
                if (st.Phase != TrackPhase.Idle || st.V != 0f || st.CallCount != 0)
                {
                    st.V = 0f; st.CallCount = 0; st.Calls = 0; st.Target = TrackState.None; st.Phase = TrackPhase.Idle; st.PhaseTime = 0f;
                    repo.SetComponent(car, st);
                }
                Speed(repo, car, Vector3.Zero);
                return;
            }
            for (int i = 0; i < _calls.Count; i++)
                if (_calls[i].Car == car) st.Enqueue(_calls[i].Stop);
            if (now >= plan.NextResolve) ResolveDoors(repo, world, car, plan, now);

            st.PhaseTime += dt;
            switch (st.Phase)
            {
                case TrackPhase.Idle:
                    if (st.CallCount > 0)
                    {
                        byte next = st.Dequeue();
                        if (next >= plan.Stops.Length) break;
                        if (next == st.At) { Enter(ref st, TrackPhase.Opening); OpenDoors(repo, plan, st.At); }
                        else { st.Target = next; Enter(ref st, TrackPhase.Closing); CloseDoors(repo, plan, st.At); }   // ⭐ TR-5 — every departure through Closing: it leaves only with both doors SHUT
                    }
                    break;
                case TrackPhase.Opening:
                    if (st.PhaseTime >= track.DoorSeconds) Enter(ref st, TrackPhase.Open);
                    break;
                case TrackPhase.Open:
                {
                    // a call for the stop it stands at keeps it open; the next call (or a shuttle's next stop) closes it after its hold
                    while (st.CallCount > 0 && st.CallAt(0) == st.At) { st.Dequeue(); st.PhaseTime = 0f; }
                    float hold = track.Dwell > 0f ? track.Dwell : HoldOpenSeconds;
                    // ⭐ CE-15027 (found walking tutorial T80) — or it was already leaving when a man stepped into its door: the call is no longer queued, it is the Target. 📐 It stood open for good, its rider inside
                    if (st.PhaseTime >= hold && (st.CallCount > 0 || st.Target != TrackState.None || track.Dwell > 0f))
                    {
                        if (!DoorwaysClear(repo, car, plan, st.At)) { Held++; break; }
                        Enter(ref st, TrackPhase.Closing);
                        CloseDoors(repo, plan, st.At);
                    }
                    break;
                }
                case TrackPhase.Closing:
                    if (!DoorwaysClear(repo, car, plan, st.At))   // ⭐ TR-5 — a door closes only when its doorway is clear: it opens again
                    {
                        Held++;
                        Enter(ref st, TrackPhase.Opening);
                        OpenDoors(repo, plan, st.At);
                        break;
                    }
                    if (st.PhaseTime >= track.DoorSeconds && DoorsShut(repo, plan, st.At))
                    {
                        LockLanding(repo, plan, st.At);
                        if (st.Target == TrackState.None)
                        {
                            if (st.CallCount > 0) st.Target = st.Dequeue();
                            else if (track.Dwell > 0f) st.Target = ShuttleNext(plan, st);
                        }
                        if (st.Target >= plan.Stops.Length || st.Target == st.At) { st.Target = TrackState.None; Enter(ref st, TrackPhase.Idle); }
                        else { st.At = TrackState.None; Enter(ref st, TrackPhase.Moving); }
                    }
                    // ⭐ CE-15027 — a door that did not shut is told AGAIN: it refuses while a man is still in its leaf's way, and one refused request left the car waiting at an open landing door for good
                    else if (st.PhaseTime >= track.DoorSeconds + CloseAgainSeconds) { st.PhaseTime = 0f; CloseDoors(repo, plan, st.At); }
                    break;
                case TrackPhase.Moving:
                {
                    if (st.Target >= plan.Stops.Length) { Enter(ref st, TrackPhase.Idle); break; }
                    st.At = TrackState.None;
                    float goal = plan.StopS[st.Target];
                    float dist = goal - st.S;
                    var tf = repo.GetComponentRO<SimTransform>(car);
                    if (!PathClear(repo, car, in track, tf.Position.AsVector3, MathF.Sign(dist))) { Held++; st.V = 0f; Speed(repo, car, Vector3.Zero); break; }
                    // it brakes into the stop (√(2·a·d)) and ⭐ starts the same way: never more than AccelMps2 faster than its last tick (📐 a train went 0 → 8 m/s in one tick)
                    //   (its own speed, TrackState.V: 📐 a car TYPE carries no SimVelocity — read from there, the limit did nothing)
                    float speed = MathF.Min(MathF.Min(track.Speed, st.V + AccelMps2 * dt), MathF.Sqrt(2f * AccelMps2 * MathF.Abs(dist)) + 0.05f);
                    st.V = speed;
                    float step = speed * dt;
                    if (MathF.Abs(dist) <= MathF.Max(ArriveM, step))
                    {
                        st.S = goal;   // ⭐ D1 ① — exactly at the floor's height
                        st.At = st.Target; st.Target = TrackState.None;
                        Place(repo, car, plan, in track, in st, dt);
                        Enter(ref st, TrackPhase.Opening);
                        UnlockLanding(repo, plan, st.At);
                        OpenDoors(repo, plan, st.At);
                        break;
                    }
                    st.S += MathF.Sign(dist) * step;
                    Place(repo, car, plan, in track, in st, dt);
                    break;
                }
            }
            if (st.Phase != TrackPhase.Moving) { st.V = 0f; Speed(repo, car, Vector3.Zero); }
            repo.SetComponent(car, st);
        }

        private static void Enter(ref TrackState st, TrackPhase phase) { st.Phase = phase; st.PhaseTime = 0f; }

        private static byte ShuttleNext(Plan plan, in TrackState st)
        {
            // back and forth: on from the last stop it came from
            int n = plan.Stops.Length;
            if (n < 2 || st.At >= n) return TrackState.None;
            bool forward = st.At == 0 || (st.At < n - 1 && st.Calls == 0 && st.Target != 1);   // from stop 0 onward, from the last back
            if (st.At == n - 1) forward = false;
            return (byte)(forward ? st.At + 1 : st.At - 1);
        }

        // ── where the car is put ─────────────────────────────────────────────────────────────────

        private static void Place(EntityRepository repo, Entity car, Plan plan, in Track track, in TrackState st, float dt)
        {
            var pos = PointAt(plan, st.S, out var dir, track.Kind, st.Yaw);
            ref var tf = ref repo.GetComponentRW<SimTransform>(car);
            var was = tf.Position.AsVector3;
            tf.Position = pos;
            tf.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(dir.Y, dir.X));
            Speed(repo, car, dt > 0f ? (pos - was) / dt : Vector3.Zero);
        }

        private static void Speed(EntityRepository repo, Entity car, Vector3 v)
        {
            if (!repo.HasComponent<SimVelocity>(car)) return;
            ref var vel = ref repo.GetComponentRW<SimVelocity>(car);
            vel.Linear = v; vel.Angular = Vector3.Zero;
        }

        /// <summary>The point <paramref name="s"/> metres along the stops' line (a lift: straight up its column, facing its yaw; a train: along its route, facing along it).</summary>
        private static Vector3 PointAt(Plan plan, float s, out Vector2 dir, TrackKind kind, float yaw)
        {
            var stops = plan.Stops;
            if (kind == TrackKind.Vertical || stops.Length < 2)
            {
                dir = TrackStops.Forward(yaw);
                return new Vector3(stops[0].X, stops[0].Y, stops[0].Z + s);
            }
            int i = 0;
            while (i + 2 < stops.Length && s > plan.StopS[i + 1]) i++;
            float a = plan.StopS[i], b = plan.StopS[i + 1];
            float t = b > a ? Math.Clamp((s - a) / (b - a), s < a ? float.NegativeInfinity : 0f, s > b && i + 2 >= stops.Length ? float.PositiveInfinity : 1f) : 0f;
            var d = stops[i + 1] - stops[i];
            var xy = new Vector2(d.X, d.Y);
            dir = xy.LengthSquared() > 1e-8f ? Vector2.Normalize(xy) : TrackStops.Forward(yaw);
            return stops[i] + d * t;
        }

        // ── a trailing car ───────────────────────────────────────────────────────────────────────

        private void StepTrailer(EntityRepository repo, Entity car, int pass)
        {
            ref readonly var link = ref repo.GetComponentRO<TrackCoupling>(car);
            var leader = TrackCoupling.LeaderOf(repo, link);
            if (!repo.IsAlive(leader) || !repo.HasComponent<TrackState>(leader) || !repo.HasComponent<Track>(leader)) return;
            var root = leader;
            float behind = link.Behind;
            for (int d = 0; d < 4 && repo.HasComponent<TrackCoupling>(root); d++)   // the route is the FIRST car's
            {
                ref readonly var up = ref repo.GetComponentRO<TrackCoupling>(root);
                var upLeader = TrackCoupling.LeaderOf(repo, up);
                if (!repo.IsAlive(upLeader)) return;
                behind += up.Behind; root = upLeader;
            }
            if (!_plans.TryGetValue(root, out var plan) || plan.Stops.Length == 0 || !repo.HasComponent<TrackState>(root)) return;
            var lead = repo.GetComponentRO<TrackState>(root);
            ref readonly var track = ref repo.GetComponentRO<Track>(root);
            var st = repo.HasComponent<TrackState>(car) ? repo.GetComponentRO<TrackState>(car) : new TrackState { At = TrackState.None, Target = TrackState.None };
            st.Origin = lead.Origin; st.Yaw = lead.Yaw; st.S = lead.S - behind; st.Phase = lead.Phase; st.PhaseTime = lead.PhaseTime;
            st.At = TrackState.None; st.Target = lead.Target;
            if (!repo.HasComponent<TrackState>(car)) { repo.AddComponent(car, st); }
            Place(repo, car, plan, in track, in st, pass == 0 ? _lastDt : 0f);
            repo.SetComponent(car, st);
        }

        private const float _lastDt = 1f / 60f;   // ⚠ the trailing car's velocity step: a fixed 1/60, never this tick's dt

        // ── the plan: stops and doors, found once ────────────────────────────────────────────────

        private Plan PlanOf(EntityRepository repo, TerrainWorld world, Entity car, in Track track)
        {
            if (_plans.TryGetValue(car, out var plan)) return plan;
            plan = new Plan();
            Vector3 origin; float yaw;
            if (repo.HasComponent<TrackState>(car)) { var s = repo.GetComponentRO<TrackState>(car); origin = s.Origin; yaw = s.Yaw; }
            else { var tf = repo.GetComponentRO<SimTransform>(car); origin = tf.Position.AsVector3; yaw = YawOf(tf.Rotation); }
            IReadOnlyList<Vector2>? route = track.Kind == TrackKind.Path && repo.HasComponentByTypeId(car, GlobalComponentIds.EditablePolyline)
                                            && repo.GetManagedComponentByTypeId(car, GlobalComponentIds.EditablePolyline) is IAreaOutline o ? o.Points : null;
            TrackStops.Of(world, track.Kind, origin, yaw, route, _scratch);
            plan.Stops = _scratch.ToArray();
            plan.StopS = new float[plan.Stops.Length];
            for (int i = 1; i < plan.Stops.Length; i++)
                plan.StopS[i] = track.Kind == TrackKind.Vertical ? plan.Stops[i].Z - plan.Stops[0].Z : plan.StopS[i - 1] + Vector3.Distance(plan.Stops[i - 1], plan.Stops[i]);
            plan.LandingDoors = new Entity[plan.Stops.Length];
            plan.LandingKeys = new string?[plan.Stops.Length];
            if (track.Kind == TrackKind.Vertical)
                for (int i = 0; i < plan.Stops.Length; i++)
                {
                    var at = new Vector2(plan.Stops[i].X, plan.Stops[i].Y) + TrackStops.Forward(yaw) * DoorwayOutM;
                    float best = DoorFindM;
                    for (int d = 0; d < world.Doors.Count; d++)
                    {
                        var door = world.Doors[d];
                        float dist = Vector2.Distance(door.Center, at);
                        if (dist < best && MathF.Abs(door.SillZ - plan.Stops[i].Z) < 0.5f) { best = dist; plan.LandingKeys[i] = door.Key; }
                    }
                }
            _plans[car] = plan;
            return plan;
        }

        private static void ResolveDoors(EntityRepository repo, TerrainWorld world, Entity car, Plan plan, double now)
        {
            bool missing = false;
            for (int i = 0; i < plan.LandingKeys.Length; i++)
                if (plan.LandingKeys[i] is { } key && !repo.IsAlive(plan.LandingDoors[i]))
                {
                    plan.LandingDoors[i] = new TerrainObjectRef(key).Resolve(repo);
                    missing |= plan.LandingDoors[i].IsNull;
                }
            if (!repo.IsAlive(plan.CarDoor) && repo.IsComponentTypeRegistered<NetworkIdentity>() && repo.HasComponent<NetworkIdentity>(car))
            {
                plan.CarDoor = new TerrainObjectRef(FrameDoors.KeyOf(repo.GetComponentRO<NetworkIdentity>(car).Value, 0)).Resolve(repo);
                missing |= plan.CarDoor.IsNull;
            }
            plan.NextResolve = missing ? now + 1.0 : double.MaxValue;   // found ⇒ never again (a lost door is re-resolved only if it dies: IsAlive above)
        }

        private static byte NearestStop(Plan plan, Vector3 at)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < plan.Stops.Length; i++) { float d = Vector3.DistanceSquared(plan.Stops[i], at); if (d < bd) { bd = d; best = i; } }
            return (byte)best;
        }

        /// <summary>The heading (rad, CCW from +X) of a car placed with <paramref name="q"/> — its track's frame (also the editor's born route, CE-6623).</summary>
        public static float YawOf(Quaternion q) => MathF.Atan2(2f * (q.W * q.Z + q.X * q.Y), 1f - 2f * (q.Y * q.Y + q.Z * q.Z));

        // ── doors ────────────────────────────────────────────────────────────────────────────────

        private static void Command(EntityRepository repo, Entity door, DoorVerb verb)
        {
            if (door.IsNull || !repo.IsAlive(door) || !repo.Bus.IsRegistered<DoorCommandEvent>()) return;
            repo.Bus.Publish(new DoorCommandEvent { Door = door, Verb = verb });
        }

        private static void OpenDoors(EntityRepository repo, Plan plan, byte at)
        {
            Command(repo, plan.CarDoor, DoorVerb.Open);
            if (at < plan.LandingDoors.Length) { Command(repo, plan.LandingDoors[at], DoorVerb.Unlock); Command(repo, plan.LandingDoors[at], DoorVerb.Open); }
        }

        private static void CloseDoors(EntityRepository repo, Plan plan, byte at)
        {
            Command(repo, plan.CarDoor, DoorVerb.Close);
            if (at < plan.LandingDoors.Length) Command(repo, plan.LandingDoors[at], DoorVerb.Close);
        }

        private static void LockLanding(EntityRepository repo, Plan plan, byte at)
        {
            if (at < plan.LandingDoors.Length) Command(repo, plan.LandingDoors[at], DoorVerb.Lock);
        }

        private static void UnlockLanding(EntityRepository repo, Plan plan, byte at)
        {
            if (at < plan.LandingDoors.Length) Command(repo, plan.LandingDoors[at], DoorVerb.Unlock);
        }

        /// <summary>Every landing door the car is not at is LOCKED (nobody opens it onto an empty shaft); the one it is at is left as authored, or opened.</summary>
        private static void LockLandings(EntityRepository repo, Plan plan, byte at, bool open)
        {
            for (int i = 0; i < plan.LandingDoors.Length; i++) if (i != at) Command(repo, plan.LandingDoors[i], DoorVerb.Lock);
        }

        private static bool IsShut(EntityRepository repo, Entity door)
            => door.IsNull || !repo.IsAlive(door) || !repo.HasComponent<DoorState>(door) || repo.GetComponentRO<DoorState>(door).State is TerrainDoorState.Closed or TerrainDoorState.Locked;

        private static bool DoorsShut(EntityRepository repo, Plan plan, byte at)
            => IsShut(repo, plan.CarDoor) && (at >= plan.LandingDoors.Length || IsShut(repo, plan.LandingDoors[at]));

        /// <summary>⭐ TR-5 — no body in the car's doorway (between its middle and its landing) at stop <paramref name="at"/>; a train's side doors: no body standing across its gaps
        /// is judged by its riders' own walk (a gap is no door). Bodies riding the car itself, standing inside it, do not hold the door.</summary>
        private bool DoorwaysClear(EntityRepository repo, Entity car, Plan plan, byte at)
        {
            if (_bodies == null || at >= plan.Stops.Length || plan.LandingKeys.Length == 0) return true;
            if (repo.GetComponentRO<Track>(car).Kind != TrackKind.Vertical) return true;   // ⭐ a train's side openings are GAPS, not doors: its riders' own walk judges them. 📐 mb-train: riders standing 1 m ahead of car 1's middle held the train 9 s
            var stop = plan.Stops[at];
            var tf = repo.GetComponentRO<SimTransform>(car);
            var fwd = TrackStops.Forward(YawOf(tf.Rotation));
            var door = new Vector2(stop.X, stop.Y) + fwd * DoorwayOutM;
            var inner = new Vector2(stop.X, stop.Y) + fwd * (DoorwayOutM - 0.35f);
            foreach (var b in _bodies)
            {
                if (b == car) continue;
                var p = repo.GetComponentRO<SimTransform>(b).Position.AsVector3;
                if (p.Z < stop.Z - 0.3f || p.Z > stop.Z + DoorwayHeightM) continue;
                var xy = new Vector2(p.X, p.Y);
                if (Vector2.Distance(xy, door) < DoorwayClearM || Vector2.Distance(xy, inner) < DoorwayClearM * 0.7f) return false;
            }
            return true;
        }

        /// <summary>⭐ D2 ③ — nothing that does not ride the car stands in its way: within its column, between its floor and its roof one step ahead (a lift: above it going up,
        /// under it going down; a train: in front of it along its route).</summary>
        private bool PathClear(EntityRepository repo, Entity car, in Track track, Vector3 at, float sign)
        {
            if (_bodies == null) return true;
            bool aboard = repo.IsComponentTypeRegistered<Aboard>();
            int id = repo.IsComponentTypeRegistered<NetworkIdentity>() && repo.HasComponent<NetworkIdentity>(car) ? repo.GetComponentRO<NetworkIdentity>(car).Value : 0;
            foreach (var b in _bodies)
            {
                if (b == car) continue;
                if (aboard && repo.HasComponent<Aboard>(b) && repo.GetComponentRO<Aboard>(b).Frame.NetworkId == id && id != 0) continue;   // he rides it
                var p = repo.GetComponentRO<SimTransform>(b).Position.AsVector3;
                if (track.Kind == TrackKind.Vertical)
                {
                    if (MathF.Abs(p.X - at.X) > SweptHalfM || MathF.Abs(p.Y - at.Y) > SweptHalfM) continue;
                    if (sign > 0f ? (p.Z > at.Z + CabinHeightM - 0.2f && p.Z < at.Z + CabinHeightM + 0.5f) : (p.Z < at.Z - 0.05f && p.Z > at.Z - 0.6f)) return false;
                }
            }
            return true;
        }
    }
}
