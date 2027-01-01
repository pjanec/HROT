using System;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐ CE-2168 (Motion Domains MD-B, MD-C, MD-D) — moves every AIR body this node owns the position of: its <see cref="Locomotion"/>
    /// class picks the model (<see cref="MotionModelTable"/>), the body's <see cref="NavigationIntent"/> drives it — <c>Mode = Manual</c>
    /// with a <see cref="ManualDrive"/> through <see cref="IMotionModel.Manual"/>, anything else through
    /// <see cref="IMotionModel.Autonomous"/>. A ground body is not touched (no air class), and <c>LinearKinematicsSystem</c> skips
    /// every body with a <see cref="Locomotion"/>, so nothing is integrated twice.
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public sealed class AirMotionSystem : IEcsModuleSystem
    {
        /// <summary>⭐ Air Ops slice 2 — the routes a <c>FollowRoute</c> intent names (<see cref="NavigationIntent.RouteEntityId"/>); the
        /// host supplies it (Hrot.Core's route source). Null ⇒ a route order hovers, awaiting a path.</summary>
        public IRouteSource? RouteSource { get; init; }

        [Fdp.Core.WorldDerived("scratch refilled per route read")]
        private readonly System.Collections.Generic.List<NavRouteWaypoint> _waypoints = new();

        [Fdp.Core.FrameScratch("the vehicles somebody is getting into or out of this tick")]
        private readonly System.Collections.Generic.HashSet<Entity> _inDoorways = new();

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<Locomotion>()) return;
            bool intents = repo.IsComponentTypeRegistered<NavigationIntent>();
            bool drives = repo.IsComponentTypeRegistered<ManualDrive>();
            var terrain = Fdp.Toolkit.World.WorldQuery.Of(repo);
            _inDoorways.Clear();   // ⭐ CE-13447
            if (repo.IsComponentTypeRegistered<LinkTraversal>())
                foreach (var man in repo.Query().With<LinkTraversal>().Build())
                    if (repo.GetComponentRO<LinkTraversal>(man) is { Kind: TraversalKind.EnterVehicle or TraversalKind.ExitVehicle } door) _inDoorways.Add(door.Vehicle);
            var query = repo.Query().With<Locomotion>().With<SimTransform>().WithOwned<SimTransform>().With<SimVelocity>().Build();
            foreach (var e in query) Step(repo, e, intents, drives, terrain, deltaTime);
            // ⭐ airborne insertion B-1/B-2 (D-1, D-2) — a man coming down a rope or under a canopy: his Descent makes his class Rope /
            //   Parachute (Locomotions.Of reads it first); a man whose type states no Gen.Locomotion is moved here too
            if (repo.IsComponentTypeRegistered<Descent>())
                foreach (var e in repo.Query().With<Descent>().With<SimTransform>().WithOwned<SimTransform>().With<SimVelocity>().Without<Locomotion>().Build())
                    Step(repo, e, intents, drives, terrain, deltaTime);
        }

        /// <summary>
        /// ⭐ CE-3293 S5 — compiles every owned air body's route path WITHOUT moving it: the paused-time half of this system
        /// (<see cref="AirRouteCompileSystem"/>), so a route edited while time stands still is flown as drawn. The same compile the
        /// step runs (<see cref="EnsurePath"/>) — one implementation.
        /// </summary>
        internal void CompilePaths(EntityRepository repo)
        {
            if (!repo.IsComponentTypeRegistered<Locomotion>() || !repo.IsComponentTypeRegistered<NavigationIntent>()) return;
            var terrain = Fdp.Toolkit.World.WorldQuery.Of(repo);
            foreach (var e in repo.Query().With<Locomotion>().With<SimTransform>().WithOwned<SimTransform>().With<NavigationIntent>().Build())
            {
                var cls = Locomotions.Of(repo, e);
                if (Locomotions.DomainOf(cls) != MotionDomain.Air) continue;
                var intent = repo.GetComponentRO<NavigationIntent>(e);
                if (intent.Mode == NavigationMode.FollowRoute) EnsurePath(repo, e, in intent, terrain, cls);
                else if (intent.Mode == NavigationMode.FlyIndoors) EnsureIndoor(repo, e, in intent, terrain);   // ⭐ CE-13076
            }
        }

        private void Step(EntityRepository repo, Entity e, bool intents, bool drives, Fdp.Toolkit.World.IWorldQuery? terrain, float deltaTime)
        {
            var cls = Locomotions.Of(repo, e);
            if (Locomotions.DomainOf(cls) != MotionDomain.Air) return;
            var model = MotionModelTable.Model(cls);
            if (model == null) return;

            // ⭐⭐ CE-13447 (Vehicle Appearance §6h.3; DB-4 for aircraft) — on the ground with somebody in its doorway it stays there, whatever its orders. 📐 lc-showcase-air-ambulance: the paramedic had gone round the nose to his
            //   door, and the machine took off the moment he was given his seat: he was in it at once
            if (!Flying(repo, e) && (_inDoorways.Contains(e) || Fdp.Toolkit.Behavior.BoardingDoors.AnyoneGettingIn(repo, e)))
            {
                repo.GetComponentRW<SimVelocity>(e).Linear = default;
                return;
            }

            var intent = intents && repo.HasComponent<NavigationIntent>(e) ? repo.GetComponentRO<NavigationIntent>(e) : default;
            // ⭐ CE-13135 — a plane in a runway procedure is not on its route; the climb-out's end asks for a fresh path from where it is then
            bool fresh = false, onField = false;
            if (cls == LocomotionClass.FixedWing && repo.IsComponentTypeRegistered<FieldProcedure>() && repo.HasComponent<FieldProcedure>(e))
            {
                var field = repo.GetComponentRO<FieldProcedure>(e);
                onField = field.Stage != FieldStage.None;
                if (!onField && field.Replan) { fresh = true; repo.GetComponentRW<FieldProcedure>(e).Replan = false; }
            }
            if (intent.Mode == NavigationMode.FollowRoute && !onField) EnsurePath(repo, e, in intent, terrain, cls, fresh);
            else if (intent.Mode == NavigationMode.FlyIndoors) EnsureIndoor(repo, e, in intent, terrain);   // ⭐ CE-13076
            // ⭐⭐ CE-14032 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §77) — a point move to a place ON A SHIP (the frame-local destination of LocomotionMoveTo.WalkAboard): flown to where that place is
            //   NOW, and near her IN HER FRAME — she carries it, its own speed is measured against her deck. ⛔ Braking for a point that slides away leaves it behind by v²/2a (📐 10 m at 8 m/s): it never arrives
            var deck = System.Numerics.Vector3.Zero;
            if (cls == LocomotionClass.Rotorcraft && Fdp.Toolkit.Navigation.NavigationDestination.TryFrame(repo, in intent, out var ship))
            {
                intent.FinalDestination = Fdp.Toolkit.Navigation.NavigationDestination.Of(repo, e, in intent);
                if (Flying(repo, e)) deck = DeckVelocity(repo, e, in intent, in ship);
            }
            // ⭐ CE-14037 — and it CLIMBS OFF her in her frame: straight up from its spot, not from a point the deck slides away under
            else if (cls == LocomotionClass.Rotorcraft && Flying(repo, e) && repo.IsComponentTypeRegistered<NavigationStatus>() && repo.HasComponent<NavigationStatus>(e)
                     && repo.GetComponentRO<NavigationStatus>(e) is { Phase: NavigationPhase.TakingOff } off && off.IntentId == intent.IntentId
                     && (terrain as Fdp.Toolkit.Terrain.TerrainWorldQuery)?.Doors?.Frames is { Count: > 0 } decks)
            {
                var at = repo.GetComponentRO<SimTransform>(e).Position.AsVector3;
                int i = Fdp.Toolkit.Terrain.TerrainWorld.FloorFrameAt(decks, new System.Numerics.Vector3(at.X, at.Y, terrain!.SurfaceZ(at.X, at.Y, at.Z)), global::CarKinem.Systems.CarKinematicsSystem.AboardFloorTolerance);
                if (i >= 0) deck = VelocityAt(repo, decks[i].Entity, decks[i].Position, at);
            }
            if (deck != System.Numerics.Vector3.Zero)
            {
                repo.GetComponentRW<SimTransform>(e).Position += deck * deltaTime;
                repo.GetComponentRW<SimVelocity>(e).Linear -= deck;
            }
            var frame = new MotionFrame(repo, e, ref repo.GetComponentRW<SimTransform>(e), ref repo.GetComponentRW<SimVelocity>(e)) { Terrain = terrain };
            var before = Fdp.Toolkit.Terrain.TerrainWorld.Asker;
            Fdp.Toolkit.Terrain.TerrainWorld.Asker = e;   // ⭐ CE-13162 — its own hold's floor is no ground under it (CE-3753's rule, for flyers)
            try
            {
                if (intent.Mode == NavigationMode.Manual && drives && repo.HasComponent<ManualDrive>(e))
                    model.Manual(ref frame, in repo.GetComponentRO<ManualDrive>(e), deltaTime);
                else
                    model.Autonomous(ref frame, in intent, deltaTime);
                if (deck != System.Numerics.Vector3.Zero && Flying(repo, e)) repo.GetComponentRW<SimVelocity>(e).Linear += deck;   // ⭐ CE-14032 — down on her: she carries it from here
                MarkAboard(repo, e, terrain);   // ⭐ CE-14006 — inside the Asker scope, so a carrier never boards its own deck
            }
            finally { Fdp.Toolkit.Terrain.TerrainWorld.Asker = before; }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-14006</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R3, §13.2) — an air body that is DOWN on a moving
        /// building's floor is <see cref="Fdp.Toolkit.Terrain.Aboard"/> it, and <c>CarrySystem</c> then carries it with the ship; one that is
        /// airborne is not. ⛔ Before, nothing in the air path wrote <c>Aboard</c> — only the walk / drive step did — so a UH-60 on a carrier's
        /// flight deck stayed at its world point while the ship sailed away (<c>CE-3819</c>).
        /// <para>⭐ Called HERE, after the model, rather than inside each model: every air class (rotorcraft and fixed wing alike) gets it by
        /// construction, so shipboard fixed-wing work needs no marker of its own.</para>
        /// <para>⭐ The body is probed at THE SURFACE UNDER IT, not at its own position — an aircraft's reference point sits on its gear, a
        /// UH-60's 1.75 m above the deck, against a 5 cm floor tolerance (§13). <c>FlightGround.OnTheGround</c> has just established it is
        /// within <c>GroundClearanceM</c> of that surface, so the surface IS what it rests on, and no body geometry is needed.</para>
        /// </summary>
        private static void MarkAboard(EntityRepository repo, Entity e, Fdp.Toolkit.World.IWorldQuery? terrain)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() || !repo.HasComponent<SimTransform>(e)) return;
            var frames = terrain is Fdp.Toolkit.Terrain.TerrainWorldQuery q ? q.Doors?.Frames : null;
            if (frames is not { Count: > 0 }) { if (repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(e)) repo.RemoveComponent<Fdp.Toolkit.Terrain.Aboard>(e); return; }
            ref readonly var tf = ref repo.GetComponentRO<SimTransform>(e);
            var at = tf.Position.AsVector3;
            // ⭐ the body is probed at THE SURFACE UNDER IT, not at its own position: an aircraft's reference point sits on its gear, a UH-60's
            //   1.75 m above the deck, against a 5 cm floor tolerance (design §13). No body geometry is needed.
            float surface = terrain?.SurfaceZ(at.X, at.Y, at.Z) ?? at.Z;
            var restsAt = new System.Numerics.Vector3(at.X, at.Y, surface);
            const float Tolerance = global::CarKinem.Systems.CarKinematicsSystem.AboardFloorTolerance;
            int i = Fdp.Toolkit.Terrain.TerrainWorld.FloorFrameAt(frames, restsAt, Tolerance);
            bool down = i >= 0 && Parked(repo, e, in frames[i], at.Z - surface);
            // ⭐⭐ CE-3819 (aero, 2026-12-30) — PROBE at the floor, ANCHOR where the body IS. An aircraft's reference point sits on its gear,
            //   so anchoring it at the floor made CarrySystem put it back down a gear-height every frame while its own model seated it on its
            //   gear — and StepVelocity turned that fight into a vertical velocity of 1.75 ÷ dt (≈105 m/s at 60 Hz, which is what the IG drew).
            Fdp.Toolkit.Terrain.AboardMarking.Mark(repo, e, down ? frames : null, restsAt,
                RotorcraftModel.YawOf(tf.Rotation), Tolerance, anchorAt: at);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-14006</c> / <c>CE-14018</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §16) — is this air body PARKED on
        /// <paramref name="frame"/>'s floor? ⭐ <b>STILLNESS TO BEGIN, PROXIMITY TO STAY</b>: it BECOMES aboard when its own model put it down
        /// (<c>Airborne</c> 0) or it is within <see cref="FlightGround.GroundClearanceM"/> of that floor and still; it STAYS aboard while it is
        /// within that height of the SAME frame, however fast the ship is going.
        /// <para>🔴 Why not <see cref="FlightGround.OnTheGround"/>, which asks this question for the terrain: its stillness test is against the
        /// WORLD (<see cref="FlightGround.StillMps"/> 0.5 m/s), and a helicopter CARRIED by a ship making 4 m/s moves at 4 m/s in the world ⇒ it
        /// was un-marked the moment she got under way and re-marked once it had fallen behind — a feedback oscillation that carried it about half
        /// the frames. 📐 Measured LIVE over the debug API (`nv-carrier-heli-ride`): carrier x 1316.1, helicopter x 1323.8 — their 40 m offset
        /// down to 7.7 m, and `Aboard` gone. ⛔ Invisible to the unit rail, which moved the frame by hand and left the body's velocity at zero.</para>
        /// <para>⚠ And a velocity-RELATIVE test does not work either, measured: <c>RotorcraftModel.Hover</c> ZEROES a parked body's velocity every
        /// frame, so the body always reads 0 against the ship's 4 ⇒ the same oscillation. The body's velocity is bookkeeping; its HEIGHT over the
        /// deck is the physical fact. ⭐ Stillness still guards the entry, so a helicopter SKIMMING a deck at 10 m/s never becomes aboard and so
        /// never sticks.</para>
        /// </summary>
        private static bool Parked(EntityRepository repo, Entity e, in Fdp.Toolkit.Terrain.FramePose frame, float agl)
        {
            // ⭐⭐ CE-14026 (§34) — the GEAR clearance, not the 1 m ground one: measured, a UH-60 rests 1.1-2.1 m above a carrier's deck, so the
            //   old gate said "too high" for an aircraft that was standing on her and it was NEVER marked Aboard - it did not ride her at all.
            //   ⭐ Safe at 5 m because Parked ALSO requires the model to have put it down, or stillness, or that it is already aboard this frame.
            // ⭐⭐ CE-14026, CORRECTED by CE-14027 (§36) — this airframe's OWN gear height, not a constant. ⛔ The 5 m constant I shipped first had
            //   exactly the flaw CE-14027 then refuted: a quadcopter hovering STILL 4 m over a deck would have been marked Aboard and ridden her.
            //   ⭐ RestingHeight is 0 for a body with no gear contacts, so the drone is excluded by construction.
            if (agl > FlightGround.GroundClearanceM + FlightGround.RestHeightOf(repo, e)) return false;
            // ⭐ CE-14037 — it CLIMBS: it has let go of her. ⛔ Kept aboard within its gear's height, the carry put it back on her deck every tick (📐 40 s at full climb, 220 m along the deck, off the bow)
            if (repo.IsComponentTypeRegistered<FlightState>() && repo.HasComponent<FlightState>(e) && repo.GetComponentRO<FlightState>(e) is { Airborne: not 0, VerticalSpeed: > 0f }) return false;
            if (repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(e)
                && repo.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(e).Frame.Resolve(repo) == frame.Entity) return true;   // ⭐ it STAYS
            if (repo.IsComponentTypeRegistered<FlightState>() && repo.HasComponent<FlightState>(e)
                && repo.GetComponentRO<FlightState>(e).Airborne == 0) return true;   // its model put it down HERE
            return Velocity(repo, e).Length() < FlightGround.StillMps;   // ⭐ still in the world: it BEGINS aboard
        }

        /// <summary>⭐ <c>CE-14032</c> — within this of its place on a ship (m) a helicopter flies in her frame.</summary>
        public const float InHerFrameM = 200f;

        private static bool Flying(EntityRepository repo, Entity e)
            => !repo.IsComponentTypeRegistered<FlightState>() || !repo.HasComponent<FlightState>(e) || repo.GetComponentRO<FlightState>(e).Airborne != 0;

        /// <summary>The velocity of the ship's deck where the aircraft is (her way and her turn); zero farther than <see cref="InHerFrameM"/> from its place on her.</summary>
        private static System.Numerics.Vector3 DeckVelocity(EntityRepository repo, Entity e, in NavigationIntent intent, in SimTransform ship)
        {
            var at = repo.GetComponentRO<SimTransform>(e).Position.AsVector3;
            var to = (System.Numerics.Vector3)intent.FinalDestination - at;
            if (to.X * to.X + to.Y * to.Y > InHerFrameM * InHerFrameM) return System.Numerics.Vector3.Zero;
            var her = new Fdp.Toolkit.Replication.EntityRef(intent.RouteEntityId).Resolve(repo);
            if (her.IsNull) return System.Numerics.Vector3.Zero;
            return VelocityAt(repo, her, ship.Position.AsVector3, at);
        }

        /// <summary>How fast the point <paramref name="at"/> of a ship at <paramref name="origin"/> moves: her way and her turn.</summary>
        private static System.Numerics.Vector3 VelocityAt(EntityRepository repo, Entity her, System.Numerics.Vector3 origin, System.Numerics.Vector3 at)
        {
            if (!repo.IsComponentTypeRegistered<SimVelocity>() || !repo.HasComponent<SimVelocity>(her)) return System.Numerics.Vector3.Zero;
            var v = repo.GetComponentRO<SimVelocity>(her);
            var arm = at - origin;
            float turn = v.Angular.Z;
            return new System.Numerics.Vector3(v.Linear.X - turn * arm.Y, v.Linear.Y + turn * arm.X, 0f);
        }

        private static System.Numerics.Vector3 Velocity(EntityRepository repo, Entity x)
            => !x.IsNull && repo.IsAlive(x) && repo.IsComponentTypeRegistered<SimVelocity>() && repo.HasComponent<SimVelocity>(x)
               ? repo.GetComponentRO<SimVelocity>(x).Linear : System.Numerics.Vector3.Zero;

        private readonly System.Collections.Generic.List<System.Numerics.Vector3> _indoor = new();

        /// <summary>
        /// ⭐⭐ <c>CE-13076</c> (Drone_War §13.9, DW-16) — plans an INDOOR order ONCE (per IntentId) on the motion node: <see cref="IndoorFlight.Plan"/> from where
        /// the body is to the order's point through the building's open ways, kept as its <see cref="AirPath"/> (absolute points; a fresh follower). No way ⇒ an
        /// EMPTY path (the model reports it unreachable). No terrain ⇒ the straight line. Allocates per ORDER only (R-2084: not per frame).
        /// </summary>
        private void EnsureIndoor(EntityRepository repo, Entity e, in NavigationIntent intent, Fdp.Toolkit.World.IWorldQuery? terrain)
        {
            bool table = repo.TryGetTable(typeof(AirPath), out _);
            if (table && repo.HasManagedComponent<AirPath>(e) && ((ISimulationView)repo).GetManagedComponentRO<AirPath>(e).IntentId == intent.IntentId) return;
            if (!table) repo.RegisterManagedComponent<AirPath>();
            var at = repo.GetComponentRO<SimTransform>(e).Position.AsVector3;
            var target = (System.Numerics.Vector3)intent.FinalDestination;
            if (terrain is Fdp.Toolkit.Terrain.TerrainWorldQuery q) { if (!IndoorFlight.Plan(q.World, q.Doors, at, target, _indoor)) _indoor.Clear(); }
            else { _indoor.Clear(); _indoor.Add(target); }
            var pts = System.Collections.Immutable.ImmutableArray.CreateBuilder<System.Numerics.Vector3>(_indoor.Count);
            var s = System.Collections.Immutable.ImmutableArray.CreateBuilder<float>(_indoor.Count);
            float run = 0f; var prev = at;
            foreach (var p in _indoor) { run += System.Numerics.Vector3.Distance(prev, p); prev = p; pts.Add(p); s.Add(run); }
            repo.SetManagedComponent(e, new AirPath { IntentId = intent.IntentId, Points = pts.MoveToImmutable(), S = s.MoveToImmutable() });
            if (!repo.IsComponentTypeRegistered<AirFollower>()) repo.RegisterComponent<AirFollower>();
            repo.SetComponent(e, AirFollower.Start);
        }

        /// <summary>⭐ <c>CE-13154</c> (AB-1) — the route a CANOPY flies: its waypoints as drawn (it turns in 10 m: nothing to round), the last one the landing point. Allocates per order, never per frame.</summary>
        private void CanopyPath(EntityRepository repo, Entity e, in NavigationIntent intent, int version)
        {
            int n = _waypoints.Count;
            var pts = System.Collections.Immutable.ImmutableArray.CreateBuilder<System.Numerics.Vector3>(n);
            var s = System.Collections.Immutable.ImmutableArray.CreateBuilder<float>(n);
            float run = 0f;
            for (int i = 0; i < n; i++)
            {
                var p = _waypoints[i].Position;
                if (i > 0) run += System.Numerics.Vector3.Distance(pts[i - 1], p);
                pts.Add(p); s.Add(run);
            }
            repo.SetManagedComponent(e, new AirPath { IntentId = intent.IntentId, RouteEntityId = intent.RouteEntityId, RouteVersion = version, Points = pts.MoveToImmutable(), S = s.MoveToImmutable() });
            if (!repo.IsComponentTypeRegistered<AirFollower>()) repo.RegisterComponent<AirFollower>();
            repo.SetComponent(e, AirFollower.Start);
        }

        /// <summary>⭐ Air Ops slice 2 — (re)compiles the body's <see cref="AirPath"/> when the order, the route or its version changed
        /// (<see cref="AirRoute.Compile"/>, from where the body is); keeps it while they hold.</summary>
        private void EnsurePath(EntityRepository repo, Entity e, in NavigationIntent intent, Fdp.Toolkit.World.IWorldQuery? terrain,
                                LocomotionClass cls, bool fresh = false)
        {
            if (RouteSource == null || intent.RouteEntityId == 0) return;
            if (!RouteSource.TryGetRoute(repo, intent.RouteEntityId, _waypoints, out bool loop, out int version)) return;
            bool table = repo.TryGetTable(typeof(AirPath), out _);
            int resumeAt = 0;
            // ⭐ CE-19004 — its place in a display formation: a new start time is a new flight along the same route
            bool inSlot = cls == LocomotionClass.FixedWing && repo.IsComponentTypeRegistered<DisplaySlot>() && repo.HasComponent<DisplaySlot>(e);
            var slot = inSlot ? repo.GetComponentRO<DisplaySlot>(e) : default;
            inSlot = slot.StartAt > 0 || slot.BackM != 0f || slot.LeftM != 0f || slot.UpM != 0f;   // an empty one is none
            if (table && !fresh && repo.HasManagedComponent<AirPath>(e))
            {
                var have = ((ISimulationView)repo).GetManagedComponentRO<AirPath>(e);
                if (have.IntentId == intent.IntentId && have.RouteEntityId == intent.RouteEntityId && have.RouteVersion == version && (!have.IsDisplay || have.StartAt == slot.StartAt)) return;
                // ⭐ CE-10006 (AC-9, R-10030) — the SAME route ordered again while its follower was mid-way (a transit's missile defence broke
                //   off it, then re-issued it): it RESUMES at the first waypoint not yet passed, from where the aircraft is — ⛔ never back to
                //   the first waypoint (the recompile below starts from the body and would fly the whole route again)
                if (!have.IsDisplay && have.RouteEntityId == intent.RouteEntityId && have.RouteVersion == version
                    && repo.IsComponentTypeRegistered<AirFollower>() && repo.HasComponent<AirFollower>(e))
                {
                    var was = repo.GetComponentRO<AirFollower>(e);
                    if (was.Stage != AirStage.Done && was.Progress > 0f && was.Progress < have.Length)
                        resumeAt = AirRoute.ResumeIndex(have, _waypoints, was.Progress);
                }
            }
            if (!table) repo.RegisterManagedComponent<AirPath>();
            if (cls == LocomotionClass.Parachute) { CanopyPath(repo, e, in intent, version); return; }   // ⭐ CE-13154 (AB-1)
            // ⭐ Air Ops slice 4 (B9) — planes do not land or hover in v1: a Ground waypoint is flown over, a hold is ignored (warned)
            //   ⭐ CE-13137 — unless the route ENDS on the ground by a runway: then it lands there (FixedWingModel's field procedures)
            bool lands = false, waits = false; System.Numerics.Vector3 spot = default;
            if (cls == LocomotionClass.FixedWing && !loop && _waypoints.Count > 0 && _waypoints[^1] is { Kind: RouteWaypointKind.Ground } last
                && Airfields.Near(Airfields.Table(terrain), new System.Numerics.Vector2(last.Position.X, last.Position.Y), Airfields.NearM) >= 0)
            {
                lands = true; waits = last.Hold == RouteHold.Clearance; spot = last.Position;
                _waypoints.RemoveAt(_waypoints.Count - 1);
            }
            if (cls == LocomotionClass.FixedWing)
                for (int i = 0; i < _waypoints.Count; i++)
                {
                    var w = _waypoints[i];
                    if (!AirRoute.IsStop(in w)) continue;
                    Fdp.Core.Logging.FdpLog<AirMotionSystem>.Warn(
                        "[AIR] route {0} waypoint {1}: a plane does not land or hold (v1) — flown over", intent.RouteEntityId, i);
                    _waypoints[i] = w with { Kind = RouteWaypointKind.Pass, Hold = RouteHold.None };
                }
            var p = repo.IsComponentTypeRegistered<FlightParams>() && repo.HasComponent<FlightParams>(e)
                ? repo.GetComponentRO<FlightParams>(e) : FlightParams.From(new FlightParamsDto());
            if (cls == LocomotionClass.Rotorcraft) AirborneHolds(repo, e, in intent, terrain, p.HoverHeightM);
            // ⭐ CE-10001 (AC-1) — a plane's cruise legs hold one altitude, its climbs start early by its climb rate over its cruise speed
            float climbSlope = cls == LocomotionClass.FixedWing && p.ClimbMps > 0f
                ? p.ClimbMps / MathF.Max(1f, p.CruiseSpeedMps > 0f ? p.CruiseSpeedMps : p.MaxSpeedMps) : 0f;
            int routeCount = _waypoints.Count;
            if (resumeAt > 0) AirRoute.ResumeAt(_waypoints, resumeAt, loop);
            // ⭐ CE-19000 — figures or smoke on it: the 3-D line; one that cannot be flown is flown as the plain route, and says why
            AirPath? display = null;
            if (cls == LocomotionClass.FixedWing && !lands && DisplayFigures.Wanted(_waypoints))
            {
                var tf = repo.GetComponentRO<SimTransform>(e);
                var nose = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitX, tf.Rotation);
                // a formation flies ONE line: it begins at the first waypoint, not at each aircraft
                display = DisplayFigures.Compile(inSlot ? null : (System.Numerics.Vector3)tf.Position, nose, _waypoints, loop, in p,
                    terrain == null ? null : terrain.GroundHeightAt, out string why);
                if (display == null) Fdp.Core.Logging.FdpLog<AirMotionSystem>.Warn("[AIR] route {0}: its figures are not flown - {1}", intent.RouteEntityId, why);
            }
            if (display != null && slot.StartAt > 0)
            {
                var tf = repo.GetComponentRO<SimTransform>(e);
                var place = FixedWingModel.Place(display, 0f, in slot, out var head, out _, out _);
                float left = (float)(slot.StartAt - DescentRules.Now(repo));
                display = display with { StartAt = slot.StartAt, LeadIn = left > 0f
                    ? DisplayFigures.LeadIn(tf.Position, System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitX, tf.Rotation), place, System.Numerics.Vector2.Normalize(new(head.X, head.Y)), display.Speed[0], left, slot.JoinUpM) : null };
            }
            var path = display ?? (_waypoints.Count == 0 ? new AirPath() : AirRoute.Compile(repo.GetComponentRO<SimTransform>(e).Position, _waypoints, loop, p.TurnRadius, p.HoverHeightM,
                terrain == null ? null : terrain.GroundHeightAt, climbSlope));
            if (resumeAt > 0) path = AirRoute.RenumberStops(path, resumeAt, routeCount);   // a stop still names its ROUTE waypoint (holds key on it)
            repo.SetManagedComponent(e, path with { IntentId = intent.IntentId, RouteEntityId = intent.RouteEntityId, RouteVersion = version,
                                                      Lands = lands, LandingSpot = spot, LandingWaits = waits });
            // ⭐ CE-4046 ② — a new path starts a fresh follower (the managed path carried it, and was new each compile)
            if (!repo.IsComponentTypeRegistered<AirFollower>()) repo.RegisterComponent<AirFollower>();
            repo.SetComponent(e, AirFollower.Start);
        }

        /// <summary>The height (m) a helicopter may hover at and still let men step down — CE-1084's drawn hop (D-8).</summary>
        public const float StepDownMaxM = 3f;
        /// <summary>A <see cref="RouteHold.Rope"/> waypoint that states no <c>HeightAgl</c> hovers this high over the roof (design §2: 10–20 m).</summary>
        public const float DefaultRopeHoverM = 12f;

        /// <summary>
        /// ⭐ Airborne insertion B-3 (D-7, D-8) — a helicopter route's airborne holds, settled before the path is compiled:
        /// <list type="bullet">
        ///   <item>a <see cref="RouteHold.Rope"/> hover is put at its height above the HIGHEST surface under the waypoint (a roof —
        ///     <c>AirRoute</c> measures <c>HeightAgl</c> from the ground, so a 12 m hover over a 12 m building would sit ON it), and is
        ///     REFUSED (warned, flown through) when that height is more than the carrier's rope;</item>
        ///   <item>an <see cref="RouteHold.Unload"/> / <see cref="RouteHold.Pickup"/> hover more than <see cref="StepDownMaxM"/> above the
        ///     ground is REFUSED as a hover (warned) and LANDS instead — men no longer teleport down (or up) from a 30 m hover.</item>
        /// </list>
        /// </summary>
        private void AirborneHolds(EntityRepository repo, Entity e, in NavigationIntent intent, Fdp.Toolkit.World.IWorldQuery? terrain, float hoverAgl)
        {
            for (int i = 0; i < _waypoints.Count; i++)
            {
                var w = _waypoints[i];
                if (w.Kind == RouteWaypointKind.Ground) continue;
                float ground = terrain?.GroundHeightAt(w.Position.X, w.Position.Y) ?? 0f;
                if (w.Hold == RouteHold.Rope)
                {
                    float roof = terrain != null ? DescentRules.HighestSurface(terrain, w.Position.X, w.Position.Y) : ground;
                    float h = w.HeightAgl > 0f ? w.HeightAgl : DefaultRopeHoverM;
                    float rope = DescentRules.RopeLength(repo, e);
                    if (h > rope)
                    {
                        Fdp.Core.Logging.FdpLog<AirMotionSystem>.Warn(
                            "[AIR] route {0} waypoint {1}: a {2:0.#} m rope hover on a {3:0.#} m rope — refused, flown through", intent.RouteEntityId, i, h, rope);
                        _waypoints[i] = w with { Hold = RouteHold.None };
                        continue;
                    }
                    _waypoints[i] = w with { HeightAgl = roof - ground + h };   // HeightAgl counts from the ground: put the hover over the roof
                }
                else if (w.Hold is RouteHold.Unload or RouteHold.Pickup)
                {
                    float agl = w.HeightAgl > 0f ? w.HeightAgl : MathF.Max(w.Position.Z - ground, hoverAgl);
                    if (agl <= StepDownMaxM) continue;
                    Fdp.Core.Logging.FdpLog<AirMotionSystem>.Warn(
                        "[AIR] route {0} waypoint {1}: a {2} hold hovering {3:0.#} m up — nobody steps down that far; it lands instead",
                        intent.RouteEntityId, i, w.Hold, agl);
                    _waypoints[i] = w with { Kind = RouteWaypointKind.Ground };
                }
            }
        }
    }

    /// <summary>
    /// ⭐ CE-3293 S5 (R-3036 §1b; docs/blueprints/DESIGN_Paused_And_Stepped_Execution.md §8, approved "split") — the paused-time half
    /// of <see cref="AirMotionSystem"/>: on a frame that does not advance, an air body's route path is (re)compiled when its order or
    /// its route changed, so the path the map draws is the one it will fly. On a frame that advances the motion system compiles it.
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.EveryFrame)]
    public sealed class AirRouteCompileSystem : IEcsModuleSystem
    {
        private readonly AirMotionSystem _motion;

        public AirRouteCompileSystem(AirMotionSystem motion) => _motion = motion ?? throw new ArgumentNullException(nameof(motion));

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (deltaTime > 0f || view is not EntityRepository repo) return;   // advancing: the motion system compiles
            _motion.CompilePaths(repo);
        }
    }

    /// <summary>
    /// ⭐ CE-2168 (MD-B) — the AIR domain's module: the systems that move air bodies (<see cref="AirMotionSystem"/>) and then what happens
    /// when one meets something (the drone's impact, M7). Held beside <c>GroundKinematicsModule</c> by the SimHost and the editor's
    /// Muscle (<c>SimHostCoreLogicPack</c>). ⚠ The per-domain OWNERSHIP role (<c>MuscleAir</c>, MD-B) is not built: the ownership table
    /// allows a component in one group only (CE-3199) — until that is decided, an air body's position stays with its creator.
    /// </summary>
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public sealed class AirMotionModule
    {
        public AirMotionModule(params IEcsModuleSystem[] after) : this(null, after) { }

        /// <summary>⭐ Air Ops slice 2 — with the routes a <c>FollowRoute</c> names (<see cref="AirMotionSystem.RouteSource"/>).</summary>
        public AirMotionModule(IRouteSource? routes, params IEcsModuleSystem[] after)
        {
            var motion = new AirMotionSystem { RouteSource = routes };
            var list = new System.Collections.Generic.List<IEcsModuleSystem>
            {
                new AirRouteCompileSystem(motion),   // ⭐ CE-3293 S5 — a route edited while paused is compiled at once
                motion,
                new DescentLandingSystem(),
                new CargoRigSystem(),   // ⭐ CE-13161 — a dropped vehicle is freed by the men beside it
                new DisplaySmokeSystem(),   // ⭐ CE-19001 — display smoke switched by a trigger, a station or the gateway
            };
            if (after != null) list.AddRange(after);
            PostSimulationSystems = list;
        }

        /// <summary>Systems that run in the PostSimulation phase, in order.</summary>
        public System.Collections.Generic.IReadOnlyList<IEcsModuleSystem> PostSimulationSystems { get; }
    }
}
