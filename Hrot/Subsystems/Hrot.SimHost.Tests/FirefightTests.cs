using System.Numerics;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐ <c>CE-2615</c> (📄 docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md §6.6) — the fire engine's stand-off: <see cref="FirefightBehavior.StandOff"/>.</summary>
    public sealed class FirefightTests
    {
        /// <summary>
        /// ⭐ The engine stops 25 m short of the house on the line it comes from, as a 2-D point (z 0, sent on-surface); already nearer, it stops where it is.
        /// 📌 Measured on ff-crew-puts-out-house: the engine's own z (7.9 m on a slope) as the stand's height made the move unreachable and the engine never left.
        /// 🔒 Red-proof: the stand keeps the engine's z ⇒ the "2-D point" row fails.
        /// </summary>
        [Fact]
        public void CE2615_TheEngineStopsShortOfTheHouse_OnItsLine_AsA2DPoint()
        {
            var house = new Vector3(304f, 304f, 0f);
            var stand = FirefightBehavior.StandOff(new Vector3(304f, 385f, 7.9f), house, 25f);
            Assert.Equal(304f, stand.X, 3);
            Assert.Equal(329f, stand.Y, 3);
            Assert.Equal(0f, stand.Z);   // the 2-D point — never the engine's own height
            var near = new Vector3(310f, 315f, 2f);
            Assert.Equal(near, FirefightBehavior.StandOff(near, house, 25f));   // already within the stand-off: it stops where it is
            var diag = FirefightBehavior.StandOff(new Vector3(404f, 404f, 0f), house, 25f);
            Assert.Equal(25f, Vector2.Distance(new Vector2(diag.X, diag.Y), new Vector2(house.X, house.Y)), 3);
        }
    }
}
