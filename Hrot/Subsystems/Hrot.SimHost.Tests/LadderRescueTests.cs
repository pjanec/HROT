using System.Linq;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐ <c>CE-13374</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §10) — the raising of the ladder, step by step.</summary>
    public sealed class LadderRescueTests
    {
        private readonly EntityRepository _w = new();
        private readonly Entity _man, _him;
        private LadderRescueBehavior.RaiseParams _p;
        private LadderRescueBehavior.RaiseState _s;
        private double _now = 10.0;
        private static readonly Vector3 Wall = new(50f, 40f, 0f);

        public LadderRescueTests()
        {
            HrotSharedComponentRegistry.RegisterAll(_w);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(_w);
            if (!_w.Bus.IsRegisteredManaged<EntityCreationRequest>()) _w.Bus.RegisterManaged<EntityCreationRequest>();
            Clock(0);
            _man = At(new Vector3(40f, 30f, 0f));
            _w.AddComponent(_man, new LocomotionChannel());
            _him = At(new Vector3(50f, 43f, 3f));
            _p.Casualty = _him;
        }

        private void Clock(double by) { _now += by; _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = _now, DeltaTime = 0.1f, TimeScale = 1f }); }
        private Entity At(Vector3 p) { var e = _w.CreateEntity(); _w.AddComponent(e, new SimTransform { Position = p, Rotation = Quaternion.Identity }); return e; }
        private NodeStatus Tick() => LadderRescueBehavior.Raise(ref _p, ref _s, _man, _w);
        private EntityCreationRequest[] Asked() { _w.Bus.SwapBuffers(); return _w.Bus.ReadManaged<EntityCreationRequest>().ToArray(); }

        private void Answer(int count)
        {
            var child = EqsChildSensor.Find(_w, _man, LadderRescueBehavior.LadderSite);
            Assert.False(child.IsNull, "the query was asked");
            var b = new EqsCognitiveBuffer { Count = count, LastUpdateTick = 7 };
            b.GetSpanRW()[0] = new EqsResult { PositionX = Wall.X, PositionY = Wall.Y, PositionZ = Wall.Z, SignatureToken = TrenchSections.EncodeHeading(Vector2.UnitY) };
            _w.SetComponent(child, b);
        }

        /// <summary>⭐⭐ <c>CE-13489</c> — the ladder rescue ends with first aid where he laid him down (the shared treat step, its usual time), so the man stops bleeding before the ambulance comes.
        /// 📐 lc-showcase-window-rescue: laid down untreated he bled to death at 117 s. 🔴 Red-proof: no Aid on the blackboard ⇒ red.</summary>
        [Fact]
        public void CE13489_TheLadderRescue_EndsInFirstAid()
        {
            var block = default(LadderRescueBehavior.LadderRescueBlackboard);
            LadderRescueBehavior.Resolve(new Hrot.Map.Definitions.Behavior.LadderRescueParamsJsonDto { X = 1f, Y = 2f }, ref block, _w, _man);
            Assert.Equal(TreatCasualtyNodes.DefaultTreatSeconds, block.Aid.Seconds);
            Assert.Equal(block.Take.Casualty, block.Aid.Casualty);
        }

        /// <summary>
        /// He asks where, walks to the wall, works there for the whole time, and only then is ONE ladder asked for: on the wall line, facing it, as long as the window needs; he waits until it stands.
        /// 🔴 Red-proofs (compiling): the raise time not waited ⇒ a ladder at once · the type's own length ⇒ 7 m, a way onto the roof · an unfinished ladder counts ⇒ he goes before it can be climbed.
        /// </summary>
        [Fact]
        public void CE13374_HeRaisesOneLadder_AsLongAsTheWindowNeeds_AndWaitsUntilItStands()
        {
            Assert.Equal(NodeStatus.Running, Tick());
            Answer(1);
            Tick(); Tick();                                                             // the answer taken, the walk given
            Assert.Empty(Asked());
            _w.GetComponentRW<SimTransform>(_man).Position = Wall - new Vector3(0f, LadderRescueBehavior.WorkOffM, 0f);
            Tick();
            Clock(LadderRescueBehavior.RaiseSeconds - 1.0); Tick();
            Assert.Empty(Asked());                                                      // still at it
            Clock(1.5); Tick();
            var ladder = Assert.Single(Asked());
            Assert.Equal(TkbEntityTypes.Obstacle_Ladder, (long)ladder.TkbType);
            Assert.Equal(3f + LadderSpotsGenerator.OverFloorM, ((ObstacleShape)ladder.InitialComponents!.Single(c => c is ObstacleShape)).Height, 3);
            var t = (SimTransform)ladder.InitialComponents!.Single(c => c is SimTransform);
            Assert.Equal(Wall, (Vector3)t.Position);
            var faces = Vector3.Transform(Vector3.UnitX, t.Rotation);
            Assert.Equal(1f, faces.Y, 3);
            Assert.Equal(NodeStatus.Running, Tick());                                   // nothing stands yet
            var e = At(Wall);
            _w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Obstacle_Ladder });
            _w.SetLifecycleState(e, EntityLifecycle.Constructing);
            Assert.Equal(NodeStatus.Running, Tick());                                   // there, but its climb is not baked
            _w.SetLifecycleState(e, EntityLifecycle.Active);
            Assert.Equal(NodeStatus.Success, Tick());
            Assert.Empty(Asked());
        }

        /// <summary>No window a ladder reaches, or no answer at all ⇒ he goes on without one (by the stairs), and no ladder is asked for. 🔴 Red-proof: End answers Failure ⇒ nobody is fetched.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13374_WithNoPlaceForALadder_HeGoesInWithoutOne(bool answered)
        {
            Tick();
            if (answered) Answer(0); else Clock(LadderRescueBehavior.AnswerSeconds + 1.0);
            Assert.Equal(NodeStatus.Success, Tick());
            Assert.Empty(Asked());
        }
    }
}
