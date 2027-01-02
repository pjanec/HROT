using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Behavior.Translators;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Combat.Translators;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Behavior.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-2152</c> C-a (R-274 C / R-2009 C3 / R-2011 C5–C10, docs/DESIGN_Entity_Interactions.md §7.4.8) — a soldier carries or drags
    /// a wounded comrade with the SAME embark mechanism: only a man down may be carried, by a carrier in the fight; the mode rides in the
    /// list; the carrier cannot fire while carrying and gets his fire back when he puts him down; the casualty is held behind him by mode;
    /// a carrier who goes down drops the casualty alive.
    /// </summary>
    public sealed class PersonCarrierTests : IDisposable
    {
        private readonly EntityRepository _world = new();

        public PersonCarrierTests()
        {
            _world.RegisterComponent<PassengerBuffer>();
            _world.RegisterComponent<CarrierSeats>();
            _world.RegisterComponent<OpenPassengerCabin>();
            _world.RegisterComponent<PersonCarrier>();
            _world.RegisterComponent<IsEmbarkedTag>();
            _world.RegisterComponent<Health>();
            _world.RegisterComponent<InjuryThresholds>();
            _world.RegisterComponent<ActorCapabilityState>();
            _world.RegisterComponent<SimTransform>();
            _world.RegisterEvent<DamageAssessedEvent>();
            _world.RegisterComponent<IsAssistingTag>();                 // ⭐ T-a
            _world.RegisterComponent<WeaponSystemParams>(); _world.RegisterComponent<Mountable>();             // ⭐ T-a — a two-man weapon
            _world.RegisterComponent<CarrierStations>();                // ⭐ T-a — the soldier's carry station (WS-2)
            if (!_world.IsComponentTypeRegistered<EntityInfo>()) _world.RegisterComponent<EntityInfo>();
        }

        public void Dispose() => _world.Dispose();

        private const ActorCapabilities MoveAndFire = ActorCapabilities.CanMove | ActorCapabilities.CanShoot;

        /// <summary>A soldier of a type declaring Gen.Carrier.PersonCarrier() and Gen.Injury, through the real translators.</summary>
        private Entity Soldier(float health, Vector3 at = default)
        {
            var e = _world.CreateEntity();
            _world.AddComponent(e, new Health { Current = health, Max = 100f });
            _world.AddComponent(e, new ActorCapabilityState { Capabilities = MoveAndFire | ActorCapabilities.CanInteract });
            _world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            var t = new TkbTemplate("Soldier", 4343L);
            t.AddDescriptor(CarrierDefDto.PersonCarrier());
            t.AddDescriptor(new InjuryDefDto());
            new CarrierTkbTranslator().Inject(_world, e, t);
            new InjuryTkbTranslator().Inject(_world, e, t);
            CombatLife.ApplyHitCapabilities(_world, e, in _world.GetComponentRO<Health>(e));
            return e;
        }

        private ActorCapabilities Caps(Entity e) => _world.GetComponentRO<ActorCapabilityState>(e).Capabilities;

        /// <summary>⭐ R-2009 C3 — a healthy soldier cannot be picked up, nor can a downed carrier carry; a man down can be, by a carrier in the
        /// fight, in the mode asked (a seated request is carried). ✅ Red-proof: TryEmbark without the person gate ⇒ the healthy one is
        /// carried ⇒ red.</summary>
        [Fact]
        public void OnlyAManDown_IsCarried_AndOnlyByACarrierInTheFight()
        {
            var carrier = Soldier(100f);
            var healthy = Soldier(90f);
            var down = Soldier(20f);
            var downCarrier = Soldier(10f);

            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, healthy, carrier));
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, down, downCarrier, mode: CarryMode.Dragged));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, down, carrier, mode: CarryMode.Dragged));
            Assert.Equal(CarryMode.Dragged, _world.GetComponentRO<IsEmbarkedTag>(down).Mode);
            Assert.Equal(CarryMode.Dragged, _world.GetComponentRO<PassengerBuffer>(carrier).ModeOf(0));

            var other = Soldier(100f);
            var down2 = Soldier(15f);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, down2, other));   // seated request ⇒ carried
            Assert.Equal(CarryMode.Carried, _world.GetComponentRO<IsEmbarkedTag>(down2).Mode);
        }

        /// <summary>⭐⭐ <c>R-4483</c> (user, 2027-01-02; CE-13462 ②) — a DEAD man is down too: he is lifted (onto the stretcher), by a carrier in the fight; a dead
        /// carrier carries nobody. 🔴 Red-proof: the gate back to incapacitated only ⇒ the dead man is refused ⇒ red.</summary>
        [Fact]
        public void R4483_ADeadMan_IsCarried_TooByACarrierInTheFight()
        {
            var carrier = Soldier(100f);
            var dead = Soldier(0f);
            var deadCarrier = Soldier(0f);
            var body2 = Soldier(0f);
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, body2, deadCarrier, mode: CarryMode.Carried));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, dead, carrier, mode: CarryMode.Carried));
            Assert.Equal(carrier, _world.GetComponentRO<IsEmbarkedTag>(dead).VehicleEntity);
        }

        /// <summary>⭐ <c>CE-18121</c> — two men raise one casualty in the same tick: the first has him, the second is refused and keeps his hands free; once he is set down the second may take him.
        /// ✅ Red-proof: HeldBy answers false ⇒ both lists name him ⇒ red (📐 ir-incident-medics: he jumped between two medics every frame).</summary>
        [Fact]
        public void CE18121_AManInAnothersHands_IsNotPickedUp()
        {
            Entity first = Soldier(100f), second = Soldier(100f), down = Soldier(20f);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, down, first, mode: CarryMode.Carried));
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, down, second, mode: CarryMode.Carried));
            Assert.Equal(first, _world.GetComponentRO<IsEmbarkedTag>(down).VehicleEntity);
            Assert.False(Embarkation.IsAboard(_world, down, second));
            Assert.Equal(MoveAndFire, Caps(second) & MoveAndFire);

            Assert.True(Embarkation.Disembark(_world, down, first));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, down, second, mode: CarryMode.Carried));
        }

        /// <summary>⭐ C7 — the carrier keeps moving but cannot fire while carrying; setting the casualty down gives his fire back, and the
        /// casualty stays down. ✅ Red-proof: ReleaseCarrier doing nothing ⇒ he never fires again ⇒ red.</summary>
        [Fact]
        public void Carrying_TakesTheCarriersFire_PuttingHimDownGivesItBack()
        {
            var carrier = Soldier(100f);
            var down = Soldier(20f);
            Embarkation.TryEmbark(_world, down, carrier, mode: CarryMode.Carried);
            Assert.Equal(ActorCapabilities.CanMove, Caps(carrier) & MoveAndFire);

            Assert.True(Embarkation.Disembark(_world, down, carrier));
            Assert.Equal(MoveAndFire, Caps(carrier) & MoveAndFire);
            Assert.Equal((ActorCapabilities)0, Caps(down) & MoveAndFire);
            Assert.Equal(CarryMode.Seated, _world.GetComponentRO<PassengerBuffer>(carrier).ModeOf(0));
        }

        /// <summary>⭐ C10 — the casualty is held behind the carrier by mode (dragged ≈ 1 m behind his heading, carried on the shoulder),
        /// on every node that owns his position. ✅ Red-proof: CarryAndKill ignoring the offset ⇒ the dragged man sits on the carrier ⇒ red.</summary>
        [Fact]
        public void TheCasualty_IsHeldBehindTheCarrier_ByMode()
        {
            var dragger = Soldier(100f, new Vector3(10f, 0f, 0f));
            var dragged = Soldier(20f);
            var lifter = Soldier(100f, new Vector3(0f, 10f, 0f));
            var lifted = Soldier(20f);
            Embarkation.TryEmbark(_world, dragged, dragger, mode: CarryMode.Dragged);
            Embarkation.TryEmbark(_world, lifted, lifter, mode: CarryMode.Carried);

            new EmbarkedStateSystem().Execute(_world, 0.016f); new Fdp.Toolkit.Terrain.CarrySystem().Execute(_world, 0.016f);   // ⭐ CE-3719 — the ONE carry places him (after the movers), not EmbarkedStateSystem

            var d = _world.GetComponentRO<SimTransform>(dragged).Position;
            Assert.Equal(9f, d.X, 3);   // heading +X ⇒ one metre behind on X
            Assert.Equal(0f, d.Y, 3);
            Assert.Equal<System.Numerics.Vector3>(new Vector3(0f, 10f, 0f), _world.GetComponentRO<SimTransform>(lifted).Position);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3932</c> (unreal-ig's carry note A / D) — a man carried in the ARMS is LIFTED over 4.4 s and LAID down over 6.6 s, the carrier standing
        /// still (the roles switch at the start of each); a DRAG starts and ends at once. 🔴 Red-proofs (compiling): the lift hold out ⇒ Success at the embark ·
        /// the lay hold out ⇒ Success at the disembark.
        /// </summary>
        [Fact]
        public unsafe void CE3932_AManInTheArms_IsLiftedOver4p4s_AndLaidOver6p6s_ADragIsAtOnce()
        {
            _world.RegisterEvent<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>();
            _world.RegisterEvent<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>();
            const float dt = 0.1f;

            foreach (var mode in new[] { CarryMode.Carried, CarryMode.Dragged })
            {
                var carrier = Soldier(100f, new Vector3(0f, 0f, 0f));
                var down = Soldier(20f, new Vector3(1.2f, -0.55f, 0f));
                var pick = new Fdp.Toolkit.Behavior.Executors.PickUpExecutor();
                var ch = new InteractionChannel();
                System.Runtime.CompilerServices.Unsafe.As<byte, Fdp.Toolkit.Behavior.Executors.PickUpParams>(ref ch.Params[0])
                    = new Fdp.Toolkit.Behavior.Executors.PickUpParams { Casualty = down, Mode = mode, Reach = 1.8f };
                pick.OnEnter(carrier, ref ch, _world);
                pick.Execute(carrier, ref ch, _world, dt);                      // in reach ⇒ the embark is asked
                Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, down, carrier, mode: mode));   // the owner applies it (roles switch)
                int lift = -1;
                for (int i = 1; i <= 200 && lift < 0; i++) { pick.Execute(carrier, ref ch, _world, dt); if (ch.Status == Fbt.NodeStatus.Success) lift = i; }
                if (mode == CarryMode.Carried) Assert.InRange(lift * dt, 4.4f - 1e-3f, 4.4f + dt + 1e-3f);
                else Assert.Equal(1, lift);

                var lay = new Fdp.Toolkit.Behavior.Executors.PutDownExecutor();
                var pd = new InteractionChannel();
                lay.OnEnter(carrier, ref pd, _world);
                lay.Execute(carrier, ref pd, _world, dt);                       // the disembark is asked
                Assert.True(Embarkation.Disembark(_world, down, carrier));      // the owner applies it (roles end)
                int laid = -1;
                for (int i = 1; i <= 200 && laid < 0; i++) { lay.Execute(carrier, ref pd, _world, dt); if (pd.Status == Fbt.NodeStatus.Success) laid = i; }
                if (mode == CarryMode.Carried) Assert.InRange(laid * dt, 6.6f - 1e-3f, 6.6f + dt + 1e-3f);
                else Assert.Equal(1, laid);
            }

            // ⛔ a WEAPON taken in the hands is not lifted like a man: done at the embark (WeaponSystemBehaviors picks a weapon up in Carried mode)
            var man = Soldier(100f);
            var gun = Gun();
            var take = new Fdp.Toolkit.Behavior.Executors.PickUpExecutor();
            var wc = new InteractionChannel();
            System.Runtime.CompilerServices.Unsafe.As<byte, Fdp.Toolkit.Behavior.Executors.PickUpParams>(ref wc.Params[0])
                = new Fdp.Toolkit.Behavior.Executors.PickUpParams { Casualty = gun, Mode = CarryMode.Carried, Reach = 1.8f };
            take.OnEnter(man, ref wc, _world);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, gun, man));
            take.Execute(man, ref wc, _world, dt);
            Assert.Equal(Fbt.NodeStatus.Success, wc.Status);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3932</c> (note B / E) — a man carried in the ARMS is laid with his pelvis 1.2 m ahead of the carrier and 0.55 m to his right, ACROSS his
        /// path, head to the carrier's right (his forward = the carrier's right); a dragged man stays where he was held; the pick-up stop is the clip's 1.32 m
        /// from him on the way to him, and asked again from there it answers the same spot. And the carry walk is ≈ 1.1 m/s (0.18 of the 6 m/s sprint).
        /// 🔴 Red-proof (compiling): LeavePoint without the arms spot ⇒ laid on the carrier ⇒ red.
        /// </summary>
        [Fact]
        public void CE3932_AManInTheArms_IsLaidWhereTheClipLeavesHim_AndPickedUpFromTheClipsDistance()
        {
            var carrier = Soldier(100f, new Vector3(10f, 5f, 0f));   // heading +X ⇒ forward (1, 0), right (0, −1)
            var down = Soldier(20f);
            Embarkation.TryEmbark(_world, down, carrier, mode: CarryMode.Carried);
            _world.GetComponentRW<SimTransform>(down).Position = new Vector3(10f, 5f, 0f);   // held in his arms
            Assert.True(Embarkation.Disembark(_world, down, carrier));
            var at = _world.GetComponentRO<SimTransform>(down);
            Assert.Equal(11.2f, at.Position.X, 3);
            Assert.Equal(4.45f, at.Position.Y, 3);
            var headTo = Vector3.Transform(Vector3.UnitX, at.Rotation);
            Assert.Equal(0f, headTo.X, 3);
            Assert.Equal(-1f, headTo.Y, 3);                            // his head to the carrier's right

            var dragger = Soldier(100f, new Vector3(0f, 20f, 0f));
            var dragged = Soldier(20f);
            Embarkation.TryEmbark(_world, dragged, dragger, mode: CarryMode.Dragged);
            _world.GetComponentRW<SimTransform>(dragged).Position = new Vector3(-1f, 20f, 0f);
            Assert.True(Embarkation.Disembark(_world, dragged, dragger));
            Assert.Equal<Vector3>(new Vector3(-1f, 20f, 0f), _world.GetComponentRO<SimTransform>(dragged).Position);

            var him = new Vector3(20f, 0f, 0f);
            var stop = Embarkation.ArmsCarryStop(new Vector3(0f, 3f, 0f), him);
            Assert.Equal(1.32f, Vector3.Distance(stop, him), 2);
            Assert.Equal(0f, Vector3.Distance(stop, Embarkation.ArmsCarryStop(stop, him)), 3);   // a fixed point: the walk does not chase it
            Assert.Equal(3f, Embarkation.ArmsCarryStop(new Vector3(0f, 3f, 0f), him with { Z = 3f }).Z, 3);   // ⭐ CE-19053 — a man on another floor is walked to THERE

            Assert.InRange(6f * new PersonCarryDto().CarrySpeedFactor, 0.9f, 1.2f);
        }

        /// <summary>⭐ C9 — a carrier who goes down (incapacitated, or killed) DROPS the casualty where he lies, alive — never killed with
        /// him. ✅ Red-proof: CarryAndKill without the drop ⇒ the casualty stays aboard a body ⇒ red.</summary>
        [Fact]
        public void ACarrierGoingDown_DropsTheCasualty_Alive()
        {
            var carrier = Soldier(100f);
            var down = Soldier(20f);
            Embarkation.TryEmbark(_world, down, carrier, mode: CarryMode.Carried);

            _world.GetComponentRW<Health>(carrier).Current = 0f;   // killed
            var sys = new EmbarkedStateSystem();
            sys.Execute(_world, 0.016f);

            Assert.False(_world.HasComponent<IsEmbarkedTag>(down));
            Assert.Equal(0, _world.GetComponentRO<PassengerBuffer>(carrier).Count);
            Assert.Equal(1, sys.Dropped);
            Assert.Equal(0, sys.Killed);
            Assert.True(CombatLife.IsAlive(_world, down));
        }

        /// <summary>⭐ C1 — the profile is a type fact: a person type gets <see cref="PersonCarrier"/> and survivable passengers; a vehicle type
        /// neither (its passengers still die with it).</summary>
        [Fact]
        public void TheProfile_IsStampedFromTheType()
        {
            var soldier = Soldier(100f);
            Assert.True(_world.HasComponent<PersonCarrier>(soldier));
            Assert.Equal(0.3f, _world.GetComponentRO<PersonCarrier>(soldier).DragSpeedFactor);
            Assert.Equal((byte)1, _world.GetComponentRO<CarrierSeats>(soldier).PassengersSurvive);
            Assert.Equal(8, _world.GetComponentRO<CarrierSeats>(soldier).SeatCount);   // ⭐ WS-2 (W-G) — the casualty seat + the carry station · ⭐ CE-3233 (B-11) — + the back and the hidden · ⭐ devices S1b-3 — + the four kit stations station
            Assert.Equal(1, Embarkation.CapacityOf(_world, soldier));   // ...of which one carries a man

            var apc = _world.CreateEntity();
            var t = new TkbTemplate("Apc", 4344L);
            t.AddDescriptor(CarrierDefDto.PassengerSeats(4));
            new CarrierTkbTranslator().Inject(_world, apc, t);
            Assert.False(_world.HasComponent<PersonCarrier>(apc));
            Assert.Equal((byte)0, _world.GetComponentRO<CarrierSeats>(apc).PassengersSurvive);
        }
            // ── ⭐⭐ Team carry T-a (R-2017; docs/DESIGN_Entity_Interactions.md §7.5; STEER_Behaviors_To_Backend_Team_Carry.md) ──────────────────

        /// <summary>A weapon system of the given portability, carried on a soldier's carry station.</summary>
        private Entity Weapon(WeaponPortability portable)
        {
            var e = _world.CreateEntity();
            _world.AddComponent(e, new SimTransform { Rotation = Quaternion.Identity });
            var t = new TkbTemplate("Weapon", 4345L);
            t.AddDescriptor(new WeaponSystemDto { MountKinds = MountKinds.Ground | MountKinds.Carried, Portable = portable });
            new WeaponSystemTkbTranslator().Inject(_world, e, t);
            return e;
        }

        /// <summary>
        /// ⭐⭐ T4 — a STRETCHER and a TWO-MAN weapon need a named second man — alive and in the fight, carrying nothing, the carrier's side,
        /// within 2 m; a one-man load refuses one. The pair's fire goes (T5), and the second man is tagged and stands still (T1, T3).
        /// ✅ Red-proof: TryEmbark without the team gate ⇒ a stretcher goes with nobody at the rear ⇒ red.
        /// </summary>
        [Fact]
        public void TA_AStretcher_AndATwoManWeapon_NeedAFitSecondMan_AOneManLoadRefusesOne()
        {
            var carrier = Soldier(100f);
            var casualty = Soldier(20f);
            var far = Soldier(100f, new Vector3(5f, 0f, 0f));
            var hurt = Soldier(10f, new Vector3(1f, 0f, 0f));
            var enemy = Soldier(100f, new Vector3(1f, 0f, 0f));
            _world.AddComponent(carrier, new EntityInfo { ForceId = ForceId.Friend });
            _world.AddComponent(enemy, new EntityInfo { ForceId = ForceId.Hostile });
            var helper = Soldier(100f, new Vector3(1.5f, 0f, 0f));

            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Stretcher));                     // nobody
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Stretcher, assistant: far));     // 5 m
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Stretcher, assistant: hurt));    // down
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Stretcher, assistant: enemy));   // their side
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Carried, assistant: helper));    // one-man
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Stretcher, assistant: helper));

            Assert.Equal(helper, _world.GetComponentRO<PassengerBuffer>(carrier).Assistant);
            Assert.Equal(CarryMode.Stretcher, _world.GetComponentRO<IsEmbarkedTag>(casualty).Mode);
            Assert.Equal(carrier, _world.GetComponentRO<IsAssistingTag>(helper).Carrier);
            Assert.Equal(ActorCapabilities.CanMove, Caps(carrier) & MoveAndFire);   // hands full, still walks
            Assert.Equal((ActorCapabilities)0, Caps(helper) & MoveAndFire);         // hands full, placed at the handle
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, Soldier(20f), Soldier(100f, new Vector3(1f, 0f, 0f)),
                mode: CarryMode.Stretcher, assistant: helper));                                                                                // already assisting

            var gunner = Soldier(100f, new Vector3(0f, 20f, 0f));
            var loader = Soldier(100f, new Vector3(1f, 20f, 0f));
            var mortar = Weapon(WeaponPortability.TwoMan);
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, mortar, gunner));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, mortar, gunner, assistant: loader));
            Assert.Equal(ActorCapabilities.CanMove, Caps(gunner) & MoveAndFire);   // ⭐ a team weapon fills his hands (a one-man one does not)
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, Weapon(WeaponPortability.OneMan), Soldier(100f, new Vector3(0f, 40f, 0f)),
                assistant: Soldier(100f, new Vector3(1f, 40f, 0f))));
        }

        /// <summary>
        /// ⭐ Initial state S5 (docs/UX/DESIGN_Initial_State.md §3 "Carried by … as", §4.1; ui NOTE_Ui_To_Backend_Carry_Mode_And_Damage ①) — the
        /// SAME embark, asked for a man already carried by that soldier with another way of carrying, re-carries him in his seat: carried ⇒
        /// dragged ⇒ stretcher (a fit second man takes the rear) ⇒ carried (the second man lets go and gets his hands back). A plain repeat
        /// (no way named) changes nothing; a stretcher with nobody, or a second man for a one-man carry, is refused and leaves him as he was;
        /// <see cref="Embarkation.CanEmbark"/> predicts each answer without writing. ✅ Red-proof: TryEmbark ignoring the re-carry (answering
        /// AlreadyAboard as before) ⇒ he stays Carried ⇒ red.
        /// </summary>
        [Fact]
        public void S5_AManAlreadyCarried_IsReCarried_InTheWayAsked_ByTheSameEmbark()
        {
            var carrier = Soldier(100f);
            var casualty = Soldier(20f);
            var helper = Soldier(100f, new Vector3(1.5f, 0f, 0f));
            CarryMode ModeNow() => _world.GetComponentRO<IsEmbarkedTag>(casualty).Mode;

            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Carried));
            Assert.Equal(EmbarkResult.AlreadyAboard, Embarkation.TryEmbark(_world, casualty, carrier));            // a plain repeat: nothing
            Assert.Equal(CarryMode.Carried, ModeNow());

            Assert.Equal(EmbarkResult.Applied, Embarkation.CanEmbark(_world, casualty, carrier, mode: CarryMode.Dragged));
            Assert.Equal(CarryMode.Carried, ModeNow());                                                             // a prediction writes nothing
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Dragged));
            Assert.Equal(CarryMode.Dragged, ModeNow());
            Assert.Equal(CarryMode.Dragged, _world.GetComponentRO<PassengerBuffer>(carrier).ModeOf(0));
            Assert.Equal(EmbarkResult.AlreadyAboard, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Dragged));

            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Stretcher));            // nobody at the rear
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Dragged, assistant: helper));   // one-man
            Assert.Equal(CarryMode.Dragged, ModeNow());

            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Stretcher, assistant: helper));
            Assert.Equal(CarryMode.Stretcher, ModeNow());
            Assert.Equal(helper, _world.GetComponentRO<PassengerBuffer>(carrier).Assistant);
            Assert.Equal(carrier, _world.GetComponentRO<IsAssistingTag>(helper).Carrier);
            Assert.Equal((ActorCapabilities)0, Caps(helper) & MoveAndFire);
            Assert.Equal(1, _world.GetComponentRO<PassengerBuffer>(carrier).Count);                                 // the same seat, not a second

            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Carried));
            Assert.Equal(CarryMode.Carried, ModeNow());
            Assert.True(_world.GetComponentRO<PassengerBuffer>(carrier).Assistant.IsNull);
            Assert.False(_world.HasComponent<IsAssistingTag>(helper));
            Assert.Equal(MoveAndFire, Caps(helper) & MoveAndFire);                                                 // his hands are back
            Assert.Equal(ActorCapabilities.CanMove, Caps(carrier) & MoveAndFire);                                   // still carrying: no fire
        }

        /// <summary>
        /// ⭐ Initial state S1 (docs/UX/DESIGN_Initial_State.md §2.2, R-4137) — a scenario load boards the SAVED seat with the SAVED mode and second
        /// man: a stretcher casualty comes back on the stretcher with his rear handle, not seated / carried. A stretcher whose second man is gone
        /// comes back carried; a seated mode on a person is carried. ✅ Red-proof: TryEmbarkAt ignoring the mode ⇒ Carried ⇒ red.
        /// </summary>
        [Fact]
        public void S1_ALoadBoardsTheSavedSeat_WithTheSavedModeAndSecondMan()
        {
            var carrier = Soldier(100f);
            var casualty = Soldier(20f);
            var helper = Soldier(100f, new Vector3(1f, 0f, 0f));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_world, casualty, carrier, 0, CarryMode.Stretcher, helper));
            Assert.Equal(CarryMode.Stretcher, _world.GetComponentRO<IsEmbarkedTag>(casualty).Mode);
            Assert.Equal(helper, _world.GetComponentRO<PassengerBuffer>(carrier).Assistant);
            Assert.Equal(carrier, _world.GetComponentRO<IsAssistingTag>(helper).Carrier);

            var alone = Soldier(100f, new Vector3(0f, 10f, 0f));
            var second = Soldier(20f, new Vector3(0f, 10f, 0f));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_world, second, alone, 0, CarryMode.Stretcher, Entity.Null));
            Assert.Equal(CarryMode.Carried, _world.GetComponentRO<IsEmbarkedTag>(second).Mode);   // ⛔ no stretcher with one man

            var dragger = Soldier(100f, new Vector3(0f, 20f, 0f));
            var third = Soldier(20f, new Vector3(0f, 20f, 0f));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_world, third, dragger, 0, CarryMode.Dragged, helper));
            Assert.Equal(CarryMode.Dragged, _world.GetComponentRO<IsEmbarkedTag>(third).Mode);
            Assert.True(_world.GetComponentRO<PassengerBuffer>(dragger).Assistant.IsNull);       // a one-man load takes no second man
        }

        /// <summary>
        /// ⭐ T3 — the second man is PLACED at the rear handle (2 m behind, facing the carrier's way) and the casualty between them, and he
        /// follows as the carrier turns; a list that names him (another node's) tags him; a list that stops naming him releases him.
        /// ✅ Red-proof: EmbarkedStateSystem without the assistant pass ⇒ he stays where he stood ⇒ red.
        /// </summary>
        [Fact]
        public void TA_TheSecondMan_WalksAtTheRearHandle_AsTheCarrierTurns()
        {
            var carrier = Soldier(100f, new Vector3(10f, 0f, 0f));
            var casualty = Soldier(20f, new Vector3(10f, 0f, 0f));
            var helper = Soldier(100f, new Vector3(11f, 0f, 0f));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Stretcher, assistant: helper));
            var sys = new EmbarkedStateSystem();

            sys.Execute(_world, 0.016f); new Fdp.Toolkit.Terrain.CarrySystem().Execute(_world, 0.016f);
            Assert.Equal<System.Numerics.Vector3>(new Vector3(8f, 0f, 0f), _world.GetComponentRO<SimTransform>(helper).Position);     // heading +X ⇒ 2 m behind
            Assert.Equal(9f, _world.GetComponentRO<SimTransform>(casualty).Position.X, 3);                   // between them

            _world.GetComponentRW<SimTransform>(carrier).Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f);   // facing +Y
            sys.Execute(_world, 0.016f); new Fdp.Toolkit.Terrain.CarrySystem().Execute(_world, 0.016f);
            var h = _world.GetComponentRO<SimTransform>(helper).Position;
            Assert.Equal(10f, h.X, 3);
            Assert.Equal(-2f, h.Y, 3);

            // another node's view: the list alone names him ⇒ tagged there; the list stops naming him ⇒ released
            _world.RemoveComponent<IsAssistingTag>(helper);
            sys.Execute(_world, 0.016f); new Fdp.Toolkit.Terrain.CarrySystem().Execute(_world, 0.016f);
            Assert.Equal(carrier, _world.GetComponentRO<IsAssistingTag>(helper).Carrier);
            _world.GetComponentRW<PassengerBuffer>(carrier).Assistant = Entity.Null;
            sys.Execute(_world, 0.016f); new Fdp.Toolkit.Terrain.CarrySystem().Execute(_world, 0.016f);
            Assert.False(_world.HasComponent<IsAssistingTag>(helper));
            Assert.Equal(MoveAndFire, Caps(helper) & MoveAndFire);
        }

        /// <summary>
        /// ⭐ T6 — EITHER man down puts the load down where it is (the casualty stays down, alive) and drops the link; the one still standing
        /// gets his fire back. ✅ Red-proof: CarryAndKill checking only the carrier ⇒ the stretcher goes on with a dead man at the rear ⇒ red.
        /// </summary>
        [Fact]
        public void TA_EitherManDown_PutsTheLoadDown_AndDropsTheLink()
        {
            foreach (bool frontFalls in new[] { false, true })
            {
                var carrier = Soldier(100f);
                var casualty = Soldier(20f);
                var helper = Soldier(100f, new Vector3(1f, 0f, 0f));
                Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, casualty, carrier, mode: CarryMode.Stretcher, assistant: helper));
                _world.GetComponentRW<Health>(frontFalls ? carrier : helper).Current = 0f;
                var sys = new EmbarkedStateSystem();
                sys.Execute(_world, 0.016f);
                sys.Execute(_world, 0.016f);

                Assert.Equal(1, sys.Dropped);
                Assert.False(_world.HasComponent<IsEmbarkedTag>(casualty));
                Assert.True(CombatLife.IsAlive(_world, casualty));
                Assert.True(_world.GetComponentRO<PassengerBuffer>(carrier).Assistant.IsNull);
                Assert.False(_world.HasComponent<IsAssistingTag>(helper));
                var standing = frontFalls ? helper : carrier;
                Assert.Equal(ActorCapabilities.CanShoot, Caps(standing) & ActorCapabilities.CanShoot);
            }
        }

        /// <summary>⭐ T3 — a stretcher slows the pair to 0.6 of the carrier's speed; a carried weapon by its OWN carry factor (a two-man one is
        /// the pair's), never the casualty's 0.5. ✅ Red-proof: CarryLoad without the stretcher case ⇒ 0.5 ⇒ red.</summary>
        [Fact]
        public void TA_AStretcher_Slows_ToSixTenths_AWeapon_ToItsOwnCarryFactor()
        {
            var carrier = Soldier(100f);
            Embarkation.TryEmbark(_world, Soldier(20f), carrier, mode: CarryMode.Stretcher, assistant: Soldier(100f, new Vector3(1f, 0f, 0f)));
            Assert.Equal(0.6f, CarryLoad.Factor(_world, carrier), 3);

            var gunner = Soldier(100f, new Vector3(0f, 20f, 0f));
            Embarkation.TryEmbark(_world, Weapon(WeaponPortability.TwoMan), gunner, assistant: Soldier(100f, new Vector3(1f, 20f, 0f)));
            Assert.Equal(new WeaponSystemDto().CarrySpeedFactor, CarryLoad.Factor(_world, gunner), 3);
        }
            // ── ⭐⭐ CE-3233 (civilians B-11, §7.13) — the HANDS, BACK and HIDDEN stations ───────────────────────────────────────────────────────

        /// <summary>A one-man weapon that fires while carried (a pick-up rifle or pistol), with its own WeaponState.</summary>
        private Entity Gun()
        {
            if (!_world.IsComponentTypeRegistered<WeaponState>()) _world.RegisterComponent<WeaponState>();
            var e = _world.CreateEntity();
            _world.AddComponent(e, new SimTransform { Rotation = Quaternion.Identity });
            _world.AddComponent(e, new WeaponState { Ammo = 15 });
            var t = new TkbTemplate("Gun", 4346L);
            t.AddDescriptor(new WeaponSystemDto { MountKinds = MountKinds.Ground | MountKinds.Carried, Portable = WeaponPortability.OneMan, FireWhileCarried = true });
            new WeaponSystemTkbTranslator().Inject(_world, e, t);
            return e;
        }

        private int SeatOf(Entity thing) => CarryStations.SeatOf(_world, thing, out _);

        /// <summary>A one-man DEVICE item (binoculars, a rangefinder): mountable on a kit station only.</summary>
        private Entity DeviceItem()
        {
            if (!_world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Mountable>()) _world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
            var e = _world.CreateEntity();
            _world.AddComponent(e, new SimTransform { Rotation = Quaternion.Identity });
            _world.AddComponent(e, new Fdp.Toolkit.Combat.Mountable { MountKinds = (byte)MountKinds.Device, Portable = (byte)WeaponPortability.OneMan, CarrySpeedFactor = 1f });
            return e;
        }

        /// <summary>
        /// ⭐ Simulated devices S1b-3 (DESIGN_Simulated_Devices §3.2, D-63) — a person has four KIT stations (seats 4–7) that take only a DEVICE: two
        /// devices go to kits 1 and 2, and a weapon picked up after them still goes to his HANDS — carrying devices never costs a weapon slot, and a
        /// weapon never takes a kit. 🔴 Mutation: a kit station accepting <c>Carried</c> ⇒ the gun lands in a kit or a device in the hands ⇒ red.
        /// </summary>
        [Fact]
        public void S1b3_DevicesGoToTheKitStations_AndAWeaponStillToTheHands()
        {
            var man = Soldier(100f);
            var binoculars = DeviceItem(); var rangefinder = DeviceItem(); var gun = Gun();
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, binoculars, man));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, rangefinder, man));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, gun, man));
            Assert.Equal((4, 5, 1), (SeatOf(binoculars), SeatOf(rangefinder), SeatOf(gun)));
        }

        /// <summary>
        /// ⭐ ST-1 / ST-3 — a person has HANDS (seat 1, unchanged), BACK (2) and HIDDEN (3); a weapon he picks up goes to his hands, a second
        /// to his back, and a third is refused — the hidden station is never filled unasked. ✅ Red-proof: FreeStation without the concealed
        /// skip ⇒ the third goes into hiding ⇒ red.
        /// </summary>
        [Fact]
        public void CE3233_APersonHasHandsBackAndHidden_PickedUpWeaponsFillHandsThenBack_NeverHiddenUnasked()
        {
            var man = Soldier(100f);
            Assert.Equal((1, 2, 3), (CarryStations.Hands(_world, man), CarryStations.Back(_world, man), CarryStations.Hidden(_world, man)));
            var first = Gun(); var second = Gun(); var third = Gun();
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, first, man));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, second, man));
            Assert.NotEqual(EmbarkResult.Applied, Embarkation.TryEmbark(_world, third, man));
            Assert.Equal((1, 2, -1), (SeatOf(first), SeatOf(second), SeatOf(third)));
            Assert.False(CarryStations.IsStowed(_world, first));
            Assert.True(CarryStations.IsStowed(_world, second));
            Assert.False(CarryStations.IsConcealed(_world, second));
        }

        /// <summary>
        /// ⭐ ST-4 / ST-5 / ST-6 — a pistol moved HANDS → HIDDEN: it can no longer fire (held "not deployed"), it arms him to nobody, and it is
        /// not exposed (not sensed or hit); moved to his BACK it is seen (armed) but still cannot fire; back in his HANDS it fires and arms him.
        /// A move into a taken seat, the casualty seat or a seat that is not his is refused; a replica re-tags from the moved slot.
        /// ✅ Red-proofs: the concealed skip dropped from <c>Armament.SeenControlled</c> ⇒ armed while hidden ⇒ red; the stowed gate dropped from
        /// <c>WeaponSystems.CanFire</c> ⇒ fires from his back ⇒ red.
        /// </summary>
        /// <summary>
        /// ⭐ <c>CE-3721</c> (DESIGN_Link_Traversal LT-4) — a man on a LADDER (or rolling over a trench's lip) has his hands on it: the weapon in his hands does not fire
        /// (<see cref="WeaponHold.HandsBusy"/>), and fires again once he is off. 🔴 Red-proof: the hands gate dropped from <c>WeaponSystems.CanFire</c> ⇒ fires from the ladder.
        /// </summary>
        [Fact]
        public void CE3721_AManOnALadder_CannotFire_HisHandsAreBusy()
        {
            if (!_world.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>()) _world.RegisterComponent<Fdp.Toolkit.Navigation.LinkTraversal>();
            var man = Soldier(100f);
            var pistol = Gun();
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, pistol, man));
            Assert.True(WeaponSystems.CanFire(_world, pistol));
            _world.AddComponent(man, new Fdp.Toolkit.Navigation.LinkTraversal { Kind = Fdp.Toolkit.Navigation.TraversalKind.Ladder, Duration = 8f });
            Assert.False(WeaponSystems.CanFire(_world, pistol, out var why));
            Assert.Equal(WeaponHold.HandsBusy, why);
            _world.RemoveComponent<Fdp.Toolkit.Navigation.LinkTraversal>(man);
            Assert.True(WeaponSystems.CanFire(_world, pistol));
        }

        /// <summary>⭐⭐ <c>CE-13393</c> — a weapon DRAWN to the hands is what he holds; hidden, on his back or put down he holds nothing; a rifle he comes with is not drawn; the same on a node
        /// that only sees the list move. 🔴 Red-proof: <c>Embarkation.Board</c> without <c>CarryStations.Restationed</c>.</summary>
        [Fact]
        public void CE13393_AWeaponDrawnToTheHands_IsHeld_AndAStowedOneIsNot()
        {
            var man = Soldier(100f);
            if (!_world.HasComponent<WeaponPosture>(man)) { if (!_world.IsComponentTypeRegistered<WeaponPosture>()) _world.RegisterComponent<WeaponPosture>(); _world.AddComponent(man, new WeaponPosture()); }
            var pistol = Gun();
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, pistol, man));
            Assert.Equal(HeldItemKind.None, HeldItems.Of(_world, man));      // he came with it: the posture's, as every soldier's rifle
            int hands = CarryStations.Hands(_world, man), hidden = CarryStations.Hidden(_world, man);
            Assert.True(CarryStations.Move(_world, man, pistol, hidden));
            Assert.Equal(HeldItemKind.None, HeldItems.Of(_world, man));
            Assert.True(CarryStations.Move(_world, man, pistol, hands));
            Assert.Equal(HeldItemKind.Weapon, HeldItems.Of(_world, man));    // ★ drawn
            Assert.True(CarryStations.Move(_world, man, pistol, CarryStations.Back(_world, man)));
            Assert.Equal(HeldItemKind.None, HeldItems.Of(_world, man));

            ref var list = ref _world.GetComponentRW<PassengerBuffer>(man);  // the brain's node: the list arrives, the tag follows it
            list.Passengers[CarryStations.Back(_world, man)] = Entity.Null; list.Passengers[hands] = pistol;
            new EmbarkedStateSystem().Execute(_world, 0.1f);
            Assert.Equal(HeldItemKind.Weapon, HeldItems.Of(_world, man));
            _world.GetComponentRW<PassengerBuffer>(man).Passengers[hands] = Entity.Null;   // put down
            new EmbarkedStateSystem().Execute(_world, 0.1f);
            Assert.Equal(HeldItemKind.None, HeldItems.Of(_world, man));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13395</c> (📄 §7.14c DP-5) — a man taken out of the fight lets go of the pistol in his hands: it lies by him, nobody's, and another man takes it up. One he has hidden stays on him.
        /// 🔴 Red-proof (compiling): the ManDownedEvent not read ⇒ he keeps it.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CE13395_AManWhoGoesDown_LetsGoOfThePistolInHisHands(bool hidden)
        {
            if (!_world.IsComponentTypeRegistered<WeaponPosture>()) _world.RegisterComponent<WeaponPosture>();
            _world.RegisterEvent<ManDownedEvent>(); _world.RegisterEvent<RestationEvent>();
            _world.RegisterEvent<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>(); _world.RegisterEvent<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>();
            if (!_world.IsComponentTypeRegistered<BehaviorState>()) _world.RegisterComponent<BehaviorState>();
            var man = Soldier(100f, new Vector3(3, 0, 0)); _world.AddComponent(man, new WeaponPosture());
            _world.AddComponent(man, default(BehaviorState)); _world.SetAuthority<BehaviorState>(man, true);   // his brain runs here
            var pistol = Gun();
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, pistol, man));
            Assert.True(CarryStations.Move(_world, man, pistol, CarryStations.Hidden(_world, man)));
            if (!hidden) Assert.True(CarryStations.Move(_world, man, pistol, CarryStations.Hands(_world, man)));

            _world.GetComponentRW<SimTransform>(pistol).Position = new Vector3(3, 0, 0);   // it moves with him (CarrySystem)

            _world.Bus.Publish(new ManDownedEvent { Victim = man });
            _world.Bus.SwapBuffers();
            new CarryStationSystem().Execute(_world, 0.1f);
            _world.Bus.SwapBuffers();
            new EmbarkationSystem().Execute(_world, 0.1f);
            Assert.Equal(hidden, _world.HasComponent<IsEmbarkedTag>(pistol));
            if (hidden) return;
            Assert.Equal(HeldItemKind.None, HeldItems.Of(_world, man));
            Assert.True(Vector3.Distance(_world.GetComponentRO<SimTransform>(pistol).Position, new Vector3(3, 0, 0)) < 2f);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, pistol, Soldier(100f)));
        }

        [Fact]
        public void CE3233_DrawStowConceal_TheSlotMoves_HiddenArmsNobody_StowedCannotFire_AndAReplicaFollows()
        {
            var man = Soldier(100f);
            var pistol = Gun();
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, pistol, man));
            Assert.True(WeaponSystems.CanFire(_world, pistol));
            Assert.True(Armament.ArmedByStatus(_world, man));

            Assert.True(CarryStations.Move(_world, man, pistol, CarryStations.Hidden(_world, man)));
            Assert.Equal(3, SeatOf(pistol));
            Assert.True(_world.GetComponentRO<PassengerBuffer>(man).Passengers[1].IsNull);
            Assert.False(WeaponSystems.CanFire(_world, pistol, out var why));
            Assert.Equal(WeaponHold.NotDeployed, why);
            Assert.False(Armament.ArmedByStatus(_world, man));
            Assert.Equal((byte)0, _world.GetComponentRO<IsEmbarkedTag>(pistol).Exposed);   // ⭐ PhysicalPresence.IsHidden: not sensed, not hit
            Assert.True(Armament.LethalInHand(_world, man));   // ⭐ the TRUTH form: he knows he is armed

            Assert.True(CarryStations.Move(_world, man, pistol, CarryStations.Back(_world, man)));
            Assert.True(Armament.ArmedByStatus(_world, man));   // slung: seen
            Assert.False(WeaponSystems.CanFire(_world, pistol));

            Assert.True(CarryStations.Move(_world, man, pistol, CarryStations.Hands(_world, man)));
            Assert.True(WeaponSystems.CanFire(_world, pistol));

            var other = Gun();
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, other, man));   // to his back
            Assert.False(CarryStations.Move(_world, man, other, 1));   // his hands are taken
            Assert.False(CarryStations.Move(_world, man, other, 0));   // the casualty seat is no station
            Assert.False(CarryStations.Move(_world, Soldier(100f), other, 1));   // not his

            // a replica: the list arrives with the slot moved, the tag still old — the state system re-tags it
            ref var buffer = ref _world.GetComponentRW<PassengerBuffer>(man);
            buffer.Passengers[3] = pistol; buffer.Passengers[1] = Entity.Null;
            new EmbarkedStateSystem().Execute(_world, 0.1f);
            Assert.Equal(3, SeatOf(pistol));
            Assert.True(CarryStations.IsConcealed(_world, pistol));
            Assert.Equal((byte)0, _world.GetComponentRO<IsEmbarkedTag>(pistol).Exposed);
        }
    }
}
