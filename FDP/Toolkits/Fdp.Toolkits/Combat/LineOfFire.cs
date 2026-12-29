using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Physics.Components;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐ <c>CE-321</c> — <b>a unit never fires through a friendly.</b> 🔒 User, <c>2026-10-04</c>: "A+B approved" (A = this hold-fire
    /// rule). A friendly is any OTHER entity of the shooter's force (<see cref="EntityInfo.ForceId"/>) with a
    /// <see cref="PhysicsCollider"/> — alive or wrecked (a dead hull still stops a round). The test is the same flat
    /// segment-against-circle sweep the bullet's own raycast resolves against.
    /// <para>📌 Found by <c>UrbanCombatNew</c>: dismounted soldiers emptied their rifles into their own APC (hp 475 → 0).</para>
    /// </summary>
    public static class LineOfFire
    {
        /// <summary>True when a friendly collider lies on the line from <paramref name="shooter"/> to <paramref name="target"/> — or within the
        /// weapon's SPREAD of it: ⭐⭐ <c>CE-8308</c> (D-14, user-approved 2026-11-20: "one rule for friends and civilians") — his strike circle
        /// is widened by <paramref name="sigma"/> (<see cref="HitModel.Sigma"/>) × his distance along the line, exactly as
        /// <see cref="BlockedByNeutral(EntityRepository, Entity, Entity, float)"/> (AW-20). 📐 <c>pc-corridor-fight</c>: a burst at a point 172 m
        /// out was released with a friend 0.65 m off its line 45 m out, and the spread hit him. ⛔ Was: the line alone. A guided or exact
        /// weapon passes 0. False when either end has no position or the shooter has no force (nothing to be friendly with).</summary>
        public static bool BlockedByFriendly(EntityRepository world, Entity shooter, Entity target, float sigma)
        {
            if (!world.HasComponent<SimTransform>(target)) return false;
            return Blocked(world, shooter, target, world.GetComponentRO<SimTransform>(target).Position, sigma);
        }

        /// <summary>
        /// ⭐ <c>CE-3158</c> G3 (📄 docs/DESIGN_Peek_And_Fire.md §10.5) — the same test to a POINT: a burst at a remembered spot, a
        /// round at a ground point. ⚠ XY only, like the entity form (a friend below a shot on a slope counts as blocking —
        /// conservative); both move behind <c>IWorldQuery.Trace(Fire)</c> with WQ-F (§10.8).
        /// </summary>
        public static bool BlockedByFriendly(EntityRepository world, Entity shooter, Vector3 point, float sigma)
            => Blocked(world, shooter, Entity.Null, point, sigma);

        /// <summary>
        /// ⭐ <c>AW-20</c> (R-2026; docs/DESIGN_Civilians_And_Crowd_Control.md §5h) — <b>a neutral in the line of fire or within the weapon's
        /// spread holds the shot.</b> A neutral is a living PERSON (<see cref="PhysicsColliderReaders.IsPerson"/>) of
        /// <see cref="ForceId.Neutral"/> other than the target, when the shooter is not neutral himself (then he is a friend, and
        /// <see cref="BlockedByFriendly(EntityRepository, Entity, Entity, float)"/> holds). His circle is widened by the spread at his range:
        /// <paramref name="sigma"/> (<see cref="HitModel.Sigma"/>, the half-width of the uniform cone) × his distance along the line.
        /// <para>⭐ AW-24: the one new rule a soldier obeys, and it costs him one pass over the colliders — empty of neutrals in a
        /// military fight. ⛔ A wall, a wreck, a dropped weapon (default <see cref="ForceId.Neutral"/>) never holds it: people only.</para>
        /// </summary>
        public static bool BlockedByNeutral(EntityRepository world, Entity shooter, Entity target, float sigma)
        {
            if (!world.HasComponent<SimTransform>(target)) return false;
            return NeutralOnLine(world, shooter, target, world.GetComponentRO<SimTransform>(target).Position, sigma);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3486</c> (flame FL-2, F-9 — Protocol III's rule; docs/designs/weapons/DESIGN_Flame_Weapons.md) — a FLAMETHROWER is never released
        /// while a NEUTRAL person is inside the flame it would throw toward <paramref name="aim"/>: the AW-20 rule (<see cref="NeutralOnLine"/>, the
        /// shared body grid) with the line run to the jet's full REACH (the flame does not stop at the target) and the spread its cone
        /// (tan of the half-angle). False for any other mount. 0 B per call.
        /// <para>⭐⭐ <c>CE-3490</c> BA-6 (DESIGN_Breath_Attack §2) — the flame it judges is THE jet <c>FlameSystem</c> burns with: from where it LEAVES
        /// (<see cref="ShotOrigin.From"/> — the mouth / nozzle when the type places one, else the eye; <see cref="FlameJets.Origin"/>'s rule) along the 3-D line
        /// to <paramref name="aim"/>, each neutral judged by <see cref="FlameCone.Contains"/> at his middle. 📐 Measured building D-1: from the body's centre
        /// in 2-D the hold fell ~9 m short of a dragon's breath, and a flyer's slant reach was taken as flat.</para>
        /// </summary>
        public static bool NeutralInFlame(EntityRepository world, Entity shooter, int mountIndex, Fdp.Toolkit.Tkb.Domain.WeaponMountDto? mount, long loadedAmmo, Vector3 aim)
        {
            if (mount is not { Category: Fdp.Toolkit.Tkb.Domain.WeaponCategory.Flamethrower } || !world.HasComponent<SimTransform>(shooter)) return false;
            var warhead = loadedAmmo != 0 ? CombatTkb.WarheadOf(world, loadedAmmo) : CombatTkb.WarheadOf(world, mount);
            if (warhead is not { FlameRangeM: > 0f } w) return false;
            if (!world.IsComponentTypeRegistered<PhysicsCollider>() || !world.IsComponentTypeRegistered<EntityInfo>()) return false;
            if (!world.HasComponent<EntityInfo>(shooter) || world.GetComponentRO<EntityInfo>(shooter).ForceId == ForceId.Neutral) return false;
            var origin = ShotOrigin.From(world, shooter, mountIndex, ShotOrigin.Eye(world, shooter, out _), aim, out _);
            var toAim = aim - origin;
            if (toAim.LengthSquared() < 1e-6f) return false;
            var dir = Vector3.Normalize(toAim);
            float half = w.FlameHalfAngleDeg * (MathF.PI / 180f);
            var end = origin + dir * w.FlameRangeM;
            var bodies = Bodies.Of(world);
            lock (bodies) bodies.Refresh(world);   // ⭐ CE-4516 — the lock covers only the build (as NeutralOnLine)
            var test = new NeutralInConeTest { World = world, Shooter = shooter, Health = world.IsComponentTypeRegistered<Health>(), Origin = origin, Dir = dir,
                                               Range = w.FlameRangeM, Half = half };
            float pad = MathF.Max(FlameCone.StreamRadiusM, w.FlameRangeM * MathF.Tan(half));
            return bodies.Grid.AnySegmentCandidate(new Vector2(origin.X, origin.Y), new Vector2(end.X, end.Y), bodies.Pad(pad), ref test, Bodies.EveryBodyForRails);
        }

        /// <summary>⭐ CE-3490 BA-6 — the flame-cone rule (<see cref="FlameCone.Contains"/>, the one <c>FlameSystem</c> burns by), applied LIVE to each body the frame
        /// grid gives: a living neutral PERSON, not the shooter, not one of its own riders, his middle (<see cref="FlameJets.TargetMiddleM"/> up) in the cone.</summary>
        private struct NeutralInConeTest : Fdp.Toolkit.Spatial.FrameEntityGrid.ICandidateTest
        {
            public EntityRepository World; public Entity Shooter; public bool Health; public Vector3 Origin, Dir; public float Range, Half;
            public bool Test(Entity e)
            {
                var world = World;
                if (!world.IsAlive(e) || e == Shooter || !world.HasComponent<PhysicsCollider>(e)) return false;
                if (!Fdp.Toolkit.Perception.ThreatDanger.IsNeutral(world, e) || !PhysicsColliderReaders.IsPerson(world, e)) return false;
                if (Health && world.HasComponent<Health>(e) && world.GetComponentRO<Health>(e).Current <= 0f) return false;
                if (FlameJets.RidesOn(world, e, Shooter)) return false;
                var middle = world.GetComponentRO<SimTransform>(e).Position + new Vector3(0f, 0f, FlameJets.TargetMiddleM);
                return FlameCone.Contains(Origin, Dir, Range, Half, middle);
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3487</c> (flame FL-3, N-7 — F-9's Protocol III rule for napalm; DESIGN_Flame_Weapons §7b) — a NAPALM round is never released while a NEUTRAL
        /// person stands inside the ellipse it would lay at <paramref name="impact"/>: the warhead's <c>AreaLengthM</c> × <c>AreaWidthM</c> along the carrier's
        /// flight line (its replicated motion; east when it stands). The shared body grid walks the ellipse's axis padded by its half-width; each candidate is
        /// judged by the exact ellipse (<see cref="Systems.NapalmSystem.InEllipse"/>, the one the burst lays). False for any other round. 0 B per call.
        /// </summary>
        public static bool NeutralInNapalm(EntityRepository world, Entity shooter, Fdp.Toolkit.Tkb.Domain.WeaponMountDto? mount, long loadedAmmo, Vector3 impact)
        {
            var warhead = loadedAmmo != 0 ? CombatTkb.WarheadOf(world, loadedAmmo) : mount != null ? CombatTkb.WarheadOf(world, mount) : null;
            if (warhead is not { Kind: Fdp.Toolkit.Tkb.Domain.WarheadKind.Incendiary, AreaLengthM: > 0f, AreaWidthM: > 0f } w) return false;
            if (!world.IsComponentTypeRegistered<PhysicsCollider>() || !world.IsComponentTypeRegistered<EntityInfo>()) return false;
            if (world.HasComponent<EntityInfo>(shooter) && world.GetComponentRO<EntityInfo>(shooter).ForceId == ForceId.Neutral) return false;
            var axis = Fdp.Toolkit.Replication.ReplicatedMotion.Of(world, shooter, out _, out var v) ? Systems.NapalmSystem.Axis(v.X, v.Y) : Vector2.UnitX;
            var half = axis * (w.AreaLengthM * 0.5f);
            var c = new Vector2(impact.X, impact.Y);
            var bodies = Bodies.Of(world);
            lock (bodies) bodies.Refresh(world);   // ⭐ CE-4516 — the lock covers only the build (as NeutralOnLine)
            var test = new NeutralInEllipseTest { World = world, Shooter = shooter, Health = world.IsComponentTypeRegistered<Health>(), At = impact, Axis = axis,
                                                  Length = w.AreaLengthM, Width = w.AreaWidthM };
            return bodies.Grid.AnySegmentCandidate(c - half, c + half, bodies.Pad(w.AreaWidthM * 0.5f), ref test, Bodies.EveryBodyForRails);
        }

        /// <summary>The napalm-ellipse rule (N-7), applied LIVE to each body the frame grid gives.</summary>
        private struct NeutralInEllipseTest : Fdp.Toolkit.Spatial.FrameEntityGrid.ICandidateTest
        {
            public EntityRepository World; public Entity Shooter; public bool Health; public Vector3 At; public Vector2 Axis; public float Length, Width;
            public bool Test(Entity e)
            {
                var world = World;
                if (!world.IsAlive(e) || e == Shooter || !world.HasComponent<PhysicsCollider>(e)) return false;
                if (!Fdp.Toolkit.Perception.ThreatDanger.IsNeutral(world, e) || !PhysicsColliderReaders.IsPerson(world, e)) return false;
                if (Health && world.HasComponent<Health>(e) && world.GetComponentRO<Health>(e).Current <= 0f) return false;
                return Systems.NapalmSystem.InEllipse(At, Axis, Length, Width, world.GetComponentRO<SimTransform>(e).Position);
            }
        }

        /// <summary>⭐ <c>CE-3486</c> — the same, toward a target entity (its middle — where <see cref="FlameJets"/> aims the jet at a unit).</summary>
        public static bool NeutralInFlame(EntityRepository world, Entity shooter, int mountIndex, Fdp.Toolkit.Tkb.Domain.WeaponMountDto? mount, long loadedAmmo, Entity target)
            => world.IsAlive(target) && world.HasComponent<SimTransform>(target)
               && NeutralInFlame(world, shooter, mountIndex, mount, loadedAmmo,
                                 world.GetComponentRO<SimTransform>(target).Position + new Vector3(0f, 0f, FlameJets.TargetMiddleM));

        /// <summary>⭐ <c>AW-20</c> — the same hold toward a POINT (a burst at a remembered spot).</summary>
        public static bool BlockedByNeutral(EntityRepository world, Entity shooter, Vector3 point, float sigma)
            => NeutralOnLine(world, shooter, Entity.Null, point, sigma);

        /// <summary>A round that is not a warhead is held when the terrain stops it this close to the muzzle — the frame he leans out of.</summary>
        public const float MuzzleClearanceM = 2f;

        /// <summary>
        /// ⭐ <c>CE-2218</c> — <b>a shooter never fires into the wall in front of his own muzzle.</b> True when the terrain (a wall, a window
        /// frame, a floor) STOPS the round — by the one penetration rule (<see cref="TerrainPenetration.Carry"/>) — within its danger
        /// distance of where it leaves (<see cref="ShotOrigin"/>): <see cref="MuzzleClearanceM"/>, or a warhead's blast-injury radius (it would
        /// burst on him). The eye's line passing the window does not make the barrel's.
        /// <para>📐 Live <c>ua-rpg-window</c>: an RPG man at an upper window aimed steeply down at an IFV 10 m off; the rocket stopped 5 cm
        /// from the muzzle, burst, and killed him. ⛔ Not for an ARC (the throw already lobs over what stops it — <c>ThrowArc</c>) and not for
        /// a bomb; with no terrain, never.</para>
        /// </summary>
        public static bool MuzzleMasked(EntityRepository world, Entity shooter, int weaponIndex, long loadedAmmo, Vector3 aim)
        {
            if (Fdp.Toolkit.World.WorldQuery.Of(world) is not { } terrain || !world.HasComponent<SimTransform>(shooter)) return false;
            var mount = CombatTkb.MountOf(world, shooter, weaponIndex);
            long ammo = loadedAmmo != 0 ? loadedAmmo : mount != null ? unchecked((long)mount.AmmoGuid) : 0L;
            var warhead = CombatTkb.WarheadOf(world, ammo);
            if (warhead is { Indirect: true } || mount?.Category == Fdp.Toolkit.Tkb.Domain.WeaponCategory.Bomb) return false;

            var eye = ShotOrigin.Eye(world, shooter, out _);
            var origin = ShotOrigin.From(world, shooter, weaponIndex, eye, aim, out _);
            return Stops(world, terrain, mount, ammo, warhead, origin, aim);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13337</c> (R-4457) — <b>a gun never fires into the crest in front of it.</b> A tank gun's or an autocannon's aimed round whose line meets the
        /// GROUND (<see cref="Fdp.Toolkit.World.IWorldQuery.GroundEntry"/>, the one ground test the flight uses) more than <see cref="CrestNearTargetM"/> short
        /// of its aim point. 📐 <c>ua-hill-attack</c>: at the spot the commander first sees over the ridge (eye 2.5 m) the bore (2.2 m) still meets the ground
        /// 0.3 m deep past the flat top — every round went into the crest, the T-72s were never hurt. The gunner sees it in his sight and does not fire; the
        /// tank steps on to HULL DOWN (VehicleFightFromCoverNodes). ⛔ Only these mounts (a rifle's own cover rule is <see cref="MuzzleMasked"/>'s 2 m, CE-2584).
        /// </summary>
        public static bool CrestMasked(EntityRepository world, Entity shooter, int weaponIndex, Vector3 aim)
        {
            if (Fdp.Toolkit.World.WorldQuery.Of(world) is not { } terrain || !world.HasComponent<SimTransform>(shooter)) return false;
            var mount = CombatTkb.MountOf(world, shooter, weaponIndex);
            if (mount?.Category is not (Fdp.Toolkit.Tkb.Domain.WeaponCategory.TankGun or Fdp.Toolkit.Tkb.Domain.WeaponCategory.Autocannon)) return false;
            var eye = ShotOrigin.Eye(world, shooter, out _);
            var origin = ShotOrigin.From(world, shooter, weaponIndex, eye, aim, out _);
            float length = Vector3.Distance(origin, aim);
            if (length <= CrestNearTargetM) return false;
            var end = origin + (aim - origin) * ((length - CrestNearTargetM) / length);
            return terrain.GroundEntry(origin, end, out _);
        }

        /// <summary>⭐ <c>CE-13337</c> — ground within this of the aim point (m) is the target's own ground, never a crest.</summary>
        public const float CrestNearTargetM = 3f;

        /// <summary>⭐ <c>CE-2584</c> — how far from the muzzle a blind round's stop counts as the shooter's OWN cover (m). 📐 Measured: own cover 2.0–2.6 m
        /// (<c>uf-car-shootout</c>); the nearest other stop that was held, 9 m; a building on a 150 m line ~30 m (<c>pc-defend-house</c>).</summary>
        public const float BlindCoverMetres = 4f;

        /// <summary>
        /// ⭐⭐ <c>CE-3571</c> (user, <c>2026-12-15</c>: option A) — the hold for a DIRECT round at a POINT (blind fire at where the enemy was last known, a
        /// burst at a spot): <see cref="MuzzleMasked"/>, AND held when the terrain stops the round within <see cref="BlindCoverMetres"/> of the
        /// muzzle — the cover he fires from; a blind round is meant for the cover round the enemy's spot, never the cover in front of the man firing it.
        /// ⭐ <c>CE-2584</c> (behaviors' finding, <c>2026-12-16</c>): ⛔ SUPERSEDED "the half of its line nearer the shooter" — that grows with range: in
        /// <c>pc-defend-house</c> it refused 420 blind rounds Blue fired 150 m past a building ~30 m out, and a <c>Masked</c> refusal moves the shooter
        /// (CE-2218), so the base of fire never settled. 📐 Measured (<c>uf-car-shootout</c>): every
        /// round a man fired into his OWN cover car was a blind round at a point, the car 2.16–2.42 m out — just past <see cref="MuzzleClearanceM"/>;
        /// an AIMED round takes <c>AimPoint.For</c> (Peek and Fire §10.10) and all 66 were clear. ⛔ Not an arc or a bomb (as <see cref="MuzzleMasked"/>).
        /// </summary>
        public static bool BlindMasked(EntityRepository world, Entity shooter, int weaponIndex, long loadedAmmo, Vector3 aim)
        {
            if (MuzzleMasked(world, shooter, weaponIndex, loadedAmmo, aim)) return true;
            if (Fdp.Toolkit.World.WorldQuery.Of(world) is not { } terrain || !world.HasComponent<SimTransform>(shooter)) return false;
            var mount = CombatTkb.MountOf(world, shooter, weaponIndex);
            long ammo = loadedAmmo != 0 ? loadedAmmo : mount != null ? unchecked((long)mount.AmmoGuid) : 0L;
            var warhead = CombatTkb.WarheadOf(world, ammo);
            if (warhead is { Indirect: true } || mount?.Category == Fdp.Toolkit.Tkb.Domain.WeaponCategory.Bomb) return false;
            var eye = ShotOrigin.Eye(world, shooter, out _);
            var origin = ShotOrigin.From(world, shooter, weaponIndex, eye, aim, out _);
            if (Vector3.DistanceSquared(origin, aim) < 1e-6f) return false;
            var (penetration, _) = CombatTkb.RoundOf(world, mount, ammo);
            float damage = 1f;
            return TerrainPenetration.Carry(terrain, origin, aim, ref damage, ref penetration, out float stopT)
                && stopT * Vector3.Distance(origin, aim) < BlindCoverMetres;   // ⭐ CE-2584 — a distance from the muzzle, never a share of the line
        }

        /// <summary>
        /// ⭐ <c>CE-2327</c> (R-2064) — the same hold for a round that WOULD leave from <paramref name="origin"/> (an eye at a spot he is not
        /// at yet: the firing-position search marks the spots a round clears from). ⛔ The barrel is not placed — a spot has no pose yet; a
        /// rifleman's round leaves from his eye anyway (<see cref="ShotOrigin"/>).
        /// </summary>
        public static bool MaskedFrom(EntityRepository world, Fdp.Toolkit.World.IWorldQuery terrain, Entity shooter, int weaponIndex,
                                      Vector3 origin, Vector3 aim)
        {
            var mount = CombatTkb.MountOf(world, shooter, weaponIndex);
            long ammo = mount != null ? unchecked((long)mount.AmmoGuid) : 0L;
            var warhead = CombatTkb.WarheadOf(world, ammo);
            if (warhead is { Indirect: true } || mount?.Category == Fdp.Toolkit.Tkb.Domain.WeaponCategory.Bomb) return false;
            return Stops(world, terrain, mount, ammo, warhead, origin, aim);
        }

        /// <summary>The terrain stops the round within its danger distance of <paramref name="origin"/> on its way to <paramref name="aim"/>.</summary>
        private static bool Stops(EntityRepository world, Fdp.Toolkit.World.IWorldQuery terrain, Fdp.Toolkit.Tkb.Domain.WeaponMountDto? mount, long ammo,
                                  Fdp.Toolkit.Tkb.Domain.WarheadDto? warhead, Vector3 origin, Vector3 aim)
        {
            var line = aim - origin;
            float length = line.Length();
            if (length < 1e-3f) return false;
            float danger = MathF.Max(MuzzleClearanceM, warhead is { HasAreaEffect: true } ? warhead.BlastInjuryRadiusM : 0f);
            var end = origin + line * (MathF.Min(danger, length) / length);

            var (penetration, _) = CombatTkb.RoundOf(world, mount, ammo);
            float damage = 1f;
            return TerrainPenetration.Carry(terrain, origin, end, ref damage, ref penetration, out _);
        }

        /// <summary>
        /// ⭐ CE-2379 — the horizontal radius within which a round can strike <paramref name="e"/>: his collider radius, and for a PERSON also
        /// the reach of his CURRENT pose's body-part boxes (scaled by his height as <c>BodyPartRay.Person</c> scales) plus his lean shift —
        /// a round meets a man by his parts, so an arm reaches past the collider (Bridgehead Red-on-Red, backend's report).
        /// </summary>
        public static float StrikeRadius(EntityRepository world, Entity e)
        {
            var collider = world.GetComponentRO<PhysicsCollider>(e);
            float r = collider.Radius;
            if (!PhysicsColliderReaders.IsPerson(world, e)) return r;
            var pose = Fdp.Toolkit.Physics.BodyParts.PersonBody.PoseOf(world, e);
            float reach = Fdp.Toolkit.Physics.BodyParts.PersonBody.HorizontalReach(pose) * Fdp.Toolkit.Physics.BodyParts.PersonBody.ScaleOf(collider.Height);
            if (pose != Fdp.Toolkit.Physics.BodyParts.PersonPose.Downed)
            {
                var stance = Hrot.MuscleCharacter.Animation.Components.LogicalStance.Of(world, e);
                if (Leans.SignOf(world, e, stance) != 0) reach += Leans.ShiftOf(world, e);
            }
            return MathF.Max(r, reach);
        }

        private static bool Blocked(EntityRepository world, Entity shooter, Entity target, Vector3 b3, float sigma)
        {
            if (!world.IsComponentTypeRegistered<PhysicsCollider>() || !world.IsComponentTypeRegistered<EntityInfo>()) return false;
            if (!world.HasComponent<SimTransform>(shooter)) return false;
            if (!world.HasComponent<EntityInfo>(shooter)) return false;
            var force = world.GetComponentRO<EntityInfo>(shooter).ForceId;
            var a3 = world.GetComponentRO<SimTransform>(shooter).Position;
            var a = new Vector2(a3.X, a3.Y);
            var ab = new Vector2(b3.X, b3.Y) - a;
            float len2 = ab.LengthSquared();
            if (len2 < 1e-6f) return false;

            // ⭐ CE-4516 (X-1) — the lock covers only the frame's build; the walk writes nothing to the grid (AnySegmentCandidate), so the weapon
            //   phase's shooters ask in parallel. ⛔ SUPERSEDED: the lock held across Refresh + Near + the walk — every shooter of the phase queued on it.
            var bodies = Bodies.Of(world);
            lock (bodies) bodies.Refresh(world);
            float len = MathF.Sqrt(len2);
            sigma = MathF.Max(0f, sigma);
            var friend = new FriendOnLine { World = world, Shooter = shooter, Target = target, Force = force, A = a, AB = ab, Len2 = len2, Len = len, Sigma = sigma };
            return bodies.Grid.AnySegmentCandidate(a, a + ab, bodies.Pad(sigma * len), ref friend, Bodies.EveryBodyForRails);   // ⭐ CE-8308 — the spread's pad, as AW-20
        }

        /// <summary>The friendly-fire rule, applied LIVE to each body the frame grid gives (the same rule the walk applied under the lock).</summary>
        private struct FriendOnLine : Fdp.Toolkit.Spatial.FrameEntityGrid.ICandidateTest
        {
            public EntityRepository World; public Entity Shooter, Target; public ForceId Force; public Vector2 A, AB; public float Len2, Len, Sigma;
            public bool Test(Entity e)
            {
                var world = World;
                if (!world.IsAlive(e) || !world.HasComponent<PhysicsCollider>(e)) return false;
                if (e == Shooter || e == Target || RidesWith(world, Shooter, e)) return false;
                if (world.GetComponentRO<EntityInfo>(e).ForceId != Force) return false;
                // ⭐ CE-2338 — a friendly PERSON down (dead or incapacitated) lies on the floor: the round flies over him (CE-2318 — he is
                //   Prone for the round). A hull, alive or wrecked, still holds it. 📌 bc-room-clear: two men down in room A's doorway
                //   held every man behind them while the defenders shot them (entry men 5 rounds, defenders 20).
                if (PhysicsColliderReaders.IsPerson(world, e) && !Injury.IsInTheFight(world, e)) return false;
                float r = world.GetComponentRO<PhysicsCollider>(e).Radius;
                if (r <= 0f) return false;
                var p3 = world.GetComponentRO<SimTransform>(e).Position;
                var ap = new Vector2(p3.X, p3.Y) - A;
                float t = Vector2.Dot(ap, AB) / Len2;
                if (t <= 0f || t >= 1f) return false;                 // behind the shooter or beyond the target
                r = StrikeRadius(world, e) + Sigma * t * Len;         // ⭐ CE-8308 — and the spread at his range (AW-20's rule)
                return Vector2.DistanceSquared(AB * t, ap) < r * r;
            }
        }

        private static bool NeutralOnLine(EntityRepository world, Entity shooter, Entity target, Vector3 b3, float sigma)
        {
            if (!world.IsComponentTypeRegistered<PhysicsCollider>() || !world.IsComponentTypeRegistered<EntityInfo>()) return false;
            if (!world.HasComponent<SimTransform>(shooter) || !world.HasComponent<EntityInfo>(shooter)) return false;
            if (world.GetComponentRO<EntityInfo>(shooter).ForceId == ForceId.Neutral) return false;   // a friend to them: BlockedByFriendly
            var a3 = world.GetComponentRO<SimTransform>(shooter).Position;
            var a = new Vector2(a3.X, a3.Y);
            var ab = new Vector2(b3.X, b3.Y) - a;
            float len2 = ab.LengthSquared();
            if (len2 < 1e-6f) return false;
            float len = MathF.Sqrt(len2);
            bool health = world.IsComponentTypeRegistered<Health>();

            var bodies = Bodies.Of(world);
            lock (bodies) bodies.Refresh(world);   // ⭐ CE-4516 — the lock covers only the build (as BlockedByFriendly)
            var neutral = new NeutralOnLineTest { World = world, Shooter = shooter, Target = target, Health = health, A = a, AB = ab, Len2 = len2, Len = len, Sigma = MathF.Max(0f, sigma) };
            return bodies.Grid.AnySegmentCandidate(a, a + ab, bodies.Pad(MathF.Max(0f, sigma) * len), ref neutral, Bodies.EveryBodyForRails);
        }

        /// <summary>The neutral-on-the-line rule (AW-20), applied LIVE to each body the frame grid gives.</summary>
        private struct NeutralOnLineTest : Fdp.Toolkit.Spatial.FrameEntityGrid.ICandidateTest
        {
            public EntityRepository World; public Entity Shooter, Target; public bool Health; public Vector2 A, AB; public float Len2, Len, Sigma;
            public bool Test(Entity e)
            {
                var world = World;
                if (!world.IsAlive(e) || !world.HasComponent<PhysicsCollider>(e)) return false;
                if (e == Shooter || e == Target) return false;
                if (!Fdp.Toolkit.Perception.ThreatDanger.IsNeutral(world, e) || !PhysicsColliderReaders.IsPerson(world, e)) return false;
                if (Health && world.HasComponent<Health>(e) && world.GetComponentRO<Health>(e).Current <= 0f) return false;
                var p3 = world.GetComponentRO<SimTransform>(e).Position;
                var ap = new Vector2(p3.X, p3.Y) - A;
                float t = Vector2.Dot(ap, AB) / Len2;
                if (t <= 0f || t >= 1f) return false;                 // behind the shooter or beyond the target
                float r = StrikeRadius(world, e) + Sigma * t * Len;
                return Vector2.DistanceSquared(AB * t, ap) < r * r;
            }
        }

        /// <summary>⭐ CE-2411 — how far a body may have moved within the frame and still be found where the frame's grid placed it.</summary>
        public const float MovedSlackMetres = 4f;

        /// <summary>
        /// ⭐ CE-2411 — the bodies a round can meet (PhysicsCollider + SimTransform + EntityInfo — the set the full scan walked), in the
        /// shared per-frame <see cref="Fdp.Toolkit.Spatial.FrameEntityGrid"/>; the walk's pad is the largest strike radius the build saw plus
        /// <see cref="MovedSlackMetres"/>. 📐 The scan per shot was 18 % of the CGF node's thread on the CE-2408 stress world.
        /// ⚠ One shared buffer per world: callers hold the lock across <see cref="Refresh"/>, <see cref="Near"/> and the walk of its result.
        /// </summary>
        internal sealed class Bodies
        {
            private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<EntityRepository, Bodies> s_of = new();
            public readonly Fdp.Toolkit.Spatial.FrameEntityGrid Grid = new();
            private EntityQuery? _query;
            private float _maxStrike;

            /// <summary>A rail sets it to walk every body (the old full scan) through the same rule, to compare the answers.</summary>
            internal static bool EveryBodyForRails;

            private static readonly Func<EntityRepository, Entity, bool> Member =
                static (w, e) => w.HasComponent<PhysicsCollider>(e) && w.HasComponent<EntityInfo>(e);
            public static Bodies Of(EntityRepository world) => s_of.GetValue(world, static _ => new Bodies());

            public void Refresh(EntityRepository world)
            {
                var b = this;
                b._query ??= world.Query().With<PhysicsCollider>().With<SimTransform>().With<EntityInfo>().Build();
                if (b.Grid.EnsureFresh(world, b._query, Member))
                {
                    float max = 0f;
                    for (int i = 0; i < b.Grid.Count; i++)
                    {
                        var e = b.Grid.EntityAt(i);
                        if (world.GetComponentRO<PhysicsCollider>(e).Radius > 0f) max = MathF.Max(max, StrikeRadius(world, e));
                    }
                    b._maxStrike = max;
                }
            }

            /// <summary>The walk's pad around a→b: the largest strike radius the build saw + <paramref name="extra"/> + the slack.</summary>
            public float Pad(float extra) => _maxStrike + extra + MovedSlackMetres;
        }

        /// <summary>
        /// ⭐ Weapon systems WS-3 — <paramref name="e"/> rides with <paramref name="shooter"/>: the vehicle it is aboard, a passenger of it, or
        /// a fellow passenger of its vehicle (the pickup, its gunner, the M2 in its bed). They move as one body and are never "on the line":
        /// a station weapon stands off its host's reference point, where the crew rides.
        /// </summary>
        /// <summary>⭐ Also the impact rule's (<c>DroneImpactSystem</c>, CE-2173 slice 6d): a carrier and its riders never meet each other.</summary>
        /// <remarks>⭐ <c>CE-3748</c> (Vehicles_With_Decks C-1) — the ONE rule now: <see cref="Fdp.Toolkit.Behavior.Riding.RidesWith"/> (a man STANDING in a frame rides
        /// with it too; two men standing in one frame do not).</remarks>
        internal static bool RidesWith(EntityRepository world, Entity shooter, Entity e) => Fdp.Toolkit.Behavior.Riding.RidesWith(world, shooter, e);
    }
}
