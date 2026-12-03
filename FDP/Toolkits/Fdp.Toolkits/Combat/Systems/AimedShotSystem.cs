using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐⭐ B-3 (CE-4799; docs/designs/training/DESIGN_Marksmanship_Training.md §16) — the ONE writer of the per-shot <see cref="AimedShot"/> record: serial, in the combat module's PostSimulation right after
    /// <see cref="CombatTraceSystem"/>, from events that already exist. A <see cref="WeaponFireNotification"/> whose start line passes within <see cref="MissConeDegrees"/>° of a <see cref="ScoringTarget"/> face's centre opens a
    /// record (the man = the weapon's controller, his device = his rifle device; the trace takes the device's <see cref="AimHistory"/> ring); a <see cref="DetonationNotification"/> whose <c>Round</c> is that round places it
    /// on the face by <see cref="TargetScoring"/> (a strike on a face with no open record makes one); the record's trace fills for <see cref="TraceSeconds"/> more seconds and closes; no strike on a face by then ⇒ a MISS
    /// (the closest face, the start line's place on its plane). A round with no face near costs one event read and nothing else (an empty tick: no query, 0 B).
    /// <para>⚠ Does nothing while a replay is shown (the recording owns the world — <c>ReplayState.IsActive</c>, the gate every combat system takes; its records come from the recording). The origin of a history sample's line is
    /// the ROUND's own start (the man stands where he fired from): the device stores only its placed position (the parallel rule forbids its tick reading the carrier's eye).</para>
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class AimedShotSystem : IEcsModuleSystem
    {
        /// <summary>B3-2: a round whose start line passes within this angle of a face's centre was fired AT it.</summary>
        public const float MissConeDegrees = 3f;
        /// <summary>How long after the shot the trace keeps filling (sim s): 7 samples at 7 Hz take 1 s, plus a frame's slack each.</summary>
        public const double TraceSeconds = 1.5;

        private readonly List<Entity> _open = new();
        private readonly Func<EntityRepository, Entity, Entity>? _deviceOf;   // a rail's stand-in for the weapon → man → rifle device chain

        private readonly Func<EntityRepository, Entity, Entity>? _manOf;      // a rail's stand-in for weapon → controlling man

        public AimedShotSystem() { }
        internal AimedShotSystem(Func<EntityRepository, Entity, Entity> deviceOf, Func<EntityRepository, Entity, Entity>? manOf = null) { _deviceOf = deviceOf; _manOf = manOf; }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<AimedShot>() || !repo.IsComponentTypeRegistered<ScoringTarget>()) return;
            var fires = repo.Bus.IsRegistered<WeaponFireNotification>() ? repo.ReadEvents<WeaponFireNotification>() : default;
            var strikes = repo.Bus.IsRegistered<DetonationNotification>() ? repo.ReadEvents<DetonationNotification>() : default;
            if (fires.Length == 0 && strikes.Length == 0 && _open.Count == 0) return;   // nothing flies, nothing open: free
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;

            for (int i = 0; i < fires.Length; i++) OnFire(repo, in fires[i], now);
            for (int i = 0; i < strikes.Length; i++) OnStrike(repo, in strikes[i], now);
            Maintain(repo, now);
        }

        /// <summary>Closes every open record (the run's end): a pending one is a MISS.</summary>
        public void CloseAll(EntityRepository repo)
        {
            for (int i = _open.Count - 1; i >= 0; i--) Close(repo, _open[i]);
            _open.Clear();
        }

        // ── a round leaves: open a record when it is aimed within the cone of a face ─────────────────────────────────────────────────────────
        private void OnFire(EntityRepository repo, in WeaponFireNotification f, double now)
        {
            if (f.Round.IsNull || f.Quantity <= 0 || f.Refusal != FireRefusal.None || f.Velocity.LengthSquared() < 1e-6f) return;
            var dir = Vector3.Normalize(f.Velocity);
            var man = _manOf != null ? _manOf(repo, f.Shooter) : WeaponSystems.ControllerOf(repo, f.Shooter);
            if (!ClosestFace(repo, f.Origin, dir, SiteOf(repo, man), out var face, out var centre, out var normal, out var right, out var faceDto)) return;
            var device = _deviceOf != null ? _deviceOf(repo, f.Shooter) : man.IsNull ? Entity.Null : RifleDevices.Of(repo, man);
            var rec = new AimedShot { Round = f.Round, Shooter = f.Shooter, Man = man, Device = device, Target = face, FiredAt = f.FiredAt, Start = f.Origin, Open = 1, Zone = -1, ReactionTime = -1f };
            ExposureOf(repo, face, ref rec);
            // ⭐ P-6 (CE-4813, §21 P6-1) — his stance NOW: read at the shot, never at debrief time (the man has moved on by then)
            if (!man.IsNull && repo.IsComponentTypeRegistered<Hrot.MuscleCharacter.Animation.Components.StanceStatus>() && repo.IsAlive(man) && repo.HasComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(man))
                rec.Stance = (byte)repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(man).CurrentStance;
            if (!device.IsNull && repo.HasComponent<WeaponDeviceAim>(device)) rec.Steadiness = repo.GetComponentRO<WeaponDeviceAim>(device).ShotSteadiness;
            // the trace: the ring's last samples (oldest first) seen from the round's own start, then the round's start line itself
            if (!device.IsNull && repo.IsComponentTypeRegistered<AimHistory>() && repo.HasComponent<AimHistory>(device))
            {
                ref readonly var h = ref repo.GetComponentRO<AimHistory>(device);
                int n = Math.Min((int)h.Count, 7);
                for (int k = n - 1; k >= 0; k--) AddLine(ref rec, in centre, in normal, in right, faceDto, f.Origin, h.Back(k).Dir);
                rec.LastSampleT = n > 0 ? h.Back(0).T : (double)f.FiredAt;
            }
            rec.ShotIndex = rec.Points;   // the start line is the NEXT point: after the history samples taken above (7 at most)
            AddLine(ref rec, in centre, in normal, in right, faceDto, f.Origin, dir);
            TargetScoring.OnFace(centre, normal, right, f.Origin, dir, out float x, out float y);   // a miss is the start line's place on the plane
            rec.FaceX = AimedShot.Mm(x); rec.FaceY = AimedShot.Mm(y);
            var e = repo.CreateEntity();
            repo.AddComponent(e, rec);   // added WITH its value
            _open.Add(e);
        }

        /// <summary>⭐ B-4 (§17 B4-4) — the shot at a POP-UP that is up: its exposure and the reaction time = the shot's time − the exposure's <c>UpSince</c>.</summary>
        private static void ExposureOf(EntityRepository repo, Entity face, ref AimedShot rec)
        {
            if (face.IsNull || !repo.IsAlive(face) || !repo.IsComponentTypeRegistered<TargetMechanism>() || !repo.HasComponent<TargetMechanism>(face)) return;
            ref readonly var m = ref repo.GetComponentRO<TargetMechanism>(face);
            if (m.Kind != TargetMechanism.PopUp || m.Up == 0) return;
            rec.Exposure = m.Exposure;
            rec.ReactionTime = (float)((double)rec.FiredAt - m.UpSince);
        }

        /// <summary>⭐ CH-2 (CH2-4b) — the network id of the training SITE the shooter's man was checked in at (<c>TraineeOf.Site</c>); 0 = no <c>TraineeOf</c> / no site ⇒ every face is searched.</summary>
        private static int SiteOf(EntityRepository repo, Entity man)
        {
            if (man.IsNull || !repo.IsComponentTypeRegistered<Hrot.Common.TraineeOf>() || !repo.IsComponentTypeRegistered<EpisodeTag>() || !repo.IsAlive(man) || !repo.HasComponent<Hrot.Common.TraineeOf>(man)) return 0;
            return repo.GetComponentRO<Hrot.Common.TraineeOf>(man).Site.NetworkId;
        }

        /// <summary>The face (a <see cref="ScoringTarget"/>) whose centre the line from <paramref name="origin"/> along <paramref name="dir"/> passes closest to (angle), within <see cref="MissConeDegrees"/>° and in front of it.</summary>
        private static bool ClosestFace(EntityRepository repo, Vector3 origin, Vector3 dir, int site, out Entity face, out Vector3 centre, out Vector3 normal, out Vector3 right, out ScoringFaceDto faceDto)
        {
            face = Entity.Null; centre = normal = right = default; faceDto = null!;
            float best = MathF.Cos(MissConeDegrees * MathF.PI / 180f);
            var q = repo.Query().With<ScoringTarget>().With<SimTransform>().Build();
            foreach (var t in q)
            {
                if (site != 0 && !(repo.HasComponent<EpisodeTag>(t) && repo.GetComponentRO<EpisodeTag>(t).SiteNetworkId == site)) continue;   // ⭐ CH-2 (CH2-4b) — a trainee's rounds see only the faces of his own site
                if (Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(repo, t)) continue;   // ⭐ B-4 — a LOWERED pop-up is no face to fire at (the round passes through)
                if (!TargetScoring.PlaneOf(repo, t, out var c, out var n, out var r, out var fd)) continue;
                var to = c - origin;
                float len = to.Length();
                if (len < 1e-3f || Vector3.Dot(dir, n) >= 0f) continue;   // behind the face, or fired from its back
                float cos = Vector3.Dot(dir, to / len);
                if (cos < best) continue;
                best = cos; face = t; centre = c; normal = n; right = r; faceDto = fd;
            }
            return !face.IsNull;
        }

        private static void AddLine(ref AimedShot rec, in Vector3 centre, in Vector3 normal, in Vector3 right, ScoringFaceDto face, Vector3 origin, Vector3 dir)
        {
            TargetScoring.OnFace(centre, normal, right, origin, dir, out float x, out float y);
            rec.AddPoint(x, y, MathF.Abs(x) > face.Width * 0.5f || MathF.Abs(y) > face.Height * 0.5f);
        }

        // ── a round strikes ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────
        private void OnStrike(EntityRepository repo, in DetonationNotification d, double now)
        {
            if (d.Round.IsNull) return;
            Entity rec = Entity.Null;
            for (int i = 0; i < _open.Count; i++)
                if (repo.IsAlive(_open[i]) && repo.GetComponentRO<AimedShot>(_open[i]).Round == d.Round && repo.GetComponentRO<AimedShot>(_open[i]).Outcome == AimedShotOutcome.Pending) { rec = _open[i]; break; }
            bool onFace = !d.Target.IsNull && repo.IsAlive(d.Target) && repo.HasComponent<ScoringTarget>(d.Target);
            if (rec.IsNull)
            {
                if (!onFace) return;   // not fired at a face and not striking one: no record
                var born = new AimedShot { Round = d.Round, Shooter = d.Shooter, Man = Entity.Null, Device = Entity.Null, FiredAt = (SimInstant)now, Open = 1, Zone = -1, ReactionTime = -1f };
                ExposureOf(repo, d.Target, ref born);
                rec = repo.CreateEntity();
                repo.AddComponent(rec, born);
                _open.Add(rec);
            }
            if (!onFace) return;   // it struck something else: stays pending ⇒ a miss at close
            var hit = new Vector3(d.HitX, d.HitY, d.HitZ);
            var r = TargetScoring.ScoreAt(repo, d.Target, hit, new Vector3(d.TravelX, d.TravelY, d.TravelZ), TargetScoring.BulletRadiusM(repo, d.Ammo));
            ref var s = ref repo.GetComponentRW<AimedShot>(rec);
            s.Outcome = AimedShotOutcome.Hit; s.Target = d.Target;
            s.FaceX = AimedShot.Mm(r.X); s.FaceY = AimedShot.Mm(r.Y);
            s.Zone = (short)(r.OnFace ? r.Zone : -2); s.Score = (short)(r.OnFace ? r.Score : 0);   // Zone: ≥ 0 a zone · −1 on the face in none · −2 off the face
        }

        // ── the open records: append the device's new samples, close at 15 points or after TraceSeconds ──────────────────────────────────────
        private void Maintain(EntityRepository repo, double now)
        {
            for (int i = _open.Count - 1; i >= 0; i--)
            {
                var e = _open[i];
                if (!repo.IsAlive(e) || !repo.HasComponent<AimedShot>(e)) { _open.RemoveAt(i); continue; }
                ref var s = ref repo.GetComponentRW<AimedShot>(e);
                double age = now - (double)s.FiredAt;
                if (!s.Device.IsNull && repo.IsAlive(s.Device) && repo.HasComponent<AimHistory>(s.Device) && s.Points < AimedShot.TraceCapacity && TargetScoring.PlaneOf(repo, s.Target, out var c, out var n, out var rt, out var face))
                {
                    ref readonly var h = ref repo.GetComponentRO<AimHistory>(s.Device);
                    for (int k = Math.Min((int)h.Count, 8) - 1; k >= 0 && s.Points < AimedShot.TraceCapacity; k--)
                    {
                        var smp = h.Back(k);
                        if (smp.T <= s.LastSampleT) continue;   // only samples newer than the last one taken (at the shot: the ring's newest)
                        AddLine(ref s, in c, in n, in rt, face, s.Start, smp.Dir);
                        s.LastSampleT = smp.T;
                    }
                }
                if (s.Points >= AimedShot.TraceCapacity || age >= TraceSeconds) { Close(repo, e); _open.RemoveAt(i); }
            }
        }

        private static void Close(EntityRepository repo, Entity e)
        {
            if (!repo.IsAlive(e) || !repo.HasComponent<AimedShot>(e)) return;
            ref var s = ref repo.GetComponentRW<AimedShot>(e);
            s.Open = 0;
            if (s.Outcome == AimedShotOutcome.Pending) s.Outcome = AimedShotOutcome.Miss;
        }
    }
}
