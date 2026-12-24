using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13140</c> (📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md AF-8 / AF-13 / AF-18, §12b R-2 / R-3; R-4430) — THE RUNWAY WITHOUT A
    /// TOWER, as a claim: one live runway claim (<see cref="ClaimUse.TakeOff"/> / <see cref="ClaimUse.Landing"/> on <see cref="CoverClaim"/>) holds a runway.
    /// Who holds it — the same "first claim wins" as cover (F-9): the OLDER <see cref="CoverClaim.RunwaySince"/> (so a take-off claimed from line-up is
    /// COMMITTED, never pre-empted, R-3); claimed on the same tick ⇒ a LANDING beats a take-off (AF-8); then the lower entity index. ⭐ Every force: the
    /// strip is physical (a cover claim counts only its own force). The ACTIVE END is the holder's (R-2): every later claimant uses it.
    /// <para>⭐ The parallel rule: a pure read of claims written last tick (each brain writes only its own); the order is total and does not depend on
    /// the query's order, so the same world gives the same holder at any thread count. 0 B (an index walk).</para>
    /// </summary>
    public static class RunwayClaims
    {
        /// <summary>Two threshold points this close (m) name the same runway end (AF-18: the muscle matches its table within 5 m).</summary>
        public const float KeyMetres = 5f;

        public static bool IsRunway(ClaimUse use) => use is ClaimUse.TakeOff or ClaimUse.Landing;

        /// <summary>The claim is a live runway claim on the runway keyed <paramref name="a"/> / <paramref name="b"/> (canonical, <see cref="RunwayClaimKey"/>).</summary>
        public static bool On(in CoverClaim c, Vector3 a, Vector3 b, double now)
            => IsRunway(c.Use) && c.Until > now
               && Vector3.Distance(c.RunwayA, a) <= KeyMetres && Vector3.Distance(c.RunwayB, b) <= KeyMetres;

        /// <summary>⭐ <c>CE-14024</c> — the same judgement on a claim whose ends have already been posed to world (<see cref="WorldEnds"/>).</summary>
        public static bool On(in CoverClaim c, Vector3 claimA, Vector3 claimB, Vector3 a, Vector3 b, double now)
            => IsRunway(c.Use) && c.Until > now
               && Vector3.Distance(claimA, a) <= KeyMetres && Vector3.Distance(claimB, b) <= KeyMetres;

        /// <summary>Claim <paramref name="x"/> (entity index <paramref name="xi"/>) holds the runway against <paramref name="y"/>: older first, then a
        /// landing over a take-off, then the lower index. A total order: exactly one of Beats(x,y) / Beats(y,x) for two distinct claimants.</summary>
        public static bool Beats(in CoverClaim x, int xi, in CoverClaim y, int yi)
        {
            if ((double)x.RunwaySince != (double)y.RunwaySince) return (double)x.RunwaySince < (double)y.RunwaySince;
            bool xl = x.Use == ClaimUse.Landing, yl = y.Use == ClaimUse.Landing;
            if (xl != yl) return xl;
            return xi < yi;
        }

        /// <summary>The unit that holds the runway now, and the END it uses (its <see cref="CoverClaim.Peek"/>) — false when nobody claims it.</summary>
        /// <summary>
        /// ⭐⭐ <c>CE-14024</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §28) — a claim's ends in WORLD. ⭐ With
        /// <see cref="CoverClaim.RunwayFrame"/> set they are stored FRAME-LOCAL, so they are posed here; ashore they are already world.
        /// 🔒 This is what makes the key exact on a sailing deck: two brains hold the same LOCAL pair whenever they asked, so they pose to the same
        /// world ends and agree — where a stored world pair drifts apart at 5 m per 0.63 s.
        /// </summary>
        public static void WorldEnds(EntityRepository world, in CoverClaim c, out Vector3 a, out Vector3 b)
        {
            a = c.RunwayA; b = c.RunwayB;
            if (c.RunwayFrame.IsNull || !Fdp.Toolkit.Motion.Airfields.PoseOf(world, c.RunwayFrame, out var pose)) return;
            a = pose.ToWorld(c.RunwayA); b = pose.ToWorld(c.RunwayB);
        }

        public static bool Holder(EntityRepository world, Vector3 end1, Vector3 end2, double now, out Entity holder, out Vector3 activeEnd)
        {
            holder = Entity.Null; activeEnd = default;
            if (!world.IsComponentTypeRegistered<CoverClaim>()) return false;
            RunwayClaimKey.Of(end1, end2, out var a, out var b);
            CoverClaim best = default;
            foreach (var e in world.Query().With<CoverClaim>().Build())
            {
                ref readonly var c = ref world.GetComponentRO<CoverClaim>(e);
                WorldEnds(world, in c, out var ca, out var cb);   // ⭐ CE-14024 — a framed claim is posed before it is compared
                RunwayClaimKey.Of(ca, cb, out ca, out cb);
                if (!On(in c, ca, cb, a, b, now)) continue;
                if (holder.IsNull || Beats(in c, e.Index, in best, holder.Index)) { holder = e; best = c; }
            }
            if (holder.IsNull) return false;
            activeEnd = best.Peek;
            if (!best.RunwayFrame.IsNull && Fdp.Toolkit.Motion.Airfields.PoseOf(world, best.RunwayFrame, out var bp))
                activeEnd = bp.ToWorld(best.Peek);   // ⭐ CE-14024 — the named end rides her too
            return true;
        }

        /// <summary><paramref name="self"/> holds the runway: its own live runway claim wins every other (false when nobody claims it).</summary>
        public static bool Holds(EntityRepository world, Entity self, Vector3 end1, Vector3 end2, double now)
            => Holder(world, end1, end2, now, out var holder, out _) && holder == self;
    }
}
