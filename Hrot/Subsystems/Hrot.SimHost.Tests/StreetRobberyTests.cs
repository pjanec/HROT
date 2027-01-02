using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Navigation;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐⭐ <c>CE-13381</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §12) — the robber's play, step by step, and the bag. (Drawing and hiding the pistol: <c>s6-street-robbery</c>.)</summary>
    public sealed class StreetRobberyTests
    {
        private readonly EntityRepository _w = new();
        private readonly Entity _robber, _her;
        private StreetRobberyBehavior.StreetRobberyParams _p;
        private StreetRobberyBehavior.StreetRobberyState _s;
        private double _t = 100.0;
        private static readonly Vector3 Hide = new(60f, 60f, 0f);

        public StreetRobberyTests()
        {
            HrotSharedComponentRegistry.RegisterAll(_w);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(_w);
            _robber = Man(new Vector3(20f, 0f, 0f));
            _her = Man(Vector3.Zero);
            HeldItems.Set(_w, _her, HeldItemKind.Bag);
            _p = new StreetRobberyBehavior.StreetRobberyParams { Victim = _her, Escape = Hide };
            _s = new StreetRobberyBehavior.StreetRobberyState { Drawn = 1 };   // the pistol is in his hand
            Clock(0);
        }

        private void Clock(double by) { _t += by; _w.SetSimulationTime((float)_t); _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = _t, DeltaTime = 0.1f, TimeScale = 1f }); }

        private Entity Man(Vector3 at)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new Health { Current = 100, Max = 100 });
            _w.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            _w.AddComponent(e, new LocomotionChannel());
            _w.AddComponent(e, new WeaponChannel());
            _w.AddComponent(e, new WeaponPosture());
            return e;
        }

        private NodeStatus Tick(double dt = 0.1) { Clock(dt); return StreetRobberyBehavior.Tick(ref _p, ref _s, _robber, _w); }
        private StreetRobberyBehavior.Phase Phase => (StreetRobberyBehavior.Phase)_s.Phase;
        private void Stand(Vector3 at) => _w.GetComponentRW<SimTransform>(_robber).Position = at;
        private unsafe Vector3 Goal() { var c = _w.GetComponentRO<LocomotionChannel>(_robber); return ((MoveToParams*)c.Params)->Destination; }
        private bool HoldsItOnHer() => _w.GetComponentRO<WeaponChannel>(_robber).ActiveAction == CombatConstants.ActionIdAimAndFire;

        /// <summary>He walks up, holds the weapon on her until her hands are up, takes the bag, puts the weapon away, runs and hides.
        /// 🔴 Red-proofs (compiling): her hands not waited for ⇒ he takes it off a woman who never gave it up · the weapon not taken off her ⇒ he runs with it aimed.</summary>
        [Fact]
        public void CE13381_HeTakesTheBag_OnceHerHandsAreUp_AndRuns()
        {
            Assert.Equal(NodeStatus.Running, Tick());
            Assert.True(Vector3.Distance(Goal(), Vector3.Zero) < 0.1f);
            Stand(new Vector3(1.9f, 0f, 0f));
            Tick();
            Assert.Equal(StreetRobberyBehavior.Phase.Threaten, Phase);
            Assert.True(HostileActs.Committed(_w, _robber));
            Tick(StreetRobberyBehavior.TalkSeconds + 1.0);
            Assert.True(HoldsItOnHer());
            Assert.Equal(StreetRobberyBehavior.Phase.Threaten, Phase);                         // her hands are not up
            Assert.Equal(HeldItemKind.Bag, HeldItems.Of(_w, _her));
            Gestures.Set(_w, _her, GestureKind.HandsUp);
            Tick();
            Assert.Equal(StreetRobberyBehavior.Phase.Take, Phase);
            Stand(new Vector3(1f, 0f, 0f));
            Tick(); Tick(); Tick(StreetRobberyBehavior.TakeSeconds);
            Assert.Equal((HeldItemKind.Bag, HeldItemKind.None), (HeldItems.Of(_w, _robber), HeldItems.Of(_w, _her)));
            Tick();
            Assert.Equal(StreetRobberyBehavior.Phase.Flee, Phase);
            Assert.False(HoldsItOnHer());
            Tick();
            Assert.True(Vector3.Distance(Goal(), Hide) < 0.1f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13478</c> — at his escape he asks the cover EQS for a place the street he fled cannot see (<c>FindCoverFromTarget</c>, aimed at where he ran from), runs on
        /// to it and hides there; with no answer he hides where he stands, as before. 📐 lc-showcase-street-robbery (the user, live): he crouched on an open lawn.
        /// 🔴 Red-proof: the cover ask removed ⇒ he hides at the escape point, never at the cover.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13478_AtHisEscape_HeHidesWhereTheStreetCannotSeeHim(bool answered)
        {
            var cover = new Vector3(70f, 66f, 0f);
            _s.Phase = (byte)StreetRobberyBehavior.Phase.Flee; _s.RanFrom = Vector3.Zero;
            Stand(Hide);
            _s.Walking = 1; _s.WalkTo = Hide;                                                // he is at the escape point, his run done
            _w.GetComponentRW<LocomotionChannel>(_robber).Status = NodeStatus.Success;
            Tick(); Tick();
            Assert.Equal(StreetRobberyBehavior.Phase.Flee, Phase);                          // asking, not hiding yet
            if (answered && _s.Cover.IsValid && _w.IsAlive(_s.Cover.ChildId))
            {
                var buffer = new Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer { Count = 1, LastUpdateTick = 7 };
                buffer.GetSpanRW()[0] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = cover.X, PositionY = cover.Y, PositionZ = cover.Z };
                if (_w.HasComponent<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(_s.Cover.ChildId)) _w.SetComponent(_s.Cover.ChildId, buffer); else _w.AddComponent(_s.Cover.ChildId, buffer);
                Tick(); Tick();
                Assert.True(Vector3.Distance(Goal(), cover) < 0.1f, $"⭐ on to the cover: {Goal()}");
                Stand(cover);
                _w.GetComponentRW<LocomotionChannel>(_robber).Status = NodeStatus.Success;   // the last run done
                Tick(); Tick();
                Assert.Equal(StreetRobberyBehavior.Phase.Hide, Phase);
                return;
            }
            Assert.False(answered, "the ask made its sensor");
            Tick(StreetRobberyBehavior.CoverAskSeconds + 0.5); Tick(); Tick();
            Assert.Equal(StreetRobberyBehavior.Phase.Hide, Phase);                          // no answer: he hides where he is
        }

        /// <summary>She does not give it up, or she gets away: he does not fire and does not stand there, he runs without it. 🔴 Red-proof: his patience gone ⇒ he threatens her for ever.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13381_WithoutHerHandsUp_HeRunsWithoutTheBag(bool sheRuns)
        {
            Stand(new Vector3(1.9f, 0f, 0f));
            Tick();
            if (sheRuns) _w.GetComponentRW<SimTransform>(_her).Position = new Vector3(-30f, 0f, 0f);
            Tick(sheRuns ? 0.1 : StreetRobberyBehavior.PatienceSeconds + 1.0);
            Assert.Equal(StreetRobberyBehavior.Phase.Flee, Phase);
            Assert.Equal(HeldItemKind.Bag, HeldItems.Of(_w, _her));
        }

        /// <summary>The bag: only from a person who has one, in reach, whose hands are up or who is down. 🔴 Red-proof: compliance not asked ⇒ taken from anybody's hand.</summary>
        [Fact]
        public void CE13381_ABagIsTaken_OnlyFromSomebodyWhoGivesItUp_AndInReach()
        {
            Stand(new Vector3(1f, 0f, 0f));
            Assert.False(Bags.Take(_w, _robber, _her));
            Gestures.Set(_w, _her, GestureKind.HandsUp);
            Stand(new Vector3(5f, 0f, 0f));
            Assert.False(Bags.Take(_w, _robber, _her));
            Stand(new Vector3(1f, 0f, 0f));
            Assert.True(Bags.Take(_w, _robber, _her));
            Assert.False(Bags.Take(_w, _robber, _her));   // she has none now
            Assert.Equal(HeldItemKind.Bag, HeldItems.Of(_w, _robber));
        }
    }
}
