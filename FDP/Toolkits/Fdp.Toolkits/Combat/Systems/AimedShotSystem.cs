using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Physics.BodyParts;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐⭐ B-3 (CE-4799; docs/designs/training/DESIGN_Marksmanship_Training.md §16) — the ONE writer of the per-shot <see cref="AimedShot"/> record: serial (⭐ CE-3533: in the BRAIN's Simulation — was the combat module's PostSimulation), from events that already exist. A <see cref="WeaponFireNotification"/> whose start line passes within <see cref="MissConeDegrees"/>° of a <see cref="ScoringTarget"/> face's centre opens a
    /// record (the man = the weapon's controller, his device = his rifle device; the trace takes the device's <see cref="AimHistory"/> ring); a <see cref="DetonationNotification"/> whose <c>Round</c> is that round places it
    /// on the face by <see cref="TargetScoring"/> (a strike on a face with no open record makes one); the record's trace fills for <see cref="TraceSeconds"/> more seconds and closes; no strike on a face by then ⇒ a MISS
    /// (the closest face, the start line's place on its plane). A round with no face near costs one event read and nothing else (an empty tick: no query, 0 B).
    /// <para>⚠ Does nothing while a replay is shown (the recording owns the world — <c>ReplayState.IsActive</c>, the gate every combat system takes; its records come from the recording). The origin of a history sample's line is
    /// the ROUND's own start (the man stands where he fired from): the device stores only its placed position (the parallel rule forbids its tick reading the carrier's eye).</para>
    /// </summary>
    /// <para>⭐⭐ CE-3533 (§26 D-1 / D-2 / D-3) — it runs on the BRAIN (<c>CgfLogicPack</c>, Simulation): the device's steadiness and aim trace are there. A remote fire or strike has no copy of the
    /// round (a small-arms round has no network id), so a record and a strike are joined by the SHOT — (shooter, <c>RequestId</c>, <c>BurstIndex</c>) — and by <c>Round</c> only where the round is local;
    /// a strike that arrives before its fire is adopted by the fire. With the gate on, only shots whose man this node owns are recorded.</para>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class AimedShotSystem : IEcsModuleSystem
    {
        /// <summary>B3-2: a round whose start line passes within this angle of a face's centre was fired AT it.</summary>
        public const float MissConeDegrees = 3f;
        /// <summary>How long after the shot the trace keeps filling (sim s): 7 samples at 7 Hz take 1 s, plus a frame's slack each.</summary>
        public const double TraceSeconds = 1.5;

        private readonly List<Entity> _open = new();
        private int _epoch;   // ⭐ CE-16015
        private readonly List<Entity> _figures = new();                 // ⭐ E-1 — the one buffer Engagement.Figures fills (grown, never shrunk: a steady frame allocates nothing)
        private readonly List<int> _claimed = new();                    // ⭐ E-1 (EF-3) — the marks a strike took this tick (man index << 16 | seq): two rounds on one man in one tick never share one
        private readonly Func<EntityRepository, Entity, Entity>? _deviceOf;   // a rail's stand-in for the weapon → man → rifle device chain

        private readonly Func<EntityRepository, Entity, Entity>? _manOf;      // a rail's stand-in for weapon → controlling man
        private readonly Func<EntityRepository, Entity, Entity>? _consoleOf;  // ⭐ FC-2 — a rail's stand-in for weapon → the fire-control device commanding it (the real chain is ControlledBy, resolved by the device tick)

        private readonly bool _gateOnAuthority;
        private readonly bool _humanOnly;   // ⭐ CE-3425 (§16 B3-7) — a shot is recorded only when a HUMAN fires it (his man held by a station: PossessedBy)

        /// <param name="gateOnAuthority">⭐ CE-3533 (§26 D-3) — the brain pack's one execution gate: when set, a shot is recorded only on the node owning its man.</param>
        public AimedShotSystem(bool gateOnAuthority = false) { _gateOnAuthority = gateOnAuthority; _humanOnly = true; }
        /// <param name="humanOnly">⭐ CE-3425 — the production gate (B3-7); the rails' stand-ins for the weapon → man chain default it off, a rail of the gate turns it on.</param>
        internal AimedShotSystem(Func<EntityRepository, Entity, Entity> deviceOf, Func<EntityRepository, Entity, Entity>? manOf = null, Func<EntityRepository, Entity, Entity>? consoleOf = null, bool humanOnly = false) { _deviceOf = deviceOf; _manOf = manOf; _consoleOf = consoleOf; _humanOnly = humanOnly; }

        /// <summary>
        /// ⭐⭐ CE-3425 (§16 B3-7; 🔒 user `2026-12-27`: <i>"AimedShot is only useful for marksmanship training when a human trainee is shooting … not at all for game AI entities"</i>) — the man a round
        /// was fired by is a HUMAN's: a station holds him (<see cref="Fdp.Toolkit.Behavior.Possession.PossessedBy"/>, any mode — a held body or an operated console). ⛔ An AI man's round makes no record and searches no face
        /// or figure: measured at 1 000 men, the battle's rounds made 7 758 records in 86 s (each replicated to every node) and cost the CGF 77 ms a frame.
        /// </summary>
        private bool Recorded(EntityRepository repo, Entity man)
            => !_humanOnly || (!man.IsNull && repo.IsAlive(man) && Fdp.Toolkit.Behavior.Possession.PossessionSystem.HolderOf(repo, man) != null);

        /// <summary>The man who controls <paramref name="weapon"/>'s round: its controller, or — ⭐ FC-2 — the OPERATOR of the fire-control console commanding it.</summary>
        private Entity ManOf(EntityRepository repo, Entity weapon, out Entity console)
        {
            var man = _manOf != null ? _manOf(repo, weapon) : WeaponSystems.ControllerOf(repo, weapon);
            console = _consoleOf != null ? _consoleOf(repo, weapon) : _deviceOf != null ? Entity.Null : FireControls.Of(repo, weapon);
            if (!console.IsNull && DeviceOperators.OperatorOf(repo, console) is { IsNull: false } operatorOf) man = operatorOf;
            return man;
        }

        /// <summary>⭐ CE-3533 — the record and the strike are the same SHOT: the same round where it is local, else the same shooter, request and burst index (a request id 0 is no identity).</summary>
        private static bool SameShot(in AimedShot r, Entity round, Entity shooter, uint requestId, byte burstIndex)
            => !round.IsNull ? r.Round == round
               : requestId != 0 && r.RequestId == requestId && r.BurstIndex == burstIndex && r.Shooter == shooter;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<AimedShot>() || !repo.IsComponentTypeRegistered<ScoringTarget>()) return;
            // ⭐ CE-16015 — a replaced world (a load, an in-place restore): the open records are the WORLD's, not last run's list — rebuilt from it
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(view, ref _epoch))
            {
                _open.Clear();
                foreach (var e in repo.Query().With<AimedShot>().Build())
                    if (repo.GetComponentRO<AimedShot>(e).Open != 0) _open.Add(e);
            }
            var fires = repo.Bus.IsRegistered<WeaponFireNotification>() ? repo.ReadEvents<WeaponFireNotification>() : default;
            var strikes = repo.Bus.IsRegistered<DetonationNotification>() ? repo.ReadEvents<DetonationNotification>() : default;
            if (fires.Length == 0 && strikes.Length == 0 && _open.Count == 0) return;   // nothing flies, nothing open: free
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;
            _claimed.Clear();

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
            if ((f.Round.IsNull && f.RequestId == 0) || f.Quantity <= 0 || f.Refusal != FireRefusal.None || f.Velocity.LengthSquared() < 1e-6f) return;   // ⭐ CE-3533 — a remote round is known by its shot
            // ⭐ FC-2 (CE-4824) — a round fired through a FIRE-CONTROL DEVICE (a console commanding the weapon: FireControls.Of) names that device and its OPERATOR (DeviceOperators: the man in the seat that operates it): no new record, the same AimedShot
            var man = ManOf(repo, f.Shooter, out var console);
            if (!Recorded(repo, man)) return;   // ⭐ CE-3425 (B3-7) — an AI man's round: nothing more
            var dir = Vector3.Normalize(f.Velocity);
            if (_gateOnAuthority && !man.IsNull && !Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.HasAuthority(repo, man)) return;   // ⭐ D-3 — the brain owning the man records his shots
            int site = SiteOf(repo, man);
            bool late = f.Round.IsNull;   // ⭐ CE-3533 (§26 D-8) — a REMOTE fire: it may reach this node after the fall its own round caused ⇒ the faces are judged as they were AT the fire
            bool faceFound = ClosestFace(repo, f.Origin, dir, site, late ? (double)f.FiredAt : double.NaN, out var face, out var centre, out var normal, out var right, out var faceDto, out float faceCos);
            // ⭐ E-1 (EF-1) — ONE system, two target kinds: the FIGURE the line passes closest to competes with the face; the smaller angle wins (a tie: the face)
            bool figureFound = ClosestFigure(repo, f.Origin, dir, site, man, out var figure, out var fCentre, out var fNormal, out var fRight, out float figureCos);
            bool asFigure = figureFound && (!faceFound || figureCos > faceCos);
            if (!faceFound && !figureFound) return;
            if (asFigure) { face = figure; centre = fCentre; normal = fNormal; right = fRight; faceDto = null!; }
            float planeW, planeH;
            if (asFigure) FigurePlane.Extent(repo, face, normal, out planeW, out planeH);   // ⭐ FC-3 — a person's torso plane, a vehicle's hull side
            else { planeW = faceDto.Width; planeH = faceDto.Height; }
            var device = !console.IsNull ? console : _deviceOf != null ? _deviceOf(repo, f.Shooter) : man.IsNull ? Entity.Null : RifleDevices.Of(repo, man);
            var rec = new AimedShot { Round = f.Round, Shooter = f.Shooter, Man = man, Device = device, Target = face, FiredAt = f.FiredAt, Start = f.Origin, Open = 1, Zone = -1, ReactionTime = -1f, HitPart = AimedShot.NoPart,
                                      RequestId = f.RequestId, BurstIndex = f.BurstIndex };
            if (asFigure) rec.Range = Vector3.Distance(f.Origin, centre);   // ⭐ E-1 (EF-4) — Start → his torso centre at the shot
            else ExposureOf(repo, face, late, ref rec);
            // ⭐ P-6 (CE-4813, §21 P6-1) — his stance NOW: read at the shot, never at debrief time (the man has moved on by then)
            if (!man.IsNull && repo.IsComponentTypeRegistered<Hrot.MuscleCharacter.Animation.Components.StanceStatus>() && repo.IsAlive(man) && repo.HasComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(man))
                rec.Stance = (byte)repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(man).CurrentStance;
            if (!device.IsNull && repo.HasComponent<WeaponDeviceAim>(device)) rec.Steadiness = repo.GetComponentRO<WeaponDeviceAim>(device).ShotSteadiness;
            // the trace: the ring's last samples (oldest first) seen from the round's own start, then the round's start line itself
            if (!device.IsNull && repo.IsComponentTypeRegistered<AimHistory>() && repo.HasComponent<AimHistory>(device))
            {
                ref readonly var h = ref repo.GetComponentRO<AimHistory>(device);
                int n = Math.Min((int)h.Count, 7);
                for (int k = n - 1; k >= 0; k--) AddLine(ref rec, in centre, in normal, in right, planeW, planeH, f.Origin, h.Back(k).Dir);
                rec.LastSampleT = n > 0 ? h.Back(0).T : (double)f.FiredAt;
            }
            rec.ShotIndex = rec.Points;   // the start line is the NEXT point: after the history samples taken above (7 at most)
            AddLine(ref rec, in centre, in normal, in right, planeW, planeH, f.Origin, dir);
            TargetScoring.OnFace(centre, normal, right, f.Origin, dir, out float x, out float y);   // a miss is the start line's place on the plane
            rec.FaceX = AimedShot.Mm(x); rec.FaceY = AimedShot.Mm(y);
            AdoptEarlyStrike(repo, ref rec);
            var e = repo.CreateEntity();
            repo.AddComponent(e, rec);   // added WITH its value
            _open.Add(e);
        }

        /// <summary>
        /// ⭐ CE-3533 — on a split the fire (81) and the strike (82) are two topics: the strike can arrive FIRST and start a record of its own (the "born at the strike" path). The fire then takes that
        /// record's result into the full record it builds (the aim trace, steadiness, stance are the fire's) and the early one is dropped — one record per shot.
        /// </summary>
        private void AdoptEarlyStrike(EntityRepository repo, ref AimedShot rec)
        {
            if (rec.RequestId == 0) return;
            for (int i = 0; i < _open.Count; i++)
            {
                var early = _open[i];
                if (!repo.IsAlive(early) || !repo.HasComponent<AimedShot>(early)) continue;
                ref readonly var o = ref repo.GetComponentRO<AimedShot>(early);
                if (!o.Round.IsNull || o.RequestId != rec.RequestId || o.BurstIndex != rec.BurstIndex || o.Shooter != rec.Shooter) continue;
                if (o.Outcome == AimedShotOutcome.Hit)
                {
                    rec.Outcome = o.Outcome; rec.Target = o.Target; rec.FaceX = o.FaceX; rec.FaceY = o.FaceY; rec.Zone = o.Zone; rec.Score = o.Score;
                    rec.HitPart = o.HitPart; rec.HitX = o.HitX; rec.HitY = o.HitY; rec.HitZ = o.HitZ; rec.HitFace = o.HitFace;
                }
                repo.DestroyEntity(early);
                _open.RemoveAt(i);
                return;
            }
        }

        /// <summary>⭐ B-4 (§17 B4-4) — the shot at a POP-UP that is up: its exposure and the reaction time = the shot's time − the exposure's <c>UpSince</c>.</summary>
        private static void ExposureOf(EntityRepository repo, Entity face, bool late, ref AimedShot rec)
        {
            if (face.IsNull || !repo.IsAlive(face) || !repo.IsComponentTypeRegistered<TargetMechanism>() || !repo.HasComponent<TargetMechanism>(face)) return;
            ref readonly var m = ref repo.GetComponentRO<TargetMechanism>(face);
            if (m.Kind != TargetMechanism.PopUp || (late ? !WasUpAt(in m, (double)rec.FiredAt) : m.Up == 0)) return;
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
        /// <summary>⭐ CE-3533 (§26 D-8) — a pop-up was UP at sim time <paramref name="t"/>: its current exposure had risen by then and had not yet gone down (<see cref="TargetMechanism.DownAt"/>).</summary>
        internal static bool WasUpAt(in TargetMechanism m, double t)
            => m.Exposure > 0 && m.UpSince <= t && (m.Up != 0 || m.DownAt > t);

        /// <param name="at">⭐ CE-3533 — NaN: judge the faces as they are NOW (a local fire, processed in its own frame); a time: as they were THEN (a remote fire that may arrive after its round's strike lowered the face).</param>
        private static bool ClosestFace(EntityRepository repo, Vector3 origin, Vector3 dir, int site, double at, out Entity face, out Vector3 centre, out Vector3 normal, out Vector3 right, out ScoringFaceDto faceDto, out float bestCos)
        {
            face = Entity.Null; centre = normal = right = default; faceDto = null!; bestCos = 0f;
            float best = MathF.Cos(MissConeDegrees * MathF.PI / 180f);
            var q = repo.Query().With<ScoringTarget>().With<SimTransform>().Build();
            foreach (var t in q)
            {
                if (site != 0 && !(repo.HasComponent<EpisodeTag>(t) && repo.GetComponentRO<EpisodeTag>(t).SiteNetworkId == site)) continue;   // ⭐ CH-2 (CH2-4b) — a trainee's rounds see only the faces of his own site
                if (Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(repo, t)
                    && !(!double.IsNaN(at) && repo.HasComponent<TargetMechanism>(t) && repo.GetComponentRO<TargetMechanism>(t) is { Kind: TargetMechanism.PopUp } lm && WasUpAt(in lm, at))) continue;   // ⭐ B-4 — a LOWERED pop-up is no face to fire at (the round passes through); ⭐ CE-3533 D-8 — unless it was up at a late fire
                if (!double.IsNaN(at) && repo.HasComponent<TargetMechanism>(t) && repo.GetComponentRO<TargetMechanism>(t) is { Kind: TargetMechanism.PopUp } um && !WasUpAt(in um, at)) continue;   // ⭐ D-8 — up now, but it rose after the fire
                if (!TargetScoring.PlaneOf(repo, t, out var c, out var n, out var r, out var fd)) continue;
                var to = c - origin;
                float len = to.Length();
                if (len < 1e-3f || Vector3.Dot(dir, n) >= 0f) continue;   // behind the face, or fired from its back
                float cos = Vector3.Dot(dir, to / len);
                if (cos < best) continue;
                best = cos; face = t; centre = c; normal = n; right = r; faceDto = fd;
            }
            bestCos = best;
            return !face.IsNull;
        }

        /// <summary>
        /// ⭐ E-1 (EF-1 / EF-2) — the FIGURE (a man of <see cref="Engagement.Figures"/> at <paramref name="site"/>, never the shooter) whose torso centre the line passes closest to (angle), within <see cref="MissConeDegrees"/>° and
        /// in front of the shooter; its plane is <see cref="FigurePlane"/>'s. ⚠ The angle is measured to the torso centre, so a near man's head or leg may sit outside the cone: such a strike still records (<see cref="OnStrike"/>).
        /// </summary>
        private bool ClosestFigure(EntityRepository repo, Vector3 origin, Vector3 dir, int site, Entity shooterMan, out Entity figure, out Vector3 centre, out Vector3 normal, out Vector3 right, out float bestCos)
        {
            figure = Entity.Null; centre = normal = right = default;
            bestCos = MathF.Cos(MissConeDegrees * MathF.PI / 180f);
            if (Engagement.Figures(repo, site, shooterMan, _figures) == 0) return false;
            for (int i = 0; i < _figures.Count; i++)
            {
                var m = _figures[i];
                if (!FigurePlane.Of(repo, m, origin, out var c, out var n, out var r)) continue;
                var to = c - origin;
                float len = to.Length();
                if (len < 1e-3f || Vector3.Dot(dir, n) >= 0f) continue;
                float cos = Vector3.Dot(dir, to / len);
                if (cos < bestCos) continue;
                bestCos = cos; figure = m; centre = c; normal = n; right = r;
            }
            return !figure.IsNull;
        }

        private static void AddLine(ref AimedShot rec, in Vector3 centre, in Vector3 normal, in Vector3 right, float width, float height, Vector3 origin, Vector3 dir)
        {
            TargetScoring.OnFace(centre, normal, right, origin, dir, out float x, out float y);
            rec.AddPoint(x, y, MathF.Abs(x) > width * 0.5f || MathF.Abs(y) > height * 0.5f);
        }

        // ── a round strikes ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────
        private void OnStrike(EntityRepository repo, in DetonationNotification d, double now)
        {
            if (d.Round.IsNull && d.RequestId == 0) return;   // ⭐ CE-3533 — a remote strike is known by its shot
            Entity rec = Entity.Null;
            for (int i = 0; i < _open.Count; i++)
                if (repo.IsAlive(_open[i]) && SameShot(in repo.GetComponentRO<AimedShot>(_open[i]), d.Round, d.Shooter, d.RequestId, d.BurstIndex) && repo.GetComponentRO<AimedShot>(_open[i]).Outcome == AimedShotOutcome.Pending) { rec = _open[i]; break; }
            if (rec.IsNull && !Recorded(repo, ManOf(repo, d.Shooter, out _))) return;   // ⭐ CE-3425 (B3-7) — no record is born for an AI man's strike
            bool onFace = !d.Target.IsNull && repo.IsAlive(d.Target) && repo.HasComponent<ScoringTarget>(d.Target);
            bool onMan = !onFace && Engagement.IsMan(repo, d.Target);   // ⭐ E-1 — a strike on a man
            if (onMan)
            {
                OnFigureStrike(repo, rec, in d, now);
                return;
            }
            if (rec.IsNull)
            {
                if (!onFace) return;   // not fired at a face and not striking one: no record
                var born = new AimedShot { Round = d.Round, Shooter = d.Shooter, Man = Entity.Null, Device = Entity.Null, FiredAt = (SimInstant)now, Open = 1, Zone = -1, ReactionTime = -1f, HitPart = AimedShot.NoPart, RequestId = d.RequestId, BurstIndex = d.BurstIndex };
                ExposureOf(repo, d.Target, false, ref born);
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

        /// <summary>
        /// ⭐ E-1 (EF-3 / EF-5) — a round strikes a MAN. A record already open for that round whose target is a figure (not a face) becomes his HIT; a strike with no record at all makes one (born at the strike, for a man of the
        /// shooter's own site). The zone is the CLASS of the part the round met (<see cref="DetonationNotification.BodyPart"/>: 0 head · 1 torso · 2 limb), its score <see cref="FigureScoring"/>'s, and <see cref="AimedShot.MarkSeq"/> the
        /// <c>HitMarks</c> entry that strike wrote (matched by part; two strikes on one man in one tick never share a mark). FaceX / FaceY stay 0: a figure has no face.
        /// </summary>
        private void OnFigureStrike(EntityRepository repo, Entity rec, in DetonationNotification d, double now)
        {
            if (!rec.IsNull && repo.HasComponent<ScoringTarget>(repo.GetComponentRO<AimedShot>(rec).Target) && repo.IsAlive(repo.GetComponentRO<AimedShot>(rec).Target)) return;   // aimed at a face, struck a man: the face's miss stands
            if (rec.IsNull)
            {
                var man = _manOf != null ? _manOf(repo, d.Shooter) : WeaponSystems.ControllerOf(repo, d.Shooter);
                if (!Engagement.OfSite(repo, d.Target, SiteOf(repo, man))) return;   // another lane's man: no record here
                Vector3 start = repo.IsAlive(d.Shooter) && repo.HasComponent<SimTransform>(d.Shooter) ? repo.GetComponentRO<SimTransform>(d.Shooter).Position : default;
                var born = new AimedShot { Round = d.Round, Shooter = d.Shooter, Man = man, Device = Entity.Null, Target = d.Target, FiredAt = (SimInstant)now, Start = start, Open = 1, Zone = -1, ReactionTime = -1f, HitPart = AimedShot.NoPart, RequestId = d.RequestId, BurstIndex = d.BurstIndex };
                if (FigurePlane.TorsoCentre(repo, d.Target, out var tc)) born.Range = Vector3.Distance(start, tc);
                rec = repo.CreateEntity();
                repo.AddComponent(rec, born);
                _open.Add(rec);
            }
            bool hasPart = d.HasBodyPart != 0 && !Engagement.IsVehicleFigure(repo, d.Target);   // ⭐ FC-3 — a vehicle's part is not a person's: it has no head / limb, so its hit is the torso zone (the centre of mass), whatever part the round met
            int zone = Engagement.ZoneOf(hasPart, d.BodyPart);
            var scoring = Engagement.ScoringOf(repo);
            ref var s = ref repo.GetComponentRW<AimedShot>(rec);
            CopyMark(repo, d.Target, hasPart, d.BodyPart, d.Face, ref s);   // ⭐ §24 EO-1 — the entry this strike wrote, copied onto the record (it must outlive the man)
            s.Outcome = AimedShotOutcome.Hit; s.Target = d.Target;
            s.FaceX = 0; s.FaceY = 0;
            s.Zone = (short)zone; s.Score = scoring.PointsOf(zone);
        }

        /// <summary>
        /// ⭐ §24 EO-1 — copies onto <paramref name="s"/> the <c>HitMarks</c> entry this strike wrote on <paramref name="man"/>: the newest entry that is <paramref name="part"/> and not yet taken by another record this tick, else the newest not yet taken
        /// (EF-3's same-tick pick, unchanged); nothing is copied when he has no mark (<see cref="AimedShot.NoPart"/> stays).
        /// </summary>
        private void CopyMark(EntityRepository repo, Entity man, bool hasPart, byte part, byte face, ref AimedShot s)
        {
            // ⭐ CE-3533 (§26 D-2) — on the brain the man's mark arrives (dtHitMarks) after the strike that wrote it (82): the strike's own part and face stand in (no point inside the box)
            if (hasPart) { s.HitPart = part; s.HitFace = face; }
            if (!repo.IsComponentTypeRegistered<HitMarks>() || !repo.HasComponent<HitMarks>(man)) return;
            ref readonly var m = ref repo.GetComponentRO<HitMarks>(man);
            int next = m.NextSeq;
            if (next == 0) return;
            int newest = -1, matched = -1;
            for (int k = 1; k <= System.Math.Min(next, HitMarks.Capacity); k++)
            {
                int seq = next - k;
                if (!m.TryGet(seq, out byte p, out _, out _, out _)) continue;
                int key = (man.Index << 16) | (seq & 0xFFFF);
                if (_claimed.Contains(key)) continue;
                if (newest < 0) newest = seq;
                if (hasPart && p == part) { matched = seq; break; }
            }
            int pick = matched >= 0 ? matched : hasPart ? -1 : newest >= 0 ? newest : next - 1;   // ⭐ CE-3533 — a strike that names its part takes only a mark of that part (never an older round's)
            if (pick < 0) return;
            _claimed.Add((man.Index << 16) | (pick & 0xFFFF));
            if (!m.TryGet(pick, out byte hp, out var local, out byte mf, out _)) return;
            s.HitPart = hp; s.HitX = HitMarks.Quantise(local.X); s.HitY = HitMarks.Quantise(local.Y); s.HitZ = HitMarks.Quantise(local.Z); s.HitFace = mf;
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
                if (s.Episode == EpisodeId.Empty && !s.Target.IsNull && repo.IsAlive(s.Target) && repo.IsComponentTypeRegistered<EpisodeTag>() && repo.HasComponent<EpisodeTag>(s.Target))
                    s.Episode = repo.GetComponentRO<EpisodeTag>(s.Target).EpisodeId;   // ⭐ §25 BR-7 — the run's id stays on the record (the target will be removed with the course)
                if (!s.Target.IsNull && repo.IsAlive(s.Target) && !repo.HasComponent<ScoringTarget>(s.Target) && FigurePlane.TorsoCentre(repo, s.Target, out var torsoNow))
                    s.PlaneOrigin = torsoNow;   // ⭐ §24 EO-2 — the figure plane's centre each tick the record is open: the last write is the closing tick's
                if (!s.Device.IsNull && repo.IsAlive(s.Device) && repo.HasComponent<AimHistory>(s.Device) && s.Points < AimedShot.TraceCapacity && PlaneFor(repo, in s, out var c, out var n, out var rt, out float pw, out float ph))
                {
                    if (!repo.HasComponent<ScoringTarget>(s.Target))   // ⭐ CE-4828 — a FIGURE: the plane's size in mm (the last write is the closing tick's)
                    {
                        s.PlaneW = (short)Math.Clamp(MathF.Round(pw * 1000f), 0f, short.MaxValue);
                        s.PlaneH = (short)Math.Clamp(MathF.Round(ph * 1000f), 0f, short.MaxValue);
                    }
                    ref readonly var h = ref repo.GetComponentRO<AimHistory>(s.Device);
                    for (int k = Math.Min((int)h.Count, 8) - 1; k >= 0 && s.Points < AimedShot.TraceCapacity; k--)
                    {
                        var smp = h.Back(k);
                        if (smp.T <= s.LastSampleT) continue;   // only samples newer than the last one taken (at the shot: the ring's newest)
                        AddLine(ref s, in c, in n, in rt, pw, ph, s.Start, smp.Dir);
                        s.LastSampleT = smp.T;
                    }
                }
                if (s.Points >= AimedShot.TraceCapacity || age >= TraceSeconds) { Close(repo, e); _open.RemoveAt(i); }
            }
        }

        /// <summary>The plane the record's trace is projected onto NOW: its face's, or — for a figure — <see cref="FigurePlane"/>'s, re-computed (he moves). False when the target is gone.</summary>
        private static bool PlaneFor(EntityRepository repo, in AimedShot s, out Vector3 centre, out Vector3 normal, out Vector3 right, out float width, out float height)
        {
            if (!s.Target.IsNull && repo.IsAlive(s.Target) && repo.HasComponent<ScoringTarget>(s.Target))
            {
                width = height = 0f; centre = normal = right = default;
                if (!TargetScoring.PlaneOf(repo, s.Target, out centre, out normal, out right, out var face)) return false;
                width = face.Width; height = face.Height;
                return true;
            }
            width = FigurePlane.Width; height = FigurePlane.Height;
            if (!FigurePlane.Of(repo, s.Target, s.Start, out centre, out normal, out right)) return false;
            FigurePlane.Extent(repo, s.Target, normal, out width, out height);   // ⭐ FC-3
            return true;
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
