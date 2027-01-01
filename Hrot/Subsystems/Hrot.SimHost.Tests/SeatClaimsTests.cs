using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐ <c>CE-13406</c> (City Pattern Of Life §11, PB-4) — one person per seat: the claim, its total order and its lease.</summary>
    public sealed class SeatClaimsTests
    {
        private static (EntityRepository World, Entity A, Entity B) Two()
        {
            var w = new EntityRepository();
            w.RegisterComponent<CoverClaim>();
            return (w, w.CreateEntity(), w.CreateEntity());
        }

        private static readonly Vector3 Seat = new(3, 4, 0), Front = new(3, 4.7f, 0), Beside = new(3.6f, 4, 0);

        /// <summary>A race on one tick leaves exactly one holder (the lower index), an older claim beats a lower index, and a neighbouring place is another seat.
        /// 🔴 Red-proofs: the tie broken the other way round · age ignored · the neighbour counted as the same seat.</summary>
        [Fact]
        public void CE13406_TwoClaimsOnOneSeat_LeaveExactlyOneHolder()
        {
            var (w, a, b) = Two();
            using (w)
            {
                SeatClaims.Claim(w, a, Seat, Front, 10);
                SeatClaims.Claim(w, b, Seat, Front, 10);
                Assert.Equal((true, false), (SeatClaims.Holds(w, a, 10), SeatClaims.Holds(w, b, 10)));
                Assert.True(SeatClaims.Taken(w, b, Seat, 10));

                SeatClaims.Claim(w, b, Seat, Front, 11);
                SeatClaims.Claim(w, a, Seat, Front, 12);
                Assert.Equal((false, true), (SeatClaims.Holds(w, a, 12), SeatClaims.Holds(w, b, 12)));

                var x = new CoverClaim { Since = (SimInstant)5 };
                var y = new CoverClaim { Since = (SimInstant)5 };
                Assert.NotEqual(SeatClaims.Beats(x, 1, y, 2), SeatClaims.Beats(y, 2, x, 1));

                SeatClaims.Claim(w, a, Beside, Front, 13);
                Assert.Equal((true, true), (SeatClaims.Holds(w, a, 13), SeatClaims.Holds(w, b, 13)));
            }
        }

        /// <summary>A lease lapses unless renewed, a release frees the seat, and a cover claim is no seat. 🔴 Red-proofs: no renewal · any use counted.</summary>
        [Fact]
        public void CE13406_ASeat_IsFreeAgain_WhenTheLeaseLapses_OrHeGivesItUp_AndCoverIsNoSeat()
        {
            var (w, a, b) = Two();
            using (w)
            {
                SeatClaims.Claim(w, a, Seat, Front, 0);
                Assert.True(SeatClaims.Taken(w, b, Seat, 9));
                Assert.False(SeatClaims.Taken(w, b, Seat, 11));
                SeatClaims.Refresh(w, a, 6);
                Assert.True(SeatClaims.Taken(w, b, Seat, 11));
                SeatClaims.Release(w, a);
                Assert.False(SeatClaims.Taken(w, b, Seat, 11));
                Assert.False(SeatClaims.Holds(w, a, 11));

                w.GetComponentRW<CoverClaim>(a) = new CoverClaim { Hide = Seat, Use = ClaimUse.Cover, Until = (SimInstant)100 };
                Assert.False(SeatClaims.Taken(w, b, Seat, 11));
            }
        }
    }
}
