using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Modules.Geographic;
using Fdp.Modules.Geographic.Transforms;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Blueprints.Partitioning;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.AI.Behaviors.Brains;
using Hrot.CGF.Configuration;
using Hrot.Map.Definitions.Behavior;
using Hrot.MuscleCharacter.Animation.Components;
using Xunit;
using Hrot.Map.Common;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-2235</c> (civilians CIV-1, CV-3; 📄 docs/DESIGN_Civilians_And_Crowd_Control.md §5d) — the SHIPPED <c>CivilianHsm</c> from
    /// the production registry, through the real ingress and brain tick: he starts in his routine and walks about his home; fear past
    /// <c>AlarmAt</c> stops and crouches him; calm again, he goes back to his routine; wounded — from his routine or his alarm — he lies
    /// down and stays a casualty however frightened he becomes. And the new civilian types start it by default.
    /// </summary>
    // ⭐ CE-2241 ② — one collection with every class that strikes: their rails read the process-wide Melee.Strikes counter, so they
    //   must not run in parallel (a BatonCharge rail in another class made a CivilianHsm rail count one blow too many)
    [Collection("MeleeStrikes")]
    public sealed class CivilianHsmTests
    {
        private sealed class World
        {
            public readonly EntityRepository Repo = new();
            public readonly BehaviorRegistry Registry = new();
            public readonly Entity Unit;
            private readonly BehaviorIngressSystem _ingress;
            private readonly BrainTickSystem _brain;
            private double _time;
            private long _frame;

            public World() : this(null) { }

            /// <summary>⭐ CE-13312 — a world whose man is the first entity <paramref name="who"/> accepts (a man's traits are drawn from who he is).</summary>
            public World(System.Func<Entity, bool>? who)
            {
                SimHostComponentRegistry.RegisterAll(Repo);
                CognitiveComponentRegistry.RegisterAll(Repo);
                BlueprintTierTable.RegisterAll(Repo);
                if (!Repo.IsComponentTypeRegistered<StanceIntent>()) Repo.RegisterComponent<StanceIntent>();
                var geo = UtmTransform.AtOrigin(0.0, 0.0, 0.0);
                Repo.SetSingletonManaged<IGeographicTransform>(geo);
                CgfBehaviorSetup.LoadFromAiAssembly(Registry);
                _ingress = new BehaviorIngressSystem(Registry);
                _brain = new BrainTickSystem(Registry);

                var man = Repo.CreateEntity();
                while (who != null && !who(man)) man = Repo.CreateEntity();
                Unit = man;
                Repo.AddComponent(Unit, new SimTransform { Position = new Vector3(100, 200, 0), Rotation = Quaternion.Identity });
                Repo.AddComponent(Unit, new BehaviorState());
                Repo.AddComponent(Unit, new LocomotionChannel());
                Repo.AddComponent(Unit, new StanceIntent());
                Repo.AddComponent(Unit, new Health { Current = 100f, Max = 100f });
                // ⭐ the type's injury band, as InjuryTkbTranslator stamps it on every node (a civilian's InjuryDefDto defaults)
                if (!Repo.IsComponentTypeRegistered<InjuryThresholds>()) Repo.RegisterComponent<InjuryThresholds>();
                Repo.AddComponent(Unit, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
                // ⭐ CE-7035 (civilian half) — production creates his CivilianState in the SERIAL CivilianFearSystem, before the brains
                //   (CivilianFearSystem.IsAfraidKind → CivilianMind.Ensure); this fixture never runs that system, so under HROT_PARALLEL_SIM=1
                //   the HSM's own Ensure was a structural change inside the parallel phase ("missing CivilianState"). The same one call here.
                CivilianMind.Ensure(Repo, Unit);
                Tick();
            }

            public void Tick()
            {
                _time += 0.016;
                Repo.SetSingleton(new GlobalTime { TotalTime = _time, DeltaTime = 0.016f, TimeScale = 1f, FrameNumber = ++_frame });
                Repo.SetSimulationTime((float)_time);
                // ⭐ CE-7035 — the kernel's order (as ScenarioRulesTests.ObjWorld): version, swap, and the last-tick view before the brains;
                //   without it a declared cross-entity read under HROT_READ_CHECK=1 has no tick-start copy to be served from
                if (Fdp.Core.ParallelReadCheck.HasDeclarations) Repo.Tick();
                Repo.Bus.SwapBuffers();
                if (Fdp.Core.ParallelReadCheck.HasDeclarations) Repo.CaptureLastTick();
                _ingress.Execute(Repo, 0.016f);
                _brain.Execute(Repo, 0.016f);
                Repo.FlushCommandBuffers();
            }

            public void Start(string json = "{}")
                => Repo.Bus.PublishManaged(new AssignBehaviorEvent { Entity = Unit, BehaviorName = BehaviorNames.CivilianHsm, JsonParams = json, Origin = BehaviorOrigin.Superior });

            public unsafe string State()
            {
                Assert.True(Registry.TryGetId(BehaviorNames.CivilianHsm, out int id));
                Assert.True(Registry.TryGetDefinition(id, out var def));
                if (!RootHsmAccess.TryGetInstance(Repo, Unit, out byte* ptr, out int size)) return "-";
                ushort* leaves = Fhsm.Kernel.HsmKernel.GetActiveLeafIds(ptr, size, out int count);
                return count == 0 || leaves[0] == 0xFFFF ? "-" : def!.HsmMetadata?.GetStateName(leaves[0]) ?? $"State_{leaves[0]}";
            }

            public CivilianMode Mode => CivilianMind.ModeOf(Repo, Unit);
            public void Fear(float fear) => Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(Unit).Value = fear;   // ⭐ CE-4628 — his fear is the shared Fear
            public ref readonly LocomotionChannel Loco => ref Repo.GetComponentRO<LocomotionChannel>(Unit);
            public StanceId Stance => Repo.GetComponentRO<StanceIntent>(Unit).TargetStance;
            public void Health(float current) => Repo.GetComponentRW<Health>(Unit).Current = current;

            /// <summary>⭐ CE-2322 — what his task slot runs now (a task or a reaction).</summary>
            public string? TaskName => Registry.TryGetName(Repo.GetComponent<BehaviorState>(Unit).ActiveBehaviorHash, out var n) ? n : null;
            public BehaviorOrigin TaskOrigin => Repo.GetComponent<BehaviorState>(Unit).Origin;
            public void Order(string behaviour)
                => Repo.Bus.PublishManaged(new AssignBehaviorEvent { Entity = Unit, BehaviorName = behaviour, JsonParams = "{}", Origin = BehaviorOrigin.Superior });
            public void StartSop(string name)
                => Repo.Bus.PublishManaged(new AssignSopEvent { Entity = Unit, BehaviorName = name, JsonParams = "{}", Origin = BehaviorOrigin.Superior });
            public void Run(double seconds) { for (double t = 0; t < seconds; t += 0.016) Tick(); }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13395</c> (📄 docs/DESIGN_Civilians_And_Crowd_Control.md §7.14c DP-7) — calm again, she sees her bag lie a few metres off, walks to it, bends, picks it up and goes back to her day. Somebody who
        /// lost none leaves it there. 🔴 Red-proof (compiling): the Lost test dropped ⇒ any passer-by takes the first bag he sees.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13395_CalmAgain_ShePicksUpHerOwnBag(bool hers)
        {
            var w = new World();
            foreach (var reg in new System.Action[]
            {
                () => { if (!w.Repo.IsComponentTypeRegistered<WeaponPosture>()) w.Repo.RegisterComponent<WeaponPosture>(); },
                () => { if (!w.Repo.IsComponentTypeRegistered<HeldBag>()) w.Repo.RegisterComponent<HeldBag>(); },
            }) reg();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var lying = new Fdp.Interfaces.TkbTemplate("Handbag", Bags.LyingType);
            lying.AddDescriptor(new HandItemDto { LiesSeconds = 3600f, Laid = true });
            db.Register(lying);
            w.Repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            w.Repo.SetAuthority<BehaviorState>(w.Unit, true);
            w.Repo.AddComponent(w.Unit, new WeaponPosture());
            if (hers) w.Repo.AddComponent(w.Unit, new HeldBag { Lost = 1 });
            var at = new Vector3(108, 200, 0);
            var bag = w.Repo.CreateEntity();
            w.Repo.AddComponent(bag, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            w.Repo.AddComponent(bag, new BallisticProjectile { Ammo = Bags.LyingType, Warhead = WarheadRound.Landed | WarheadRound.Lingers, FuzeRemaining = 3600f, OriginalShooter = w.Unit });
            w.Start();
            for (int i = 0; i < 6; i++) w.Tick();
            Assert.Equal(hers ? "Fetch" : "Routine", w.State());
            if (!hers) return;
            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(107.4f, 200, 0);   // she walked there
            var things = new Fdp.Toolkit.Combat.Systems.RoundPickUpSystem();
            for (int i = 0; i < 8; i++) { w.Tick(); for (int k = 0; k < 2; k++) { w.Repo.Bus.SwapBuffers(); things.Execute(w.Repo, 0.016f); } }   // asked and granted, then received
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.False(w.Repo.IsAlive(bag));
            Assert.Equal(HeldItemKind.Bag, HeldItems.Of(w.Repo, w.Unit));
            Assert.False(Bags.LostHis(w.Repo, w.Unit));
            Assert.Equal("Routine", w.State());
        }

        // ── ⭐ CE-7030 / CE-7031 (City Battle §3c) — curious at a distance, some film; a bold few stay close ──────────────────────

        /// <summary>He HEARD fighting from <paramref name="from"/> just now (what CivilianFearSystem writes on a shot or a blast).</summary>
        private static void Heard(World w, Vector3 from)
        {
            ref var fear = ref w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit);
            fear.FrightFrom = from; fear.HasFrightFrom = 1; fear.HeardAt = (Fdp.Core.SimInstant)w.Repo.SimulationTime;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-7030</c> — with watching ON: fighting heard 400 m off ⇒ he stops and WATCHES (mode Watch, not moving); 20 s with nothing
        /// heard ⇒ back to his routine; fighting heard 80 m off ⇒ not curious (too close for an ordinary man); fear past the alarm ⇒ Alarmed
        /// from Watch. With watching OFF (the default) the same far fighting leaves his routine alone. ✅ Red-proof: the <c>Curious</c> guard
        /// always false ⇒ no Watch.
        /// </summary>
        [Fact]
        public void CE7030_FarFighting_HeStopsAndWatches_NearFrightens_OffByDefault()
        {
            var w = new World();
            w.Start("{\"WatchMaxMetres\":600}");
            w.Run(0.5);
            Heard(w, new Vector3(100f, 600f, 0f));                       // 400 m
            w.Run(0.3);
            Assert.Equal(CivilianMode.Watch, w.Mode);
            Assert.Equal("Watch", w.State());
            w.Run(21);                                                    // nothing heard since
            Assert.Equal(CivilianMode.Routine, w.Mode);
            Heard(w, new Vector3(100f, 280f, 0f));                       // 80 m: too close to stand and look
            w.Run(0.3);
            Assert.NotEqual(CivilianMode.Watch, w.Mode);
            Heard(w, new Vector3(100f, 600f, 0f));
            w.Run(0.3);
            Assert.Equal(CivilianMode.Watch, w.Mode);
            w.Fear(0.9f);
            w.Run(0.3);
            Assert.True(w.Mode is CivilianMode.Alarmed or CivilianMode.Panic, $"{w.Mode}");

            var off = new World();
            off.Start();
            off.Run(0.5);
            Heard(off, new Vector3(100f, 600f, 0f));
            off.Run(0.3);
            Assert.Equal(CivilianMode.Routine, off.Mode);
        }

        /// <summary>
        /// ⭐ <c>CE-7031</c> — a BOLD man (share 1 = everyone): fighting 80 m off still only makes him watch (an ordinary man is not curious that
        /// close), and fear that alarms an ordinary man (0.5 &gt; the 0.3 alarm) leaves him watching — he is alarmed only at twice the fear.
        /// ✅ Red-proof: <c>Bold</c> always false ⇒ no Watch at 80 m.
        /// </summary>
        [Fact]
        public void CE7031_ABoldManWatchesCloser_AndTakesMoreFearToAlarm()
        {
            var w = new World();
            w.Start("{\"WatchMaxMetres\":600,\"BoldShare\":1}");
            w.Run(0.5);
            Heard(w, new Vector3(100f, 280f, 0f));                       // 80 m
            w.Run(0.3);
            Assert.Equal(CivilianMode.Watch, w.Mode);
            w.Fear(0.5f);
            w.Run(0.3);
            Assert.Equal(CivilianMode.Watch, w.Mode);
            w.Fear(0.9f);
            w.Run(0.3);
            Assert.True(w.Mode is CivilianMode.Alarmed or CivilianMode.Panic, $"{w.Mode}");
        }

        // ── ⭐ CE-13313 (Urban Incident §21.2, SD-5) — the walking wounded ──────────────────────────────────────────────────

        /// <summary>The solver's answer for his collection-point ask, written on the child sensor (this world runs no solver).</summary>
        private static void AnswerCollectionPoint(World w, Vector3 at)
        {
            var asked = Entity.Null;
            foreach (var e in w.Repo.Query().With<Fdp.Toolkit.Spatial.Eqs.EqsSensor>().With<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>().Build())
                if (w.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(e) is { } sensor && sensor.ContextSlot0 == w.Unit
                    && sensor.BlueprintId == Fdp.Toolkit.Spatial.Eqs.FindCollectionPoint.BlueprintId) asked = e;
            Assert.False(asked.IsNull, "he asked for a collection point");
            ref var buffer = ref w.Repo.GetComponentRW<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(asked);
            buffer.GetSpanRW()[0] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = at.X, PositionY = at.Y, PositionZ = at.Z };
            buffer.Count = 1;
            buffer.LastUpdateTick = 1;
        }

        private static unsafe MoveToParams Walk(World w)
        {
            var loco = w.Loco;
            Assert.Equal(NavigationConstants.ActionIdMoveTo, loco.ActiveAction);
            return *(MoveToParams*)loco.Params;
        }

        private static World Hurt(float health)
        {
            var w = new World();
            w.Start();
            for (int i = 0; i < 4; i++) w.Tick();
            w.Health(health);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Casualty", w.State());
            return w;
        }

        /// <summary>⭐ A wounded man walks, standing, at 0.8 m/s to the collection point the query answered, and waits there crouched.
        /// 🔴 Red-proof (compiles): the walk issued at <c>WalkSpeed</c> ⇒ 1.4 m/s ⇒ red.</summary>
        [Fact]
        public void CE13313_AWoundedMan_WalksToTheCollectionPoint_AndWaitsThereCrouched()
        {
            var w = Hurt(40f);
            AnswerCollectionPoint(w, new Vector3(130f, 240f, 0f));
            for (int i = 0; i < 4; i++) w.Tick();
            var walk = Walk(w);
            Assert.Equal((130f, 240f), (walk.Destination.X, walk.Destination.Y));
            Assert.Equal(CivilianBehavior.DefaultWoundedWalkSpeed, walk.Speed, 3);
            Assert.Equal(StanceId.Standing, w.Stance);
            Assert.Equal(CivilianMode.Casualty, w.Mode);

            w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;   // he is there
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal(StanceId.Crouched, w.Stance);
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);
            Assert.Equal("Casualty", w.State());
        }

        /// <summary>
        /// ⭐⭐ <c>CE-15056</c> — a medic has CLAIMED the hurt man: he stops where he is and waits for him (📐 before, the medic followed him for 60 m); told which ambulance to get into, he walks to it
        /// on his own feet, still a casualty; the claim gone, he goes his own way again. 🔴 Red-proofs (compiling): the claim never read ⇒ he walks on · <c>Boards</c> not taken ⇒ he stays.
        /// </summary>
        [Fact]
        public void CE15056_AClaimedHurtMan_WaitsForTheMedic_AndWalksToTheAmbulanceHeIsTold()
        {
            var w = Hurt(40f);
            AnswerCollectionPoint(w, new Vector3(130f, 240f, 0f));
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);   // on his way

            var medic = w.Repo.CreateEntity();
            var claim = new Fdp.Toolkit.Combat.Components.CasualtyClaim { Casualty = (long)w.Unit.PackedValue, Until = 1000 };
            w.Repo.AddComponent(medic, claim);
            for (int i = 0; i < 40; i++) w.Tick();
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);
            Assert.Equal(StanceId.Crouched, w.Stance);

            var ambulance = w.Repo.CreateEntity();
            w.Repo.AddComponent(ambulance, new SimTransform { Position = new Vector3(120f, 200f, 0f), Rotation = Quaternion.Identity });
            w.Repo.AddComponent(ambulance, new PassengerBuffer());
            if (!w.Repo.HasComponent<InteractionChannel>(w.Unit)) w.Repo.AddComponent(w.Unit, new InteractionChannel());
            claim.Boards = ambulance;
            w.Repo.SetComponent(medic, claim);
            for (int i = 0; i < 40; i++) w.Tick();
            var walk = Walk(w);
            Assert.True(Vector2.Distance(new Vector2(walk.Destination.X, walk.Destination.Y), new Vector2(120f, 200f)) < 5f, $"to the ambulance, not {walk.Destination}");
            Assert.Equal(CivilianBehavior.ToAmbulanceMps, walk.Speed, 3);
            Assert.Equal("Casualty", w.State());
        }

        /// <summary>⭐ No collection point answered ⇒ he walks to the point 60 m from the fright, straight away; with no fright he crouches where he is.
        /// 🔴 Red-proof (compiles): the point 60 m from HIM instead ⇒ (100, 260) ⇒ red.</summary>
        [Fact]
        public void CE13313_WithNoCollectionPoint_HeWalksClearOfTheBlast()
        {
            var w = new World();
            w.Start();
            for (int i = 0; i < 4; i++) w.Tick();
            Heard(w, new Vector3(100f, 180f, 0f));                       // 20 m south of him (100, 200)
            w.Health(40f);
            w.Run(CivilianBehavior.ShelterWaitSeconds + 0.5);
            var walk = Walk(w);
            Assert.Equal(100f, walk.Destination.X, 2);
            Assert.Equal(180f + CivilianBehavior.DefaultClearOfBlastMetres, walk.Destination.Y, 2);

            var quiet = Hurt(40f);
            quiet.Run(CivilianBehavior.ShelterWaitSeconds + 0.5);
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, quiet.Loco.ActiveAction);
            Assert.Equal(StanceId.Crouched, quiet.Stance);
        }

        /// <summary>⭐ An incapacitated man lies and asks nothing; a wounded one who gets worse on the way stops and lies.
        /// 🔴 Red-proof (compiles): the injury tested only before the ask ⇒ the worse man walks on ⇒ red.</summary>
        [Fact]
        public void CE13313_AnIncapacitatedMan_Lies_AlsoWhenHeGetsWorseOnTheWay()
        {
            var down = Hurt(20f);
            down.Run(CivilianBehavior.ShelterWaitSeconds + 0.5);
            Assert.Equal(StanceId.Prone, down.Stance);
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, down.Loco.ActiveAction);

            var w = Hurt(40f);
            AnswerCollectionPoint(w, new Vector3(130f, 240f, 0f));
            for (int i = 0; i < 4; i++) w.Tick();
            Walk(w);
            w.Health(20f);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal(StanceId.Prone, w.Stance);
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);
        }

        // ── ⭐ CE-13312 (Urban Incident §21.1, SD-1…SD-3) — civilians after a blast ─────────────────────────────────────────

        private static bool Freezes(Entity e) => CivilianBehavior.Frozen(CivilianBehavior.Defaults(), e);

        /// <summary>He heard it just now from <paramref name="from"/> (what CivilianFearSystem writes), and it terrifies him.</summary>
        private static void Blast(World w, Vector3 from, Fdp.Toolkit.Tkb.Domain.SoundSourceClass what = Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Explosion)
        {
            ref var fear = ref w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit);
            fear.FrightFrom = from; fear.HasFrightFrom = 1; fear.LastClass = (byte)what;
            fear.HeardAt = fear.LastFrightAt = (Fdp.Core.SimInstant)w.Repo.SimulationTime;
            fear.Value = 1f;
        }

        private static World Walking(System.Func<Entity, bool> who)
        {
            var w = new World(who);
            w.Start();
            for (int i = 0; i < 4; i++) w.Tick();
            return w;
        }

        private static GestureKind Gesture(World w) => Gestures.Of(w.Repo, w.Unit);

        /// <summary>⭐ SD-2 / SD-3 — a blast drops him flat for his own 2–4 s; then he runs, waving (PanicRun), to the point 60 m from it, and stops waving when
        /// there. 🔴 Red-proofs (compile): the flee goal the fixed <c>FleeMetres</c> step ⇒ red; the gesture never cleared ⇒ red.</summary>
        [Fact]
        public void CE13312_ABlast_DropsHimFlat_ThenHeRunsClearOfIt()
        {
            var w = Walking(e => !Freezes(e));
            double from = w.Repo.SimulationTime;
            Blast(w, new Vector3(100f, 180f, 0f));                        // 20 m south of him (100, 200)
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("Drop", w.State());
            Assert.Equal(StanceId.Prone, w.Stance);
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);

            while (w.State() == "Drop" && w.Repo.SimulationTime - from < 6) w.Tick();
            Assert.InRange(w.Repo.SimulationTime - from, 2.0, 4.1);
            Assert.Equal("Panic", w.State());
            w.Tick();
            var run = Walk(w);
            Assert.Equal(100f, run.Destination.X, 2);
            Assert.Equal(180f + CivilianBehavior.DefaultClearOfBlastMetres, run.Destination.Y, 2);
            Assert.Equal(StanceId.Standing, w.Stance);
            Assert.Equal(GestureKind.PanicRun, Gesture(w));

            w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;
            w.Tick();
            Assert.Equal(GestureKind.None, Gesture(w));
        }

        /// <summary>⭐⭐ <c>CE-13483</c> — one who FREEZES at a blast 20 m off runs clear of it once the freeze lets go; he does not creep about beside it. 🔴 Red-proof: the cower's way to Panic out of the machine ⇒ he goes
        /// Alarmed → Routine where he is.</summary>
        [Fact]
        public void CE13483_TheFrozenMan_RunsClear_OnceHeComesRound()
        {
            var w = Walking(e => Freezes(e));
            double from = w.Repo.SimulationTime;
            Blast(w, new Vector3(100f, 180f, 0f));
            while (w.State() != "Cower" && w.Repo.SimulationTime - from < 6) w.Tick();
            Assert.Equal("Cower", w.State());
            w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit).Value = CivilianBehavior.Defaults().PanicAt - 0.1f;   // it fades (CivilianFearSystem does not run here)
            w.Tick(); w.Tick();
            Assert.Equal("Panic", w.State());
            w.Tick();
            Assert.Equal(180f + CivilianBehavior.DefaultClearOfBlastMetres, Walk(w).Destination.Y, 2);
        }

        /// <summary>⭐⭐ <c>CE-13404</c> — the blast's EFFECT terrifies him before his HEARING has placed it (📐 lc-showcase-crowd-panic: Panic at 5.07 s, the bang's
        /// direction at 5.133 s): he panics with nothing to flee from yet, and RUNS as soon as he knows where from — never cowers for want of a first-tick flight.
        /// 🔴 Red-proof (compiles): the flight tried on the first tick only ⇒ he cowers ⇒ red.</summary>
        [Fact]
        public void CE13404_PanickedBeforeHeKnowsWhereFrom_HeRunsOnceHeDoes()
        {
            var w = Walking(e => !Freezes(e));
            ref var fear = ref w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit);
            fear.Value = 1f; fear.HasFrightFrom = 0; fear.LastClass = 0;          // terrified, no direction yet
            fear.LastFrightAt = (Fdp.Core.SimInstant)w.Repo.SimulationTime;
            double from = w.Repo.SimulationTime;
            while (w.State() != "Panic" && w.Repo.SimulationTime - from < 2) w.Tick();
            Assert.Equal("Panic", w.State());
            w.Tick(); w.Tick();
            ref var heard = ref w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit);
            heard.FrightFrom = new Vector3(100f, 180f, 0f); heard.HasFrightFrom = 1; heard.LastClass = (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Explosion;
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("Panic", w.State());
            var run = Walk(w);
            Assert.Equal(100f, run.Destination.X, 2);
            Assert.Equal(180f + CivilianBehavior.DefaultClearOfBlastMetres, run.Destination.Y, 2);
            w.Run(CivilianBehavior.ShelterWaitSeconds + 0.5);
            Assert.NotEqual("Cower", w.State());
        }

        /// <summary>⭐ SD-1 / SD-3 — he gets up with the fear the blast GAVE him, not what is left after lying flat: a blast 35 m off (fear 0.66, past
        /// panic 0.6) that fades to 0.45 during his 2–4 s drop still sends him running. 🔴 Red-proof (compiles): the getting-up guards read only
        /// today's fear ⇒ he gets up Alarmed and stays crouched beside the bomb (📌 ir-blast-civilians: five of eight far men).</summary>
        [Fact]
        public void CE13312_HeGetsUp_WithTheFearTheBlastGaveHim_NotWhatFadedWhileDown()
        {
            var w = Walking(e => !Freezes(e));
            double from = w.Repo.SimulationTime;
            Blast(w, new Vector3(100f, 165f, 0f));
            w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit).Value = 0.66f;
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("Drop", w.State());
            w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit).Value = 0.45f;   // what CivilianFearSystem's fade leaves by the time he rises
            while (w.State() == "Drop" && w.Repo.SimulationTime - from < 6) w.Tick();
            Assert.Equal("Panic", w.State());
        }

        /// <summary>⭐ Leaving the panic (no shelter answered) he stops waving even if he never got there. 🔴 Red-proof (compiles): the clear in
        /// <c>Deactivate_Panic</c> removed ⇒ red.</summary>
        [Fact]
        public void CE13312_LeavingThePanic_EndsThePanicRunGesture()
        {
            var w = Walking(e => !Freezes(e));
            Blast(w, new Vector3(100f, 180f, 0f), Fdp.Toolkit.Tkb.Domain.SoundSourceClass.SmallArms);
            for (int i = 0; i < 6; i++) w.Tick();
            Assert.Equal("Panic", w.State());
            Assert.Equal(GestureKind.PanicRun, Gesture(w));
            for (int i = 0; i < 400 && w.State() == "Panic"; i++) w.Tick();
            Assert.Equal("Cower", w.State());
            Assert.Equal(GestureKind.None, Gesture(w));
        }

        /// <summary>⭐ SD-1 — one man in five freezes, drawn from who he is: after the drop (or from the alarm) he cowers crouched and never panics.
        /// 🔴 Red-proof (compiles): <c>PanickedAndFlees</c> ignoring <c>Frozen</c> ⇒ he panics ⇒ red.</summary>
        [Fact]
        public void CE13312_AFrozenMan_CowersAfterTheDrop_NeverPanics()
        {
            int frozen = 0;
            var p = CivilianBehavior.Defaults();
            for (int i = 1; i <= 1000; i++)
            {
                var man = new Entity(i, 1);
                Assert.Equal(CivilianBehavior.Frozen(p, man), CivilianBehavior.Frozen(p, man));
                if (CivilianBehavior.Frozen(p, man)) frozen++;
            }
            Assert.InRange(frozen, 150, 250);

            var w = Walking(Freezes);
            Blast(w, new Vector3(100f, 180f, 0f));
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("Drop", w.State());
            for (int i = 0; i < 300; i++) { w.Tick(); Assert.NotEqual("Panic", w.State()); }
            Assert.Equal("Cower", w.State());
            Assert.Equal(StanceId.Crouched, w.Stance);

            var alarmed = Walking(Freezes);
            alarmed.Fear(1f);                                              // terrified, no blast
            for (int i = 0; i < 20; i++) { alarmed.Tick(); Assert.NotEqual("Panic", alarmed.State()); }
            Assert.Equal("Cower", alarmed.State());
        }

        /// <summary>⭐ Gunfire is not a blast: no drop, the panic as before and the fixed <c>FleeMetres</c> step. 🔴 Red-proof (compiles): <c>BlastFright</c>
        /// taking any heard class ⇒ red.</summary>
        [Fact]
        public void CE13312_GunfireNeverDropsHim()
        {
            var w = Walking(e => !Freezes(e));
            Blast(w, new Vector3(100f, 180f, 0f), Fdp.Toolkit.Tkb.Domain.SoundSourceClass.SmallArms);
            for (int i = 0; i < 6; i++) { w.Tick(); Assert.NotEqual("Drop", w.State()); }
            Assert.Equal("Panic", w.State());
            var run = Walk(w);
            Assert.Equal(200f + CivilianBehavior.DefaultFleeMetres, run.Destination.Y, 2);
        }

        /// <summary>⭐ A wound beats the drop: a man wounded by the blast walks off (row 2), also one already flat. 🔴 Red-proof (compiles): <c>Drop</c> left out of
        /// the casualty edges ⇒ the man wounded while flat stays flat ⇒ red.</summary>
        [Fact]
        public void CE13312_AWoundedMan_IsACasualty_NotADrop()
        {
            var w = Walking(e => !Freezes(e));
            Blast(w, new Vector3(100f, 180f, 0f));
            w.Health(40f);
            for (int i = 0; i < 4; i++) { w.Tick(); Assert.NotEqual("Drop", w.State()); }
            Assert.Equal("Casualty", w.State());

            var flat = Walking(e => !Freezes(e));
            Blast(flat, new Vector3(100f, 180f, 0f));
            for (int i = 0; i < 3; i++) flat.Tick();
            Assert.Equal("Drop", flat.State());
            flat.Health(40f);
            for (int i = 0; i < 3; i++) flat.Tick();
            Assert.Equal("Casualty", flat.State());
        }

        /// <summary>⭐ SD-2 — every civilian drops on a blast, a protester and a rioter too. 🔴 Red-proof (compiles): the Protest / Riot → Drop edges removed ⇒ red.</summary>
        [Fact]
        public void CE13312_ABlast_DropsAProtesterAndARioter()
        {
            foreach (var riots in new[] { false, true })
            {
                var w = new World(e => !Freezes(e));
                w.Start("{\"Protest\":true,\"ProtestAt\":[130,200,0]}");
                for (int i = 0; i < 4; i++) w.Tick();
                if (riots) w.Repo.GetComponentRW<CivilianState>(w.Unit).Anger = 1f;
                for (int i = 0; i < 4; i++) w.Tick();
                Assert.Equal(riots ? "Riot" : "Protest", w.State());
                Blast(w, new Vector3(100f, 180f, 0f));
                for (int i = 0; i < 3; i++) w.Tick();
                Assert.Equal("Drop", w.State());
                Assert.Equal(StanceId.Prone, w.Stance);
            }
        }

        /// <summary>He panics and runs after a blast 20 m south of him, and the shelter query has answered <paramref name="shelters"/> buildings.</summary>
        private static World RunningFromABlast(int shelters)
        {
            var w = Walking(e => !Freezes(e));
            Blast(w, new Vector3(100f, 180f, 0f));
            for (int i = 0; i < 400 && w.State() != "Panic"; i++) w.Tick();
            w.Tick();
            Assert.Equal("Panic", w.State());
            var asked = Entity.Null;
            foreach (var e in w.Repo.Query().With<Fdp.Toolkit.Spatial.Eqs.EqsSensor>().With<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>().Build())
                if (w.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(e).ContextSlot0 == w.Unit) asked = e;
            Assert.False(asked.IsNull, "he asked for a shelter");
            ref var buffer = ref w.Repo.GetComponentRW<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(asked);
            buffer.GetSpanRW()[0] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = 130f, PositionY = 230f };
            buffer.Count = shelters;
            buffer.LastUpdateTick = 1;
            return w;
        }

        private static void StandAt(World w, float y) => w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(100f, y, 0f);

        /// <summary>⭐ SD-3 — after a blast he runs until clear before the answer takes him: shelter (or cower, none) only from 59 m; a run that ended short is not
        /// held. 🔴 Red-proof (compiles): the gate removed ⇒ he leaves the panic at once ⇒ red.</summary>
        [Theory]
        [InlineData(1, "Shelter")]
        [InlineData(0, "Cower")]
        public void CE13312_AfterABlast_HeIsClearBeforeHeTakesShelter(int shelters, string then)
        {
            var w = RunningFromABlast(shelters);
            for (int i = 0; i < 10; i++) w.Tick();
            Assert.Equal("Panic", w.State());
            StandAt(w, 238f);                                             // 58 m from the blast
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Panic", w.State());
            StandAt(w, 239.5f);                                           // 59.5 m
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal(then, w.State());

            var stopped = RunningFromABlast(shelters);
            StandAt(stopped, 238f);
            stopped.Repo.GetComponentRW<LocomotionChannel>(stopped.Unit).Status = Fbt.NodeStatus.Success;   // arrived within the arrival radius
            for (int i = 0; i < 4; i++) stopped.Tick();
            Assert.Equal(then, stopped.State());
        }

        // ── ⭐ CE-2322 (AQ97 D, R-2062) — a civilian's fear reacts on ANY task ─────────────────────────────────────────────────

        /// <summary>
        /// ⭐⭐ AQ97 D2 / D3 — a civilian ORDERED to do something else (here: hold, Idle) still reacts: frightened past the alarm his SOP
        /// pauses the order with <c>CivilianReact</c> (he stops and crouches — the HSM's own Alarmed); calm again, the reaction is done and his
        /// order restarts. 🔴 Red before: nothing but his HSM read his fear, so an ordered civilian walked on through gunfire.
        /// ✅ Red-proof: the SOP's react row removed ⇒ he keeps holding upright ⇒ red.
        /// </summary>
        [Fact]
        public void CE2322_AnOrderedCivilian_StillReacts_AndHisOrderRestartsWhenHeCalms()
        {
            var w = new World();
            w.Order("Idle");
            w.StartSop("CivilianSop");
            w.Run(0.3);
            Assert.Equal("Idle", w.TaskName);
            CivilianMind.Ensure(w.Repo, w.Unit);
            w.Fear(0.4f);                                                       // past the alarm (0.3), short of panic (0.6)
            w.Run(0.2);
            Assert.Equal(BehaviorNames.CivilianReact, w.TaskName);
            Assert.Equal(BehaviorOrigin.Reaction, w.TaskOrigin);
            Assert.True(w.Mode is CivilianMode.Alarmed or CivilianMode.Panic, $"{w.Mode}");
            Assert.Equal(StanceId.Crouched, w.Stance);

            w.Fear(0.05f);                                                      // calm (below 0.1)
            w.Run(0.3);
            Assert.Equal("Idle", w.TaskName);                                   // the order is back, at its own rank
            Assert.Equal(BehaviorOrigin.Superior, w.TaskOrigin);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13382</c> — the civilian machine and <c>CivilianReact</c> bind the same fear states at the same offset: ONE key, and the last one BUILT owns it. Whichever is built last (a start-up, another
        /// test, a behaviour hot reload builds them again), an ordered man still reacts and a man on his routine still panics.
        /// 🔴 Red-proof: the binder asks for the whole block again ⇒ red when the bigger one is built last, and only then.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13382_TheTwoCivilianMachines_WorkInEitherBuildOrder(bool routineLast)
        {
            var ordered = new World();
            ordered.Order("Idle");
            ordered.StartSop("CivilianSop");
            var free = new World();
            free.Order(BehaviorNames.CivilianHsm);
            if (routineLast) { CivilianBehavior.BuildCivilianReact(); CivilianBehavior.BuildCivilianMachine(); }
            else { CivilianBehavior.BuildCivilianMachine(); CivilianBehavior.BuildCivilianReact(); }
            foreach (var w in new[] { ordered, free })
            {
                w.Run(0.3);
                CivilianMind.Ensure(w.Repo, w.Unit);
                w.Fear(0.4f);
                w.Run(0.2);
                Assert.True(w.Mode is CivilianMode.Alarmed or CivilianMode.Panic, $"{w.Mode}");
            }
            Assert.Equal(BehaviorNames.CivilianReact, ordered.TaskName);
            Assert.Equal(BehaviorNames.CivilianHsm, free.TaskName);
        }

        // ── ⭐ CE-13375 — the man in custody (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md § CE-13375, D1 / D2) ──

        private static Entity Holder(World w, Vector3 at)
        {
            var h = w.Repo.CreateEntity();
            w.Repo.AddComponent(h, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            return h;
        }

        private static void Custody(World w, byte detained, byte restrained, Entity by)
        {
            if (!w.Repo.HasComponent<Fdp.Toolkit.Civilians.Custody>(w.Unit)) w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Civilians.Custody());
            ref var c = ref w.Repo.GetComponentRW<Fdp.Toolkit.Civilians.Custody>(w.Unit);
            c.Detained = detained; c.Restrained = restrained; c.HeldBy = by;
        }

        /// <summary>⭐ On any task a detained man stands, hands up; restrained he is cuffed and walks after his holder; released, his task is back.
        /// 🔴 Red-proof: the SOP's custody row removed; the walk not issued.</summary>
        [Fact]
        public void CE13375_AManInCustody_StandsOrFollowsHisHolder_OnAnyTask_AndGoesBackToItWhenReleased()
        {
            var w = new World();
            w.Order(BehaviorNames.Surrender);
            w.StartSop("CivilianSop");
            w.Run(0.3);
            Assert.Equal(BehaviorNames.Surrender, w.TaskName);
            var guard = Holder(w, new Vector3(106, 200, 0));

            Custody(w, 1, 0, guard);
            w.Run(0.3);
            Assert.Equal(BehaviorNames.Held, w.TaskName);
            Assert.Equal(GestureKind.HandsUp, Gesture(w));
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);   // detained: he stands, however far the guard is

            Custody(w, 1, 1, guard);
            w.Run(0.3);
            Assert.Equal(GestureKind.Cuffed, Gesture(w));
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);
            Assert.True(System.MathF.Abs(Vector3.Distance(Walk(w).Destination, new Vector3(106, 200, 0)) - HeldBehavior.BesideM) < 0.01f, $"{Walk(w).Destination}");   // ⭐ CE-13472 — beside him

            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(105, 200, 0);
            w.Run(0.2);
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);   // at his holder: he stands

            Custody(w, 0, 0, Entity.Null);
            w.Run(0.3);
            Assert.Equal(BehaviorNames.Surrender, w.TaskName);
            Assert.NotEqual(GestureKind.Cuffed, Gesture(w));
        }

        /// <summary>⭐ The gate: nobody in custody ⇒ no <c>Held</c>. 🔴 Red-proof: <c>InCustody</c> returning true.</summary>
        [Fact]
        public void CE13375_AFreeMan_IsNeverHeld()
        {
            var w = new World();
            w.Order("Idle");
            w.StartSop("CivilianSop");
            for (int i = 0; i < 40; i++)
            {
                w.Tick();
                Assert.NotEqual(BehaviorNames.Held, w.TaskName);   // every tick: a Held that ends at once would hide behind the restart
            }
            Assert.Equal("Idle", w.TaskName);
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);
        }

        /// <summary>⭐ AQ97 D2 — on his routine the HSM keeps his fear itself: the SOP stands aside (no second reaction on top of the HSM's).</summary>
        [Fact]
        public void CE2322_OnHisRoutine_HisSopStandsAside_TheHsmReacts()
        {
            var w = new World();
            w.Start();
            w.StartSop("CivilianSop");
            w.Run(0.3);
            w.Fear(0.4f);
            w.Run(0.3);
            Assert.Equal(BehaviorNames.CivilianHsm, w.TaskName);
            Assert.Equal("Alarmed", w.State());
        }

        /// <summary>⭐ AQ97 D3 — the reaction is the HSM's fear, not a copy: every edge among the fear states of <c>CivilianHsm</c> exists in
        /// <c>CivilianReact</c> with the same guard (its way back to the routine is the reaction's end, Done), and every state runs the same
        /// activity. ✅ Red-proof: an edge dropped from the reaction ⇒ red.</summary>
        [Fact]
        public void CE2322_TheReaction_HasTheHsmsFearEdges()
        {
            var fear = new System.Collections.Generic.HashSet<string> { "Alarmed", "Panic", "Shelter", "Inside", "Cower", "Casualty", "Drop" };
            System.Collections.Generic.HashSet<string> Edges(Fhsm.Compiler.Graph.StateMachineGraph g, string home)
            {
                var set = new System.Collections.Generic.HashSet<string>();
                foreach (var st in g.States.Values)
                {
                    if (!fear.Contains(st.Name)) continue;
                    foreach (var t in st.Transitions)
                    {
                        string to = t.Target?.Name ?? "?";
                        if (to == home) to = "Done";
                        // the guard's METHOD (its name carries the state's byte offset in its own blackboard — "@0@104" vs "@0@72")
                        string guard = (t.GuardFunction ?? "").Split('@')[0];
                        if (fear.Contains(to) || to == "Done") set.Add($"{st.Name}->{to}:{guard}");
                    }
                }
                return set;
            }
            var hsm = Edges(Hrot.AI.Behaviors.Brains.CivilianBehavior.BuildCivilianMachine(), "Routine");
            var react = Edges(Hrot.AI.Behaviors.Brains.CivilianBehavior.BuildCivilianReact(), "Done");
            Assert.NotEmpty(hsm);
            foreach (var e in hsm) Assert.True(react.Contains(e), $"missing {e}; the reaction has: {string.Join(" | ", react)}");
        }

        /// <summary>⭐ <c>CE-13405</c> — the gate: a man with no <c>talkShare</c> never talks; a talker who stands stops and looks for a partner, and with nobody about goes back
        /// to his day and rests from it. 🔴 Red-proofs: <c>TalkDue</c> ignoring the share · the seek never ending.</summary>
        [Fact]
        public void CE13405_OnlyATalker_LooksForSomebodyToTalkTo_AndGivesUpAlone()
        {
            var silent = new World();
            silent.Start("{\"WanderRadius\":8}");
            for (int i = 0; i < 4000; i++) { Arrive(silent); silent.Tick(); Assert.NotEqual("Talk", silent.State()); }

            var w = new World();
            w.Start("{\"WanderRadius\":8,\"TalkShare\":1}");
            bool talked = false, sought = false;
            for (int i = 0; i < 4000 && !(talked && w.State() == "Routine"); i++)
            {
                Arrive(w);   // no executor here: a walk ends when we say so, and he stands
                w.Tick();
                if (w.State() != "Talk") continue;
                talked = true;
                sought |= w.Repo.HasComponent<Partner>(w.Unit) && w.Repo.GetComponentRO<Partner>(w.Unit).Seeking == 1;
            }
            Assert.True(talked && sought);
            Assert.Equal("Routine", w.State());
            Assert.Equal((byte)0, w.Repo.GetComponentRO<Partner>(w.Unit).Seeking);
            for (int i = 0; i < 1000; i++) { Arrive(w); w.Tick(); Assert.NotEqual("Talk", w.State()); }   // 16 s: he rests from it
        }

        /// <summary>⭐ <c>CE-13405</c> — two or more civilians of one world, all ticked as brains; a walk ends at its goal at once (there is no executor here).</summary>
        private sealed class Town
        {
            public readonly World W = new();
            public readonly System.Collections.Generic.List<Entity> Men = new();

            public Town(float[] shares, params Vector3[] at) : this(shares, "", at) { }

            public Town(float[] shares, string more, params Vector3[] at)
            {
                for (int i = 0; i < at.Length; i++)
                {
                    var man = i == 0 ? W.Unit : W.Repo.CreateEntity();
                    if (i == 0) W.Repo.GetComponentRW<SimTransform>(man).Position = at[0];
                    else
                    {
                        W.Repo.AddComponent(man, new SimTransform { Position = at[i], Rotation = Quaternion.Identity });
                        W.Repo.AddComponent(man, new BehaviorState());
                        W.Repo.AddComponent(man, new LocomotionChannel());
                        W.Repo.AddComponent(man, new StanceIntent());
                        W.Repo.AddComponent(man, new Health { Current = 100f, Max = 100f });
                        W.Repo.AddComponent(man, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
                        CivilianMind.Ensure(W.Repo, man);
                    }
                    Men.Add(man);
                }
                W.Tick();
                for (int i = 0; i < Men.Count; i++)
                    W.Repo.Bus.PublishManaged(new AssignBehaviorEvent { Entity = Men[i], BehaviorName = BehaviorNames.CivilianHsm,
                        JsonParams = System.FormattableString.Invariant($"{{\"WanderRadius\":0.5,\"TalkShare\":{shares[i]}{more}}}"), Origin = BehaviorOrigin.Superior });
                Run(0.1);
            }

            public void Tick()
            {
                foreach (var man in Men)
                {
                    ref readonly var loco = ref W.Repo.GetComponentRO<LocomotionChannel>(man);
                    if (loco.ActiveAction != NavigationConstants.ActionIdMoveTo || loco.Status != Fbt.NodeStatus.Running) continue;
                    unsafe
                    {
                        fixed (byte* p = loco.Params)
                        {
                            var to = ((Fdp.Toolkit.Navigation.MoveToParams*)p)->Destination;
                            W.Repo.GetComponentRW<SimTransform>(man).Position = to;
                        }
                    }
                    W.Repo.GetComponentRW<LocomotionChannel>(man).Status = Fbt.NodeStatus.Success;
                }
                W.Tick();
            }

            public void Run(double seconds) { for (double t = 0; t < seconds; t += 0.016) Tick(); }
            public Entity With(int i) => Partners.Of(W.Repo, Men[i]);
            public GestureKind Gesture(int i) => Gestures.Of(W.Repo, Men[i]);
            public int Talking() { int n = 0; for (int i = 0; i < Men.Count; i++) if (Gesture(i) == GestureKind.Talking) n++; return n; }
            public Vector3 At(int i) => W.Repo.GetComponentRO<SimTransform>(Men[i]).Position.AsVector3;
        }

        private static readonly float[] Talkers = { 1f, 1f, 1f, 1f };

        /// <summary>⭐ <c>CE-13405</c> — two men who want to talk find each other, stand <see cref="Conversation.SpacingM"/> apart and take turns, one at a time; a man with no
        /// <c>talkShare</c> beside them is left out. 🔴 Red-proofs: the pairing not mutual · the floor given to the man who just spoke · the second speaking over the first.</summary>
        [Fact]
        public void CE13405_TwoTalkers_Pair_TakeTurns_OneAtATime()
        {
            var t = new Town(new[] { 1f, 1f, 0f }, new Vector3(100, 200, 0), new Vector3(103, 200, 0), new Vector3(101, 202, 0));
            var turns = new System.Collections.Generic.List<int>();
            for (double s = 0; s < 36; s += 0.016)
            {
                t.Tick();
                Assert.True(t.Talking() <= 1, "two talk at once");
                Assert.Equal(Entity.Null, t.With(2));
                for (int i = 0; i < 2; i++)
                    if (t.Gesture(i) == GestureKind.Talking && (turns.Count == 0 || turns[^1] != i)) turns.Add(i);
            }
            Assert.True(turns.Count >= 3, $"turns {turns.Count}");
            Assert.Equal((t.Men[1], t.Men[0]), (t.With(0), t.With(1)));
            Assert.InRange(Vector3.Distance(t.At(0), t.At(1)), Conversation.SpacingM - 0.1f, Conversation.SpacingM + 0.1f);
        }

        /// <summary>⭐ <c>CE-13405</c> — a third joins a standing pair, everybody speaks and only one at a time; a fourth is not let in; frightened, a man leaves, attends to
        /// nobody and the others go on. 🔴 Red-proofs: no joining · the ring not capped · the fright leaving <c>Partner</c> set.</summary>
        [Fact]
        public void CE13405_AThirdJoins_AFourthDoesNot_AndAFrightTakesAManOut()
        {
            var t = new Town(Talkers, new Vector3(100, 200, 0), new Vector3(103, 200, 0), new Vector3(101.5f, 203, 0), new Vector3(101.5f, 197, 0));
            var spoke = new bool[4];
            var away = new int[4];   // ticks in a row a man of the talk looks away from the one speaking
            for (double s = 0; s < 39; s += 0.016)
            {
                t.Tick();
                Assert.True(t.Talking() <= 1, "two talk at once");
                int speaker = -1;
                for (int i = 0; i < 4; i++)
                    if (t.Gesture(i) == GestureKind.Talking) { speaker = i; spoke[i] = true; }
                for (int i = 0; i < 4; i++)
                {
                    away[i] = speaker >= 0 && i != speaker && t.With(i) != Entity.Null && t.With(i) != t.Men[speaker] ? away[i] + 1 : 0;
                    Assert.True(away[i] < 20, "he does not look at the one speaking");
                }
            }
            Assert.Equal(3, spoke.Count(x => x));
            int left = System.Array.IndexOf(spoke, false);
            Assert.Equal(Entity.Null, t.With(left));

            int gone = System.Array.IndexOf(spoke, true);
            t.W.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(t.Men[gone]).Value = 3f;
            t.Run(0.5);
            Assert.Equal(Entity.Null, t.With(gone));
            Assert.NotEqual(GestureKind.Talking, t.Gesture(gone));
        }

        /// <summary>⭐ <c>CE-13405</c> — should four ever be linked (two joining one pair in the same tick), the one with the highest index leaves and the others stay.
        /// 🔴 Red-proof: nobody shed.</summary>
        [Fact]
        public void CE13405_AFourthWhoGotIn_LeavesAgain()
        {
            var t = new Town(new[] { 0f, 0f, 0f, 0f }, new Vector3(100, 200, 0), new Vector3(101, 200, 0), new Vector3(100, 201, 0), new Vector3(101, 201, 0));
            for (int i = 0; i < 4; i++) Partners.Set(t.W.Repo, t.Men[i], t.Men[i == 0 ? 1 : 0]);
            var p = CivilianBehavior.Defaults();
            for (int i = 3; i >= 2; i--)
            {
                var ws = new CivilianBehavior.TalkState { Share = 1f, Phase = (byte)CivilianBehavior.TalkPhase.Chat, Until = (SimInstant)1000 };
                CivilianBehavior.Talk(ref p, ref ws, t.Men[i], t.W.Repo);
                Assert.Equal(i == 3 ? CivilianBehavior.TalkPhase.Goodbye : CivilianBehavior.TalkPhase.Chat, (CivilianBehavior.TalkPhase)ws.Phase);
            }
        }

        /// <summary>Answers every man's seat search with these seats, as the SimHost's <c>FindBenchSeats</c> would (each a seat and its front, 0.7 m ahead).</summary>
        private static void AnswerSeats(Town t, params Vector3[] seats)
        {
            foreach (var e in t.W.Repo.Query().With<Fdp.Toolkit.Spatial.Eqs.EqsSensor>().With<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>().Build())
            {
                if (t.W.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(e).BlueprintId != Fdp.Toolkit.Spatial.Eqs.FindBenchSeats.BlueprintId) continue;
                ref var buffer = ref t.W.Repo.GetComponentRW<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(e);
                var span = buffer.GetSpanRW();
                for (int i = 0; i < seats.Length; i++)
                {
                    var front = seats[i] + new Vector3(0f, 0.7f, 0f);
                    span[2 * i] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = seats[i].X, PositionY = seats[i].Y, Flags = Fdp.Toolkit.Spatial.Eqs.EqsBench.Seat, FlagsMeaningful = Fdp.Toolkit.Spatial.Eqs.EqsBench.Seat, Score = -2 * i };
                    span[2 * i + 1] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = front.X, PositionY = front.Y, Flags = Fdp.Toolkit.Spatial.Eqs.EqsBench.Front, FlagsMeaningful = Fdp.Toolkit.Spatial.Eqs.EqsBench.Front, Score = -2 * i - 1 };
                }
                buffer.Count = 2 * seats.Length;
                buffer.LastUpdateTick = 1;
            }
        }

        private static bool Sits(Town t, int i) => t.Gesture(i) is GestureKind.Sitting or GestureKind.SittingTalking;

        private static void Step(Town t, params Vector3[] seats) { AnswerSeats(t, seats); t.Tick(); }

        private const string Sitters = ",\"BenchShare\":1,\"BenchMinSeconds\":20,\"BenchMaxSeconds\":30";
        private static readonly Vector3 SeatA = new(105, 200, 0), SeatB = new(105.6f, 200, 0);

        /// <summary>⭐ <c>CE-13406</c> — the gate: a man with no <c>benchShare</c> never looks for a seat. 🔴 Red-proof: the share not read.</summary>
        [Fact]
        public void CE13406_AManWithNoBenchShare_NeverSits()
        {
            var t = new Town(new[] { 0f, 0f }, new Vector3(100, 200, 0), new Vector3(101, 200, 0));
            for (int i = 0; i < 4000; i++) { Step(t, SeatA, SeatB); Assert.NotEqual("Bench", t.W.State()); Assert.False(Sits(t, 0) || Sits(t, 1)); }
        }

        /// <summary>⭐ <c>CE-13406</c> — two men, one seat: one sits on it, never both, and nobody sits without holding it; when his time is up he gets up and gives it up.
        /// 🔴 Red-proofs: a taken seat not skipped · the tie not checked · he never gets up.</summary>
        [Fact]
        public void CE13406_TwoMen_OneSeat_OnlyOneSits_AndGetsUpAfterHisTime()
        {
            var t = new Town(new[] { 0f, 0f }, Sitters, new Vector3(100, 200, 0), new Vector3(101, 201, 0));
            int sitter = -1;
            double since = 0, rose = 0;
            for (int i = 0; i < 4000; i++)
            {
                Step(t, SeatA);
                Assert.False(Sits(t, 0) && Sits(t, 1), "two on one seat");
                for (int m = 0; m < 2; m++)
                {
                    if (!Sits(t, m)) continue;
                    Assert.True(SeatClaims.Holds(t.W.Repo, t.Men[m], t.W.Repo.SimulationTime), "sits without holding");
                    if (sitter < 0) { sitter = m; since = t.W.Repo.SimulationTime; Assert.InRange(Vector3.Distance(t.At(m), SeatA), 0f, 0.2f); }
                }
                if (sitter >= 0 && rose == 0 && !Sits(t, sitter)) rose = t.W.Repo.SimulationTime;
            }
            Assert.True(sitter >= 0, "nobody sat");
            Assert.InRange(rose - since, 19.9, 30.5);
            Assert.False(SeatClaims.Taken(t.W.Repo, Entity.Null, SeatA, t.W.Repo.SimulationTime));
        }

        /// <summary>⭐ <c>CE-13406</c> — two seats: both sit, each on his own. A fright takes a sitter off his seat: he stands, and it is free. 🔴 Red-proofs: the gesture left on ·
        /// the claim not released.</summary>
        [Fact]
        public void CE13406_TwoSeats_BothSit_AndAFright_StandsThemUpAndFreesTheSeat()
        {
            var t = new Town(new[] { 0f, 0f }, Sitters, new Vector3(100, 200, 0), new Vector3(101, 201, 0));
            for (int i = 0; i < 1000 && !(Sits(t, 0) && Sits(t, 1)); i++) Step(t, SeatA, SeatB);
            Assert.True(Sits(t, 0) && Sits(t, 1));
            Assert.True(Vector3.Distance(t.At(0), t.At(1)) > 0.4f, "the same place");

            var seat = t.At(0);
            t.W.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(t.Men[0]).Value = 3f;
            for (int i = 0; i < 30; i++) Step(t, SeatA, SeatB);
            Assert.False(Sits(t, 0));
            Assert.False(SeatClaims.Taken(t.W.Repo, t.Men[1], seat, t.W.Repo.SimulationTime));
        }

        /// <summary>⭐ <c>CE-13406</c> — two talkers on one bench talk seated, one at a time, and neither gets up; a standing talker beside them is not taken into it.
        /// 🔴 Red-proofs: the seated filter dropped · the standing gesture used.</summary>
        [Fact]
        public void CE13406_TwoOnABench_TalkSeated_OneAtATime_AndAStandingManIsNotTakenIn()
        {
            var t = new Town(new[] { 1f, 1f, 0f }, Sitters.Replace("20", "150").Replace("30", "160"),
                new Vector3(100, 200, 0), new Vector3(101, 201, 0), new Vector3(105.3f, 201f, 0));
            t.W.Repo.Bus.PublishManaged(new AssignBehaviorEvent { Entity = t.Men[2], BehaviorName = BehaviorNames.CivilianHsm,
                JsonParams = "{\"WanderRadius\":0.5,\"TalkShare\":1}", Origin = BehaviorOrigin.Superior });
            bool a = false, b = false;
            for (int i = 0; i < 7000; i++)
            {
                Step(t, SeatA, SeatB);
                int talking = 0;
                for (int m = 0; m < 2; m++)
                {
                    Assert.NotEqual(GestureKind.Talking, t.Gesture(m) == GestureKind.Talking && t.With(m) == t.Men[1 - m] && Sits(t, 1 - m) ? GestureKind.Talking : GestureKind.None);
                    if (t.Gesture(m) == GestureKind.SittingTalking) talking++;
                }
                Assert.True(talking <= 1, "two talk at once");
                a |= t.Gesture(0) == GestureKind.SittingTalking;
                b |= t.Gesture(1) == GestureKind.SittingTalking;
                if (Sits(t, 0)) Assert.NotEqual(t.Men[2], t.With(0));
                if (Sits(t, 1)) Assert.NotEqual(t.Men[2], t.With(1));
            }
            Assert.True(a && b, $"both speak seated ({a}, {b})");
        }

        /// <summary>⭐ <c>CE-13406</c> — every way out a talk has is a way out of the bench, read from the built machine; and sitting allocates nothing.
        /// 🔴 Red-proofs: an edge left off <c>Bench</c> · a list built in the tick.</summary>
        [Fact]
        public void CE13406_TheBench_HasEveryWayOut_ATalkHas_AndSittingAllocatesNothing()
        {
            var machine = CivilianBehavior.BuildCivilianMachine();
            System.Collections.Generic.HashSet<string> Out(string from)
            {
                var set = new System.Collections.Generic.HashSet<string>();
                foreach (var st in machine.States.Values)
                    foreach (var tr in st.Transitions)
                        if (st.Name == from && tr.Target.Name != "Routine") set.Add($"{tr.Target.Name}:{(tr.GuardFunction ?? "").Split('@')[0]}");
                return set;
            }
            var talk = Out("Talk");
            Assert.True(talk.Count > 5);
            Assert.Empty(System.Linq.Enumerable.Except(talk, Out("Bench")));

            var t = new Town(new[] { 0f }, Sitters, new Vector3(100, 200, 0));
            for (int i = 0; i < 1000 && !Sits(t, 0); i++) Step(t, SeatA);
            var p = CivilianBehavior.Defaults();
            var ws = new CivilianBehavior.BenchState { Phase = (byte)CivilianBehavior.BenchPhase.Sit, Until = (SimInstant)1000, Seat = SeatA };
            CivilianBehavior.Bench(ref p, ref ws, t.Men[0], t.W.Repo);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) CivilianBehavior.Bench(ref p, ref ws, t.Men[0], t.W.Repo);
            Assert.Equal(0, System.GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>⭐ <c>CE-13405</c> — the last one left says goodbye and goes back to his day; nothing is allocated while a talk runs.
        /// 🔴 Red-proofs: a partner who left still counted · a list built in the talk's tick.</summary>
        [Fact]
        public void CE13405_LeftAlone_HeWavesGoodbye_AndTheTalkAllocatesNothing()
        {
            var t = new Town(Talkers, new Vector3(100, 200, 0), new Vector3(103, 200, 0));
            t.Run(10);
            Assert.Equal(t.Men[1], t.With(0));
            var p = CivilianBehavior.Defaults();
            var ws = new CivilianBehavior.TalkState { Share = 1f, Phase = (byte)CivilianBehavior.TalkPhase.Chat, Until = (SimInstant)1000 };
            CivilianBehavior.Talk(ref p, ref ws, t.Men[0], t.W.Repo);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) CivilianBehavior.Talk(ref p, ref ws, t.Men[0], t.W.Repo);
            Assert.Equal(0, System.GC.GetAllocatedBytesForCurrentThread() - before);

            Partners.Clear(t.W.Repo, t.Men[1]);
            bool waved = false;
            for (double s = 0; s < 3; s += 0.016) { t.Tick(); waved |= t.Gesture(0) == GestureKind.Waving; }
            Assert.True(waved);
            Assert.Equal("Routine", t.W.State());
        }

        private static void Arrive(World w)
        {
            if (w.Loco.ActiveAction == NavigationConstants.ActionIdMoveTo && w.Loco.Status == Fbt.NodeStatus.Running)
                w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;
        }

        /// <summary>⭐ <c>CE-13405</c> — every way out of his routine is a way out of his talk (a fright, a wound, a warning, a crowd …), read from the built machine.
        /// 🔴 Red-proof: one edge left off <c>Talk</c>.</summary>
        [Fact]
        public void CE13405_ATalk_HasEveryWayOut_HisRoutineHas()
        {
            var machine = CivilianBehavior.BuildCivilianMachine();
            System.Collections.Generic.HashSet<string> Out(string from)
            {
                var set = new System.Collections.Generic.HashSet<string>();
                foreach (var st in machine.States.Values)
                    foreach (var t in st.Transitions)
                        if (st.Name == from) set.Add($"{t.Target.Name}:{(t.GuardFunction ?? "").Split('@')[0]}");
                return set;
            }
            var routine = Out("Routine");
            var talk = Out("Talk");
            Assert.True(routine.RemoveWhere(e => e.StartsWith("Talk:")) == 1 && routine.Count > 8);
            routine.RemoveWhere(e => e.StartsWith("Taxi:"));    // ⭐ CE-13444 — nor phones for a taxi from it
            routine.RemoveWhere(e => e.StartsWith("Bench:"));   // ⭐ CE-13406 — a talker does not sit down from his talk
            Assert.True(talk.RemoveWhere(e => e.StartsWith("Routine:")) == 1);
            Assert.Empty(System.Linq.Enumerable.Except(routine, talk));
        }

        [Fact]
        public void CE2235_HeStartsInHisRoutine_AndWalksToASpotNearHome()
        {
            var w = new World();
            w.Start("{\"WanderRadius\":8}");
            for (int i = 0; i < 4; i++) w.Tick();

            Assert.Equal("Routine", w.State());
            Assert.Equal(CivilianMode.Routine, w.Mode);
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);
            Assert.Equal(new Vector3(100, 200, 0), (Vector3)w.Repo.GetComponentRO<Fdp.Toolkit.Creatures.Home>(w.Unit).Centre);   // ⭐ CE-4628 — his home is the shared Home
        }

        [Fact]
        public void CE2235_Frightened_HeStopsAndCrouches_Calm_HeGoesBackToHisRoutine()
        {
            var w = new World();
            w.Start();
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Routine", w.State());

            w.Fear(CivilianBehavior.DefaultAlarmAt - 0.01f);
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("Routine", w.State());   // just under the threshold: not yet

            w.Fear(CivilianBehavior.DefaultAlarmAt);
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("Alarmed", w.State());
            Assert.True(w.Mode is CivilianMode.Alarmed or CivilianMode.Panic, $"{w.Mode}");
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);
            Assert.Equal(StanceId.Crouched, w.Stance);

            w.Fear(CivilianBehavior.DefaultCalmBelow);
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("Alarmed", w.State());   // at the calm line: still alarmed

            w.Fear(0f);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Routine", w.State());
            Assert.Equal(StanceId.Standing, w.Stance);
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);   // walking again
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CE2235_Wounded_HeLiesDown_AndStaysACasualtyHoweverFrightened(bool alarmedFirst)
        {
            var w = new World();
            w.Start();
            for (int i = 0; i < 4; i++) w.Tick();
            if (alarmedFirst)
            {
                w.Fear(CivilianBehavior.DefaultAlarmAt);   // ⭐ CE-2236 — alarmed, not panicked (fear below PanicAt)
                for (int i = 0; i < 3; i++) w.Tick();
                Assert.Equal("Alarmed", w.State());
            }

            w.Health(20f);   // incapacitated (below 0.3) — ⭐ CE-13313: a merely wounded man walks to a collection point
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("Casualty", w.State());
            Assert.Equal(CivilianMode.Casualty, w.Mode);
            Assert.Equal(StanceId.Prone, w.Stance);
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);

            w.Fear(1f);
            for (int i = 0; i < 5; i++) w.Tick();
            w.Fear(0f);
            for (int i = 0; i < 5; i++) w.Tick();
            Assert.Equal("Casualty", w.State());
        }

        /// <summary>⭐ <c>CE-2236</c> (§5e) — terrified with no building in reach (this world has no terrain, so the shelter query never
        /// answers), he panics, waits for the answer, then cowers where he is: crouched, cowering on every map. His fear falling below
        /// panic ends the cowering, back to alarmed. Wounded while cowering, he is a casualty.</summary>
        [Fact]
        public void CE2236_PanickedWithNoShelter_HeCowers_UntilHisFearFallsBelowPanic()
        {
            var w = new World();
            Assert.True(w.Repo.IsComponentTypeRegistered<EffectState>(), "the cowering flag needs EffectState on this node");
            w.Start();
            for (int i = 0; i < 4; i++) w.Tick();

            w.Fear(1f);
            for (int i = 0; i < 6; i++) w.Tick();
            Assert.Equal("Panic", w.State());
            Assert.Equal(CivilianMode.Panic, w.Mode);
            Assert.Equal(StanceId.Standing, w.Stance);

            int waited = 0;
            while (w.State() == "Panic" && waited < 400) { w.Tick(); waited++; }
            Assert.Equal("Cower", w.State());
            Assert.InRange(waited * 0.016, CivilianBehavior.ShelterWaitSeconds - 0.2, CivilianBehavior.ShelterWaitSeconds + 0.2);
            Assert.Equal(CivilianMode.Cower, w.Mode);
            Assert.Equal(StanceId.Crouched, w.Stance);
            Assert.True(Effects.IsCowering(w.Repo, w.Unit));
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);

            w.Fear(CivilianBehavior.DefaultPanicAt);
            for (int i = 0; i < 5; i++) w.Tick();
            Assert.Equal("Cower", w.State());   // at the panic line: still cowering

            w.Fear(CivilianBehavior.DefaultPanicAt - 0.05f);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Alarmed", w.State());
            Assert.False(Effects.IsCowering(w.Repo, w.Unit), "the cowering ends with the state");

            w.Fear(1f);
            for (int i = 0; i < 6; i++) w.Tick();
            Assert.Equal("Panic", w.State());   // a second panic starts afresh: waits again
            for (int i = 0; i < 400 && w.State() == "Panic"; i++) w.Tick();
            Assert.Equal("Cower", w.State());
            w.Health(20f);
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("Casualty", w.State());
            Assert.False(Effects.IsCowering(w.Repo, w.Unit));
            Assert.Equal(StanceId.Prone, w.Stance);
        }

        /// <summary>⭐ <c>CE-2337</c> (Building Clearing §6a) — an OCCUPANT, panicked while already inside a house (bt-range's House A),
        /// neither runs out nor hides-and-vanishes: he cowers where he stands, at once (no shelter is asked for), and stays — never
        /// <c>Inside</c>, never deleted. 🔴 Red-proof: drop the occupant arm ⇒ he flees (a move is issued) and waits on a shelter query.</summary>
        [Fact]
        public void CE2337_AnOccupant_PanickedIndoors_CowersWhereHeIs_AndStays()
        {
            var w = new World();
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            var terrain = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "bt-range.world.geojson")),
                "bt-range", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder));
            w.Repo.SetSingletonManaged(terrain);
            var house = terrain.Buildings.Single(b => b.Label == "House A").Footprint;
            var mid = new Vector2(house.Average(v => v.X), house.Average(v => v.Y));
            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(mid.X, mid.Y, 0f);
            Assert.True(CivilianBehavior.IsIndoors(w.Repo, w.Unit), "the premise: he stands inside House A");
            w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity(4243));
            w.Start();
            for (int i = 0; i < 4; i++) w.Tick();

            w.Fear(1f);
            int ticks = 0;
            while (w.State() != "Cower" && ticks < 30) { w.Tick(); ticks++; }
            Assert.Equal("Cower", w.State());
            Assert.True(ticks < 15, $"he cowers at once, no shelter wait ({ticks} ticks)");
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);

            int destroys = 0;
            for (int i = 0; i < 400; i++)
            {
                w.Tick();
                destroys += w.Repo.Bus.ReadManaged<Fdp.Toolkit.NetworkSpawning.Events.DestroyEntityCommand>().Count();
                Assert.Equal("Cower", w.State());
            }
            Assert.Equal(0, destroys);
            Assert.True(Effects.IsCowering(w.Repo, w.Unit));
            var at = w.Repo.GetComponentRO<SimTransform>(w.Unit).Position;
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), mid) < 0.01f, "he stays where he stood");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13419</c> — a panicking man at the wheel of a standing civilian car first asks to get out and does not run; in the doorway he still waits; out, he runs. He stays in a car that moves, in a police car, and
        /// in custody. 🔴 Red-proofs (compiling): the car not asked about ⇒ he runs from his seat · the doorway not ⇒ he runs in it · the speed, the side, the custody not ⇒ he gets out there.
        /// </summary>
        [Theory]
        [InlineData("standing", true)]
        [InlineData("moving", false)]
        [InlineData("police", false)]
        [InlineData("cuffed", false)]
        public void CE13419_APanickingDriver_GetsOutFirst_ThenRuns(string how, bool leaves)
        {
            var w = new World();
            var car = w.Repo.CreateEntity();
            w.Repo.AddComponent(car, new SimTransform { Position = new Vector3(100, 200, 0), Rotation = Quaternion.Identity });
            w.Repo.AddComponent(car, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled });
            w.Repo.AddComponent(car, new EntityInfo { ForceId = how == "police" ? ForceId.Friend : ForceId.Neutral });
            w.Repo.AddComponent(car, new global::CarKinem.Core.VehicleState { Speed = how == "moving" ? 5f : 0f });
            w.Repo.AddComponent(car, new SimVelocity { Linear = new Vector3(how == "moving" ? 5f : 0f, 0f, 0f) });
            var list = new PassengerBuffer { Count = 1 };
            list.Passengers[0] = w.Unit;
            w.Repo.AddComponent(car, list);
            w.Repo.AddComponent(w.Unit, new IsEmbarkedTag { VehicleEntity = car, Seat = 0 });
            w.Repo.AddComponent(w.Unit, new InteractionChannel());
            if (how == "cuffed") w.Repo.AddComponent(w.Unit, new Custody { Restrained = 1 });
            ref var fear = ref w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit);
            fear.Value = 1f; fear.FrightFrom = new Vector3(80, 200, 0); fear.HasFrightFrom = 1;
            var p = CivilianBehavior.Defaults();
            var ws = new CivilianBehavior.PanicState();
            void Panic() => CivilianBehavior.Panic(ref p, ref ws, w.Unit, w.Repo);
            Panic();
            Assert.Equal(leaves, w.Repo.GetComponentRO<InteractionChannel>(w.Unit).ActiveAction == Fdp.Toolkit.Behavior.BehaviorConstants.ActionIdDisembark);
            if (!leaves) return;
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);
            w.Repo.GetComponentRW<InteractionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;
            w.Repo.RemoveComponent<IsEmbarkedTag>(w.Unit);
            w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Navigation.LinkTraversal { Kind = Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle, Vehicle = car, Duration = 5.8f });
            Panic();
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);                       // in the doorway
            w.Repo.RemoveComponent<Fdp.Toolkit.Navigation.LinkTraversal>(w.Unit);
            Panic();
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);
            Assert.Equal(0, w.Repo.GetComponentRO<InteractionChannel>(w.Unit).ActiveAction);                // the channel given back
        }

        /// <summary>⭐ <c>CE-13469</c> — running for shelter he does not stop IN the doorway: a hair inside is not hidden; well in, he is, though not at his spot. 🔴 Red-proof: the footprint alone ⇒ he hides in the door.</summary>
        [Fact]
        public void CE13469_RunningForShelter_HeDoesNotStopInTheDoorway()
        {
            var w = new World();
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            var terrain = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "bt-range.world.geojson")),
                "bt-range", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder));
            w.Repo.SetSingletonManaged(terrain);
            var house = terrain.Buildings.Single(b => b.Label == "House A").Footprint;
            var mid = new Vector2(house.Average(v => v.X), house.Average(v => v.Y));
            var edge = (house[0] + house[1]) * 0.5f;   // the middle of one wall
            var inward = Vector2.Normalize(mid - edge);
            byte At(float deep)
            {
                w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(edge + inward * deep, 0f);
                var p = CivilianBehavior.Defaults();
                var ws = new CivilianBehavior.PanicState { Shelter = new Vector3(mid, 0f) };
                CivilianBehavior.Shelter(ref p, ref ws, w.Unit, w.Repo);
                return ws.Arrived;
            }
            Assert.Equal(0, At(0.1f));
            Assert.Equal(0, At(0.8f));
            Assert.Equal(1, At(1.5f));
        }

        /// <summary>⭐⭐ <c>CE-13470</c> (unreal-ig: the wreck's driver "materialized next to car") — a hurt driver who can walk collects himself, then gets out of the standing car by his door; one who cannot waits in his seat for
        /// the medics. 🔴 Red-proof: the casualty not asked to get out ⇒ he sits there for good.</summary>
        [Theory]
        [InlineData(60f, true)]
        [InlineData(20f, false)]
        public void CE13470_AHurtDriver_GetsOutOfTheWreckByHisDoor_IfHeCanWalk(float health, bool leaves)
        {
            var w = new World();
            var car = w.Repo.CreateEntity();
            w.Repo.AddComponent(car, new SimTransform { Position = new Vector3(100, 200, 0), Rotation = Quaternion.Identity });
            w.Repo.AddComponent(car, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled });
            w.Repo.AddComponent(car, new EntityInfo { ForceId = ForceId.Neutral });
            w.Repo.AddComponent(car, new SimVelocity());
            var list = new PassengerBuffer { Count = 1 };
            list.Passengers[0] = w.Unit;
            w.Repo.AddComponent(car, list);
            w.Repo.AddComponent(w.Unit, new IsEmbarkedTag { VehicleEntity = car, Seat = 0 });
            w.Repo.AddComponent(w.Unit, new InteractionChannel());
            w.Repo.AddComponent(w.Unit, new Health { Current = health, Max = 100f });
            w.Repo.AddComponent(w.Unit, new InjuryThresholds { WoundedBelow = 0.7f, IncapacitatedBelow = 0.3f });
            var p = CivilianBehavior.Defaults();
            var ws = new CivilianBehavior.WoundedState();
            bool Asked() => w.Repo.GetComponentRO<InteractionChannel>(w.Unit).ActiveAction == Fdp.Toolkit.Behavior.BehaviorConstants.ActionIdDisembark;
            double t0 = w.Repo.SimulationTime;
            while (w.Repo.SimulationTime - t0 < CivilianBehavior.CollectsHimselfSeconds - 1.0) { CivilianBehavior.Casualty(ref p, ref ws, w.Unit, w.Repo); Assert.False(Asked()); w.Tick(); }
            for (int i = 0; i < 400 && !Asked() && w.Repo.SimulationTime - t0 < CivilianBehavior.CollectsHimselfSeconds + 2.0; i++) { w.Tick(); CivilianBehavior.Casualty(ref p, ref ws, w.Unit, w.Repo); }
            Assert.Equal(leaves, Asked());
        }

        /// <summary>⭐ <c>CE-2236</c> (R-4035) — inside, he hides for a time drawn from [HideMin, HideMax], then deletes himself: ONE
        /// <c>DestroyEntityCommand</c> naming his network id, not one per frame.</summary>
        [Fact]
        public void CE2236_Inside_HeHidesHisTime_ThenDeletesHimselfOnce()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity(4242));
            var p = CivilianBehavior.Defaults();
            p.HideMinSeconds = 1f;
            p.HideMaxSeconds = 1.5f;
            var ws = new CivilianBehavior.PanicState();
            int destroys = 0;
            double start = w.Repo.SimulationTime, deletedAt = 0;
            for (int i = 0; i < 150; i++)
            {
                CivilianBehavior.Inside(ref p, ref ws, w.Unit, w.Repo);
                w.Tick();
                foreach (var c in w.Repo.Bus.ReadManaged<Fdp.Toolkit.NetworkSpawning.Events.DestroyEntityCommand>())
                {
                    Assert.Equal(4242L, c.NetworkId);
                    destroys++;
                    deletedAt = w.Repo.SimulationTime;
                }
            }
            Assert.Equal(1, destroys);
            Assert.InRange(deletedAt - start, 1.0, 1.5 + 0.05);
            Assert.Equal(CivilianMode.Inside, w.Mode);
        }

        /// <summary>⭐ <c>CE-2237</c> (§5f) — drawn by an incident (his <c>Focus</c>, which the crowd system sets), a calm civilian
        /// leaves his routine and walks to a spot on a ring 4–9 m round it; the focus gone, he goes back to his routine; frightened while
        /// looking on, he is alarmed instead — fear outranks curiosity.</summary>
        [Fact]
        public unsafe void CE2237_AnIncidentDrawsHim_ToARingRoundIt_GoneHeGoesBack_FrightenedHeAlarms()
        {
            var w = new World();
            w.Start();
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Routine", w.State());

            var focus = new Vector3(130, 200, 0);   // 30 m east of him
            void Draw(bool on)
            {
                ref var mind = ref w.Repo.GetComponentRW<CivilianState>(w.Unit);
                mind.Focus = focus;
                mind.HasFocus = on ? (byte)1 : (byte)0;
            }
            Draw(true);
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("Gather", w.State());
            Assert.Equal(CivilianMode.Gather, w.Mode);
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);
            var loco = w.Loco;
            var to = ((MoveToParams*)loco.Params)->Destination;
            float ring = Vector2.Distance(new Vector2(to.X, to.Y), new Vector2(focus.X, focus.Y));
            Assert.InRange(ring, CrowdRules.RingMetres - 0.01f, CrowdRules.RingMetres + CrowdRules.RingJitterMetres + 0.01f);
            Assert.True(to.X < focus.X, $"he stands on HIS side of it (from the west), not across it: {to}");

            Draw(false);
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("Routine", w.State());

            Draw(true);
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("Gather", w.State());
            w.Fear(CivilianBehavior.DefaultAlarmAt);
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("Alarmed", w.State());
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);
        }

        /// <summary>⭐ <c>CE-2240</c> (§5g) — told to protest at a point, he walks to a spot on a ring 8–15 m round it and shows it: a
        /// sign held, or his fist raised (the replicated <c>Gesture</c>); a fright short of panic does not end it (no Alarmed); past
        /// panic he panics and lowers his arms.</summary>
        [Fact]
        public unsafe void CE2240_AProtester_GoesToTheRingAndShowsIt_OnlyPanicEndsIt_AndHisArmsComeDown()
        {
            var w = new World();
            Assert.True(w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Creatures.Demeanour>(), "the gesture needs its component on this node");
            w.Start("{\"Protest\":true,\"ProtestAt\":[130,200,0]}");
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Protest", w.State());
            Assert.Equal(CivilianMode.Protest, w.Mode);
            var loco = w.Loco;
            Assert.Equal(NavigationConstants.ActionIdMoveTo, loco.ActiveAction);
            var to = ((MoveToParams*)loco.Params)->Destination;
            float ring = Vector2.Distance(new Vector2(to.X, to.Y), new Vector2(130, 200));
            Assert.InRange(ring, CivilianBehavior.ProtestRingMetres - 0.01f, CivilianBehavior.ProtestRingMetres + CivilianBehavior.ProtestRingJitterMetres + 0.01f);
            Assert.Contains(Gestures.Of(w.Repo, w.Unit), new[] { GestureKind.HoldSign, GestureKind.FistRaised });

            w.Fear(CivilianBehavior.DefaultPanicAt - 0.01f);   // frightened, short of panic: a protester stays
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Protest", w.State());

            w.Fear(CivilianBehavior.DefaultPanicAt);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Panic", w.State());
            Assert.Equal(GestureKind.None, Gestures.Of(w.Repo, w.Unit));
        }

        /// <summary>A forces person (Friend, a pedestrian with a collider and health) at <paramref name="at"/>.</summary>
        private static Entity Policeman(World w, Vector3 at)
        {
            var e = w.Repo.CreateEntity();
            w.Repo.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            w.Repo.AddComponent(e, new EntityInfo { ForceId = ForceId.Friend });
            w.Repo.AddComponent(e, new Health { Current = 100f, Max = 100f });
            w.Repo.AddComponent(e, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.3f });
            w.Repo.AddComponent(e, global::CarKinem.Core.VehiclePresets.GetPreset(global::CarKinem.Core.VehicleClass.Pedestrian));
            return e;
        }

        /// <summary>⭐ <c>CE-2238</c> part 1 (§5i) — a protester whose anger reaches <c>RiotAt</c> riots: fist raised, he runs at the nearest
        /// forces person; in reach he strikes (a Blunt <c>DamageAssessedEvent</c>), and that first blow is his hostile act — his side flips
        /// to Hostile, once; a knocked-down man is not struck again; calm again (anger below half) he goes back to the protest.</summary>
        /// <summary>⭐ <c>CE-2241</c> ② (§2.2 "Riot → Panic : fear beats anger", §5m PV-6) — a rioter at anger 1 with fear 0.9 (the most the
        /// crowd's contagion can give) keeps rioting; at fear 1 (force on HIM) he panics; a rioter at anger 0.7 panics at fear 0.7.
        /// ✅ Red-proof: the anger comparison removed ⇒ he panics at 0.9 ⇒ red.</summary>
        [Fact]
        public void CE2241_ARioter_PanicsOnlyWhenFearBeatsAnger()
        {
            var w = new World();
            w.Start("{\"Protest\":true,\"ProtestAt\":[130,200,0]}");
            for (int i = 0; i < 4; i++) w.Tick();
            w.Repo.GetComponentRW<CivilianState>(w.Unit).Anger = 1f;
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Riot", w.State());
            w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit).Value = 0.9f;
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Riot", w.State());                                  // 0.9 < his anger 1: he keeps rioting
            w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit).Value = 1f;
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Panic", w.State());

            var v = new World();
            v.Start("{\"Protest\":true,\"ProtestAt\":[130,200,0]}");
            for (int i = 0; i < 4; i++) v.Tick();
            v.Repo.GetComponentRW<CivilianState>(v.Unit).Anger = 0.7f;
            for (int i = 0; i < 4; i++) v.Tick();
            Assert.Equal("Riot", v.State());
            v.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(v.Unit).Value = 0.7f;
            for (int i = 0; i < 4; i++) v.Tick();
            Assert.Equal("Panic", v.State());
        }

        /// <summary>⭐ <c>CE-2241</c> ② (§5m PV-3) — his ATTITUDE sets his threshold: a friendly protester (−1) stays at the protest at anger 1; a
        /// hostile-at-heart one (+1) riots at 0.15; the HSM writes his attitude on his mind.</summary>
        [Fact]
        public void CE2241_HisAttitude_SetsHisRiotThreshold_AFriendlyManNeverRiots_AHostileOneRiotsEarly()
        {
            var friendly = new World();
            friendly.Start("{\"Protest\":true,\"ProtestAt\":[130,200,0],\"Attitude\":-1}");
            for (int i = 0; i < 4; i++) friendly.Tick();
            Assert.Equal(-1f, friendly.Repo.GetComponentRO<CivilianState>(friendly.Unit).Attitude);
            friendly.Repo.GetComponentRW<CivilianState>(friendly.Unit).Anger = 1f;
            for (int i = 0; i < 10; i++) friendly.Tick();
            Assert.Equal("Protest", friendly.State());

            var hostile = new World();
            hostile.Start("{\"Protest\":true,\"ProtestAt\":[130,200,0],\"Attitude\":1}");
            for (int i = 0; i < 4; i++) hostile.Tick();
            hostile.Repo.GetComponentRW<CivilianState>(hostile.Unit).Anger = 0.09f;
            for (int i = 0; i < 4; i++) hostile.Tick();
            Assert.Equal("Protest", hostile.State());                         // under 0.1: not yet
            hostile.Repo.GetComponentRW<CivilianState>(hostile.Unit).Anger = 0.15f;
            for (int i = 0; i < 4; i++) hostile.Tick();
            Assert.Equal("Riot", hostile.State());
            hostile.Repo.GetComponentRW<CivilianState>(hostile.Unit).Anger = 0.04f;   // below half of HIS 0.1
            for (int i = 0; i < 4; i++) hostile.Tick();
            Assert.Equal("Protest", hostile.State());
        }

        [Fact]
        public unsafe void CE2238_AnAngryProtester_Riots_StrikesTheNearestForcesPerson_AndHisFirstBlowFlipsHisSide()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Neutral });
            w.Repo.SetAuthority<EntityInfo>(w.Unit, true);   // this node owns his record (CGF, for a scenario cast) ⇒ the flip is Direct
            w.Start("{\"Protest\":true,\"ProtestAt\":[130,200,0]}");
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Protest", w.State());

            var police = Policeman(w, new Vector3(110, 200, 0));
            w.Repo.GetComponentRW<CivilianState>(w.Unit).Anger = CivilianBehavior.DefaultRiotAt - 0.01f;
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Protest", w.State());   // just under: not yet

            w.Repo.GetComponentRW<CivilianState>(w.Unit).Anger = CivilianBehavior.DefaultRiotAt;
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Riot", w.State());
            Assert.Equal(CivilianMode.Riot, w.Mode);
            Assert.Equal(GestureKind.FistRaised, Gestures.Of(w.Repo, w.Unit));
            var loco = w.Loco;
            Assert.Equal(NavigationConstants.ActionIdMoveTo, loco.ActiveAction);
            var to = ((MoveToParams*)loco.Params)->Destination;
            Assert.True(Vector2.Distance(new Vector2(to.X, to.Y), new Vector2(110, 200)) < 0.01f, $"he runs at the policeman: {to}");
            Assert.Equal(ForceId.Neutral, w.Repo.GetComponentRO<EntityInfo>(w.Unit).ForceId);   // ⛔ anger is not an act (AW-16)

            int strikes = Melee.Strikes;
            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(111, 200, 0);    // he has reached him
            w.Tick();
            w.Tick();
            Assert.Equal(strikes + 1, Melee.Strikes);
            Assert.True(HostileActs.Committed(w.Repo, w.Unit));
            Assert.Equal(ForceId.Hostile, w.Repo.GetComponentRO<EntityInfo>(w.Unit).ForceId);    // the blow is the act: Hostile
            Assert.Equal(ForceId.Friend, w.Repo.GetComponentRO<EntityInfo>(police).ForceId);

            for (int i = 0; i < (int)(Melee.CooldownSeconds / 0.016f) - 5; i++) w.Tick();
            Assert.Equal(strikes + 1, Melee.Strikes);                                            // the cooldown
            for (int i = 0; i < 10; i++) w.Tick();
            Assert.Equal(strikes + 2, Melee.Strikes);

            // a man knocked down is not struck again while he is down (the Health owner stamps it; here by hand)
            if (!w.Repo.HasComponent<EffectState>(police)) w.Repo.AddComponent(police, new EffectState());
            w.Repo.GetComponentRW<EffectState>(police).KnockedDownUntil = (SimInstant)(HitModel.Now(w.Repo) + 60.0);
            for (int i = 0; i < (int)(Melee.CooldownSeconds * 2 / 0.016f); i++) w.Tick();
            Assert.Equal(strikes + 2, Melee.Strikes);
            w.Repo.GetComponentRW<EffectState>(police).KnockedDownUntil = (SimInstant)0;

            w.Repo.GetComponentRW<CivilianState>(w.Unit).Anger = CivilianBehavior.DefaultRiotAt * 0.5f - 0.01f;
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Protest", w.State());                                                   // calm again
            Assert.Equal(ForceId.Hostile, w.Repo.GetComponentRO<EntityInfo>(w.Unit).ForceId);    // sticky (CV-4)
        }

        /// <summary>
        /// ⭐ <c>CE-3238</c> (civilians B-16, HA-2; docs/DESIGN_Civilians_And_Crowd_Control.md §7.16) — the act is the replicated
        /// <see cref="HostileAct"/>: the first stamps its time and flips his side once; a graver one UPGRADES the kind (the time stays); a
        /// lesser one changes nothing; a man another node made act reads committed here from that component alone.
        /// ✅ Red-proofs: <c>Commit</c> without the upgrade ⇒ NonLethal stays ⇒ red; <c>Commit</c> overwriting the kind ⇒ a stone after the
        /// shot downgrades it ⇒ red; <c>Committed</c> without the component ⇒ the replicated actor reads innocent ⇒ red.
        /// </summary>
        [Fact]
        public void CE3238_TheHostileAct_IsReplicated_ItUpgradesNeverDown_AndFlipsOnce()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Neutral });
            w.Repo.SetAuthority<EntityInfo>(w.Unit, true);   // this node owns his record ⇒ the flip is Direct
            Assert.True(CivilianMind.Ensure(w.Repo, w.Unit));
            Assert.Equal(HostileActKind.None, HostileActs.Of(w.Repo, w.Unit));
            Assert.False(HostileActs.Commit(w.Repo, w.Unit, HostileActKind.None));

            Assert.True(HostileActs.Commit(w.Repo, w.Unit, HostileActKind.NonLethal));                                   // a blow / a stone: non-lethal
            var first = w.Repo.GetComponentRO<HostileAct>(w.Unit);
            Assert.Equal(HostileActKind.NonLethal, first.Kind);
            Assert.True(first.SinceSimTime > 0);
            Assert.True(w.Repo.GetComponentRO<CivilianState>(w.Unit).HostileActAt > 0);                 // the brain's own stamp, in step
            Assert.Equal(ForceId.Hostile, w.Repo.GetComponentRO<EntityInfo>(w.Unit).ForceId);

            for (int i = 0; i < 10; i++) w.Tick();
            Assert.False(HostileActs.Commit(w.Repo, w.Unit, HostileActKind.NonLethal));               // no graver: nothing changes
            Assert.True(HostileActs.Commit(w.Repo, w.Unit, HostileActKind.Lethal));                   // a shot: upgraded
            Assert.Equal((first.SinceSimTime, HostileActKind.Lethal),
                (w.Repo.GetComponentRO<HostileAct>(w.Unit).SinceSimTime, w.Repo.GetComponentRO<HostileAct>(w.Unit).Kind));
            Assert.False(HostileActs.Commit(w.Repo, w.Unit, HostileActKind.NonLethal));               // never down
            Assert.Equal(HostileActKind.Lethal, HostileActs.Of(w.Repo, w.Unit));

            var replica = w.Repo.CreateEntity();                                                      // his act, arrived from another node
            w.Repo.AddComponent(replica, new HostileAct { SinceSimTime = (SimInstant)1.0, Kind = HostileActKind.Lethal });
            Assert.True(HostileActs.Committed(w.Repo, replica));
        }

        /// <summary>⭐ <c>CE-2238</c> — a rioter strikes only the FORCES: no forces person within reach ⇒ he stands, fist raised, and strikes
        /// nobody — not a neutral bystander, not a Friend civilian, not a man already down.</summary>
        [Fact]
        public void CE2238_ARioter_StrikesOnlyTheForces_NotABystander_NotAManDown()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Neutral });
            w.Start("{\"Protest\":true,\"ProtestAt\":[130,200,0],\"Instigator\":true}");
            var bystander = Policeman(w, new Vector3(101, 200, 0));
            w.Repo.GetComponentRW<EntityInfo>(bystander).ForceId = ForceId.Neutral;
            var down = Policeman(w, new Vector3(100, 201, 0));
            w.Repo.GetComponentRW<Health>(down).Current = 0f;
            var enemy = Policeman(w, new Vector3(99, 200, 0));                       // a combatant, but not of the forces
            w.Repo.GetComponentRW<EntityInfo>(enemy).ForceId = ForceId.Hostile;
            for (int i = 0; i < 8; i++) w.Tick();
            Assert.Equal("Riot", w.State());                       // an instigator's own anger is 1
            int strikes = Melee.Strikes;
            for (int i = 0; i < 200; i++) w.Tick();
            Assert.Equal(strikes, Melee.Strikes);
            Assert.False(HostileActs.Committed(w.Repo, w.Unit));
            Assert.Equal(ForceId.Neutral, w.Repo.GetComponentRO<EntityInfo>(w.Unit).ForceId);
        }

        private const long StoneAmmo = 9590, GrenadeAmmo = 9591, CivilianType = 9501;

        /// <summary>⭐ <c>CE-2238</c> part 2 — gives the unit the HANDS production gives every person (backend B-8): a pedestrian TKB type
        /// run through <c>PersonHands.EnsureOnPersons</c>, injected by <c>CombatTkbTranslator</c>; plus <paramref name="stones"/> stones.</summary>
        private static void Hands(World w, int stones, bool phone = false)
        {
            foreach (var reg in new System.Action[]
            {
                () => { if (!w.Repo.IsComponentTypeRegistered<WeaponState>()) w.Repo.RegisterComponent<WeaponState>(); },
                () => { if (!w.Repo.IsComponentTypeRegistered<WeaponMountInfo>()) w.Repo.RegisterComponent<WeaponMountInfo>(); },
                () => { if (!w.Repo.IsComponentTypeRegistered<AmmoLoadout>()) w.Repo.RegisterComponent<AmmoLoadout>(); },
                () => { if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()) w.Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(); },
                () => { if (!w.Repo.IsComponentTypeRegistered<WeaponChannel>()) w.Repo.RegisterComponent<WeaponChannel>(); },
            }) reg();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var civ = new Fdp.Interfaces.TkbTemplate("Civilian", CivilianType);
            civ.AddDescriptor(new VehicleParametersDto { VehicleClass = global::CarKinem.Core.VehicleClass.Pedestrian });
            if (phone) civ.AddDescriptor(new PocketItemsDto { Phone = true });   // ⭐ CE-2248 — the civilian types carry one (CivilianTkbCatalog)
            db.Register(civ);
            var stone = new Fdp.Interfaces.TkbTemplate("Stone", StoneAmmo);
            stone.AddDescriptor(new WarheadDto { Kind = WarheadKind.Blunt, Indirect = true });
            stone.AddDescriptor(new HandItemDto { LiesSeconds = 60f });   // ⭐ CE-2238 part 3 — a hand may pick one up (B-13)
            db.Register(stone);
            var grenade = new Fdp.Interfaces.TkbTemplate("Grenade", GrenadeAmmo);
            grenade.AddDescriptor(new WarheadDto { Kind = WarheadKind.Fragmentation, Indirect = true });
            grenade.AddDescriptor(new HandItemDto());
            db.Register(grenade);
            PersonHands.EnsureOnPersons(db);
            w.Repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(CivilianType) });
            if (!w.Repo.HasComponent<WeaponChannel>(w.Unit)) w.Repo.AddComponent(w.Unit, new WeaponChannel());
            db.TryGetByType(CivilianType, out var t);
            new Fdp.Toolkit.Combat.Translators.CombatTkbTranslator().Inject(w.Repo, w.Unit, t!);
            if (stones > 0) Assert.True(PersonHands.Give(w.Repo, w.Unit, StoneAmmo, stones));
            if (!w.Repo.IsComponentTypeRegistered<WeaponPosture>()) w.Repo.RegisterComponent<WeaponPosture>();
            if (!w.Repo.HasComponent<WeaponPosture>(w.Unit)) w.Repo.AddComponent(w.Unit, new WeaponPosture());   // as BehaviorTkbTranslator adds it
        }

        /// <summary>⭐ <c>CE-2248</c> (§5n HD-1, HD-3) — in a Routine pause he takes his phone out for a share of his pauses (his own seeded
        /// draw), keeps it out while he lingers, puts it away to walk on and when he leaves the routine; a drawn weapon in his hand his
        /// routine never touches.</summary>
        [Fact]
        public void CE2248_InARoutinePause_HeTakesHisPhoneOut_ForAShare_PutsItAwayToWalkOn_AndNeverTouchesADrawnWeapon()
        {
            var w = new World();
            Hands(w, 0, phone: true);
            w.Start("{\"WanderRadius\":8,\"PauseMinSeconds\":0.2,\"PauseMaxSeconds\":0.3}");
            HeldItemKind Held() => HeldItems.Of(w.Repo, w.Unit);
            bool Pause()
            {
                for (int i = 0; i < 3; i++) w.Tick();
                Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);
                Assert.Equal(HeldItemKind.None, Held());                                       // walking: no phone
                w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;   // he got there
                w.Tick();
                var first = Held();
                for (int i = 0; i < 5; i++) w.Tick();
                Assert.Equal(first, Held());                                                   // he keeps it out while he lingers
                return first == HeldItemKind.Phone;
            }

            int phones = 0;
            const int pauses = 60;
            for (int k = 0; k < pauses; k++)
            {
                if (Pause()) phones++;
                for (int i = 0; i < 20; i++) w.Tick();                                         // the pause ends: he walks on
            }
            Assert.InRange(phones, (int)(pauses * 0.15f), (int)(pauses * 0.45f));              // a share (0.3), not every pause, not none

            while (!Pause()) for (int i = 0; i < 20; i++) w.Tick();
            w.Fear(CivilianBehavior.DefaultAlarmAt);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Alarmed", w.State());
            Assert.Equal(HeldItemKind.None, Held());                                           // out of the routine: put away

            w.Fear(0f);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Routine", w.State());
            w.Repo.GetComponentRW<WeaponPosture>(w.Unit).HeldItem = HeldItemKind.Weapon;      // something else drew his weapon
            for (int k = 0; k < 10; k++)
            {
                for (int i = 0; i < 3; i++) w.Tick();
                w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;
                for (int i = 0; i < 25; i++) w.Tick();
                Assert.Equal(HeldItemKind.Weapon, Held());
            }
        }

        /// <summary>⭐ <c>CE-2248</c> (§5n HD-2) — a rioter with a stone in his hands shows it (<c>Throwable</c>); out of stones his hand is empty
        /// again; leaving the riot he puts it away.</summary>
        [Fact]
        public void CE2248_ARioterWithAStone_ShowsItInHisHand_EmptyHandedOrOutOfTheRiot_Nothing()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Neutral });
            w.Repo.SetAuthority<EntityInfo>(w.Unit, true);
            Hands(w, 2);
            Policeman(w, new Vector3(112, 200, 0));
            w.Start("{\"Protest\":true,\"ProtestAt\":[100,200,0],\"Instigator\":true}");
            Assert.Equal(HeldItemKind.None, HeldItems.Of(w.Repo, w.Unit));
            for (int i = 0; i < 8; i++) w.Tick();
            Assert.Equal("Riot", w.State());
            Assert.Equal(HeldItemKind.Throwable, HeldItems.Of(w.Repo, w.Unit));

            PersonHands.Take(w.Repo, w.Unit, StoneAmmo, PersonHands.Rounds(w.Repo, w.Unit, StoneAmmo));
            for (int i = 0; i < 2; i++) w.Tick();
            Assert.Equal(HeldItemKind.None, HeldItems.Of(w.Repo, w.Unit));                    // out of stones

            Assert.True(PersonHands.Give(w.Repo, w.Unit, StoneAmmo, 1));
            for (int i = 0; i < 2; i++) w.Tick();
            Assert.Equal(HeldItemKind.Throwable, HeldItems.Of(w.Repo, w.Unit));
            w.Repo.GetComponentRW<CivilianState>(w.Unit).Anger = 0f;
            w.Fear(1f);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.NotEqual("Riot", w.State());
            Assert.Equal(HeldItemKind.None, HeldItems.Of(w.Repo, w.Unit));                    // out of the riot
        }

        /// <summary>A round of <paramref name="ammo"/> LYING at <paramref name="at"/>, as the node that flies it holds it (B-13: Landed + Lingers).</summary>
        private static Entity Lying(World w, long ammo, Vector3 at)
        {
            if (!w.Repo.IsComponentTypeRegistered<BallisticProjectile>()) w.Repo.RegisterComponent<BallisticProjectile>();
            var e = w.Repo.CreateEntity();
            w.Repo.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            w.Repo.AddComponent(e, new BallisticProjectile { Ammo = ammo, Warhead = (byte)(WarheadRound.Landed | WarheadRound.Lingers), FuzeRemaining = 60f });
            return e;
        }

        /// <summary>⭐ <c>CE-2238</c> part 3 (§5i.3 PK-1…PK-3) — a rioter with EMPTY hands and a policeman 12 m off goes for the nearest LYING
        /// throwable — the stone, not the nearer LIVE grenade — walks to it, asks for it in reach (backend's <c>RoundPickUpSystem</c> grants
        /// it: the stone is gone, in his hands), and after the bend THROWS it at the policeman. With nobody to throw at he leaves it lying.
        /// ✅ Red-proof: the scavenge arm removed ⇒ red; the lethal skip removed from <c>Throwables</c> ⇒ red (he goes for the grenade).</summary>
        [Fact]
        public void CE2238_ARioterWithEmptyHands_PicksTheLyingStoneUp_NotALiveGrenade_AndThrowsIt()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Neutral });
            w.Repo.SetAuthority<EntityInfo>(w.Unit, true);
            w.Repo.SetAuthority<BehaviorState>(w.Unit, true);   // his brain is here ⇒ the grant lands in his hands
            Hands(w, 0);
            if (!w.Repo.IsComponentTypeRegistered<HeldFuze>()) w.Repo.RegisterComponent<HeldFuze>();
            if (!w.Repo.Bus.IsRegistered<PickUpRoundEvent>()) w.Repo.Bus.Register<PickUpRoundEvent>();
            if (!w.Repo.Bus.IsRegistered<PickUpGrantEvent>()) w.Repo.Bus.Register<PickUpGrantEvent>();
            var grenade = Lying(w, GrenadeAmmo, new Vector3(102, 200, 0));
            var stone = Lying(w, StoneAmmo, new Vector3(105, 200, 0));
            var pick = new Fdp.Toolkit.Combat.Systems.RoundPickUpSystem();
            void Tick() { w.Tick(); pick.Execute(w.Repo, 0.016f); }

            w.Start("{\"Protest\":true,\"ProtestAt\":[100,200,0],\"Instigator\":true}");
            for (int i = 0; i < 8; i++) Tick();
            Assert.Equal("Riot", w.State());
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);   // nobody to throw at: the stone lies
            Assert.True(w.Repo.IsAlive(stone));

            var police = Policeman(w, new Vector3(112, 200, 0));
            for (int i = 0; i < 80; i++) Tick();
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);
            unsafe
            {
                ref var loco = ref w.Repo.GetComponentRW<LocomotionChannel>(w.Unit);
                fixed (byte* p = loco.Params)
                    Assert.True(Vector2.Distance(new Vector2(105, 200), new Vector2(((MoveToParams*)p)->Destination.X, ((MoveToParams*)p)->Destination.Y)) < 0.1f,
                        $"he goes for the STONE, not the nearer live grenade: {((MoveToParams*)p)->Destination}");
            }

            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(104.5f, 200, 0);   // he got there
            for (int i = 0; i < 6; i++) Tick();
            Assert.False(w.Repo.IsAlive(stone), "the stone was granted to him — gone from the ground");
            Assert.Equal(1, PersonHands.Rounds(w.Repo, w.Unit, StoneAmmo));
            Assert.True(w.Repo.IsAlive(grenade), "the live grenade lies where it fell");

            for (int i = 0; i < (int)(CivilianBehavior.BendSeconds / 0.016f) + 10; i++) Tick();
            ref var channel = ref w.Repo.GetComponentRW<WeaponChannel>(w.Unit);
            Assert.Equal(CombatConstants.ActionIdFireAtPoint, channel.ActiveAction);
            Assert.True(Vector2.Distance(new Vector2(ThrowParams(w).Point.X, ThrowParams(w).Point.Y), new Vector2(112, 200)) < 0.01f, "thrown at the policeman");
            Assert.True(HostileActs.Committed(w.Repo, w.Unit));
        }

        private static unsafe Fdp.Toolkit.Combat.Executors.FireAtPointParams ThrowParams(World w)
            => *(Fdp.Toolkit.Combat.Executors.FireAtPointParams*)System.Runtime.CompilerServices.Unsafe.AsPointer(ref w.Repo.GetComponentRW<WeaponChannel>(w.Unit).Params[0]);

        /// <summary>⭐ <c>CE-2238</c> part 2 (§5i.2) — a rioter with stones in his hands, a policeman 12 m off: he stands and THROWS — one
        /// FireAtPoint from his hands mount at the policeman's feet — and that first stone is his hostile act (Hostile); the next stone only
        /// after 3 s; no fist while he has stones and the range is right; out of stones, he closes and strikes.</summary>
        [Fact]
        public void CE2238_ARioterWithStones_ThrowsFromRange_OnePerThreeSeconds_TheFirstIsHisAct_ThenUsesHisFistWhenOut()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Neutral });
            w.Repo.SetAuthority<EntityInfo>(w.Unit, true);
            Hands(w, 2);
            var police = Policeman(w, new Vector3(112, 200, 0));
            int strikes = Melee.Strikes;
            w.Start("{\"Protest\":true,\"ProtestAt\":[100,200,0],\"Instigator\":true}");
            for (int i = 0; i < 8; i++) w.Tick();
            Assert.Equal("Riot", w.State());

            ref var channel = ref w.Repo.GetComponentRW<WeaponChannel>(w.Unit);
            Assert.Equal(CombatConstants.ActionIdFireAtPoint, channel.ActiveAction);
            var thrown = ThrowParams(w);
            Assert.Equal(PersonHands.MountIndex(w.Repo, w.Unit), thrown.Mount);
            Assert.Equal(1, thrown.Rounds);
            Assert.True(Vector2.Distance(new Vector2(thrown.Point.X, thrown.Point.Y), new Vector2(112, 200)) < 0.01f, $"at the policeman: {thrown.Point}");
            Assert.True(HostileActs.Committed(w.Repo, w.Unit));
            Assert.Equal(ForceId.Hostile, w.Repo.GetComponentRO<EntityInfo>(w.Unit).ForceId);   // the stone is the act
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);            // he stands to throw
            uint first = channel.ActionInstanceId;

            for (int i = 0; i < (int)(CivilianBehavior.ThrowCooldownSeconds / 0.016f) - 10; i++) w.Tick();
            Assert.Equal(first, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActionInstanceId);   // not before 3 s
            for (int i = 0; i < 20; i++) w.Tick();
            Assert.NotEqual(first, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActionInstanceId); // the second stone
            Assert.Equal(strikes, Melee.Strikes);                                                 // no fist while he has stones

            PersonHands.Take(w.Repo, w.Unit, StoneAmmo, PersonHands.Rounds(w.Repo, w.Unit, StoneAmmo));   // out of stones (the executor spends them on CGF)
            for (int i = 0; i < 70; i++) w.Tick();
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);                // he closes ...
            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(111, 200, 0);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal(strikes + 1, Melee.Strikes);                                             // ... and strikes
        }

        /// <summary>⭐ <c>CE-2238</c> part 2 — a stone only where it reaches and is right: beyond 20 m he closes first; inside 4 m he uses his
        /// fist; a LIVE GRENADE in his hands is not a stone (AW-9: the armed path) — he does not throw it.</summary>
        [Fact]
        public void CE2238_NoStoneBeyond20m_NorInside4m_AndALiveGrenadeIsNotAStone()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Neutral });
            w.Repo.SetAuthority<EntityInfo>(w.Unit, true);
            Hands(w, 5);
            var police = Policeman(w, new Vector3(126, 200, 0));                       // 26 m
            w.Start("{\"Protest\":true,\"ProtestAt\":[100,200,0],\"Instigator\":true}");
            for (int i = 0; i < 8; i++) w.Tick();
            Assert.Equal("Riot", w.State());
            Assert.NotEqual(CombatConstants.ActionIdFireAtPoint, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Loco.ActiveAction);   // too far: he closes

            w.Repo.GetComponentRW<SimTransform>(police).Position = new Vector3(102, 200, 0);   // 2 m
            int strikes = Melee.Strikes;
            for (int i = 0; i < 80; i++) w.Tick();
            Assert.NotEqual(CombatConstants.ActionIdFireAtPoint, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(101, 200, 0);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal(strikes + 1, Melee.Strikes);                                   // inside 4 m: the fist

            PersonHands.Take(w.Repo, w.Unit, StoneAmmo, 5);
            Assert.True(PersonHands.Give(w.Repo, w.Unit, GrenadeAmmo, 1));
            w.Repo.GetComponentRW<SimTransform>(police).Position = new Vector3(112, 200, 0);   // 12 m again
            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(100, 200, 0);
            for (int i = 0; i < 300; i++) w.Tick();
            Assert.NotEqual(CombatConstants.ActionIdFireAtPoint, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
        }

        /// <summary>A forces rifleman at <paramref name="at"/> whose weapon posture is <paramref name="kind"/> at <paramref name="target"/>.</summary>
        private static Entity Covering(World w, Vector3 at, Entity target, WeaponPostureKind kind = WeaponPostureKind.Aimed)
        {
            var e = Policeman(w, at);
            w.Repo.AddComponent(e, new WeaponPosture { Kind = kind, Target = target });
            if (!w.Repo.IsComponentTypeRegistered<WeaponState>()) w.Repo.RegisterComponent<WeaponState>();
            w.Repo.AddComponent(e, new WeaponState { Ammo = 30, MaxAmmo = 30 });   // ⭐ CE-2239 — a rifle in hand (no TKB ⇒ a weapon is lethal)
            return e;
        }

        /// <summary>⭐ <c>CE-2239</c> (§5j.1) — a COVERING weapon is a lethal one: a rioter who struck (Hostile) with a policeman's BATON
        /// LAUNCHER aimed at him does not raise his hands (the line's force must still be able to break the riot); a rifle aimed at him
        /// does. ✅ Red-proof: the <c>LethalInHand</c> line removed from <c>Covering.By</c> ⇒ red.</summary>
        [Fact]
        public void CE2239_ABatonLauncherAimedAtHim_DoesNotCoverHim_ARifleDoes()
        {
            var w = new World();
            foreach (var reg in new System.Action[]
            {
                () => { if (!w.Repo.IsComponentTypeRegistered<WeaponState>()) w.Repo.RegisterComponent<WeaponState>(); },
                () => { if (!w.Repo.IsComponentTypeRegistered<WeaponMountInfo>()) w.Repo.RegisterComponent<WeaponMountInfo>(); },
                () => { if (!w.Repo.IsComponentTypeRegistered<AmmoLoadout>()) w.Repo.RegisterComponent<AmmoLoadout>(); },
                () => { if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()) w.Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(); },
            }) reg();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Map.Common.HrotEnvironment.RegisterBuiltInTkb(db);
            w.Repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Neutral });
            w.Repo.SetAuthority<EntityInfo>(w.Unit, true);
            w.Start("{\"Protest\":true,\"ProtestAt\":[130,200,0],\"Instigator\":true}");
            for (int i = 0; i < 8; i++) w.Tick();
            Assert.True(HostileActs.Commit(w.Repo, w.Unit, HostileActKind.NonLethal));

            var cop = Policeman(w, new Vector3(140, 230, 0));
            w.Repo.AddComponent(cop, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Security_Launcher) });
            Assert.True(db.TryGetByType(TkbEntityTypes.Security_Launcher, out var t));
            new Fdp.Toolkit.Combat.Translators.CombatTkbTranslator().Inject(w.Repo, cop, t!);
            w.Repo.AddComponent(cop, new WeaponPosture { Kind = WeaponPostureKind.Aimed, Target = w.Unit });
            Assert.False(Fdp.Toolkit.Combat.Armament.LethalInHand(w.Repo, cop));
            for (int i = 0; i < 60; i++) w.Tick();
            Assert.NotEqual("Surrender", w.State());
            Assert.True(Fdp.Toolkit.Combat.Covering.By(w.Repo, w.Unit).IsNull);

            Covering(w, new Vector3(150, 200, 0), w.Unit);   // a rifle
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Surrender", w.State());
        }

        /// <summary>⭐ <c>CE-2241</c> ① (§5h.3, CV-13a) — a rioter who struck a policeman (Hostile) is covered by a rifleman: he stops and
        /// raises his hands, and keeps them up while the rifleman HOLDS at him (Ready, the target kept — what <c>HoldSurrender</c> leaves);
        /// his side stays Hostile; with the rifle lowered for 5 s his hands come down (and not before); a wound still wins.</summary>
        [Fact]
        public void CE2241_ACoveredHostile_RaisesHisHands_KeepsThemUpWhileHeldAt_LowersThemWhenUncovered()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Neutral });
            w.Repo.SetAuthority<EntityInfo>(w.Unit, true);
            w.Start("{\"Protest\":true,\"ProtestAt\":[130,200,0],\"Instigator\":true}");
            for (int i = 0; i < 8; i++) w.Tick();
            Assert.Equal("Riot", w.State());
            Assert.True(HostileActs.Commit(w.Repo, w.Unit, HostileActKind.NonLethal));                         // his blow (as §5i lands it)
            Assert.Equal(ForceId.Hostile, w.Repo.GetComponentRO<EntityInfo>(w.Unit).ForceId);

            var rifle = Covering(w, new Vector3(140, 230, 0), w.Unit);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Surrender", w.State());
            Assert.Equal(CivilianMode.Surrender, w.Mode);
            Assert.Equal(GestureKind.HandsUp, Gestures.Of(w.Repo, w.Unit));
            Assert.True(Fdp.Toolkit.Perception.ThreatDanger.ShowsHandsUp(w.Repo, w.Unit));   // what AimAndFire's HoldOf reads
            Assert.Equal(0, w.Loco.ActiveAction);                                     // he stands still

            w.Repo.GetComponentRW<WeaponPosture>(rifle).Kind = WeaponPostureKind.Ready;   // the rifleman holds at him: still covered
            for (int i = 0; i < (int)(CivilianBehavior.SurrenderHoldSeconds * 2 / 0.016f); i++) w.Tick();
            Assert.Equal("Surrender", w.State());
            Assert.Equal(ForceId.Hostile, w.Repo.GetComponentRO<EntityInfo>(w.Unit).ForceId);   // ⛔ never flips back (CV-13a)

            w.Repo.GetComponentRW<WeaponPosture>(rifle).Kind = WeaponPostureKind.AtEase;  // the rifle comes down
            for (int i = 0; i < (int)(CivilianBehavior.SurrenderHoldSeconds / 0.016f) - 10; i++) w.Tick();
            Assert.Equal("Surrender", w.State());                                     // not before 5 s
            for (int i = 0; i < 20; i++) w.Tick();
            Assert.NotEqual("Surrender", w.State());
            Assert.NotEqual(GestureKind.HandsUp, Gestures.Of(w.Repo, w.Unit));

            w.Repo.GetComponentRW<WeaponPosture>(rifle).Kind = WeaponPostureKind.Aimed;   // covered again AND wounded, the same tick:
            w.Repo.GetComponentRW<Health>(w.Unit).Current = 40f;                      // both ways out are open — the wound wins:
            for (int i = 0; i < 4; i++)                                               // he never passes through Surrender on the way
            {
                w.Tick();
                Assert.NotEqual("Surrender", w.State());
            }
            Assert.Equal("Casualty", w.State());
        }

        /// <summary>⭐ <c>CE-2241</c> ① — only a man who COMMITTED an act raises his hands, and only for the FORCES: a covered protester who
        /// struck nobody does not, and a Hostile gunman (not of the forces) aiming at a man who did strike makes no one surrender.</summary>
        [Fact]
        public void CE2241_OnlyAManWhoCommittedAnAct_RaisesHisHands_AndOnlyToTheForces()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Neutral });
            w.Repo.SetAuthority<EntityInfo>(w.Unit, true);
            w.Start("{\"Protest\":true,\"ProtestAt\":[130,200,0]}");
            for (int i = 0; i < 4; i++) w.Tick();
            var rifle = Covering(w, new Vector3(140, 230, 0), w.Unit);
            for (int i = 0; i < 60; i++) w.Tick();
            Assert.Equal("Protest", w.State());                                       // covered, but he did nothing

            w.Repo.GetComponentRW<EntityInfo>(rifle).ForceId = ForceId.Hostile;      // a gunman, not the forces
            Assert.True(HostileActs.Commit(w.Repo, w.Unit, HostileActKind.NonLethal));
            for (int i = 0; i < 60; i++) w.Tick();
            Assert.NotEqual("Surrender", w.State());
            Assert.NotEqual(GestureKind.HandsUp, Gestures.Of(w.Repo, w.Unit));

            var far = Covering(w, new Vector3(100 + Fdp.Toolkit.Combat.Covering.ReachMetres + 5, 200, 0), w.Unit);   // forces, beyond reach
            for (int i = 0; i < 60; i++) w.Tick();
            Assert.NotEqual("Surrender", w.State());
            w.Repo.GetComponentRW<SimTransform>(far).Position = new Vector3(150, 200, 0);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("Surrender", w.State());
        }

        /// <summary>⭐ <c>CE-2240</c> — a civilian NOT told to protest never does, and his arms stay down.</summary>
        [Fact]
        public void CE2240_ACivilianNotToldToProtest_NeverDoes()
        {
            var w = new World();
            w.Start();
            for (int i = 0; i < 30; i++) w.Tick();
            Assert.Equal("Routine", w.State());
            Assert.Equal(GestureKind.None, Gestures.Of(w.Repo, w.Unit));
        }

        [Fact]
        public void CE2235_TheCivilianTypesStartCivilianHsm_ByDefault()
        {
            var tkb = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Core.Tkb.CivilianTkbCatalog.RegisterAll(tkb);
            int want = BehaviorHash.FromName(BehaviorNames.CivilianHsm);
            foreach (int type in new[] { TkbEntityTypes.Civilian_AdultMale, TkbEntityTypes.Civilian_AdultFemale,
                                         TkbEntityTypes.Civilian_Child, TkbEntityTypes.Civilian_Elderly })
            {
                Assert.True(tkb.TryGetByType(type, out var t));
                Assert.Equal(want, t!.GetDescriptor<BehaviorProfileDto>()!.DefaultBehaviorHash);
            }
            var registry = new BehaviorRegistry();
            CgfBehaviorSetup.LoadFromAiAssembly(registry);
            Assert.True(registry.TryGetId(BehaviorNames.CivilianHsm, out int id));
            Assert.Equal(want, id);
        }
        // ── ⭐ CE-13333 (PL-8, WC-1 / WC-2 / WC-4) — the WITNESS CALL ──────────────────────────────────────────────────

        /// <summary>⭐ <c>CE-13333</c> — the shock before he phones is drawn from WHO HE IS: the same every time, and inside the authored band.
        /// ✅ Red-proof: seed the draw with the time ⇒ the two reads differ ⇒ red.</summary>
        [Fact]
        public void CE13333_HisShockBeforeCalling_IsHisOwn_AndStable()
        {
            var p = CivilianBehavior.Defaults();
            var w = Walking(_ => true);
            float a = CivilianBehavior.CallDelayOf(in p, w.Unit), b = CivilianBehavior.CallDelayOf(in p, w.Unit);
            Assert.Equal(a, b, 3);
            Assert.InRange(a, CivilianBehavior.DefaultCallAfterMinSeconds, CivilianBehavior.DefaultCallAfterMaxSeconds);
        }

        /// <summary>⭐⭐ <c>CE-13333</c> (WC-1, WC-4) — a man who heard the blast near him PHONES IT IN: once his own shock is over he stands in Calling with the
        /// phone to his ear, and he does it ONCE. ✅ Red-proof: WitnessDue always false ⇒ he never reaches Calling.</summary>
        [Fact]
        public void CE13333_AManWhoHeardTheBlast_CallsItIn_Once()
        {
            var w = Walking(_ => true);
            Blast(w, new Vector3(100f, 180f, 0f));                       // 20 m away — well inside the 150 m
            w.Fear(0.5f);                                                // ⚠ the fixture runs no CivilianFearSystem: his fear is faded here as it would fade,
                                                                         //   so he drops and comes up ALARMED instead of running for ever (the live run panics first)
            bool called = false;
            for (int i = 0; i < 60 * 150 && !called; i++) { w.Tick(); called = w.State() == "Calling"; }
            Assert.True(called, $"he never phoned; he is in {w.State()}");
            Assert.Equal(GestureKind.PhoneCall, Gesture(w));
            // he hangs up and does not call again
            for (int i = 0; i < 60 * 30; i++) w.Tick();
            Assert.NotEqual("Calling", w.State());
            Assert.NotEqual(GestureKind.PhoneCall, Gesture(w));
            for (int i = 0; i < 60 * 60; i++) { w.Tick(); Assert.NotEqual("Calling", w.State()); }
        }

        /// <summary>⛔ <c>CE-13333</c> (WC-1) — a blast heard FAR OFF is not his to report: beyond the authored radius he never calls.</summary>
        [Fact]
        public void CE13333_ABlastFarOff_IsNotHisToReport()
        {
            var w = Walking(_ => true);
            Blast(w, new Vector3(100f, 200f - (CivilianBehavior.DefaultWitnessHeardWithinM + 200f), 0f));
            for (int i = 0; i < 60 * 150; i++) { w.Tick(); Assert.NotEqual("Calling", w.State()); }
        }

        /// <summary>⛔⛔ <c>CE-13333</c> (WC-1) — AN INCAPACITATED MAN NEVER CALLS: he is lying there, not phoning. Asserted on the GUARD itself, because the
        /// machine would also keep him out of Calling by taking him to Casualty — ⚠ a whole-machine rail passes even with the rule deleted (measured), so it
        /// would prove nothing. ✅ Red-proof: delete the <c>IsIncapacitated</c> line ⇒ red.</summary>
        [Fact]
        public void CE13333_AnIncapacitatedMan_NeverCalls()
        {
            var w = Walking(_ => true);
            Blast(w, new Vector3(100f, 180f, 0f));
            for (int i = 0; i < 20; i++) w.Tick();                       // ⭐ the memory is made by an ACTIVITY (a guard's writes do not persist, CE-15037)
            var p = CivilianBehavior.Defaults();
            var ws = default(CivilianBehavior.CallState);
            Assert.True(w.Repo.HasComponent<Hrot.Map.Common.Components.WitnessCall>(w.Unit), "he should remember the blast he heard");
            w.Repo.SetSimulationTime(w.Repo.SimulationTime + CivilianBehavior.DefaultCallAfterMaxSeconds + 5f);
            Assert.True(CivilianBehavior.WitnessDue(ref p, ref ws, w.Unit, w.Repo), "a man on his feet, near the blast, past his shock, should be due to call");

            ref var h = ref w.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(w.Unit);
            h.Current = h.Max * 0.05f;                                   // down, not dead
            var ws2 = default(CivilianBehavior.CallState);
            Assert.False(CivilianBehavior.WitnessDue(ref p, ref ws2, w.Unit, w.Repo), "a man who is DOWN must never be due to call");
            // and the machine never puts him there either
            for (int i = 0; i < 60 * 60; i++) { w.Tick(); Assert.NotEqual("Calling", w.State()); }
        }

        /// <summary>⭐ <c>CE-13333</c> (WC-2) — with no services in the city there is nobody to call: <c>HqFor</c> finds none, and he is not broken by it.</summary>
        [Fact]
        public void CE13333_WithNoServices_ThereIsNobodyToCall()
        {
            var w = Walking(_ => true);
            Assert.True(EmergencyDispatch.HqFor(w.Repo, w.Unit).IsNull);
            Blast(w, new Vector3(100f, 180f, 0f));
            for (int i = 0; i < 60 * 150; i++) w.Tick();
            Assert.True(w.Repo.IsAlive(w.Unit));
        }

        /// <summary>⭐ <c>CE-15049</c> — a witness hiding INSIDE a building phones from in there, and is not taken out of the world before he has. 🔴 Red-proofs (compile): the
        /// OwesACall wait dropped ⇒ he is deleted first; the Inside → Calling edge pointed elsewhere ⇒ the edge row.</summary>
        [Fact]
        public void CE15049_AWitnessHiddenInside_PhonesBeforeHeIsGone()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity(4242));
            w.Repo.AddComponent(w.Unit, new Hrot.Map.Common.Components.WitnessCall { HasFrom = 1, Due = (Fdp.Core.SimInstant)1e6 });
            var p = CivilianBehavior.Defaults();
            p.HideMinSeconds = 1f;
            p.HideMaxSeconds = 1.5f;
            var ws = new CivilianBehavior.PanicState();
            int Destroys(int ticks)
            {
                int n = 0;
                for (int i = 0; i < ticks; i++)
                {
                    CivilianBehavior.Inside(ref p, ref ws, w.Unit, w.Repo);
                    w.Tick();
                    n += w.Repo.Bus.ReadManaged<Fdp.Toolkit.NetworkSpawning.Events.DestroyEntityCommand>().Count;
                }
                return n;
            }
            Assert.Equal(0, Destroys(150));
            w.Repo.GetComponentRW<Hrot.Map.Common.Components.WitnessCall>(w.Unit).Called = 1;
            Assert.Equal(1, Destroys(150));

            bool phones = false;
            foreach (var st in CivilianBehavior.BuildCivilianMachine().States.Values)
                if (st.Name == "Inside")
                    foreach (var t in st.Transitions) phones |= t.Target?.Name == "Calling" && (t.GuardFunction ?? "").Contains("WitnessDue");
            Assert.True(phones, "no way from Inside to the phone");
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13372</c> (S6 §4 row 1) — HE SAW IT: a civilian with a man down beside him and NO BANG AT ALL still calls it in, as
        /// <see cref="Hrot.Map.Common.Components.WitnessCue.Seen"/>. ⭐ Before this row the only way into a call was a HEARD sound, so this man
        /// had no path to one however close he stood.
        /// 🔴 Red-proof (compiles): the seen arm disabled ⇒ no <c>WitnessCall</c> at all.
        /// </summary>
        [Fact]
        public void CE13372_AManWhoSEESSomeoneDownBesideHim_CallsItIn_WithNoBang()
        {
            var w = Walking(_ => true);
            // ⛔ no Fear, no FrightFrom, no LastClass: nothing was HEARD
            var at = (Vector3)w.Repo.GetComponentRO<SimTransform>(w.Unit).Position;
            var hurt = w.Repo.CreateEntity();
            w.Repo.AddComponent(hurt, new SimTransform { Position = at + new Vector3(4f, 0f, 0f) });
            w.Repo.AddComponent(hurt, new BehaviorState());
            w.Repo.AddComponent(hurt, new Health { Current = 1f, Max = 100f });
            // ⚠ the thresholds are PER MAN: without them on HIM, Injury.IsIncapacitated cannot classify him and the scan counts nobody
            w.Repo.AddComponent(hurt, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            for (int i = 0; i < 10; i++) w.Tick();
            Assert.True(w.Repo.HasComponent<Hrot.Map.Common.Components.WitnessCall>(w.Unit),
                        $"he saw a man down 4 m away and remembered nothing; he is in {w.State()}");
            Assert.Equal((byte)Hrot.Map.Common.Components.WitnessCue.Seen,
                         w.Repo.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(w.Unit).Cue);
        }

        /// <summary>⭐⭐ <c>CE-13372</c> — GATED AT THE SITUATION (the S6 handoff's rule): no bang and nobody hurt ⇒ NOTHING happens. ⭐ The same
        /// civilian, the same ticks, with the man beside him WELL (Health full) and no sound: he never remembers a thing and never phones.
        /// 🔴 Red-proof (compiles): the seen arm's "is he hurt" test dropped ⇒ he phones about a man who is perfectly fine.</summary>
        [Fact]
        public void CE13372_NoBangAndNobodyHurt_HeNeverCallsAtAll()
        {
            var w = Walking(_ => true);
            var at = (Vector3)w.Repo.GetComponentRO<SimTransform>(w.Unit).Position;
            var well = w.Repo.CreateEntity();
            w.Repo.AddComponent(well, new SimTransform { Position = at + new Vector3(4f, 0f, 0f) });
            w.Repo.AddComponent(well, new BehaviorState());
            w.Repo.AddComponent(well, new Health { Current = 100f, Max = 100f });   // ⭐ he is FINE
            w.Repo.AddComponent(well, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            for (int i = 0; i < 10; i++) w.Tick();
            Assert.False(w.Repo.HasComponent<Hrot.Map.Common.Components.WitnessCall>(w.Unit),
                         "nothing happened, yet he phoned it in");
        }

        /// <summary>A man doing a crime of <paramref name="kind"/> at <paramref name="at"/>, seen until <paramref name="until"/> (sim seconds) — what <c>CrimeActs.Mark</c> leaves.</summary>
        private static Entity Thief(World w, Vector3 at, Hrot.Map.Common.Components.CrimeActKind kind, double until)
        {
            if (!w.Repo.IsComponentTypeRegistered<Hrot.Map.Common.Components.CrimeAct>()) w.Repo.RegisterComponent<Hrot.Map.Common.Components.CrimeAct>();
            var thief = w.Repo.CreateEntity();
            w.Repo.AddComponent(thief, new SimTransform { Position = at });
            w.Repo.AddComponent(thief, new Hrot.Map.Common.Components.CrimeAct { Kind = kind, At = at, Until = (SimInstant)until });
            return thief;
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13384</c> (S6 §14) — HE SEES A CRIME: a calm civilian 4 m from a car being taken (no bang, nobody hurt) calls it in as
        /// <see cref="Hrot.Map.Common.Components.WitnessCue.CloseAct"/>, from where it is done, and names the man. 📐 Before: drone measured (CE-13377) a car taken beside six
        /// civilians — nobody reacted. 🔴 Red-proof (compiling): the crime arm dropped from <c>RememberBlast</c> ⇒ no <c>WitnessCall</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE13384_AManWhoSeesACarTaken_CallsItIn_AsACloseAct_NamingTheThief()
        {
            var w = Walking(_ => true);
            var at = (Vector3)w.Repo.GetComponentRO<SimTransform>(w.Unit).Position;
            var car = at + new Vector3(4f, 0f, 0f);
            var thief = Thief(w, car, Hrot.Map.Common.Components.CrimeActKind.CarTheft, w.Repo.SimulationTime + 100.0);
            for (int i = 0; i < 10; i++) w.Tick();
            Assert.True(w.Repo.HasComponent<Hrot.Map.Common.Components.WitnessCall>(w.Unit), $"a car was taken 4 m from him and he noticed nothing; he is in {w.State()}");
            var call = w.Repo.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(w.Unit);
            Assert.Equal((byte)Hrot.Map.Common.Components.WitnessCue.CloseAct, call.Cue);
            Assert.Equal(car, (Vector3)call.From);
            Assert.Equal(thief, call.Who);
        }

        /// <summary>⭐⭐ <c>CE-13384</c> — GATED AT THE SITUATION: an act already OVER, or one done FAR from him, is not a call. 🔴 Red-proof (compiling): the act's
        /// time test dropped from <c>CrimeActs.SeenBy</c> ⇒ he calls about a theft long over ⇒ red.</summary>
        [Fact]
        public void CE13384_AnActLongOver_OrFarFromHim_IsNoCall()
        {
            var w = Walking(_ => true);
            var at = (Vector3)w.Repo.GetComponentRO<SimTransform>(w.Unit).Position;
            Thief(w, at + new Vector3(4f, 0f, 0f), Hrot.Map.Common.Components.CrimeActKind.CarTheft, w.Repo.SimulationTime - 1.0);   // over
            Thief(w, at + new Vector3(CivilianBehavior.WitnessSeenWithinM + 20f, 0f, 0f), Hrot.Map.Common.Components.CrimeActKind.BreakIn, w.Repo.SimulationTime + 100.0);   // far
            for (int i = 0; i < 10; i++) w.Tick();
            Assert.False(w.Repo.HasComponent<Hrot.Map.Common.Components.WitnessCall>(w.Unit), "nothing he could see happened, yet he phoned it in");
        }

        // ── ⭐ CE-13379 — an animal that attacks, in view (Everyday Calls §17) ──

        /// <summary>⭐⭐ <c>CE-13379</c> — of the people who SEE an animal attacking, some call it in: an <see cref="Hrot.Map.Common.Components.WitnessCue.Animal"/> cue, where it is, naming it. ⛔ Nobody calls about a
        /// calm one. 🔴 Red-proofs: the cue dropped from <c>RememberBlast</c> ⇒ no call · the Dangerous flag not asked ⇒ the calm row.</summary>
        [Theory]
        [InlineData(true, false, true)]
        [InlineData(false, false, false)]
        [InlineData(true, true, true)]    // not one of those who call, but it hurt him
        public unsafe void CE13379_AnAnimalAttacksInView_IsCalledIn_ACalmOneIsNot(bool attacks, bool hurt, bool calls)
        {
            var w = Walking(e => CivilianBehavior.CallsAboutAnAnimal(e) != hurt);
            if (hurt) { var h = w.Repo.GetComponent<Fdp.Toolkit.Combat.Components.Health>(w.Unit); h.Current = h.Max - 8f; w.Repo.SetComponent(w.Unit, h); }
            var at = (Vector3)w.Repo.GetComponentRO<SimTransform>(w.Unit).Position + new Vector3(12f, 0f, 0f);
            var dog = w.Repo.CreateEntity();
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>()) w.Repo.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>()) w.Repo.RegisterComponent<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>();
            w.Repo.AddComponent(dog, new SimTransform { Position = at });
            w.Repo.AddComponent(dog, new Fdp.Toolkit.Animals.AnimalState { Flags = attacks ? Fdp.Toolkit.Animals.AnimalFlags.Dangerous : 0 });
            var tracks = new Fdp.Toolkit.Perception.Components.ActiveSensorTracks { Count = 1 };
            tracks.EntityIds[0] = (long)dog.PackedValue;
            tracks.Modalities[0] = (byte)Fdp.Toolkit.Perception.Components.SensorModality.Visual;
            if (w.Repo.HasComponent<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>(w.Unit)) w.Repo.SetComponent(w.Unit, tracks); else w.Repo.AddComponent(w.Unit, tracks);
            float Level(float d) => Fdp.Toolkit.Civilians.AnimalInView.LevelOf(w.Repo, dog, d);
            Assert.Equal(attacks ? (0.65f, 0.9f, 0f) : (0f, 0f, 0f), (Level(12f), Level(5f), Level(35f)));
            for (int i = 0; i < 10; i++) w.Tick();
            Assert.Equal(calls, w.Repo.HasComponent<Hrot.Map.Common.Components.WitnessCall>(w.Unit));
            if (!calls) return;
            var call = w.Repo.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(w.Unit);
            Assert.Equal(((byte)Hrot.Map.Common.Components.WitnessCue.Animal, dog, at), (call.Cue, call.Who, (Vector3)call.From));
            w.Repo.AddComponent(dog, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 80f });   // ⭐ CE-13465 — shot in its charge: its flag stays, nobody fears it. 🔴 Red-proof: only the flag asked ⇒ 0.65
            Assert.Equal((0f, 0f), (Level(12f), Level(5f)));
        }

        // ── ⭐ CE-13380 — a weapon in view (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §11): what CivilianFearSystem writes, and what he does ──

        /// <summary>He sees a weapon at <paramref name="from"/> for <paramref name="seconds"/> (the fear system's own write, 4 times a second).</summary>
        private static void SeesAWeapon(World w, Vector3 from, float level, byte seen, double seconds)
        {
            for (double t = 0; t < seconds; t += 0.25)
            {
                ref var f = ref w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit);
                f.Value = System.MathF.Max(f.Value, level);
                f.FrightFrom = from; f.HasFrightFrom = 1; f.Seen = seen;
                f.LastFrightAt = (Fdp.Core.SimInstant)w.Repo.SimulationTime;
                w.Run(0.25);
            }
        }

        /// <summary>Carried: he walks away from it, calm; when he has not seen it for a while he goes back to his day. 🔴 Red-proof: the guard gone ⇒ he strolls past the gunman.</summary>
        [Fact]
        public void CE13380_AManWithAWeapon_IsKeptAwayFrom_WithoutPanic()
        {
            var w = Walking(_ => true);
            var at = (Vector3)w.Repo.GetComponentRO<SimTransform>(w.Unit).Position;
            SeesAWeapon(w, at + new Vector3(8f, 0f, 0f), WeaponInView.CarriedLevel, WeaponInView.Seen, 1.0);
            Assert.Equal("Dispersing", w.State());
            Assert.True(Walk(w).Destination.X < at.X - 20f, $"away from him: {Walk(w).Destination} from {at}");
            w.Run(CivilianBehavior.DisperseSeconds + 2.0);
            Assert.Equal("Routine", w.State());
        }

        /// <summary>He comes up the street at her: she steps to the side he leaves free, not on ahead of him; walking off or standing, straight away. And once it is no longer aimed she does not crouch on in sight of him.
        /// 🔴 Red-proofs: the heading not read ⇒ on ahead of him · the way out of the alarm gone ⇒ still crouched.</summary>
        [Fact]
        public void CE13380_SheStepsOutOfHisPath_AndTheAlarmEndsInWalkingAway()
        {
            var w = Walking(_ => true);
            var me = new Vector3(2f, 30f, 0f);
            var north = new Vector3(0f, 5f, 0f);
            var step = CivilianBehavior.OutOfHisWay(me, Vector3.Zero, north, w.Unit);
            Assert.True(step.X > 0.9f && step.Y < 0.4f, $"{step}");
            Assert.True(CivilianBehavior.OutOfHisWay(me with { X = -2f }, Vector3.Zero, north, w.Unit).X < -0.9f);
            Assert.True(CivilianBehavior.OutOfHisWay(me, Vector3.Zero, -north, w.Unit).Y > 0.9f);
            Assert.True(CivilianBehavior.OutOfHisWay(me, Vector3.Zero, Vector3.Zero, w.Unit).Y > 0.9f);

            var at = (Vector3)w.Repo.GetComponentRO<SimTransform>(w.Unit).Position;
            SeesAWeapon(w, at + new Vector3(8f, 0f, 0f), WeaponInView.AimedLevel, WeaponInView.Seen, 0.5);
            Assert.Equal("Alarmed", w.State());
            w.Fear(WeaponInView.CarriedLevel);
            SeesAWeapon(w, at + new Vector3(8f, 0f, 0f), WeaponInView.CarriedLevel, WeaponInView.Seen, 0.5);
            Assert.Equal("Dispersing", w.State());
        }

        /// <summary>Aimed at HIM: he stands with his hands up while it lasts, and runs once it is lowered. 🔴 Red-proofs: the guard gone ⇒ he panics under the gun · the hold not counted from the last sight of it ⇒ his hands drop at once.</summary>
        [Fact]
        public void CE13380_AWeaponAimedAtHim_HandsUp_ThenHeRuns()
        {
            var w = Walking(e => !CivilianBehavior.Frozen(CivilianBehavior.Defaults(), e));
            var at = (Vector3)w.Repo.GetComponentRO<SimTransform>(w.Unit).Position;
            SeesAWeapon(w, at + new Vector3(3f, 0f, 0f), WeaponInView.AimedAtHimLevel, WeaponInView.AimedAtHim, 8.0);
            Assert.Equal("Surrender", w.State());
            Assert.Equal(Fdp.Toolkit.Combat.GestureKind.HandsUp, Fdp.Toolkit.Combat.Gestures.Of(w.Repo, w.Unit));
            w.Run(2.5);
            Assert.Equal("Surrender", w.State());   // lowered: his hands stay up a few seconds more
            w.Run(CivilianBehavior.SurrenderHoldSeconds - 1.0);
            Assert.NotEqual("Surrender", w.State());
            Assert.NotEqual(Fdp.Toolkit.Combat.GestureKind.HandsUp, Fdp.Toolkit.Combat.Gestures.Of(w.Repo, w.Unit));
            Assert.True(w.Mode is CivilianMode.Panic or CivilianMode.Shelter or CivilianMode.Cower, $"{w.Mode}");
        }

        /// <summary>⭐ <c>CE-13381</c> — the man it is aimed at always phones, but never while it is aimed at him. 🔴 Red-proofs: he phones with the pistol on him · he remembers nothing.</summary>
        [Fact]
        public void CE13381_TheVictimPhones_OnceTheWeaponIsOffHim()
        {
            var w = Walking(e => !CivilianBehavior.Frozen(CivilianBehavior.Defaults(), e));
            var gun = (Vector3)w.Repo.GetComponentRO<SimTransform>(w.Unit).Position + new Vector3(2f, 0f, 0f);
            SeesAWeapon(w, gun, WeaponInView.AimedAtHimLevel, WeaponInView.AimedAtHim, 60.0);   // longer than any shock (90 s x 0.4)
            Assert.Equal("Surrender", w.State());
            Assert.Equal(0, w.Repo.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(w.Unit).Called);
            w.Run(3.0);
            Assert.Equal(1, w.Repo.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(w.Unit).Called);
        }

        /// <summary>Some of those who saw it phone the police, to where the MAN was; most do not. 🔴 Red-proof: the share gone ⇒ the whole street calls.</summary>
        [Fact]
        public void CE13380_AShareOfThemCalls_ToWhereTheManWas()
        {
            int calls = 0;
            for (int k = 0; k < 12; k++)
            {
                int skip = k;
                var w = Walking(_ => skip-- == 0);
                var gun = (Vector3)w.Repo.GetComponentRO<SimTransform>(w.Unit).Position + new Vector3(12f, 0f, 0f);
                SeesAWeapon(w, gun, WeaponInView.CarriedLevel, WeaponInView.Seen, 0.5);
                if (!w.Repo.HasComponent<Hrot.Map.Common.Components.WitnessCall>(w.Unit)) continue;
                calls++;
                var c = w.Repo.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(w.Unit);
                Assert.Equal((byte)Hrot.Map.Common.Components.WitnessCue.Weapon, c.Cue);
                Assert.Equal(gun, c.From);
            }
            Assert.InRange(calls, 1, 8);
        }

        /// <summary>⭐⭐ <c>CE-13391</c> (Everyday Calls §15) — he hears SHOTS: that is what he will phone in; and a man with a gun he saw and has not reported yet becomes shots once they are fired.
        /// 🔴 Red-proofs (compiling): gunfire not remembered ⇒ no call · the call he owes not upgraded ⇒ the police come for a man with a gun.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CE13391_Gunfire_IsCalledIn_AsShots(bool sawAWeaponFirst)
        {
            var w = Walking(_ => true);
            if (sawAWeaponFirst)
                w.Repo.AddComponent(w.Unit, new Hrot.Map.Common.Components.WitnessCall { HasFrom = 1, Cue = (byte)Hrot.Map.Common.Components.WitnessCue.Weapon, Due = (Fdp.Core.SimInstant)(w.Repo.SimulationTime + 60d) });
            w.Fear(0.5f);
            ref var fear = ref w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit);
            fear.FrightFrom = new Vector3(130f, 200f, 0f);
            fear.HasFrightFrom = 1;
            fear.LastClass = (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.SmallArms;
            fear.HeardAt = (Fdp.Core.SimInstant)w.Repo.SimulationTime;
            for (int i = 0; i < 6; i++) w.Tick();
            Assert.True(w.Repo.HasComponent<Hrot.Map.Common.Components.WitnessCall>(w.Unit), $"no call; he is in {w.State()}");
            Assert.Equal(Hrot.Map.Common.Components.WitnessCue.Gunfire, (Hrot.Map.Common.Components.WitnessCue)w.Repo.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(w.Unit).Cue);
        }

        /// <summary>⭐⭐ <c>CE-16046</c> — he saw a man go down and THEN the bang reached him: what he will phone in is the explosion. A bang too far off to report leaves it a man down.
        /// 🔴 Red-proofs (compiling): the call he owes not upgraded ⇒ row 1 stays Seen · the distance not asked ⇒ row 2 is an explosion.</summary>
        [Theory]
        [InlineData(30f, Hrot.Map.Common.Components.WitnessCue.Explosion)]
        [InlineData(400f, Hrot.Map.Common.Components.WitnessCue.Seen)]
        public void CE16046_HeSawAManGoDown_ThenHeardTheBlast_IsTheBlast(float metresOff, Hrot.Map.Common.Components.WitnessCue cue)
        {
            var w = Walking(_ => true);
            var at = (Vector3)w.Repo.GetComponentRO<SimTransform>(w.Unit).Position;
            w.Repo.AddComponent(w.Unit, new Hrot.Map.Common.Components.WitnessCall { HasFrom = 1, From = at, Cue = (byte)Hrot.Map.Common.Components.WitnessCue.Seen, Due = (Fdp.Core.SimInstant)(w.Repo.SimulationTime + 60.0) });
            w.Fear(0.5f);
            ref var fear = ref w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit);
            fear.FrightFrom = at + new Vector3(metresOff, 0f, 0f);
            fear.HasFrightFrom = 1;
            fear.LastClass = (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Explosion;
            fear.HeardAt = (Fdp.Core.SimInstant)w.Repo.SimulationTime;
            for (int i = 0; i < 6; i++) w.Tick();
            Assert.Equal(cue, (Hrot.Map.Common.Components.WitnessCue)w.Repo.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(w.Unit).Cue);
        }

        /// <summary>⭐ <c>CE-15049</c> — a man the blast HITS panics at once and hears it a frame later: he never drops flat, and still remembers the blast he will phone in.
        /// 📐 <c>pl-witness</c>: two bystanders hurt by the bomb called or never called by which came first. 🔴 Red-proof (compiles): Panic does not remember ⇒ red.</summary>
        [Fact]
        public void CE15049_AManWhoPanicsBeforeHeHearsTheBlast_StillRemembersIt()
        {
            var w = Walking(_ => true);
            w.Fear(1f);                                                   // hit: his fear is full, nothing heard yet
            for (int i = 0; i < 5; i++) w.Tick();
            Assert.Equal("Panic", w.State());
            ref var fear = ref w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit);
            fear.FrightFrom = new Vector3(100f, 180f, 0f);
            fear.HasFrightFrom = 1;
            fear.LastClass = (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Explosion;
            fear.HeardAt = (Fdp.Core.SimInstant)w.Repo.SimulationTime;
            for (int i = 0; i < 5; i++) w.Tick();
            Assert.True(w.Repo.HasComponent<Hrot.Map.Common.Components.WitnessCall>(w.Unit), $"he forgot the blast; he is in {w.State()}");
        }

        /// <summary>⭐⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §9) — a CAR CRASH alarms nobody and is still called in, as what it is and sooner
        /// than a bomb: he stays in his routine, remembers a crash, and phones within a quarter of his shock. 🔴 Red-proofs (compiling): Routine does not remember ⇒ no
        /// call · the delay share dropped ⇒ too late.</summary>
        [Fact]
        public void CE13364_ACrashHeardFromHisRoutine_IsCalledIn_AsACrash_Sooner()
        {
            var w = Walking(_ => true);
            ref var fear = ref w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit);
            fear.FrightFrom = new Vector3(100f + 30f, 200f, 0f);
            fear.HasFrightFrom = 1;
            fear.LastClass = (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Crash;
            fear.HeardAt = fear.LastFrightAt = (Fdp.Core.SimInstant)w.Repo.SimulationTime;
            fear.Value = 0.1f;
            bool called = false;
            int ticks = (int)(60 * (CivilianBehavior.DefaultCallAfterMaxSeconds * CivilianBehavior.CrashCallDelayShare + 2f));
            for (int i = 0; i < ticks && !called; i++)
            {
                w.Tick(); called = w.State() == "Calling";
                Assert.True(called || w.State() == "Routine", $"a crash threatens nobody, yet he is in {w.State()}");
            }
            Assert.True(called, "he never phoned the crash in");
            // ⭐ CE-13372 — the one-bit `Crash` became a CUE byte; `WitnessCue.Crash` keeps its value and its meaning
            Assert.Equal((byte)Hrot.Map.Common.Components.WitnessCue.Crash, w.Repo.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(w.Unit).Cue);
        }

        /// <summary>⭐ <c>CE-15037</c> — the LIVE case: a bystander 70 m off hears the blast but is never frightened enough to leave his ROUTINE.
        /// He must still phone it in. 📐 This is the shape that does not fire on `living-town`.</summary>
        [Fact]
        public void CE15037_AManWhoNeverLeavesHisRoutine_StillCallsItIn()
        {
            var w = Walking(_ => true);
            ref var fear = ref w.Repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(w.Unit);
            fear.FrightFrom = new Vector3(100f + 70f, 200f, 0f);          // 70 m east of him
            fear.HasFrightFrom = 1;
            fear.LastClass = (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Explosion;
            fear.HeardAt = fear.LastFrightAt = (Fdp.Core.SimInstant)w.Repo.SimulationTime;
            fear.Value = 0.05f;                                           // far off: it never alarms him
            Assert.Equal("Routine", w.State());
            bool called = false;
            for (int i = 0; i < 60 * 150 && !called; i++) { w.Tick(); called = w.State() == "Calling"; }
            Assert.True(called, $"a bystander who merely HEARD it never phoned; he is in {w.State()}");
        }

    }
}
