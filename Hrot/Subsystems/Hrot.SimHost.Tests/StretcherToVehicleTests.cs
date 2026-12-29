using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ <c>CE-13318</c> (Living City S5 row 2, PD-3; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §23.4) — <c>StretcherToVehicle</c>:
    /// the authored contract maps onto the three EXISTING nodes it sequences.
    /// </summary>
    public class StretcherToVehicleTests
    {
        private readonly EntityRepository _w = new();

        public StretcherToVehicleTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
        }

        /// <summary>⭐ A stretcher party CARRIES by default — the picture the design asks for; dragging is opt-in.</summary>
        [Fact]
        public void ByDefault_HeIsCarried_NotDragged()
        {
            var block = default(StretcherToVehicleBehavior.StretcherToVehicleBlackboard);
            StretcherToVehicleBehavior.Resolve(new StretcherToVehicleParamsJsonDto { Speed = 2.5f }, ref block, _w, Entity.Null);
            Assert.Equal(CarryMode.Carried, block.Take.Mode);
        }

        /// <summary>⛔ The one that red-proved a real defect: the first draft had BOTH arms of the ternary set to <c>Carried</c>, so the flag did nothing.</summary>
        [Fact]
        public void AskedToDrag_HeDrags()
        {
            var block = default(StretcherToVehicleBehavior.StretcherToVehicleBlackboard);
            StretcherToVehicleBehavior.Resolve(new StretcherToVehicleParamsJsonDto { Drag = true, Speed = 2.5f }, ref block, _w, Entity.Null);
            Assert.NotEqual(CarryMode.Carried, block.Take.Mode);
        }

        /// <summary>⭐ The speed reaches ALL THREE nodes: the walk to him, the walk to the vehicle, and the boarding.</summary>
        [Fact]
        public void TheSpeedReachesEveryNode()
        {
            var block = default(StretcherToVehicleBehavior.StretcherToVehicleBlackboard);
            StretcherToVehicleBehavior.Resolve(new StretcherToVehicleParamsJsonDto { Speed = 1.75f }, ref block, _w, Entity.Null);
            Assert.Equal(1.75f, block.Take.Speed);
            Assert.Equal(1.75f, block.Load.Speed);
            Assert.Equal(1.75f, block.Board.Speed);
        }

        /// <summary>⭐ The vehicle the man is seated in is the one that is then boarded — ONE link, both nodes (they must never diverge).</summary>
        [Fact]
        public void TheManIsSeatedInTheVehicleThatIsThenBoarded()
        {
            var block = default(StretcherToVehicleBehavior.StretcherToVehicleBlackboard);
            StretcherToVehicleBehavior.Resolve(new StretcherToVehicleParamsJsonDto(), ref block, _w, Entity.Null);
            Assert.Equal(block.Load.Vehicle, block.Board.Vehicle);
        }

        /// <summary>⭐ It is a curated library behaviour under its own name.</summary>
        [Fact]
        public void ItIsRegisteredUnderItsName()
        {
            Assert.Equal("StretcherToVehicle", BehaviorNames.StretcherToVehicle);
            Assert.Equal(BehaviorNames.StretcherToVehicle, StretcherToVehicleParamsJsonDto.BehaviorId);
        }
    }
}
