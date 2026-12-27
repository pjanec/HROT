using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Physics.Math;
using Fdp.Toolkit.Physics.Systems;
using Fdp.Toolkit.World;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ M7 (docs/designs/vehicle-tactics/DESIGN_FPV_Drone.md §2, §3) — a flyer MEETS what it flies into: each frame its swept segment
    /// (where it was → where it is, from its velocity) against every body's collider — the M1 cylinder (circle + height band) grown by the
    /// flyer's <c>ContactRadiusM</c> — and the terrain (<see cref="IWorldQuery.SightBlocked"/>, the ground). A LIVE flyer that meets
    /// something — when it IS a munition (<see cref="FlightParams.DetonatesOnImpact"/>, R-3007; any other aircraft just crashes) — publishes the <see cref="DetonationNotification"/> of its warhead mount (mount 0: its munition's penetration and damage,
    /// <see cref="CombatTkb.RoundOf"/>; the travel = its velocity, so a dive arrives on the Top face) and a lethal
    /// <see cref="DamageAssessedEvent"/> on itself — the rest is the existing damage chain. A DEAD one comes to rest on the ground. Whoever
    /// flies it, AI or an operator. Runs on the node that moves it (after <see cref="AirMotionSystem"/>).
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class DroneImpactSystem : IEcsModuleSystem
    {
        /// <summary>Bodies farther than this from the flyer (plus their own radius) are not tested.</summary>
        public const float NearRadiusM = 10f;

        /// <summary>
        /// ⭐ <c>CE-3580</c> (user, `2026-12-17`: <i>"shouldn't the drone after explosion (if it carries explosives) disappear?"</i>) — the drones whose warhead BURST on the last pass:
        /// a drone that IS its warhead is destroyed by it (fragments, no wreck), so it is torn down at the start of the NEXT pass — one frame after its blast and damage events
        /// went out, so their readers still resolve it as the shooter (CE-4155: the blast names the drone as Source). Through the one network destroy (every replica goes).
        /// A shot-down drone (no burst) and a crashed aircraft keep their wreck. Grown, never shrunk (0 B per steady frame).
        /// </summary>
        [Fdp.Core.WorldDerived("the drones that burst on the last pass, torn down on this one")]
        private readonly System.Collections.Generic.List<Entity> _burst = new();
        private int _epoch;   // ⭐ CE-16015 — a replaced world hands the same handles to other entities: last pass's bursts are not them

        /// <summary>⭐ <c>CE-13082</c> — the posed boxes of the body a burst met (grown never: a vehicle kit's maximum), for the part rule.</summary>
        [Fdp.Core.WorldDerived("scratch for the part a burst met, refilled per hit")]
        private readonly Fdp.Toolkit.Physics.BodyParts.BodyBox[] _boxes = new Fdp.Toolkit.Physics.BodyParts.BodyBox[Fdp.Toolkit.Physics.BodyParts.VehicleBody.MaxBoxes];

        /// <summary>
        /// ⭐⭐ <c>CE-13082</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.3 DW-19) — the PART a drone's burst met: its own flight line, from
        /// <see cref="PartLeadM"/> before the contact point into the body, through the ONE part rule a bullet uses (<see cref="Fdp.Toolkit.Physics.BodyParts.BodyPartRay.TryHit"/>) —
        /// so a burst low on a tank's side lands on its running gear and one on the rear deck on its engine, and the Health owner adds it to that part (PartDamage).
        /// 📐 Measured before: the burst named no part, so a drone never damaged a part at all (only the total).
        /// </summary>
        public static bool PartMet(EntityRepository repo, Entity body, Vector3 at, Vector3 travel, Span<Fdp.Toolkit.Physics.BodyParts.BodyBox> scratch, out Fdp.Toolkit.Physics.BodyParts.BodyPartHitResult part)
        {
            part = default;
            if (body.IsNull || travel.LengthSquared() < 1e-8f) return false;
            var dir = Vector3.Normalize(travel);
            return Fdp.Toolkit.Physics.BodyParts.BodyPartRay.TryHit(repo, body, at - dir * PartLeadM, at + dir * PartThroughM, scratch, out part, out _);
        }

        /// <summary>⭐ CE-13082 — how far before the contact point the part ray starts, and how far into the body it reaches (m): a contact radius ahead, a hull's depth in.</summary>
        public const float PartLeadM = 1.5f, PartThroughM = 6f;

        /// <summary>⭐ CE-3580 — drones this node tore down after their burst (rails, diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter")]
        public long Spent { get; private set; }

        /// <summary>⭐ CE-13162 — each flyer asks the terrain as itself (<see cref="Fdp.Toolkit.Terrain.TerrainWorld.Asker"/>): its own layout is no wall in its way. 📐 On a cluster the C-130's first long step reached through its own hold's walls: destroyed at 0 s, everyone aboard with it.</summary>
        public void Execute(ISimulationView view, float deltaTime)
        {
            var before = Fdp.Toolkit.Terrain.TerrainWorld.Asker;
            try { Pass(view, deltaTime); }
            finally { Fdp.Toolkit.Terrain.TerrainWorld.Asker = before; }
        }

        private void Pass(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<FlightState>()) return;   // ⭐ CE-3293 S5 (R-3036 rule 8) — no hand pause gate: [TickMode(WhenTimeAdvances)] keeps this system off a frame that does not advance
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(view, ref _epoch)) _burst.Clear();
            // ⭐ CE-3580 — last pass's bursts: the drone was its own warhead — it is gone now
            for (int i = 0; i < _burst.Count; i++)
            {
                var spent = _burst[i];
                if (!repo.IsAlive(spent)) continue;
                if (!Fdp.Toolkit.NetworkSpawning.NetworkEntityDestroy.Request(repo, spent, "drone spent on its burst")) view.GetCommandBuffer().DestroyEntity(spent);
                Spent++;
            }
            _burst.Clear();
            var world = WorldQuery.Of(repo);
            bool colliders = repo.IsComponentTypeRegistered<PhysicsCollider>();
            bool rounds = repo.IsComponentTypeRegistered<BallisticProjectile>();
            bool health = repo.IsComponentTypeRegistered<Health>();
            bool statuses = repo.IsComponentTypeRegistered<NavigationStatus>();
            bool flightStates = repo.IsComponentTypeRegistered<FlightState>(), descents = repo.IsComponentTypeRegistered<Descent>();
            bool hqLinks = repo.IsComponentTypeRegistered<DroneHqLink>();
            var flyers = repo.Query().With<FlightState>().With<FlightParams>().With<SimTransform>().WithOwned<SimTransform>().With<SimVelocity>().Build();
            foreach (var d in flyers)
            {
                Fdp.Toolkit.Terrain.TerrainWorld.Asker = d;
                // ⭐ CE-13135 (DESIGN_Airfields_And_Runways §12a A8, §16c) — a PLANE on the ground still meets bodies while it rolls faster than a taxi (taxiing, it stops for them); the strip and the pads
                //   under it are no crash site, in any phase — every other ground and obstacle is
                bool plane = Locomotions.Of(repo, d) == Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing;
                bool down = repo.GetComponentRO<FlightState>(d).Airborne == 0;
                if (down && !(plane && repo.GetComponentRO<SimVelocity>(d).Linear.LengthSquared() > RollingMps * RollingMps)) continue;
                bool alive = !health || !repo.HasComponent<Health>(d) || repo.GetComponentRO<Health>(d).Current > 0f;
                // ⭐ Air Ops slice 2 — a controlled take-off or landing meets the ground (and whoever waits beside it) on purpose.
                //   ⭐ CE-2184 (AT3) — only a LIVE one: a helicopter killed on its way down keeps its Landing phase (death ends the move,
                //   not the reported phase) and would fall through the ground.
                if (alive && !plane && statuses && repo.HasComponent<NavigationStatus>(d) && IsGroundPhase(repo.GetComponentRO<NavigationStatus>(d).Phase)) continue;
                var v = repo.GetComponentRO<SimVelocity>(d).Linear;
                if (v.LengthSquared() < 1e-8f) continue;
                var p1 = repo.GetComponentRO<SimTransform>(d).Position;
                var p0 = p1 - v * deltaTime;
                float contact = repo.GetComponentRO<FlightParams>(d).ContactRadiusM;

                // ── the bodies: the first one the segment enters ──
                float bestT = float.MaxValue; Entity hit = Entity.Null;
                if (colliders)
                    foreach (var b in repo.Query().With<PhysicsCollider>().With<SimTransform>().Build())
                    {
                        if (b == d || (rounds && repo.HasComponent<BallisticProjectile>(b))) continue;
                        // ⭐ CE-2173 slice 6d — never its OWN riders (WS-3's rule): 📐 measured live, the doors-off UH-60 swept through its
                        //   door gunners and M134s the moment it moved and crashed into them (Health 800 → 0, its riders dead with it)
                        if (Fdp.Toolkit.Behavior.Riding.RidesWith(repo, d, b)) continue;
                        // ⭐ CE-13162 — nor what it has just let GO of: a vehicle on its rollers down the hold, a man out of its door. 📐 The heavy drop's second flight: the moment a HMMWV was released it was no rider any more, the C-130 "met" it
                        //   inside its own hold and was destroyed with everyone aboard
                        //   — and what THAT carries: the gun on the HMMWV's roof is an entity of its own (the third flight)
                        if (descents && LetGo(repo, b, d)) continue;
                        if (hqLinks && FromItsHatch(repo, d, b)) continue;   // ⭐ CE-19028 — it is born inside the hatch of the carrier it leaves
                        if (Fdp.Toolkit.Terrain.TerrainObstacles.IsFramed(repo, b)) continue;   // ⭐ CE-3748 (C-2) — its layout's pieces are the terrain test's (SightBlocked sees frames)
                        // ⭐ CE-4860 (unreal-ig, `ac-dogfight-2v2`) — a DEAD flyer falls THROUGH another aircraft in flight: it cannot come to rest on
                        //   a body that is itself airborne. 📐 Before, the winner chasing the falling wreck (R-10028's own note) put its collider on the
                        //   wreck's path; the wreck "met" it and stopped there, Airborne 0, velocity 0 — a wreck hanging at 4 018 m for the rest of the
                        //   run. A LIVE flyer still meets one (AC-13a: jets that touch both crash).
                        if (!alive && flightStates && repo.HasComponent<FlightState>(b) && repo.GetComponentRO<FlightState>(b).Airborne != 0) continue;
                        //   ⭐ CE-15020 (tutorial T68) — nor on a MAN in the air, its own pilot first: he leaves at the moment it dies, right on its path, and a shot-down A-10 hung
                        //   motionless on him at 145 m for the rest of the run.
                        if (!alive && descents && repo.HasComponent<Descent>(b) && repo.GetComponentRO<Descent>(b).Phase != DescentPhase.Landed) continue;
                        var c = repo.GetComponentRO<PhysicsCollider>(b);
                        var bp = repo.GetComponentRO<SimTransform>(b).Position;
                        float r = c.Radius + contact;
                        if (Vector2.Distance(new Vector2(bp.X, bp.Y), new Vector2(p1.X, p1.Y)) > NearRadiusM + r) continue;
                        if (!Intersection2D.SegmentInCircle(new Vector2(p0.X, p0.Y), new Vector2(p1.X, p1.Y), new Vector2(bp.X, bp.Y), r,
                                                            out float tIn, out float tOut)) continue;
                        float top = bp.Z + (c.Height > 0f ? c.Height : 2f * c.Radius);
                        if (!RaycastSolverSystem.ZBandOverlap(p0.Z, p1.Z, bp.Z - contact, top + contact, ref tIn, ref tOut)) continue;
                        if (tIn < bestT) { bestT = tIn; hit = b; }
                    }

                // ── the terrain: a wall, a roof or a deck between the two points, or the ground under it ── ⭐ C2 (handoff 2): whichever
                //   comes FIRST along the segment wins — a deck over a parked tank stops the dive even when the same frame's segment also
                //   enters the hull's band behind it (measured: at a 0.1 s frame the hull won, the deck was flown through).
                float terrainT = float.MaxValue, groundZ = float.NegativeInfinity;
                if (world != null && !(alive && plane && (down || Airfields.LowOverField(world, p1))))
                {
                    groundZ = world.GroundHeightAt(p1.X, p1.Y);
                    if (world.SightBlocked(p0, p1)) terrainT = FirstBlocked(world, p0, p1);
                    if (world.FlyerCaught(p0, p1, out float caughtT)) terrainT = MathF.Min(terrainT, caughtT);   // ⭐ CE-13021 (NR-3) — an anti-drone net: the burst lands AT the mesh, Target none
                    if (p1.Z - contact <= groundZ && !world.InVolume(new Vector3(p1.X, p1.Y, p1.Z - contact)) && !ManualTouch(repo, d, v, alive))   // ⭐ CE-3594 (A2) — the ground inside a buried volume is no crash site (an FPV flies into a dugout's doorway)
                    {
                        float drop = p0.Z - p1.Z;
                        float tGround = drop > 1e-6f ? Math.Clamp((p0.Z - contact - groundZ) / drop, 0f, 1f) : 1f;
                        terrainT = MathF.Min(terrainT, tGround);
                    }
                }
                // ⭐ CE-2214 — a body met THROUGH the terrain is not met: the band is grown by the contact radius, so under a LOW deck
                //   (test-town's garage, 3.0 m, over an M1's 2.44 m roof + 0.8 m) it pokes up through the slab and a drone touching the
                //   slab's top "entered the hull" first — 📐 live ua-drone-shelter: the warhead burst on the deck and the tank under it took
                //   the full direct hit (3000 → 2550). The hit counts only when nothing solid lies between where the segment entered the
                //   grown band and the hull's own surface; else the drone flies on and meets the slab (the terrain arm, next frame or now)
                if (!hit.IsNull && world != null && MetThroughTerrain(repo, world, hit, p0 + (p1 - p0) * Math.Clamp(bestT, 0f, 1f))) hit = Entity.Null;
                if (!hit.IsNull && terrainT <= bestT) hit = Entity.Null;
                if (hit.IsNull && terrainT == float.MaxValue) continue;

                var at = hit.IsNull
                    ? p0 + (p1 - p0) * terrainT
                    : p0 + (p1 - p0) * Math.Clamp(bestT, 0f, 1f);
                if (hit.IsNull && at.Z < groundZ) at.Z = groundZ;
                if (alive)
                {
                    // ⭐ R-3007 — only a flyer that IS a munition (an FPV drone, Gen.Flight DetonatesOnImpact) bursts its warhead; any
                    //   other aircraft that meets the ground or a body crashes: destroyed, no burst (an A-10 does not set off its bombs)
                    var mount = repo.GetComponentRO<FlightParams>(d).DetonatesOnImpact != 0 ? CombatTkb.MountOf(repo, d, 0) : null;
                    if (mount != null && mount.AmmoGuid != 0)
                    {
                        long ammo = unchecked((long)mount.AmmoGuid);
                        var (pen, dmg) = CombatTkb.RoundOf(repo, mount, ammo);
                        bool onPart = PartMet(repo, hit, at, v, _boxes, out var met);   // ⭐ CE-13082 — the part its flight line met
                        repo.Bus.Publish(new DetonationNotification
                        {
                            Shooter = d, Target = hit, HitX = at.X, HitY = at.Y, HitZ = at.Z, Penetration = pen, Damage = dmg, Ammo = ammo,
                            TravelX = v.X, TravelY = v.Y, TravelZ = v.Z,
                            HasBodyPart = onPart ? (byte)1 : (byte)0, BodyPart = onPart ? met.Part : (byte)0, Face = onPart ? (byte)met.Face : (byte)0,
                        });
                        _burst.Add(d);   // ⭐ CE-3580 — it is its warhead: torn down on the next pass
                    }
                    float max = health && repo.HasComponent<Health>(d) ? MathF.Max(1f, repo.GetComponentRO<Health>(d).Max) : 1f;
                    // ⭐ CE-4155 (SR-82) — NO Source on purpose: this is the drone's OWN destruction (HitEntity = d), nobody's harm. The harm it DID is
                    //   the warhead above: its DetonationNotification.Shooter = d (a unit of a side), so every blast event names the drone as Source.
                    repo.Bus.Publish(new DamageAssessedEvent { HitEntity = d, TotalDamage = max * 10f });   // spent
                }

                // it stops where it met something (a wreck at rest)
                ref var tf = ref repo.GetComponentRW<SimTransform>(d);
                tf.Position = at;
                repo.GetComponentRW<SimVelocity>(d).Linear = Vector3.Zero;
                ref var fs = ref repo.GetComponentRW<FlightState>(d);
                fs.Airborne = 0;
                fs.VerticalSpeed = 0f;
            }
        }

        /// <summary>⭐ CE-13162 — did <paramref name="aircraft"/> just let go of <paramref name="body"/>, or of what carries it?</summary>
        private static bool LetGo(EntityRepository repo, Entity body, Entity aircraft)
        {
            for (int i = 0; i <= Fdp.Toolkit.Behavior.Riding.MaxDepth && !body.IsNull; i++, body = Fdp.Toolkit.Behavior.Riding.CarrierOf(repo, body))
                if (repo.HasComponent<Descent>(body) && repo.GetComponentRO<Descent>(body).Anchor == aircraft) return true;
            return false;
        }

        /// <summary>⭐ <c>CE-19028</c> — is <paramref name="body"/> the carrier <paramref name="drone"/> came out of through a hatch (its HQ, whose type releases through an
        /// opening), or something riding on it? A post's or a truck's drone is never born inside it: for them nothing changes.</summary>
        private static bool FromItsHatch(EntityRepository repo, Entity drone, Entity body)
        {
            if (!repo.HasComponent<DroneHqLink>(drone)) return false;
            var hq = DroneHqs.HqOf(repo, drone);
            if (hq.IsNull || !CombatTkb.TryGetTemplate(repo, hq, out var t) || t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DroneHqDto>() is not { ReleaseOpening: >= 0 }) return false;
            for (int i = 0; i <= Fdp.Toolkit.Behavior.Riding.MaxDepth && !body.IsNull; i++, body = Fdp.Toolkit.Behavior.Riding.CarrierOf(repo, body))
                if (body == hq) return true;
            return false;
        }

        /// <summary>⭐ CE-2214 — true when the terrain blocks the line from <paramref name="entry"/> (where a swept segment entered a body's
        /// contact-grown band) to the nearest point of the body's own cylinder: a deck, a roof or a wall between them.</summary>
        internal static bool MetThroughTerrain(EntityRepository repo, IWorldQuery world, Entity body, Vector3 entry)
        {
            var c = repo.GetComponentRO<PhysicsCollider>(body);
            var bp = repo.GetComponentRO<SimTransform>(body).Position;
            float top = bp.Z + (c.Height > 0f ? c.Height : 2f * c.Radius);
            var off = new Vector2(entry.X - bp.X, entry.Y - bp.Y);
            if (off.Length() > c.Radius && off.LengthSquared() > 1e-8f) off = Vector2.Normalize(off) * c.Radius;
            var surface = new Vector3(bp.X + off.X, bp.Y + off.Y, Math.Clamp(entry.Z, bp.Z, top));
            return Vector3.DistanceSquared(entry, surface) > 1e-6f && world.SightBlocked(entry, surface);
        }

        /// <summary>The route phases that touch the ground on purpose (<see cref="RotorcraftModel"/>).</summary>
        /// <summary>
        /// ⭐ devices SD-S2c (§3.13c D-104) — a live flyer with gear flown on the MANUAL axes (possessed, or through a ground station) that is climbing off the
        /// ground or coming down no faster than a landing (<see cref="RotorcraftModel.LandingMps"/>), nearly still: it meets the ground ON PURPOSE — the Manual
        /// take-off and touch-down, which the motion model sets down on its feet (its own "no crash for a gentle landing"). The ground arm is not an impact
        /// for it. 📐 Measured: the remote pilot's take-off from its feet (0.08 m, inside the 0.8 m contact radius) was a crash every time. ⛔ An autonomous
        /// flyer is unchanged (its take-off / landing reports a ground phase, above).
        /// </summary>
        public static bool ManualTouch(EntityRepository repo, Entity d, Vector3 v, bool alive)
        {
            if (!alive || v.Z < -RotorcraftModel.LandingMps * GentleShare || new Vector2(v.X, v.Y).Length() > GentleHorizontalMps) return false;
            if (!repo.IsComponentTypeRegistered<NavigationIntent>() || !repo.HasComponent<NavigationIntent>(d) || repo.GetComponentRO<NavigationIntent>(d).Mode != NavigationMode.Manual) return false;
            return CombatTkb.TryGetTemplate(repo, d, out var t) && t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BodyGeometryDto>() is { GroundContacts.Count: > 0 };
        }

        /// <summary>⭐ SD-S2c — a touch-down's margins over the landing speed, and the horizontal drift it may still have (m/s).</summary>
        public const float GentleShare = 1.25f, GentleHorizontalMps = 3f;

        /// <summary>A plane on the ground faster than this is on its take-off or landing run (m/s): a body it meets wrecks it.</summary>
        public const float RollingMps = 15f;

        public static bool IsGroundPhase(NavigationPhase phase)
            => phase is NavigationPhase.TakingOff or NavigationPhase.Landing or NavigationPhase.Landed
                      or NavigationPhase.Unloading or NavigationPhase.Loading;

        /// <summary>The fraction along p0→p1 where the terrain first blocks it (bisected on <see cref="IWorldQuery.SightBlocked"/>, ~2 cm on
        /// a 30 m/s frame); the caller knows the whole segment is blocked.</summary>
        private static float FirstBlocked(IWorldQuery world, Vector3 p0, Vector3 p1)
        {
            float lo = 0f, hi = 1f;
            for (int i = 0; i < 10; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (world.SightBlocked(p0, p0 + (p1 - p0) * mid)) hi = mid; else lo = mid;
            }
            return hi;
        }
    }
}
