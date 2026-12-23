using Fdp.Toolkit.Navigation;
using Hrot.Map.Common.Replication.Egress;
using Hrot.Map.Common.Replication.Ingress;
using Xunit;

namespace Hrot.Network.NED.Tests
{
    /// <summary>⭐ <c>CE-3814</c> — the move order crosses the wire with its "ordered off the deck" mark (the two translators' one mapping each way).</summary>
    public sealed class NavigationIntentWireTests
    {
        [Theory]
        [InlineData((byte)1)]
        [InlineData((byte)0)]
        public void CE3814_TheOrderedOffDeckMark_CrossesTheWire(byte mark)
        {
            var sent = new NavigationIntent
            {
                IntentId = 7, Mode = NavigationMode.PathToPoint, FinalDestination = new System.Numerics.Vector3(3f, 4f, -0.7f), OrderedOffDeck = mark,
            };
            var got = NavigationIntentIngressTranslator.FromWire(NavigationIntentEgressTranslator.ToWire(12, in sent));
            Assert.Equal(mark, got.OrderedOffDeck);
            Assert.Equal(7u, got.IntentId);
        }
    }
}
