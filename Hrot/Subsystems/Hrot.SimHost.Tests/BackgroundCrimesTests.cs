using System;
using System.Linq;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Replication.Components;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐⭐ <c>CE-13396</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §17) — who starts the small crimes of a place, whom he picks, and what a witness can say of a man.</summary>
    public sealed class BackgroundCrimesTests
    {
        private readonly EntityRepository _w = new();
        private readonly Entity _marker;
        private double _t = 100.0;
        private int _net = 5000;
        private BackgroundCrimesBehavior.CrimesParams _p = new() { RadiusM = 100f, PerHour = 3600f, NightFactor = 1f, Muggings = 1, CarThefts = 1, Seed = 7 };
        private BackgroundCrimesBehavior.CrimesState _s;

        public BackgroundCrimesTests()
        {
            HrotSharedComponentRegistry.RegisterAll(_w);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(_w);
            var tkb = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Core.Tkb.CivilianTkbCatalog.RegisterAll(tkb);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
            _marker = _w.CreateEntity();
            _w.AddComponent(_marker, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
        }

        private Entity Person(long type, Vector3 at, CivilianMode mode = CivilianMode.Routine, bool bag = false)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new Health { Current = 100, Max = 100 });
            _w.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            _w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)type });
            _w.AddComponent(e, new NetworkIdentity { Value = _net++ });
            _w.AddComponent(e, new CivilianState { Mode = mode });
            _w.AddComponent(e, new WeaponPosture { HeldItem = bag ? HeldItemKind.Bag : HeldItemKind.None });
            return e;
        }

        /// <summary>Runs the marker for <paramref name="seconds"/>; what it ordered, in order.</summary>
        private (Entity Who, string What)[] Run(double seconds)
        {
            var got = new System.Collections.Generic.List<(Entity, string)>();
            for (double t = 0; t < seconds; t += 0.5)
            {
                _t += 0.5;
                _w.SetSimulationTime((float)_t);
                _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = _t, DeltaTime = 0.5f, TimeScale = 1f });
                BackgroundCrimesBehavior.Tick(ref _p, ref _s, _marker, _w);
                _w.Bus.SwapBuffers();
                foreach (var o in _w.Bus.ReadManaged<AssignTacticalIntentEvent>()) got.Add((o.Entity, o.IntentId));
            }
            return got.ToArray();
        }

        /// <summary>A robber near a woman with a bag robs her: only a robber, only somebody with a bag and near him, only people about their day, and no more crimes than asked. 🔴 Red-proofs (compiling): the bag not
        /// asked ⇒ he goes for anybody · the mode not asked ⇒ people in a panic are robbed · AtMost not asked ⇒ a second one.</summary>
        [Theory]
        [InlineData("all is there", true)]
        [InlineData("no robber", false)]
        [InlineData("no bag", false)]
        [InlineData("she is afraid", false)]
        [InlineData("she is far from him", false)]
        [InlineData("he is outside the place", false)]
        public void CE13396_AMugging_NeedsARobber_AndSomebodyWithABagNearHim(string which, bool crime)
        {
            _p.CarThefts = 0; _p.AtMost = 1;
            var at = which == "he is outside the place" ? new Vector3(300f, 0f, 0f) : Vector3.Zero;
            var robber = Person(which == "no robber" ? TkbEntityTypes.Civilian_AdultMale : TkbEntityTypes.Civilian_Robber, at);
            Person(TkbEntityTypes.Civilian_AdultFemale, at + new Vector3(which == "she is far from him" ? 90f : 20f, 0f, 0f), which == "she is afraid" ? CivilianMode.Panic : CivilianMode.Routine, bag: which != "no bag");
            var got = Run(120.0);
            if (!crime) { Assert.Empty(got); return; }
            Assert.Equal(new[] { (robber, BehaviorNames.StreetRobbery) }, got);
            Assert.Equal(1, _s.Done);
        }

        /// <summary>A parked civilian car is taken by a man near it; ⛔ not one with somebody in it, and by nobody when no man is near. 🔴 Red-proof (compiles): the empty car not asked.</summary>
        [Theory]
        [InlineData(false, 20f, true)]
        [InlineData(true, 20f, false)]
        [InlineData(false, 90f, false)]
        public void CE13396_AParkedCar_IsTakenByAManNearIt(bool occupied, float away, bool crime)
        {
            _p.Muggings = 0; _p.AtMost = 1;
            var tkb = _w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>()!;
            var t = new Fdp.Interfaces.TkbTemplate("test car", 990_002);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.LocomotionDto { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled });
            tkb.Register(t);
            var car = _w.CreateEntity();
            _w.AddComponent(car, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _w.AddComponent(car, new EntityInfo { ForceId = ForceId.Neutral });
            _w.AddComponent(car, new TkbIdentity { TkbType = (TkbTypeId)990_002L });
            _w.AddComponent(car, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled });
            _w.AddComponent(car, new PassengerBuffer { Count = occupied ? 1 : 0 });
            var man = Person(TkbEntityTypes.Civilian_AdultMale, new Vector3(away, 0f, 0f));
            Person(TkbEntityTypes.Civilian_AdultFemale, new Vector3(5f, 0f, 0f));
            var got = Run(120.0);
            Assert.Equal(crime ? new[] { (man, BehaviorNames.StealCar) } : Array.Empty<(Entity, string)>(), got);
        }

        /// <summary>The gaps come from the seed: the same again for the same place, others for another, and on average as many as asked. 🔴 Red-proof (compiles): the count left out of the draw ⇒ every gap the same.</summary>
        [Fact]
        public void CE13396_TheGaps_RepeatForASeed_AndKeepTheRate()
        {
            var p = _p; p.PerHour = 4f;
            var gaps = Enumerable.Range(0, 400).Select(n => BackgroundCrimesBehavior.Gap(in p, n, _w)).ToArray();
            Assert.Equal(gaps, Enumerable.Range(0, 400).Select(n => BackgroundCrimesBehavior.Gap(in p, n, _w)).ToArray());
            Assert.InRange(gaps.Average(), 900.0 * 0.85, 900.0 * 1.15);
            Assert.True(gaps.Take(20).Distinct().Count() > 15);
            p.Seed = 8;
            Assert.NotEqual(gaps[0], BackgroundCrimesBehavior.Gap(in p, 0, _w));
        }

        /// <summary>What anybody would call the colour. 🔴 Red-proof (compiles): the dark limit gone ⇒ a black jacket is blue.</summary>
        [Theory]
        [InlineData(28, 28, 40, SuspectLook.PlainColour.Black)]
        [InlineData(120, 122, 126, SuspectLook.PlainColour.Grey)]
        [InlineData(238, 238, 236, SuspectLook.PlainColour.White)]
        [InlineData(150, 30, 30, SuspectLook.PlainColour.Red)]
        [InlineData(122, 92, 56, SuspectLook.PlainColour.Brown)]
        [InlineData(210, 190, 60, SuspectLook.PlainColour.Yellow)]
        [InlineData(60, 120, 60, SuspectLook.PlainColour.Green)]
        [InlineData(40, 70, 150, SuspectLook.PlainColour.Blue)]
        public void CE13396_AColourInPlainWords(byte r, byte g, byte b, SuspectLook.PlainColour word) => Assert.Equal(word, SuspectLook.PlainOf(r, g, b));

        /// <summary>People in the street look different enough to be told apart, a man from a woman always; the words say so.</summary>
        [Fact]
        public void CE13396_PeopleLookDifferent_AndAManIsNoWoman()
        {
            var men = Enumerable.Range(0, 24).Select(i => SuspectLook.Of(_w, Person(TkbEntityTypes.Civilian_AdultMale, new Vector3(i, 0f, 0f)))).ToArray();
            var women = Enumerable.Range(0, 24).Select(i => SuspectLook.Of(_w, Person(TkbEntityTypes.Civilian_AdultFemale, new Vector3(i, 9f, 0f)))).ToArray();
            Assert.True(men.Distinct().Count() >= 6, $"{men.Distinct().Count()} looks for 24 men");
            Assert.Empty(men.Intersect(women));
            Assert.StartsWith("a man, ", SuspectLook.Words(men[0]));
            Assert.StartsWith("a woman, ", SuspectLook.Words(women[0]));
            Assert.Equal(0u, SuspectLook.Of(_w, _marker));
        }

        /// <summary>No way where he meant to run: the other directions, as far, each once. 🔴 Red-proof (compiles): the turn not alternating ⇒ two ways the same.</summary>
        [Fact]
        public void CE13396_TheWaysOut_GoRoundHim()
        {
            var from = new Vector3(10f, 10f, 0f);
            var ways = Enumerable.Range(0, 8).Select(k => StreetRobberyBehavior.EscapeOf(from, from + new Vector3(70f, 0f, 0f), k)).ToArray();
            Assert.All(ways, w => Assert.Equal(70f, Vector3.Distance(w, from), 1));
            for (int i = 0; i < 8; i++) for (int j = 0; j < i; j++) Assert.True(Vector3.Distance(ways[i], ways[j]) > 40f, $"{j} and {i}");
        }
    }
}
