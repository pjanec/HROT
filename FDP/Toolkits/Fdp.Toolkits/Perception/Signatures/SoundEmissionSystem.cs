using System;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;

namespace Fdp.Toolkit.Perception.Signatures
{
    /// <summary>
    /// ⭐ <c>CE-3062</c> — keeps every <see cref="AcousticEmitter"/>'s current sounds (🔒 user, 2026-10-05: "Moving entity also makes
    /// sound"): movement carries <c>MovingAudibleRange × min(1, speed / ReferenceSpeed)</c> while faster than
    /// <see cref="MinAudibleSpeed"/>; a shot and a detonation stay audible for <see cref="SoundLingerSeconds"/>, so a sensor the
    /// solver's budget defers by a tick still hears them. docs/DESIGN_Thermal_And_Acoustic_Sensing.md §6 B–C.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class SoundEmissionSystem : IEcsModuleSystem
    {
        /// <summary>Below this speed (m/s) an entity's movement makes no sound.</summary>
        public const float MinAudibleSpeed = 0.5f;

        /// <summary>How long a shot or a detonation can still be heard (s) — covers a sensor deferred by the solver's budget.</summary>
        public const float SoundLingerSeconds = 0.5f;

        /// <summary>⭐ <c>CE-4635</c> — a flame burst is one continuous roar: it goes into the ring once per this many seconds while the fuel shots go on
        /// (10 a second), never once per shot.</summary>
        public const float FlameRoarSeconds = 1f;

        // ⭐ CE-3315 — the world restores this system has numbered on from (WorldEpoch.RestoresOf)
        [Fdp.Core.WorldDerived("the world restores already numbered on from (CE-3315); a watcher of `WorldEpoch.RestoresOf`, like `_epoch`")]
        private int _restoresSeen;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<AcousticEmitter>()) return;

            // ⭐ CE-3282 (Q95 C; Sensing §8.3) — the lossless ring HEARING reads (the emitter's 0.5 s linger below now only feeds the map's
            //   hearing gizmo); its clock moves every frame, so "too old" is measured on this node's time
            var ring = SoundEmissionRing.Of(repo);
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;
            // ⭐ CE-3315 (restore design §1k) — the world was put back: the ring numbers on where the restored world stood — the count the
            //   world carries (a checkpoint restore, here or in a fresh process), or, when that count is the abandoned future's (a dry run
            //   puts no singleton back), what this ring had made before the restored clock
            int restores = Fdp.Toolkit.Replication.Services.WorldEpoch.RestoresOf(view);
            //   ⭐ CE-3316 — and with it the newest sounds, so one a sensor had not read yet is still heard
            if (restores != _restoresSeen)
            {
                _restoresSeen = restores;
                Span<SoundEmission> tail = stackalloc SoundEmission[SoundTimeline.TailCapacity];
                long places;
                int n;
                if (repo.HasSingleton<SoundTimeline>() && repo.GetSingleton<SoundTimeline>().At <= now + 1e-6)
                {
                    ref readonly var carried = ref repo.GetSingleton<SoundTimeline>();
                    places = carried.Places;
                    n = carried.TailCount;
                    carried.TailRO().CopyTo(tail);
                }
                else n = ring.TailBefore(now, tail, out places);
                ring.Resume(places, tail[..n], now);
            }
            ring.Tick(now);

            bool flight = repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.FlightState>();
            foreach (var e in repo.Query().With<AcousticEmitter>().With<SimTransform>().Build())
            {
                ref var a = ref repo.GetComponentRW<AcousticEmitter>(e);
                var p = repo.GetComponentRO<SimTransform>(e).Position;
                float speed = 0f;
                if (a.HasLast && deltaTime > 0f)
                {
                    float dx = p.X - a.LastX, dy = p.Y - a.LastY, dz = p.Z - a.LastZ;
                    speed = MathF.Sqrt(dx * dx + dy * dy + dz * dz) / deltaTime;
                }
                else if (a.HasLast) speed = -1f;   // a zero-dt frame keeps last tick's movement sound
                a.LastX = p.X; a.LastY = p.Y; a.LastZ = p.Z; a.HasLast = true;

                if (speed >= 0f)
                {
                    float reference = a.ReferenceSpeed > 0f ? a.ReferenceSpeed : 5f;
                    a.CurrentMovingRange = speed > MinAudibleSpeed ? a.MovingAudibleRange * MathF.Min(1f, speed / reference) : 0f;
                }
                // ⭐ M7 (DESIGN_FPV_Drone §2) — a flyer is loud while airborne at ANY speed: a hovering drone is not silent
                if (flight && repo.HasComponent<Fdp.Toolkit.Motion.FlightState>(e) && repo.GetComponentRO<Fdp.Toolkit.Motion.FlightState>(e).Airborne != 0)
                    a.CurrentMovingRange = a.MovingAudibleRange;
                if (Fdp.Toolkit.Motion.Dives.DepthOf(repo, e) > 1f) a.CurrentMovingRange = 0f;   // ⭐ CE-19010 (US-6) — a dived hull: the surface stops its sound, nobody in the air hears it
                a.ShotTimeLeft       = MathF.Max(0f, a.ShotTimeLeft - deltaTime);
                a.DetonationTimeLeft = MathF.Max(0f, a.DetonationTimeLeft - deltaTime);
                a.RoarTimeLeft       = MathF.Max(0f, a.RoarTimeLeft - deltaTime);
            }

            if (repo.Bus.IsRegistered<WeaponFireNotification>())
                foreach (ref readonly var shot in view.ReadEvents<WeaponFireNotification>())
                {
                    if (!shot.Fired) continue;   // ⭐ Q94 A-2 (R-3018) — a REFUSED shot never flew: nothing to hear, see or fear
                    if (!repo.IsAlive(shot.Shooter) || !repo.HasComponent<AcousticEmitter>(shot.Shooter)
                        || !repo.HasComponent<SimTransform>(shot.Shooter)) continue;
                    // ⭐ CE-2188 (BS-1-DESIGN §5.4b F5) — a flare / chaff release is no gunshot: no report
                    if (Fdp.Toolkit.Combat.Munitions.IsExpendable(repo, shot.AmmoGuid)) continue;
                    // ⭐ CE-3248 (TC-6) — a stone or a grenade THROWN is no gunshot either: no report
                    if (Fdp.Toolkit.Combat.PersonHands.Threw(repo, in shot)) continue;
                    // ⭐ CE-4649 (bows BW-9, R-3100) — an arrow or a bolt is SILENT to the AI: no report, in its ring or its linger timers
                    if (Fdp.Toolkit.Combat.Munitions.IsSilent(repo, shot.AmmoGuid)) continue;
                    ref var a = ref repo.GetComponentRW<AcousticEmitter>(shot.Shooter);
                    var p = repo.GetComponentRO<SimTransform>(shot.Shooter).Position;
                    a.ShotTimeLeft = SoundLingerSeconds;
                    a.ShotX = p.X; a.ShotY = p.Y; a.ShotZ = p.Z;
                    // ⭐ CE-4635 (ui NOTE flamethrower sound) — a fuel shot is part of one ROAR: heard once a second while the burst lasts
                    if (Fdp.Toolkit.Combat.CombatTkb.MountOf(repo, shot.Shooter, shot.WeaponIndex) is { } streamMount && Fdp.Toolkit.Tkb.Domain.WeaponCategories.IsStream(streamMount.Category))   // ⭐ CE-3901 — a hose's hiss is one sound too
                    {
                        if (a.RoarTimeLeft > 0f) continue;
                        a.RoarTimeLeft = FlameRoarSeconds;
                    }
                    if (a.FiringAudibleRange > 0f)
                        ring.Append(Emission(repo, shot.Shooter, SoundKind.Shot, a.FiringClass, p, a.FiringAudibleRange, ring.Now, TypeOf(repo, shot.Shooter), a.Family));
                }

            if (repo.Bus.IsRegistered<DetonationNotification>())
                foreach (ref readonly var det in view.ReadEvents<DetonationNotification>())
                {
                    if (det.IsInnerPart) continue;   // ⭐ CE-3802
                    var burstAt = new System.Numerics.Vector3(det.HitX, det.HitY, det.HitZ);
                    bool stamped = repo.IsAlive(det.Shooter) && repo.HasComponent<AcousticEmitter>(det.Shooter)
                                && repo.GetComponentRO<AcousticEmitter>(det.Shooter).DetonationAudibleRange > 0f;
                    // ⭐ CE-2628 (Living City SD-2/SD-3) — a munition that bursts with no launcher's report (a CHARGE: its "shooter" is whoever
                    //   set it off or carries it, a man with no burst) states its own carry in its type's signature (Q95 A: a burst's
                    //   signature is its munition). 🔴 Before: every charge burst was silent — no civilian, no soldier heard a bomb.
                    if (!stamped)
                    {
                        float own = MunitionBurstCarry(repo, det.Ammo);
                        if (own > 0f)
                            ring.Append(repo.IsAlive(det.Shooter)
                                ? Emission(repo, det.Shooter, SoundKind.Detonation, (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Explosion, burstAt, own, ring.Now, det.Ammo, 0)
                                : new SoundEmission { Kind = (byte)SoundKind.Detonation, Class = (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Explosion,
                                                      At = burstAt, Carry = own, Time = (SimInstant)ring.Now, Signature = det.Ammo });
                    }
                    if (!repo.IsAlive(det.Shooter) || !repo.HasComponent<AcousticEmitter>(det.Shooter)) continue;
                    ref var a = ref repo.GetComponentRW<AcousticEmitter>(det.Shooter);
                    a.DetonationTimeLeft = SoundLingerSeconds;
                    a.DetonationX = det.HitX; a.DetonationY = det.HitY; a.DetonationZ = det.HitZ;
                    if (a.DetonationAudibleRange > 0f && !NoBlast(repo, det.Ammo))
                        ring.Append(Emission(repo, det.Shooter, SoundKind.Detonation, a.DetonationClass, new System.Numerics.Vector3(det.HitX, det.HitY, det.HitZ),
                                             a.DetonationAudibleRange, ring.Now, det.Ammo, a.Family));   // a burst's signature is its munition (Q95 A)
                }

            HearDoors(repo, ring);
            HearBreaks(repo, ring);   // ⭐ CE-4600 (B-3b, V-17) — a vehicle breaking a barrier is heard
            HearCrashes(repo, ring);  // ⭐ CE-13364 — two hulls running into each other are heard
            HearGlass(repo, ring);    // ⭐ CE-5033 (glass windows D-8) — a pane shattering is heard

            // ⭐ CE-3315/CE-3316 — the world's count of this timeline's sounds and the newest of them, kept beside the ring (a checkpoint
            //   carries them; the ring it cannot)
            long count = ring.Places;
            if (!repo.HasSingleton<SoundTimeline>() || repo.GetSingleton<SoundTimeline>().Places != count)
            {
                var timeline = new SoundTimeline { At = (SimInstant)now };
                timeline.TailCount = ring.TailBefore(double.PositiveInfinity, timeline.TailSpan(), out timeline.Places);
                repo.SetSingletonUnmanaged(timeline);
            }
        }

        // ⭐ AQ104 E ③ (Sensing §8.8) — a door whose replicated state changed since this node last heard it made a sound at its doorway:
        //   a short Movement sound (a man's doing — class Footsteps, High band), carried by DoorSounds.Carry, of the side of the man who
        //   stands at it. The first sight of a door only records its state (a load, a late join: no bang).
        [Fdp.Core.FrameScratch("scratch — cleared at the top of each door pass and filled from this frame's world (AQ104 E ③)")]
        private readonly System.Collections.Generic.List<(Entity Door, Fdp.Toolkit.Terrain.TerrainDoorState State)> _doorsSeen = new();   // this frame's scratch

        private void HearDoors(EntityRepository repo, SoundEmissionRing ring)
        {
            if (!repo.IsComponentTypeRegistered<DoorHeard>() || !repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.DoorState>()
                || !repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()
                || repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is not { Doors.Count: > 0 } world) return;
            _doorsSeen.Clear();
            foreach (var d in repo.Query().With<Fdp.Toolkit.Terrain.DoorState>().WithManaged<Fdp.Toolkit.Terrain.TerrainObjectKey>().Build())
            {
                var state = repo.GetComponentRO<Fdp.Toolkit.Terrain.DoorState>(d).State;
                if (repo.HasComponent<DoorHeard>(d) && repo.GetComponentRO<DoorHeard>(d).Last == state) continue;
                _doorsSeen.Add((d, state));
            }
            foreach (var (d, state) in _doorsSeen)
            {
                if (!repo.HasComponent<DoorHeard>(d)) { repo.AddComponent(d, new DoorHeard { Last = state }); continue; }
                ref var heard = ref repo.GetComponentRW<DoorHeard>(d);
                float carry = DoorSounds.Carry(heard.Last, state);
                heard.Last = state;
                int index = world.DoorIndexOf(repo.GetManagedComponentRO<Fdp.Toolkit.Terrain.TerrainObjectKey>(d).Key);
                if (carry <= 0f || index < 0) continue;
                var door = world.Doors[index];
                var at = new System.Numerics.Vector3(door.Center, door.SillZ);
                var actor = ActorAt(repo, at);
                var e = Emission(repo, actor.IsNull ? d : actor, SoundKind.Movement, (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Footsteps, at, carry, ring.Now, 0L, 0);
                if (actor.IsNull) e.Force = 0;
                ring.Append(e);
            }
        }

        /// <summary>⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §7) — how far a crash of two hulls is heard (m).</summary>
        public const float CrashAudibleMetres = 200f;

        /// <summary>⭐ <c>CE-13364</c> — a hull-to-hull contact (<see cref="Fdp.Toolkit.Combat.HitEffect.Collision"/>) is one sound: each hull is hit once, the one of the lower
        /// index speaks for both. The people aboard are hit by the same effect and make none.</summary>
        private static void HearCrashes(EntityRepository repo, SoundEmissionRing ring)
        {
            if (!repo.Bus.IsRegistered<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>()) return;
            foreach (ref readonly var hit in repo.ReadEvents<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>())
            {
                if (hit.Effect != Fdp.Toolkit.Combat.HitEffect.Collision || hit.IsRemote || !repo.IsAlive(hit.HitEntity) || !repo.HasComponent<SimTransform>(hit.HitEntity)) continue;
                if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(hit.HitEntity)) continue;
                if (repo.IsAlive(hit.Source) && hit.Source.Index < hit.HitEntity.Index) continue;
                var p = repo.GetComponentRO<SimTransform>(hit.HitEntity).Position;
                ring.Append(Emission(repo, hit.HitEntity, SoundKind.Movement, (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Crash, new System.Numerics.Vector3(p.X, p.Y, p.Z),
                                     CrashAudibleMetres, ring.Now, TypeOf(repo, hit.HitEntity), 0));
            }
        }

        /// <summary>⭐ CE-4600 (B-3b; 📄 docs/DESIGN_Vehicle_Breaching.md §7.2 V-17) — how far a vehicle breaking a barrier is heard (m): a crash, louder than its engine.</summary>
        public const float BreakAudibleMetres = 300f;

        /// <summary>
        /// ⭐ CE-4600 (B-3b, V-17) — a barrier BROKEN or BUMPED open by a vehicle (<see cref="Fdp.Toolkit.Terrain.ContactBreachEvent"/>, Broke / Bumped) is a sound at the contact point,
        /// heard by AI ears like any other: a Movement sound of the hull's engine class (tracked / wheeled), carried <see cref="BreakAudibleMetres"/>. A push in progress or a "too strong"
        /// cue makes none (the engine's own sound covers them).
        /// </summary>
        private static void HearBreaks(EntityRepository repo, SoundEmissionRing ring)
        {
            if (!repo.Bus.IsRegistered<Fdp.Toolkit.Terrain.ContactBreachEvent>()) return;
            foreach (ref readonly var b in repo.ReadEvents<Fdp.Toolkit.Terrain.ContactBreachEvent>())
            {
                if (b.IsRemote) continue;   // ⭐ CE-5001 — heard where it was decided; a copy off the wire is for the HUD, not the ears (once, not twice)
                if (b.Kind != (byte)Fdp.Toolkit.Terrain.ContactBreachKind.Broke && b.Kind != (byte)Fdp.Toolkit.Terrain.ContactBreachKind.Bumped) continue;
                if (!repo.IsAlive(b.Vehicle)) continue;
                byte cls = Fdp.Toolkit.Motion.Locomotions.HasTracks(repo, b.Vehicle)   // ⭐ CE-3856 (VW-11a) — the running gear
                    ? (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.TrackedEngine : (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.WheeledEngine;
                ring.Append(Emission(repo, b.Vehicle, SoundKind.Movement, cls, new System.Numerics.Vector3(b.X, b.Y, b.Z), BreakAudibleMetres, ring.Now, TypeOf(repo, b.Vehicle), 0));
            }
        }

        /// <summary>⭐ CE-5033 (glass windows D-8) — how far a pane shattering is heard (m): a crash of glass.</summary>
        public const float GlassAudibleMetres = 150f;

        /// <summary>⭐ CE-5033 (D-8) — a pane SHATTERED (<see cref="Fdp.Toolkit.Terrain.WindowBrokenEvent"/>, on the deciding node) is a sound at the window, heard by AI ears like any
        /// other: a Movement sound of no known source class, carried <see cref="GlassAudibleMetres"/>.</summary>
        private static void HearGlass(EntityRepository repo, SoundEmissionRing ring)
        {
            if (!repo.Bus.IsRegistered<Fdp.Toolkit.Terrain.WindowBrokenEvent>()) return;
            foreach (ref readonly var g in repo.ReadEvents<Fdp.Toolkit.Terrain.WindowBrokenEvent>())
            {
                var at = new System.Numerics.Vector3(g.X, g.Y, g.Z);
                const byte cls = (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Unknown;
                ring.Append(repo.IsAlive(g.Source)
                    ? Emission(repo, g.Source, SoundKind.Movement, cls, at, GlassAudibleMetres, ring.Now, 0L, 0)
                    : new SoundEmission { Kind = (byte)SoundKind.Movement, Class = cls, At = at, Carry = GlassAudibleMetres, Time = (SimInstant)ring.Now });   // no known source: no force
            }
        }

        // the man nearest the doorway within reach, on its storey; Entity.Null when nobody is
        private static Entity ActorAt(EntityRepository repo, System.Numerics.Vector3 at)
        {
            if (!repo.IsComponentTypeRegistered<EntityInfo>()) return Entity.Null;
            Entity best = Entity.Null;
            float bestD = DoorSounds.ActorSearchMetres;
            foreach (var m in repo.Query().With<EntityInfo>().With<SimTransform>().Build())
            {
                var p = repo.GetComponentRO<SimTransform>(m).Position;
                if (MathF.Abs(p.Z - at.Z) > Fdp.Toolkit.Terrain.DoorRules.ReachHeightMetres) continue;
                float dist = System.Numerics.Vector2.Distance(new System.Numerics.Vector2(p.X, p.Y), new System.Numerics.Vector2(at.X, at.Y));
                if (dist <= bestD) { bestD = dist; best = m; }
            }
            return best;
        }

        // ⭐ CE-3282 — one ring entry: the source (anonymous to the listener — only the error's seed and the own-force test read it).
        private static SoundEmission Emission(EntityRepository repo, Entity source, SoundKind kind, byte cls, System.Numerics.Vector3 at, float carry,
                                              double time, long signature, byte family)
            => new()
            {
                Source = source.PackedValue,
                Force  = repo.IsComponentTypeRegistered<EntityInfo>() && repo.HasComponent<EntityInfo>(source) ? (byte)repo.GetComponentRO<EntityInfo>(source).ForceId : (byte)0,
                Kind   = (byte)kind, Class = cls, At = at, Carry = carry, Time = (SimInstant)time, Signature = signature, Family = family,
            };

        /// <summary>⭐ CE-2631 — a burst that is NO BLAST: a baton round, tear gas, smoke, water (its warhead's kind). The launcher's emitter states one
        /// burst for all its rounds (CE-3278), so without this a gas canister landing was heard as an Explosion — 📌 since the blast DROP (CE-13312) a
        /// rioter fell flat at it and never picked the canister up (ua-armed-gas-throwback). The pop is too small to be heard as anything.</summary>
        public static bool NoBlast(EntityRepository repo, long ammo)
            => Fdp.Toolkit.Tkb.Parameters.ParameterResolver.WarheadOnly(Fdp.Toolkit.Combat.Munitions.DbOf(repo), ammo)?.Kind
                is Fdp.Toolkit.Tkb.Domain.WarheadKind.Blunt or Fdp.Toolkit.Tkb.Domain.WarheadKind.Irritant
                or Fdp.Toolkit.Tkb.Domain.WarheadKind.Smoke or Fdp.Toolkit.Tkb.Domain.WarheadKind.Water;

        /// <summary>⭐ CE-2628 — how far a munition's OWN burst carries (its type's <c>SignaturesDto.Acoustic.DetonationAudibleRange</c>); 0 when it
        /// states none (every launched round: its launcher's emitter carries the burst, CE-3278).</summary>
        public static float MunitionBurstCarry(EntityRepository repo, long ammo)
            => ammo != 0 && Fdp.Toolkit.Combat.Munitions.DbOf(repo) is { } db && db.TryGetByType(ammo, out var t) && t != null
               && t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.SignaturesDto>()?.Acoustic is { DetonationAudibleRange: > 0f } ac
                ? ac.DetonationAudibleRange : 0f;

        // ⭐ Q95 A — a shot's signature is the weapon's TKB type (a crewed weapon's round names the weapon, WS-3)
        private static long TypeOf(EntityRepository repo, Entity e)
            => repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>() && repo.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(e)
                ? repo.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(e).TkbType : 0L;
    }
}
