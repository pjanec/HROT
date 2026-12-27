using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkits.Tests.Combat
{
    /// <summary>
    /// ⭐ B-3 (CE-4799; docs/designs/training/DESIGN_Marksmanship_Training.md §16) — the per-shot record: <see cref="AimedShotSystem"/> opens an <see cref="AimedShot"/> for a round fired within 3° of a scoring face, places a strike on the
    /// face by <see cref="TargetScoring"/>, fills the trace from the device's <see cref="AimHistory"/>, closes it (a pending one is a MISS) and does nothing while a replay is shown; <see cref="AimHistory"/> samples 7 a second of sim time.
    /// </summary>
    public sealed class AimedShotSystemTests : IDisposable
    {
        private const long FaceType = 9800;
        private readonly EntityRepository _w = new();
        private readonly Entity _face, _weapon, _device;
        private readonly AimedShotSystem _sys;
        private double _now;

        public AimedShotSystemTests()
        {
            _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<TkbIdentity>(); _w.RegisterComponent<ScoringTarget>(); _w.RegisterComponent<AimedShot>(); _w.RegisterComponent<AimHistory>();
            _w.RegisterComponent<WeaponDeviceAim>(); _w.RegisterComponent<TargetMechanism>();
            _w.Bus.Register<WeaponFireNotification>(); _w.Bus.Register<DetonationNotification>();
            _w.SetSingleton(new GlobalTime { TotalTime = 0d, DeltaTime = 1f / 60f });
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("face", FaceType);
            t.AddDescriptor(new BodyGeometryDto { Length = 0.3f, Width = 1.2f, Height = 1.6f });
            t.AddDescriptor(new ScoringFaceDto
            {
                FaceCentreZ = 1.0f, Width = 1.0f, Height = 1.0f,
                Zones = { new ScoringZoneDto { Name = "ten", Shape = ZoneShape.Circle, SizeX = 0.1f, Score = 10 }, new ScoringZoneDto { Name = "five", Shape = ZoneShape.Circle, SizeX = 0.3f, Score = 5 } },
            });
            db.Register(t);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            _face = _w.CreateEntity();   // 25 m out along +x, turned to face a shooter at the origin (n = -x): its plane (front) at x = 25
            _w.AddComponent(_face, new SimTransform { Position = new Vector3(25.15f, 0f, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });
            _w.AddComponent(_face, new TkbIdentity { TkbType = (TkbTypeId)FaceType });
            _w.AddComponent(_face, new ScoringTarget());
            _weapon = _w.CreateEntity();
            _device = _w.CreateEntity();
            _w.AddComponent(_device, new AimHistory());
            _w.AddComponent(_device, new WeaponDeviceAim { ShotSteadiness = 0.4f });
            _sys = new AimedShotSystem((_, shooter) => shooter == _weapon ? _device : Entity.Null);
        }

        public void Dispose() => _w.Dispose();

        private void Step(double dt = 1d / 60d)
        {
            _now += dt;
            _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = (float)dt });
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, (float)dt);
        }

        /// <summary>⭐ <c>CE-16015</c> — after an in-place restore the open records are the world's: one the system's list never held is still closed at its time.
        /// 🔴 Red-proof: the rebuild dropped ⇒ it stays open for ever.</summary>
        [Fact]
        public void CE16015_AfterARestore_AnOpenRecordInTheWorld_IsStillClosed()
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new AimedShot { Open = 1, Zone = -1, ReactionTime = -1f });
            Step();
            Fdp.Toolkit.Replication.Services.WorldEpoch.Restored(_w);
            for (int i = 0; i < 20; i++) Step(1d);
            Assert.Equal(0, _w.GetComponentRO<AimedShot>(e).Open);
        }

        private Entity Fire(Vector3 dir, Vector3? origin = null)
        {
            var round = _w.CreateEntity();
            _w.Bus.Publish(new WeaponFireNotification { Shooter = _weapon, Round = round, Quantity = 1, Origin = origin ?? new Vector3(0f, 0f, 1f), Velocity = Vector3.Normalize(dir) * 800f, FiredAt = (SimInstant)_now });
            return round;
        }

        private AimedShot Only()
        {
            AimedShot found = default; int n = 0;
            foreach (var e in _w.Query().With<AimedShot>().Build()) { found = _w.GetComponentRO<AimedShot>(e); n++; }
            Assert.Equal(1, n);
            return found;
        }

        private int Count() { int n = 0; foreach (var _ in _w.Query().With<AimedShot>().Build()) n++; return n; }

        private void Sample(double t, Vector3 dir) { ref var h = ref _w.GetComponentRW<AimHistory>(_device); h.Push(t, new Vector3(0f, 0f, 1f), Vector3.Normalize(dir)); }

        /// <summary>
        /// ⭐ P-6 (CE-4813; marksmanship §21 P6-1) — the record carries the shooter's man's stance AT THE SHOT: a man lying prone ⇒ 2, kneeling ⇒ 1 (and it is read when the record OPENS: he stands up again afterwards, the record keeps 2);
        /// a shot with no man, or a man with no stance component, ⇒ 0 (Standing). 🔴 Red-proof (compiles): the system not writing <c>Stance</c> ⇒ the prone row reads 0 ⇒ red.
        /// </summary>
        [Fact]
        public void TheRecord_CarriesTheMansStance_AtTheShot()
        {
            _w.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
            var man = _w.CreateEntity();
            _w.AddComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceStatus { CurrentStance = Fdp.Toolkit.Tkb.Domain.StanceId.Prone });
            var sys = new AimedShotSystem((_, shooter) => shooter == _weapon ? _device : Entity.Null, (_, shooter) => shooter == _weapon ? man : Entity.Null);
            void Run() { _now += 1d / 60d; _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = 1f / 60f }); _w.Bus.SwapBuffers(); sys.Execute(_w, 1f / 60f); }
            Fire(new Vector3(25f, 0f, 0f)); Run();
            Assert.Equal((byte)2, Only().Stance);                                                                    // prone
            _w.SetComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceStatus { CurrentStance = Fdp.Toolkit.Tkb.Domain.StanceId.Standing });
            Run();
            Assert.Equal((byte)2, Only().Stance);                                                                    // he stood up: the record kept the stance of the shot
            for (int i = 0; i < 100; i++) Run();                                                                     // let it close
            _w.SetComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceStatus { CurrentStance = Fdp.Toolkit.Tkb.Domain.StanceId.Crouched });
            Fire(new Vector3(25f, 0f, 0f)); Run();
            int crouched = 0, prone = 0;
            foreach (var e in _w.Query().With<AimedShot>().Build()) { var r = _w.GetComponentRO<AimedShot>(e); if (r.Stance == 1) crouched++; if (r.Stance == 2) prone++; }
            Assert.Equal((1, 1), (crouched, prone));
            // no man ⇒ Standing: the fixture's own system (no manOf, a weapon with no controller)
            _w.DestroyEntity(man);
            var none = new AimedShotSystem((_, shooter) => shooter == _weapon ? _device : Entity.Null);
            for (int i = 0; i < 100; i++) Run();
            Fire(new Vector3(25f, 0f, 0f)); _now += 1d / 60d; _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = 1f / 60f }); _w.Bus.SwapBuffers(); none.Execute(_w, 1f / 60f);
            int standing = 0;
            foreach (var e in _w.Query().With<AimedShot>().Build()) if (_w.GetComponentRO<AimedShot>(e).Stance == 0) standing++;
            Assert.Equal(1, standing);
        }

        /// <summary>
        /// ⭐⭐ CE-3425 (§16 B3-7; 🔒 user `2026-12-27`: AimedShot is for a HUMAN trainee only, never for AI) — the production gate: an AI man's round fired AT the face makes no record, and neither does its STRIKE on the
        /// face (the "born at the strike" path); the same man held by a station (<c>PossessedBy</c>) records both. 🔴 Red-proof (compiles): <c>Recorded</c> returning true ⇒ the AI rows read 1 ⇒ red.
        /// </summary>
        [Fact]
        public void CE3425_OnlyAHumansRound_IsRecorded_NeverAnAiMans()
        {
            _w.RegisterComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>();
            var man = _w.CreateEntity();
            var sys = new AimedShotSystem((_, s) => s == _weapon ? _device : Entity.Null, (_, s) => s == _weapon ? man : Entity.Null, humanOnly: true);
            void Run() { _now += 1d / 60d; _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = 1f / 60f }); _w.Bus.SwapBuffers(); sys.Execute(_w, 1f / 60f); }
            Fire(new Vector3(25f, 0f, 0f)); Run();                                                                     // AI: fired at the face
            _w.Bus.Publish(new DetonationNotification { Shooter = _weapon, Round = _w.CreateEntity(), Target = _face, HitX = 25f, HitZ = 1f, TravelX = 1f }); Run();   // AI: a strike on the face
            Assert.Equal(0, Count());
            _w.AddComponent(man, new Fdp.Toolkit.Behavior.Possession.PossessedBy { Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps });
            Fire(new Vector3(25f, 0f, 0f)); Run();                                                                     // a human: fired at the face
            _w.Bus.Publish(new DetonationNotification { Shooter = _weapon, Round = _w.CreateEntity(), Target = _face, HitX = 25f, HitZ = 1f, TravelX = 1f }); Run();   // a human: a strike with no record of its own
            Assert.Equal(2, Count());
        }

        /// <summary>No round flies ⇒ nothing is read and nothing is allocated (the military simulation's rounds cost one event read).</summary>
        [Fact]
        public void NoRoundFlies_AllocatesNothing_AndCreatesNothing()
        {
            for (int i = 0; i < 30; i++) Step();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) Step();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.Equal(0, Count());
        }

        /// <summary>A round fired at the face opens a record; its strike places it by <c>TargetScoring</c> (zone, score, mm on the face — x the shooter's right); it closes after the trace window as a HIT.</summary>
        [Fact]
        public void ARoundAtAFace_OpensARecord_AStrikePlacesIt_ItCloses()
        {
            var round = Fire(new Vector3(25f, 0f, 0f));   // along +x at the face centre height? origin z 1 ⇒ level at z = 1 = the face centre
            Step();
            var open = Only();
            Assert.Equal(round, open.Round); Assert.Equal(_face, open.Target); Assert.Equal(1, open.Open); Assert.Equal(AimedShotOutcome.Pending, open.Outcome);
            Assert.Equal(0.4f, open.Steadiness);
            Assert.Equal(1, open.Points);   // the round's own start line (no samples yet)
            // the round strikes 40 mm to the shooter's right (world -y when he shoots along +x), 30 mm up
            _w.Bus.Publish(new DetonationNotification { Round = round, Target = _face, HitX = 25f, HitY = -0.04f, HitZ = 1.03f, TravelX = 1f });
            Step();
            var hit = Only();
            Assert.Equal(AimedShotOutcome.Hit, hit.Outcome); Assert.Equal(40, hit.FaceX); Assert.Equal(30, hit.FaceY); Assert.Equal(0, hit.Zone); Assert.Equal(10, hit.Score);
            for (int i = 0; i < 100; i++) Step();   // 1.7 s: the window is over
            Assert.Equal(0, Only().Open);
            Assert.Equal(AimedShotOutcome.Hit, Only().Outcome);
        }

        /// <summary>B3-2: within 3° of a face's centre is "fired at it" (a miss is recorded); beyond 3° — or fired from behind — no record. A pending record closes as a MISS: the face it passed closest to, the start line's place on its plane.</summary>
        [Fact]
        public void TheThreeDegreeRule_AMissIsRecorded_FarOrBehindIsNot_PendingClosesAsAMiss()
        {
            // 2.5° to the left of the face centre: a record
            float tan = MathF.Tan(2.5f * MathF.PI / 180f);
            var r = Fire(new Vector3(25f, 25f * tan, 0f));
            Step();
            Assert.Equal(1, Count());
            // 3.5° off, and one fired from behind the face: none
            Fire(new Vector3(25f, 25f * MathF.Tan(3.5f * MathF.PI / 180f), 0f));
            Fire(new Vector3(-25f, 0f, 0f), new Vector3(50f, 0f, 1f));
            Step();
            Assert.Equal(1, Count());
            for (int i = 0; i < 100; i++) Step();
            var miss = Only();
            Assert.Equal(AimedShotOutcome.Miss, miss.Outcome); Assert.Equal(0, miss.Open); Assert.Equal(_face, miss.Target);
            Assert.Equal(r, miss.Round);
            Assert.Equal(-(short)MathF.Round(25f * tan * 1000f), miss.FaceX);   // the start line met the plane 25·tan(2.5°) to the LEFT (+y world): x = −that
            Assert.Equal(0, miss.FaceY);
            Assert.Equal(-1, miss.Zone);
        }

        /// <summary>A strike on a face with no open record (a round not aimed within the cone) makes a record; a strike on something else leaves a pending record pending ⇒ a miss at the close.</summary>
        [Fact]
        public void AStrikeOnAFaceMakesARecord_AStrikeElsewhereIsAMiss()
        {
            var stray = _w.CreateEntity();
            _w.Bus.Publish(new DetonationNotification { Round = stray, Target = _face, HitX = 25f, HitY = 0.7f, HitZ = 1f, TravelX = 1f });
            Step();
            var made = Only();
            Assert.Equal(AimedShotOutcome.Hit, made.Outcome); Assert.Equal(-2, made.Zone);   // 0.7 m to the left of the centre: off the 1 m face
            Assert.Equal(0, made.Score);
        }

        /// <summary>
        /// ⭐ ui NOTE (AimedShot.ShotIndex) — a shot right after the device came up has FEWER history samples, so the round's start line is an EARLIER point: its index is the number of samples taken before it (3 samples ⇒ 3; none ⇒ 0).
        /// 🔴 Red-proof (compiles): <c>rec.ShotIndex = 7</c> ⇒ this test goes red.
        /// </summary>
        [Fact]
        public void ShotIndex_IsTheTracePointOfTheStartLine_SmallerWhenTheHistoryIsShort()
        {
            for (int k = 0; k < 3; k++) Sample(k * AimHistory.IntervalSeconds, new Vector3(25f, 0.01f * k, 0f));   // the device came up 3 samples ago
            _now = 3 * AimHistory.IntervalSeconds;
            Fire(new Vector3(25f, 0f, 0f));
            Step();
            var s = Only();
            Assert.Equal(4, s.Points);
            Assert.Equal(3, s.ShotIndex);
            Assert.Equal(0, s.PointAt(3).X);   // point index 3 IS the start line (dead ahead)
        }

        /// <summary>The trace: the device's last 7 samples before the shot (oldest first), the round's start line, then each new sample after — 15 points; the int16 mm clamp and the OffFace bit.</summary>
        [Fact]
        public void TheTrace_Is7Before_TheStartLine_7After_AndOffFaceIsClamped()
        {
            for (int k = 0; k < 8; k++) Sample(k * AimHistory.IntervalSeconds, new Vector3(25f, 0.01f * k, 0f));   // the ring holds 8; the shot takes the last 7
            _now = 8 * AimHistory.IntervalSeconds;
            Fire(new Vector3(25f, 0f, 0f));
            Step();
            var s = Only();
            Assert.Equal(8, s.Points);
            Assert.Equal(7, s.ShotIndex);                                            // ⭐ ui NOTE — a full history: the start line is point index 7
            Assert.Equal(-(short)MathF.Round(0.01f * 7f * 1000f), s.PointAt(6).X);   // the newest sample before the shot is point 7 (y +70 mm world = x −70 mm on the face)
            Assert.Equal(0, s.PointAt(7).X);                                         // point 8: the round's start line
            for (int k = 0; k < 7; k++) { Sample(_now + (k + 1) * AimHistory.IntervalSeconds * 0.999, new Vector3(25f, 0.002f * k, 0f)); }
            for (int i = 0; i < 70; i++) Step();
            s = Only();
            Assert.Equal(15, s.Points);
            Assert.Equal(0, s.OffFace);
            // a line far off the face clamps to int16 and sets the bit
            var far = new AimedShot();
            Assert.True(far.AddPoint(100f, -100f, true));
            Assert.Equal(short.MaxValue, far.PointAt(0).X); Assert.Equal(short.MinValue, far.PointAt(0).Y); Assert.Equal(1, far.OffFace);
            Assert.True(far.AddPoint(float.NaN, 0.1f, false)); Assert.Equal(0, far.PointAt(1).X); Assert.Equal(100, far.PointAt(1).Y); Assert.Equal(1, far.OffFace);
            for (int i = far.Points; i < AimedShot.TraceCapacity; i++) Assert.True(far.AddPoint(0f, 0f, false));
            Assert.False(far.AddPoint(0f, 0f, false));   // full
        }

        /// <summary>
        /// ⭐ B-4 (CE-4802, §17 B4-4) — a shot at a POP-UP that is up carries its exposure and the REACTION TIME (FiredAt − the exposure's UpSince); a round fired at a pop-up that is DOWN makes no record (it passes through);
        /// a static face has none (−1).
        /// </summary>
        [Fact]
        public void B4_AShotAtAPopUp_CarriesItsExposureAndReactionTime_ADownOneMakesNoRecord()
        {
            _w.AddComponent(_face, new TargetMechanism { Kind = TargetMechanism.PopUp, Up = 1, Exposure = 2, UpSince = 3.0 });
            _now = 4.2;
            Fire(new Vector3(25f, 0f, 0f));
            Step(0d);
            var rec = Only();
            Assert.Equal(2u, rec.Exposure);
            Assert.Equal(1.2f, rec.ReactionTime, 3);
            ref var m = ref _w.GetComponentRW<TargetMechanism>(_face);
            m.Up = 0;
            Fire(new Vector3(25f, 0f, 0f));
            Step(0d);
            Assert.Equal(1, Count());   // the second round, fired at the lowered target, made no record
            m.Kind = TargetMechanism.Static; m.Up = 0;
            Fire(new Vector3(25f, 0f, 0f));
            Step(0d);
            Assert.Equal(2, Count());
            foreach (var e in _w.Query().With<AimedShot>().Build())
                if (_w.GetComponentRO<AimedShot>(e).Round != rec.Round) Assert.Equal(-1f, _w.GetComponentRO<AimedShot>(e).ReactionTime);
        }

        /// <summary>The run's end closes every open record (a pending one a miss); and the system does nothing while a replay is shown (the recording owns the world).</summary>
        [Fact]
        public void CloseAll_ClosesTheOpen_AndAReplayIsLeftAlone()
        {
            Fire(new Vector3(25f, 0f, 0f));
            Step();
            Assert.Equal(1, Only().Open);
            _sys.CloseAll(_w);
            Assert.Equal(0, Only().Open); Assert.Equal(AimedShotOutcome.Miss, Only().Outcome);
            Fdp.Toolkit.Replay.ReplayState.Enter(_w);
            Fire(new Vector3(25f, 0f, 0f));
            Step();
            Assert.Equal(1, Count());   // the second round made no record
            Fdp.Toolkit.Replay.ReplayState.Leave(_w);
            Step();
        }

        /// <summary><see cref="AimHistory"/>: a sample when 1/7 s of SIM time has passed (the first at once), 8 held, the oldest overwritten; 0 B.</summary>
        [Fact]
        public void AimHistory_SamplesSevenAtSecondOfSimTime_KeepsEight_AndPushesWithoutAllocating()
        {
            var h = new AimHistory();
            Assert.True(h.Due(0d)); h.Push(0d, Vector3.Zero, Vector3.UnitX);
            Assert.False(h.Due(0.1d)); Assert.True(h.Due(1d / 7d));
            int taken = 0; double t = 0;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 600; i++, t += 1d / 60d) if (h.Due(t)) { h.Push(t, Vector3.Zero, Vector3.UnitY); taken++; }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.InRange(taken, 64, 70);   // 10 s at 7 Hz: a 60 Hz frame cannot land on 1/7 s, so every 9th frame ≈ 6.67 Hz
            Assert.Equal(AimHistory.Capacity, (int)h.Count);
            Assert.True(h.Back(0).T > h.Back(1).T);
        }

        /// <summary>⭐⭐ CH-2 (CE-4803 CH2-4b) — ISOLATION: a round of a man checked in at a SITE is aimed only at the faces of THAT site's episode (<c>EpisodeTag.SiteNetworkId</c> = his <c>TraineeOf.Site</c>); the nearer face of another site is no candidate (no record on it);
        /// a man with no <c>TraineeOf</c> searches every face. 🔴 Red-proof (compiles): the site test dropped in <c>ClosestFace</c> ⇒ the first row reads the other site's face.</summary>
        [Fact]
        public void ATraineesRound_SeesOnlyTheFacesOfHisOwnSite_AManWithoutOneSeesEveryFace()
        {
            _w.RegisterComponent<Fdp.Core.EpisodeTag>(); _w.RegisterComponent<Hrot.Common.TraineeOf>(); _w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            var man = _w.CreateEntity();
            var near = _face;                                                       // the face at 25 m: site 2's
            _w.AddComponent(near, new Fdp.Core.EpisodeTag { SiteNetworkId = 2 });
            var far = _w.CreateEntity();                                            // a second face, 20 m on, the same line: site 1's
            _w.AddComponent(far, new SimTransform { Position = new Vector3(45.15f, 1f, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });   // 1 m aside: the dead-ahead near face is the closer line
            _w.AddComponent(far, new TkbIdentity { TkbType = (TkbTypeId)FaceType }); _w.AddComponent(far, new ScoringTarget()); _w.AddComponent(far, new Fdp.Core.EpisodeTag { SiteNetworkId = 1 });
            var site = _w.CreateEntity(); _w.AddComponent(site, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 1 });
            _w.AddComponent(man, new Hrot.Common.TraineeOf { Site = new Fdp.Toolkit.Replication.EntityRef(1) });
            var sys = new AimedShotSystem((_, s) => s == _weapon ? _device : Entity.Null, (_, s) => s == _weapon ? man : Entity.Null);
            var sysAny = new AimedShotSystem((_, s) => s == _weapon ? _device : Entity.Null, (_, s) => Entity.Null);
            _now += 0.1; _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = 0.1f });
            Fire(new Vector3(25f, 0f, 0f)); _w.Bus.SwapBuffers(); sys.Execute(_w, 0.1f);
            Assert.Equal(far, Only().Target);                                       // the trainee at site 1: the NEARER face is site 2's and is skipped
            sys.CloseAll(_w);
            var old = new System.Collections.Generic.List<Entity>(); foreach (var e in _w.Query().With<AimedShot>().Build()) old.Add(e);
            foreach (var e in old) _w.DestroyEntity(e);
            _now += 0.1; _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = 0.1f });
            Fire(new Vector3(25f, 0f, 0f)); _w.Bus.SwapBuffers(); sysAny.Execute(_w, 0.1f);
            Assert.Equal(near, Only().Target);                                      // nobody's man: every face, the nearest wins
            sysAny.CloseAll(_w);
        }

        // ═══ ⭐⭐ E-1 (CE-4809; marksmanship §22) — the record for a FIGURE: ClosestFigure beside ClosestFace, FigurePlane, MarkSeq, Range, FigureScoring, Engagement ═══

        private Entity Man(Vector3 at, bool civilian = false)
        {
            if (!_w.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>()) _w.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()) _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Physics.BodyParts.HitMarks>()) _w.RegisterComponent<Fdp.Toolkit.Physics.BodyParts.HitMarks>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.CivilianState>()) _w.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            if (!_w.IsComponentTypeRegistered<EpisodeTag>()) _w.RegisterComponent<EpisodeTag>();
            var m = _w.CreateEntity();
            _w.AddComponent(m, new SimTransform { Position = at, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });   // turned to face a shooter at the origin
            _w.AddComponent(m, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Pedestrian });
            _w.AddComponent(m, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            if (civilian) _w.AddComponent(m, new Fdp.Toolkit.Civilians.CivilianState());
            return m;
        }

        /// <summary>Fires a round along the line from the shooter's eye at <paramref name="man"/>'s torso centre.</summary>
        private Entity FireAt(Entity man)
        {
            Assert.True(FigurePlane.TorsoCentre(_w, man, out var c));
            var origin = new Vector3(0f, 0f, 1f);
            return Fire(c - origin, origin);
        }

        private void Strike(Entity round, Entity man, byte part, bool mark = true)
        {
            if (mark) Fdp.Toolkit.Physics.BodyParts.HitMarksWriter.Mark(_w, man, part, new Vector3(0.1f, 0f, 0.2f), 0, Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Bullet);
            _w.Bus.Publish(new DetonationNotification { Round = round, Target = man, HasBodyPart = 1, BodyPart = part, HitX = 25f });
        }

        private AimedShot RecordOf(Entity round)
        {
            foreach (var e in _w.Query().With<AimedShot>().Build()) { var r = _w.GetComponentRO<AimedShot>(e); if (r.Round == round) return r; }
            throw new Xunit.Sdk.XunitException("no record for the round");
        }

        /// <summary>
        /// ⭐ EF-1 / EF-2 / EF-4 — a round aimed at a standing MAN opens a record that NAMES HIM (the face, 25 m on the same line, is the competitor: the man is nearer the line, or the smaller angle wins), with his torso-centre
        /// distance in <c>Range</c>, no mark yet, no face x / y, and a trace on the figure's plane. A miss closes with <c>Target</c> = him, zone −1. 🔴 Red-proof (compiles): <c>ClosestFigure</c> returning false ⇒ no record ⇒ red.
        /// </summary>
        [Fact]
        public void ARoundAtAMan_OpensARecordNamingHim_WithTheRange_AndAMissKeepsHim()
        {
            _w.DestroyEntity(_face);
            var man = Man(new Vector3(25f, 0f, 0f));
            var round = FireAt(man); Step();
            var open = RecordOf(round);
            Assert.Equal(man, open.Target); Assert.Equal(1, open.Open); Assert.Equal(AimedShotOutcome.Pending, open.Outcome);
            FigurePlane.TorsoCentre(_w, man, out var torso);
            Assert.Equal(Vector3.Distance(new Vector3(0f, 0f, 1f), torso), open.Range, 3);
            Assert.Equal(AimedShot.NoPart, open.HitPart);
            Assert.Equal((short)0, open.FaceX); Assert.Equal((short)0, open.FaceY);
            Assert.Equal(1, open.Points);
            Assert.True(Math.Abs(open.PointAt(0).X) < 5 && Math.Abs(open.PointAt(0).Y) < 5);   // the start line meets the figure plane at his torso centre
            for (int i = 0; i < 120; i++) Step();   // no strike on him: it closes
            var closed = RecordOf(round);
            Assert.Equal((AimedShotOutcome.Miss, man, (short)-1, (short)0), (closed.Outcome, closed.Target, closed.Zone, closed.Score));
            Assert.Equal(AimedShot.NoPart, closed.HitPart);
        }

        /// <summary>
        /// ⭐ CE-3520 — <c>Range</c> is read AT THE SHOT, from where his torso centre is on that tick: a man who has stepped nearer between two rounds (idle life, <c>Restlessness</c>, shifts a still man ~6 s after he settled —
        /// 📐 measured on <c>mk-engage-record</c>: 0.17 m toward the shooter and a 17° turn by the third round, Range 23.859 vs the 24.006 derived for where he STOOD) gives the second record his new distance, the first keeps its own.
        /// 🔴 Red-proof (compiles): a Range taken once per man (cached at his first record) ⇒ both rounds read the same ⇒ red.
        /// </summary>
        [Fact]
        public void TheRange_IsReadAtTheShot_AManWhoSteppedNearerBetweenTwoRoundsGivesTheSecondHisNewDistance()
        {
            _w.DestroyEntity(_face);
            var man = Man(new Vector3(25f, 0f, 0f));
            var first = FireAt(man); Step();
            FigurePlane.TorsoCentre(_w, man, out var c1);
            _w.SetComponent(man, new SimTransform { Position = new Vector3(24.85f, -0.05f, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI + 0.3f) });   // a step toward the shooter and a turn
            var second = FireAt(man); Step();
            FigurePlane.TorsoCentre(_w, man, out var c2);
            Assert.NotEqual(c1, c2);
            var eye = new Vector3(0f, 0f, 1f);
            Assert.Equal(Vector3.Distance(eye, c1), RecordOf(first).Range, 3);
            Assert.Equal(Vector3.Distance(eye, c2), RecordOf(second).Range, 3);
            Assert.True(RecordOf(second).Range < RecordOf(first).Range - 0.1f, "he is nearer, so the second round's range is shorter");
        }

        /// <summary>
        /// ⭐ EF-3 / EF-5 — a strike on the man closes the record as his HIT: zone = the CLASS of the part met (head 0 · torso 1 · limb 2), the score from <c>FigureScoring</c> (default 5 · 4 · 2, or the scenario's), and
        /// the record COPIES the <c>HitMarks</c> entry that strike wrote (§24 EO-1): <c>HitPart</c> / <c>HitX/Y/Z</c> / <c>HitFace</c> equal his entry — so it still reads after he is gone. 🔴 Red-proof: the copy skipped ⇒ <c>HitPart</c> stays <c>NoPart</c> ⇒ red.
        /// </summary>
        [Fact]
        public void AStrikeOnAMan_IsHisHit_ZoneByPartClass_ScoreFromFigureScoring_AndTheMarkResolvesToThePart()
        {
            _w.DestroyEntity(_face);
            var man = Man(new Vector3(25f, 0f, 0f));
            (byte Part, short Zone, short Score)[] cases = { (Fdp.Toolkit.Physics.BodyParts.PersonPart.Head, 0, 5), (Fdp.Toolkit.Physics.BodyParts.PersonPart.Torso, 1, 4), (Fdp.Toolkit.Physics.BodyParts.PersonPart.ThighL, 2, 2) };
            foreach (var c in cases)
            {
                var round = FireAt(man); Step();
                Strike(round, man, c.Part); Step();
                var r = RecordOf(round);
                Assert.Equal((AimedShotOutcome.Hit, man, c.Zone, c.Score), (r.Outcome, r.Target, r.Zone, r.Score));
                Assert.NotEqual(AimedShot.NoPart, r.HitPart);
                Assert.Equal(c.Part, r.HitPart);
                ref readonly var ring = ref _w.GetComponentRO<Fdp.Toolkit.Physics.BodyParts.HitMarks>(man);
                Assert.True(ring.TryGet(ring.NextSeq - 1, out byte newestPart, out var newestLocal, out byte newestFace, out _));   // the newest entry is the one this strike wrote
                Assert.Equal((newestPart, Fdp.Toolkit.Physics.BodyParts.HitMarks.Quantise(newestLocal.X), Fdp.Toolkit.Physics.BodyParts.HitMarks.Quantise(newestLocal.Y), Fdp.Toolkit.Physics.BodyParts.HitMarks.Quantise(newestLocal.Z), newestFace), (r.HitPart, r.HitX, r.HitY, r.HitZ, r.HitFace));   // §24 EO-1: the copy equals his entry
                FigurePlane.TorsoCentre(_w, man, out var torso);
                Assert.Equal(torso, r.PlaneOrigin);   // §24 EO-2: the plane's centre is his torso centre
                Assert.Equal((short)0, r.FaceX);
            }
            var scoring = _w.CreateEntity(); _w.RegisterComponent<FigureScoring>(); _w.AddComponent(scoring, new FigureScoring { Head = 10, Torso = 7, Limb = 1 });   // the scenario's own table
            var again = FireAt(man); Step(); Strike(again, man, Fdp.Toolkit.Physics.BodyParts.PersonPart.Head); Step();
            Assert.Equal((short)10, RecordOf(again).Score);
        }

        /// <summary>
        /// ⭐ CE-3533 (§26 D-2) — on the brain the man's <c>HitMarks</c> (dtHitMarks) can arrive AFTER the strike that wrote it (82): the record takes the strike's own part and face, and never an OLDER round's mark of
        /// another part. 🔴 Red-proof (compiles): the <c>hasPart</c> stand-in line removed ⇒ <c>HitPart</c> stays <c>NoPart</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE3533_AStrikeWhoseMarkHasNotArrived_KeepsTheStrikesOwnPart()
        {
            _w.DestroyEntity(_face);
            var man = Man(new Vector3(25f, 0f, 0f));
            var first = FireAt(man); Step();
            Strike(first, man, Fdp.Toolkit.Physics.BodyParts.PersonPart.Head); Step();   // an older round's HEAD mark is in his ring
            var round = FireAt(man); Step();
            _w.Bus.Publish(new DetonationNotification { Round = round, Target = man, HasBodyPart = 1, BodyPart = Fdp.Toolkit.Physics.BodyParts.PersonPart.ThighR, Face = 2, HitX = 25f });   // its mark not yet here
            Step();
            var r = RecordOf(round);
            Assert.Equal((Fdp.Toolkit.Physics.BodyParts.PersonPart.ThighR, (byte)2), (r.HitPart, r.HitFace));
        }

        /// <summary>⭐ EF-3 — two rounds strike the SAME man in ONE tick: each record takes the mark of ITS part (a torso round written after a head round still gets the torso mark), and no two share one.</summary>
        [Fact]
        public void TwoStrikesOnOneMan_InOneTick_EachTakesItsOwnMark()
        {
            _w.DestroyEntity(_face);
            var man = Man(new Vector3(25f, 0f, 0f));
            var a = FireAt(man); var b = FireAt(man); Step();
            Strike(a, man, Fdp.Toolkit.Physics.BodyParts.PersonPart.Head);    // written first …
            Strike(b, man, Fdp.Toolkit.Physics.BodyParts.PersonPart.Torso);   // … then the torso, the NEWEST mark
            Step();
            var ra = RecordOf(a); var rb = RecordOf(b);
            Assert.Equal(Fdp.Toolkit.Physics.BodyParts.PersonPart.Head, ra.HitPart);     // each record copied the mark of ITS part
            Assert.Equal(Fdp.Toolkit.Physics.BodyParts.PersonPart.Torso, rb.HitPart);
            // two head rounds in one tick: still two different marks
            var c = FireAt(man); var d = FireAt(man); Step();
            Strike(c, man, Fdp.Toolkit.Physics.BodyParts.PersonPart.Head); Strike(d, man, Fdp.Toolkit.Physics.BodyParts.PersonPart.Head);
            Step();
            var rc = RecordOf(c); var rd = RecordOf(d);
            Assert.Equal((Fdp.Toolkit.Physics.BodyParts.PersonPart.Head, Fdp.Toolkit.Physics.BodyParts.PersonPart.Head), (rc.HitPart, rd.HitPart));
            ref readonly var marks = ref _w.GetComponentRO<Fdp.Toolkit.Physics.BodyParts.HitMarks>(man);
            int n = 0; for (int k = 0; k < Fdp.Toolkit.Physics.BodyParts.HitMarks.Capacity; k++) if (marks.TryGet(marks.NextSeq - 1 - k, out _, out _, out _, out _)) n++;
            Assert.True(n >= 4);   // four strikes wrote four marks: the two head rounds did not share one
        }

        /// <summary>
        /// ⭐ §25 BR-7 — the record keeps the RUN its target belonged to (the <c>EpisodeId</c> of the target's <c>EpisodeTag</c>), so a measure of that run still counts it after the course's stop removed the target. 🔴 Red-proof: the stamp dropped ⇒ the id stays empty ⇒ red.
        /// </summary>
        [Fact]
        public void TheRecordKeepsTheRunOfItsTarget_AfterTheTargetIsRemoved()
        {
            _w.DestroyEntity(_face);
            if (!_w.IsComponentTypeRegistered<EpisodeTag>()) _w.RegisterComponent<EpisodeTag>();
            var man = Man(new Vector3(25f, 0f, 0f));
            var run = new EpisodeId(Guid.NewGuid());
            _w.AddComponent(man, new EpisodeTag { EpisodeId = run, SiteNetworkId = 0 });
            var round = FireAt(man); Step();
            Assert.Equal(run, RecordOf(round).Episode);
            _w.DestroyEntity(man);                                     // the course's removal
            for (int i = 0; i < 120; i++) Step();                      // the record closes
            Assert.Equal(run, RecordOf(round).Episode);                // still there, still that run's
        }

        /// <summary>
        /// ⭐ EF-6 — <c>Engagement.Figures</c>: the live pedestrians of the site (0 = every site) but the shooter, never a scoring face and never a dead man; a man of ANOTHER site is not a candidate, so a round aimed at
        /// him records nothing for this lane. 🔴 Red-proof: the site filter dropped ⇒ the other lane's man is listed ⇒ red.
        /// </summary>
        [Fact]
        public void Figures_AreTheMenOfTheSite_NotTheShooter_NotAFace_NotTheDead()
        {
            var shooter = Man(new Vector3(0f, 0f, 0f)); var mine = Man(new Vector3(25f, 5f, 0f)); var other = Man(new Vector3(25f, -5f, 0f)); var dead = Man(new Vector3(25f, 9f, 0f));
            _w.AddComponent(mine, new EpisodeTag { SiteNetworkId = 7 }); _w.AddComponent(other, new EpisodeTag { SiteNetworkId = 8 });
            _w.SetComponent(dead, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
            var buf = new System.Collections.Generic.List<Entity>();
            Assert.Equal(1, Engagement.Figures(_w, 7, shooter, buf)); Assert.Equal(mine, buf[0]);
            Assert.Equal(2, Engagement.Figures(_w, 0, shooter, buf));   // every site: mine and the other lane's (the dead and the face are never listed)
            Assert.DoesNotContain(shooter, buf); Assert.DoesNotContain(_face, buf); Assert.DoesNotContain(dead, buf);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) Engagement.Figures(_w, 7, shooter, buf);
            Assert.True(GC.GetAllocatedBytesForCurrentThread() - before < 200L * 400, "the figures read reuses its buffer");
        }

        /// <summary>⭐ EF-7 — <c>Engagement.IsNoShoot</c>: a civilian by <c>CivilianState</c>, or by the <c>Civilian</c> DIS class; a plain combatant is not; a gone man is not.</summary>
        [Fact]
        public void IsNoShoot_IsACivilianByStateOrByClass()
        {
            var soldier = Man(new Vector3(10f, 0f, 0f)); var byState = Man(new Vector3(11f, 0f, 0f), civilian: true); var byClass = Man(new Vector3(12f, 0f, 0f));
            _w.SetDisType(byClass, new DISEntityType { Kind = Armament.CivilianKind, Domain = Armament.CivilianDomain, Category = Armament.CivilianCategory });
            Assert.False(Engagement.IsNoShoot(_w, soldier));
            Assert.True(Engagement.IsNoShoot(_w, byState)); Assert.True(Engagement.IsNoShoot(_w, byClass));
            _w.DestroyEntity(byState);
            Assert.False(Engagement.IsNoShoot(_w, byState));
        }

        /// <summary>⭐ EF-2 — the figure's plane: through his torso centre, level normal TOWARD the shooter, right = up × normal; it follows him when he moves (re-computed, not cached).</summary>
        [Fact]
        public void FigurePlane_IsThroughTheTorso_FacingTheShooter_AndFollowsHim()
        {
            var man = Man(new Vector3(20f, 10f, 0f));
            Assert.True(FigurePlane.Of(_w, man, new Vector3(0f, 0f, 1f), out var c, out var n, out var r));
            FigurePlane.TorsoCentre(_w, man, out var torso);
            Assert.Equal(torso, c);
            Assert.True(torso.Z > 0.8f && torso.Z < 1.6f);                                           // a standing torso
            Assert.Equal(0f, n.Z); Assert.Equal(1f, n.Length(), 4);
            Assert.True(Vector3.Dot(n, new Vector3(0f, 0f, 1f) - c) > 0f);                           // toward the shooter
            Assert.Equal(Vector3.Cross(Vector3.UnitZ, n), r);
            _w.SetComponent(man, new SimTransform { Position = new Vector3(30f, -10f, 0f), Rotation = Quaternion.Identity });
            Assert.True(FigurePlane.Of(_w, man, new Vector3(0f, 0f, 1f), out var c2, out var n2, out _));
            Assert.NotEqual(c, c2); Assert.NotEqual(n, n2);
            _w.DestroyEntity(man);
            Assert.False(FigurePlane.Of(_w, man, default, out _, out _, out _));
        }

        /// <summary>⭐ EF-1 — a round that strikes a man with NO open record (a leg shot from the hip, outside the cone) still records HIS hit (born at the strike, Range from the weapon); a man of another site records nothing.</summary>
        [Fact]
        public void AStrikeWithNoOpenRecord_OnAMan_MakesOne_ForTheShootersSite()
        {
            _w.DestroyEntity(_face);
            var man = Man(new Vector3(6f, 3f, 0f)); var round = _w.CreateEntity();
            Strike(round, man, Fdp.Toolkit.Physics.BodyParts.PersonPart.ShinR); Step();
            var r = RecordOf(round);
            Assert.Equal((AimedShotOutcome.Hit, man, (short)2, (short)2), (r.Outcome, r.Target, r.Zone, r.Score));
            Assert.NotEqual(AimedShot.NoPart, r.HitPart);
        }

        /// <summary>⭐ E-1 — a lane full of figures costs a quiet tick NOTHING: no round flies and nothing is open ⇒ the figure scan never runs (0 B per steady frame), and no record is made.</summary>
        [Fact]
        public void FiguresStanding_AQuietTick_AllocatesNothing_AndCreatesNothing()
        {
            for (int i = 0; i < 5; i++) Man(new Vector3(25f, i, 0f));
            for (int i = 0; i < 30; i++) Step();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) Step();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.Equal(0, Count());
        }

        /// <summary>⭐ CE-4817 (E9-9) — ONE composition and ONE basis: <c>PartPoint(Torso, 0)</c> is <c>TorsoCentre</c>; <c>Basis</c> is <c>Of</c>'s normal and right; a head point is above the torso and moves with the local.</summary>
        [Fact]
        public void FigurePlane_PartPoint_IsTheTorsoCentre_AndBasis_IsOfs()
        {
            var man = Man(new Vector3(25f, 3f, 0f));
            Assert.True(FigurePlane.TorsoCentre(_w, man, out var torso));
            Assert.True(FigurePlane.PartPoint(_w, man, Fdp.Toolkit.Physics.BodyParts.PersonPart.Torso, Vector3.Zero, out var p0));
            Assert.Equal(torso, p0);
            var start = new Vector3(0f, 0f, 1.2f);
            Assert.True(FigurePlane.Of(_w, man, start, out var c, out var n, out var r));
            FigurePlane.Basis(c, start, out var n2, out var r2);
            Assert.Equal((n, r), (n2, r2));
            Assert.True(FigurePlane.PartPoint(_w, man, Fdp.Toolkit.Physics.BodyParts.PersonPart.Head, Vector3.Zero, out var head));
            Assert.True(head.Z > torso.Z + 0.2f);
            Assert.True(FigurePlane.PartPoint(_w, man, Fdp.Toolkit.Physics.BodyParts.PersonPart.Head, new Vector3(0f, 0f, 0.5f), out var top));
            Assert.True(top.Z > head.Z);
            _w.DestroyEntity(man);
            Assert.False(FigurePlane.PartPoint(_w, man, Fdp.Toolkit.Physics.BodyParts.PersonPart.Head, Vector3.Zero, out _));
        }

        /// <summary>
        /// ⭐⭐ CE-3533 (marksmanship §26 D-2, S3) — on the BRAIN a remote round has no entity (a small-arms round has no network id): the fire and the strike arrive with <c>Round</c> null and name the
        /// SHOT (shooter, <c>RequestId</c>, <c>BurstIndex</c>). The record keeps the shot, the strike joins it by the shot, and a second round of the same burst stays its own record.
        /// 🔴 Red-proof (compiles): <c>SameShot</c> comparing only <c>Round</c> ⇒ the strike finds no open record ⇒ a second, strike-born record ⇒ red.
        /// </summary>
        [Fact]
        public void CE3533_ARemoteFireAndStrike_WithNoRound_JoinByTheShot()
        {
            _w.Bus.Publish(new WeaponFireNotification { Shooter = _weapon, Round = Entity.Null, RequestId = 7, BurstIndex = 0, Quantity = 1, Origin = new Vector3(0f, 0f, 1f), Velocity = new Vector3(800f, 0f, 0f), FiredAt = (SimInstant)_now });
            _w.Bus.Publish(new WeaponFireNotification { Shooter = _weapon, Round = Entity.Null, RequestId = 7, BurstIndex = 1, Quantity = 1, Origin = new Vector3(0f, 0f, 1f), Velocity = new Vector3(800f, 0f, 0f), FiredAt = (SimInstant)_now });
            Step();
            Assert.Equal(2, Count());
            _w.Bus.Publish(new DetonationNotification { Round = Entity.Null, Shooter = _weapon, RequestId = 7, BurstIndex = 1, Target = _face, HitX = 25f, HitY = -0.04f, HitZ = 1.03f, TravelX = 1f });
            Step();
            Assert.Equal(2, Count());
            int hits = 0, pending = 0;
            foreach (var e in _w.Query().With<AimedShot>().Build())
            {
                var r = _w.GetComponentRO<AimedShot>(e);
                Assert.Equal(7u, r.RequestId);
                if (r.Outcome == AimedShotOutcome.Hit) { hits++; Assert.Equal((byte)1, r.BurstIndex); Assert.Equal(0.4f, r.Steadiness); Assert.Equal(10, r.Score); }
                else pending++;
            }
            Assert.Equal((1, 1), (hits, pending));
        }

        /// <summary>
        /// ⭐⭐ CE-3533 (§26 D-2, S3) — the fire (81) and the strike (82) are two topics, so the strike can arrive FIRST and start a record of its own. The fire then ADOPTS it: one record, with the
        /// fire's steadiness and the strike's place. 🔴 Red-proof (compiles): <c>AdoptEarlyStrike</c> returning at once ⇒ two records ⇒ red.
        /// </summary>
        [Fact]
        public void CE3533_AStrikeBeforeItsFire_IsAdoptedByTheFire_OneRecord()
        {
            _w.Bus.Publish(new DetonationNotification { Round = Entity.Null, Shooter = _weapon, RequestId = 9, BurstIndex = 0, Target = _face, HitX = 25f, HitY = -0.04f, HitZ = 1.03f, TravelX = 1f });
            Step();
            Assert.Equal(1, Count());
            _w.Bus.Publish(new WeaponFireNotification { Shooter = _weapon, Round = Entity.Null, RequestId = 9, BurstIndex = 0, Quantity = 1, Origin = new Vector3(0f, 0f, 1f), Velocity = new Vector3(800f, 0f, 0f), FiredAt = (SimInstant)_now });
            Step();
            var r = Only();
            Assert.Equal(AimedShotOutcome.Hit, r.Outcome); Assert.Equal(40, r.FaceX); Assert.Equal(30, r.FaceY); Assert.Equal(10, r.Score);
            Assert.Equal(0.4f, r.Steadiness);   // the fire's: the strike-born record had none
            Assert.Equal(9u, r.RequestId);
        }

        /// <summary>
        /// ⭐⭐ CE-3533 (§26 D-8) — on the split the brain can hear of a fire AFTER the 250 fall its own round caused (measured: mk-field-fire's third hit made a man-less, strike-born record and the attempt
        /// counted 5 of 6 rounds). A REMOTE fire is judged by the face as it was AT the fire (<c>UpSince</c> ≤ t &lt; <c>DownAt</c>): a face lowered after it still gets the full record with its reaction time;
        /// a face lowered before it, or raised after it, gets none. A LOCAL fire (a round) is unchanged: judged as the face is now.
        /// 🔴 Red-proof (compiles): <c>ClosestFace</c> called with <c>double.NaN</c> for every fire ⇒ the first remote fire makes no record ⇒ red.
        /// </summary>
        [Fact]
        public void CE3533_ARemoteFireReachingTheBrainAfterItsFall_IsJudgedAtTheFire()
        {
            _w.AddComponent(_face, new TargetMechanism { Kind = TargetMechanism.PopUp, Up = 0, Exposure = 1, UpSince = 10.0, DownAt = 10.5, DownReason = TargetMechanism.DownByHit });
            _now = 10.7;
            void RemoteFire(uint req, double at) => _w.Bus.Publish(new WeaponFireNotification { Shooter = _weapon, Round = Entity.Null, RequestId = req, Quantity = 1, Origin = new Vector3(0f, 0f, 1f), Velocity = new Vector3(800f, 0f, 0f), FiredAt = (SimInstant)at });
            RemoteFire(1, 10.2);   // up at the fire, down now
            Step(0d);
            var rec = Only();
            Assert.Equal(1u, rec.Exposure);
            Assert.Equal(0.2f, rec.ReactionTime, 3);
            RemoteFire(2, 10.6);   // fired after the fall: passes through
            RemoteFire(3, 9.9);    // fired before the rise
            Step(0d);
            Assert.Equal(1, Count());
            Fire(new Vector3(25f, 0f, 0f));   // a LOCAL round at the lowered face: as now ⇒ none
            Step(0d);
            Assert.Equal(1, Count());
        }

    
        // ═══ ⭐⭐ FC-S1 (CE-4824; DESIGN_Fire_Control_Training §3 FC-2 / FC-3 / FC-5) — a VEHICLE is a figure of a lane, its plane is its hull, a console's round names the console and its operator ═══

        /// <summary>A lane vehicle of <paramref name="length"/> × <paramref name="width"/> × <paramref name="height"/> m at <paramref name="at"/> heading +x, on the lane <paramref name="site"/> (0 = no lane tag: a plain vehicle).</summary>
        private Entity Vehicle(Vector3 at, int site = 7, float length = 6f, float width = 2.5f, float height = 2.4f, ForceId force = ForceId.Hostile, global::CarKinem.Core.VehicleClass cls = global::CarKinem.Core.VehicleClass.Truck)
        {
            foreach (var _ in new[] { 0 })
            {
                if (!_w.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>()) _w.RegisterComponent<global::CarKinem.Core.VehicleParams>();
                if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()) _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
                if (!_w.IsComponentTypeRegistered<EpisodeTag>()) _w.RegisterComponent<EpisodeTag>();
                if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()) _w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
                if (!_w.IsComponentTypeRegistered<EntityInfo>()) _w.RegisterComponent<EntityInfo>();
                if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            }
            var v = _w.CreateEntity();
            _w.AddComponent(v, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(v, new global::CarKinem.Core.VehicleParams { Class = cls, Length = length, Width = width });
            _w.AddComponent(v, new Fdp.Toolkit.Combat.Components.Health { Current = 350f, Max = 350f });
            _w.AddComponent(v, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 3f, Height = height });
            _w.AddComponent(v, new EntityInfo { ForceId = force });
            if (site != 0) _w.AddComponent(v, new EpisodeTag { SiteNetworkId = site });
            return v;
        }

        /// <summary>
        /// ⭐ FC-3 — <c>Engagement.Figures</c> lists a LANE vehicle (a body of the lane's <c>EpisodeTag</c> site, not a pedestrian or an animal), never the shooter's OWN vehicle (the one he sits in), never a vehicle with no lane tag (a battle's trucks are no figures:
        /// each would open a replicated record per round) and never a part mounted on a body (<c>IsEmbarkedTag</c>). The persons' arm is unchanged (the man is listed beside it). 🔴 Red-proof (compiles): <c>CarriesShooter</c> returning false ⇒ the shooter's own vehicle is a figure ⇒ red.
        /// </summary>
        [Fact]
        public void FC3_ALaneVehicleIsAFigure_TheShootersOwnVehicleIsNot_NorAPlainOne_NorAMountedPart()
        {
            var shooter = Man(new Vector3(0f, 0f, 0f));
            var own = Vehicle(new Vector3(0f, 0f, 0f), site: 7);
            _w.AddComponent(shooter, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = own, Seat = 3 });
            var target = Vehicle(new Vector3(30f, 0f, 0f), site: 7);
            var plain = Vehicle(new Vector3(30f, 10f, 0f), site: 0);
            var otherLane = Vehicle(new Vector3(30f, -10f, 0f), site: 8);
            var mounted = Vehicle(new Vector3(30f, 20f, 0f), site: 7); _w.AddComponent(mounted, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = target, Seat = 4 });
            var man = Man(new Vector3(25f, 5f, 0f)); _w.AddComponent(man, new EpisodeTag { SiteNetworkId = 7 });
            var animal = Vehicle(new Vector3(30f, 30f, 0f), site: 7, cls: global::CarKinem.Core.VehicleClass.Quadruped);
            var buf = new System.Collections.Generic.List<Entity>();
            Assert.Equal(2, Engagement.Figures(_w, 7, shooter, buf));
            Assert.Contains(target, buf); Assert.Contains(man, buf);
            Assert.DoesNotContain(own, buf); Assert.DoesNotContain(plain, buf); Assert.DoesNotContain(otherLane, buf); Assert.DoesNotContain(mounted, buf); Assert.DoesNotContain(animal, buf);
            Assert.True(Engagement.IsFigure(_w, target)); Assert.True(Engagement.IsMan(_w, target)); Assert.False(Engagement.IsFigure(_w, plain));
            _w.SetComponent(target, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 350f });
            Assert.False(Engagement.IsFigure(_w, target)); Assert.True(Engagement.IsMan(_w, target));   // a wreck is no live figure, the round that wrecked it still strikes it
        }

        /// <summary>
        /// ⭐ FC-3 — <c>FigurePlane.Extent</c>: a PERSON keeps the fixed 0.8 × 2.0 torso plane; a VEHICLE's plane is its hull side seen from the shooter. Derived for a 6 × 2.5 m hull, 2.4 m tall, heading +x: from dead ahead (shooter at the origin, hull at x 30)
        /// the right axis is y, the hull's side axis ⇒ width = 2.5 (its breadth); from its flank (shooter at (30, −30)) the right axis is x, the hull's own ⇒ width = 6 (its length); from 45° it is 6·cos45° + 2.5·sin45° = 6.01. Height = the collider's 2.4; its centre is half of it up.
        /// </summary>
        [Fact]
        public void FC3_APersonsPlaneIsUnchanged_AVehiclesIsItsHullSideSeenFromTheShooter()
        {
            var man = Man(new Vector3(25f, 0f, 0f));
            FigurePlane.Extent(_w, man, new Vector3(-1f, 0f, 0f), out float mw, out float mh);
            Assert.Equal((0.8f, 2.0f), (mw, mh));
            var v = Vehicle(new Vector3(30f, 0f, 0f), site: 7);
            Assert.True(FigurePlane.Of(_w, v, new Vector3(0f, 0f, 1f), out var c, out var n, out _));
            Assert.Equal(new Vector3(30f, 0f, 1.2f), c);
            FigurePlane.Extent(_w, v, n, out float w0, out float h0);
            Assert.Equal(2.5f, w0, 3); Assert.Equal(2.4f, h0, 3);
            Assert.True(FigurePlane.Of(_w, v, new Vector3(30f, -30f, 1f), out _, out var nSide, out _));
            FigurePlane.Extent(_w, v, nSide, out float w90, out _);
            Assert.Equal(6f, w90, 3);
            Assert.True(FigurePlane.Of(_w, v, new Vector3(0f, -30f, 1f), out _, out var nDiag, out _));
            FigurePlane.Extent(_w, v, nDiag, out float w45, out _);
            float k = MathF.Cos(MathF.PI / 4f);
            Assert.Equal(6f * k + 2.5f * k, w45, 2);
        }

        /// <summary>
        /// ⭐ FC-3 — a round aimed at a vehicle's hull centre opens a record NAMING it with the range to the hull centre (derived: (0,0,1) → (30,0,1.2) = √(900 + 0.04) = 30.0007 m), a trace point on the hull's plane (zero: dead on the centre); a round 1.5 m to the side
        /// (inside the 3° cone at 30 m: 1.57 m; outside the half-breadth 1.25 m) is recorded and its trace point is marked OFF the figure. A strike on it is its HIT in the TORSO zone (4 points, the default) whatever part number the round reports (a vehicle has no head).
        /// (The hull-size red-proof is the plane rail above's: <c>Extent</c> returning the person's constants ⇒ red.)
        /// </summary>
        [Fact]
        public void FC3_ARoundAtAVehicle_OpensARecordNamingIt_OffTheHullIsMarked_AStrikeIsATorsoHit()
        {
            _w.DestroyEntity(_face);
            var v = Vehicle(new Vector3(30f, 0f, 0f), site: 7);
            Assert.True(FigurePlane.TorsoCentre(_w, v, out var centre));
            var round = Fire(centre - new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, 1f)); Step();
            var open = RecordOf(round);
            Assert.Equal(v, open.Target);
            Assert.Equal(MathF.Sqrt(30f * 30f + 0.2f * 0.2f), open.Range, 3);
            Assert.True(Math.Abs(open.PointAt(0).X) < 5 && Math.Abs(open.PointAt(0).Y) < 5);
            Assert.Equal(0, open.OffFace & (1 << 0));                                              // on the hull plane (half-breadth 1.25 m)
            Strike(round, v, Fdp.Toolkit.Physics.BodyParts.PersonPart.Head, mark: false); Step();
            var hit = RecordOf(round);
            Assert.Equal((AimedShotOutcome.Hit, (short)1, (short)4, AimedShot.NoPart), (hit.Outcome, hit.Zone, hit.Score, hit.HitPart));
            var side = Fire(new Vector3(30f, 1.5f, 0.2f), new Vector3(0f, 0f, 1f)); Step();   // from the eye, 1.5 m to the hull's side at 30 m
            var off = RecordOf(side);
            Assert.Equal(v, off.Target);
            Assert.NotEqual(0, off.OffFace & (1 << off.ShotIndex));                                // the start line's point lies beyond ±1.25 m: OFF the figure
        }

        /// <summary>
        /// ⭐ CE-4828 — a record at a FIGURE carries the plane's size in mm, stamped where <c>PlaneFor</c> succeeds: a person 0.8 × 2.0 m = 800 × 2000; a 6 × 2.5 × 2.4 m hull seen head-on (the same view as FC-3's) = 2500 × 2400 (±1 mm of <c>PlaneFor</c>'s width / height × 1000, here
        /// <c>FigurePlane.Extent</c> on the record's own start). 🔴 Red-proof (compiles): the stamp's width written into <c>PlaneH</c> ⇒ the vehicle's 2500 ≠ 2400 ⇒ red.
        /// </summary>
        [Fact]
        public void CE4828_ARecordAtAFigure_CarriesThePlanesSizeInMillimetres()
        {
            _w.DestroyEntity(_face);
            var man = Man(new Vector3(25f, 0f, 0f));
            var shot = FireAt(man); Step();
            var m = RecordOf(shot);
            Assert.Equal(man, m.Target);
            Assert.Equal((800, 2000), ((int)m.PlaneW, (int)m.PlaneH));
            var v = Vehicle(new Vector3(30f, 0f, 0f), site: 7);
            Assert.True(FigurePlane.TorsoCentre(_w, v, out var centre));
            var round = Fire(centre - new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, 1f)); Step();
            var rec = RecordOf(round);
            Assert.Equal(v, rec.Target);
            Assert.True(FigurePlane.Of(_w, v, rec.Start, out _, out var n, out _));
            FigurePlane.Extent(_w, v, n, out float pw, out float ph);
            Assert.InRange(rec.PlaneW, pw * 1000f - 1f, pw * 1000f + 1f);
            Assert.InRange(rec.PlaneH, ph * 1000f - 1f, ph * 1000f + 1f);
            Assert.Equal((2500, 2400), ((int)rec.PlaneW, (int)rec.PlaneH));
        }

        /// <summary>
        /// ⭐ FC-5 — the ONE no-shoot predicate has a vehicle arm: a lane vehicle on the NEUTRAL side (the flag every unit has) or of the civilian DIS class is a no-fire figure; a hostile lane vehicle is not; a neutral vehicle with no lane tag is no figure at all
        /// (and so no no-shoot). 🔴 Red-proof (compiles): <c>IsNeutralVehicle</c> returning false ⇒ the neutral lane vehicle reads as a target ⇒ red.
        /// </summary>
        [Fact]
        public void FC5_ANoFireVehicle_IsANeutralOrCivilianClassLaneVehicle()
        {
            var hostile = Vehicle(new Vector3(30f, 0f, 0f)); var neutral = Vehicle(new Vector3(30f, 5f, 0f), force: ForceId.Neutral); var untagged = Vehicle(new Vector3(30f, 9f, 0f), site: 0, force: ForceId.Neutral);
            var civilian = Vehicle(new Vector3(30f, 12f, 0f)); _w.SetDisType(civilian, new DISEntityType { Kind = Armament.CivilianKind, Domain = Armament.CivilianDomain, Category = Armament.CivilianCategory });
            Assert.False(Engagement.IsNoShoot(_w, hostile));
            Assert.True(Engagement.IsNoShoot(_w, neutral));
            Assert.False(Engagement.IsNoShoot(_w, untagged));
            Assert.True(Engagement.IsNoShoot(_w, civilian));
        }

        /// <summary>
        /// ⭐ FC-2 — a round fired through a FIRE-CONTROL device records that device as <c>Device</c> and its OPERATOR (<c>DeviceOperators</c>: the person who carries it here) as <c>Man</c> — NOT the weapon's controller (which is the vehicle while nobody
        /// possesses the seat) and NOT a rifle device. The same <c>AimedShot</c>, no new record. A weapon with no console keeps its controller and its rifle device. 🔴 Red-proof (compiles): the console branch dropped ⇒ <c>Device</c> is the rifle device and <c>Man</c> the vehicle ⇒ red.
        /// </summary>
        [Fact]
        public void FC2_ARoundThroughAConsole_NamesTheConsoleAndItsOperator()
        {
            _w.DestroyEntity(_face);
            foreach (var t in new[] { typeof(Fdp.Toolkit.Behavior.Components.PassengerBuffer), typeof(Fdp.Toolkit.Behavior.Components.PersonCarrier), typeof(Fdp.Toolkit.Behavior.Components.IsEmbarkedTag), typeof(FireControl) }) { }
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PersonCarrier>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            if (!_w.IsComponentTypeRegistered<FireControl>()) _w.RegisterComponent<FireControl>();
            var vehicle = Vehicle(new Vector3(0f, 0f, 0f), site: 0);                                   // what ControllerOf gives while nobody possesses the seat
            var operatorMan = Man(new Vector3(0f, 0f, 0f));
            _w.AddComponent(operatorMan, new Fdp.Toolkit.Behavior.Components.PersonCarrier()); _w.AddComponent(operatorMan, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());
            var console = _w.CreateEntity(); _w.AddComponent(console, new FireControl());
            _w.AddComponent(console, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = operatorMan, Seat = 3 });   // carried by him: DeviceOperators ② (the seat chain is the scenarios' proof)
            _w.GetComponentRW<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(operatorMan).Passengers[3] = console;
            var target = Vehicle(new Vector3(30f, 0f, 0f), site: 7);
            var sys = new AimedShotSystem((_, s) => s == _weapon ? _device : Entity.Null, (_, s) => s == _weapon ? vehicle : Entity.Null, (_, s) => s == _weapon ? console : Entity.Null);
            _now += 0.1; _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = 0.1f });
            FigurePlane.TorsoCentre(_w, target, out var c);
            Fire(c - new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, 1f)); _w.Bus.SwapBuffers(); sys.Execute(_w, 0.1f);
            var r = Only();
            Assert.Equal((console, operatorMan, target), (r.Device, r.Man, r.Target));
            Assert.NotEqual(_device, r.Device); Assert.NotEqual(vehicle, r.Man);
            sys.CloseAll(_w);
        }
}
}
