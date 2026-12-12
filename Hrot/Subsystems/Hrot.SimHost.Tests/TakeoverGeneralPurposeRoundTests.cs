using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Executors;
using Fdp.Toolkit.Combat.Translators;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.AI.Behaviors.Brains;
using Hrot.CGF.Configuration;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ CE-11097 (docs/DESIGN_Entity_Control.md §8e D-8; user, <c>2026-12-11</c>: "yes, build B, this is what players would expect") — when a PERSON takes over a weapon, its loaded round becomes the
    /// loadout's general-purpose (high-explosive blast) round: ORDERED by the operator's brain once per takeover (<c>PossessedBy.Epoch</c> — the one stamp <c>PossessionSystem.Possess</c> makes for HROT's own
    /// station and the gateway's seats alike), LOADED by his weapon task with no reload delay. The world is the production registries with the real catalogue; the M1 Abrams (type 100) carries
    /// APFSDS 20 / HEAT-MP 10 / HE-FRAG 12 on its main gun; the brain and the weapon task are called by hand, as <c>RifleDeviceTests</c> does.
    /// </summary>
    public sealed class TakeoverGeneralPurposeRoundTests
    {
        private const float Dt = 1f / 60f;

        private sealed class Rig : IDisposable
        {
            public readonly EntityRepository W = new();
            public readonly Entity Tank;
            public OperatorControlBehavior.ManualControlState Brain;
            private readonly AimAndFireExecutor _task = new();
            private uint _seq;
            private byte _ammo, _pick, _pickSlot, _pickIndex;

            public Rig(long type = TkbEntityTypes.Tank_M1Abrams)
            {
                SimHostComponentRegistry.RegisterAll(W);
                CognitiveComponentRegistry.RegisterAll(W);
                var tkb = HrotEnvironment.CreateTkb();
                W.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
                BrainPhase.Prepare(W);
                W.SetSingleton(new GlobalTime { TotalTime = 1.0, DeltaTime = Dt, FrameNumber = 1 });
                Tank = W.CreateEntity();
                W.AddComponent(Tank, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                W.AddComponent(Tank, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)type });
                new CombatTkbTranslator().Inject(W, Tank, tkb.GetByType(type)!);
                W.AddComponent(Tank, new WeaponChannel());
            }

            public AmmoLoadout Load => W.GetComponentRO<AmmoLoadout>(Tank);
            public int LoadedKind => Load.Loaded;
            public OperatorWeaponOrders Orders => W.GetComponentRO<OperatorWeaponOrders>(Tank);

            /// <summary>A station possesses the tank (as <c>PossessionSystem.Possess</c> stamps it): a new possession starts at epoch 1, a take-over by another station bumps it.</summary>
            public void Possess(int station)
            {
                uint epoch = W.HasComponent<PossessedBy>(Tank) ? W.GetComponentRO<PossessedBy>(Tank).Epoch + 1 : 1;
                var held = new PossessedBy { StationNodeId = (StationId)station, Mode = PossessionMode.Fps, Epoch = epoch };
                if (W.HasComponent<PossessedBy>(Tank)) W.SetComponent(Tank, held); else W.AddComponent(Tank, held);
            }

            /// <summary>The possession ends: the component goes (and a later possession starts at epoch 1 again) and the operator behaviour is cleared (its state starts fresh next time).</summary>
            public void Release() { W.RemoveComponent<PossessedBy>(Tank); Brain = default; _ammo = 0; _pick = 0; _seq = 0; }   // the next station counts its frames and presses from 0

            /// <summary>One frame of the operator: his brain (a frame with the given F counter), then his weapon task.</summary>
            public void Frame(bool f = false, int pickIndex = -1, byte pickSlot = 0, byte mount = 0)
            {
                if (f) _ammo++;   // a station's F counter only ever counts up
                if (pickIndex >= 0) { _pick++; _pickIndex = (byte)pickIndex; _pickSlot = pickSlot; }   // ⭐ CE-11100 — a round pick: a press counter, the slot and the index
                OperatorControlBehavior.OperateWeaponWith(W, Tank, ref Brain, _seq++, new OperatorInput { Mount = mount, Seq = _seq, AmmoSeq = _ammo, RoundPickSeq = _pick, RoundPickSlot = _pickSlot, RoundPickIndex = _pickIndex });
                _task.Execute(Tank, ref W.GetComponentRW<WeaponChannel>(Tank), W, Dt);
            }

            /// <summary>His weapon task alone (the weapon phase), after a brain call made by hand.</summary>
            public void Task() => _task.Execute(Tank, ref W.GetComponentRW<WeaponChannel>(Tank), W, Dt);

            public void Dispose() => W.Dispose();
        }

        private static long Loaded(Rig r) => AmmoChoice.LoadedAmmo(r.W, r.Tank);

        /// <summary>
        /// ⭐ CE-11097 — the takeover of the M1's gun loads HE-FRAG at once (no reload), then the player's own F presses cycle from it: the next type with rounds (a different round costs one reload, as ever);
        /// no more orders are raised while he holds the gun, and an AI-run tank (never possessed) stays on APFSDS. 🔴 Mutations: the brain never ordering the takeover ⇒ APFSDS stays; the weapon task not
        /// applying it ⇒ APFSDS stays; <c>LoadGeneralPurpose</c> setting a reload ⇒ <c>SwitchRemaining</c> > 0.
        /// </summary>
        [Fact]
        public void ATakeover_LoadsTheGeneralPurposeRound_WithNoReload_AndTheFKeyCyclesFromIt()
        {
            using var r = new Rig();
            Assert.Equal(3, r.Load.Count);
            Assert.Equal(Hrot.Core.Tkb.MunitionTkbCatalog.Tkb120mmApfsds, Loaded(r));        // the catalogue's order: the dart first
            r.Frame(); r.Frame();                                                              // nobody possesses it: the brain is not running as an operator… (called by hand: no PossessedBy ⇒ no takeover)
            Assert.Equal(Hrot.Core.Tkb.MunitionTkbCatalog.Tkb120mmApfsds, Loaded(r));        // no takeover ⇒ no change
            Assert.False(r.W.HasComponent<OperatorWeaponOrders>(r.Tank) && r.Orders.Takeovers != 0);

            r.Possess(station: 5);
            r.Frame();
            Assert.Equal(Hrot.Core.Tkb.MunitionTkbCatalog.TkbTankHeFrag, Loaded(r));         // the blast round
            Assert.Equal(0f, r.Load.SwitchRemaining);                                         // no reload delay: a takeover is not a combat switch
            Assert.Equal(Entity.Null, r.Load.ChosenFor);                                      // an AI that takes the gun back chooses afresh
            Assert.Equal((1u, 1u), (r.Orders.Takeovers, r.Orders.AppliedTakeovers));
            for (int i = 0; i < 30; i++) r.Frame();                                           // once per takeover, not every frame
            Assert.Equal((1u, 1u), (r.Orders.Takeovers, r.Orders.AppliedTakeovers));
            Assert.Equal(Hrot.Core.Tkb.MunitionTkbCatalog.TkbTankHeFrag, Loaded(r));

            r.Frame(f: true);                                                              // F: the next round from HE-FRAG (wraps to the dart), costing one reload
            Assert.Equal(Hrot.Core.Tkb.MunitionTkbCatalog.Tkb120mmApfsds, Loaded(r));
            Assert.True(r.Load.SwitchRemaining > 0f, "an F switch is a combat switch: one reload");
        }

        /// <summary>
        /// ⭐ CE-11097 — a takeover by ANOTHER station while the first still holds the unit (<c>PossessedBy.Epoch</c> + 1, the behaviour kept running) is a takeover too: the gun is general-purpose again; the same
        /// station's frames never repeat it; and a new possession after a release (the epoch starts at 1 again, a fresh brain state) is one. 🔴 Mutation: the brain keyed on "first call" instead of the epoch ⇒ the
        /// station swap and the second possession leave the dart.
        /// </summary>
        [Fact]
        public void EachTakeover_LoadsItOnce_ASecondStation_AndANewPossessionAfterARelease_Included()
        {
            using var r = new Rig();
            r.Possess(5); r.Frame();
            r.Frame(f: true);                                                              // the first gunner switches to the dart himself
            Assert.Equal(Hrot.Core.Tkb.MunitionTkbCatalog.Tkb120mmApfsds, Loaded(r));
            r.Frame(); r.Frame();
            Assert.Equal(Hrot.Core.Tkb.MunitionTkbCatalog.Tkb120mmApfsds, Loaded(r));        // (his F counter did not move: no further switch, and no second takeover)
            r.Possess(6);                                                                     // another station takes the tank over
            r.Frame();
            Assert.Equal(Hrot.Core.Tkb.MunitionTkbCatalog.TkbTankHeFrag, Loaded(r));
            Assert.Equal((2u, 2u), (r.Orders.Takeovers, r.Orders.AppliedTakeovers));

            r.Frame(f: true);                                                              // he too goes to the dart …
            Assert.Equal(Hrot.Core.Tkb.MunitionTkbCatalog.Tkb120mmApfsds, Loaded(r));
            r.Release();                                                                      // … and leaves; the AI's own choice resumes (nothing of the takeover lingers on the gun)
            r.Frame();
            Assert.Equal(Hrot.Core.Tkb.MunitionTkbCatalog.Tkb120mmApfsds, Loaded(r));
            r.Possess(5); r.Frame();                                                          // a new possession: epoch 1 again, a fresh brain state
            Assert.Equal(Hrot.Core.Tkb.MunitionTkbCatalog.TkbTankHeFrag, Loaded(r));
            Assert.Equal((3u, 3u), (r.Orders.Takeovers, r.Orders.AppliedTakeovers));
        }

        /// <summary>
        /// ⭐⭐ CE-11100 (DD-040 D-4) — a round PICK by index: a press counter + slot + index in the operator's frame is ORDERED by the brain on himself and applied by his weapon task to the weapon it fires: the named
        /// loadout entry loads after ONE reload (the HE-FRAG takeover first, then a pick of the dart: <c>SwitchRemaining</c> &gt; 0); an unknown index, a spent round and the round already loaded are ignored; two picks
        /// in one tick ⇒ the newest wins; a pick for ANOTHER weapon (slot 1 while firing the main gun) is dropped, never carried to a weapon he selects later; one press is applied once (a held counter changes nothing).
        /// 🔴 Mutations: the brain never ordering the pick ⇒ no load; the weapon task not applying it ⇒ no load; <c>Pick</c> ignoring a spent round ⇒ the spent row.
        /// </summary>
        [Fact]
        public void ARoundPick_LoadsTheNamedRoundAfterOneReload_IgnoresSpentUnknownAndLoaded_AndTheNewestWins()
        {
            const long Apfsds = Hrot.Core.Tkb.MunitionTkbCatalog.Tkb120mmApfsds, Heat = Hrot.Core.Tkb.MunitionTkbCatalog.TkbTankHeatMp, He = Hrot.Core.Tkb.MunitionTkbCatalog.TkbTankHeFrag;
            using var r = new Rig();
            r.Possess(5); r.Frame();                                                           // the takeover: HE-FRAG (index 2), no reload
            Assert.Equal(He, Loaded(r));
            r.Frame(pickIndex: 1);                                                            // pick HEAT-MP (index 1)
            Assert.Equal(Heat, Loaded(r));
            Assert.True(r.Load.SwitchRemaining > 0f, "a pick costs one reload, as a switch");
            Assert.Equal(1u, r.Orders.AppliedPickSeq);
            r.W.GetComponentRW<AmmoLoadout>(r.Tank).SwitchRemaining = 0f;                     // the dispatcher drains it; here by hand
            for (int i = 0; i < 20; i++) r.Frame();                                           // a held counter is one press: nothing more
            Assert.Equal(Heat, Loaded(r));
            Assert.Equal(1u, r.Orders.PickSeq);

            r.Frame(pickIndex: 1);                                                            // the round already loaded: ignored (no new reload)
            Assert.Equal((Heat, 0f), (Loaded(r), r.Load.SwitchRemaining));
            r.Frame(pickIndex: 3); r.Frame(pickIndex: 200);                                   // out of range / unknown: ignored
            Assert.Equal((Heat, 0f), (Loaded(r), r.Load.SwitchRemaining));
            r.W.GetComponentRW<AmmoLoadout>(r.Tank).SetRounds(0, 0);                          // the dart is spent
            r.Frame(pickIndex: 0);
            Assert.Equal((Heat, 0f), (Loaded(r), r.Load.SwitchRemaining));
            r.W.GetComponentRW<AmmoLoadout>(r.Tank).SetRounds(0, 5);

            r.Frame(pickIndex: 0, pickSlot: 1);                                               // a pick for ANOTHER weapon is dropped …
            Assert.Equal(Heat, Loaded(r));
            r.Frame();
            Assert.Equal(Heat, Loaded(r));                                                    // … and not carried to the main gun later

            r.Frame(pickIndex: 0);                                                            // two picks in one tick: only the newest order stands
            r.Frame(pickIndex: 2);
            Assert.Equal(He, Loaded(r));
        }

        /// <summary>
        /// ⭐ CE-11100 — two picks that reach the brain in one tick (the brain keeps the newest frame): the order is the newest pick; and a station that sends no pick (an older client, counter 0) changes nothing.
        /// </summary>
        [Fact]
        public void TwoPicksInOneTick_TheNewestWins_AndAFrameWithNoPickChangesNothing()
        {
            const long Apfsds = Hrot.Core.Tkb.MunitionTkbCatalog.Tkb120mmApfsds, Heat = Hrot.Core.Tkb.MunitionTkbCatalog.TkbTankHeatMp;
            using var r = new Rig();
            r.Possess(5); r.Frame();
            for (int i = 0; i < 5; i++) r.Frame();
            Assert.Equal(0u, r.Orders.PickSeq);                                                // no pick sent: no order
            // the brain sees the counter jump by two (two presses coalesced): ONE order, the newest index
            OperatorControlBehavior.OperateWeaponWith(r.W, r.Tank, ref r.Brain, 0u, new OperatorInput { Mount = 0, Seq = 99, RoundPickSeq = 2, RoundPickSlot = 0, RoundPickIndex = 1 });
            Assert.Equal((1u, 1u), (r.Orders.PickSeq, r.Orders.PickIndex));
            r.Task();
            Assert.Equal(Hrot.Core.Tkb.MunitionTkbCatalog.TkbTankHeatMp, Loaded(r));
        }

        /// <summary>
        /// ⭐ CE-11097 — a weapon with NO high-explosive round keeps its loaded round (a gun with a dart and a shaped charge only), and a weapon with no loadout at all (a carbine) takes the takeover with nothing
        /// to load and no error; the order is still counted as applied, so it is never retried every frame. 🔴 Mutation: picking the shaped charge as "general-purpose" ⇒ the HEAT row.
        /// </summary>
        [Fact]
        public void AWeaponWithNoHighExplosive_KeepsItsLoadedRound_AndOneWithNoLoadoutIsNotAnError()
        {
            using var r = new Rig();
            r.W.SetComponent(r.Tank, AmmoLoadout.From(new System.Collections.Generic.List<AmmoLoadDto>
            {
                new() { AmmoGuid = (ulong)Hrot.Core.Tkb.MunitionTkbCatalog.Tkb120mmApfsds, Rounds = 20 },
                new() { AmmoGuid = (ulong)Hrot.Core.Tkb.MunitionTkbCatalog.TkbTankHeatMp, Rounds = 10 },
            }));
            r.Possess(5); r.Frame();
            Assert.Equal(Hrot.Core.Tkb.MunitionTkbCatalog.Tkb120mmApfsds, Loaded(r));         // no blast round in the loadout: the loaded round stays
            Assert.Equal((1u, 1u), (r.Orders.Takeovers, r.Orders.AppliedTakeovers));

            using var carbine = new Rig();
            carbine.W.RemoveComponent<AmmoLoadout>(carbine.Tank);                             // a weapon with no loadout (one round type)
            carbine.Possess(5); carbine.Frame(); carbine.Frame();
            Assert.False(carbine.W.HasComponent<AmmoLoadout>(carbine.Tank));
            Assert.Equal((1u, 1u), (carbine.Orders.Takeovers, carbine.Orders.AppliedTakeovers));
        }
    }
}
