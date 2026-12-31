using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3608</c> (underground stage C4; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.3, §7.9, §7.2a) — the CARRY
    /// for bodies standing in moving buildings, AFTER every mover of the frame (the walkers' step, the ground vehicles, the air bodies, a landing):
    /// each <see cref="Aboard"/> body is put at its frame's pose THIS frame × its <see cref="Aboard.Local"/>, so a rider and his frame agree at the end
    /// of every frame — no lag (§7.3: ~1 m at 70 m/s if he copied the frame's last move).
    /// <para>⭐ BY DEPTH (§7.9): bodies on frames that stand in nothing first, then bodies on frames that are themselves aboard — a man in a jeep in an
    /// aircraft is placed after the jeep, the jeep after the aircraft. A chain deeper than <see cref="MaxDepth"/> is placed at that depth.</para>
    /// <para>⭐ The occupants SEATED in a carried vehicle are seated again right after it, by the ONE seat formula
    /// (<see cref="Fdp.Toolkit.Behavior.Systems.EmbarkedStateSystem.SeatPose"/>), so they ride with it in the same frame.</para>
    /// <para>⭐ Posture (§7.2a): a man standing or crouched stays UPRIGHT (world vertical, his heading = the frame's + his local one); a man lying, a
    /// vehicle, a thing follows the deck's tilt.</para>
    /// <para>⭐ Only where the body's position is OWNED (the seat rule, §7.7). Writes only the body it places (and its seated occupants), serially.</para>
    /// <para>⭐⭐ <c>CE-3719</c> — and EVERY SEAT and every team carry's second man: the ONE carry (design §7.3 as first drawn). <c>EmbarkedStateSystem</c> keeps
    /// the tagging, the drops, the driverless stop and the kill; the place is put here, after every mover, so no passenger lags his vehicle. ⭐ Composed by
    /// the cross-role <c>Interactions</c> capability (every host), as <c>EmbarkedStateSystem</c> is — exactly the coverage the seat carry had. In a cluster
    /// the MUSCLE owns every carried position (bodies, flyers, weapon systems — a charge is one — and devices: <c>HrotOwnershipGroups.HasKinematics</c>), so
    /// on every other node (the player, the IG, a brain-only CGF) it places nothing.</para>
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.EveryFrame)]
    [UpdateAfter(typeof(global::CarKinem.Systems.CarKinematicsSystem))]
    [UpdateAfter(typeof(global::Fdp.Toolkit.CarKinem.Systems.LinearKinematicsSystem))]
    [UpdateAfter(typeof(Fdp.Toolkit.Motion.AirMotionSystem))]
    [UpdateAfter(typeof(Fdp.Toolkit.Motion.DescentLandingSystem))]
    [UpdateAfter(typeof(Fdp.Toolkit.Motion.NavalMotionSystem))]
    [UpdateAfter(typeof(TrackMotionSystem))]   // ⭐ CE-3613 (§7.6a) — a rider in a LIFT or a TRAIN car is placed from its pose THIS tick   // ⭐ CE-3745 (Vehicles_With_Decks H-9) — a rider on a BOAT is placed from its pose THIS tick (was one tick late: 8 cm at 5 m/s)
    public sealed class CarrySystem : IEcsModuleSystem
    {
        /// <summary>The deepest frame chain carried (§7.9: a deeper one is refused at boarding — E5).</summary>
        public const int MaxDepth = Fdp.Toolkit.Behavior.Riding.MaxDepth;

        [Fdp.Core.FrameScratch("per-frame: cleared at the start of the pass that reads it")]
        private readonly List<Entity>[] _byDepth = { new(8), new(8), new(8), new(8) };
        private EntityQuery? _query, _seated;
        private EntityRepository? _queryRepo;

        /// <summary>Bodies this system placed (rails).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter")]
        public long Placed { get; private set; }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<SimTransform>()) return;
            if (!ReferenceEquals(repo, _queryRepo)) { _query = _seated = _assisting = null; _queryRepo = repo; }
            // a type the world registers later gets its query then (never cached as absent)
            if (_query == null && repo.IsComponentTypeRegistered<Aboard>()) _query = repo.Query().With<Aboard>().With<SimTransform>().Build();
            if (_seated == null && repo.IsComponentTypeRegistered<IsEmbarkedTag>()) _seated = repo.Query().With<IsEmbarkedTag>().With<SimTransform>().Build();
            if (_assisting == null && repo.IsComponentTypeRegistered<IsAssistingTag>() && repo.IsComponentTypeRegistered<PersonCarrier>())
                _assisting = repo.Query().With<IsAssistingTag>().With<SimTransform>().Build();
            _velocities = repo.IsComponentTypeRegistered<SimVelocity>();
            _crossings = repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>();   // ⭐ CE-3737
            _dt = deltaTime;
            _world = repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;   // ⭐ CE-3737 — the muscle's water (read only where a position is owned)
            _water = _world != null ? TerrainWater.Of(_world) : null;
            bool aboard = _query != null;
            double now = repo.SimulationTime;
            // ⓪ ⭐ CE-3610 (C6, §7.10a) — a moving building that moved INTO an HROT vehicle is put back where it stood (it stops) and both take impact damage — before any rider is placed
            _contacts.HoldAgainstVehicles(repo, deltaTime, now);
            _contacts.HoldVehicles(repo, deltaTime, now);   // ⭐ CE-5078…5080 — a vehicle into a vehicle: stop · crush · push (DESIGN_Vehicle_Collisions)

            // ① ⭐ CE-3719 — every SEAT of a vehicle that stands in no frame: its movers already ran this frame, so the seat is where the vehicle IS
            if (_seated != null)
                foreach (var p in _seated)
                {
                    var tag = repo.GetComponentRO<IsEmbarkedTag>(p);
                    if (aboard && repo.IsAlive(tag.VehicleEntity) && repo.HasComponent<Aboard>(tag.VehicleEntity)) continue;   // ② seats it, after its vehicle
                    SeatOne(repo, p, in tag);
                }

            // ② the bodies standing in moving buildings, by depth; the occupants of each one right after it
            if (aboard)
            {
                for (int d = 0; d < MaxDepth; d++) _byDepth[d].Clear();
                bool seats = _seated != null;
                foreach (var e in _query!)
                {
                    if (!Fdp.Toolkit.Behavior.Embarkation.OwnsPosition(repo, e)) continue;
                    // ⭐ CE-3610 ③ — a thing that rested on a deck and was then picked up (a load, a charge — embarked again): its SEAT carries it; the deck's mark goes
                    if (seats && repo.HasComponent<IsEmbarkedTag>(e)) { repo.RemoveComponent<Aboard>(e); continue; }
                    _byDepth[DepthOf(repo, e) - 1].Add(e);
                }
                bool stance = repo.IsComponentTypeRegistered<global::Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
                bool kinds = repo.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>();
                for (int d = 0; d < MaxDepth; d++)
                {
                    var list = _byDepth[d];
                    for (int i = 0; i < list.Count; i++)
                        if (Place(repo, list[i], stance, kinds)) SeatOccupants(repo, list[i]);
                }
            }

            // ③ ⭐ CE-3719 — the SECOND man of a team carry, at his carrier's rear handle (his carrier walked, or was carried, above)
            if (_assisting != null)
                foreach (var man in _assisting)
                {
                    var carrier = repo.GetComponentRO<IsAssistingTag>(man).Carrier;
                    if (!repo.IsAlive(carrier) || Fdp.Toolkit.Behavior.Embarkation.AssistantOf(repo, carrier) != man) continue;
                    if (!repo.HasComponent<SimTransform>(carrier) || !Fdp.Toolkit.Behavior.Embarkation.OwnsPosition(repo, man)) continue;
                    ref readonly var c = ref repo.GetComponentRO<SimTransform>(carrier);
                    Fdp.Toolkit.Behavior.Systems.EmbarkedStateSystem.AssistantPose(repo, carrier, in c, out var pos, out var rot);
                    Write(repo, man, pos, rot, carrier);
                }

            // ④ ⭐ CE-3610 (C6, §7.10a) — a man a moving building drifted into is put outside it, or crushed when there is no room; then every frame's pose is remembered
            _contacts.PushOutBodies(repo, now);
            _contacts.Remember(repo);
        }

        /// <summary>⭐ CE-3610 — what a moving building does to what stands in its way (vehicles: it stops; men: pushed out or crushed).</summary>
        [Fdp.Core.WorldDerived("the contacts' last poses and hits; rebuilt from the world")]
        private readonly FrameContacts _contacts = new();

        /// <summary>⭐ CE-3610 — the contacts (rails).</summary>
        public FrameContacts Contacts => _contacts;

        private EntityQuery? _assisting;
        [Fdp.Core.FrameScratch("set at the top of every run")]
        private bool _velocities;

        /// <summary>⭐ CE-3719 — one seated passenger at his seat (the ONE seat formula), where his position is owned; a load whose carrier is down is not carried (it is dropped by <c>EmbarkedStateSystem</c>).</summary>
        private void SeatOne(EntityRepository repo, Entity p, in IsEmbarkedTag tag)
        {
            var vehicle = tag.VehicleEntity;
            if (!repo.IsAlive(vehicle) || !repo.HasComponent<SimTransform>(vehicle) || !Fdp.Toolkit.Behavior.Embarkation.OwnsPosition(repo, p)) return;
            bool person = Fdp.Toolkit.Behavior.Embarkation.IsPersonCarrier(repo, vehicle);
            if (person && Fdp.Toolkit.Behavior.Systems.EmbarkedStateSystem.LoadGoesDown(repo, vehicle)) return;
            ref readonly var v = ref repo.GetComponentRO<SimTransform>(vehicle);
            Fdp.Toolkit.Behavior.Systems.EmbarkedStateSystem.SeatPose(repo, vehicle, in tag, in v, person, out var pos, out var rot);
            // ⭐⭐ CE-16005 (CE-3762 for a man in a SEAT) — his seat is under water: he leaves it, and swims (📌 gb-duel: the gunners of a sunk boat fought on from 15 m down)
            if (_water is { Any: true } sea && Fdp.Toolkit.Behavior.Embarkation.IsBoat(repo, vehicle) && repo.HasComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(p)
                && sea.Contains(new Vector2(pos.X, pos.Y)) && pos.Z < sea.LevelAt(_world!, new Vector2(pos.X, pos.Y)) - SeatUnderM
                && repo.Bus.IsRegistered<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>())
                repo.Bus.Publish(new Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand { Passenger = p, Vehicle = vehicle });
            // ⭐ CE-3737 (§9d BW-1) — a man boarding from the water climbs OVER THE SIDE first: the MUSCLE sees it (this node owns his position — checked above — and reads the
            //   water, R-2037: never the boarding node): just seated in a boat, still in the water, away from his seat ⇒ the OverSide crossing from there to the seat begins
            if (_crossings && !repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(p) && _water is { Any: true } water
                && Fdp.Toolkit.Behavior.Embarkation.IsBoat(repo, vehicle) && repo.GetComponentRO<SimTransform>(p).Position.AsVector3 is var here
                && Vector3.Distance(here, pos) > BoardFromWaterM && water.Contains(new Vector2(here.X, here.Y)) && here.Z <= water.LevelAt(_world!, new Vector2(here.X, here.Y)) + 0.3f)
            {
                    // ⭐⭐ CE-16042 (🔒 user, 2026-12-29: "they need to start climbing when at the side of the boat"; earlier, of the same men:
                    //   "they started their climb visually at least 1 meter far from the side of the ship") — THE CLIMB BEGINS AT HER SIDE.
                    // 📐 Measured in a live run before this: "to-hull-side 0.98 m" — he is seated as soon as he is within boarding range of her
                    //   ORIGIN (4.98 m there), so he stops swimming about a metre short and the climb started from open water. ⚠ CE-16040 made
                    //   the climb steep, which makes a start in open water MORE visible, not less: he rises where he is.
                    // ⭐ The crossing now starts from her BOARDING POINT — the designed "where you stand to board her" spot beside her hull — rather
                    //   than from wherever he happens to float. ⛔ Only when that is nearer than where he is (never a step backwards), and only
                    //   within StartSnapM, so it is a sub-metre correction of the start, never a jump across the water.
                    var board = Fdp.Toolkit.Behavior.Embarkation.BoardingPoint(repo, vehicle);
                    var start = here;
                    float gap = Vector3.Distance(here, board);
                    if (gap > 0.05f && gap <= StartSnapM) start = new Vector3(board.X, board.Y, here.Z);   // ⭐ his own Z: he is in the water, not on her
                    Fdp.Toolkit.Behavior.Embarkation.StartOverSide(repo, p, start, pos);
                }
            // ⭐⭐ CE-13409 (Vehicle Appearance §6h) — a man just given a seat, standing at its door: he gets in over time. His position in a car's seat is the car's own, so a man already seated costs one distance
            bool byDoor = false;
            if (_crossings && !person)
            {
                bool on = repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(p);
                if (!on && Vector3.DistanceSquared(repo.GetComponentRO<SimTransform>(p).Position.AsVector3, pos) > 0.25f
                    && Fdp.Toolkit.Behavior.BoardingDoors.TryEnter(repo, p, vehicle, tag.Seat, out var into)) { repo.AddComponent(p, into); on = true; }
                byDoor = on && repo.GetComponentRO<Fdp.Toolkit.Navigation.LinkTraversal>(p).Kind == Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle;
                // the car drives off with him half in (nothing holds it: a wreck pushed, traffic's own body), or he goes down: he is in his seat at once (DB-4)
                if (byDoor && (_velocities && repo.HasComponent<SimVelocity>(vehicle)
                               && repo.GetComponentRO<SimVelocity>(vehicle).Linear.LengthSquared() >= Fdp.Toolkit.Behavior.BoardingDoors.DrivingMps * Fdp.Toolkit.Behavior.BoardingDoors.DrivingMps
                               || !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, p)))
                {
                    repo.RemoveComponent<Fdp.Toolkit.Navigation.LinkTraversal>(p);
                    byDoor = false;
                }
            }
            // ⭐ CE-3737 — the crossing runs toward the seat (retargeted each tick — the boat may move), by the ONE crossing step (LinkTraversals.Advance, the walker's and the
            //   crowd's); at its end it is removed and he sits
            if (_crossings && repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(p))
            {
                var c = repo.GetComponentRO<Fdp.Toolkit.Navigation.LinkTraversal>(p);
                if (!byDoor) c.To = pos;   // ⭐ CE-13409 — through a door he goes to the seat's DECLARED place (the car stands)
                if (!Fdp.Toolkit.Navigation.LinkTraversals.Advance(ref c, _dt, out var on, out var facing))
                {
                    repo.SetComponent(p, c);
                    Write(repo, p, on, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(facing.Y, facing.X)), vehicle);
                    return;
                }
                repo.RemoveComponent<Fdp.Toolkit.Navigation.LinkTraversal>(p);
                if (repo.Bus.IsRegistered<Fdp.Toolkit.Navigation.OffMeshTraversalEndedEvent>())
                    repo.Bus.Publish(new Fdp.Toolkit.Navigation.OffMeshTraversalEndedEvent { Target = p, Kind = c.Kind, Success = 1 });
            }
            // ⭐ CE-3739 (unreal-ig's NOTE Aboard_From_Water ②) — a SEATED man is not swimming: the walker that set the flag does not run for a passenger, so
            //   nothing cleared it and the wire said "swimming" for the whole ride. Cleared here, where his position is owned (checked above).
            if (repo.HasComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(p) && repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(p).Swimming != 0)
                repo.GetComponentRW<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(p).Swimming = 0;
            Write(repo, p, pos, rot, vehicle);
        }

        [Fdp.Core.FrameScratch("set at the top of every run")]
        private bool _crossings;
        [Fdp.Core.FrameScratch("this run's dt, set at its top")]
        private float _dt;
        private TerrainWorld? _world;
        private TerrainWater? _water;

        /// <summary>⭐ CE-3737 — a man just seated in a boat who is in the water farther than this (m) from his seat climbs over the side to it.</summary>
        public const float BoardFromWaterM = 1.0f;

        /// <summary>⭐ <c>CE-16042</c> (user, <c>2026-12-29</c>: <i>"they need to start climbing when at the side of the boat"</i>) — how far the start of an
        /// over-the-side climb may be MOVED to her boarding point (m). ⭐ He is seated while still about a metre short of her side, so without this the climb
        /// begins in open water — and <c>CE-16040</c>'s steep rise makes that MORE visible, not less. ⛔ Small on purpose: it corrects a start, it never
        /// carries him across water he has not swum.</summary>
        public const float StartSnapM = 2.0f;

        /// <summary>⭐ CE-16005 — a man whose seat is this far (m) under the surface leaves it.</summary>
        public const float SeatUnderM = 0.3f;

        /// <summary>Writes a carried body's pose only when it differs (CE-1480 G4: a paused world re-stamps nothing) and gives it its carrier's velocity (dead reckoning elsewhere).</summary>
        private void Write(EntityRepository repo, Entity e, Vector3 pos, Quaternion rot, Entity carrier)
        {
            ref readonly var at = ref repo.GetComponentRO<SimTransform>(e);
            Quaternion atRot = at.Rotation;
            if (at.Position.AsVector3 != pos || atRot != rot)
            {
                ref var t = ref repo.GetComponentRW<SimTransform>(e);
                t.Position = pos;
                t.Rotation = rot;
            }
            if (_velocities && repo.HasComponent<SimVelocity>(carrier) && repo.HasComponent<SimVelocity>(e))
                repo.GetComponentRW<SimVelocity>(e) = repo.GetComponentRO<SimVelocity>(carrier);
            Placed++;
        }

        /// <summary>1 = on a frame that stands in nothing; 2 = on a frame that is itself aboard one; … (capped at <see cref="MaxDepth"/>).</summary>
        private static int DepthOf(EntityRepository repo, Entity e)
        {
            int depth = 1;
            var frame = repo.GetComponentRO<Aboard>(e).Frame.Resolve(repo);
            while (depth < MaxDepth && !frame.IsNull && repo.IsAlive(frame) && repo.HasComponent<Aboard>(frame))
            {
                depth++;
                frame = repo.GetComponentRO<Aboard>(frame).Frame.Resolve(repo);
            }
            return depth;
        }

        /// <summary>Puts <paramref name="e"/> at its frame's pose × its local place; false when its frame is gone (C6 drops it).</summary>
        private bool Place(EntityRepository repo, Entity e, bool stance, bool kinds)
        {
            var a = repo.GetComponentRO<Aboard>(e);
            var frame = a.Frame.Resolve(repo);
            if (frame.IsNull || !repo.IsAlive(frame) || !repo.HasComponent<SimTransform>(frame)) return false;
            var ft = repo.GetComponentRO<SimTransform>(frame);
            Quaternion fr = ft.Rotation;
            if (fr.LengthSquared() < 1e-12f) fr = Quaternion.Identity; else fr = Quaternion.Normalize(fr);
            var pos = ft.Position.AsVector3 + Vector3.Transform(a.Local, fr);
            Quaternion rot;
            if (Upright(repo, e, stance, kinds))
            {
                var x = Vector3.Transform(Vector3.UnitX, fr);
                rot = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(x.Y, x.X) + a.LocalYaw);
            }
            else rot = Quaternion.Normalize(fr * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, a.LocalYaw));   // lying, a vehicle, a thing: the deck's tilt
            if (_water is { Any: true } && GoesOverTheRail(repo, e, frame, in a, fr, pos, stance, out var sea))   // ⭐ CE-16001
            {
                repo.RemoveComponent<Aboard>(e);
                // ⭐⭐⭐ CE-13365 — UNSEAT HIM: dropping `Aboard` is not leaving the vehicle. `EmbarkedStateSystem`'s rule is "tagged and NO LONGER
                //   LISTED by its vehicle ⇒ Leave", and only `Embarkation.Leave` clears `IsEmbarkedTag` — so without this he kept the tag out in the
                //   water. 📐 Measured on pc-side-climb: the last crossing runs vessel -> water and he ends 16 m away still tagged ABOARD, which made
                //   that scenario's "ends up aboard her" row a FALSE PASS.
                // ⭐ The existing path does it (one implementation, ruling 9); the point it would move him to is declined by `Leave` while his
                //   crossing plays (user, 2026-12-30: "the crossing owns his position").
                Fdp.Toolkit.Behavior.Embarkation.StartOverSide(repo, e, pos, sea);
                Fdp.Toolkit.Behavior.Embarkation.Disembark(repo, e, frame);
                Overboard++;
                return false;
            }
            ref readonly var at = ref repo.GetComponentRO<SimTransform>(e);
            Quaternion atRot = at.Rotation;
            var was = at.Position.AsVector3;
            if (was != pos || atRot != rot)   // written only when it moved (a paused world re-stamps nothing — CE-1480 G4's rule)
            {
                ref var t = ref repo.GetComponentRW<SimTransform>(e);
                t.Position = pos;
                t.Rotation = rot;
            }
            if (_dt > 0f && RidesALift(repo, e)) LiftVelocity(repo, e, (pos - was) / _dt);
            Placed++;
            if (stance && kinds && Upright(repo, e, stance, kinds)) Jolts.Check(repo, _world, e, frame, pos, repo.SimulationTime);   // ⭐ CE-3763 — a hard stop, a low bridge
            return true;
        }

        /// <summary>⭐ <c>CE-3929</c> (unreal-ig's NOTE, <c>mb-lift-ride</c> live: <i>"almost teleported … nothing smooth"</i>) — a man RIDING A LIFT moves only by the carry (his step writes
        /// nothing in <see cref="Fdp.Toolkit.Navigation.LiftRide.Ride"/>), so his velocity is the car's: the carry's own move of him this tick. 📐 Before: his last walk's 6.8 m/s sideways, 0 up,
        /// for the whole ride — the IG dead-reckoned by it, slid him sideways, lagged him in height and snapped. ⚠ Read from his placement, never the car's <c>SimVelocity</c>
        /// (a car TYPE may carry none, TrackMotionSystem). ⛔ Only a lift ride: a man walking on a moving deck writes his own motion.</summary>
        private static bool RidesALift(EntityRepository repo, Entity e)
            => repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>() && repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(e)
               && repo.GetComponentRO<Fdp.Toolkit.Navigation.LinkTraversal>(e) is { Kind: Fdp.Toolkit.Navigation.TraversalKind.Lift, Phase: Fdp.Toolkit.Navigation.LiftRide.Ride };

        /// <summary>A jump larger than this (m/s) is a re-seat, not motion — no velocity is made of it.</summary>
        public const float LiftVelocityCapMps = 20f;

        private void LiftVelocity(EntityRepository repo, Entity e, Vector3 v)
        {
            if (!_velocities || !repo.HasComponent<SimVelocity>(e) || v.LengthSquared() > LiftVelocityCapMps * LiftVelocityCapMps) return;
            ref var sv = ref repo.GetComponentRW<SimVelocity>(e);
            sv.Linear = v; sv.Angular = Vector3.Zero;
        }

        /// <summary>⭐ CE-3763 — the carry meets the world: hard stops and low bridges knock a standing rider down (Vehicles_With_Decks §5o).</summary>
        public RiderJolts Jolts { get; } = new();

        /// <summary>Men this system sent over the rail (rails, diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter")]
        public long Overboard { get; private set; }

        /// <summary>⭐ CE-16001 — how near the edge of the deck (m) a man knocked off his feet goes over it, the highest gunwale (m over his feet) that does not hold him, and how far out he falls (m).</summary>
        public const float RailReachM = 0.6f, RailHeightM = 0.9f, RailOutM = 0.7f;

        /// <summary>
        /// ⭐⭐ <c>CE-16001</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11e H, FA-11) — a man on his feet KNOCKED DOWN (a hit's shock, a blow) or struck out of the fight within
        /// <see cref="RailReachM"/> of the edge of a deck over the water, the gunwale there lower than his hips, goes over it: <paramref name="sea"/> is where he meets the water. ⛔ Not a man lying down, not
        /// one in the middle of the deck, not over land (a truck's bed: he drops where he stands). Asked only of a man who is down. 0 B.
        /// </summary>
        private bool GoesOverTheRail(EntityRepository repo, Entity e, Entity frame, in Aboard a, Quaternion fr, Vector3 pos, bool stance, out Vector3 sea)
        {
            sea = default;
            if (!stance || !repo.HasComponent<global::Hrot.MuscleCharacter.Animation.Components.StanceStatus>(e)) return false;   // a thing, a vehicle
            if (repo.GetComponentRO<global::Hrot.MuscleCharacter.Animation.Components.StanceStatus>(e).CurrentStance == Fdp.Toolkit.Tkb.Domain.StanceId.Prone) return false;
            if (!Fdp.Toolkit.Combat.Effects.IsKnockedDown(repo, e) && Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, e)) return false;
            var pieces = FramePieces.Of(_world!.FrameAssets, repo.GetComponentRO<FramedBuilding>(frame).Template.ToString());
            var me = new Vector2(a.Local.X, a.Local.Y);
            var centre = new Vector2(pieces.Min.X + pieces.Max.X, pieces.Min.Y + pieces.Max.Y) * 0.5f;
            var panels = pieces.Local.Panels;
            for (int i = 0; i < panels.Count; i++)
            {
                var w = panels[i];
                if (w.TopZ < a.Local.Z - 0.05f || w.TopZ > a.Local.Z + RailHeightM || w.BaseZ > a.Local.Z + 0.3f) continue;   // a low rail at his feet
                var ab = w.B - w.A;
                var on = w.A + ab * Math.Clamp(Vector2.Dot(me - w.A, ab) / MathF.Max(ab.LengthSquared(), 1e-6f), 0f, 1f);
                float d = Vector2.Distance(me, on);
                if (d > RailReachM) continue;
                var outward = Vector2.Normalize(new Vector2(ab.Y, -ab.X));
                if (Vector2.Dot(outward, on - centre) < 0f) outward = -outward;
                var there = pos + Vector3.Transform(new Vector3(on + outward * RailOutM - me, 0f), fr);
                var xy = new Vector2(there.X, there.Y);
                if (!_water!.Contains(xy)) continue;
                sea = new Vector3(xy, _water.LevelAt(_world, xy));
                return true;
            }
            return false;
        }

        /// <summary>A PERSON standing or crouched stays upright; a man lying, a vehicle, a thing follows the deck (§7.2a).</summary>
        private static bool Upright(EntityRepository repo, Entity e, bool stance, bool kinds)
        {
            if (!kinds || !repo.HasComponent<global::CarKinem.Core.VehicleParams>(e) || repo.GetComponentRO<global::CarKinem.Core.VehicleParams>(e).Class != global::CarKinem.Core.VehicleClass.Pedestrian) return false;
            return !(stance && repo.HasComponent<global::Hrot.MuscleCharacter.Animation.Components.StanceStatus>(e)
                     && repo.GetComponentRO<global::Hrot.MuscleCharacter.Animation.Components.StanceStatus>(e).CurrentStance == Fdp.Toolkit.Tkb.Domain.StanceId.Prone);
        }

        /// <summary>The occupants seated in <paramref name="vehicle"/>, seated again by the one seat formula now that it moved.</summary>
        private void SeatOccupants(EntityRepository repo, Entity vehicle)
        {
            if (_seated == null) return;
            foreach (var p in _seated)
            {
                var tag = repo.GetComponentRO<IsEmbarkedTag>(p);
                if (tag.VehicleEntity == vehicle) SeatOne(repo, p, in tag);
            }
        }
    }
}
