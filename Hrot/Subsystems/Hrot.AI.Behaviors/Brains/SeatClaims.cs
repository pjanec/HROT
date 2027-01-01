using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13406</c> (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §11, PB-4) — ONE PERSON PER SEAT, as a claim: a live <see cref="CoverClaim"/> of
    /// <see cref="ClaimUse.Seat"/> on the place. Who keeps a seat two claimed at once — "first claim wins" (F-9): the older <see cref="CoverClaim.Since"/>, then the lower
    /// entity index. Each man writes only his own claim and reads the others' (last tick's, in the parallel phase), so the loser learns it one tick later and picks again;
    /// he sits only while he still holds it. The order is total and does not depend on the query's order. No allocation.
    /// </summary>
    public static class SeatClaims
    {
        /// <summary>Two claims this close (m) name the same seat place (the places of a bench are 0.6 m apart).</summary>
        public const float SameSeatM = 0.3f;
        /// <summary>A claim lapses this long after its last renewal (s), and is renewed when less than <see cref="RenewSeconds"/> of it is left.</summary>
        public const float LeaseSeconds = 10f, RenewSeconds = 5f;

        private static bool On(in CoverClaim c, Vector3 seat, double now)
            => c.Use == ClaimUse.Seat && c.Until > now && Vector2.Distance(new Vector2(c.Hide.X, c.Hide.Y), new Vector2(seat.X, seat.Y)) <= SameSeatM;

        /// <summary>Somebody else holds a live claim on <paramref name="seat"/>.</summary>
        public static bool Taken(EntityRepository world, Entity self, Vector3 seat, double now)
        {
            if (!world.IsComponentTypeRegistered<CoverClaim>()) return false;
            foreach (var e in world.Query().With<CoverClaim>().Build())
                if (e != self && On(in world.GetComponentRO<CoverClaim>(e), seat, now)) return true;
            return false;
        }

        /// <summary>The claim <paramref name="x"/> (entity index <paramref name="xi"/>) keeps a seat against <paramref name="y"/>: older first, then the lower index —
        /// exactly one of Beats(x,y) / Beats(y,x) for two distinct claimants.</summary>
        public static bool Beats(in CoverClaim x, int xi, in CoverClaim y, int yi)
            => (double)x.Since != (double)y.Since ? (double)x.Since < (double)y.Since : xi < yi;

        /// <summary><paramref name="self"/> holds a live seat claim that nobody else's beats.</summary>
        public static bool Holds(EntityRepository world, Entity self, double now)
        {
            if (!world.IsComponentTypeRegistered<CoverClaim>() || !world.HasComponent<CoverClaim>(self)) return false;
            var mine = world.GetComponentRO<CoverClaim>(self);
            if (mine.Use != ClaimUse.Seat || !(mine.Until > now)) return false;
            foreach (var e in world.Query().With<CoverClaim>().Build())
            {
                if (e == self) continue;
                ref readonly var c = ref world.GetComponentRO<CoverClaim>(e);
                if (On(in c, mine.Hide, now) && Beats(in c, e.Index, in mine, self.Index)) return false;
            }
            return true;
        }

        /// <summary><paramref name="self"/> claims <paramref name="seat"/> (with its <paramref name="front"/>) from <paramref name="now"/>.</summary>
        public static void Claim(EntityRepository world, Entity self, Vector3 seat, Vector3 front, double now)
        {
            if (!world.IsComponentTypeRegistered<CoverClaim>()) return;
            var claim = new CoverClaim { Hide = seat, Peek = front, Use = ClaimUse.Seat, Since = (SimInstant)now, Until = (SimInstant)(now + LeaseSeconds) };
            if (world.HasComponent<CoverClaim>(self)) world.GetComponentRW<CoverClaim>(self) = claim;
            else world.AddComponent(self, claim);
        }

        /// <summary>Keeps his claim alive: written only when less than <see cref="RenewSeconds"/> of the lease is left.</summary>
        public static void Refresh(EntityRepository world, Entity self, double now)
        {
            if (!world.IsComponentTypeRegistered<CoverClaim>() || !world.HasComponent<CoverClaim>(self)) return;
            var c = world.GetComponentRO<CoverClaim>(self);
            if (c.Use == ClaimUse.Seat && c.Until > now && (double)c.Until - now < RenewSeconds)
                world.GetComponentRW<CoverClaim>(self).Until = (SimInstant)(now + LeaseSeconds);
        }

        /// <summary>He gives his seat up.</summary>
        public static void Release(EntityRepository world, Entity self)
        {
            if (!world.IsComponentTypeRegistered<CoverClaim>() || !world.HasComponent<CoverClaim>(self)) return;
            var c = world.GetComponentRO<CoverClaim>(self);
            if (c.Use == ClaimUse.Seat && c.Until != (SimInstant)0) world.GetComponentRW<CoverClaim>(self).Until = (SimInstant)0;
        }
    }
}
